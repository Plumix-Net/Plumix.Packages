// Ported from flutter_bloc 9.1.1: test/bloc_listener_test.dart, test/multi_bloc_listener_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Bloc.Tests;

public sealed class BlocListenerTests : WidgetTest
{
    private readonly List<int> _states = [];

    [Fact]
    public void AChildIsRequired()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Tester.PumpWidget(
            new BlocListener<CounterCubit, int>(bloc: new CounterCubit(), listener: (_, _) => { })));

        Assert.Equal(
            "BlocListener<CounterCubit, Int32> used outside of MultiBlocListener must specify a child",
            error.Message);
    }

    [Fact]
    public void TheListenerIsCalledForEveryNewStateWithoutARebuild()
    {
        var cubit = new CounterCubit();
        var child = new Probe();
        Tester.PumpWidget(Listener(cubit, child: child));
        Assert.Empty(_states);

        cubit.Increment();
        cubit.Increment();
        cubit.Increment();
        Assert.Empty(_states);
        EventLoop.FlushMicrotasks();

        Assert.Equal([1, 2, 3], _states);
        Assert.False(Tester.HasScheduledBuild);
        Assert.Equal(1, child.Builds);
    }

    [Fact]
    public void AnotherBlocReplacesTheSubscription()
    {
        var first = new CounterCubit();
        var second = new CounterCubit(100);
        Tester.PumpWidget(Listener(first));
        Act(first.Increment);
        Tester.PumpWidget(Listener(second));
        Act(first.Increment);
        Act(second.Increment);

        Assert.Equal([1, 101], _states);
    }

    [Fact]
    public void TheSameBlocKeepsTheSubscription()
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(Listener(cubit));
        Act(cubit.Increment);
        Tester.PumpWidget(Listener(cubit));
        Act(cubit.Increment);

        Assert.Equal([1, 2], _states);
    }

    [Fact]
    public void TheBlocComesFromTheContextAndFollowsTheProvider()
    {
        var first = new CounterCubit();
        var second = new CounterCubit(100);
        Widget listener = Listener(null);

        Tester.PumpWidget(Provide(first, listener));
        Act(first.Increment);
        Tester.PumpWidget(Provide(second, listener));
        Act(first.Increment);
        Act(second.Increment);

        Assert.Equal([1, 101], _states);
    }

    [Fact]
    public void ListenWhen_ReceivesThePreviousEmittedState()
    {
        List<(int, int)> calls = [];
        var cubit = new CounterCubit();
        Tester.PumpWidget(Listener(cubit, (previous, current) =>
        {
            calls.Add((previous, current));
            return current % 3 == 0;
        }));

        Act(cubit.Increment);
        Act(cubit.Increment);
        Act(cubit.Increment);

        Assert.Equal([(0, 1), (1, 2), (2, 3)], calls);
        Assert.Equal([3], _states);
    }

    [Fact]
    public void AnUnmountedListenerIsNotCalled()
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(Listener(cubit));
        Tester.PumpWidget(new Leaf());
        Act(cubit.Increment);

        Assert.Empty(_states);
    }

    [Fact]
    public void MultiBlocListener_CallsEveryListener()
    {
        var counter = new CounterCubit();
        var name = new NameCubit();
        List<string> log = [];
        Tester.PumpWidget(new MultiBlocListener(
            listeners:
            [
                new BlocListener<CounterCubit, int>(bloc: counter, listener: (_, state) => log.Add($"{state}")),
                new BlocListener<NameCubit, string>(bloc: name, listener: (_, state) => log.Add(state)),
            ],
            child: new Leaf()));

        Act(counter.Increment);
        Act(() => name.Rename("b"));
        Act(counter.Increment);

        Assert.Equal(["1", "b", "2"], log);
    }

    [DebugPlumixFact]
    public void DebugFillProperties_ShowsTheCallbacks()
    {
        var properties = new DiagnosticPropertiesBuilder();
        Listener(new CounterCubit(), (_, _) => true).DebugFillProperties(properties);
        string[] shown = [.. properties.Properties.Select(property => property.ToString()!)];

        Assert.Contains("has listener", shown);
        Assert.Contains("has listenWhen", shown);
        Assert.Contains(shown, text => text.StartsWith("bloc: ", StringComparison.Ordinal));
    }

    private BlocListener<CounterCubit, int> Listener(
        CounterCubit? cubit,
        Func<int, int, bool>? listenWhen = null,
        Widget? child = null)
        => new(
            bloc: cubit,
            listener: (_, state) => _states.Add(state),
            listenWhen: listenWhen,
            child: child ?? new Leaf());
}
