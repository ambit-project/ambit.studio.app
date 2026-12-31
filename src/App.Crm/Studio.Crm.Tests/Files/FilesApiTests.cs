using App.Files;
using App.Files.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Studio.Crm.Tests.Files;

/// <summary>The endpoints written by hand, on a real storage.</summary>
public sealed class FilesApiTests(TestDatabase database, TestStorage storage) : IAsyncLifetime
{
    private static readonly byte[] Logo = Png(600, 200);

    private readonly Service _service = Service.Start<Program>(database, settings: storage.Settings);
    private ServiceClient _anna = null!;

    public async ValueTask InitializeAsync() =>
        _anna = await ServiceClient.StartAsync(_service, "crm", database, "sales");

    public async ValueTask DisposeAsync()
    {
        _anna.Dispose();
        await _service.DisposeAsync();
    }

    [Fact]
    public async Task ALogoIsSetAndSeenByEverybodyInTheCrm()
    {
        using var piotr = await ServiceClient.StartAsync(_service, "crm", database, "sales");
        using var delivery = await ServiceClient.StartAsync(_service, "crm", database, "delivery");
        var company = await _anna.CreateAsync("company-create", new { name = "Company" });

        Assert.Equal(204, await SetAsync(_anna, company, Logo));
        var (_, row) = await _anna.GetAsync($"companies/{company}");
        var address = $"company-logos/{row.GetProperty("logoKey").GetString()}";

        using var answer = await piotr.SendRawAsync(HttpMethod.Get, address);
        Assert.Equal(Logo, await answer.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal("image/png", answer.Content.Headers.ContentType?.MediaType);
        Assert.True(answer.Headers.CacheControl is { Private: true, NoStore: false, MaxAge.Days: 365 });
        Assert.Equal(403, (await delivery.GetAsync(address)).Status);
        Assert.Equal(403, await SetAsync(delivery, company, Logo));
        Assert.Equal(404, await SetAsync(_anna, Guid.NewGuid(), Logo));
        Assert.Equal(404, (await _anna.GetAsync($"company-logos/{Guid.NewGuid()}")).Status);
    }

    public static TheoryData<string, byte[]> NotLogos =>
        new()
        {
            { "nothing", [] },
            { "a text", "<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray() },
            { "too wide", Png(801, 100) },
            { "too high", Png(100, 401) },
            { "too big", [.. Png(100, 100), .. new byte[200 * 1024]] },
            { "cut", Png(100, 100)[..20] },
            { "without a size", Png(0, 100) },
        };

    [Theory]
    [MemberData(nameof(NotLogos))]
    public async Task WhatOnlyPretendsToBeALogoIsRefused(string what, byte[] content)
    {
        var company = await _anna.CreateAsync("company-create", new { name = "Company" });

        Assert.True(await SetAsync(_anna, company, content) == 400, what);
    }

    [Fact]
    public async Task ARequestWithoutAPictureIsRefused()
    {
        var company = await _anna.CreateAsync("company-create", new { name = "Company" });

        using var answer = await _anna.SendRawAsync(HttpMethod.Put, $"company-logos/{company}", new { });
        Assert.Equal(400, (int)answer.StatusCode);
    }

    [Fact]
    public async Task OnlyWhoSeesAnOfferDownloadsIt()
    {
        using var piotr = await ServiceClient.StartAsync(_service, "crm", database, "sales");
        await using var anna = await SalesPerson.StartAsync(database);
        using var owner = new ServiceClient(_service.CreateClient(), "crm", anna.Person);
        await using var admin = await database.OpenAsync("postgres");
        var offer = await anna.AddOfferAsync(await anna.AddLeadAsync(), "approved");
        Assert.Equal(404, (await owner.GetAsync($"offer-files/{offer}")).Status);

        var document = await admin.OneAsync<Guid>(
            "select id from crm.offer_documents where offer_id = @offer",
            new { offer }
        );
        await using var services = Storage();
        await services
            .GetRequiredService<FileStore>()
            .SaveAsync(
                $"offers/{document}",
                new StoredFile("%PDF"u8.ToArray(), "application/pdf"),
                TestContext.Current.CancellationToken
            );
        await anna.Crm.ExecuteAsync(
            "call crm_internal.offer_document_drawn(@document, 4, sha256('x'))",
            new { document }
        );

        using var answer = await owner.SendRawAsync(HttpMethod.Get, $"offer-files/{offer}");
        Assert.Equal("%PDF", await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("application/pdf", answer.Content.Headers.ContentType?.MediaType);
        Assert.Matches(@"^OF-\d{4}-\d{4,}\.pdf$", answer.Content.Headers.ContentDisposition?.FileName);
        Assert.True(answer.Headers.CacheControl?.NoStore);
        Assert.Equal(404, (await piotr.GetAsync($"offer-files/{offer}")).Status);
    }

    private ServiceProvider Storage()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(
            new ConfigurationBuilder()
                .AddInMemoryCollection(storage.Settings.ToDictionary(pair => pair.Name, string? (pair) => pair.Value))
                .Build()
        );
        services.AddLogging();
        services.AddFiles();
        return services.BuildServiceProvider();
    }

    private static async Task<int> SetAsync(ServiceClient person, Guid company, byte[] content)
    {
        using var answer = await person.SendRawAsync(HttpMethod.Put, $"company-logos/{company}", new { content });
        return (int)answer.StatusCode;
    }

    /// <summary>Only the beginning, because the service reads no more.</summary>
    private static byte[] Png(int width, int height) =>
        [
            0x89,
            .. "PNG\r\n"u8,
            0x1A,
            0x0A,
            0,
            0,
            0,
            13,
            .. "IHDR"u8,
            0,
            0,
            (byte)(width >> 8),
            (byte)width,
            0,
            0,
            (byte)(height >> 8),
            (byte)height,
            8,
            6,
            0,
            0,
            0,
        ];
}
