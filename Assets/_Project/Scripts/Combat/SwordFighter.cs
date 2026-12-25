using System.Collections;
using Miyagi.Blade;
using Miyagi.Core;
using Miyagi.Ki;
using UnityEngine;

namespace Miyagi.Combat
{
    public enum FighterState
    {
        Idle,
        Windup,
        Attacking,
        Recovering,
        Guarding,
        Dodging,
        Staggered,
        Disarmed,
        Defeated
    }

    /// <summary>
    /// Unified combatant component for Kaito, Airi, wanderers, and Ryuken.
    /// Supports both Mixamo/ActorCore/Rokoko Animation Events and coroutine timing fallback
    /// so greybox capsules play smoothly before final animations are imported.
    /// </summary>
    public class SwordFighter : MonoBehaviour
    {
        [Header("Profile & References")]
        [SerializeField] private FighterData fighterData;
        [SerializeField] private Animator animator;
        [SerializeField] private HitboxWeapon weaponHitbox;
        [SerializeField] private KiSystem kiSystem;
        [SerializeField] private BladeIntegritySystem bladeIntegrity;

        [Header("Runtime Combat State")]
        [SerializeField] private FighterState currentState = FighterState.Idle;
        [SerializeField] private float currentHealth;
        [SerializeField] private float currentPosture;
        [SerializeField] private bool parryWindowOpen;
        [SerializeField] private bool isPlayer;

        [Header("Parry & Recovery Tuning")]
        [SerializeField] private float parryWindowDuration = 0.22f;
        [SerializeField] private float postureRegenPerSec = 10f;
        [SerializeField] private float staggerDuration = 1.15f;

        private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
        private AttackData _activeAttack;
        private int _comboIndex;
        private Coroutine _actionRoutine;
        private Coroutine _parryRoutine;
        private CharacterController _controller;

        public FighterData Data => fighterData;
        public FighterState State => currentState;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => fighterData != null ? fighterData.maxHealth : 100f;
        public float CurrentPosture => currentPosture;
        public float MaxPosture => fighterData != null ? fighterData.maxPosture : 100f;
        public bool IsGuarding => currentState == FighterState.Guarding;
        public bool IsParrying => parryWindowOpen;
        public bool IsPlayer => isPlayer;
        public bool IsDefeated => currentState == FighterState.Defeated || currentState == FighterState.Disarmed;
        public AttackData ActiveAttack => _activeAttack;
        public KiSystem Ki => kiSystem;
        public BladeIntegritySystem Blade => bladeIntegrity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (kiSystem == null) kiSystem = GetComponent<KiSystem>();
            if (bladeIntegrity == null) bladeIntegrity = GetComponent<BladeIntegritySystem>();
            if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<HitboxWeapon>();

            if (weaponHitbox != null)
            {
                weaponHitbox.Initialize(this);
            }

            ResetForDuel();
        }

        public void AssignProfile(FighterData data, bool playerFlag)
        {
            fighterData = data;
            isPlayer = playerFlag;
            ResetForDuel();
        }

        public void ResetForDuel()
        {
            StopAllActions();
            currentHealth = MaxHealth;
            currentPosture = MaxPosture;
            currentState = FighterState.Idle;
            _comboIndex = 0;
            _activeAttack = null;
            parryWindowOpen = false;
            if (weaponHitbox != null) weaponHitbox.SetHitboxActive(false);
            if (bladeIntegrity != null) bladeIntegrity.RepairForSparring();
        }

