// Dart parity source (reference): pub.dev/packages/google_sign_in 7.2.0, test/fife_test.dart

using Xunit;

namespace Plumix.GoogleSignIn.Tests;

public class FifeTests
{
    private const double Size = 20;

    private const string OldBase =
        "https://lh3.googleusercontent.com/-ukEAtRyRhw8/AAAAAAAAAAI/AAAAAAAAAAA/ACHi3rfhID9XACtdb9q_xK43VSXQvBV11Q.CMID";

    private const string NewBase =
        "https://lh3.googleusercontent.com/a-/AAuE7mC0Lh4F4uDtEaY7hpe-GIsbDpqfMZ3_2UhBQ8Qk";

    [Theory]
    [InlineData($"{OldBase}/s64-c/photo.jpg")] // with directives, sets size
    [InlineData($"{OldBase}/photo.jpg")] // no directives, sets size and crop
    [InlineData($"{OldBase}/s64/photo.jpg")] // no crop, sets size and crop
    public void OldStyleUrls(string url) =>
        Assert.Equal($"{OldBase}/s20-c/photo.jpg", Fife.AddSizeDirectiveToUrl(url, Size));

    [Theory]
    [InlineData($"{NewBase}=s120-c")] // with directives, sets size
    [InlineData(NewBase)] // no directives, sets size and crop
    [InlineData($"{NewBase}=")] // no directives, but with an equals sign, sets size and crop
    [InlineData($"{NewBase}=s120")] // no crop, adds crop
    public void NewStyleUrls(string url) =>
        Assert.Equal($"{NewBase}=c-s20", Fife.AddSizeDirectiveToUrl(url, Size));

    [Fact]
    public void NewStyleUrls_ManyDirectives_SetsSizeAndCropPreservesOtherDirectives() =>
        Assert.Equal($"{NewBase}=c-fSoften=1,50,0-s20",
            Fife.AddSizeDirectiveToUrl($"{NewBase}=s120-c-fSoften=1,50,0", Size));

    // Not in Dart's tests

    [Theory]
    [InlineData("photoUrl", "photoUrl=c-s20")]
    [InlineData("https://example.com", "https://example.com")]
    [InlineData("https://example.com/a?sz=50", "https://example.com/a=c-s20")]
    public void UnusualUrls(string url, string expected) =>
        Assert.Equal(expected, Fife.AddSizeDirectiveToUrl(url, Size));

    [Theory]
    [InlineData("s64-c", true)]
    [InlineData("s64", true)]
    [InlineData("s123456", false)]
    [InlineData("photo.jpg", false)]
    public void SizeDirective_MatchesAPathSegment(string segment, bool matches) =>
        Assert.Equal(matches, GoogleUserCircleAvatar.SizeDirective.IsMatch(segment));
}
