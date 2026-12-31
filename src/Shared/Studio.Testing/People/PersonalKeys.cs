using System.Buffers.Text;
using System.Security.Cryptography;
using Studio.Testing.Database;
using Studio.Testing.Queries;

namespace Studio.Testing.People;

public static class PersonalKeys
{
    /// <summary>One that nobody has made, but of the right shape.</summary>
    public static string NewText() => $"pat_{Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32))}";

    /// <summary>Straight into the table, past the rules, so it can also be one that has expired.</summary>
    public static async Task<TestKey> AddPersonalKeyAsync(
        this TestDatabase database,
        Person person,
        bool readOnly = false,
        int days = 30
    )
    {
        var key = new TestKey(Guid.CreateVersion7(), NewText());
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(person.Id);
        await admin.ExecuteAsync(
            """
            insert into auth.personal_keys (id, user_id, name, key_hash, beginning, is_read_only, created_at, valid_until)
            values (@id, @person, 'Claude', @hash, left(@text, 8), @readOnly, now() - interval '1 year',
                    now() + make_interval(days => @days))
            """,
            new
            {
                id = key.Id,
                person = person.Id,
                hash = key.Hash,
                text = key.Text,
                readOnly,
                days,
            }
        );
        return key;
    }
}
