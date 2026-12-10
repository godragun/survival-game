using UnityEngine;

namespace Gamora.LastSignal
{
    public class BoatBoardTrigger : MonoBehaviour, IInteractable
    {
        private IslandBoatController boat;

        public void Bind(IslandBoatController owner)
        {
            boat = owner;
        }

        public string InteractionPrompt => boat != null ? boat.InteractionPrompt : "Board Boat [E]";

        public bool CanInteract(PlayerInteractor interactor)
        {
            return boat != null && boat.CanInteract(interactor);
        }

        public void Interact(PlayerInteractor interactor)
        {
            boat?.Interact(interactor);
        }
    }
}
