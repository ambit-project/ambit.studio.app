using System.Net;
using Amazon.S3;
using App.Files.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace App.Files.Tests;

/// <summary>Each test has its own keys.</summary>
public sealed class FileStoreTests(TestStorage storage)
{
    private static readonly StoredFile Small = new([1], "image/jpeg");

    private static readonly HttpClient Stranger = new();

    private readonly string _key = $"tests/{Guid.NewGuid()}";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AFileComesBackAsItWasSavedUntilItIsDeleted()
    {
        await using var services = Start();
        var files = services.GetRequiredService<FileStore>();
        byte[] content = [0, 1, 2, 253, 254, 255];
        await files.SaveAsync(_key, new StoredFile(content, "image/jpeg"), Cancellation);

        var found = await files.FindAsync(_key, Cancellation);
        Assert.Equal(content, found!.Content);
        Assert.Equal("image/jpeg", found.ContentType);

        await files.DeleteAsync(_key, Cancellation);
        await files.DeleteAsync(_key, Cancellation);
        Assert.Null(await files.FindAsync(_key, Cancellation));
    }

    [Fact]
    public async Task AFileIsReadPieceByPiece()
    {
        await using var services = Start();
        var files = services.GetRequiredService<FileStore>();
        var content = new byte[200_000];
        Random.Shared.NextBytes(content);
        await files.SaveAsync(_key, new StoredFile(content, "image/jpeg"), Cancellation);

        await using (var found = await files.OpenAsync(_key, Cancellation))
        {
            using var read = new MemoryStream();
            await found!.CopyToAsync(read, Cancellation);
            Assert.Equal(content, read.ToArray());
        }
        Assert.Null(await files.OpenAsync($"{_key}/none", Cancellation));
    }

    /// <summary>Files must never be open to whoever knows the address.</summary>
    [Fact]
    public async Task WithoutTheKeyNobodyReadsAFile()
    {
        await using var services = Start();
        await services.GetRequiredService<FileStore>().SaveAsync(_key, Small, Cancellation);

        using var answer = await Stranger.GetAsync($"{storage.Url}/tests/{_key}", Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
    }

    [Fact]
    public async Task TheBucketIsCreatedOnceAndTheScriptMayRunAgain()
    {
        var name = $"b{Guid.NewGuid():N}";
        await storage.CreateBucketAsync(name);
        await using var services = Start(("FILES_BUCKET", name));
        var files = services.GetRequiredService<FileStore>();
        await files.SaveAsync(_key, Small, Cancellation);

        await storage.CreateBucketAsync(name);

        Assert.NotNull(await files.FindAsync(_key, Cancellation));
    }

    /// <summary>A mistake in the settings must not look like a missing file or like a moment without the storage.</summary>
    [Theory]
    [InlineData("FILES_BUCKET", "no-such-bucket")]
    [InlineData("FILES_SECRET_KEY", "wrong")]
    public async Task AWrongSettingIsAnError(string name, string value)
    {
        await using var services = Start((name, value));

        await Assert.ThrowsAsync<AmazonS3Exception>(() =>
            services.GetRequiredService<FileStore>().FindAsync(_key, Cancellation)
        );
    }

    [Fact]
    public async Task AStorageThatIsDownIsUnavailable()
    {
        await using var services = Start(("FILES_URL", "http://127.0.0.1:1"));
        var files = services.GetRequiredService<FileStore>();

        await Assert.ThrowsAsync<FilesUnavailableException>(() => files.FindAsync(_key, Cancellation));
        await Assert.ThrowsAsync<FilesUnavailableException>(() => files.OpenAsync(_key, Cancellation));
        await Assert.ThrowsAsync<FilesUnavailableException>(() => files.SaveAsync(_key, Small, Cancellation));
        await Assert.ThrowsAsync<FilesUnavailableException>(() => files.DeleteAsync(_key, Cancellation));
    }

    [Fact]
    public async Task TheCallerIsToldToTryAgain()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(Configuration([]));
        builder.Services.AddFiles();
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/file", IResult () => throw new FilesUnavailableException(new TimeoutException()));
        await app.StartAsync(Cancellation);
        using var client = app.GetTestClient();

        using var answer = await client.GetAsync("/file", Cancellation);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, answer.StatusCode);
        Assert.Equal("1", Assert.Single(answer.Headers.GetValues("Retry-After")));
        Assert.Contains(
            "Files are not available",
            await answer.Content.ReadAsStringAsync(Cancellation),
            StringComparison.Ordinal
        );
    }

    [Theory]
    [InlineData("FILES_URL", "rustfs:9000")]
    [InlineData("FILES_BUCKET", "")]
    [InlineData("FILES_ACCESS_KEY", "")]
    [InlineData("FILES_SECRET_KEY", "")]
    public async Task AMissingSettingIsRefused(string name, string value)
    {
        await using var services = Start((name, value));

        Assert.Throws<OptionsValidationException>(() =>
            services.GetRequiredService<IOptions<FileStoreOptions>>().Value
        );
    }

    private ServiceProvider Start(params (string Name, string Value)[] settings)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(
            new ConfigurationBuilder().AddInMemoryCollection(Configuration(settings)).Build()
        );
        services.AddFiles();
        return services.BuildServiceProvider();
    }

    /// <summary>The later value of a setting wins.</summary>
    private Dictionary<string, string?> Configuration((string Name, string Value)[] settings)
    {
        var all = new Dictionary<string, string?>();
        foreach (var (name, value) in storage.Settings.Concat(settings))
        {
            all[name] = value;
        }
        return all;
    }
}
