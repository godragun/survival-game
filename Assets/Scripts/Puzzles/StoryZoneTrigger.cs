using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Lightweight reusable trigger helper that advances the ordered StoryChapter and displays
    /// atmospheric zone warnings when the player crosses key island landmarks (e.g., Lagoon Bridge,
    /// Infected Quarantine Ruins, or Radio Overlook).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class StoryZoneTrigger : MonoBehaviour
    {
        [SerializeField] private StoryChapter targetChapter = StoryChapter.Chapter2_CrossingAndQuarantine;
        [SerializeField, TextArea(2, 3)] private string zoneObjective =
            "Entered the Infected Quarantine Zone! Defeat or evade Zombies [Click], loot Crates, and reach the Generator.";
        [SerializeField] private string warningBanner = "";
        [SerializeField] private bool triggerOnce = true;

        private bool triggered;

        public void Configure(StoryChapter chapter, string objectiveText, string bannerText = "", bool once = true)
        {
            targetChapter = chapter;
            zoneObjective = objectiveText;
            warningBanner = bannerText;
            triggerOnce = once;

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggerOnce && triggered)
            {
                return;
            }

            if (other == null)
            {
                return;
            }

            if (!other.CompareTag("Player") && other.GetComponentInParent<FirstPersonPlayerController>() == null)
            {
                return;
            }

            triggered = true;
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            if (tracker != null)
            {
                tracker.NotifyEnteredZone(targetChapter, zoneObjective);
                if (!string.IsNullOrWhiteSpace(warningBanner))
                {
                    tracker.ShowTransientMessage(warningBanner, 3.6f);
                }
            }
        }
    }
}
