// Dart parity source (reference): pub.dev/packages/in_app_purchase_storekit 0.4.16, the StoreKit 1 types of
// lib/src/types/*.dart; SKTransactionStatusConverter of lib/src/store_kit_wrappers/enum_converters.dart (approximate)

using System.Globalization;

namespace Plumix.InAppPurchase;

/// <summary>
/// An App Store product (StoreKit's <c>SKProduct</c>). Equivalent to <c>AppStoreProductDetails</c>.
/// </summary>
public sealed class AppStoreProductDetails(string id, string title, string description, string price, double rawPrice,
    string currencyCode, SKProductWrapper skProduct, string currencySymbol)
    : ProductDetails(id, title, description, price, rawPrice, currencyCode, currencySymbol)
{
    /// <summary>
    /// The product of a StoreKit one. <see cref="ProductDetails.Price"/> is the price formatted for the store's locale
    /// (<c>4,99 €</c>) when the product comes from the store, as StoreKit 2 gives it to Dart; for one made by the app
    /// it is the symbol and the number, as Dart does on StoreKit 1.
    /// </summary>
    public static AppStoreProductDetails FromSKProduct(SKProductWrapper product)
    {
        var locale = product.PriceLocale;
        return new AppStoreProductDetails(product.ProductIdentifier, product.LocalizedTitle,
            product.LocalizedDescription, product.FormattedPrice ?? locale.CurrencySymbol + product.Price,
            double.Parse(product.Price, NumberStyles.Float, CultureInfo.InvariantCulture), locale.CurrencyCode, product,
            locale.CurrencySymbol.Length > 0 ? locale.CurrencySymbol : locale.CurrencyCode);
    }

    /// <summary>The product as StoreKit describes it: its offers, subscription group and so on.</summary>
    public SKProductWrapper SKProduct { get; } = skProduct;

    /// <summary>
    /// The renewal period of an auto-renewable subscription; null for other products. (Not in Dart, a shortcut to
    /// <see cref="SKProduct"/>.)
    /// </summary>
    public SubscriptionPeriod? SubscriptionPeriod => SKProduct.SubscriptionPeriod is { NumberOfUnits: > 0 } period
        ? new SubscriptionPeriod(period.NumberOfUnits, period.Unit switch
        {
            SKSubscriptionPeriodUnit.Day => SubscriptionPeriodUnit.Day,
            SKSubscriptionPeriodUnit.Week => SubscriptionPeriodUnit.Week,
            SKSubscriptionPeriodUnit.Month => SubscriptionPeriodUnit.Month,
            _ => SubscriptionPeriodUnit.Year
        })
        : null;
}

/// <summary>An App Store purchase (an <c>SKPaymentTransaction</c>). Equivalent to <c>AppStorePurchaseDetails</c>.</summary>
public sealed class AppStorePurchaseDetails : PurchaseDetails
{
    internal const string Source = "app_store";

    /// <summary>Creates the details.</summary>
    public AppStorePurchaseDetails(string? purchaseID, string productID, PurchaseVerificationData verificationData,
        string? transactionDate, SKPaymentTransactionWrapper skPaymentTransaction, PurchaseStatus status)
        : base(purchaseID, productID, verificationData, transactionDate, status)
    {
        SKPaymentTransaction = skPaymentTransaction;
        PendingCompletePurchase = status != PurchaseStatus.Pending;
    }

    /// <summary>The purchase of a transaction, with the app receipt (base64) to verify it.</summary>
    public static AppStorePurchaseDetails FromSKTransaction(SKPaymentTransactionWrapper transaction,
        string base64EncodedReceipt)
    {
        var status = StatusOf(transaction);
        return new AppStorePurchaseDetails(transaction.TransactionIdentifier, transaction.Payment.ProductIdentifier,
            new PurchaseVerificationData(base64EncodedReceipt, base64EncodedReceipt, Source),
            transaction.TransactionTimeStamp is { } seconds
                ? ((long) (seconds * 1000)).ToString(CultureInfo.InvariantCulture)
                : null,
            transaction, status)
        {
            Error = status is PurchaseStatus.Error or PurchaseStatus.Canceled
                ? new IAPError(Source, "purchase_error", transaction.Error?.Domain ?? "", transaction.Error?.UserInfo)
                : null
        };
    }

    /// <summary>The transaction as StoreKit describes it.</summary>
    public SKPaymentTransactionWrapper SKPaymentTransaction { get; }

    /// <summary>
    /// Where the purchase stands. Setting it also sets <see cref="PurchaseDetails.PendingCompletePurchase"/>: every
    /// transaction that is not pending has to be finished, failed and cancelled ones too.
    /// </summary>
    public override PurchaseStatus Status
    {
        get => base.Status;
        set
        {
            base.Status = value;
            PendingCompletePurchase = value != PurchaseStatus.Pending;
        }
    }

    /// <summary>
    /// The original purchase's transaction id (renewals and restores point to it). (Not in Dart, a shortcut to
    /// <see cref="SKPaymentTransaction"/>.)
    /// </summary>
    public string? OriginalTransactionId =>
        SKPaymentTransaction.OriginalTransaction?.TransactionIdentifier ?? SKPaymentTransaction.TransactionIdentifier;

    /// <summary>
    /// The payment's application username (a UUID becomes <c>appAccountToken</c> on the server). (Not in Dart, a
    /// shortcut to <see cref="SKPaymentTransaction"/>.)
    /// </summary>
    public string? ApplicationUsername => SKPaymentTransaction.Payment.ApplicationUsername;

    private static PurchaseStatus StatusOf(SKPaymentTransactionWrapper transaction) => transaction.TransactionState switch
    {
        SKPaymentTransactionStateWrapper.Purchasing or SKPaymentTransactionStateWrapper.Deferred =>
            PurchaseStatus.Pending,
        SKPaymentTransactionStateWrapper.Purchased => PurchaseStatus.Purchased,
        SKPaymentTransactionStateWrapper.Restored => PurchaseStatus.Restored,

        // SKErrorPaymentCancelled and SKErrorOverlayCancelled
        SKPaymentTransactionStateWrapper.Failed when transaction.Error is { Code: 2 or 15 } => PurchaseStatus.Canceled,
        _ => PurchaseStatus.Error
    };
}

/// <summary>
/// An App Store purchase with the App Store's own options. Equivalent to <c>AppStorePurchaseParam</c>.
/// </summary>
public sealed class AppStorePurchaseParam(ProductDetails productDetails, string? applicationUserName = null,
    int quantity = 1, bool simulatesAskToBuyInSandbox = false, SKPaymentDiscountWrapper? discount = null)
    : PurchaseParam(productDetails, applicationUserName)
{
    /// <summary>How many of a consumable to buy (Apple allows up to 10).</summary>
    public int Quantity { get; } = quantity;

    /// <summary>Whether the sandbox plays Ask to Buy: the purchase stays pending.</summary>
    public bool SimulatesAskToBuyInSandbox { get; } = simulatesAskToBuyInSandbox;

    /// <summary>
    /// The promotional offer to buy a subscription with. It has to be made for the same
    /// <see cref="PurchaseParam.ApplicationUserName"/>.
    /// </summary>
    public SKPaymentDiscountWrapper? Discount { get; } = discount;
}
