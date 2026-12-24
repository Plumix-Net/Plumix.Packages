// Dart parity source (reference): pub.dev/packages/bloc 9.2.1 (src/change.dart, src/transition.dart)

namespace Plumix.Bloc;

/// <summary>
/// A <see cref="Change{TState}"/> without its state type, for a <see cref="BlocObserver"/>.
/// Dart's <c>Change&lt;dynamic&gt;</c>.
/// </summary>
public interface IChange
{
    /// <summary>The state at the time of the change.</summary>
    object? CurrentState { get; }

    /// <summary>The state that follows.</summary>
    object? NextState { get; }
}

/// <summary>
/// A <see cref="Transition{TEvent,TState}"/> without its types, for a <see cref="BlocObserver"/>.
/// Dart's <c>Transition&lt;dynamic, dynamic&gt;</c>.
/// </summary>
public interface ITransition : IChange
{
    /// <summary>The event that caused the change.</summary>
    object? Event { get; }
}

/// <summary>The change from one state to another. Dart's <c>Change</c>.</summary>
/// <typeparam name="TState">The type of the states.</typeparam>
/// <param name="CurrentState">The state at the time of the change.</param>
/// <param name="NextState">The state that follows.</param>
public record Change<TState>(TState CurrentState, TState NextState) : IChange
{
    object? IChange.CurrentState => CurrentState;

    object? IChange.NextState => NextState;

    /// <inheritdoc />
    public override string ToString() => $"Change {{ currentState: {CurrentState}, nextState: {NextState} }}";
}

/// <summary>A change together with the event that caused it. Dart's <c>Transition</c>.</summary>
/// <typeparam name="TEvent">The type of the event.</typeparam>
/// <typeparam name="TState">The type of the states.</typeparam>
/// <param name="CurrentState">The state at the time of the change.</param>
/// <param name="Event">The event that caused the change.</param>
/// <param name="NextState">The state that follows.</param>
public record Transition<TEvent, TState>(TState CurrentState, TEvent Event, TState NextState)
    : Change<TState>(CurrentState, NextState), ITransition
{
    object? ITransition.Event => Event;

    /// <inheritdoc />
    public override string ToString()
        => $"Transition {{ currentState: {CurrentState}, event: {Event}, nextState: {NextState} }}";
}
