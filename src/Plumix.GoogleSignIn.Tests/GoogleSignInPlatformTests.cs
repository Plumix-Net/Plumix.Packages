// Dart parity source (reference): pub.dev/packages/google_sign_in_platform_interface 3.1.0,
// test/google_sign_in_platform_interface_test.dart. Not ported: "cannot be implemented with `implements`" and "can be
// mocked with `implements`" (a C# abstract class can only be extended).

using Xunit;

namespace Plumix.GoogleSignIn.Tests;

[Collection("platform")]
public class GoogleSignInPlatformTests
{
    [Fact]
    public void CanBeExtended()
    {
        var original = GoogleSignInPlatform.Instance;
        try
        {
            var extended = new ExtendsGoogleSignInPlatform();
            GoogleSignInPlatform.Instance = extended;
            Assert.Same(extended, GoogleSignInPlatform.Instance);
        }
        finally
        {
            GoogleSignInPlatform.Instance = original;
        }
    }

    [Fact]
    public void AuthenticationEvents_IsNullByDefault() =>
        Assert.Null(new ExtendsGoogleSignInPlatform().AuthenticationEvents);

    [Fact]
    public async Task ClearAuthorizationToken_IsNotImplementedByDefault() =>
        await Assert.ThrowsAsync<NotImplementedException>(() => new ExtendsGoogleSignInPlatform()
            .ClearAuthorizationTokenAsync(new ClearAuthorizationTokenParams("someToken")));

    [Fact]
    public void Data_IsComparedByValue()
    {
        Assert.Equal(new GoogleSignInUserData("email", "id", "displayName", "photoUrl"),
            new GoogleSignInUserData("email", "id", "displayName", "photoUrl"));
        Assert.Equal(new AuthenticationTokenData("idToken"), new AuthenticationTokenData("idToken"));
        Assert.Equal(new ClientAuthorizationTokenData("accessToken"), new ClientAuthorizationTokenData("accessToken"));
        Assert.Equal(new ServerAuthorizationTokenData("serverAuthCode"),
            new ServerAuthorizationTokenData("serverAuthCode"));
    }

    private sealed class ExtendsGoogleSignInPlatform : GoogleSignInPlatform
    {
        public override Task InitAsync(InitParameters parameters) => Task.CompletedTask;

        public override Task<AuthenticationResults?>? AttemptLightweightAuthenticationAsync(
            AttemptLightweightAuthenticationParameters parameters) => null;

        public override bool SupportsAuthenticate() => false;

        public override Task<AuthenticationResults> AuthenticateAsync(AuthenticateParameters parameters) =>
            throw new NotImplementedException();

        public override bool AuthorizationRequiresUserInteraction() => false;

        public override Task<ClientAuthorizationTokenData?> ClientAuthorizationTokensForScopesAsync(
            ClientAuthorizationTokensForScopesParameters parameters) =>
            Task.FromResult<ClientAuthorizationTokenData?>(null);

        public override Task<ServerAuthorizationTokenData?> ServerAuthorizationTokensForScopesAsync(
            ServerAuthorizationTokensForScopesParameters parameters) =>
            Task.FromResult<ServerAuthorizationTokenData?>(null);

        public override Task SignOutAsync(SignOutParams parameters) => Task.CompletedTask;

        public override Task DisconnectAsync(DisconnectParams parameters) => Task.CompletedTask;
    }
}
