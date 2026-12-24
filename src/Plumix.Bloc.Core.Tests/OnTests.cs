// Dart parity source: pub.dev/packages/bloc 9.2.1 test/bloc_on_test.dart

using Xunit;

namespace Plumix.Bloc.Core.Tests;

public sealed class OnTests : BlocTest
{
    [Fact]
    public void On_ThrowsWhenTheTypeAlreadyHasAHandler()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new DuplicateHandlerBloc());

        Assert.Equal(
            "On<TestEvent> was called multiple times. There should only be a single event handler per event type.",
            error.Message);
    }

    [Fact]
    public void Add_ThrowsWithoutAHandler()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new MissingHandlerBloc().Add(new TestEventA()));

        Assert.Equal(
            "Add(TestEventA) was called without a registered event handler.\n"
            + "Make sure to register a handler via On<TestEventA>((@event, emit) => {...})",
            error.Message);
        Assert.Empty(Observer.Errors);
    }

    [Fact]
    public void Add_CallsEveryHandlerThatAcceptsTheEvent() => TestLoop.Run(async () =>
    {
        var bloc = new TestBloc();

        Assert.Equal(["A", "Event"], await AddAsync(new TestEventA()));
        Assert.Equal(["A", "AA", "Event"], await AddAsync(new TestEventAA()));
        Assert.Equal(["B", "Event"], await AddAsync(new TestEventB()));
        Assert.Equal(["B", "BA", "Event"], await AddAsync(new TestEventBA()));
        await bloc.CloseAsync();

        async Task<List<string>> AddAsync(TestEvent @event)
        {
            bloc.Calls.Clear();
            bloc.Add(@event);
            await TestLoop.Tick();
            return [.. bloc.Calls.Order(StringComparer.Ordinal)];
        }
    });

    private record TestEvent;

    private record TestEventA : TestEvent;

    private sealed record TestEventAA : TestEventA;

    private record TestEventB : TestEvent;

    private sealed record TestEventBA : TestEventB;

    private sealed class TestBloc : Bloc<TestEvent, int>
    {
        public TestBloc() : base(0)
        {
            On<TestEventA>((_, _) => Calls.Add("A"));
            On<TestEventB>((_, _) => Calls.Add("B"));
            On<TestEventAA>((_, _) => Calls.Add("AA"));
            On<TestEventBA>((_, _) => Calls.Add("BA"));
            On<TestEvent>((_, _) => Calls.Add("Event"));
        }

        public List<string> Calls { get; } = [];
    }

    private sealed class DuplicateHandlerBloc : Bloc<TestEvent, int>
    {
        public DuplicateHandlerBloc() : base(0)
        {
            On<TestEvent>((_, _) => { });
            On<TestEvent>((_, _) => { });
        }
    }

    private sealed class MissingHandlerBloc() : Bloc<TestEvent, int>(0);
}
