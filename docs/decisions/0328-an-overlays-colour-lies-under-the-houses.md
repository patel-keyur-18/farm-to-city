# 0328. An overlay's colour lies under the houses

- Date: 2026-12-26
- Status: Accepted (owner, Preview 68, option A)
- Related: spec 024 §3.8 (amended), ADR 0133, ADR 0327
- Found by: the Phase 3 Editor check, C3

## Context

An overlay's tint was drawn over the whole map, so the houses it is about could barely be made out. Its colours were also paler than its key (fixed, ADR 0327).

## Options

- **A. Under the houses** (recommended): the ground takes the colour; houses, trees, people, signs and markers stand on it in their own.
- B. Over them, as built.

## Decision

Option A, for every overlay. The tint is above every crop and field edge and below everything that stands (`MapPresenter.OverlayOrder` −2,500), at 92% so the ground doesn't change its colour.

## Consequences

- Crops are hidden while an overlay is up.
- Still one mesh and one draw call. Seen in the Editor on coverage, crime and happiness.
