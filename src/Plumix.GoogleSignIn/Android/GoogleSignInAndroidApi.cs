// Dart parity source (reference): pub.dev/packages/google_sign_in_android 7.2.18,
// android/src/main/kotlin/io/flutter/plugins/googlesignin/GoogleSignInPlugin.kt (approximate)

using Android.Accounts;
using Android.Content;
using Android.Gms.Auth.Api.Identity;
using Android.Gms.Common.Apis;
using Android.Gms.Extensions;
using Android.OS;
using AndroidX.Credentials;
using AndroidX.Credentials.Exceptions;
using Java.Util.Concurrent;
using Xamarin.GoogleAndroid.Libraries.Identity.GoogleId;
using Application = Android.App.Application;

namespace Plumix.GoogleSignIn;

/// <summary>
/// The Android calls: Credential Manager with Google's ID options ("Sign in with Google" sheet, one-tap chooser) and
/// Google Identity's <c>AuthorizationClient</c>, whose consent screen is a <c>PendingIntent</c> that
/// <see cref="GoogleSignInAuthorizationActivity"/> runs.
/// </summary>
internal sealed class GoogleSignInAndroidApi : IGoogleSignInAndroidApi
{
    private const string GoogleAccountType = "com.google";

    private static readonly IExecutor Executor = Executors.NewSingleThreadExecutor()!;

    private static Context Context => Application.Context;

    public string? GetGoogleServicesJsonServerClientId()
    {
        var id = Context.Resources!.GetIdentifier("default_web_client_id", "string", Context.PackageName);
        return id == 0 ? null : Context.GetString(id);
    }

    public async Task<GetCredentialResult> GetCredentialAsync(GetCredentialParameters parameters)
    {
        if (string.IsNullOrEmpty(parameters.ServerClientId))
            return new GetCredentialFailure(GetCredentialFailureType.MissingServerClientId,
                "CredentialManager requires a serverClientId.");

        // Credential Manager shows its UI over an activity, an application context is not enough
        if (ActivityTracker.Current is not { } activity)
            return new GetCredentialFailure(GetCredentialFailureType.NoActivity, "No activity available");

        try
        {
            var request = new GetCredentialRequest.Builder()
                .AddCredentialOption(Option(parameters, parameters.ServerClientId)).Build();
            var callback = new Callback();
            CredentialManager.Create(Context)
                .GetCredentialAsync(activity, request, new CancellationSignal(), Executor, callback);

            var credential = (await callback.Task.ConfigureAwait(false) as GetCredentialResponse)?.Credential;
            return credential is CustomCredential { Data: { } data } custom
                && custom.Type == GoogleIdTokenCredential.TypeGoogleIdTokenCredential
                ? new GetCredentialSuccess(Read(GoogleIdTokenCredential.CreateFrom(data)))
                : new GetCredentialFailure(GetCredentialFailureType.UnexpectedCredentialType, credential?.Type);
        }
        catch (CredentialFailure failure)
        {
            return new GetCredentialFailure(failure.Error switch
            {
                GetCredentialCancellationException => GetCredentialFailureType.Canceled,
                GetCredentialInterruptedException => GetCredentialFailureType.Interrupted,
                GetCredentialProviderConfigurationException => GetCredentialFailureType.ProviderConfigurationIssue,
                GetCredentialUnsupportedException => GetCredentialFailureType.Unsupported,
                NoCredentialException => GetCredentialFailureType.NoCredential,
                _ => GetCredentialFailureType.Unknown
            }, failure.Message);
        }
        catch (Java.Lang.RuntimeException e)
        {
            return new GetCredentialFailure(GetCredentialFailureType.Unknown, e.Message, e.ToString());
        }
    }

    public async Task ClearCredentialStateAsync()
    {
        var callback = new Callback();
        CredentialManager.Create(Context).ClearCredentialStateAsync(new ClearCredentialStateRequest(),
            new CancellationSignal(), Executor, callback);

        try
        {
            await callback.Task.ConfigureAwait(false);
        }
        catch (CredentialFailure failure)
        {
            throw new GoogleSignInException(GoogleSignInExceptionCode.UnknownError, $"Clear Failed: {failure.Message}");
        }
    }

