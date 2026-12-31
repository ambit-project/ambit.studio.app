using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Studio.Seed.Database;

namespace Studio.Seed.Steps;

internal sealed record SamplePerson(string Login, string Name, string Role);

/// <summary>One person for each kind of work, and more in sales, so that a manager has whom to compare.</summary>
internal sealed class AccountsSeed(SeedSettings settings) : ISeedStep
{
    public static readonly SamplePerson Manager = new("ewa.lis", "Ewa Lis", "sales_manager");

    public static readonly SamplePerson[] Sales =
    [
        new("anna.nowak", "Anna Nowak", "sales"),
        new("piotr.zak", "Piotr Żak", "sales"),
        new("kasia.wrona", "Kasia Wrona", "sales"),
    ];

    public static readonly SamplePerson Delivery = new("tomek.sowa", "Tomek Sowa", "delivery");

    public static readonly SamplePerson Accountant = new("ola.maj", "Ola Maj", "accountant");

    public static readonly SamplePerson Marketing = new("iga.zajac", "Iga Zając", "marketing");

    public static readonly SamplePerson Presales = new("lena.kos", "Lena Kos", "presales");

    private static readonly SamplePerson Administrator = new("marta.krol", "Marta Król", "admin");

    private static readonly SamplePerson[] People =
    [
        Administrator,
        Manager,
        .. Sales,
        Delivery,
        Accountant,
        Marketing,
        Presales,
    ];

    public string Name => "Accounts";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var hasher = new PasswordHasher<object>(
            Options.Create(new PasswordHasherOptions { IterationCount = settings.PasswordIterations })
        );
        var hash = hasher.HashPassword(settings, settings.Password);
        var added = 0;
        foreach (var person in People)
        {
            await database.WriteAsync(Guid.Empty, async work => added += await AddAsync(work, person, hash) ? 1 : 0);
        }
        return (added, People.Length - added);
    }

    private static async Task<bool> AddAsync(SeedDatabase database, SamplePerson person, string hash)
    {
        if (await database.OneAsync<bool>("select exists (select from auth.users where login = @Login)", person))
        {
            return false;
        }
        var administrator = (
            await database.AllAsync<Guid>(
                """
                select u.id from auth.users u join auth.user_roles r on r.user_id = u.id
                where r.role = 'admin' and u.is_active and not u.must_change_password order by u.id limit 1
                """
            )
        ).FirstOrDefault();
        if (administrator == Guid.Empty)
        {
            // Only in a system where nobody has an account yet.
            return await database.CallAsync<bool>(
                "call auth_internal.account_create_first(@id, @Login, @Name, @hash, null)",
                new
                {
                    id = Guid.CreateVersion7(),
                    person.Login,
                    person.Name,
                    hash,
                }
            )
                ? true
                : throw new SeedException("No administrator can add accounts. Sign in and choose a password first.");
        }

        await database.ActAsync(administrator);
        var id = await database.CallAsync<Guid>(
            "call auth_internal.account_create(@Login, @Name, @roles, @hash, null)",
            new
            {
                person.Login,
                person.Name,
                roles = new[] { person.Role },
                hash,
            }
        );
        // Otherwise each of them would have to choose a password first.
        await database.ActAsync(id);
        await database.ExecuteAsync("call auth_internal.own_password_change(@hash, @hash, null, null)", new { hash });
        return true;
    }
}
