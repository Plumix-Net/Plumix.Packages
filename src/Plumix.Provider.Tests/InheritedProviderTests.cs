// Ported from provider 6.1.5: test/null_safe/inherited_provider_test.dart (InheritedProvider)

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Provider.Tests;

public sealed class InheritedProviderTests : IDisposable
{
    private readonly WidgetHarness _tester = new();

    public void Dispose() => _tester.Dispose();

    [Fact]
    public void ReadOutsideOfBuildUpdatesAProxyThatDependsOnAnotherProvider()
    {
        var notifier = new ValueNotifier<int>(42);
        var probe = new Probe();
        _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new ChangeNotifierProvider<ValueNotifier<int>>(value: notifier),
                new ProxyProvider<ValueNotifier<int>, string>((_, source, _) => $"{source.Value}"),
            ],
            child: probe));
        Assert.Equal("42", probe.Context.Read<string>());

        notifier.Value = 21;
        _tester.Pump();
        Assert.Equal("21", probe.Context.Read<string>());
    }

    [Fact]
    public void NewValueIsAvailableInDidChangeDependencies()
    {
        List<string> calls = [];
        Widget Tree(int value) => new InheritedProvider<int>(
            value: value,
            child: new LifecycleWidget(
                didChangeDependencies: context => calls.Add($"change {context.Watch<int>()}"),
                build: context => calls.Add($"build {context.Watch<int>()}")));

        _tester.PumpWidget(Tree(0));
        Assert.Equal(["change 0", "build 0"], calls);

        calls.Clear();
        _tester.PumpWidget(Tree(1));
        Assert.Equal(["change 1", "build 1"], calls);
    }

    [Fact]
    public void BuilderReceivesTheValueAndTheChild()
    {
        var notifier = new ValueNotifier<int>(0);
        var child = new Leaf();
        List<int> builds = [];
        _tester.PumpWidget(new ChangeNotifierProvider<ValueNotifier<int>>(
            value: notifier,
            builder: (context, given) =>
            {
                Assert.Same(child, given);
                builds.Add(context.Watch<ValueNotifier<int>>().Value);
                return given!;
            },
            child: child));
        notifier.Value++;
        _tester.Pump();
        Assert.Equal([0, 1], builds);
    }

    [Fact]
    public void BuilderThatDoesNotListenRebuildsOnlyWithTheProvider()
    {
        var notifier = new ValueNotifier<int>(0);
        int builds = 0;
        Widget Tree() => new ChangeNotifierProvider<ValueNotifier<int>>(
            value: notifier,
            builder: (_, _) =>
            {
                builds++;
                return new Leaf();
            });
        _tester.PumpWidget(Tree());
        notifier.Value++;
        _tester.Pump();
        Assert.Equal(1, builds);

        _tester.PumpWidget(Tree());
        Assert.Equal(2, builds);
    }

    [Fact]
    public void ThrowsWithoutAChildOutsideOfMultiProvider()
    {
        Widget[] providers =
        [
            new InheritedProvider<int>(create: _ => 42),
            new InheritedProvider<int>(value: 42),
            new DeferredInheritedProvider<int, int>(create: _ => 42, (_, _, _, _) => () => { }),
            new DeferredInheritedProvider<int, int>(value: 42, (_, _, _, _) => () => { }),
        ];
        foreach (Widget provider in providers)
        {
            using var tester = new WidgetHarness();
            Exception error = Assert.Throws<InvalidOperationException>(() => tester.PumpWidget(provider));
            Assert.Contains("used outside of MultiProvider must specify a child", error.Message);
        }
    }

    [DebugPlumixFact]
    public void DiagnosticsShowTheValueWithoutLoadingIt()
    {
        var probe = new Probe();
        var key = new LabeledGlobalKey<State>(null);
        _tester.PumpWidget(new InheritedProvider<int>(
            create: _ => 24,
            startListening: (_, _) => () => { },
            child: probe,
            key: key));
        Element element = Assert.IsAssignableFrom<Element>(key.CurrentContext);
        Assert.Contains("value: <not yet loaded>", element.ToString());

        _ = probe.Context.Read<int>();
        Assert.Contains("value: 24, listening to value", element.ToString());
    }

    [DebugPlumixFact]
    public void DiagnosticsShowTheControllerOfADeferredProvider()
    {
        var probe = new Probe();
        var key = new LabeledGlobalKey<State>(null);
        _tester.PumpWidget(new DeferredInheritedProvider<int, int>(
            create: _ => 42,
            startListening: (_, setState, _, _) =>
            {
                setState(24);
                return () => { };
            },
            child: probe,
            key: key));
        Element element = Assert.IsAssignableFrom<Element>(key.CurrentContext);
        Assert.Contains("controller: <not yet loaded>, value: <not yet loaded>", element.ToString());

        _ = probe.Context.Read<int>();
        Assert.Contains("controller: 42, value: 24", element.ToString());
    }

    [Fact]
    public void ValueStartsListeningOnFirstReadAndStopsWhenReplaced()
    {
        var log = new ListeningLog<int>();
        Widget Tree(int value, string name, Widget child) => new InheritedProvider<int>(
            value: value,
            startListening: log.Start(name),
            child: child);

        _tester.PumpWidget(Tree(42, "1", new Leaf()));
        Assert.Empty(log.Calls);
        _tester.PumpWidget(Tree(42, "1", new Reader<int>().Widget));
        _tester.PumpWidget(Tree(42, "1", new Reader<int>().Widget));
        Assert.Equal(["start1 42"], log.Calls);

        _tester.PumpWidget(Tree(24, "2", new Reader<int>().Widget));
        Assert.Equal(["start1 42", "stop1", "start2 24"], log.Calls);

        _tester.PumpWidget(new Leaf());
        Assert.Equal(["start1 42", "stop1", "start2 24", "stop2"], log.Calls);
    }

    [Fact]
    public void StopListeningIsNotCalledTwiceWhenNobodyReadsTheNewValue()
    {
        var log = new ListeningLog<int>();
        _tester.PumpWidget(new InheritedProvider<int>(
            value: 42,
            startListening: log.Start("1"),
            child: new Reader<int>().Widget));
        _tester.PumpWidget(new InheritedProvider<int>(value: 24, startListening: log.Start("2"), child: new Leaf()));
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["start1 42", "stop1"], log.Calls);

        log.Calls.Clear();
        _tester.PumpWidget(new InheritedProvider<int>(
            update: (_, _) => 42,
            startListening: log.Start("1"),
            child: new Reader<int>().Widget));
        _tester.PumpWidget(new InheritedProvider<int>(
            update: (_, _) => 24,
            startListening: log.Start("2"),
            child: new Leaf()));
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["start1 42", "stop1"], log.Calls);
    }

    [Fact]
    public void ReplacingAValueRebuildsReadersOnlyWhenItDiffers()
    {
        var reader = new Reader<int>();
        foreach (int value in new[] { 42, 42, 43 })
        {
            _tester.PumpWidget(new InheritedProvider<int>(value: value, child: reader.Widget));
        }

        Assert.Equal([42, 43], reader.Values);
    }

    [Fact]
    public void UpdateShouldNotifyDecidesForValues()
    {
        var reader = new Reader<int>();
        List<(int, int)> calls = [];
        bool answer = false;
        void PumpValue(int value) => _tester.PumpWidget(new InheritedProvider<int>(
            value: value,
            updateShouldNotify: (previous, current) =>
            {
                calls.Add((previous, current));
                return answer;
            },
            child: reader.Widget));

        PumpValue(42);
        PumpValue(43);
        answer = true;
        PumpValue(44);
        Assert.Equal([(42, 43), (43, 44)], calls);
        Assert.Equal([42, 44], reader.Values);
    }

    [Fact]
    public void HasValueDoesNotCreateTheValue()
    {
        var log = new ListeningLog<int>();
        var probe = new Probe();
        _tester.PumpWidget(new InheritedProvider<int>(create: _ => 42, startListening: log.Start(), child: probe));
        IInheritedContext<int>? scope = null;
        probe.Context.VisitAncestorElements(ancestor =>
        {
            scope = ancestor as IInheritedContext<int>;
            return scope is null;
        });
        Assert.False(scope!.HasValue);
        Assert.Empty(log.Calls);
        Assert.Equal(42, scope.Value);
        Assert.True(scope.HasValue);
        Assert.Same(scope, log.Context);
    }

    [Fact]
    public void UpdateRunsAgainWhenOnlyADependencyChanged()
    {
        List<string?> previous = [];
        var reader = new Reader<string>();
        var provider = new ProxyProvider0<string>(
            create: _ => "",
            update: (context, last) =>
            {
                previous.Add(last);
                return $"{context.Watch<int>()}";
            },
            child: reader.Widget);
        _tester.PumpWidget(new Provider<int>(value: 0, child: provider));
        _tester.PumpWidget(new Provider<int>(value: 1, child: provider));
        Assert.Equal(["", "0"], previous);
        Assert.Equal(["0", "1"], reader.Values);
    }

    [Fact]
    public void NotifyingDependentsDoesNotRunUpdate()
    {
        var notifier = new ValueNotifier<int>(0);
        int updates = 0;
        var reader = new Reader<ValueNotifier<int>>();
        Widget Tree() => new ChangeNotifierProxyProvider0<ValueNotifier<int>>(
            create: _ => notifier,
            update: (_, previous) =>
            {
                updates++;
                return previous!;
            },
            child: reader.Widget);
        _tester.PumpWidget(Tree());
        notifier.Value++;
        _tester.Pump();
        Assert.Equal(1, updates);
        Assert.Equal(2, reader.Values.Count);

        _tester.PumpWidget(Tree());
        Assert.Equal(2, updates);
    }

    [Fact]
    public void NotifyingWhileStartingToListenIsIgnored()
    {
        Func<IInheritedContext<int>, int, Action> start = (context, _) =>
        {
            context.MarkNeedsNotifyDependents();
            return () => { };
        };
        var reader = new Reader<int>();
        _tester.PumpWidget(new InheritedProvider<int>(value: 42, startListening: start, child: reader.Widget));
        Assert.False(_tester.HasScheduledBuild);
        _tester.PumpWidget(new Leaf());
        _tester.PumpWidget(new InheritedProvider<int>(
            update: (_, _) => 24,
            startListening: start,
            child: reader.Widget));
        Assert.Equal([42, 24], reader.Values);
    }

    [Fact]
    public void ReadingItsOwnTypeMeansTheProviderAbove()
    {
        var reader = new Reader<string>();
        Widget Tree(string root) => new InheritedProvider<string>(
            value: root,
            child: new InheritedProvider<string>(
                update: (context, _) => context.Watch<string>() + "!",
                child: reader.Widget));
        _tester.PumpWidget(Tree("root"));
        _tester.PumpWidget(Tree("new"));
        Assert.Equal(["root!", "new!"], reader.Values);
    }

    [Fact]
    public void ChecksEveryNewValue()
    {
        List<int> checkedValues = [];
        var reader = new Reader<int>();
        Widget Tree(int value) => new InheritedProvider<int>(
            create: _ => 0,
            update: (_, _) => value,
            debugCheckInvalidValueType: checkedValues.Add,
            child: reader.Widget);
        _tester.PumpWidget(Tree(1));
        Assert.Equal([0, 1], checkedValues);
        _tester.PumpWidget(Tree(1));
        Assert.Equal([0, 1], checkedValues);
        _tester.PumpWidget(Tree(2));
        Assert.Equal([0, 1, 2], checkedValues);
    }

    [Fact]
    public void StopsListeningBeforeDisposing()
    {
        var log = new ListeningLog<int>();
        _tester.PumpWidget(new InheritedProvider<int>(
            update: (_, _) => 42,
            startListening: log.Start(),
            dispose: (context, value) =>
            {
                Assert.Same(log.Context, context);
                log.Calls.Add($"dispose {value}");
            },
            child: new Reader<int>().Widget));
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["start 42", "stop", "dispose 42"], log.Calls);
    }

    [Fact]
    public void ListensAgainWhenUpdateReturnsANewValue()
    {
        var log = new ListeningLog<int>();
        Widget Tree(int value) => new InheritedProvider<int>(
            update: (_, _) => value,
            startListening: log.Start($"{value}"),
            child: new Reader<int>().Widget);
        _tester.PumpWidget(Tree(1));
        _tester.PumpWidget(Tree(2));
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["start1 1", "stop1", "start2 2", "stop2"], log.Calls);
    }

    [Fact]
    public void ListeningInCreateIsAnError()
    {
        FlutterError error = Assert.Throws<FlutterError>(() => _tester.PumpWidget(new InheritedProvider<int>(
            value: 42,
            child: new InheritedProvider<double>(
                create: context => context.Watch<int>(),
                child: new Reader<double>().Widget))));
        Assert.Contains("life-cycle that will never be called again", error.Message);
    }

    [Fact]
    public void ListeningInCreateOfADeferredProviderIsAnError()
        => Assert.Throws<FlutterError>(() => _tester.PumpWidget(new InheritedProvider<string>(
            value: "hello",
            child: new DeferredInheritedProvider<int, int>(
                create: context => context.Watch<string>().Length,
                startListening: (_, setState, _, _) =>
                {
                    setState(0);
                    return () => { };
                },
                child: new Reader<int>().Widget))));

    [Fact]
    public void UpdateRunsOnEveryRebuildOnceTheValueWasRead()
    {
        List<int> previous = [];
        var reader = new Reader<int>();
        Widget Tree(Widget child) => new InheritedProvider<int>(
            create: _ => 42,
            update: (_, last) =>
            {
                previous.Add(last);
                return last * 2;
            },
            child: child);
        _tester.PumpWidget(Tree(new Leaf()));
        Assert.Empty(previous);
        _tester.PumpWidget(Tree(reader.Widget));
        _tester.PumpWidget(Tree(reader.Widget));
        Assert.Equal([42, 84], previous);
        Assert.Equal([84, 168], reader.Values);
    }

    [Fact]
    public void UpdateShouldNotifyDecidesForUpdatedValues()
    {
        List<(int, int)> calls = [];
        bool answer = true;
        var reader = new Reader<int>();
        void PumpValue(int value) => _tester.PumpWidget(new InheritedProvider<int>(
            update: (_, _) => value,
            updateShouldNotify: (previous, current) =>
            {
                calls.Add((previous, current));
                return answer;
            },
            child: reader.Widget));
        PumpValue(42);
        Assert.Empty(calls);
        PumpValue(42);
        answer = false;
        PumpValue(43);
        Assert.Equal([(42, 42), (42, 43)], calls);
        Assert.Equal([42, 42], reader.Values);
    }

    [Fact]
    public void ANullableValueMayGoFromNullToSomething()
    {
        var reader = new Reader<int?>();
        foreach (int value in new[] { 42, 42, 43 })
        {
            _tester.PumpWidget(new InheritedProvider<int?>(
                create: _ => null,
                update: (_, _) => value,
                child: reader.Widget));
        }

        Assert.Equal([42, 43], reader.Values);
    }

    [Fact]
    public void DisposesOnUnmountOnlyWhatWasRead()
    {
        List<int> disposed = [];
        var probe = new Probe();
        Widget Tree() => new InheritedProvider<int>(
            update: (_, _) => 42,
            dispose: (_, value) => disposed.Add(value),
            child: probe);
        _tester.PumpWidget(Tree());
        _tester.PumpWidget(new Leaf());
        Assert.Empty(disposed);

        _tester.PumpWidget(Tree());
        _ = probe.Context.Read<int>();
        _tester.PumpWidget(new Leaf());
        Assert.Equal([42], disposed);
    }

    [Fact]
    public void AReplacedValueIsDisposedByTheWidgetThatProvidedIt()
    {
        List<string> disposed = [];
        var probe = new Probe();
        void PumpValue(string name, int value) => _tester.PumpWidget(new InheritedProvider<int>(
            update: (_, _) => value,
            dispose: (_, old) => disposed.Add($"{name} {old}"),
            child: probe));
        PumpValue("a", 42);
        Assert.Equal(42, probe.Context.Read<int>());
        PumpValue("b", 42);
        Assert.Empty(disposed);
        PumpValue("c", 24);
        Assert.Equal(["b 42"], disposed);
    }

    [Fact]
    public void RequiresCreateOrUpdate()
        => Assert.Throws<ArgumentException>(() => new InheritedProvider<int>(child: new Leaf()));

    [Fact]
    public void CreatesTheValueOnceAndLazily()
    {
        int creations = 0;
        var probe = new Probe();
        Widget Tree() => new InheritedProvider<int>(create: _ => ++creations, child: probe);
        _tester.PumpWidget(Tree());
        Assert.Equal(0, creations);
        Assert.Equal(1, probe.Context.Read<int>());
        _tester.PumpWidget(Tree());
        Assert.Equal(1, probe.Context.Read<int>());
    }

    [Fact]
    public void MarkNeedsNotifyDependentsRebuildsTheReadersOnce()
    {
        var log = new ListeningLog<int>();
        var reader = new Reader<int>();
        _tester.PumpWidget(new InheritedProvider<int>(
            update: (_, _) => 24,
            startListening: log.Start(),
            child: reader.Widget));
        log.Context!.MarkNeedsNotifyDependents();
        _tester.Pump();
        Assert.Equal(2, reader.Values.Count);
        _tester.Pump();
        Assert.Equal(2, reader.Values.Count);
    }

    [Fact]
    public void ChangingTheConstructorIsAnError()
    {
        _tester.PumpWidget(new InheritedProvider<int>(update: (_, _) => 42, child: new Leaf()));
        Exception error = Assert.Throws<InvalidOperationException>(
            () => _tester.PumpWidget(new InheritedProvider<int>(value: 42, child: new Leaf())));
        Assert.Contains("using a different constructor", error.Message);
    }

    [Fact]
    public void LazinessCanBeDisabled()
    {
        var log = new ListeningLog<int>();
        _tester.PumpWidget(new InheritedProvider<int>(
            create: _ => 42,
            startListening: log.Start("1"),
            lazy: false,
            child: new Leaf(),
            key: new UniqueKey()));
        _tester.PumpWidget(new InheritedProvider<int>(
            value: 24,
            startListening: log.Start("2"),
            lazy: false,
            child: new Leaf(),
            key: new UniqueKey()));
        Assert.Contains("start1 42", log.Calls);
        Assert.Contains("start2 24", log.Calls);
    }

    [Fact]
    public void AFailedCreateIsRememberedAndExplained()
    {
        var probe = new Probe();
        int attempts = 0;
        var failure = new FormatException("oops");
        _tester.PumpWidget(new Provider<string>(
            create: _ =>
            {
                attempts++;
                throw failure;
            },
            child: probe));
        Assert.Same(failure, Assert.Throws<FormatException>(() => probe.Context.Read<string>()));
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => probe.Context.Read<string>());
        Assert.StartsWith(
            "Tried to read a provider that threw during the creation of its value.\n"
            + "The exception occurred during the creation of type System.String.",
            error.Message);
        Assert.Same(failure, error.InnerException);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public void AFailedUpdateReachesTheReader()
        => Assert.Throws<FormatException>(() => _tester.PumpWidget(new InheritedProvider<string>(
            create: _ => "",
            update: (_, _) => throw new FormatException(),
            child: new Reader<string>().Widget)));

    [Fact]
    public void CanBeSubclassed()
    {
        var probe = new Probe();
        _tester.PumpWidget(new SubclassProvider(_ => 42, probe));
        Assert.Equal(42, probe.Context.Read<int>());
    }

    private sealed class SubclassProvider(Func<BuildContext, int> create, Widget child)
        : InheritedProvider<int>(create: create, child: child);
}
