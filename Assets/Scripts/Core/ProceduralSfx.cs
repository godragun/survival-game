using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Offline procedural SFX synthesizer with pooled 3D spatial AudioSource voices & concurrency throttling
    /// so overlapping combat/world effects never spawn per-hit GameObjects or overload speakers.
    /// </summary>
    public static class ProceduralSfx
    {
        private const int PoolSize = 16;
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, float> LastPlayTimes = new Dictionary<string, float>();
        private static AudioSource[] sfxPool;
        private static int poolCursor;

        private static void EnsurePool()
        {
            if (sfxPool != null && sfxPool.Length == PoolSize && sfxPool[0] != null) return;

            GameObject poolRoot = new GameObject("ProceduralSfxPool");
            Object.DontDestroyOnLoad(poolRoot);
            sfxPool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                GameObject voice = new GameObject($"SFX_Voice_{i}");
                voice.transform.SetParent(poolRoot.transform, false);
                AudioSource src = voice.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0.85f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 2.4f;
                src.maxDistance = 52f;
                src.dopplerLevel = 0.1f;
                sfxPool[i] = src;
            }
            poolCursor = 0;
        }

        public static void PlayAtPoint(string id, Vector3 position, float volume = 0.7f)
        {
            AudioClip clip = GetClip(id);
            if (clip == null) return;

            // Cooldown throttle prevents loud double-trigger spikes when multi-hitting enemies/crates
            float now = Time.unscaledTime;
            if (LastPlayTimes.TryGetValue(id, out float prev) && now >= prev && (now - prev) < 0.045f)
            {
                return;
            }
            LastPlayTimes[id] = now;

            EnsurePool();
            AudioSource voice = sfxPool[poolCursor];
            poolCursor = (poolCursor + 1) % PoolSize;
            if (voice == null) return;

            voice.transform.position = position;
            voice.spatialBlend = position == Vector3.zero ? 0.0f : 0.82f;
            voice.pitch = Random.Range(0.95f, 1.05f);
            voice.volume = Mathf.Clamp01(volume * 0.85f);
            voice.clip = clip;
            voice.Play();
        }

        public static AudioClip GetClip(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            if (Cache.TryGetValue(id, out AudioClip cached) && cached != null)
            {
                return cached;
            }

            AudioClip clip = id switch
            {
                "crate_break" => BuildNoiseBurst("SFX_CrateBreak", 0.24f, 180f, 0.85f),
                "pickup" => BuildTone("SFX_Pickup", 0.22f, 587.33f, 880f),
                "generator_on" => BuildHumStart("SFX_GeneratorOn", 0.75f, 65f, 130f),
                "cable_connect" => BuildTone("SFX_CableConnect", 0.18f, 330f, 660f),
                "radio_beep" => BuildTone("SFX_RadioBeep", 0.14f, 960f, 960f),
                "victory" => BuildChord("SFX_Victory", 0.9f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }),
                "hazard" => BuildTone("SFX_Hazard", 0.35f, 240f, 110f),
                "sword_swing" => BuildNoiseBurst("SFX_SwordSwing", 0.14f, 420f, 0.55f),
                "wood_chop" => BuildNoiseBurst("SFX_WoodChop", 0.18f, 145f, 0.95f),
                "build" => BuildTone("SFX_Build", 0.28f, 260f, 520f),
                "minigame_tick" => BuildTone("SFX_MiniGameTick", 0.08f, 740f, 880f),
                "minigame_lock" => BuildChord("SFX_MiniGameLock", 0.36f, new[] { 587.33f, 880f, 1174.66f }),
                "minigame_fail" => BuildTone("SFX_MiniGameFail", 0.25f, 220f, 120f),
                "zombie_groan" => BuildHumStart("SFX_ZombieGroan", 0.45f, 92f, 68f),
                "zombie_hit" => BuildNoiseBurst("SFX_ZombieHit", 0.16f, 120f, 0.9f),
                "zombie_kill" => BuildNoiseBurst("SFX_ZombieKill", 0.34f, 88f, 1.0f),
                "player_hurt" => BuildTone("SFX_PlayerHurt", 0.24f, 190f, 85f),
                "heal" => BuildChord("SFX_Heal", 0.35f, new[] { 440f, 554.37f, 659.25f }),
                "coin" => BuildChord("SFX_Coin", 0.22f, new[] { 987.77f, 1318.51f }),
                "upgrade" => BuildChord("SFX_Upgrade", 0.45f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }),
                "anvil" => BuildTone("SFX_Anvil", 0.24f, 1180f, 760f),
                "splash" => BuildNoiseBurst("SFX_Splash", 0.30f, 340f, 0.72f),
                "gunshot" => BuildNoiseBurst("SFX_Gunshot", 0.22f, 95f, 1.0f),
                "reload" => BuildTone("SFX_Reload", 0.20f, 320f, 640f),
                "dragon_roar" => BuildHumStart("SFX_DragonRoar", 0.85f, 58f, 38f),
                "fire" => BuildNoiseBurst("SFX_FireRoast", 0.42f, 240f, 0.70f),
                "footstep" => BuildNoiseBurst("SFX_Footstep", 0.08f, 115f, 0.48f),
                _ => null
            };

            if (clip != null)
            {
                Cache[id] = clip;
            }

            return clip;
        }

        private static AudioClip BuildTone(string name, float duration, float freqStart, float freqEnd)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(freqStart, freqEnd, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.08f) * Mathf.PI * 0.5f) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildNoiseBurst(string name, float duration, float lowToneHz, float decay)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[samples];
            System.Random rng = new System.Random(1337);

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 1.8f) * decay;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thud = Mathf.Sin(2f * Mathf.PI * lowToneHz * (1f - t * 0.5f) * (i / (float)sampleRate));
                data[i] = (noise * 0.55f + thud * 0.45f) * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildHumStart(string name, float duration, float freqStart, float freqEnd)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(freqStart, freqEnd, Mathf.SmoothStep(0f, 1f, t));
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = Mathf.Clamp01(t * 5f) * (1f - t * 0.35f);
                float wave = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.25f;
                data[i] = wave * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildChord(string name, float duration, float[] freqs)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Clamp01(t * 12f) * Mathf.Pow(1f - t, 1.2f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * (i / (float)sampleRate));
                }

                data[i] = (sum / Mathf.Max(1, freqs.Length)) * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
