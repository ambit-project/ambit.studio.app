using Dapper;
using Npgsql;

namespace Studio.Shared.Database;

public static class ActorTransactions
{
    extension(NpgsqlDataSource db)
    {
        /// <summary>
        /// One transaction on behalf of a person. Procedures read there who it is, and the database refuses a change without
        /// anybody.
        /// </summary>
        public async Task<T> RunAsAsync<T>(
            Guid actor,
            Func<NpgsqlConnection, Task<T>> work,
            CancellationToken cancellationToken
        )
        {
            await using var connection = await db.OpenConnectionAsync(cancellationToken);
            // Rolled back when disposed without a commit.
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await connection.ExecuteAsync(
                new CommandDefinition(
                    "select set_config('app.actor_id', @actor, true)",
                    new { actor = actor.ToString() },
                    cancellationToken: cancellationToken
                )
            );
            var result = await work(connection);
            // Without the token: an interrupted request must not leave the question whether it was saved.
            await transaction.CommitAsync(CancellationToken.None);
            return result;
        }
    }
}
