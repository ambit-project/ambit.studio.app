using System.Globalization;
using System.Text.Json;
using NpgsqlTypes;

namespace App.SqlContract.Values;

/// <summary>
/// How a type of PostgreSQL looks in C#, in JSON and in the address. What is not here cannot be in a contract: timestamp
/// without a time zone, float, money and json are left out on purpose.
/// </summary>
/// <param name="Expected">For a person who sent something else.</param>
internal sealed record Scalar(
    NpgsqlDbType DbType,
    Type ClrType,
    string JsonType,
    string? Format,
    string Expected,
    Func<string, object> Parse,
    Func<JsonElement, object> Read
)
{
    private const string DateFormat = "yyyy-MM-dd";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private static readonly Dictionary<string, Scalar> Known = new()
    {
        ["uuid"] = new(NpgsqlDbType.Uuid, typeof(Guid), "string", "uuid", "a UUID", text => Guid.Parse(text)),
        ["text"] = Text(NpgsqlDbType.Text),
        ["varchar"] = Text(NpgsqlDbType.Varchar),
        ["bpchar"] = Text(NpgsqlDbType.Char),
        ["date"] = new(NpgsqlDbType.Date, typeof(DateOnly), "string", "date", $"a date like {DateFormat}", text =>
            DateOnly.ParseExact(text, DateFormat, Culture)
        ),
        ["timestamptz"] = new(
            NpgsqlDbType.TimestampTz,
            typeof(DateTime),
            "string",
            "date-time",
            "a date and time like 2026-01-31T12:00:00Z",
            text => DateTimeOffset.Parse(text, Culture, DateTimeStyles.AssumeUniversal).UtcDateTime
        ),
        ["numeric"] = Number(NpgsqlDbType.Numeric, "number", "decimal", Parsed<decimal>, json => json.GetDecimal()),
        ["int2"] = Number(NpgsqlDbType.Smallint, "integer", "int32", Parsed<short>, json => json.GetInt16()),
        ["int4"] = Number(NpgsqlDbType.Integer, "integer", "int32", Parsed<int>, json => json.GetInt32()),
        ["int8"] = Number(NpgsqlDbType.Bigint, "integer", "int64", Parsed<long>, json => json.GetInt64()),
        ["bool"] = new(
            NpgsqlDbType.Boolean,
            typeof(bool),
            "boolean",
            null,
            "true or false",
            text => bool.Parse(text),
            json => json.GetBoolean()
        ),
        ["bytea"] = new(
            NpgsqlDbType.Bytea,
            typeof(byte[]),
            "string",
            "byte",
            "a text in base64",
            Convert.FromBase64String
        ),
        ["jsonb"] = new(
            NpgsqlDbType.Jsonb,
            typeof(string),
            "",
            null,
            "any JSON",
            text => text,
            json => json.GetRawText()
        ),
    };

    /// <summary>In JSON it is a text, the same as in the address.</summary>
    private Scalar(
        NpgsqlDbType dbType,
        Type clrType,
        string jsonType,
        string? format,
        string expected,
        Func<string, object> parse
    )
        : this(dbType, clrType, jsonType, format, expected, parse, json => parse(json.GetString()!)) { }

    public static Scalar? Find(string name) => Known.GetValueOrDefault(name);

    public static Scalar Of(string name) => Known[name];

    /// <summary>The text that <see cref="Parse"/> and PostgreSQL both understand.</summary>
    public static string Write(object value) =>
        value switch
        {
            DateOnly date => date.ToString(DateFormat, Culture),
            DateTime time => time.ToString("O", Culture),
            byte[] bytes => $"\\x{Convert.ToHexString(bytes)}",
            IFormattable number => number.ToString(null, Culture),
            _ => value.ToString()!,
        };

    private static Scalar Text(NpgsqlDbType type) => new(type, typeof(string), "string", null, "a text", text => text);

    private static Scalar Number<T>(
        NpgsqlDbType type,
        string jsonType,
        string format,
        Func<string, T> parse,
        Func<JsonElement, T> read
    )
        where T : struct =>
        new(
            type,
            typeof(T),
            jsonType,
            format,
            jsonType == "integer" ? "a whole number" : "a number",
            text => parse(text),
            json => read(json)
        );

    private static T Parsed<T>(string text)
        where T : ISpanParsable<T>, System.Numerics.INumberBase<T> =>
        T.Parse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, Culture);
}
