// Dart parity source (reference): pub.dev/packages/google_sign_in_ios 6.3.7, test/google_sign_in_ios_test.dart —
// the same cases, against GidSignIn with a fake browser, Keychain, token endpoint and clock instead of a mocked SDK.

using System.Net;
using System.Text.Json;
using Xunit;

namespace Plumix.GoogleSignIn.Tests;

public sealed class GoogleSignInIosTests : IDisposable
{
    private const string ClientId = "123-abc.apps.googleusercontent.com";
    private const string UserId = "1077";
    private const string Drive = "https://www.googleapis.com/auth/drive";
    private const string Calendar = "https://www.googleapis.com/auth/calendar";

    private readonly FakeGoogle _google = new();
    private readonly HttpClient _http;
    private GoogleSignInIos _signIn;

    public GoogleSignInIosTests()
    {
        _http = new HttpClient(_google);
        _signIn = Restarted();
    }

    public void Dispose() => _http.Dispose();

    [Fact]
    public void Support()
    {
        Assert.True(_signIn.SupportsAuthenticate());
        Assert.False(_signIn.AuthorizationRequiresUserInteraction());
        Assert.Null(_signIn.AuthenticationEvents);
    }

    // init

    [Fact]
    public async Task Init_PassesExpectedValues()
    {
        await _signIn.InitAsync(new InitParameters(ClientId, "web", "n", "example.com"));
        await _signIn.AuthenticateAsync(new AuthenticateParameters([Drive]));

        var page = _google.Pages.Single();
        Assert.Equal((ClientId, "web", "n", "example.com", $"openid email profile {Drive}"),
            (page["client_id"], page["audience"], page["nonce"], page["hd"], page["scope"]));
        Assert.Equal("web", _google.Requests.Single()["audience"]);
    }

    [Theory]
    [InlineData("CLIENT_ID", "SERVER_CLIENT_ID")]
    [InlineData("GIDClientID", "GIDServerClientID")]
    public async Task Init_TakesClientIdsFromConfigurationFiles(string clientKey, string serverKey)
    {
        _google.Configuration[clientKey] = ClientId;
        _google.Configuration[serverKey] = "web";
        await _signIn.InitAsync(new InitParameters());
        await _signIn.AuthenticateAsync(new AuthenticateParameters());
        Assert.Equal((ClientId, "web"), (_google.Pages.Single()["client_id"], _google.Pages.Single()["audience"]));
    }

    [Fact]
    public async Task WithoutAClientId_ThrowsClientConfigurationError()
    {
        await _signIn.InitAsync(new InitParameters());
        await AssertThrows(GoogleSignInExceptionCode.ClientConfigurationError,
            () => _signIn.AuthenticateAsync(new AuthenticateParameters()));
    }

    // attemptLightweightAuthentication

    [Fact]
    public async Task Lightweight_ReturnsNullForMissingAuth() => Assert.Null(await LightweightAsync());

    [Fact]
    public async Task Lightweight_RestoresTheSavedSessionWithoutRequestsWhileItIsFresh()
    {
        await SignInAsync();
        _signIn = Restarted();
        Assert.Equal(UserId, (await LightweightAsync())?.User.Id);
        Assert.Single(_google.Requests);
    }

    [Fact]
    public async Task Lightweight_RefreshesAnOldSession()
    {
        await SignInAsync();
        _google.Now += TimeSpan.FromMinutes(55);
        _signIn = Restarted();
        Assert.Equal(UserId, (await LightweightAsync())?.User.Id);
        Assert.Equal(("refresh_token", "refresh"),
            (_google.Requests.Last()["grant_type"], _google.Requests.Last()["refresh_token"]));
    }

