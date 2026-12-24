// Dart parity source (reference): pub.dev/packages/sign_in_with_apple_platform_interface 2.0.0,
// lib/authorization_credential.dart, lib/credential_state.dart (approximate)

namespace Plumix.SignInWithApple;

/// <summary>
/// The result of a successful Apple ID authorization. Validate <see cref="AuthorizationCode"/> with Apple from your
/// backend before you treat the user as signed in. Equivalent to <c>AuthorizationCredentialAppleID</c>.
/// </summary>
/// <param name="UserIdentifier">The stable user identifier (the identity token's <c>sub</c>). Always set on iOS, never
/// on Android.</param>
/// <param name="GivenName">The first name; only on the app's first authorization, when asked for.</param>
/// <param name="FamilyName">The last name; only on the first authorization, when asked for.</param>
/// <param name="Email">The email; only on the first authorization, when asked for (the identity token carries it every
/// time).</param>
/// <param name="AuthorizationCode">A one-time code (valid five minutes) the backend can exchange with Apple.</param>
/// <param name="IdentityToken">The JWT Apple signed for this app.</param>
/// <param name="State">The request's state, unmodified by Apple.</param>
public sealed record AuthorizationCredentialAppleID(string? UserIdentifier, string? GivenName, string? FamilyName,
    string? Email, string AuthorizationCode, string? IdentityToken, string? State)
{
    /// <summary>The user's fields and the state; of the identity token only whether it is set.</summary>
    public override string ToString() =>
        $"AuthorizationCredentialAppleID({UserIdentifier ?? "null"}, {GivenName ?? "null"}, {FamilyName ?? "null"}, " +
        $"{Email ?? "null"}, [identityToken set: {(IdentityToken is not null ? "true" : "false")}], {State ?? "null"})";
}

/// <summary>
/// A username and password from the user's Keychain, saved for the website associated with the app. Equivalent to
/// <c>AuthorizationCredentialPassword</c>.
/// </summary>
/// <param name="Username">The username.</param>
/// <param name="Password">The password.</param>
public sealed record AuthorizationCredentialPassword(string Username, string Password)
{
    /// <summary>The username; the password is redacted.</summary>
    public override string ToString() => $"AuthorizationCredentialPassword({Username}, [REDACTED password])";
}

/// <summary>The state of a user's Apple ID credential for this app. Equivalent to <c>CredentialState</c>.</summary>
public enum CredentialState
{
    /// <summary>The user is authorized.</summary>
    Authorized,

    /// <summary>The user revoked the authorization (signed out of the app in Settings).</summary>
    Revoked,

    /// <summary>No credential for the identifier.</summary>
    NotFound
}
