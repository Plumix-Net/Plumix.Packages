// Ported from provider 6.1.5: test/null_safe/{provider,multi_provider,builder,reassemble}_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Provider.Tests;

public sealed class ProviderTests : IDisposable
{
    private readonly WidgetHarness _tester = new();

    public void Dispose() => _tester.Dispose();

    [Fact]
    public void OfListensUnlessToldNotTo()
    {
        var listening = new Probe(context => Provider<int>.Of(context));
        var reading = new Probe(context => Provider<int>.Of(context, listen: false), listening);
        _tester.PumpWidget(new Provider<int>(value: 42, child: reading));
        _tester.PumpWidget(new Provider<int>(value: 24, child: reading));
        Assert.Equal((1, 2), (reading.Builds, listening.Builds));
    }

    [Fact]
    public void OnlyTheProviderThatChangedRebuildsItsReaders()
    {
        double second = 0;
        var probe = new Probe(context =>
        {
            context.Watch<int>();
            second = context.Read<double>();
        });
        void Pump(double a, int b) => _tester.PumpWidget(
            new Provider<double>(value: a, child: new Provider<int>(value: b, child: probe)));
        Pump(24, 42);
        Pump(24, 42);
        Assert.Equal((24, 1), (second, probe.Builds));
        Pump(24, 43);
        Assert.Equal(2, probe.Builds);
        Pump(20, 43);
        Assert.Equal(2, probe.Builds);
    }

    [Fact]
    public void AMissingProviderIsNamed()
    {
        var error = Assert.Throws<ProviderNotFoundException>(
            () => _tester.PumpWidget(new Probe(context => context.Watch<string>())));
        Assert.Equal((typeof(string), typeof(Probe)), (error.ValueType, error.WidgetType));
        Assert.Contains("Provider<String> above this Probe Widget", error.Message);
        _tester.PumpWidget(new Probe(context =>
        {
            Assert.Null(context.WatchOrNull<string>());
            Assert.Null(context.ReadOrNull<string>());
            Assert.Null(Provider<string>.MaybeOf(context));
        }));
    }

