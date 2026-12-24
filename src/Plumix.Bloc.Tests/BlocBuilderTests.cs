// Ported from flutter_bloc 9.1.1: test/bloc_builder_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Bloc.Tests;

public sealed class BlocBuilderTests : WidgetTest
{
    private readonly List<int> _built = [];

    [Fact]
    public void BuildsTheLatestStateAndEveryNewOne()
    {
        var cubit = new CounterCubit();
        cubit.Increment();
        Tester.PumpWidget(Builder(cubit));
        Act(cubit.Increment);
        Act(cubit.Increment);

        Assert.Equal([1, 2, 3], _built);
    }

    [Fact]
    public void AnotherBlocReplacesTheSubscription()
    {
        var first = new CounterCubit();
        var second = new CounterCubit(100);
        Tester.PumpWidget(Builder(first));
        Tester.PumpWidget(Builder(second));
        Act(first.Increment);
        Act(second.Increment);

        Assert.Equal([0, 100, 101], _built);
    }

    [Fact]
    public void TheSameBlocKeepsTheSubscription()
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(Builder(cubit));
        Tester.PumpWidget(Builder(cubit));
        Act(cubit.Increment);

        Assert.Equal([0, 0, 1], _built);
    }

    [Fact]
    public void TheBlocComesFromTheContextAndFollowsTheProvider()
    {
        var first = new CounterCubit();
        var second = new CounterCubit(100);
        Widget builder = Builder(null);

        Tester.PumpWidget(Provide(first, builder));
        Act(first.Increment);
        Tester.PumpWidget(Provide(second, builder));
        Act(second.Increment);
        Act(first.Increment);

        Assert.Equal([0, 1, 100, 101], _built);
    }

    [Fact]
    public void AGivenBlocCanBeReplacedByTheProvidedOne()
    {
        var given = new CounterCubit(50);
        var provided = new CounterCubit();
        Tester.PumpWidget(Provide(provided, Builder(given)));
        Tester.PumpWidget(Provide(provided, Builder(null)));
        Act(given.Increment);

        // Dart's didUpdateWidget keeps the old bloc when `bloc` becomes null, and so does the port.
        Assert.Equal([50, 50, 51], _built);
    }

    [Fact]
    public void BuildWhen_DecidesFromTheEmittedStates()
    {
        List<(int, int)> calls = [];
        var cubit = new CounterCubit();
        Tester.PumpWidget(Builder(cubit, BuildWhen));
        Act(cubit.Increment);
        Act(cubit.Increment);
        Act(cubit.Increment);
        Assert.Equal([(0, 1), (1, 2), (2, 3)], calls);
        Assert.Equal([0, 2], _built);

        // An update from outside builds the last accepted state, not the latest one.
        Tester.PumpWidget(Builder(cubit, BuildWhen));
        Assert.Equal([0, 2, 2], _built);

        bool BuildWhen(int previous, int current)
        {
            calls.Add((previous, current));
            return current % 2 == 0;
        }
    }

    [DebugPlumixFact]
    public void DebugFillProperties_ShowsTheCallbacks()
    {
        var properties = new DiagnosticPropertiesBuilder();
        Builder(new CounterCubit(), (_, _) => true).DebugFillProperties(properties);
        string[] shown = [.. properties.Properties.Select(property => property.ToString()!)];

        Assert.Contains("has builder", shown);
        Assert.Contains("has buildWhen", shown);
        Assert.Contains(shown, text => text.StartsWith("bloc: ", StringComparison.Ordinal));
    }

    private BlocBuilder<CounterCubit, int> Builder(CounterCubit? cubit, Func<int, int, bool>? buildWhen = null)
        => new(
            bloc: cubit,
            buildWhen: buildWhen,
            builder: (_, state) =>
            {
                _built.Add(state);
                return new Leaf();
            });
}
