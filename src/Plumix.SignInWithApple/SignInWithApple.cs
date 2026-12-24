// Dart parity source (reference): pub.dev/packages/sign_in_with_apple 8.2.0, lib/src/sign_in_with_apple.dart;
// sign_in_with_apple_platform_interface 2.0.0, lib/nonce.dart (approximate)

using System.Security.Cryptography;

namespace Plumix.SignInWithApple;

/// <summary>
/// Sign in with Apple: Apple's native sheet (<c>ASAuthorizationController</c>) on iOS, Apple's web page in a Custom Tab
/// on Android. Both return the identity token (a JWT signed by Apple; its audience is the bundle id on iOS, the Services
/// ID on Android) and a one-time authorization code for the backend.
///
/// iOS needs the "Sign in with Apple" capability: the <c>com.apple.developer.applesignin</c> entitlement
/// (<c>Default</c>) and the App ID's capability. Android needs a Services ID and a server that redirects Apple's answer
/// to <c>signinwithapple://callback</c>.
///
/// Equivalent to sign_in_with_apple's <c>SignInWithApple</c>. Deviations: macOS and the web are not covered; there
/// <see cref="IsAvailableAsync"/> is false and the calls throw <see cref="SignInWithAppleNotSupportedException"/>.
/// </summary>
public static class SignInWithApple
{
    // Dart's `_chars`, which has no W
    private const string NonceChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVXYZabcdefghijklmnopqrstuvwxyz-._";

    /// <summary>
    /// Whether Sign in with Apple works here: true on iOS and Android. When it is true,
    /// <see cref="GetAppleIDCredentialAsync"/> does not throw <see cref="SignInWithAppleNotSupportedException"/>.
    /// </summary>
    public static Task<bool> IsAvailableAsync() => SignInWithApplePlatform.Instance.IsAvailableAsync();

    /// <summary>
    /// Asks the user to sign in with their Apple ID. Name and email come only on the first authorization of the app
    /// (Apple shares them once); later sign-ins carry the tokens and, on iOS, the user identifier.
    ///
    /// On Android a user who closes the Custom Tab cancels the call, and a new call fails a pending one with an
    /// <see cref="UnknownSignInWithAppleException"/> of code <c>NEW_REQUEST</c>.
    /// </summary>
    /// <param name="scopes">What to ask for: the email, the full name.</param>
    /// <param name="webAuthenticationOptions">The web flow's Services ID and redirect: required on Android, ignored on
    /// iOS.</param>
    /// <param name="nonce">Put into the identity token's <c>nonce</c> claim as given (pass a SHA-256 of a raw nonce
    /// when the backend expects that); see <see cref="GenerateNonce"/>.</param>
    /// <param name="state">Returned unchanged in the credential. The package does not compare it; on Android check it
    /// yourself, any link can open the callback.</param>
    /// <exception cref="SignInWithAppleAuthorizationException">Cancelled or failed.</exception>
    /// <exception cref="SignInWithAppleNotSupportedException">Neither iOS nor Android.</exception>
    /// <exception cref="UnknownSignInWithAppleException">Another native error.</exception>
    /// <exception cref="ArgumentException">Android, and <paramref name="webAuthenticationOptions"/> is null.</exception>
    public static Task<AuthorizationCredentialAppleID> GetAppleIDCredentialAsync(
        IReadOnlyList<AppleIDAuthorizationScopes> scopes, WebAuthenticationOptions? webAuthenticationOptions = null,
        string? nonce = null, string? state = null) =>
        SignInWithApplePlatform.Instance.GetAppleIDCredentialAsync(scopes, webAuthenticationOptions, nonce, state);

    /// <summary>
    /// Whether the user's Apple ID still authorizes this app. iOS only, the only platform that gives a user identifier.
    /// </summary>
    /// <param name="userIdentifier">The <see cref="AuthorizationCredentialAppleID.UserIdentifier"/> of a sign-in.</param>
    /// <exception cref="SignInWithAppleCredentialsException">The state could not be read.</exception>
    /// <exception cref="SignInWithAppleNotSupportedException">Not iOS.</exception>
    public static Task<CredentialState> GetCredentialStateAsync(string userIdentifier) =>
        SignInWithApplePlatform.Instance.GetCredentialStateAsync(userIdentifier);

    /// <summary>
    /// Asks for a username and password stored in the Keychain for the website associated with the app. iOS only.
    /// Equivalent to <c>getKeychainCredential</c>.
    /// </summary>
    /// <exception cref="SignInWithAppleAuthorizationException">Cancelled, or the Keychain has no credentials.</exception>
    /// <exception cref="SignInWithAppleNotSupportedException">Not iOS.</exception>
    public static Task<AuthorizationCredentialPassword> GetKeychainCredentialAsync() =>
        SignInWithApplePlatform.Instance.GetKeychainCredentialAsync();

    /// <summary>
    /// A cryptographically secure random nonce. Equivalent to the top-level function <c>generateNonce</c>.
    /// </summary>
    /// <param name="length">The number of characters.</param>
    public static string GenerateNonce(int length = 32) => RandomNumberGenerator.GetString(NonceChars, length);
}
