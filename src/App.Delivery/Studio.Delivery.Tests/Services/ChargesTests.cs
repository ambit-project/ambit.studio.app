using Npgsql;

namespace Studio.Delivery.Tests.Services;

/// <summary>Renewing all monthly services also touches those of other tests, so these classes do not run at once.</summary>
[Collection("renewals")]
public sealed class ChargesTests(TestDatabase database) : IAsyncLifetime
{
    private ProjectPerson _tomek = null!;
    private Guid _project;

    public async ValueTask InitializeAsync()
    {
        _tomek = await ProjectPerson.StartAsync(database);
        _project = await _tomek.AddProjectAsync();
    }

    public ValueTask DisposeAsync() => _tomek.DisposeAsync();

    [Fact]
    public async Task WorkIsChargedWhenItIsFinishedAndNotWhenItIsCancelled()
    {
        var finished = await _tomek.AddWorkAsync(_project);
        var cancelled = await _tomek.AddWorkAsync(_project);
        await _tomek.AddWorkAsync(_project);
        Assert.Empty(await _tomek.ChargesAsync(_project));

        await _tomek.EndAsync("finish", finished);
        await _tomek.EndAsync("cancel", cancelled);
        await _tomek.MoveAsync(_project, "cancelled");

        Assert.Equal(["Pages 1000 PLN"], await _tomek.ChargesAsync(_project));
    }

    [Fact]
    public async Task EachPeriodBeginsWhereTheLastOneEnded()
    {
        var domain = await _tomek.AddDomainAsync(_project, new DateOnly(2028, 2, 29));
        await _tomek.EndAsync("renew", domain);
        await _tomek.EndAsync("renew", domain);
        // It was paid for when it was renewed.
        await _tomek.EndAsync("finish", domain);

        Assert.Equal(
            [
                "Domain 50 PLN 2027-02-28 2028-02-29",
                "Domain 50 PLN 2028-02-29 2029-02-28",
                "Domain 50 PLN 2029-02-28 2030-02-28",
            ],
            await _tomek.ChargesAsync(_project)
        );
    }

    [Fact]
    public async Task AChargeKeepsTheNameAndThePriceOfItsDay()
    {
        var hosting = await AddHostingAsync(new DateOnly(2028, 5, 1));
        await UpdateAsync(hosting, "Bigger hosting", 80m, new DateOnly(2028, 5, 1));
        await _tomek.EndAsync("renew", hosting);

        Assert.Equal(
            ["Hosting 30 PLN 2028-04-01 2028-05-01", "Bigger hosting 80 PLN 2028-05-01 2028-06-01"],
            await _tomek.ChargesAsync(_project)
        );
    }

    [Fact]
    public async Task WhatIsPaidForElsewhereOrFreeIsNotCharged()
    {
        var paid = await AddHostingAsync(new DateOnly(2028, 5, 1), new() { ["charge_first_period"] = false });
        var free = await _tomek.AddServiceAsync(
            _project,
            new()
            {
                ["kind"] = "software",
                ["name"] = "Gift",
                ["net_price"] = 0m,
                ["billing"] = "one_time",
            }
        );
        await _tomek.EndAsync("finish", free);
        Assert.Empty(await _tomek.ChargesAsync(_project));

        await _tomek.EndAsync("renew", paid);
        Assert.Equal(["Hosting 30 PLN 2028-05-01 2028-06-01"], await _tomek.ChargesAsync(_project));
    }

    /// <summary>Without the day nobody would be asked to renew it, and nobody would pay.</summary>
    [Fact]
    public async Task WhatIsPaidForEachMonthNeedsADay() =>
        await _tomek.Delivery.AssertCallRefusedAsync(
            "U1051",
            "renews_on",
            "delivery_app.service_add",
            new
            {
                project_id = _project,
                kind = "it_service",
                name = "Help desk",
                net_price = 100m,
                billing = "monthly",
            },
            "id"
        );

    [Fact]
    public async Task ADayMovedBackDoesNotChargeTheSameTimeAgain()
    {
        var today = await TodayAsync();
        var hosting = await AddHostingAsync(today);
        await UpdateAsync(hosting, "Hosting", 30m, today.AddDays(-3));

        var error = await Assert.ThrowsAsync<PostgresException>(() => _tomek.EndAsync("renew", hosting));
        Assert.Equal("U1925", error.SqlState);

        // It does not stop the others.
        var other = await AddHostingAsync(today);
        await RenewMonthlyAsync();
        Assert.Equal(today.AddDays(-3), await PaidUntilAsync(hosting));
        Assert.Equal(today.AddMonths(1), await PaidUntilAsync(other));
        Assert.Equal(3, (await _tomek.ChargesAsync(_project)).Count);
    }

