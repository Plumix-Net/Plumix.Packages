# Plumix.Bloc.Core

[![NuGet](https://img.shields.io/nuget/v/Plumix.Bloc.Core)](https://www.nuget.org/packages/Plumix.Bloc.Core)

State management for .NET with blocs and cubits: a port of Dart's [bloc](https://pub.dev/packages/bloc) package,
with the event transformers of [bloc_concurrency](https://pub.dev/packages/bloc_concurrency). Like the original it
has no UI dependency. The widgets are in [Plumix.Bloc](https://www.nuget.org/packages/Plumix.Bloc), the port of
`flutter_bloc`; both packages use the `Plumix.Bloc` namespace.

## Installation

```bash
dotnet add package Plumix.Bloc.Core --prerelease
```

A Plumix app adds `Plumix.Bloc` instead; it brings this package with it.

## Cubit

A cubit has a state and methods that emit new ones:

```csharp
using Plumix.Bloc;

public sealed class CounterCubit() : Cubit<int>(0)
{
    public void Increment() => Emit(State + 1);
}

await using var cubit = new CounterCubit();
using IDisposable subscription = cubit.Stream.Subscribe(count => Console.WriteLine(count));
cubit.Increment(); // 1
```

`Stream` is an `IObservable<TState>` of the states after the subscription. A state equal to the current one is not
emitted, except as the very first one. `CloseAsync` (or `await using`) ends the stream.

## Bloc

A bloc turns events into states. Handlers are registered in the constructor, one per event type:

```csharp
public abstract record SearchEvent;
public sealed record QueryChanged(string Text) : SearchEvent;
public sealed record Cleared : SearchEvent;

public sealed class SearchBloc : Bloc<SearchEvent, IReadOnlyList<string>>
{
    public SearchBloc(SearchApi api) : base([])
    {
        On<Cleared>((_, emit) => emit.Emit([]));
        On<QueryChanged>(
            async (@event, emit) => emit.Emit(await api.FindAsync(@event.Text, emit.CancellationToken)),
            EventTransformers.Restartable<QueryChanged>());
    }
}

bloc.Add(new QueryChanged("plumix"));
```

A handler listens to a stream with `await emit.ForEachAsync(stream, value => newState)` or `emit.OnEachAsync`.

The transformer decides what happens to an event while the previous one of its type is still being handled:

| `EventTransformers` | Behavior |
|---|---|
| `Concurrent` | handles both at the same time; the default |
| `Sequential` | handles the new one afterwards |
| `Restartable` | cancels the previous one |
| `Droppable` | ignores the new one |

`Bloc.Transformer` changes the default. An `EventTransformer<TEvent>` is a delegate over `IObservable`, so a transformer
of your own, such as a debounce, can be built with System.Reactive.

## Watching

Override `OnChange`, `OnError`, and in a bloc `OnEvent`, `OnTransition` and `OnDone`, to watch one object; set
`Bloc.Observer` to watch all of them:

```csharp
public sealed class LoggingObserver : BlocObserver
{
    public override void OnChange(BlocBase bloc, IChange change)
        => Console.WriteLine($"{bloc.GetType().Name}: {change}");

    public override void OnError(BlocBase bloc, Exception error)
        => Console.WriteLine($"{bloc.GetType().Name}: {error}");
}

Bloc.Observer = new LoggingObserver();
```

## Differences from Dart

- Streams are `IObservable<T>`. An error ends an observable, so `onError` of `ForEachAsync` and `OnEachAsync` is called
  at most once.
- `emit(state)` in a handler is `emit.Emit(state)`: C# objects are not callable.
- `close()` is `CloseAsync()`; blocs are also `IAsyncDisposable`. As in Dart, it waits for the running handlers, so with
  `Sequential` it never completes if a handler never does.
- An exception in a handler goes to `OnError` and `OnDone`; Dart also reports it to the zone, .NET has none.
- Adding an event without a handler and registering a handler twice throw in every build, not only in debug.
- C#-only: `emit.CancellationToken`, and `IStateStreamableSource` without type arguments, which widgets use.

## See also

- [Plumix.Bloc](https://www.nuget.org/packages/Plumix.Bloc), the widgets
- [Plumix](https://github.com/Plumix-Net/Plumix), the UI framework
