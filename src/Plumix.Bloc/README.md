# Plumix.Bloc

[![NuGet](https://img.shields.io/nuget/v/Plumix.Bloc)](https://www.nuget.org/packages/Plumix.Bloc)

Widgets for the blocs and cubits of [Plumix.Bloc.Core](https://www.nuget.org/packages/Plumix.Bloc.Core) in
[Plumix](https://github.com/Plumix-Net/Plumix) apps: a port of Flutter's
[flutter_bloc](https://pub.dev/packages/flutter_bloc). It brings the core and
[Plumix.Provider](https://www.nuget.org/packages/Plumix.Provider) with it.

## Installation

```bash
dotnet add package Plumix.Bloc --prerelease
```

## Usage

### 1. Define a cubit

```csharp
using Plumix.Bloc;

public sealed class CounterCubit() : Cubit<int>(0)
{
    public void Increment() => Emit(State + 1);
}
```

### 2. Provide it

```csharp
new BlocProvider<CounterCubit>(
    create: _ => new CounterCubit(),
    child: new CounterPage())
```

The provider creates the cubit when it is first read (`lazy: false`: at once) and closes it when it leaves the tree. A
cubit that belongs to someone else, for example when a new route needs it too, is passed as `value:` and not closed:

```csharp
new BlocProvider<CounterCubit>(value: context.Read<CounterCubit>(), child: new DetailsPage())
```

Several providers go into a `MultiBlocProvider`, repositories into a `RepositoryProvider`:

```csharp
new RepositoryProvider<UserRepository>(
    create: _ => new UserRepository(),
    dispose: repository => repository.Dispose(),
    child: new MultiBlocProvider(
        providers:
        [
            new BlocProvider<AuthBloc>(create: context => new AuthBloc(context.Read<UserRepository>())),
            new BlocProvider<ThemeCubit>(create: _ => new ThemeCubit()),
        ],
        child: new MyApp()))
```

### 3. Build from the state

```csharp
new BlocBuilder<CounterCubit, int>(builder: (context, count) => new Text($"Count: {count}"))
```

### 4. Call it from event handlers

```csharp
context.Read<CounterCubit>().Increment();
```

`Read`, `Watch` and `Select` come from Plumix.Provider and are in the `Plumix.Widgets` namespace. A widget that calls
`context.Watch<CounterCubit>()` in `Build` is rebuilt on every state.

## Widgets

| Widget | Purpose |
|---|---|
| `BlocProvider<TBloc>`, `MultiBlocProvider` | provide blocs and cubits |
| `RepositoryProvider<T>`, `MultiRepositoryProvider` | provide everything else the blocs need |
| `BlocBuilder<TBloc, TState>` | builds from the state; `buildWhen` skips some |
| `BlocSelector<TBloc, TState, TSelected>` | builds when a part of the state changes |
| `BlocListener<TBloc, TState>`, `MultiBlocListener` | call a function once per state: navigation, snack bars; `listenWhen` skips some |
| `BlocConsumer<TBloc, TState>` | a builder and a listener in one |

The builders and listeners find the bloc in the context unless they are given one as `bloc:`.

## Differences from Dart

- Dart's `BlocProvider.value` and `RepositoryProvider.value` are constructors with a `value:` argument.
- `BlocProvider.of<T>(context)` is `BlocProvider<T>.Of(context)`.
- `Watch` and `Select` need the concrete bloc type, as in Dart; `Select` takes the bloc:
  `context.Select((CounterCubit cubit) => cubit.State > 0)`.

## See also

- [Plumix.Bloc.Core](https://www.nuget.org/packages/Plumix.Bloc.Core): cubits, blocs, transformers, observers
- [Plumix.Provider](https://www.nuget.org/packages/Plumix.Provider): the providers underneath
