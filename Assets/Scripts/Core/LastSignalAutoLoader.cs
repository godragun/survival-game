using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Place this in a scene (or use menu LAST SIGNAL/Build Playable Island Scene).
    /// On Play, builds the prototype if a player is not already present.
    /// </summary>
    public class LastSignalAutoLoader : MonoBehaviour
    {
        [SerializeField] private bool buildOnPlay = true;

        private void Start()
        {
            if (!buildOnPlay)
            {
                return;
            }

            if (Object.FindAnyObjectByType<FirstPersonPlayerController>() != null)
            {
                return;
            }

            LastSignalIslandBuilder.BuildPlayableIsland(runtime: true);
        }
    }
}
