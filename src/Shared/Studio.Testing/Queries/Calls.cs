using Npgsql;

namespace Studio.Testing.Queries;

public static class Calls
{
    extension(NpgsqlConnection connection)
    {
        /// <summary>
        /// Calls a procedure as the generated API does: arguments by name, and null for what only comes back. Returns what
        /// comes back.
        /// </summary>
        public async Task<Dictionary<string, object?>> CallAsync(
            string procedure,
            params (string Name, object? Value)[] arguments
        )
        {
            var names = string.Join(", ", arguments.Select(argument => $"p_{argument.Name} => @{argument.Name}"));
            await using var command = new NpgsqlCommand($"call {procedure}({names})", connection);
            foreach (var (name, value) in arguments)
            {
                command.Parameters.Add(new NpgsqlParameter(name, value ?? DBNull.Value));
            }
            await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            var answer = new Dictionary<string, object?>();
            if (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    answer[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }
            }
            return answer;
        }

        /// <summary>With the column of the form, when the refusal is about one.</summary>
        public async Task AssertCallRefusedAsync(
            string code,
            string? column,
            string procedure,
            params (string Name, object? Value)[] arguments
        )
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => connection.CallAsync(procedure, arguments));
            Assert.True(error.SqlState == code, $"Expected {code}, got {error.SqlState} {error.MessageText}");
            Assert.Equal(column, error.ColumnName);
        }

        public async Task<string> OneAsync(string sql) => Assert.Single(await connection.RowsAsync(sql));
    }
}
