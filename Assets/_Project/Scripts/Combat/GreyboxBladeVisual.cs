using UnityEngine;

namespace Miyagi.Combat
{
    /// <summary>
    /// Simple procedural katana & body feedback for the greybox prototype.
    /// Automatically yields once real Mixamo/ActorCore/Rokoko Animator clips are assigned.
    /// </summary>
    public class GreyboxBladeVisual : MonoBehaviour
    {
        [SerializeField] private SwordFighter fighter;
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Renderer bladeRenderer;
        [SerializeField] private Animator targetAnimator;

        private Quaternion _restLocalRot;
        private Color _baseBladeColor = Color.white;
        private Material _bladeMatInstance;

        private void Awake()
        {
            if (fighter == null) fighter = GetComponent<SwordFighter>();
            if (weaponPivot != null) _restLocalRot = weaponPivot.localRotation;
            if (bladeRenderer != null)
            {
                _bladeMatInstance = bladeRenderer.material;
                if (_bladeMatInstance.HasProperty("_BaseColor"))
                    _baseBladeColor = _bladeMatInstance.GetColor("_BaseColor");
                else if (_bladeMatInstance.HasProperty("_Color"))
                    _baseBladeColor = _bladeMatInstance.color;
            }
        }

        private void Update()
        {
            if (fighter == null) return;

            if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            {
                UpdateBladePose();
            }

            UpdateBladeColor();
        }

        private void UpdateBladePose()
        {
            if (weaponPivot == null) return;

            Quaternion target = _restLocalRot;
            AttackDirection dir = fighter.ActiveAttack != null ? fighter.ActiveAttack.direction : AttackDirection.Right;

            switch (fighter.State)
            {
                case FighterState.Guarding:
                    target = Quaternion.Euler(-30f, -55f, 35f);
                    break;
                case FighterState.Windup:
                    target = dir switch
                    {
                        AttackDirection.Left => Quaternion.Euler(0f, -75f, 0f),
                        AttackDirection.Overhead => Quaternion.Euler(-85f, 0f, 0f),
                        AttackDirection.Thrust => Quaternion.Euler(0f, 0f, 0f),
                        _ => Quaternion.Euler(0f, 75f, 0f)
                    };
                    break;
                case FighterState.Attacking:
                    target = dir switch
                    {
                        AttackDirection.Left => Quaternion.Euler(10f, 65f, 0f),
                        AttackDirection.Overhead => Quaternion.Euler(65f, 0f, 0f),
                        AttackDirection.Thrust => Quaternion.Euler(8f, 0f, 0f),
                        _ => Quaternion.Euler(10f, -65f, 0f)
                    };
                    break;
                case FighterState.Staggered:
                    target = Quaternion.Euler(-20f, 55f, 40f);
                    break;
                case FighterState.Disarmed:
                case FighterState.Defeated:
                    target = Quaternion.Euler(75f, 20f, 70f);
                    break;
            }

            float speed = fighter.State == FighterState.Attacking ? 26f : 14f;
            weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, target, Time.deltaTime * speed);
        }

        private void UpdateBladeColor()
        {
            if (_bladeMatInstance == null) return;

            Color target = _baseBladeColor;
            if (fighter.Blade != null && fighter.Blade.IsBroken)
            {
                target = new Color(0.25f, 0.2f, 0.2f);
            }
            else if (fighter.Ki != null && fighter.Ki.SoulInfusionActive)
            {
                target = new Color(0.4f, 0.85f, 1f);
            }
            else if (fighter.IsParrying)
            {
                target = new Color(1f, 0.92f, 0.45f);
            }

            if (_bladeMatInstance.HasProperty("_BaseColor"))
                _bladeMatInstance.SetColor("_BaseColor", target);
            else if (_bladeMatInstance.HasProperty("_Color"))
                _bladeMatInstance.color = target;
        }
    }
}
