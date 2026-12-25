# 0317. The hiring board is a list of open jobs

- Date: 2026-12-25
- Status: Accepted (owner, Preview 61)
- Related: spec 015 §3.1 (amended), ADR 0069 (one board), ADR 0233 (a row has its own button)

## Context

The board gave each job a tab in one row that scrolls sideways. In a big Town that was 26 tabs: a long swipe to the 21st, up to three named *Driver* and two *Shopkeeper*, filled jobs among them (Sprint 51, finding B5).

## Options

- **A. A list of open jobs instead of tabs** (recommended).
- B. Keep the tabs, without the filled jobs and with the place added to names that repeat.

## Decision

Option A.

1. The board opens on a list in three parts: **People are asking**, **Closed until you hire someone**, and **You could also hire** (a farm hand, a manager, a general manager, a supervisor once there are hands enough, a machine's operator, a business you run yourself, and the masons to look at).
2. A row names the job and the place (*Tutor · Tuition centre*; a branch gets its number), its usual pay, and one button: *Choose* when people are asking, *See* while word is out, else *Hire*.
3. The button opens the job's page: the same page as before, without tabs, with the back arrow to the list. *Hire* on a business's own card still goes straight there.
4. A filled job is not on the list; its worker is let go from the business's card, as before. Truck and bus companies are not on it: their drivers come by themselves.
5. With every job filled the board says so.

## Consequences

- `HiringBoard.OpenJobs` is the list (`OpenJobs` sheet) and `HiringBoard.Build` one job's page (`Word` sheet). No sim, save or rule change.
- Tests: `OpenJobsTests` (each open job once, in every test town).
