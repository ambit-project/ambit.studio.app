using System.Text.Json;
using System.Text.Json.Serialization;

namespace Studio.Gateway.Features.Accounts;

/// <summary>Only names, for the form. What a role allows is in the table auth.role_permissions.</summary>
[JsonConverter(typeof(AccountRoleJson))]
internal enum AccountRole
{
    Admin,
    Sales,
    SalesManager,
    Delivery,
    Accountant,
    Marketing,
    Presales,
}

/// <summary>The same names as in the database.</summary>
internal sealed class AccountRoleJson()
    : JsonStringEnumConverter<AccountRole>(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false);

internal static class AccountRoles
{
    private static readonly Dictionary<string, AccountRole> ByCode = Enum.GetValues<AccountRole>()
        .ToDictionary(role => role.Code);

    public static AccountRole Parse(string code) => ByCode[code];

    extension(AccountRole role)
    {
        public string Code => JsonNamingPolicy.SnakeCaseLower.ConvertName(role.ToString());
    }
}
