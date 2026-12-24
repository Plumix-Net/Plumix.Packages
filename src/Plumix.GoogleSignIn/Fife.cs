// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, lib/src/fife.dart (approximate)

using System.Globalization;
using System.Text.RegularExpressions;

namespace Plumix.GoogleSignIn;

/// <summary>Size directives of Google's profile picture URLs.</summary>
internal static partial class Fife
{
    /// <summary>A size directive: <c>sNN</c> or <c>sNN-c</c>, NN the largest side in pixels, <c>-c</c> cropped.</summary>
    [GeneratedRegex(@"^s[0-9]{1,5}(-c)?\z", RegexOptions.CultureInvariant)]
    public static partial Regex SizeDirective { get; }

    /// <summary>
    /// The URL of the picture at <paramref name="size"/> pixels, cropped. Two formats come from Google, told apart by
    /// their path: up to two segments is the new style, directives after the first <c>=</c>, separated by dashes
    /// (<c>…/a-/AAuE7=s120-c-fSoften=1,50,0</c>); more is the old style, a directive as the segment before the last
    /// (<c>…/s64-c/photo.jpg</c>). As in Dart, a query, a port or a fragment is dropped.
    /// </summary>
    public static string AddSizeDirectiveToUrl(string photoUrl, double size)
    {
        var pathEnd = photoUrl.AsSpan().IndexOfAny('?', '#');
        var url = pathEnd < 0 ? photoUrl : photoUrl[..pathEnd];

        // The origin is kept apart: "https://host" (any port left out), or nothing for a relative URL
        var origin = "";
        var path = url;
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && url.Contains("://", StringComparison.Ordinal))
        {
            origin = $"{uri.Scheme}://{uri.Host}/";
            var hostStart = url.IndexOf("://", StringComparison.Ordinal) + 3;
            var pathStart = url.IndexOf('/', hostStart);
            path = pathStart < 0 ? "" : url[pathStart..];
        }

        path = path.TrimStart('/');
        if (path.Length == 0)
            return photoUrl;

        var segments = path.Split('/').ToList();
        var directive = "s" + Math.Round(size, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

        if (segments.Count <= 2)
        {
            var image = segments[^1];
            var separator = image.IndexOf('=', StringComparison.Ordinal);
            var directives = separator < 0
                ? []
                : image[(separator + 1)..].Split('-').Where(d => d.Length > 0 && !SizeDirective.IsMatch(d));
            segments[^1] = (separator < 0 ? image : image[..separator]) + "="
                + string.Join('-', directives.Append("c").Append(directive).Distinct());
        }
        else
        {
            segments.RemoveAll(SizeDirective.IsMatch);
            segments.Insert(segments.Count - 1, directive + "-c");
        }

        return origin + string.Join('/', segments);
    }
}
