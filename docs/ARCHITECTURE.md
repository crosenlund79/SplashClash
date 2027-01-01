# Architecture and decisions (M003)

Code: `Assets/SplashClash/`. One scene with one `GameApp` object; everything else is built at start.

| Area | Folder | Notes |
| --- | --- | --- |
| Territory | `Territory/` (own assembly, no game references) | `TerritoryGrid` is pure data and the only scoring truth. `TerritoryMap` mirrors changed cells to one texture per height layer. |
| Config | `Runtime/Config`, `Resources/Config` | ScriptableObjects, copied at runtime |
| Participants | `Runtime/Characters` | Rig, animator, motor, ragdoll, `Participant` state |
| Impact | `Runtime/Impact` | Pure function from `ImpactInput` to `ImpactResult` |
| Equipment | `Runtime/Equipment` | Pooled bolts and balloons, swept against hit regions |
| Match, arena, AI | `Runtime/Match`, `Arena`, `AI` | `MatchSetup` holds every choice before a match. `ArenaBuilder` is the shared kit; one class per arena. |
| FX, audio, UI, dev | `Runtime/FX`, `Audio`, `UI`, `Dev` | Presentation reacts to `GameEvents` |

## Decisions
- **Commands only.** Players and bots act solely through `ParticipantCommand`. A later network layer can supply commands without touching gameplay; nothing is networked now.
- **Grid territory, not decals.** 0.25 m cells in two height layers with incremental counts. The ground shader reads the same data, so picture and score cannot drift. F1 > Match can verify it.
- **Swept manual projectiles**, not rigidbodies: no tunnelling, and the aim preview uses the same integration step.
- **One rig for hitboxes and ragdoll.** The kinematic hit regions become the ragdoll, and physics joints run only while someone is down.
- **Runtime NavMesh** from the arena colliders; bots steer a CharacterController along the path.
- **Code-built art.** `MeshKit` writes vertex-coloured meshes for a few small URP shaders. No external art to license.
- **Sounds by file name.** `Resources/Audio/Sfx/<Name>_<n>.wav`; replace files to replace sounds.

- **Hits are reported by the victim.** `Participant.ReceiveHit` raises `GameEvents.Hit` with a `HitReport` after soak and reaction were applied. Crosshair, lens, sounds and body splashes use nothing else, so feedback cannot appear for a miss.
- **A side is an index.** Free-for-All gives every player their own of the six side indices, so friendly fire, paint and scoring need no special case. Sides 4-6 use a second paint texture that the shader reads only when needed.
- **Guns live in the `Equipment` base**, defined in code in `Guns.All`. Class kits do not know about them; the base withholds their triggers while the gun is out.
- **Drawn water is the tested water.** `WaterBoltSystem` draws ribbons through the positions of the bolts that do the hit tests; `WaterStyle` only changes their look.
- **Plants are leaf cards and instanced grass.** `ArenaBuilder.Nature` builds trees and hedges from a code-drawn `LeafAtlas`; `GrassField` draws blades in patches near the camera. Neither has gameplay meaning.
- **Look follows quality.** Grass distance, effect density and refraction scale with the graphics preset (`GameApp.ApplyQuality`).
- **Arenas load on demand** and replace each other within a frame. Bushes have their own layer that only blocks bot sight.

## Automated runs of a build
`-scSim N -scOut file` (headless bot matches, add `-batchmode -nographics`, optional `-scDiff 0..2 -scSeed n -scLen s`), `-scPlaytest`, `-scCombat` (hit reports, misses and reloads of every weapon), `-scPerf 1 -scQuality 0..2`, `-scTour dir` (every arena, mode and gun), `-scStudio dir -scPart c|g|w|a|u` (close-ups of characters, guns, balloons, arenas, interface), `-scThumbs dir` (setup pictures), `-scCapture dir`, `-scClip dir`. `-scSim` and `-scPerf` also take `-scMode 0..3 -scArena 0..2 -scTeams -scPer -scSolo`. They write a report and exit 0 on success.

## Foundation
Bootstrapped with `_StarterUnityPack` 1.2.0 (graphics-presets, perf-overlay, audio-volume, settings) and GameDevTracker 0.2.3. Both were available; nothing was substituted.
