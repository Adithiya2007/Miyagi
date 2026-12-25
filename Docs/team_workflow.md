# MIYAGI: PATH OF THE BLADE — 3-Person Team Workflow

> **Already Done (Do Not Redo):** Unity URP project, New Input System wrapper (`MiyagiInput.cs`), `.gitignore` / `.gitattributes` (Git LFS), core C# systems, editable JSON story data, and playable greybox `Dojo_Genzan.unity` scene.

## Platform & Engine Targets
- **Platform:** PC / Windows first (`Windows Build Support` — IL2CPP/Mono)
- **Engine:** Unity 6.7 LTS (or matching team Unity 6 LTS patch — **all 3 devs must use the exact same Editor version**)
- **Render Pipeline:** Universal 3D (URP)
- **Input:** `Input System Package (New)` only — route all inputs through `MiyagiInput.cs` (later upgradable to `.inputactions`)
- **Camera Target:** Third-person over-the-shoulder (**Cinemachine 3** from Package Manager)

## Folder Convention Note
Our active project keeps scripts and scenes under `Assets/_Project/` (do **not** rename to `Assets/MIYAGI/` mid-sprint unless everyone agrees, so existing `.meta` GUIDs and scene references stay intact). New systems slot directly into:
- `Assets/_Project/Scripts/Interaction/` — NPC & dojo interactions (`F`)
- `Assets/_Project/Scripts/Audio/` — footsteps, sword foley, dojo ambience hooks
- `Assets/_Project/Scripts/Combat/` — includes `DuelPerformanceTracker` for Airi's canonical first duel

## Pending Foundation Checklist (Team Setup)
- [ ] All 3 teammates install the exact same **Unity 6 LTS** version + **Windows Build Support**
- [ ] Install **Cinemachine 3** from Package Manager for over-the-shoulder camera upgrade
- [ ] Set up private GitHub repo `MIYAGI` using **GitHub Desktop** (our `.gitignore` + `.gitattributes` LFS rules are already ready)
- [ ] Initial commit pushed and both collaborators invited

## Role Split & Anti-Conflict Rules (3 Developers)
Never let two people edit the same `.unity` scene file at the same time — Unity scene merges are painful.

1. **Prefab-First Rule:** Edit `Kaito`, `Airi`, `Genzan`, props, and UI as **Prefabs**, not loose scene overrides.
2. **Scene Ownership:** Only **one** teammate holds `Dojo_Genzan.unity` at a time. Call it out in team chat before saving scene edits.
3. **Separate Sandboxes:** Test new animations, VFX, or AI tweaks in a personal test scene under `Assets/_Project/Scenes/Sandboxes/<Name>.unity` before integrating.
4. **System Lanes (Suggested):**
   - **Dev 1 (Combat & Ki):** `Combat/`, `Ki/`, `Blade/`, `Player/`, `AI/`
   - **Dev 2 (Story, Exploration & UI):** `Interaction/`, `Dialogue/`, `World/`, `UI/`, `StreamingAssets/Story/`
   - **Dev 3 (Camera, Art, Audio & Animation):** Cinemachine 3 rig, Mixamo/ActorCore/Rokoko clips, `Audio/`, Dojo environment art
5. **Short Feature Branches:** Pull before starting work → commit small logical changes → push daily → never commit `Library/`, `Temp/`, or `Builds/`.
