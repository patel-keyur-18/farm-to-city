# 0208. US-288 the names as built

- **Date:** 2026-12-04
- **Status:** Accepted (the owner's approval of US-288)
- **Spec:** 034 §3.1, AC-1 to AC-6; ADR 0207

## Context

Spec 034 §3.1 names the founder and the town on one card before Dadi's letter, with one paid change each and then a lock. Preview 44 (https://claude.ai/artifact/5PjxkREsiirm3EVz5DsfTd) was approved with the letter opening "My dear {name}". Building it, a few details came out simpler than the spec's tables.

## Decision

1. **Both names live on `FounderState`** (`Name`, `TownName`, `RenameUsed`, `TownRenameUsed`), not the town's on `GameState`: they are set together by one command, so they are written together, as four fields after schema 26. They are hashed only once named (`Name != null`), so an old town's hash and the golden replays stay as they were until the card is answered.
2. **One `Rename` command** (town or founder, the new name) in place of `RenameFounder` and `RenameTown`. Its reasons: `NotNamed`, `RenameUsed`, `InvalidName`, `InsufficientFunds`. `NameTown` refuses `InvalidName` or `AlreadyNamed`. The other town's name is checked by the card (from `summary.json`), not by the sim, which knows only its own town.
3. **No naming events.** Nothing listens for them yet; the ledger entry is the record of a paid change. The Chronicle can add them when it wants a line.
4. **Account 5290 *Name changes*** sits in the Household group beside living and health costs (outside farm profit), with the founder's icon on the season page.
5. **Name rules as built:** tidied (trimmed, inner spaces collapsed, the first letter capitalised); the first character a letter; letters up to U+024F (Latin with accents), space, hyphen, apostrophe and period. Same-name checks ignore case.
6. **Suggestions:** founder names from the game's men's names, town names from 30 invented names in `naming.json` (each validated at load), rolled by a hash of the town's seed and the die's count, so a die is repeatable.
7. **The town's name shows wherever a town is named:** the time card (always once named, not only beside a second town), *Your towns*, the switch card, the opening veil and notification titles. An unnamed single town shows as before.
8. **Time waits** while the naming card is up (like the which-business-to-run card), and the letter waits for it. An older town gets the card at load, before its away advance runs.
9. **A rename once used** reads "Name set for good", greyed, with no warning line under it. "Need {cost}" shows, greyed, while cash is short.

## Consequences

- Save schema 26; fixtures `schema26.ftc` and `schema26-names.ftc`. A schema 25 town loads unnamed and is asked once.
- Tests: `NamingTests` (NewTownNamed, Rules, RenameOnce, OldTownHashUnchanged, Suggestions), `MigrationTests.Schema26_Names` and `Schema25_LoadsUnnamed`, `NamingViewTests` (NamingBeforeLetter, CardReasons, TownNameDiffers, RenameRows, NameEverywhere); each was broken once to see it fail.
- Editor check by scripted touch: the card at load (time held), "Letters only", a founder and a town rename (cost paid, set for good), a new game's card and then "My dear Ravi"; `SheetLayoutCheck` 76 sheets at 80, 100 and 125%, 0 problems; captures `docs/art/s36-288-*.png`.
