namespace Studio.Database.Tests.Skill;

public sealed class TemplateFilesTests(ShopDatabase shop)
{
    [Fact]
    public async Task RunningTheTemplatesAgainChangesNothing()
    {
        await using var admin = await shop.OpenAsync("postgres");
        var before = await AppliedAsync();
        Assert.NotEmpty(before);

        await shop.CreateRolesAsync();
        await shop.MigrateAsync();

        Assert.Equal(before, await AppliedAsync());

        Task<List<string>> AppliedAsync() =>
            admin.RowsAsync<string>(
                """
                select concat_ws(' ', id, md5sum, dateexecuted) from public.databasechangelog
                -- Run every time on purpose, see RestoredBackupTests.
                where filename !~ '/rights/' order by orderexecuted
                """
            );
    }

    /// <summary>These are copies of what the system uses. A correction in one place has to reach the other.</summary>
    [Theory]
    [InlineData("infrastructure/postgres/roles.sh")]
    [InlineData("db/Dockerfile")]
    [InlineData("db/rights-header.sql")]
    [InlineData("db/changelog/rights/owner.sql")]
    [InlineData("db/changelog/auth/functions/auth_internal.actor_id.sql")]
    [InlineData("db/changelog/auth/functions/auth_internal.require_permission.sql")]
    [InlineData("db/changelog/audit/tables/20261230-01-create-change-log.sql")]
    [InlineData("db/changelog/audit/tables/20261231-06-add-source-of-change.sql")]
    [InlineData("db/changelog/audit/functions/audit.log_change.sql")]
    public void TheSameFileIsInTheTemplates(string path) =>
        Assert.Equal(
            File.ReadAllText($"{RepositoryFiles.Root}/{path}"),
            File.ReadAllText($"{RepositoryFiles.Root}/{ShopDatabase.Folder}/{path}")
        );
}
