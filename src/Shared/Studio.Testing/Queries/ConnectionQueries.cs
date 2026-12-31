using Dapper;
using Npgsql;

namespace Studio.Testing.Queries;

public static class ConnectionQueries
{
    extension(NpgsqlConnection connection)
    {
        public Task ExecuteAsync(string sql, object? arguments = null) =>
            connection.ExecuteAsync(Command(sql, arguments));

        /// <summary>The only row. Fails also when there are more of them.</summary>
        public async Task<T> OneAsync<T>(string sql, object? arguments = null) =>
            NotNull(await connection.QuerySingleAsync<T?>(Command(sql, arguments)), sql);

        /// <summary>The first column of each row.</summary>
        public async Task<List<T>> RowsAsync<T>(string sql, object? arguments = null) =>
            [.. (await connection.QueryAsync<T?>(Command(sql, arguments))).Select(value => NotNull(value, sql))];
    }

    internal static CommandDefinition Command(string sql, object? arguments) =>
        new(sql, arguments, cancellationToken: TestContext.Current.CancellationToken);

    private static T NotNull<T>(T? value, string sql) =>
        value is null && Nullable.GetUnderlyingType(typeof(T)) is null
            ? throw new InvalidOperationException($"Null from: {sql}")
            : value!;
}
