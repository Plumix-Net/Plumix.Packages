// Dart parity source (reference): pub.dev/packages/sign_in_with_apple_platform_interface 2.0.0,
// lib/sign_in_with_apple_platform_interface.dart (approximate)

namespace Plumix.SignInWithApple;

/// <summary>
/// The platform side of <see cref="SignInWithApple"/>; replace <see cref="Instance"/> in tests. Equivalent to
/// <c>SignInWithApplePlatform</c>: a method that is not overridden fails with <see cref="NotImplementedException"/>.
/// </summary>
public abstract class SignInWithApplePlatform
{
    /// <summary>The implementation in use; the running platform's by default.</summary>
    public static SignInWithApplePlatform Instance { get; set; } = CreateDefault();

    /// <summary>Whether Sign in with Apple works here.</summary>
    public virtual Task<bool> IsAvailableAsync() =>
        Task.FromException<bool>(new NotImplementedException("IsAvailableAsync() has not been implemented."));

    /// <summary>Runs the Apple ID authorization.</summary>
    /// <param name="scopes">What to ask for.</param>
    /// <param name="webAuthenticationOptions">The web flow's parameters; required on Android.</param>
    /// <param name="nonce">The nonce for the identity token.</param>
    /// <param name="state">Returned unchanged in the credential.</param>
    public virtual Task<AuthorizationCredentialAppleID> GetAppleIDCredentialAsync(
        IReadOnlyList<AppleIDAuthorizationScopes> scopes, WebAuthenticationOptions? webAuthenticationOptions = null,
        string? nonce = null, string? state = null) =>
        Task.FromException<AuthorizationCredentialAppleID>(
            new NotImplementedException("GetAppleIDCredentialAsync() has not been implemented."));

    /// <summary>The state of a user's credential.</summary>
    /// <param name="userIdentifier">The user's identifier from a sign-in.</param>
    public virtual Task<CredentialState> GetCredentialStateAsync(string userIdentifier) =>
        Task.FromException<CredentialState>(
            new NotImplementedException("GetCredentialStateAsync() has not been implemented."));

    /// <summary>A username and password from the Keychain.</summary>
    public virtual Task<AuthorizationCredentialPassword> GetKeychainCredentialAsync() =>
        Task.FromException<AuthorizationCredentialPassword>(
            new NotImplementedException("GetKeychainCredentialAsync() has not been implemented."));

#pragma warning disable CA1859 // the return type is the abstraction on purpose: each TFM returns another class
    private static SignInWithApplePlatform CreateDefault() =>
#if IOS
        new IosSignInWithApple();
#elif ANDROID
        new AndroidSignInWithApple();
#else
        new UnsupportedSignInWithApple();
#endif
#pragma warning restore CA1859
}
