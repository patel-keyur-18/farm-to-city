# 0346. Sprint 53's independent review

- **Date:** 2026-12-28
- **Status:** Accepted
- **Related:** ADRs 0343 to 0345 (what was reviewed), specs 047 to 049

## Context

An independent reviewer (Opus, high effort, read-only) checked the whole sprint against its plan before the pull request: the three stories' code and tests, every place a name shows, the docs, and spec 049 against the code it will change. **No blocker; 7 important and 15 minor findings.** Each was checked against the code before it was fixed.

## Fixed in the game

1. **Sentences broken by "The … family":** a quarrel between two families of one name named both alike, and three texts capitalised the family mid-sentence. `NameFormTests.InsideASentence`; every screen's text is now searched for it (`WhyTests.EveryScreenReadsRight`).
2. **A full town still built.** At 2,500 people families already waiting were never cleared, so builders went on for nobody. They are cleared at the morning's reading. `GrowthTests.Full_BuildersBuildForNobody`.
3. **Three of the game's own characters** (two advisors, an investor) could have a namesake in town. Kept apart now; `NamesContentTests.CharactersKeptApart` reads every text and content file, so a new character is caught.
4. **Smaller:** the khata list and the lease alerts tell two families of one name apart; a phone note about somebody who lived alone names the person; the growth line and the builders use one condition for a house that can be raised; in the Township the line counts the hours an offer to a hand holds others back; a lapsed offer no longer restarts a wait already running; a founder called "Ravi Kumar" who answers "Shah" becomes Ravi Shah; a first child who has married away stands in the Chronicle by her birth name.

## Fixed elsewhere

Tests that promised more than they checked (a typed name against a drawn one; most fields stay, 33% instead of 40%), the GDD (names, a Town's growth, the founder's card), feature and status headers.

## Spec 049

Corrected: nine acres, not six; at most 15 enter the college a close; nobody marries while studying; places against "about" 2,500 people. Two findings changed what the owner had been told, so they went back to the owner (§10, C4 and C5).

## The balance run

`balance.yml` run 52215200714 is on the names' code. The fixes after it touch no bot's town: the only rule among them acts at 2,500 people, and no run has passed 2,479.
