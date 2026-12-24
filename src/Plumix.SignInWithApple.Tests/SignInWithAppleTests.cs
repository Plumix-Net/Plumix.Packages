// Dart parity source: pub.dev/packages/sign_in_with_apple 8.2.0, test/sign_in_with_apple_test.dart;
// sign_in_with_apple_platform_interface 2.0.0, test/nonce_test.dart, lib/exceptions.dart (approximate)

using Plumix.UI;
using Xunit;

namespace Plumix.SignInWithApple.Tests;

/// <summary>Replaces <see cref="SignInWithApplePlatform.Instance"/>, so it does not run next to other such tests.</summary>
[Collection(nameof(SignInWithApplePlatform))]
public sealed class SignInWithAppleTests : IDisposable
{
    private readonly SignInWithApplePlatform _original = SignInWithApplePlatform.Instance;

    public void Dispose() => SignInWithApplePlatform.Instance = _original;

    [Fact]
    public async Task GetAppleIDCredential_PassesTheRequestAndReturnsTheCredential()
    {
        var platform = new FakePlatform();
        SignInWithApplePlatform.Instance = platform;
        var options = new WebAuthenticationOptions("com.example", new Uri("https://example.com"));

        var credential = await SignInWithApple.GetAppleIDCredentialAsync(
            [AppleIDAuthorizationScopes.Email, AppleIDAuthorizationScopes.FullName], options, "nonce", "state");

        Assert.Equal("authorizationCode", credential.AuthorizationCode);
        Assert.Equal([AppleIDAuthorizationScopes.Email, AppleIDAuthorizationScopes.FullName], platform.Scopes!);
        Assert.Same(options, platform.Options);
        Assert.Equal(("nonce", "state"), (platform.Nonce, platform.State));
    }

    [Fact]
    public async Task GetKeychainCredential_ReturnsUsernameAndPassword()
    {
        SignInWithApplePlatform.Instance = new FakePlatform();

        Assert.Equal(new AuthorizationCredentialPassword("user1", "admin"),
            await SignInWithApple.GetKeychainCredentialAsync());
    }

    [Fact]
    public async Task PlatformDefaults_AreNotImplemented()
    {
        SignInWithApplePlatform.Instance = new EmptyPlatform();

        await Assert.ThrowsAsync<NotImplementedException>(SignInWithApple.IsAvailableAsync);
        await Assert.ThrowsAsync<NotImplementedException>(() => SignInWithApple.GetAppleIDCredentialAsync([]));
        await Assert.ThrowsAsync<NotImplementedException>(() => SignInWithApple.GetCredentialStateAsync("user"));
        await Assert.ThrowsAsync<NotImplementedException>(SignInWithApple.GetKeychainCredentialAsync);
    }

    [Fact]
    public async Task OnPlainDotNet_ItIsNotAvailable()
    {
        Assert.False(await SignInWithApple.IsAvailableAsync());

        // Failed tasks, not exceptions thrown by the call
        var signIn = SignInWithApple.GetAppleIDCredentialAsync([AppleIDAuthorizationScopes.Email]);
        var state = SignInWithApple.GetCredentialStateAsync("user");
        var keychain = SignInWithApple.GetKeychainCredentialAsync();

        await Assert.ThrowsAsync<SignInWithAppleNotSupportedException>(() => signIn);
        await Assert.ThrowsAsync<SignInWithAppleNotSupportedException>(() => state);
        await Assert.ThrowsAsync<SignInWithAppleNotSupportedException>(() => keychain);
    }

    [Fact]
    public void GenerateNonce_HasTheLengthAndDartsCharacters()
    {
        Assert.Equal(40, SignInWithApple.GenerateNonce(length: 40).Length);
        Assert.Equal(32, SignInWithApple.GenerateNonce().Length);
        Assert.NotEqual(SignInWithApple.GenerateNonce(), SignInWithApple.GenerateNonce());
        Assert.Matches("^[0-9A-VX-Za-z._-]+$", SignInWithApple.GenerateNonce(5000));
    }

    [Fact]
    public void Requests_ToJson()
    {
        var full = new AppleIDAuthorizationRequest(
            [AppleIDAuthorizationScopes.FullName, AppleIDAuthorizationScopes.Email], "n", "s").ToJson();
        Assert.Equal("appleid", full["type"]);
        Assert.Equal("n", full["nonce"]);
        Assert.Equal("s", full["state"]);
        Assert.Equal(["fullName", "email"], Assert.IsType<string[]>(full["scopes"]));

        var empty = new AppleIDAuthorizationRequest().ToJson();
        Assert.Equal(["scopes", "type"], empty.Keys.Order());

        Assert.Equal("password", Assert.Single(new PasswordAuthorizationRequest().ToJson()).Value);
    }

