using System.Text.Json;
using App.Files;
using Studio.Jobs.Worker.Offers;

namespace Studio.Jobs.Tests.Offers;

public sealed class OfferTemplateTests
{
    private static readonly StoredFile Logo = new([1, 2, 3], PictureHeader.Png);

    private readonly OfferTemplate _template = new();

    [Fact]
    public async Task NumbersAndDaysAreWrittenForPeople()
    {
        var html = await _template.WriteAsync(Content(), null);

        Assert.Contains("Offer for", html, StringComparison.Ordinal);
        Assert.Contains("30 Dec 2026", html, StringComparison.Ordinal);
        Assert.Contains("29 Jan 2027", html, StringComparison.Ordinal);
        Assert.Contains(">2.5<", html, StringComparison.Ordinal);
        Assert.Contains(">0.0125<", html, StringComparison.Ordinal);
        Assert.Contains("Net total 1,234,567.80 PLN", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheLogoIsThereOnlyWhenTheCompanyHasOne()
    {
        Assert.Contains(
            "data:image/png;base64,AQID",
            await _template.WriteAsync(Content(), Logo),
            StringComparison.Ordinal
        );
        Assert.DoesNotContain("class=\"logo\"", await _template.WriteAsync(Content(), null), StringComparison.Ordinal);
    }

    [Fact]
    public async Task WhatPeopleTypedIsNeverHtml()
    {
        var html = await _template.WriteAsync(Content(company: "<img src=x> & \"Żółć\""), Logo);

        Assert.DoesNotContain("<img src=x>", html, StringComparison.Ordinal);
        Assert.Contains("&lt;img src=x&gt; &amp; &quot;Żółć&quot;", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(10, "company")]
    [InlineData(40, "company long")]
    [InlineData(200, "company very-long")]
    public async Task ALongNameIsSmaller(int length, string expected) =>
        Assert.Contains(
            $"class=\"{expected}\"",
            await _template.WriteAsync(Content(company: new string('W', length)), null),
            StringComparison.Ordinal
        );

    /// <summary>The names as <c>crm.offer_content</c> writes them.</summary>
    private static string Content(string company = "Acme") =>
        JsonSerializer.Serialize(
            new
            {
                number = "OF-2026-0001",
                title = "A new page",
                approved_on = "2026-12-30",
                valid_until = "2027-01-29",
                currency_code = "PLN",
                net = 1234567.80m,
                seller_name = "Anna Nowak",
                company = new
                {
                    name = company,
                    address = "",
                    tax_id = "",
                },
                lines = new[]
                {
                    new
                    {
                        description = "Hosting",
                        quantity = 2.500m,
                        unit_price = 0.0125m,
                        net = 0.03m,
                    },
                },
            }
        );
}
