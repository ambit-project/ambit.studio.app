namespace Studio.Gateway.Tests.Support;

/// <summary>Only the gateway, with no services behind it.</summary>
internal sealed class GatewaySite(TestDatabase database, params (string Name, string Value)[] settings) : Site(database)
{
    protected override Service Gateway { get; } = Service.Start<Program>(database, settings: settings);

    public override ValueTask DisposeAsync() => Gateway.DisposeAsync();
}
