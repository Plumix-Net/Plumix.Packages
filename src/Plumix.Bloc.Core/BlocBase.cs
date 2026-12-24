// Dart parity source (reference): pub.dev/packages/bloc 9.2.1 (src/bloc_base.dart, src/cubit.dart)

namespace Plumix.Bloc;

/// <summary>An object with a stream. Dart's <c>Streamable</c>.</summary>
/// <typeparam name="TState">The type of the states.</typeparam>
public interface IStreamable<out TState>
{
    /// <summary>
    /// The states emitted from now on; the current one is not replayed. Any number of observers may subscribe.
    /// </summary>
    /// <remarks>
    /// As with a Dart broadcast stream, an observer is called after the code that emitted has returned: through the
    /// <see cref="SynchronizationContext"/> that was current when it subscribed. Without a context it is called
    /// synchronously.
    /// </remarks>
    IObservable<TState> Stream { get; }
}

/// <summary>A streamable that also exposes its latest state. Dart's <c>StateStreamable</c>.</summary>
/// <typeparam name="TState">The type of the states.</typeparam>
public interface IStateStreamable<out TState> : IStreamable<TState>
{
    /// <summary>The current state.</summary>
    TState State { get; }
}

/// <summary>An object that must be closed when it is no longer needed. Dart's <c>Closable</c>.</summary>
public interface IClosable
{
    /// <summary>Whether <see cref="CloseAsync"/> was called. A closed object cannot emit.</summary>
    bool IsClosed { get; }

    /// <summary>Closes the object. The task completes when everything it was doing has ended.</summary>
    Task CloseAsync();
}

/// <summary>
/// The part of <see cref="IStateStreamableSource{TState}"/> that does not mention the state type, for code that is
/// generic over the bloc alone. C#-only: Dart writes <c>StateStreamableSource&lt;Object?&gt;</c>, but C# has no such
/// covariance for value types.
/// </summary>
public interface IStateStreamableSource : IClosable
{
    /// <summary>The current state.</summary>
    object? State { get; }

    /// <summary>Calls <paramref name="onState"/> after every new state until the result is disposed of.</summary>
    /// <param name="onState">The callback.</param>
    IDisposable Listen(Action onState);
}

/// <summary>A state streamable that can be closed. Dart's <c>StateStreamableSource</c>.</summary>
/// <typeparam name="TState">The type of the states.</typeparam>
public interface IStateStreamableSource<out TState> : IStateStreamable<TState>, IStateStreamableSource;

/// <summary>An object that can emit new states. Dart's <c>Emittable</c>.</summary>
/// <typeparam name="TState">The type of the states.</typeparam>
public interface IEmittable<in TState>
{
    /// <summary>Emits a new state.</summary>
    /// <param name="state">The state.</param>
    void Emit(TState state);
}

/// <summary>A closable object that accepts errors. Dart's <c>ErrorSink</c>.</summary>
public interface IErrorSink : IClosable
{
    /// <summary>Reports an error.</summary>
    /// <param name="error">The error.</param>
    void AddError(Exception error);
}

/// <summary>
/// A state streamable source that can emit new states. Dart's <c>EmittableStateStreamableSource</c>.
/// </summary>
/// <typeparam name="TState">The type of the states.</typeparam>
public interface IEmittableStateStreamableSource<TState> : IStateStreamableSource<TState>, IEmittable<TState>;

/// <summary>
/// The part of <see cref="BlocBase{TState}"/> that does not mention the state type; what a
/// <see cref="BlocObserver"/> receives. Dart's <c>BlocBase&lt;dynamic&gt;</c>.
/// </summary>
public abstract class BlocBase : IStateStreamableSource, IErrorSink, IAsyncDisposable
{
    private protected BlocBase()
    {
    }

    /// <inheritdoc />
    public abstract bool IsClosed { get; }

    object? IStateStreamableSource.State => UntypedState;

    /// <summary>The observer that was set when this object was created, as in Dart.</summary>
    private protected BlocObserver Observer { get; } = Bloc.Observer;

    private protected abstract object? UntypedState { get; }

    /// <inheritdoc />
    public abstract Task CloseAsync();

