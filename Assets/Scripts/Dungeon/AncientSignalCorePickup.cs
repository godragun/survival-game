using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Chapter 5 crowning relic ("Ancient Signal Rod / Core — contains the frequency key for the Last Signal Lighthouse Radio").
    /// Protected by InventorySystem.IsQuestProtected & required to complete Chapter 6 Military Radio transmission.
    /// </summary>
    public class AncientSignalCorePickup : MonoBehaviour, IInteractable
    {
        private bool collected;

        public string InteractionPrompt => collected ? string.Empty : "Collect ANCIENT SIGNAL ROD — Last Signal Relic [E]";

        public static AncientSignalCorePickup SpawnAt(Vector3 worldPos)
        {
            GameObject root = new GameObject("Ancient_Signal_Core");
            root.transform.position = worldPos;

            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material goldMat = new Material(s);
            goldMat.color = new Color(1f, 0.82f, 0.18f);
            goldMat.SetFloat("_Metallic", 0.95f);
            goldMat.SetFloat("_Smoothness", 0.88f);
            if (goldMat.HasProperty("_EmissionColor"))
            {
                goldMat.EnableKeyword("_EMISSION");
                goldMat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.15f) * 1.4f);
            }

            Material crystalMat = new Material(s);
            crystalMat.color = new Color(0.22f, 0.92f, 1f);
            crystalMat.SetFloat("_Metallic", 0.35f);
            crystalMat.SetFloat("_Smoothness", 0.96f);
            if (crystalMat.HasProperty("_EmissionColor"))
            {
                crystalMat.EnableKeyword("_EMISSION");
                crystalMat.SetColor("_EmissionColor", new Color(0.18f, 0.85f, 1f) * 2.1f);
            }

            GameObject rodShaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rodShaft.name = "SignalRodShaft";
            rodShaft.transform.SetParent(root.transform, false);
            rodShaft.transform.localScale = new Vector3(0.085f, 0.56f, 0.085f);
            Collider rsc = rodShaft.GetComponent<Collider>(); if (rsc != null) DestroyImmediate(rsc);
            rodShaft.GetComponent<Renderer>().sharedMaterial = goldMat;

            GameObject guardRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            guardRing.name = "SignalRodCollar";
            guardRing.transform.SetParent(root.transform, false);
            guardRing.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            guardRing.transform.localScale = new Vector3(0.24f, 0.05f, 0.24f);
            Collider grc = guardRing.GetComponent<Collider>(); if (grc != null) DestroyImmediate(grc);
            guardRing.GetComponent<Renderer>().sharedMaterial = goldMat;

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "CoreCrystal";
            orb.transform.SetParent(root.transform, false);
            orb.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            orb.transform.localScale = Vector3.one * 0.34f;
            Collider oc = orb.GetComponent<Collider>(); if (oc != null) DestroyImmediate(oc);
            orb.GetComponent<Renderer>().sharedMaterial = crystalMat;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.name = "FiligreeHalo";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            ring.transform.localScale = new Vector3(0.56f, 0.07f, 0.56f);
            ring.transform.localRotation = Quaternion.Euler(28f, 20f, 15f);
            Collider rc = ring.GetComponent<Collider>(); if (rc != null) DestroyImmediate(rc);
            ring.GetComponent<Renderer>().sharedMaterial = goldMat;

            Light glow = root.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.45f, 0.92f, 1f);
            glow.range = 9.0f;
            glow.intensity = 3.8f;
            glow.shadows = LightShadows.None;

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.radius = 1.05f;
            return root.AddComponent<AncientSignalCorePickup>();
        }

        private void Update()
        {
            if (collected) return;
            transform.Rotate(0f, 52f * Time.deltaTime, 0f, Space.World);
        }

        public bool CanInteract(PlayerInteractor interactor) => !collected && interactor != null && interactor.Inventory != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            collected = true;
            interactor.Inventory.AddItem(ItemId.AncientSignalCore);

            ProceduralSfx.PlayAtPoint("victory", transform.position, 0.9f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position, new Color(0.35f, 0.94f, 1f, 1f));
            CampaignStoryManager.Instance?.NotifyAncientSignalCoreCollected();

            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "ANCIENT SIGNAL ROD (Last Signal Relic) ACQUIRED! Escape the Vault Portal [E] and return to the Military Radio!",
                4.8f);

            Destroy(gameObject);
        }
    }
}
