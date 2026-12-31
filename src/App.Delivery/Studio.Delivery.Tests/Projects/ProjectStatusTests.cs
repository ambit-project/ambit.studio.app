namespace Studio.Delivery.Tests.Projects;

public sealed class ProjectStatusTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly string[] Statuses = ["planned", "active", "on_hold", "done", "cancelled"];

    private ProjectPerson _tomek = null!;

    public async ValueTask InitializeAsync() => _tomek = await ProjectPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _tomek.DisposeAsync();

    /// <summary>The way to the status, and everything that is allowed from there.</summary>
    [Theory]
    [InlineData("planned", "", "active cancelled")]
    [InlineData("active", "active", "on_hold done cancelled")]
    [InlineData("on_hold", "active on_hold", "active done cancelled")]
    [InlineData("done", "active done", "")]
    [InlineData("cancelled", "cancelled", "")]
    public async Task OnlySomeWaysAreOpen(string from, string way, string allowed)
    {
        foreach (var to in Statuses.Where(status => status != from))
        {
            var project = await _tomek.AddProjectAsync();
            await _tomek.MoveAsync(project, way.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (allowed.Split(' ').Contains(to))
            {
                await _tomek.MoveAsync(project, to);
                Assert.Equal(to, await _tomek.StatusAsync("projects", project));
            }
            else
            {
                await _tomek.AssertMoveRefusedAsync("U1921", project, to);
                Assert.Equal(from, await _tomek.StatusAsync("projects", project));
            }
        }
    }

    [Fact]
    public async Task AProjectIsNotDoneBeforeItsWork()
    {
        var project = await _tomek.AddProjectAsync();
        var work = await _tomek.AddWorkAsync(project);
        var domain = await _tomek.AddDomainAsync(project, new DateOnly(2027, 5, 1));
        await _tomek.MoveAsync(project, "active");

        await _tomek.AssertMoveRefusedAsync("U1922", project, "done");
        await _tomek.EndAsync("finish", work);
        await _tomek.MoveAsync(project, "done");

        // The client keeps the domain also after the project.
        Assert.Equal("active", await _tomek.StatusAsync("project_services", domain));
        await _tomek.EndAsync("renew", domain);
    }

    [Fact]
    public async Task CancellingAProjectCancelsItsWorkButNotTheDomain()
    {
        var project = await _tomek.AddProjectAsync();
        var work = await _tomek.AddWorkAsync(project);
        var domain = await _tomek.AddDomainAsync(project, new DateOnly(2027, 5, 1));

        await _tomek.MoveAsync(project, "cancelled");

        Assert.Equal("cancelled", await _tomek.StatusAsync("project_services", work));
        Assert.Equal("active", await _tomek.StatusAsync("project_services", domain));
    }

    [Fact]
    public async Task AClosedProjectDoesNotChange()
    {
        var project = await _tomek.AddProjectAsync();
        await _tomek.MoveAsync(project, "active", "done");

        await _tomek.Delivery.AssertCallRefusedAsync(
            "U1923",
            null,
            "delivery_app.project_update",
            new
            {
                id = project,
                name = "Other",
                manager_id = _tomek.Id,
                row_version = await _tomek.VersionAsync("projects", project),
            }
        );
        var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => _tomek.AddWorkAsync(project));
        Assert.Equal("U1923", error.SqlState);
    }

    /// <summary>Without a lock the project would be done with work in it.</summary>
    [Fact]
    public async Task WorkAddedAtTheSameMomentStopsTheEnd()
    {
        await using var ola = await ProjectPerson.StartAsync(database);
        var project = await _tomek.AddProjectAsync();
        await _tomek.MoveAsync(project, "active");

        await using var transaction = await ola.Delivery.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await ola.AddWorkAsync(project);
        var waiting = _tomek.AssertMoveRefusedAsync("U1922", project, "done");
        await database.WaitUntilBlockedAsync(_tomek.Delivery);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await waiting;
    }

    /// <summary>The other way round: the end comes first, and the work waits only to be refused.</summary>
    [Fact]
    public async Task TheEndAtTheSameMomentStopsNewWork()
    {
        await using var ola = await ProjectPerson.StartAsync(database);
        var project = await _tomek.AddProjectAsync();
        await _tomek.MoveAsync(project, "active");

        await using var transaction = await _tomek.Delivery.BeginTransactionAsync(
            TestContext.Current.CancellationToken
        );
        await _tomek.MoveAsync(project, "done");
        var waiting = Assert.ThrowsAsync<Npgsql.PostgresException>(() => ola.AddWorkAsync(project));
        await database.WaitUntilBlockedAsync(ola.Delivery);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);

        Assert.Equal("U1923", (await waiting).SqlState);
    }
}
