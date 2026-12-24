// Dart parity source (reference): pub.dev/packages/google_sign_in_ios 6.3.7, lib/google_sign_in_ios.dart (approximate).
// Platform-free so it is tested on plain .NET; GidSignIn stands in for the GoogleSignIn SDK under it.

namespace Plumix.GoogleSignIn;

/// <summary>iOS: Google's OAuth 2.0 for native apps, through <see cref="GidSignIn"/>.</summary>
internal sealed class GoogleSignInIos(GidSignIn api) : GoogleSignInPlatform
{
    // These need no check: always granted, and a grant may name them otherwise
    // ('email' as 'https://www.googleapis.com/auth/userinfo.email')
    private static readonly string[] OpenIdConnectScopes = ["email", "openid", "profile"];

    private string? _nonce;

    // A code comes only with a new authentication or newly added scopes, never with refreshed tokens. Authentication,
    // client and server authorization being separate calls, it is kept for the one that asks for it — with its user,
    // so that nobody gets another's. It may have expired by then: apps are told to fetch it right away.
    private string? _cachedServerAuthCode;
    private string? _cachedServerAuthCodeUserId;

    public override Task InitAsync(InitParameters parameters)
    {
        _nonce = parameters.Nonce;
        api.Configure(parameters.ClientId, parameters.ServerClientId, parameters.HostedDomain);
        return Task.CompletedTask;
    }

    public override async Task<AuthenticationResults?> AttemptLightweightAuthenticationAsync(
        AttemptLightweightAuthenticationParameters parameters) =>
        await api.RestorePreviousSignInAsync().ConfigureAwait(false) switch
        {
            SignInSuccess success => ToResults(success),
            SignInFailure { Type: SignInFailureType.NoAuthInKeychain } => null,
            var failure => throw ToException(failure)
        };

    public override bool SupportsAuthenticate() => true;

    public override async Task<AuthenticationResults> AuthenticateAsync(AuthenticateParameters parameters) =>
        ToResults(await SignInAsync(parameters.ScopeHint).ConfigureAwait(false));

    public override Task SignOutAsync(SignOutParams parameters)
    {
        UpdateAuthCodeCache(null);
        api.SignOut();
        return Task.CompletedTask;
    }

    public override async Task DisconnectAsync(DisconnectParams parameters)
    {
        await api.DisconnectAsync().ConfigureAwait(false);
        await SignOutAsync(new SignOutParams()).ConfigureAwait(false);
    }

    public override bool AuthorizationRequiresUserInteraction() => false;

    public override async Task<ClientAuthorizationTokenData?> ClientAuthorizationTokensForScopesAsync(
        ClientAuthorizationTokensForScopesParameters parameters)
    {
        var (accessToken, _) = await GetAuthorizationTokensAsync(parameters.Request).ConfigureAwait(false);
        return accessToken is null ? null : new ClientAuthorizationTokenData(accessToken);
    }

    public override async Task<ServerAuthorizationTokenData?> ServerAuthorizationTokensForScopesAsync(
        ServerAuthorizationTokensForScopesParameters parameters)
    {
        var (_, serverAuthCode) = await GetAuthorizationTokensAsync(parameters.Request).ConfigureAwait(false);
        return serverAuthCode is null ? null : new ServerAuthorizationTokenData(serverAuthCode);
    }

    // Dart's is a no-op, the SDK keeping its tokens to itself. Ours are at hand: dropping the token makes the next
    // request fetch a new one, which is what the call is documented to do.
    public override Task ClearAuthorizationTokenAsync(ClearAuthorizationTokenParams parameters)
    {
        api.ClearAccessToken(parameters.AccessToken);
        return Task.CompletedTask;
    }

    private async Task<(string? AccessToken, string? ServerAuthCode)> GetAuthorizationTokensAsync(
        AuthorizationRequestDetails request)
    {
        // Authorization needs an authenticated user: without one in the request, take the signed-in one
        if (request.UserId is not { } userId)
        {
            if (await api.RestorePreviousSignInAsync().ConfigureAwait(false) is SignInSuccess restored)
                userId = restored.User.Id;
            else
                // Nobody signed in: a combined authentication and authorization, if prompting is allowed
                return request.PromptIfUnauthorized
                    ? ToTokens(await SignInAsync(request.Scopes).ConfigureAwait(false))
                    : (null, null);
        }

        SignInResult result;
        if (request.PromptIfUnauthorized)
        {
            result = await AddScopesAsync(request.Scopes, userId).ConfigureAwait(false);
            if (result is SignInFailure { Type: SignInFailureType.ScopesAlreadyGranted })
                result = await api.GetRefreshedAuthorizationTokensAsync(userId).ConfigureAwait(false);
        }
        else
        {
            result = await api.GetRefreshedAuthorizationTokensAsync(userId).ConfigureAwait(false);
        }

        if (result is SignInFailure { Type: SignInFailureType.NoAuthInKeychain })
            return (null, null);

        // An existing authorization may be for fewer scopes than asked for now
        if (!request.PromptIfUnauthorized && result is SignInSuccess success
            && request.Scopes.Except(OpenIdConnectScopes).Except(success.GrantedScopes).Any())
            return (null, null);

        return ToTokens(result);
    }

    private async Task<SignInSuccess> SignInAsync(IReadOnlyList<string> scopes)
    {
        var result = await api.SignInAsync(scopes, _nonce).ConfigureAwait(false);
        UpdateAuthCodeCache(result as SignInSuccess);
        return result as SignInSuccess ?? throw ToException(result);
    }

    private async Task<SignInResult> AddScopesAsync(IReadOnlyList<string> scopes, string userId)
    {
        var result = await api.AddScopesAsync(scopes, userId).ConfigureAwait(false);
        // Already granted: nothing changed. Otherwise a new code, or none after a failure.
        if (result is not SignInFailure { Type: SignInFailureType.ScopesAlreadyGranted })
            UpdateAuthCodeCache(result as SignInSuccess);
        return result;
    }

    private void UpdateAuthCodeCache(SignInSuccess? success)
    {
        _cachedServerAuthCode = success?.ServerAuthCode;
        _cachedServerAuthCodeUserId = success?.User.Id;
    }

    private (string? AccessToken, string? ServerAuthCode) ToTokens(SignInResult result) => result is SignInSuccess success
        ? (success.AccessToken, success.ServerAuthCode
            ?? (success.User.Id == _cachedServerAuthCodeUserId ? _cachedServerAuthCode : null))
        : throw ToException(result);

    private static AuthenticationResults ToResults(SignInSuccess success) =>
        new(success.User, new AuthenticationTokenData(success.IdToken));

    private static GoogleSignInException ToException(SignInResult result) => result switch
    {
        SignInFailure { Type: SignInFailureType.Canceled } failure =>
            new GoogleSignInException(GoogleSignInExceptionCode.Canceled, failure.Message),
        SignInFailure { Type: SignInFailureType.UserMismatch } failure =>
            new GoogleSignInException(GoogleSignInExceptionCode.UserMismatch, failure.Message),
        // The others have a meaning to their callers and never get here
        _ => throw new InvalidOperationException($"{result} is not an error to report.")
    };
}
