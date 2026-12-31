using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace App.SqlContract;

/// <summary>
/// A schema that is an API: every view, function and procedure in it gets an address under <c>/api/{Name}</c>.
/// </summary>
public sealed record SqlContractModule(string Name, string Schema)
{
    public SqlContractModule(string name)
        : this(name, $"{name}_app") { }

    /// <summary>Of its own description. Without it the title of all modules.</summary>
    public string? Title { get; init; }
}

public sealed partial class SqlContractOptions
{
    public IList<SqlContractModule> Modules { get; } = [];

    public string Title { get; set; } = "SQL contract";

    /// <summary>The setting of the transaction in which procedures find who is asking.</summary>
    public string ActorSetting { get; set; } = "app.actor_id";

    /// <summary>Who is asking. By default the identifier of the signed-in person.</summary>
    public Func<HttpContext, string?> Actor { get; set; } =
        context => context.User.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>More settings of the transaction, by name, such as through what the person came. Empty when there is no value.</summary>
    public IDictionary<string, Func<HttpContext, string?>> Settings { get; } =
        new Dictionary<string, Func<HttpContext, string?>>();

    /// <summary>
    /// Whether this request may only read. Then also a procedure runs in a transaction that is read only, and PostgreSQL
    /// refuses the first change.
    /// </summary>
    public Func<HttpContext, bool> IsReadOnly { get; set; } = _ => false;

    public int DefaultPageSize { get; set; } = 50;

    public int MaxPageSize { get; set; } = 200;

    /// <summary>A function has no pages. When it returns more, the answer says so with <c>hasMore</c>.</summary>
    public int MaxFunctionRows { get; set; } = 5000;

    internal void Validate()
    {
        if (Modules.Count == 0)
        {
            throw new InvalidContractException(["There is no module."]);
        }
        List<string> problems =
        [
            .. Modules
                .Where(module => !Identifier().IsMatch(module.Name) || !Identifier().IsMatch(module.Schema))
                .Select(module => $"{module.Name}, {module.Schema}: a name has only a-z, 0-9 and _."),
            .. Modules
                .CountBy(module => module.Name)
                .Where(count => count.Value > 1)
                .Select(count => $"{count.Key}: two modules have this name."),
        ];
        if (problems.Count > 0)
        {
            throw new InvalidContractException(problems);
        }
    }

    [GeneratedRegex("^[a-z][a-z0-9_]*$")]
    private static partial Regex Identifier();
}
