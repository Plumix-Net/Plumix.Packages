using Plumix.Foundation;
using Plumix.Packages.Testing;
using Plumix.Widgets;

namespace Plumix.Provider.Tests;

/// <summary>Records every value it is built with; Dart's <c>TextOf</c>.</summary>
internal sealed class Reader<T>
{
    public Reader()
    {
        Widget = new Builder(context =>
        {
            Values.Add(context.WatchOrNull<T>());
            return new Leaf();
        });
    }

    public List<T?> Values { get; } = [];

    public T? Last => Values[^1];

    public Widget Widget { get; }
}

/// <summary>Records subscriptions and cancellations in the order they happen.</summary>
internal sealed class ListeningLog<T>
{
    public List<string> Calls { get; } = [];

    public IInheritedContext<T>? Context { get; private set; }

    public Func<IInheritedContext<T>, T, Action> Start(string name = "") => (context, value) =>
    {
        Context = context;
        Calls.Add($"start{name} {value}");
        return () => Calls.Add($"stop{name}");
    };
}

internal sealed class LifecycleWidget(
    Action<BuildContext>? initState = null,
    Action<BuildContext>? didChangeDependencies = null,
    Action<BuildContext>? build = null,
    Key? key = null) : StatefulWidget(key)
{
    private readonly Action<BuildContext>? _initState = initState;
    private readonly Action<BuildContext>? _didChangeDependencies = didChangeDependencies;
    private readonly Action<BuildContext>? _build = build;

    public override State CreateState() => new LifecycleState();

    private sealed class LifecycleState : State<LifecycleWidget>
    {
        public override void InitState()
        {
            base.InitState();
            Widget._initState?.Invoke(Context);
        }

        public override void DidChangeDependencies()
        {
            base.DidChangeDependencies();
            Widget._didChangeDependencies?.Invoke(Context);
        }

        public override Widget Build(BuildContext context)
        {
            Widget._build?.Invoke(context);
            return new Leaf();
        }
    }
}

/// <summary>A stream that emits when told to.</summary>
internal sealed class Subject<T> : IObservable<T>
{
    private readonly List<IObserver<T>> _observers = [];

    public int Listeners => _observers.Count;

    public IDisposable Subscribe(IObserver<T> observer)
    {
        _observers.Add(observer);
        return new Subscription(() => _observers.Remove(observer));
    }

    public void Add(T value) => _observers.ToList().ForEach(observer => observer.OnNext(value));

    public void AddError(Exception error) => _observers.ToList().ForEach(observer => observer.OnError(error));

    private sealed class Subscription(Action cancel) : IDisposable
    {
        public void Dispose() => cancel();
    }
}
