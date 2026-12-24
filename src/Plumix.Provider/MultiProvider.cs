// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (MultiProvider in src/provider.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// Merges multiple providers into a single linear list, so they need not be nested by hand; the first one is the
/// outermost, and each can read those before it. Dart's <c>MultiProvider</c>.
/// </summary>
/// <remarks>
/// <code>
/// new MultiProvider(
///     providers:
///     [
///         new Provider&lt;ApiClient&gt;(create: _ =&gt; new ApiClient()),
///         new ChangeNotifierProvider&lt;Cart&gt;(create: context =&gt; new Cart(context.Read&lt;ApiClient&gt;())),
///     ],
///     child: new MyApp())
/// </code>
/// </remarks>
public class MultiProvider : Nested
{
    /// <summary>Creates the widget.</summary>
    /// <param name="providers">The providers, outermost first; at least one.</param>
    /// <param name="child">The subtree that gains access to all of them.</param>
    /// <param name="builder">Builds the subtree with a context that can already read all of them.</param>
    /// <param name="key">The widget key.</param>
    public MultiProvider(
        IReadOnlyList<ISingleChildWidget> providers,
        Widget? child = null,
        TransitionBuilder? builder = null,
        Key? key = null)
        : base(
            Collapse(providers),
            builder is null ? child : new Builder(context => builder(context, child)),
            key)
    {
    }

    /// <summary>
    /// Builds the leading <see cref="InheritedProvider{T}"/>s in one step: they need no element of their own, which
    /// halves the depth of the tree.
    /// </summary>
    private static IReadOnlyList<ISingleChildWidget> Collapse(IReadOnlyList<ISingleChildWidget> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        List<IInheritedProvider> leading = [.. providers.TakeWhile(static item => item is IInheritedProvider)
            .Cast<IInheritedProvider>()];
        if (leading.Count == 0)
        {
            return providers;
        }

        var collapsed = new SingleChildBuilder((_, child) =>
        {
            Widget? current = child;
            for (int i = leading.Count - 1; i >= 0; i--)
            {
                current = leading[i].BuildProvider(current, ((Widget)leading[i]).Key);
            }

            return current!;
        });
        return [collapsed, .. providers.Skip(leading.Count)];
    }
}
