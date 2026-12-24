using Android.Content;

namespace Plumix.SignInWithApple;

/// <summary>Starts following the app's activities at process start (see <see cref="ActivityTracker"/>).</summary>
[ContentProvider(["${applicationId}.plumix-sign-in-with-apple"], Exported = false)]
internal sealed class SignInWithAppleActivityTracker : ActivityTrackerProvider;
