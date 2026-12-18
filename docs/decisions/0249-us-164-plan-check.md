# 0249. US-164 plan check: the vote and the council mood

- Status: Accepted
- Date: 2026-12-18
- Deciders: the owner (option A each, one gap per message); Claude
- Related: spec 041 §3.1 to §3.4, §7, ADRs 0226, 0227, 0245

## Decisions

1. **The first poll's window (G18):** the report card averages the closes since the Town, up to 4, for *Jobs in town* and the tax rates the closes billed at; the departments line reads the treasury's own reports. The card and its *Why?* say how many closes it saw.
2. **Where it shows (G19):** the election rows (*If the election were today*, *Next poll*, *Council*) are a section at the top of the treasury's *Town life* tab, beside approval. The Town people sheet keeps its list and shows *Jobs in town* on its work row.
3. **Set in the story without a question:** the conflict-of-interest row waits for US-167 (Sprint 45); the Town's formation time is kept (`UnlockedAt` is overwritten by a later era); the swing is drawn from the seed and the poll's number, so a reload or replay draws the same; US-164 builds the winning cards (neutral, hostile, supportive) and a lost share is recorded; the rival chair, its card and powers are US-310.

Preview 33 shows the screens; the owner approves it before any UI code.
