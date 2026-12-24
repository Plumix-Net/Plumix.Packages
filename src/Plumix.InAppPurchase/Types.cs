// Dart parity source (reference): pub.dev/packages/in_app_purchase_platform_interface 1.4.1, lib/src/types/*.dart and
// lib/src/errors/*.dart (approximate). The stores' own types are in GooglePlay/ and AppStore/.

namespace Plumix.InAppPurchase;

/// <summary>A product as the store sells it. Equivalent to <c>ProductDetails</c>.</summary>
public class ProductDetails
{
    /// <summary>Creates the details.</summary>
    public ProductDetails(string id, string title, string description, string price, double rawPrice,
        string currencyCode, string currencySymbol = "")
    {
        Id = id;
        Title = title;
        Description = description;
        Price = price;
        RawPrice = rawPrice;
        CurrencyCode = currencyCode;
        CurrencySymbol = currencySymbol;
    }

    /// <summary>The product id configured in App Store Connect / Play Console.</summary>
    public string Id { get; }

    /// <summary>The product's title.</summary>
    public string Title { get; }

    /// <summary>The product's description.</summary>
    public string Description { get; }

    /// <summary>The price formatted for the user's store and locale (<c>4,99 €</c>).</summary>
    public string Price { get; }

    /// <summary>The price as a number in <see cref="CurrencyCode"/>.</summary>
    public double RawPrice { get; }

    /// <summary>The ISO 4217 currency code.</summary>
    public string CurrencyCode { get; }

    /// <summary>The currency symbol, or the currency code when the locale has none.</summary>
    public string CurrencySymbol { get; }
}

/// <summary>A subscription's billing period.</summary>
/// <param name="Count">How many units.</param>
/// <param name="Unit">The unit.</param>
public sealed record SubscriptionPeriod(int Count, SubscriptionPeriodUnit Unit);

/// <summary>The unit of a <see cref="SubscriptionPeriod"/>.</summary>
public enum SubscriptionPeriodUnit
{
    /// <summary>Days.</summary>
    Day,

    /// <summary>Weeks.</summary>
    Week,

    /// <summary>Months.</summary>
    Month,

    /// <summary>Years.</summary>
    Year
}

/// <summary>The answer of a product query. Equivalent to <c>ProductDetailsResponse</c>.</summary>
/// <param name="ProductDetails">The products found.</param>
/// <param name="NotFoundIDs">Ids the store does not know.</param>
/// <param name="Error">The error of the query, if it failed.</param>
public sealed record ProductDetailsResponse(IReadOnlyList<ProductDetails> ProductDetails,
    IReadOnlyList<string> NotFoundIDs, IAPError? Error = null);

/// <summary>Where a purchase stands. Equivalent to <c>PurchaseStatus</c>.</summary>
public enum PurchaseStatus
{
    /// <summary>Waiting: being processed, deferred (Ask to Buy) or a pending payment.</summary>
    Pending,

    /// <summary>Paid; deliver the product, then <see cref="InAppPurchase.CompletePurchaseAsync"/>.</summary>
    Purchased,

    /// <summary>Failed; see <see cref="PurchaseDetails.Error"/>.</summary>
    Error,

    /// <summary>A purchase made before, returned by a restore.</summary>
    Restored,

    /// <summary>The user cancelled.</summary>
    Canceled
}

/// <summary>What the backend verifies a purchase with. Equivalent to <c>PurchaseVerificationData</c>.</summary>
/// <param name="LocalVerificationData">For checks on the device (Play: the purchase JSON; App Store: the receipt).</param>
/// <param name="ServerVerificationData">For the server (Play: the purchase token; App Store: the app receipt,
/// base64).</param>
/// <param name="Source">Which store: <c>google_play</c> or <c>app_store</c>.</param>
public sealed record PurchaseVerificationData(string LocalVerificationData, string ServerVerificationData, string Source);

/// <summary>A purchase, as the purchase stream reports it. Equivalent to <c>PurchaseDetails</c>.</summary>
public class PurchaseDetails
{
    private PurchaseStatus _status;