    [Fact]
    public void SubtypesAreDistinctProviders()
    {
        string? seen = null;
        _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<object>(value: 21),
                new Provider<int>(value: 42),
                new Provider<string>(create: context => $"{context.Read<object>()}"),
            ],
            child: new Probe(context => seen = context.Watch<string>())));
        Assert.Equal("21", seen);
    }

    [Fact]
    public void AnIntAndANullableIntAreDistinctProviders()
        => _tester.PumpWidget(new Provider<int?>(value: null, child: new Probe(context =>
        {
            Assert.Null(context.Watch<int?>());
            Assert.Throws<ProviderNotFoundException>(() => context.Read<int>());
        })));

    [Fact]
    public void RejectsListenablesAndStreamsUnlessTheCheckIsOff()
    {
        Assert.Throws<FlutterError>(() => new Provider<ValueNotifier<int>>(value: new ValueNotifier<int>(0)));
        Assert.Throws<FlutterError>(() => new Provider<Subject<int>>(value: new Subject<int>()));
        Assert.Throws<FlutterError>(() => _tester.PumpWidget(new Provider<ValueNotifier<int>>(
            create: _ => new ValueNotifier<int>(0),
            child: new Reader<ValueNotifier<int>>().Widget)));
        Assert.Throws<FlutterError>(() => _tester.PumpWidget(new ProxyProvider0<Subject<int>>(
            update: (_, _) => new Subject<int>(),
            child: new Reader<Subject<int>>().Widget)));

        Action<Type, object?>? previous = Provider.DebugCheckInvalidValueType;
        Provider.DebugCheckInvalidValueType = null;
        try
        {
            _tester.PumpWidget(new Provider<Subject<int>>(value: new Subject<int>(), child: new Leaf()));
        }
        finally
        {
            Provider.DebugCheckInvalidValueType = previous;
        }
    }

    [Fact]
    public void ReassembleReachesOnlyValuesThatWereCreated()
    {
        var handler = new Handler();
        Element Root(Widget child)
        {
            var key = new LabeledGlobalKey<State>(null);
            _tester.PumpWidget(new Provider<Handler>(create: _ => handler, child: child, key: key));
            return Assert.IsAssignableFrom<Element>(key.CurrentContext);
        }

        Root(new Leaf()).Reassemble();
        Assert.Equal(0, handler.Calls);
        Root(new Reader<Handler>().Widget).Reassemble();
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public void ProvidersInAListSeeOnlyThoseBeforeThem()
    {
        LabeledGlobalKey<State>[] keys = [new(null), new(null), new(null)];
        var child = new Probe();
        _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<int>(value: 42, key: keys[0]),
                new Provider<string>(value: "foo", key: keys[1]),
                new Provider<double>(value: 44, key: keys[2]),
            ],
            child: child));

        (int, string?, double) Visible(BuildContext? context)
            => (context!.ReadOrNull<int>(), context!.ReadOrNull<string>(), context!.ReadOrNull<double>());

        Assert.Equal((0, null, 0), Visible(keys[0].CurrentContext));
        Assert.Equal((42, null, 0), Visible(keys[1].CurrentContext));
        Assert.Equal((42, "foo", 0), Visible(keys[2].CurrentContext));
        Assert.Equal((42, "foo", 44), Visible(child.Context));
    }

    [Fact]
    public void AListIgnoresTheChildrenOfItsProviders()
    {
        var ignored = new Probe();
        var shown = new Probe();
        _tester.PumpWidget(new MultiProvider(
            providers: [new Provider<int>(value: 42, child: ignored)],
            child: shown));
        Assert.Equal((0, 1), (ignored.Builds, shown.Builds));
    }

    [Fact]
    public void AListBuilderCanReadEveryProvider()
    {
        string? seen = null;
        var child = new Leaf();
        _tester.PumpWidget(new MultiProvider(
            providers: [new Provider<int>(value: 1), new Provider<string>(value: "a")],
            builder: (context, given) =>
            {
                Assert.Same(child, given);
                seen = $"{context.Watch<int>()}{context.Watch<string>()}";
                return given!;
            },
            child: child));
        Assert.Equal("1a", seen);
    }

    [Fact]
    public void AListMixesProvidersWithOtherSingleChildWidgets()
    {
        List<string> calls = [];
        var child = new Probe(context => calls.Add($"child {context.Watch<string>()}"));
        void Pump(string text) => _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<int>(value: 1),
                new SingleChildBuilder((context, next) =>
                {
                    calls.Add($"builder {context.Read<int>()}");
                    return next!;
                }),
                new Provider<string>(value: text),
                new StatefulPass(),
                new MultiProvider(providers: [new Provider<double>(value: 2)]),
            ],
            child: child));
        Pump("a");
        Assert.Equal(["builder 1", "child a"], calls);
        Assert.Equal(2, child.Context.Read<double>());

        // The change is below widgets that did not change themselves.
        calls.Clear();
        Pump("b");
        Assert.Equal("child b", calls[^1]);
        Assert.Single(calls, static call => call.StartsWith("child", StringComparison.Ordinal));
    }

    [Fact]
    public void AListPassesANewChildThroughUnchangedProviders()
    {
        ISingleChildWidget[] providers =
        [
            new SingleChildBuilder((_, next) => next!),
            new StatefulPass(),
            new SingleChildBuilder((_, next) => next!),
        ];
        var first = new Probe();
        var second = new Probe();
        _tester.PumpWidget(new MultiProvider(providers, first));
        _tester.PumpWidget(new MultiProvider(providers, second));
        Assert.Equal((1, 1), (first.Builds, second.Builds));
    }

    [Fact]
    public void AListCanBeLong()
    {
        var child = new Probe(context => context.Watch<int>());
        _tester.PumpWidget(new MultiProvider(
            providers: [.. Enumerable.Range(0, 300).Select(static i => new Provider<int>(value: i))],
            child: child));
        Assert.Equal(299, child.Context.Read<int>());
        Assert.Throws<ArgumentException>(() => new MultiProvider(providers: [], child: child));
    }

    private sealed class Handler : IReassembleHandler
    {
        public int Calls { get; private set; }

        public void Reassemble() => Calls++;
    }

    private sealed class StatefulPass : SingleChildStatefulWidget
    {
        public override State CreateState() => new PassState();

        private sealed class PassState : SingleChildState<StatefulPass>
        {
            public override Widget BuildWithChild(BuildContext context, Widget? child) => child!;
        }
    }
}
