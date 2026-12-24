// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, test/google_sign_in_test.dart

using Plumix.GoogleSignIn.Testing;
using Xunit;

namespace Plumix.GoogleSignIn.Tests;

[Collection("platform")]
public sealed class GoogleSignInTests : IDisposable
{
    private static readonly string[] Scopes = ["scope1", "scope2"];

    private readonly GoogleSignInPlatform _original = GoogleSignInPlatform.Instance;
    private readonly MockPlatform _platform = new();
    private readonly GoogleSignIn _signIn = GoogleSignIn.Instance;
    private readonly List<GoogleSignInAuthenticationEvent> _events = [];
    private readonly List<GoogleSignInException> _errors = [];

    public GoogleSignInTests()
    {
        GoogleSignInPlatform.Instance = _platform;
        _signIn.AuthenticationEvent += OnEvent;
        _signIn.AuthenticationError += OnError;
    }

    public void Dispose()
    {
        _signIn.AuthenticationEvent -= OnEvent;
        _signIn.AuthenticationError -= OnError;
        GoogleSignInPlatform.Instance = _original;
    }

    private void OnEvent(object? sender, GoogleSignInAuthenticationEvent e) => _events.Add(e);

    private void OnError(object? sender, GoogleSignInException e) => _errors.Add(e);

    // initialize

    [Fact]
    public async Task Initialize_PassesNullsByDefault()
    {
        await _signIn.InitializeAsync();
        Assert.Equal(new InitParameters(null, null, null, null), _platform.Single<InitParameters>());
    }

    [Fact]
    public async Task Initialize_PassesAllParameters()
    {
        await _signIn.InitializeAsync("clientId", "serverClientId", "nonce", "example.com");
        Assert.Equal(new InitParameters("clientId", "serverClientId", "nonce", "example.com"),
            _platform.Single<InitParameters>());
    }

    // authenticationEvents

