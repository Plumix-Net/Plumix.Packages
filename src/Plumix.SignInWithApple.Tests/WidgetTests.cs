// Dart parity source: pub.dev/packages/sign_in_with_apple 8.2.0,
// test/sign_in_with_apple_button/sign_in_with_apple_button_test.dart, test/widgets/sign_in_with_apple_builder.dart
// (approximate)
//
// Dart pumps the widgets and compares goldens. Pumping is internal to Plumix, so these tests check what Build returns
// and what the painter draws.

using Plumix.Cupertino;
using Plumix.Rendering;
using Plumix.UI;
using Plumix.Widgets;
using Xunit;
using Path = Plumix.UI.Path;

namespace Plumix.SignInWithApple.Tests;

[Collection(nameof(SignInWithApplePlatform))]
public sealed class WidgetTests : IDisposable
{
    private static readonly Color Black = new(0xFF000000);
    private static readonly Color White = new(0xFFFFFFFF);

    private readonly SignInWithApplePlatform _original = SignInWithApplePlatform.Instance;

    public void Dispose() => SignInWithApplePlatform.Instance = _original;

    [Theory]
    [InlineData(SignInWithAppleButtonStyle.Black)]
    [InlineData(SignInWithAppleButtonStyle.White)]
    [InlineData(SignInWithAppleButtonStyle.WhiteOutlined)]
    public void Button_Style(SignInWithAppleButtonStyle style)
    {
        var parts = Build(new SignInWithAppleButton(() => { }, style: style));

        var (background, contrast) = style == SignInWithAppleButtonStyle.Black ? (Black, White) : (White, Black);
        Assert.Equal(background, parts.Button.Color);
        Assert.Equal(contrast, parts.Text.Style!.Color);
        Assert.Equal(contrast, parts.Logo.Color);

        if (style == SignInWithAppleButtonStyle.WhiteOutlined)
        {
            var decoration = Assert.IsType<BoxDecoration>(parts.Content.Decoration);
            Assert.Equal(new BorderSide(Black, 1), decoration.Border!.Top);
            Assert.Equal((BorderRadiusGeometry) BorderRadius.Circular(8), decoration.BorderRadius);
        }
        else
        {
            Assert.Null(parts.Content.Decoration);
        }
    }

    [Fact]
    public void Button_Defaults()
    {
        var button = new SignInWithAppleButton(null);
        var parts = Build(button);

        Assert.Equal("Sign in with Apple", parts.Text.Data);
        Assert.Equal(44, parts.Box.Height);
        Assert.Equal(44 * 0.43, parts.Text.Style!.FontSize);
        Assert.Equal(BorderRadius.Circular(8), parts.Button.BorderRadius);
        Assert.Equal(SignInWithAppleIconAlignment.Center, button.IconAlignment);
    }

    [Fact]
    public void Button_CenteredIcon_IsNextToTheText()
    {
        var parts = Build(new SignInWithAppleButton(() => { }));

        Assert.Equal(2, parts.Row.Children.Count);
        Assert.Equal(FlexFit.Loose, Assert.IsType<Flexible>(parts.Row.Children[1]).Fit);
    }

    [Fact]
    public void Button_LeftIcon_IsBalancedByASpacer()
    {
        var parts = Build(new SignInWithAppleButton(() => { }, iconAlignment: SignInWithAppleIconAlignment.Left));

        Assert.Equal(3, parts.Row.Children.Count);
        Assert.IsType<Expanded>(parts.Row.Children[1]);
        Assert.Equal(28, Assert.IsType<SizedBox>(parts.Row.Children[2]).Width!.Value, 9);
    }

    [Fact]
    public void Button_CustomBorderRadiusHeightAndText()
    {
        var parts = Build(new SignInWithAppleButton(() => { }, text: "Login with Apple", height: 60,
            borderRadius: BorderRadius.Circular(22)));

        Assert.Equal(BorderRadius.Circular(22), parts.Button.BorderRadius);
        Assert.Equal(60, parts.Box.Height);
        Assert.Equal("Login with Apple", parts.Text.Data);
    }

    [Fact]
    public void Button_OnPressed_IsTheButtonsCallback_AndNullDisablesIt()
    {
        var calls = 0;

        Build(new SignInWithAppleButton(() => calls++)).Button.OnPressed!();

        Assert.Equal(1, calls);
        Assert.Null(Build(new SignInWithAppleButton(null)).Button.OnPressed);
    }

