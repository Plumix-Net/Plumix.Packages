// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, lib/testing.dart (approximate)

namespace Plumix.GoogleSignIn.Testing;

/// <summary>
/// A platform that signs a <see cref="FakeUser"/> in, to test components that need a <see cref="GoogleSignInAccount"/>.
/// Equivalent to google_sign_in's <c>FakeSignInBackend</c>, which answers the method channel of the plugin's old API;
/// here it is a <see cref="GoogleSignInPlatform"/>:
/// <code>
/// GoogleSignInPlatform.Instance = new FakeSignInBackend
/// {
///     User = new FakeUser(Id: "123", Email: "jdoe@example.org", IdToken: "id-token")
/// };
/// var account = await GoogleSignIn.Instance.AuthenticateAsync();
/// </code>
/// </summary>
public sealed class FakeSignInBackend : GoogleSignInPlatform
{
    private FakeUser? _user;

    /// <summary>
    /// Not who is signed in, but who a sign-in returns. Set it, with an id and an email, before one is attempted.
    /// </summary>
    public FakeUser User
    {
        get => _user ?? throw new InvalidOperationException("FakeSignInBackend.User has not been set.");
        set => _user = value;
    }

    /// <inheritdoc />
    public override Task InitAsync(InitParameters parameters) => Task.CompletedTask;

    /// <inheritdoc />
    public override Task<AuthenticationResults?> AttemptLightweightAuthenticationAsync(
        AttemptLightweightAuthenticationParameters parameters) => Task.FromResult<AuthenticationResults?>(Results());

    /// <inheritdoc />
    public override bool SupportsAuthenticate() => true;

    /// <inheritdoc />
    public override Task<AuthenticationResults> AuthenticateAsync(AuthenticateParameters parameters) =>
        Task.FromResult(Results());

    /// <inheritdoc />
    public override bool AuthorizationRequiresUserInteraction() => false;

    /// <inheritdoc />
    public override Task<ClientAuthorizationTokenData?> ClientAuthorizationTokensForScopesAsync(
        ClientAuthorizationTokensForScopesParameters parameters) =>
        Task.FromResult(User.AccessToken is { } token ? new ClientAuthorizationTokenData(token) : null);

    /// <inheritdoc />
    public override Task<ServerAuthorizationTokenData?> ServerAuthorizationTokensForScopesAsync(
        ServerAuthorizationTokensForScopesParameters parameters) =>
        Task.FromResult(User.ServerAuthCode is { } code ? new ServerAuthorizationTokenData(code) : null);

    /// <inheritdoc />
    public override Task ClearAuthorizationTokenAsync(ClearAuthorizationTokenParams parameters) => Task.CompletedTask;

    /// <inheritdoc />
    public override Task SignOutAsync(SignOutParams parameters) => Task.CompletedTask;

    /// <inheritdoc />
    public override Task DisconnectAsync(DisconnectParams parameters) => Task.CompletedTask;

    private AuthenticationResults Results() => User is { Id: { } id, Email: { } email } user
        ? new AuthenticationResults(new GoogleSignInUserData(email, id, user.DisplayName, user.PhotoUrl),
            new AuthenticationTokenData(user.IdToken))
        : throw new InvalidOperationException("A FakeUser needs an id and an email to sign in.");
}

/// <summary>The user a <see cref="FakeSignInBackend"/> signs in. Equivalent to <c>FakeUser</c>.</summary>
/// <param name="Id">Becomes <see cref="GoogleSignInAccount.Id"/>.</param>
/// <param name="Email">Becomes <see cref="GoogleSignInAccount.Email"/>.</param>
/// <param name="DisplayName">Becomes <see cref="GoogleSignInAccount.DisplayName"/>.</param>
/// <param name="PhotoUrl">Becomes <see cref="GoogleSignInAccount.PhotoUrl"/>.</param>
/// <param name="ServerAuthCode">What a server authorization returns; null for none.</param>
/// <param name="IdToken">Becomes <see cref="GoogleSignInAuthentication.IdToken"/>.</param>
/// <param name="AccessToken">What a client authorization returns; null for not authorized.</param>
public sealed record FakeUser(string? Id = null, string? Email = null, string? DisplayName = null,
    string? PhotoUrl = null, string? ServerAuthCode = null, string? IdToken = null, string? AccessToken = null);
