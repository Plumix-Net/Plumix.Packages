// Dart parity source: pub.dev/packages/bloc 9.2.1 test/bloc_event_transformer_test.dart and
// pub.dev/packages/bloc_concurrency 0.3.0 test/src

using Xunit;

namespace Plumix.Bloc.Core.Tests;

public sealed class EventTransformerTests : BlocTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Concurrent_IsTheDefault(bool isExplicit) => TestLoop.Run(async () =>
    {
        var bloc = new SlowCounterBloc(isExplicit ? EventTransformers.Concurrent<string>() : null);
        List<object> states = Listen(bloc.Stream);

        AddThree(bloc);
        await TestLoop.Tick();
        Assert.Equal((3, 0), (bloc.Calls, bloc.EmitCalls));

        await WaitAsync();
        Assert.Equal((3, 3), (bloc.Calls, bloc.EmitCalls));

        await bloc.CloseAsync();
        Assert.Equal([1, 2, 3, "done"], states);
    });

    [Fact]
    public void Concurrent_HandlersAreCancelledOnClose() => TestLoop.Run(async () =>
    {
        var bloc = new SlowCounterBloc();
        List<object> states = Listen(bloc.Stream);

        AddThree(bloc);
        await TestLoop.Tick();
        await bloc.CloseAsync();
        await WaitAsync();

        Assert.Equal((3, 0), (bloc.Calls, bloc.EmitCalls));
        Assert.Equal(["done"], states);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sequential_ProcessesOneEventAtATime(bool isDefault) => TestLoop.Run(async () =>
    {
        if (isDefault)
        {
            Bloc.Transformer = EventTransformers.Sequential<object?>();
        }

        var bloc = new SlowCounterBloc(isDefault ? null : EventTransformers.Sequential<string>());
        List<object> states = Listen(bloc.Stream);

        AddThree(bloc);
        for (int i = 1; i <= 3; i++)
        {
            await TestLoop.Tick();
            Assert.Equal((i, i - 1), (bloc.Calls, bloc.EmitCalls));
            await TestLoop.Delay(30);
        }

        await TestLoop.Tick();
        Assert.Equal((3, 3), (bloc.Calls, bloc.EmitCalls));
        await bloc.CloseAsync();
        Assert.Equal([1, 2, 3, "done"], states);
    });

    [Fact]
    public void Sequential_DoesNotNestSynchronousHandlers()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        var gate = new TaskCompletionSource();
        int handled = 0;
        var bloc = new HandlerBloc(
            _ => handled++ == 0 ? gate.Task : Task.CompletedTask,
            EventTransformers.Sequential<string>());

        for (int i = 0; i < 100_000; i++)
        {
            bloc.Add("event");
        }

        gate.SetResult();

        Assert.Equal(100_000, handled);
    }

    [Fact]
    public void Sequential_CloseWaitsForAnEndlessHandler() => TestLoop.Run(async () =>
    {
        // As in Dart, where the paused subscription keeps the event controller from closing.
        var controller = new Subject<int>();
        var bloc = new HandlerBloc(
            emit => emit.ForEachAsync(controller, static i => i),
            EventTransformers.Sequential<string>());
        bloc.Add("event");
        await TestLoop.Tick();

        Task closed = bloc.CloseAsync();
        await TestLoop.Tick();
        Assert.False(closed.IsCompleted);

        controller.Close();
        await closed;
    });

    [Fact]
    public void Droppable_IgnoresEventsWhileOneIsProcessed() => TestLoop.Run(async () =>
    {
        var bloc = new SlowCounterBloc(EventTransformers.Droppable<string>());
        List<object> states = Listen(bloc.Stream);

        for (int i = 1; i <= 3; i++)
        {
            AddThree(bloc);
            await TestLoop.Tick();
            Assert.Equal((i, i - 1), (bloc.Calls, bloc.EmitCalls));
            await WaitAsync();
            Assert.Equal((i, i), (bloc.Calls, bloc.EmitCalls));
        }

        await bloc.CloseAsync();
        Assert.Equal([1, 2, 3, "done"], states);
    });

    [Fact]
    public void Restartable_ProcessesOnlyTheLatestEvent() => TestLoop.Run(async () =>
    {
        var bloc = new SlowCounterBloc(EventTransformers.Restartable<string>());
        List<object> states = Listen(bloc.Stream);

        for (int i = 1; i <= 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                bloc.Add("event");
                await TestLoop.Delay(10);
            }

            Assert.Equal(3 * i, bloc.Calls);
            await WaitAsync();
            Assert.Equal(i, bloc.EmitCalls);
        }

        await bloc.CloseAsync();
        Assert.Equal([1, 2, 3, "done"], states);
    });

    [Theory]
    [InlineData("concurrent")]
    [InlineData("sequential")]
    [InlineData("restartable")]
    [InlineData("droppable")]
    public void Unsubscribing_CancelsTheMappedStream(string name)
    {
        EventTransformer<int> transformer = name switch
        {
            "concurrent" => EventTransformers.Concurrent<int>(),
            "sequential" => EventTransformers.Sequential<int>(),
            "restartable" => EventTransformers.Restartable<int>(),
            _ => EventTransformers.Droppable<int>(),
        };
        var events = new Subject<int>();
        var mapped = new Subject<int>();
        List<int> values = [];

        IDisposable subscription = transformer(events, _ => mapped).Subscribe(values.Add);
        events.Add(0);
        mapped.Add(7);
        Assert.True(mapped.HasListener);
        subscription.Dispose();

        Assert.Equal([7], values);
        Assert.False(events.HasListener);
        Assert.False(mapped.HasListener);
    }

    [Fact]
    public void CustomTransformer_IsAStreamOperator() => TestLoop.Run(async () =>
    {
        List<string> seen = [];
        var bloc = new SlowCounterBloc((events, mapper) =>
        {
            events.Subscribe(seen.Add);
            return EventTransformers.Concurrent<string>()(events, mapper);
        });

        bloc.Add("a");
        bloc.Add("b");
        await TestLoop.Tick();

        Assert.Equal(["a", "b"], seen);
        Assert.Equal(2, bloc.Calls);
        await bloc.CloseAsync();
    });

    private static void AddThree(SlowCounterBloc bloc)
    {
        bloc.Add("event");
        bloc.Add("event");
        bloc.Add("event");
    }

    private static async Task WaitAsync()
    {
        await TestLoop.Delay(31);
        await TestLoop.Tick();
    }
}
