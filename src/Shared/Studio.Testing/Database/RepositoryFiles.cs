namespace Studio.Testing.Database;

/// <summary>The files of the repository, for tests that use or compare them.</summary>
public static class RepositoryFiles
{
    public static string Root { get; } = Find();

    private static string Find()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists($"{directory.FullName}/Studio.slnx"))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new InvalidOperationException("Run the tests inside the repository.");
    }
}
