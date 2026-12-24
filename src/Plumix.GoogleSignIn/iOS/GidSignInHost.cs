// The iOS side of GidSignIn: what the GoogleSignIn-iOS SDK (under google_sign_in_ios 6.3.7) does through AppAuth's
// ASWebAuthenticationSession user agent and GTMAppAuth's Keychain store, and the plugin's configuration files
// (GoogleSignInPlugin.swift) (approximate)

using AuthenticationServices;
using Foundation;
using Plumix.Plugins;
using Security;
using UIKit;

namespace Plumix.GoogleSignIn;

/// <summary>
/// Google's page in <c>ASWebAuthenticationSession</c> (shares Safari's Google session), the session in the Keychain;
/// without a Keychain (an unsigned simulator build) there is just nothing to restore.
/// </summary>
internal sealed class GidSignInHost : IGidSignInHost
{
    private readonly Lazy<NSDictionary?> _serviceInfo = new(() =>
        NSBundle.MainBundle.PathForResource("GoogleService-Info", "plist") is { } path
            ? NSMutableDictionary.FromFile(path)
            : null);

    private ASWebAuthenticationSession? _session;

    public string? ServiceInfo(string key) => (_serviceInfo.Value?[key] as NSString)?.ToString();

    public string? InfoPlist(string key) => (NSBundle.MainBundle.ObjectForInfoDictionary(key) as NSString)?.ToString();

    public Task<Uri> AuthorizeAsync(Uri url, string callbackScheme)
    {
        var done = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);

        return UiKit.OnMainThreadAsync(() =>
        {
            var window = UiKit.KeyWindow()
                ?? throw new GoogleSignInException(GoogleSignInExceptionCode.UiUnavailable,
                    "No window is available to show the sign-in UI.");

            ASWebAuthenticationSessionCompletionHandler completion = (callback, error) =>
                {
                    _session = null;

                    if (callback?.AbsoluteString is { } answer)
                        done.TrySetResult(new Uri(answer));
                    else if (error is not null && error.Domain == ASWebAuthenticationSessionErrorCode.CanceledLogin.GetDomain()
                             && error.Code == (long) ASWebAuthenticationSessionErrorCode.CanceledLogin)
                        done.TrySetException(new GoogleSignInException(GoogleSignInExceptionCode.Canceled,
                            "The user canceled the sign-in flow."));
                    else
                        done.TrySetException(new GoogleSignInException(GoogleSignInExceptionCode.UnknownError,
                            error?.LocalizedDescription ?? "The sign-in page returned nothing."));
                };

            var authorization = new NSUrl(url.AbsoluteUri);
            var session = OperatingSystem.IsIOSVersionAtLeast(17, 4)
                ? new ASWebAuthenticationSession(authorization, ASWebAuthenticationSessionCallback.Create(callbackScheme),
                    completion)
                : Legacy(authorization, callbackScheme, completion);
            session.PresentationContextProvider = new Anchor(window);
            // Keep Safari's Google session, as the SDK does: a returning user just picks the account
            session.PrefersEphemeralWebBrowserSession = false;

            _session = session;
            if (!session.Start())
            {
                _session = null;
                done.TrySetException(new GoogleSignInException(GoogleSignInExceptionCode.UiUnavailable,
                    "The sign-in page could not be shown."));
            }
        }).ContinueWith(started => started.IsFaulted ? Task.FromException<Uri>(started.Exception!.InnerException!)
            : done.Task, TaskScheduler.Default).Unwrap();
    }

    [System.Runtime.Versioning.ObsoletedOSPlatform("ios17.4")]
    private static ASWebAuthenticationSession Legacy(NSUrl url, string scheme,
        ASWebAuthenticationSessionCompletionHandler completion) => new(url, scheme, completion);

    public string? ReadSession()
    {
        var match = SecKeyChain.QueryAsData(Query(), false, out var status);
        return status == SecStatusCode.Success && match is not null ? match.ToString(NSStringEncoding.UTF8) : null;
    }

    public void WriteSession(string session)
    {
        DeleteSession();
        // A generic password, readable after the first unlock
        var record = Query();
        record.ValueData = NSData.FromString(session, NSStringEncoding.UTF8);
        record.Accessible = SecAccessible.AfterFirstUnlockThisDeviceOnly;
        // errSecMissingEntitlement on an unsigned simulator build: nothing to restore after a restart there
        SecKeyChain.Add(record);
    }

    public void DeleteSession() => SecKeyChain.Remove(Query());

    private static SecRecord Query() => new(SecKind.GenericPassword)
    {
        Service = "net.plumix.google_sign_in",
        Account = "session"
    };

    private sealed class Anchor(UIWindow window) : NSObject, IASWebAuthenticationPresentationContextProviding
    {
        public UIWindow GetPresentationAnchor(ASWebAuthenticationSession session) => window;
    }
}
