using Miyagi.Combat;
using Miyagi.Core;
using Miyagi.Ki;
using UnityEngine;

namespace Miyagi.Player
{
    /// <summary>
    /// Base third-person controller for Kaito Miyagi.
    /// Drives CharacterController locomotion, lock-on strafing, One Sword Style inputs,
    /// and Ki ability toggles (Q = Presence Sensing, E = Soul Infusion, Z = Zero Presence).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(SwordFighter))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform lockOnTarget;

        [Header("Tuning")]
        [SerializeField] private bool driveCameraDirectly = true;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float mouseSensitivity = 2.2f;
        [SerializeField] private float cameraDistance = 5.2f;
        [SerializeField] private float cameraHeight = 2.2f;

        private CharacterController _controller;
        private SwordFighter _fighter;
        private KiSystem _ki;
        private float _verticalVelocity;
        private float _yaw;
        private float _pitch = 16f;
        private bool _isLockedOn = true;
        private bool _inputBlocked;

        public void SetInputBlocked(bool blocked) => _inputBlocked = blocked;
        public void SetLockOnTarget(Transform target) => lockOnTarget = target;
        public void SetLockOnEnabled(bool locked) => _isLockedOn = locked;
        public void SetDriveCameraDirectly(bool direct) => driveCameraDirectly = direct;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _fighter = GetComponent<SwordFighter>();
            _ki = GetComponent<KiSystem>();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            if (_inputBlocked || _fighter.IsDefeated) return;

            HandleCameraOrbit();
            HandleMovement();
            HandleCombatInputs();
            HandleKiInputs();
        }

        private void HandleCameraOrbit()
        {
            if (MiyagiInput.LockOnTogglePressed())
            {
                _isLockedOn = !_isLockedOn;
            }

            if (cameraTransform == null || !driveCameraDirectly) return;

            if (!_isLockedOn || lockOnTarget == null)
            {
                Vector2 look = MiyagiInput.GetMouseLookDelta();
                _yaw += look.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - look.y * mouseSensitivity, 5f, 55f);
                Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
                Vector3 desiredPos = transform.position + Vector3.up * cameraHeight - (rot * Vector3.forward * cameraDistance);
                cameraTransform.position = Vector3.Lerp(cameraTransform.position, desiredPos, Time.deltaTime * 12f);
                cameraTransform.LookAt(transform.position + Vector3.up * 1.4f);
            }
            else
            {
                Vector3 toTarget = lockOnTarget.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    Vector3 backDir = -toTarget.normalized;
                    Vector3 desiredPos = transform.position + backDir * cameraDistance + Vector3.up * cameraHeight + transform.right * 0.9f;
                    cameraTransform.position = Vector3.Lerp(cameraTransform.position, desiredPos, Time.deltaTime * 10f);
                    cameraTransform.LookAt((transform.position + lockOnTarget.position) * 0.5f + Vector3.up * 1.3f);
                }
            }
        }

        private void HandleMovement()
        {
            Vector2 moveAxes = MiyagiInput.GetMoveAxes();
            float h = moveAxes.x;
            float v = moveAxes.y;

            Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 moveDir = (camForward * v + camRight * h);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * Time.deltaTime;

            float baseSpeed = _fighter.Data != null ? _fighter.Data.moveSpeed : 4.8f;
            if (_fighter.IsGuarding) baseSpeed *= 0.45f;
            if (!_fighter.CanAct() && _fighter.State != FighterState.Recovering) baseSpeed = 0f;

            Vector3 velocity = moveDir * baseSpeed;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            // Face lock-on target while dueling, otherwise face movement direction.
            if (_isLockedOn && lockOnTarget != null)
            {
                Vector3 lookDir = lockOnTarget.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
                }
            }
            else if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }
        }

        private void HandleCombatInputs()
        {
            if (MiyagiInput.LightAttackPressed())
            {
                _fighter.PerformLightAttack();
            }

            if (MiyagiInput.HeavyAttackPressed())
            {
                _fighter.PerformHeavyAttack();
            }

            _fighter.SetGuard(MiyagiInput.GuardHeld());

            if (MiyagiInput.DodgePressed())
            {
                Vector2 axes = MiyagiInput.GetMoveAxes();
                Vector3 dir = new Vector3(axes.x, 0f, axes.y);
                if (cameraTransform != null && dir.sqrMagnitude > 0.01f)
                {
                    dir = cameraTransform.TransformDirection(dir);
                    dir.y = 0f;
                }
                else
                {
                    dir = -transform.forward;
                }
                _fighter.PerformDodge(dir.normalized);
            }
        }

        private void HandleKiInputs()
        {
            if (_ki == null) return;

            if (MiyagiInput.PresenceSensingPressed()) _ki.TogglePresenceSensing();
            if (MiyagiInput.SoulInfusionPressed()) _ki.ToggleSoulInfusion();
            if (MiyagiInput.ZeroPresencePressed()) _ki.ToggleZeroPresence();
        }
    }
}
