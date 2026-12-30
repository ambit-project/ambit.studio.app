namespace Studio.Gateway.Tests.Support;

/// <summary>Only the gateway, with no services behind it.</summary>
internal sealed class GatewaySite : Site
{
    private readonly ServiceLog _log = new();

    public GatewaySite(TestDatabase database, params (string Name, string Value)[] settings)
        : base(database) => Gateway = Service.Start<Program>(database, replace: _log.Keep, settings: settings);

    protected override Service Gateway { get; }

    /// <summary>Until a line of the log has this text.</summary>
    public async Task WaitForLogAsync(string text)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        while (!_log.Lines.Any(line => line.Contains(text, StringComparison.Ordinal)))
        {
            await Task.Delay(10, limit.Token);
        }
    }

    public override ValueTask DisposeAsync() => Gateway.DisposeAsync();
}
