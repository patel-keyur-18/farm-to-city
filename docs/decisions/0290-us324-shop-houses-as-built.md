# 0290. US-324 as built: shop-houses

- Date: 2026-12-23
- Status: Proposed (waits for the owner's approval of US-324)
- Deciders: Claude (as built); the owner (Preview 51)
- Related: spec 037 §3.5, ADR 0289 (plan check), ADR 0232

## Decision

- `ShopHouseRules`: road front, your shop or a let one, rent set when the tenant comes, raise or keep at the lease's end, flood repair off the next rent, 2 town jobs, three tax bills.
- Commands `LetShop`, `EndShopLease`, `RenewShopLease`, `MoveShop`; `FoundBusiness` takes a house. Refusals `NotRoadFront` and `ShopThere`. `content/town.json` `homes` holds the numbers. Save schema 39.
- `BusinessPlan` and *Why?* carry the house; a shop-house's business is drawn as its house (two pictures, shutter up and down), never "built before the town plan".

Differences from Preview 51:

- A pucca house on a road has a *Shop-house · Convert* row, one family or divided (spec 037 §3.3). Without it a one-family house had to be divided first and built twice.
- The conversion and upgrade cards have their own shop-house words ("Fitting out the shop, stair and door"; "With both flats and the shop let, it pays back…").
- A moved shop shows "Being built" while it is fitted out; a let or open shop-house lists its flats under a *Flats* header.

Art: one facing, as for the flats (spec 037 §12 asks four; the camera never turns). The shared pucca being-built picture is used.

## Checked

`ShopHouseTests` (AC-9, AC-10), `ShopHouseViewTests`, `UpgradeViewTests.ShopHouse_Card`. Editor by scripted touch: house sheet and *Why?*s, *Your shop here*, plan and founding, move card and move, let, take back, raise or keep, end lease, *Convert* and its card, *Make pucca* to a shop-house and the site sheet, the refused row off the road, shutter up by day and down at night. `SheetLayoutCheck` clean at 80, 100 and 125%. Render reading flags set-pass calls 9 to 11, the same as US-319's.

Not seen by touch: the *Build a shop-house?* new-building card (view test and layout check only).
