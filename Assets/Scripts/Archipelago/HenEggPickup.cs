using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Fresh collectible Hen Egg spawned on Wilds Island for Chapter 4 survival food & trading.
    /// </summary>
    public class HenEggPickup : MonoBehaviour, IInteractable
    {
        private bool collected;

        public string InteractionPrompt => collected ? string.Empty : "Pick up Fresh Egg [E] (+18 HP)";

        public static HenEggPickup SpawnAt(Vector3 worldPos)
        {
            GameObject go = new GameObject("Wild_HenEgg_Pickup");
            go.transform.position = worldPos + Vector3.up * 0.14f;
            GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "EggMesh";
            shell.transform.SetParent(go.transform, false);
            shell.transform.localScale = new Vector3(0.24f, 0.30f, 0.24f);
            Collider c = shell.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            Renderer r = shell.GetComponent<Renderer>();
            if (r != null)
            {
                r.material.color = new Color(0.96f, 0.91f, 0.78f);
                if (r.material.HasProperty("_Smoothness")) r.material.SetFloat("_Smoothness", 0.55f);
            }

            SphereCollider col = go.AddComponent<SphereCollider>();
            col.radius = 0.45f;
            return go.AddComponent<HenEggPickup>();
        }

        private void Update()
        {
            if (collected) return;
            transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
        }

        public bool CanInteract(PlayerInteractor interactor) => !collected && interactor != null && interactor.Inventory != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            collected = true;
            interactor.Inventory.AddItemAmount(ItemId.Egg, 1);
            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.6f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position, new Color(1f, 0.95f, 0.7f, 0.95f));
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Collected Fresh Egg! Press [K] to eat (+18 HP) or sell to Merchant Nolant.", 2.6f);
            Destroy(gameObject);
        }
    }
}
