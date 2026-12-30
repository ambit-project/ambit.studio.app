using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Studio.Gateway.Features.SigningIn;

internal sealed class PasswordOptions
{
    /// <summary>Of PBKDF2 with SHA-512. More takes longer, for us and for whoever guesses.</summary>
    [ConfigurationKeyName("PASSWORD_ITERATIONS")]
    [Range(1, 10_000_000)]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public int Iterations { get; init; } = 210_000;
}

/// <summary>Slow on purpose, so never used while holding a connection to the database.</summary>
internal sealed class Passwords
{
    private const int MinLength = 12;
    private const int MaxLength = 128;

    /// <summary>Without characters that look alike, because somebody will read it aloud.</summary>
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    private readonly PasswordHasher<object> _hasher;
    private readonly string _hashOfNobody;

    public Passwords(IOptions<PasswordOptions> options)
    {
        _hasher = new PasswordHasher<object>(
            Options.Create(new PasswordHasherOptions { IterationCount = options.Value.Iterations })
        );
        _hashOfNobody = Hash("nobody");
    }

    public string Hash(string password) => _hasher.HashPassword(this, password);

    /// <summary>Without a hash it takes the same time and the answer is always no.</summary>
    public bool Matches(string password, string? hash) =>
        password.Length <= MaxLength
        && _hasher.VerifyHashedPassword(this, hash ?? _hashOfNobody, password) != PasswordVerificationResult.Failed
        && hash is not null;

    /// <summary>For example k7wq-m3xe-9tbn-ch4z.</summary>
    public static string NewTemporary() =>
        string.Join('-', Enumerable.Range(0, 4).Select(_ => RandomNumberGenerator.GetString(Alphabet, 4)));

    /// <summary>What is wrong with a password that a person has chosen, or null.</summary>
    public static string? Check(string password) =>
        password.Length switch
        {
            < MinLength => $"A password has at least {MinLength} characters.",
            > MaxLength => $"A password has at most {MaxLength} characters.",
            _ => null,
        };
}
