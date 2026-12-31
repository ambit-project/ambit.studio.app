namespace App.SqlContract;

/// <summary>What was loaded from the catalog.</summary>
/// <param name="Count">Of views, functions and procedures.</param>
/// <param name="Fingerprint">The same in every database with the same contract.</param>
public sealed record SqlContractState(int Count, string Fingerprint);
