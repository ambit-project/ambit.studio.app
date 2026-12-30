using Npgsql;

namespace Studio.Gateway.Tests.Support;

/// <summary>The database as the gateway uses it: with its role and the person who is signed in.</summary>
internal static class GatewayQueries
{
    public static async Task<NpgsqlConnection> OpenGatewayAsync(this TestDatabase database, Person person)
    {
        var gateway = await database.OpenAsync("studio_gateway");
        await gateway.ActAsAsync(person.Id);
        return gateway;
    }

    extension(NpgsqlConnection connection)
    {
        public Task<string> VersionOfAsync(Guid account) =>
            connection.OneAsync($"select row_version::text from auth_internal.account_list() where id = '{account}'");

        public Task<string> StateOfAsync(Guid account) =>
            connection.OneAsync(
                $"""
                select concat_ws(' | ', login, name, roles, is_active, must_change_password)
                from auth_internal.account_list() where id = '{account}'
                """
            );

        /// <summary>Of the session of this person. Empty when it is not valid any more.</summary>
        public Task<List<string>> PermissionsOfAsync(Person person) =>
            connection.RowsAsync(
                $"select permissions::text from auth_internal.session_find('\\x{Convert.ToHexString(person.TokenHash)}')"
            );
    }
}
