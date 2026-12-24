// C#-only: the parts of dart:async bloc is built on. IObservable<T> stands for Stream<T>; these classes add what
// the interface leaves open: delivery after the emitting code has returned, in order, on the subscriber's context.

using System.Runtime.ExceptionServices;

namespace Plumix.Bloc;

/// <summary>
/// Runs actions one at a time and in order on the <see cref="SynchronizationContext"/> it was created on; without
/// one, on the calling thread. An action posted from inside another always waits for it to return.
/// </summary>
internal sealed class Dispatcher
{
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly Queue<Action> _actions = [];
    private int _due;
    private bool _isRunning;

    public void Post(Action action)
    {
        lock (_actions)
        {
            _actions.Enqueue(action);
        }

        if (_context is null)
        {
            RunNext();
        }
        else
        {
            // One turn of the context per action, so that they interleave with the other work posted to it.
            _context.Post(static self => ((Dispatcher)self!).RunNext(), this);
        }
    }

    private void RunNext()
    {
        lock (_actions)
        {
            _due++;
            if (_isRunning)
            {
                return;
            }

            _isRunning = true;
        }

        List<Exception>? errors = null;
        while (true)
        {
            Action action;
            lock (_actions)
            {
                if (_due == 0)
                {
                    _isRunning = false;
                    break;
                }

                _due--;
                action = _actions.Dequeue();
            }

            try
            {
                action();
            }
            catch (Exception error)
            {
                (errors ??= []).Add(error);
            }
        }

        if (errors is not null)
        {
            if (errors.Count == 1)
            {
                ExceptionDispatchInfo.Throw(errors[0]);
            }

            throw new AggregateException(errors);
        }
    }
}

/// <summary>Dart's <c>StreamController.broadcast()</c>.</summary>
internal sealed class Broadcast<T> : IObservable<T>
{
    private readonly Lock _gate = new();
    private readonly List<Subscription> _subscriptions = [];
    private volatile bool _isClosed;
    private Task? _delivered;

    public bool IsClosed => _isClosed;

    public void Add(T value)
    {
        foreach (Subscription subscription in Snapshot())
        {
            subscription.Add(value);
        }
    }

    /// <summary>Ends the stream. The task completes when every observer was told.</summary>
    public Task CloseAsync()
    {
        lock (_gate)
        {
            if (_isClosed)
            {
                return _delivered ?? Task.CompletedTask;
            }

            _isClosed = true;
        }

        Task delivered = Task.WhenAll(Array.ConvertAll(Snapshot(), static subscription => subscription.EndAsync()));
        _delivered = delivered;
        return delivered;
    }

    public IDisposable Subscribe(IObserver<T> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        var subscription = new Subscription(this, observer);
        bool isClosed;
        lock (_gate)
        {
            isClosed = _isClosed;
            if (!isClosed)
            {
                _subscriptions.Add(subscription);
            }
        }

        if (isClosed)
        {
            _ = subscription.EndAsync();
        }

        return subscription;
    }

    private Subscription[] Snapshot()
    {
        lock (_gate)
        {
            return [.. _subscriptions];
        }
    }

    private void Remove(Subscription subscription)
    {
        lock (_gate)
        {
            _subscriptions.Remove(subscription);
        }
    }

    private sealed class Subscription(Broadcast<T> owner, IObserver<T> observer) : IDisposable
    {
        private readonly Dispatcher _dispatcher = new();
        private readonly TaskCompletionSource _ended = new();
        private volatile bool _isCanceled;

        public void Add(T value) => _dispatcher.Post(() =>
        {
            if (!_isCanceled)
            {
                observer.OnNext(value);
            }
        });

        public Task EndAsync()
        {
            _dispatcher.Post(() =>
            {
                Task pending = Task.CompletedTask;
                try
                {
                    if (!_isCanceled)
                    {
                        pending = ClosingScope.Run(observer.OnCompleted);
                    }
                }
                finally
                {
                    if (pending.IsCompleted)
                    {
                        Dispose();
                    }
                    else
                    {
                        pending.ContinueWith(
                            _ => Dispose(),
                            CancellationToken.None,
                            TaskContinuationOptions.ExecuteSynchronously,
                            TaskScheduler.Default);
                    }
                }
            });
            return _ended.Task;
        }

        public void Dispose()
        {
            _isCanceled = true;
            owner.Remove(this);
            _ended.TrySetResult();
        }
    }
}

/// <summary>
/// The stream an event handler hands to its transformer: it ends with the handler, and cancels the handler when the
/// last observer leaves. Dart's <c>StreamController.broadcast(sync: true, onCancel: ...)</c>.
/// </summary>
internal sealed class HandlerStream<T>(Action onCancel) : IObservable<T>
{
    private readonly Lock _gate = new();
    private readonly List<IObserver<T>> _observers = [];
    private bool _isClosed;

    public void Close()
    {
        IObserver<T>[] observers;
        lock (_gate)
        {
            _isClosed = true;
            observers = [.. _observers];
            _observers.Clear();
        }

        foreach (IObserver<T> observer in observers)
        {
            observer.OnCompleted();
        }
    }

    public IDisposable Subscribe(IObserver<T> observer)
    {
        lock (_gate)
        {
            if (!_isClosed)
            {
                _observers.Add(observer);
                return new ActionDisposable(() => Unsubscribe(observer));
            }
        }

        observer.OnCompleted();
        return new ActionDisposable(static () => { });
    }

    private void Unsubscribe(IObserver<T> observer)
    {
        bool isLast;
        lock (_gate)
        {
            isLast = _observers.Remove(observer) && _observers.Count == 0;
        }

        if (isLast)
        {
            onCancel();
        }
    }
}

internal sealed class ActionDisposable(Action action) : IDisposable
{
    private Action? _action = action;

    public void Dispose() => Interlocked.Exchange(ref _action, null)?.Invoke();
}

/// <summary>An observer made of callbacks.</summary>
internal sealed class CallbackObserver<T>(Action<T> onNext, Action<Exception>? onError, Action? onCompleted)
    : IObserver<T>
{
    public void OnNext(T value) => onNext(value);

    public void OnError(Exception error) => onError?.Invoke(error);

    public void OnCompleted() => onCompleted?.Invoke();
}

/// <summary>A stream made of a subscribe function.</summary>
internal sealed class CallbackObservable<T>(Func<IObserver<T>, IDisposable> subscribe) : IObservable<T>
{
    public IDisposable Subscribe(IObserver<T> observer) => subscribe(observer);
}

/// <summary>
/// Lets a transformer that still has queued events hold up the closing of its bloc. In Dart the queue is the paused
/// subscription itself, and <c>StreamController.close</c> waits for it; an <see cref="IObservable{T}"/> cannot be
/// paused.
/// </summary>
internal static class ClosingScope
{
    [ThreadStatic]
    private static List<Task>? _pending;

    /// <summary>Tells the transformers that no more events will come; returns when their queues are empty.</summary>
    public static Task Run(Action complete)
    {
        List<Task>? outer = _pending;
        List<Task> pending = _pending = [];
        try
        {
            complete();
        }
        finally
        {
            _pending = outer;
        }

        return Task.WhenAll(pending);
    }

    public static void WaitFor(Task task) => _pending?.Add(task);
}
