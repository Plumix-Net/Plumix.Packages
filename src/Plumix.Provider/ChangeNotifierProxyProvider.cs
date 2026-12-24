// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/change_notifier_provider.dart: the proxy
// providers)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// A <see cref="ChangeNotifierProvider{T}"/> whose notifier is synchronized with other providers: <c>update</c>
/// runs again whenever one it watches changes, and normally returns the same notifier with new dependencies.
/// Dart's <c>ChangeNotifierProxyProvider0</c>.
/// </summary>
/// <typeparam name="TR">The provided type.</typeparam>
public class ChangeNotifierProxyProvider0<TR> : ListenableProxyProvider0<TR> where TR : ChangeNotifier?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="create">Creates the notifier once, before the first <paramref name="update"/>.</param>
    /// <param name="update">Computes the notifier from the context and the previous notifier; called when the
    /// notifier is first read and whenever something it watches changes.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProxyProvider0(
        Func<BuildContext, TR> create,
        Func<BuildContext, TR?, TR> update,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create ?? throw new ArgumentNullException(nameof(create)),
            update: update ?? throw new ArgumentNullException(nameof(update)),
            dispose: ListenableListening.DisposeNotifier,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a notifier synchronized with another provided value.
/// Dart's <c>ChangeNotifierProxyProvider</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ChangeNotifierProxyProvider<T, TR>
    : ChangeNotifierProxyProvider0<TR> where TR : ChangeNotifier?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="create">Creates the notifier once, before the first <paramref name="update"/>.</param>
    /// <param name="update">Computes the notifier from the other value and the previous notifier; called when the
    /// notifier is first read and whenever something it watches changes.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProxyProvider(
        Func<BuildContext, TR> create,
        Func<BuildContext, T, TR?, TR> update,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            update: (context, previous) => update(
                context,
                Provider.Of<T>(context),
                previous),
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a notifier synchronized with two other provided values.
/// Dart's <c>ChangeNotifierProxyProvider2</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ChangeNotifierProxyProvider2<T, T2, TR>
    : ChangeNotifierProxyProvider0<TR> where TR : ChangeNotifier?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="create">Creates the notifier once, before the first <paramref name="update"/>.</param>
    /// <param name="update">Computes the notifier from the other values and the previous notifier; called when the
    /// notifier is first read and whenever something it watches changes.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProxyProvider2(
        Func<BuildContext, TR> create,
        Func<BuildContext, T, T2, TR?, TR> update,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            update: (context, previous) => update(
                context,
                Provider.Of<T>(context),
                Provider.Of<T2>(context),
                previous),
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a notifier synchronized with three other provided values.
/// Dart's <c>ChangeNotifierProxyProvider3</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ChangeNotifierProxyProvider3<T, T2, T3, TR>
    : ChangeNotifierProxyProvider0<TR> where TR : ChangeNotifier?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="create">Creates the notifier once, before the first <paramref name="update"/>.</param>
    /// <param name="update">Computes the notifier from the other values and the previous notifier; called when the
    /// notifier is first read and whenever something it watches changes.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProxyProvider3(
        Func<BuildContext, TR> create,
        Func<BuildContext, T, T2, T3, TR?, TR> update,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            update: (context, previous) => update(
                context,
                Provider.Of<T>(context),
                Provider.Of<T2>(context),
                Provider.Of<T3>(context),
                previous),
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a notifier synchronized with four other provided values.
/// Dart's <c>ChangeNotifierProxyProvider4</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ChangeNotifierProxyProvider4<T, T2, T3, T4, TR>
    : ChangeNotifierProxyProvider0<TR> where TR : ChangeNotifier?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="create">Creates the notifier once, before the first <paramref name="update"/>.</param>
    /// <param name="update">Computes the notifier from the other values and the previous notifier; called when the
    /// notifier is first read and whenever something it watches changes.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProxyProvider4(
        Func<BuildContext, TR> create,
        Func<BuildContext, T, T2, T3, T4, TR?, TR> update,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            update: (context, previous) => update(
                context,
                Provider.Of<T>(context),
                Provider.Of<T2>(context),
                Provider.Of<T3>(context),
                Provider.Of<T4>(context),
                previous),
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a notifier synchronized with five other provided values.
/// Dart's <c>ChangeNotifierProxyProvider5</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="T5">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ChangeNotifierProxyProvider5<T, T2, T3, T4, T5, TR>
    : ChangeNotifierProxyProvider0<TR> where TR : ChangeNotifier?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="create">Creates the notifier once, before the first <paramref name="update"/>.</param>
    /// <param name="update">Computes the notifier from the other values and the previous notifier; called when the
    /// notifier is first read and whenever something it watches changes.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProxyProvider5(
        Func<BuildContext, TR> create,
        Func<BuildContext, T, T2, T3, T4, T5, TR?, TR> update,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            update: (context, previous) => update(
                context,
                Provider.Of<T>(context),
                Provider.Of<T2>(context),
                Provider.Of<T3>(context),
                Provider.Of<T4>(context),
                Provider.Of<T5>(context),
                previous),
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a notifier synchronized with six other provided values.
/// Dart's <c>ChangeNotifierProxyProvider6</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="T5">A provided type to read.</typeparam>
/// <typeparam name="T6">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ChangeNotifierProxyProvider6<T, T2, T3, T4, T5, T6, TR>
    : ChangeNotifierProxyProvider0<TR> where TR : ChangeNotifier?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="create">Creates the notifier once, before the first <paramref name="update"/>.</param>
    /// <param name="update">Computes the notifier from the other values and the previous notifier; called when the
    /// notifier is first read and whenever something it watches changes.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the notifier at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the notifier.</param>
    /// <param name="child">The subtree that gains access to the notifier.</param>
    /// <param name="key">The widget key.</param>
    public ChangeNotifierProxyProvider6(
        Func<BuildContext, TR> create,
        Func<BuildContext, T, T2, T3, T4, T5, T6, TR?, TR> update,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            update: (context, previous) => update(
                context,
                Provider.Of<T>(context),
                Provider.Of<T2>(context),
                Provider.Of<T3>(context),
                Provider.Of<T4>(context),
                Provider.Of<T5>(context),
                Provider.Of<T6>(context),
                previous),
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}
