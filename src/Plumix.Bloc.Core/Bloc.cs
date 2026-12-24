// Dart parity source (reference): pub.dev/packages/bloc 9.2.1 (src/bloc.dart)

namespace Plumix.Bloc;

/// <summary>An object that accepts events. Dart's <c>BlocEventSink</c>.</summary>
/// <typeparam name="TEvent">The type of the events.</typeparam>
public interface IBlocEventSink<in TEvent> : IErrorSink
{
    /// <summary>Adds an event.</summary>
    /// <param name="event">The event.</param>
    void Add(TEvent @event);
}

/// <summary>The static members of Dart's <c>Bloc</c>: settings shared by all blocs and cubits.</summary>
public static class Bloc
{
    /// <summary>Watches the blocs and cubits created after it was set.</summary>
    public static BlocObserver Observer
    {
        get;
        set => field = value ?? throw new ArgumentNullException(nameof(value));
    } = new DefaultObserver();

    /// <summary>
    /// The transformer of event handlers registered without one, for blocs created after it was set. By default
    /// events are processed concurrently.
    /// </summary>
    public static EventTransformer<object?> Transformer
    {
        get;
        set => field = value ?? throw new ArgumentNullException(nameof(value));
    } = EventTransformers.Concurrent<object?>();

    private sealed class DefaultObserver : BlocObserver;
}

/// <summary>
/// Turns events into states: handlers registered with <c>On</c> in the constructor receive what is passed to
/// <see cref="Add"/>. Dart's <c>Bloc</c>.
/// </summary>
/// <remarks>
/// <code>
/// public abstract record CounterEvent;
/// public sealed record Increment : CounterEvent;
///
/// public sealed class CounterBloc : Bloc&lt;CounterEvent, int&gt;
/// {
///     public CounterBloc() : base(0)
///         =&gt; On&lt;Increment&gt;((_, emit) =&gt; emit.Emit(State + 1));
/// }
/// </code>
/// </remarks>
/// <typeparam name="TEvent">The base type of the events.</typeparam>
/// <typeparam name="TState">The type of the states.</typeparam>
public abstract class Bloc<TEvent, TState> : BlocBase<TState>, IBlocEventSink<TEvent>
{
    private readonly EventTransformer<object?> _defaultTransformer = Bloc.Transformer;
    private readonly Broadcast<TEvent> _events = new();
    private readonly List<(Type Type, Func<TEvent, bool> Accepts)> _handlers = [];
    private readonly List<IDisposable> _subscriptions = [];
    private readonly Lock _gate = new();
    private readonly List<IHandlerEmitter> _emitters = [];
    private Task? _closing;

    /// <summary>Creates the bloc with its first state.</summary>
    /// <param name="initialState">The first state.</param>
    protected Bloc(TState initialState) : base(initialState)
    {
    }

    /// <inheritdoc />
    public override bool IsClosed => _events.IsClosed || base.IsClosed;

    /// <summary>
    /// Adds an event. Its handlers start after the caller has returned, through the
    /// <see cref="SynchronizationContext"/> the bloc was created on; without one they start at once.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <exception cref="InvalidOperationException">No handler accepts the event, or the bloc is closed.</exception>
    public void Add(TEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        if (!_handlers.Exists(handler => handler.Accepts(@event)))
        {
            string type = @event.GetType().Name;
            throw new InvalidOperationException(
                $"Add({type}) was called without a registered event handler.\n"
                + $"Make sure to register a handler via On<{type}>((@event, emit) => {{...}})");
        }

        try
        {
            OnEvent(@event);
            if (_events.IsClosed)
            {
                throw new InvalidOperationException("Cannot add new events after calling close");
            }

            _events.Add(@event);
        }
        catch (Exception error)
        {
            OnError(error);
            throw;
        }
    }

    /// <summary>
    /// Closes the bloc: events already added are still handed to their handlers, then every handler that has not
    /// ended is cancelled and the stream of states ends. Overrides must call the base method.
    /// </summary>
    /// <remarks>
    /// With <see cref="EventTransformers.Sequential{TEvent}"/> the running handler and the queued events are processed
    /// to the end first. As in Dart, the task does not complete if such a handler never ends, for example because it
    /// waits for a stream without an end.
    /// </remarks>
    public override Task CloseAsync() => _closing ??= CloseBlocAsync();

