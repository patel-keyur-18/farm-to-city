# Ad hoc build: three fixes (ADRs 0223, 0224, 0225)

- **Build:** a Development build made by the owner on 2026-12-06 from the code of PR #50 (`81b44db9` on `main`; tree identical to the tested branch tip `ea7a80e3`). Checked in the build folder: the strings file matches `content/strings/en.json`; the cattle-shed front picture is in `resources.assets`; the generated code has the new shed-front, pitch-worker and employment methods.
- **Device:** iPhone 13
- **Tested by / date:** the owner, 2026-12-06 (device rows below are the owner's to tick)
- **How to install:** `how-to-build-ios.md`. Install over the old app; no save change.

## What to try

| # | Try | Expect | Report |
| --- | --- | --- | --- |
| 1 | Own a cattle shed with a buffalo or cow. Watch the animals go in at night or in rain. | The shed's roof and front pillars are fully visible; animals in the bays sit half under the roof. Animals outside in front are still drawn in front. | Any animal drawn over the roof, or a pillar over an animal outside. |
| 2 | Open the card of a townsperson working in one of your businesses (the flour mill, a stall). Tap the ? beside *Work*. | "Works at your flour mill" (or "Runs your bakery" for a manager), not "At home". The *Why?* shows their wage. Your farm hand still reads "Your hand". | Any hired person still reading "At home". |
| 3 | With a tea stall, vegetable stall and sweet shop on the square, each with a worker, watch them by day. | Each worker stays at their own stall's counter, upright, no hoeing. Nobody walks between stalls. | A worker at another stall, or a stooping hoe pose at a business. |
| 4 | Watch your farm hands on the fields. | Unchanged: they walk round the fields and hoe. | Any change here. |

- [ ] 1 Owner ✓ 
- [ ] 2 Owner ✓ 
- [ ] 3 Owner ✓ 
- [ ] 4 Owner ✓ 
