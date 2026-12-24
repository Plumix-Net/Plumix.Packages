# Plumix.SignInWithApple

[![NuGet](https://img.shields.io/nuget/v/Plumix.SignInWithApple)](https://www.nuget.org/packages/Plumix.SignInWithApple)

Sign in with Apple for [Plumix](https://github.com/Plumix-Net/Plumix) apps — a port of Flutter's
[sign_in_with_apple](https://pub.dev/packages/sign_in_with_apple). It returns the **identity token** (a JWT signed by
Apple) and a one-time authorization code for your backend, and has Apple's button as a widget.

| Platform | How |
|---|---|
| iOS | Apple's native sheet (`ASAuthorizationController`); also Keychain passwords and the credential state |
| Android | Apple's web page in a Custom Tab; your server redirects the answer back to the app |
| net11.0 (desktop, browser, tests) | not supported: `IsAvailableAsync` is false, the calls throw `SignInWithAppleNotSupportedException` |

App Store guideline 4.8: an app that offers a third-party sign-in (Google…) must offer Sign in with Apple too.

## Installation

```bash
dotnet add package Plumix.SignInWithApple --prerelease
```

The package depends on `Plumix` and `Plumix.Cupertino` (the button is a `CupertinoButton`).

## Usage

```csharp
using Plumix.SignInWithApple;

new SignInWithAppleButton(onPressed: async () =>
{
    var state = SignInWithApple.GenerateNonce();
    try
    {
        var credential = await SignInWithApple.GetAppleIDCredentialAsync(
            [AppleIDAuthorizationScopes.Email, AppleIDAuthorizationScopes.FullName],
            // Required on Android, ignored on iOS
            new WebAuthenticationOptions("com.example.app.service",
                new Uri("https://example.com/callbacks/sign_in_with_apple")),
            state: state);

        if (credential.State == state)
            await backend.SignInWithAppleAsync(credential.AuthorizationCode, credential.GivenName, credential.FamilyName);
    }
    catch (SignInWithAppleAuthorizationException e) when (e.Code == AuthorizationErrorCode.Canceled)
    {
        // the user closed the sheet or the tab
    }
});
```

Name and email come only on the app's first authorization; keep them then. Your backend validates the code with Apple;
the client id is the bundle id for a code from iOS and the Services ID for one from Android.

## iOS setup

- App ID: enable the **Sign in with Apple** capability (Apple Developer → Identifiers).
- The app's `Entitlements.plist`:

```xml
<key>com.apple.developer.applesignin</key>
<array>
    <string>Default</string>
</array>
```

The entitlement needs a provisioning profile that carries it: an unsigned simulator build fails with
`AuthorizationErrorCode.Unknown`.

## Android setup

1. **Services ID** (Apple Developer → Identifiers → Services IDs). Enable Sign in with Apple for it and add your
   server's domain and the return URL, for example `https://example.com/callbacks/sign_in_with_apple`. The identifier
   is `WebAuthenticationOptions.ClientId`, the return URL is `RedirectUri` — written exactly as registered.
2. **Server.** Apple sends the result to the return URL as a form POST. Answer with a redirect to the app that carries
   the form's body, URL-encoded as received, and your application id:

```
intent://callback?<BODY OF APPLE'S POST>#Intent;package=<YOUR.APPLICATION.ID>;scheme=signinwithapple;end
```

The app needs no manifest changes. The package adds its two activities to the app's manifest, one of them exported for
`signinwithapple://callback`; do not copy the `<activity>` from the Dart package's README. Any `launchMode` works.

Any web page or app can open that link, so compare `State` with what you passed and replace the user's session only
after your server has validated the code.

Closing the tab ends the call with `AuthorizationErrorCode.Canceled`. A new call fails a pending one with an
`UnknownSignInWithAppleException` whose `Code` is `NEW_REQUEST`.

## API

| Plumix.SignInWithApple | sign_in_with_apple |
|---|---|
| `SignInWithApple.IsAvailableAsync()` | `isAvailable()` |
| `SignInWithApple.GetAppleIDCredentialAsync(scopes, webAuthenticationOptions, nonce, state)` | `getAppleIDCredential(...)` |
| `SignInWithApple.GetCredentialStateAsync(userIdentifier)` (iOS) | `getCredentialState(...)` |
| `SignInWithApple.GetKeychainCredentialAsync()` (iOS) | `getKeychainCredential()` |
| `SignInWithApple.GenerateNonce(length)` | `generateNonce(length:)` |
| `SignInWithAppleButton`, `SignInWithAppleButtonStyle`, `SignInWithAppleIconAlignment` | same |
| `SignInWithAppleBuilder`, `AppleLogoPainter` | same |
| `AuthorizationCredentialAppleID`, `AuthorizationCredentialPassword`, `CredentialState` | same |
| `AuthorizationRequest`, `AppleIDAuthorizationRequest`, `PasswordAuthorizationRequest`, `AppleIDAuthorizationScopes` | same |
| `WebAuthenticationOptions` | same |
| `SignInWithAppleException` and its `NotSupported`, `Authorization` (+ `AuthorizationErrorCode`), `Credentials`, `Unknown` types | same |
| `SignInWithApplePlatform.Instance` (replace in tests) | `SignInWithApplePlatform.instance` |

## Differences from sign_in_with_apple

- **No macOS.** The package has no `net11.0-macos` build, and Plumix desktop apps run plain `net11.0`, which has no
  binding of `AuthenticationServices`.
- **No web.** Dart's web flow is a separate package (`sign_in_with_apple_web`) over Apple's JavaScript SDK; there is no
  browser build here.
- On platforms without an implementation `IsAvailableAsync` returns false; Dart throws `MissingPluginException`.
- There is no method channel, so no `SignInWithApple.channel`; tests replace `SignInWithApplePlatform.Instance`.
- `UnknownSignInWithAppleException` is not a `PlatformException` (a C# class has one base class): the native error is its
  `InnerException`, and `Code`, `ErrorMessage` and `Details` are repeated on it.
- Exceptions carry Dart's `message` in `Reason`; `Message` has what Dart's `toString()` prints.
- iOS: overlapping calls each complete; in Dart an earlier one never does.