    public async Task<AuthorizeResult> AuthorizeAsync(AuthorizeParameters parameters, bool promptIfUnauthorized)
    {
        IAuthorizationClient client;
        AuthorizationResult result;
        try
        {
            var builder = AuthorizationRequest.InvokeBuilder().SetRequestedScopes(Scopes(parameters.Scopes));
            if (parameters.HostedDomain is { } domain)
                builder.FilterByHostedDomain(domain);
            // The consent prompt makes Google issue a new refresh token for the code
            if (parameters.ServerClientIdForForcedRefreshToken is { } serverClientId)
                builder.RequestOfflineAccess(serverClientId).SetPrompt(AuthorizationRequest.Prompt.Consent);
            if (parameters.AccountEmail is { } email)
                builder.SetAccount(new Account(email, GoogleAccountType));

            client = Identity.GetAuthorizationClient(Context);
            var authorization = client.Authorize(builder.Build());
            try
            {
                result = await authorization.AsAsync<AuthorizationResult>().ConfigureAwait(false);
            }
            catch (Java.Lang.Exception e)
            {
                return new AuthorizeFailure(AuthorizeFailureType.AuthorizeFailure, e.Message);
            }
        }
        catch (Java.Lang.RuntimeException e)
        {
            return new AuthorizeFailure(AuthorizeFailureType.ApiException, e.Message, e.ToString());
        }

        if (!result.HasResolution)
            return Success(result);

        if (!promptIfUnauthorized)
            return new AuthorizeFailure(AuthorizeFailureType.Unauthorized);

        if (ActivityTracker.Current is not { } activity)
            return new AuthorizeFailure(AuthorizeFailureType.NoActivity, "No activity available");

        try
        {
            var answer = await GoogleSignInAuthorizationActivity.ShowAsync(activity, result.PendingIntent!)
                .ConfigureAwait(false);
            return Success(client.GetAuthorizationResultFromIntent(answer));
        }
        catch (IntentSender.SendIntentException e)
        {
            return new AuthorizeFailure(AuthorizeFailureType.PendingIntentException, e.Message);
        }
        catch (ApiException e)
        {
            return new AuthorizeFailure(AuthorizeFailureType.ApiException, e.Message);
        }
    }

    public Task RevokeAccessAsync(string accountEmail, IReadOnlyList<string> scopes) => RunAsync(
        client => client.RevokeAccess(RevokeAccessRequest.InvokeBuilder()
            .SetAccount(new Account(accountEmail, GoogleAccountType)).SetScopes(Scopes(scopes)).Build()),
        "revokeAccess");

    public Task ClearAuthorizationTokenAsync(string accessToken) => RunAsync(
        client => client.ClearToken(ClearTokenRequest.InvokeBuilder().SetToken(accessToken).Build()),
        "clearAuthorizationToken");

    private static async Task RunAsync(Func<IAuthorizationClient, Android.Gms.Tasks.Task> call, string name)
    {
        try
        {
            await call(Identity.GetAuthorizationClient(Context)).AsAsync().ConfigureAwait(false);
        }
        catch (Java.Lang.Exception e)
        {
            throw new GoogleSignInException(GoogleSignInExceptionCode.UnknownError, $"{name} failed: {e.Message}");
        }
    }

    private static CredentialOption Option(GetCredentialParameters parameters, string serverClientId)
    {
        if (parameters.ButtonFlow)
        {
            var button = new GetSignInWithGoogleOption.Builder(serverClientId);
            if (parameters.HostedDomain is { } domain)
                button.SetHostedDomainFilter(domain);
            if (parameters.Nonce is { } buttonNonce)
                button.SetNonce(buttonNonce);
            return button.Build();
        }

        var oneTap = new GetGoogleIdOption.Builder()
            .SetFilterByAuthorizedAccounts(parameters.FilterToAuthorized)
            .SetAutoSelectEnabled(parameters.AutoSelect)
            .SetServerClientId(serverClientId);
        if (parameters.Nonce is { } nonce)
            oneTap.SetNonce(nonce);
        return oneTap.Build();
    }

    // The credential's id is the email; the stable account id (uniqueId of googleid 1.2) is the ID token's subject
    private static AndroidCredential Read(GoogleIdTokenCredential credential) => new(credential.Id,
        IdTokenClaims.Read(credential.IdToken).Subject ?? credential.Id, credential.IdToken, credential.DisplayName,
        credential.ProfilePictureUri?.ToString());

    private static AuthorizeSuccess Success(AuthorizationResult result) =>
        new(result.AccessToken, result.ServerAuthCode, result.GrantedScopes?.ToList() ?? []);

    private static List<Scope> Scopes(IEnumerable<string> scopes) => scopes.Select(scope => new Scope(scope)).ToList();

    private sealed class CredentialFailure(Java.Lang.Throwable? error)
        : Exception((error as GetCredentialException)?.ErrorMessage?.ToString() ?? error?.Message)
    {
        public Java.Lang.Throwable? Error { get; } = error;
    }

    private sealed class Callback : Java.Lang.Object, ICredentialManagerCallback
    {
        private readonly TaskCompletionSource<Java.Lang.Object?> _done =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<Java.Lang.Object?> Task => _done.Task;

        public void OnResult(Java.Lang.Object? result) => _done.TrySetResult(result);

        // The error arrives as a Java object: take its most derived managed wrapper (GetCredentialCancellationException…)
        public void OnError(Java.Lang.Object error) => _done.TrySetException(new CredentialFailure(
            GetObject<Java.Lang.Throwable>(error.Handle, Android.Runtime.JniHandleOwnership.DoNotTransfer)));
    }
}
