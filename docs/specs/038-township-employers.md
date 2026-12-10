# 038. The Township's employers: the rice and oil mill, the construction firm, the hardware store

- Status: Draft (Sprint 40; gaps are being closed with the owner one per message, and the rules are written after them)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Businesses, City building, Player journey and eras (the Township and the Town), Roadmap (Phase 4A)
- Related ADRs: 0226 (the Phase 4 plan: §5 *Jobs in town*, §9 the businesses 4A builds), 0068 and 0069 (a business's books and hiring), 0163 (one hire and one wage for a kitchen crew)
- Depends on specs: 016 (businesses), 015 (hiring), 025 (construction, materials), 036 (land uses, ready plots, *Jobs in town*), 037 (floors)
- Stories: US-304 (the rice and oil mill, 8, S42), US-305 (the construction firm, 8, S42), US-316 (the hardware store, 3, S47)

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Who works in a business of 5 to 20 (2026-12-10) | A: you hire one head (head miller, foreman) from the hiring board with the interview, as today; the business's size sets its posts; your jobless townspeople take them by themselves and their cards say where they work; a post the town can't fill goes to a worker from a neighbouring village, so the business always runs full, and that post doesn't count toward *Jobs in town*; the crew is one wage line in the books with a *Why?* |
| G2 Where the mill's grain comes from and who buys (2026-12-10) | A, **with grinding for villagers added** (the owner): the mill buys your paddy and mustard first at the market price, tops up from the valley through the mandi up to its daily capacity, and a wholesaler's lorry collects rice, oil, bran and oil cake each morning; the village buys small amounts at a better price. **It also mills for villagers for a fee** (they bring paddy or mustard and take everything home), at a fee you set, against the next village's mill as the flour mill does (spec 016 §3.7). Capacity goes to villagers first, then your crops, then bought grain |
| G3 The mill's sizes (2026-12-10) | A: three sizes, each doing both rice and oil: small 6 posts, medium 12, large 20; start at any size you can pay for and enlarge later by paying the difference; each morning's split between rice and oil is yours, as the bakery's mix (spec 016 §3.9c). The bots set each size's price and capacity |
| G4 Paddy and rice (2026-12-10) | A: two goods. The harvest is **Paddy** (the same good renamed, so stores carry over); **Rice** is new, made by milling, and is what families, the kirana, the grocer and the restaurant use; your kitchen husks your own paddy by itself (about 65 kg of rice from 100 kg); rice is priced above paddy, about 1.5 times, and the town's food costs are rebalanced. Adds about 3 points to US-304 (estimate) |
| G5 Where the construction firm's work comes from (2026-12-10) | A: town work first, outside contracts fill the gaps. Your own builds at cost (cheaper than hiring masons); the town's builders and the council hire the firm and pay a margin; an idle crew takes contracts in nearby villages by itself at a thin margin, nothing to tap; the firm's sheet shows how busy it is and where each coin came from |
| G6 What the firm "develops" (2026-12-10) | A: **Build to sell.** On a home plot you own you pick the house and the firm builds it; a family waiting for a home buys it (cost back plus a margin that follows the land's value); unsold, your money stays tied in it and you may let it instead; the card shows how many families wait before you spend; a home sold goes with its land |
| G7 Steel (2026-12-10) | A: **add steel** to pucca builds. Pucca houses, flats and the other pucca builds need steel; each build's total cost stays what it is today, part of the money going to steel; it is bought by itself with the other materials; the trader and the hardware store sell it |
| G8 The rice price (2026-12-10) | A: rice at **40** a kg against paddy's 22 (at 1.5 times, 33, a mill loses about 1.3 on every kg of paddy: 100 kg gives about 67 kg of rice); a family's food bill rises about 23%, and the town is rebalanced so families can still afford it and happiness holds (supersedes G4's "about 1.5 times") |

**Settled by an earlier decision (not a gap):** the council gives your construction firm work **only by tender** (ADR 0226 §13: council contracts to your businesses only through a tender, disclosed; the treasury never buys from you outside one). Tenders are spec 041 (US-167, Sprint 44); until then council works use masons or the district's gang as today. G5's "the council hires the firm and pays a margin" is read this way.
