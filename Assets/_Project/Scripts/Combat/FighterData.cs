using UnityEngine;

namespace Miyagi.Combat
{
    /// <summary>
    /// Reusable profile for Kaito, Airi, Master Genzan, wandering swordsmen, and Ryuken.
    /// </summary>
    [CreateAssetMenu(fileName = "Fighter_New", menuName = "Miyagi/Fighter Data")]
    public class FighterData : ScriptableObject
    {
        public string fighterId = "airi";
        public string displayName = "Airi";

        [Header("Core Stats")]
        public float maxHealth = 120f;
        public float maxPosture = 100f;
        public float moveSpeed = 4.6f;
        public float strafeSpeed = 3.2f;
        public float dodgeDistance = 3.4f;

        [Header("One Sword Style Moveset")]
        public AttackData[] lightCombo;
        public AttackData heavyAttack;

        [Header("AI Behavior Profile (ignored on Player)")]
        [Range(0f, 1f)] public float patience = 0.75f;
        [Range(0f, 1f)] public float aggression = 0.35f;
        [Range(0f, 1f)] public float parryChance = 0.55f;
        [Range(0f, 1f)] public float dodgeChance = 0.35f;
        public float preferredSpacing = 2.4f;
        public float attackCooldown = 1.25f;
        public bool hasPresenceSensing = true;
    }
}
