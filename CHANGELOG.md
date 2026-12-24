# Changelog

## Provider 6.1.5-rc.1, Bloc 9.1.1-rc.1, Bloc.Core 9.2.1-rc.1, Slang 4.19.0-rc.1, GoogleSignIn 7.2.0-rc.1, SignInWithApple 8.2.0-rc.1, InAppPurchase 3.3.1-rc.1 — 2026-12-24

Release candidates: every package is ported anew from the sources of its pinned Dart version, with the Dart tests. What
remains different is listed at the end of each README. Not tried yet: a completed Google or Apple sign-in and a real
purchase; only the paths up to the store's or the provider's own screen were run, on an emulator and a simulator.

- **Provider** (provider 6.1.5): the whole package. New: `create:` with `lazy:` and `dispose:`, `ProxyProvider`,
  `ListenableProvider`, `ValueListenableProvider`, `StreamProvider`, `FutureProvider`, `Selector`, `context.Select`,
  `DeferredInheritedProvider`, `Nested`. **Breaking:** an existing value is passed as `value:`; `MultiProvider` takes
  widgets (`providers: [new Provider<A>(...)]`); `ReadOf`, `ReadMaybeOf`, `WatchValue` and `ReadValue` are gone, use
  `context.Read`; the context extensions are in `Plumix.Widgets`.
- **Bloc.Core** (bloc 9.2.1): the event pipeline of Dart. New: `IEmitter` with `ForEachAsync` and `OnEachAsync`,
  `BlocObserver`, `MultiBlocObserver`, `OnDone`, `await using`. **Breaking:** `Close` and `Dispose` are `CloseAsync`;
  handlers are `On<E>((e, emit) => emit.Emit(state))` and run concurrently by default (they were sequential);
  the first emitted state is reported even when equal to the initial one; `IBlocBase`, `IBlocObserver`, `AddListener`
  and `BlocUnhandledErrorException` are gone.
- **Bloc** (flutter_bloc 9.1.1): built on Plumix.Provider, which it now depends on. New: `MultiBlocListener`, `lazy:`,
  `RepositoryProvider` with `create:` and `dispose:`. **Breaking:** `BlocProvider(bloc:)` is `BlocProvider(value:)`;
  `ReadOf` is gone, use `context.Read`; the `Multi` widgets take widgets.
- **Slang** (slang_flutter 4.19.0): `UseDeviceLocale` takes the languages set on the device and follows their changes;
  several generated classes switch together. New: `SupportedLocales`, `LocaleStream`, `Parse`, `ParseLocaleParts`,
  `ResolveLocaleList`, `FindDeviceLocale`, `GetTranslations`, `TranslationProvider<T>.Of`. **Breaking:** the closest
  locale is chosen by Dart's rules, by country too; `CurrentCulture` is always a supported one; `SetLocaleRaw` falls
  back to the base locale instead of throwing. Fixed: a switch made after an `await` was lost when the method returned.
- **GoogleSignIn** (google_sign_in 7.2.0): the authorization client (access tokens, server auth codes, incremental
  consent), `GoogleUserCircleAvatar`, `Testing.FakeSignInBackend`, client ids from Google's configuration files.
  **Breaking:** `AttemptLightweightAuthenticationAsync` returns a nullable task; events are raised only after
  `InitializeAsync`; `GoogleSignInPlatform` has new abstract members; depends on Plumix.Material. Fixed: on iOS a
  token refresh without a network no longer signs the user out.
- **SignInWithApple** (sign_in_with_apple 8.2.0): Apple's page in a Custom Tab on Android, `GetKeychainCredentialAsync`,
  `GenerateNonce`, `SignInWithAppleButton`, `SignInWithAppleBuilder`, Dart's error mapping. **Breaking:** depends on
  Plumix and Plumix.Cupertino; `SignInWithApplePlatform.GetAppleIDCredentialAsync` takes Dart's parameters;
  `AuthorizationErrorCode` has Dart's order.
- **InAppPurchase** (in_app_purchase 3.3.1): `GetPlatformAddition<T>()` with the Google Play addition (past purchases,
  consume, alternative billing, in-app messages) and the App Store addition (offer codes, receipt refresh, queue
  delegate, price consent); subscription replacement, quantity, promotional discounts. **Breaking:** the store-specific
  detail types have new constructors; Play consumables are consumed when paid, not on completion; a restore that finds
  nothing sends an empty list; cancelled purchases carry an `Error`. iOS stays on StoreKit 1.
- **Fixed on Android, all plugins:** a call made right after a plugin's or Google Play's own screen had answered failed
  because that closing screen was taken for the app's. Two plugins in one app no longer cause XA4214 warnings.

## Provider 6.1.5-preview.3, Bloc 9.1.1-preview.3, Bloc.Core 9.2.1-preview.2, Slang 4.19.0-preview.3, GoogleSignIn 7.2.0-preview.2, SignInWithApple 8.2.0-preview.2, InAppPurchase 3.3.1-preview.3 — 2026-12-24

- **License: MIT for every use.** The dual license, which asked closed-source apps for a commercial license, is gone;
  the packages now have the same license as Plumix, and NuGet shows it as `MIT`. No code changes.

## Provider 6.1.5-preview.2, Bloc 9.1.1-preview.2, Slang 4.19.0-preview.2 — 2026-12-23

