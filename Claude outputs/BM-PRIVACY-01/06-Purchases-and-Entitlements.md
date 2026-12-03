# BM-PRIVACY-01 — 06 Purchases and Entitlements

Audit date: 2026-12-02 · No purchase, restore or store connection was triggered during this audit.

## 1. Catalog (`Assets/Settings/GlobalSettings.asset`, VERIFIED)

| Product ID (placeholder) | Type | Grant | Effect in code |
|---|---|---|---|
| `com.unity.50hints` | Consumable | +50 hints | `AccountService.GrantPurchasedHints` |
| `com.unity.250hints` | Consumable | +250 hints | same |
| `com.unity.1000hints` | Consumable | +1000 hints | same |
| `com.unity.RemoveAds` | Non-consumable | 0 | **nothing** (no entitlement flag) |

The IDs use a `com.unity.` prefix that looks like sample values; production IDs must match Play Console products (OD-08). Prices come from the store at runtime; none are hard-coded. Billing mode: `{"androidStore":"GooglePlay"}`.

## 2. Lifecycle (as implemented)

1. **Initialisation:** `InAppPurchaseService` is a scene object → `UnityPurchasing.Initialize` for **every player at app start**, before the shop is opened (VERIFIED). In the Editor the fake store is forced.
2. **Shop:** `ShopDialog` shows slot 0 = ad item, slots 1..n = store products; returns an empty list if IAP is not initialised (working tree guards the earlier crash).
3. **Buy:** `PurchaseManager.BuyFromStore` requires `AccountService.IsReady`, no pending store purchase and a catalog product; for hint products `TryBeginHintPurchase` blocks account switching during the purchase.
4. **Fulfilment:** `ProcessPurchase` → callback → `GrantPurchasedHints(amount, txId)` writes the global marker `hint_purchase_<txId>`, updates the inventory with a new timestamp, persists, marks pending and starts a fire-and-forget cloud sync if signed in → returns `PurchaseProcessingResult.Complete`.
5. **Guest purchases:** hints go to the guest's local inventory; on later registration the guest inventory is carried into the new account; on login to an *existing* account, the guest's inventory is **not** merged (only levels) — VERIFIED from `LogInAsync` summary ("merge only levels into a returning account"). Purchased hints bought as a guest can therefore be lost when signing in to an existing account. (Support KB item; PRIV-015.)
6. **Restore:** Apple only (`RestoreTransactions`), result only logged; Android returns `PlatformNotSupported`. Consumables do not need restore; Remove Ads would.

## 3. Defects and risks

| Ref | Issue | Status |
|---|---|---|
| PRIV-007a | `InAppPurchaseRunner.HandlePendingPurchase` else-branch dereferences a null `pendingPurchase` (L202). Purchases arriving without an in-session request (app killed mid-purchase, pending payment approved later, re-delivery) throw in `ProcessPurchase` and are not completed. Google requires purchases to be acknowledged after entitlement is granted; developer reports describe automatic refunds after three days without acknowledgment (re-confirm on the official Billing integration page, S-09). | VERIFIED (static); runtime IAP-02 |
| PRIV-007b | No receipt / server validation; transaction markers are global (not per player) and device-local. | VERIFIED |
| PRIV-006 | Remove Ads sold without effect. | VERIFIED |
| PRIV-015 | Inventory merge last-writer-wins; no purchase ledger; guest hints not merged into an existing account. | VERIFIED |
| — | `transactionId` default parameter in runner is `" "` (a space) when not supplied, but success always passes the store transaction ID. | VERIFIED |

## 4. Data handled

- Game: product ID, transaction ID (local marker), hint balance.
- Unity IAP 5.4+ (SDK-DOCUMENTED): purchase and transaction information, device and installation identifiers, device/technical info, approximate location (country); advertising identifiers only with ads consent; no self-serve deletion (requests via Unity IAP support form).
- Google Play: payment and order data (Google as controller).

## 5. Terms of Use facts needed (see 12)

Virtual items (hints) have no cash value; consumables are not restorable; behaviour when signing in to an existing account (§2.5); refunds handled through Google Play policies; Remove Ads only if implemented.

## 6. Verdict

**NOT READY**: placeholder product IDs, Remove Ads without entitlement, unsolicited-purchase crash and missing support verification path.
