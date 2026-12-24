// Dart parity source (reference): pub.dev/packages/in_app_purchase_storekit 0.4.16, the InAppPurchaseAPI of
// lib/src/messages.g.dart and darwin/.../InAppPurchasePlugin.swift (approximate)

namespace Plumix.InAppPurchase;

/// <summary>
/// StoreKit 1 as the plugin uses it (the host side of Dart's plugin): <c>StoreKitApi</c> on iOS, a fake in tests.
/// Failures are <see cref="InAppPurchaseException"/>, as the host's <c>PlatformException</c>s.
/// </summary>
internal interface IStoreKitApi
{
    /// <summary>Transactions changed.</summary>
    event Action<IReadOnlyList<SKPaymentTransactionWrapper>>? TransactionsUpdated;

    /// <summary>A restore sent its last transaction.</summary>
    event Action? RestoreFinished;

    /// <summary>A restore failed: the error and its message for people.</summary>
    event Action<SKError, string>? RestoreFailed;

    /// <summary>
    /// Starts watching the payment queue, once the events have their handlers: StoreKit delivers the unfinished
    /// transactions right away.
    /// </summary>
    void ObserveTransactions();

    bool CanMakePayments { get; }

    SKStorefrontWrapper? Storefront { get; }

    /// <summary>The unfinished transactions of the payment queue.</summary>
    IReadOnlyList<SKPaymentTransactionWrapper> Transactions { get; }

    /// <summary>The app receipt, base64; null when there is none.</summary>
    string? RetrieveReceipt();

    Task RefreshReceiptAsync();

    Task<SKProductsResult> RequestProductsAsync(IReadOnlyList<string> identifiers);

    /// <summary>Whether <see cref="AddPayment"/> knows the product: it was queried in this process.</summary>
    bool IsProductKnown(string productIdentifier);

    void AddPayment(SKPaymentWrapper payment);

    /// <summary>Finishes the unfinished transactions that match and are not still purchasing.</summary>
    void FinishTransactions(Func<SKPaymentTransactionWrapper, bool> matches);

    void RestoreTransactions(string? applicationUserName);

    void PresentCodeRedemptionSheet();

    void ShowPriceConsentIfNeeded();

    void SetDelegate(SKPaymentQueueDelegateWrapper? value);
}

/// <summary>The answer of a product request (Dart's <c>SkProductResponseWrapper</c>).</summary>
internal sealed record SKProductsResult(IReadOnlyList<SKProductWrapper> Products,
    IReadOnlyList<string> InvalidProductIdentifiers);
