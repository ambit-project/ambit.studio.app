using System.Net;
using System.Text.Json;
using App.Files.Testing;

namespace Studio.Gateway.Tests.Profiles;

/// <summary>On a real storage, because the file and the row have to agree.</summary>
public sealed class AvatarTests(TestDatabase database, TestStorage storage) : IAsyncLifetime
{
    private static readonly byte[] First = Pictures.Jpeg();
    private static readonly byte[] Second = Pictures.Jpeg(bytes: 300, frame: 0xC2);

    private readonly GatewaySite _site = new(database, storage.Settings);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _site.DisposeAsync();

    [Fact]
    public async Task APictureIsSetReplacedAndRemoved()
    {
        var anna = await _site.AddPersonAsync("sales");
        var browser = await _site.SignInAsync(anna);
        Assert.Null(await KeyAsync(browser));

        await AssertStatusAsync(HttpStatusCode.NoContent, SetAsync(browser, First));
        var first = await KeyAsync(browser);
        using (var answer = await browser.SendAsync(HttpMethod.Get, $"/api/avatars/{first}"))
        {
            Assert.Equal(First, await answer.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
            Assert.Equal("image/jpeg", answer.Content.Headers.ContentType?.MediaType);
            // The browser may keep it, but nothing on the way.
            Assert.True(answer.Headers.CacheControl is { Private: true, NoStore: false, MaxAge.Days: 365 });
        }

        await AssertStatusAsync(HttpStatusCode.NoContent, SetAsync(browser, Second));
        var second = await KeyAsync(browser);
        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.NotFound, await browser.StatusOfAsync($"/api/avatars/{first}"));
        Assert.Equal(HttpStatusCode.OK, await browser.StatusOfAsync($"/api/avatars/{second}"));

        await AssertStatusAsync(HttpStatusCode.NoContent, RemoveAsync(browser, anna));
        await AssertStatusAsync(HttpStatusCode.NoContent, RemoveAsync(browser, anna));
        Assert.Null(await KeyAsync(browser));
        Assert.Equal(HttpStatusCode.NotFound, await browser.StatusOfAsync($"/api/avatars/{second}"));
    }

    [Fact]
    public async Task OthersSeeAPictureButOnlyAnAdministratorRemovesIt()
    {
        var anna = await _site.AddPersonAsync("sales");
        var own = await _site.SignInAsync(anna);
        await AssertStatusAsync(HttpStatusCode.NoContent, SetAsync(own, First));
        var key = await KeyAsync(own);
        var other = await _site.SignInAsync(await _site.AddPersonAsync("sales_manager"));
        var administrator = await _site.SignInAsync(await _site.AddPersonAsync("admin"));

        Assert.Equal(HttpStatusCode.OK, await other.StatusOfAsync($"/api/avatars/{key}"));
        Assert.Equal(HttpStatusCode.Unauthorized, await _site.OpenBrowser().StatusOfAsync($"/api/avatars/{key}"));
        await AssertStatusAsync(HttpStatusCode.Forbidden, RemoveAsync(other, anna));
        Assert.Equal(key, await KeyAsync(own));

        await AssertStatusAsync(HttpStatusCode.NoContent, RemoveAsync(administrator, anna));
        Assert.Null(await KeyAsync(own));
    }

    [Fact]
    public async Task AWrongFileIsRefused()
    {
        var browser = await _site.SignInAsync(await _site.AddPersonAsync("sales"));
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        byte[] cut = [0xFF, 0xD8, 0xFF, 0xC0, 0, 11, 8, 1];
        byte[] withoutLength = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];

        foreach (
            var file in new[]
            {
                [],
                png,
                cut,
                withoutLength,
                Pictures.Jpeg(width: 300),
                Pictures.Jpeg(height: 255),
                Pictures.Jpeg(frame: 0xC4),
                Pictures.Jpeg(bytes: (100 * 1024) + 1),
            }
        )
        {
            await AssertStatusAsync(HttpStatusCode.BadRequest, SetAsync(browser, file));
        }
        Assert.Null(await KeyAsync(browser));

        await AssertStatusAsync(HttpStatusCode.NoContent, SetAsync(browser, Pictures.Jpeg(bytes: 100 * 1024)));
    }

    [Fact]
    public async Task WithoutTheStorageOnlyPicturesDoNotWork()
    {
        var anna = await _site.AddPersonAsync("sales");
        await AssertStatusAsync(HttpStatusCode.NoContent, SetAsync(await _site.SignInAsync(anna), First));

        await using var broken = new GatewaySite(database);
        var browser = await broken.SignInAsync(anna);
        var key = await KeyAsync(browser);

        await AssertStatusAsync(HttpStatusCode.ServiceUnavailable, SetAsync(browser, Second));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await browser.StatusOfAsync($"/api/avatars/{key}"));
        Assert.Equal(key, await KeyAsync(browser));
        // No row points at the file any more, so this is a success.
        await AssertStatusAsync(HttpStatusCode.NoContent, RemoveAsync(browser, anna));
        Assert.Null(await KeyAsync(browser));
        await broken.WaitForLogAsync($"The old picture {key} was not deleted");
        Assert.Equal(HttpStatusCode.OK, await browser.StatusOfAsync("/health/ready"));
    }

    private static Task<HttpResponseMessage> SetAsync(Browser browser, byte[] content) =>
        browser.SendAsync(HttpMethod.Put, "/api/profiles/own/avatar", new { content });

    private static Task<HttpResponseMessage> RemoveAsync(Browser browser, Person person) =>
        browser.SendAsync(HttpMethod.Delete, $"/api/profiles/{person.Id}/avatar");

    private static async Task AssertStatusAsync(HttpStatusCode expected, Task<HttpResponseMessage> sending)
    {
        using var answer = await sending;
        Assert.Equal(expected, answer.StatusCode);
    }

    private static async Task<string?> KeyAsync(Browser browser)
    {
        using var answer = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        var me = await answer.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return me.GetProperty("avatar").GetString();
    }
}
