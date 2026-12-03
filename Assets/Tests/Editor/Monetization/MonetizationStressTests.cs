using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Zillneuron.Ads;
using Zillneuron.InAppPurchase;
using static AccountTestRig;

/// <summary>
/// Seeded random sequences of Shop and ad-reward activity against the real PurchaseManager and AccountService with a
/// fake store and fake ads SDK: rapid taps, answers that are late, duplicated, failed or cancelled, re-delivered
/// transactions, the store going away, hint spending, ad events in any order, and sign-in/sign-out between operations.
/// After every step: the balance equals the model (starting balance + each distinct successful purchase once + each
/// completed ad once - hints spent), never goes negative, at most one store purchase is open, and nothing throws.
/// </summary>
[TestFixture]
public class MonetizationStressTests
{
    private const int Operations = 400;

    [UnityTest, Timeout(600000)]
    public IEnumerator RandomShopActivity_Seed5() => Run(5);

    [UnityTest, Timeout(600000)]
    public IEnumerator RandomShopActivity_Seed31() => Run(31);

    [UnityTest, Timeout(600000)]
    public IEnumerator RandomShopActivity_Seed2026() => Run(2026);

    private static IEnumerator Run(int seed)
    {
        var random = new System.Random(seed);
        using (var rig = new AccountTestRig())
        {
            var store = new FakeStoreGateway();
            var ads = new FakeInterstitialGateway();
            var holder = new GameObject("PurchaseManager") { hideFlags = HideFlags.HideAndDontSave };
            holder.SetActive(false);
            PurchaseManager purchases = holder.AddComponent<PurchaseManager>();
            purchases.UseServicesForTests(store, ads, rig.Account);
            try
            {
                Task init = rig.Account.InitializeAsync();
                yield return Await(init);
                Task guest = rig.Account.PlayAsGuestAsync();
                yield return Await(guest);
                Check(guest);

                var packs = new List<StoreProductSettings>();
                foreach (StoreProductSettings product in rig.Settings.StoreProducts)
                {
                    packs.Add(product);
                }

                int expected = rig.Account.Hints;
                // Transactions already granted, per product (the store only re-delivers a transaction for its own product).
                var usedTransactions = new Dictionary<string, List<string>>();
                FakeStoreGateway.Request open = null;
                StoreProductSettings openProduct = null;
                bool adRequested = false, adOpened = false;
                int granted = 0, duplicates = 0, failures = 0, adRewards = 0, spent = 0, accountChanges = 0, storeOutages = 0;

                for (int op = 0; op < Operations; op++)
                {
                    string where = "seed " + seed + ", operation " + op;
                    int roll = random.Next(100);

                    if (roll < 20)
                    {
                        // Tap a product (often several times).
                        StoreProductSettings product = packs[random.Next(packs.Count)];
                        int taps = random.Next(1, 4);
                        int requestsBefore = store.Requests.Count;
                        for (int t = 0; t < taps; t++)
                        {
                            purchases.BuyFromStore(product.ProductId);
                        }

                        int started = store.Requests.Count - requestsBefore;
                        Assert.LessOrEqual(started, 1, where + ": one tap burst starts at most one purchase");
                        if (open != null)
                        {
                            Assert.AreEqual(0, started, where + ": no second purchase while one is open");
                        }
                        else if (started == 1)
                        {
                            open = store.Requests[store.Requests.Count - 1];
                            openProduct = product;
                        }
                    }
                    else if (roll < 45 && open != null)
                    {
                        // The store answers the open purchase.
                        int answer = random.Next(10);
                        if (answer < 5)
                        {
                            usedTransactions.TryGetValue(openProduct.ProductId, out List<string> used);
                            bool redeliver = used != null && used.Count > 0 && random.Next(4) == 0;
                            string tx = redeliver ? used[random.Next(used.Count)] : rig.Prefs.NewTransactionId();
                            store.Answer(open, EBuyProductResult.Succeeded, tx);
                            if (!redeliver)
                            {
                                if (openProduct.GrantAmount > 0)
                                {
                                    if (used == null)
                                    {
                                        usedTransactions[openProduct.ProductId] = used = new List<string>();
                                    }

                                    used.Add(tx);
                                }

                                expected += openProduct.GrantAmount;
                                granted += openProduct.GrantAmount > 0 ? 1 : 0;
                            }
                            else
                            {
                                duplicates++;
                            }

                            if (random.Next(3) == 0)
                            {
                                store.Answer(open, EBuyProductResult.Succeeded, tx);   // duplicate callback
                                duplicates++;
                            }
                        }
                        else
                        {
                            store.Answer(open, answer < 8 ? EBuyProductResult.UserCancelled : EBuyProductResult.PaymentDeclined);
                            failures++;
                        }

                        open = null;
                        openProduct = null;
                    }
                    else if (roll < 55)
                    {
                        purchases.GetFromAds(rig.Settings.FromAdsProductsCount);
                        adRequested = true;
                        adOpened = false;
                    }
                    else if (roll < 70)
                    {
                        // Ad SDK events, in any order (only a requested ad that opened and then closed pays).
                        EAdResult[] events = { EAdResult.Loaded, EAdResult.Opened, EAdResult.Closed, EAdResult.Failed, EAdResult.Rejected, EAdResult.Clicked };
                        EAdResult e = events[random.Next(events.Length)];
                        ads.Raise(e);
                        if (adRequested)
                        {
                            if (e == EAdResult.Opened)
                            {
                                adOpened = true;
                            }
                            else if (e == EAdResult.Closed)
                            {
                                if (adOpened && rig.Account.IsReady)
                                {
                                    expected += rig.Settings.FromAdsProductsCount;
                                    adRewards++;
                                }

                                adRequested = false;
                            }
                            else if (e == EAdResult.Failed || e == EAdResult.Rejected)
                            {
                                adRequested = false;
                            }
                        }
                    }
                    else if (roll < 82)
                    {
                        if (rig.Account.TrySpendHints())
                        {
                            expected--;
                            spent++;
                        }
                    }
                    else if (roll < 88)
                    {
                        store.Initialized = !store.Initialized;
                        storeOutages++;
                        Assert.DoesNotThrow(() => purchases.GetProducts(), where + ": the Shop can always list products");
                    }
                    else
                    {
                        // Account changes are refused while a hint purchase is open; otherwise sign in (new account,
                        // which carries the balance) or sign out (a fresh guest with the starting balance).
                        Task change;
                        bool wasGuest = rig.Account.IsGuest;
                        if (wasGuest)
                        {
                            rig.Identity.NextAccountId = rig.Prefs.NewAccountId();
                            change = rig.Account.LogInAsync();
                        }
                        else
                        {
                            change = rig.Account.LogOutAsync();
                        }

                        yield return Await(change);
                        bool hintPurchaseOpen = open != null && openProduct.GrantAmount > 0;
                        if (hintPurchaseOpen)
                        {
                            Assert.IsTrue(change.IsFaulted, where + ": account change must wait for the open hint purchase");
                            Assert.AreEqual(wasGuest, rig.Account.IsGuest);
                        }
                        else
                        {
                            Check(change);
                            accountChanges++;
                            if (!wasGuest)
                            {
                                expected = rig.StartingHints;
                            }
                        }
                    }

                    Assert.AreEqual(expected, rig.Account.Hints, where + ": hint balance");
                    Assert.GreaterOrEqual(rig.Account.Hints, 0, where);
                    Assert.LessOrEqual(ads.HandlerCount, 1, where + ": reward handlers never stack");
                }

                TestContext.WriteLine($"seed {seed}: {Operations} operations - {granted} purchases granted, {duplicates} duplicate or re-delivered answers ignored, " +
                                      $"{failures} cancelled/declined, {adRewards} ad rewards, {spent} hints spent, {accountChanges} account changes, {storeOutages} store availability changes");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(holder);
            }

            yield return rig.Drain();
        }
    }
}
