// What google_sign_in_ios 6.3.7 calls on the GoogleSignIn-iOS SDK, on top of GoogleOAuth: GIDSignIn (sign in, restore,
// sign out, disconnect), GIDGoogleUser (add scopes, refresh tokens) and the plugin's own user table
// (darwin/…/GoogleSignInPlugin.swift) (approximate). Platform-free so it is tested on plain .NET; the browser, the
// Keychain and the configuration files are iOS/GidSignInHost.cs.

using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Plumix.GoogleSignIn;

/// <summary>What <see cref="GidSignIn"/> needs from iOS.</summary>
internal interface IGidSignInHost
{
    /// <summary>A value of GoogleService-Info.plist, when the app has one.</summary>
    string? ServiceInfo(string key);

    /// <summary>A value of the app's Info.plist.</summary>
    string? InfoPlist(string key);

    /// <summary>Shows the page until Google redirects to the scheme; gives the redirect.</summary>
    /// <exception cref="GoogleSignInException">Cancelled, or the page could not be shown.</exception>
    Task<Uri> AuthorizeAsync(Uri url, string callbackScheme);

    /// <summary>The saved session, or null.</summary>
    string? ReadSession();

    void WriteSession(string session);

    void DeleteSession();
}

internal abstract record SignInResult;

internal sealed record SignInSuccess(GoogleSignInUserData User, string? IdToken, string AccessToken,
    IReadOnlyList<string> GrantedScopes, string? ServerAuthCode) : SignInResult;

internal sealed record SignInFailure(SignInFailureType Type, string? Message = null) : SignInResult;

/// <summary>The SDK's errors that mean something to the caller; everything else is thrown.</summary>
internal enum SignInFailureType
{
    /// <summary>No saved session, or one Google no longer accepts.</summary>
    NoAuthInKeychain,

    /// <summary>The user closed the page or refused.</summary>
    Canceled,

    /// <summary>The user has granted all the scopes to add.</summary>
    ScopesAlreadyGranted,

    /// <summary>The user is not the one signed in.</summary>
    UserMismatch
}

