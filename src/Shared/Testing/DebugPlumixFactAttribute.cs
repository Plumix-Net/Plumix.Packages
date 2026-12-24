using Plumix.Foundation;
using Xunit;

namespace Plumix.Packages.Testing;

/// <summary>
/// A test of what only a debug build of Plumix does, as Flutter's asserts and diagnostics. The NuGet packages are
/// release builds, so it runs only against the sibling checkout.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class DebugPlumixFactAttribute : FactAttribute
{
    public DebugPlumixFactAttribute()
    {
        if (!Constants.KDebugMode)
        {
            Skip = "Needs a debug build of Plumix.";
        }
    }
}
