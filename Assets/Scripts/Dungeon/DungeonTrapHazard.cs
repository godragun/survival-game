using UnityEngine;

namespace Gamora.LastSignal
{
    public class DungeonTrapHazard : MonoBehaviour
    {
        [SerializeField] private float cycleSeconds = 3.2f;
        [SerializeField] private float trapDamage = 14f;

        private Renderer trapRenderer;
        private float damageCooldown;

        private void Awake()
        {
            trapRenderer = GetComponentInChildren<Renderer>();
        }

        private void Update()
        {
            if (damageCooldown > 0f) damageCooldown -= Time.deltaTime;
            float phase = Mathf.Repeat(Time.time, cycleSeconds) / cycleSeconds;
            bool active = phase > 0.55f && phase < 0.88f;
            if (trapRenderer != null)
            {
                Color c = active ? new Color(1f, 0.28f, 0.08f) : (phase > 0.35f ? new Color(0.85f, 0.52f, 0.14f) : new Color(0.24f, 0.22f, 0.22f));
                trapRenderer.material.color = c;
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (damageCooldown > 0f) return;
            float phase = Mathf.Repeat(Time.time, cycleSeconds) / cycleSeconds;
            if (phase <= 0.55f || phase >= 0.88f) return;

            PlayerHealth hp = other.GetComponentInParent<PlayerHealth>();
            if (hp == null || hp.IsDead) return;
            damageCooldown = 0.85f;
            ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position + Vector3.up * 0.4f, 0.8f);
            hp.TakeDamage(trapDamage, transform.position, "Burned by Ancient Hall Trap!");
        }
    }
}