    [Fact]
    public async Task AllMonthlyServicesOfThisMonthAreRenewedAtOnce()
    {
        var today = await TodayAsync();
        var lastDay = new DateOnly(today.Year, today.Month, 1).AddMonths(1).AddDays(-1);
        var last = await AddHostingAsync(lastDay);
        var late = await AddHostingAsync(today.AddMonths(-3));
        var next = await AddHostingAsync(lastDay.AddDays(1));
        var ended = await AddHostingAsync(today);
        await _tomek.EndAsync("cancel", ended);
        var yearly = await _tomek.AddDomainAsync(_project, today);
        var charged = (await _tomek.ChargesAsync(_project)).Count;

        Assert.True(await RenewMonthlyAsync() >= 2);

        Assert.Equal(lastDay.AddMonths(1), await PaidUntilAsync(last));
        // One month, and not all that are missing.
        Assert.Equal(today.AddMonths(-3).AddMonths(1), await PaidUntilAsync(late));
        Assert.Equal(lastDay.AddDays(1), await PaidUntilAsync(next));
        Assert.Equal(today, await PaidUntilAsync(ended));
        Assert.Equal(today, await PaidUntilAsync(yearly));
        Assert.Equal(charged + 2, (await _tomek.ChargesAsync(_project)).Count);
    }

    /// <summary>One person renews a service, and another all of them at the same moment.</summary>
    [Fact]
    public async Task ARenewalAtTheSameMomentIsChargedOnce()
    {
        await using var ola = await ProjectPerson.StartAsync(database);
        var today = await TodayAsync();
        var hosting = await AddHostingAsync(today);

        await using var transaction = await _tomek.Delivery.BeginTransactionAsync(
            TestContext.Current.CancellationToken
        );
        await _tomek.EndAsync("renew", hosting);
        var waiting = RenewMonthlyAsync(ola);
        await database.WaitUntilBlockedAsync(ola.Delivery);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await waiting;

        Assert.Equal(today.AddMonths(1), await PaidUntilAsync(hosting));
        Assert.Equal(2, (await _tomek.ChargesAsync(_project)).Count);
    }

    /// <summary>The last guard, for a mistake in a procedure.</summary>
    [Fact]
    public async Task TheTableItselfRefusesASecondCharge()
    {
        var hosting = await AddHostingAsync(new DateOnly(2028, 5, 1));
        var work = await _tomek.AddWorkAsync(_project);
        await _tomek.EndAsync("finish", work);
        await using var admin = await database.OpenAsync("postgres");

        await RefusedAsync("23P01", hosting, "[2028-04-30,2028-05-30)");
        await RefusedAsync("23505", work, null);

        Task RefusedAsync(string code, Guid service, string? period) =>
            admin.AssertRefusedAsync(
                code,
                """
                insert into delivery.charges (service_id, name, net_price, currency_code, period)
                values (@service, 'Again', 1, 'PLN', @period::daterange)
                """,
                new { service, period }
            );
    }

    private Task<Guid> AddHostingAsync(DateOnly renewsOn, Dictionary<string, object?>? more = null) =>
        _tomek.AddServiceAsync(
            _project,
            new Dictionary<string, object?>(more ?? [])
            {
                ["kind"] = "cloud",
                ["name"] = "Hosting",
                ["net_price"] = 30m,
                ["billing"] = "monthly",
                ["renews_on"] = renewsOn,
            }
        );

    private async Task UpdateAsync(Guid hosting, string name, decimal price, DateOnly renewsOn) =>
        await _tomek.Delivery.ChangeAsync(
            "delivery_app.service_update",
            new
            {
                id = hosting,
                kind = "cloud",
                name,
                net_price = price,
                currency_code = "PLN",
                billing = "monthly",
                row_version = await _tomek.VersionAsync("project_services", hosting),
                renews_on = renewsOn,
            }
        );

    private async Task<int> RenewMonthlyAsync(ProjectPerson? person = null)
    {
        var answer = await (person ?? _tomek).Delivery.CallAsync(
            "delivery_app.services_renew_monthly",
            new { },
            "renewed_count"
        );
        return answer.Get<int>("renewed_count");
    }

    private Task<DateOnly> PaidUntilAsync(Guid service) =>
        _tomek.Delivery.OneAsync<DateOnly>(
            "select renews_on from delivery_app.project_services where id = @service",
            new { service }
        );

    private Task<DateOnly> TodayAsync() =>
        _tomek.Delivery.OneAsync<DateOnly>("select (now() at time zone 'Europe/Warsaw')::date");
}
