// Dart parity source: pub.dev/packages/sign_in_with_apple_platform_interface 2.0.0,
// test/authorization_credential_test.dart, lib/method_channel_sign_in_with_apple.dart (_signInWithAppleAndroid)
// (approximate)

using System.Text.Json;
using Plumix.UI;
using Xunit;

namespace Plumix.SignInWithApple.Tests;

public sealed class WebAuthorizationTests
{
    private static readonly WebAuthenticationOptions Options =
        new("com.example.service", new Uri("https://example.com/callbacks/sign_in_with_apple"));

    [Fact]
    public void ParseCallback_OnlyCode()
    {
        var parsed = WebAuthorization.ParseCallback(
            "signinwithapple://callback?code=c7d1b13b5f1dd4c46ae22a128c2f28c2e.0.nrqtw.7xH1wz9jb9jyk8i5v2K2Jg");

        Assert.Equal("c7d1b13b5f1dd4c46ae22a128c2f28c2e.0.nrqtw.7xH1wz9jb9jyk8i5v2K2Jg", parsed.AuthorizationCode);
        Assert.Null(parsed.UserIdentifier);
        Assert.Null(parsed.IdentityToken);
        Assert.Null(parsed.State);
    }

    [Fact]
    public void ParseCallback_WithUser()
    {
        var parsed = WebAuthorization.ParseCallback(
            "signinwithapple://callback?code=c7253d404c180400eaa4691aa9c8c07ff.0.nrqtw.OALT9--SjOoLRti_wvrF5Q&user=" +
            "%7B%22name%22%3A%7B%22firstName%22%3A%22Timm%22%2C%22lastName%22%3A%22Preetz%22%7D%2C%22email%22%3A%22" +
            "4rtppgbhgb%40privaterelay.appleid.com%22%7D");

        Assert.Equal("c7253d404c180400eaa4691aa9c8c07ff.0.nrqtw.OALT9--SjOoLRti_wvrF5Q", parsed.AuthorizationCode);
        Assert.Equal("Timm", parsed.GivenName);
        Assert.Equal("Preetz", parsed.FamilyName);
        Assert.Equal("4rtppgbhgb@privaterelay.appleid.com", parsed.Email);
    }

    [Fact]
    public void ParseCallback_WithUserButOnlyEmail()
    {
        var parsed = WebAuthorization.ParseCallback(
            "signinwithapple://callback?code=c&user=" +
            "%7B%22email%22%3A%224rtppgbhgb%40privaterelay.appleid.com%22%7D");

        Assert.Null(parsed.GivenName);
        Assert.Null(parsed.FamilyName);
        Assert.Equal("4rtppgbhgb@privaterelay.appleid.com", parsed.Email);
    }

    [Fact]
    public void ParseCallback_TokenAndFormEncodedState()
    {
        var parsed = WebAuthorization.ParseCallback(
            "signinwithapple://callback?state=a+b%2Bc%3D&code=c&id_token=x.y.z&flag&#fragment");

        Assert.Equal("a b+c=", parsed.State);
        Assert.Equal("x.y.z", parsed.IdentityToken);
    }

    [Theory]
    [InlineData("signinwithapple://callback?error=user_cancelled_authorize", AuthorizationErrorCode.Canceled)]
    [InlineData("signinwithapple://callback?error=user_cancelled_authorize&code=c", AuthorizationErrorCode.Canceled)]
    [InlineData("signinwithapple://callback?error=other", AuthorizationErrorCode.InvalidResponse)]
    [InlineData("signinwithapple://callback", AuthorizationErrorCode.InvalidResponse)]
    public void ParseCallback_Errors(string link, AuthorizationErrorCode expected)
    {
        var exception = Assert.Throws<SignInWithAppleAuthorizationException>(() => WebAuthorization.ParseCallback(link));

        Assert.Equal(expected, exception.Code);
    }

    [Fact]
    public void ParseCallback_MalformedUser_Throws() =>
        Assert.ThrowsAny<JsonException>(() => WebAuthorization.ParseCallback("signinwithapple://callback?code=c&user=x"));

