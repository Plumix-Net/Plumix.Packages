// Dart parity source (reference): pub.dev/packages/sign_in_with_apple 8.2.0,
// darwin/sign_in_with_apple/Sources/sign_in_with_apple/SignInWithAppleAvailablePlugin.swift (the plugin and
// SignInWithAppleAuthorizationController) and SignInWithAppleError.swift (approximate)

using AuthenticationServices;
using Foundation;
using Plumix.Plugins;
using Plumix.UI;
using UIKit;

namespace Plumix.SignInWithApple;

/// <summary>iOS: Apple ID and Keychain password requests through an <c>ASAuthorizationController</c>.</summary>
internal sealed class IosSignInWithApple : SignInWithApplePlatform
{
    // ASAuthorizationController holds its delegate weakly: each one is kept here until its request ends. Swift keeps only
    // the last, so there an earlier overlapping call never completes. Main thread only
    private readonly HashSet<Authorization> _running = [];

    // The plugin's availability check is iOS 13; the package's minimum is higher
    public override Task<bool> IsAvailableAsync() => Task.FromResult(OperatingSystem.IsIOSVersionAtLeast(13));

    public override async Task<AuthorizationCredentialAppleID> GetAppleIDCredentialAsync(
        IReadOnlyList<AppleIDAuthorizationScopes> scopes, WebAuthenticationOptions? webAuthenticationOptions = null,
        string? nonce = null, string? state = null) =>
        (AuthorizationCredentialAppleID) await PerformAsync(() =>
        {
            var request = new ASAuthorizationAppleIdProvider().CreateRequest();
            request.RequestedScopes =
            [
                .. scopes.Select(scope => scope switch
                {
                    AppleIDAuthorizationScopes.Email => ASAuthorizationScope.Email,
                    AppleIDAuthorizationScopes.FullName => ASAuthorizationScope.FullName,
                    _ => throw new ArgumentOutOfRangeException(nameof(scopes), scope, "Unknown scope")
                })
            ];
            if (nonce is not null)
                request.Nonce = nonce;
            if (state is not null)
                request.State = state;
            return request;
        }, ParseAppleId).ConfigureAwait(false);

    public override async Task<AuthorizationCredentialPassword> GetKeychainCredentialAsync() =>
        (AuthorizationCredentialPassword) await PerformAsync(() => new ASAuthorizationPasswordProvider().CreateRequest(),
            ParsePassword).ConfigureAwait(false);

    public override Task<CredentialState> GetCredentialStateAsync(string userIdentifier)
    {
        var done = new TaskCompletionSource<CredentialState>(TaskCreationOptions.RunContinuationsAsynchronously);

        new ASAuthorizationAppleIdProvider().GetCredentialState(userIdentifier, (state, error) =>
        {
            if (error is not null)
            {
                Fail(new PlatformException("credentials-error", error.LocalizedDescription));
                return;
            }

            switch (state)
            {
                case ASAuthorizationAppleIdProviderCredentialState.Authorized:
                    done.TrySetResult(CredentialState.Authorized);
                    break;
                case ASAuthorizationAppleIdProviderCredentialState.Revoked:
                    done.TrySetResult(CredentialState.Revoked);
                    break;
                case ASAuthorizationAppleIdProviderCredentialState.NotFound:
                    done.TrySetResult(CredentialState.NotFound);
                    break;
                default:
                    Fail(new PlatformException("unexpected-credentials-state", $"Unexpected credential state: {state}"));
                    break;
            }
        });

        return done.Task;

        void Fail(PlatformException exception) =>
            done.TrySetException(SignInWithAppleException.FromPlatformException(exception));
    }

    private async Task<object> PerformAsync(Func<ASAuthorizationRequest> createRequest,
        Func<ASAuthorization, object?> parse)
    {
        try
        {
            return await UiKit.OnMainThreadAsync(() =>
            {
                var authorization = new Authorization(parse, UiKit.KeyWindow(), ended => _running.Remove(ended));
                _running.Add(authorization);
                authorization.Perform(createRequest());
                return authorization.Task;
            }).Unwrap().ConfigureAwait(false);
        }
        catch (PlatformException exception)
        {
            throw SignInWithAppleException.FromPlatformException(exception);
        }
    }