    /// <summary>Creates the details.</summary>
    public PurchaseDetails(string? purchaseID, string productID, PurchaseVerificationData verificationData,
        string? transactionDate, PurchaseStatus status)
    {
        PurchaseID = purchaseID;
        ProductID = productID;
        VerificationData = verificationData;
        TransactionDate = transactionDate;
        _status = status;
    }

    /// <summary>The store's id of the purchase (App Store: the transaction id; Play: the order id).</summary>
    public string? PurchaseID { get; }

    /// <summary>The product bought.</summary>
    public string ProductID { get; }

    /// <summary>What to verify the purchase with.</summary>
    public PurchaseVerificationData VerificationData { get; }

    /// <summary>When it was bought, in milliseconds since the Unix epoch (as a string, as in Dart).</summary>
    public string? TransactionDate { get; }

    /// <summary>Where the purchase stands.</summary>
    public virtual PurchaseStatus Status
    {
        get => _status;
        set => _status = value;
    }

    /// <summary>
    /// The error, when <see cref="Status"/> is <see cref="PurchaseStatus.Error"/>; the stores also describe a
    /// <see cref="PurchaseStatus.Canceled"/> purchase here, so test the status, not this property.
    /// </summary>
    public IAPError? Error { get; set; }

    /// <summary>
    /// Whether <see cref="InAppPurchase.CompletePurchaseAsync"/> must still be called: the App Store finishes the
    /// transaction then, Play acknowledges it (unacknowledged Play purchases are refunded after three days). False for
    /// a <see cref="PurchaseStatus.Pending"/> purchase, which neither store lets complete (Dart's Android implementation
    /// reports true), and after the purchase was completed or consumed (Dart keeps true).
    /// </summary>
    public bool PendingCompletePurchase { get; set; }
}

/// <summary>What to buy. Equivalent to <c>PurchaseParam</c>.</summary>
public class PurchaseParam
{
    /// <summary>Creates the parameter.</summary>
    public PurchaseParam(ProductDetails productDetails, string? applicationUserName = null)
    {
        ProductDetails = productDetails;
        ApplicationUserName = applicationUserName;
    }

    /// <summary>The product (from <see cref="InAppPurchase.QueryProductDetailsAsync"/>).</summary>
    public ProductDetails ProductDetails { get; }

    /// <summary>
    /// The app's id of the user, attached to the purchase so the server can match it: App Store's
    /// <c>applicationUsername</c> (a UUID string becomes the transaction's <c>appAccountToken</c>), Play's obfuscated
    /// account id (at most 64 characters).
    /// </summary>
    public string? ApplicationUserName { get; }
}

/// <summary>An error the store reported. Equivalent to <c>IAPError</c>.</summary>
/// <param name="Source">Which store.</param>
/// <param name="Code">The store's code.</param>
/// <param name="Message">The store's message.</param>
/// <param name="Details">More, when there is.</param>
public sealed record IAPError(string Source, string Code, string Message, object? Details = null)
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"IAPError(code: {Code}, source: {Source}, message: {Message}, details: {Details ?? "null"})";
}

/// <summary>
/// A failed store call. Equivalent to <c>InAppPurchaseException</c>, and what this port throws where the Dart packages
/// throw a <c>PlatformException</c> (same code, message and details) or an <c>SKError</c>. Its
/// <see cref="Exception.Message"/> is Dart's <c>toString()</c>.
/// </summary>
public sealed class InAppPurchaseException : Exception
{
    /// <summary>Creates the exception.</summary>
    public InAppPurchaseException(string source, string code, string? message = null, object? details = null)
        : base($"InAppPurchaseException({code}, {message}, {source})")
    {
        Source = source;
        Code = code;
        Reason = message;
        Details = details;
    }

    /// <summary>Which store.</summary>
    public new string Source { get; }

    /// <summary>The store's code.</summary>
    public string Code { get; }

    /// <summary>The store's message.</summary>
    public string? Reason { get; }

    /// <summary>More, when there is: a failed App Store restore puts its <see cref="SKError"/> here.</summary>
    public object? Details { get; }

    internal IAPError ToError() => new(Source, Code, Reason ?? "", Details);
}
