# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

### M002 - Total Soakdown
- Status: Delivered (2026-12-31), awaiting owner acceptance
- Target version: 0.2.0, tag `m002`
- Scope: hit feedback in four tiers driven by registered hits, wet clothes and character reactions, five water guns, Neighborhood Park and Summer Camp, Water Fight / Free-for-All / King of the Splash, match setup, smarter bots, new sounds, HUD, menus and results
- Out of scope: see `docs/PROJECT_BRIEF.md`
- Build: `Builds/Win64/20261231-161613_v0.2.0_f39b645_m002/` (pinned); package `SplashClash-M002-Windows-x64.zip` on the GitHub release `m002`
- Media: `docs/media/m002/`

Verified on the delivered build (RTX 3070 Ti, Windows 11):
- Compile clean, 10 of 10 EditMode tests.
- Combat check, 32 checks: each gun reports only real hits (a near miss reports none), reported soak equals soak received, contact points lie within 0.5 m of the chest.
- Playtest with simulated keyboard and mouse, 78 checks: classes, throws, guns, reload, ragdolls, refill, sprinkler, barrel, all four modes, pause and results. Matches are shortened.
- Three full-length headless bot matches, one per arena, each in a different mode; the unpacked package also starts and plays a match.
- 1920x1080 High, 12 characters, Backyard Blitz: 2.8 ms average, worst frame 8 ms.

Verified on the build just before it (only test code and one text style changed since):
- 36 full-length bot matches, three per arena and mode: no overlong ragdoll, 3 cases of a bot standing still over 9 s, wins spread over the sides.
- Performance in the Park 2.9 ms (one 48 ms frame) and in Camp 3.1 ms (worst 20 ms).

Not verified: play by a person, how the sounds sound, other hardware.

Known issues:
- Free-for-All matches often end close or tied; there is no overtime.
- Large objects close behind the camera can crowd the view, mostly under the camp water tower and between cabins.
- Keyboard and mouse only; keys cannot be rebound. No music or voices.

Owner test:
1. Is every hit you land obvious, and are misses clearly misses? Compare the Tank Rifle, Long Shot, a small balloon and an XXL.
2. Try all five guns. Which one is too strong or pointless?
3. One match in each new arena: do the routes and refills make sense?
4. King of the Splash with 3 teams of 4: fun crowding or just chaos?
5. Compare Relaxed, Playful and Soaking bots.
6. Listen: which sounds should be replaced first?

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
