using App.Files;
using Dapper;
using Npgsql;
using Studio.Shared.Database;

namespace Studio.Gateway.Features.Marketing;

internal sealed record RequestFile(Guid FileKey, string Name, string ContentType, int Size);

/// <summary>The row in the database and the file in the storage. Who may do what is decided in the database.</summary>
internal sealed partial class RequestFileStore(NpgsqlDataSource db, FileStore files, ILogger<RequestFileStore> logger)
{
    /// <summary>Refuses before anything is read or saved.</summary>
    public Task CheckAsync(Guid actor, Guid request, CancellationToken cancellationToken) =>
        AskAsync<object?>(
            actor,
            "call marketing_internal.request_file_check(@request)",
            new { request },
            cancellationToken
        );

    /// <summary>Returns the id of the file.</summary>
    public async Task<Guid> AddAsync(
        Guid actor,
        Guid request,
        string name,
        StoredFile file,
        CancellationToken cancellationToken
    )
    {
        // The file first, so that a row never points at nothing.
        var key = Guid.CreateVersion7();
        await files.SaveAsync(PathOf(key), file, cancellationToken);
        try
        {
            return await AskAsync<Guid>(
                actor,
                "call marketing_internal.request_file_add(@request, @key, @name, @type, @size, null)",
                new
                {
                    request,
                    key,
                    name,
                    type = file.ContentType,
                    size = file.Content.Length,
                },
                cancellationToken
            );
        }
        catch (PostgresException)
        {
            // Refused, so no row points at it. After any other error nobody knows, and then the file stays.
            await DeleteQuietlyAsync(key);
            throw;
        }
    }

    /// <summary>Null when the request has no such file.</summary>
    public Task<RequestFile?> FindAsync(Guid actor, Guid request, Guid id, CancellationToken cancellationToken) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.QuerySingleOrDefaultAsync<RequestFile>(
                    new CommandDefinition(
                        "select file_key, name, content_type, size from marketing_internal.request_file(@request, @id)",
                        new { request, id },
                        cancellationToken: cancellationToken
                    )
                ),
            cancellationToken
        );

    /// <summary>Null when the storage does not have it.</summary>
    public Task<Stream?> OpenAsync(RequestFile file, CancellationToken cancellationToken) =>
        files.OpenAsync(PathOf(file.FileKey), cancellationToken);

    private Task<T?> AskAsync<T>(Guid actor, string sql, object parameters, CancellationToken cancellationToken) =>
        db.RunAsAsync(
            actor,
            connection =>
                connection.ExecuteScalarAsync<T>(
                    new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)
                ),
            cancellationToken
        );

    /// <summary>The person has to learn why the file was refused, and not that the storage has just stopped answering.</summary>
    private async Task DeleteQuietlyAsync(Guid key)
    {
        try
        {
            await files.DeleteAsync(PathOf(key), CancellationToken.None);
        }
        catch (FilesUnavailableException error)
        {
            LogRefusedFileStays(error, key);
        }
    }

    /// <summary>The worker deletes it from the same place.</summary>
    private static string PathOf(Guid key) => $"marketing/{key}";

    [LoggerMessage(LogLevel.Warning, "The refused file {Key} stays in the storage")]
    private partial void LogRefusedFileStays(Exception error, Guid key);
}
