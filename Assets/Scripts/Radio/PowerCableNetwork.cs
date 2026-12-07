using System;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Tracks Power Cable nodes from the Generator to the Military Radio.
    /// When the Generator is running and every node is connected in order, power is restored.
    /// </summary>
    public class PowerCableNetwork : MonoBehaviour
    {
        [SerializeField] private GeneratorStation sourceGenerator;
        [SerializeField] private PowerCableNode[] nodes = Array.Empty<PowerCableNode>();
        [SerializeField] private Renderer[] finalCableRenderers = Array.Empty<Renderer>();
        [SerializeField] private bool requireSequentialOrder = true;
        [SerializeField] private bool requireRelayMiniGameOnFinalNode = true;
        [SerializeField] private int nextExpectedIndex;

        private MaterialPropertyBlock propertyBlock;
        private float finalCablePhase;

        public event Action OnPowerRestored;

        public bool HasPower { get; private set; }
        public bool IsSourcePowered { get; private set; }
        public int ConnectedCount => nextExpectedIndex;
        public int TotalNodes => nodes != null ? nodes.Length : 0;
        public int NextExpectedIndex => nextExpectedIndex;

        private void Awake()
        {
            if (sourceGenerator == null)
            {
                sourceGenerator = FindAnyObjectByType<GeneratorStation>();
            }

            IsSourcePowered = sourceGenerator == null || sourceGenerator.IsRunning;
            RebuildNodes();
            UpdateFinalCableVisual(false);
        }

        private void Update()
        {
            if (!HasPower || finalCableRenderers == null || finalCableRenderers.Length == 0)
            {
                return;
            }

            finalCablePhase += Time.deltaTime * 3.8f;
            UpdateFinalCableVisual(true);
        }

        public void BindGenerator(GeneratorStation generator, Renderer[] finalSegments)
        {
            sourceGenerator = generator;
            finalCableRenderers = finalSegments ?? Array.Empty<Renderer>();
            IsSourcePowered = sourceGenerator == null || sourceGenerator.IsRunning;
            UpdateFinalCableVisual(HasPower);
        }

        public void SetSourcePowered(bool powered)
        {
            IsSourcePowered = powered;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].RefreshVisual();
                }
            }
        }

        public void RebuildNodes()
        {
            if (nodes == null || nodes.Length == 0)
            {
                nodes = GetComponentsInChildren<PowerCableNode>(true);
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].Configure(this, i);
                    nodes[i].SetConnected(false);
                }
            }

            nextExpectedIndex = 0;
            HasPower = false;
        }

        public bool CanConnect(PowerCableNode node)
        {
            if (!IsSourcePowered || HasPower || node == null || node.IsConnected)
            {
                return false;
            }

            if (!requireSequentialOrder)
            {
                return true;
            }

            return node.NodeIndex == nextExpectedIndex;
        }

        public void TryConnect(PowerCableNode node)
        {
            if (!IsSourcePowered)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "Generator is offline! Insert a Fuse at the Generator first.", 2.8f);
                return;
            }

            if (!CanConnect(node))
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    $"Connect Power Cable Node #{nextExpectedIndex + 1} first (start from the Generator).", 2.5f);
                return;
            }

            bool isFinalRemaining = CountRemainingNodes() == 1;
            if (requireRelayMiniGameOnFinalNode && isFinalRemaining)
            {
                MiniGameOverlayController overlay = MiniGameOverlayController.EnsureOnCanvas(null);
                if (overlay != null)
                {
                    overlay.OpenRelayCircuit(
                        $"FINAL RELAY JUNCTION #{node.NodeIndex + 1} — VOLTAGE MATCH",
                        onCompleted: () => CompleteNodeConnection(node),
                        onCancelled: () =>
                        {
                            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                                "Final relay alignment cancelled. Interact [E] to finish restoring grid power.", 2.6f);
                        });
                    return;
                }
            }

            CompleteNodeConnection(node);
        }

        private int CountRemainingNodes()
        {
            if (nodes == null) return 0;
            int remaining = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && !nodes[i].IsConnected)
                {
                    remaining++;
                }
            }
            return remaining;
        }

        private void CompleteNodeConnection(PowerCableNode node)
        {
            if (node == null || node.IsConnected)
            {
                return;
            }

            node.SetConnected(true);
            ProceduralSfx.PlayAtPoint("cable_connect", node.transform.position, 0.7f);
            ProceduralVfxFactory.SpawnElectricArcBurst(node.transform.position + Vector3.up * 0.85f);
            nextExpectedIndex = node.NodeIndex + 1;

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            if (AreAllConnected())
            {
                HasPower = true;
                UpdateFinalCableVisual(true);
                OnPowerRestored?.Invoke();
                Debug.Log("[PowerCableNetwork] Power restored to Military Radio.");
                tracker?.NotifyPowerRestored();
            }
            else
            {
                tracker?.NotifyCableProgress(nextExpectedIndex, nodes.Length);
            }
        }

        private bool AreAllConnected()
        {
            if (nodes == null || nodes.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null || !nodes[i].IsConnected)
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateFinalCableVisual(bool powered)
        {
            if (finalCableRenderers == null || finalCableRenderers.Length == 0)
            {
                return;
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < finalCableRenderers.Length; i++)
            {
                Renderer r = finalCableRenderers[i];
                if (r == null) continue;

                float chase = powered ? 0.55f + 0.45f * Mathf.Sin(finalCablePhase - i * 0.75f) : 0f;
                Color c = powered
                    ? Color.Lerp(new Color(0.10f, 0.42f, 0.26f), new Color(0.22f, 1f, 0.52f), chase)
                    : new Color(0.18f, 0.18f, 0.2f);
                Color em = powered
                    ? new Color(0.15f, 0.95f, 0.42f) * (1.2f + chase * 1.4f)
                    : Color.black;

                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", c);
                propertyBlock.SetColor("_Color", c);
                propertyBlock.SetColor("_EmissionColor", em);
                r.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
