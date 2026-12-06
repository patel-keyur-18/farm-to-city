# Sprint 37 build: the founder's family

- **Build:** the Phase 3.5 Development build (Sprint 38), made and installed by the owner on 2026-12-06 (commit not given). The Editor rows were checked earlier by scripted touch.
- **Device:** iPhone 13, iOS version: not given
- **Tested by / date:** Device rows: the owner, 2026-12-06 (Sprint 38 build, ADR 0221). The Editor rows were checked on 2026-12-05 by scripted touch on your own Hamlet town.
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 28 (the family). Your town loads as it was: still unmarried, with nothing paid.

## What this build changes (story by story)

- **The wedding (US-292, ADR 0214).** From the Hamlet, Dadi's letter brings a match. The card shows:
  - the bride's name, with a suggestion and a die;
  - the wedding's cost: 30,000, which follows prices;
  - what the wedding does to your living costs.

  **Hold the wedding** pays the cost. **Not yet** pays nothing, and the match comes again a game year later. Your wife never ages. She works your fields 4 h a day (2 h while nursing) or stays at home. Living costs and the food plans grow with the family: +0.5 for each adult, +0.3 for each child.
- **Children (US-293, ADR 0215).** *You and your family* has a Family section with a wish for a child.
  - **When a child can come:** with the wish on and room at home, a child can come at a season's close. Children come at least 2 seasons apart, and there are at most 3.
  - **Naming:** each birth opens a naming card. A child left unnamed keeps the suggested name.
  - **School:** children go to the village school from age 6.
  - **Room at home:** a full home says how many it holds and what the next home step holds.
- **Grown children (US-294, ADR 0216).**
  - **Work:** at 18 a child works your fields or works outside, at the town's rate. Your wife chooses between your fields and home. Elders retire.
  - **Matches:** a grown child can get a match at a season's close. A son's bride moves into your home, so you can't hold the wedding when the home is full. A daughter marries into her husband's village and stays in the tree.
  - **Grandchildren** come by the family's own chance.
- **The family on screen (US-295, ADR 0217).**
  - **Your wife's look:** a turmeric-yellow saree with a red border and blouse, and sindoor, on the map and on her card.
  - **The tree:** *Your family* opens on the household's tree, with you at the top.
  - **On the map:** your family works your fields by day, your wife for her hours only. The rest are at home and come and go like a town family. A baby under 2 is never drawn walking.
  - **The Chronicle:** it notes your wedding, each birth and each grown child's wedding.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | Your town as it was: unmarried, nothing lost. In the Hamlet, Dadi's letter comes after the away card | | Editor ✓ (`s37-292-1-letter.png`) |
| 2 | Dadi's match: **Not yet** | Cash unchanged; the match comes again 4 season closes later | | Editor ✓ (ADR 0214) |
| 3 | You and your family → *Find a match*: roll the die, then **Hold the wedding** | The cost paid. Your wife's row appears, and the food plans and living costs rise by 1.5 with their *Why?* | | Editor ✓ (`s37-292-2` to `-7`) |
| 4 | The wedding card at 125% text with too little cash | Locked with "Need {cost}"; nothing paid | | Editor ✓ (`s37-292-8-locked-125.png`) |
| 5 | The Family section: switch the wish off and on, and open its *Why?* | 35% a season, the room, the children so far, and Ready or the seasons left | | Editor ✓ (`s37-293-1` to `-3`) |
| 6 | A birth at a season's close | The away card says "You and {wife} have a son/daughter", then the naming card appears. A name with a digit is refused, and the die suggests a name | | Editor ✓ (`s37-293-4` to `-6`, `s37-295-6.png`) |
| 7 | Leave a child unnamed and reopen the app | The naming card again at load; unanswered, the suggested name stays | | Editor ✓ (`s37-293-8-card-at-load.png`) |
| 8 | A full home (4 in a hut) | "No room at home: 4 of 4 live here", and the next home step's room shown | | Editor ✓ (`s37-293-9-no-room.png`) |
| 9 | A grown child's card | "Your son · works outside", "Lives in: Your home", you at the top of their family; **Our fields / Work outside** with their *Why?* | | Editor ✓ (`s37-294-*.png`) |
| 10 | A match for a son with the home full; then a daughter's match | The son's card is locked with "No room at home". Not yet. The daughter's **Hold the wedding** pays the cost and she moves to her husband's village | | Editor ✓ (`s37-294-*.png`) |
| 11 | *Your family* | The tree first: you, your wife beside you, the children below. Your place opens *You and your family*; her place opens her card with her portrait | | Editor ✓ (`s37-295-3.png`, `s37-295-4.png`) |
| 12 | The map at 10:00 with your wife and a son on your fields | Your wife in her yellow saree at work beside the hand, your son on the next field. Someone working outside isn't drawn | | Editor ✓ (`s37-295-1.png`) |
| 13 | The map after your wife's hours, and in the evening | Your wife at home by the door; a baby under 2 not drawn; everyone in after 19:00 | | Editor ✓ (`s37-295-2.png`) |
| 14 | Menu → Chronicle | "You married {wife} of {village}." and "Your son {name} was born." | | Editor ✓ (`s37-295-5.png`) |
| 15 | With nothing much growing, open your wife's card (or a grown son's) | Under **Our fields**: "Your fields have all the hands they need now, so her hours add little." (a son's adds "Work outside pays."); it goes once your crops need them | | Editor ✓ (`s37-220-1.png`, `s37-220-2.png`) |
| 16 | Judge your wife's look on the real screen at the default zoom | She reads apart from the hand and the townswomen; the saree and sindoor look right | **Device only** | Owner ✓ 2026-12-06 |
| 17 | Developer panel → frame check at the default view | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms | **Device only** | Owner ✓ 2026-12-06 (under the limits; figures not given) |
| 18 | Developer panel → **Golden replays** | ALL PASS (the family's fields are hashed only once used) | **Device only** | Owner ✓ 2026-12-06 |

## What to report

- Anything about your town that changed after the update (money, fields, people) before you married.
- A cost or a living-cost figure that looks wrong, or a *Why?* that doesn't explain it.
- A child who wasn't born when the wish was on and there was room, or one born when there was no room.
- On the map: a family member drawn where they shouldn't be (at work after their hours, out at night), or a baby walking.
- The frame-check numbers and the golden replays' result, if you run them.

## Tests

(2026-12-05; filled at the sprint's end)

| Project | Result |
| --- | --- |
| `dotnet build` | 0 warnings, 0 errors |
| `Sim.Core.Tests` (with Balance and Perf) | 1,080 passed (39 min, after ADR 0220); the archetypes' 20% rule at 200 seeds 1.178 (ADR 0218) |
| `Sim.View.Tests` | 553 passed (after ADR 0220; each new check failed on its mutant) |
| `Game.Services.Tests` | 9 passed |
| `SpriteSizeCheck` | 0 problems (US-295) |
| `SheetLayoutCheck` | 70 sheets, 0 problems (US-295); 76 sheets, 0 problems after the review's fixes |
| `RenderStats` | US-295 1,080 draw calls at US-294's framing, +0.9% |
