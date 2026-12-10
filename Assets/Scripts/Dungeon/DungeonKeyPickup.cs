using UnityEngine;

namespace Gamora.LastSignal
{
    public class DungeonKeyPickup : MonoBehaviour, IInteractable
    {
        private bool taken;
        private FirstPersonPlayerController cachedPlayer;
        private float nextSearchTime;

        public string InteractionPrompt => taken ? string.Empty : "Pick up Ancient Catacombs Key Set [E]";

        private void Update()
        {
            if (taken) return;
            transform.Rotate(0f, 48f * Time.deltaTime, 0f, Space.World);

            if (cachedPlayer == null && Time.unscaledTime >= nextSearchTime)
            {
                nextSearchTime = Time.unscaledTime + 0.6f;
                cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            }

            if (cachedPlayer != null && !cachedPlayer.IsDead &&
                Vector3.Distance(transform.position, cachedPlayer.transform.position + Vector3.up * 0.9f) <= 2.15f)
            {
                GrantKeyNow();
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => !taken && interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            GrantKeyNow();
        }

        private void GrantKeyNow()
        {
            if (taken) return;
            taken = true;
            DungeonLevelManager.EnsureInScene().GrantCatacombsKey();
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.4f, new Color(1f, 0.85f, 0.25f, 1f));
            Destroy(gameObject);
        }
    }
}
