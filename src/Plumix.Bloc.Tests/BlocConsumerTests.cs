// Ported from flutter_bloc 9.1.1: test/bloc_consumer_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Bloc.Tests;

public sealed class BlocConsumerTests : WidgetTest
{
    private readonly List<int> _built = [];
    private readonly List<int> _heard = [];

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BuildsAndListens(bool isGiven)
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(isGiven ? Consumer(cubit) : Provide(cubit, Consumer(null)));
        Act(cubit.Increment);
        Act(cubit.Increment);

        Assert.Equal([0, 1, 2], _built);
        Assert.Equal([1, 2], _heard);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FollowsAnotherBloc(bool isGiven)
    {
        var first = new CounterCubit();
        var second = new CounterCubit(100);
        Widget fromContext = Consumer(null);

        Tester.PumpWidget(isGiven ? Consumer(first) : Provide(first, fromContext));
        Act(first.Increment);
        Tester.PumpWidget(isGiven ? Consumer(second) : Provide(second, fromContext));
        Act(second.Increment);
        Act(first.Increment);

        Assert.Equal([0, 1, 100, 101], _built);
        Assert.Equal([1, 101], _heard);
    }

    [Fact]
    public void BuildWhenAndListenWhen_AreIndependent()
    {
        List<(int, int)> buildWhen = [];
        List<(int, int)> listenWhen = [];
        var cubit = new CounterCubit();
        Tester.PumpWidget(Consumer(
            cubit,
            (previous, current) =>
            {
                buildWhen.Add((previous, current));
                return current % 2 == 0;
            },
            (previous, current) =>
            {
                listenWhen.Add((previous, current));
                return current % 3 == 0;
            }));
        Act(cubit.Increment);
        Act(cubit.Increment);
        Act(cubit.Increment);

        Assert.Equal([0, 2], _built);
        Assert.Equal([3], _heard);
        Assert.Equal([(0, 1), (1, 2), (2, 3)], buildWhen);
        Assert.Equal(buildWhen, listenWhen);
    }

    [DebugPlumixFact]
    public void DebugFillProperties_ShowsTheCallbacks()
    {
        var properties = new DiagnosticPropertiesBuilder();
        Consumer(new CounterCubit(), (_, _) => true, (_, _) => true).DebugFillProperties(properties);
        string[] shown = [.. properties.Properties.Select(property => property.ToString()!)];

        Assert.Equal(
            ["has builder", "has listener", "has buildWhen", "has listenWhen"],
            shown.Where(text => text.StartsWith("has ", StringComparison.Ordinal)));
    }

    private BlocConsumer<CounterCubit, int> Consumer(
        CounterCubit? cubit,
        Func<int, int, bool>? buildWhen = null,
        Func<int, int, bool>? listenWhen = null)
        => new(
            bloc: cubit,
            buildWhen: buildWhen,
            listenWhen: listenWhen,
            listener: (_, state) => _heard.Add(state),
            builder: (_, state) =>
            {
                _built.Add(state);
                return new Leaf();
            });
}
