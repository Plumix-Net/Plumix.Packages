// Dart parity source (reference): pub.dev/packages/sign_in_with_apple 8.2.0,
// android/src/main/kotlin/com/aboutyou/dart_packages/sign_in_with_apple/SignInWithApplePlugin.kt;
// sign_in_with_apple_platform_interface 2.0.0, lib/method_channel_sign_in_with_apple.dart (approximate)
//
// Kotlin starts the Custom Tab from the Flutter activity and learns that it was closed from that activity's
// onActivityResult, which Flutter forwards to plugins. Plumix has no such forwarding, so the tab is started by an
// activity of the plugin (AppAuth-Android's AuthorizationManagementActivity works the same way). The callback returns to
// that activity rather than to the app's launcher activity, so the app's launchMode does not matter.

using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Util;
using AndroidX.Browser.CustomTabs;
using Plumix.UI;
using Uri = Android.Net.Uri;

namespace Plumix.SignInWithApple;

/// <summary>Android: Apple's web flow in a Custom Tab; the server's redirect comes back as a link.</summary>
internal sealed class AndroidSignInWithApple : SignInWithApplePlatform
{
    public static PendingAuthorization Pending { get; } = new();

    public override Task<bool> IsAvailableAsync() => Task.FromResult(true);

    public override Task<AuthorizationCredentialAppleID> GetAppleIDCredentialAsync(
        IReadOnlyList<AppleIDAuthorizationScopes> scopes, WebAuthenticationOptions? webAuthenticationOptions = null,
        string? nonce = null, string? state = null) =>
        WebAuthorization.RunAsync(scopes, webAuthenticationOptions, nonce, state, OpenAsync);

    public override Task<CredentialState> GetCredentialStateAsync(string userIdentifier) =>
        NotSupported<CredentialState>();

    public override Task<AuthorizationCredentialPassword> GetKeychainCredentialAsync() =>
        NotSupported<AuthorizationCredentialPassword>();

    private static Task<T> NotSupported<T>() =>
        Task.FromException<T>(new SignInWithAppleNotSupportedException("The current platform is not supported"));

    private static Task<string?> OpenAsync(string url)
    {
        if (ActivityTracker.Current is not { } activity)
            throw new PlatformException("MISSING_ACTIVITY", "Plugin is not attached to an activity", url);

        // On the main thread, so that it cannot come between CustomTabActivity's look for a new request and its closing
        var opened = new TaskCompletionSource<Task<string?>>(TaskCreationOptions.RunContinuationsAsynchronously);
        activity.RunOnUiThread(() =>
        {
            var (id, link) = Pending.Begin();
            try
            {
                activity.StartActivity(CustomTabActivity.CreateOpenIntent(activity, url, id));
            }
            catch (Java.Lang.Exception exception)
            {
                Pending.Fail(id, new PlatformException("error", exception.Message));
            }

            opened.SetResult(link);
        });
        return opened.Task.Unwrap();
    }
}

/// <summary>
/// Invisible; holds the Custom Tab above the app's activity. Opening a new request, or coming back from
/// <see cref="CallbackActivity"/>, clears the tab above it.
/// </summary>
[Activity(Name = "net.plumix.signinwithapple.CustomTabActivity", Exported = false,
    Theme = "@android:style/Theme.Translucent.NoTitleBar",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize
        | ConfigChanges.ScreenLayout | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.UiMode)]
internal sealed class CustomTabActivity : Activity
{
    private const string UrlExtra = "url";
    private const string IdExtra = "id";

    private int _id;

    /// <summary>Shows <paramref name="url"/> for the request <paramref name="id"/>.</summary>
    public static Intent CreateOpenIntent(Context context, string url, int id) =>
        CreateIntent(context).PutExtra(UrlExtra, url).PutExtra(IdExtra, id);

    /// <summary>Closes the tab and returns to the app.</summary>
    public static Intent CreateCloseIntent(Context context) => CreateIntent(context);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (savedInstanceState is null)
        {
            OpenTab(Intent);
            return;
        }

        // Recreated under the tab. After the process died nobody waits for the answer
        _id = savedInstanceState.GetInt(IdExtra);
        if (!AndroidSignInWithApple.Pending.IsPending(_id))
            Finish();
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        OpenTab(intent);
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        outState.PutInt(IdExtra, _id);
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);

        // The callback completes the request before it closes the tab: still pending means the user closed it
        AndroidSignInWithApple.Pending.Cancel(requestCode);

        // A newer request closed the tab: the OS reports that before it delivers the new intent, so stay for it
        if (!AndroidSignInWithApple.Pending.HasPending)
            Finish();
    }

    protected override void OnDestroy()
    {
        // Cleared together with the tab, for example by the launcher icon of a singleTask app
        if (IsFinishing)
            AndroidSignInWithApple.Pending.Cancel(_id);
        base.OnDestroy();
    }

    private static Intent CreateIntent(Context context) =>
        new Intent(context, typeof(CustomTabActivity)).AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);

    private void OpenTab(Intent? intent)
    {
        if (intent?.GetStringExtra(UrlExtra) is not { } url)
        {
            // The app may have asked again as soon as it got the answer: that request's intent comes next
            if (!AndroidSignInWithApple.Pending.HasPending)
                Finish();
            return;
        }

        _id = intent.GetIntExtra(IdExtra, 0);
        try
        {
            var tab = new CustomTabsIntent.Builder().Build();
            tab.Intent.SetData(Uri.Parse(url));
            StartActivityForResult(tab.Intent, _id, tab.StartAnimationBundle);
        }
        catch (ActivityNotFoundException exception)
        {
            // Flutter's channel reports an exception of the plugin with this code
            AndroidSignInWithApple.Pending.Fail(_id, new PlatformException("error", exception.Message));
            Finish();
        }
    }
}

/// <summary>
/// Opened by the server's redirect, <c>signinwithapple://callback?…</c>. Kotlin's <c>SignInWithAppleCallback</c>, which a
/// Flutter app declares in its own manifest; here the package's attributes put it into the app's manifest.
/// </summary>
[Activity(Name = "net.plumix.signinwithapple.CallbackActivity", Exported = true,
    Theme = "@android:style/Theme.Translucent.NoTitleBar")]
[IntentFilter([Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
    DataScheme = "signinwithapple", DataHost = "callback")]
internal sealed class CallbackActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // The activities run on the main thread: the tab closes after this method, when its request has the answer
        var answered = AndroidSignInWithApple.Pending.HasPending;
        if (answered)
            StartActivity(CustomTabActivity.CreateCloseIntent(this));
        else
            Log.Error("SignInWithApple", "Received Sign in with Apple callback, but no request is pending");

        Finish();
        if (answered)
            AndroidSignInWithApple.Pending.Complete(Intent?.DataString);
    }
}
