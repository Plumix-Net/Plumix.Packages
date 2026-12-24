// Dart parity source: pub.dev/packages/bloc 9.2.1 test/bloc_test.dart (StreamBloc, RestartableStreamBloc,
// UnawaitedBloc)

using Xunit;

namespace Plumix.Bloc.Core.Tests;

public sealed class EmitterTests : BlocTest
{
    private readonly Subject<int> _controller = new();
    private readonly FormatException _error = new("oops");

    [Fact]
    public void ForEach_IsCancelledByTheNextEvent() => Run(
        emit => emit.ForEachAsync(_controller, static i => i),
        async bloc =>
        {
            _controller.Add(0, 1, 2);
            await TestLoop.Tick();
            bloc.Add("again");
            await TestLoop.Tick();
            _controller.Add(3, 4);
        },
        [0, 1, 2, 3, 4]);

    [Fact]
    public void ForEach_OnError_EmitsTheLastState() => Run(
        emit => emit.ForEachAsync(_controller, static i => i, static _ => -1),
        async _ =>
        {
            _controller.Add(1, 2, 3);
            _controller.AddError(_error);
            await TestLoop.Tick();
        },
        [1, 2, 3, -1]);

    [Fact]
    public void ForEach_ErrorsCanBeCaught() => Run(
        async emit =>
        {
            try
            {
                await emit.ForEachAsync(_controller, static i => i);
            }
            catch (FormatException)
            {
                emit.Emit(-1);
            }
        },
        async _ =>
        {
            _controller.Add(1, 2, 3);
            _controller.AddError(_error);
            await TestLoop.Tick();
        },
        [1, 2, 3, -1]);

    [Fact]
    public void ForEach_FailsTheHandlerWhenTheStreamFails() => Run(
        emit => emit.ForEachAsync(_controller, static i => i),
        async _ =>
        {
            _controller.Add(1, 2, 3);
            _controller.AddError(_error);
            _controller.Add(4, 5);
            await TestLoop.Tick();
        },
        [1, 2, 3],
        _error);

    [Fact]
    public void ForEach_FailsTheHandlerWhenTheCallbackThrows() => Run(
        emit => emit.ForEachAsync<int>(_controller, _ => throw _error),
        async _ =>
        {
            _controller.Add(1, 2);
            await TestLoop.Tick();
            Assert.False(_controller.HasListener);
        },
        [],
        _error);

    [Fact]
    public void ForEach_CompletesWithTheStream() => Run(
        async emit =>
        {
            await emit.ForEachAsync(_controller, static i => i);
            emit.Emit(100);
        },
        async _ =>
        {
            _controller.Add(1);
            _controller.Close();
            await TestLoop.Tick();
        },
        [1, 100]);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnawaitedStream_IsReported(bool forEach) => TestLoop.Run(async () =>
    {
        var bloc = new HandlerBloc(emit =>
        {
            _ = forEach
                ? emit.ForEachAsync(_controller, static i => i)
                : emit.OnEachAsync(_controller, static _ => { });
            return Task.CompletedTask;
        });

        bloc.Add("event");
        await TestLoop.Tick();
        _controller.Add(0);
        await bloc.CloseAsync();

        Exception error = Assert.Single(Observer.Errors);
        Assert.StartsWith("An event handler completed but left pending subscriptions behind.", error.Message);
        Assert.Equal(0, bloc.State);
        Assert.False(_controller.HasListener);
    });

    [Fact]
    public void OnEach_DelayedEmitsOfACancelledHandlerAreIgnored() => Run(
        emit => emit.OnEachAsync(_controller, i => EmitLater(emit, i)),
        async bloc =>
        {
            _controller.Add(0, 1, 2);
            bloc.Add("again");
            await TestLoop.Tick();
            _controller.Add(3, 4);
            await TestLoop.Delay(300);
        },
        [3, 4]);

    [Fact]
    public void OnEach_OnError_IsCalled() => Run(
        emit => emit.OnEachAsync(_controller, emit.Emit, _ => emit.Emit(-1)),
        async _ =>
        {
            _controller.Add(1, 2, 3);
            _controller.AddError(_error);
            await TestLoop.Tick();
        },
        [1, 2, 3, -1]);

    [Fact]
    public void OnEach_FailsTheHandlerWhenTheStreamFails() => Run(
        emit => emit.OnEachAsync(_controller, emit.Emit),
        async _ =>
        {
            _controller.Add(1);
            _controller.AddError(_error);
            await TestLoop.Tick();
        },
        [1],
        _error);

    [Fact]
    public void OnEach_DeliversOnTheContextOfTheHandler() => TestLoop.Run(async () =>
    {
        int loopThread = Environment.CurrentManagedThreadId;
        int? thread = null;
        var bloc = new HandlerBloc(
            emit => emit.OnEachAsync(_controller, _ => thread = Environment.CurrentManagedThreadId));
        bloc.Add("event");
        await TestLoop.Tick();

        var other = new Thread(() => _controller.Add(1));
        other.Start();
        other.Join();
        await bloc.CloseAsync();

        Assert.Equal(loopThread, thread);
    });

    [Fact]
    public void Emit_AfterTheHandlerHasEnded_Throws() => TestLoop.Run(async () =>
    {
        IEmitter<int>? emitter = null;
        var bloc = new HandlerBloc(emit =>
        {
            emitter = emit;
            Assert.False(emit.IsDone);
            return Task.CompletedTask;
        });
        bloc.Add("event");
        await TestLoop.Tick();

        Assert.True(emitter!.IsDone);
        var error = Assert.Throws<InvalidOperationException>(() => emitter.Emit(1));
        Assert.StartsWith("emit was called after an event handler completed normally.", error.Message);
        await bloc.CloseAsync();
    });

    [Fact]
    public void CancellationToken_StopsACancelledHandlerWithoutAnError() => TestLoop.Run(async () =>
    {
        var bloc = new HandlerBloc(emit =>
        {
            var source = new TaskCompletionSource();
            emit.CancellationToken.Register(() => source.SetCanceled(emit.CancellationToken));
            return source.Task;
        });
        bloc.Add("event");
        await TestLoop.Tick();

        await bloc.CloseAsync();
        await TestLoop.Tick();

        Assert.Empty(Observer.Errors);
        Assert.Contains("done event", Observer.Calls);
    });

    private void Run(
        Func<IEmitter<int>, Task> handler,
        Func<HandlerBloc, Task> body,
        object[] expected,
        Exception? error = null) => TestLoop.Run(async () =>
    {
        var bloc = new HandlerBloc(handler, EventTransformers.Restartable<string>());
        List<object> states = Listen(bloc.Stream);
        bloc.Add("event");
        await TestLoop.Tick();

        await body(bloc);
        await bloc.CloseAsync();

        Assert.Equal([.. expected, "done"], states);
        Assert.Equal(error is null ? [] : [error], Observer.Errors);
        Assert.False(_controller.HasListener);
    });

    private static async void EmitLater(IEmitter<int> emit, int state)
    {
        await TestLoop.Delay(100);
        emit.Emit(state);
    }
}
