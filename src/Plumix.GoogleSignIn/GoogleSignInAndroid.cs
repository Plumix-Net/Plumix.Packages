// Dart parity source (reference): pub.dev/packages/google_sign_in_android 7.2.18, lib/google_sign_in_android.dart and
// pigeons/messages.dart (approximate). Platform-free so it is tested on plain .NET; the calls into Credential Manager
// and Google Identity are Android/GoogleSignInAndroidApi.cs.

using System.Collections.Concurrent;

namespace Plumix.GoogleSignIn;

/// <summary>
/// Android: authentication through Credential Manager, authorization through Google Identity's authorization client.
/// </summary>
internal sealed class GoogleSignInAndroid(IGoogleSignInAndroidApi api) : GoogleSignInPlatform
{
    // The accounts authenticated here, each with a scope it granted: what a revocation has to name
    private readonly ConcurrentDictionary<string, string> _cachedAccounts = new(StringComparer.Ordinal);

    private string? _serverClientId;
    private string? _hostedDomain;
    private string? _nonce;

    public override Task InitAsync(InitParameters parameters)
    {
        // ClientId is not used on Android: an app is identified by its package name and signing key
        _hostedDomain = parameters.HostedDomain;
        _serverClientId = parameters.ServerClientId ?? api.GetGoogleServicesJsonServerClientId();
        _nonce = parameters.Nonce;
        return Task.CompletedTask;
    }

    public override async Task<AuthenticationResults?> AttemptLightweightAuthenticationAsync(
        AttemptLightweightAuthenticationParameters parameters)
    {
        // Without UI, for a single account or a returning user
        var credential = await AuthenticateAsync(buttonFlow: false, filterToAuthorized: true, autoSelect: true)
            .ConfigureAwait(false);

        // Else the one-tap account chooser. It cannot filter by hosted domain, so with a domain set only accounts that
        // signed in to the app before qualify.
        if (credential is null && _hostedDomain is null)
            credential = await AuthenticateAsync(buttonFlow: false, filterToAuthorized: false, autoSelect: false)
                .ConfigureAwait(false);

        return credential is null ? null : ToResults(credential);
    }

    public override bool SupportsAuthenticate() => true;

    public override async Task<AuthenticationResults> AuthenticateAsync(AuthenticateParameters parameters) =>
        ToResults(await AuthenticateAsync(buttonFlow: true, filterToAuthorized: false, autoSelect: false,
                throwForNoCredential: true).ConfigureAwait(false)
            ?? throw new GoogleSignInException(GoogleSignInExceptionCode.UnknownError,
                "Authenticate returned no credential without an error"));

    public override bool AuthorizationRequiresUserInteraction() => false;

    public override async Task<ClientAuthorizationTokenData?> ClientAuthorizationTokensForScopesAsync(
        ClientAuthorizationTokensForScopesParameters parameters)
    {
        var (accessToken, _) = await AuthorizeAsync(parameters.Request, requestOfflineAccess: false)
            .ConfigureAwait(false);
        return accessToken is null ? null : new ClientAuthorizationTokenData(accessToken);
    }

    public override async Task<ServerAuthorizationTokenData?> ServerAuthorizationTokensForScopesAsync(
        ServerAuthorizationTokensForScopesParameters parameters)
    {
        var (_, serverAuthCode) = await AuthorizeAsync(parameters.Request, requestOfflineAccess: true)
            .ConfigureAwait(false);
        return serverAuthCode is null ? null : new ServerAuthorizationTokenData(serverAuthCode);
    }

    public override Task ClearAuthorizationTokenAsync(ClearAuthorizationTokenParams parameters) =>
        api.ClearAuthorizationTokenAsync(parameters.AccessToken);

    public override Task SignOutAsync(SignOutParams parameters) => api.ClearCredentialStateAsync();

    public override async Task DisconnectAsync(DisconnectParams parameters)
    {
        // A revocation takes back everything the account granted the app, whichever granted scope it names
        // (https://developer.android.com/identity/authorization#revoke-permissions)
        foreach (var (email, scope) in _cachedAccounts)
            await api.RevokeAccessAsync(email, [scope]).ConfigureAwait(false);

        _cachedAccounts.Clear();
        await SignOutAsync(new SignOutParams()).ConfigureAwait(false);
    }

    private async Task<AndroidCredential?> AuthenticateAsync(bool buttonFlow, bool filterToAuthorized, bool autoSelect,
        bool throwForNoCredential = false)
    {
        var result = await api.GetCredentialAsync(new GetCredentialParameters(buttonFlow, filterToAuthorized, autoSelect,
            _serverClientId, _hostedDomain, _nonce)).ConfigureAwait(false);

        if (result is GetCredentialSuccess { Credential: var credential })
        {
            // 'openid' is granted by authenticating, so an account that never authorized more can be disconnected too
            _cachedAccounts[credential.Email] = "openid";
            return credential;
        }

        var failure = (GetCredentialFailure) result;
        var message = failure.Message;

        if (failure.Type == GetCredentialFailureType.NoCredential && !throwForNoCredential)
            return null;

        throw failure.Type switch
        {
            GetCredentialFailureType.NoCredential =>
                Failure(GoogleSignInExceptionCode.UnknownError, $"No credential available: {message}"),
            GetCredentialFailureType.UnexpectedCredentialType =>
                Failure(GoogleSignInExceptionCode.ProviderConfigurationError, $"Unexpected credential type: {message}"),
            GetCredentialFailureType.NoActivity => Failure(GoogleSignInExceptionCode.UiUnavailable, message),
            GetCredentialFailureType.Interrupted => Failure(GoogleSignInExceptionCode.Interrupted, message),
            GetCredentialFailureType.ProviderConfigurationIssue =>
                Failure(GoogleSignInExceptionCode.ProviderConfigurationError, message),
            GetCredentialFailureType.Unsupported => Failure(GoogleSignInExceptionCode.ProviderConfigurationError,
                $"Credential Manager not supported. {message}"),
            GetCredentialFailureType.Canceled => Failure(GoogleSignInExceptionCode.Canceled, message),
            GetCredentialFailureType.MissingServerClientId => Failure(GoogleSignInExceptionCode.ClientConfigurationError,
                "serverClientId must be provided on Android"),
            _ => Failure(GoogleSignInExceptionCode.UnknownError, message)
        };

        GoogleSignInException Failure(GoogleSignInExceptionCode code, string? description) =>
            new(code, description, failure.Details);
    }

