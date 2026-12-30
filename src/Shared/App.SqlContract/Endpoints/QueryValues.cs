using System.Globalization;
using App.SqlContract.Problems;
using Microsoft.AspNetCore.Http;

namespace App.SqlContract.Endpoints;

/// <summary>
/// The parameters of the address. Unknown ones are refused, because a filter with a typing mistake would quietly show
/// everything.
/// </summary>
internal sealed class QueryValues
{
    private readonly IQueryCollection _query;

    public QueryValues(IQueryCollection query, IReadOnlySet<string> known)
    {
        _query = query;
        foreach (var (name, values) in query)
        {
            if (!known.Contains(name))
            {
                throw new InvalidRequestException(name, "Unknown parameter.");
            }
            if (values.Count > 1)
            {
                throw new InvalidRequestException(name, "Send it once.");
            }
        }
    }

    public string? this[string name] => _query.TryGetValue(name, out var values) ? values.ToString() : null;

    public int Number(string name, int byDefault, int max)
    {
        if (this[name] is not { Length: > 0 } text)
        {
            return byDefault;
        }
        return
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            && number >= 1
            && number <= max
            ? number
            : throw new InvalidRequestException(name, $"Expected a number from 1 to {max}.");
    }

    public bool Flag(string name) =>
        this[name] switch
        {
            null or "" or "false" => false,
            "true" => true,
            _ => throw new InvalidRequestException(name, "Expected true or false."),
        };
}
