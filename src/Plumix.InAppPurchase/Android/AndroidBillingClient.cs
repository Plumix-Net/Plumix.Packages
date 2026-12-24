// Dart parity source (reference): pub.dev/packages/in_app_purchase_android 0.5.5, android/src/main/java/.../
// MethodCallHandlerImpl.java, BillingClientFactoryImpl.java, PluginPurchaseListener.java, Translator.kt (approximate)

using Android.BillingClient.Api;
using Activity = Android.App.Activity;
using PlayOneTimeOffer = Android.BillingClient.Api.ProductDetails.OneTimePurchaseOfferDetails;
using PlayProductDetails = Android.BillingClient.Api.ProductDetails;
using PlayReplacementMode =
    Android.BillingClient.Api.BillingFlowParams.SubscriptionUpdateParams.ReplacementMode;
using PlayUserChoiceDetails = Android.BillingClient.Api.UserChoiceDetails;

namespace Plumix.InAppPurchase;

/// <summary>
/// The Play Billing Library. Every asynchronous call goes through a listener of ours, never through the binding's
/// <c>Task</c> wrappers: <c>QueryProductDetailsAsync</c> builds its answer with a Java constructor that Billing 8
/// removed, so the callback throws <c>NoSuchMethodError</c> and the task never completes. The answers are copied inside
/// the callback.
/// </summary>
internal sealed class AndroidBillingClient : IBillingClient
{
    private const string Source = GooglePlayPurchaseDetails.Source;

    private static readonly BillingResultWrapper DisconnectedResult =
        new(BillingResponse.ServiceDisconnected, DebugMessage: "The billing client is not connected.");

    private readonly Lock _gate = new();
    private readonly Dictionary<string, (PlayProductDetails Native, ProductDetailsWrapper Details)> _products = [];
    private BillingClient? _client;
    private TaskCompletionSource<BillingResultWrapper>? _starting;

    public event Action<PurchasesResult>? PurchasesUpdated;

    public event Action<GooglePlayUserChoiceDetails>? UserChoiceSelected;

    public event Action? Disconnected;

    public bool IsReady => Client()?.IsReady ?? false;

    public Task<BillingResultWrapper> StartConnectionAsync(BillingChoiceMode mode)
    {
        BillingClient client;
        var connected = NewCompletion<BillingResultWrapper>();
        lock (_gate)
        {
            client = _client ??= CreateClient(mode);
            _starting = connected;
        }

        client.StartConnection(new StateListener(this, client, connected));
        return connected.Task;
    }

    public void EndConnection()
    {
        BillingClient? client;
        TaskCompletionSource<BillingResultWrapper>? starting;
        lock (_gate)
        {
            client = _client;
            starting = _starting;
            _client = null;
            _starting = null;
        }

        client?.EndConnection();
        starting?.TrySetResult(DisconnectedResult);
    }

    public Task<ProductDetailsResult> QueryProductDetailsAsync(IReadOnlyList<string> productIds, ProductType type) =>
        CallAsync<ProductDetailsResult>(result => new ProductDetailsResult(result, []), (client, done) =>
        {
            var products = productIds.Select(id => QueryProductDetailsParams.Product.NewBuilder()
                .SetProductId(id).SetProductType(TypeName(type)).Build()).ToList();
            client.QueryProductDetails(QueryProductDetailsParams.NewBuilder().SetProductList(products).Build(),
                new ProductDetailsListener(this, done));
        });

    public async Task<BillingResultWrapper> LaunchBillingFlowAsync(BillingFlowRequest request)
    {
        var activity = ActivityTracker.Current;
        PlayProductDetails product;
        lock (_gate)
        {
            request.Validate(id => _products.TryGetValue(id, out var known) ? known.Details : null,
                activity is not null);
            product = _products[request.Product].Native;
        }

        if (Client() is not { } client)
            return DisconnectedResult;

        return await OnUiThreadAsync(activity!, () =>
        {
            var productParams = BillingFlowParams.ProductDetailsParams.NewBuilder().SetProductDetails(product);
            if (request.OfferToken is not null)
                productParams.SetOfferToken(request.OfferToken);

            var flow = BillingFlowParams.NewBuilder().SetProductDetailsParamsList([productParams.Build()]);
            if (!string.IsNullOrEmpty(request.AccountId))
                flow.SetObfuscatedAccountId(request.AccountId);
            if (!string.IsNullOrEmpty(request.ObfuscatedProfileId))
                flow.SetObfuscatedProfileId(request.ObfuscatedProfileId);
            if (!string.IsNullOrEmpty(request.OldProduct) && request.PurchaseToken is not null)
                flow.SetSubscriptionUpdateParams(UpdateParams(request.PurchaseToken, request.ReplacementMode));

            return ToResult(client.LaunchBillingFlow(activity!, flow.Build()));
        }).ConfigureAwait(false);
    }

