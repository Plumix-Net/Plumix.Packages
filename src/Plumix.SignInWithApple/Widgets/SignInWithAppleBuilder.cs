// Dart parity source (reference): pub.dev/packages/sign_in_with_apple 8.2.0,
// lib/src/widgets/sign_in_with_apple_builder.dart (approximate)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.SignInWithApple;

/// <summary>
/// Builds one of two widgets by whether Sign in with Apple is available; until that is known, the fallback. Equivalent
/// to <c>SignInWithAppleBuilder</c>.
/// </summary>
public class SignInWithAppleBuilder : StatefulWidget
{
    /// <summary>Creates the widget.</summary>
    /// <param name="builder">Builds the UI when Sign in with Apple is available.</param>
    /// <param name="fallbackBuilder">Builds the UI when it is not; an empty box when null.</param>
    /// <param name="key">The widget's key.</param>
    public SignInWithAppleBuilder(WidgetBuilder builder, WidgetBuilder? fallbackBuilder = null, Key? key = null)
        : base(key)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Builder = builder;
        FallbackBuilder = fallbackBuilder ?? (static _ => SizedBox.Shrink());
    }

    /// <summary>Builds the UI when Sign in with Apple is available.</summary>
    public WidgetBuilder Builder { get; }

    /// <summary>Builds the UI when Sign in with Apple is not available.</summary>
    public WidgetBuilder FallbackBuilder { get; }

    /// <inheritdoc />
    public override State CreateState() => new SignInWithAppleBuilderState();

    internal Widget Build(BuildContext context, AsyncSnapshot<bool> isAvailable) =>
        isAvailable is { HasData: true, Data: true } ? Builder(context) : FallbackBuilder(context);

    private sealed class SignInWithAppleBuilderState : State<SignInWithAppleBuilder>
    {
        private Task<bool>? _isAvailable;

        public override void InitState()
        {
            base.InitState();
            _isAvailable = SignInWithApple.IsAvailableAsync();
        }

        public override Widget Build(BuildContext context) =>
            new FutureBuilder<bool>(_isAvailable, (context, snapshot) => Widget.Build(context, snapshot));
    }
}