    [Fact]
    public void CreateUrl_EncodesAsDartsUri()
    {
        Assert.Equal(
            "https://appleid.apple.com/auth/authorize?client_id=com.example.service" +
            "&redirect_uri=https%3A%2F%2Fexample.com%2Fcallbacks%2Fsign_in_with_apple&scope=email+name" +
            "&response_type=code+id_token&response_mode=form_post&nonce=n-._~&state=a%2Bb%26c",
            WebAuthorization.CreateUrl([AppleIDAuthorizationScopes.Email, AppleIDAuthorizationScopes.FullName], Options,
                "n-._~", "a+b&c"));
    }

    [Fact]
    public void CreateUrl_LeavesOutWhatIsNull_AndKeepsTheRedirectAsWritten()
    {
        Assert.Equal(
            "https://appleid.apple.com/auth/authorize?client_id=id&redirect_uri=https%3A%2F%2Fexample.com&scope" +
            "&response_type=code+id_token&response_mode=form_post",
            WebAuthorization.CreateUrl([], new WebAuthenticationOptions("id", new Uri("https://example.com")), null,
                null));
    }

    [Fact]
    public async Task Run_WithoutOptions_Throws()
    {
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            WebAuthorization.RunAsync([], null, null, null, _ => Task.FromResult<string?>("")));

        Assert.Contains("must be provided on Android", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WithoutALink_IsAnInvalidResponse()
    {
        var exception = await Assert.ThrowsAsync<SignInWithAppleAuthorizationException>(() =>
            WebAuthorization.RunAsync([], Options, null, null, _ => Task.FromResult<string?>(null)));

        Assert.Equal(AuthorizationErrorCode.InvalidResponse, exception.Code);
    }

    [Fact]
    public async Task Pending_CallbackCompletesTheCall_AndTheTabClosingAfterwardsIsIgnored()
    {
        var pending = new PendingAuthorization();
        var id = 0;
        var call = Run(pending, value => id = value);
        Assert.True(pending.IsPending(id));

        Assert.True(pending.Complete("signinwithapple://callback?code=c&state=s"));
        pending.Cancel(id);

        Assert.Equal(("c", "s"), ((await call).AuthorizationCode, (await call).State));
        Assert.False(pending.IsPending(id));
        Assert.False(pending.Complete("signinwithapple://callback?code=other"));
    }

    [Fact]
    public async Task Pending_ClosedTabCancels()
    {
        var pending = new PendingAuthorization();
        var id = 0;
        var call = Run(pending, value => id = value);

        pending.Cancel(id);
        Assert.False(pending.HasPending);

        var exception = await Assert.ThrowsAsync<SignInWithAppleAuthorizationException>(() => call);
        Assert.Equal(AuthorizationErrorCode.Canceled, exception.Code);
        Assert.Equal("The user closed the Custom Tab", exception.Reason);
    }

    [Fact]
    public async Task Pending_NewRequestFailsTheOldOne_WhoseTabCannotCancelTheNewOne()
    {
        var pending = new PendingAuthorization();
        var firstId = 0;
        var first = Run(pending, value => firstId = value);
        var second = Run(pending, _ => { });

        var exception = await Assert.ThrowsAsync<UnknownSignInWithAppleException>(() => first);
        Assert.Equal("NEW_REQUEST", exception.Code);

        pending.Cancel(firstId);
        Assert.True(pending.HasPending);
        pending.Complete("signinwithapple://callback?code=c");
        Assert.Equal("c", (await second).AuthorizationCode);
    }

    [Fact]
    public async Task Pending_NativeError_IsUnknown()
    {
        var pending = new PendingAuthorization();
        var id = 0;
        var call = Run(pending, value => id = value);

        pending.Fail(id, new PlatformException("error", "No Activity found"));

        Assert.Equal("error", (await Assert.ThrowsAsync<UnknownSignInWithAppleException>(() => call)).Code);
    }

    private static Task<AuthorizationCredentialAppleID> Run(PendingAuthorization pending, Action<int> begun) =>
        WebAuthorization.RunAsync([], Options, null, null, _ =>
        {
            var (id, link) = pending.Begin();
            begun(id);
            return link;
        });
}
