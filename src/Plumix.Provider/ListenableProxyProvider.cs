// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/listenable_provider.dart: the proxy providers)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// A <see cref="ListenableProvider{T}"/> whose listenable is computed from other providers: <c>update</c> runs
/// again whenever one it watches changes.
/// Dart's <c>ListenableProxyProvider0</c>.
/// </summary>
/// <typeparam name="TR">The provided type.</typeparam>
public class ListenableProxyProvider0<TR> : InheritedProvider<TR> where TR : IListenable?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the listenable from the context and the previous listenable; called when the
    /// listenable is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the listenable once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a listenable that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProxyProvider0(
        Func<BuildContext, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Func<TR, TR, bool>? updateShouldNotify = null,
        Action<BuildContext, TR>? dispose = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            update: update ?? throw new ArgumentNullException(nameof(update)),
            updateShouldNotify: updateShouldNotify,
            startListening: ListenableListening.Start,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a listenable computed from another provided value.
/// Dart's <c>ListenableProxyProvider</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ListenableProxyProvider<T, TR> : ListenableProxyProvider0<TR> where TR : IListenable?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the listenable from the other value and the previous listenable; called when the
    /// listenable is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the listenable once, before the first <paramref name="update"/>.</param>
    /// <param name="dispose">Disposes of a listenable that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProxyProvider(
        Func<BuildContext, T, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Action<BuildContext, TR>? dispose = null,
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
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a listenable computed from two other provided values.
/// Dart's <c>ListenableProxyProvider2</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ListenableProxyProvider2<T, T2, TR> : ListenableProxyProvider0<TR> where TR : IListenable?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the listenable from the other values and the previous listenable; called when the
    /// listenable is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the listenable once, before the first <paramref name="update"/>.</param>
    /// <param name="dispose">Disposes of a listenable that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProxyProvider2(
        Func<BuildContext, T, T2, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Action<BuildContext, TR>? dispose = null,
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
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a listenable computed from three other provided values.
/// Dart's <c>ListenableProxyProvider3</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ListenableProxyProvider3<T, T2, T3, TR> : ListenableProxyProvider0<TR> where TR : IListenable?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the listenable from the other values and the previous listenable; called when the
    /// listenable is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the listenable once, before the first <paramref name="update"/>.</param>
    /// <param name="dispose">Disposes of a listenable that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProxyProvider3(
        Func<BuildContext, T, T2, T3, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Action<BuildContext, TR>? dispose = null,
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
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a listenable computed from four other provided values.
/// Dart's <c>ListenableProxyProvider4</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ListenableProxyProvider4<T, T2, T3, T4, TR> : ListenableProxyProvider0<TR> where TR : IListenable?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the listenable from the other values and the previous listenable; called when the
    /// listenable is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the listenable once, before the first <paramref name="update"/>.</param>
    /// <param name="dispose">Disposes of a listenable that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProxyProvider4(
        Func<BuildContext, T, T2, T3, T4, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Action<BuildContext, TR>? dispose = null,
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
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a listenable computed from five other provided values.
/// Dart's <c>ListenableProxyProvider5</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="T5">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ListenableProxyProvider5<T, T2, T3, T4, T5, TR> : ListenableProxyProvider0<TR> where TR : IListenable?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the listenable from the other values and the previous listenable; called when the
    /// listenable is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the listenable once, before the first <paramref name="update"/>.</param>
    /// <param name="dispose">Disposes of a listenable that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProxyProvider5(
        Func<BuildContext, T, T2, T3, T4, T5, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Action<BuildContext, TR>? dispose = null,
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
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a listenable computed from six other provided values.
/// Dart's <c>ListenableProxyProvider6</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="T5">A provided type to read.</typeparam>
/// <typeparam name="T6">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ListenableProxyProvider6<T, T2, T3, T4, T5, T6, TR> : ListenableProxyProvider0<TR> where TR : IListenable?
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the listenable from the other values and the previous listenable; called when the
    /// listenable is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the listenable once, before the first <paramref name="update"/>.</param>
    /// <param name="dispose">Disposes of a listenable that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the listenable at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the listenable.</param>
    /// <param name="child">The subtree that gains access to the listenable.</param>
    /// <param name="key">The widget key.</param>
    public ListenableProxyProvider6(
        Func<BuildContext, T, T2, T3, T4, T5, T6, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Action<BuildContext, TR>? dispose = null,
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
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}
