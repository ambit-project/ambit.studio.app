using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Studio.Testing.Database;
using Studio.Testing.Queries;

namespace Studio.Testing.People;

/// <summary>The key of a program, made up for one test.</summary>
public sealed record TestKey(Guid Id, string Text)
{
    public byte[] Hash => HashOf(Text);

    /// <summary>One that nobody has made, but of the right shape.</summary>
    public static string NewText() => $"sk_{Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32))}";

    public static byte[] HashOf(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));
}

public static class ApiKeys
{
    extension(TestDatabase database)
    {
        /// <summary>Straight into the table, past the rules, so it can also be one that has expired.</summary>
        public async Task<TestKey> AddKeyAsync(Person creator, int days = 30)
        {
            var key = new TestKey(Guid.CreateVersion7(), TestKey.NewText());
            await using var admin = await database.OpenAsync("postgres");
            await admin.ActAsAsync(creator.Id);
            await admin.ExecuteAsync(
                """
                insert into auth.api_keys (id, name, key_hash, beginning, created_by, created_at, valid_until)
                values (@id, 'Pipeline', @hash, left(@text, 7), @creator, now() - interval '1 year',
                        now() + make_interval(days => @days))
                """,
                new
                {
                    id = key.Id,
                    hash = key.Hash,
                    text = key.Text,
                    creator = creator.Id,
                    days,
                }
            );
            return key;
        }

        /// <summary>There can be only ten for the whole system, so tests of keys run one after another and start with none.</summary>
        public async Task ForgetKeysAsync()
        {
            await using var admin = await database.OpenAsync("postgres");
            await admin.ActAsAsync(Guid.CreateVersion7());
            await admin.ExecuteAsync("delete from auth.api_keys");
        }
    }
}
