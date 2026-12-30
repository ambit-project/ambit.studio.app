using System.Globalization;

namespace Studio.Delivery.Tests.Services;

[Collection("renewals")]
public sealed class RenewalsTests(TestDatabase database) : IAsyncLifetime
{
    private ProjectPerson _tomek = null!;

    public async ValueTask InitializeAsync() => _tomek = await ProjectPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _tomek.DisposeAsync();

    [Fact]
    public async Task TheListEndsWithTheChosenDayAndStartsWithWhatIsLate()
    {
        var today = await TodayAsync();
        var project = await _tomek.AddProjectAsync();
        foreach (var days in (int[])[61, 60, 0, -5])
        {
            await _tomek.AddDomainAsync(project, today.AddDays(days));
        }
        var ended = await _tomek.AddDomainAsync(project, today);
        await _tomek.EndAsync("finish", ended);

        Assert.Equal(["-5", "0", "60"], await DaysAsync("60"));
        Assert.Equal(["-5", "0"], await DaysAsync("0"));
        // A number from an address can be anything.
        Assert.Equal(4, (await DaysAsync("2147483647")).Count);

        Task<List<string>> DaysAsync(string days) =>
            _tomek.Delivery.RowsAsync(
                $"select days_left::text from delivery_app.renewals({days}) where project_id = '{project}'"
            );
    }

    [Fact]
    public async Task TheDashboardCountsMyProjects()
    {
        var today = await TodayAsync();
        await _tomek.AddProjectAsync(null, ("ends_on", today.AddDays(-1)));
        await _tomek.AddProjectAsync(null, ("ends_on", today));
        await _tomek.MoveAsync(await _tomek.AddProjectAsync(null, ("ends_on", today.AddDays(-1))), "cancelled");

        Assert.Equal(
            "2 1",
            await _tomek.Delivery.OneAsync(
                "select open_projects_count || ' ' || late_projects_count from delivery_app.dashboard()"
            )
        );
    }

    private async Task<DateOnly> TodayAsync() =>
        DateOnly.Parse(
            await _tomek.Delivery.OneAsync("select ((now() at time zone 'Europe/Warsaw')::date)::text"),
            CultureInfo.InvariantCulture
        );
}
