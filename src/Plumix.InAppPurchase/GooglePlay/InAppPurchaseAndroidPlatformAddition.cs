// Dart parity source (reference): pub.dev/packages/in_app_purchase_android 0.5.5,
// lib/src/in_app_purchase_android_platform_addition.dart (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// The features only Google Play has. Get it on Android with
/// <c>InAppPurchase.Instance.GetPlatformAddition&lt;InAppPurchaseAndroidPlatformAddition&gt;()</c>. Equivalent to
/// <c>InAppPurchaseAndroidPlatformAddition</c>.
/// </summary>
public sealed class InAppPurchaseAndroidPlatformAddition : InAppPurchasePlatformAddition
{
    private const string Source = GooglePlayPurchaseDetails.Source;
    internal const string RestoreErrorCode = "restore_transactions_failed";

    private readonly BillingClientManager _manager;

    internal InAppPurchaseAndroidPlatformAddition(BillingClientManager manager) => _manager = manager;

    /// <summary>
    /// The purchases of users who chose the app's own billing, in
    /// <see cref="BillingChoiceMode.UserChoiceBilling"/>.
    /// </summary>
    public IObservable<GooglePlayUserChoiceDetails> UserChoiceDetailsStream => _manager.UserChoiceDetails;

    /// <summary>
    /// Consumes a delivered purchase, so the user can buy the product again. Needed for consumables bought with
    /// <c>autoConsume: false</c>; it acknowledges the purchase too.
    /// </summary>
    /// <returns>Play's answer: check <see cref="BillingResultWrapper.ResponseCode"/>.</returns>
    public async Task<BillingResultWrapper> ConsumePurchaseAsync(PurchaseDetails purchase)
    {
        var result = await _manager
            .RunWithClientAsync(client => client.ConsumeAsync(purchase.VerificationData.ServerVerificationData))
            .ConfigureAwait(false);

        if (result.ResponseCode == BillingResponse.Ok)
        {
            purchase.PendingCompletePurchase = false;
            if (purchase is GooglePlayPurchaseDetails play)
                play.IsConsumed = true;
        }

        return result;
    }

    /// <summary>
    /// The purchases the user owns now: active subscriptions and one-time products not consumed. Unlike
    /// <see cref="InAppPurchase.RestorePurchasesAsync"/> it returns them and leaves their status as it is.
    /// </summary>
    /// <param name="applicationUserName">Not used, as in Dart: Play returns the purchases of the device's Google
    /// account.</param>
    /// <returns>The purchases, or an <see cref="QueryPurchaseDetailsResponse.Error"/>. Its code is
    /// <c>restore_transactions_failed</c> and its message the billing responses when Play refused the query. (Dart
    /// overwrites those responses with "ok" and reports no purchases and no error.)</returns>
    public async Task<QueryPurchaseDetailsResponse> QueryPastPurchasesAsync(string? applicationUserName = null)
    {
        try
        {
            var (purchases, errors) = await QueryOwnedAsync().ConfigureAwait(false);
            return new QueryPurchaseDetailsResponse(purchases,
                errors is null ? null : new IAPError(Source, RestoreErrorCode, errors));
        }
        catch (InAppPurchaseException e)
        {
            return new QueryPurchaseDetailsResponse([], e.ToError());
        }
    }

    /// <summary>Whether the Play Store on the device supports a feature.</summary>
    public Task<bool> IsFeatureSupportedAsync(BillingClientFeature feature) =>
        _manager.RunWithClientNonRetryableAsync(client => Task.FromResult(client.IsFeatureSupported(feature)));

    /// <summary>The store's country, ISO 3166-1 alpha-2.</summary>
    [Obsolete("Use InAppPurchase.CountryCodeAsync.")]
    public Task<string> GetCountryCodeAsync() => CountryCodeAsync();

    /// <summary>
    /// Whether the app may use its own billing without offering Play's, for this user:
    /// <see cref="BillingResponse.Ok"/> if so.
    /// </summary>
    public Task<BillingResultWrapper> IsAlternativeBillingOnlyAvailableAsync() =>
        _manager.RunWithClientAsync(client => client.IsAlternativeBillingOnlyAvailableAsync());

    /// <summary>
    /// Shows Google's information dialog that must come before a purchase with alternative billing.
    /// </summary>
    /// <returns><see cref="BillingResponse.Ok"/> when the purchase may go on,
    /// <see cref="BillingResponse.UserCanceled"/> when the user left the dialog.</returns>
    public Task<BillingResultWrapper> ShowAlternativeBillingOnlyInformationDialogAsync() =>
        _manager.RunWithClientAsync(client => client.ShowAlternativeBillingOnlyInformationDialogAsync());

    /// <summary>
    /// Creates the token that reports a transaction made with alternative billing; ask for a new one for each
    /// transaction.
    /// </summary>
    public Task<AlternativeBillingOnlyReportingDetailsWrapper> CreateAlternativeBillingOnlyReportingDetailsAsync() =>
        _manager.RunWithClientAsync(client => client.CreateAlternativeBillingOnlyReportingDetailsAsync());

    /// <summary>
    /// Shows Google's billing messages over the app, if there are any: that a subscription's payment was declined, for
    /// example, with a way to fix it.
    /// </summary>
    /// <exception cref="InAppPurchaseException">Play refused the call (its Play Store does not support messages, for
    /// example). Dart's call never completes then.</exception>
    public Task<InAppMessageResultWrapper> ShowInAppMessagesAsync() =>
        _manager.RunWithClientNonRetryableAsync(client => client.ShowInAppMessagesAsync());

    /// <summary>
    /// Reconnects to Play in another billing mode. Check
    /// <see cref="IsAlternativeBillingOnlyAvailableAsync"/> before <see cref="BillingChoiceMode.AlternativeBillingOnly"/>;
    /// Google restricts who may use the modes and when.
    /// </summary>
    public Task SetBillingChoiceAsync(BillingChoiceMode billingChoiceMode) =>
        _manager.ReconnectWithBillingChoiceModeAsync(billingChoiceMode);

    internal async Task<string> CountryCodeAsync()
    {
        var config = await _manager.RunWithClientAsync(client => client.GetBillingConfigAsync()).ConfigureAwait(false);
        return config.ResponseCode == BillingResponse.Ok
            ? config.CountryCode
            : throw new InAppPurchaseException(Source, config.ResponseCode.DartName(), config.BillingResult.DebugMessage);
    }

    /// <summary>Owned one-time products and subscriptions; the failed responses, joined, when a query failed.</summary>
    internal async Task<(IReadOnlyList<GooglePlayPurchaseDetails> Purchases, string? Errors)> QueryOwnedAsync()
    {
        var results = await Task.WhenAll(
            _manager.RunWithClientAsync(client => client.QueryPurchasesAsync(ProductType.InApp)),
            _manager.RunWithClientAsync(client => client.QueryPurchasesAsync(ProductType.Subs))).ConfigureAwait(false);

        var errors = results.Select(result => result.ResponseCode).Where(code => code != BillingResponse.Ok).Distinct()
            .Select(code => code.DartName()).ToList();

        return ([.. results.SelectMany(result => result.Purchases).SelectMany(GooglePlayPurchaseDetails.FromPurchase)],
            errors.Count == 0 ? null : string.Join(", ", errors));
    }
}
