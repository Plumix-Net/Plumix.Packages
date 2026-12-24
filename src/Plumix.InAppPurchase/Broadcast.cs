namespace Plumix.InAppPurchase;

/// <summary>
/// A broadcast observable like Dart's broadcast <c>StreamController</c>: events go to whoever listens at the time;
/// <paramref name="onListen"/> runs when the first observer comes, <paramref name="onCancel"/> when the last one
/// leaves, and <paramref name="onListen"/> again for the next first one.
/// </summary>
internal sealed class Broadcast<T>(Action? onListen = null, Action? onCancel = null) : IObservable<T>
{
    private readonly Lock _gate = new();
    private readonly List<Subscription> _subscriptions = [];

    public IDisposable Subscribe(IObserver<T> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        var subscription = new Subscription(this, observer);
        bool first;
        lock (_gate)
        {
            _subscriptions.Add(subscription);
            first = _subscriptions.Count == 1;
        }

        if (first)
            onListen?.Invoke();

        return subscription;
    }

    public void Add(T value)
    {
        Subscription[] subscriptions;
        lock (_gate)
            subscriptions = [.. _subscriptions];

        foreach (var subscription in subscriptions)
            subscription.Observer.OnNext(value);
    }

    private void Remove(Subscription subscription)
    {
        bool last;
        lock (_gate)
            last = _subscriptions.Remove(subscription) && _subscriptions.Count == 0;

        if (last)
            onCancel?.Invoke();
    }

    private sealed class Subscription(Broadcast<T> owner, IObserver<T> observer) : IDisposable
    {
        public IObserver<T> Observer { get; } = observer;

        public void Dispose() => owner.Remove(this);
    }
}
