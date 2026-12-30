namespace App.SqlContract.Problems;

/// <summary>A request refused before it gets to the database.</summary>
/// <param name="fieldName">In JSON or in the address, or nothing when it concerns the whole request.</param>
internal sealed class InvalidRequestException(string? fieldName, string message) : Exception(message)
{
    public string? FieldName => fieldName;
}
