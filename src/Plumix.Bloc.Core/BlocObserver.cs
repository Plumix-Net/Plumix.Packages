// Dart parity source (reference): pub.dev/packages/bloc 9.2.1 (src/bloc_observer.dart)

namespace Plumix.Bloc;

/// <summary>
/// Watches every bloc and cubit of the app: set one to <see cref="Bloc.Observer"/>. Dart's <c>BlocObserver</c>.
/// </summary>
/// <remarks>An exception thrown by an observer reaches the bloc that called it, as in Dart.</remarks>
public abstract class BlocObserver
{
    /// <summary>Called when a bloc is created, before its own constructor runs.</summary>
    /// <param name="bloc">The bloc or cubit.</param>
    public virtual void OnCreate(BlocBase bloc)
    {
    }

    /// <summary>Called when an event is added, before it is processed.</summary>
    /// <param name="bloc">The bloc.</param>
    /// <param name="event">The event.</param>
    public virtual void OnEvent(BlocBase bloc, object? @event)
    {
    }

    /// <summary>Called before the state of a bloc or cubit changes.</summary>
    /// <param name="bloc">The bloc or cubit.</param>
    /// <param name="change">The current state and the next one.</param>
    public virtual void OnChange(BlocBase bloc, IChange change)
    {
    }

    /// <summary>Called when an event handler emits, before <see cref="OnChange"/>.</summary>
    /// <param name="bloc">The bloc.</param>
    /// <param name="transition">The event, the current state and the next one.</param>
    public virtual void OnTransition(BlocBase bloc, ITransition transition)
    {
    }

    /// <summary>Called for every error of a bloc or cubit.</summary>
    /// <param name="bloc">The bloc or cubit.</param>
    /// <param name="error">The error.</param>
    public virtual void OnError(BlocBase bloc, Exception error)
    {
    }

    /// <summary>Called when an event handler has ended.</summary>
    /// <param name="bloc">The bloc.</param>
    /// <param name="event">The event.</param>
    /// <param name="error">The error the handler ended with, if any.</param>
    public virtual void OnDone(BlocBase bloc, object? @event, Exception? error)
    {
    }

    /// <summary>Called when a bloc or cubit is closed, just before its stream ends.</summary>
    /// <param name="bloc">The bloc or cubit.</param>
    public virtual void OnClose(BlocBase bloc)
    {
    }
}

/// <summary>Passes everything on to several observers, in order. Dart's <c>MultiBlocObserver</c>.</summary>
/// <param name="observers">The observers.</param>
public class MultiBlocObserver(IReadOnlyList<BlocObserver> observers) : BlocObserver
{
    /// <summary>The observers.</summary>
    public IReadOnlyList<BlocObserver> Observers { get; } = observers;

    /// <inheritdoc />
    public override void OnCreate(BlocBase bloc)
    {
        foreach (BlocObserver observer in Observers)
        {
            observer.OnCreate(bloc);
        }
    }

    /// <inheritdoc />
    public override void OnEvent(BlocBase bloc, object? @event)
    {
        foreach (BlocObserver observer in Observers)
        {
            observer.OnEvent(bloc, @event);
        }
    }

    /// <inheritdoc />
    public override void OnChange(BlocBase bloc, IChange change)
    {
        foreach (BlocObserver observer in Observers)
        {
            observer.OnChange(bloc, change);
        }
    }

    /// <inheritdoc />
    public override void OnTransition(BlocBase bloc, ITransition transition)
    {
        foreach (BlocObserver observer in Observers)
        {
            observer.OnTransition(bloc, transition);
        }
    }

    /// <inheritdoc />
    public override void OnError(BlocBase bloc, Exception error)
    {
        foreach (BlocObserver observer in Observers)
        {
            observer.OnError(bloc, error);
        }
    }

    /// <inheritdoc />
    public override void OnDone(BlocBase bloc, object? @event, Exception? error)
    {
        foreach (BlocObserver observer in Observers)
        {
            observer.OnDone(bloc, @event, error);
        }
    }

    /// <inheritdoc />
    public override void OnClose(BlocBase bloc)
    {
        foreach (BlocObserver observer in Observers)
        {
            observer.OnClose(bloc);
        }
    }
}
