using System;
using Miyagi.Core;
using UnityEngine;

namespace Miyagi.Ki
{
    [Serializable]
    public struct KiStateSnapshot
    {
        public float ki;
        public float maxKi;
        public bool presenceSensingActive;
        public bool soulInfusionActive;
        public bool zeroPresenceActive;
        public MasteryTier presenceTier;
        public MasteryTier soulTier;
        public MasteryTier zeroTier;
    }

    /// <summary>
    /// Implements the three core Ki abilities from Story v5.0:
    /// 1) Presence Sensing (Basic: intent alert | Advanced: attack direction + parry read)
    /// 2) Soul Infusion (Basic: power/guard boost | Advanced: precision blade sync)
    /// 3) Zero Presence (suppresses enemy sensing & AI lock-on; MUTUALLY EXCLUSIVE with Presence Sensing)
    /// </summary>
    public class KiSystem : MonoBehaviour
    {
        [Header("Ki Pool")]
        [SerializeField] private float maxKi = 100f;
        [SerializeField] private float currentKi = 100f;
        [SerializeField] private float regenPerSecond = 12f;

        [Header("Drain Rates (per second)")]
        [SerializeField] private float presenceDrain = 6f;
        [SerializeField] private float soulInfusionDrain = 8f;
        [SerializeField] private float zeroPresenceDrain = 14f;

        [Header("Unlocked Mastery Tiers")]
        [SerializeField] private MasteryTier presenceTier = MasteryTier.Basic;
        [SerializeField] private MasteryTier soulInfusionTier = MasteryTier.Basic;
        [SerializeField] private MasteryTier zeroPresenceTier = MasteryTier.Basic;

        [Header("Runtime Active States")]
        [SerializeField] private bool presenceSensingActive;
        [SerializeField] private bool soulInfusionActive;
        [SerializeField] private bool zeroPresenceActive;
        [SerializeField] private float precisionWindowTimer;

        public float CurrentKi => currentKi;
        public float MaxKi => maxKi;
        public bool PresenceSensingActive => presenceSensingActive;
        public bool SoulInfusionActive => soulInfusionActive;
        public bool ZeroPresenceActive => zeroPresenceActive;
        public bool IsPrecisionInfusionActive => soulInfusionActive && precisionWindowTimer > 0f;

        public MasteryTier PresenceTier => presenceTier;
        public MasteryTier SoulInfusionTier => soulInfusionTier;
        public MasteryTier ZeroPresenceTier => zeroPresenceTier;

        public void SyncFromStoryState(StoryState state)
        {
            if (state == null) return;
            presenceTier = state.presenceSensing;
            soulInfusionTier = state.soulInfusion;
            zeroPresenceTier = state.zeroPresence;
            BroadcastSnapshot();
        }

        public void TogglePresenceSensing()
        {
            if (presenceTier == MasteryTier.Locked)
            {
                GameEvents.RaiseSystemNotice("Presence Sensing not yet learned.");
                return;
            }

            if (presenceSensingActive)
            {
                presenceSensingActive = false;
            }
            else
            {
                if (currentKi < 5f) return;

                // Mutual exclusion rule: enabling Presence Sensing ends Zero Presence.
                if (zeroPresenceActive)
                {
                    zeroPresenceActive = false;
                    GameEvents.RaiseSystemNotice("Zero Presence dropped to activate Presence Sensing.");
                }

                presenceSensingActive = true;
            }

            BroadcastSnapshot();
        }

        public void ToggleSoulInfusion()
        {
            if (soulInfusionTier == MasteryTier.Locked)
            {
                GameEvents.RaiseSystemNotice("Soul Infusion not yet learned.");
                return;
            }

            if (soulInfusionActive)
            {
                soulInfusionActive = false;
            }
            else
            {
                if (currentKi < 5f) return;
                soulInfusionActive = true;
                precisionWindowTimer = 0.45f; // Reward timely activation right before clashes.
            }

            BroadcastSnapshot();
        }

        public void ToggleZeroPresence()
        {
            if (zeroPresenceTier == MasteryTier.Locked)
            {
                GameEvents.RaiseSystemNotice("Zero Presence not yet mastered.");
                return;
            }

            if (zeroPresenceActive)
            {
                zeroPresenceActive = false;
            }
            else
            {
                if (currentKi < 10f) return;

                // Mutual exclusion rule: maintaining Zero Presence sacrifices Presence Sensing.
                if (presenceSensingActive)
                {
                    presenceSensingActive = false;
                    GameEvents.RaiseSystemNotice("Presence Sensing disabled — maintaining Zero Presence.");
                }

                zeroPresenceActive = true;
            }

            BroadcastSnapshot();
        }

        public float GetSoulInfusionDamageMultiplier()
        {
            if (!soulInfusionActive) return 1f;
            return soulInfusionTier == MasteryTier.Advanced ? 1.5f : 1.25f;
        }

        public void InterruptZeroPresence(string reason)
        {
            if (!zeroPresenceActive) return;
            zeroPresenceActive = false;
            GameEvents.RaiseSystemNotice($"Zero Presence broken: {reason}");
            BroadcastSnapshot();
        }

        private void Update()
        {
            if (precisionWindowTimer > 0f)
            {
                precisionWindowTimer -= Time.deltaTime;
            }

            float drain = 0f;
            if (presenceSensingActive) drain += presenceDrain;
            if (soulInfusionActive) drain += soulInfusionDrain;
            if (zeroPresenceActive)
            {
                drain += zeroPresenceTier == MasteryTier.Advanced ? zeroPresenceDrain * 0.65f : zeroPresenceDrain;
            }

            if (drain > 0f)
            {
                currentKi = Mathf.Max(0f, currentKi - drain * Time.deltaTime);
                if (currentKi <= 0f)
                {
                    presenceSensingActive = false;
                    soulInfusionActive = false;
                    zeroPresenceActive = false;
                    GameEvents.RaiseSystemNotice("Ki depleted.");
                }
            }
            else
            {
                currentKi = Mathf.Min(maxKi, currentKi + regenPerSecond * Time.deltaTime);
            }

            BroadcastSnapshot();
        }

        private void BroadcastSnapshot()
        {
            GameEvents.RaiseKiStateChanged(new KiStateSnapshot
            {
                ki = currentKi,
                maxKi = maxKi,
                presenceSensingActive = presenceSensingActive,
                soulInfusionActive = soulInfusionActive,
                zeroPresenceActive = zeroPresenceActive,
                presenceTier = presenceTier,
                soulTier = soulInfusionTier,
                zeroTier = zeroPresenceTier
            });
        }
    }
}