    /// <summary>Handles the events of one type; call it in the constructor. Dart's <c>on&lt;E&gt;</c>.</summary>
    /// <typeparam name="THandledEvent">The type of the events, including derived ones.</typeparam>
    /// <param name="handler">Processes an event and emits states.</param>
    /// <param name="transformer">Decides when events are processed; <see cref="Bloc.Transformer"/> by default.</param>
    /// <exception cref="InvalidOperationException">The type already has a handler.</exception>
    protected void On<THandledEvent>(
        Action<THandledEvent, IEmitter<TState>> handler,
        EventTransformer<THandledEvent>? transformer = null)
        where THandledEvent : TEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        On(
            (@event, emit) =>
            {
                handler(@event, emit);
                return Task.CompletedTask;
            },
            transformer);
    }

    /// <summary>
    /// Handles the events of one type asynchronously; call it in the constructor. Dart's <c>on&lt;E&gt;</c>.
    /// </summary>
    /// <remarks>
    /// An exception thrown by the handler goes to <see cref="BlocBase.OnError"/> and <see cref="OnDone"/>. The bloc goes on.
    /// </remarks>
    /// <typeparam name="THandledEvent">The type of the events, including derived ones.</typeparam>
    /// <param name="handler">Processes an event and emits states until the task it returns completes.</param>
    /// <param name="transformer">Decides when events are processed; <see cref="Bloc.Transformer"/> by default.</param>
    /// <exception cref="InvalidOperationException">The type already has a handler.</exception>
    protected void On<THandledEvent>(
        Func<THandledEvent, IEmitter<TState>, Task> handler,
        EventTransformer<THandledEvent>? transformer = null)
        where THandledEvent : TEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (_handlers.Exists(static registered => registered.Type == typeof(THandledEvent)))
        {
            throw new InvalidOperationException(
                $"On<{typeof(THandledEvent).Name}> was called multiple times. "
                + "There should only be a single event handler per event type.");
        }

        _handlers.Add((typeof(THandledEvent), static @event => @event is THandledEvent));

        var events = new CallbackObservable<THandledEvent>(observer => _events.Subscribe(
            @event =>
            {
                if (@event is THandledEvent handled)
                {
                    observer.OnNext(handled);
                }
            },
            observer.OnError,
            observer.OnCompleted));
        IObservable<THandledEvent> transformed = (transformer ?? DefaultTransformer<THandledEvent>())(
            events,
            @event => Handle(@event, handler));
        _subscriptions.Add(transformed.Subscribe(static _ => { }, OnError));
    }

    /// <summary>Called when an event is added. Overrides must call the base method first.</summary>
    /// <param name="event">The event.</param>
    protected virtual void OnEvent(TEvent @event) => Observer.OnEvent(this, @event);

    /// <summary>
    /// Called when a handler emits, before <see cref="BlocBase{TState}.OnChange"/>. Overrides must call the base
    /// method first.
    /// </summary>
    /// <param name="transition">The event, the current state and the next one.</param>
    protected virtual void OnTransition(Transition<TEvent, TState> transition)
        => Observer.OnTransition(this, transition);

    /// <summary>Called when a handler has ended. Overrides must call the base method first.</summary>
    /// <param name="event">The event.</param>
    /// <param name="error">The error the handler ended with, if any.</param>
    protected virtual void OnDone(TEvent @event, Exception? error = null) => Observer.OnDone(this, @event, error);

    private EventTransformer<THandledEvent> DefaultTransformer<THandledEvent>()
        => (events, mapper) => Convert(
            _defaultTransformer(
                Convert(events, static @event => (object?)@event),
                @event => Convert(mapper((THandledEvent)@event!), static value => (object?)value)),
            static value => (THandledEvent)value!);

    private static CallbackObservable<TOut> Convert<TIn, TOut>(IObservable<TIn> source, Func<TIn, TOut> convert)
        => new(observer => source.Subscribe(
            value => observer.OnNext(convert(value)),
            observer.OnError,
            observer.OnCompleted));

    /// <summary>Starts a handler. The stream ends with it; leaving the stream cancels it.</summary>
    private HandlerStream<THandledEvent> Handle<THandledEvent>(
        THandledEvent @event,
        Func<THandledEvent, IEmitter<TState>, Task> handler)
        where THandledEvent : TEvent
    {
        var emitter = new Emitter<TState>(state => EmitFromHandler(@event, state));
        var stream = new HandlerStream<THandledEvent>(emitter.Cancel);
        _ = RunAsync();
        return stream;

        async Task RunAsync()
        {
            lock (_gate)
            {
                _emitters.Add(emitter);
            }

            try
            {
                try
                {
                    await handler(@event, emitter);
                }
                catch (OperationCanceledException) when (emitter.CancellationToken.IsCancellationRequested)
                {
                }

                // Before OnDone, unlike Dart, so that what it throws is reported and not lost with this task.
                emitter.Complete();
                OnDone(@event);
            }
            catch (Exception error)
            {
                OnError(error);
                OnDone(@event, error);
                throw;
            }
            finally
            {
                emitter.Abandon();
                lock (_gate)
                {
                    _emitters.Remove(emitter);
                }

                stream.Close();
            }
        }
    }

    private void EmitFromHandler(TEvent @event, TState state)
    {
        if (IsStateStreamClosed || (HasEmitted && EqualityComparer<TState>.Default.Equals(State, state)))
        {
            return;
        }

        OnTransition(new Transition<TEvent, TState>(State, @event, state));
        Emit(state);
    }

    private async Task CloseBlocAsync()
    {
        await _events.CloseAsync();
        IHandlerEmitter[] emitters;
        lock (_gate)
        {
            emitters = [.. _emitters];
        }

        foreach (IHandlerEmitter emitter in emitters)
        {
            emitter.Cancel();
        }

        await Task.WhenAll(Array.ConvertAll(emitters, static emitter => emitter.Done));
        foreach (IDisposable subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        await base.CloseAsync();
    }
}
