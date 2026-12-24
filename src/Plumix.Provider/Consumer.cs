// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/consumer.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// Watches a provided value and builds with it; its <c>child</c> is built once and handed to every
/// rebuild. Dart's <c>Consumer</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
public class Consumer<TA> : SingleChildStatelessWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the value and the child.</param>
    /// <param name="child">The part of the subtree that does not depend on the value.</param>
    /// <param name="key">The widget key.</param>
    public Consumer(
        Func<BuildContext, TA, Widget?, Widget> builder,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
    }

    /// <summary>Builds the subtree from the value and the child.</summary>
    public Func<BuildContext, TA, Widget?, Widget> Builder { get; }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
        => Builder(
            context,
            Provider.Of<TA>(context),
            child);
}

/// <summary>
/// Watches two provided values and builds with them; its <c>child</c> is built once and handed to every
/// rebuild. Dart's <c>Consumer2</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
public class Consumer2<TA, TB> : SingleChildStatelessWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the values and the child.</param>
    /// <param name="child">The part of the subtree that does not depend on the values.</param>
    /// <param name="key">The widget key.</param>
    public Consumer2(
        Func<BuildContext, TA, TB, Widget?, Widget> builder,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
    }

    /// <summary>Builds the subtree from the values and the child.</summary>
    public Func<BuildContext, TA, TB, Widget?, Widget> Builder { get; }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
        => Builder(
            context,
            Provider.Of<TA>(context),
            Provider.Of<TB>(context),
            child);
}

/// <summary>
/// Watches three provided values and builds with them; its <c>child</c> is built once and handed to every
/// rebuild. Dart's <c>Consumer3</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
public class Consumer3<TA, TB, TC> : SingleChildStatelessWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the values and the child.</param>
    /// <param name="child">The part of the subtree that does not depend on the values.</param>
    /// <param name="key">The widget key.</param>
    public Consumer3(
        Func<BuildContext, TA, TB, TC, Widget?, Widget> builder,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
    }

    /// <summary>Builds the subtree from the values and the child.</summary>
    public Func<BuildContext, TA, TB, TC, Widget?, Widget> Builder { get; }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
        => Builder(
            context,
            Provider.Of<TA>(context),
            Provider.Of<TB>(context),
            Provider.Of<TC>(context),
            child);
}

/// <summary>
/// Watches four provided values and builds with them; its <c>child</c> is built once and handed to every
/// rebuild. Dart's <c>Consumer4</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
/// <typeparam name="TD">A provided type to read.</typeparam>
public class Consumer4<TA, TB, TC, TD> : SingleChildStatelessWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the values and the child.</param>
    /// <param name="child">The part of the subtree that does not depend on the values.</param>
    /// <param name="key">The widget key.</param>
    public Consumer4(
        Func<BuildContext, TA, TB, TC, TD, Widget?, Widget> builder,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
    }

    /// <summary>Builds the subtree from the values and the child.</summary>
    public Func<BuildContext, TA, TB, TC, TD, Widget?, Widget> Builder { get; }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
        => Builder(
            context,
            Provider.Of<TA>(context),
            Provider.Of<TB>(context),
            Provider.Of<TC>(context),
            Provider.Of<TD>(context),
            child);
}

/// <summary>
/// Watches five provided values and builds with them; its <c>child</c> is built once and handed to every
/// rebuild. Dart's <c>Consumer5</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
/// <typeparam name="TD">A provided type to read.</typeparam>
/// <typeparam name="TE">A provided type to read.</typeparam>
public class Consumer5<TA, TB, TC, TD, TE> : SingleChildStatelessWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the values and the child.</param>
    /// <param name="child">The part of the subtree that does not depend on the values.</param>
    /// <param name="key">The widget key.</param>
    public Consumer5(
        Func<BuildContext, TA, TB, TC, TD, TE, Widget?, Widget> builder,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
    }

    /// <summary>Builds the subtree from the values and the child.</summary>
    public Func<BuildContext, TA, TB, TC, TD, TE, Widget?, Widget> Builder { get; }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
        => Builder(
            context,
            Provider.Of<TA>(context),
            Provider.Of<TB>(context),
            Provider.Of<TC>(context),
            Provider.Of<TD>(context),
            Provider.Of<TE>(context),
            child);
}

/// <summary>
/// Watches six provided values and builds with them; its <c>child</c> is built once and handed to every
/// rebuild. Dart's <c>Consumer6</c>.
/// </summary>
/// <typeparam name="TA">A provided type to read.</typeparam>
/// <typeparam name="TB">A provided type to read.</typeparam>
/// <typeparam name="TC">A provided type to read.</typeparam>
/// <typeparam name="TD">A provided type to read.</typeparam>
/// <typeparam name="TE">A provided type to read.</typeparam>
/// <typeparam name="TF">A provided type to read.</typeparam>
public class Consumer6<TA, TB, TC, TD, TE, TF> : SingleChildStatelessWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the subtree from the values and the child.</param>
    /// <param name="child">The part of the subtree that does not depend on the values.</param>
    /// <param name="key">The widget key.</param>
    public Consumer6(
        Func<BuildContext, TA, TB, TC, TD, TE, TF, Widget?, Widget> builder,
        Widget? child = null,
        Key? key = null)
        : base(child, key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
    }

    /// <summary>Builds the subtree from the values and the child.</summary>
    public Func<BuildContext, TA, TB, TC, TD, TE, TF, Widget?, Widget> Builder { get; }

    /// <inheritdoc />
    public override Widget BuildWithChild(BuildContext context, Widget? child)
        => Builder(
            context,
            Provider.Of<TA>(context),
            Provider.Of<TB>(context),
            Provider.Of<TC>(context),
            Provider.Of<TD>(context),
            Provider.Of<TE>(context),
            Provider.Of<TF>(context),
            child);
}
