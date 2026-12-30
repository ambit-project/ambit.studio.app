using App.Files;

namespace Studio.Gateway.Features.Profiles;

/// <summary>Each picture has a new key, and the row in the database says which one is valid.</summary>
internal sealed partial class AvatarFiles(FileStore files, ILogger<AvatarFiles> logger)
{
    public async Task<Guid> SaveAsync(byte[] content, CancellationToken cancellationToken)
    {
        var key = Guid.CreateVersion7();
        await files.SaveAsync(PathOf(key), new StoredFile(content, AvatarPicture.ContentType), cancellationToken);
        return key;
    }

    public Task<StoredFile?> FindAsync(Guid key, CancellationToken cancellationToken) =>
        files.FindAsync(PathOf(key), cancellationToken);

    /// <summary>
    /// After the commit, so it does not fail the request: no row points at the file any more. Not cancelled with the
    /// request, because nothing would delete it later.
    /// </summary>
    public async Task ForgetAsync(Guid? key)
    {
        if (key is not { } old)
        {
            return;
        }
        try
        {
            await files.DeleteAsync(PathOf(old), CancellationToken.None);
        }
        catch (FilesUnavailableException error)
        {
            LogLeft(error, old);
        }
    }

    private static string PathOf(Guid key) => $"avatars/{key}";

    [LoggerMessage(LogLevel.Warning, "The old picture {Key} was not deleted from the storage")]
    private partial void LogLeft(Exception exception, Guid key);
}
