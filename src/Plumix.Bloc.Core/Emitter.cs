// Dart parity source (reference): pub.dev/packages/bloc 9.2.1 (src/emitter.dart)

namespace Plumix.Bloc;

/// <summary>Emits states from an event handler. Dart's <c>Emitter</c>.</summary>
/// <typeparam name="TState">The type of the states.</typeparam>
public interface IEmitter<TState>
{
    /// <summary>
    /// Whether the handler has ended or was cancelled, by its transformer or because the bloc is closing. States
    /// emitted by a cancelled handler are ignored.
    /// </summary>
    bool IsDone { get; }

    /// <summary>
    /// Cancelled together with the handler, to stop the work it waits for. A handler that ends with an
    /// <see cref="OperationCanceledException"/> after that counts as done, not as failed. C#-only.
    /// </summary>
    CancellationToken CancellationToken { get; }

    /// <summary>Emits a state. Dart's <c>emit(state)</c>.</summary>
    /// <param name="state">The new state.</param>
    /// <exception cref="InvalidOperationException">The handler has already ended.</exception>
    void Emit(TState state);

    /// <summary>
    /// Calls <paramref name="onData"/> with every value of a stream until the stream ends or the handler is
    /// cancelled. The result must be awaited or returned by the handler. Dart's <c>emit.onEach</c>.
    /// </summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="stream">The stream.</param>
    /// <param name="onData">Called with every value; if it throws, the result fails.</param>
    /// <param name="onError">Called with an error of the stream. Without it the result fails with the error. The error
    /// ends the stream either way: that is the contract of <see cref="IObservable{T}"/>, unlike a Dart stream.</param>
    Task OnEachAsync<T>(IObservable<T> stream, Action<T> onData, Action<Exception>? onError = null);

    /// <summary>
    /// Emits what <paramref name="onData"/> returns for every value of a stream until the stream ends or the handler
    /// is cancelled. The result must be awaited or returned by the handler. Dart's <c>emit.forEach</c>.
    /// </summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="stream">The stream.</param>
    /// <param name="onData">Turns a value into a state; if it throws, the result fails.</param>
    /// <param name="onError">Turns an error of the stream into the last state. Without it the result fails with the
    /// error.</param>
    Task ForEachAsync<T>(IObservable<T> stream, Func<T, TState> onData, Func<Exception, TState>? onError = null);
}

/// <summary>An emitter as its bloc sees it.</summary>
internal interface IHandlerEmitter
{
    /// <summary>Completes when the handler has ended or was cancelled.</summary>
    Task Done { get; }

    void Cancel();
}