    [Fact]
    public void LogoPainter_FillsTheAppleWithinTheSize()
    {
        var canvas = new PathCanvas();

        new AppleLogoPainter(White).Paint(canvas, new Size(100, 200));

        Assert.Equal(White, canvas.Paint!.Color);
        Assert.Equal(PaintingStyle.Fill, canvas.Paint.Style);
        var path = canvas.Path!;
        Assert.True(path.Contains(new Offset(50, 120)));   // the apple
        Assert.True(path.Contains(new Offset(62, 25)));    // the leaf
        Assert.False(path.Contains(new Offset(97, 105)));  // the bite
        Assert.False(path.Contains(new Offset(5, 5)));
        var points = path.ComputeMetrics().ToList();
        Assert.Equal(2, points.Count);
    }

    [Fact]
    public void LogoPainter_RepaintsForAnotherColor()
    {
        Assert.False(new AppleLogoPainter(new Color(0xFF000000)).ShouldRepaint(new AppleLogoPainter(Black)));
        Assert.True(new AppleLogoPainter(White).ShouldRepaint(new AppleLogoPainter(Black)));
    }

    [Fact]
    public void Builder_ShowsTheBuilderOnlyWhenAvailable()
    {
        var available = new SizedBox(20, 20);
        var fallback = new SizedBox(10, 10);
        var widget = new SignInWithAppleBuilder(_ => available, _ => fallback);
        var context = widget.CreateElement();

        Assert.Same(available, widget.Build(context, AsyncSnapshot<bool>.WithData(ConnectionState.Done, true)));
        Assert.Same(fallback, widget.Build(context, AsyncSnapshot<bool>.WithData(ConnectionState.Done, false)));
        Assert.Same(fallback, widget.Build(context, AsyncSnapshot<bool>.Waiting()));
        Assert.Same(fallback, widget.Build(context,
            AsyncSnapshot<bool>.WithError(ConnectionState.Done, new InvalidOperationException())));
    }

    [Fact]
    public void Builder_DefaultFallback_IsAnEmptyBox()
    {
        var widget = new SignInWithAppleBuilder(_ => new SizedBox(20, 20));

        var box = Assert.IsType<SizedBox>(widget.FallbackBuilder(widget.CreateElement()));

        Assert.Equal((0.0, 0.0), (box.Width!.Value, box.Height!.Value));
    }

    [Fact]
    public void Builder_AsksForAvailabilityOnce()
    {
        var platform = new CountingPlatform();
        SignInWithApplePlatform.Instance = platform;
        var widget = new SignInWithAppleBuilder(_ => new SizedBox(20, 20));
        var state = widget.CreateState();

        state.InitState();
        var first = Assert.IsType<FutureBuilder<bool>>(state.Build(widget.CreateElement()));
        var second = Assert.IsType<FutureBuilder<bool>>(state.Build(widget.CreateElement()));

        Assert.Equal(1, platform.Calls);
        Assert.Same(first.Future, second.Future);
    }

    private static Parts Build(SignInWithAppleButton button)
    {
        var box = Assert.IsType<SizedBox>(button.Build(button.CreateElement()));
        var expand = Assert.IsType<SizedBox>(box.Child);
        var cupertino = Assert.IsType<CupertinoButton>(expand.Child);
        var content = Assert.IsType<Container>(cupertino.Child);
        var row = Assert.IsType<Row>(content.Child);

        var icon = Assert.IsType<Container>(row.Children[0]);
        var iconBox = Assert.IsType<SizedBox>(Assert.IsType<Center>(icon.Child).Child);
        var logo = Assert.IsType<AppleLogoPainter>(Assert.IsType<CustomPaint>(iconBox.Child).Painter);
        var text = Assert.IsType<Text>(Assert.IsAssignableFrom<Flexible>(row.Children[1]).Child);

        return new Parts(box, cupertino, content, row, logo, text);
    }

    private sealed record Parts(SizedBox Box, CupertinoButton Button, Container Content, Row Row, AppleLogoPainter Logo,
        Text Text);

    private sealed class PathCanvas() : Canvas(new PictureRecorder())
    {
        public Path? Path { get; private set; }

        public Paint? Paint { get; private set; }

        public override void DrawPath(Path path, Paint paint) => (Path, Paint) = (path, paint);
    }

    private sealed class CountingPlatform : SignInWithApplePlatform
    {
        public int Calls { get; private set; }

        public override Task<bool> IsAvailableAsync()
        {
            Calls++;
            return Task.FromResult(true);
        }
    }
}
