// Dart parity source (reference): pub.dev/packages/google_sign_in_android 7.2.18, test/google_sign_in_android_test.dart

using Xunit;

namespace Plumix.GoogleSignIn.Tests;

public class GoogleSignInAndroidTests
{
    private static readonly string[] Scopes = ["a", "b"];

    private static readonly AndroidCredential Credential = new("john.doe@gmail.com", "8162538176523816253123", "idToken",
        "John Doe", "https://lh5.googleusercontent.com/photo.jpg");

    private readonly FakeApi _api = new();
    private readonly GoogleSignInAndroid _signIn;

    public GoogleSignInAndroidTests() => _signIn = new GoogleSignInAndroid(_api);

    [Fact]
    public void Support()
    {
        Assert.True(_signIn.SupportsAuthenticate());
        Assert.False(_signIn.AuthorizationRequiresUserInteraction());
        Assert.Null(_signIn.AuthenticationEvents);
    }

    [Fact]
    public async Task Lightweight_CallsWithAndWithoutFilterToAuthorized()
    {
        _api.Credentials = _ => new GetCredentialFailure(GetCredentialFailureType.NoCredential);
        await _signIn.InitAsync(new InitParameters(ServerClientId: "id", Nonce: "n"));

        Assert.Null(await LightweightAsync());
        Assert.Equal([
            new GetCredentialParameters(false, true, true, "id", null, "n"),
            new GetCredentialParameters(false, false, false, "id", null, "n")
        ], _api.CredentialCalls);
    }

    [Fact]
    public async Task Lightweight_OnlyCallsWithFilterToAuthorizedIfHostedDomainIsSet()
    {
        _api.Credentials = _ => new GetCredentialFailure(GetCredentialFailureType.NoCredential);
        await _signIn.InitAsync(new InitParameters(ServerClientId: "id", HostedDomain: "example.com"));

        Assert.Null(await LightweightAsync());
        Assert.True(Assert.Single(_api.CredentialCalls).FilterToAuthorized);
    }

    [Theory]
    [InlineData("explicit", "explicit")]
    [InlineData(null, "json")]
    public async Task Authenticate_PassesParametersAndReturnsTheUser(string? serverClientId, string expected)
    {
        _api.JsonServerClientId = "json";
        await _signIn.InitAsync(new InitParameters("ignored", serverClientId, "n", "example.com"));

        var result = await _signIn.AuthenticateAsync(new AuthenticateParameters());

        Assert.Equal(new GetCredentialParameters(true, false, false, expected, "example.com", "n"),
            Assert.Single(_api.CredentialCalls));
        Assert.Equal(MockPlatform.Results("idToken"), result);
    }

