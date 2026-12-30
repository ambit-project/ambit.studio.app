using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Studio.Gateway.Sessions;

/// <summary>The token in the cookie: 32 random bytes as base64url. It never leaves the gateway in any other way.</summary>
internal static class SessionToken
{
    private const int Bytes = 32;

    public static string New() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes));

    /// <summary>False for anything that could not have been issued, so it is never looked up.</summary>
    public static bool IsWellFormed(string token) => Base64Url.IsValid(token, out var decoded) && decoded == Bytes;

    /// <summary>All that the database and the services know, so a copy of the table opens no session.</summary>
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
