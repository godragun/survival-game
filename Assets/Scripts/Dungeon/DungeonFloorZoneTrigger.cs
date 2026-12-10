using UnityEngine;

namespace Gamora.LastSignal
{
    public class DungeonFloorZoneTrigger : MonoBehaviour
    {
        [SerializeField] private int floorIndex = 1;

        public void Configure(int floor) => floorIndex = Mathf.Clamp(floor, 1, 5);

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<FirstPersonPlayerController>() == null) return;
            DungeonLevelManager.EnsureInScene().SetCurrentFloor(floorIndex);
        }
    }
}
