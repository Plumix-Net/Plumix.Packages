// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, lib/google_sign_in.dart
// (GoogleSignInAuthorizationClient) (approximate)

namespace Plumix.GoogleSignIn;

/// <summary>
/// Requests access to Google APIs (scopes) on behalf of a user: access tokens for the app, auth codes for its backend.
/// Equivalent to google_sign_in's <c>GoogleSignInAuthorizationClient</c>.
///
/// <see cref="GoogleSignInAccount.AuthorizationClient"/> requests for that account.
/// <see cref="GoogleSignIn.AuthorizationClient"/> leaves the user to the platform: the signed-in one, or a combined
/// sign-in and consent — then nothing tells the app who the user is, and whether
/// <see cref="GoogleSignIn.AuthenticationEvent"/> is raised depends on the platform.
///
/// In rare cases a returned token is no longer valid: see <see cref="ClearAuthorizationTokenAsync"/>.
/// </summary>
public sealed class GoogleSignInAuthorizationClient
{
    private readonly string? _userId;
    private readonly string? _userEmail;

    internal GoogleSignInAuthorizationClient(IGoogleIdentity? user)
    {
        _userId = user?.Id;
        _userEmail = user?.Email;
    }

    /// <summary>
    /// The access token for the scopes when it takes no user interaction; null when it would: then call
    /// <see cref="AuthorizeScopesAsync"/>.
    /// </summary>
    /// <param name="scopes">The scopes, e.g. <c>https://www.googleapis.com/auth/calendar.readonly</c>.</param>
    /// <exception cref="GoogleSignInException">The request failed.</exception>
    public Task<GoogleSignInClientAuthorization?> AuthorizationForScopesAsync(IReadOnlyList<string> scopes) =>
        AuthorizeClientAsync(scopes, promptIfUnauthorized: false);

    /// <summary>
    /// Asks the user to authorize the scopes, unless they already did, and returns the access token. Call it while the
    /// app is in the foreground, and from a user interaction where
    /// <see cref="GoogleSignIn.AuthorizationRequiresUserInteraction"/> says so.
    /// </summary>
    /// <param name="scopes">The scopes.</param>
    /// <exception cref="GoogleSignInException">The user refused, or the request failed.</exception>
    public async Task<GoogleSignInClientAuthorization> AuthorizeScopesAsync(IReadOnlyList<string> scopes) =>
        await AuthorizeClientAsync(scopes, promptIfUnauthorized: true)
        // Null is only for requests that may not prompt: a bug of the platform implementation
        ?? throw new GoogleSignInException(GoogleSignInExceptionCode.UnknownError,
            "Platform returned null unexpectedly.");

    /// <summary>
    /// The HTTP headers that authorize a request to a Google API: <c>Authorization</c> with the access token for the
    /// scopes, and <c>X-Goog-AuthUser</c>. Null when the scopes are not authorized and
    /// <paramref name="promptIfNecessary"/> is false.
    /// </summary>
    /// <param name="scopes">The scopes.</param>
    /// <param name="promptIfNecessary">Whether the user may be asked, as <see cref="AuthorizeScopesAsync"/> does.</param>
    /// <exception cref="GoogleSignInException">The user refused, or the request failed.</exception>
    public async Task<IReadOnlyDictionary<string, string>?> AuthorizationHeadersAsync(IReadOnlyList<string> scopes,
        bool promptIfNecessary = false)
    {
        var authorization = await AuthorizationForScopesAsync(scopes)
            ?? (promptIfNecessary ? await AuthorizeScopesAsync(scopes) : null);

        return authorization is null
            ? null
            : new Dictionary<string, string>
            {
                ["Authorization"] = $"Bearer {authorization.AccessToken}",
                ["X-Goog-AuthUser"] = "0"
            };
    }

    /// <summary>
    /// Asks the user to authorize the scopes for the app's backend and returns the code it exchanges for its own
    /// tokens. Null when the platform has no code to give: some give one only when the user first grants the scopes, so
    /// send it to the backend as soon as it is there and refresh the tokens there. Needs <c>serverClientId</c>. Call it
    /// as <see cref="AuthorizeScopesAsync"/>.
    /// </summary>
    /// <param name="scopes">The scopes.</param>
    /// <exception cref="GoogleSignInException">The user refused, or the request failed.</exception>
    public async Task<GoogleSignInServerAuthorization?> AuthorizeServerAsync(IReadOnlyList<string> scopes)
    {
        var tokens = await GoogleSignInPlatform.Instance.ServerAuthorizationTokensForScopesAsync(
            new ServerAuthorizationTokensForScopesParameters(
                new AuthorizationRequestDetails(scopes, _userId, _userEmail, PromptIfUnauthorized: true)));

        return tokens is null ? null : new GoogleSignInServerAuthorization(tokens.ServerAuthCode);
    }

    /// <summary>
    /// Drops an access token from the local caches. Call it when an API answers that the token is invalid (the user
    /// took the app's access away in their Google account, for example), then request the authorization again.
    /// </summary>
    /// <param name="accessToken">The access token to drop.</param>
#pragma warning disable CA1822 // an instance member on purpose, as in Dart
    public Task ClearAuthorizationTokenAsync(string accessToken) =>
        GoogleSignInPlatform.Instance.ClearAuthorizationTokenAsync(new ClearAuthorizationTokenParams(accessToken));
#pragma warning restore CA1822

    private async Task<GoogleSignInClientAuthorization?> AuthorizeClientAsync(IReadOnlyList<string> scopes,
        bool promptIfUnauthorized)
    {
        var tokens = await GoogleSignInPlatform.Instance.ClientAuthorizationTokensForScopesAsync(
            new ClientAuthorizationTokensForScopesParameters(
                new AuthorizationRequestDetails(scopes, _userId, _userEmail, promptIfUnauthorized)));

        return tokens is null ? null : new GoogleSignInClientAuthorization(tokens.AccessToken);
    }
}
