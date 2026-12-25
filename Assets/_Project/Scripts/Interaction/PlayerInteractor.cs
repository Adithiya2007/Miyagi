using Miyagi.Core;
using UnityEngine;

namespace Miyagi.Interaction
{
    /// <summary>
    /// Detects the closest IInteractable within reach of Kaito and triggers it with [F].
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 2.8f;
        [SerializeField] private LayerMask interactLayer = ~0;

        private IInteractable _currentTarget;
        private bool _interactionEnabled = true;

        public IInteractable CurrentTarget => _currentTarget;
        public string CurrentPrompt => _interactionEnabled && _currentTarget != null ? _currentTarget.InteractionPrompt : string.Empty;

        public void SetInteractionEnabled(bool enabled)
        {
            _interactionEnabled = enabled;
            if (!enabled) _currentTarget = null;
        }

        private void Update()
        {
            if (!_interactionEnabled) return;

            FindClosestInteractable();

            if (_currentTarget != null && MiyagiInput.InteractPressed())
            {
                _currentTarget.Interact(gameObject);
            }
        }

        private void FindClosestInteractable()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.9f, interactRadius, interactLayer, QueryTriggerInteraction.Collide);
            float bestDistSq = float.MaxValue;
            IInteractable best = null;

            for (int i = 0; i < hits.Length; i++)
            {
                IInteractable candidate = hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract) continue;

                float distSq = (hits[i].transform.position - transform.position).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = candidate;
                }
            }

            _currentTarget = best;
        }
    }
}
