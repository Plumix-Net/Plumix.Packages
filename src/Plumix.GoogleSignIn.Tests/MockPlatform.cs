namespace Plumix.GoogleSignIn.Tests;

/// <summary>Stands in for Dart's <c>MockGoogleSignInPlatform</c>: answers are set, parameters recorded.</summary>
internal sealed class MockPlatform : GoogleSignInPlatform
{
    public static readonly GoogleSignInUserData DefaultUser = new("john.doe@gmail.com", "8162538176523816253123",
        "John Doe", "https://lh5.googleusercontent.com/photo.jpg");

    public IObservable<AuthenticationEvent>? Events { get; set; }

    public Func<Task<AuthenticationResults?>?> OnLightweight { get; set; } =
        () => Task.FromResult<AuthenticationResults?>(null);

    public Func<Task<AuthenticationResults>> OnAuthenticate { get; set; } = () => Task.FromResult(Results("idToken"));

    public ClientAuthorizationTokenData? ClientTokens { get; set; }

    public ServerAuthorizationTokenData? ServerTokens { get; set; }

    public bool Supports { get; set; }

    public bool RequiresInteraction { get; set; }

    public List<object> Calls { get; } = [];

    public static AuthenticationResults Results(string idToken) => new(DefaultUser, new AuthenticationTokenData(idToken));

    public T Single<T>() => Calls.OfType<T>().Single();

    public override IObservable<AuthenticationEvent>? AuthenticationEvents => Events;

    public override Task InitAsync(InitParameters parameters) => Record(parameters);

    public override Task<AuthenticationResults?>? AttemptLightweightAuthenticationAsync(
        AttemptLightweightAuthenticationParameters parameters)
    {
        Calls.Add(parameters);
        return OnLightweight();
    }

    public override bool SupportsAuthenticate() => Supports;

    public override Task<AuthenticationResults> AuthenticateAsync(AuthenticateParameters parameters)
    {
        Calls.Add(parameters);
        return OnAuthenticate();
    }

    public override bool AuthorizationRequiresUserInteraction() => RequiresInteraction;

    public override Task<ClientAuthorizationTokenData?> ClientAuthorizationTokensForScopesAsync(
        ClientAuthorizationTokensForScopesParameters parameters)
    {
        Calls.Add(parameters);
        return Task.FromResult(ClientTokens);
    }

    public override Task<ServerAuthorizationTokenData?> ServerAuthorizationTokensForScopesAsync(
        ServerAuthorizationTokensForScopesParameters parameters)
    {
        Calls.Add(parameters);
        return Task.FromResult(ServerTokens);
    }

    public override Task ClearAuthorizationTokenAsync(ClearAuthorizationTokenParams parameters) => Record(parameters);

    public override Task SignOutAsync(SignOutParams parameters) => Record(parameters);

    public override Task DisconnectAsync(DisconnectParams parameters) => Record(parameters);

    private Task Record(object parameters)
    {
        Calls.Add(parameters);
        return Task.CompletedTask;
    }
}
