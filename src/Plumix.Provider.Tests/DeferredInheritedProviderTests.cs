// Ported from provider 6.1.5: test/null_safe/inherited_provider_test.dart (DeferredInheritedProvider)

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Provider.Tests;

public sealed class DeferredInheritedProviderTests : IDisposable
{
    private readonly WidgetHarness _tester = new();
    private readonly List<string> _calls = [];

    public void Dispose() => _tester.Dispose();

    private DeferredStartListening<ValueNotifier<int>, int> Start(string name) => (_, setState, controller, value) =>
    {
        _calls.Add($"start{name} {value}");
        setState(controller.Value);
        return () => _calls.Add($"stop{name}");
    };

    [Fact]
    public void ListensOnceAndLazily()
    {
        var probe = new Probe();
        var controller = new ValueNotifier<int>(5);
        Widget Tree() => new DeferredInheritedProvider<ValueNotifier<int>, int>(
            value: controller,
            startListening: Start(""),
            child: probe);
        _tester.PumpWidget(Tree());
        Assert.Empty(_calls);
        Assert.Equal(5, probe.Context.Read<int>());
        Assert.Equal(5, probe.Context.Read<int>());
        _tester.PumpWidget(Tree());
        Assert.Equal(["start 0"], _calls);
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["start 0", "stop"], _calls);
    }

    [Fact]
    public void ListensAgainWhenTheControllerChanges()
    {
        var reader = new Reader<int>();
        _tester.PumpWidget(new DeferredInheritedProvider<ValueNotifier<int>, int>(
            value: new ValueNotifier<int>(7),
            startListening: Start("1"),
            child: reader.Widget));
        _tester.PumpWidget(new DeferredInheritedProvider<ValueNotifier<int>, int>(
            value: new ValueNotifier<int>(8),
            startListening: Start("2"),
            child: reader.Widget));
        Assert.Equal(["start1 0", "stop1", "start2 7"], _calls);
        Assert.Equal([7, 8], reader.Values);
        _tester.PumpWidget(new Leaf());
        Assert.Equal("stop2", _calls[^1]);
    }

    [Fact]
    public void AnInitializedValueSurvivesAControllerThatSetsNothing()
    {
        var reader = new Reader<int>();
        _tester.PumpWidget(new DeferredInheritedProvider<ValueNotifier<int>, int>(
            value: new ValueNotifier<int>(7),
            startListening: Start(""),
            child: reader.Widget));
        _tester.PumpWidget(new DeferredInheritedProvider<ValueNotifier<int>, int>(
            value: new ValueNotifier<int>(8),
            startListening: (_, _, _, _) => () => { },
            child: reader.Widget));
        Assert.Equal(7, reader.Last);
    }

    [Fact]
    public void StartListeningMustSetAValue()
        => Assert.Throws<InvalidOperationException>(() => _tester.PumpWidget(
            new DeferredInheritedProvider<int, int>(
                value: 0,
                startListening: (_, _, _, _) => () => { },
                child: new Reader<int>().Widget)));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SetStateRebuildsReadersWhenTheValueChanges(bool customComparison)
    {
        Action<int> setState = _ => { };
        List<(int, int)> comparisons = [];
        var reader = new Reader<int>();
        _tester.PumpWidget(new DeferredInheritedProvider<int, int>(
            value: 0,
            startListening: (_, set, _, _) =>
            {
                setState = set;
                set(0);
                return () => { };
            },
            updateShouldNotify: customComparison
                ? (previous, current) =>
                {
                    comparisons.Add((previous, current));
                    return previous != current;
                }
                : null,
            child: reader.Widget));
        foreach (int value in new[] { 0, 1, 1 })
        {
            setState(value);
            _tester.Pump();
        }

        Assert.Equal([0, 1], reader.Values);
        Assert.Equal(customComparison ? [(0, 0), (0, 1), (1, 1)] : [], comparisons);
    }

    [Fact]
    public void CreatesLazilyAndDisposesAfterListening()
    {
        var probe = new Probe();
        Widget Tree() => new DeferredInheritedProvider<ValueNotifier<int>, int>(
            create: _ =>
            {
                _calls.Add("create");
                return new ValueNotifier<int>(1);
            },
            startListening: Start(""),
            dispose: (_, _) => _calls.Add("dispose"),
            child: probe);
        _tester.PumpWidget(Tree());
        _tester.PumpWidget(new Leaf());
        Assert.Empty(_calls);

        _tester.PumpWidget(Tree());
        Assert.Equal(1, probe.Context.Read<int>());
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["create", "start 0", "stop", "dispose"], _calls);
    }

    [Fact]
    public void LazinessCanBeDisabled()
    {
        _tester.PumpWidget(new DeferredInheritedProvider<ValueNotifier<int>, int>(
            create: _ => new ValueNotifier<int>(1),
            startListening: Start("1"),
            lazy: false,
            child: new Leaf(),
            key: new UniqueKey()));
        _tester.PumpWidget(new DeferredInheritedProvider<ValueNotifier<int>, int>(
            value: new ValueNotifier<int>(1),
            startListening: Start("2"),
            lazy: false,
            child: new Leaf(),
            key: new UniqueKey()));
        Assert.Contains("start1 0", _calls);
        Assert.Contains("start2 0", _calls);
    }
}
