// Dart parity source (reference): pub.dev/packages/sign_in_with_apple_platform_interface 2.0.0, lib/exceptions.dart
// (approximate)

using Plumix.UI;

namespace Plumix.SignInWithApple;

/// <summary>Why an authorization failed. Equivalent to <c>AuthorizationErrorCode</c>.</summary>
public enum AuthorizationErrorCode
{
    /// <summary>The user cancelled.</summary>
    Canceled,

    /// <summary>The authorization failed.</summary>
    Failed,

    /// <summary>The authorization response was invalid.</summary>
    InvalidResponse,

    /// <summary>The request was not handled.</summary>
    NotHandled,

    /// <summary>The request needed interaction and could not show UI.</summary>
    NotInteractive,

    /// <summary>An unknown error (also: the app lacks the Sign in with Apple entitlement).</summary>
    Unknown,

    /// <summary>Exporting the credential failed.</summary>
    CredentialExport,

    /// <summary>Importing the credential failed.</summary>
    CredentialImport,

    /// <summary>The credential matched an excluded one.</summary>
    MatchedExcludedCredential
}

/// <summary>
/// A failed Sign in with Apple call. Equivalent to <c>SignInWithAppleException</c>; <see cref="Exception.Message"/>
/// carries what Dart's <c>toString()</c> prints. Implementations: <see cref="SignInWithAppleNotSupportedException"/>,
/// <see cref="SignInWithAppleAuthorizationException"/>, <see cref="SignInWithAppleCredentialsException"/> and
/// <see cref="UnknownSignInWithAppleException"/>.
/// </summary>
public abstract class SignInWithAppleException : Exception
{
    private const string NoMessage = "no message provided";

    /// <summary>Creates the exception.</summary>
    protected SignInWithAppleException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }

    /// <summary>
    /// The exception for a native error, by its code: <c>not-supported</c>, <c>authorization-error/…</c>,
    /// <c>credentials-error</c>; any other code gives an <see cref="UnknownSignInWithAppleException"/>. Equivalent to
    /// <c>SignInWithAppleException.fromPlatformException</c>.
    /// </summary>
    /// <param name="exception">The native error.</param>
    public static SignInWithAppleException FromPlatformException(PlatformException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var message = exception.ErrorMessage ?? NoMessage;

        return exception.Code switch
        {
            "not-supported" => new SignInWithAppleNotSupportedException(message),
            "authorization-error/unknown" => Authorization(AuthorizationErrorCode.Unknown),
            "authorization-error/canceled" => Authorization(AuthorizationErrorCode.Canceled),
            "authorization-error/invalidResponse" => Authorization(AuthorizationErrorCode.InvalidResponse),
            "authorization-error/notHandled" => Authorization(AuthorizationErrorCode.NotHandled),
            "authorization-error/notInteractive" => Authorization(AuthorizationErrorCode.NotInteractive),
            "authorization-error/failed" => Authorization(AuthorizationErrorCode.Failed),
            "authorization-error/credentialImport" => Authorization(AuthorizationErrorCode.CredentialImport),
            "authorization-error/credentialExport" => Authorization(AuthorizationErrorCode.CredentialExport),
            "authorization-error/matchedExcludedCredential" =>
                Authorization(AuthorizationErrorCode.MatchedExcludedCredential),
            "credentials-error" => new SignInWithAppleCredentialsException(message),
            _ => new UnknownSignInWithAppleException(exception)
        };

        SignInWithAppleAuthorizationException Authorization(AuthorizationErrorCode code) => new(code, message);
    }
}

/// <summary>
/// A native error without a more specific exception. Equivalent to <c>UnknownSignInWithAppleException</c>. In Dart it
/// is a <c>PlatformException</c> too; a C# class has one base class, so here the native error is the
/// <see cref="Exception.InnerException"/> and its fields are repeated on this type.
/// </summary>
public sealed class UnknownSignInWithAppleException : SignInWithAppleException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="platformException">The native error.</param>
    public UnknownSignInWithAppleException(PlatformException platformException)
        : base(Describe(platformException), platformException)
    {
        Code = platformException.Code;
        ErrorMessage = platformException.ErrorMessage;
        Details = platformException.Details;
    }

    /// <summary>The native error's code.</summary>
    public string Code { get; }

    /// <summary>The native error's message, when it has one.</summary>
    public string? ErrorMessage { get; }

    /// <summary>The native error's details, when it has any.</summary>
    public object? Details { get; }

    private static string Describe(PlatformException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return $"UnknownSignInWithAppleException({exception.Code}, {exception.ErrorMessage ?? "null"}, " +
            $"{exception.Details ?? "null"})";
    }
}

/// <summary>Sign in with Apple is not available here. Equivalent to <c>SignInWithAppleNotSupportedException</c>.</summary>
/// <param name="message">Why it is not supported.</param>
public sealed class SignInWithAppleNotSupportedException(string message)
    : SignInWithAppleException($"SignInWithAppleNotSupportedException({message})")
{
    /// <summary>Why it is not supported (Dart's <c>message</c>).</summary>
    public string Reason { get; } = message;
}

/// <summary>The authorization failed or was cancelled. Equivalent to <c>SignInWithAppleAuthorizationException</c>.</summary>
public sealed class SignInWithAppleAuthorizationException : SignInWithAppleException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="code">Why it failed.</param>
    /// <param name="message">The platform's message.</param>
    public SignInWithAppleAuthorizationException(AuthorizationErrorCode code, string message)
        : base($"SignInWithAppleAuthorizationException({nameof(AuthorizationErrorCode)}.{code}, {message})")
    {
        Code = code;
        Reason = message;
    }

    /// <summary>Why it failed.</summary>
    public AuthorizationErrorCode Code { get; }

    /// <summary>The platform's localized message (Dart's <c>message</c>).</summary>
    public string Reason { get; }
}

/// <summary>The credential state could not be read. Equivalent to <c>SignInWithAppleCredentialsException</c>.</summary>
/// <param name="message">The platform's localized message.</param>
public sealed class SignInWithAppleCredentialsException(string message)
    : SignInWithAppleException($"SignInWithAppleCredentialsException({message})")
{
    /// <summary>The platform's localized message (Dart's <c>message</c>).</summary>
    public string Reason { get; } = message;
}
