// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, lib/google_sign_in.dart (GoogleSignInAccount),
// lib/src/identity_types.dart, lib/src/token_types.dart, lib/src/event_types.dart; google_sign_in_platform_interface 3.1.0, lib/src/types.dart
// (GoogleSignInException, GoogleSignInExceptionCode) (approximate)

namespace Plumix.GoogleSignIn;

/// <summary>
/// Who a Google user is. Equivalent to google_sign_in's <c>GoogleIdentity</c>.
/// Do not send <see cref="Id"/> or <see cref="Email"/> to a backend as proof of who signed in: send the ID token
/// (<see cref="GoogleSignInAuthentication.IdToken"/>), which it can verify.
/// </summary>
public interface IGoogleIdentity
{
    /// <summary>The stable id of the Google account: the key to store a user under.</summary>
    string Id { get; }

    /// <summary>The account's email address. It can change: key users by <see cref="Id"/>.</summary>
    string Email { get; }

    /// <summary>The user's name, when Google shares it.</summary>
    string? DisplayName { get; }

    /// <summary>The profile picture's URL, when there is one.</summary>
    string? PhotoUrl { get; }
}

/// <summary>
/// A signed-in Google user. Equivalent to google_sign_in's <c>GoogleSignInAccount</c>. The platforms keep one signed-in
/// user at a time: sign out before authenticating another one.
/// </summary>
public sealed class GoogleSignInAccount : IGoogleIdentity, IEquatable<GoogleSignInAccount>
{
    private readonly AuthenticationTokenData _tokens;

    internal GoogleSignInAccount(GoogleSignInUserData user, AuthenticationTokenData tokens)
    {
        DisplayName = user.DisplayName;
        Email = user.Email;
        Id = user.Id;
        PhotoUrl = user.PhotoUrl;
        _tokens = tokens;
    }

    /// <summary>The user's name, when Google shares it.</summary>
    public string? DisplayName { get; }

    /// <summary>The account's email address.</summary>
    public string Email { get; }

    /// <summary>The stable Google account id (the ID token's <c>sub</c>).</summary>
    public string Id { get; }

    /// <summary>The profile picture's URL, when there is one.</summary>
    public string? PhotoUrl { get; }

    /// <summary>The tokens of this sign-in, as they were at that moment: use them right away, they expire.</summary>
    public GoogleSignInAuthentication Authentication => new(_tokens.IdToken);

    /// <summary>A client that requests access tokens and server auth codes for this user.</summary>
    public GoogleSignInAuthorizationClient AuthorizationClient => new(this);

    /// <inheritdoc />
    public bool Equals(GoogleSignInAccount? other) => other is not null
        && DisplayName == other.DisplayName && Email == other.Email && Id == other.Id && PhotoUrl == other.PhotoUrl
        && _tokens.IdToken == other._tokens.IdToken;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is GoogleSignInAccount other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(DisplayName, Email, Id, PhotoUrl, _tokens.IdToken);

    /// <inheritdoc />
    public override string ToString() =>
        $"GoogleSignInAccount:{{displayName: {DisplayName ?? "null"}, email: {Email}, id: {Id}, "
        + $"photoUrl: {PhotoUrl ?? "null"}}}";
}

/// <summary>The tokens of an authentication. Equivalent to <c>GoogleSignInAuthentication</c>.</summary>
/// <param name="IdToken">The OpenID Connect ID token that identifies the user to a backend.</param>
public sealed record GoogleSignInAuthentication(string? IdToken)
{
    /// <inheritdoc />
    public override string ToString() => $"GoogleSignInAuthentication: {IdToken ?? "null"}";
}

/// <summary>The tokens of a client authorization. Equivalent to <c>GoogleSignInClientAuthorization</c>.</summary>
/// <param name="AccessToken">The OAuth 2.0 access token for Google's APIs.</param>
public sealed record GoogleSignInClientAuthorization(string AccessToken)
{
    /// <inheritdoc />
    public override string ToString() => $"GoogleSignInClientAuthorization: {AccessToken}";
}

/// <summary>The tokens of a server authorization. Equivalent to <c>GoogleSignInServerAuthorization</c>.</summary>
/// <param name="ServerAuthCode">The one-time code a backend exchanges for its own access and refresh tokens.</param>
public sealed record GoogleSignInServerAuthorization(string ServerAuthCode)
{
    /// <inheritdoc />
    public override string ToString() => $"GoogleSignInServerAuthorization: {ServerAuthCode}";
}

/// <summary>Something that happened to the signed-in user. Equivalent to <c>GoogleSignInAuthenticationEvent</c>.</summary>
public abstract record GoogleSignInAuthenticationEvent;

/// <summary>A user signed in. Equivalent to <c>GoogleSignInAuthenticationEventSignIn</c>.</summary>
/// <param name="User">The user that was authenticated.</param>
public sealed record GoogleSignInAuthenticationEventSignIn(GoogleSignInAccount User) : GoogleSignInAuthenticationEvent;

/// <summary>The user signed out. Equivalent to <c>GoogleSignInAuthenticationEventSignOut</c>.</summary>
public sealed record GoogleSignInAuthenticationEventSignOut : GoogleSignInAuthenticationEvent;

/// <summary>Why a Google sign-in failed. Equivalent to <c>GoogleSignInExceptionCode</c>.</summary>
public enum GoogleSignInExceptionCode
{
    /// <summary>A failure without a more specific code; see the description.</summary>
    UnknownError,

    /// <summary>The user cancelled.</summary>
    Canceled,

    /// <summary>Interrupted for a reason other than the user cancelling.</summary>
    Interrupted,

    /// <summary>The app's client is misconfigured (a missing or wrong client id).</summary>
    ClientConfigurationError,

    /// <summary>The platform's sign-in provider is missing or misconfigured (or the platform has none).</summary>
    ProviderConfigurationError,

    /// <summary>Sign-in needed to show UI and could not (no activity or window in front).</summary>
    UiUnavailable,

    /// <summary>The operation was for a user other than the signed-in one.</summary>
    UserMismatch
}

/// <summary>A failed Google sign-in operation. Equivalent to <c>GoogleSignInException</c>.</summary>
public sealed class GoogleSignInException : Exception
{
    /// <summary>Creates the exception.</summary>
    public GoogleSignInException(GoogleSignInExceptionCode code, string? description = null, object? details = null)
        : base($"GoogleSignInException(code {code}, {description ?? "null"}, {details ?? "null"})")
    {
        Code = code;
        Description = description;
        Details = details;
    }

    /// <summary>Why it failed.</summary>
    public GoogleSignInExceptionCode Code { get; }

    /// <summary>A human-readable description, for developers.</summary>
    public string? Description { get; }

    /// <summary>Platform details, when there are any.</summary>
    public object? Details { get; }
}
