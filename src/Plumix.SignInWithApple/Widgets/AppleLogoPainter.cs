// Dart parity source (reference): pub.dev/packages/sign_in_with_apple 8.2.0, lib/src/widgets/apple_logo_painter.dart,
// based on github.com/tomgilder/flutter_apple_sign_in, lib/apple_sign_in_button.dart (MIT License, Copyright (c) 2019
// Rody Davis) (approximate)

using Plumix.Rendering;
using Plumix.UI;
using Path = Plumix.UI.Path;

namespace Plumix.SignInWithApple;

/// <summary>Draws Apple's logo inside its bounds. Equivalent to <c>AppleLogoPainter</c>.</summary>
/// <param name="color">The logo's color.</param>
public class AppleLogoPainter(Color color) : CustomPainter
{
    /// <summary>The logo's color.</summary>
    public Color Color { get; } = color;

    /// <inheritdoc />
    public override void Paint(Canvas canvas, Size size)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        canvas.DrawPath(CreateApplePath(size.Width, size.Height), new Paint { Color = Color });
    }

    /// <inheritdoc />
    public override bool ShouldRepaint(CustomPainter oldDelegate) =>
        oldDelegate is not AppleLogoPainter old || old.Color != Color;

    private static Path CreateApplePath(double w, double h)
    {
        var path = new Path();

        // The apple
        path.MoveTo(w * .50779, h * .28732);
        path.CubicTo(w * .4593, h * .28732, w * .38424, h * .24241, w * .30519, h * .24404);
        path.CubicTo(w * .2009, h * .24512, w * .10525, h * .29328, w * .05145, h * .36957);
        path.CubicTo(w * -.05683, h * .5227, w * .02355, h * .74888, w * .12916, h * .87333);
        path.CubicTo(w * .18097, h * .93394, w * .24209, h * 1.00211, w * .32313, h * .99995);
        path.CubicTo(w * .40084, h * .99724, w * .43007, h * .95883, w * .52439, h * .95883);
        path.CubicTo(w * .61805, h * .95883, w * .64462, h * .99995, w * .72699, h * .99833);
        path.CubicTo(w * .81069, h * .99724, w * .86383, h * .93664, w * .91498, h * .8755);
        path.CubicTo(w * .97409, h * .80515, w * .99867, h * .73698, w * 1, h * .73319);
        path.CubicTo(w * .99801, h * .73265, w * .83726, h * .68233, w * .83526, h * .53082);
        path.CubicTo(w * .83394, h * .4042, w * .96214, h * .3436, w * .96812, h * .34089);
        path.CubicTo(w * .89505, h * .25378, w * .78279, h * .24404, w * .7436, h * .24187);
        path.CubicTo(w * .6413, h * .23538, w * .55561, h * .28732, w * .50779, h * .28732);
        path.Close();

        // The leaf
        path.MoveTo(w * .68049, h * .15962);
        path.CubicTo(w * .72367, h * .11742, w * .75223, h * .05844, w * .74426, 0);
        path.CubicTo(w * .68249, h * .00216, w * .60809, h * .03355, w * .56359, h * .07575);
        path.CubicTo(w * .52373, h * .11309, w * .48919, h * .17315, w * .49849, h * .23051);
        path.CubicTo(w * .56691, h * .23484, w * .63732, h * .20183, w * .68049, h * .15962);
        path.Close();

        return path;
    }
}
