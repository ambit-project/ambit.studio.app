using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using System.Text.Unicode;
using App.Files;
using Fluid;
using Fluid.Values;

namespace Studio.Jobs.Worker.Offers;

/// <summary>Template/offer.liquid with the content of an offer. A name that the template does not find is an error, not an empty place.</summary>
public sealed class OfferTemplate
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    private readonly TemplateOptions _options = new TemplateOptionsBuilder()
        .WithStrictVariables()
        .WithStrictFilters()
        .WithCultureInfo(Culture)
        .AddFilter("day", (input, _, context) => Text(Day(input.ToStringValue(context))))
        .AddFilter("cents", (input, _, context) => Text(Number(input, context, "#,##0.00")))
        // A price may be less than a cent, e.g. of one message.
        .AddFilter("price", (input, _, context) => Text(Number(input, context, "#,##0.00##")))
        .AddFilter("quantity", (input, _, context) => Text(Number(input, context, "#,##0.###")))
        .Build();

    private readonly IFluidTemplate _template = new FluidParser().Parse(
        System.Text.Encoding.UTF8.GetString(Read("offer.liquid"))
    );

    private readonly string _cover = AddressOf(new StoredFile(Read("cover.jpg"), PictureHeader.Jpeg));

    /// <summary>One HTML document with its pictures inside.</summary>
    /// <param name="content">From <c>crm.offer_content</c>.</param>
    /// <param name="logo">Of the company, if it has one.</param>
    public async Task<string> WriteAsync(string content, StoredFile? logo)
    {
        var offer = JsonNode.Parse(content)!;
        var context = new TemplateContext(_options);
        context.SetValue("offer", offer);
        context.SetValue("cover", _cover);
        context.SetValue("logo", logo is null ? "" : AddressOf(logo));
        context.SetValue("name_size", SizeOf((string)offer["company"]!["name"]!));
        return await _template.RenderAsync(context, Encoder);
    }

    /// <summary>A class in the template. The longest name has 200 characters, and has to fit below the photograph.</summary>
    private static string SizeOf(string name) =>
        name.Length switch
        {
            > 90 => " very-long",
            > 32 => " long",
            _ => "",
        };

    private static string Day(string day) =>
        DateOnly.ParseExact(day, "yyyy-MM-dd", Culture).ToString("d MMM yyyy", Culture);

    private static string Number(FluidValue value, TemplateContext context, string format) =>
        value.ToNumberValue(context).ToString(format, Culture);

    private static ValueTask<FluidValue> Text(string text) => new(StringValue.Create(text));

    private static string AddressOf(StoredFile file) =>
        $"data:{file.ContentType};base64,{Convert.ToBase64String(file.Content)}";

    private static byte[] Read(string name)
    {
        using var file = typeof(OfferTemplate).Assembly.GetManifestResourceStream(
            $"{typeof(OfferTemplate).Namespace}.Template.{name}"
        )!;
        using var content = new MemoryStream();
        file.CopyTo(content);
        return content.ToArray();
    }
}
