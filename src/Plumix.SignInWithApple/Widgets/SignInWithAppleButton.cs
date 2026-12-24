// Dart parity source (reference): pub.dev/packages/sign_in_with_apple 8.2.0,
// lib/src/widgets/sign_in_with_apple_button.dart (approximate)

using Plumix.Cupertino;
using Plumix.Foundation;
using Plumix.Rendering;
using Plumix.UI;
using Plumix.Widgets;

namespace Plumix.SignInWithApple;

/// <summary>
/// The style of a <see cref="SignInWithAppleButton"/>, per Apple's guidelines. Equivalent to
/// <c>SignInWithAppleButtonStyle</c>.
/// </summary>
public enum SignInWithAppleButtonStyle
{
    /// <summary>A black button with white text and a white icon.</summary>
    Black,

    /// <summary>A white button with black text and a black icon.</summary>
    White,

    /// <summary>A white button with a black outline.</summary>
    WhiteOutlined
}

/// <summary>
/// Where a <see cref="SignInWithAppleButton"/> has the Apple logo. Equivalent to <c>SignInWithAppleIconAlignment</c>.
/// </summary>
public enum SignInWithAppleIconAlignment
{
    /// <summary>Centered together with the text.</summary>
    Center,

    /// <summary>On the left side; the text is centered.</summary>
    Left
}

/// <summary>
/// A "Sign in with Apple" button according to Apple's guidelines
/// (developer.apple.com/design/human-interface-guidelines/sign-in-with-apple). It takes the width its parent allows.
/// Equivalent to <c>SignInWithAppleButton</c>.
/// </summary>
public class SignInWithAppleButton : StatelessWidget
{
    // The logo's box relative to the button's height
    private const double AppleIconSizeScale = 28.0 / 44.0;

    private static readonly Color BlackColor = new(0xFF000000);
    private static readonly Color WhiteColor = new(0xFFFFFFFF);

    /// <summary>Creates the button.</summary>
    /// <param name="onPressed">Called when the button is pressed; null disables it.</param>
    /// <param name="text">The text next to the logo.</param>
    /// <param name="height">The button's height; Apple's guidelines say 44.</param>
    /// <param name="style">The colors.</param>
    /// <param name="borderRadius">The corners' radius; 8 pixels when null.</param>
    /// <param name="iconAlignment">Where the logo is.</param>
    /// <param name="key">The widget's key.</param>
    public SignInWithAppleButton(
        Action? onPressed,
        string text = "Sign in with Apple",
        double height = 44,
        SignInWithAppleButtonStyle style = SignInWithAppleButtonStyle.Black,
        BorderRadius? borderRadius = null,
        SignInWithAppleIconAlignment iconAlignment = SignInWithAppleIconAlignment.Center,
        Key? key = null) : base(key)
    {
        ArgumentNullException.ThrowIfNull(text);
        OnPressed = onPressed;
        Text = text;
        Height = height;
        Style = style;
        BorderRadius = borderRadius ?? BorderRadius.Circular(8.0);
        IconAlignment = iconAlignment;
    }

    /// <summary>Called when the button is pressed; null disables the button.</summary>
    public Action? OnPressed { get; }

    /// <summary>The text next to the Apple logo.</summary>
    public string Text { get; }

    /// <summary>The height of the button.</summary>
    public double Height { get; }

    /// <summary>The style of the button.</summary>
    public SignInWithAppleButtonStyle Style { get; }

    /// <summary>The border radius of the button.</summary>
    public BorderRadius BorderRadius { get; }

    /// <summary>The alignment of the Apple logo inside the button.</summary>
    public SignInWithAppleIconAlignment IconAlignment { get; }

    private Color BackgroundColor => Style == SignInWithAppleButtonStyle.Black ? BlackColor : WhiteColor;

    // The text, the logo and the outline
    private Color ContrastColor => Style == SignInWithAppleButtonStyle.Black ? WhiteColor : BlackColor;

    private BoxDecoration? Decoration => Style == SignInWithAppleButtonStyle.WhiteOutlined
        ? new BoxDecoration(Border: Border.All(color: ContrastColor, width: 1), BorderRadius: BorderRadius)
        : null;

    /// <inheritdoc />
    public override Widget Build(BuildContext context)
    {
        // Per Apple's guidelines
        var fontSize = Height * 0.43;

        var textWidget = new Text(
            Text,
            textAlign: TextAlign.Center,
            style: new TextStyle(
                Inherit: false,
                FontSize: fontSize,
                Color: ContrastColor,
                // As the Cupertino text theme's defaults
                FontFamily: ".SF Pro Text",
                LetterSpacing: -0.41));

        var appleIcon = new Container(
            width: AppleIconSizeScale * Height,
            height: AppleIconSizeScale * Height + 2,
            // Aligns the logo with the text
            padding: EdgeInsets.Only(bottom: 4.0 / 44.0 * Height),
            child: new Center(
                child: new SizedBox(
                    width: fontSize * (25.0 / 31.0),
                    height: fontSize,
                    child: new CustomPaint(painter: new AppleLogoPainter(ContrastColor)))));

        IReadOnlyList<Widget> children = IconAlignment switch
        {
            SignInWithAppleIconAlignment.Left =>
            [
                appleIcon,
                new Expanded(child: textWidget),
                new SizedBox(width: AppleIconSizeScale * Height)
            ],
            _ => [appleIcon, new Flexible(child: textWidget)]
        };

        return new SizedBox(
            height: Height,
            child: SizedBox.Expand(
                child: new CupertinoButton(
                    borderRadius: BorderRadius,
                    padding: EdgeInsets.Zero,
                    color: BackgroundColor,
                    onPressed: OnPressed,
                    child: new Container(
                        decoration: Decoration,
                        padding: EdgeInsets.Symmetric(horizontal: 16.0),
                        height: Height,
                        child: new Row(
                            mainAxisAlignment: MainAxisAlignment.Center,
                            children: children)))));
    }
}