    public Task<PurchasesResult> QueryPurchasesAsync(ProductType type) =>
        CallAsync<PurchasesResult>(result => new PurchasesResult(result, []), (client, done) =>
            client.QueryPurchases(QueryPurchasesParams.NewBuilder().SetProductType(TypeName(type)).Build(),
                new PurchasesListener(done)));

    public Task<BillingResultWrapper> ConsumeAsync(string purchaseToken) =>
        CallAsync<BillingResultWrapper>(result => result, (client, done) =>
            client.Consume(ConsumeParams.NewBuilder().SetPurchaseToken(purchaseToken).Build(), new ResultListener(done)));

    public Task<BillingResultWrapper> AcknowledgePurchaseAsync(string purchaseToken) =>
        CallAsync<BillingResultWrapper>(result => result, (client, done) =>
            client.AcknowledgePurchase(AcknowledgePurchaseParams.NewBuilder().SetPurchaseToken(purchaseToken).Build(),
                new ResultListener(done)));

    public bool IsFeatureSupported(BillingClientFeature feature) => Client()?.IsFeatureSupported(feature switch
    {
        BillingClientFeature.AlternativeBillingOnly => BillingClient.FeatureType.AlternativeBillingOnly,
        BillingClientFeature.BillingConfig => BillingClient.FeatureType.BillingConfig,
        BillingClientFeature.ExternalOffer => BillingClient.FeatureType.ExternalOffer,
        BillingClientFeature.InAppMessaging => BillingClient.FeatureType.InAppMessaging,
        BillingClientFeature.PriceChangeConfirmation => BillingClient.FeatureType.PriceChangeConfirmation,
        BillingClientFeature.ProductDetails => BillingClient.FeatureType.ProductDetails,
        BillingClientFeature.Subscriptions => BillingClient.FeatureType.Subscriptions,
        BillingClientFeature.SubscriptionsUpdate => BillingClient.FeatureType.SubscriptionsUpdate,
        _ => throw new ArgumentOutOfRangeException(nameof(feature), feature, null)
    }).ResponseCode == BillingResponseCode.Ok;

    public Task<BillingConfigResult> GetBillingConfigAsync() =>
        CallAsync<BillingConfigResult>(result => new BillingConfigResult(result, ""), (client, done) =>
            client.GetBillingConfigAsync(GetBillingConfigParams.NewBuilder().Build(), new ConfigListener(done)));

    public Task<BillingResultWrapper> IsAlternativeBillingOnlyAvailableAsync() =>
        CallAsync<BillingResultWrapper>(result => result, (client, done) =>
            client.IsAlternativeBillingOnlyAvailableAsync(new ResultListener(done)));

    public async Task<BillingResultWrapper> ShowAlternativeBillingOnlyInformationDialogAsync()
    {
        var activity = CurrentActivity("the alternative billing dialog");
        if (Client() is not { } client)
            return DisconnectedResult;

        var done = NewCompletion<BillingResultWrapper>();
        var started = await OnUiThreadAsync(activity, () => ToResult(
            client.ShowAlternativeBillingOnlyInformationDialog(activity, new ResultListener(done)))).ConfigureAwait(false);

        // Not shown: the listener is not called then
        if (started.ResponseCode != BillingResponse.Ok)
            done.TrySetResult(started);
        return await done.Task.ConfigureAwait(false);
    }

    public Task<AlternativeBillingOnlyReportingDetailsWrapper> CreateAlternativeBillingOnlyReportingDetailsAsync() =>
        CallAsync<AlternativeBillingOnlyReportingDetailsWrapper>(
            result => new AlternativeBillingOnlyReportingDetailsWrapper(result.ResponseCode, result.DebugMessage),
            (client, done) => client.CreateAlternativeBillingOnlyReportingDetailsAsync(new ReportingListener(done)));

    public async Task<InAppMessageResultWrapper> ShowInAppMessagesAsync()
    {
        var activity = CurrentActivity("in-app messages");
        var done = NewCompletion<InAppMessageResultWrapper>();
        var started = Client() is { } client
            ? await OnUiThreadAsync(activity, () => ToResult(client.ShowInAppMessages(activity,
                InAppMessageParams.NewBuilder().AddAllInAppMessageCategoriesToShow().Build(),
                new InAppMessageListener(done)))).ConfigureAwait(false)
            : DisconnectedResult;

        if (started.ResponseCode != BillingResponse.Ok)
            throw new InAppPurchaseException(Source, started.ResponseCode.DartName(), started.DebugMessage);
        return await done.Task.ConfigureAwait(false);
    }

