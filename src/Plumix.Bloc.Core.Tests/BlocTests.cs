// Dart parity source: pub.dev/packages/bloc 9.2.1 test/bloc_test.dart

using Xunit;

namespace Plumix.Bloc.Core.Tests;

public sealed class BlocTests : BlocTest
{
    [Fact]
    public void SingleEvent_IsReportedInOrder() => TestLoop.Run(async () =>
    {
        var bloc = new SimpleBloc();
        List<object> states = Listen(bloc.Stream);
        Assert.Equal(string.Empty, bloc.State);

        bloc.Add("event");
        await bloc.CloseAsync();

        Assert.Equal(["data", "done"], states);
        Assert.Equal(
            [
                "create",
                "event event",
                "Transition { currentState: , event: event, nextState: data }",
                "Change { currentState: , nextState: data }",
                "done event",
                "close",
            ],
            Observer.Calls);
        Assert.All(Observer.Blocs, observed => Assert.Same(bloc, observed));
    });

    [Fact]
    public void ManyEvents_AreReportedInOrder() => TestLoop.Run(async () =>
    {
        List<Transition<CounterEvent, int>> transitions = [];
        List<CounterEvent> events = [];
        var bloc = new CounterBloc(events.Add, transitions.Add);
        List<object> first = Listen(bloc.Stream);
        List<object> second = Listen(bloc.Stream);

        bloc.Add(CounterEvent.Increment);
        bloc.Add(CounterEvent.Decrement);
        await bloc.CloseAsync();

        Assert.Equal([1, 0, "done"], first);
        Assert.Equal(first, second);
        Assert.Equal([CounterEvent.Increment, CounterEvent.Decrement], events);
        Assert.Equal(
            [
                new Transition<CounterEvent, int>(0, CounterEvent.Increment, 1),
                new Transition<CounterEvent, int>(1, CounterEvent.Decrement, 0),
            ],
            transitions);
        Assert.Equal(
            [
                "create",
                "event Increment",
                "event Decrement",
                "Transition { currentState: 0, event: Increment, nextState: 1 }",
                "Change { currentState: 0, nextState: 1 }",
                "done Increment",
                "Transition { currentState: 1, event: Decrement, nextState: 0 }",
                "Change { currentState: 1, nextState: 0 }",
                "done Decrement",
                "close",
            ],
            Observer.Calls);
    });

    [Fact]
    public void ComplexBloc_ProcessesEventsConcurrently() => TestLoop.Run(async () =>
    {
        var bloc = new ComplexBloc();
        List<object> states = Listen(bloc.Stream);

        foreach (char @event in "ABCD")
        {
            bloc.Add(@event);
            await TestLoop.Delay(20);
        }

        await TestLoop.Delay(200);
        bloc.Add('C');
        bloc.Add('A');
        await TestLoop.Delay(120);

        Assert.Equal(['A', 'B', 'C', 'D', 'A', 'C'], states);
    });

    [Fact]
    public void Events_AreProcessedAsynchronously() => TestLoop.Run(async () =>
    {
        List<CounterEvent> events = [];
        var bloc = new CounterBloc(events.Add);

        bloc.Add(CounterEvent.Increment);
        Assert.Equal(0, bloc.State);
        Assert.Single(events);

        await TestLoop.Tick();
        Assert.Equal(1, bloc.State);
    });

    [Fact]
    public void Close_WithNoEvents_OnlyEndsTheStream() => TestLoop.Run(async () =>
    {
        var bloc = new CounterBloc();
        List<object> states = Listen(bloc.Stream);
        Assert.False(bloc.IsClosed);

        Task closed = bloc.CloseAsync();
        Assert.True(bloc.IsClosed);
        await closed;
        await bloc.CloseAsync();

        Assert.Equal(["done"], states);
        Assert.Equal(["create", "close"], Observer.Calls);
        Assert.Equal(["done"], await LateAsync(bloc));
    });

    [Fact]
    public void Close_FinishesPendingSequentialEvents() => TestLoop.Run(async () =>
    {
        var bloc = new AsyncBloc();
        List<object> states = Listen(bloc.Stream);

        bloc.Add("a");
        bloc.Add("b");
        await bloc.CloseAsync();

        var loading = new AsyncState(IsLoading: true);
        var success = new AsyncState(IsSuccess: true);
        Assert.Equal([loading, success, loading, success, "done"], states);
        Assert.Equal(["done a", "done b", "close"], Observer.Calls.Where(call => call[..4] is "done" or "clos"));
        Assert.Empty(Observer.Errors);
    });

    [Theory]
    [InlineData(new[] { 1, 2, 1, 1 }, new[] { 1, 2, 1 })]
    [InlineData(new[] { 0, 0 }, new[] { 0 })]
    [InlineData(new[] { 0, 0, 1 }, new[] { 0, 1 })]
    [InlineData(new[] { 1, 1 }, new[] { 1 })]
    public void SeededBloc_IgnoresRepeatedStates(int[] emitted, int[] expected) => TestLoop.Run(async () =>
    {
        var bloc = new SeededBloc(0, emitted);
        List<object> states = Listen(bloc.Stream);

        bloc.Add("event");
        await bloc.CloseAsync();

        Assert.Equal([.. expected, "done"], states);
    });

