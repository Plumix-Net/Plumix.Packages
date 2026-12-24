// Dart parity source (reference): pub.dev/packages/google_sign_in_platform_interface 3.1.0,
// lib/google_sign_in_platform_interface.dart, lib/src/types.dart (approximate)

namespace Plumix.GoogleSignIn;

/// <summary>
/// The platform side of <see cref="GoogleSignIn"/>. The package sets <see cref="Instance"/> to the implementation of
/// the platform it was built for; tests replace it with a fake. Equivalent to <c>GoogleSignInPlatform</c>.
/// </summary>
public abstract class GoogleSignInPlatform
{
    /// <summary>The implementation in use.</summary>
    public static GoogleSignInPlatform Instance { get; set; } = CreateDefault();

    /// <summary>
    /// The platform's own authentication events, for one that signs users in or out other than through
    /// <see cref="AttemptLightweightAuthenticationAsync"/>, <see cref="AuthenticateAsync"/> and
    /// <see cref="SignOutAsync"/>; it then reports those too. Null (the default): <see cref="GoogleSignIn"/> raises the
    /// events from these calls itself. Failures are <see cref="AuthenticationEventException"/> values, never
    /// <see cref="IObserver{T}.OnError"/>.
    /// </summary>
    public virtual IObservable<AuthenticationEvent>? AuthenticationEvents => null;

    /// <summary>Sets the client up; called before anything else.</summary>
    public abstract Task InitAsync(InitParameters parameters);

    /// <summary>
    /// Signs in a returning user with minimal interaction; the task gives null when nobody is signed in. Returns null
    /// instead of a task when the platform can only report a sign-in through <see cref="AuthenticationEvents"/>.
    /// </summary>
    public abstract Task<AuthenticationResults?>? AttemptLightweightAuthenticationAsync(
        AttemptLightweightAuthenticationParameters parameters);

    /// <summary>Whether <see cref="AuthenticateAsync"/> is supported.</summary>
    public abstract bool SupportsAuthenticate();

    /// <summary>Shows the sign-in UI.</summary>
    public abstract Task<AuthenticationResults> AuthenticateAsync(AuthenticateParameters parameters);

    /// <summary>Whether authorization calls that may show UI have to be made from a user interaction.</summary>
    public abstract bool AuthorizationRequiresUserInteraction();

    /// <summary>
    /// The access token for the scopes. Null only when the user would have to be asked and the request does not allow
    /// it; any other failure throws.
    /// </summary>
    public abstract Task<ClientAuthorizationTokenData?> ClientAuthorizationTokensForScopesAsync(
        ClientAuthorizationTokensForScopesParameters parameters);

    /// <summary>
    /// The server auth code for the scopes. Null when the user would have to be asked and the request does not allow
    /// it, or when the platform has no code to give; any other failure throws.
    /// </summary>
    public abstract Task<ServerAuthorizationTokenData?> ServerAuthorizationTokensForScopesAsync(
        ServerAuthorizationTokensForScopesParameters parameters);

    /// <summary>Drops an access token from the platform's caches.</summary>
    /// <exception cref="NotImplementedException">The platform does not override it.</exception>
    public virtual Task ClearAuthorizationTokenAsync(ClearAuthorizationTokenParams parameters) =>
        throw new NotImplementedException("ClearAuthorizationTokenAsync() has not been implemented.");

    /// <summary>Signs out.</summary>
    public abstract Task SignOutAsync(SignOutParams parameters);

    /// <summary>Revokes everything the signed-in users granted and signs them out.</summary>
    public abstract Task DisconnectAsync(DisconnectParams parameters);

#pragma warning disable CA1859 // the return type is the abstraction on purpose: each TFM returns another class
    private static GoogleSignInPlatform CreateDefault() =>
#if ANDROID
        new GoogleSignInAndroid(new GoogleSignInAndroidApi());
#elif IOS
        new GoogleSignInIos(new GidSignIn(new GidSignInHost(), new HttpClient(), TimeProvider.System));
#else
        new UnsupportedGoogleSignIn();
#endif
#pragma warning restore CA1859
}

/// <summary>The parameters of <see cref="GoogleSignInPlatform.InitAsync"/>.</summary>
/// <param name="ClientId">This platform's OAuth client id; null takes it from a configuration file.</param>
/// <param name="ServerClientId">The backend's (web) client id; null takes it from a configuration file.</param>
/// <param name="Nonce">A nonce for the ID token.</param>
/// <param name="HostedDomain">A Google Workspace domain to restrict accounts to.</param>
public sealed record InitParameters(string? ClientId = null, string? ServerClientId = null, string? Nonce = null,
    string? HostedDomain = null);

