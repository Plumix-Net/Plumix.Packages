// Ported from provider 6.1.5: test/null_safe/context_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Provider.Tests;

public sealed class BuildContextTests : IDisposable
{
    private readonly WidgetHarness _tester = new();

    public void Dispose() => _tester.Dispose();

    [Fact]
    public void WatchFollowsANotifier()
    {
        var notifier = new ValueNotifier<int>(0);
        List<int> seen = [];
        _tester.PumpWidget(new ChangeNotifierProvider<ValueNotifier<int>>(
            value: notifier,
            child: new Probe(context => seen.Add(context.Watch<ValueNotifier<int>>().Value))));
        notifier.Value++;
        _tester.Pump();
        Assert.Equal([0, 1], seen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AWidgetWithoutAProviderRebuildsWhenAGlobalKeyMovesItBelowOne(bool select)
    {
        List<int?> seen = [];
        var widget = new Probe(
            context => seen.Add(select
                ? context.SelectOrNull((ValueNotifier<int>? n) => n?.Value)
                : context.WatchOrNull<ValueNotifier<int>>()?.Value),
            key: new LabeledGlobalKey<State>(null));
        _tester.PumpWidget(widget);
        var notifier = new ValueNotifier<int>(0);
        _tester.PumpWidget(new ChangeNotifierProvider<ValueNotifier<int>>(value: notifier, child: widget));
        notifier.Value++;
        _tester.Pump();
        Assert.Equal([null, 0, 1], seen);
    }

    [Fact]
    public void NullIsAnErrorUnlessAskedFor()
    {
        Widget Tree(Action<BuildContext> read) => new ChangeNotifierProvider<ValueNotifier<int>?>(
            value: null,
            child: new Probe(read));
        Assert.Throws<ProviderNullException>(
            () => _tester.PumpWidget(Tree(context => context.Watch<ValueNotifier<int>>())));
        Assert.Throws<ProviderNullException>(
            () => _tester.PumpWidget(Tree(context => context.Select((ValueNotifier<int> n) => n.Value))));
        _tester.PumpWidget(Tree(context => Assert.Null(context.WatchOrNull<ValueNotifier<int>>())));
    }

    [Fact]
    public void SelectThrowsWhenTheNewValueIsNull()
    {
        var child = new Probe(context => context.Select((ValueNotifier<int> n) => n.Value));
        _tester.PumpWidget(new ChangeNotifierProvider<ValueNotifier<int>?>(
            value: new ValueNotifier<int>(0),
            child: child));
        Assert.Throws<ProviderNullException>(
            () => _tester.PumpWidget(new ChangeNotifierProvider<ValueNotifier<int>?>(value: null, child: child)));
    }

    [Fact]
    public void SelectRebuildsOnlyWhenTheSelectedPartChanges()
    {
        var notifier = new ValueNotifier<bool[]>([false, false, false]);
        int[] builds = new int[3];
        bool[] seen = new bool[3];
        Widget? child = null;
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            child = new Probe(
                context =>
                {
                    builds[index]++;
                    seen[index] = context.Select((ValueNotifier<bool[]> n) => n.Value[index]);
                },
                child);
        }

        _tester.PumpWidget(new ChangeNotifierProvider<ValueNotifier<bool[]>>(value: notifier, child: child));
        Assert.Equal([1, 1, 1], builds);

        void Set(bool a, bool b, bool c)
        {
            notifier.Value = [a, b, c];
            _tester.Pump();
            Assert.Equal([a, b, c], seen);
        }

        Set(false, true, false);
        Assert.Equal([1, 2, 1], builds);
        Set(false, false, false);
        Assert.Equal([1, 3, 1], builds);
        Set(true, false, false);
        Assert.Equal([2, 3, 1], builds);
        Set(true, false, false);
        Assert.Equal([2, 3, 1], builds);
    }

    [Fact]
    public void SeveralSelectorsOnOneProviderAllCount()
    {
        var probe = new Probe(context =>
        {
            context.Select((int value) => value % 2 == 0);
            context.Select((int value) => value < 0);
        });
        int[] expected = [1, 1, 2, 2, 3, 4];
        int[] values = [0, 2, -2, -4, -3, -2];
        for (int i = 0; i < values.Length; i++)
        {
            _tester.PumpWidget(new Provider<int>(value: values[i], child: probe));
            Assert.Equal(expected[i], probe.Builds);
        }
    }

    [Fact]
    public void SelectorsOnTwoProvidersAreIndependent()
    {
        var probe = new Probe(context =>
        {
            context.Select((int value) => value);
            context.Select((string value) => value);
        });
        void Pump(int number, string text) => _tester.PumpWidget(new MultiProvider(
            providers: [new Provider<int>(value: number), new Provider<string>(value: text)],
            child: probe));
        Pump(0, "a");
        Pump(0, "a");
        Assert.Equal(1, probe.Builds);
        Pump(1, "a");
        Assert.Equal(2, probe.Builds);
        Pump(1, "b");
        Assert.Equal(3, probe.Builds);
    }

    [Fact]
    public void WatchingEverythingWinsOverSelecting()
    {
        var probe = new Probe(context =>
        {
            context.Select((int _) => 0);
            context.Watch<int>();
            context.Select((int _) => 0);
        });
        _tester.PumpWidget(new Provider<int>(value: 0, child: probe));
        _tester.PumpWidget(new Provider<int>(value: 1, child: probe));
        Assert.Equal(2, probe.Builds);
    }

    [Fact]
    public void SelectLoadsAProviderThatDependsOnOthers()
    {
        string? seen = null;
        _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<int>(create: _ => 42),
                new ProxyProvider<int, string>(
                    create: context => $"{context.Read<int>()}",
                    update: (context, _, _) => $"{context.Watch<int>() * 2}"),
            ],
            child: new Probe(context => seen = context.Select((string value) => value))));
        Assert.Equal("84", seen);
    }

    [Fact]
    public void OldSelectorsAreForgottenWhenTheWidgetRebuildsAlone()
    {
        var notifier = new Notifier();
        int calls = 0;
        var probe = new Probe(context => context.Select((Notifier n) =>
        {
            calls++;
            return n;
        }));
        _tester.PumpWidget(new ChangeNotifierProvider<Notifier>(value: notifier, child: probe));
        ((Element)probe.Context).MarkNeedsBuild();
        _tester.Pump();
        Assert.Equal(2, probe.Builds);

        calls = 0;
        notifier.Notify();
        _tester.Pump();
        Assert.Equal(1, calls);
        Assert.Equal(2, probe.Builds);
    }

    [Fact]
    public void SelectorsOfARemovedWidgetAreNotCalled()
    {
        int calls = 0;
        _tester.PumpWidget(new Provider<int>(value: 0, child: new Probe(context => context.Select((int value) =>
        {
            calls++;
            return value;
        }))));
        _tester.PumpWidget(new Provider<int>(value: 42, child: new Leaf()));
        calls = 0;
        _tester.PumpWidget(new Provider<int>(value: 84, child: new Leaf()));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void SelectThrowsWithoutAProvider()
        => Assert.Throws<ProviderNotFoundException>(
            () => _tester.PumpWidget(new Probe(context => context.Select((int value) => value))));

    [Theory]
    [InlineData("read", true)]
    [InlineData("watch", true)]
    [InlineData("select", true)]
    [InlineData("read", false)]
    [InlineData("watch", false)]
    [InlineData("select", false)]
    public void ReadingProvidersInsideASelectorIsAnError(string kind, bool duringBuild)
    {
        bool shouldCall = duringBuild;
        var probe = new Probe(context => context.Select((int _) =>
        {
            if (shouldCall)
            {
                _ = kind switch
                {
                    "read" => context.Read<int>(),
                    "watch" => context.Watch<int>(),
                    _ => context.Select((int inner) => inner),
                };
            }

            return 0;
        }));
        void Pump(int value) => _tester.PumpWidget(new Provider<int>(value: value, child: probe));
        if (duringBuild)
        {
            Assert.Throws<InvalidOperationException>(() => Pump(42));
        }
        else
        {
            Pump(42);
            shouldCall = true;
            Assert.Throws<InvalidOperationException>(() => Pump(21));
        }

        // The flag that detects this must not stay set.
        shouldCall = false;
        Assert.Equal(1, ReadElsewhere());
    }

    [Fact]
    public void ReadWorksInTheLifecycleOfAState()
    {
        int fromInit = 0;
        int fromDependencies = 0;
        _tester.PumpWidget(new Provider<int>(
            value: 42,
            child: new LifecycleWidget(
                initState: context => fromInit = context.Read<int>(),
                didChangeDependencies: context => fromDependencies = context.Read<int>())));
        Assert.Equal((42, 42), (fromInit, fromDependencies));
    }

    [DebugPlumixFact]
    public void ListeningOutsideOfBuildIsAnError()
    {
        var probe = new Probe();
        _tester.PumpWidget(new Provider<int>(value: 42, child: probe));
        Assert.Throws<InvalidOperationException>(() => probe.Context.Watch<int>());
        Assert.Throws<InvalidOperationException>(() => probe.Context.Select((int value) => value));
        Assert.Equal(42, probe.Context.Read<int>());

        Assert.Throws<InvalidOperationException>(() => _tester.PumpWidget(new Provider<int>(
            value: 42,
            child: new LifecycleWidget(didChangeDependencies: context => context.Select((int value) => value)))));
    }

    [Fact]
    public void SelectComparesCollectionsByTheirItems()
    {
        CheckDeepComparison<Dictionary<int, int>>(
            [],
            new Dictionary<int, int> { [0] = 0, [1] = 1 },
            new Dictionary<int, int> { [1] = 1, [0] = 0 });
        CheckDeepComparison<List<int>>([], [0, 1], [0, 1]);
        CheckDeepComparison<IEnumerable<int>>([], Enumerable.Range(0, 2), [0, 1]);
        CheckDeepComparison<HashSet<int>>([], [0, 1], [1, 0]);
        CheckDeepComparison<List<List<int>>>([], [[0], [1]], [[0], [1]]);
    }

    private static void CheckDeepComparison<T>(T empty, T filled, T equalToFilled)
    {
        using var tester = new WidgetHarness();
        var probe = new Probe(context => context.Select((T value) => value));
        foreach ((T value, int builds) in new[] { (empty, 1), (filled, 2), (equalToFilled, 2), (empty, 3) })
        {
            tester.PumpWidget(new Provider<T>(value: value, child: probe));
            Assert.Equal(builds, probe.Builds);
        }
    }

    private static int ReadElsewhere()
    {
        using var tester = new WidgetHarness();
        var probe = new Probe();
        tester.PumpWidget(new Provider<int>(value: 1, child: probe));
        return probe.Context.Read<int>();
    }

    private sealed class Notifier : ChangeNotifier
    {
        public void Notify() => NotifyListeners();
    }
}
