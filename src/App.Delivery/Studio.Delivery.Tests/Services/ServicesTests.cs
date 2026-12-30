using System.Globalization;

namespace Studio.Delivery.Tests.Services;

[Collection("renewals")]
public sealed class ServicesTests(TestDatabase database) : IAsyncLifetime
{
    private ProjectPerson _tomek = null!;
    private Guid _project;

    public async ValueTask InitializeAsync()
    {
        _tomek = await ProjectPerson.StartAsync(database);
        _project = await _tomek.AddProjectAsync();
    }

    public ValueTask DisposeAsync() => _tomek.DisposeAsync();

    [Theory]
    [InlineData("U1055", "kind", "kind", "car")]
    [InlineData("U1001", "name", "name", "")]
    [InlineData("U1024", "net_price", "net_price", "-1")]
    [InlineData("U1025", "currency_code", "currency_code", "GBP")]
    [InlineData("U1056", "billing", "billing", "weekly")]
    [InlineData("U1053", "billing", "billing", "one_time")]
    [InlineData("U1051", "domain_name", "domain_name", " ")]
    [InlineData("U1051", "domain_name", "domain_name", "https://example.com")]
    [InlineData("U1051", "domain_name", "domain_name", "example")]
    [InlineData("U1051", "renews_on", "renews_on", null)]
    [InlineData("U1054", "domain_name", "kind", "cloud")]
    public async Task AWrongFieldOfADomainIsNamed(string code, string column, string field, string? value)
    {
        var fields = Domain();
        fields[field] = field == "net_price" ? decimal.Parse(value!, CultureInfo.InvariantCulture) : value;

        await _tomek.Delivery.AssertCallRefusedAsync(code, column, "delivery_app.service_add", Arguments(fields));
    }

    [Fact]
    public async Task WorkPaidForOnceIsNeverRenewed()
    {
        var fields = Domain();
        (fields["kind"], fields["billing"], fields["domain_name"]) = ("software", "one_time", null);
        await _tomek.Delivery.AssertCallRefusedAsync(
            "U1052",
            "renews_on",
            "delivery_app.service_add",
            Arguments(fields)
        );

        var work = await _tomek.AddWorkAsync(_project);
        await _tomek.Delivery.AssertCallRefusedAsync(
            "U1052",
            null,
            "delivery_app.service_renew",
            ("id", work),
            ("row_version", await _tomek.VersionAsync("project_services", work))
        );
    }

    [Fact]
    public async Task ADomainIsKeptInSmallLetters()
    {
        var fields = Domain();
        fields["domain_name"] = " Żubr.Example.COM ";
        var id = (await _tomek.Delivery.CallAsync("delivery_app.service_add", Arguments(fields)))["p_id"];

        Assert.Equal(
            "żubr.example.com",
            await _tomek.Delivery.OneAsync($"select domain_name from delivery_app.project_services where id = '{id}'")
        );
    }

    [Theory]
    [InlineData("yearly", "2027-05-01", "2028-05-01")]
    [InlineData("yearly", "2028-02-29", "2029-02-28")]
    [InlineData("monthly", "2027-01-31", "2027-02-28")]
    [InlineData("monthly", "2026-12-15", "2027-01-15")]
    public async Task ARenewalMovesTheDateByOnePeriod(string billing, string from, string to)
    {
        var domain = await _tomek.AddDomainAsync(_project, DateOnly.Parse(from, CultureInfo.InvariantCulture), billing);
        var seen = await _tomek.VersionAsync("project_services", domain);
        (string, object?)[] renewal = [("id", domain), ("row_version", seen)];

        await _tomek.Delivery.CallAsync("delivery_app.service_renew", renewal);
        // A second click does not pay for one more period.
        await _tomek.Delivery.AssertCallRefusedAsync("U1901", null, "delivery_app.service_renew", renewal);

        Assert.Equal(
            to,
            await _tomek.Delivery.OneAsync(
                $"select renews_on::text from delivery_app.project_services where id = '{domain}'"
            )
        );
    }

    [Fact]
    public async Task WhatHasEndedStaysAsItWas()
    {
        var work = await _tomek.AddWorkAsync(_project);
        await _tomek.EndAsync("cancel", work);

        foreach (var verb in (string[])["finish", "cancel", "renew"])
        {
            var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => _tomek.EndAsync(verb, work));
            Assert.Equal("U1924", error.SqlState);
        }
    }

    [Fact]
    public async Task InAClosedProjectADomainChangesButNotIntoNewWork()
    {
        var domain = await _tomek.AddDomainAsync(_project, new DateOnly(2027, 5, 1));
        await _tomek.MoveAsync(_project, "cancelled");

        await _tomek.Delivery.CallAsync("delivery_app.service_update", await ChangeAsync("domain", "yearly"));
        await _tomek.Delivery.AssertCallRefusedAsync(
            "U1923",
            null,
            "delivery_app.service_update",
            await ChangeAsync("software", "one_time")
        );

        async Task<(string, object?)[]> ChangeAsync(string kind, string billing) =>
            [
                ("id", domain),
                ("kind", kind),
                ("name", "Changed"),
                ("net_price", 60m),
                ("currency_code", "EUR"),
                ("billing", billing),
                ("row_version", await _tomek.VersionAsync("project_services", domain)),
                ("domain_name", kind == "domain" ? "example.org" : null),
                ("renews_on", kind == "domain" ? new DateOnly(2027, 6, 1) : null),
            ];
    }

    private static Dictionary<string, object?> Domain() =>
        new()
        {
            ["kind"] = "domain",
            ["name"] = "Domain",
            ["net_price"] = 50m,
            ["currency_code"] = "PLN",
            ["billing"] = "yearly",
            ["domain_name"] = "example.com",
            ["renews_on"] = new DateOnly(2027, 5, 1),
        };

    private (string, object?)[] Arguments(Dictionary<string, object?> fields) =>
        [("project_id", _project), ("id", null), .. fields.Select(field => (field.Key, field.Value))];
}
