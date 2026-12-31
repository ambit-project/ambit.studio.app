using System.Text.RegularExpressions;

namespace Studio.Database.Tests.Skill;

/// <summary>The skill is read also outside of the repository, so its links to the code are whole addresses.</summary>
public sealed partial class LinksTests
{
    private const string Address = "https://github.com/ambit-project/ambit.studio.app/blob/main/";
    private const string Skill = ".claude/skills/postgres-procedures-views";

    [Theory]
    [InlineData(Skill)]
    [InlineData("docs")]
    [InlineData("db")]
    public void EveryLinkLeadsToAFileAndItsHeading(string folder)
    {
        var files = Directory.GetFiles($"{RepositoryFiles.Root}/{folder}", "*.md", SearchOption.AllDirectories);
        Assert.NotEmpty(files);

        var broken = files.SelectMany(file =>
            Link()
                .Matches(File.ReadAllText(file))
                .Select(link => link.Groups[1].Value)
                .Where(link => !Exists(file, link))
                .Select(link => $"{Path.GetRelativePath(RepositoryFiles.Root, file)}: {link}")
        );
        Assert.Empty(broken);
    }

    /// <summary>A test that a rule promises. Without it nobody would guard the rule.</summary>
    [Fact]
    public void EveryTestNamedInTheRulesExists()
    {
        var code = string.Concat(
            Directory
                .GetFiles($"{RepositoryFiles.Root}/src", "*Tests.cs", SearchOption.AllDirectories)
                .Select(File.ReadAllText)
        );
        var names = NamedTest()
            .Matches(File.ReadAllText($"{RepositoryFiles.Root}/{Skill}/SKILL.md"))
            .Select(name => name.Groups[1].Value)
            .ToList();

        Assert.NotEmpty(names);
        Assert.All(names, name => Assert.Contains($" {name}(", code, StringComparison.Ordinal));
    }

    private static bool Exists(string file, string link)
    {
        var inRepository = link.StartsWith(Address, StringComparison.Ordinal);
        if (!inRepository && link.StartsWith("http", StringComparison.Ordinal))
        {
            return true;
        }
        var parts = (inRepository ? link[Address.Length..] : link).Split('#');
        var path =
            parts[0] == ""
                ? file
                : Path.Combine(inRepository ? RepositoryFiles.Root : Path.GetDirectoryName(file)!, parts[0]);
        return parts.Length == 1
            ? File.Exists(path) || Directory.Exists(path)
            : File.Exists(path)
                && Heading().Matches(File.ReadAllText(path)).Any(heading => Anchor(heading) == parts[1]);
    }

    /// <summary>As GitHub makes it from a heading.</summary>
    private static string Anchor(Match heading) =>
        NotInAnchor().Replace(heading.Groups[1].Value.ToLowerInvariant(), "").Replace(' ', '-');

    [GeneratedRegex(@"\]\(([^)\s]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"\(test:\s+`(\w+)`")]
    private static partial Regex NamedTest();

    [GeneratedRegex(@"^#+ (.+?)\r?$", RegexOptions.Multiline)]
    private static partial Regex Heading();

    [GeneratedRegex(@"[^\w\- ]")]
    private static partial Regex NotInAnchor();
}
