// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/provider.dart)

using System.Diagnostics.CodeAnalysis;
using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// Creates a value and exposes it to the subtree: the basic form of all providers, for values that never tell when
/// they change. Dart's <c>Provider</c>.
/// </summary>
/// <remarks>
/// <code>
/// new Provider&lt;ApiClient&gt;(
///     create: _ =&gt; new ApiClient(),
///     dispose: (_, client) =&gt; client.Dispose(),
///     child: new MyApp())
/// </code>
/// Descendants read it with <c>context.Watch&lt;ApiClient&gt;()</c>, <c>context.Read&lt;ApiClient&gt;()</c> or
/// <c>context.Select((ApiClient client) =&gt; client.BaseUri)</c>. The value is created when it is first read.
/// </remarks>
/// <typeparam name="T">The provided type; readers look it up by this exact type.</typeparam>
public class Provider<T> : InheritedProvider<T>
{
    /// <summary>Creates a value, then exposes it to the subtree.</summary>
    /// <param name="create">Creates the value, once, when it is first read (see <paramref name="lazy"/>).</param>
    /// <param name="dispose">Disposes of the value when the provider leaves the tree.</param>
    /// <param name="lazy">Pass <c>false</c> to create the value at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public Provider(
        Func<BuildContext, T> create,
        Action<BuildContext, T>? dispose = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create ?? throw new ArgumentNullException(nameof(create)),
            debugCheckInvalidValueType: Provider.CheckValueType,
            dispose: dispose,
            builder: builder,
            lazy: lazy,
            child: child,
            key: key)
    {
    }

    /// <summary>
    /// Exposes an existing value to the subtree. Do not create the value in this call: it would be created anew on
    /// every rebuild and never disposed of.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="updateShouldNotify">Whether replacing the value rebuilds the readers; by default, when the new
    /// one is not equal to the previous one.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public Provider(
        T value,
        Func<T, T, bool>? updateShouldNotify = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            value: Provider.Checked(value),
            updateShouldNotify: updateShouldNotify,
            builder: builder,
            child: child,
            key: key)
    {
    }

    /// <summary>The same as <see cref="Provider.Of{T}"/>.</summary>
    /// <param name="context">The context of the reading widget.</param>
    /// <param name="listen">Whether the widget rebuilds when the value changes.</param>
    public static T Of(BuildContext context, bool listen = true) => Provider.Of<T>(context, listen);

    /// <summary>The same as <see cref="Provider.MaybeOf{T}"/>.</summary>
    /// <param name="context">The context of the reading widget.</param>
    /// <param name="listen">Whether the widget rebuilds when the value changes.</param>
    public static T? MaybeOf(BuildContext context, bool listen = true) => Provider.MaybeOf<T>(context, listen);
}

/// <summary>The static members of Dart's <c>Provider</c>: they work with every kind of provider.</summary>
public static class Provider
{
    /// <summary>
    /// Checks every value a <see cref="Provider{T}"/> or a proxy provider exposes; takes the provided type and the
    /// value. By default it rejects listenables and streams, which those providers would not follow. Set it to
    /// <c>null</c> to allow them.
    /// </summary>
    public static Action<Type, object?>? DebugCheckInvalidValueType { get; set; } = RejectListenables;

    /// <summary>
    /// Returns the value of the nearest provider of <typeparamref name="T"/> above <paramref name="context"/>.
    /// </summary>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    /// <param name="listen">
    /// Whether the widget rebuilds when the value changes. Pass <c>false</c> in event handlers and in the
    /// <c>create</c> callback of another provider.
    /// </param>
    /// <exception cref="ProviderNotFoundException">There is no such provider above the context.</exception>
    /// <exception cref="ProviderNullException">It holds <c>null</c>; see <see cref="MaybeOf{T}"/>.</exception>
    public static T Of<T>(BuildContext context, bool listen = true)
    {
        if (!TryRead(context, listen, out T? value))
        {
            throw new ProviderNotFoundException(typeof(T), context.Widget.GetType());
        }

        return RequireValue(value, context);
    }

    /// <summary>
    /// Like <see cref="Of{T}"/>, but returns <c>default</c> when there is no such provider or it holds <c>null</c>.
    /// Dart's <c>Provider.of&lt;T?&gt;</c>.
    /// </summary>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    /// <param name="listen">Whether the widget rebuilds when the value changes.</param>
    public static T? MaybeOf<T>(BuildContext context, bool listen = true)
        => TryRead(context, listen, out T? value) ? value : default;

    internal static void CheckValueType<T>(T value) => DebugCheckInvalidValueType?.Invoke(typeof(T), value);

    internal static T Checked<T>(T value)
    {
        CheckValueType(value);
        return value;
    }

    /// <summary>
    /// A reference type cannot say at run time that it is nullable, so <c>null</c> is always an error there; a
    /// provider of <c>int?</c> may hold it.
    /// </summary>
    internal static T RequireValue<T>(T? value, BuildContext context)
        => value is null && !typeof(T).IsValueType
            ? throw new ProviderNullException(typeof(T), context.Widget.GetType())
            : value!;

