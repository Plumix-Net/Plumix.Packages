// Dart parity source: pub.dev/packages/bloc 9.2.1 test/blocs, test/cubits

namespace Plumix.Bloc.Core.Tests;

internal enum CounterEvent
{
    Increment,
    Decrement,
}

internal sealed class CounterCubit(Action<Change<int>>? onChange = null, Action<Exception>? onError = null) : Cubit<int>(0)
{
    public void Increment() => Emit(State + 1);

    public void Fail(Exception error) => AddError(error);

    protected override void OnChange(Change<int> change)
    {
        base.OnChange(change);
        onChange?.Invoke(change);
    }

    protected override void OnError(Exception error)
    {
        onError?.Invoke(error);
        base.OnError(error);
    }
}

internal sealed class AsyncCounterCubit() : Cubit<int>(0)
{
    public async Task IncrementAsync()
    {
        await TestLoop.Tick();
        Emit(State + 1);
    }
}

internal sealed class SeededCubit(int initialState) : Cubit<int>(initialState)
{
    public void EmitState(int state) => Emit(state);
}

internal sealed class SimpleBloc : Bloc<object, string>
{
    public SimpleBloc() : base(string.Empty) => On<string>((_, emit) => emit.Emit("data"));
}

internal class CounterBloc : Bloc<CounterEvent, int>
{
    private readonly Action<CounterEvent>? _onEvent;
    private readonly Action<Transition<CounterEvent, int>>? _onTransition;
    private readonly Action<Exception>? _onError;

    public CounterBloc(
        Action<CounterEvent>? onEvent = null,
        Action<Transition<CounterEvent, int>>? onTransition = null,
        Action<Exception>? onError = null) : base(0)
    {
        _onEvent = onEvent;
        _onTransition = onTransition;
        _onError = onError;
        On<CounterEvent>((@event, emit) => emit.Emit(Next(@event)));
    }

    protected virtual int Next(CounterEvent @event) => @event == CounterEvent.Increment ? State + 1 : State - 1;

    protected override void OnEvent(CounterEvent @event)
    {
        base.OnEvent(@event);
        _onEvent?.Invoke(@event);
    }

    protected override void OnTransition(Transition<CounterEvent, int> transition)
    {
        base.OnTransition(transition);
        _onTransition?.Invoke(transition);
    }

    protected override void OnError(Exception error)
    {
        _onError?.Invoke(error);
        base.OnError(error);
    }
}

/// <summary>CounterExceptionBloc and CounterErrorBloc.</summary>
internal sealed class FailingIncrementBloc : CounterBloc
{
    protected override int Next(CounterEvent @event)
        => @event == CounterEvent.Increment ? throw new FormatException("fatal exception") : State - 1;
}

internal sealed record AsyncState(bool IsLoading = false, bool IsSuccess = false);

internal sealed class AsyncBloc : Bloc<string, AsyncState>
{
    public AsyncBloc() : base(new AsyncState())
        => On(
            async (string _, IEmitter<AsyncState> emit) =>
            {
                emit.Emit(new AsyncState(IsLoading: true));
                await TestLoop.Delay(1);
                emit.Emit(new AsyncState(IsSuccess: true));
            },
            EventTransformers.Sequential<string>());
}

internal sealed class ComplexBloc : Bloc<char, char>
{
    public ComplexBloc() : base('A')
        => On<char>(async (@event, emit) =>
        {
            if (@event >= 'C')
            {
                await TestLoop.Delay(100);
            }

            emit.Emit(@event);
        });
}

internal sealed class SeededBloc : Bloc<string, int>
{
    public SeededBloc(int seed, int[] states) : base(seed)
        => On<string>((_, emit) => Array.ForEach(states, emit.Emit));
}

/// <summary>Every event of the type runs the given handler.</summary>
internal sealed class HandlerBloc : Bloc<string, int>
{
    public HandlerBloc(
        Func<IEmitter<int>, Task> handler,
        EventTransformer<string>? transformer = null) : base(0)
        => On((string _, IEmitter<int> emit) => handler(emit), transformer);
}

internal abstract record InternalEvent;

internal sealed record Requested : InternalEvent;

internal sealed record DataReceived(int Value) : InternalEvent;

internal sealed class InternalAddBloc : Bloc<InternalEvent, int>
{
    public InternalAddBloc(IObservable<int> stream) : base(0)
    {
        On<Requested>((_, emit) => emit.OnEachAsync(stream, data =>
        {
            if (!IsClosed)
            {
                Add(new DataReceived(data));
            }
        }));
        On<DataReceived>((@event, emit) => emit.Emit(@event.Value));
    }
}

/// <summary>The CounterBloc of the transformer tests: increments after a delay of 30.</summary>
internal sealed class SlowCounterBloc : Bloc<string, int>
{
    public SlowCounterBloc(EventTransformer<string>? transformer = null) : base(0)
        => On(
            async (string _, IEmitter<int> emit) =>
            {
                Calls++;
                await TestLoop.Delay(30);
                if (!emit.IsDone)
                {
                    EmitCalls++;
                    emit.Emit(State + 1);
                }
            },
            transformer);

    public int Calls { get; private set; }

    public int EmitCalls { get; private set; }
}
