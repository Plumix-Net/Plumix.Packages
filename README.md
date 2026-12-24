# Plumix.Packages

Ports of popular Flutter packages for [Plumix](https://github.com/Plumix-Net/Plumix) — a Flutter-inspired UI framework for .NET.

## Packages

| Package | NuGet | Flutter equivalent | Status |
|---------|-------|--------------------|--------|
| `Plumix.Provider` | [![NuGet](https://img.shields.io/nuget/v/Plumix.Provider)](https://www.nuget.org/packages/Plumix.Provider) | [provider](https://pub.dev/packages/provider) | release candidate |
| `Plumix.Bloc` | [![NuGet](https://img.shields.io/nuget/v/Plumix.Bloc)](https://www.nuget.org/packages/Plumix.Bloc) | [flutter_bloc](https://pub.dev/packages/flutter_bloc) | release candidate |
| `Plumix.Bloc.Core` | [![NuGet](https://img.shields.io/nuget/v/Plumix.Bloc.Core)](https://www.nuget.org/packages/Plumix.Bloc.Core) | [bloc](https://pub.dev/packages/bloc) | release candidate |
| `Plumix.Slang` | [![NuGet](https://img.shields.io/nuget/v/Plumix.Slang)](https://www.nuget.org/packages/Plumix.Slang) | [slang_flutter](https://pub.dev/packages/slang_flutter) | release candidate |
| `Plumix.GoogleSignIn` | [![NuGet](https://img.shields.io/nuget/v/Plumix.GoogleSignIn)](https://www.nuget.org/packages/Plumix.GoogleSignIn) | [google_sign_in](https://pub.dev/packages/google_sign_in) | release candidate |
| `Plumix.SignInWithApple` | [![NuGet](https://img.shields.io/nuget/v/Plumix.SignInWithApple)](https://www.nuget.org/packages/Plumix.SignInWithApple) | [sign_in_with_apple](https://pub.dev/packages/sign_in_with_apple) | release candidate |
| `Plumix.InAppPurchase` | [![NuGet](https://img.shields.io/nuget/v/Plumix.InAppPurchase)](https://www.nuget.org/packages/Plumix.InAppPurchase) | [in_app_purchase](https://pub.dev/packages/in_app_purchase) | release candidate |

Each package carries the version of the pub package it ports (`Plumix.Provider 6.1.5` is a port of `provider 6.1.5`).
A `-rc.N` suffix marks a port that is at parity with that release and is being tried out in apps before the stable
version, `-preview.N` one that is not at parity yet, a fourth segment a fix made only here ([versioning policy](https://github.com/Plumix-Net/Plumix/blob/main/docs/VERSIONING.md)). What a port does
differently from the Dart package is listed at the end of its README.
The minimum supported Plumix version is the `Plumix` dependency listed for each package on NuGet.

The last three are **platform plugins**: the OS does the work. `Plumix.InAppPurchase` has no Plumix dependency and
works in any .NET Android / iOS app; the two sign-in packages bring widgets and depend on Plumix. One package carries
`net11.0` (the API; reports the platform as unsupported), `net11.0-android` and `net11.0-ios` — reference it from a
shared `net11.0` project and the heads get the platform build. Their usage is in each package's README:
[GoogleSignIn](src/Plumix.GoogleSignIn/README.md), [SignInWithApple](src/Plumix.SignInWithApple/README.md),
[InAppPurchase](src/Plumix.InAppPurchase/README.md).

---

## Plumix.Provider

Dependency injection and state management on `InheritedWidget`.

```csharp
new ChangeNotifierProvider<Counter>(
    create: _ => new Counter(),
    child: new MyApp())

Counter counter = context.Watch<Counter>();  // in Build: rebuilds on every change
context.Read<Counter>().Increment();         // in event handlers
```

More in [its README](src/Plumix.Provider/README.md).

## Plumix.Bloc and Plumix.Bloc.Core

Cubits and blocs, split like the Dart packages: `Plumix.Bloc.Core` ports `bloc` and has no UI dependency;
`Plumix.Bloc` ports `flutter_bloc` and brings the core with it. Both use the `Plumix.Bloc` namespace.

```csharp
public sealed class CounterCubit() : Cubit<int>(0)
{
    public void Increment() => Emit(State + 1);
}

new BlocProvider<CounterCubit>(
    create: _ => new CounterCubit(),
    child: new BlocBuilder<CounterCubit, int>(builder: (context, count) => new Text($"{count}")))
```

More in the READMEs of [Plumix.Bloc](src/Plumix.Bloc/README.md) and [Plumix.Bloc.Core](src/Plumix.Bloc.Core/README.md).

## Plumix.Slang

Type-safe translations over the [Slang.Net](https://www.nuget.org/packages/Slang.Net) generator; a switch of the
locale rebuilds the widgets that read them.

```csharp
new TranslationProvider<Strings>(child: new MyApp())

Strings t = Translations<Strings>.Of(context);
LocaleSettings<Strings>.UseDeviceLocale();
```

More in [its README](src/Plumix.Slang/README.md).

---

## Local development

The solution auto-detects the sibling `Plumix` repo and switches to a project reference when found:

```
<workspace>/
├── Plumix/          ← main framework repo
└── Plumix.Packages/ ← this repo
```

To force the published NuGet package instead, pass `-p:UsePlumixLocal=false`
(add `-p:PlumixVersion=<version>` to try a specific Plumix release).
CI always builds against the pinned NuGet version (`PlumixVersion` in `src/Directory.Packages.props`),
re-tests against the Plumix version declared in the packed nuspecs, and runs a non-blocking
canary build against the newest Plumix on NuGet.

Build and test:

```
dotnet build src/Plumix.Packages.slnx -c Release
dotnet test src/Plumix.Packages.slnx -c Release
```

## Publishing

Versions live in `src/Versions.props`. Packages are published to NuGet.org automatically when a
release tag is pushed — `provider-v*`, `bloc-core-v*`, `bloc-v*`, `slang-v*`, `google-sign-in-v*`,
`sign-in-with-apple-v*` or `in-app-purchase-v*`, matching `Versions.props` (symbol packages are pushed alongside). Publishing uses NuGet trusted publishing
(OIDC); the only secret is `NUGET_USER`.

## License

[MIT](LICENSE).
