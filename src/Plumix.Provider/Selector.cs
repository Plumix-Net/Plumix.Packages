// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/selector.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// The base of <see cref="Selector{TA,TS}"/>: rebuilds only when what <c>selector</c> returns changes (collections
/// are compared by their items). Dart's <c>Selector0</c>.
/// </summary>
/// <typeparam name="T">The type of the selected value.</typeparam>
public class Selector0<T> : SingleChildStatefulWidget
{
    private readonly Func<T, T, bool>? _shouldRebuild;

    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the selected value and the child.</param>
    /// <param name="selector">Computes the selected value; it may watch providers.</param>
    /// <param name="shouldRebuild">Whether the new value (second) needs a rebuild after the previous one; by
    /// default, when they are not equal.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Selector0(
        ValueWidgetBuilder<T> builder,
        Func<BuildContext, T> selector,
        Func<T, T, bool>? shouldRebuild = null,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(selector);
        Builder = builder;
        Selector = selector;
        _shouldRebuild = shouldRebuild;
    }

    /// <summary>Builds the subtree from the selected value and the child.</summary>
    public ValueWidgetBuilder<T> Builder { get; }

    /// <summary>Computes the selected value.</summary>
    public Func<BuildContext, T> Selector { get; }

    /// <inheritdoc />
    public override State CreateState() => new SelectorState();

    private sealed class SelectorState : SingleChildState<Selector0<T>>
    {
        private T? _value;
        private Widget? _cache;
        private Selector0<T>? _oldWidget;

        public override Widget BuildWithChild(BuildContext context, Widget? child)
        {
            Selector0<T> current = Widget;
            T selected = current.Selector(context);
            bool isStale = !ReferenceEquals(_oldWidget, current)
                           || (current._shouldRebuild?.Invoke(_value!, selected)
                               ?? !DeepEquality.AreEqual(_value, selected));
            if (isStale)
            {
                _value = selected;
                _oldWidget = current;
                _cache = new Builder(builderContext => current.Builder(builderContext, selected, child));
            }

            return _cache!;
        }

        public override void DebugFillProperties(DiagnosticPropertiesBuilder properties)
        {
            base.DebugFillProperties(properties);
            properties.Add(new DiagnosticsProperty<T>("value", _value));
        }
    }
}

/// <summary>
/// Watches a provided value but rebuilds only when what <c>selector</c> makes of it changes.
/// Dart's <c>Selector</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TS">The type of the selected value.</typeparam>
public class Selector<TA, TS> : Selector0<TS>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the selected value and the child.</param>
    /// <param name="selector">Computes the selected value.</param>
    /// <param name="shouldRebuild">Whether the new value (second) needs a rebuild after the previous one; by
    /// default, when they are not equal.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Selector(
        ValueWidgetBuilder<TS> builder,
        Func<BuildContext, TA, TS> selector,
        Func<TS, TS, bool>? shouldRebuild = null,
        Widget? child = null,
        Key? key = null)
        : base(
            builder,
            context => selector(
                context,
                Provider.Of<TA>(context)),
            shouldRebuild,
            child,
            key)
    {
    }
}

/// <summary>
/// Watches two provided values but rebuilds only when what <c>selector</c> makes of them changes.
/// Dart's <c>Selector2</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TS">The type of the selected value.</typeparam>
public class Selector2<TA, TB, TS> : Selector0<TS>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the selected value and the child.</param>
    /// <param name="selector">Computes the selected value.</param>
    /// <param name="shouldRebuild">Whether the new value (second) needs a rebuild after the previous one; by
    /// default, when they are not equal.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Selector2(
        ValueWidgetBuilder<TS> builder,
        Func<BuildContext, TA, TB, TS> selector,
        Func<TS, TS, bool>? shouldRebuild = null,
        Widget? child = null,
        Key? key = null)
        : base(
            builder,
            context => selector(
                context,
                Provider.Of<TA>(context),
                Provider.Of<TB>(context)),
            shouldRebuild,
            child,
            key)
    {
    }
}