    internal static InheritedProviderScopeElement<T>? FindScope<T>(BuildContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (ProviderDebugState.IsSelecting)
        {
            throw new InvalidOperationException(
                "Cannot call context.Read/Watch/Select inside the callback of a context.Select");
        }

        return context.GetElementForInheritedWidgetOfExactType<InheritedProviderScope<T>>()
            as InheritedProviderScopeElement<T>;
    }

    /// <summary>
    /// Registers the dependency by type rather than on the element found, so that a widget which found nothing
    /// rebuilds when a <see cref="GlobalKey"/> moves it below a provider.
    /// </summary>
    internal static void Depend<T>(BuildContext context)
        => context.DependOnInheritedWidgetOfExactType<InheritedProviderScope<T>>();

    private static bool TryRead<T>(BuildContext context, bool listen, out T? value)
    {
        InheritedProviderScopeElement<T>? scope = FindScope<T>(context);
        if (listen)
        {
            if (Constants.KDebugMode && context.Owner?.DebugBuilding != true && !ProviderDebugState.IsInUpdate)
            {
                throw new InvalidOperationException(
                    "Tried to listen to a value exposed with provider, from outside of the widget tree.\n"
                    + "This is likely caused by an event handler (like a button's onPressed) that called\n"
                    + "Provider.Of without passing `listen: false`, or context.Watch.\n\n"
                    + $"To fix, write context.Read<{typeof(T).Name}>().\n\n"
                    + "It is unsupported because it may pointlessly rebuild the widget associated to the\n"
                    + "event handler, when the widget tree doesn't care about the value.\n\n"
                    + $"The context used was: {context}");
            }

            Depend<T>(context);
        }

        value = scope is null ? default : scope.Value;
        return scope is not null;
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075",
        Justification = "Only makes a mistake visible: with the interface trimmed away the check passes.")]
    private static void RejectListenables(Type type, object? value)
    {
        bool isListenable = value is IListenable
                            || (value is not null && Array.Exists(
                                value.GetType().GetInterfaces(),
                                candidate => candidate.IsGenericType
                                             && candidate.GetGenericTypeDefinition() == typeof(IObservable<>)));
        if (isListenable)
        {
            throw new FlutterError(
                $"Tried to use Provider with a subtype of Listenable/Stream ({type.Name}).\n"
                + "This is likely a mistake, as Provider will not automatically update dependents\n"
                + $"when {type.Name} is updated. Instead, consider changing Provider for more specific\n"
                + "implementation that handles the update mechanism, such as:\n\n"
                + "- ListenableProvider\n"
                + "- ChangeNotifierProvider\n"
                + "- ValueListenableProvider\n"
                + "- StreamProvider\n\n"
                + "Alternatively, if you are making your own provider, consider using InheritedProvider.\n\n"
                + "If you think that this is not an error, you can disable this check by setting\n"
                + "Provider.DebugCheckInvalidValueType to `null` before running the app.");
        }
    }
}

/// <summary>
/// Thrown when a provider was found but holds <c>null</c>. Read it with <see cref="Provider.MaybeOf{T}"/> if that is
/// expected. Dart's <c>ProviderNullException</c>.
/// </summary>
/// <param name="valueType">The type of the value being retrieved.</param>
/// <param name="widgetType">The type of the widget requesting the value.</param>
[SuppressMessage("Design", "CA1032", Justification = "The exception makes no sense without the two types.")]
public sealed class ProviderNullException(Type valueType, Type widgetType) : Exception(
    $"The widget {widgetType.Name} tried to read Provider<{valueType.Name}> but the matching provider returned null.\n"
    + $"To allow null, read it with Provider.MaybeOf<{valueType.Name}>, context.WatchOrNull or context.ReadOrNull.")
{
    /// <summary>The type of the value being retrieved.</summary>
    public Type ValueType { get; } = valueType;

    /// <summary>The type of the widget requesting the value.</summary>
    public Type WidgetType { get; } = widgetType;
}

/// <summary>
/// Thrown when there is no provider of the requested type above the context. Dart's <c>ProviderNotFoundException</c>.
/// </summary>
/// <param name="valueType">The type of the value being retrieved.</param>
/// <param name="widgetType">The type of the widget requesting the value.</param>
[SuppressMessage("Design", "CA1032", Justification = "The exception makes no sense without the two types.")]
public sealed class ProviderNotFoundException(Type valueType, Type widgetType) : Exception(
    $"""
     Could not find the correct Provider<{valueType.Name}> above this {widgetType.Name} Widget

     This happens because you used a `BuildContext` that does not include the provider
     of your choice. There are a few common scenarios:

     - You added a new provider and performed a hot reload. To fix, restart the app.

     - The provider you are trying to read is in a different route.
       Providers are "scoped". So if you insert a provider inside a route, then
       other routes will not be able to access that provider.

     - The provider was registered under another type, such as an interface.
       Providers are looked up by the exact type argument.

     - You used a `BuildContext` that is an ancestor of the provider you are trying to read.
       Make sure that {widgetType.Name} is under your MultiProvider/Provider<{valueType.Name}>.
       This usually happens when you are creating a provider and trying to read it immediately:
       pass `builder: (context, child) => ...` instead of `child`, its context has access to the provider.
     """)
{
    /// <summary>The type of the value being retrieved.</summary>
    public Type ValueType { get; } = valueType;

    /// <summary>The type of the widget requesting the value.</summary>
    public Type WidgetType { get; } = widgetType;
}
