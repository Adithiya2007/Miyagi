namespace Miyagi.Interaction
{
    /// <summary>
    /// Interface for anything Kaito can walk up to and interact with [F]
    /// (Master Genzan, Airi, training dummy, dojo doors, world swordsmen).
    /// </summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        bool CanInteract { get; }
        void Interact(UnityEngine.GameObject interactor);
    }
}
