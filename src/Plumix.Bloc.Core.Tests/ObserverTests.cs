// Dart parity source: pub.dev/packages/bloc 9.2.1 test/bloc_observer_test.dart, test/transition_test.dart,
// test/change_test.dart

using Xunit;

namespace Plumix.Bloc.Core.Tests;

public sealed class ObserverTests : BlocTest
{
    [Fact]
    public void MultiBlocObserver_TellsEveryObserver() => TestLoop.Run(async () =>
    {
        var first = new RecordingObserver();
        var second = new RecordingObserver();
        Bloc.Observer = new MultiBlocObserver([first, second]);
        var bloc = new FailingIncrementBloc();

        bloc.Add(CounterEvent.Increment);
        bloc.Add(CounterEvent.Decrement);
        await bloc.CloseAsync();

        Assert.Equal(
            [
                "create",
                "event Increment",
                "event Decrement",
                "error fatal exception",
                "done Increment with fatal exception",
                "Transition { currentState: 0, event: Decrement, nextState: -1 }",
                "Change { currentState: 0, nextState: -1 }",
                "done Decrement",
                "close",
            ],
            first.Calls);
        Assert.Equal(first.Calls, second.Calls);
    });

    [Fact]
    public void DefaultObserver_DoesNothing() => TestLoop.Run(async () =>
    {
        Bloc.Observer = new SilentObserver();
        var bloc = new FailingIncrementBloc();
        bloc.Add(CounterEvent.Increment);
        bloc.Add(CounterEvent.Decrement);
        await bloc.CloseAsync();

        Assert.Equal(-1, bloc.State);
    });

    [Fact]
    public void Change_HasValueEquality()
    {
        Assert.Equal(new Change<int>(0, 1), new Change<int>(0, 1));
        Assert.Equal(new Change<int>(0, 1).GetHashCode(), new Change<int>(0, 1).GetHashCode());
        Assert.NotEqual(new Change<int>(0, 1), new Change<int>(0, 2));
        Assert.NotEqual(new Change<int>(0, 1), new Transition<string, int>(0, "event", 1));
    }

    [Fact]
    public void Transition_HasValueEquality()
    {
        var transition = new Transition<string, int>(0, "event", 1);

        Assert.Equal(transition, new Transition<string, int>(0, "event", 1));
        Assert.NotEqual(transition, new Transition<string, int>(0, "other", 1));
        Assert.NotEqual(transition, new Transition<string, int>(0, "event", 2));
        Assert.Equal("event", ((ITransition)transition).Event);
        Assert.Equal(1, ((IChange)transition).NextState);
        Assert.Equal("Transition { currentState: 0, event: event, nextState: 1 }", transition.ToString());
    }

    private sealed class SilentObserver : BlocObserver;
}
