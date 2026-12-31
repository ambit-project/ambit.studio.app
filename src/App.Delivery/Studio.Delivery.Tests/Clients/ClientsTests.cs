namespace Studio.Delivery.Tests.Clients;

public sealed class ClientsTests(TestDatabase database) : IAsyncLifetime
{
    private ProjectPerson _tomek = null!;

    public async ValueTask InitializeAsync() => _tomek = await ProjectPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _tomek.DisposeAsync();

    [Fact]
    public async Task ClientsAreCountedWithAndWithoutProjects()
    {
        var part = Guid.NewGuid().ToString();
        var busy = await _tomek.AddClientAsync($"Oak {part}");
        await _tomek.AddProjectAsync(busy);
        await _tomek.AddProjectAsync(busy);
        await _tomek.AddClientAsync($"Elm {part}");
        await _tomek.AddClientAsync($"Ash {part}");

        Assert.Equal(3, await CountAsync("@sought", new { sought = part.ToUpperInvariant() }));
        Assert.Equal(1, await CountAsync("@part, true", new { part }));
        Assert.Equal(2, await CountAsync("@part, false", new { part }));

        Task<long> CountAsync(string filter, object? arguments = null) =>
            _tomek.Delivery.OneAsync<long>($"select total from delivery_app.clients_count({filter})", arguments);
    }
}
