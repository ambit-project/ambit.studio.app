using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Studio.Testing.People;

/// <summary>Of people who sign in during a test.</summary>
public static class SamplePassword
{
    public const string Value = "correct horse battery";

    /// <summary>Quick on purpose.</summary>
    public static string Hash { get; } =
        new PasswordHasher<string>(Options.Create(new PasswordHasherOptions { IterationCount = 1 })).HashPassword(
            Value,
            Value
        );
}
