// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/listenable_provider.dart,
// src/change_notifier_provider.dart, src/value_listenable_provider.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// Listens to an <see cref="IListenable"/>, exposes it to the subtree and rebuilds the readers whenever it
/// notifies. Dart's <c>ListenableProvider</c>.
/// </summary>
/// <typeparam name="T">The provided type.</typeparam>
public class ListenableProvider<T> : InheritedProvider<T> where T : IListenable?
{
    /// <summary>Creates a listenable, then exposes it to the subtree.</summary>
    /// <param name="create">Creates the listenable, once, when it is first read.</param>
    /// <param name="dispose">Disposes of the listenable when the provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to create the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProvider(
        Func<BuildContext, T> create,
        Action<BuildContext, T>? dispose = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create ?? throw new ArgumentNullException(nameof(create)),
            startListening: ListenableListening.Start,
            dispose: dispose,
            builder: builder,
            lazy: lazy,
            child: child,
            key: key)
    {
    }

    /// <summary>Exposes an existing listenable to the subtree and never disposes of it.</summary>
    /// <param name="value">The listenable.</param>
    /// <param name="updateShouldNotify">Whether replacing the listenable rebuilds the readers; by default, when the
    /// new one is not equal to the previous one.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProvider(
        T value,
        Func<T, T, bool>? updateShouldNotify = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            value: value,
            updateShouldNotify: updateShouldNotify,
            startListening: ListenableListening.Start,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// A <see cref="ListenableProvider{T}"/> for a <see cref="ChangeNotifier"/>, which it disposes of by itself.
/// Dart's <c>ChangeNotifierProvider</c>.
/// </summary>
/// <remarks>
/// <code>
/// new ChangeNotifierProvider&lt;Counter&gt;(
///     create: _ =&gt; new Counter(),
///     child: new MyApp())
/// </code>
/// </remarks>
/// <typeparam name="T">The provided type.</typeparam>
public class ChangeNotifierProvider<T> : ListenableProvider<T> where T : ChangeNotifier?
{
    /// <summary>
    /// Creates a notifier, exposes it to the subtree and disposes of it when the provider leaves the tree.
    /// </summary>
    /// <param name="create">Creates the notifier, once, when it is first read.</param>
    /// <param name="lazy">Pass <c>false</c> to create the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProvider(
        Func<BuildContext, T> create,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(create, ListenableListening.DisposeNotifier, lazy, builder, child, key)
    {
    }

    /// <summary>Exposes an existing notifier to the subtree and never disposes of it.</summary>
    /// <param name="value">The notifier.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProvider(
        T value,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(value: value, builder: builder, child: child, key: key)
    {
    }
}

/// <summary>
/// Listens to an <see cref="IValueListenable{T}"/> and exposes its current value.
/// Dart's <c>ValueListenableProvider.value</c>, the only constructor it has.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public class ValueListenableProvider<T> : SingleChildStatelessWidget
{
    private readonly IValueListenable<T> _valueListenable;
    private readonly Func<T, T, bool>? _updateShouldNotify;

    /// <summary>Creates the provider.</summary>
    /// <param name="value">The listenable whose value is exposed; the provider never disposes of it.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ValueListenableProvider(
        IValueListenable<T> value,
        Func<T, T, bool>? updateShouldNotify = null,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(value);
        _valueListenable = value;
        _updateShouldNotify = updateShouldNotify;
    }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
        => new ValueListenableBuilder<T>(
            _valueListenable,
            (_, value, _) => new Provider<T>(value: value, updateShouldNotify: _updateShouldNotify, child: child));

    /// <inheritdoc />
    public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
    {
        base.DebugFillProperties(properties);
        properties.Add(new DiagnosticsProperty<T>("value", _valueListenable.Value));
    }
}

internal static class ListenableListening
{
    public static Action Start<T>(IInheritedContext<T> context, T value) where T : IListenable?
    {
        if (value is null)
        {
            return static () => { };
        }

        Action listener = context.MarkNeedsNotifyDependents;
        value.AddListener(listener);
        return () => value.RemoveListener(listener);
    }

    public static void DisposeNotifier<T>(BuildContext context, T notifier) where T : ChangeNotifier?
        => notifier?.Dispose();
}
