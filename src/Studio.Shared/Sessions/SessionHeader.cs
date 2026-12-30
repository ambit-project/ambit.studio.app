using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;

namespace Studio.Shared.Sessions;

/// <summary>
/// How the gateway tells a service whose request it is: the SHA-256 of the token, never the token. Whoever can reach a
/// service directly could use the hash as a key, so it must not get to a log.
/// </summary>
public static class SessionHeader
{
    public const string Name = "X-Session-Hash";

    public static string Format(byte[] tokenHash) => Convert.ToHexStringLower(tokenHash);

    /// <summary>Null for anything that is not a hash, so it is never looked up.</summary>
    public static byte[]? Read(HttpRequest request)
    {
        var hash = new byte[SHA256.HashSizeInBytes];
        return
            request.Headers[Name] is [{ Length: SHA256.HashSizeInBytes * 2 } text]
            && Convert.FromHexString(text, hash, out _, out _) == System.Buffers.OperationStatus.Done
            ? hash
            : null;
    }
}