    [Fact]
    public async Task Events_ReportSuccessFromLightweightAuthentication()
    {
        _platform.OnLightweight = () => Task.FromResult<AuthenticationResults?>(MockPlatform.Results("idToken"));
        await _signIn.InitializeAsync();
        await _signIn.AttemptLightweightAuthenticationAsync()!;
        AssertSignedIn();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Events_ReportExceptionsFromLightweightAuthentication(bool sync)
    {
        var exception = new GoogleSignInException(GoogleSignInExceptionCode.Interrupted);
        _platform.OnLightweight = () => Throw<AuthenticationResults?>(exception, sync);
        await _signIn.InitializeAsync();
        // Does not throw: reportAllExceptions is false
        Assert.Null(await _signIn.AttemptLightweightAuthenticationAsync()!);
        Assert.Same(exception, Assert.Single(_errors));
        Assert.Empty(_events);
    }

    [Fact]
    public async Task Events_ReportSuccessFromAuthenticate()
    {
        await _signIn.InitializeAsync();
        await _signIn.AuthenticateAsync();
        AssertSignedIn();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Events_ReportExceptionsFromAuthenticate(bool sync)
    {
        var exception = new GoogleSignInException(GoogleSignInExceptionCode.Interrupted);
        _platform.OnAuthenticate = () => Throw<AuthenticationResults>(exception, sync);
        await _signIn.InitializeAsync();
        Assert.Same(exception, await Assert.ThrowsAsync<GoogleSignInException>(() => _signIn.AuthenticateAsync()));
        Assert.Same(exception, Assert.Single(_errors));
        Assert.Empty(_events);
    }

    [Fact]
    public async Task Events_ReportSignOutFromSignOut()
    {
        await _signIn.InitializeAsync();
        await _signIn.SignOutAsync();
        Assert.IsType<GoogleSignInAuthenticationEventSignOut>(Assert.Single(_events));
        _platform.Single<SignOutParams>();
    }

    [Fact]
    public async Task Events_ReportSignOutFromDisconnect()
    {
        await _signIn.InitializeAsync();
        await _signIn.DisconnectAsync();
        Assert.IsType<GoogleSignInAuthenticationEventSignOut>(Assert.Single(_events));
        _platform.Single<DisconnectParams>();
    }

    // Not in Dart's tests: a platform with events of its own (Dart: _translateAuthenticationEvent)
    [Fact]
    public async Task Events_OfThePlatformReplaceOurs()
    {
        var events = new Subject();
        _platform.Events = events;
        await _signIn.InitializeAsync();
        await _signIn.AuthenticateAsync();
        await _signIn.SignOutAsync();
        Assert.Empty(_events);

        var exception = new GoogleSignInException(GoogleSignInExceptionCode.Canceled);
        events.Send(new AuthenticationEventSignIn(MockPlatform.DefaultUser, new AuthenticationTokenData("idToken")));
        AssertSignedIn();
        events.Send(new AuthenticationEventSignOut());
        events.Send(new AuthenticationEventException(exception));
        Assert.IsType<GoogleSignInAuthenticationEventSignOut>(_events[1]);
        Assert.Same(exception, Assert.Single(_errors));

        // Set up again without them, the old subscription is gone and ours are back
        _platform.Events = null;
        await _signIn.InitializeAsync();
        Assert.Null(events.Observer);
        await _signIn.SignOutAsync();
        Assert.Equal(3, _events.Count);
    }

    // supportsAuthenticate, authorizationRequiresUserInteraction

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SupportsAuthenticate_ReportsThePlatforms(bool support)
    {
        _platform.Supports = support;
        Assert.Equal(support, _signIn.SupportsAuthenticate());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AuthorizationRequiresUserInteraction_ReportsThePlatforms(bool required)
    {
        _platform.RequiresInteraction = required;
        Assert.Equal(required, _signIn.AuthorizationRequiresUserInteraction());
    }

    // attemptLightweightAuthentication

    [Fact]
    public async Task Lightweight_ReturnsSuccessfulAuthentication()
    {
        _platform.OnLightweight = () => Task.FromResult<AuthenticationResults?>(MockPlatform.Results("idToken"));
        var attempt = _signIn.AttemptLightweightAuthenticationAsync();
        Assert.NotNull(attempt);
        AssertDefaultUser(await attempt);
    }

    [Theory]
    [InlineData(GoogleSignInExceptionCode.Canceled, true, true)]
    [InlineData(GoogleSignInExceptionCode.Canceled, true, false)]
    [InlineData(GoogleSignInExceptionCode.ClientConfigurationError, false, true)]
    [InlineData(GoogleSignInExceptionCode.ClientConfigurationError, false, false)]
    public async Task Lightweight_ReportsAllExceptionsWhenRequestedAndSeriousOnesAlways(GoogleSignInExceptionCode code,
        bool reportAllExceptions, bool sync)
    {
        _platform.OnLightweight = () => Throw<AuthenticationResults?>(new GoogleSignInException(code), sync);
        await _signIn.InitializeAsync();
        var e = await Assert.ThrowsAsync<GoogleSignInException>(() =>
            _signIn.AttemptLightweightAuthenticationAsync(reportAllExceptions)!);
        Assert.Equal(code, e.Code);
    }

    [Theory]
    [InlineData(GoogleSignInExceptionCode.Canceled)]
    [InlineData(GoogleSignInExceptionCode.Interrupted)]
    [InlineData(GoogleSignInExceptionCode.UiUnavailable)]
    public async Task Lightweight_SwallowsInteractionFailures(GoogleSignInExceptionCode code)
    {
        _platform.OnLightweight = () => Throw<AuthenticationResults?>(new GoogleSignInException(code), sync: false);
        Assert.Null(await _signIn.AttemptLightweightAuthenticationAsync()!);
    }

    [Fact]
    public void Lightweight_ReturnsANullTaskFromThePlatform()
    {
        _platform.OnLightweight = () => null;
        Assert.Null(_signIn.AttemptLightweightAuthenticationAsync());
    }

    [Fact]
    public async Task Lightweight_ReturnsATaskThatResolvesToNullFromThePlatform()
    {
        var attempt = _signIn.AttemptLightweightAuthenticationAsync();
        Assert.NotNull(attempt);
        Assert.Null(await attempt);
    }

    // authenticate

    [Fact]
    public async Task Authenticate_PassesExpectedParameters()
    {
        await _signIn.InitializeAsync();
        await _signIn.AuthenticateAsync(scopeHint: Scopes);
        Assert.Equal(Scopes, _platform.Single<AuthenticateParameters>().ScopeHint);
    }

    [Fact]
    public async Task Authenticate_ReturnsSuccessfulAuthentication() =>
        AssertDefaultUser(await _signIn.AuthenticateAsync());

    [Fact]
    public async Task Authenticate_ReportsExceptions()
    {
        _platform.OnAuthenticate = () => throw new GoogleSignInException(GoogleSignInExceptionCode.Interrupted);
        await _signIn.InitializeAsync();
        var e = await Assert.ThrowsAsync<GoogleSignInException>(() => _signIn.AuthenticateAsync());
        Assert.Equal(GoogleSignInExceptionCode.Interrupted, e.Code);
    }

    // authorizationForScopes, authorizeScopes

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task ClientAuthorization_PassesExpectedParameters(bool forUser, bool prompt)
    {
        _platform.ClientTokens = new ClientAuthorizationTokenData("accessToken");
        var client = await ClientAsync(forUser);

        if (prompt)
            await client.AuthorizeScopesAsync(Scopes);
        else
            await client.AuthorizationForScopesAsync(Scopes);

        AssertRequest(_platform.Single<ClientAuthorizationTokensForScopesParameters>().Request, forUser, prompt);
    }

    [Fact]
    public async Task ClientAuthorization_ReportsTokens()
    {
        _platform.ClientTokens = new ClientAuthorizationTokenData("accessToken");
        Assert.Equal("accessToken",
            (await _signIn.AuthorizationClient.AuthorizationForScopesAsync(Scopes))?.AccessToken);
        Assert.Equal("accessToken", (await _signIn.AuthorizationClient.AuthorizeScopesAsync(Scopes)).AccessToken);
    }

    [Fact]
    public async Task AuthorizationForScopes_ReportsNull() =>
        Assert.Null(await _signIn.AuthorizationClient.AuthorizationForScopesAsync(Scopes));

    [Fact]
    public async Task AuthorizeScopes_ThrowsForUnexpectedNull()
    {
        var e = await Assert.ThrowsAsync<GoogleSignInException>(() =>
            _signIn.AuthorizationClient.AuthorizeScopesAsync(Scopes));
        Assert.Equal(GoogleSignInExceptionCode.UnknownError, e.Code);
    }

    // authorizationHeaders (not in Dart's tests)

    [Fact]
    public async Task AuthorizationHeaders_CarryTheToken()
    {
        _platform.ClientTokens = new ClientAuthorizationTokenData("accessToken");
        var headers = await _signIn.AuthorizationClient.AuthorizationHeadersAsync(Scopes, promptIfNecessary: true);
        Assert.Equal(new Dictionary<string, string>
        {
            ["Authorization"] = "Bearer accessToken", ["X-Goog-AuthUser"] = "0"
        }, headers);
        // Authorized already: nobody is prompted
        Assert.False(_platform.Single<ClientAuthorizationTokensForScopesParameters>().Request.PromptIfUnauthorized);
    }

    [Fact]
    public async Task AuthorizationHeaders_PromptOnlyWhenAllowed()
    {
        Assert.Null(await _signIn.AuthorizationClient.AuthorizationHeadersAsync(Scopes));
        Assert.False(_platform.Single<ClientAuthorizationTokensForScopesParameters>().Request.PromptIfUnauthorized);

        await Assert.ThrowsAsync<GoogleSignInException>(() =>
            _signIn.AuthorizationClient.AuthorizationHeadersAsync(Scopes, promptIfNecessary: true));
        Assert.True(_platform.Calls.OfType<ClientAuthorizationTokensForScopesParameters>().Last().Request
            .PromptIfUnauthorized);
    }

    // authorizeServer

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AuthorizeServer_PassesExpectedParameters(bool forUser)
    {
        await (await ClientAsync(forUser)).AuthorizeServerAsync(Scopes);
        AssertRequest(_platform.Single<ServerAuthorizationTokensForScopesParameters>().Request, forUser, prompt: true);
    }

    [Fact]
    public async Task AuthorizeServer_ReportsTokens()
    {
        _platform.ServerTokens = new ServerAuthorizationTokenData("authCode");
        Assert.Equal("authCode", (await _signIn.AuthorizationClient.AuthorizeServerAsync(Scopes))?.ServerAuthCode);
    }

    [Fact]
    public async Task AuthorizeServer_ReportsNull() =>
        Assert.Null(await _signIn.AuthorizationClient.AuthorizeServerAsync(Scopes));

    // clearAuthorizationToken

    [Fact]
    public async Task ClearAuthorizationToken_PassesExpectedParameters()
    {
        await _signIn.AuthorizationClient.ClearAuthorizationTokenAsync("someAccessToken");
        Assert.Equal("someAccessToken", _platform.Single<ClearAuthorizationTokenParams>().AccessToken);
    }

    // toString and testing.dart (not in Dart's tests)

    [Fact]
    public async Task ToString_IsDarts()
    {
        GoogleSignInPlatform.Instance = new FakeSignInBackend { User = new FakeUser("123", "jdoe@example.org") };
        Assert.Equal("GoogleSignInAccount:{displayName: null, email: jdoe@example.org, id: 123, photoUrl: null}",
            (await _signIn.AuthenticateAsync()).ToString());
        Assert.Equal("GoogleSignInAuthentication: t", new GoogleSignInAuthentication("t").ToString());
        Assert.Equal("GoogleSignInClientAuthorization: t", new GoogleSignInClientAuthorization("t").ToString());
        Assert.Equal("GoogleSignInServerAuthorization: t", new GoogleSignInServerAuthorization("t").ToString());
    }

    [Fact]
    public async Task FakeSignInBackend_SignsItsUserIn()
    {
        GoogleSignInPlatform.Instance = new FakeSignInBackend
        {
            User = new FakeUser("123", "jdoe@example.org", "J", IdToken: "id", AccessToken: "access",
                ServerAuthCode: "code")
        };

        var account = await _signIn.AuthenticateAsync();
        Assert.Equal(("123", "jdoe@example.org", "J", "id"),
            (account.Id, account.Email, account.DisplayName, account.Authentication.IdToken));
        Assert.Equal(account, await _signIn.AttemptLightweightAuthenticationAsync()!);
        Assert.Equal("access", (await account.AuthorizationClient.AuthorizeScopesAsync(Scopes)).AccessToken);
        Assert.Equal("code", (await account.AuthorizationClient.AuthorizeServerAsync(Scopes))!.ServerAuthCode);
    }

    private static Task<T> Throw<T>(GoogleSignInException e, bool sync) =>
        sync ? throw e : Task.FromException<T>(e);

    private async Task<GoogleSignInAuthorizationClient> ClientAsync(bool forUser)
    {
        await _signIn.InitializeAsync();
        return forUser ? (await _signIn.AuthenticateAsync()).AuthorizationClient : _signIn.AuthorizationClient;
    }

    private static void AssertRequest(AuthorizationRequestDetails request, bool forUser, bool prompt)
    {
        Assert.Equal(Scopes, request.Scopes);
        Assert.Equal(forUser ? MockPlatform.DefaultUser.Id : null, request.UserId);
        Assert.Equal(forUser ? MockPlatform.DefaultUser.Email : null, request.Email);
        Assert.Equal(prompt, request.PromptIfUnauthorized);
    }

    private void AssertSignedIn()
    {
        var user = Assert.IsType<GoogleSignInAuthenticationEventSignIn>(Assert.Single(_events)).User;
        AssertDefaultUser(user);
        Assert.Empty(_errors);
    }

    private static void AssertDefaultUser(GoogleSignInAccount? account)
    {
        Assert.NotNull(account);
        Assert.Equal(MockPlatform.DefaultUser,
            new GoogleSignInUserData(account.Email, account.Id, account.DisplayName, account.PhotoUrl));
        Assert.Equal("idToken", account.Authentication.IdToken);
    }

    private sealed class Subject : IObservable<AuthenticationEvent>, IDisposable
    {
        public IObserver<AuthenticationEvent>? Observer { get; private set; }

        public IDisposable Subscribe(IObserver<AuthenticationEvent> observer)
        {
            Observer = observer;
            return this;
        }

        public void Send(AuthenticationEvent e) => Observer!.OnNext(e);

        public void Dispose() => Observer = null;
    }
}

[Collection("platform")]
public class UnsupportedPlatformTests
{
    [Fact]
    public async Task OnPlainDotNet_WhatNeedsAUserIsNotSupported()
    {
        var signIn = GoogleSignIn.Instance;
        Assert.False(signIn.SupportsAuthenticate());
        await AssertNotSupported(() => signIn.AuthenticateAsync());
        await AssertNotSupported(() => signIn.AuthorizationClient.AuthorizeScopesAsync(["s"]));
        await AssertNotSupported(() => signIn.AuthorizationClient.AuthorizeServerAsync(["s"]));

        Assert.Null(await signIn.AttemptLightweightAuthenticationAsync()!);
        Assert.Null(await signIn.AuthorizationClient.AuthorizationForScopesAsync(["s"]));

        static async Task AssertNotSupported(Func<Task> call) =>
            Assert.Equal(GoogleSignInExceptionCode.ProviderConfigurationError,
                (await Assert.ThrowsAsync<GoogleSignInException>(call)).Code);
    }
}
