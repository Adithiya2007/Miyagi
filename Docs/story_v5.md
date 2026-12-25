# MIYAGI: PATH OF THE BLADE — Living Story Reference (v5.0)

> This document tracks the editable story spine synced to `Assets/StreamingAssets/Story/*.json`. Update beats here whenever you revise the story.

## Core Principles (Do Not Break)
1. **One Sword Style:** Kaito uses a single sword throughout the journey.
2. **No Fixed Opponent Ranking:** Encounters happen organically in the world.
3. **Defeat Is Part of Growth:** Losing to stronger warriors teaches lessons and unlocks growth—not just Game Over.
4. **A Living World:** Swordsmen have independent lives, philosophies, and growth.
5. **Unique Ki System:** Presence Sensing, Soul Infusion, and Zero Presence (Presence Sensing & Zero Presence are mutually exclusive).
6. **Airi Stays Alive:** Her final duel with Kaito is an emotional milestone and farewell to fighting—not a death scene.
7. **The Sword Matters:** Master Genzan's inherited blade breaks when Kaito forces power without control, then gets reforged as *his* sword.
8. **Ryuken's History:** Former best student of Master Genzan; the one who originally broke the legendary blade.
9. **Skill-Based Ending:** Reaching Ryuken does not guarantee victory—Ending A vs Ending B depends on actual player mastery.
10. **Grounded World:** Focus purely on swordsmanship, Ki, philosophies, and human lives.

## Arc Spine → Data Mapping

| Arc | Story Beat ID | Scene / Zone | Data File |
| :--- | :--- | :--- | :--- |
| First Encounter | `dojo_first_encounter` | `Dojo_Genzan` | `dialogue/dojo_first_duel.json` |
| Dojo Training | `dojo_training` | `Dojo_Genzan` | `story_beats.json` |
| Airi's Illness & Departure | `first_separation` | `Dojo_Genzan` | `story_beats.json` |
| The Journey & Early Defeats | `world_roaming` | `Forest_Shrine` / hubs | `encounters/encounters.json` |
| Broken Sword & Blacksmith | `broken_sword_arc` | `Forge_Blacksmith` | `story_beats.json` |
| Two-Year Timeskip | `two_year_timeskip` | Transition | `story_beats.json` |
| Return & Airi's Final Fight | `airi_final_rematch` | `Dojo_Genzan` | `dialogue/airi_final_fight.json` |
| Final Arc: Ryuken Kurogane | `ryuken_final_duel` | `FinalArena_Ryuken` | `encounters/encounters.json` |
| Ending A / Ending B | `ending_a` / `ending_b` | `FinalArena_Ryuken` | `story_beats.json` |
