# Architecture and decisions (M001)

Code: `Assets/SplashClash/`. One scene with one `GameApp` object; everything else is built at start.

| Area | Folder | Notes |
| --- | --- | --- |
| Territory | `Territory/` (own assembly, no game references) | `TerritoryGrid` is pure data and the only scoring truth. `TerritoryMap` mirrors changed cells to one texture per height layer. |
| Config | `Runtime/Config`, `Resources/Config` | ScriptableObjects, copied at runtime |
| Participants | `Runtime/Characters` | Rig, animator, motor, ragdoll, `Participant` state |
| Impact | `Runtime/Impact` | Pure function from `ImpactInput` to `ImpactResult` |
| Equipment | `Runtime/Equipment` | Pooled bolts and balloons, swept against hit regions |
| Match, arena, AI | `Runtime/Match`, `Arena`, `AI` | |
| FX, audio, UI, dev | `Runtime/FX`, `Audio`, `UI`, `Dev` | Presentation reacts to `GameEvents` |

## Decisions
- **Commands only.** Players and bots act solely through `ParticipantCommand`. A later network layer can supply commands without touching gameplay; nothing is networked now.
- **Grid territory, not decals.** 0.25 m cells in two height layers with incremental counts. The ground shader reads the same data, so picture and score cannot drift. F1 > Match can verify it.
- **Swept manual projectiles**, not rigidbodies: no tunnelling, and the aim preview uses the same integration step.
- **One rig for hitboxes and ragdoll.** The kinematic hit regions become the ragdoll, and physics joints run only while someone is down.
- **Runtime NavMesh** from the arena colliders; bots steer a CharacterController along the path.
- **Code-built art.** `MeshKit` writes vertex-coloured meshes for a few small URP shaders. No external art to license.
- **Sounds by file name.** `Resources/Audio/Sfx/<Name>_<n>.wav`; replace files to replace sounds.

## Automated runs of a build
`-scSim N -scOut file` (headless bot matches, add `-batchmode -nographics`, optional `-scDiff 0..2 -scSeed n -scLen s`), `-scPlaytest`, `-scPerf 1 -scQuality 0..2`, `-scCapture dir`, `-scClip dir`. They write a report and exit 0 on success.

## Foundation
Bootstrapped with `_StarterUnityPack` 1.2.0 (graphics-presets, perf-overlay, audio-volume, settings) and GameDevTracker 0.2.3. Both were available; nothing was substituted.
