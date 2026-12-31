using App.Files;
using App.Files.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Studio.Jobs.Tests.Marketing;

/// <summary>A deleted file of a request goes from the list at once, and from the storage with a task.</summary>
[Collection("jobs")]
public sealed class RequestFileTests(TestDatabase database, TestBroker broker, TestStorage storage)
{
    [Fact]
    public async Task ADeletedFileGoesFromTheStorage()
    {
        var cancellation = TestContext.Current.CancellationToken;
        FileStore files = null!;
        await using var worker = new TestWorker(database, broker, storage.Settings, services =>
            services.AddHostedService(provider =>
            {
                files = provider.GetRequiredService<FileStore>();
                return new Nothing();
            })
        );
        await using var admin = await database.OpenAsync("postgres");
        // Both roles, so one person orders the work and does it.
        await using var iga = await database.OpenAsync("app");
        await iga.ActAsAsync((await database.AddPersonAsync(["sales", "marketing"])).Id);
        var request = await iga.CreateAsync(
            "marketing_app.request_create",
            new
            {
                kind = "campaign",
                title = "Files",
                due_on = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),
            }
        );
        await iga.CallAsync(
            "marketing_app.request_take",
            new
            {
                id = request,
                row_version = await iga.OneAsync<long>(
                    "select row_version from marketing_app.requests where id = @request",
                    new { request }
                ),
            }
        );
        var (deleted, kept) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var id = await AddAsync(deleted);
        await AddAsync(kept);

        await iga.CallAsync("marketing_app.request_file_delete", new { id });

        Assert.Equal(
            1,
            await iga.OneAsync<long>(
                "select count(*) from marketing_app.request_files where request_id = @request",
                new { request }
            )
        );
        await Support.Tasks.UntilAsync(() =>
            admin.OneAsync<bool>(
                """
                select exists (select from jobs.tasks
                               where subject_id = @deleted and kind = 'marketing_file_delete' and status = 'done')
                """,
                new { deleted }
            )
        );
        Assert.Null(await files.FindAsync($"marketing/{deleted}", cancellation));
        Assert.NotNull(await files.FindAsync($"marketing/{kept}", cancellation));

        async Task<Guid> AddAsync(Guid key)
        {
            await files.SaveAsync($"marketing/{key}", new StoredFile("%PDF-"u8.ToArray(), FileKind.Pdf), cancellation);
            return await iga.CreateAsync(
                "marketing_internal.request_file_add",
                new
                {
                    request_id = request,
                    file_key = key,
                    name = "Post.pdf",
                    content_type = FileKind.Pdf,
                    size = 5,
                }
            );
        }
    }

    private sealed class Nothing : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
