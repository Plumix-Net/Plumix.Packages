// Dart parity source (reference): pub.dev/packages/in_app_purchase 3.3.1, lib/in_app_purchase.dart;
// in_app_purchase_platform_interface 1.4.1, lib/src/in_app_purchase_platform.dart (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// In-app purchases over the platform's store: the App Store (StoreKit) on iOS, Google Play Billing on Android.
///
/// Listen to <see cref="PurchaseStream"/> early (it delivers purchases that finished while the app was closed),
/// query products with <see cref="QueryProductDetailsAsync"/>, buy with <see cref="BuyNonConsumableAsync"/>
/// (subscriptions too) or <see cref="BuyConsumableAsync"/>, verify each purchase on your server, deliver, then call
/// <see cref="CompletePurchaseAsync"/>.
///
/// Equivalent to in_app_purchase's <c>InAppPurchase</c>. Store-specific features are in the platform additions:
/// <see cref="GetPlatformAddition{T}"/>. Deviations: the iOS side runs on StoreKit 1 (the Dart package's StoreKit 2
/// path is Swift-only API that .NET cannot bind) — <see cref="PurchaseDetails.PurchaseID"/> is the transaction id the
/// App Store Server API takes, <see cref="PurchaseVerificationData.ServerVerificationData"/> the app receipt; platforms
/// other than Android and iOS report the store as unavailable; everything Dart throws (<c>PlatformException</c>,
/// <c>SKError</c>, <c>InAppPurchaseException</c>) is an <see cref="InAppPurchaseException"/> here.
/// </summary>
#pragma warning disable CA1822 // instance members on purpose: the API is InAppPurchase.Instance.X, as in Dart
public sealed class InAppPurchase : InAppPurchasePlatformAdditionProvider
{
    private InAppPurchase()
    {
    }

    /// <summary>The single instance, as <c>InAppPurchase.instance</c>.</summary>
    public static InAppPurchase Instance { get; } = new();

    /// <summary>
    /// The store-specific features of the platform: <see cref="InAppPurchaseAndroidPlatformAddition"/> on Android,
    /// <see cref="InAppPurchaseStoreKitPlatformAddition"/> on iOS. Equivalent to <c>getPlatformAddition</c>.
    /// </summary>
    /// <returns>The addition; null on a platform without one.</returns>
    /// <exception cref="InvalidCastException">The platform's addition is another type: check the platform (for example
    /// <c>OperatingSystem.IsAndroid()</c>) before asking, as in Dart.</exception>
    public override T? GetPlatformAddition<T>() where T : class =>
        (T?) InAppPurchasePlatformAddition.Instance;

    /// <summary>
    /// Purchase updates: new purchases, their state changes, restored purchases. A broadcast stream: updates go to the
    /// observers subscribed at the time. The App Store's updates wait for the first observer; Play's do not — subscribe
    /// at app start and call <see cref="RestorePurchasesAsync"/> for purchases made while the app was closed. A restore
    /// that finds nothing sends an empty list.
    /// </summary>
    public IObservable<IReadOnlyList<PurchaseDetails>> PurchaseStream => InAppPurchasePlatform.Instance.PurchaseStream;

    /// <summary>Whether the store can be used (signed in, payments allowed, billing service reachable).</summary>
    public Task<bool> IsAvailableAsync() => InAppPurchasePlatform.Instance.IsAvailableAsync();

    /// <summary>Asks the store for products by id.</summary>
    public Task<ProductDetailsResponse> QueryProductDetailsAsync(ISet<string> identifiers) =>
        InAppPurchasePlatform.Instance.QueryProductDetailsAsync(identifiers);

    /// <summary>
    /// Starts buying a product bought once (a non-consumable or a subscription). The result comes through
    /// <see cref="PurchaseStream"/>.
    /// </summary>
    /// <returns>Whether the purchase flow started.</returns>
    public Task<bool> BuyNonConsumableAsync(PurchaseParam purchaseParam) =>
        InAppPurchasePlatform.Instance.BuyNonConsumableAsync(purchaseParam);

    /// <summary>
    /// Starts buying a consumable. With <paramref name="autoConsume"/> the plugin consumes it on Play as soon as it is
    /// purchased, before <see cref="PurchaseStream"/> reports it; if that fails, the purchase comes with
    /// <see cref="PurchaseStatus.Error"/> and the code <c>consume_purchase_failed</c>. Without it, consume the delivered
    /// purchase with <see cref="InAppPurchaseAndroidPlatformAddition.ConsumePurchaseAsync"/>. The App Store has no
    /// consume step and ignores the flag (Dart asserts that it is true there).
    /// </summary>
    /// <returns>Whether the purchase flow started.</returns>
    public Task<bool> BuyConsumableAsync(PurchaseParam purchaseParam, bool autoConsume = true) =>
        InAppPurchasePlatform.Instance.BuyConsumableAsync(purchaseParam, autoConsume);

