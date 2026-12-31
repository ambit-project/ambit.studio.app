namespace Studio.Gateway.Tests.ApiKeys;

/// <summary>The limit of ten keys is common to the whole database, so these tests would disturb each other.</summary>
[CollectionDefinition(Name)]
public sealed class KeysOneByOne
{
    public const string Name = "Keys";
}