    [Fact]
    public void ToString_DoesNotPrintSecrets()
    {
        Assert.Equal("AuthorizationCredentialAppleID(001.abc, Ann, null, a@b.c, [identityToken set: true], null)",
            new AuthorizationCredentialAppleID("001.abc", "Ann", null, "a@b.c", "code", "secret.jwt", null).ToString());
        Assert.Equal("AuthorizationCredentialPassword(user1, [REDACTED password])",
            new AuthorizationCredentialPassword("user1", "admin").ToString());
        Assert.Equal("AppleIDAuthorizationRequest(scopes: [AppleIDAuthorizationScopes.Email])",
            new AppleIDAuthorizationRequest([AppleIDAuthorizationScopes.Email], "nonce", "state").ToString());
        Assert.Equal("PasswordAuthorizationRequest()", new PasswordAuthorizationRequest().ToString());
    }

    [Theory]
    [InlineData("unknown", AuthorizationErrorCode.Unknown)]
    [InlineData("canceled", AuthorizationErrorCode.Canceled)]
    [InlineData("invalidResponse", AuthorizationErrorCode.InvalidResponse)]
    [InlineData("notHandled", AuthorizationErrorCode.NotHandled)]
    [InlineData("notInteractive", AuthorizationErrorCode.NotInteractive)]
    [InlineData("failed", AuthorizationErrorCode.Failed)]
    [InlineData("credentialImport", AuthorizationErrorCode.CredentialImport)]
    [InlineData("credentialExport", AuthorizationErrorCode.CredentialExport)]
    [InlineData("matchedExcludedCredential", AuthorizationErrorCode.MatchedExcludedCredential)]
    public void FromPlatformException_AuthorizationErrors(string native, AuthorizationErrorCode expected)
    {
        var exception = Assert.IsType<SignInWithAppleAuthorizationException>(
            SignInWithAppleException.FromPlatformException(
                new PlatformException($"authorization-error/{native}", "why")));

        Assert.Equal(expected, exception.Code);
        Assert.Equal("why", exception.Reason);
        Assert.Equal($"SignInWithAppleAuthorizationException(AuthorizationErrorCode.{expected}, why)",
            exception.Message);
    }

    [Fact]
    public void FromPlatformException_OtherErrors()
    {
        var notSupported = Assert.IsType<SignInWithAppleNotSupportedException>(
            SignInWithAppleException.FromPlatformException(new PlatformException("not-supported")));
        Assert.Equal("no message provided", notSupported.Reason);

        var credentials = Assert.IsType<SignInWithAppleCredentialsException>(
            SignInWithAppleException.FromPlatformException(new PlatformException("credentials-error", "why")));
        Assert.Equal("why", credentials.Reason);
        Assert.Equal("SignInWithAppleCredentialsException(why)", credentials.Message);

        // iOS has these codes, Dart's AuthorizationErrorCode does not
        var native = new PlatformException("authorization-error/preferSignInWithApple", null, 42);
        var unknown = Assert.IsType<UnknownSignInWithAppleException>(
            SignInWithAppleException.FromPlatformException(native));
        Assert.Equal((native.Code, null, 42), (unknown.Code, unknown.ErrorMessage, unknown.Details));
        Assert.Same(native, unknown.InnerException);
        Assert.Equal("UnknownSignInWithAppleException(authorization-error/preferSignInWithApple, null, 42)",
            unknown.Message);
    }

    private sealed class EmptyPlatform : SignInWithApplePlatform;

    private sealed class FakePlatform : SignInWithApplePlatform
    {
        public IReadOnlyList<AppleIDAuthorizationScopes>? Scopes { get; private set; }

        public WebAuthenticationOptions? Options { get; private set; }

        public string? Nonce { get; private set; }

        public string? State { get; private set; }

        public override Task<AuthorizationCredentialAppleID> GetAppleIDCredentialAsync(
            IReadOnlyList<AppleIDAuthorizationScopes> scopes, WebAuthenticationOptions? webAuthenticationOptions = null,
            string? nonce = null, string? state = null)
        {
            (Scopes, Options, Nonce, State) = (scopes, webAuthenticationOptions, nonce, state);
            return Task.FromResult(new AuthorizationCredentialAppleID("some userIdentifier", "some givenName",
                "some familyName", "some@email.com", "authorizationCode", "identityToken", null));
        }

        public override Task<AuthorizationCredentialPassword> GetKeychainCredentialAsync() =>
            Task.FromResult(new AuthorizationCredentialPassword("user1", "admin"));
    }
}
