// Dart parity source (reference): pub.dev/packages/in_app_purchase_storekit 0.4.16,
// lib/src/in_app_purchase_storekit_platform_addition.dart (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// The features only the App Store has. Get it on iOS with
/// <c>InAppPurchase.Instance.GetPlatformAddition&lt;InAppPurchaseStoreKitPlatformAddition&gt;()</c>. Equivalent to
/// <c>InAppPurchaseStoreKitPlatformAddition</c>. Deviation: <c>sync</c> and <c>showManageSubscriptions</c> are not
/// here — both exist in StoreKit 2 only, which is Swift-only API.
/// </summary>
public sealed class InAppPurchaseStoreKitPlatformAddition : InAppPurchasePlatformAddition
{
    private readonly IStoreKitApi _api;

    internal InAppPurchaseStoreKitPlatformAddition(IStoreKitApi api) => _api = api;

    /// <summary>Shows the App Store's sheet to redeem an offer code; the purchase comes to the purchase stream.</summary>
    public Task PresentCodeRedemptionSheetAsync()
    {
        _api.PresentCodeRedemptionSheet();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Downloads the app receipt anew, when it is missing or does not verify. The App Store may ask the user to sign
    /// in, so do it on the user's request.
    /// </summary>
    /// <returns>The new receipt; null when there still is none (in the simulator, for example).</returns>
    /// <exception cref="InAppPurchaseException">The request failed:
    /// <c>storekit_refreshreceiptrequest_platform_error</c>.</exception>
    public async Task<PurchaseVerificationData?> RefreshPurchaseVerificationDataAsync()
    {
        await _api.RefreshReceiptAsync().ConfigureAwait(false);
        return _api.RetrieveReceipt() is { } receipt
            ? new PurchaseVerificationData(receipt, receipt, AppStorePurchaseDetails.Source)
            : null;
    }

    /// <summary>
    /// Sets who answers the payment queue's questions about storefront changes and price consent; null brings back
    /// StoreKit's defaults.
    /// </summary>
    public Task SetDelegateAsync(SKPaymentQueueDelegateWrapper? value)
    {
        _api.SetDelegate(value);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Shows the price consent sheet, if the user has not answered a price increase yet. For a delegate that returned
    /// false from <see cref="SKPaymentQueueDelegateWrapper.ShouldShowPriceConsent"/>.
    /// </summary>
    public Task ShowPriceConsentIfNeededAsync()
    {
        _api.ShowPriceConsentIfNeeded();
        return Task.CompletedTask;
    }
}
