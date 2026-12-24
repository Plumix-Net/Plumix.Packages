// Dart parity source (reference): pub.dev/packages/bloc_concurrency 0.3.0 (sequential, concurrent, restartable,
// droppable) and bloc 9.2.1 (the flat map of src/bloc.dart)

namespace Plumix.Bloc;

/// <summary>
/// Decides when the events of one type are processed: calls <paramref name="mapper"/> with an event to start its
/// handler, and unsubscribes from what it returned to cancel it. Dart's <c>EventTransformer</c>.
/// </summary>
/// <remarks>
/// Any operator over <see cref="IObservable{T}"/> will do, for example a debounce of System.Reactive in front of
/// <see cref="EventTransformers.Restartable{TEvent}"/>.
/// </remarks>
/// <typeparam name="TEvent">The type of the events.</typeparam>
/// <param name="events">The events, in the order they were added.</param>
/// <param name="mapper">Starts the handler of an event. The stream it returns emits nothing and ends with the
/// handler. Dart's <c>EventMapper</c>.</param>
public delegate IObservable<TEvent> EventTransformer<TEvent>(
    IObservable<TEvent> events,
    Func<TEvent, IObservable<TEvent>> mapper);

/// <summary>The transformers of Dart's <c>bloc_concurrency</c> package.</summary>
public static class EventTransformers
{
    /// <summary>Processes events concurrently: every handler starts at once. The default.</summary>
    /// <typeparam name="TEvent">The type of the events.</typeparam>
    public static EventTransformer<TEvent> Concurrent<TEvent>()
        => static (events, mapper) => new CallbackObservable<TEvent>(
            observer => new ConcurrentRun<TEvent>(mapper, observer).Listen(events));

    /// <summary>
    /// Processes events one at a time, in order. A bloc that is being closed first processes what is queued.
    /// </summary>
    /// <typeparam name="TEvent">The type of the events.</typeparam>
    public static EventTransformer<TEvent> Sequential<TEvent>()
        => static (events, mapper) => new CallbackObservable<TEvent>(
            observer => new SequentialRun<TEvent>(mapper, observer).Listen(events));

    /// <summary>Processes only the latest event: a new one cancels the handler that is running.</summary>
    /// <typeparam name="TEvent">The type of the events.</typeparam>
    public static EventTransformer<TEvent> Restartable<TEvent>()
        => static (events, mapper) => new CallbackObservable<TEvent>(
            observer => new RestartableRun<TEvent>(mapper, observer).Listen(events));

    /// <summary>Processes one event and ignores those added until its handler ends.</summary>
    /// <typeparam name="TEvent">The type of the events.</typeparam>
    public static EventTransformer<TEvent> Droppable<TEvent>()
        => static (events, mapper) => new CallbackObservable<TEvent>(
            observer => new DroppableRun<TEvent>(mapper, observer).Listen(events));

