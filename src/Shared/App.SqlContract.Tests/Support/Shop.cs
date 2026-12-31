using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Testcontainers.PostgreSql;

namespace App.SqlContract.Tests.Support;

/// <summary>A database with the shop, and services that make an API of it.</summary>
public sealed class Shop : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.7").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        await RunAsync(await File.ReadAllTextAsync($"{AppContext.BaseDirectory}/Support/shop.sql"));
    }

    public ValueTask DisposeAsync() => _postgres.DisposeAsync();

    /// <summary>As the superuser.</summary>
    public async Task RunAsync(string sql)
    {
        await using var db = NpgsqlDataSource.Create(_postgres.GetConnectionString());
        await using var command = db.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>A service for one schema, which signs in as a role without any rights to the tables.</summary>
    public async Task<ShopService> StartAsync(
        string module = "shop",
        string role = "shop",
        int connections = 10,
        Action<SqlContractOptions>? configure = null,
        Action<WebApplication>? map = null
    )
    {
        var settings = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString())
        {
            Username = role,
            Password = "test",
            MaxPoolSize = connections,
            Timeout = 2,
        };
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(settings.ConnectionString));
        builder.Services.AddAuthentication("header").AddScheme<PersonOptions, PersonFromHeader>("header", null);
        builder.Services.AddAuthorization();
        builder.Services.AddSqlContract(options =>
        {
            options.Modules.Add(new(module));
            configure?.Invoke(options);
        });
        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseAuthentication();
        app.UseAuthorization();
        if (map is null)
        {
            app.MapSqlContract();
        }
        map?.Invoke(app);
        app.MapSqlContractReload("/reload");
        app.MapSqlContractDescription("/openapi.json");
        app.MapHealthChecks("/health");
        await app.StartAsync();
        return new ShopService(app);
    }
}

public sealed class ShopService(WebApplication app) : IAsyncDisposable
{
    public HttpClient Client { get; } = CreateClient(app);

    public ValueTask DisposeAsync() => app.DisposeAsync();

    public async Task<(int Status, JsonElement Body)> GetAsync(string path) =>
        await ReadAsync(await Client.GetAsync(path));

    public async Task<(int Status, JsonElement Body)> PostAsync(string path, object? body) =>
        await ReadAsync(await Client.PostAsJsonAsync(path, body));

    public async Task<(int Status, JsonElement Body)> PostTextAsync(string path, string json) =>
        await ReadAsync(await Client.PostAsync(path, new StringContent(json)));

    /// <summary>Its own code keeps it apart from products of other tests.</summary>
    public async Task<Guid> AddProductAsync(string code, string name = "Pen", decimal price = 1, object? more = null)
    {
        var body = JsonSerializer.SerializeToNode(more ?? new { })!.AsObject();
        (body["code"], body["name"], body["price"]) = (code, name, price);
        var (status, answer) = await PostAsync("/api/shop/product-create", body);
        Assert.Equal(200, status);
        return answer.GetProperty("id").GetGuid();
    }

    /// <summary>The codes on a page of products, in their order.</summary>
    public async Task<string[]> CodesAsync(string query)
    {
        var (status, body) = await GetAsync($"/api/shop/products?{query}");
        Assert.Equal((200, ""), (status, status == 200 ? "" : body.ToString()));
        return [.. body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("code").GetString()!)];
    }

    private static HttpClient CreateClient(WebApplication app)
    {
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add(PersonFromHeader.Header, "anna");
        return client;
    }

    private static async Task<(int, JsonElement)> ReadAsync(HttpResponseMessage answer)
    {
        using (answer)
        {
            var text = await answer.Content.ReadAsStringAsync();
            return ((int)answer.StatusCode, text == "" ? default : JsonElement.Parse(text));
        }
    }
}