    /// <summary>The same as <see cref="CloseAsync"/>.</summary>
    public async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    IDisposable IStateStreamableSource.Listen(Action onState) => ListenUntyped(onState);

    void IErrorSink.AddError(Exception error) => AddError(error);

    /// <summary>Reports an error: calls <see cref="OnError"/>.</summary>
    /// <param name="error">The error.</param>
    protected void AddError(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        OnError(error);
    }

    /// <summary>Called for every error of this object. Overrides must call the base method last.</summary>
    /// <param name="error">The error.</param>
    protected virtual void OnError(Exception error) => Observer.OnError(this, error);

    private protected abstract IDisposable ListenUntyped(Action onState);
}

/// <summary>What <see cref="Cubit{TState}"/> and <see cref="Bloc{TEvent,TState}"/> share. Dart's <c>BlocBase</c>.</summary>
/// <typeparam name="TState">The type of the states.</typeparam>
public abstract class BlocBase<TState> : BlocBase, IEmittableStateStreamableSource<TState>
{
    private readonly Broadcast<TState> _states = new();
    private bool _emitted;
    private Task? _closed;

    /// <summary>Creates the object with its first state.</summary>
    /// <param name="initialState">The first state. It is not emitted on <see cref="Stream"/>.</param>
    protected BlocBase(TState initialState)
    {
        State = initialState;
        Observer.OnCreate(this);
    }

    /// <summary>The current state.</summary>
    public TState State { get; private set; }

    /// <inheritdoc />
    public virtual IObservable<TState> Stream => _states;

    /// <inheritdoc />
    public override bool IsClosed => _states.IsClosed;

    /// <summary>Whether a state was emitted: until then a state equal to the initial one counts as new.</summary>
    private protected bool HasEmitted => _emitted;

    /// <summary>Whether states can no longer be emitted; a closing bloc still emits.</summary>
    private protected bool IsStateStreamClosed => _states.IsClosed;

    private protected override object? UntypedState => State;

    /// <summary>
    /// Closes the object: call it when the object is no longer needed. Overrides must call the base method. The task
    /// completes when every observer of <see cref="Stream"/> was told; calling it again returns the same task.
    /// </summary>
    public override Task CloseAsync()
    {
        if (_closed is null)
        {
            Observer.OnClose(this);
            _closed = _states.CloseAsync();
        }

        return _closed;
    }

    void IEmittable<TState>.Emit(TState state) => Emit(state);

    /// <summary>
    /// Changes <see cref="State"/> and notifies the observers of <see cref="Stream"/>. A state equal to the current
    /// one is ignored, except that the very first one is always emitted, even when equal to the initial state.
    /// </summary>
    /// <param name="state">The new state.</param>
    /// <exception cref="InvalidOperationException">The object is closed.</exception>
    protected virtual void Emit(TState state)
    {
        try
        {
            if (_states.IsClosed)
            {
                throw new InvalidOperationException("Cannot emit new states after calling close");
            }

            if (_emitted && EqualityComparer<TState>.Default.Equals(state, State))
            {
                return;
            }

            OnChange(new Change<TState>(State, state));
            State = state;
            _emitted = true;
            _states.Add(state);
        }
        catch (Exception error)
        {
            OnError(error);
            throw;
        }
    }

    /// <summary>
    /// Called before the state changes. Overrides must call the base method first.
    /// </summary>
    /// <param name="change">The current state and the next one.</param>
    protected virtual void OnChange(Change<TState> change) => Observer.OnChange(this, change);

    private protected override IDisposable ListenUntyped(Action onState)
    {
        ArgumentNullException.ThrowIfNull(onState);
        return Stream.Subscribe(_ => onState());
    }
}

/// <summary>
/// The simplest state holder: methods of a subclass call <see cref="BlocBase{TState}.Emit"/>. Dart's <c>Cubit</c>.
/// </summary>
/// <remarks>
/// <code>
/// public sealed class CounterCubit() : Cubit&lt;int&gt;(0)
/// {
///     public void Increment() =&gt; Emit(State + 1);
/// }
/// </code>
/// </remarks>
/// <typeparam name="TState">The type of the states.</typeparam>
/// <param name="initialState">The first state.</param>
public abstract class Cubit<TState>(TState initialState) : BlocBase<TState>(initialState);
