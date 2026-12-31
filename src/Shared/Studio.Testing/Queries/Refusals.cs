using Npgsql;

namespace Studio.Testing.Queries;

public static class Refusals
{
    extension(NpgsqlConnection connection)
    {
        /// <summary>With the column of the form, when the refusal is about one.</summary>
        public async Task AssertRefusedAsync(string code, string sql, object? arguments = null, string? column = null)
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(sql, arguments));
            Assert.True(error.SqlState == code, $"Expected {code}, got {error.SqlState} {error.MessageText}: {sql}");
            Assert.Equal(column, error.ColumnName);
        }
    }
}
