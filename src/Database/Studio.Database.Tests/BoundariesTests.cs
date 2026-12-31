using System.Text.RegularExpressions;

namespace Studio.Database.Tests;

/// <summary>
/// All areas have one owner, so the database lets each of them into the tables of another. These tests do not. They read the
/// files, because a procedure is checked by PostgreSQL only when it runs.
/// </summary>
public sealed partial class BoundariesTests
{
    private static readonly string[] Areas = ["audit", "auth", "billing", "crm", "delivery", "jobs", "marketing"];

    [Fact]
    public void AnAreaUsesOnlyItsOwnTables()
    {
        var files = SqlFiles().ToList();
        // Otherwise a moved folder would leave nothing to check.
        Assert.All(Areas, area => Assert.Contains(files, file => file.Area == area));

        Assert.Empty(files.SelectMany(file => ForeignNames(file.Area, file.Path, file.Sql)));
    }

    [Theory]
    [InlineData("crm", "views", "select 1 from delivery.projects", "delivery.projects")]
    [InlineData("crm", "views", "select 1 from delivery_app.projects", "delivery_app.projects")]
    [InlineData("crm", "procedures", "insert into audit.change_log values (1)", "audit.change_log")]
    [InlineData("crm", "views", "select 1 from auth.users", "auth.users")]
    [InlineData("crm", "views", "select 1 from audit.change_log -- not delivery.projects", null)]
    [InlineData("crm", "views", "select 1 from crm.leads /* billing.invoices */ join auth_internal.people", null)]
    [InlineData("crm", "procedures", "perform auth_internal.require_permission('billing.view')", null)]
    [InlineData("crm", "procedures", "perform jobs.task_enqueue('offer_pdf', p_id)", null)]
    [InlineData("crm", "procedures", "update jobs.tasks set attempts = 0", "jobs.tasks")]
    [InlineData("marketing", "views", "select 1 from crm.companies", "crm.companies")]
    [InlineData("marketing", "views", "select 1 from marketing.requests join auth_internal.people", null)]
    [InlineData("crm", "views", "select 1 from marketing.requests", "marketing.requests")]
    [InlineData("crm", "procedures", "call presales_app.prospect_take()", null)]
    [InlineData("marketing", "views", "select 1 from presales_app.prospects", "presales_app.prospects")]
    [InlineData("crm", "procedures", "call marketing_app.request_create()", "marketing_app.request_create")]
    [InlineData("crm", "triggers", "create trigger t execute function audit.log_change('id')", null)]
    public void WhatIsForeignIsFound(string area, string folder, string sql, string? found) =>
        Assert.Equal(found is null ? [] : [$"x: {found}"], ForeignNames(area, "x", WithoutTexts(sql), folder));

    /// <summary>SQL put together from texts could not be checked here.</summary>
    [Fact]
    public void NoRoutineRunsSqlMadeOfTexts() =>
        Assert.Empty(SqlFiles().Where(file => DynamicSql().IsMatch(file.Sql)).Select(file => file.Path));

    [Theory]
    [InlineData("App.Gateway", "auth_internal", "marketing_internal")]
    [InlineData("Shared/Studio.Shared", "auth_internal")]
    [InlineData("App.Crm", "crm_app", "crm_internal", "presales_app")]
    [InlineData("App.Delivery", "delivery_app", "delivery_internal", "crm_feed")]
    [InlineData("App.Billing", "billing_app", "billing_internal", "crm_feed", "delivery_feed")]
    // The worker reads what to draw, and says that it is done.
    [InlineData("App.Jobs", "jobs_app", "jobs_internal", "crm_internal")]
    public void AServiceNamesOnlyItsSchemas(string folder, params string[] schemas)
    {
        var files = Directory
            .EnumerateFiles($"{RepositoryFiles.Root}/src/{folder}", "*.cs", SearchOption.AllDirectories)
            .Where(path =>
                !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains(".Tests/", StringComparison.Ordinal)
            )
            .ToList();
        Assert.NotEmpty(files);

        Assert.Empty(
            files.SelectMany(path =>
                Schema()
                    .Matches(CSharpComment().Replace(File.ReadAllText(path), ""))
                    .Select(match => match.Value)
                    .Except(schemas)
                    .Select(name => $"{Path.GetFileName(path)}: {name}")
            )
        );
    }

    private static IEnumerable<string> ForeignNames(string area, string path, string sql, string? folder = null) =>
        ObjectName()
            .Matches(sql)
            .Where(match =>
                // The second door to the CRM belongs to it, though it has another name.
                (match.Groups["area"].Value is "presales" ? "crm" : match.Groups["area"].Value) != area
                && match.Groups["schema"].Value != "auth_internal"
                && match.Value != "audit.log_change"
                // How another area orders work in the background, in its own transaction, and learns that it was given up.
                && match.Value is not ("jobs.task_enqueue" or "jobs.task_error")
                // The history of its own rows. Its view joins the table, so row-level security hides the rest.
                && !(
                    match.Value == "audit.change_log"
                    && (folder == "views" || path.Contains("/views/", StringComparison.Ordinal))
                )
            )
            .Select(match => $"{path}: {match.Value}");

    private static IEnumerable<(string Area, string Path, string Sql)> SqlFiles()
    {
        var root = $"{RepositoryFiles.Root}/db/changelog";
        return Areas.SelectMany(area =>
            Directory
                .EnumerateFiles($"{root}/{area}", "*.sql", SearchOption.AllDirectories)
                .Select(path => (area, Path.GetRelativePath(root, path), WithoutTexts(File.ReadAllText(path))))
        );
    }

    /// <summary>Names in comments mean nothing, and texts have names of permissions, e.g. crm.view.</summary>
    private static string WithoutTexts(string sql) => CommentsAndTexts().Replace(sql, " ");

    // One expression for all, because a comment may have an apostrophe, and a text may have two dashes.
    [GeneratedRegex(@"--[^\n]*|/\*.*?\*/|'(?:[^']|'')*'", RegexOptions.Singleline)]
    private static partial Regex CommentsAndTexts();

    [GeneratedRegex(
        @"\b(?<schema>(?<area>audit|auth|billing|crm|delivery|jobs|marketing|presales)(?:_app|_feed|_internal)?)\.[a-z_]+"
    )]
    private static partial Regex ObjectName();

    /// <summary>Tables are not looked for, because the role of the services has no right to them anyway.</summary>
    [GeneratedRegex(@"\b(?:audit|auth|billing|crm|delivery|jobs|marketing|presales)_(?:app|feed|internal)\b")]
    private static partial Regex Schema();

    [GeneratedRegex(@"//[^\n]*")]
    private static partial Regex CSharpComment();

    [GeneratedRegex(@"\bexecute\s+(?!function\b|on\b|procedure\b)", RegexOptions.IgnoreCase)]
    private static partial Regex DynamicSql();
}
