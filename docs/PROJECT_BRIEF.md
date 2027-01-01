# Project brief

Confirmed facts only (owner-approved). Undecided = ask, don't choose. Keep it short; it loads into every Claude session.

- **Game title:** Splash Clash (FrogBox Games)
- **Unity version:** see `ProjectSettings/ProjectVersion.txt` (never change without owner approval)
- **Render pipeline:** URP (never change without owner approval)
- **Target platforms:** Windows x64
- **Premise / core loop:** Non-lethal, third-person water battle, up to three teams plus bots. Main mode: paint the most ground in 4 minutes; balloon slapstick is central. See `docs/GAME_DESIGN.md`.
- **Art / audio direction:** Playful summer backyard water war, midway between toy-like and `SplashClash-concept.png` (M003); original code-built art; placeholder synthesized SFX, replaceable by file name. Music and voices deferred.
- **Code location:** `Assets/SplashClash/`, structure in `docs/ARCHITECTURE.md`
- **Confirmed decisions:** In Splash Battle territory share decides the winner, never knockouts; Water Fight, Free-for-All and King of the Splash have their own goals (M002). Three classes, four balloon sizes, five water guns, three arenas. No paid API credits without approval.
- **Explicitly out of scope:** Online multiplayer, matchmaking, servers, customization, progression, unlocks, paid cosmetics, arenas beyond the three, seasonal content, more classes, fluid simulation, Steam