    private BillingClient? Client()
    {
        lock (_gate)
            return _client;
    }

    private BillingClient CreateClient(BillingChoiceMode mode)
    {
        var builder = BillingClient.NewBuilder(Android.App.Application.Context)
            .EnablePendingPurchases(PendingPurchasesParams.NewBuilder().EnableOneTimeProducts().Build());

        if (mode == BillingChoiceMode.AlternativeBillingOnly)
            builder.EnableAlternativeBillingOnly();
        else if (mode == BillingChoiceMode.UserChoiceBilling)
            builder.EnableUserChoiceBilling(new UserChoiceListener(this));

        return builder.SetListener(new UpdatesListener(this)).Build();
    }

    /// <summary>
    /// Runs a call that answers through a listener. Without a client it answers "disconnected", which the manager
    /// retries; a Java exception fails the task with Dart's code, <c>error</c>.
    /// </summary>
    private Task<T> CallAsync<T>(Func<BillingResultWrapper, T> disconnected,
        Action<BillingClient, TaskCompletionSource<T>> call)
    {
        if (Client() is not { } client)
            return Task.FromResult(disconnected(DisconnectedResult));

        var done = NewCompletion<T>();
        try
        {
            call(client, done);
        }
        catch (Java.Lang.Exception e)
        {
            done.TrySetException(Failure(e));
        }

        return done.Task;
    }

    private static Task<T> OnUiThreadAsync<T>(Activity activity, Func<T> action)
    {
        var done = NewCompletion<T>();
        activity.RunOnUiThread(() =>
        {
            try
            {
                done.TrySetResult(action());
            }
            catch (Java.Lang.Exception e)
            {
                done.TrySetException(Failure(e));
            }
#pragma warning disable CA1031 // the exception goes to the caller, through the task
            catch (Exception e)
#pragma warning restore CA1031
            {
                done.TrySetException(e);
            }
        });
        return done.Task;
    }

    private static Activity CurrentActivity(string purpose) => ActivityTracker.Current
        ?? throw new InAppPurchaseException(Source, "ACTIVITY_UNAVAILABLE", $"No activity is available to show {purpose}.");

    private static TaskCompletionSource<T> NewCompletion<T>() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static InAppPurchaseException Failure(Java.Lang.Exception e) => new(Source, "error", e.Message, e.ToString());

    /// <summary>Completes a call from its callback: an exception in Java's callback would crash the app.</summary>
    private static void Complete<T>(TaskCompletionSource<T> done, Func<T> answer)
    {
        try
        {
            // Play may answer twice; the first answer counts
            done.TrySetResult(answer());
        }
#pragma warning disable CA1031 // the exception goes to the caller, through the task
        catch (Exception e)
#pragma warning restore CA1031
        {
            done.TrySetException(e);
        }
    }

    private static BillingFlowParams.SubscriptionUpdateParams UpdateParams(string oldPurchaseToken, ReplacementMode? mode)
    {
        var update = BillingFlowParams.SubscriptionUpdateParams.NewBuilder().SetOldPurchaseToken(oldPurchaseToken);
        int? native = mode switch
        {
            ReplacementMode.WithTimeProration => PlayReplacementMode.WithTimeProration,
            ReplacementMode.ChargeProratedPrice => PlayReplacementMode.ChargeProratedPrice,
            ReplacementMode.WithoutProration => PlayReplacementMode.WithoutProration,
            ReplacementMode.Deferred => PlayReplacementMode.Deferred,
            ReplacementMode.ChargeFullPrice => PlayReplacementMode.ChargeFullPrice,
            _ => null
        };
#pragma warning disable CS0618 // Billing 8.1 deprecates it for a per-product parameter; the Dart plugin uses it too
        if (native is { } value)
            update.SetSubscriptionReplacementMode(value);
#pragma warning restore CS0618
        return update.Build();
    }

    private static string TypeName(ProductType type) =>
        type == ProductType.Subs ? BillingClient.ProductType.Subs : BillingClient.ProductType.Inapp;

