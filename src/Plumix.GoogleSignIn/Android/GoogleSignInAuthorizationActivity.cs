// C#-only: Flutter hands a plugin the activity's results (ActivityPluginBinding.addActivityResultListener, used by
// google_sign_in_android's GoogleSignInPlugin.kt); Plumix has no plugin registry, so the consent screen is launched
// from an activity of the plugin's own, which receives the result whatever activity the app runs in.

using Android.Content;
using Android.OS;
using Activity = Android.App.Activity;

namespace Plumix.GoogleSignIn;

/// <summary>
/// A see-through activity that launches the consent screen of an authorization (a <c>PendingIntent</c>) and passes on
/// what it returned.
/// </summary>
[Android.App.Activity(Theme = "@android:style/Theme.Translucent.NoTitleBar", Exported = false)]
internal sealed class GoogleSignInAuthorizationActivity : Activity
{
    private const int RequestCode = 53294;

    private static Request? _pending;

    // The request this instance serves: a new one may already be pending when a finished instance is destroyed
    private Request? _request;

    /// <summary>Shows the consent screen over <paramref name="host"/>; gives the result intent, null without one.</summary>
    /// <exception cref="IntentSender.SendIntentException">The consent screen could not be launched.</exception>
    public static Task<Intent?> ShowAsync(Activity host, Android.App.PendingIntent consent)
    {
        var request = new Request(consent);
        Interlocked.Exchange(ref _pending, request)?.Done.TrySetException(new GoogleSignInException(
            GoogleSignInExceptionCode.Interrupted, "Another authorization request took over."));

        host.StartActivity(new Intent(host, typeof(GoogleSignInAuthorizationActivity)));
        return request.Done.Task;
    }

    /// <inheritdoc />
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        _request = _pending;
        if (_request is not { } request)
        {
            // Restored after the process died: whoever asked is gone
            Finish();
            return;
        }

        // Recreated for a configuration change: the consent screen is already there, its result comes here
        if (savedInstanceState is not null)
            return;

        try
        {
            StartIntentSenderForResult(request.Consent.IntentSender, RequestCode, null, 0, 0, 0);
        }
        catch (IntentSender.SendIntentException e)
        {
            Finish();
            Complete(done => done.TrySetException(e));
        }
    }

    /// <inheritdoc />
    protected override void OnActivityResult(int requestCode, Android.App.Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);

        if (requestCode != RequestCode)
            return;

        Finish();
        Complete(done => done.TrySetResult(data));
    }

    /// <inheritdoc />
    protected override void OnDestroy()
    {
        // Closed without a result (the task was cleared): not left waiting
        if (IsFinishing)
            Complete(done => done.TrySetResult(null));

        base.OnDestroy();
    }

    private void Complete(Action<TaskCompletionSource<Intent?>> complete)
    {
        if (_request is not { } request)
            return;

        _request = null;
        Interlocked.CompareExchange(ref _pending, null, request);
        complete(request.Done);
    }

    private sealed class Request(Android.App.PendingIntent consent)
    {
        public Android.App.PendingIntent Consent { get; } = consent;

        public TaskCompletionSource<Intent?> Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
