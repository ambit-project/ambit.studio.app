using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace App.Files;

/// <summary>A small file, read whole into memory.</summary>
public sealed record StoredFile(byte[] Content, string ContentType);

/// <summary>
/// The storage knows nothing about a transaction of the database. Save the file under a new key first, then the row that
/// points at it, and delete the old file after the commit. A failure in between leaves a file that nobody uses, never a row
/// without its file.
/// </summary>
public sealed class FileStore(IAmazonS3 storage, IOptions<FileStoreOptions> options)
{
    private readonly string _bucket = options.Value.Bucket;

    public Task SaveAsync(string key, StoredFile file, CancellationToken cancellationToken) =>
        AskAsync(
            async () =>
            {
                using var content = new MemoryStream(file.Content, writable: false);
                return await storage.PutObjectAsync(
                    new PutObjectRequest
                    {
                        BucketName = _bucket,
                        Key = key,
                        ContentType = file.ContentType,
                        InputStream = content,
                    },
                    cancellationToken
                );
            },
            cancellationToken
        );

    /// <summary>Null when there is no such file.</summary>
    public Task<StoredFile?> FindAsync(string key, CancellationToken cancellationToken) =>
        AskAsync(
            async () =>
            {
                try
                {
                    using var found = await storage.GetObjectAsync(_bucket, key, cancellationToken);
                    using var content = new MemoryStream();
                    await found.ResponseStream.CopyToAsync(content, cancellationToken);
                    return new StoredFile(content.ToArray(), found.Headers.ContentType);
                }
                // A missing bucket is a mistake in the configuration, not a missing file.
                catch (AmazonS3Exception missing) when (missing.ErrorCode == "NoSuchKey")
                {
                    return null;
                }
            },
            cancellationToken
        );

    /// <summary>
    /// For a file that is too big to keep in memory while a slow client reads it. Whoever asks closes it. Null when there is no
    /// such file.
    /// </summary>
    public Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken) =>
        AskAsync(
            async () =>
            {
                try
                {
                    return (await storage.GetObjectAsync(_bucket, key, cancellationToken)).ResponseStream;
                }
                catch (AmazonS3Exception missing) when (missing.ErrorCode == "NoSuchKey")
                {
                    return null;
                }
            },
            cancellationToken
        );

    /// <summary>Deleting a file that is not there is a success.</summary>
    public Task DeleteAsync(string key, CancellationToken cancellationToken) =>
        AskAsync(() => storage.DeleteObjectAsync(_bucket, key, cancellationToken), cancellationToken);

    private static async Task<T> AskAsync<T>(Func<Task<T>> ask, CancellationToken cancellationToken)
    {
        try
        {
            return await ask();
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && IsUnavailable(error))
        {
            throw new FilesUnavailableException(error);
        }
    }

    private static bool IsUnavailable(Exception error) =>
        error switch
        {
            // Without a status there was no answer at all.
            AmazonServiceException refused => refused.StatusCode is 0 or >= HttpStatusCode.InternalServerError,
            AmazonClientException { InnerException: { } cause } => IsUnavailable(cause),
            HttpRequestException or IOException or TimeoutException or OperationCanceledException => true,
            _ => false,
        };
}

/// <summary>The storage did not answer in time or at all. The same request may succeed soon.</summary>
public sealed class FilesUnavailableException(Exception cause)
    : Exception("The storage of files did not answer.", cause);
