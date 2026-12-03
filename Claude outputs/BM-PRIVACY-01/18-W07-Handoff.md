# BM-PRIVACY-01 — 18 W07 Handoff (Legal, Support & Account Deletion)

Audit date: 2026-12-02. **W07 has not been started.** This note tells the W07 implementer what can be built now, what must wait, and what must never be written without owner input.

## 1. Preconditions before W07 text is approved
1. **OD-01 done** (tokens revoked) — independent of W07 but urgent.
2. Owner decisions **OD-02** (ads), **OD-04** (deletion model), **OD-05** (audience), **OD-06** (Remove Ads), **OD-09** (backup) recorded.
3. Unity working tree committed (OD-15), so the facts below match a real commit.

## 2. What W07 can prepare immediately (website, no Unity changes)
- Document skeletons for `/games/blockmates/privacy`, `/terms`, `/support`, `/delete-account` and website `/privacy`, `/terms`, keeping `status: placeholder|draft` until approval (existing W04 document model; release check already blocks on placeholders).
- Fact-driven sections from `11` (privacy), `12` (terms), `13` (support FAQ), `07 §5` (deletion page), each sentence traceable to a VERIFIED or SDK-DOCUMENTED row.
- Clearly marked owner placeholders for: legal entity, address, contacts, retention periods, response times, governing law, DPO/representative, target countries.

## 3. What must wait
| Item | Waits for |
|---|---|
| Ads / consent / app-ads.txt wording | OD-02, OD-03 |
| Children section | OD-05 |
| Deletion page steps and processing time | OD-04 + Unity implementation (category B) + operations (E) |
| Contact addresses on any page | W09 verified mailbox (W05 rule: never show unverified addresses) |
| Data safety final answers | Production build + runtime capture (`16`) |
| Store listing URLs | Production domain + Play Console |

## 4. Must not be written (from the audit instructions)
No invented company name, registration number, address, support e-mail, privacy officer, GDPR representative, DPO, retention periods, legal bases, guaranteed response times, storage locations, or provider contractual obligations. Do not present the planned US company (registration January 2027) as registered. Do not place these audit files in the website's public directories.

## 5. Unity work that W07 depends on (separate approval; not W07 website work)
Account deletion (Option A), in-app legal links (`SettingsDialog` handlers), ads removal or completion, Remove Ads decision, IAP runner fix, local data cleanup, production configuration. Each should be its own reviewed change after owner/ChatGPT review of this audit.

## 6. Acceptance hooks for W07
- Every registered permanent URL resolves to an approved document before release (existing release check).
- Delete-account page: names Blockmates and ZillNeuron, shows the deletion path prominently, lists data deleted/kept (`07 §3`), works without login.
- Privacy policy consistent with the final Data safety form and in-app disclosures.
- Support FAQ statements match `13` and the committed build.

## 7. Files to hand to W07
`02`, `07`, `08`, `09`, `11`, `12`, `13`, `15` (decisions as resolved), `17` (sources to re-read at drafting time).
