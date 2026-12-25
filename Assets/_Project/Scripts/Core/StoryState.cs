using System;
using System.Collections.Generic;
using UnityEngine;

namespace Miyagi.Core
{
    public enum MasteryTier
    {
        Locked = 0,
        Basic = 1,
        Advanced = 2
    }

    /// <summary>
    /// Persistent progression state for Kaito Miyagi.
    /// Holds story flags, encounter memories, combat insight, and skill mastery
    /// used both for world dialogue reactions and the skill-gated Ryuken ending.
    /// </summary>
    [Serializable]
    public class StoryState
    {
        public int combatInsight;
        public int oneSwordStyleLevel = 1;

        public MasteryTier presenceSensing = MasteryTier.Locked;
        public MasteryTier soulInfusion = MasteryTier.Locked;
        public MasteryTier zeroPresence = MasteryTier.Locked;

        public List<string> flags = new List<string>();
        public List<EncounterRecord> encounterRecords = new List<EncounterRecord>();

        public bool HasFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return true;
            return flags.Contains(flag);
        }

        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return;
            if (!flags.Contains(flag))
            {
                flags.Add(flag);
                GameEvents.RaiseStoryFlagChanged(flag);
            }
        }

        public void RecordDuelResult(string encounterId, bool playerWon, int insightGained)
        {
            EncounterRecord record = encounterRecords.Find(r => r.encounterId == encounterId);
            if (record == null)
            {
                record = new EncounterRecord { encounterId = encounterId };
                encounterRecords.Add(record);
            }

            if (playerWon) record.wins++;
            else record.losses++;

            combatInsight += Mathf.Max(0, insightGained);
        }

        /// <summary>
        /// Checks whether Kaito has developed enough mastery to achieve Ending A
        /// against Ryuken Kurogane (The Greatest Swordsman).
        /// </summary>
        public bool IsReadyForRyukenEndingA()
        {
            int advancedKiCount = 0;
            if (presenceSensing == MasteryTier.Advanced) advancedKiCount++;
            if (soulInfusion == MasteryTier.Advanced) advancedKiCount++;
            if (zeroPresence == MasteryTier.Advanced) advancedKiCount++;

            bool swordReady = HasFlag("sword_reforged");
            bool strongStyle = oneSwordStyleLevel >= 4;
            bool soulStable = soulInfusion >= MasteryTier.Basic;

            return swordReady && strongStyle && soulStable && advancedKiCount >= 1;
        }
    }

    [Serializable]
    public class EncounterRecord
    {
        public string encounterId;
        public int wins;
        public int losses;
    }
}