/// <summary>
/// Watches three provided values but rebuilds only when what <c>selector</c> makes of them changes.
/// Dart's <c>Selector3</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
/// <typeparam name="TS">The type of the selected value.</typeparam>
public class Selector3<TA, TB, TC, TS> : Selector0<TS>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the selected value and the child.</param>
    /// <param name="selector">Computes the selected value.</param>
    /// <param name="shouldRebuild">Whether the new value (second) needs a rebuild after the previous one; by
    /// default, when they are not equal.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Selector3(
        ValueWidgetBuilder<TS> builder,
        Func<BuildContext, TA, TB, TC, TS> selector,
        Func<TS, TS, bool>? shouldRebuild = null,
        Widget? child = null,
        Key? key = null)
        : base(
            builder,
            context => selector(
                context,
                Provider.Of<TA>(context),
                Provider.Of<TB>(context),
                Provider.Of<TC>(context)),
            shouldRebuild,
            child,
            key)
    {
    }
}

/// <summary>
/// Watches four provided values but rebuilds only when what <c>selector</c> makes of them changes.
/// Dart's <c>Selector4</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
/// <typeparam name="TD">A provided type to read.</typeparam>
/// <typeparam name="TS">The type of the selected value.</typeparam>
public class Selector4<TA, TB, TC, TD, TS> : Selector0<TS>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the selected value and the child.</param>
    /// <param name="selector">Computes the selected value.</param>
    /// <param name="shouldRebuild">Whether the new value (second) needs a rebuild after the previous one; by
    /// default, when they are not equal.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Selector4(
        ValueWidgetBuilder<TS> builder,
        Func<BuildContext, TA, TB, TC, TD, TS> selector,
        Func<TS, TS, bool>? shouldRebuild = null,
        Widget? child = null,
        Key? key = null)
        : base(
            builder,
            context => selector(
                context,
                Provider.Of<TA>(context),
                Provider.Of<TB>(context),
                Provider.Of<TC>(context),
                Provider.Of<TD>(context)),
            shouldRebuild,
            child,
            key)
    {
    }
}

/// <summary>
/// Watches five provided values but rebuilds only when what <c>selector</c> makes of them changes.
/// Dart's <c>Selector5</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
/// <typeparam name="TD">A provided type to read.</typeparam>
/// <typeparam name="TE">A provided type to read.</typeparam>
/// <typeparam name="TS">The type of the selected value.</typeparam>
public class Selector5<TA, TB, TC, TD, TE, TS> : Selector0<TS>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the selected value and the child.</param>
    /// <param name="selector">Computes the selected value.</param>
    /// <param name="shouldRebuild">Whether the new value (second) needs a rebuild after the previous one; by
    /// default, when they are not equal.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Selector5(
        ValueWidgetBuilder<TS> builder,
        Func<BuildContext, TA, TB, TC, TD, TE, TS> selector,
        Func<TS, TS, bool>? shouldRebuild = null,
        Widget? child = null,
        Key? key = null)
        : base(
            builder,
            context => selector(
                context,
                Provider.Of<TA>(context),
                Provider.Of<TB>(context),
                Provider.Of<TC>(context),
                Provider.Of<TD>(context),
                Provider.Of<TE>(context)),
            shouldRebuild,
            child,
            key)
    {
    }
}

/// <summary>
/// Watches six provided values but rebuilds only when what <c>selector</c> makes of them changes.
/// Dart's <c>Selector6</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
/// <typeparam name="TD">A provided type to read.</typeparam>
/// <typeparam name="TE">A provided type to read.</typeparam>
/// <typeparam name="TF">A provided type to read.</typeparam>
/// <typeparam name="TS">The type of the selected value.</typeparam>
public class Selector6<TA, TB, TC, TD, TE, TF, TS> : Selector0<TS>
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the selected value and the child.</param>
    /// <param name="selector">Computes the selected value.</param>
    /// <param name="shouldRebuild">Whether the new value (second) needs a rebuild after the previous one; by
    /// default, when they are not equal.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Selector6(
        ValueWidgetBuilder<TS> builder,
        Func<BuildContext, TA, TB, TC, TD, TE, TF, TS> selector,
        Func<TS, TS, bool>? shouldRebuild = null,
        Widget? child = null,
        Key? key = null)
        : base(
            builder,
            context => selector(
                context,
                Provider.Of<TA>(context),
                Provider.Of<TB>(context),
                Provider.Of<TC>(context),
                Provider.Of<TD>(context),
                Provider.Of<TE>(context),
                Provider.Of<TF>(context)),
            shouldRebuild,
            child,
            key)
    {
    }
}
