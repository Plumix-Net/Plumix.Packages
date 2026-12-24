// Dart parity source (reference): pub.dev/packages/in_app_purchase_platform_interface 1.4.1,
// lib/src/in_app_purchase_platform_addition.dart, lib/src/in_app_purchase_platform_addition_provider.dart (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// The base of a platform's own features, those outside the cross-platform API. Get the current one with
/// <see cref="InAppPurchase.GetPlatformAddition{T}"/>. Equivalent to <c>InAppPurchasePlatformAddition</c>. (Dart also
/// asserts that an addition is not an <c>InAppPurchasePlatform</c>; in C# a class cannot extend both.)
/// </summary>
public abstract class InAppPurchasePlatformAddition
{
    /// <summary>The platform's addition; null when it has none. Replaceable for tests.</summary>
    public static InAppPurchasePlatformAddition? Instance { get; set; } = DefaultPlatform.Addition;
}

/// <summary>
/// Gives access to the platform's addition. Equivalent to <c>InAppPurchasePlatformAdditionProvider</c>.
/// </summary>
public abstract class InAppPurchasePlatformAdditionProvider
{
    /// <summary>The platform's addition; null when it has none.</summary>
    /// <typeparam name="T">The addition's type.</typeparam>
    public abstract T? GetPlatformAddition<T>() where T : InAppPurchasePlatformAddition;
}
