using System.Net;
using System.Text;
using System.Text.Json;
using App.Files.Testing;

namespace Studio.Gateway.Tests.Marketing;

/// <summary>Files through the gateway, on a real storage.</summary>
public sealed class RequestFilesTests(TestDatabase database, TestStorage storage) : IAsyncLifetime
{
    private const int MaxBytes = 10 * 1024 * 1024;
    private static readonly byte[] Pdf = "%PDF-1.7 text"u8.ToArray();

    private readonly GatewaySite _site = new(database, storage.Settings);
    private Browser _anna = null!;
    private Browser _iga = null!;
    private MarketingPerson _orderer = null!;
    private MarketingPerson _maker = null!;

    public async ValueTask InitializeAsync()
    {
        var anna = await _site.AddPersonAsync("sales");
        var iga = await _site.AddPersonAsync("marketing");
        (_anna, _iga) = (await _site.SignInAsync(anna), await _site.SignInAsync(iga));
        _orderer = new MarketingPerson(anna, await database.OpenGatewayAsync(anna));
        _maker = new MarketingPerson(iga, await database.OpenGatewayAsync(iga));
    }

    public async ValueTask DisposeAsync()
    {
        await _orderer.DisposeAsync();
        await _maker.DisposeAsync();
        await _site.DisposeAsync();
    }

