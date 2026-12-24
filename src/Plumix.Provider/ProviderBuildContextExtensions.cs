// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (ReadContext, WatchContext in src/provider.dart,
// SelectContext in src/inherited_provider.dart)

using Plumix.Foundation;
using Plumix.Provider;

// In the namespace of BuildContext, so that every package built on Plumix.Provider (Plumix.Bloc) shows the same
// methods without its own copy, as flutter_bloc re-exports the extensions of provider.
namespace Plumix.Widgets;

/// <summary>Reads provided values off a <see cref="BuildContext"/>.</summary>
public static class ProviderBuildContextExtensions
{
    /// <summary>
    /// Returns the value of the nearest provider of <typeparamref name="T"/> without listening to it: for event
    /// handlers and <c>create</c> callbacks. Do not call it in <c>Build</c>. Dart's <c>context.read</c>.
    /// </summary>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    /// <exception cref="ProviderNotFoundException">There is no such provider above the context.</exception>
    public static T Read<T>(this BuildContext context) => Plumix.Provider.Provider.Of<T>(context, listen: false);

    /// <summary>
    /// Like <see cref="Read{T}"/>, but returns <c>default</c> without a provider. Dart's <c>context.read&lt;T?&gt;</c>.
    /// </summary>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    public static T? ReadOrNull<T>(this BuildContext context)
        => Plumix.Provider.Provider.MaybeOf<T>(context, listen: false);

    /// <summary>
    /// Returns the value of the nearest provider of <typeparamref name="T"/> and rebuilds the widget when it
    /// changes. Call it in <c>Build</c> only. Dart's <c>context.watch</c>.
    /// </summary>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    /// <exception cref="ProviderNotFoundException">There is no such provider above the context.</exception>
    public static T Watch<T>(this BuildContext context) => Plumix.Provider.Provider.Of<T>(context);

    /// <summary>
    /// Like <see cref="Watch{T}"/>, but returns <c>default</c> without a provider. Dart's
    /// <c>context.watch&lt;T?&gt;</c>.
    /// </summary>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    public static T? WatchOrNull<T>(this BuildContext context) => Plumix.Provider.Provider.MaybeOf<T>(context);

    /// <summary>
    /// Watches only a part of a provided value: the widget rebuilds when what <paramref name="selector"/> returns
    /// changes (collections are compared by their items). Call it in <c>Build</c> only. Dart's
    /// <c>context.select</c>.
    /// </summary>
    /// <remarks><c>string name = context.Select((Person person) =&gt; person.Name);</c></remarks>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <typeparam name="TResult">The type of the part.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    /// <param name="selector">Picks the part; it must not read other providers.</param>
    /// <exception cref="ProviderNotFoundException">There is no such provider above the context.</exception>
    public static TResult Select<T, TResult>(this BuildContext context, Func<T, TResult> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        InheritedProviderScopeElement<T> scope = FindScope<T>(context)
            ?? throw new ProviderNotFoundException(typeof(T), context.Widget.GetType());
        T value = Plumix.Provider.Provider.RequireValue(scope.Value, context);
        return SelectAndDepend(
            context,
            scope,
            value,
            current => selector(Plumix.Provider.Provider.RequireValue(current, context)));
    }

    /// <summary>
    /// Like <see cref="Select{T,TResult}"/>, but passes <c>default</c> to <paramref name="selector"/> without a
    /// provider. Dart's <c>context.select((T? value) =&gt; ...)</c>.
    /// </summary>
    /// <typeparam name="T">The provided type.</typeparam>
    /// <typeparam name="TResult">The type of the part.</typeparam>
    /// <param name="context">The context of the reading widget.</param>
    /// <param name="selector">Picks the part; it must not read other providers.</param>
    public static TResult SelectOrNull<T, TResult>(this BuildContext context, Func<T?, TResult> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (FindScope<T>(context) is { } scope)
        {
            return SelectAndDepend(context, scope, scope.Value, selector);
        }

        TResult selected;
        using (ProviderDebugState.EnterSelector())
        {
            selected = selector(default);
        }

        // Rebuilds the widget when a GlobalKey moves it below a provider.
        Plumix.Provider.Provider.Depend<T>(context);
        return selected;
    }

    private static TResult SelectAndDepend<T, TResult>(
        BuildContext context,
        InheritedProviderScopeElement<T> scope,
        T value,
        Func<T, TResult> selector)
    {
        TResult selected;
        using (ProviderDebugState.EnterSelector())
        {
            selected = selector(value);
        }

        SelectorAspect<T> hasChanged = current => !DeepEquality.AreEqual(selector(current), selected);
        context.DependOnInheritedElement(scope, hasChanged);
        return selected;
    }

    private static InheritedProviderScopeElement<T>? FindScope<T>(BuildContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Widget is SliverWithKeepAliveWidget)
        {
            throw new InvalidOperationException(
                "Tried to use context.Select inside a SliverList/SliverGrid.\n"
                + "This is likely a mistake, as instead of rebuilding only the item that cares about the selected "
                + "value, this would rebuild the entire list/grid.\n"
                + "To fix, add a `Builder` or extract the content of `itemBuilder` in a separate widget.");
        }

        if (Constants.KDebugMode && !context.DebugDoingBuild && context.Widget is not LayoutBuilder)
        {
            throw new InvalidOperationException(
                "Tried to use `context.Select` outside of the `Build` method of a widget.\n"
                + "Any usage other than inside the `Build` method of a widget is not supported.");
        }

        return Plumix.Provider.Provider.FindScope<T>(context);
    }
}