/// <summary>The tokens of a user, as saved.</summary>
internal sealed record GidSession(string? RefreshToken, string? AccessToken = null,
    DateTimeOffset AccessTokenExpiration = default, string? IdToken = null, IReadOnlyList<string>? GrantedScopes = null)
{
    public static GidSession? Parse(string saved)
    {
        // Before scopes were supported the refresh token alone was saved
        if (!saved.StartsWith('{'))
            return new GidSession(saved);

        try
        {
            return JsonSerializer.Deserialize(saved, GidSessionJson.Default.GidSession);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string Serialize() => JsonSerializer.Serialize(this, GidSessionJson.Default.GidSession);
}

[JsonSerializable(typeof(GidSession))]
internal sealed partial class GidSessionJson : JsonSerializerContext;

/// <summary>Signs users in with Google's OAuth, keeps the session and refreshes its tokens.</summary>
internal sealed class GidSignIn(IGidSignInHost host, HttpClient http, TimeProvider time)
{
    // GIDSignIn's kMinimumRestoredAccessTokenTimeToExpire and GIDGoogleUser's kMinimalTimeToExpire
    private static readonly TimeSpan RestoreMargin = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);

    // Kept after a sign-out, as in the plugin: a user that signed out still has its unexpired tokens
    private readonly ConcurrentDictionary<string, GidUser> _users = new(StringComparer.Ordinal);

    private GidUser? _currentUser;
    private int _signOuts;
    private string? _clientId;
    private string? _serverClientId;
    private string? _hostedDomain;

    public void Configure(string? clientId, string? serverClientId, string? hostedDomain)
    {
        _clientId = clientId ?? host.ServiceInfo("CLIENT_ID") ?? host.InfoPlist("GIDClientID");
        _serverClientId = serverClientId ?? host.ServiceInfo("SERVER_CLIENT_ID") ?? host.InfoPlist("GIDServerClientID");
        _hostedDomain = hostedDomain ?? host.InfoPlist("GIDHostedDomain");
    }

    /// <summary>The signed-in user, or the one of the saved session.</summary>
    public async Task<SignInResult> RestorePreviousSignInAsync()
    {
        var clientId = ClientId();
        var user = _currentUser;
        if (user is null)
        {
            if (host.ReadSession() is not { } saved || GidSession.Parse(saved) is not { } session)
                return new SignInFailure(SignInFailureType.NoAuthInKeychain);
            user = new GidUser(session);
        }

        var signOuts = _signOuts;
        if (!await RefreshIfNeededAsync(user, clientId, RestoreMargin, saved: true).ConfigureAwait(false)
            || signOuts != _signOuts)
            return new SignInFailure(SignInFailureType.NoAuthInKeychain);

        return SignedIn(user, serverAuthCode: null);
    }

    /// <summary>Shows Google's sign-in, asking for the scopes too.</summary>
    public async Task<SignInResult> SignInAsync(IReadOnlyList<string> scopes, string? nonce)
    {
        try
        {
            var tokens = await AuthorizeAsync(scopes, nonce, loginHint: null).ConfigureAwait(false);
            var user = new GidUser(Update(new GidSession(null), tokens));
            Save(user);
            return SignedIn(user, tokens.ServerCode);
        }
        catch (GoogleSignInException e) when (e.Code == GoogleSignInExceptionCode.Canceled)
        {
            return new SignInFailure(SignInFailureType.Canceled, e.Description);
        }
    }

    /// <summary>Asks the signed-in user for more scopes, unless all are granted.</summary>
    public async Task<SignInResult> AddScopesAsync(IReadOnlyList<string> scopes, string userId)
    {
        if (!_users.TryGetValue(userId, out var user))
            return new SignInFailure(SignInFailureType.UserMismatch, "The user is no longer signed in.");
        if (user != _currentUser)
            return new SignInFailure(SignInFailureType.UserMismatch, "The user is not the one signed in.");

        var granted = user.GrantedScopes;
        if (!scopes.Except(granted).Any())
            return new SignInFailure(SignInFailureType.ScopesAlreadyGranted);

        try
        {
            var tokens = await AuthorizeAsync(granted.Union(scopes), nonce: null, loginHint: user.Data.Email)
                .ConfigureAwait(false);

            // The page lets the user switch accounts: another one's tokens must not become this one's
            if (GoogleOAuth.UserFromIdToken(tokens.IdToken!).Id != userId)
                return new SignInFailure(SignInFailureType.UserMismatch,
                    "The scopes were granted by another user than the one signed in.");

            user.Session = Update(user.Session, tokens);
            if (user == _currentUser)
                Save(user);
            return Success(user, tokens.ServerCode);
        }
        catch (GoogleSignInException e) when (e.Code == GoogleSignInExceptionCode.Canceled)
        {
            return new SignInFailure(SignInFailureType.Canceled, e.Description);
        }
    }

    /// <summary>The user's tokens, new ones when they are about to expire.</summary>
    public async Task<SignInResult> GetRefreshedAuthorizationTokensAsync(string userId)
    {
        if (!_users.TryGetValue(userId, out var user))
            return new SignInFailure(SignInFailureType.UserMismatch, "The user is no longer signed in.");

        return await RefreshIfNeededAsync(user, ClientId(), RefreshMargin, saved: user == _currentUser)
            .ConfigureAwait(false)
            ? Success(user, serverAuthCode: null)
            : new SignInFailure(SignInFailureType.NoAuthInKeychain);
    }

    /// <summary>Makes the next request fetch another access token than this one.</summary>
    public void ClearAccessToken(string accessToken)
    {
        foreach (var user in _users.Values.Where(user => user.Session.AccessToken == accessToken))
        {
            user.Session = user.Session with { AccessToken = null };
            if (user == _currentUser)
                Save(user);
        }
    }

    public void SignOut()
    {
        _signOuts++;
        _currentUser = null;
        host.DeleteSession();
    }

    /// <summary>Revokes the grant, then signs out. A failure leaves the user signed in, to try again.</summary>
    public async Task DisconnectAsync()
    {
        var session = _currentUser?.Session ?? (host.ReadSession() is { } saved ? GidSession.Parse(saved) : null);

        // Either token revokes the whole grant; the access token may have expired
        if ((session?.RefreshToken ?? session?.AccessToken) is { } token)
        {
            var (status, body) = await PostAsync(GoogleOAuth.RevocationEndpoint, GoogleOAuth.Revocation(token))
                .ConfigureAwait(false);

            // invalid_token: already revoked
            if (status is < 200 or > 299 && GoogleOAuth.ReadError(body) is var error and not "invalid_token")
                throw new GoogleSignInException(GoogleSignInExceptionCode.UnknownError,
                    $"Google's revocation endpoint answered {status} {error}.", error);
        }

        SignOut();
    }

    private string ClientId() => _clientId
        ?? throw new GoogleSignInException(GoogleSignInExceptionCode.ClientConfigurationError,
            "clientId (the iOS OAuth client id) must be provided on iOS");

    private SignInSuccess SignedIn(GidUser user, string? serverAuthCode)
    {
        _currentUser = user;
        _users[user.Data.Id] = user;
        return Success(user, serverAuthCode);
    }

    private static SignInSuccess Success(GidUser user, string? serverAuthCode) =>
        new(user.Data, user.Session.IdToken, user.Session.AccessToken!, user.GrantedScopes, serverAuthCode);

    private void Save(GidUser user) => host.WriteSession(user.Session.Serialize());

    private async Task<TokenResponse> AuthorizeAsync(IEnumerable<string> scopes, string? nonce, string? loginHint)
    {
        var clientId = ClientId();
        var verifier = GoogleOAuth.CreateVerifier();
        var state = GoogleOAuth.CreateState();
        var url = GoogleOAuth.AuthorizationUrl(clientId, GoogleOAuth.Challenge(verifier), state, scopes, nonce,
            _hostedDomain, _serverClientId, loginHint);

        var redirect = await host.AuthorizeAsync(url, GoogleOAuth.RedirectScheme(clientId)).ConfigureAwait(false);
        var code = GoogleOAuth.ReadRedirect(redirect, state);
        var (status, body) = await PostAsync(GoogleOAuth.TokenEndpoint,
            GoogleOAuth.CodeExchange(clientId, code, verifier, _serverClientId)).ConfigureAwait(false);
        return GoogleOAuth.ReadTokenResponse(status, body);
    }

    /// <summary>False when the user has to sign in again.</summary>
    private async Task<bool> RefreshIfNeededAsync(GidUser user, string clientId, TimeSpan margin, bool saved)
    {
        var session = user.Session;
        var needed = time.GetUtcNow() + margin;
        if (session is { AccessToken: not null, IdToken: { } idToken } && session.AccessTokenExpiration > needed
            && !(IdTokenClaims.Read(idToken).Expiration <= needed))
            return true;

        if (session.RefreshToken is not { } refreshToken)
            return false;

        var signOuts = _signOuts;
        try
        {
            var (status, body) = await PostAsync(GoogleOAuth.TokenEndpoint,
                GoogleOAuth.Refresh(clientId, refreshToken, _serverClientId)).ConfigureAwait(false);
            user.Session = Update(session, GoogleOAuth.ReadTokenResponse(status, body,
                requireIdToken: session.IdToken is null));
        }
        catch (GoogleSignInException e) when (e.Details is "invalid_grant")
        {
            // Revoked or expired: no tokens and no scopes, so adding scopes asks the user again
            user.Session = new GidSession(null, IdToken: session.IdToken);
            if (saved && signOuts == _signOuts)
                host.DeleteSession();
            return false;
        }

        // A sign-out while the tokens were on their way stays one
        if (saved && signOuts == _signOuts)
            Save(user);
        return true;
    }

    private GidSession Update(GidSession session, TokenResponse tokens) => new(
        tokens.RefreshToken ?? session.RefreshToken,
        tokens.AccessToken,
        time.GetUtcNow() + TimeSpan.FromSeconds(tokens.ExpiresIn),
        tokens.IdToken ?? session.IdToken,
        tokens.Scope?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? session.GrantedScopes);

    private async Task<(int Status, string Body)> PostAsync(Uri endpoint, FormUrlEncodedContent form)
    {
        using (form)
        {
            try
            {
                using var response = await http.PostAsync(endpoint, form).ConfigureAwait(false);
                return ((int) response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                throw new GoogleSignInException(GoogleSignInExceptionCode.Interrupted,
                    $"{endpoint.Host} is unreachable: {e.Message}");
            }
        }
    }

    private sealed class GidUser(GidSession session)
    {
        public GidSession Session { get; set; } = session;

        // Every session that got here has an ID token: a restored one without it is refreshed first
        public GoogleSignInUserData Data => GoogleOAuth.UserFromIdToken(Session.IdToken!);

        public IReadOnlyList<string> GrantedScopes => Session.GrantedScopes ?? [];
    }
}
