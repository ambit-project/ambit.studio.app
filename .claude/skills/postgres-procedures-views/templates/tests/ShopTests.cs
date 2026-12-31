using Npgsql;

namespace Studio.Database.Tests.Skill;

/// <summary>The template of the skill: an order from a table to a view, with every refusal.</summary>
public sealed class ShopTests(ShopDatabase database)
{
    [Fact]
    public async Task AnOrderIsShippedOnceAndTheHistoryKeepsIt()
    {
        await using var anna = await StartAsync("shop.manage");
        var order = await CreateAsync(anna);
        var version = await VersionAsync(anna, order);

        var current = await anna.ChangeAsync("shop_app.order_ship", new { id = order, row_version = version });

        Assert.Equal(
            "Oak shipped",
            await anna.OneAsync<string>(
                "select customer_name || ' ' || status from shop_app.orders where id = @order",
                new { order }
            )
        );
        Assert.Equal(await VersionAsync(anna, order), current);
        await anna.AssertCallRefusedAsync(
            "U1901",
            null,
            "shop_app.order_ship",
            new { id = order, row_version = version }
        );
        await anna.AssertCallRefusedAsync(
            "U1910",
            null,
            "shop_app.order_ship",
            new { id = order, row_version = current }
        );

        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            ["{} > new", "new > shipped"],
            await admin.RowsAsync<string>(
                """
                select coalesce(before ->> 'status', before::text) || ' > ' || (after ->> 'status')
                from audit.change_log where row_id = @order order by id
                """,
                new { order }
            )
        );
    }

    [Theory]
    [InlineData("customer_name", " ", "U1001")]
    [InlineData("net_price", 0, "U1002")]
    [InlineData("currency_code", "GBP", "U1003")]
    public async Task AWrongValueIsRefusedWithItsField(string field, object value, string code)
    {
        await using var anna = await StartAsync("shop.manage");
        var arguments = new Dictionary<string, object?>
        {
            ["customer_name"] = "Oak",
            ["net_price"] = 10m,

            ["currency_code"] = "PLN",
            [field] = value,
        };

        await anna.AssertCallRefusedAsync(code, field, "shop_app.order_create", arguments, "id");
    }

    [Fact]
    public async Task AnOrderOfSomebodyElseDoesNotExist()
    {
        await using var anna = await StartAsync("shop.manage");
        await using var piotr = await StartAsync("shop.manage");
        await using var ewa = await StartAsync("shop.manage", "shop.all");
        var order = await CreateAsync(anna);
        var version = await VersionAsync(anna, order);

        Assert.Empty(await piotr.RowsAsync<Guid>("select id from shop_app.orders where id = @order", new { order }));
        await piotr.AssertCallRefusedAsync(
            "U1401",
            null,
            "shop_app.order_ship",
            new { id = order, row_version = version }
        );
        Assert.Equal(version, await VersionAsync(ewa, order));
    }

    [Fact]
    public async Task WithoutThePermissionNothingIsWritten()
    {
        await using var guest = await StartAsync("shop.all");
        await guest.AssertRefusedAsync("U1300", "call shop_app.order_create('Oak', 10, null)");
        await guest.AssertRefusedAsync("U1300", "call shop_app.order_ship(uuidv7(), 1)");
        // The service has no right to the table itself.
        await guest.AssertRefusedAsync("42501", "select from shop.orders");
    }

    /// <summary>A connection of the service, which acts for a new person.</summary>
    private async Task<NpgsqlConnection> StartAsync(params string[] permissions)
    {
        var person = Guid.CreateVersion7();
        await using var admin = await database.OpenAsync("postgres");
        foreach (var permission in permissions)
        {
            await admin.ExecuteAsync(
                "insert into auth.user_permissions values (@person, @permission)",
                new { person, permission }
            );
        }
        var service = await database.OpenAsync("app");
        await service.ActAsAsync(person);
        return service;
    }

    private static Task<Guid> CreateAsync(NpgsqlConnection person) =>
        person.CreateAsync("shop_app.order_create", new { customer_name = "Oak", net_price = 10m });

    private static Task<long> VersionAsync(NpgsqlConnection person, Guid order) =>
        person.OneAsync<long>("select row_version from shop_app.orders where id = @order", new { order });
}