    private async Task<(string? AccessToken, string? ServerAuthCode)> AuthorizeAsync(AuthorizationRequestDetails request,
        bool requestOfflineAccess)
    {
        var result = await api.AuthorizeAsync(new AuthorizeParameters(request.Scopes, request.Email, _hostedDomain,
            requestOfflineAccess ? _serverClientId : null), request.PromptIfUnauthorized).ConfigureAwait(false);

        if (result is AuthorizeFailure failure)
            return failure.Type switch
            {
                // Not authorized yet, and prompting was not allowed
                AuthorizeFailureType.Unauthorized => (null, null),
                AuthorizeFailureType.PendingIntentException =>
                    throw Failure(GoogleSignInExceptionCode.Canceled, failure.Message),
                AuthorizeFailureType.NoActivity =>
                    throw Failure(GoogleSignInExceptionCode.UiUnavailable, failure.Message),
                AuthorizeFailureType.ApiException => throw Failure(GoogleSignInExceptionCode.UnknownError,
                    $"SDK reported an exception: {failure.Message}"),
                _ => throw Failure(GoogleSignInExceptionCode.UnknownError, $"Authorization failed: {failure.Message}")
            };

        var success = (AuthorizeSuccess) result;
        if (success.AccessToken is null)
            return (null, null);

        // Without an email the account is unknown, and cannot be disconnected
        if (request.Email is { } email && success.GrantedScopes.Count > 0)
            _cachedAccounts[email] = success.GrantedScopes[0];

        return (success.AccessToken, success.ServerAuthCode);

        GoogleSignInException Failure(GoogleSignInExceptionCode code, string? description) =>
            new(code, description, failure.Details);
    }

    private static AuthenticationResults ToResults(AndroidCredential credential) => new(
        new GoogleSignInUserData(credential.Email, credential.UniqueId, credential.DisplayName,
            credential.ProfilePictureUri),
        new AuthenticationTokenData(credential.IdToken));
}

/// <summary>What the Android build implements over the platform (Dart: the Pigeon <c>GoogleSignInApi</c>).</summary>
internal interface IGoogleSignInAndroidApi
{
    /// <summary>The web client id from google-services.json, when the app has one.</summary>
    string? GetGoogleServicesJsonServerClientId();

    Task<GetCredentialResult> GetCredentialAsync(GetCredentialParameters parameters);

    Task ClearCredentialStateAsync();

    Task<AuthorizeResult> AuthorizeAsync(AuthorizeParameters parameters, bool promptIfUnauthorized);

    Task RevokeAccessAsync(string accountEmail, IReadOnlyList<string> scopes);

    Task ClearAuthorizationTokenAsync(string accessToken);
}

internal sealed record GetCredentialParameters(bool ButtonFlow, bool FilterToAuthorized, bool AutoSelect,
    string? ServerClientId, string? HostedDomain, string? Nonce);

internal abstract record GetCredentialResult;

internal sealed record GetCredentialSuccess(AndroidCredential Credential) : GetCredentialResult;

internal sealed record GetCredentialFailure(GetCredentialFailureType Type, string? Message = null,
    object? Details = null) : GetCredentialResult;

internal enum GetCredentialFailureType
{
    UnexpectedCredentialType,
    MissingServerClientId,
    NoActivity,
    Interrupted,
    ProviderConfigurationIssue,
    Unsupported,
    Canceled,
    NoCredential,
    Unknown
}

internal sealed record AndroidCredential(string Email, string UniqueId, string IdToken, string? DisplayName = null,
    string? ProfilePictureUri = null);

internal sealed record AuthorizeParameters(IReadOnlyList<string> Scopes, string? AccountEmail, string? HostedDomain,
    string? ServerClientIdForForcedRefreshToken);

internal abstract record AuthorizeResult;

internal sealed record AuthorizeSuccess(string? AccessToken, string? ServerAuthCode,
    IReadOnlyList<string> GrantedScopes) : AuthorizeResult;

internal sealed record AuthorizeFailure(AuthorizeFailureType Type, string? Message = null, object? Details = null)
    : AuthorizeResult;

internal enum AuthorizeFailureType
{
    /// <summary>The scopes are not authorized, and prompting was not allowed.</summary>
    Unauthorized,

    /// <summary>The authorization task failed.</summary>
    AuthorizeFailure,

    /// <summary>The consent screen could not be launched.</summary>
    PendingIntentException,

    /// <summary>The SDK threw, also when the user closed the consent screen.</summary>
    ApiException,

    /// <summary>No activity to show the consent screen over.</summary>
    NoActivity
}
