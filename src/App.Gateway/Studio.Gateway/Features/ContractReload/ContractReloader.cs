using App.SqlContract;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Studio.Gateway.Proxy;

namespace Studio.Gateway.Features.ContractReload;

/// <param name="Name">Of the program: the gateway or a service.</param>
/// <param name="Error">What is wrong with the contract. The previous one still works then.</param>
internal sealed record ReloadResult(string Name, bool Succeeded, int? Objects, string? Fingerprint, string? Error);

/// <summary>Tells the gateway and all services to read the catalog again. One that fails does not stop the others.</summary>
internal sealed partial class ContractReloader(
    IServiceProvider gateway,
    IHttpClientFactory clients,
    IOptions<ServicesOptions> services,
    ILogger<ContractReloader> logger
) : IDisposable
{
    public const string Client = "contract-reload";

    /// <summary>For each program. Reading the catalog takes well below a second.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly SemaphoreSlim _oneAtATime = new(1);

    /// <summary>Null when another one is running. A program that goes away does not stop it halfway.</summary>
    public async Task<IReadOnlyList<ReloadResult>?> TryReloadAsync()
    {
        if (!await _oneAtATime.WaitAsync(TimeSpan.Zero))
        {
            return null;
        }
        try
        {
            var results = await Task.WhenAll([
                TryAsync("gateway", ReloadGatewayAsync),
                .. services.Value.All.Select(service =>
                    TryAsync(service.Name, () => ReloadServiceAsync(service.Name, service.Address))
                ),
            ]);
            // After the others, because it makes its tools from what they have just loaded.
            return [.. results, await TryAsync("mcp", () => ReloadServiceAsync("mcp", services.Value.Mcp))];
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public void Dispose() => _oneAtATime.Dispose();

    /// <summary>The answer never says where a service is or what broke inside. That is in the log.</summary>
    private async Task<ReloadResult> TryAsync(string name, Func<Task<ReloadResult>> reload)
    {
        try
        {
            return await reload();
        }
        catch (InvalidContractException error)
        {
            return Failed(name, error.Message);
        }
        // Whatever it is, the others have to be reloaded and the program has to hear about all of them.
        catch (Exception error)
        {
            LogFailed(error, name);
            return Failed(name, "It did not answer as it should. Its log says more.");
        }
    }

    private async Task<ReloadResult> ReloadGatewayAsync()
    {
        using var limit = new CancellationTokenSource(Patience);
        return Loaded("gateway", await gateway.ReloadSqlContractAsync(limit.Token));
    }

    private async Task<ReloadResult> ReloadServiceAsync(string name, string address)
    {
        using var client = clients.CreateClient(Client);
        using var answer = await client.PostAsync(new Uri(new Uri(address), "/internal/sql-contract/reload"), null);
        // This is how a service says that its contract is wrong. Other errors come without a detail.
        if (
            answer.StatusCode == System.Net.HttpStatusCode.InternalServerError
            && await answer.Content.ReadFromJsonAsync<ProblemDetails>() is { Detail: { } detail }
        )
        {
            return Failed(name, detail);
        }
        answer.EnsureSuccessStatusCode();
        return Loaded(name, (await answer.Content.ReadFromJsonAsync<SqlContractState>())!);
    }

    private static ReloadResult Loaded(string name, SqlContractState state) =>
        new(name, Succeeded: true, state.Count, state.Fingerprint, Error: null);

    private static ReloadResult Failed(string name, string error) =>
        new(name, Succeeded: false, Objects: null, Fingerprint: null, error);

    [LoggerMessage(LogLevel.Warning, "The SQL contract of {Name} was not loaded again")]
    private partial void LogFailed(Exception error, string name);
}
