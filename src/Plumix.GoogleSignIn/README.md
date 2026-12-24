# Plumix.GoogleSignIn

[![NuGet](https://img.shields.io/nuget/v/Plumix.GoogleSignIn)](https://www.nuget.org/packages/Plumix.GoogleSignIn)

Sign in with Google for [Plumix](https://github.com/Plumix-Net/Plumix) and other .NET Android / iOS apps — a port of
Flutter's [google_sign_in](https://pub.dev/packages/google_sign_in) (7.x API). It gives you the user and a Google
**ID token** for your backend to verify, and — for the Google APIs you ask access to — **access tokens** for the app and
**server auth codes** for the backend.

| Platform | How |
|---|---|
| Android | Credential Manager — the "Sign in with Google" sheet (`GetSignInWithGoogleOption`); scopes through Google Identity's `AuthorizationClient` |
| iOS | Google's OAuth 2.0 with PKCE in `ASWebAuthenticationSession`, as the GoogleSignIn SDK does; scopes through the same page (incremental consent); the session is kept in the Keychain |
| net11.0 (desktop, tests) | not supported: signing in and asking for scopes throw `ProviderConfigurationError` |

## Installation

```bash
dotnet add package Plumix.GoogleSignIn --prerelease
```

Reference it from your shared UI project (plain `net11.0`) or the heads: the Android and iOS heads get the platform
build automatically.

## Setup

In the Google Cloud console of your project create OAuth clients:

- **Web** — its id is the `serverClientId`; on Android it is the ID token's audience.
- **Android** — package name and the SHA-1 of every signing key (debug, upload, Play App Signing). Nothing goes into
  the app; Credential Manager matches the app by package and signature.
- **iOS** — bundle id. Its id is the `clientId` on iOS; Google redirects to the reversed id
  (`com.googleusercontent.apps.…:/oauth2redirect`), which `ASWebAuthenticationSession` catches — no Info.plist entry.

Instead of passing the ids to `InitializeAsync` you can ship Google's configuration files: `google-services.json`
(`GoogleServicesJson` build action) on Android, `GoogleService-Info.plist` (`BundleResource`) or the `GIDClientID` /
`GIDServerClientID` / `GIDHostedDomain` keys of Info.plist on iOS. Ids passed in code win.

Enable the APIs whose scopes you request, and list the scopes on the project's OAuth consent screen.

Your backend accepts the ID token when its `aud` is one of your client ids (web, iOS).

## Usage

```csharp
using Plumix.GoogleSignIn;

await GoogleSignIn.Instance.InitializeAsync(
    clientId: OperatingSystem.IsIOS() ? "<ios-client-id>.apps.googleusercontent.com" : null,
    serverClientId: OperatingSystem.IsAndroid() ? "<web-client-id>.apps.googleusercontent.com" : null);

try
{
    var account = await GoogleSignIn.Instance.AuthenticateAsync();
    await backend.SignInWithGoogleAsync(account.Authentication.IdToken!);
}
catch (GoogleSignInException e) when (e.Code == GoogleSignInExceptionCode.Canceled)
{
    // the user closed the sheet
}
```

Call `InitializeAsync` exactly once and await it before anything else; `AuthenticationEvent` and `AuthenticationError`
are raised only after it.

At start, sign a returning user in with minimal UI:

```csharp
// null instead of a task: this platform reports a sign-in only through AuthenticationEvent (never on Android and iOS)
var account = GoogleSignIn.Instance.AttemptLightweightAuthenticationAsync() is { } attempt ? await attempt : null;
```

`SignOutAsync()` signs out, `DisconnectAsync()` also revokes everything the user granted.

### Access to Google APIs

```csharp
string[] scopes = ["https://www.googleapis.com/auth/calendar.readonly"];

// Without UI; null when the user has to be asked. Then ask, from a button:
var authorization = await account.AuthorizationClient.AuthorizationForScopesAsync(scopes)
    ?? await account.AuthorizationClient.AuthorizeScopesAsync(scopes);
httpClient.DefaultRequestHeaders.Authorization = new("Bearer", authorization.AccessToken);

// For the backend (needs serverClientId): a one-time code it exchanges for its own tokens
var server = await account.AuthorizationClient.AuthorizeServerAsync(scopes);
```

When an API answers 401, the token was invalidated: `ClearAuthorizationTokenAsync(token)`, then authorize again.
A user who closes the consent screen gives `Canceled` on iOS and, as in Dart, `UnknownError` on Android.

### Avatar

`new GoogleUserCircleAvatar(account)` is a Material `CircleAvatar` with the user's picture at the resolution it is shown
at, or their initial. It takes any `IGoogleIdentity`.

### Tests

```csharp
using Plumix.GoogleSignIn.Testing;

GoogleSignInPlatform.Instance = new FakeSignInBackend
{
    User = new FakeUser(Id: "123", Email: "jdoe@example.org", IdToken: "id-token", AccessToken: "access-token")
};
```

## API

| Plumix.GoogleSignIn | google_sign_in |
|---|---|
| `GoogleSignIn.Instance` | `GoogleSignIn.instance` |
| `InitializeAsync(clientId, serverClientId, nonce, hostedDomain)` | `initialize(...)` |
| `AuthenticateAsync(scopeHint)` | `authenticate(scopeHint:)` |
| `AttemptLightweightAuthenticationAsync(reportAllExceptions)` | `attemptLightweightAuthentication(...)` |
| `SupportsAuthenticate()`, `AuthorizationRequiresUserInteraction()` | same |
| `SignOutAsync()`, `DisconnectAsync()` | `signOut()`, `disconnect()` |
| `AuthenticationEvent`, `AuthenticationError` events | `authenticationEvents` stream |
| `GoogleSignIn.AuthorizationClient`, `GoogleSignInAccount.AuthorizationClient` | `authorizationClient` |
| `AuthorizationForScopesAsync`, `AuthorizeScopesAsync`, `AuthorizationHeadersAsync`, `AuthorizeServerAsync`, `ClearAuthorizationTokenAsync` | `authorizationForScopes`, `authorizeScopes`, `authorizationHeaders`, `authorizeServer`, `clearAuthorizationToken` |
| `GoogleSignInAccount`, `GoogleSignInAuthentication`, `GoogleSignInClientAuthorization`, `GoogleSignInServerAuthorization` | same |
| `IGoogleIdentity`, `GoogleUserCircleAvatar` | `GoogleIdentity`, `GoogleUserCircleAvatar` |
| `GoogleSignInException`, `GoogleSignInExceptionCode` | same |
| `GoogleSignInPlatform.Instance` (replace in tests) | `GoogleSignInPlatform.instance` |
| `Testing.FakeSignInBackend`, `Testing.FakeUser` | `testing.dart` |

## Differences from google_sign_in

- **Web and macOS** are not supported: Plumix has no web or macOS plugin targets, so `google_sign_in_web` (with its
  `renderButton`) and the macOS half of `google_sign_in_ios` are not ported.
- **iOS does not use the GoogleSignIn SDK**, which has no official .NET binding, but runs the same OAuth requests itself.
  Enterprise device policies (EMM) are therefore not handled, and a session saved by the SDK (a Flutter version of the
  app) is not picked up: the user signs in once more.
- **iOS** goes on when the Keychain cannot be written (an unsigned simulator build) — the session then lasts until the
  app closes; the SDK fails the sign-in. `ClearAuthorizationTokenAsync` really drops the token there; Dart's does nothing.
- **Events** are two .NET events instead of one stream with errors.
- **Errors** are always `GoogleSignInException`; Dart lets some native failures through as `PlatformException`.
- **`FakeSignInBackend`** is a `GoogleSignInPlatform`; Dart's still answers the method channel of the 6.x API, which 7.x
  does not call.
- On **desktop** the calls that need no user do nothing instead of throwing `UnimplementedError`.