    private static BillingResultWrapper ToResult(BillingResult result) => new(result.ResponseCode switch
    {
        BillingResponseCode.ServiceTimeout => BillingResponse.ServiceTimeout,
        BillingResponseCode.FeatureNotSupported => BillingResponse.FeatureNotSupported,
        BillingResponseCode.ServiceDisconnected => BillingResponse.ServiceDisconnected,
        BillingResponseCode.Ok => BillingResponse.Ok,
        BillingResponseCode.UserCancelled => BillingResponse.UserCanceled,
        BillingResponseCode.ServiceUnavailable => BillingResponse.ServiceUnavailable,
        BillingResponseCode.BillingUnavailable => BillingResponse.BillingUnavailable,
        BillingResponseCode.ItemUnavailable => BillingResponse.ItemUnavailable,
        BillingResponseCode.DeveloperError => BillingResponse.DeveloperError,
        BillingResponseCode.ItemAlreadyOwned => BillingResponse.ItemAlreadyOwned,
        BillingResponseCode.ItemNotOwned => BillingResponse.ItemNotOwned,
        BillingResponseCode.NetworkError => BillingResponse.NetworkError,
        _ => BillingResponse.Error
    }, result.OnPurchasesUpdatedSubResponseCode, result.DebugMessage);

    private static ProductDetailsWrapper ToDetails(PlayProductDetails details) => new(details.ProductId,
        details.ProductType == BillingClient.ProductType.Subs ? ProductType.Subs : ProductType.InApp,
        details.Title, details.Name, details.Description,
        details.GetOneTimePurchaseOfferDetails() is { } oneTime ? ToOffer(oneTime) : null,
        details.OneTimePurchaseOfferDetailsList is { } oneTimeOffers ? [.. oneTimeOffers.Select(ToOffer)] : null,
        details.GetSubscriptionOfferDetails() is { } offers ? [.. offers.Select(ToOffer)] : null);

    private static OneTimePurchaseOfferDetailsWrapper ToOffer(PlayOneTimeOffer offer) =>
        new(offer.FormattedPrice, offer.PriceAmountMicros, offer.PriceCurrencyCode);

    private static SubscriptionOfferDetailsWrapper ToOffer(PlayProductDetails.SubscriptionOfferDetails offer) => new(
        offer.BasePlanId, offer.OfferId, [.. offer.OfferTags], offer.OfferToken,
        [
            .. offer.PricingPhases.PricingPhaseList.Select(phase => new PricingPhaseWrapper(phase.BillingCycleCount,
                phase.BillingPeriod, phase.FormattedPrice, phase.PriceAmountMicros, phase.PriceCurrencyCode,
                phase.RecurrenceMode switch
                {
                    PlayProductDetails.RecurrenceMode.FiniteRecurring => RecurrenceMode.FiniteRecurring,
                    PlayProductDetails.RecurrenceMode.InfiniteRecurring => RecurrenceMode.InfiniteRecurring,
                    _ => RecurrenceMode.NonRecurring
                }))
        ],
        offer.InstallmentPlanDetails is { } plan
            ? new InstallmentPlanDetailsWrapper(plan.InstallmentPlanCommitmentPaymentsCount,
                plan.SubsequentInstallmentPlanCommitmentPaymentsCount)
            : null);

    private static PurchaseWrapper ToPurchase(Purchase purchase) => new(purchase.OrderId ?? "", purchase.PackageName,
        purchase.PurchaseTime, purchase.PurchaseToken, purchase.Signature, [.. purchase.Products],
        purchase.IsAutoRenewing, purchase.OriginalJson, purchase.IsAcknowledged, purchase.PurchaseState switch
        {
            PurchaseState.Purchased => PurchaseStateWrapper.Purchased,
            PurchaseState.Pending => PurchaseStateWrapper.Pending,
            _ => PurchaseStateWrapper.UnspecifiedState
        }, purchase.DeveloperPayload, purchase.AccountIdentifiers?.ObfuscatedAccountId,
        purchase.AccountIdentifiers?.ObfuscatedProfileId,
        purchase.GetPendingPurchaseUpdate() is { } update
            ? new PendingPurchaseUpdateWrapper(update.PurchaseToken, [.. update.Products])
            : null);

    private static PurchasesResult ToPurchases(BillingResult result, IList<Purchase>? purchases) =>
        new(ToResult(result), purchases is null ? [] : [.. purchases.Select(ToPurchase)]);

    private static GooglePlayUserChoiceDetails ToUserChoice(PlayUserChoiceDetails details) => new(
        details.OriginalExternalTransactionId ?? "", details.ExternalTransactionToken,
        [
            .. details.Products.Select(product => new GooglePlayUserChoiceDetailsProduct(product.Id,
                product.OfferToken ?? "", product.Type == BillingClient.ProductType.Subs
                    ? GooglePlayProductType.Subs
                    : GooglePlayProductType.InApp))
        ]);

