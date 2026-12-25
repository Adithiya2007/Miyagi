using UnityEngine;

namespace Miyagi.Combat
{
    public enum AttackDirection
    {
        Left,
        Right,
        Overhead,
        Thrust
    }

    /// <summary>
    /// Data-driven definition for a single One Sword Style move.
    /// Allows tuning damage, posture break, blade stress, and timings without editing code.
    /// </summary>
    [CreateAssetMenu(fileName = "ATK_NewMove", menuName = "Miyagi/Attack Data")]
    public class AttackData : ScriptableObject
    {
        public string attackId = "ATK_Light_1";
        public AttackDirection direction = AttackDirection.Right;
        public bool isHeavy;

        [Header("Damage & Pressure")]
        public float healthDamage = 14f;
        public float postureDamage = 18f;
        public float bladeStressOnClash = 8f;

        [Header("Timing (seconds, used for greybox & fallback)")]
        public float windupDuration = 0.28f;
        public float activeDuration = 0.16f;
        public float recoveryDuration = 0.34f;
        public float lungeDistance = 1.2f;

        [Header("Animator Trigger")]
        public string animatorTrigger = "LightAttack1";
    }
}
