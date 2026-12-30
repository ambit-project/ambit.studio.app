using Studio.Seed.Database;

namespace Studio.Seed.Steps;

/// <summary>
/// Copies clients and charges in the same way as the service of billing, which may be doing it at the same moment. Invoices
/// need them now.
/// </summary>
internal sealed class BillingCopiesSeed : ISeedStep
{
    public string Name => "Charges in billing";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var before = await CountAsync(database);
        // Clients first, because a charge needs its client.
        await CopyAsync(
            database,
            SeedDatabase.Crm,
            "select crm_feed.billing_client_changes_waiting()",
            "select * from crm_feed.billing_client_changes_take(1000) order by client_id, version",
            """
            call billing_internal.client_apply(@client_id, @version, @name, @is_active, @tax_id, @address, @country_code,
                                               @email)
            """
        );
        await CopyAsync(
            database,
            SeedDatabase.Delivery,
            "select delivery_feed.charges_waiting()",
            "select * from delivery_feed.charges_take(1000)",
            """
            call billing_internal.charge_apply(@id, @client_id, @service_id, @project_code, @name, @domain_name, @net_price,
                                               @currency_code, @period_from, @period_to, @charged_at)
            """
        );
        return (await CountAsync(database) - before, before);
    }

    private static async Task CopyAsync(SeedDatabase database, string owner, string waiting, string take, string apply)
    {
        while (await CopyPortionAsync(database, owner, waiting, take, apply))
        {
            // What the service has taken and not saved yet, still waits.
            await Task.Delay(100);
        }
    }

    /// <summary>Whether something may still wait.</summary>
    private static async Task<bool> CopyPortionAsync(
        SeedDatabase database,
        string owner,
        string waiting,
        string take,
        string apply
    )
    {
        var waits = false;
        await database.WriteAsync(owner, Guid.Empty, async work =>
        {
            waits = await work.OneAsync<double>(waiting) > 0;
            var rows = await work.AllAsync<dynamic>(take);
            await work.BecomeAsync(SeedDatabase.Billing);
            foreach (var row in rows)
            {
                await work.ExecuteAsync(apply, (object)row);
            }
        });
        return waits;
    }

    private static async Task<int> CountAsync(SeedDatabase database)
    {
        var count = 0;
        await database.WriteAsync(SeedDatabase.Billing, Guid.Empty, async work =>
            count = await work.OneAsync<int>("select count(*)::integer from billing.charges")
        );
        return count;
    }
}
