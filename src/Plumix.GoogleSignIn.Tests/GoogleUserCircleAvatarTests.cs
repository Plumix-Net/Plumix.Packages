// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, test/widgets_test.dart.
//
// Dart pumps the avatar. Pumping is internal to Plumix, so these tests check what Build and the layout builder return.

using System.Reflection;
using Plumix.Material;
using Plumix.Rendering;
using Plumix.UI;
using Plumix.Widgets;
using Xunit;

namespace Plumix.GoogleSignIn.Tests;

public class GoogleUserCircleAvatarTests
{
    private sealed record Identity(string Id, string Email, string? DisplayName = null, string? PhotoUrl = null)
        : IGoogleIdentity;

    [Fact]
    public void BuildsTheAvatarOfAUserWithAPhoto()
    {
        var content = BuildContent(new GoogleUserCircleAvatar(
            new Identity("userId", "email@email.com", PhotoUrl: "https://lh3.googleusercontent.com/a/x=s96-c")));

        // 40 logical pixels at 2x
        var box = Assert.IsType<SizedBox>(content);
        Assert.Equal((80, 80), (box.Width, box.Height));
        var stack = Assert.IsType<Stack>(Assert.IsType<ClipOval>(box.Child).Child);
        Assert.Equal("E", Text(stack.Children[0]));
        var photo = Assert.IsType<FadeInImage>(stack.Children[1]);
        Assert.Equal("https://lh3.googleusercontent.com/a/x=c-s80", Assert.IsType<NetworkImage>(photo.Image).Url);
        Assert.IsType<MemoryImage>(photo.Placeholder);
    }

    [Fact]
    public void WithoutAPhoto_ShowsThePlaceholderPhotoOrTheInitial()
    {
        var identity = new Identity("userId", "email@email.com");
        Assert.Equal("E", Text(BuildContent(new GoogleUserCircleAvatar(identity))));
        Assert.IsType<SizedBox>(BuildContent(new GoogleUserCircleAvatar(identity, "https://example.com/a")));
    }

    [Fact]
    public void Build_PassesTheColors()
    {
        var (background, foreground) = (new Color(0xFF112233), new Color(0xFF445566));
        var avatar = (CircleAvatar) new GoogleUserCircleAvatar(new Identity("1", "a@b.c"),
            foregroundColor: foreground, backgroundColor: background).Build(Context());
        Assert.Equal((background, foreground), (avatar.BackgroundColor, avatar.ForegroundColor));
    }

    [Theory]
    [InlineData("  ann", "x@y.z", "A")]
    [InlineData(" ", "x@y.z", "X")]
    [InlineData(null, "", "-")]
    [InlineData("\U0001F600 Ann", "x@y.z", "\U0001F600")]
    public void Initial_IsOfTheNameElseTheEmail(string? name, string email, string initial) =>
        Assert.Equal(initial, GoogleUserCircleAvatar.Initial(new Identity("1", email, name)));

    private static string? Text(Widget placeholder) =>
        Assert.IsType<Text>(Assert.IsType<Center>(placeholder).Child).Data;

    private static Widget BuildContent(GoogleUserCircleAvatar avatar)
    {
        var context = Context();
        var circle = Assert.IsType<CircleAvatar>(avatar.Build(context));
        return Assert.IsType<LayoutBuilder>(circle.Child).Builder(context, BoxConstraints.Tight(new Size(40, 40)));
    }

    private static BuildContext Context() => DispatchProxy.Create<BuildContext, MediaQueryContext>();

    /// <summary>A context under a <see cref="MediaQuery"/> with a pixel ratio of 2, and nothing else.</summary>
    public class MediaQueryContext : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod!.Name == nameof(BuildContext.DependOnInheritedWidgetOfExactType)
            && targetMethod.GetGenericArguments()[0] == typeof(MediaQuery)
                ? new MediaQuery(new MediaQueryData(DevicePixelRatio: 2), new SizedBox())
                : throw new NotSupportedException(targetMethod.Name);
    }
}