    [Fact]
    public void SeededBloc_IgnoresRepeatedStatesOfDifferentEvents() => TestLoop.Run(async () =>
    {
        var bloc = new SeededBloc(0, [1, 1]);
        List<object> states = Listen(bloc.Stream);

        bloc.Add("a");
        bloc.Add("b");
        bloc.Add("c");
        await bloc.CloseAsync();

        Assert.Equal([1, "done"], states);
    });

    [Fact]
    public void InternalAdd_DoesNotThrowAfterClose() => TestLoop.Run(async () =>
    {
        var controller = new Subject<int>();
        var bloc = new InternalAddBloc(controller);
        bloc.Add(new Requested());
        await TestLoop.Tick();

        Task closed = bloc.CloseAsync();
        controller.Add(42);
        await closed;

        Assert.Equal(["done"], await LateAsync(bloc));
        Assert.Empty(TestLoop.Uncaught);
        Assert.False(controller.HasListener);
    });

    [Fact]
    public void HandlerError_DoesNotBreakTheStream() => TestLoop.Run(async () =>
    {
        var bloc = new FailingIncrementBloc();
        List<object> states = Listen(bloc.Stream);

        bloc.Add(CounterEvent.Increment);
        bloc.Add(CounterEvent.Decrement);
        await bloc.CloseAsync();

        Assert.Equal([-1, "done"], states);
        Assert.IsType<FormatException>(Assert.Single(Observer.Errors));
        Assert.Contains("done Increment with fatal exception", Observer.Calls);
        Assert.Contains("done Decrement", Observer.Calls);
    });

    [Fact]
    public void OnEventError_IsReportedAndThrown() => TestLoop.Run(async () =>
    {
        var error = new FormatException("fatal exception");
        List<Exception> errors = [];
        var bloc = new CounterBloc(onEvent: _ => throw error, onError: errors.Add);

        Assert.Same(error, Assert.Throws<FormatException>(() => bloc.Add(CounterEvent.Increment)));
        await bloc.CloseAsync();

        Assert.Equal([error], errors);
        Assert.Equal(0, bloc.State);
    });

    [Fact]
    public void OnTransitionError_KeepsTheState() => TestLoop.Run(async () =>
    {
        var error = new FormatException("fatal exception");
        List<Exception> errors = [];
        var bloc = new CounterBloc(onTransition: _ => throw error, onError: errors.Add);
        List<object> states = Listen(bloc.Stream);

        bloc.Add(CounterEvent.Increment);
        await bloc.CloseAsync();

        Assert.Equal([error], errors);
        Assert.Equal(["done"], states);
        Assert.Equal(0, bloc.State);
    });

    [Fact]
    public void Add_ThrowsWhenClosed() => TestLoop.Run(async () =>
    {
        List<Exception> errors = [];
        var bloc = new CounterBloc(onError: errors.Add);
        Task closed = bloc.CloseAsync();

        var error = Assert.Throws<InvalidOperationException>(() => bloc.Add(CounterEvent.Increment));
        await closed;

        Assert.Equal("Cannot add new events after calling close", error.Message);
        Assert.Equal([error], errors);
    });

    [Fact]
    public void Emit_WorksOutsideOfHandlers() => TestLoop.Run(async () =>
    {
        List<Exception> errors = [];
        var bloc = new CounterBloc(onError: errors.Add);
        List<object> states = Listen(bloc.Stream);

        ((IEmittable<int>)bloc).Emit(42);
        Assert.Equal(42, bloc.State);
        await bloc.CloseAsync();
        var error = Assert.Throws<InvalidOperationException>(() => ((IEmittable<int>)bloc).Emit(1));

        Assert.Equal("Cannot emit new states after calling close", error.Message);
        Assert.Equal([error], errors);
        Assert.Equal(42, bloc.State);
        Assert.Equal([42, "done"], states);
    });

    [Fact]
    public void WithoutAContext_EventsAreProcessedInPlace()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        var bloc = new CounterBloc();

        bloc.Add(CounterEvent.Increment);
        bloc.Add(CounterEvent.Increment);
        Assert.Equal(2, bloc.State);

        Assert.True(bloc.CloseAsync().IsCompletedSuccessfully);
    }

    [Fact]
    public async Task WithoutAContext_EventsOfManyThreadsAreAllProcessed()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        int handled = 0;
        var bloc = new HandlerBloc(
            async emit =>
            {
                await Task.Yield();
                handled++;
            },
            EventTransformers.Sequential<string>());

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            for (int i = 0; i < 250; i++)
            {
                bloc.Add("event");
            }
        })));
        await bloc.CloseAsync().WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(2000, handled);
    }

    private static async Task<List<object>> LateAsync<T>(BlocBase<T> bloc)
    {
        List<object> states = Listen(bloc.Stream);
        await TestLoop.Tick();
        return states;
    }
}