- **Raised the minimum Plumix dependency to 3.47.0**, the first release without `-preview`. The packages' own API is
  unchanged; an app moves to Plumix 3.47.0 with them (its `docs/MIGRATION.md`).

## InAppPurchase 3.3.1-preview.2 — 2026-11-24

- **Fix: Android product queries never completed.** The BillingClient binding's `QueryProductDetailsAsync` wraps the
  answer in `new QueryProductDetailsResult()`, a Java class with no no-argument constructor since Billing 8, so its
  callback threw `NoSuchMethodError` and `QueryProductDetailsAsync` waited forever. The plugin now queries through its
  own listener and fails the task if the callback throws.

## GoogleSignIn 7.2.0-preview.1, SignInWithApple 8.2.0-preview.1, InAppPurchase 3.3.1-preview.1 — 2026-11-24

- **New platform plugins** — ports of Flutter plugins whose work is done by the OS; no Plumix dependency, one
  package with `net11.0` (API, reports the platform unsupported), `net11.0-android` and `net11.0-ios`:
  - `Plumix.GoogleSignIn` (google_sign_in 7.2.0): `GoogleSignIn.Instance` — initialize, authenticate, lightweight
    authentication, sign-out, disconnect, events. Android: Credential Manager ("Sign in with Google"). iOS: Google's
    OAuth with PKCE in `ASWebAuthenticationSession`, the session in the Keychain. The authorization client is not
    ported yet.
  - `Plumix.SignInWithApple` (sign_in_with_apple 8.2.0): `GetAppleIDCredentialAsync`, `GetCredentialStateAsync`
    through `ASAuthorizationController`; iOS only (the web flow is not ported).
  - `Plumix.InAppPurchase` (in_app_purchase 3.3.1): products, buy, purchase stream, complete, restore, country —
    Play Billing Library 8 on Android, StoreKit 1 on iOS (StoreKit 2 is Swift-only).
- The release job packs on macOS with the Android and iOS workloads; build and test stay on Linux (`net11.0`).

## Provider 6.1.5-preview.1, Bloc 9.1.1-preview.1, Bloc.Core 9.2.1-preview.1, Slang 4.19.0-preview.1 — 2026-11-23

- **Breaking: the bloc core moves to the new `Plumix.Bloc.Core`** (port of `bloc`: Cubit, Bloc, observers; no
  Plumix dependency); `Plumix.Bloc` keeps the widgets (port of `flutter_bloc`) and depends on it, so apps keep their
  reference. Types keep the `Plumix.Bloc` namespace. `IBlocBase` no longer implements Plumix's `IListenable` (it
  keeps `AddListener`/`RemoveListener`).
- **Versions follow the ported pub package**: `Plumix.Provider 6.1.5`, `Plumix.Bloc 9.1.1` (`flutter_bloc`),
  `Plumix.Bloc.Core 9.2.1` (`bloc`), `Plumix.Slang 4.19.0`, each `-preview.N` until full parity. Numbers live in
  `src/Versions.props`; release tags are per package (`provider-v*`, `bloc-core-v*`, `bloc-v*`, `slang-v*`).

## v1.0.0-preview.7 and earlier

- **Packages target .NET 11** (`net11.0`); consumers need the .NET 11 SDK.
- **Raised the minimum Plumix dependency** to the first 1.0 preview (the RC API cleanup, with
  framework `EdgeInsets` in place of Avalonia `Thickness`). The packages port unchanged.
- **Raised the minimum Plumix dependency** to the release with the strict `InheritedWidget`
  port. Previous releases fail with it at runtime (`MissingMethodException` on the
  `InheritedWidget` constructor). Ported to the `InheritedWidget(child, key)` API:
  `Provider<T>`, `RepositoryProvider<T>` and `TranslationScope<T>` use the base `Child`, no
  longer override `Build`, and expose `UpdateShouldNotify` as public; lookups use
  `DependOnInheritedWidgetOfExactType` / `GetInheritedWidgetOfExactType`.
- CI re-tests against the Plumix version declared in the packed nuspecs and runs a non-blocking
  canary against the newest Plumix on NuGet. The pin is overridable via `-p:PlumixVersion=...`.

- New `Plumix.Slang` package: a widget layer over [Slang.Net](https://www.nuget.org/packages/Slang.Net),
  ported from `slang_flutter`. `TranslationProvider<T>` publishes the active translations into the
  widget tree and rebuilds it on every culture change, `Translations<T>.Of(context)` reads them with
  a rebuild subscription, `LocaleSettings<T>` switches locales with slang's fallback rules.
  The generated `[Translations]` class opts in by implementing `ITranslations<TSelf>` (static
  abstract members — no reflection, trimming/AOT safe).

- Build infrastructure: consolidated shared settings in `src/Directory.Build.props`
  (net10.0, nullable, warnings-as-errors, XML docs, analyzers, SourceLink/snupkg,
  deterministic CI builds); csproj files reduced to package identity only.
- Fixed sibling-repo auto-detection path (`UsePlumixLocal`); the local project
  reference switch now actually engages and is disabled on CI.
- CI now runs tests and a packaging smoke check on every push/PR.
- XML documentation added for the entire public API of `Plumix.Bloc` and `Plumix.Provider`.
- New `Plumix.Provider.Tests` project covering provider composition contracts.
- Added `.editorconfig`, `AGENTS.md`, this changelog.

## 0.1.0-alpha.1 — 2026-04-26

- Initial alpha releases of `Plumix.Provider` and `Plumix.Bloc`.