    private static AuthorizationCredentialAppleID? ParseAppleId(ASAuthorization authorization)
    {
        if (authorization.GetCredential<ASAuthorizationAppleIdCredential>() is not { } credential)
            return null;

        var code = credential.AuthorizationCode?.ToString(NSStringEncoding.UTF8)
            ?? throw new SignInWithAppleAuthorizationException(AuthorizationErrorCode.InvalidResponse,
                "parseAuthorizationCredentialAppleID: `authorizationCode` field was `null`");

        return new AuthorizationCredentialAppleID(
            credential.User,
            credential.FullName?.GivenName,
            credential.FullName?.FamilyName,
            credential.Email,
            code,
            credential.IdentityToken?.ToString(NSStringEncoding.UTF8),
            credential.State);
    }

    private static AuthorizationCredentialPassword? ParsePassword(ASAuthorization authorization) =>
        authorization.GetCredential<ASPasswordCredential>() is { } credential
            ? new AuthorizationCredentialPassword(credential.User, credential.Password)
            : null;

    private sealed class Authorization(Func<ASAuthorization, object?> parse, UIWindow? window,
        Action<Authorization> ended)
        : NSObject, IASAuthorizationControllerDelegate, IASAuthorizationControllerPresentationContextProviding
    {
        private readonly TaskCompletionSource<object> _done =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private ASAuthorizationController? _controller;

        public Task<object> Task => _done.Task;

        public void Perform(ASAuthorizationRequest request)
        {
            _controller = new ASAuthorizationController([request]) { Delegate = this };
            // Swift sets no anchor and leaves the window to the system, as here when there is none
            if (window is not null)
                _controller.PresentationContextProvider = this;
            _controller.PerformRequests();
        }

        public UIWindow GetPresentationAnchor(ASAuthorizationController controller) => window!;

        [Export("authorizationController:didCompleteWithAuthorization:")]
        public void DidComplete(ASAuthorizationController controller, ASAuthorization authorization)
        {
            ended(this);

            // An exception must not leave a native callback
            try
            {
                if (parse(authorization) is { } credential)
                    _done.TrySetResult(credential);
                else
                    _done.TrySetException(new PlatformException("unknown-credentials",
                        $"Unexpected credentials: {authorization}"));
            }
            catch (Exception exception)
            {
                _done.TrySetException(exception);
            }
        }

        [Export("authorizationController:didCompleteWithError:")]
        public void DidComplete(ASAuthorizationController controller, NSError error)
        {
            ended(this);

            var code = error.Domain == ASAuthorizationError.Unknown.GetDomain()
                ? (ASAuthorizationError) (long) error.Code switch
                {
                    ASAuthorizationError.Canceled => "canceled",
                    ASAuthorizationError.InvalidResponse => "invalidResponse",
                    ASAuthorizationError.NotHandled => "notHandled",
                    ASAuthorizationError.Failed => "failed",
                    ASAuthorizationError.NotInteractive => "notInteractive",
                    ASAuthorizationError.MatchedExcludedCredential => "matchedExcludedCredential",
                    ASAuthorizationError.CredentialImport => "credentialImport",
                    ASAuthorizationError.CredentialExport => "credentialExport",
                    // Dart has no AuthorizationErrorCode for these two: UnknownSignInWithAppleException
                    ASAuthorizationError.PreferSignInWithApple => "preferSignInWithApple",
                    ASAuthorizationError.DeviceNotConfiguredForPasskeyCreation =>
                        "deviceNotConfiguredForPasskeyCreation",
                    _ => "unknown"
                }
                : "unknown";

            _done.TrySetException(new PlatformException($"authorization-error/{code}", error.LocalizedDescription));
        }
    }
}
