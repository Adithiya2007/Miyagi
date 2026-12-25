using System.Collections.Generic;
using UnityEngine;

namespace Miyagi.Combat
{
    /// <summary>
    /// Katana hitbox attached under WeaponPivot / RightHand/WeaponSocket.
    /// Ensures a kinematic Rigidbody exists and runs an OverlapBox sweep every frame
    /// while active so hits register reliably against CharacterControllers even when
    /// enabled mid-swing (never misses due to Unity trigger-enable timing).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HitboxWeapon : MonoBehaviour
    {
        [Header("Hit Forgiveness Padding")]
        [SerializeField] private Vector3 extraHalfExtents = new Vector3(0.28f, 0.45f, 0.22f);

        private SwordFighter _owner;
        private Collider _collider;
        private BoxCollider _boxCollider;
        private Rigidbody _rb;
        private bool _isActive;
        private readonly HashSet<SwordFighter> _hitThisSwing = new HashSet<SwordFighter>();

        public void Initialize(SwordFighter owner)
        {
            _owner = owner;
            _collider = GetComponent<Collider>();
            _boxCollider = _collider as BoxCollider;
            _collider.isTrigger = true;
            _collider.enabled = false;

            // Unity requires at least one Rigidbody for reliable trigger events with CharacterControllers.
            _rb = GetComponent<Rigidbody>();
            if (_rb == null)
            {
                _rb = gameObject.AddComponent<Rigidbody>();
            }
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        public void SetHitboxActive(bool active)
        {
            _isActive = active;
            if (_collider != null)
            {
                _collider.enabled = active;
            }

            if (active)
            {
                _hitThisSwing.Clear();
                CheckOverlapHits();
            }
        }

        private void Update()
        {
            if (_isActive)
            {
                CheckOverlapHits();
            }
        }

        private void CheckOverlapHits()
        {
            if (_owner == null || _owner.ActiveAttack == null || _collider == null) return;

            Collider[] hits;
            if (_boxCollider != null)
            {
                Vector3 center = transform.TransformPoint(_boxCollider.center);
                Vector3 lossy = transform.lossyScale;
                Vector3 halfExtents = new Vector3(
                    Mathf.Abs(_boxCollider.size.x * lossy.x) * 0.5f,
                    Mathf.Abs(_boxCollider.size.y * lossy.y) * 0.5f,
                    Mathf.Abs(_boxCollider.size.z * lossy.z) * 0.5f
                ) + extraHalfExtents;

                hits = Physics.OverlapBox(center, halfExtents, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            }
            else
            {
                Bounds b = _collider.bounds;
                hits = Physics.OverlapBox(b.center, b.extents + extraHalfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            }

            for (int i = 0; i < hits.Length; i++)
            {
                TryApplyHit(hits[i]);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isActive || other.isTrigger) return;
            TryApplyHit(other);
        }

        private void TryApplyHit(Collider other)
        {
            if (_owner == null || _owner.ActiveAttack == null || other == null) return;

            SwordFighter target = other.GetComponentInParent<SwordFighter>();
            if (target == null || target == _owner) return;
            if (_hitThisSwing.Contains(target)) return;

            _hitThisSwing.Add(target);
            Debug.Log($"[Miyagi Combat] {_owner.name} -> {target.name} ({_owner.ActiveAttack.attackId})");
            target.ReceiveHit(_owner, _owner.ActiveAttack);
        }
    }
}
