# MIYAGI: PATH OF THE BLADE (Unity URP)

**Genre:** 3D Action-Adventure / Sword-Fighting RPG  
**Perspective:** Third-Person  
**Core Stack:** Unity (URP, C#), Humanoid Avatar pipeline (Mixamo / ActorCore / Rokoko), decoupled JSON + ScriptableObject story/combat data.

This repository currently holds the **Phase 0 / Phase 1 Base Model Scaffold** — ready to open inside a Unity 3D (URP) project so you can test **Kaito vs. Airi in Genzan's Dojo**, the **Ki System** (including Presence Sensing ↔ Zero Presence mutual exclusion), **Blade Integrity**, and the **data-driven dialogue/encounter loop**.

---

## Quick Start (Opening in Unity)

1. Open **Unity Hub** → create a **3D (URP)** project (recommended: **Unity 6 LTS** or **2022.3 LTS**) named `MiyagiPathOfBlade` — or point it at this folder and let Unity generate `ProjectSettings/` and `.meta` files.
2. Open **Window → Package Manager** and install (when ready to upgrade from the base model):
   - **Cinemachine** (orbit/lock-on/dialogue cameras)
   - **Input System** (optional upgrade; base scripts work out-of-the-box with standard input)
   - **Animation Rigging** (two-handed katana IK grip)
   - **TextMeshPro** (final UI)
3. All scripts under `Assets/_Project/Scripts/` compile cleanly in vanilla Unity URP with zero missing package dependencies.

## Building the Greybox Dojo Test Scene (5 Minutes)

1. Create `Assets/_Project/Scenes/Dojo_Genzan.unity`.
2. Add a flat **Plane** (ground) + optional wooden floor box/pillars.
3. Add a **Capsule** named `Kaito` (tag `Player`) with:
   - `CharacterController`
   - `SwordFighter`
   - `KiSystem`
   - `BladeIntegritySystem`
   - `PlayerController`
   - Child empty `WeaponHolder` → elongated Cube blade with `BoxCollider` (`isTrigger = true`) + `HitboxWeapon`
4. Duplicate as `Airi` (tag `Enemy`, remove `PlayerController`, add `DuelistBrain`).
5. Create an empty GameObject `GameSystems` with:
   - `DuelManager` (assign `Kaito`, `Airi`, and `DuelHUD`)
   - `DialogueRunner`
   - `DuelHUD`
6. Create two starter **ScriptableObject** assets (`Right-click → Create → Miyagi`):
   - `FighterData` for Kaito and Airi (tune Airi to higher `patience` and `parryChance`!)
   - `AttackData` for Light 1, Light 2, Light 3, Heavy Overhead
7. Press **Play**:
   - `WASD` Move | `Mouse` Camera | `Tab` Lock-On
   - `LMB` Light Attack | `RMB` Heavy Attack | `Shift` Guard/Parry | `Space` Dodge
   - `Q` Presence Sensing | `E` Soul Infusion | `Z` Zero Presence (cancels Presence Sensing!)

## Folder Map

- `Docs/` — living story v5.0 reference & Mixamo/ActorCore/Rokoko animation matrix.
- `Assets/StreamingAssets/Story/` — editable JSON story beats, Ki definitions, encounters, and dialogue trees (no recompile needed!).
- `Assets/_Project/Scripts/` — decoupled C# systems (`Core`, `Combat`, `Ki`, `Blade`, `Player`, `AI`, `Dialogue`, `World`, `UI`).
