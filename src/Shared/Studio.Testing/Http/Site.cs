using System.Net;
using Studio.Testing.Database;
using Studio.Testing.People;

namespace Studio.Testing.Http;

/// <summary>The gateway as a browser sees it. Each project with tests says what is behind it.</summary>
public abstract class Site(TestDatabase database) : IAsyncDisposable
{
    protected abstract Service Gateway { get; }

    public Browser OpenBrowser() => new(Gateway.CreateClient());

    /// <summary>For a program, which does not say where it is as a browser does.</summary>
    public HttpClient OpenClient() => Gateway.CreateClient();

    public async Task<Browser> SignInAsync(Person person, string password = SamplePassword.Value)
    {
        var browser = OpenBrowser();
        using var answer = await browser.SendAsync(
            HttpMethod.Post,
            "/api/auth/sign-in",
            new { person.Login, Password = password }
        );
        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        return browser;
    }

    /// <summary>With the sample password, and without a session from the browser.</summary>
    public Task<Person> AddPersonAsync(params string[] roles) => database.AddPersonAsync(roles, SamplePassword.Hash);

    public abstract ValueTask DisposeAsync();
}