    /// <summary>One subscription to a transformed stream: the handlers it has started and not seen end.</summary>
    private abstract class Run<TEvent>(Func<TEvent, IObservable<TEvent>> mapper, IObserver<TEvent> observer)
        : IObserver<TEvent>, IDisposable
    {
        private readonly List<Handler> _handlers = [];
        private IDisposable? _events;
        private bool _areEventsOver;
        private bool _hasEnded;

        // Handlers may end on any thread when the bloc has no synchronization context.
        protected Lock Gate { get; } = new();

        protected bool IsBusy
        {
            get
            {
                lock (Gate)
                {
                    return _handlers.Count > 0;
                }
            }
        }

        public Run<TEvent> Listen(IObservable<TEvent> events)
        {
            _events = events.Subscribe(this);
            return this;
        }

        public abstract void OnNext(TEvent value);

        public void OnError(Exception error) => observer.OnError(error);

        public virtual void OnCompleted()
        {
            lock (Gate)
            {
                _areEventsOver = true;
            }

            EndWhenIdle();
        }

        public virtual void Dispose()
        {
            _events?.Dispose();
            CancelHandlers();
        }

        protected void Start(TEvent @event)
        {
            var handler = new Handler(this);
            lock (Gate)
            {
                _handlers.Add(handler);
            }

            handler.Attach(mapper(@event).Subscribe(handler));
        }

        protected void CancelHandlers()
        {
            Handler[] handlers;
            lock (Gate)
            {
                handlers = [.. _handlers];
                _handlers.Clear();
            }

            foreach (Handler handler in handlers)
            {
                handler.Dispose();
            }
        }

        protected virtual void OnHandlerEnded() => EndWhenIdle();

        protected virtual bool HasQueuedEvents => false;

        private void EndWhenIdle()
        {
            lock (Gate)
            {
                if (_hasEnded || !_areEventsOver || _handlers.Count > 0 || HasQueuedEvents)
                {
                    return;
                }

                _hasEnded = true;
            }

            observer.OnCompleted();
        }

        private sealed class Handler(Run<TEvent> owner) : IObserver<TEvent>, IDisposable
        {
            private IDisposable? _subscription;
            private bool _isDisposed;

            /// <summary>The handler may have ended, or been cancelled, before Subscribe returned.</summary>
            public void Attach(IDisposable subscription)
            {
                lock (owner.Gate)
                {
                    if (!_isDisposed)
                    {
                        _subscription = subscription;
                        return;
                    }
                }

                subscription.Dispose();
            }

            public void OnNext(TEvent value) => owner.ForwardFromHandler(value);

            public void OnError(Exception error) => owner.OnError(error);

            public void OnCompleted()
            {
                lock (owner.Gate)
                {
                    _isDisposed = true;
                    if (!owner._handlers.Remove(this))
                    {
                        return;
                    }
                }

                owner.OnHandlerEnded();
            }

            public void Dispose()
            {
                IDisposable? subscription;
                lock (owner.Gate)
                {
                    _isDisposed = true;
                    subscription = _subscription;
                    _subscription = null;
                }

                subscription?.Dispose();
            }
        }

        private void ForwardFromHandler(TEvent value) => observer.OnNext(value);
    }

    private sealed class ConcurrentRun<TEvent>(
        Func<TEvent, IObservable<TEvent>> mapper,
        IObserver<TEvent> observer) : Run<TEvent>(mapper, observer)
    {
        public override void OnNext(TEvent value) => Start(value);
    }

    private sealed class RestartableRun<TEvent>(
        Func<TEvent, IObservable<TEvent>> mapper,
        IObserver<TEvent> observer) : Run<TEvent>(mapper, observer)
    {
        public override void OnNext(TEvent value)
        {
            CancelHandlers();
            Start(value);
        }
    }

    private sealed class DroppableRun<TEvent>(
        Func<TEvent, IObservable<TEvent>> mapper,
        IObserver<TEvent> observer) : Run<TEvent>(mapper, observer)
    {
        public override void OnNext(TEvent value)
        {
            if (!IsBusy)
            {
                Start(value);
            }
        }
    }

    private sealed class SequentialRun<TEvent>(
        Func<TEvent, IObservable<TEvent>> mapper,
        IObserver<TEvent> observer) : Run<TEvent>(mapper, observer)
    {
        private readonly Queue<TEvent> _queue = [];
        private TaskCompletionSource? _drained;
        private bool _isStarting;

        protected override bool HasQueuedEvents => _queue.Count > 0;

        public override void OnNext(TEvent value)
        {
            lock (Gate)
            {
                _queue.Enqueue(value);
            }

            StartNext();
        }

        public override void OnCompleted()
        {
            lock (Gate)
            {
                if (IsBusy || HasQueuedEvents)
                {
                    _drained = new TaskCompletionSource();
                    ClosingScope.WaitFor(_drained.Task);
                }
            }

            base.OnCompleted();
        }

        public override void Dispose()
        {
            lock (Gate)
            {
                _queue.Clear();
            }

            base.Dispose();
            _drained?.TrySetResult();
        }

        protected override void OnHandlerEnded()
        {
            StartNext();
            base.OnHandlerEnded();
            TaskCompletionSource? drained;
            lock (Gate)
            {
                drained = IsBusy || HasQueuedEvents ? null : _drained;
            }

            drained?.TrySetResult();
        }

        /// <summary>A loop, not a recursion: handlers that end at once would otherwise nest without limit.</summary>
        private void StartNext()
        {
            while (true)
            {
                TEvent next;
                lock (Gate)
                {
                    if (_isStarting || IsBusy || !_queue.TryDequeue(out next!))
                    {
                        return;
                    }

                    _isStarting = true;
                }

                try
                {
                    Start(next);
                }
                finally
                {
                    lock (Gate)
                    {
                        _isStarting = false;
                    }
                }
            }
        }
    }
}