        private void Update()
        {
            if (currentState == FighterState.Idle)
            {
                currentPosture = Mathf.Min(MaxPosture, currentPosture + postureRegenPerSec * Time.deltaTime);
            }

            if (animator != null && animator.runtimeAnimatorController != null && _controller != null)
            {
                Vector3 flatVel = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z);
                float normalizedSpeed = fighterData != null && fighterData.moveSpeed > 0.01f
                    ? Mathf.Clamp01(flatVel.magnitude / fighterData.moveSpeed)
                    : flatVel.magnitude;
                animator.SetFloat(AnimSpeedHash, normalizedSpeed, 0.1f, Time.deltaTime);
            }
        }

        public bool CanAct()
        {
            return currentState == FighterState.Idle || currentState == FighterState.Guarding;
        }

        public void PerformLightAttack()
        {
            if (fighterData == null || fighterData.lightCombo == null || fighterData.lightCombo.Length == 0)
            {
                Debug.LogWarning($"[Miyagi Combat] {name} cannot attack: FighterData or lightCombo is missing!");
                return;
            }
            if (!CanAct() && currentState != FighterState.Recovering) return;

            AttackData move = fighterData.lightCombo[_comboIndex % fighterData.lightCombo.Length];
            _comboIndex = (_comboIndex + 1) % fighterData.lightCombo.Length;
            StartAttack(move);
        }

        public void PerformHeavyAttack()
        {
            if (fighterData == null || fighterData.heavyAttack == null) return;
            if (!CanAct()) return;
            _comboIndex = 0;
            StartAttack(fighterData.heavyAttack);
        }

        public void SetGuard(bool holdingGuard)
        {
            if (IsDefeated || currentState == FighterState.Staggered || currentState == FighterState.Dodging) return;

            if (holdingGuard && currentState == FighterState.Idle)
            {
                currentState = FighterState.Guarding;
                if (animator != null) animator.SetBool("Guarding", true);
                if (_parryRoutine != null) StopCoroutine(_parryRoutine);
                _parryRoutine = StartCoroutine(ParryWindowRoutine());
            }
            else if (!holdingGuard && currentState == FighterState.Guarding)
            {
                currentState = FighterState.Idle;
                parryWindowOpen = false;
                if (animator != null) animator.SetBool("Guarding", false);
            }
        }

        public void PerformDodge(Vector3 direction)
        {
            if (!CanAct()) return;
            if (direction.sqrMagnitude < 0.01f) direction = -transform.forward;
            direction.y = 0f;
            direction.Normalize();

            if (kiSystem != null && kiSystem.ZeroPresenceActive)
            {
                kiSystem.InterruptZeroPresence("Sudden dodge");
            }

            StopAllActions();
            _actionRoutine = StartCoroutine(DodgeRoutine(direction));
        }

        public void ReceiveHit(SwordFighter attacker, AttackData attack)
        {
            if (IsDefeated || currentState == FighterState.Dodging || attack == null) return;

            float dmgMult = attacker != null && attacker.kiSystem != null
                ? attacker.kiSystem.GetSoulInfusionDamageMultiplier()
                : 1f;

            // Check timed parry first (deflects damage and breaks attacker posture).
            if (parryWindowOpen)
            {
                currentState = FighterState.Idle;
                parryWindowOpen = false;
                if (animator != null) animator.SetTrigger("Parry");

                if (attacker != null)
                {
                    attacker.ApplyPostureDamage(attack.postureDamage * 1.6f);
                }

                ApplyClashBladeStress(attack.bladeStressOnClash * 0.5f, attacker);
                GameEvents.RaiseParryTriggered(this, attacker, true);
                GameEvents.RaiseSystemNotice($"{name} executed a PERFECT PARRY!");
                return;
            }

            // Standard block absorbs health damage at posture & blade-stress cost.
            if (IsGuarding)
            {
                ApplyPostureDamage(attack.postureDamage * 0.75f * dmgMult);
                ApplyClashBladeStress(attack.bladeStressOnClash, attacker);
                if (animator != null) animator.SetTrigger("BlockImpact");
                GameEvents.RaiseParryTriggered(this, attacker, false);
                return;
            }

            // Clean hit landed.
            float finalDamage = attack.healthDamage * dmgMult;
            currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
            ApplyPostureDamage(attack.postureDamage * 0.5f);
            GameEvents.RaiseHitLanded(attacker, this, finalDamage);

            if (bladeIntegrity != null && attacker != null && attacker.kiSystem != null && attacker.kiSystem.SoulInfusionActive)
            {
                bladeIntegrity.ApplyClashStress(
                    attack.bladeStressOnClash * 0.6f,
                    kiSystem != null ? kiSystem.SoulInfusionTier : MasteryTier.Locked,
                    kiSystem != null && kiSystem.IsPrecisionInfusionActive
                );
            }

            if (currentHealth <= 0f)
            {
                StopAllActions();
                currentState = FighterState.Defeated;
                if (animator != null) animator.SetTrigger("Defeated");
                return;
            }

            StopAllActions();
            _actionRoutine = StartCoroutine(HitReactionRoutine());
        }

        public void Disarm()
        {
            StopAllActions();
            currentState = FighterState.Disarmed;
            if (animator != null) animator.SetTrigger("Disarm");
            GameEvents.RaiseSystemNotice($"{name} has been DISARMED!");
        }

        public void ApplyPostureDamage(float amount)
        {
            if (IsDefeated) return;
            currentPosture = Mathf.Max(0f, currentPosture - amount);
            if (currentPosture <= 0f)
            {
                StopAllActions();
                currentState = FighterState.Staggered;
                if (animator != null) animator.SetTrigger("Stagger");
                _actionRoutine = StartCoroutine(StaggerRoutine());
            }
        }

        private void ApplyClashBladeStress(float stress, SwordFighter attacker)
        {
            if (bladeIntegrity != null)
            {
                bladeIntegrity.ApplyClashStress(
                    stress,
                    kiSystem != null ? kiSystem.SoulInfusionTier : MasteryTier.Locked,
                    kiSystem != null && kiSystem.IsPrecisionInfusionActive
                );
            }

            if (attacker != null && attacker.bladeIntegrity != null)
            {
                attacker.bladeIntegrity.ApplyClashStress(
                    stress * 0.55f,
                    attacker.kiSystem != null ? attacker.kiSystem.SoulInfusionTier : MasteryTier.Locked,
                    attacker.kiSystem != null && attacker.kiSystem.IsPrecisionInfusionActive
                );
            }
        }

        private void StartAttack(AttackData move)
        {
            if (bladeIntegrity != null && bladeIntegrity.IsBroken)
            {
                GameEvents.RaiseSystemNotice("Your blade is broken!");
                return;
            }

            if (kiSystem != null && kiSystem.ZeroPresenceActive)
            {
                kiSystem.InterruptZeroPresence("Initiated attack");
            }

            StopAllActions();
            _activeAttack = move;
            _actionRoutine = StartCoroutine(AttackRoutine(move));
        }

        private IEnumerator AttackRoutine(AttackData move)
        {
            currentState = FighterState.Windup;
            if (animator != null && !string.IsNullOrEmpty(move.animatorTrigger))
            {
                animator.SetTrigger(move.animatorTrigger);
            }

            OnWindupStart();
            yield return new WaitForSeconds(move.windupDuration);

            currentState = FighterState.Attacking;
            OnHitWindowOpen();

            // Subtle forward lunge for responsive One Sword Style feel.
            float elapsed = 0f;
            float speed = move.activeDuration > 0f ? move.lungeDistance / move.activeDuration : 0f;
            while (elapsed < move.activeDuration)
            {
                if (_controller != null)
                {
                    _controller.Move(transform.forward * (speed * Time.deltaTime));
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            OnHitWindowClose();
            currentState = FighterState.Recovering;
            yield return new WaitForSeconds(move.recoveryDuration);

            currentState = FighterState.Idle;
            _activeAttack = null;
        }

        private IEnumerator DodgeRoutine(Vector3 direction)
        {
            currentState = FighterState.Dodging;
            if (animator != null) animator.SetTrigger("Dodge");

            float duration = 0.28f;
            float dist = fighterData != null ? fighterData.dodgeDistance : 3.2f;
            float speed = dist / duration;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (_controller != null)
                {
                    _controller.Move(direction * (speed * Time.deltaTime));
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            currentState = FighterState.Idle;
        }

        private IEnumerator ParryWindowRoutine()
        {
            parryWindowOpen = true;
            yield return new WaitForSeconds(parryWindowDuration);
            parryWindowOpen = false;
        }

        private IEnumerator HitReactionRoutine()
        {
            currentState = FighterState.Staggered;
            if (animator != null) animator.SetTrigger("HitLight");
            yield return new WaitForSeconds(0.28f);
            currentState = FighterState.Idle;
        }

        private IEnumerator StaggerRoutine()
        {
            yield return new WaitForSeconds(staggerDuration);
            currentPosture = MaxPosture * 0.6f;
            currentState = FighterState.Idle;
        }

        private void StopAllActions()
        {
            if (_actionRoutine != null) StopCoroutine(_actionRoutine);
            if (_parryRoutine != null) StopCoroutine(_parryRoutine);
            parryWindowOpen = false;
            if (weaponHitbox != null) weaponHitbox.SetHitboxActive(false);
        }

        // === Animation Event Hooks (see Docs/animation_matrix.md) ===
        public void OnWindupStart()
        {
            if (_activeAttack != null)
            {
                GameEvents.RaiseAttackWindup(this, _activeAttack.direction, _activeAttack.windupDuration);
            }
        }

        public void OnHitWindowOpen()
        {
            if (weaponHitbox != null) weaponHitbox.SetHitboxActive(true);
        }

        public void OnHitWindowClose()
        {
            if (weaponHitbox != null) weaponHitbox.SetHitboxActive(false);
        }

        public void OnParryWindowOpen() => parryWindowOpen = true;
        public void OnParryWindowClose() => parryWindowOpen = false;
        public void OnRecoveryCancel()
        {
            if (currentState == FighterState.Recovering) currentState = FighterState.Idle;
        }
    }
}
