using System.Security.Cryptography;
using Npgsql;
using Studio.Testing.Database;
using Studio.Testing.Queries;

namespace Studio.Testing.People;

/// <summary>Somebody with a session of their own. Tests share the database, so each makes its own people.</summary>
public sealed record Person(Guid Id, string Login, byte[] TokenHash);

public static class People
{
    /// <summary>Straight into the tables, past the rules, so a test of a rule does not depend on others.</summary>
    public static async Task<Person> AddPersonAsync(
        this TestDatabase database,
        string[] roles,
        string passwordHash = "not a hash",
        bool mustChangePassword = false
    )
    {
        var id = Guid.CreateVersion7();
        var person = new Person(id, $"person-{id:N}", RandomNumberGenerator.GetBytes(32));
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(id);
        await using var command = new NpgsqlCommand(
            """
            with person as (
                insert into auth.users (id, login, name, password_hash, must_change_password)
                values (@id, @login, 'Test Person', @hash, @change) returning id
            ), given as (
                insert into auth.user_roles (user_id, role) select id, unnest(@roles) from person
            )
            insert into auth.sessions (token_hash, user_id) select @token, id from person
            """,
            admin
        );
        command.Parameters.AddWithValue("id", person.Id);
        command.Parameters.AddWithValue("login", person.Login);
        command.Parameters.AddWithValue("hash", passwordHash);
        command.Parameters.AddWithValue("change", mustChangePassword);
        command.Parameters.AddWithValue("roles", roles);
        command.Parameters.AddWithValue("token", person.TokenHash);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        return person;
    }

    /// <summary>For the whole connection, not for one transaction.</summary>
    public static Task ActAsAsync(this NpgsqlConnection connection, Guid person) =>
        connection.ExecuteAsync($"select set_config('app.actor_id', '{person}', false)");
}