    [Theory]
    [InlineData(nameof(GetCredentialFailureType.NoCredential), GoogleSignInExceptionCode.UnknownError)]
    [InlineData(nameof(GetCredentialFailureType.MissingServerClientId), GoogleSignInExceptionCode.ClientConfigurationError)]
    [InlineData(nameof(GetCredentialFailureType.UnexpectedCredentialType), GoogleSignInExceptionCode.ProviderConfigurationError)]
    [InlineData(nameof(GetCredentialFailureType.Unsupported), GoogleSignInExceptionCode.ProviderConfigurationError)]
    [InlineData(nameof(GetCredentialFailureType.ProviderConfigurationIssue), GoogleSignInExceptionCode.ProviderConfigurationError)]
    [InlineData(nameof(GetCredentialFailureType.Interrupted), GoogleSignInExceptionCode.Interrupted)]
    [InlineData(nameof(GetCredentialFailureType.Canceled), GoogleSignInExceptionCode.Canceled)]
    [InlineData(nameof(GetCredentialFailureType.NoActivity), GoogleSignInExceptionCode.UiUnavailable)]
    [InlineData(nameof(GetCredentialFailureType.Unknown), GoogleSignInExceptionCode.UnknownError)]
    public async Task Authenticate_MapsFailures(string type, GoogleSignInExceptionCode code)
    {
        _api.Credentials = _ => new GetCredentialFailure(Enum.Parse<GetCredentialFailureType>(type), "m", "d");
        var e = await Assert.ThrowsAsync<GoogleSignInException>(() =>
            _signIn.AuthenticateAsync(new AuthenticateParameters()));
        Assert.Equal((code, "d"), (e.Code, e.Details));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ClientAuthorization_PassesExpectedValues(bool prompt)
    {
        await _signIn.InitAsync(new InitParameters(ServerClientId: "id", HostedDomain: "example.com"));

        Assert.Equal("access", (await ClientAsync("e", prompt))?.AccessToken);

        var (parameters, prompted) = Assert.Single(_api.AuthorizeCalls);
        Assert.Equal(new AuthorizeParameters(Scopes, "e", "example.com", null), parameters);
        Assert.Equal(prompt, prompted);
    }

    [Fact]
    public async Task ServerAuthorization_RequestsARefreshToken()
    {
        await _signIn.InitAsync(new InitParameters(ServerClientId: "id"));

        Assert.Equal("code", (await ServerAsync("e"))?.ServerAuthCode);
        Assert.Equal("id", Assert.Single(_api.AuthorizeCalls).Parameters.ServerClientIdForForcedRefreshToken);
    }

    [Fact]
    public async Task Authorization_IsNullWhenUnauthorized()
    {
        _api.Authorization = new AuthorizeFailure(AuthorizeFailureType.Unauthorized);
        Assert.Null(await ClientAsync("e", prompt: false));
        Assert.Null(await ServerAsync("e"));
    }

    [Theory]
    [InlineData(nameof(AuthorizeFailureType.PendingIntentException), GoogleSignInExceptionCode.Canceled)]
    [InlineData(nameof(AuthorizeFailureType.AuthorizeFailure), GoogleSignInExceptionCode.UnknownError)]
    [InlineData(nameof(AuthorizeFailureType.ApiException), GoogleSignInExceptionCode.UnknownError)]
    [InlineData(nameof(AuthorizeFailureType.NoActivity), GoogleSignInExceptionCode.UiUnavailable)]
    public async Task Authorization_MapsFailures(string type, GoogleSignInExceptionCode code)
    {
        _api.Authorization = new AuthorizeFailure(Enum.Parse<AuthorizeFailureType>(type), "m");
        Assert.Equal(code, (await Assert.ThrowsAsync<GoogleSignInException>(() => ClientAsync("e", true))).Code);
        Assert.Equal(code, (await Assert.ThrowsAsync<GoogleSignInException>(() => ServerAsync("e"))).Code);
    }

    [Fact]
    public async Task ClearAuthorizationTokenAndSignOut_CallThrough()
    {
        await _signIn.ClearAuthorizationTokenAsync(new ClearAuthorizationTokenParams("t"));
        await _signIn.SignOutAsync(new SignOutParams());
        Assert.Equal(["clear t", "signOut"], _api.Log);
    }

    [Fact]
    public async Task Disconnect_RevokesAccountsOnceAndSignsOut()
    {
        // Authenticated only: revoked with "openid"; authorized: with a granted scope
        await _signIn.AuthenticateAsync(new AuthenticateParameters());
        await _signIn.DisconnectAsync(new DisconnectParams());
        await ClientAsync("other@example.com", prompt: true);
        await _signIn.DisconnectAsync(new DisconnectParams());
        await _signIn.DisconnectAsync(new DisconnectParams());

        Assert.Equal([
            "revoke john.doe@gmail.com openid", "signOut", "revoke other@example.com granted", "signOut", "signOut"
        ], _api.Log);
    }

    private Task<AuthenticationResults?> LightweightAsync() =>
        _signIn.AttemptLightweightAuthenticationAsync(new AttemptLightweightAuthenticationParameters());

    private Task<ClientAuthorizationTokenData?> ClientAsync(string? email, bool prompt) =>
        _signIn.ClientAuthorizationTokensForScopesAsync(new ClientAuthorizationTokensForScopesParameters(
            new AuthorizationRequestDetails(Scopes, "u", email, prompt)));

    private Task<ServerAuthorizationTokenData?> ServerAsync(string? email) =>
        _signIn.ServerAuthorizationTokensForScopesAsync(new ServerAuthorizationTokensForScopesParameters(
            new AuthorizationRequestDetails(Scopes, "u", email, true)));

    private sealed class FakeApi : IGoogleSignInAndroidApi
    {
        public string? JsonServerClientId { get; set; }

        public Func<GetCredentialParameters, GetCredentialResult> Credentials { get; set; } =
            _ => new GetCredentialSuccess(Credential);

        public AuthorizeResult Authorization { get; set; } = new AuthorizeSuccess("access", "code", ["granted", "more"]);

        public List<GetCredentialParameters> CredentialCalls { get; } = [];

        public List<(AuthorizeParameters Parameters, bool Prompt)> AuthorizeCalls { get; } = [];

        public List<string> Log { get; } = [];

        public string? GetGoogleServicesJsonServerClientId() => JsonServerClientId;

        public Task<GetCredentialResult> GetCredentialAsync(GetCredentialParameters parameters)
        {
            CredentialCalls.Add(parameters);
            return Task.FromResult(Credentials(parameters));
        }

        public Task ClearCredentialStateAsync() => Add("signOut");

        public Task<AuthorizeResult> AuthorizeAsync(AuthorizeParameters parameters, bool promptIfUnauthorized)
        {
            AuthorizeCalls.Add((parameters, promptIfUnauthorized));
            return Task.FromResult(Authorization);
        }

        public Task RevokeAccessAsync(string accountEmail, IReadOnlyList<string> scopes) =>
            Add($"revoke {accountEmail} {string.Join(' ', scopes)}");

        public Task ClearAuthorizationTokenAsync(string accessToken) => Add($"clear {accessToken}");

        private Task Add(string entry)
        {
            Log.Add(entry);
            return Task.CompletedTask;
        }
    }
}
