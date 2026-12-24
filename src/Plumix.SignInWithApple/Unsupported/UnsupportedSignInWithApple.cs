namespace Plumix.SignInWithApple;

/// <summary>Neither iOS nor Android: not available.</summary>
internal sealed class UnsupportedSignInWithApple : SignInWithApplePlatform
{
    public override Task<bool> IsAvailableAsync() => Task.FromResult(false);

    public override Task<AuthorizationCredentialAppleID> GetAppleIDCredentialAsync(
        IReadOnlyList<AppleIDAuthorizationScopes> scopes, WebAuthenticationOptions? webAuthenticationOptions = null,
        string? nonce = null, string? state = null) => NotSupported<AuthorizationCredentialAppleID>();

    public override Task<CredentialState> GetCredentialStateAsync(string userIdentifier) =>
        NotSupported<CredentialState>();

    public override Task<AuthorizationCredentialPassword> GetKeychainCredentialAsync() =>
        NotSupported<AuthorizationCredentialPassword>();

    private static Task<T> NotSupported<T>() =>
        Task.FromException<T>(new SignInWithAppleNotSupportedException("The current platform is not supported"));
}
