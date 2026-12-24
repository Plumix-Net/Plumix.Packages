// Ported from flutter_bloc 9.1.1: test/bloc_provider_test.dart, test/multi_bloc_provider_test.dart

using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Provider;
using Plumix.Widgets;
using Xunit;

namespace Plumix.Bloc.Tests;

public sealed class BlocProviderTests : WidgetTest
{
    [Fact]
    public void AChildIsRequired()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => Tester.PumpWidget(new BlocProvider<CounterCubit>(create: _ => new CounterCubit())));
        Assert.Equal(
            "BlocProvider<CounterCubit> used outside of MultiBlocProvider must specify a child",
            error.Message);
        Assert.Throws<InvalidOperationException>(
            () => Tester.PumpWidget(new BlocProvider<CounterCubit>(value: new CounterCubit())));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Lazy_DecidesWhenTheBlocIsCreated(bool lazy)
    {
        bool isCreated = false;
        Tester.PumpWidget(new BlocProvider<CounterCubit>(
            create: _ =>
            {
                isCreated = true;
                return new CounterCubit();
            },
            lazy: lazy,
            child: new Leaf()));

        Assert.Equal(!lazy, isCreated);
        Assert.True(new BlocProvider<CounterCubit>(create: _ => new CounterCubit()).Lazy);
        Assert.True(new BlocProvider<CounterCubit>(value: new CounterCubit()).Lazy);
    }

    [Fact]
    public void Of_And_Read_ReturnTheBloc()
    {
        CounterCubit? of = null;
        CounterCubit? read = null;
        Tester.PumpWidget(new BlocProvider<CounterCubit>(
            create: _ => new CounterCubit(),
            child: new Probe(context =>
            {
                of = BlocProvider<CounterCubit>.Of(context);
                read = context.Read<CounterCubit>();
            })));

        Assert.NotNull(of);
        Assert.Same(of, read);
    }

    [Fact]
    public void Of_DoesNotRebuildOnStates()
    {
        var cubit = new CounterCubit();
        var probe = new Probe(context => BlocProvider<CounterCubit>.Of(context));
        Tester.PumpWidget(Provide(cubit, probe));

        Act(cubit.Increment);

        Assert.Equal(1, probe.Builds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ListeningReaders_RebuildOnStatesAndOnAnotherBloc(bool watch)
    {
        List<int> states = [];
        var probe = new Probe(context => states.Add(watch
            ? context.Watch<CounterCubit>().State
            : BlocProvider<CounterCubit>.Of(context, listen: true).State));
        var first = new CounterCubit();
        var second = new CounterCubit(100);

        Tester.PumpWidget(Provide(first, probe));
        Act(first.Increment);
        Tester.PumpWidget(Provide(second, probe));
        Act(second.Increment);
        Act(first.Increment);

        Assert.Equal([0, 1, 100, 101], states);
    }

    [Fact]
    public void Select_RebuildsOnlyWhenTheSelectedValueChanges()
    {
        List<bool> selected = [];
        var cubit = new CounterCubit();
        Tester.PumpWidget(Provide(
            cubit,
            new Probe(context => selected.Add(context.Select((CounterCubit c) => c.State >= 2)))));

        Act(cubit.Increment);
        Assert.Equal([false], selected);
        Act(cubit.Increment);
        Act(cubit.Increment);

        Assert.Equal([false, true], selected);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheCreatedBlocIsClosedIfItWasLoaded(bool isRead)
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(new BlocProvider<CounterCubit>(
            create: _ => cubit,
            child: new Probe(context =>
            {
                if (isRead)
                {
                    context.Read<CounterCubit>();
                }
            })));
        Assert.False(cubit.IsClosed);

        Tester.PumpWidget(new Leaf());

        Assert.Equal(isRead, cubit.IsClosed);
    }

    [Fact]
    public void AGivenBlocIsNotClosed()
    {
        var cubit = new CounterCubit();
        Tester.PumpWidget(Provide(cubit, new Probe(context => context.Watch<CounterCubit>())));
        Tester.PumpWidget(new Leaf());

        Assert.False(cubit.IsClosed);
        cubit.Increment();
        EventLoop.FlushMicrotasks();
        Assert.False(Tester.HasScheduledBuild);
    }

    [Fact]
    public void Of_ThrowsAFlutterErrorWithoutAProvider()
    {
        var error = Assert.Throws<FlutterError>(
            () => Tester.PumpWidget(new Probe(context => BlocProvider<CounterCubit>.Of(context))));

        Assert.StartsWith(
            "BlocProvider.Of() called with a context that does not contain a CounterCubit.",
            error.Message);
    }

    [DebugPlumixFact]
    public void Of_NamesTheContextInTheError()
    {
        var error = Assert.Throws<FlutterError>(
            () => Tester.PumpWidget(new Probe(context => BlocProvider<CounterCubit>.Of(context))));

        Assert.Contains("passed to BlocProvider<CounterCubit>.Of().", error.Message);
        Assert.Contains("The context used was: Probe", error.Message);
    }

    [Fact]
    public void Of_DoesNotHideAnErrorOfCreate()
    {
        Assert.Throws<FormatException>(() => Pump(_ => throw new FormatException("oops")));

        // Another provider is missing, not the one asked for.
        var error = Assert.Throws<ProviderNotFoundException>(
            () => Pump(context => new CounterCubit(context.Read<string>().Length)));
        Assert.Equal(typeof(string), error.ValueType);

        void Pump(Func<BuildContext, CounterCubit> create) => Tester.PumpWidget(new BlocProvider<CounterCubit>(
            create: create,
            child: new Probe(context => BlocProvider<CounterCubit>.Of(context)),
            key: new UniqueKey()));
    }

    [Fact]
    public void MultiBlocProvider_ProvidesAndClosesEveryBloc()
    {
        var counter = new CounterCubit();
        var name = new NameCubit();
        var unread = new CounterCubit();
        List<string> seen = [];
        Tester.PumpWidget(new MultiBlocProvider(
            providers:
            [
                new BlocProvider<Cubit<int>>(create: _ => unread),
                new BlocProvider<CounterCubit>(create: _ => counter),
                new BlocProvider<NameCubit>(create: _ => name),
            ],
            child: new Probe(context
                => seen.Add($"{context.Watch<CounterCubit>().State}{context.Watch<NameCubit>().State}"))));

        Act(counter.Increment);
        Act(() => name.Rename("b"));
        Tester.PumpWidget(new Leaf());

        Assert.Equal(["0a", "1a", "1b"], seen);
        Assert.True(counter.IsClosed);
        Assert.True(name.IsClosed);
        Assert.False(unread.IsClosed);
    }

    [Fact]
    public void MultiBlocProvider_DoesNotCloseGivenBlocs()
    {
        var counter = new CounterCubit();
        Tester.PumpWidget(new MultiBlocProvider(
            providers: [new BlocProvider<CounterCubit>(value: counter)],
            child: new Probe(context => context.Watch<CounterCubit>())));
        Tester.PumpWidget(new Leaf());

        Assert.False(counter.IsClosed);
    }

    [DebugPlumixFact]
    public void DebugFillProperties_ShowsLazy()
    {
        var properties = new DiagnosticPropertiesBuilder();
        new BlocProvider<CounterCubit>(create: _ => new CounterCubit(), child: new Leaf())
            .DebugFillProperties(properties);

        Assert.Contains("lazy: true", properties.Properties.Select(property => property.ToString()));
    }
}
