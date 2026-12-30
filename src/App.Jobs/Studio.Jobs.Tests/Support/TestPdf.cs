extern alias Pdf;

using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Studio.Jobs.Tests.Support;

/// <summary>The real service that draws, with the program from its image.</summary>
public sealed class TestPdf : IAsyncLifetime
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("fagus-");
    private WebApplicationFactory<Pdf::Program> _service = null!;

    public async ValueTask InitializeAsync()
    {
        // From the same file as in production, so its version is written once. Docker remembers what it has downloaded.
        using var docker = Process.Start(
            "docker",
            ["build", "--quiet", "--target", "fagus", "--output", _folder.FullName, RepositoryFiles.Root]
        );
        await docker.WaitForExitAsync();
        Assert.Equal(0, docker.ExitCode);
        _service = new WebApplicationFactory<Pdf::Program>().WithWebHostBuilder(host =>
            host.UseSetting("FAGUS_PATH", $"{_folder.FullName}/fagus")
        );
    }

    public HttpMessageHandler CreateHandler() => _service.Server.CreateHandler();

    public HttpClient CreateClient() => _service.CreateClient();

    public async ValueTask DisposeAsync()
    {
        await _service.DisposeAsync();
        _folder.Delete(recursive: true);
    }
}
