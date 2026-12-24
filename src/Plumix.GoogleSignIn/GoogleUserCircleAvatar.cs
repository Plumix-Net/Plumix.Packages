// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, lib/widgets.dart (approximate)

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Plumix.Foundation;
using Plumix.Material;
using Plumix.Rendering;
using Plumix.UI;
using Plumix.Widgets;

namespace Plumix.GoogleSignIn;

/// <summary>
/// A <see cref="CircleAvatar"/> with a Google user's profile picture, requested at the resolution it is shown at. While
/// it loads, and when there is none, the user's initial. Equivalent to google_sign_in's <c>GoogleUserCircleAvatar</c>.
/// </summary>
public class GoogleUserCircleAvatar : StatelessWidget
{
    // resources/transparentImage.gif: a transparent 1x1 image, so that the initial shows through until the photo is in
    private static readonly byte[] TransparentImage =
    [
        0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00,
        0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0x21, 0xf9, 0x04, 0x01, 0x00,
        0x00, 0x00, 0x00, 0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00,
        0x00, 0x02, 0x01, 0x44, 0x00, 0x3B
    ];

    /// <summary>Creates the avatar of <paramref name="identity"/>.</summary>
    /// <param name="identity">The user.</param>
    /// <param name="placeholderPhotoUrl">The picture of a user without one; it has to understand a
    /// <see cref="SizeDirective"/>. Null shows the user's initial.</param>
    /// <param name="foregroundColor">The color of the initial; the theme's when null.</param>
    /// <param name="backgroundColor">The color of the circle; the theme's when null. A change is animated.</param>
    /// <param name="key">The widget's key.</param>
    public GoogleUserCircleAvatar(IGoogleIdentity identity, string? placeholderPhotoUrl = null,
        Color? foregroundColor = null, Color? backgroundColor = null, Key? key = null) : base(key)
    {
        ArgumentNullException.ThrowIfNull(identity);

        Identity = identity;
        PlaceholderPhotoUrl = placeholderPhotoUrl;
        ForegroundColor = foregroundColor;
        BackgroundColor = backgroundColor;
    }

    /// <summary>
    /// Matches the size directive in the path of a Google profile picture's URL: <c>sNN-c</c>, NN the largest side in
    /// pixels, <c>-c</c> when cropped.
    /// </summary>
    public static Regex SizeDirective => Fife.SizeDirective;

    /// <summary>The user.</summary>
    public IGoogleIdentity Identity { get; }

    /// <summary>The color of the initial shown without a picture; the theme's when null.</summary>
    public Color? ForegroundColor { get; }

    /// <summary>The color of the circle; the theme's when null.</summary>
    public Color? BackgroundColor { get; }

    /// <summary>The picture of a user whose <see cref="IGoogleIdentity.PhotoUrl"/> is null.</summary>
    public string? PlaceholderPhotoUrl { get; }

    /// <inheritdoc />
    public override Widget Build(BuildContext context) => new CircleAvatar(
        backgroundColor: BackgroundColor,
        foregroundColor: ForegroundColor,
        child: new LayoutBuilder(BuildClippedImage));

    private Widget BuildClippedImage(BuildContext context, BoxConstraints constraints)
    {
        Debug.Assert(constraints.MaxWidth.Equals(constraints.MaxHeight), "A circle avatar is square.");

        Widget placeholder = new Center(child: new Text(Initial(Identity), textAlign: TextAlign.Center));

        if ((Identity.PhotoUrl ?? PlaceholderPhotoUrl) is not { } photoUrl)
            return placeholder;

        var size = MediaQuery.Of(context).DevicePixelRatio * constraints.MaxWidth;

        // The photo fades in over the initial
        return new SizedBox(
            width: size,
            height: size,
            child: new ClipOval(child: new Stack(
                fit: StackFit.Expand,
                children:
                [
                    placeholder,
                    FadeInImage.MemoryNetwork(TransparentImage, Fife.AddSizeDirectiveToUrl(photoUrl, size))
                ])));
    }

    /// <summary>The first letter of the name, else of the email address, else a dash.</summary>
    internal static string Initial(IGoogleIdentity identity)
    {
        var source = new[] { identity.DisplayName, identity.Email, "-" }.First(s => !string.IsNullOrWhiteSpace(s))!;
        return StringInfo.GetNextTextElement(source.TrimStart()).ToUpperInvariant();
    }
}
