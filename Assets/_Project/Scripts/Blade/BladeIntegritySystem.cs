using Miyagi.Core;
using UnityEngine;

namespace Miyagi.Blade
{
    public enum BladeState
    {
        Intact = 0,
        Strained = 1,
        Cracked = 2,
        Broken = 3,
        Reforged = 4,
        Synchronized = 5
    }

    /// <summary>
    /// Tracks the condition of Master Genzan's inherited sword.
    /// Forcing raw Ki power without sufficient Soul Infusion control raises blade stress,
    /// feeding directly into the Broken Sword Arc and Ryuken final clash.
    /// </summary>
    public class BladeIntegritySystem : MonoBehaviour
    {
        [Header("Integrity Settings")]
        [SerializeField] private float maxIntegrity = 100f;
        [SerializeField] private float currentIntegrity = 100f;
        [SerializeField] private BladeState currentState = BladeState.Intact;
        [SerializeField] private bool isReforged;
        [SerializeField] private bool canBreakInCurrentEncounter = true;

        public float MaxIntegrity => maxIntegrity;
        public float CurrentIntegrity => currentIntegrity;
        public float IntegrityNormalized => maxIntegrity > 0f ? Mathf.Clamp01(currentIntegrity / maxIntegrity) : 0f;
        public BladeState CurrentState => currentState;
        public bool IsBroken => currentState == BladeState.Broken;

        public void ConfigureEncounterBreakRule(bool allowBreak)
        {
            canBreakInCurrentEncounter = allowBreak;
        }

        /// <summary>
        /// Applies clash/infusion stress to the blade.
        /// Higher Soul Infusion mastery dramatically reduces stress intake.
        /// </summary>
        public void ApplyClashStress(float baseStress, MasteryTier soulInfusionTier, bool precisionInfusionActive)
        {
            if (IsBroken) return;

            float multiplier = soulInfusionTier switch
            {
                MasteryTier.Advanced => precisionInfusionActive ? 0.1f : 0.35f,
                MasteryTier.Basic => precisionInfusionActive ? 0.45f : 0.85f,
                _ => 1.35f
            };

            if (isReforged)
            {
                multiplier *= 0.65f;
            }

            float finalStress = Mathf.Max(0f, baseStress * multiplier);
            currentIntegrity = Mathf.Max(0f, currentIntegrity - finalStress);

            if (!canBreakInCurrentEncounter && currentIntegrity < 5f)
            {
                currentIntegrity = 5f;
            }

            UpdateState();
        }

        public void RestoreAfterBlacksmithReforge()
        {
            isReforged = true;
            currentIntegrity = maxIntegrity;
            SetState(BladeState.Reforged);
            GameEvents.RaiseSystemNotice("Blade Reforged — Synchronization unlocked.");
        }

        public void RepairForSparring()
        {
            if (!IsBroken)
            {
                currentIntegrity = maxIntegrity;
                UpdateState();
            }
        }

        private void UpdateState()
        {
            float ratio = IntegrityNormalized;
            BladeState next;

            if (ratio <= 0f)
            {
                next = BladeState.Broken;
            }
            else if (isReforged && ratio >= 0.75f)
            {
                next = BladeState.Synchronized;
            }
            else if (isReforged)
            {
                next = BladeState.Reforged;
            }
            else if (ratio <= 0.3f)
            {
                next = BladeState.Cracked;
            }
            else if (ratio <= 0.65f)
            {
                next = BladeState.Strained;
            }
            else
            {
                next = BladeState.Intact;
            }

            SetState(next);
        }

        private void SetState(BladeState next)
        {
            if (currentState == next) return;
            currentState = next;
            GameEvents.RaiseBladeStateChanged(currentState);

            if (currentState == BladeState.Broken)
            {
                GameEvents.RaiseSystemNotice("THE INHERITED SWORD SHATTERED!");
            }
        }
    }
}
