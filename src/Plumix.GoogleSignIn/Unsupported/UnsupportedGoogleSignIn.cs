namespace Plumix.GoogleSignIn;

/// <summary>
/// The net11.0 build (desktop, tests): no platform sign-in. Whatever needs no user finds nobody (lightweight
/// authentication, authorization without a prompt); authentication and authorization with a prompt throw
/// <see cref="GoogleSignInExceptionCode.ProviderConfigurationError"/>. Dart's placeholder throws
/// <c>UnimplementedError</c> from every member instead; here a desktop build of an app can still start.
/// </summary>
internal sealed class UnsupportedGoogleSignIn : GoogleSignInPlatform
{
    public override Task InitAsync(InitParameters parameters) => Task.CompletedTask;

    public override Task<AuthenticationResults?> AttemptLightweightAuthenticationAsync(
        AttemptLightweightAuthenticationParameters parameters) => Task.FromResult<AuthenticationResults?>(null);

    public override bool SupportsAuthenticate() => false;

    public override Task<AuthenticationResults> AuthenticateAsync(AuthenticateParameters parameters) =>
        Task.FromException<AuthenticationResults>(NotSupported());

    public override bool AuthorizationRequiresUserInteraction() => false;

    public override Task<ClientAuthorizationTokenData?> ClientAuthorizationTokensForScopesAsync(
        ClientAuthorizationTokensForScopesParameters parameters) =>
        Unauthorized<ClientAuthorizationTokenData>(parameters.Request);

    public override Task<ServerAuthorizationTokenData?> ServerAuthorizationTokensForScopesAsync(
        ServerAuthorizationTokensForScopesParameters parameters) =>
        Unauthorized<ServerAuthorizationTokenData>(parameters.Request);

    public override Task ClearAuthorizationTokenAsync(ClearAuthorizationTokenParams parameters) => Task.CompletedTask;

    public override Task SignOutAsync(SignOutParams parameters) => Task.CompletedTask;

    public override Task DisconnectAsync(DisconnectParams parameters) => Task.CompletedTask;

    private static Task<T?> Unauthorized<T>(AuthorizationRequestDetails request) where T : class =>
        request.PromptIfUnauthorized ? Task.FromException<T?>(NotSupported()) : Task.FromResult<T?>(null);

    private static GoogleSignInException NotSupported() => new(GoogleSignInExceptionCode.ProviderConfigurationError,
        "Google sign-in has no implementation on this platform (Android and iOS only).");
}