    [Fact]
    public async Task Lightweight_RestoresASessionOfTheFirstPreviews()
    {
        // The refresh token alone was saved
        _google.Session = "1//refresh";
        Assert.Equal("ann@example.com", (await LightweightAsync())?.User.Email);
        Assert.Equal("1//refresh", _google.Requests.Single()["refresh_token"]);
        Assert.StartsWith("{", _google.Session, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lightweight_ForgetsARevokedSession()
    {
        _google.Session = "1//refresh";
        _google.Error = "invalid_grant";
        Assert.Null(await LightweightAsync());
        Assert.Null(_google.Session);
    }

    [Fact]
    public async Task Lightweight_KeepsTheSessionWhenOffline()
    {
        _google.Session = "1//refresh";
        _google.Offline = true;
        await AssertThrows(GoogleSignInExceptionCode.Interrupted, LightweightAsync);
        Assert.Equal("1//refresh", _google.Session);
    }

    // authenticate

    [Fact]
    public async Task Authenticate_ReturnsTheUser()
    {
        var result = await SignInAsync();
        Assert.Equal(new GoogleSignInUserData("ann@example.com", UserId, "Ann"), result.User);
        Assert.NotNull(result.AuthenticationTokens.IdToken);
    }

    [Fact]
    public async Task Authenticate_ThrowsCanceled()
    {
        _google.Canceled = true;
        await AssertThrows(GoogleSignInExceptionCode.Canceled, SignInAsync);
    }

    // clientAuthorizationTokensForScopes

    [Fact]
    public async Task ClientAuthorization_AddsScopesIfInteractionIsAllowed()
    {
        await SignInAsync(Drive);
        Assert.Equal("access2", await ClientAsync(UserId, prompt: true, Calendar));

        // The union of the granted and the new scopes, for the same account
        var page = _google.Pages.Last();
        Assert.Equal("ann@example.com", page["login_hint"]);
        Assert.Equal(["email", Calendar, Drive, "openid", "profile"], page["scope"].Split(' ').Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task ClientAuthorization_ReusesAndRefreshesTheToken()
    {
        await SignInAsync(Drive);
        Assert.Equal("access1", await ClientAsync(UserId, prompt: false, Drive, "email"));
        _google.Now += TimeSpan.FromHours(1);
        Assert.Equal("access2", await ClientAsync(UserId, prompt: false, Drive));
        Assert.Single(_google.Pages);
    }

    [Fact]
    public async Task ClientAuthorization_DoesNotPromptForScopesAlreadyGranted()
    {
        await SignInAsync(Drive);
        Assert.Equal("access1", await ClientAsync(UserId, prompt: true, Drive));
        Assert.Single(_google.Pages);
    }

    [Fact]
    public async Task ClientAuthorization_IsNullIfScopesAreMissing()
    {
        await SignInAsync(Drive);
        Assert.Null(await ClientAsync(UserId, prompt: false, Calendar));
        Assert.Single(_google.Pages);
    }

    [Fact]
    public async Task ClientAuthorization_WithoutAUser_RestoresThePreviousSignIn()
    {
        await SignInAsync(Drive);
        _signIn = Restarted();
        Assert.Equal("access1", await ClientAsync(null, prompt: false, Drive));
        Assert.Single(_google.Pages);
    }

    [Fact]
    public async Task ClientAuthorization_WithoutAnyone_SignsInOnlyIfInteractionIsAllowed()
    {
        Assert.Null(await ClientAsync(null, prompt: false, Drive));
        Assert.Empty(_google.Pages);
        Assert.Equal("access1", await ClientAsync(null, prompt: true, Drive));
        Assert.Contains(Drive, _google.Pages.Single()["scope"], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClientAuthorization_AfterARevocation_AsksAgain()
    {
        await SignInAsync(Drive);
        _google.Now += TimeSpan.FromHours(1);
        _google.Error = "invalid_grant";
        Assert.Null(await ClientAsync(UserId, prompt: false, Drive));
        Assert.Null(_google.Session);

        _google.Error = null;
        Assert.Equal("access2", await ClientAsync(UserId, prompt: true, Drive));
        Assert.Equal(2, _google.Pages.Count);
        Assert.NotNull(_google.Session);
    }

    [Fact]
    public async Task ClientAuthorization_ThrowsUserMismatch()
    {
        // Unknown, signed out, and another account picked on the page
        await AssertThrows(GoogleSignInExceptionCode.UserMismatch, () => ClientAsync("nobody", prompt: false, Drive));
        await SignInAsync();
        _google.UserId = "2000";
        await AssertThrows(GoogleSignInExceptionCode.UserMismatch, () => ClientAsync(UserId, prompt: true, Drive));
        Assert.Equal("access1", await ClientAsync(UserId, prompt: false));
        await _signIn.SignOutAsync(new SignOutParams());
        await AssertThrows(GoogleSignInExceptionCode.UserMismatch, () => ClientAsync(UserId, prompt: true, Drive));
    }

    [Fact]
    public async Task ClientAuthorization_ThrowsCanceled()
    {
        await SignInAsync();
        _google.Canceled = true;
        await AssertThrows(GoogleSignInExceptionCode.Canceled, () => ClientAsync(UserId, prompt: true, Drive));
    }

    [Fact]
    public async Task ClearAuthorizationToken_MakesTheNextRequestFetchANewOne()
    {
        await SignInAsync(Drive);
        await _signIn.ClearAuthorizationTokenAsync(new ClearAuthorizationTokenParams("another"));
        Assert.Equal("access1", await ClientAsync(UserId, prompt: false, Drive));
        await _signIn.ClearAuthorizationTokenAsync(new ClearAuthorizationTokenParams("access1"));
        Assert.Equal("access2", await ClientAsync(UserId, prompt: false, Drive));
    }

    // serverAuthorizationTokensForScopes

    [Fact]
    public async Task ServerAuthorization_ReturnsTheCodeOfNewScopes()
    {
        await SignInAsync();
        Assert.Equal("code2", await ServerAsync(UserId, prompt: true, Drive));
    }

    [Fact]
    public async Task ServerAuthorization_ReturnsTheCachedCodeOfTheSignIn()
    {
        await SignInAsync(Drive);
        Assert.Equal("code1", await ServerAsync(UserId, prompt: true, Drive));
        Assert.Equal("code1", await ServerAsync(UserId, prompt: false, Drive));
        Assert.Single(_google.Pages);
    }

    [Fact]
    public async Task ServerAuthorization_DoesNotReturnAnotherUsersCachedCode()
    {
        await SignInAsync(Drive);
        _google.UserId = "2000";
        await SignInAsync(Drive);
        Assert.Null(await ServerAsync(UserId, prompt: false, Drive));
        Assert.Equal("code2", await ServerAsync("2000", prompt: false, Drive));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ServerAuthorization_DoesNotReturnTheCachedCodeAfterSignOutOrDisconnect(bool disconnect)
    {
        await SignInAsync(Drive);
        await (disconnect
            ? _signIn.DisconnectAsync(new DisconnectParams())
            : _signIn.SignOutAsync(new SignOutParams()));
        Assert.Null(await ServerAsync(UserId, prompt: false, Drive));
    }

    // signOut, disconnect

    [Fact]
    public async Task SignOut_ForgetsTheSession()
    {
        await SignInAsync();
        await _signIn.SignOutAsync(new SignOutParams());
        Assert.Null(_google.Session);
        Assert.Null(await LightweightAsync());
    }

    [Fact]
    public async Task SignOut_DuringARefreshIsNotUndone()
    {
        _google.Session = "1//refresh";
        _google.OnRequest = () => _signIn.SignOutAsync(new SignOutParams());
        Assert.Null(await LightweightAsync());
        Assert.Null(_google.Session);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid_token")] // revoked already
    public async Task Disconnect_RevokesAndSignsOut(string? error)
    {
        await SignInAsync();
        _google.Error = error;
        await _signIn.DisconnectAsync(new DisconnectParams());
        Assert.Equal("refresh", _google.Requests.Last()["token"]);
        Assert.Null(_google.Session);
    }

    [Fact]
    public async Task Disconnect_ThatFailsStaysSignedIn()
    {
        await SignInAsync();
        _google.Offline = true;
        await AssertThrows(GoogleSignInExceptionCode.Interrupted,
            () => _signIn.DisconnectAsync(new DisconnectParams()));
        _google.Offline = false;
        _google.Error = "server_error";
        await AssertThrows(GoogleSignInExceptionCode.UnknownError,
            () => _signIn.DisconnectAsync(new DisconnectParams()));
        Assert.NotNull(await LightweightAsync());
    }

    private GoogleSignInIos Restarted()
    {
        var signIn = new GoogleSignInIos(new GidSignIn(_google, _http, _google));
        _ = signIn.InitAsync(new InitParameters(ClientId, "web"));
        return signIn;
    }

    private Task<AuthenticationResults> SignInAsync(params string[] scopes) =>
        _signIn.AuthenticateAsync(new AuthenticateParameters(scopes));

    private Task<AuthenticationResults> SignInAsync() => SignInAsync([]);

    private Task<AuthenticationResults?> LightweightAsync() =>
        _signIn.AttemptLightweightAuthenticationAsync(new AttemptLightweightAuthenticationParameters());

    private async Task<string?> ClientAsync(string? userId, bool prompt, params string[] scopes) =>
        (await _signIn.ClientAuthorizationTokensForScopesAsync(new ClientAuthorizationTokensForScopesParameters(
            new AuthorizationRequestDetails(scopes, userId, null, prompt))))?.AccessToken;

    private async Task<string?> ServerAsync(string? userId, bool prompt, params string[] scopes) =>
        (await _signIn.ServerAuthorizationTokensForScopesAsync(new ServerAuthorizationTokensForScopesParameters(
            new AuthorizationRequestDetails(scopes, userId, null, prompt))))?.ServerAuthCode;

    private static async Task AssertThrows(GoogleSignInExceptionCode code, Func<Task> call) =>
        Assert.Equal(code, (await Assert.ThrowsAsync<GoogleSignInException>(call)).Code);

    /// <summary>The device (browser, Keychain, configuration files, clock) and Google's endpoints.</summary>
    private sealed class FakeGoogle : HttpMessageHandler, IGidSignInHost
    {
        private readonly TimeProvider _clock;
        private string _scope = "";
        private int _exchanges;

        public FakeGoogle() => _clock = new Clock(this);

        public static implicit operator TimeProvider(FakeGoogle google) => google._clock;

        public DateTimeOffset Now { get; set; } = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

        public Dictionary<string, string> Configuration { get; } = [];

        public string? Session { get; set; }

        public string UserId { get; set; } = GoogleSignInIosTests.UserId;

        public bool Canceled { get; set; }

        public bool Offline { get; set; }

        /// <summary>What the endpoints answer with, as an error.</summary>
        public string? Error { get; set; }

        public Func<Task>? OnRequest { get; set; }

        /// <summary>The authorization pages shown and the requests received, by parameter.</summary>
        public List<Dictionary<string, string>> Pages { get; } = [];

        public List<Dictionary<string, string>> Requests { get; } = [];

        public string? ServiceInfo(string key) => key.StartsWith("GID", StringComparison.Ordinal) ? null : Value(key);

        public string? InfoPlist(string key) => key.StartsWith("GID", StringComparison.Ordinal) ? Value(key) : null;

        public Task<Uri> AuthorizeAsync(Uri url, string callbackScheme)
        {
            var page = GoogleOAuth.ParseQuery(url.Query);
            Pages.Add(page);
            if (Canceled)
                throw new GoogleSignInException(GoogleSignInExceptionCode.Canceled);

            _scope = page["scope"];
            return Task.FromResult(new Uri($"{callbackScheme}:/oauth2redirect?state={page["state"]}&code=c"));
        }

        public string? ReadSession() => Session;

        public void WriteSession(string session) => Session = session;

        public void DeleteSession() => Session = null;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (Offline)
                throw new HttpRequestException("offline");
            if (OnRequest is not null)
                await OnRequest();

            var form = GoogleOAuth.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
            Requests.Add(form);

            if (Error is not null)
                return Answer(HttpStatusCode.BadRequest, new() { ["error"] = Error });
            if (request.RequestUri == GoogleOAuth.RevocationEndpoint)
                return Answer(HttpStatusCode.OK, []);

            _exchanges++;
            var claims = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["sub"] = UserId, ["email"] = "ann@example.com", ["name"] = "Ann",
                ["exp"] = (Now + TimeSpan.FromHours(1)).ToUnixTimeSeconds()
            });
            var answer = new Dictionary<string, object>
            {
                ["access_token"] = $"access{_exchanges}",
                ["expires_in"] = 3600,
                ["scope"] = _scope,
                ["id_token"] = GoogleOAuthTests.Jwt(claims)
            };
            if (form["grant_type"] == "authorization_code")
            {
                answer["refresh_token"] = "refresh";
                answer["server_code"] = $"code{_exchanges}";
            }

            return Answer(HttpStatusCode.OK, answer);
        }

        private string? Value(string key) => Configuration.GetValueOrDefault(key);

        private static HttpResponseMessage Answer(HttpStatusCode status, Dictionary<string, object> body) =>
            new(status) { Content = new StringContent(JsonSerializer.Serialize(body)) };

        private sealed class Clock(FakeGoogle google) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => google.Now;
        }
    }
}
