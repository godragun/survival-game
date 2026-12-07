using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// If the scene was opened without the editor builder, creates a playable island at runtime.
    /// Attach to an empty GameObject named Bootstrap, or rely on LastSignalAutoLoader.
    /// </summary>
    public class RuntimeBootstrap : MonoBehaviour
    {
        [SerializeField] private bool buildIfSceneEmpty = true;

        private void Awake()
        {
            if (!buildIfSceneEmpty)
            {
                return;
            }

            if (FindAnyObjectByType<FirstPersonPlayerController>() != null)
            {
                return;
            }

            LastSignalIslandBuilder.BuildPlayableIsland(runtime: true);
            Destroy(gameObject);
        }
    }
}
