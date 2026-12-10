using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive Miner's Pickaxe placed at the Iron Ridge Mine Entrance.
    /// Picking it up doubles mining speed (2x hits per strike) and grants +1 Bonus Iron Ore per vein!
    /// </summary>
    public class MinerPickaxePickup : MonoBehaviour, IInteractable
    {
        private bool collected;
        private Transform visualRoot;
        private Vector3 startLocalPos;
        private float spinTimer;

        public string InteractionPrompt => collected
            ? string.Empty
            : "Take Miner's Pickaxe (Switch Sword/Pickaxe [X / 4 / Scroll]) [E]";

        private void Awake()
        {
            visualRoot = transform.Find("PickaxeVisual") ?? transform;
            startLocalPos = visualRoot.localPosition;
        }

        private void Update()
        {
            if (collected || visualRoot == null) return;
            spinTimer += Time.deltaTime;
            visualRoot.Rotate(0f, 38f * Time.deltaTime, 0f, Space.World);
            visualRoot.localPosition = startLocalPos + new Vector3(0f, Mathf.Sin(spinTimer * 2.4f) * 0.06f, 0f);
        }

        public bool CanInteract(PlayerInteractor interactor) => !collected && interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (collected || interactor == null) return;
            collected = true;

            SurvivalSwordController sword = interactor.GetComponentInChildren<SurvivalSwordController>(true);
            if (sword != null)
            {
                sword.UnlockPickaxe();
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.4f, new Color(1f, 0.82f, 0.25f, 0.95f));
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Equipped Miner's Pickaxe! Press [X], [4], or Mouse Wheel to switch Sword <-> Pickaxe!", 3.6f);

            gameObject.SetActive(false);
        }
    }
}
