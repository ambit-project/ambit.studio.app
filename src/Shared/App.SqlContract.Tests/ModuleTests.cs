using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;

namespace App.SqlContract.Tests;

/// <summary>Several modules in one host, each with its own conditions.</summary>
public sealed class ModuleTests(Shop shop)
{
    [Fact]
    public async Task EachModuleHasItsOwnConditionsAndDescription()
    {
        await shop.RunAsync(
            """
            create schema if not exists office_app authorization shop_owner;
            grant usage on schema office_app to shop;
            set role shop_owner;
            create or replace view office_app.desks as select 1 as number;
            grant select on office_app.desks to shop;
            reset role
            """
        );
        await using var service = await shop.StartAsync(
            configure: options => options.Modules.Add(new("office") { Title = "The office" }),
            map: app =>
            {
                app.MapSqlContract("shop").RequireAuthorization();
                app.MapSqlContract("office")
                    .RequireAuthorization(policy => policy.RequireClaim(ClaimTypes.NameIdentifier, "ewa"));
                app.MapSqlContractDescription("/office.json", "office");
            }
        );

        // Anna.
        Assert.Equal(200, (await service.GetAsync("/api/shop/products")).Status);
        Assert.Equal(403, (await service.GetAsync("/api/office/desks")).Status);
        Assert.Equal(403, (await service.GetAsync("/api/office/unknown")).Status);
        var description = (await service.GetAsync("/office.json")).Body;
        Assert.Equal("The office", description.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal(
            ["/api/office/desks"],
            description.GetProperty("paths").EnumerateObject().Select(path => path.Name)
        );

        service.Client.DefaultRequestHeaders.Clear();
        service.Client.DefaultRequestHeaders.Add(PersonFromHeader.Header, "ewa");
        Assert.Equal(200, (await service.GetAsync("/api/office/desks")).Status);
        Assert.Equal(404, (await service.GetAsync("/api/office/unknown")).Status);
    }

    [Fact]
    public async Task AModuleThatIsNotMappedHasNoAddresses()
    {
        await using var service = await shop.StartAsync(map: _ => { });
        Assert.Equal(404, (await service.GetAsync("/api/shop/products")).Status);
    }

    [Fact]
    public async Task AMisspelledModuleStopsTheStart()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            shop.StartAsync(map: app => app.MapSqlContract("shpo"))
        );
        Assert.Contains("shpo", error.Message, StringComparison.Ordinal);
    }

    /// <summary>Entries of one moment have only a number to tell them apart.</summary>
    [Fact]
    public async Task PagesOfAListWithANumberDoNotOverlap()
    {
        await shop.RunAsync(
            """
            create schema if not exists log_app authorization shop_owner;
            grant usage on schema log_app to shop;
            set role shop_owner;
            create or replace view log_app.entries as
            select g::bigint as id, timestamptz '2026-12-31 12:00+00' as written_at from generate_series(1, 30) g order by random();
            grant select on log_app.entries to shop;
            reset role
            """
        );
        await using var service = await shop.StartAsync("log");

        List<long> found = [];
        for (var page = 1; page <= 3; page++)
        {
            var (_, body) = await service.GetAsync(
                $"/api/log/entries?sort=writtenAt&desc=true&pageSize=10&page={page}"
            );
            found.AddRange(body.GetProperty("items").EnumerateArray().Select(Id));
        }
        Assert.Equal(Enumerable.Range(1, 30).Select(id => (long)id).Reverse(), found);

        static long Id(JsonElement item) => item.GetProperty("id").GetInt64();
    }
}
