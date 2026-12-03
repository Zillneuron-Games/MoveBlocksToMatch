using System;
using System.Collections.Generic;
using UnityEngine;
using Zillneuron.Ads;
using Zillneuron.Blockmates.Services.SignIn;
using Zillneuron.InAppPurchase;

public class PurchaseManager : MonoBehaviour, IPurchaser
{
    private int currentProductsCount;
    private bool adOpened;
    private bool storePurchasePending;

    // The store, the ads SDK and the account are used through these, so purchase flows can be tested with fakes.
    private IStoreGateway store;
    private IInterstitialGateway ads;
    private AccountService account;

    private IStoreGateway Store => store ??= new InAppPurchaseStoreGateway();

    private IInterstitialGateway Ads => ads ??= new AdsServiceInterstitialGateway();

    private AccountService Account => account != null ? account : AccountService.Instance;

    public int FromAdsProductsCount
    {
        get
        {
            return SettingsManager.Instance.Settings.FromAdsProductsCount;
        }
    }

    /// <summary>Test seam: use these instead of the SDK singletons.</summary>
    internal void UseServicesForTests(IStoreGateway storeGateway, IInterstitialGateway interstitialGateway, AccountService accountService)
    {
        store = storeGateway;
        ads = interstitialGateway;
        account = accountService;
    }

    public List<InAppProduct> GetProducts()
    {
        // Before the store has connected (offline, slow network, store unavailable) there is no product list yet;
        // asking the IAP package for it then throws a NullReferenceException and the Shop fails to open.
        if (!Store.IsInitialized)
        {
            return new List<InAppProduct>();
        }

        return Store.GetProducts();
    }

    public void RestorePurchases()
    {
        Store.RestorePurchases(RestorePurchasesHandler);
    }

    private void RestorePurchasesHandler(ERestorePurchaseResult result)
    {
        Debug.Log($"Restore Purchases Result: {result}");
    }

    public void BuyFromStore(string productId)
    {
        AccountService account = Account;
        if (storePurchasePending || !account.IsReady)
        {
            return;
        }

        StoreProductSettings product = FindStoreProduct(productId);
        if (product == null)
        {
            Debug.LogWarning("The requested product is missing from the store catalog.");
            return;
        }

        bool grantsHints = product.GrantAmount > 0;
        if (grantsHints && !account.TryBeginHintPurchase())
        {
            return;
        }

        storePurchasePending = true;
        try
        {
            Store.BuyProduct(productId, (purchasedId, result, transactionId) =>
            {
                try
                {
                    if (result == EBuyProductResult.Succeeded && !string.IsNullOrWhiteSpace(transactionId) &&
                        string.Equals(purchasedId, product.ProductId, StringComparison.Ordinal))
                    {
                        if (grantsHints)
                        {
                            account.GrantPurchasedHints(product.GrantAmount, transactionId);
                        }
                    }
                    else if (result != EBuyProductResult.UserCancelled)
                    {
                        Debug.LogWarning($"Store purchase did not complete: {result} ({purchasedId}).");
                    }
                }
                finally
                {
                    FinishStorePurchase(account, grantsHints);
                }
            });
        }
        catch
        {
            FinishStorePurchase(account, grantsHints);
            throw;
        }
    }

    private void FinishStorePurchase(AccountService account, bool grantsHints)
    {
        storePurchasePending = false;
        if (grantsHints)
        {
            account.EndHintPurchase();
        }
    }

    private static StoreProductSettings FindStoreProduct(string productId)
    {
        foreach (StoreProductSettings product in SettingsManager.Instance.Settings.StoreProducts)
        {
            if (string.Equals(product.ProductId, productId, StringComparison.Ordinal))
            {
                return product;
            }
        }

        return null;
    }

    public void GetFromAds(int count)
    {
        currentProductsCount = count;
        adOpened = false;

        // Remove first so repeated taps never stack handlers.
        Ads.RemoveHandler(GetFromAdsHandler);
        Ads.AddHandler(GetFromAdsHandler);
        Ads.ShowInterstitial();
    }

    private void GetFromAdsHandler(EAdResult result, string message)
    {
        switch (result)
        {
            case EAdResult.Opened:
                adOpened = true;
                return;

            case EAdResult.Closed:
                // The player watched the ad: grant the hints once.
                if (adOpened && currentProductsCount > 0)
                {
                    AccountService account = Account;
                    if (account != null && account.IsReady)
                    {
                        account.AddHints(currentProductsCount);
                    }
                    else
                    {
                        Debug.LogWarning("Ad finished but the account is not ready; no hints granted.");
                    }
                }
                break;

            case EAdResult.Failed:
            case EAdResult.Rejected:
                Debug.Log($"Get From Ads: no ad shown ({result}: {message}).");
                break;

            default:
                // Loaded, Clicked, ImpressionRecorded, AdPaid: keep waiting for Closed.
                return;
        }

        currentProductsCount = 0;
        adOpened = false;
        Ads.RemoveHandler(GetFromAdsHandler);
    }

    // ---------- SDK access ----------

    internal interface IStoreGateway
    {
        bool IsInitialized { get; }

        List<InAppProduct> GetProducts();

        void BuyProduct(string productId, Action<string, EBuyProductResult, string> callback);

        void RestorePurchases(Action<ERestorePurchaseResult> callback);
    }

    internal interface IInterstitialGateway
    {
        void AddHandler(Action<EAdResult, string> handler);

        void RemoveHandler(Action<EAdResult, string> handler);

        void ShowInterstitial();
    }

    private sealed class InAppPurchaseStoreGateway : IStoreGateway
    {
        public bool IsInitialized => InAppPurchaseService.Instance.IsPurchasingInitialized;

        public List<InAppProduct> GetProducts() => InAppPurchaseService.Instance.GetProducts();

        public void BuyProduct(string productId, Action<string, EBuyProductResult, string> callback) => InAppPurchaseService.Instance.BuyProduct(productId, callback);

        public void RestorePurchases(Action<ERestorePurchaseResult> callback) => InAppPurchaseService.Instance.RestorePurchases(callback);
    }

    private sealed class AdsServiceInterstitialGateway : IInterstitialGateway
    {
        public void AddHandler(Action<EAdResult, string> handler) => AdsService.Instance.AddInterstitialNewEventRisedHandler(handler);

        public void RemoveHandler(Action<EAdResult, string> handler) => AdsService.Instance.RemoveInterstitialNewEventRisedHandler(handler);

        public void ShowInterstitial() => AdsService.Instance.ShowInterstitial();
    }
}
