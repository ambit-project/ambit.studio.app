using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Xunit;

namespace App.Files.Testing;

/// <summary>One RustFS for all tests of a project, with the bucket made by the same script as everywhere else.</summary>
public sealed class TestStorage : IAsyncLifetime
{
    private const string Bucket = "tests";
    private const string AccessKey = "tests";
    private const string SecretKey = "tests-secret";
    private const string Script = "create-bucket.sh";

    private readonly IContainer _rustfs = new ContainerBuilder("rustfs/rustfs:1.1.0")
        .WithEnvironment("RUSTFS_ACCESS_KEY", AccessKey)
        .WithEnvironment("RUSTFS_SECRET_KEY", SecretKey)
        .WithPortBinding(9000, assignRandomHostPort: true)
        .WithResourceMapping(FilePath.Of(FindScript()), DirectoryPath.Of("/"))
        .WithWaitStrategy(
            Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(9000).ForPath("/health/ready"))
        )
        .Build();

    public string Url => $"http://{_rustfs.Hostname}:{_rustfs.GetMappedPublicPort(9000)}";

    /// <summary>For the configuration of the program.</summary>
    public (string Name, string Value)[] Settings =>
        [
            ("FILES_URL", Url),
            ("FILES_BUCKET", Bucket),
            ("FILES_ACCESS_KEY", AccessKey),
            ("FILES_SECRET_KEY", SecretKey),
        ];

    public async ValueTask InitializeAsync()
    {
        await _rustfs.StartAsync();
        await CreateBucketAsync(Bucket);
    }

    public ValueTask DisposeAsync() => _rustfs.DisposeAsync();

    /// <summary>Safe to run again.</summary>
    public async Task CreateBucketAsync(string name)
    {
        var result = await _rustfs.ExecAsync([
            "env",
            "FILES_URL=http://127.0.0.1:9000",
            $"FILES_BUCKET={name}",
            $"FILES_ACCESS_KEY={AccessKey}",
            $"FILES_SECRET_KEY={SecretKey}",
            "sh",
            $"/{Script}",
        ]);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Creating the bucket failed: {result.Stderr}");
        }
    }

    /// <summary>How many files there are under this beginning of the key.</summary>
    public async Task<int> CountAsync(string prefix)
    {
        using var client = new AmazonS3Client(
            new BasicAWSCredentials(AccessKey, SecretKey),
            new AmazonS3Config
            {
                ServiceURL = Url,
                AuthenticationRegion = "us-east-1",
                ForcePathStyle = true,
            }
        );
        var count = 0;
        await foreach (
            var _ in client
                .Paginators.ListObjectsV2(new ListObjectsV2Request { BucketName = Bucket, Prefix = prefix })
                .S3Objects
        )
        {
            count++;
        }
        return count;
    }

    private static string FindScript()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var script = $"{folder.FullName}/infrastructure/rustfs/{Script}";
            if (File.Exists(script))
            {
                return script;
            }
        }
        throw new InvalidOperationException("Run the tests inside the repository.");
    }
}
