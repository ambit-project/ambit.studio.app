using Studio.Gateway.Limits;

namespace Studio.Gateway.Features.SigningIn;

/// <summary>
/// Of failed sign-ins. The pause after five wrong passwords protects one account, and this protects against trying one
/// password on many accounts.
/// </summary>
internal sealed class SignInLimit : FailureLimit;
