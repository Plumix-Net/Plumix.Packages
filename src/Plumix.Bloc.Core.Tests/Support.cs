// C#-only: what Dart's test package, mocktail and the event loop provide to the ported tests.

using Xunit;

// Bloc.Observer and Bloc.Transformer are process-wide.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Plumix.Bloc.Core.Tests;

/// <summary>A single-threaded event loop with a virtual clock, standing for Dart's.</summary>
internal sealed class TestLoop : SynchronizationContext
{
    private readonly Queue<(SendOrPostCallback Callback, object? State)> _turns = [];
    private readonly List<TaskCompletionSource> _idle = [];
    private readonly PriorityQueue<TaskCompletionSource, (int Due, int Order)> _timers = new();
    private int _now;
    private int _order;

    private static TestLoop Instance => (TestLoop)Current!;

    /// <summary>Exceptions of posted callbacks: what Dart reports as uncaught.</summary>
    public static List<Exception> Uncaught { get; } = [];

    public static void Run(Func<Task> body)
    {
        SynchronizationContext? previous = Current;
        var loop = new TestLoop();
        SetSynchronizationContext(loop);
        Uncaught.Clear();
        try
        {
            Task task = body();
            while (!task.IsCompleted)
            {
                loop.RunTurn();
            }

            task.GetAwaiter().GetResult();
        }
        finally
        {
            SetSynchronizationContext(previous);
        }
    }

    /// <summary>Dart's <c>Future.delayed(Duration.zero)</c>: everything that can run now has run.</summary>
    public static Task Tick()
    {
        var source = new TaskCompletionSource();
        Instance._idle.Add(source);
        return source.Task;
    }

    public static Task Delay(int milliseconds)
    {
        var source = new TaskCompletionSource();
        TestLoop loop = Instance;
        loop._timers.Enqueue(source, (loop._now + milliseconds, loop._order++));
        return source.Task;
    }

    public override void Post(SendOrPostCallback d, object? state) => _turns.Enqueue((d, state));

    private void RunTurn()
    {
        if (_turns.TryDequeue(out (SendOrPostCallback Callback, object? State) turn))
        {
            try
            {
                turn.Callback(turn.State);
            }
            catch (Exception error)
            {
                Uncaught.Add(error);
            }
        }
        else if (_idle.Count > 0)
        {
            TaskCompletionSource source = _idle[0];
            _idle.RemoveAt(0);
            source.SetResult();
        }
        else if (_timers.TryDequeue(out TaskCompletionSource? timer, out (int Due, int Order) at))
        {
            _now = at.Due;
            timer.SetResult();
        }
        else
        {
            throw new InvalidOperationException("The test waits for something that will never happen.");
        }
    }
}

/// <summary>Records what the observer is told, one line per call.</summary>
internal sealed class RecordingObserver : BlocObserver
{
    public List<string> Calls { get; } = [];

    public List<BlocBase> Blocs { get; } = [];

    public List<Exception> Errors { get; } = [];

    public override void OnCreate(BlocBase bloc) => Record(bloc, "create");

    public override void OnEvent(BlocBase bloc, object? @event) => Record(bloc, $"event {@event}");

    public override void OnChange(BlocBase bloc, IChange change) => Record(bloc, change.ToString()!);

    public override void OnTransition(BlocBase bloc, ITransition transition) => Record(bloc, transition.ToString()!);

    public override void OnError(BlocBase bloc, Exception error)
    {
        Errors.Add(error);
        Record(bloc, $"error {error.Message}");
    }

    public override void OnDone(BlocBase bloc, object? @event, Exception? error)
        => Record(bloc, error is null ? $"done {@event}" : $"done {@event} with {error.Message}");

    public override void OnClose(BlocBase bloc) => Record(bloc, "close");

    private void Record(BlocBase bloc, string call)
    {
        Blocs.Add(bloc);
        Calls.Add(call);
    }
}

/// <summary>A synchronous broadcast stream controller. An error does not end it, as in Dart.</summary>
internal sealed class Subject<T> : IObservable<T>
{
    private readonly List<IObserver<T>> _observers = [];

    public bool HasListener => _observers.Count > 0;

    public void Add(params T[] values)
    {
        foreach (T value in values)
        {
            foreach (IObserver<T> observer in _observers.ToArray())
            {
                observer.OnNext(value);
            }
        }
    }

    public void AddError(Exception error)
    {
        foreach (IObserver<T> observer in _observers.ToArray())
        {
            observer.OnError(error);
        }
    }

    public void Close()
    {
        foreach (IObserver<T> observer in _observers.ToArray())
        {
            observer.OnCompleted();
        }
    }

    public IDisposable Subscribe(IObserver<T> observer)
    {
        _observers.Add(observer);
        return new Subscription(() => _observers.Remove(observer));
    }

    private sealed class Subscription(Action cancel) : IDisposable
    {
        public void Dispose() => cancel();
    }
}

/// <summary>Restores the static settings after each test.</summary>
public abstract class BlocTest : IDisposable
{
    private readonly BlocObserver _observer = Bloc.Observer;
    private readonly EventTransformer<object?> _transformer = Bloc.Transformer;

    private protected BlocTest() => Bloc.Observer = Observer;

    private protected RecordingObserver Observer { get; } = new();

    public void Dispose()
    {
        Bloc.Observer = _observer;
        Bloc.Transformer = _transformer;
        GC.SuppressFinalize(this);
    }

    /// <summary>The states a stream emits; the last item is "done" when it has ended.</summary>
    private protected static List<object> Listen<T>(IObservable<T> stream)
    {
        List<object> log = [];
        stream.Subscribe(state => log.Add(state!), onCompleted: () => log.Add("done"));
        return log;
    }

}
