using Miyagi.Combat;
using Miyagi.Core;
using UnityEngine;

namespace Miyagi.AI
{
    /// <summary>
    /// Configurable duelist AI driven by FighterData.
    /// Airi plays patient & spacing-aware; Ryuken punishes aggression; wanderers differ naturally.
    /// Explicitly respects Kaito's Zero Presence ability by losing predictive read/tracking.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(SwordFighter))]
    public class DuelistBrain : MonoBehaviour
    {
        [SerializeField] private SwordFighter targetFighter;
        [SerializeField] private float decisionInterval = 0.25f;

        private CharacterController _controller;
        private SwordFighter _self;
        private float _decisionTimer;
        private float _attackCooldownTimer;
        private float _strafeSign = 1f;
        private bool _aiPaused;

        public void SetTarget(SwordFighter target) => targetFighter = target;
        public void SetPaused(bool paused)
        {
            _aiPaused = paused;
            if (paused && _self != null) _self.SetGuard(false);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _self = GetComponent<SwordFighter>();
            GameEvents.OnAttackWindup += HandleOpponentWindup;
        }

        private void OnDestroy()
        {
            GameEvents.OnAttackWindup -= HandleOpponentWindup;
        }

        private void Update()
        {
            if (_aiPaused || _self == null || targetFighter == null || _self.IsDefeated || targetFighter.IsDefeated) return;

            _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - Time.deltaTime);
            _decisionTimer -= Time.deltaTime;

            bool targetZeroPresence = targetFighter.Ki != null && targetFighter.Ki.ZeroPresenceActive;
            Vector3 toTarget = targetFighter.transform.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            // Only maintain crisp tracking if target is not suppressing presence (or is very close & visible).
            if (!targetZeroPresence || distance < 2.2f)
            {
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(toTarget.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 8f);
                }
            }

            if (!_self.CanAct()) return;

            FighterData data = _self.Data;
            float preferredSpacing = data != null ? data.preferredSpacing : 2.4f;
            float moveSpeed = data != null ? data.strafeSpeed : 3.1f;

            Vector3 move = Vector3.zero;
            if (distance > preferredSpacing + 0.5f)
            {
                move = transform.forward * moveSpeed;
            }
            else if (distance < preferredSpacing - 0.65f)
            {
                move = -transform.forward * (moveSpeed * 0.7f);
            }
            else
            {
                move = transform.right * (_strafeSign * moveSpeed * 0.6f);
            }

            move.y = -9.8f;
            _controller.Move(move * Time.deltaTime);

            if (_decisionTimer <= 0f)
            {
                _decisionTimer = decisionInterval;
                if (Random.value < 0.25f) _strafeSign = -_strafeSign;

                if (_self.IsGuarding)
                {
                    _self.SetGuard(false);
                }

                float aggression = data != null ? data.aggression : 0.4f;
                if (distance <= preferredSpacing + 0.8f && _attackCooldownTimer <= 0f && Random.value < aggression)
                {
                    if (Random.value < 0.3f && data != null && data.heavyAttack != null)
                    {
                        _self.PerformHeavyAttack();
                    }
                    else
                    {
                        _self.PerformLightAttack();
                    }

                    _attackCooldownTimer = data != null ? data.attackCooldown : 1.25f;
                }
            }
        }

        private void HandleOpponentWindup(SwordFighter attacker, AttackDirection dir, float windupDuration)
        {
            if (_aiPaused || attacker == null || attacker != targetFighter || !_self.CanAct()) return;

            FighterData data = _self.Data;
            if (data == null) return;

            // Zero Presence prevents predictive Presence Sensing counters.
            bool targetMasked = targetFighter.Ki != null && targetFighter.Ki.ZeroPresenceActive;
            if (targetMasked) return;

            float dist = Vector3.Distance(transform.position, targetFighter.transform.position);
            if (dist > 4.2f) return;

            float readBonus = data.hasPresenceSensing ? 0.15f : 0f;
            if (Random.value < Mathf.Clamp01(data.parryChance + readBonus))
            {
                _self.SetGuard(true);
            }
            else if (Random.value < data.dodgeChance)
            {
                Vector3 evadeDir = Random.value < 0.5f ? transform.right : -transform.right;
                _self.PerformDodge(evadeDir);
            }
        }
    }
}
