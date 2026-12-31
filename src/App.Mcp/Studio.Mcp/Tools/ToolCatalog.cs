using System.Security.Cryptography;
using System.Text;
using App.SqlContract;
using Microsoft.Extensions.Options;
using Studio.Mcp.Services;

namespace Studio.Mcp.Tools;

/// <summary>
/// The tools of all services. A service that does not answer only has no tools for the time being, or keeps those from before.
/// </summary>
internal sealed partial class ToolCatalog(
    ServiceClient services,
    IOptions<ServicesOptions> options,
    TimeProvider time,
    ILogger<ToolCatalog> logger
) : IDisposable
{
    /// <summary>So that a service that is down is not asked at every request.</summary>
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(10);

    /// <summary>For a description. Shorter than the gateway waits for a reload, so it still hears who did not answer.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly IReadOnlyList<ServiceModule> _modules = ServiceModule.AllOf(options.Value);
    private readonly SemaphoreSlim _oneAtATime = new(1);
    private volatile IReadOnlyDictionary<string, Loaded> _loaded = new Dictionary<string, Loaded>();
    private DateTimeOffset _nextTry = DateTimeOffset.MinValue;

    public async Task<IEnumerable<ServiceTool>> GetAsync(CancellationToken cancellationToken)
    {
        if (HasAll)
        {
            return All;
        }
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            if (!HasAll && time.GetUtcNow() >= _nextTry)
            {
                await LoadAsync([.. _modules.Where(module => !_loaded.ContainsKey(module.Name))], cancellationToken);
                _nextTry = time.GetUtcNow() + Pause;
            }
            return All;
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    /// <summary>After a change of the API. Returns the names of those that did not answer.</summary>
    public async Task<IReadOnlyList<string>> ReloadAsync(CancellationToken cancellationToken)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            return await LoadAsync(_modules, cancellationToken);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public SqlContractState State
    {
        get
        {
            var texts = _loaded.OrderBy(one => one.Key, StringComparer.Ordinal).Select(one => one.Value.Description);
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Concat(texts)));
            return new SqlContractState(All.Count(), Convert.ToHexStringLower(hash.AsSpan(0, 8)));
        }
    }

    public void Dispose() => _oneAtATime.Dispose();

    private bool HasAll => _loaded.Count == _modules.Count;

    private IEnumerable<ServiceTool> All => _loaded.Values.SelectMany(one => one.Tools);

    private async Task<IReadOnlyList<string>> LoadAsync(
        IReadOnlyList<ServiceModule> modules,
        CancellationToken cancellationToken
    )
    {
        var found = await Task.WhenAll(modules.Select(module => TryLoadAsync(module, cancellationToken)));
        var loaded = new Dictionary<string, Loaded>(_loaded);
        foreach (var (module, one) in modules.Zip(found))
        {
            if (one is not null)
            {
                loaded[module.Name] = one;
            }
        }
        _loaded = loaded;
        return [.. modules.Zip(found).Where(pair => pair.Second is null).Select(pair => pair.First.Name)];
    }

    private async Task<Loaded?> TryLoadAsync(ServiceModule module, CancellationToken cancellationToken)
    {
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(Patience);
            var description = await services.DescribeAsync(module, limit.Token);
            return new Loaded(description, ToolReader.Read(module, description));
        }
        // Whatever it is, the tools of the others work.
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            LogFailed(error, module.Name);
            return null;
        }
    }

    private sealed record Loaded(string Description, IReadOnlyList<ServiceTool> Tools);

    [LoggerMessage(LogLevel.Warning, "The tools of {Module} were not loaded")]
    private partial void LogFailed(Exception error, string module);
}
