// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, lib/google_sign_in.dart (approximate)

using System.Runtime.ExceptionServices;

namespace Plumix.GoogleSignIn;

/// <summary>
/// Signs the user in with their Google account, gives the app an OpenID Connect ID token for its backend and, through
/// <see cref="AuthorizationClient"/>, access tokens and server auth codes for Google API scopes.
/// Call <see cref="InitializeAsync"/> once, then <see cref="AuthenticateAsync"/> from a button (or
/// <see cref="AttemptLightweightAuthenticationAsync"/> at start for a returning user).
///
/// Equivalent to google_sign_in's <c>GoogleSignIn</c> (7.x API). Android: Credential Manager's "Sign in with Google"
/// (<c>serverClientId</c> — the web client id — is required and becomes the ID token's audience) and the Google
/// Identity authorization client. iOS: Google's OAuth 2.0 with PKCE in <c>ASWebAuthenticationSession</c>, as the
/// GoogleSignIn SDK does (<c>clientId</c> — the iOS client id — is required; the redirect uses its reversed form as the
/// URL scheme, which needs no Info.plist entry). Other platforms throw <see cref="GoogleSignInException"/> with
/// <see cref="GoogleSignInExceptionCode.ProviderConfigurationError"/>.
///
/// Deviation: Dart's <c>authenticationEvents</c> stream is two events, <see cref="AuthenticationEvent"/> and
/// <see cref="AuthenticationError"/> (a Dart stream goes on after an error, an <see cref="IObservable{T}"/> may not).
/// They are raised on the synchronization context the sign-in was called from.
/// </summary>
#pragma warning disable CA1822 // instance members on purpose: the API is GoogleSignIn.Instance.X, as in Dart
public sealed class GoogleSignIn
{
    private GoogleSignIn()
    {
    }

    /// <summary>The single instance, as <c>GoogleSignIn.instance</c>.</summary>
    public static GoogleSignIn Instance { get; } = new();

    // Whether this class raises the events from its own calls: true when the platform reports none of its own
    // (Dart: _createAuthenticationStreamEvents). Set by InitializeAsync, so nothing is raised before it.
    private bool _createEvents;
    private IDisposable? _platformEvents;

    /// <summary>A sign-in or a sign-out happened. Raised only after <see cref="InitializeAsync"/>.</summary>
    public event EventHandler<GoogleSignInAuthenticationEvent>? AuthenticationEvent;

    /// <summary>A sign-in failed. Raised only after <see cref="InitializeAsync"/>, for every failure — also those
    /// <see cref="AttemptLightweightAuthenticationAsync"/> does not throw.</summary>
    public event EventHandler<GoogleSignInException>? AuthenticationError;

    /// <summary>
    /// A client that requests authorization for whichever user the platform picks: the signed-in one, or the user
    /// chosen in a combined sign-in and consent. Prefer <see cref="GoogleSignInAccount.AuthorizationClient"/>: this one
    /// gives tokens without telling whose they are.
    /// </summary>
    public GoogleSignInAuthorizationClient AuthorizationClient => new(null);

    /// <summary>
    /// Sets the client up. Call it exactly once and await it before anything else.
    /// </summary>
    /// <param name="clientId">The OAuth client id of this app's platform. Required on iOS, here or as <c>CLIENT_ID</c>
    /// of GoogleService-Info.plist or <c>GIDClientID</c> of Info.plist; ignored on Android, which identifies the app by
    /// its package and signing key.</param>
    /// <param name="serverClientId">The web client id of the backend that verifies the ID token. Required on Android
    /// (here or as the <c>default_web_client_id</c> string google-services.json produces), where it is the token's
    /// audience. On both platforms <see cref="GoogleSignInAuthorizationClient.AuthorizeServerAsync"/> needs it.</param>
    /// <param name="nonce">A nonce put into the ID token.</param>
    /// <param name="hostedDomain">Restricts sign-in to accounts of this Google Workspace domain.</param>
    public async Task InitializeAsync(string? clientId = null, string? serverClientId = null, string? nonce = null,
        string? hostedDomain = null)
    {
        var platform = GoogleSignInPlatform.Instance;
        await platform.InitAsync(new InitParameters(clientId, serverClientId, nonce, hostedDomain));

        _platformEvents?.Dispose();
        var events = platform.AuthenticationEvents;
        _createEvents = events is null;
        _platformEvents = events?.Subscribe(new PlatformEvents(this));
    }

