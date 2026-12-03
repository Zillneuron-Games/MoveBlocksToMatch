using System;
using System.Collections.Generic;
using Zillneuron.Ads;
using Zillneuron.InAppPurchase;

/// <summary>
/// Stand-in for the Unity IAP wrapper (com.zillneuron.inapppurchase). Purchases never reach a store: each request is
/// queued and the test decides when and how the store answers (success, cancel, failure, duplicate, late).
/// When not initialized it behaves like the real wrapper: GetProducts throws (no store controller yet) and
/// BuyProduct answers PurchasingUnavailable at once.
/// </summary>
internal sealed class FakeStoreGateway : PurchaseManager.IStoreGateway
{
    public sealed class Request
    {
        public string ProductId;
        public Action<string, EBuyProductResult, string> Callback;
    }

    public bool Initialized = true;
    public readonly List<Request> Requests = new List<Request>();
    public int RestoreCalls;

    public bool IsInitialized => Initialized;

    public List<InAppProduct> GetProducts()
    {
        if (!Initialized)
        {
            throw new NullReferenceException("Fake store: no store controller (mirrors InAppPurchaseRunner.GetProducts before initialization).");
        }

        return new List<InAppProduct>();
    }

    public void BuyProduct(string productId, Action<string, EBuyProductResult, string> callback)
    {
        if (!Initialized)
        {
            callback(productId, EBuyProductResult.PurchasingUnavailable, string.Empty);
            return;
        }

        Requests.Add(new Request { ProductId = productId, Callback = callback });
    }

    public void RestorePurchases(Action<ERestorePurchaseResult> callback)
    {
        RestoreCalls++;
        callback(Initialized ? ERestorePurchaseResult.PlatformNotSupported : ERestorePurchaseResult.PurchasingUnavailable);
    }

    /// <summary>Answers a request the way the store would.</summary>
    public void Answer(Request request, EBuyProductResult result, string transactionId = "")
    {
        request.Callback(request.ProductId, result, result == EBuyProductResult.Succeeded ? transactionId : string.Empty);
    }
}

/// <summary>Stand-in for AdsService's interstitial events. No SDK, no ad requests, no impressions.</summary>
internal sealed class FakeInterstitialGateway : PurchaseManager.IInterstitialGateway
{
    private event Action<EAdResult, string> handlers;

    public int ShowCalls;
    public int HandlerCount => handlers?.GetInvocationList().Length ?? 0;

    public void AddHandler(Action<EAdResult, string> handler) => handlers += handler;

    public void RemoveHandler(Action<EAdResult, string> handler) => handlers -= handler;

    public void ShowInterstitial() => ShowCalls++;

    public void Raise(EAdResult result) => handlers?.Invoke(result, result.ToString());
}
