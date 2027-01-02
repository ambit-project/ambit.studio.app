namespace Studio.Database.Tests;

public sealed class MigrationTests(TestDatabase database)
{
    [Fact]
    public async Task RunningEverythingAgainChangesNothing()
    {
        await using var connection = await database.OpenAsync("postgres");
        var before = await AppliedAsync();
        Assert.NotEmpty(before);

        await database.CreateRolesAsync();
        await database.MigrateAsync();

        Assert.Equal(before, await AppliedAsync());

        Task<List<string>> AppliedAsync() =>
            connection.RowsAsync<string>(
                """
                select concat_ws(' ', id, md5sum, dateexecuted) from public.databasechangelog
                -- Run every time on purpose, see RestoredBackupTests.
                where filename !~ '/rights/' order by orderexecuted
                """
            );
    }
}