    [Fact]
    public async Task WhoOrderedGetsTheSameFile()
    {
        var request = await _maker.WorkAsync(_orderer);
        var picture = Pictures.Jpeg(bytes: 3 * 1024 * 1024);
        Random.Shared.NextBytes(picture.AsSpan(1000));
        var id = await AddAsync(request, picture, "Zażółć \"targi\".jpg");

        using var answer = await _anna.SendAsync(HttpMethod.Get, $"{PathOf(request)}/{id}");

        Assert.Equal(picture, await answer.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal("image/jpeg", answer.Content.Headers.ContentType?.MediaType);
        Assert.Equal(picture.Length, answer.Content.Headers.ContentLength);
        Assert.Equal("attachment", answer.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("Zażółć \"targi\".jpg", answer.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal("nosniff", Assert.Single(answer.Headers.GetValues("X-Content-Type-Options")));
        Assert.True(answer.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task AFileBelongsToItsRequest()
    {
        var request = await _maker.WorkAsync(_orderer);
        var id = await AddAsync(request, Pdf);
        var other = await _maker.WorkAsync(_orderer);

        Assert.Equal(HttpStatusCode.NotFound, await _anna.StatusOfAsync($"{PathOf(other)}/{id}"));
        Assert.Equal(HttpStatusCode.NotFound, await _anna.StatusOfAsync($"{PathOf(request)}/{Guid.CreateVersion7()}"));
        Assert.Equal(HttpStatusCode.OK, await _anna.StatusOfAsync($"{PathOf(request)}/{id}"));

        var stranger = await _site.SignInAsync(await _site.AddPersonAsync("delivery"));
        Assert.Equal(HttpStatusCode.Forbidden, await stranger.StatusOfAsync($"{PathOf(request)}/{id}"));
        Assert.Equal(HttpStatusCode.Unauthorized, await _site.OpenBrowser().StatusOfAsync($"{PathOf(request)}/{id}"));
    }

    [Theory]
    [InlineData("<!DOCTYPE html><script>alert(1)</script>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'/>")]
    [InlineData("PK\u0003\u0004 a ZIP, or a document of Word")]
    [InlineData(" %PDF-1.7")]
    [InlineData("")]
    public async Task AnotherKindOfFileIsRefused(string content)
    {
        var request = await _maker.WorkAsync(_orderer);
        var before = await StoredAsync();
        using var answer = await SendAsync(_iga, request, Encoding.UTF8.GetBytes(content), "photo.png");
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains("PNG", await DetailAsync(answer), StringComparison.Ordinal);
        Assert.Equal(before, await StoredAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OnlyAFileThatIsTooBigIsRefused(bool isLengthHidden)
    {
        var request = await _maker.WorkAsync(_orderer);
        await AddAsync(request, Pictures.Jpeg(bytes: MaxBytes));

        var big = new CountingStream(Pictures.Jpeg(bytes: 3 * MaxBytes));
        using var content = new StreamContent(big);
        if (isLengthHidden)
        {
            content.Headers.ContentLength = null;
        }
        using var answer = await _iga.SendContentAsync(
            HttpMethod.Post,
            $"{PathOf(request)}?name=big.jpg",
            content,
            ("Transfer-Encoding", isLengthHidden ? "chunked" : null)
        );
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, answer.StatusCode);
        Assert.Contains("10 MB", await DetailAsync(answer), StringComparison.Ordinal);
        Assert.True(big.Count < 2 * MaxBytes, $"{big.Count}");
    }

    [Theory]
    [InlineData("new")]
    [InlineData("in_review")]
    [InlineData("done")]
    [InlineData("cancelled")]
    public async Task OnlyDuringTheWork(string state)
    {
        var request = await _maker.WorkAsync(_orderer, state);
        await AssertNothingSavedAsync(HttpStatusCode.Conflict, _iga, request);
    }

    [Fact]
    public async Task OnlyWhoWorksOnItAddsAndDeletes()
    {
        var request = await _maker.WorkAsync(_orderer);
        var id = await AddAsync(request, Pdf);
        var colleague = await _site.SignInAsync(await _site.AddPersonAsync("marketing"));
        var manager = await _site.SignInAsync(await _site.AddPersonAsync("sales_manager"));

        foreach (var other in (Browser[])[_anna, colleague, manager])
        {
            await AssertNothingSavedAsync(HttpStatusCode.Forbidden, other, request);
            Assert.Equal(HttpStatusCode.Forbidden, await DeleteAsync(other, id));
        }

        await _maker.DoAsync("submit", request, new() { ["result"] = "Text" });
        Assert.Equal(HttpStatusCode.Conflict, await DeleteAsync(_iga, id));
        await _orderer.DoAsync("accept", request);
        Assert.Equal(HttpStatusCode.Conflict, await DeleteAsync(_iga, id));
        Assert.Equal(HttpStatusCode.OK, await _anna.StatusOfAsync($"{PathOf(request)}/{id}"));
    }

    /// <summary>The first question of the database lets it in, and the second one does not.</summary>
    [Fact]
    public async Task ARefusalAfterSavingDeletesTheFile()
    {
        var request = await _maker.WorkAsync(_orderer);
        var before = await StoredAsync();
        using var body = new WaitingContent(Pictures.Jpeg(bytes: 500_000), () =>
            _maker.DoAsync("submit", request, new() { ["result"] = "Text" })
        );

        using var answer = await _iga.SendContentAsync(HttpMethod.Post, $"{PathOf(request)}?name=a.pdf", body);

        Assert.Equal(HttpStatusCode.Conflict, answer.StatusCode);
        Assert.Equal(before, await StoredAsync());
    }

    [Fact]
    public async Task APersonSendsOnlyAFewAtOnce()
    {
        var request = await _maker.WorkAsync(_orderer);
        var started = new SemaphoreSlim(0);
        var end = new TaskCompletionSource();
        var sending = Enumerable
            .Range(0, 3)
            .Select(async _ =>
            {
                using var body = new WaitingContent(Pictures.Jpeg(bytes: 500_000), async () =>
                {
                    started.Release();
                    await end.Task;
                });
                using var answer = await _iga.SendContentAsync(HttpMethod.Post, $"{PathOf(request)}?name=a.pdf", body);
                return answer.StatusCode;
            })
            .ToList();
        for (var n = 0; n < 3; n++)
        {
            await started.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        }

        using (var fourth = await SendAsync(_iga, request, Pdf))
        {
            Assert.Equal(HttpStatusCode.TooManyRequests, fourth.StatusCode);
        }
        end.SetResult();
        Assert.All(await Task.WhenAll(sending), status => Assert.Equal(HttpStatusCode.OK, status));
        await AddAsync(request, Pdf);
    }

    [Fact]
    public async Task APersonGetsOnlyAFewAtOnce()
    {
        var request = await _maker.WorkAsync(_orderer);
        var path = $"{PathOf(request)}/{await AddAsync(request, Pictures.Jpeg(bytes: 3 * 1024 * 1024))}";
        var cancellation = TestContext.Current.CancellationToken;
        var unread = new List<HttpResponseMessage>();
        for (var n = 0; n < 6; n++)
        {
            unread.Add(await _anna.StartAsync(HttpMethod.Get, path, null, cancellation));
        }
        Assert.All(unread, answer => Assert.Equal(HttpStatusCode.OK, answer.StatusCode));

        Assert.Equal(HttpStatusCode.TooManyRequests, await _anna.StatusOfAsync(path));
        Assert.Equal(HttpStatusCode.OK, await _iga.StatusOfAsync(path));

        unread.ForEach(answer => answer.Dispose());
        while (await _anna.StatusOfAsync(path) != HttpStatusCode.OK)
        {
            await Task.Delay(10, cancellation);
        }
    }

    /// <summary>Otherwise somebody could fill the storage with files that nobody sees.</summary>
    [Fact]
    public async Task WhoGoesAwayInTheMiddleLeavesNoFileWithoutARow()
    {
        var request = await _maker.WorkAsync(_orderer);
        var before = await StoredAsync();
        await using var admin = await database.OpenAsync("postgres");
        await using var other = await database.OpenAsync("postgres");
        await using var transaction = await other.BeginTransactionAsync(TestContext.Current.CancellationToken);
        using var client = new CancellationTokenSource();
        using var body = new WaitingContent(Pictures.Jpeg(bytes: 500_000), () =>
            other.ExecuteAsync("select from marketing.requests where id = @request for update", new { request })
        );

        var sending = _iga.StartAsync(HttpMethod.Post, $"{PathOf(request)}?name=a.jpg", body, client.Token);
        // The file is saved, and its row waits.
        while (
            !await admin.OneAsync<bool>(
                "select exists (select from pg_stat_activity where @pid = any(pg_blocking_pids(pid)))",
                new { pid = other.ProcessID }
            )
        )
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
        Assert.Equal(before + 1, await StoredAsync());
        await client.CancelAsync();
        await transaction.RollbackAsync(TestContext.Current.CancellationToken);
        // Whatever the client gets, it is not there to read it.
        await Task.WhenAny(sending);

        Assert.Equal(
            1,
            await admin.OneAsync<long>(
                "select count(*) from marketing.request_files where request_id = @request",
                new { request }
            )
        );
    }

    [Fact]
    public async Task AFileFromAnotherPageIsRefused()
    {
        var request = await _maker.WorkAsync(_orderer);
        using var content = new ByteArrayContent(Pdf);
        using var answer = await _iga.SendContentAsync(
            HttpMethod.Post,
            $"{PathOf(request)}?name=a.pdf",
            content,
            ("Sec-Fetch-Site", "cross-site")
        );
        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
    }

    [Fact]
    public async Task WithoutTheStorageOnlyFilesDoNotWork()
    {
        var request = await _maker.WorkAsync(_orderer);
        var id = await AddAsync(request, Pdf);
        await using var broken = new GatewaySite(database);
        var iga = broken.OpenBrowser().WithToken(_iga.Token);

        using (var answer = await SendAsync(iga, request, Pdf))
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, answer.StatusCode);
        }
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await iga.StatusOfAsync($"{PathOf(request)}/{id}"));

        using (
            var link = await iga.SendAsync(
                HttpMethod.Post,
                "/api/marketing/request-link-add",
                new
                {
                    requestId = request,
                    address = "https://example.com",
                    label = "Page",
                }
            )
        )
        {
            Assert.Equal(HttpStatusCode.OK, link.StatusCode);
        }
        Assert.Equal(HttpStatusCode.NoContent, await DeleteAsync(iga, id));
        Assert.Equal(HttpStatusCode.OK, await iga.StatusOfAsync($"/api/marketing/requests/{request}"));
        Assert.Equal(
            1,
            await _maker.Db.OneAsync<long>(
                "select count(*) from marketing_app.request_links where request_id = @request",
                new { request }
            )
        );
        Assert.Equal(HttpStatusCode.NotFound, await _iga.StatusOfAsync($"{PathOf(request)}/{id}"));
    }

    private static string PathOf(Guid request) => $"/api/marketing/requests/{request}/files";

    private static async Task<HttpResponseMessage> SendAsync(
        Browser browser,
        Guid request,
        byte[] file,
        string name = "Post.pdf"
    )
    {
        using var content = new ByteArrayContent(file);
        return await browser.SendContentAsync(
            HttpMethod.Post,
            $"{PathOf(request)}?name={Uri.EscapeDataString(name)}",
            content
        );
    }

    private async Task<Guid> AddAsync(Guid request, byte[] file, string name = "Post.pdf")
    {
        using var answer = await SendAsync(_iga, request, file, name);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var added = await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return added.GetProperty("id").GetGuid();
    }

    private static async Task<HttpStatusCode> DeleteAsync(Browser browser, Guid id)
    {
        using var answer = await browser.SendAsync(HttpMethod.Post, "/api/marketing/request-file-delete", new { id });
        return answer.StatusCode;
    }

    private async Task AssertNothingSavedAsync(HttpStatusCode expected, Browser browser, Guid request)
    {
        var before = await StoredAsync();
        using var answer = await SendAsync(browser, request, Pdf);
        Assert.Equal(expected, answer.StatusCode);
        Assert.Equal(before, await StoredAsync());
    }

    /// <summary>All files of marketing. Tests of one class run one after another, and no other class saves them.</summary>
    private Task<int> StoredAsync() => storage.CountAsync("marketing/");

    private static async Task<string> DetailAsync(HttpResponseMessage answer)
    {
        var problem = await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("detail").GetString()!;
    }

    /// <summary>Something happens when the server is already reading. The beginning is longer than what waits unread in between.</summary>
    private sealed class WaitingContent(byte[] content, Func<Task> before) : HttpContent
    {
        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            await stream.WriteAsync(content.AsMemory(0, content.Length - 1), TestContext.Current.CancellationToken);
            await stream.FlushAsync(TestContext.Current.CancellationToken);
            await before();
            await stream.WriteAsync(content.AsMemory(content.Length - 1), TestContext.Current.CancellationToken);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    /// <summary>How much of it was read.</summary>
    private sealed class CountingStream(byte[] content) : MemoryStream(content)
    {
        public long Count { get; private set; }

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default
        )
        {
            var read = await base.ReadAsync(buffer, cancellationToken);
            Count += read;
            return read;
        }
    }
}
