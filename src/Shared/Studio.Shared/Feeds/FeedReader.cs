using Dapper;
using Npgsql;

namespace Studio.Shared.Feeds;

/// <summary>The only door from one service to another. It is in the database, so no queue is needed.</summary>
internal sealed class FeedReader(NpgsqlDataSource db)
{
    private const int Portion = 100;

    /// <summary>
    /// Copies one portion, and says whether there may be more. Taking and writing are one transaction, so a row is never lost
    /// and never half done.
    /// </summary>
    public async Task<bool> CopyAsync(Feed feed, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var rows = (
            await connection.QueryAsync(
                new CommandDefinition(feed.Take, new { Portion }, cancellationToken: cancellationToken)
            )
        ).AsList();
        foreach (IDictionary<string, object?> row in rows)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(feed.Apply, new DynamicParameters(row), cancellationToken: cancellationToken)
            );
        }
        await transaction.CommitAsync(cancellationToken);
        return rows.Count == Portion;
    }

    /// <summary>How long the oldest row has been waiting.</summary>
    public async Task<TimeSpan> WaitingAsync(Feed feed, CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        return TimeSpan.FromSeconds(
            await connection.ExecuteScalarAsync<double>(
                new CommandDefinition(feed.Waiting, commandTimeout: 2, cancellationToken: cancellationToken)
            )
        );
    }
}
