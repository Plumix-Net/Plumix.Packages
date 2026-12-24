// Ported from provider 6.1.5: test/null_safe/{listenable_provider,change_notifier_provider,value_listenable,
// listenable_proxy_provider}_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Provider.Tests;

public sealed class ListenableProviderTests : IDisposable
{
    private readonly WidgetHarness _tester = new();

    public void Dispose() => _tester.Dispose();

    [Fact]
    public void FollowsTheListenableItWasGiven()
    {
        var first = new Recorder();
        var second = new Recorder();
        var probe = new Probe(context => context.Watch<Recorder>());
        void Pump(Recorder value) => _tester.PumpWidget(new ListenableProvider<Recorder>(value: value, child: probe));
        Pump(first);
        Pump(first);
        Assert.Equal((1, 1), (first.Listeners, probe.Builds));
        first.Notify();
        _tester.Pump();
        Assert.Equal(2, probe.Builds);

        Pump(second);
        Assert.Equal((0, 1, 3), (first.Listeners, second.Listeners, probe.Builds));
        _tester.PumpWidget(new Leaf());
        Assert.Equal((0, false), (second.Listeners, second.IsDisposed));
    }

    [Fact]
    public void AcceptsNull()
    {
        var probe = new Probe();
        _tester.PumpWidget(new ListenableProvider<ChangeNotifier?>(value: null, child: probe));
        Assert.Null(probe.Context.ReadOrNull<ChangeNotifier>());
        _tester.PumpWidget(new Leaf());
        _tester.PumpWidget(new ChangeNotifierProvider<ChangeNotifier?>(create: _ => null, child: probe));
        Assert.Null(probe.Context.ReadOrNull<ChangeNotifier>());
    }

    [Fact]
    public void ACreatedListenableIsReleasedAndThenDisposed()
    {
        var listenable = new Recorder();
        int listenersAtDispose = -1;
        _tester.PumpWidget(new ListenableProvider<Recorder>(
            create: _ => listenable,
            dispose: (_, value) => listenersAtDispose = value.Listeners,
            child: new Reader<Recorder>().Widget));
        Assert.Equal(1, listenable.Listeners);
        _tester.PumpWidget(new Leaf());
        Assert.Equal(0, listenersAtDispose);
    }

    [Fact]
    public void AChangeNotifierIsDisposedOnlyByTheProviderThatCreatedIt()
    {
        var created = new Recorder();
        var given = new Recorder();
        _tester.PumpWidget(new ChangeNotifierProvider<Recorder>(
            create: _ => created,
            child: new Reader<Recorder>().Widget));
        _tester.PumpWidget(new Leaf());
        _tester.PumpWidget(new ChangeNotifierProvider<Recorder>(
            value: given,
            child: new Reader<Recorder>().Widget));
        _tester.PumpWidget(new Leaf());
        Assert.Equal((true, false), (created.IsDisposed, given.IsDisposed));
    }

    [Fact]
    public void ValueListenableProviderExposesTheValue()
    {
        var listenable = new ValueNotifier<int>(0);
        var reader = new Reader<int>();
        List<(int, int)> comparisons = [];
        void Pump() => _tester.PumpWidget(new ValueListenableProvider<int>(
            listenable,
            updateShouldNotify: (previous, current) =>
            {
                comparisons.Add((previous, current));
                return previous != current;
            },
            child: reader.Widget));
        Pump();
        Assert.Empty(comparisons);
        listenable.Value++;
        _tester.Pump();
        Assert.Equal([(0, 1)], comparisons);
        Pump();
        Assert.Equal([0, 1], reader.Values);
    }

    [DebugPlumixFact]
    public void ValueListenableProviderShowsItsValue()
    {
        var listenable = new ValueNotifier<int>(1);
        var properties = new DiagnosticPropertiesBuilder();
        new ValueListenableProvider<int>(listenable).DebugFillProperties(properties);
        Assert.Contains(properties.Properties, static node => node.ToString() == "value: 1");
    }

    [Fact]
    public void AListenableProxyFollowsTheListenable()
    {
        var notifier = new ValueNotifier<int>(0);
        var probe = new Probe(context => context.Watch<ValueNotifier<int>>());
        _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<int>(value: 0),
                new ListenableProxyProvider<int, ValueNotifier<int>>(
                    create: _ => notifier,
                    update: (_, _, value) => value!),
            ],
            child: probe));
        notifier.Value++;
        _tester.Pump();
        Assert.Equal(2, probe.Builds);
    }

    [Fact]
    public void AListenableProxyDisposesOfWhatItReplaces()
    {
        List<string> disposed = [];
        var first = new Recorder();
        var second = new Recorder();
        var reader = new Reader<Recorder>();
        void Pump(int count, Recorder value, string name) => _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<int>(value: count),
                new ListenableProxyProvider<int, Recorder>(
                    update: (_, _, _) => value,
                    dispose: (_, old) => disposed.Add($"{name} {(old == first ? 1 : 2)}")),
            ],
            child: reader.Widget));
        Pump(0, first, "a");
        Pump(1, second, "b");
        Assert.Equal(["a 1"], disposed);
        Assert.Equal([first, second], reader.Values);
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["a 1", "b 2"], disposed);
    }

    [Fact]
    public void AChangeNotifierProxyKeepsItsNotifierInSync()
    {
        var notifier = new Recorder();
        List<string> synced = [];
        void Pump(int value) => _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<int>(value: value),
                new ChangeNotifierProxyProvider<int, Recorder>(
                    create: _ => notifier,
                    update: (_, number, previous) =>
                    {
                        synced.Add($"{number}");
                        return previous!;
                    }),
            ],
            child: new Reader<Recorder>().Widget));
        Pump(1);
        Pump(2);
        Assert.Equal(["1", "2"], synced);
        Assert.Equal((1, false), (notifier.Listeners, notifier.IsDisposed));
        _tester.PumpWidget(new Leaf());
        Assert.True(notifier.IsDisposed);
    }

    private sealed class Recorder : ChangeNotifier
    {
        public int Listeners { get; private set; }

        public bool IsDisposed { get; private set; }

        public void Notify() => NotifyListeners();

        public override void AddListener(Action listener)
        {
            Listeners++;
            base.AddListener(listener);
        }

        public override void RemoveListener(Action listener)
        {
            Listeners--;
            base.RemoveListener(listener);
        }

        public override void Dispose()
        {
            IsDisposed = true;
            base.Dispose();
        }
    }
}
