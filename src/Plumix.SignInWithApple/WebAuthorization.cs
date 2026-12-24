// Dart parity source (reference): pub.dev/packages/sign_in_with_apple_platform_interface 2.0.0,
// lib/method_channel_sign_in_with_apple.dart (_signInWithAppleAndroid), lib/authorization_credential.dart
// (parseAuthorizationCredentialAppleIDFromDeeplink); sign_in_with_apple 8.2.0,
// android/src/main/kotlin/.../SignInWithApplePlugin.kt (lastAuthorizationRequestResult) (approximate)

using System.Text.Json;
using Plumix.UI;

namespace Plumix.SignInWithApple;

/// <summary>The platform-free part of the web flow: Apple's URL, the callback link, the errors.</summary>
internal static class WebAuthorization
{
    /// <summary>Runs the flow; <paramref name="open"/> shows a URL and completes with the callback link.</summary>
    public static async Task<AuthorizationCredentialAppleID> RunAsync(IReadOnlyList<AppleIDAuthorizationScopes> scopes,
        WebAuthenticationOptions? options, string? nonce, string? state, Func<string, Task<string?>> open)
    {
        if (options is null)
            throw new ArgumentException("`webAuthenticationOptions` argument must be provided on Android.",
                nameof(options));

        string? link;
        try
        {
            link = await open(CreateUrl(scopes, options, nonce, state)).ConfigureAwait(false);
        }
        catch (PlatformException exception)
        {
            throw SignInWithAppleException.FromPlatformException(exception);
        }

        return link is null
            ? throw new SignInWithAppleAuthorizationException(AuthorizationErrorCode.InvalidResponse,
                "Did receive `null` URL from performAuthorizationRequest")
            : ParseCallback(link);
    }

    /// <summary>
    /// Apple's authorization page, per "Incorporating Sign in with Apple into other platforms". It asks for
    /// <c>code id_token</c>, so the answer has what the native sheet gives.
    /// </summary>
    public static string CreateUrl(IReadOnlyList<AppleIDAuthorizationScopes> scopes, WebAuthenticationOptions options,
        string? nonce, string? state)
    {
        List<KeyValuePair<string, string>> query =
        [
            new("client_id", options.ClientId),
            // As written: Uri.ToString() unescapes and AbsoluteUri adds a slash; Apple compares it with the registered one
            new("redirect_uri", options.RedirectUri.OriginalString),
            new("scope", string.Join(' ', scopes.Select(scope => scope switch
            {
                AppleIDAuthorizationScopes.Email => "email",
                AppleIDAuthorizationScopes.FullName => "name",
                _ => throw new ArgumentOutOfRangeException(nameof(scopes), scope, "Unknown scope")
            }))),
            new("response_type", "code id_token"),
            new("response_mode", "form_post")
        ];
        if (nonce is not null)
            query.Add(new("nonce", nonce));
        if (state is not null)
            query.Add(new("state", state));

        return "https://appleid.apple.com/auth/authorize?" + string.Join('&', query.Select(pair =>
            pair.Value.Length == 0 ? pair.Key : $"{pair.Key}={Encode(pair.Value)}"));
    }

    /// <summary>The credential in the callback link's query (Apple's form fields, passed on by the server).</summary>
    public static AuthorizationCredentialAppleID ParseCallback(string link)
    {
        var query = ParseQuery(link);

        // The only error Apple documents
        if (query.GetValueOrDefault("error") == "user_cancelled_authorize")
            throw new SignInWithAppleAuthorizationException(AuthorizationErrorCode.Canceled,
                "User canceled authorization");

        string? email = null, givenName = null, familyName = null;
        if (query.TryGetValue("user", out var userJson))
        {
            using var document = JsonDocument.Parse(userJson);
            var user = document.RootElement;
            email = GetString(user, "email");
            if (user.TryGetProperty("name", out var name) && name.ValueKind != JsonValueKind.Null)
            {
                givenName = GetString(name, "firstName");
                familyName = GetString(name, "lastName");
            }
        }

        if (!query.TryGetValue("code", out var code))
            throw new SignInWithAppleAuthorizationException(AuthorizationErrorCode.InvalidResponse,
                "parseAuthorizationCredentialAppleIDFromDeeplink: No `code` query parameter set)");

        return new AuthorizationCredentialAppleID(null, givenName, familyName, email, code,
            query.GetValueOrDefault("id_token"), query.GetValueOrDefault("state"));
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) ? value.GetString() : null;

    // Dart's Uri.encodeQueryComponent
    private static string Encode(string value) =>
        Uri.EscapeDataString(value).Replace("%20", "+", StringComparison.Ordinal);

    // Dart's Uri.queryParameters: form-decoded, the last of equal keys wins
    private static Dictionary<string, string> ParseQuery(string link)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        var end = link.IndexOf('#', StringComparison.Ordinal);
        if (end >= 0)
            link = link[..end];
        var start = link.IndexOf('?', StringComparison.Ordinal);
        if (start < 0)
            return result;

        foreach (var pair in link[(start + 1)..].Split('&'))
        {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            if (pair.Length == 0 || equals == 0)
                continue;
            if (equals < 0)
                result[Decode(pair)] = "";
            else
                result[Decode(pair[..equals])] = Decode(pair[(equals + 1)..]);
        }

        return result;

        static string Decode(string value) =>
            Uri.UnescapeDataString(value.Replace('+', ' '));
    }
}

/// <summary>
/// The one web authorization that can be pending, shared by the call that waits for it and the activities that finish
/// it. Kotlin's <c>lastAuthorizationRequestResult</c>, with an id so that a closed tab cannot cancel a newer request.
/// </summary>
internal sealed class PendingAuthorization
{
    private readonly Lock _gate = new();
    private TaskCompletionSource<string?>? _pending;
    private int _id;

    /// <summary>Whether any request is waiting.</summary>
    public bool HasPending
    {
        get
        {
            lock (_gate)
                return _pending is not null;
        }
    }

    /// <summary>Starts a request and fails the pending one, if any, with <c>NEW_REQUEST</c>.</summary>
    public (int Id, Task<string?> Link) Begin()
    {
        lock (_gate)
        {
            _pending?.TrySetException(new PlatformException("NEW_REQUEST",
                "A new request came in while this was still pending. The previous request (this one) was then cancelled."));
            _pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            return (++_id, _pending.Task);
        }
    }

    /// <summary>Whether the request is still waiting.</summary>
    public bool IsPending(int id)
    {
        lock (_gate)
            return _pending is not null && id == _id;
    }

    /// <summary>The callback link arrived. False when nothing waits for it.</summary>
    public bool Complete(string? link)
    {
        lock (_gate)
        {
            if (_pending is null)
                return false;
            _pending.TrySetResult(link);
            _pending = null;
            return true;
        }
    }

    /// <summary>The request failed; ignored when it is finished or replaced.</summary>
    public void Fail(int id, PlatformException exception)
    {
        lock (_gate)
        {
            if (_pending is null || id != _id)
                return;
            _pending.TrySetException(exception);
            _pending = null;
        }
    }

    /// <summary>The tab was closed without an answer.</summary>
    public void Cancel(int id) =>
        Fail(id, new PlatformException("authorization-error/canceled", "The user closed the Custom Tab"));
}
