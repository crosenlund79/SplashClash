# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

### M001 - First Splash
- Status: Delivered (2026-12-31), awaiting owner acceptance
- Target version: 0.1.0, tag `m001`
- Scope: Splash Battle (3 teams of 4, 1 player + 11 bots, 4 min), Sprayer/Bomber/Defender, four balloon sizes with charged throws, physical impact reactions and ragdolls, territory, water and soak, Backyard Blitz with sprinkler and barrels, menus, HUD, results, synthesized SFX, F1 developer menu and Impact Lab
- Out of scope: see `docs/PROJECT_BRIEF.md`
- Build: `Builds/Win64/20261231-025337_v0.1.0_bf8dfd4_m001/` (pinned), package `Builds/SplashClash-M001-20261231-025337_v0.1.0_bf8dfd4_m001.zip` (local, not in git)
- Media: `docs/media/m001/` (8 screenshots and a 28 s silent clip)

Verified on the delivered build (RTX 3070 Ti, Windows 11):
- Compile clean, 6 of 6 EditMode tests.
- Automated playtest with simulated keyboard and mouse: 60 checks passed, covering three consecutive matches (one per class), throws, charge and cancel, impact cases, recovery, refill, sprinkler, barrel, pause and results. Its matches are shortened to 24 s.
- 4 full-length headless bot matches: score, picture and winner agreed, all bots active, no stuck bot, no overlong ragdoll. 18 earlier Playful matches on near-final tuning split 4/7/7 between cyan, orange and raspberry.
- 1920x1080 with 12 characters: 2.3 ms average on High, 2.0 ms on Performance, worst frame 10 ms.

Not verified: play by a person, how the sounds sound, other hardware.

Known issues:
- Bots fight about as much as they paint on Playful, so expect to be soaked roughly every 30-50 s in busy areas.
- Large objects close behind the camera can crowd the view near inflatables and under the deck.
- Keyboard and mouse only; keys cannot be rebound.
- Percentages use the system's decimal separator.

Owner test:
1. Play a match with each class. Is the ground fight clear, and does each class feel different?
2. Impact Lab: charge a small balloon to the head, then throw an XXL. Funny enough? Tune in F1 > Impact Lab.
3. Get flattened yourself. Is recovery quick and fair?
4. Compare Relaxed, Playful and Soaking bots.
5. Listen: which sounds should be replaced first?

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
