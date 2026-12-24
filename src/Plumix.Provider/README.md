# Plumix.Provider

[![NuGet](https://img.shields.io/nuget/v/Plumix.Provider)](https://www.nuget.org/packages/Plumix.Provider)

Dependency injection and state management for [Plumix](https://github.com/Plumix-Net/Plumix): a port of Flutter's
[provider](https://pub.dev/packages/provider) package on top of `InheritedWidget`.

## Installation

```
dotnet add package Plumix.Provider --prerelease
```

## Usage

### 1. Declare a model

```csharp
using Plumix.Foundation;

public class Counter : ChangeNotifier
{
    public int Count { get; private set; }

    public void Increment()
    {
        Count++;
        NotifyListeners();
    }
}
```

### 2. Provide it

```csharp
using Plumix.Provider;

new ChangeNotifierProvider<Counter>(
    create: _ => new Counter(),
    child: new MyApp())
```

`create` runs once, when the value is first read (pass `lazy: false` to run it at once), and the provider disposes of
the notifier when it leaves the tree. To expose an object that already exists and belongs to someone else, use
`value:` instead: `new ChangeNotifierProvider<Counter>(value: counter, child: ...)`.

Several providers go into a `MultiProvider`; each can read those before it:

```csharp
new MultiProvider(
    providers:
    [
        new Provider<ApiClient>(create: _ => new ApiClient(), dispose: (_, client) => client.Dispose()),
        new ChangeNotifierProvider<Cart>(create: context => new Cart(context.Read<ApiClient>())),
    ],
    child: new MyApp())
```

### 3. Read it

```csharp
// In Build: rebuilds when the value changes.
Counter counter = context.Watch<Counter>();

// In Build: rebuilds only when the selected part changes; collections are compared by their items.
bool isEven = context.Select((Counter counter) => counter.Count % 2 == 0);

// In event handlers and in create: reads without listening.
context.Read<Counter>().Increment();
```

The extensions are in the `Plumix.Widgets` namespace, next to `BuildContext`. `WatchOrNull`, `ReadOrNull` and
`SelectOrNull` accept a missing provider. `Consumer` and `Selector` are the same as widgets, with a `child` that is
not rebuilt:

```csharp
new Consumer<Counter>(
    builder: (context, counter, child) => new Row(children: [new Text($"{counter.Count}"), child!]),
    child: new Icon(Icons.Add))
```

### 4. Combine values

```csharp
new ProxyProvider<Settings, ApiClient>(
    update: (context, settings, previous) => new ApiClient(settings.BaseUri),
    dispose: (_, client) => client.Dispose())
```

`update` runs again whenever a provider it reads changes.

## Providers

| Provider | Exposes |
|---|---|
| `Provider<T>` | any value |
| `ListenableProvider<T>`, `ChangeNotifierProvider<T>` | an `IListenable`; readers rebuild when it notifies |
| `ValueListenableProvider<T>` | the value of an `IValueListenable<T>` |
| `StreamProvider<T>` | the latest value of an `IObservable<T>` |
| `FutureProvider<T>` | the result of a `Task<T>` |
| `ProxyProvider`, `ListenableProxyProvider`, `ChangeNotifierProxyProvider` (0 to 6 sources) | a value computed from others |
| `InheritedProvider<T>`, `DeferredInheritedProvider<TController, TResult>` | the base for providers of your own |

## Differences from Dart

- Dart's named constructors `.value` are constructors with a `value:` argument.
- `Provider.of<T?>(context)` is `Provider.MaybeOf<T>(context)`, `context.watch<T?>()` is `context.WatchOrNull<T>()`:
  a type argument cannot carry the nullability of a reference type. `Provider<int>` and `Provider<int?>` are different
  providers.
- `Locator` does not exist: C# has no generic delegates. Pass the `BuildContext`.
- Checks that Dart runs as asserts run in every build when they are cheap; "listening outside of `Build`" is only
  detected with a debug build of Plumix.
- No DevTools integration: it is a Dart VM service.
- `package:nested` is part of the package: `ISingleChildWidget`, `SingleChildStatelessWidget`,
  `SingleChildStatefulWidget`, `SingleChildBuilder`, `Nested`. Its mixins have no counterpart; derive from the classes.

## See also

- [Plumix](https://github.com/Plumix-Net/Plumix), the framework
- [Plumix.Bloc](https://www.nuget.org/packages/Plumix.Bloc), blocs and cubits on top of this package
