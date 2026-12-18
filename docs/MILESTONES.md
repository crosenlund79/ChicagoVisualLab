# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

### M003 - Chicago Visual Lab: art direction refinement
- Status: Delivered (2026-12-17; approved the same day)
- Target version: 0.3.0
- Scope: pixel-art people at true 0 degrees beside the three existing kinds; car size 100, 110 and 120 % for every car style, checked against
  ChicagoUnity U005; steady turning for pixel and hybrid cars; split-screen with people, cars, car size and furniture per side; updated
  recommendation led by the testers' feedback; new pre-release `v0.3.0-lab`.
- Out of scope: any change to ChicagoUnity, porting anything into the game, gameplay, vehicle physics, removing existing modes or releases.
- Acceptance (owner tests): keys `1` to `4`, `5` to `8`, `9`, `0`, `T`, `C`, `X` with `Q` and `E`; read `docs/VISUAL_LAB_REPORT.md`.
- Build required: yes (Win64)

### M003.1 - Extended car sizes
- Status: Delivered (2026-12-18; approved the same day)
- Target version: 0.3.1
- Scope: key `9` cycles car sizes 100 to 180 % in steps of 10 for all four car styles and each split-screen half; pre-release `v0.3.1-lab`.
- Out of scope: everything else (people, props, buildings, camera, lighting, handling, other controls), ChicagoUnity.
- Acceptance (owner tests): key `9` in every scene and in split-screen.
- Build required: yes (Win64)

<!-- Template - copy above this comment when a milestone is approved:
### M001 - <title>
- Status: Approved (YYYY-MM-DD)
- Target version: 0.1.0
- Scope:
- Out of scope:
- Acceptance (owner tests):
- Build required: no | yes (Win64)
-->

## History

| ID | Title | Status | Version | Date | Notes |
| --- | --- | --- | --- | --- | --- |
| M002 | Chicago Visual Lab: extended comparison | Delivered | 0.2.0 | 2026-12-17 | Refined by M003 |
| M001 | Chicago Visual Lab: style comparison | Delivered | 0.1.0 | 2026-12-17 | Extended by M002 |
