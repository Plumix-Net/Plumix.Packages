// Dart parity source (reference): pub.dev/packages/sign_in_with_apple_platform_interface 2.0.0,
// lib/authorization_request.dart, lib/web_authentication_options.dart (approximate)

namespace Plumix.SignInWithApple;

/// <summary>
/// The base of the authorization requests made on the native side. Equivalent to <c>AuthorizationRequest</c>.
/// Supported: <see cref="AppleIDAuthorizationRequest"/> and <see cref="PasswordAuthorizationRequest"/>.
/// </summary>
public abstract record AuthorizationRequest
{
    /// <summary>
    /// The request as a JSON-like map (<c>type</c> and its parameters), as Dart sends it over its method channel.
    /// </summary>
    public abstract IReadOnlyDictionary<string, object?> ToJson();
}

/// <summary>
/// What an Apple ID authorization asks for. Apple shares it only on the app's first authorization; later ones carry the
/// user identifier alone, so keep it on your server. Equivalent to <c>AppleIDAuthorizationScopes</c>.
/// </summary>
public enum AppleIDAuthorizationScopes
{
    /// <summary>The user's email (possibly a private relay address).</summary>
    Email,

    /// <summary>The user's name.</summary>
    FullName
}

/// <summary>
/// A request to sign the user in with their Apple ID; it results in an <see cref="AuthorizationCredentialAppleID"/>.
/// Equivalent to <c>AppleIDAuthorizationRequest</c>.
/// </summary>
/// <param name="Scopes">What to ask the user for.</param>
/// <param name="Nonce">The nonce for the identity token.</param>
/// <param name="State">Opaque state returned unmodified in <see cref="AuthorizationCredentialAppleID.State"/>.</param>
public sealed record AppleIDAuthorizationRequest(IReadOnlyList<AppleIDAuthorizationScopes> Scopes, string? Nonce = null,
    string? State = null) : AuthorizationRequest
{
    /// <summary>Creates a request that asks for no scopes.</summary>
    public AppleIDAuthorizationRequest() : this([])
    {
    }

    /// <inheritdoc />
    public override IReadOnlyDictionary<string, object?> ToJson()
    {
        var json = new Dictionary<string, object?> { ["type"] = "appleid" };
        if (Nonce is not null)
            json["nonce"] = Nonce;
        if (State is not null)
            json["state"] = State;
        json["scopes"] = Scopes.Select(scope => scope switch
        {
            AppleIDAuthorizationScopes.Email => "email",
            AppleIDAuthorizationScopes.FullName => "fullName",
            _ => throw new InvalidOperationException($"Unknown scope {scope}")
        }).ToArray();
        return json;
    }

    /// <summary>The scopes only: the nonce and the state are not printed.</summary>
    public override string ToString() =>
        $"AppleIDAuthorizationRequest(scopes: [{string.Join(", ", Scopes.Select(scope =>
            $"{nameof(AppleIDAuthorizationScopes)}.{scope}"))}])";
}

/// <summary>
/// A request for credentials stored in the user's Keychain; it results in an
/// <see cref="AuthorizationCredentialPassword"/>. Equivalent to <c>PasswordAuthorizationRequest</c>.
/// </summary>
public sealed record PasswordAuthorizationRequest : AuthorizationRequest
{
    /// <inheritdoc />
    public override IReadOnlyDictionary<string, object?> ToJson() =>
        new Dictionary<string, object?> { ["type"] = "password" };

    /// <inheritdoc />
    public override string ToString() => "PasswordAuthorizationRequest()";
}

/// <summary>
/// The parameters of Apple's web flow, which signs the user in on Android. Equivalent to
/// <c>WebAuthenticationOptions</c>.
/// </summary>
/// <param name="ClientId">The Services ID (Apple Developer → Identifiers → Services IDs), usually a reverse domain name
/// like <c>com.example.app.service</c>.</param>
/// <param name="RedirectUri">Where Apple posts the result: a return URL registered for the Services ID. It must have a
/// domain name (no IP address, no localhost). Sent to Apple as written.</param>
public sealed record WebAuthenticationOptions(string ClientId, Uri RedirectUri);