// CA1001: the token source has no timer and no wait handle, and a handler may look at its token after it was
// cancelled, so there is nothing to dispose of and no moment to do it.
#pragma warning disable CA1001
internal sealed class Emitter<TState>(Action<TState> emit) : IEmitter<TState>, IHandlerEmitter
#pragma warning restore CA1001
{
    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _cancellation = new();
    private readonly TaskCompletionSource _done = new();
    private readonly List<IDisposable> _subscriptions = [];
    private bool _isCanceled;
    private bool _isCompleted;

    public bool IsDone
    {
        get
        {
            lock (_gate)
            {
                return _isCanceled || _isCompleted;
            }
        }
    }

    public CancellationToken CancellationToken => _cancellation.Token;

    public Task Done => _done.Task;

    public void Emit(TState state)
    {
        lock (_gate)
        {
            if (_isCompleted)
            {
                throw new InvalidOperationException(
                    """
                    emit was called after an event handler completed normally.
                    This is usually due to an unawaited task in an event handler.
                    Please make sure to await all asynchronous operations in event handlers
                    and check emit.IsDone after them before calling Emit.

                      **BAD**
                      On<Event>((_, emit) => { _ = LoadAsync().ContinueWith(task => emit.Emit(task.Result)); });

                      **GOOD**
                      On<Event>(async (_, emit) => emit.Emit(await LoadAsync()));
                    """);
            }

            if (_isCanceled)
            {
                return;
            }
        }

        emit(state);
    }

    public async Task OnEachAsync<T>(IObservable<T> stream, Action<T> onData, Action<Exception>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(onData);
        var ended = new TaskCompletionSource();
        var subscription = new StreamSubscription<T>(onData, onError, ended);
        lock (_gate)
        {
            if (_isCanceled || _isCompleted)
            {
                return;
            }

            _subscriptions.Add(subscription);
        }

        try
        {
            subscription.Start(stream);
            await await Task.WhenAny(Done, ended.Task);
        }
        finally
        {
            subscription.Dispose();
            lock (_gate)
            {
                _subscriptions.Remove(subscription);
            }
        }
    }

    public Task ForEachAsync<T>(
        IObservable<T> stream,
        Func<T, TState> onData,
        Func<Exception, TState>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(onData);
        return OnEachAsync(
            stream,
            data => Emit(onData(data)),
            onError is null ? null : error => Emit(onError(error)));
    }

    public void Cancel()
    {
        lock (_gate)
        {
            if (_isCanceled || _isCompleted)
            {
                return;
            }

            _isCanceled = true;
        }

        Close();
        _cancellation.Cancel();
    }

    /// <summary>Called when the handler has ended.</summary>
    public void Complete()
    {
        bool leftSubscriptions;
        lock (_gate)
        {
            if (_isCanceled || _isCompleted)
            {
                return;
            }

            _isCompleted = true;
            leftSubscriptions = _subscriptions.Count > 0;
        }

        Close();
        if (leftSubscriptions)
        {
            throw new InvalidOperationException(
                """
                An event handler completed but left pending subscriptions behind.
                This is most likely due to an unawaited emit.ForEachAsync or emit.OnEachAsync.
                Please make sure to await all asynchronous operations within event handlers.

                  **BAD**
                  On<Event>((_, emit) => { _ = emit.ForEachAsync(...); });

                  **GOOD**
                  On<Event>(async (_, emit) => await emit.ForEachAsync(...));

                  **GOOD**
                  On<Event>((_, emit) => emit.ForEachAsync(...));
                """);
        }
    }

    /// <summary>Called when the handler has failed, or after <see cref="Complete"/>.</summary>
    public void Abandon()
    {
        lock (_gate)
        {
            if (_isCanceled || _isCompleted)
            {
                return;
            }

            _isCompleted = true;
        }

        Close();
    }

    private void Close()
    {
        IDisposable[] subscriptions;
        lock (_gate)
        {
            subscriptions = [.. _subscriptions];
            _subscriptions.Clear();
        }

        foreach (IDisposable subscription in subscriptions)
        {
            subscription.Dispose();
        }

        _done.TrySetResult();
    }

    /// <summary>Delivers a stream on the context of the handler, whatever thread it emits on.</summary>
    private sealed class StreamSubscription<T>(Action<T> onData, Action<Exception>? onError, TaskCompletionSource ended)
        : IObserver<T>, IDisposable
    {
        private readonly Dispatcher _dispatcher = new();
        private readonly Lock _gate = new();
        private IDisposable? _source;
        private volatile bool _isDisposed;

        public void Start(IObservable<T> stream)
        {
            IDisposable source = stream.Subscribe(this);
            lock (_gate)
            {
                if (!_isDisposed)
                {
                    _source = source;
                    return;
                }
            }

            source.Dispose();
        }

        public void OnNext(T value) => Deliver(() => onData(value));

        public void OnError(Exception error) => Deliver(() =>
        {
            if (onError is null)
            {
                Fail(error);
            }
            else
            {
                // An IObservable ends with its first error, where a Dart stream may go on.
                onError(error);
                ended.TrySetResult();
            }
        });

        public void OnCompleted() => Deliver(() => ended.TrySetResult());

        public void Dispose()
        {
            IDisposable? source;
            lock (_gate)
            {
                _isDisposed = true;
                source = _source;
                _source = null;
            }

            source?.Dispose();
        }

        private void Deliver(Action action) => _dispatcher.Post(() =>
        {
            if (_isDisposed)
            {
                return;
            }

            try
            {
                action();
            }
            catch (Exception error)
            {
                Fail(error);
            }
        });

        private void Fail(Exception error)
        {
            Dispose();
            ended.TrySetException(error);
        }
    }
}
