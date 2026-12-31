using Dapper;
using Npgsql;

namespace Studio.Testing.Queries;

public static class Calls
{
    extension(NpgsqlConnection connection)
    {
        /// <summary>
        /// Calls a procedure as the generated API does, with arguments by name. They are an anonymous object, or a dictionary
        /// when the name of a field is in a variable. The results are the names of what only comes back.
        /// </summary>
        public async Task<Answer> CallAsync(string procedure, object arguments, params string[] results)
        {
            var given = NamesOf(arguments).Select(name => $"p_{name} => @{name}");
            var all = given.Concat(results.Select(name => $"p_{name} => null"));
            // Without anything to give back there is no row.
            IDictionary<string, object?>? row = await connection.QuerySingleOrDefaultAsync(
                ConnectionQueries.Command($"call {procedure}({string.Join(", ", all)})", arguments)
            );
            return new Answer(row ?? new Dictionary<string, object?>());
        }

        /// <summary>Calls a procedure that adds a row, and returns its id.</summary>
        public async Task<Guid> CreateAsync(string procedure, object arguments) =>
            (await connection.CallAsync(procedure, arguments, "id")).Get<Guid>("id");

        /// <summary>Calls a procedure that changes a row in the version somebody has seen, and returns the new version.</summary>
        public async Task<long> ChangeAsync(string procedure, object arguments) =>
            (await connection.CallAsync(procedure, arguments)).Get<long>("row_version");

        /// <summary>With the column of the form, when the refusal is about one.</summary>
        public async Task AssertCallRefusedAsync(
            string code,
            string? column,
            string procedure,
            object arguments,
            params string[] results
        )
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() =>
                connection.CallAsync(procedure, arguments, results)
            );
            Assert.True(error.SqlState == code, $"Expected {code}, got {error.SqlState} {error.MessageText}");
            Assert.Equal(column, error.ColumnName);
        }
    }

    private static IEnumerable<string> NamesOf(object arguments) =>
        arguments is IDictionary<string, object?> dictionary
            ? dictionary.Keys
            : arguments.GetType().GetProperties().Select(property => property.Name);
}
