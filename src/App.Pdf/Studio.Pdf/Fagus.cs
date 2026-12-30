using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Studio.Pdf;

/// <param name="Pdf">Null when it was not drawn.</param>
/// <param name="Codes">What the program did not like.</param>
/// <param name="IsTooSlow">It was stopped, so the document may be good.</param>
internal sealed record Drawing(byte[]? Pdf, IReadOnlyList<string> Codes, bool IsTooSlow = false);

/// <summary>
/// Runs https://github.com/nforst/fagus once for each document. It has no network, and reads files only from the folder made
/// for this document.
/// </summary>
internal sealed partial class Fagus(IOptions<FagusOptions> options, ILogger<Fagus> logger) : IDisposable
{
    private const int SecondsForOne = 20;

    /// <summary>In megabytes. An offer needs a tenth of it.</summary>
    private const int MemoryForOne = 192;

    private static readonly string Fonts = Path.Combine(AppContext.BaseDirectory, "Fonts");

    /// <summary>Two at once, so the container never needs more than it has. The others wait.</summary>
    private readonly SemaphoreSlim _places = new(2);

    public async Task<Drawing> DrawAsync(Stream html, DateTimeOffset created, CancellationToken cancellationToken)
    {
        await _places.WaitAsync(cancellationToken);
        var folder = Directory.CreateTempSubdirectory("pdf-");
        try
        {
            var (input, output) = ($"{folder.FullName}/document.html", $"{folder.FullName}/document.pdf");
            await using (var file = File.Create(input))
            {
                await html.CopyToAsync(file, cancellationToken);
            }
            var (exitCode, messages) = await RunAsync(input, output, created, cancellationToken);
            if (exitCode == 0)
            {
                return new Drawing(await File.ReadAllBytesAsync(output, cancellationToken), []);
            }
            // Only the codes, because the messages quote the document.
            string[] codes = [.. Code().Matches(messages).Select(match => match.Groups[1].Value).Distinct()];
            LogNotDrawn(exitCode, string.Join(", ", codes));
            return new Drawing(null, codes, exitCode is null || codes.Contains("limit.time"));
        }
        finally
        {
            folder.Delete(recursive: true);
            _places.Release();
        }
    }

    public void Dispose() => _places.Dispose();

    /// <summary>No exit code means that it had to be stopped.</summary>
    private async Task<(int? ExitCode, string Messages)> RunAsync(
        string input,
        string output,
        DateTimeOffset created,
        CancellationToken cancellationToken
    )
    {
        var start = new ProcessStartInfo(
            options.Value.Path,
            [
                "render",
                input,
                "--output",
                output,
                "--font-dir",
                Fonts,
                "--sans-serif",
                "Urbanist",
                // A document with a hole is worse than none.
                "--strict",
                "--time-limit",
                SecondsForOne.ToString(CultureInfo.InvariantCulture),
                "--memory-budget",
                MemoryForOne.ToString(CultureInfo.InvariantCulture),
                "--created",
                created.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ]
        )
        {
            RedirectStandardError = true,
        };
        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("The program that draws did not start.");
        // It ends in time by itself. This is for the case when it does not.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(SecondsForOne + 5));
        try
        {
            var messages = await process.StandardError.ReadToEndAsync(limit.Token);
            await process.WaitForExitAsync(limit.Token);
            return (process.ExitCode, messages);
        }
        catch (OperationCanceledException)
        {
            process.Kill();
            // The folder can be deleted only after it.
            await process.WaitForExitAsync(CancellationToken.None);
            cancellationToken.ThrowIfCancellationRequested();
            return (null, "");
        }
    }

    [LoggerMessage(LogLevel.Warning, "A document was not drawn, the exit code is {ExitCode}: {Codes}")]
    private partial void LogNotDrawn(int? exitCode, string codes);

    [GeneratedRegex(@"\b(?:error|warning)\[([a-z.\-]+)\]")]
    private static partial Regex Code();
}
