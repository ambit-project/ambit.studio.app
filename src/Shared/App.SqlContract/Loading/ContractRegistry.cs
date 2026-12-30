using System.Security.Cryptography;
using System.Text;
using App.SqlContract.Catalog;
using App.SqlContract.OpenApi;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Npgsql;

namespace App.SqlContract.Loading;

/// <summary>One state of the contract. It never changes, a reload makes a new one.</summary>
/// <param name="Description">The OpenAPI document.</param>
internal sealed record Contract(bool IsLoaded, IReadOnlyList<ContractObject> Objects, string Description)
{
    /// <summary>The same in every database with the same contract.</summary>
    public string Fingerprint { get; } =
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Description)))[..16];
}

internal sealed partial class ContractRegistry(
    NpgsqlDataSource db,
    IOptions<SqlContractOptions> options,
    ILogger<ContractRegistry> logger
) : IDisposable
{
    private readonly SemaphoreSlim _oneAtATime = new(1);
    private CancellationTokenSource _changes = new();

    public Contract Current { get; private set; } = new(IsLoaded: false, [], "{}");

    /// <summary>Says once that <see cref="Current"/> is different.</summary>
    public IChangeToken Change => new CancellationChangeToken(_changes.Token);

    /// <summary>When it fails, the previous contract stays.</summary>
    public async Task<Contract> ReloadAsync(CancellationToken cancellationToken)
    {
        options.Value.Validate();
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            var modules = options.Value.Modules;
            var raw = await CatalogQuery.ReadAsync(db, modules.Select(module => module.Schema), cancellationToken);
            var objects = ContractBuilder.Build(raw, modules);
            var contract = new Contract(IsLoaded: true, objects, ContractDescription.Write(objects, options.Value));
            Current = contract;
            LogLoaded(objects.Count, contract.Fingerprint);
            using var changed = Interlocked.Exchange(ref _changes, new CancellationTokenSource());
            await changed.CancelAsync();
            return contract;
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public void Dispose()
    {
        _oneAtATime.Dispose();
        _changes.Dispose();
    }

    [LoggerMessage(LogLevel.Information, "The SQL contract has {Count} objects, fingerprint {Fingerprint}")]
    private partial void LogLoaded(int count, string fingerprint);
}
