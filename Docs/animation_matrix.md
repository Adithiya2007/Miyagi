# Animation Pipeline & Asset Matrix (Mixamo / ActorCore / Rokoko)

## Unity Humanoid Rig Contract

- **Rig Import:** `Rig → Animation Type: Humanoid` (`Create From This Model` on base characters).
- **Animation Clips:** Download **FBX for Unity**, set `Avatar Definition: Copy From Other Avatar` (or validated auto-map).
- **Root Motion Rule:** Locomotion & strafes = **In-Place** (`CharacterController` driven). Heavy lunges, dodges, and finishers = optional root motion or velocity curve.
- **Weapon Socket:** `RightHand/WeaponSocket` (aligned to blade forward `+Z`). Use Unity **Animation Rigging (`Two Bone IK`)** on the left hand for two-handed katana stances.
- **Override Pattern:** Drive all fighters (Kaito, Airi, wanderers, Ryuken) from one base `Duelist.controller` using **Animator Override Controllers** so upgrading a clip from Mixamo → ActorCore/Rokoko never breaks combat code.

## Required Animation Event Markers

Add these exact Animation Event function names inside Unity's FBX import Animation tab:

| Event Name | Purpose |
| :--- | :--- |
| `OnWindupStart` | Broadcasts attack start + direction (triggers Presence Sensing cues & AI read). |
| `OnHitWindowOpen` | Enables `HitboxWeapon` collider + blade trail. |
| `OnHitWindowClose` | Disables `HitboxWeapon` collider. |
| `OnParryWindowOpen` | Opens deflect/parry window on defender guard. |
| `OnParryWindowClose` | Closes deflect/parry window. |
| `OnRecoveryCancel` | Allows chaining next combo step or dodging out cleanly. |

## Clip Sourcing Matrix

| State ID | Clip Purpose | First Source (Base Model) | Upgrade Source (Polish) | Loop | In-Place |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `LOC_Idle_Ready` | Guard/ready idle | Mixamo (`Sword Idle`) | ActorCore katana stance | Yes | Yes |
| `LOC_Walk_8Way` | Locked-on footwork | Mixamo (`Sword Strafe` / walk set) | ActorCore combat locomotion | Yes | Yes |
| `LOC_Run` | Free movement run | Mixamo (`Run With Sword`) | ActorCore | Yes | Yes |
| `DEF_Backstep` | Quick retreat hop | Mixamo (`Step Back`) | Rokoko custom | No | No/Curve |
| `DEF_SideDodge` | Lateral evade | Mixamo (`Dodging Left/Right`) | ActorCore | No | No/Curve |
| `ATK_Light_1` | Horizontal right-to-left | Mixamo (`Slash`) | Rokoko custom katana | No | Optional |
| `ATK_Light_2` | Horizontal left-to-right | Mixamo (`Slash 2`) | Rokoko custom katana | No | Optional |
| `ATK_Light_3` | Flowing finisher cut | Mixamo (`Spin Slash`) | Rokoko custom katana | No | Optional |
| `ATK_Heavy_Overhead` | Guard-breaking overhead | Mixamo (`Overhead Slash`) | Rokoko custom katana | No | Optional |
| `ATK_Thrust` | Lunging stab | Mixamo (`Stab`) | Rokoko custom katana | No | Optional |
| `DEF_Guard_Loop` | Holding blade high | Mixamo (`Block Idle`) | ActorCore | Yes | Yes |
| `DEF_Block_Impact` | Deflecting light hit | Mixamo (`Block Impact`) | ActorCore | No | Yes |
| `DEF_Parry_Deflect` | Timed perfect parry | Mixamo (`Parry`) | Rokoko custom | No | Yes |
| `HIT_Light` | Flinch reaction | Mixamo (`Hit Reaction`) | ActorCore | No | Yes |
| `HIT_Stagger` | Guard break / posture break | Mixamo (`Stagger`) | Rokoko | No | Yes |
| `HIT_Disarm` | Weapon knocked free | Mixamo + custom IK drop | Rokoko custom | No | Yes |
| `HIT_BladeBreak` | Broken Sword Arc recoil | Custom blend on `HIT_Stagger` | Rokoko mocap | No | Yes |
| `KI_PresenceFocus` | Calm breathing focus | Procedural spine/head poise | Rokoko | Yes | Yes |
| `KI_SoulInfusion` | Channeling Ki into blade | Mixamo (`Power Up` / subtle) | Rokoko custom | No | Yes |
| `KI_ZeroPresence` | Suppressed low stillness | Custom crouch/idle pose | Rokoko custom | Yes | Yes |
| `CUT_Bow` | Dojo respect bow | Mixamo (`Bowing`) | ActorCore | No | Yes |
| `CUT_Sheathe` | Draw / sheathe blade | Mixamo (`Sheathing`) | Rokoko custom | No | Yes |
| `CUT_Dialogue` | Calm talk gestures | ActorCore gesture pack | Rokoko custom | Yes | Yes |