    /// <summary>
    /// Signs in a returning user with as little interaction as the platform allows (Android: an account that signed in
    /// before, or the account chooser; iOS: the session saved in the Keychain). The task gives null when there is
    /// nobody to sign in.
    /// </summary>
    /// <param name="reportAllExceptions">Also throw for cancellation, interruption and missing UI (otherwise those
    /// give null).</param>
    /// <returns>
    /// Null instead of a task when the platform cannot tell that nobody signed in: the app then shows its signed-out
    /// state and waits for <see cref="AuthenticationEvent"/> (Dart: the web's FedCM). The Android and iOS
    /// implementations always return a task.
    /// </returns>
    public Task<GoogleSignInAccount?>? AttemptLightweightAuthenticationAsync(bool reportAllExceptions = false)
    {
        Task<AuthenticationResults?>? attempt;
        try
        {
            attempt = GoogleSignInPlatform.Instance.AttemptLightweightAuthenticationAsync(
                new AttemptLightweightAuthenticationParameters());
        }
        catch (Exception e)
        {
            // A platform that fails before its first await: reported through the task all the same
            attempt = Task.FromException<AuthenticationResults?>(e);
        }

        return attempt is null ? null : ResolveLightweightAuthenticationAsync(attempt, reportAllExceptions);
    }

    /// <summary>Whether <see cref="AuthenticateAsync"/> works on this platform.</summary>
    public bool SupportsAuthenticate() => GoogleSignInPlatform.Instance.SupportsAuthenticate();

    /// <summary>
    /// Whether authorization calls that may show UI have to be made from a user interaction, such as a button press,
    /// on this platform. False on Android and iOS.
    /// </summary>
    public bool AuthorizationRequiresUserInteraction() =>
        GoogleSignInPlatform.Instance.AuthorizationRequiresUserInteraction();

    /// <summary>
    /// Shows the platform's Google sign-in and returns the signed-in account.
    /// </summary>
    /// <param name="scopeHint">Scopes the app will ask for right after. A platform with a combined sign-in and consent
    /// (iOS) asks for them now, the others ignore them: still check with
    /// <see cref="GoogleSignInAuthorizationClient.AuthorizationForScopesAsync"/>.</param>
    /// <exception cref="GoogleSignInException">Cancelled, misconfigured or failed.</exception>
    public async Task<GoogleSignInAccount> AuthenticateAsync(IReadOnlyList<string>? scopeHint = null)
    {
        try
        {
            var result = await GoogleSignInPlatform.Instance.AuthenticateAsync(
                new AuthenticateParameters(scopeHint ?? []));
            return SignedIn(result);
        }
        catch (GoogleSignInException e)
        {
            Failed(e);
            throw;
        }
    }

    /// <summary>Signs out: the next lightweight authentication will not pick the account by itself.</summary>
    public Task SignOutAsync()
    {
        SignedOut();
        return GoogleSignInPlatform.Instance.SignOutAsync(new SignOutParams());
    }

    /// <summary>Signs out and revokes everything the user granted this app.</summary>
    public Task DisconnectAsync()
    {
        // Disconnecting also signs out
        SignedOut();
        return GoogleSignInPlatform.Instance.DisconnectAsync(new DisconnectParams());
    }

    private async Task<GoogleSignInAccount?> ResolveLightweightAuthenticationAsync(
        Task<AuthenticationResults?> attempt, bool reportAllExceptions)
    {
        try
        {
            return await attempt is { } result ? SignedIn(result) : null;
        }
        catch (GoogleSignInException e)
        {
            Failed(e);

            if (reportAllExceptions || e.Code is not (GoogleSignInExceptionCode.Canceled
                    or GoogleSignInExceptionCode.Interrupted or GoogleSignInExceptionCode.UiUnavailable))
                throw;

            return null;
        }
    }

    private GoogleSignInAccount SignedIn(AuthenticationResults result)
    {
        var account = new GoogleSignInAccount(result.User, result.AuthenticationTokens);
        if (_createEvents)
            AuthenticationEvent?.Invoke(this, new GoogleSignInAuthenticationEventSignIn(account));
        return account;
    }

    private void SignedOut()
    {
        if (_createEvents)
            AuthenticationEvent?.Invoke(this, new GoogleSignInAuthenticationEventSignOut());
    }

    private void Failed(GoogleSignInException e)
    {
        if (_createEvents)
            AuthenticationError?.Invoke(this, e);
    }

    /// <summary>Translates the platform's own events (Dart: <c>_translateAuthenticationEvent</c>).</summary>
    private sealed class PlatformEvents(GoogleSignIn owner) : IObserver<AuthenticationEvent>
    {
        public void OnNext(AuthenticationEvent value)
        {
            switch (value)
            {
                case AuthenticationEventSignIn signIn:
                    owner.AuthenticationEvent?.Invoke(owner, new GoogleSignInAuthenticationEventSignIn(
                        new GoogleSignInAccount(signIn.User, signIn.AuthenticationTokens)));
                    break;
                case AuthenticationEventSignOut:
                    owner.AuthenticationEvent?.Invoke(owner, new GoogleSignInAuthenticationEventSignOut());
                    break;
                case AuthenticationEventException failure:
                    owner.AuthenticationError?.Invoke(owner, failure.Exception);
                    break;
            }
        }

        // Platforms report failures as AuthenticationEventException; anything here is a bug of the platform's
        public void OnError(Exception error) => ExceptionDispatchInfo.Throw(error);

        public void OnCompleted()
        {
        }
    }
}
#pragma warning restore CA1822
