namespace Studio.Database.Tests.Skill;

/// <summary>A database made only from the templates of the skill, as somebody who has copied them would have.</summary>
public sealed class ShopDatabase() : TestDatabase($"{RepositoryFiles.Root}/{Folder}", "-shop")
{
    public const string Folder = ".claude/skills/postgres-procedures-views/templates";
}
