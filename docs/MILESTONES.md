# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

### M003 - Backyard Water War
- Status: Delivered 2027-01-01, awaiting acceptance. Tag `m003`, media in `docs/media/m003/`
- Target version: 0.3.0, branch `m003-water-war`
- Scope: new visual identity midway between M002 and `SplashClash-concept.png` (characters, gear, water guns, vegetation, buildings, wet ground); combat feedback chain nozzle -> visible water -> splash -> reaction that matches hit detection; better aiming, weapon, throwing, ragdoll and movement animation; closer aiming camera
- Out of scope: unrelated features, photorealism, large test suites, and everything listed in `docs/PROJECT_BRIEF.md`
- Acceptance (owner tests): hits are never in doubt at normal combat range; water visibly leaves the nozzle and stops where the hit registers; balloon size shows in the reaction; guns are recognisable by look and firing effect; M002 content still works; performance stays good
- Build required: yes (Win64), downloadable and shared through GameDevTracker Live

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
| M001 | First Splash | Delivered, awaiting acceptance | 0.1.0 | 2026-12-31 | Splash Battle, three classes, four balloons, Backyard Blitz. Tag `m001`, media in `docs/media/m001/` |
| M002 | Total Soakdown | Delivered, awaiting acceptance | 0.2.0 | 2026-12-31 | Hit feedback, five water guns, two more arenas, three more modes. Tag `m002`, media in `docs/media/m002/`, full delivery record in this file at commit `84eecf3` |
