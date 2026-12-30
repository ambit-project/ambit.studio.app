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

        Assert.Equal("3", await CountAsync($"'{part.ToUpperInvariant()}'"));
        Assert.Equal("1", await CountAsync($"'{part}', true"));
        Assert.Equal("2", await CountAsync($"'{part}', false"));

        Task<string> CountAsync(string filter) =>
            _tomek.Delivery.OneAsync($"select total::text from delivery_app.clients_count({filter})");
    }
}