/// <summary>The parameters of a lightweight authentication (none yet).</summary>
public sealed record AttemptLightweightAuthenticationParameters;

/// <summary>The parameters of <see cref="GoogleSignInPlatform.AuthenticateAsync"/>.</summary>
/// <param name="ScopeHint">Scopes the app will ask for right after, for a platform that can ask together with the
/// sign-in.</param>
public sealed record AuthenticateParameters(IReadOnlyList<string> ScopeHint)
{
    /// <summary>No scope hint.</summary>
    public AuthenticateParameters() : this([])
    {
    }
}

/// <summary>What both authorization calls ask for.</summary>
/// <param name="Scopes">The scopes to authorize.</param>
/// <param name="UserId">The account to authorize; null lets the platform pick it (the signed-in one, or asking).</param>
/// <param name="Email">The account's email; given together with <paramref name="UserId"/>.</param>
/// <param name="PromptIfUnauthorized">Whether UI may be shown when the scopes are not authorized yet. A platform that
/// cannot tell in advance fails rather than show UI against a false here.</param>
public sealed record AuthorizationRequestDetails(IReadOnlyList<string> Scopes, string? UserId, string? Email,
    bool PromptIfUnauthorized);

/// <summary>The parameters of <see cref="GoogleSignInPlatform.ClientAuthorizationTokensForScopesAsync"/>.</summary>
/// <param name="Request">The authorization request.</param>
public sealed record ClientAuthorizationTokensForScopesParameters(AuthorizationRequestDetails Request);

/// <summary>The parameters of <see cref="GoogleSignInPlatform.ServerAuthorizationTokensForScopesAsync"/>.</summary>
/// <param name="Request">The authorization request.</param>
public sealed record ServerAuthorizationTokensForScopesParameters(AuthorizationRequestDetails Request);

/// <summary>The parameters of <see cref="GoogleSignInPlatform.ClearAuthorizationTokenAsync"/>.</summary>
/// <param name="AccessToken">The access token to drop.</param>
public sealed record ClearAuthorizationTokenParams(string AccessToken);

/// <summary>The parameters of <see cref="GoogleSignInPlatform.SignOutAsync"/> (none yet).</summary>
public sealed record SignOutParams;

/// <summary>The parameters of <see cref="GoogleSignInPlatform.DisconnectAsync"/> (none yet).</summary>
public sealed record DisconnectParams;

/// <summary>Who signed in and the tokens.</summary>
/// <param name="User">The user.</param>
/// <param name="AuthenticationTokens">The tokens.</param>
public sealed record AuthenticationResults(GoogleSignInUserData User, AuthenticationTokenData AuthenticationTokens);

/// <summary>A user as the platform reports it.</summary>
/// <param name="Email">The email address.</param>
/// <param name="Id">The stable account id (<c>sub</c>).</param>
/// <param name="DisplayName">The name.</param>
/// <param name="PhotoUrl">The profile picture.</param>
public sealed record GoogleSignInUserData(string Email, string Id, string? DisplayName = null, string? PhotoUrl = null);

/// <summary>The tokens of an authentication.</summary>
/// <param name="IdToken">The ID token.</param>
public sealed record AuthenticationTokenData(string? IdToken);

/// <summary>The tokens of an authorization for the app itself.</summary>
/// <param name="AccessToken">The OAuth 2.0 access token.</param>
public sealed record ClientAuthorizationTokenData(string AccessToken);

/// <summary>The tokens of an authorization for a backend.</summary>
/// <param name="ServerAuthCode">The code the backend exchanges for tokens.</param>
public sealed record ServerAuthorizationTokenData(string ServerAuthCode);

/// <summary>An event of <see cref="GoogleSignInPlatform.AuthenticationEvents"/>.</summary>
public abstract record AuthenticationEvent;

/// <summary>A user signed in.</summary>
/// <param name="User">The user.</param>
/// <param name="AuthenticationTokens">The tokens.</param>
public sealed record AuthenticationEventSignIn(GoogleSignInUserData User, AuthenticationTokenData AuthenticationTokens)
    : AuthenticationEvent;

/// <summary>The user signed out. Implicit sign-outs (a revoked grant, a timeout) may come without one.</summary>
public sealed record AuthenticationEventSignOut : AuthenticationEvent;

/// <summary>An authentication failed.</summary>
/// <param name="Exception">The failure.</param>
public sealed record AuthenticationEventException(GoogleSignInException Exception) : AuthenticationEvent;
