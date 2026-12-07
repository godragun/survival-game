using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Marks scene objects that represent mandatory official Fab assets.
    /// Useful for judges / debugging to prove meaningful incorporation.
    /// </summary>
    public class OfficialAssetTag : MonoBehaviour
    {
        public enum OfficialAssetType
        {
            WoodenCrate = 0,
            PowerCable = 1,
            Bridge = 2,
            MilitaryRadio = 3
        }

        [SerializeField] private OfficialAssetType assetType;
        [SerializeField] private string usageNotes = "Gameplay-critical official asset.";

        public OfficialAssetType AssetType => assetType;
        public string UsageNotes => usageNotes;

        public void Configure(OfficialAssetType type, string notes)
        {
            assetType = type;
            usageNotes = notes;
        }
    }
}
