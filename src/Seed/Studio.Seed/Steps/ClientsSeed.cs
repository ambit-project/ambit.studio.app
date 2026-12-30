using Studio.Seed.Database;

namespace Studio.Seed.Steps;

/// <summary>
/// Copies clients from the CRM in the same way as the service of delivery, which may be doing it at the same moment. Projects
/// need them now.
/// </summary>
internal sealed class ClientsSeed : ISeedStep
{
    private sealed record Change(Guid ClientId, int Version, string Name, bool IsActive);

    public string Name => "Clients in delivery";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var before = await CountAsync(database);
        while (await CopyAsync(database))
        {
            // What the service has taken and not saved yet, still waits.
            await Task.Delay(100);
        }
        return (await CountAsync(database) - before, before);
    }

    /// <summary>Whether something may still wait.</summary>
    private static async Task<bool> CopyAsync(SeedDatabase database)
    {
        var waits = false;
        await database.WriteAsync(SeedDatabase.Crm, Guid.Empty, async work =>
        {
            waits = await work.OneAsync<double>("select crm_feed.client_changes_waiting()") > 0;
            var changes = await work.AllAsync<Change>(
                "select client_id as ClientId, version, name, is_active as IsActive from crm_feed.client_changes_take(1000)"
            );
            await work.BecomeAsync(SeedDatabase.Delivery);
            foreach (var change in changes.OrderBy(change => change.ClientId).ThenBy(change => change.Version))
            {
                await work.ExecuteAsync(
                    "call delivery_internal.client_apply(@ClientId, @Version, @Name, @IsActive)",
                    change
                );
            }
        });
        return waits;
    }

    private static async Task<int> CountAsync(SeedDatabase database)
    {
        var count = 0;
        await database.WriteAsync(SeedDatabase.Delivery, Guid.Empty, async work =>
            count = await work.OneAsync<int>("select count(*)::integer from delivery.clients")
        );
        return count;
    }
}
