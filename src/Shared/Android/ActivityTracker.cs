// The Android activity a plugin shows its UI over. Flutter hands plugins the activity through ActivityAware
// (flutter/engine/.../embedding/engine/plugins/activity/ActivityPluginBinding.java); Plumix has no plugin registry, so
// each plugin follows the app's activities itself: a ContentProvider of the plugin (created by the OS before the first
// activity, as AndroidX Startup does) registers activity lifecycle callbacks on the Application.

using Android.App;
using Android.Content;
using Android.Database;
using Android.OS;
using Uri = Android.Net.Uri;

// Android warns (XA4214) about an app whose assemblies have Java types of the same full name, so each plugin has its own.
#if Plumix_GoogleSignIn
namespace Plumix.GoogleSignIn;
#elif Plumix_SignInWithApple
namespace Plumix.SignInWithApple;
#elif Plumix_InAppPurchase
namespace Plumix.InAppPurchase;
#endif

/// <summary>The app's activity in front, followed from the moment the process starts.</summary>
internal static class ActivityTracker
{
    private static readonly Lock Gate = new();

    // Those alive, the last one in front
    private static readonly List<WeakReference<Activity>> Activities = [];
    private static bool _registered;

    /// <summary>
    /// The activity in front, or null when the app has none. One that is closing does not count, but the one below it
    /// does: a plugin's or a library's see-through activity gives its answer while it closes, and the app may ask for
    /// the next UI right then.
    /// </summary>
    public static Activity? Current
    {
        get
        {
            lock (Gate)
            {
                for (var index = Activities.Count - 1; index >= 0; index--)
                    if (Activities[index].TryGetTarget(out var activity) && !activity.IsFinishing)
                        return activity;
                return null;
            }
        }
    }

    /// <summary>Starts following the app's activities; called by the plugin's provider at process start.</summary>
    public static void Register(Context context)
    {
        lock (Gate)
        {
            if (_registered || context.ApplicationContext is not Application application)
                return;

            application.RegisterActivityLifecycleCallbacks(new Callbacks());
            _registered = true;
        }
    }

    private static void Set(Activity activity)
    {
        lock (Gate)
        {
            Remove(activity);
            Activities.Add(new WeakReference<Activity>(activity));
        }
    }

    private static void Clear(Activity activity)
    {
        lock (Gate)
            Remove(activity);
    }

    private static void Remove(Activity activity) => Activities.RemoveAll(reference =>
        !reference.TryGetTarget(out var known) || ReferenceEquals(known, activity));

    private sealed class Callbacks : Java.Lang.Object, Application.IActivityLifecycleCallbacks
    {
        public void OnActivityCreated(Activity activity, Bundle? savedInstanceState) => Set(activity);

        public void OnActivityStarted(Activity activity) => Set(activity);

        public void OnActivityResumed(Activity activity) => Set(activity);

        public void OnActivityPaused(Activity activity)
        {
        }

        public void OnActivityStopped(Activity activity)
        {
        }

        public void OnActivitySaveInstanceState(Activity activity, Bundle outState)
        {
        }

        public void OnActivityDestroyed(Activity activity) => Clear(activity);
    }
}

/// <summary>
/// A provider that only starts <see cref="ActivityTracker"/>: the OS creates providers before any activity. Each
/// plugin declares a subclass with its own authority (<c>${applicationId}.plumix-…</c>).
/// </summary>
internal abstract class ActivityTrackerProvider : ContentProvider
{
    /// <inheritdoc />
    public override bool OnCreate()
    {
        if (Context is { } context)
            ActivityTracker.Register(context);
        return true;
    }

    /// <inheritdoc />
    public override ICursor? Query(Uri uri, string[]? projection, string? selection, string[]? selectionArgs,
        string? sortOrder) => null;

    /// <inheritdoc />
    public override string? GetType(Uri uri) => null;

    /// <inheritdoc />
    public override Uri? Insert(Uri uri, ContentValues? values) => null;

    /// <inheritdoc />
    public override int Delete(Uri uri, string? selection, string[]? selectionArgs) => 0;

    /// <inheritdoc />
    public override int Update(Uri uri, ContentValues? values, string? selection, string[]? selectionArgs) => 0;
}
