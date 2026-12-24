// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/proxy_provider.dart: the proxy providers)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// A provider whose value is computed from other providers: <c>update</c> runs again whenever one it watches
/// changes.
/// Dart's <c>ProxyProvider0</c>.
/// </summary>
/// <typeparam name="TR">The provided type.</typeparam>
public class ProxyProvider0<TR> : InheritedProvider<TR>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the value from the context and the previous value; called when the
    /// value is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the value once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a value that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ProxyProvider0(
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
            debugCheckInvalidValueType: Provider.CheckValueType,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a value computed from another provided value.
/// Dart's <c>ProxyProvider</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ProxyProvider<T, TR> : ProxyProvider0<TR>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the value from the other value and the previous value; called when the
    /// value is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the value once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a value that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ProxyProvider(
        Func<BuildContext, T, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Func<TR, TR, bool>? updateShouldNotify = null,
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
            updateShouldNotify: updateShouldNotify,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a value computed from two other provided values.
/// Dart's <c>ProxyProvider2</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ProxyProvider2<T, T2, TR> : ProxyProvider0<TR>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the value from the other values and the previous value; called when the
    /// value is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the value once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a value that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ProxyProvider2(
        Func<BuildContext, T, T2, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Func<TR, TR, bool>? updateShouldNotify = null,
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
            updateShouldNotify: updateShouldNotify,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a value computed from three other provided values.
/// Dart's <c>ProxyProvider3</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ProxyProvider3<T, T2, T3, TR> : ProxyProvider0<TR>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the value from the other values and the previous value; called when the
    /// value is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the value once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a value that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ProxyProvider3(
        Func<BuildContext, T, T2, T3, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Func<TR, TR, bool>? updateShouldNotify = null,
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
            updateShouldNotify: updateShouldNotify,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a value computed from four other provided values.
/// Dart's <c>ProxyProvider4</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ProxyProvider4<T, T2, T3, T4, TR> : ProxyProvider0<TR>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the value from the other values and the previous value; called when the
    /// value is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the value once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a value that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ProxyProvider4(
        Func<BuildContext, T, T2, T3, T4, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Func<TR, TR, bool>? updateShouldNotify = null,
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
            updateShouldNotify: updateShouldNotify,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a value computed from five other provided values.
/// Dart's <c>ProxyProvider5</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="T5">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ProxyProvider5<T, T2, T3, T4, T5, TR> : ProxyProvider0<TR>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the value from the other values and the previous value; called when the
    /// value is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the value once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a value that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ProxyProvider5(
        Func<BuildContext, T, T2, T3, T4, T5, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Func<TR, TR, bool>? updateShouldNotify = null,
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
            updateShouldNotify: updateShouldNotify,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Exposes a value computed from six other provided values.
/// Dart's <c>ProxyProvider6</c>.
/// </summary>
/// <typeparam name="T">A provided type to read.</typeparam>
/// <typeparam name="T2">A provided type to read.</typeparam>
/// <typeparam name="T3">A provided type to read.</typeparam>
/// <typeparam name="T4">A provided type to read.</typeparam>
/// <typeparam name="T5">A provided type to read.</typeparam>
/// <typeparam name="T6">A provided type to read.</typeparam>
/// <typeparam name="TR">The provided type.</typeparam>
public class ProxyProvider6<T, T2, T3, T4, T5, T6, TR> : ProxyProvider0<TR>
{
    /// <summary>Creates the provider.</summary>
    /// <param name="update">Computes the value from the other values and the previous value; called when the
    /// value is first read and whenever something it watches changes.</param>
    /// <param name="create">Creates the value once, before the first <paramref name="update"/>.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="dispose">Disposes of a value that was replaced or whose provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to compute the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public ProxyProvider6(
        Func<BuildContext, T, T2, T3, T4, T5, T6, TR?, TR> update,
        Func<BuildContext, TR>? create = null,
        Func<TR, TR, bool>? updateShouldNotify = null,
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
            updateShouldNotify: updateShouldNotify,
            dispose: dispose,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}
