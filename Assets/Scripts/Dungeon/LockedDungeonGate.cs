using UnityEngine;

namespace Gamora.LastSignal
{
    public class LockedDungeonGate : MonoBehaviour, IInteractable
    {
        private bool unlocked;
        private FirstPersonPlayerController cachedPlayer;
        private float nextSearchTime;

        public string InteractionPrompt
        {
            get
            {
                if (unlocked) return string.Empty;
                bool hasKey = DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.HasCatacombsKey;
                return hasKey
                    ? "Unlock Catacombs Iron Gate [E]"
                    : "Locked Gate — Grab the Glowing Gold Key Pedestal right behind you on Floor 2!";
            }
        }

        private void Update()
        {
            if (unlocked) return;
            bool hasKey = DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.HasCatacombsKey;
            if (!hasKey) return;

            if (cachedPlayer == null && Time.unscaledTime >= nextSearchTime)
            {
                nextSearchTime = Time.unscaledTime + 0.6f;
                cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            }

            if (cachedPlayer != null && !cachedPlayer.IsDead &&
                Vector3.Distance(transform.position, cachedPlayer.transform.position + Vector3.up * 0.9f) <= 3.1f)
            {
                OpenGate();
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => !unlocked && interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            bool hasKey = DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.HasCatacombsKey;
            if (!hasKey)
            {
                ProceduralSfx.PlayAtPoint("minigame_fail", transform.position, 0.55f);
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "Gate is locked! Grab the glowing Gold Catacombs Key Set on the Floor 2 pedestal nearby!", 3.2f);
                return;
            }

            OpenGate();
        }

        private void OpenGate()
        {
            if (unlocked) return;
            unlocked = true;
            ProceduralSfx.PlayAtPoint("build", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.2f, new Color(0.45f, 0.95f, 1f, 0.95f));
            transform.Rotate(0f, 88f, 0f, Space.Self);
            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) if (cols[i] != null) cols[i].enabled = false;
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Unlocked Floor 2 Catacombs Gate — Descend to Floor 3 & the Ancient Dragon Chamber!", 3.2f);
        }
    }
}
