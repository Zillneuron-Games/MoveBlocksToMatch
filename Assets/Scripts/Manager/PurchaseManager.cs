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

    public int FromAdsProductsCount
    {
        get
        {
            return SettingsManager.Instance.Settings.FromAdsProductsCount;
        }
    }

    public List<InAppProduct> GetProducts()
    {
        return InAppPurchaseService.Instance.GetProducts();
    }

    public void RestorePurchases()
    {
        InAppPurchaseService.Instance.RestorePurchases(RestorePurchasesHandler);
    }

    private void RestorePurchasesHandler(ERestorePurchaseResult result)
    {
        Debug.Log($"Restore Purchases Result: {result}");
    }

    public void BuyFromStore(string productId)
    {
        AccountService account = AccountService.Instance;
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
            InAppPurchaseService.Instance.BuyProduct(productId, (purchasedId, result, transactionId) =>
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
        AdsService.Instance.RemoveInterstitialNewEventRisedHandler(GetFromAdsHandler);
        AdsService.Instance.AddInterstitialNewEventRisedHandler(GetFromAdsHandler);
        AdsService.Instance.ShowInterstitial();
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
                    AccountService account = AccountService.Instance;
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
        AdsService.Instance.RemoveInterstitialNewEventRisedHandler(GetFromAdsHandler);
    }
}
