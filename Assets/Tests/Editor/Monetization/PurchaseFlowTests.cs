using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.TestTools;
using Zillneuron.Ads;
using Zillneuron.InAppPurchase;
using static AccountTestRig;

/// <summary>
/// The Shop's purchase and "hints for watching an ad" flows (PurchaseManager) on the real AccountService, with a fake
/// store and a fake interstitial SDK: no store, no ad network, no impressions, no money. Product data comes from the
/// project's GlobalSettings catalog (read only).
/// </summary>
[TestFixture]
public class PurchaseFlowTests
{
    private const string RemoveAdsId = "com.unity.RemoveAds";

    private AccountTestRig rig;
    private FakeStoreGateway store;
    private FakeInterstitialGateway ads;
    private PurchaseManager purchases;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        rig = new AccountTestRig();
        store = new FakeStoreGateway();
        ads = new FakeInterstitialGateway();
        var holder = new GameObject("PurchaseManager") { hideFlags = HideFlags.HideAndDontSave };
        holder.SetActive(false);
        purchases = holder.AddComponent<PurchaseManager>();
        purchases.UseServicesForTests(store, ads, rig.Account);

        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        Task guest = rig.Account.PlayAsGuestAsync();
        yield return Await(guest);
        Check(guest);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return rig.Drain();
        UnityEngine.Object.DestroyImmediate(purchases.gameObject);
        rig.Dispose();
    }

    /// <summary>The hint packs of the project's catalog, by product id (so each case has a readable name).</summary>
    public static IEnumerable<string> HintPackIds()
    {
        foreach (StoreProductSettings product in UnityEditor.AssetDatabase.LoadAssetAtPath<GlobalSettings>(GameplayTestHarness.GlobalSettingsPath).StoreProducts)
        {
            if (product.GrantAmount > 0)
            {
                yield return product.ProductId;
            }
        }
    }

    private StoreProductSettings Product(string productId)
    {
        foreach (StoreProductSettings product in rig.Settings.StoreProducts)
        {
            if (product.ProductId == productId)
            {
                return product;
            }
        }

        Assert.Fail("not in the catalog: " + productId);
        return null;
    }

    // ---------- catalog ----------

    [Test]
    public void TheCatalogHasThreeConsumableHintPacksAndANonConsumableRemoveAds()
    {
        var byId = new Dictionary<string, StoreProductSettings>();
        foreach (StoreProductSettings product in rig.Settings.StoreProducts)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(product.ProductId));
            Assert.IsTrue(!byId.ContainsKey(product.ProductId), "duplicate product id " + product.ProductId);
            byId[product.ProductId] = product;
        }

        Assert.AreEqual(4, byId.Count);
        Assert.AreEqual(50, byId["com.unity.50hints"].GrantAmount);
        Assert.AreEqual(250, byId["com.unity.250hints"].GrantAmount);
        Assert.AreEqual(1000, byId["com.unity.1000hints"].GrantAmount);
        foreach (string id in new[] { "com.unity.50hints", "com.unity.250hints", "com.unity.1000hints" })
        {
            Assert.AreEqual(ProductType.Consumable, byId[id].PurchaseType, id);
        }

        Assert.AreEqual(ProductType.NonConsumable, byId[RemoveAdsId].PurchaseType);
        Assert.AreEqual(0, byId[RemoveAdsId].GrantAmount);
        Assert.AreEqual(3, rig.Settings.FromAdsProductsCount, "hints for watching an ad");
    }

    [Test]
    public void TheStoreIsConfiguredWithExactlyTheCatalogProducts()
    {
        var settings = ScriptableObject.CreateInstance<InAppPurchaseSettingsScriptableObject>();
        try
        {
            List<InAppProductMetadata> registered = settings.GetProducts();

            Assert.AreEqual(rig.Settings.StoreProducts.Count, registered.Count);
            for (int i = 0; i < registered.Count; i++)
            {
                Assert.AreEqual(rig.Settings.StoreProducts[i].ProductId, registered[i].Id);
                Assert.AreEqual(rig.Settings.StoreProducts[i].PurchaseType, registered[i].Type);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }

    // ---------- hint packs ----------

    [TestCaseSource(nameof(HintPackIds))]
    public void EachHintPackGrantsItsQuantityExactlyOnce(string productId)
    {
        StoreProductSettings pack = Product(productId);
        int before = rig.Account.Hints;
        string tx = rig.Prefs.NewTransactionId();

        purchases.BuyFromStore(pack.ProductId);
        Assert.AreEqual(1, store.Requests.Count);
        Assert.AreEqual(before, rig.Account.Hints, "nothing is granted for pressing the button");

        store.Answer(store.Requests[0], EBuyProductResult.Succeeded, tx);
        Assert.AreEqual(before + pack.GrantAmount, rig.Account.Hints);

        store.Answer(store.Requests[0], EBuyProductResult.Succeeded, tx);   // the same transaction delivered again
        Assert.AreEqual(before + pack.GrantAmount, rig.Account.Hints, "a transaction is granted once");
    }

    [Test]
    public void DifferentPacksBoughtOneAfterAnotherAddUp()
    {
        int before = rig.Account.Hints;
        int expected = before;
        foreach (string productId in HintPackIds())
        {
            StoreProductSettings pack = Product(productId);
            purchases.BuyFromStore(pack.ProductId);
            store.Answer(store.Requests[store.Requests.Count - 1], EBuyProductResult.Succeeded, rig.Prefs.NewTransactionId());
            expected += pack.GrantAmount;
        }

        Assert.AreEqual(expected, rig.Account.Hints);
        Assert.AreEqual(before + 1300, rig.Account.Hints);
    }

    [TestCase(EBuyProductResult.UserCancelled)]
    [TestCase(EBuyProductResult.PaymentDeclined)]
    [TestCase(EBuyProductResult.PurchasingUnavailable)]
    [TestCase(EBuyProductResult.ExistingPurchasePending)]
    [TestCase(EBuyProductResult.Unknown)]
    public void AnUnsuccessfulPurchaseGrantsNothingAndTheShopStaysUsable(EBuyProductResult result)
    {
        int before = rig.Account.Hints;

        purchases.BuyFromStore("com.unity.50hints");
        store.Answer(store.Requests[0], result);

        Assert.AreEqual(before, rig.Account.Hints);
        purchases.BuyFromStore("com.unity.50hints");
        Assert.AreEqual(2, store.Requests.Count, "a new purchase can be started");
    }

    [Test]
    public void ASuccessWithoutATransactionIdOrForAnotherProductGrantsNothing()
    {
        int before = rig.Account.Hints;

        purchases.BuyFromStore("com.unity.50hints");
        store.Requests[0].Callback("com.unity.50hints", EBuyProductResult.Succeeded, "  ");
        purchases.BuyFromStore("com.unity.50hints");
        store.Requests[1].Callback("com.unity.1000hints", EBuyProductResult.Succeeded, rig.Prefs.NewTransactionId());

        Assert.AreEqual(before, rig.Account.Hints);
    }

    [Test]
    public void RapidTapsStartOnlyOnePurchase()
    {
        for (int i = 0; i < 10; i++)
        {
            purchases.BuyFromStore("com.unity.250hints");
            purchases.BuyFromStore("com.unity.50hints");
        }

        Assert.AreEqual(1, store.Requests.Count);
    }

    [Test]
    public void ALateAnswerStillGrantsAndOnlyThenFreesTheShop()
    {
        int before = rig.Account.Hints;
        purchases.BuyFromStore("com.unity.50hints");
        purchases.BuyFromStore("com.unity.50hints");
        Assert.AreEqual(1, store.Requests.Count, "still waiting for the store");

        store.Answer(store.Requests[0], EBuyProductResult.Succeeded, rig.Prefs.NewTransactionId());

        Assert.AreEqual(before + 50, rig.Account.Hints);
        purchases.BuyFromStore("com.unity.50hints");
        Assert.AreEqual(2, store.Requests.Count);
    }

    // ---------- store not ready ----------

    /// <summary>
    /// Regression MON-04: before the store had connected (offline launch, slow network, store unavailable) opening the
    /// Shop asked the IAP wrapper for its products, which threw a NullReferenceException, so the Shop could not open.
    /// </summary>
    [Test]
    public void BeforeTheStoreConnectsTheShopGetsAnEmptyProductListInsteadOfAnException()
    {
        store.Initialized = false;

        List<InAppProduct> products = null;
        Assert.DoesNotThrow(() => products = purchases.GetProducts());
        Assert.AreEqual(0, products.Count);

        int before = rig.Account.Hints;
        purchases.BuyFromStore("com.unity.50hints");
        Assert.AreEqual(before, rig.Account.Hints, "an unavailable store grants nothing");

        store.Initialized = true;
        purchases.BuyFromStore("com.unity.50hints");
        Assert.AreEqual(1, store.Requests.Count, "purchasing works once the store is ready");
    }

    [Test]
    public void RestorePurchasesAsksTheStoreOnceAndGrantsNothing()
    {
        int before = rig.Account.Hints;
        LogAssert.Expect(LogType.Log, "Restore Purchases Result: PlatformNotSupported");

        purchases.RestorePurchases();

        Assert.AreEqual(1, store.RestoreCalls);
        Assert.AreEqual(before, rig.Account.Hints, "consumables are never restored");
    }

    // ---------- account ownership ----------

    [UnityTest]
    public IEnumerator AnOpenHintPurchaseBlocksSwitchingAccountsAndIsGrantedToTheBuyer()
    {
        int guestHints = rig.Account.Hints;
        purchases.BuyFromStore("com.unity.50hints");
        rig.Identity.NextAccountId = rig.Prefs.NewAccountId();

        Task blocked = rig.Account.LogInAsync();
        yield return Await(blocked);
        Assert.IsInstanceOf<InvalidOperationException>(blocked.Exception?.InnerException, "no account change while the store is answering");
        Assert.IsTrue(rig.Account.IsGuest);

        store.Answer(store.Requests[0], EBuyProductResult.Succeeded, rig.Prefs.NewTransactionId());
        Assert.AreEqual(guestHints + 50, rig.Account.Hints, "granted to the player who paid");

        Task login = rig.Account.LogInAsync();
        yield return Await(login);
        Check(login);
        Assert.AreEqual(guestHints + 50, rig.Account.Hints, "registration carries the purchase into the new account");
    }

    // ---------- Remove Ads ----------

    /// <summary>
    /// KNOWN ISSUE MON-01 (P0, needs a product decision): Remove Ads can be bought, but a successful purchase is not
    /// recorded anywhere and changes nothing (there is no entitlement in the game). This records the current behaviour.
    /// </summary>
    [Test, Category("KnownIssue")]
    public void KnownIssue_ASuccessfulRemoveAdsPurchaseIsNotRecordedAnywhere()
    {
        int before = rig.Account.Hints;

        purchases.BuyFromStore(RemoveAdsId);
        Assert.AreEqual(1, store.Requests.Count, "Remove Ads is offered and sent to the store");
        store.Answer(store.Requests[0], EBuyProductResult.Succeeded, rig.Prefs.NewTransactionId());

        Assert.AreEqual(before, rig.Account.Hints);
        Assert.IsFalse(PlayerPrefs.HasKey("remove_ads"), "no entitlement is stored");
        purchases.BuyFromStore(RemoveAdsId);
        Assert.AreEqual(2, store.Requests.Count, "and it can be bought again (the store would refuse it as already owned)");
    }

    // ---------- hints for watching an ad ----------

    [Test]
    public void WatchingTheAdToTheEndGrantsTheHintsOnce()
    {
        int before = rig.Account.Hints;

        purchases.GetFromAds(3);
        ads.Raise(EAdResult.Loaded);
        ads.Raise(EAdResult.Opened);
        ads.Raise(EAdResult.ImpressionRecorded);
        ads.Raise(EAdResult.Closed);
        ads.Raise(EAdResult.Closed);   // a duplicate close

        Assert.AreEqual(1, ads.ShowCalls);
        Assert.AreEqual(before + 3, rig.Account.Hints);
        Assert.AreEqual(0, ads.HandlerCount, "the reward handler is removed after the ad");
    }

    [TestCase(EAdResult.Failed)]
    [TestCase(EAdResult.Rejected)]
    public void AnAdThatIsNotShownGrantsNothing(EAdResult result)
    {
        int before = rig.Account.Hints;

        purchases.GetFromAds(3);
        ads.Raise(result);
        ads.Raise(EAdResult.Closed);

        Assert.AreEqual(before, rig.Account.Hints);
        Assert.AreEqual(0, ads.HandlerCount);
    }

    [Test]
    public void ACloseWithoutTheAdHavingOpenedGrantsNothing()
    {
        int before = rig.Account.Hints;

        purchases.GetFromAds(3);
        ads.Raise(EAdResult.Closed);

        Assert.AreEqual(before, rig.Account.Hints);
    }

    [Test]
    public void RepeatedTapsNeverStackRewardHandlers()
    {
        int before = rig.Account.Hints;
        for (int i = 0; i < 5; i++)
        {
            purchases.GetFromAds(3);
        }

        Assert.AreEqual(1, ads.HandlerCount);
        ads.Raise(EAdResult.Opened);
        ads.Raise(EAdResult.Closed);
        Assert.AreEqual(before + 3, rig.Account.Hints);
    }

    /// <summary>
    /// KNOWN ISSUE MON-03: the ads SDK is never configured (AdsService.InitializeSettings is never called), so
    /// ShowInterstitial returns without any event. The request stays armed, and the next interstitial that opens and
    /// closes for any reason would pay out the hints. Today no other interstitial exists, so it is latent.
    /// </summary>
    [Test, Category("KnownIssue")]
    public void KnownIssue_AnUnansweredAdRequestStaysArmed()
    {
        int before = rig.Account.Hints;

        purchases.GetFromAds(3);           // the SDK silently shows nothing
        Assert.AreEqual(1, ads.HandlerCount, "still waiting");
        ads.Raise(EAdResult.Opened);       // some later, unrelated interstitial
        ads.Raise(EAdResult.Closed);

        Assert.AreEqual(before + 3, rig.Account.Hints, "current behaviour: the old request pays out");
    }
}
