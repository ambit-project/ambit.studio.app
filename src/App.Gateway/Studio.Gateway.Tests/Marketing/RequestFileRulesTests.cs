namespace Studio.Gateway.Tests.Marketing;

/// <summary>What the database says about files, without the storage.</summary>
public sealed class RequestFileRulesTests(TestDatabase database) : IAsyncLifetime
{
    private MarketingPerson _anna = null!;
    private MarketingPerson _iga = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await MarketingPerson.StartAsync(database, "sales");
        _iga = await MarketingPerson.StartAsync(database, "marketing");
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _iga.DisposeAsync();
    }

    [Theory]
    [InlineData("Zdjęcie z targów.png", "image/png", "Zdjęcie z targów.png")]
    [InlineData("Photo.JPEG", "image/jpeg", "Photo.JPEG")]
    [InlineData("../../etc/passwd", "application/pdf", "passwd.pdf")]
    [InlineData(@"C:\fake\post.pdf", "application/pdf", "post.pdf")]
    [InlineData("a\"b\r\nSet-Cookie: x.pdf", "application/pdf", "a\"bSet-Cookie: x.pdf")]
    [InlineData("page.html", "image/png", "page.html.png")]
    [InlineData("photo.png", "application/pdf", "photo.png.pdf")]
    [InlineData("exe\u202Egnp.html", "image/png", "exegnp.html.png")]
    [InlineData("..", "image/jpeg", "file.jpg")]
    [InlineData("", "image/jpeg", "file.jpg")]
    public async Task ANameIsSafeToSave(string given, string type, string saved)
    {
        var request = await _iga.WorkAsync(_anna);
        await AddAsync(request, given, type);
        Assert.Equal(
            [saved],
            await _anna.Db.RowsAsync<string>(
                "select name from marketing_app.request_files where request_id = @request",
                new { request }
            )
        );
    }

    [Fact]
    public async Task TheEleventhFileIsRefused()
    {
        var request = await _iga.WorkAsync(_anna);
        for (var n = 0; n < 10; n++)
        {
            await AddAsync(request);
        }
        await _iga.Db.AssertCallRefusedAsync("U1972", null, "marketing_internal.request_file_add", File(request), "id");
        await _iga.Db.AssertCallRefusedAsync(
            "U1972",
            null,
            "marketing_internal.request_file_check",
            new { request_id = request }
        );
    }

    /// <summary>The file waits for the lock of the request, and then sees that the work has been handed in.</summary>
    [Fact]
    public async Task AFileDoesNotGetIntoWorkThatIsBeingHandedIn()
    {
        var request = await _iga.WorkAsync(_anna);
        await using var other = await database.OpenGatewayAsync(new Person(_iga.Id, "", []));
        await using var transaction = await _iga.Db.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _iga.DoAsync("submit", request, new() { ["result"] = "Text" });

        var adding = other.AssertCallRefusedAsync(
            "U1971",
            null,
            "marketing_internal.request_file_add",
            File(request),
            "id"
        );
        await database.WaitUntilBlockedAsync(other);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await adding;
    }

    [Fact]
    public async Task TheHistoryDoesNotHaveTheKeyOfTheStorage()
    {
        var request = await _iga.WorkAsync(_anna);
        var file = await AddAsync(request);
        await _iga.Db.CallAsync("marketing_app.request_file_delete", new { id = file });

        const string fields = """{"name": "Post.pdf", "size": 5, "content_type": "application/pdf"}""";
        Assert.Equal(
            [$"{{}} > {fields}", $"{fields} > {{}}"],
            await _anna.Db.RowsAsync<string>(
                """
                select before::text || ' > ' || after::text from marketing_app.request_changes
                where request_id = @request and (before ? 'size' or after ? 'size') order by id
                """,
                new { request }
            )
        );
        await _iga.Db.AssertCallRefusedAsync("U1453", null, "marketing_app.request_file_delete", new { id = file });
    }

    private Task<Guid> AddAsync(Guid request, string name = "Post.pdf", string type = "application/pdf") =>
        _iga.Db.CreateAsync("marketing_internal.request_file_add", File(request, name, type));

    private static object File(Guid request, string name = "Post.pdf", string type = "application/pdf") =>
        new
        {
            request_id = request,
            file_key = Guid.CreateVersion7(),
            name,
            content_type = type,
            size = 5,
        };
}
