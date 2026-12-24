// Dart parity source: pub.dev/packages/bloc 9.2.1 test/cubit_test.dart

using Xunit;

namespace Plumix.Bloc.Core.Tests;

public sealed class CubitTests : BlocTest
{
    [Fact]
    public void Constructor_TellsTheObserver()
    {
        var cubit = new CounterCubit();

        Assert.Equal(["create"], Observer.Calls);
        Assert.Same(cubit, Observer.Blocs[0]);
        Assert.Equal(0, cubit.State);
    }

    [Fact]
    public void Constructor_KeepsTheObserverOfItsTime()
    {
        var cubit = new CounterCubit();
        var later = new RecordingObserver();
        Bloc.Observer = later;

        cubit.Increment();

        Assert.Empty(later.Calls);
        Assert.Equal(2, Observer.Calls.Count);
    }

    [Fact]
    public void AddError_CallsOnErrorAndTheObserver()
    {
        var error = new FormatException("fatal exception");
        List<Exception> errors = [];

        new CounterCubit(onError: errors.Add).Fail(error);

        Assert.Equal([error], errors);
        Assert.Equal([error], Observer.Errors);
    }

    [Fact]
    public async Task OnChange_IsNotCalledForTheInitialState()
    {
        List<Change<int>> changes = [];

        await new CounterCubit(changes.Add).CloseAsync();

        Assert.Empty(changes);
        Assert.Equal(["create", "close"], Observer.Calls);
    }

    [Fact]
    public async Task OnChange_IsCalledForEveryChange()
    {
        List<Change<int>> changes = [];
        var cubit = new CounterCubit(changes.Add);

        cubit.Increment();
        cubit.Increment();
        await cubit.CloseAsync();

        Assert.Equal([new Change<int>(0, 1), new Change<int>(1, 2)], changes);
        Assert.Equal(
            [
                "create",
                "Change { currentState: 0, nextState: 1 }",
                "Change { currentState: 1, nextState: 2 }",
                "close",
            ],
            Observer.Calls);
    }

    [Fact]
    public void Emit_ThrowsWhenClosed() => TestLoop.Run(async () =>
    {
        List<Exception> errors = [];
        var cubit = new CounterCubit(onError: errors.Add);
        List<object> states = Listen(cubit.Stream);

        cubit.Increment();
        Task closed = cubit.CloseAsync();
        var error = Assert.Throws<InvalidOperationException>(cubit.Increment);
        await closed;

        Assert.Equal("Cannot emit new states after calling close", error.Message);
        Assert.Equal([error], errors);
        Assert.Equal([1, "done"], states);
    });

    [Fact]
    public Task Emit_CanEmitTheInitialStateOnce() => EmitsAsync([0, 0], [0, "done"]);

    [Fact]
    public Task Emit_CanEmitTheInitialStateAndGoOn() => EmitsAsync([0, 1], [0, 1, "done"]);

    [Fact]
    public Task Emit_IgnoresDuplicates() => EmitsAsync([1, 1, 2, 2, 3, 3], [1, 2, 3, "done"]);

    [Fact]
    public void Stream_IsDeliveredAfterTheEmittingCodeHasReturned() => TestLoop.Run(async () =>
    {
        var cubit = new CounterCubit();
        List<object> states = Listen(cubit.Stream);

        cubit.Increment();
        Assert.Empty(states);

        await TestLoop.Tick();
        Assert.Equal([1], states);
    });

    [Fact]
    public void Stream_WithoutAContext_IsDeliveredInPlaceAndInOrder()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        var cubit = new CounterCubit();
        List<int> states = [];
        cubit.Stream.Subscribe(state =>
        {
            if (state < 3)
            {
                cubit.Increment();
            }

            states.Add(state);
        });

        cubit.Increment();

        Assert.Equal([1, 2, 3], states);
    }

    [Fact]
    public void Stream_DoesNotDeliverAfterUnsubscribing() => TestLoop.Run(async () =>
    {
        var cubit = new CounterCubit();
        List<int> states = [];
        IDisposable subscription = cubit.Stream.Subscribe(states.Add);

        cubit.Increment();
        subscription.Dispose();
        await cubit.CloseAsync();

        Assert.Empty(states);
    });

    [Fact]
    public void Stream_DoesNotReplayTheCurrentState() => TestLoop.Run(async () =>
    {
        var cubit = new CounterCubit();
        cubit.Increment();
        List<object> states = Listen(cubit.Stream);

        await cubit.CloseAsync();

        Assert.Equal(["done"], states);
    });

    [Fact]
    public void Stream_ReceivesAsyncStates() => TestLoop.Run(async () =>
    {
        var cubit = new AsyncCounterCubit();
        List<object> states = Listen(cubit.Stream);

        await cubit.IncrementAsync();
        await cubit.IncrementAsync();
        await cubit.IncrementAsync();
        await cubit.CloseAsync();

        Assert.Equal([1, 2, 3, "done"], states);
    });

    [Fact]
    public void Stream_HasManyObservers() => TestLoop.Run(async () =>
    {
        var cubit = new CounterCubit();
        List<object> first = Listen(cubit.Stream);
        List<object> second = Listen(cubit.Stream);

        cubit.Increment();
        await cubit.CloseAsync();

        Assert.Equal([1, "done"], first);
        Assert.Equal([1, "done"], second);
    });

    [Fact]
    public void Close_EndsTheStreamForLateObservers() => TestLoop.Run(async () =>
    {
        var cubit = new CounterCubit();
        await cubit.CloseAsync();
        List<object> states = Listen(cubit.Stream);
        await TestLoop.Tick();

        Assert.Equal(["done"], states);
    });

    [Fact]
    public async Task Close_TellsTheObserverOnce()
    {
        var cubit = new CounterCubit();
        Assert.False(cubit.IsClosed);

        Task closed = cubit.CloseAsync();
        Assert.True(cubit.IsClosed);
        await closed;
        await cubit.DisposeAsync();

        Assert.Equal(["create", "close"], Observer.Calls);
    }

    [Fact]
    public void UntypedInterface_ReadsAndListens() => TestLoop.Run(async () =>
    {
        var cubit = new CounterCubit();
        IStateStreamableSource source = cubit;
        int calls = 0;
        IDisposable subscription = source.Listen(() => calls++);

        cubit.Increment();
        await TestLoop.Tick();
        subscription.Dispose();
        cubit.Increment();
        await TestLoop.Tick();

        Assert.Equal(1, calls);
        Assert.Equal(2, source.State);
    });

    private static Task EmitsAsync(int[] states, object[] expected)
    {
        TestLoop.Run(async () =>
        {
            var cubit = new SeededCubit(0);
            List<object> log = Listen(cubit.Stream);
            Array.ForEach(states, cubit.EmitState);
            await cubit.CloseAsync();
            Assert.Equal(expected, log);
        });
        return Task.CompletedTask;
    }
}
