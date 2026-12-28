# 0348. Sprints are stacked pull requests

- **Date:** 2026-12-28
- **Status:** Accepted (the owner)
- **Amends:** ADR 0019 (unmerged work was invisible to the next session), ADR 0025 (one branch from `main` a sprint), ADR 0333 (the balance run)
- **Related:** GitHub's stacked pull requests, <https://docs.github.com/en/pull-requests/get-started/about-stacked-prs>

## Context

A sprint's last checks take hours (CI half an hour, the 200-seed balance run about two), and the next sprint waited for them and for the merge.

## Decision

**The next sprint starts on a branch stacked on the last one, as soon as that one's pull request is open.** The owner's way of working from now on.

1. **Before a pull request opens:** every story approved, the independent review's findings fixed, the tests that run on the Mac pass, the Release-only compile is clean. CI and the balance run may still be going; the pull request says so, and is edited with the result.
2. **The stack** is kept with `gh stack` (the GitHub CLI's extension, installed on the owner's Mac): `gh stack init <old> <new>` for a new sprint, `gh stack submit` to open and link its pull request (a draft until its sprint is done), `gh stack view` to see it.
3. **A fix to the lower sprint** is made on its own branch, then carried up with `gh stack rebase` and pushed with `gh stack sync` (a force push with lease, only on the stack's own branches). It is never made on the upper branch.
4. **The owner merges, from the bottom up,** by squash as before. GitHub then rebases the next pull request onto `main`. Never merge the upper one first: it would bring the lower one with it.
5. **Two sprints at most** in a stack. A third waits, so that a fix at the bottom never reworks two sprints.
6. **A save schema** belongs to the lowest branch that adds it. If the lower sprint gains a schema after the upper one started, the upper one's number moves up and its fixtures are written again.
7. **A phone build** is made from the top of the stack only when the lower sprint's checks have passed.
8. **A new session** starts from the top of the stack: `main` may be a sprint behind.

## Consequences

- A failed balance run costs a rebase of the next sprint, not a wait for it.
- `docs/planning/STATUS.md` on `main` can be out of date while a stack is open; the one on the top branch is the truth.
