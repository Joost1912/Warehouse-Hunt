using WarehouseHunt.Player;

namespace WarehouseHunt.Interaction
{
    /// <summary>Anything the player can look at and use (boxes, doors, terminals, items – later phases).</summary>
    public interface IInteractable
    {
        string GetPrompt();
        void Interact(FirstPersonController player);
    }
}
