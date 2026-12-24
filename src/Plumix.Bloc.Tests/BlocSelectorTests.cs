// Ported from flutter_bloc 9.1.1: test/bloc_selector_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Bloc.Tests;

public sealed class BlocSelectorTests : WidgetTest
{
    private readonly List<bool> _built = [];

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BuildsOnlyWhenTheSelectedPartChanges(bool isGiven)
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(isGiven ? Selector(cubit) : Provide(cubit, Selector(null)));
        Act(cubit.Increment);
        Act(cubit.Increment);
        Act(cubit.Increment);

        Assert.Equal([true, false, true, false], _built);
    }

    [Fact]
    public void AnUnchangedPartDoesNotBuild()
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(Selector(cubit, static state => state > 1));
        Act(cubit.Increment);
        Assert.Equal([false], _built);
        Act(cubit.Increment);
        Act(cubit.Increment);

        Assert.Equal([false, true], _built);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FollowsAnotherBloc(bool isGiven)
    {
        var first = new CounterCubit();
        var second = new CounterCubit(1);
        Widget fromContext = Selector(null);

        Tester.PumpWidget(isGiven ? Selector(first) : Provide(first, fromContext));
        Tester.PumpWidget(isGiven ? Selector(second) : Provide(second, fromContext));
        Act(second.Increment);
        Act(first.Increment);

        Assert.Equal([true, false, true], _built);
    }

    [Fact]
    public void AnotherSelectorIsUsedAtOnce()
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(Selector(cubit, static state => state == 0));
        Tester.PumpWidget(Selector(cubit, static state => state != 0));

        Assert.Equal([true, false], _built);
    }

    [DebugPlumixFact]
    public void DebugFillProperties_ShowsTheCallbacks()
    {
        var properties = new DiagnosticPropertiesBuilder();
        Selector(new CounterCubit()).DebugFillProperties(properties);
        string[] shown = [.. properties.Properties.Select(property => property.ToString()!)];

        Assert.Contains("has builder", shown);
        Assert.Contains("has selector", shown);
    }

    private BlocSelector<CounterCubit, int, bool> Selector(CounterCubit? cubit, Func<int, bool>? selector = null)
        => new(
            bloc: cubit,
            selector: selector ?? (static state => state % 2 == 0),
            builder: (_, isEven) =>
            {
                _built.Add(isEven);
                return new Leaf();
            });
}
