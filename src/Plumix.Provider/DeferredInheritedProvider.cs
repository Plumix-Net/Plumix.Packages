// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/deferred_inherited_provider.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// Listens to <paramref name="controller"/> and calls <paramref name="setState"/> with every new value; the first
/// time it must do so before returning (check <see cref="IInheritedContext{T}.HasValue"/>).
/// Dart's <c>DeferredStartListening</c>.
/// </summary>
/// <typeparam name="TController">The object listened to.</typeparam>
/// <typeparam name="TResult">The exposed type.</typeparam>
/// <param name="context">The place in the tree where the value is provided.</param>
/// <param name="setState">Publishes a value; readers rebuild when it differs from the previous one.</param>
/// <param name="controller">The object to listen to.</param>
/// <param name="value">The value published so far, if any.</param>
/// <returns>A callback that stops listening.</returns>
public delegate Action DeferredStartListening<in TController, TResult>(
    IInheritedContext<TResult> context,
    Action<TResult> setState,
    TController controller,
    TResult? value);

/// <summary>
/// An <see cref="InheritedProvider{T}"/> that listens to one object and exposes what it produces, as
/// <see cref="StreamProvider{T}"/> listens to a stream and exposes its latest value.
/// Dart's <c>DeferredInheritedProvider</c>.
/// </summary>
/// <typeparam name="TController">The object listened to.</typeparam>
/// <typeparam name="TResult">The exposed type.</typeparam>
public class DeferredInheritedProvider<TController, TResult> : InheritedProvider<TResult>
{
    /// <summary>Creates an object, listens to it and exposes its value.</summary>
    /// <param name="create">Creates the object, once, when the value is first read.</param>
    /// <param name="startListening">Subscribes to the object; returns the unsubscriber.</param>
    /// <param name="dispose">Disposes of the object when the provider leaves the tree.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="lazy">Pass <c>false</c> to create the object at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public DeferredInheritedProvider(
        Func<BuildContext, TController> create,
        DeferredStartListening<TController, TResult> startListening,
        Action<BuildContext, TController>? dispose = null,
        Func<TResult, TResult, bool>? updateShouldNotify = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            new CreateDeferredDelegate<TController, TResult>(
                create ?? throw new ArgumentNullException(nameof(create)),
                dispose,
                updateShouldNotify,
                startListening ?? throw new ArgumentNullException(nameof(startListening))),
            builder,
            lazy,
            child,
            key)
    {
    }

    /// <summary>Listens to an existing object and exposes its value. The object is not disposed of.</summary>
    /// <param name="value">The object to listen to.</param>
    /// <param name="startListening">Subscribes to the object; returns the unsubscriber.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="lazy">Pass <c>false</c> to start listening at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public DeferredInheritedProvider(
        TController value,
        DeferredStartListening<TController, TResult> startListening,
        Func<TResult, TResult, bool>? updateShouldNotify = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            new ValueDeferredDelegate<TController, TResult>(
                value,
                updateShouldNotify,
                startListening ?? throw new ArgumentNullException(nameof(startListening))),
            builder,
            lazy,
            child,
            key)
    {
    }
}
