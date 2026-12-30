using Dapper;
using Npgsql;

namespace Studio.Delivery.Api.Clients;

/// <summary>The only door from here to the CRM: what has changed about clients.</summary>
internal sealed class ClientFeed(NpgsqlDataSource db)
{
    private const int Portion = 100;

    /// <summary>
    /// Copies one portion, and says whether there may be more. Taking and writing are one transaction, so a change is never
    /// lost and never half done.
    /// </summary>
    public async Task<bool> CopyAsync(CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var changes = (
            await connection.QueryAsync<ClientChange>(
                new CommandDefinition(
                    "select client_id, version, name, is_active from crm_feed.client_changes_take(@Portion)",
                    new { Portion },
                    cancellationToken: cancellationToken
                )
            )
        ).AsList();
        // In one order everywhere, so two copies of the service never wait for each other.
        foreach (var change in changes.OrderBy(change => change.ClientId).ThenBy(change => change.Version))
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    "call delivery_internal.client_apply(@ClientId, @Version, @Name, @IsActive)",
                    change,
                    cancellationToken: cancellationToken
                )
            );
        }
        await transaction.CommitAsync(cancellationToken);
        return changes.Count == Portion;
    }

    /// <summary>How long the oldest change has been waiting.</summary>
    public async Task<TimeSpan> WaitingAsync(CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return TimeSpan.FromSeconds(
            await connection.ExecuteScalarAsync<double>(
                new CommandDefinition(
                    "select crm_feed.client_changes_waiting()",
                    commandTimeout: 2,
                    cancellationToken: cancellationToken
                )
            )
        );
    }

    private sealed class ClientChange
    {
        public Guid ClientId { get; init; }
        public int Version { get; init; }
        public string Name { get; init; } = "";
        public bool IsActive { get; init; }
    }
}
