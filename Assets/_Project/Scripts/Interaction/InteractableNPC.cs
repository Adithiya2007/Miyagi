using System;
using Miyagi.Core;
using UnityEngine;

namespace Miyagi.Interaction
{
    /// <summary>
    /// World NPC interaction component for Master Genzan, Airi, Blacksmith, and wandering duelists.
    /// Wire OnInteracted in Inspector or via code (e.g., DuelManager / DojoSliceController).
    /// </summary>
    public class InteractableNPC : MonoBehaviour, IInteractable
    {
        [SerializeField] private string npcName = "Master Genzan";
        [SerializeField] private string actionLabel = "Talk";
        [SerializeField] private bool interactable = true;

        public event Action<InteractableNPC, GameObject> OnInteracted;

        public string NpcName => npcName;
        public string InteractionPrompt => $"[F] {actionLabel} — {npcName}";
        public bool CanInteract => interactable;

        public void SetInteractable(bool state, string newActionLabel = null)
        {
            interactable = state;
            if (!string.IsNullOrEmpty(newActionLabel))
            {
                actionLabel = newActionLabel;
            }
        }

        public void Interact(GameObject interactor)
        {
            if (!interactable) return;
            OnInteracted?.Invoke(this, interactor);
            GameEvents.RaiseSystemNotice($"{npcName} acknowledges Kaito.");
        }
    }
}
