namespace App.SqlContract;

/// <summary>The schema cannot be an API as it is. Says everything that is wrong at once.</summary>
public sealed class InvalidContractException(IReadOnlyList<string> problems)
    : Exception($"The SQL contract is not valid:\n{string.Join('\n', problems)}");