    /// <summary>
    /// Finishes a delivered purchase (App Store: finishes the transaction; Play: acknowledges it). Call it for every
    /// purchase with <see cref="PurchaseDetails.PendingCompletePurchase"/>, after delivering the content.
    /// </summary>
    /// <exception cref="InAppPurchaseException">Play did not acknowledge the purchase. (Dart's Android implementation
    /// returns the billing result instead, which its cross-platform API hides.)</exception>
    public Task CompletePurchaseAsync(PurchaseDetails purchase) =>
        InAppPurchasePlatform.Instance.CompletePurchaseAsync(purchase);

    /// <summary>
    /// Re-delivers the user's past purchases to <see cref="PurchaseStream"/> with <see cref="PurchaseStatus.Restored"/>.
    /// Consumed products are not among them. When there is nothing to restore the stream gets an empty list.
    /// </summary>
    /// <exception cref="InAppPurchaseException">The store could not restore: on Play the code is
    /// <c>restore_transactions_failed</c>, on the App Store <c>domain#code</c> with the <see cref="SKError"/> in
    /// <see cref="InAppPurchaseException.Details"/>.</exception>
    public Task RestorePurchasesAsync(string? applicationUserName = null) =>
        InAppPurchasePlatform.Instance.RestorePurchasesAsync(applicationUserName);

    /// <summary>
    /// The store's country: ISO 3166-1 alpha-3 on iOS (<c>USA</c>), alpha-2 on Android (<c>US</c>), as in Dart.
    /// </summary>
    public Task<string> CountryCodeAsync() => InAppPurchasePlatform.Instance.CountryCodeAsync();
}
#pragma warning restore CA1822

/// <summary>
/// The platform side of <see cref="InAppPurchase"/>; replaceable for tests. Members not overridden throw
/// <see cref="NotImplementedException"/>, as Dart's <c>UnimplementedError</c>.
/// </summary>
public abstract class InAppPurchasePlatform
{
    /// <summary>The implementation in use.</summary>
    public static InAppPurchasePlatform Instance { get; set; } = DefaultPlatform.Platform;

    /// <summary>Purchase updates.</summary>
    public virtual IObservable<IReadOnlyList<PurchaseDetails>> PurchaseStream =>
        throw new NotImplementedException("PurchaseStream has not been implemented.");

    /// <summary>Whether the store can be used.</summary>
    public virtual Task<bool> IsAvailableAsync() =>
        throw new NotImplementedException("IsAvailableAsync() has not been implemented.");

    /// <summary>Queries products.</summary>
    public virtual Task<ProductDetailsResponse> QueryProductDetailsAsync(ISet<string> identifiers) =>
        throw new NotImplementedException("QueryProductDetailsAsync() has not been implemented.");

    /// <summary>Buys a non-consumable or a subscription.</summary>
    public virtual Task<bool> BuyNonConsumableAsync(PurchaseParam purchaseParam) =>
        throw new NotImplementedException("BuyNonConsumableAsync() has not been implemented.");

    /// <summary>Buys a consumable.</summary>
    public virtual Task<bool> BuyConsumableAsync(PurchaseParam purchaseParam, bool autoConsume = true) =>
        throw new NotImplementedException("BuyConsumableAsync() has not been implemented.");

    /// <summary>Completes a purchase.</summary>
    public virtual Task CompletePurchaseAsync(PurchaseDetails purchase) =>
        throw new NotImplementedException("CompletePurchaseAsync() has not been implemented.");

    /// <summary>Restores past purchases.</summary>
    public virtual Task RestorePurchasesAsync(string? applicationUserName = null) =>
        throw new NotImplementedException("RestorePurchasesAsync() has not been implemented.");

    /// <summary>The store's country.</summary>
    public virtual Task<string> CountryCodeAsync() =>
        throw new NotImplementedException("CountryCodeAsync() has not been implemented.");
}

/// <summary>
/// The platform's own implementation and its addition, created together on first use — what
/// <c>registerPlatform()</c> of the endorsed Dart packages does at app start.
/// </summary>
internal static class DefaultPlatform
{
    private static readonly (InAppPurchasePlatform Platform, InAppPurchasePlatformAddition? Addition) Created = Create();

    public static InAppPurchasePlatform Platform => Created.Platform;

    public static InAppPurchasePlatformAddition? Addition => Created.Addition;

    private static (InAppPurchasePlatform, InAppPurchasePlatformAddition?) Create()
    {
#if ANDROID
        var manager = new BillingClientManager(new AndroidBillingClient());
        var addition = new InAppPurchaseAndroidPlatformAddition(manager);
        return (new GooglePlayInAppPurchase(manager, addition), addition);
#elif IOS
        var api = new StoreKitApi();
        return (new AppStoreInAppPurchase(api), new InAppPurchaseStoreKitPlatformAddition(api));
#else
        return (new UnsupportedInAppPurchase(), null);
#endif
    }
}
