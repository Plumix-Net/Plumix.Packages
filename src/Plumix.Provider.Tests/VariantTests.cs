// Ported from provider 6.1.5: test/null_safe/{consumer,selector,proxy_provider}_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Provider.Tests;

public sealed class VariantTests : IDisposable
{
    private readonly WidgetHarness _tester = new();

    public void Dispose() => _tester.Dispose();

    private void PumpBelowSix(Widget child, params ReadOnlySpan<ISingleChildWidget> then)
        => _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<A>(value: new A("a")),
                new Provider<B>(value: new B("b")),
                new Provider<C>(value: new C("c")),
                new Provider<D>(value: new D("d")),
                new Provider<E>(value: new E("e")),
                new Provider<F>(value: new F("f")),
                .. then,
            ],
            child: child));

    [Fact]
    public void ConsumersPassEveryValueAndTheChild()
    {
        List<string> seen = [];
        var child = new Leaf();
        Widget Add(Widget? given, params ReadOnlySpan<object> values)
        {
            Assert.Same(child, given);
            seen.Add(string.Concat(values));
            return given!;
        }

        PumpBelowSix(new Consumer<A>((_, a, given) => Add(given, a), child));
        PumpBelowSix(new Consumer2<A, B>((_, a, b, given) => Add(given, a, b), child));
        PumpBelowSix(new Consumer3<A, B, C>((_, a, b, c, given) => Add(given, a, b, c), child));
        PumpBelowSix(new Consumer4<A, B, C, D>((_, a, b, c, d, given) => Add(given, a, b, c, d), child));
        PumpBelowSix(new Consumer5<A, B, C, D, E>((_, a, b, c, d, e, given) => Add(given, a, b, c, d, e), child));
        PumpBelowSix(new Consumer6<A, B, C, D, E, F>(
            (_, a, b, c, d, e, f, given) => Add(given, a, b, c, d, e, f),
            child));

        Assert.Equal(["a", "ab", "abc", "abcd", "abcde", "abcdef"], seen);
    }

    [Fact]
    public void ConsumersWorkInsideAList()
    {
        string? seen = null;
        PumpBelowSix(new Leaf(), new Consumer<A>((_, a, child) =>
        {
            seen = $"{a}";
            return child!;
        }));
        Assert.Equal("a", seen);
    }

    [Fact]
    public void SelectorsPassEveryValue()
    {
        List<string> seen = [];
        Widget Add(BuildContext context, string value, Widget? child)
        {
            seen.Add(value);
            return new Leaf();
        }

        PumpBelowSix(new Selector<A, string>(
            Add,
            (_, a) => $"{a}"));
        PumpBelowSix(new Selector2<A, B, string>(
            Add,
            (_, a, b) => $"{a}{b}"));
        PumpBelowSix(new Selector3<A, B, C, string>(
            Add,
            (_, a, b, c) => $"{a}{b}{c}"));
        PumpBelowSix(new Selector4<A, B, C, D, string>(
            Add,
            (_, a, b, c, d) => $"{a}{b}{c}{d}"));
        PumpBelowSix(new Selector5<A, B, C, D, E, string>(
            Add,
            (_, a, b, c, d, e) => $"{a}{b}{c}{d}{e}"));
        PumpBelowSix(new Selector6<A, B, C, D, E, F, string>(
            Add,
            (_, a, b, c, d, e, f) => $"{a}{b}{c}{d}{e}{f}"));

        Assert.Equal(["a", "ab", "abc", "abcd", "abcde", "abcdef"], seen);
    }

    [Fact]
    public void ProxyProvidersPassEveryValueAndThePreviousOne()
    {
        List<string> seen = [];
        PumpBelowSix(new Reader<string>().Widget, new ProxyProvider<A, string>(
            create: _ => "0",
            update: (_, a, previous) =>
            {
                seen.Add($"{a}{previous}");
                return "";
            },
            key: new UniqueKey()));
        PumpBelowSix(new Reader<string>().Widget, new ProxyProvider2<A, B, string>(
            create: _ => "0",
            update: (_, a, b, previous) =>
            {
                seen.Add($"{a}{b}{previous}");
                return "";
            },
            key: new UniqueKey()));
        PumpBelowSix(new Reader<string>().Widget, new ProxyProvider3<A, B, C, string>(
            create: _ => "0",
            update: (_, a, b, c, previous) =>
            {
                seen.Add($"{a}{b}{c}{previous}");
                return "";
            },
            key: new UniqueKey()));
        PumpBelowSix(new Reader<string>().Widget, new ProxyProvider4<A, B, C, D, string>(
            create: _ => "0",
            update: (_, a, b, c, d, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{previous}");
                return "";
            },
            key: new UniqueKey()));
        PumpBelowSix(new Reader<string>().Widget, new ProxyProvider5<A, B, C, D, E, string>(
            create: _ => "0",
            update: (_, a, b, c, d, e, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{e}{previous}");
                return "";
            },
            key: new UniqueKey()));
        PumpBelowSix(new Reader<string>().Widget, new ProxyProvider6<A, B, C, D, E, F, string>(
            create: _ => "0",
            update: (_, a, b, c, d, e, f, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{e}{f}{previous}");
                return "";
            },
            key: new UniqueKey()));
        Assert.Equal(["a0", "ab0", "abc0", "abcd0", "abcde0", "abcdef0"], seen);
    }

    [Fact]
    public void ListenableProxyProvidersPassEveryValueAndThePreviousOne()
    {
        List<string> seen = [];
        var reader = new Reader<Result>();
        PumpBelowSix(reader.Widget, new ListenableProxyProvider<A, Result>(
            create: _ => new Result("0"),
            update: (_, a, previous) =>
            {
                seen.Add($"{a}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ListenableProxyProvider2<A, B, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, previous) =>
            {
                seen.Add($"{a}{b}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ListenableProxyProvider3<A, B, C, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, previous) =>
            {
                seen.Add($"{a}{b}{c}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ListenableProxyProvider4<A, B, C, D, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, d, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ListenableProxyProvider5<A, B, C, D, E, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, d, e, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{e}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ListenableProxyProvider6<A, B, C, D, E, F, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, d, e, f, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{e}{f}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        Assert.Equal(["a0", "ab0", "abc0", "abcd0", "abcde0", "abcdef0"], seen);
    }

    [Fact]
    public void ChangeNotifierProxyProvidersPassEveryValueAndThePreviousOne()
    {
        List<string> seen = [];
        var reader = new Reader<Result>();
        PumpBelowSix(reader.Widget, new ChangeNotifierProxyProvider<A, Result>(
            create: _ => new Result("0"),
            update: (_, a, previous) =>
            {
                seen.Add($"{a}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ChangeNotifierProxyProvider2<A, B, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, previous) =>
            {
                seen.Add($"{a}{b}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ChangeNotifierProxyProvider3<A, B, C, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, previous) =>
            {
                seen.Add($"{a}{b}{c}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ChangeNotifierProxyProvider4<A, B, C, D, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, d, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ChangeNotifierProxyProvider5<A, B, C, D, E, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, d, e, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{e}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        PumpBelowSix(reader.Widget, new ChangeNotifierProxyProvider6<A, B, C, D, E, F, Result>(
            create: _ => new Result("0"),
            update: (_, a, b, c, d, e, f, previous) =>
            {
                seen.Add($"{a}{b}{c}{d}{e}{f}{previous}");
                return previous!;
            },
            key: new UniqueKey()));
        Assert.Equal(["a0", "ab0", "abc0", "abcd0", "abcde0", "abcdef0"], seen);
    }

    [Fact]
    public void AProxyRebuildsItsReadersWhenItsValueChanges()
    {
        List<string> disposed = [];
        var reader = new Reader<string>();
        void Pump(string value) => _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<A>(value: new A(value)),
                new ProxyProvider<A, string>(
                    update: (_, a, _) => $"{a}",
                    dispose: (_, old) => disposed.Add(old)),
            ],
            child: reader.Widget));
        Pump("a");
        Pump("a");
        Pump("b");
        Assert.Equal(["a", "b"], reader.Values);
        Assert.Equal(["a"], disposed);
        _tester.PumpWidget(new Leaf());
        Assert.Equal(["a", "b"], disposed);
    }

    [Fact]
    public void AProxyPassesUpdateShouldNotifyOn()
    {
        List<(string, string)> comparisons = [];
        var reader = new Reader<string>();
        void Pump() => _tester.PumpWidget(new MultiProvider(
            providers:
            [
                new Provider<A>(value: new A("a"), updateShouldNotify: (_, _) => true),
                new ProxyProvider<A, string>(
                    update: (_, a, _) => $"{a}",
                    updateShouldNotify: (previous, current) =>
                    {
                        comparisons.Add((previous, current));
                        return false;
                    }),
            ],
            child: reader.Widget));
        Pump();
        Pump();
        Assert.Equal([("a", "a")], comparisons);
        Assert.Single(reader.Values);
    }

    [Fact]
    public void ASelectorRebuildsOnlyForADifferentValue()
    {
        int[] value = [];
        List<int[]> built = [];
        var key = new LabeledGlobalKey<State>(null);
        _tester.PumpWidget(new Selector0<int[]>(
            (_, selected, _) =>
            {
                built.Add(selected);
                return new Leaf();
            },
            _ => value,
            key: key));
        foreach (int[] next in new int[][] { [1, 2], [1, 2], [3] })
        {
            value = next;
            Assert.IsAssignableFrom<Element>(key.CurrentContext).MarkNeedsBuild();
            _tester.Pump();
        }

        Assert.Equal([[], [1, 2], [3]], built);
    }

    [Fact]
    public void ASelectorAsksShouldRebuild()
    {
        int value = 0;
        bool answer = true;
        List<int> built = [];
        List<(int, int)> asked = [];
        var key = new LabeledGlobalKey<State>(null);
        _tester.PumpWidget(new Selector0<int>(
            (_, selected, _) =>
            {
                built.Add(selected);
                return new Leaf();
            },
            _ => value,
            shouldRebuild: (previous, next) =>
            {
                asked.Add((previous, next));
                return answer;
            },
            key: key));
        void Select(int next)
        {
            value = next;
            Assert.IsAssignableFrom<Element>(key.CurrentContext).MarkNeedsBuild();
            _tester.Pump();
        }

        Select(1);
        answer = false;
        Select(2);
        Assert.Equal([(0, 1), (1, 2)], asked);
        Assert.Equal([0, 1], built);
    }

    [Fact]
    public void ASelectorBuildsAnewWhenItsWidgetChanges()
    {
        List<string> built = [];
        foreach (string name in new[] { "foo", "bar" })
        {
            _tester.PumpWidget(new Selector0<int>(
                (_, _, _) =>
                {
                    built.Add(name);
                    return new Leaf();
                },
                _ => 42));
        }

        Assert.Equal(["foo", "bar"], built);
    }

    [Fact]
    public void ASelectorBuilderMayWatchOnItsOwn()
    {
        List<int> built = [];
        var selector = new Selector0<int>(
            (context, _, _) =>
            {
                built.Add(context.Watch<int>());
                return new Leaf();
            },
            _ => 0);
        _tester.PumpWidget(new Provider<int>(value: 1, child: selector));
        _tester.PumpWidget(new Provider<int>(value: 2, child: selector));
        Assert.Equal([1, 2], built);
    }

    [Fact]
    public void ASelectorPassesTheChildOfTheList()
    {
        var child = new Probe();
        PumpBelowSix(child, new Selector<A, string>((_, _, given) => given!, (_, a) => $"{a}"));
        Assert.Equal(1, child.Builds);
    }

    private sealed class Result(string text) : ChangeNotifier
    {
        public override string ToString() => text;
    }

    private abstract record Letter(string Text)
    {
        public sealed override string ToString() => Text;
    }

    private sealed record A(string Text) : Letter(Text);

    private sealed record B(string Text) : Letter(Text);

    private sealed record C(string Text) : Letter(Text);

    private sealed record D(string Text) : Letter(Text);

    private sealed record E(string Text) : Letter(Text);

    private sealed record F(string Text) : Letter(Text);
}
