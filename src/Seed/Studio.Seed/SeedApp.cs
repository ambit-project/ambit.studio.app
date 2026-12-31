using Npgsql;
using Studio.Seed.Database;
using Studio.Seed.Steps;

namespace Studio.Seed;

/// <summary>Adds sample data to a database that already has its objects. Safe to run again.</summary>
internal static class SeedApp
{
    /// <summary>Returns the exit code.</summary>
    public static async Task<int> RunAsync(Func<SeedSettings> read, TextWriter output, TextWriter errors)
    {
        try
        {
            var settings = read();
            await using var database = await SeedDatabase.OpenAsync(settings);
            foreach (var step in Steps(settings))
            {
                var (added, existing) = await step.RunAsync(database);
                await output.WriteLineAsync($"{step.Name}: {added} added, {existing} already there");
            }
            return 0;
        }
        catch (SeedException e)
        {
            await errors.WriteLineAsync(e.Message);
        }
        catch (NpgsqlException e)
        {
            await errors.WriteLineAsync($"The database refused: {e.Message}");
        }
        return 1;
    }

    /// <summary>In the order of dependencies.</summary>
    private static ISeedStep[] Steps(SeedSettings settings) =>
        [
            new AccountsSeed(settings),
            new CompaniesSeed(settings.Now),
            // After the companies, because one of them was already there when pre-sales found it.
            new ProspectsSeed(settings.Now),
            new MeetingsSeed(settings.Now),
            new ActionsSeed(settings.Now),
            // Before the clients, because a won offer closes its lead.
            new OffersSeed(settings.Now),
            new ClientsSeed(),
            new ProjectsSeed(settings.Now),
            new BillingCopiesSeed(),
            new InvoicesSeed(settings.Now),
            new MarketingSeed(settings.Now),
        ];
}

/// <summary>
/// One kind of sample data. It adds only what is missing and never changes what is already there, so the program can run
/// again after somebody has worked on the data.
/// </summary>
internal interface ISeedStep
{
    string Name { get; }

    Task<(int Added, int Existing)> RunAsync(SeedDatabase database);
}

/// <summary>Something that a person can fix, so the message is enough.</summary>
internal sealed class SeedException(string message) : Exception(message);