    private sealed class StateListener(AndroidBillingClient owner, BillingClient client,
        TaskCompletionSource<BillingResultWrapper> connected) : Java.Lang.Object, IBillingClientStateListener
    {
        public void OnBillingSetupFinished(BillingResult result) => Complete(connected, () => ToResult(result));

        public void OnBillingServiceDisconnected()
        {
            connected.TrySetResult(DisconnectedResult);

            // Not for a client ended on purpose: another one takes its place
            if (ReferenceEquals(owner.Client(), client))
                owner.Disconnected?.Invoke();
        }
    }

    private sealed class UpdatesListener(AndroidBillingClient owner) : Java.Lang.Object, IPurchasesUpdatedListener
    {
        public void OnPurchasesUpdated(BillingResult result, IList<Purchase>? purchases) =>
            owner.PurchasesUpdated?.Invoke(ToPurchases(result, purchases));
    }

    private sealed class UserChoiceListener(AndroidBillingClient owner) : Java.Lang.Object, IUserChoiceBillingListener
    {
        public void UserSelectedAlternativeBilling(PlayUserChoiceDetails details) =>
            owner.UserChoiceSelected?.Invoke(ToUserChoice(details));
    }

    private sealed class ProductDetailsListener(AndroidBillingClient owner,
        TaskCompletionSource<ProductDetailsResult> done) : Java.Lang.Object, IProductDetailsResponseListener
    {
        public void OnProductDetailsResponse(BillingResult result, QueryProductDetailsResult answer) =>
            Complete(done, () =>
            {
                var products = new List<ProductDetailsWrapper>();
                foreach (var native in answer.ProductDetailsList)
                {
                    var details = ToDetails(native);
                    products.Add(details);
                    lock (owner._gate)
                        owner._products[details.ProductId] = (native, details);
                }

                return new ProductDetailsResult(ToResult(result), products);
            });
    }

    private sealed class PurchasesListener(TaskCompletionSource<PurchasesResult> done)
        : Java.Lang.Object, IPurchasesResponseListener
    {
        public void OnQueryPurchasesResponse(BillingResult result, IList<Purchase> purchases) =>
            Complete(done, () => ToPurchases(result, purchases));
    }

    /// <summary>The calls that answer with a billing result only.</summary>
    private sealed class ResultListener(TaskCompletionSource<BillingResultWrapper> done) : Java.Lang.Object,
        IConsumeResponseListener, IAcknowledgePurchaseResponseListener, IAlternativeBillingOnlyAvailabilityListener,
        IAlternativeBillingOnlyInformationDialogListener
    {
        public void OnConsumeResponse(BillingResult result, string purchaseToken) => Answer(result);

        public void OnAcknowledgePurchaseResponse(BillingResult result) => Answer(result);

        public void OnAlternativeBillingOnlyAvailabilityResponse(BillingResult result) => Answer(result);

        public void OnAlternativeBillingOnlyInformationDialogResponse(BillingResult result) => Answer(result);

        private void Answer(BillingResult result) => Complete(done, () => ToResult(result));
    }

    private sealed class ConfigListener(TaskCompletionSource<BillingConfigResult> done)
        : Java.Lang.Object, IBillingConfigResponseListener
    {
        public void OnBillingConfigResponse(BillingResult result, BillingConfig? config) =>
            Complete(done, () => new BillingConfigResult(ToResult(result), config?.CountryCode ?? ""));
    }

    private sealed class ReportingListener(TaskCompletionSource<AlternativeBillingOnlyReportingDetailsWrapper> done)
        : Java.Lang.Object, IAlternativeBillingOnlyReportingDetailsListener
    {
        public void OnAlternativeBillingOnlyTokenResponse(BillingResult result,
            AlternativeBillingOnlyReportingDetails? details) => Complete(done, () =>
        {
            var status = ToResult(result);
            return new AlternativeBillingOnlyReportingDetailsWrapper(status.ResponseCode, status.DebugMessage,
                details?.ExternalTransactionToken ?? "");
        });
    }

    private sealed class InAppMessageListener(TaskCompletionSource<InAppMessageResultWrapper> done)
        : Java.Lang.Object, IInAppMessageResponseListener
    {
        public void OnInAppMessageResponse(InAppMessageResult result) => Complete(done, () =>
            new InAppMessageResultWrapper(
                result.ResponseCode == InAppMessageResult.InAppMessageResponseCode.SubscriptionStatusUpdated
                    ? InAppMessageResponse.SubscriptionStatusUpdated
                    : InAppMessageResponse.NoActionNeeded, result.PurchaseToken));
    }
}
