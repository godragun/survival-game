using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Shared offline URP particle & trail factory.
    /// Produces soft radial-gradient sprites and transient particle bursts for combat hits,
    /// wood chopping, crate breaking, electrical cable sparks, and rescue flares.
    /// </summary>
    public static class ProceduralVfxFactory
    {
        private static Material cachedSoftMat;
        private static Material cachedAdditiveMat;
        private static Texture2D cachedSoftTex;

        public static Material GetSoftParticleMaterial()
        {
            if (cachedSoftMat != null)
            {
                return cachedSoftMat;
            }

            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            cachedSoftMat = new Material(pShader) { name = "LS_SharedSoftParticle" };
            if (cachedSoftMat.HasProperty("_Surface")) cachedSoftMat.SetFloat("_Surface", 1f);
            if (cachedSoftMat.HasProperty("_Blend")) cachedSoftMat.SetFloat("_Blend", 0f);
            if (cachedSoftMat.HasProperty("_ZWrite")) cachedSoftMat.SetFloat("_ZWrite", 0f);

            Texture2D tex = GetSoftCircleTexture();
            if (cachedSoftMat.HasProperty("_BaseMap")) cachedSoftMat.SetTexture("_BaseMap", tex);
            if (cachedSoftMat.HasProperty("_MainTex")) cachedSoftMat.SetTexture("_MainTex", tex);
            return cachedSoftMat;
        }

        public static Material GetAdditiveGlowMaterial()
        {
            if (cachedAdditiveMat != null)
            {
                return cachedAdditiveMat;
            }

            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            cachedAdditiveMat = new Material(pShader) { name = "LS_SharedAdditiveGlow" };
            if (cachedAdditiveMat.HasProperty("_Surface")) cachedAdditiveMat.SetFloat("_Surface", 1f);
            if (cachedAdditiveMat.HasProperty("_Blend")) cachedAdditiveMat.SetFloat("_Blend", 2f); // Additive
            if (cachedAdditiveMat.HasProperty("_SrcBlend")) cachedAdditiveMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (cachedAdditiveMat.HasProperty("_DstBlend")) cachedAdditiveMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (cachedAdditiveMat.HasProperty("_ZWrite")) cachedAdditiveMat.SetFloat("_ZWrite", 0f);

            Texture2D tex = GetSoftCircleTexture();
            if (cachedAdditiveMat.HasProperty("_BaseMap")) cachedAdditiveMat.SetTexture("_BaseMap", tex);
            if (cachedAdditiveMat.HasProperty("_MainTex")) cachedAdditiveMat.SetTexture("_MainTex", tex);
            return cachedAdditiveMat;
        }

        public static Texture2D GetSoftCircleTexture()
        {
            if (cachedSoftTex != null)
            {
                return cachedSoftTex;
            }

            const int size = 32;
            cachedSoftTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            cachedSoftTex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - d, 2.2f);
                    cachedSoftTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            cachedSoftTex.Apply(false, true);
            return cachedSoftTex;
        }

        public static void SpawnFinalSignalSpiral(Vector3 origin)
        {
            SpawnBurst(
                "VFX_FinalSignalSpiral",
                origin,
                new Color(0.25f, 0.96f, 1f, 0.95f),
                new Color(1f, 0.85f, 0.30f, 0.90f),
                count: 18,
                minSpeed: 3.5f,
                maxSpeed: 8.5f,
                minSize: 0.16f,
                maxSize: 0.42f,
                lifetime: 1.45f,
                gravity: -2.4f,
                radius: 0.65f,
                additive: true);
        }

        public static void SpawnChopperRotorWash(Vector3 groundPos)
        {
            SpawnShockwaveRing(
                "VFX_ChopperRotorWash",
                groundPos,
                new Color(0.86f, 0.82f, 0.72f, 0.55f),
                new Color(0.65f, 0.65f, 0.65f, 0.12f),
                speed: 9.5f,
                size: 0.68f);
        }

        public static void SpawnBloodSpray(Vector3 worldPos)
        {
            SpawnBurst(
                "VFX_BloodSpray",
                worldPos,
                new Color(0.58f, 0.06f, 0.06f, 0.88f),
                new Color(0.24f, 0.03f, 0.03f, 0.72f),
                count: 18,
                minSpeed: 1.5f,
                maxSpeed: 3.6f,
                minSize: 0.09f,
                maxSize: 0.24f,
                lifetime: 0.40f,
                gravity: 0.78f,
                radius: 0.22f);
        }

        public static void SpawnArterialDeathSpray(Vector3 worldPos, Vector3 awayDir)
        {
            // Wide directional crimson mist + droplet burst on fatal strikes
            SpawnBurst(
                "VFX_BloodFinisherMist",
                worldPos + awayDir.normalized * 0.12f,
                new Color(0.66f, 0.05f, 0.05f, 0.92f),
                new Color(0.22f, 0.02f, 0.02f, 0.78f),
                count: 34,
                minSpeed: 2.2f,
                maxSpeed: 5.6f,
                minSize: 0.11f,
                maxSize: 0.34f,
                lifetime: 0.56f,
                gravity: 0.85f,
                radius: 0.28f);
        }

        public static void SpawnShockwaveRing(string name, Vector3 worldPos, Color colorA, Color colorB, float speed = 4.6f, float size = 0.36f)
        {
            SpawnBurst(
                name,
                worldPos,
                colorA,
                colorB,
                count: 28,
                minSpeed: speed * 0.7f,
                maxSpeed: speed * 1.15f,
                minSize: size * 0.65f,
                maxSize: size,
                lifetime: 0.55f,
                gravity: 0.15f,
                radius: 0.45f);
        }

        public static TrailRenderer AttachBoatWakeTrail(Transform boatRoot, Vector3 sternLocalPos)
        {
            if (boatRoot == null) return null;
            Transform existing = boatRoot.Find("BoatWakeTrail");
            if (existing != null) return existing.GetComponent<TrailRenderer>();

            GameObject go = new GameObject("BoatWakeTrail");
            go.transform.SetParent(boatRoot, false);
            go.transform.localPosition = sternLocalPos;

            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.time = 1.65f;
            tr.minVertexDistance = 0.25f;
            tr.startWidth = 1.05f;
            tr.endWidth = 2.15f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.sharedMaterial = GetSoftParticleMaterial();

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.86f, 0.96f, 1f), 0f), new GradientColorKey(new Color(0.64f, 0.86f, 0.96f), 1f) },
                new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(0.22f, 0.45f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = grad;
            return tr;
        }

        public static void SpawnWoodDustBurst(Vector3 worldPos)
        {
            SpawnBurst(
                "VFX_WoodDust",
                worldPos,
                new Color(0.76f, 0.56f, 0.34f, 0.75f),
                new Color(0.48f, 0.34f, 0.20f, 0.55f),
                count: 14,
                minSpeed: 1.0f,
                maxSpeed: 2.8f,
                minSize: 0.14f,
                maxSize: 0.32f,
                lifetime: 0.55f,
                gravity: 0.35f,
                radius: 0.32f);
        }

        public static void SpawnElectricArcBurst(Vector3 worldPos)
        {
            SpawnBurst(
                "VFX_ElectricSparks",
                worldPos,
                new Color(0.35f, 1f, 0.92f, 0.98f),
                new Color(0.18f, 0.96f, 0.45f, 0.92f),
                count: 26,
                minSpeed: 2.2f,
                maxSpeed: 5.8f,
                minSize: 0.045f,
                maxSize: 0.13f,
                lifetime: 0.46f,
                gravity: 0.28f,
                radius: 0.20f,
                additive: true);
        }

        public static void SpawnSwordImpactBurst(Vector3 worldPos)
        {
            SpawnBurst(
                "VFX_SwordImpact",
                worldPos,
                new Color(1f, 0.92f, 0.65f, 0.95f),
                new Color(0.85f, 0.88f, 0.95f, 0.85f),
                count: 14,
                minSpeed: 1.8f,
                maxSpeed: 4.6f,
                minSize: 0.045f,
                maxSize: 0.11f,
                lifetime: 0.32f,
                gravity: 0.45f,
                radius: 0.14f,
                additive: true);
        }

        public static void SpawnSlashArc(
            Vector3 eyePos,
            Vector3 camForward,
            Vector3 camRight,
            Vector3 camUp,
            float rollDegrees,
            Color colorA,
            Color colorB,
            float radius = 1.15f,
            float arcDegrees = 112f,
            bool isThrust = false)
        {
            GameObject go = new GameObject("VFX_SlashArc");
            Vector3 center = eyePos + camForward.normalized * (isThrust ? 1.55f : 1.05f) - camUp * 0.12f;
            go.transform.position = center;

            Quaternion basis = Quaternion.LookRotation(camForward.normalized, camUp.normalized) * Quaternion.Euler(0f, 0f, rollDegrees);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = GetAdditiveGlowMaterial();
            lr.numCapVertices = 4;

            AnimationCurve widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.01f),
                new Keyframe(0.5f, isThrust ? 0.16f : 0.22f),
                new Keyframe(1f, 0.01f));
            lr.widthCurve = widthCurve;

            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(colorA, 0f), new GradientColorKey(Color.white, 0.5f), new GradientColorKey(colorB, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.25f), new GradientAlphaKey(0.95f, 0.75f), new GradientAlphaKey(0f, 1f) });
            lr.colorGradient = g;

            const int segments = 16;
            lr.positionCount = segments;
            if (isThrust)
            {
                for (int i = 0; i < segments; i++)
                {
                    float t = i / (float)(segments - 1);
                    float ang = t * Mathf.PI * 2f;
                    Vector3 offset = basis * new Vector3(Mathf.Cos(ang) * (radius * 0.38f), Mathf.Sin(ang) * (radius * 0.38f), (0.5f - Mathf.Abs(t - 0.5f)) * 0.45f);
                    lr.SetPosition(i, center + offset);
                }
            }
            else
            {
                float halfRad = arcDegrees * 0.5f * Mathf.Deg2Rad;
                for (int i = 0; i < segments; i++)
                {
                    float t = (i / (float)(segments - 1)) * 2f - 1f;
                    float ang = t * halfRad;
                    Vector3 offset = basis * new Vector3(Mathf.Sin(ang) * radius, -Mathf.Cos(ang) * 0.14f, (Mathf.Cos(ang) - 0.65f) * (radius * 0.52f));
                    lr.SetPosition(i, center + offset);
                }
            }

            SlashArcFade fade = go.AddComponent<SlashArcFade>();
            fade.Init(lr, camForward.normalized, isThrust ? 1.8f : 1.1f);
        }

        private sealed class SlashArcFade : MonoBehaviour
        {
            private LineRenderer line;
            private Vector3 driftDir;
            private float driftSpeed;
            private float life = 0.20f;
            private float elapsed;

            public void Init(LineRenderer lr, Vector3 fwd, float speed)
            {
                line = lr;
                driftDir = fwd;
                driftSpeed = speed;
            }

            private void Update()
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / life);
                if (line != null)
                {
                    Vector3 step = driftDir * (driftSpeed * Time.deltaTime);
                    for (int i = 0; i < line.positionCount; i++)
                    {
                        line.SetPosition(i, line.GetPosition(i) + step);
                    }
                    line.widthMultiplier = Mathf.Lerp(1.05f, 0.05f, t);
                }
                if (t >= 1f) Destroy(gameObject);
            }
        }

        public static void SpawnWaterSplash(Vector3 worldPos, float scale = 1f)
        {
            float s = Mathf.Clamp(scale, 0.4f, 2.2f);
            SpawnBurst(
                "VFX_WaterSplash",
                worldPos + Vector3.up * 0.06f,
                new Color(0.86f, 0.97f, 1f, 0.85f),
                new Color(0.55f, 0.84f, 0.96f, 0.55f),
                count: Mathf.RoundToInt(14 * s),
                minSpeed: 1.4f * s,
                maxSpeed: 3.8f * s,
                minSize: 0.08f * s,
                maxSize: 0.22f * s,
                lifetime: 0.48f,
                gravity: 1.1f,
                radius: 0.28f * s);
        }

        public static void SpawnFootstepDust(Vector3 worldPos, bool heavy = false)
        {
            SpawnBurst(
                "VFX_FootstepDust",
                worldPos + Vector3.up * 0.05f,
                new Color(0.82f, 0.75f, 0.60f, heavy ? 0.52f : 0.34f),
                new Color(0.66f, 0.60f, 0.48f, 0.15f),
                count: heavy ? 10 : 5,
                minSpeed: 0.45f,
                maxSpeed: heavy ? 1.8f : 1.0f,
                minSize: heavy ? 0.12f : 0.08f,
                maxSize: heavy ? 0.28f : 0.17f,
                lifetime: heavy ? 0.46f : 0.32f,
                gravity: 0.15f,
                radius: heavy ? 0.26f : 0.14f);
        }

        public static void SpawnHealingPulse(Vector3 worldPos)
        {
            SpawnBurst(
                "VFX_HealPulse",
                worldPos + Vector3.up * 0.9f,
                new Color(0.32f, 1f, 0.62f, 0.92f),
                new Color(0.95f, 1f, 0.52f, 0.75f),
                count: 20,
                minSpeed: 0.9f,
                maxSpeed: 2.5f,
                minSize: 0.06f,
                maxSize: 0.16f,
                lifetime: 0.72f,
                gravity: -0.38f,
                radius: 0.42f,
                additive: true);
        }

        public static void SpawnPickupSparkle(Vector3 worldPos, Color accent)
        {
            SpawnBurst(
                "VFX_PickupSparkle",
                worldPos + Vector3.up * 0.15f,
                Color.Lerp(accent, Color.white, 0.35f),
                accent,
                count: 16,
                minSpeed: 1.1f,
                maxSpeed: 2.9f,
                minSize: 0.05f,
                maxSize: 0.14f,
                lifetime: 0.55f,
                gravity: -0.25f,
                radius: 0.22f,
                additive: true);
        }

        public static void SpawnFireIgnitionFlash(Vector3 worldPos, float scale = 1f)
        {
            SpawnBurst(
                "VFX_FireIgnite",
                worldPos + Vector3.up * 0.25f,
                new Color(1f, 0.90f, 0.40f, 0.95f),
                new Color(1f, 0.38f, 0.08f, 0.85f),
                count: 24,
                minSpeed: 1.5f * scale,
                maxSpeed: 4.2f * scale,
                minSize: 0.12f * scale,
                maxSize: 0.32f * scale,
                lifetime: 0.65f,
                gravity: -0.45f,
                radius: 0.3f * scale,
                additive: true);
        }

        public static void SpawnMiningSparks(Vector3 worldPos, Color oreColor)
        {
            SpawnBurst(
                "VFX_MiningSparks",
                worldPos,
                Color.Lerp(oreColor, new Color(1f, 0.88f, 0.35f, 1f), 0.55f),
                oreColor,
                count: 26,
                minSpeed: 2.4f,
                maxSpeed: 6.4f,
                minSize: 0.045f,
                maxSize: 0.13f,
                lifetime: 0.48f,
                gravity: 0.85f,
                radius: 0.18f,
                additive: true);
            SpawnBurst(
                "VFX_RockChips",
                worldPos,
                new Color(0.55f, 0.52f, 0.48f, 0.90f),
                new Color(0.32f, 0.30f, 0.28f, 0.72f),
                count: 14,
                minSpeed: 1.2f,
                maxSpeed: 3.4f,
                minSize: 0.07f,
                maxSize: 0.18f,
                lifetime: 0.42f,
                gravity: 1.15f,
                radius: 0.22f);
        }

        public static void SpawnHorseGallopDust(Vector3 worldPos, bool isJump = false)
        {
            SpawnBurst(
                "VFX_HorseDust",
                worldPos + Vector3.up * 0.08f,
                new Color(0.84f, 0.76f, 0.60f, isJump ? 0.65f : 0.42f),
                new Color(0.62f, 0.55f, 0.44f, 0.14f),
                count: isJump ? 18 : 8,
                minSpeed: isJump ? 1.1f : 0.6f,
                maxSpeed: isJump ? 3.2f : 1.6f,
                minSize: isJump ? 0.16f : 0.10f,
                maxSize: isJump ? 0.36f : 0.22f,
                lifetime: isJump ? 0.55f : 0.38f,
                gravity: 0.18f,
                radius: isJump ? 0.45f : 0.28f);
        }

        public static void SpawnTigerRoarShockwave(Vector3 worldPos)
        {
            SpawnShockwaveRing(
                "VFX_TigerRoar",
                worldPos + Vector3.up * 0.85f,
                new Color(1f, 0.45f, 0.14f, 0.95f),
                new Color(0.95f, 0.14f, 0.08f, 0.85f),
                speed: 4.8f,
                size: 0.28f);
        }

        public static TrailRenderer AttachBladeTrail(Transform parent, Vector3 tipLocalPos)
        {
            if (parent == null) return null;

            Transform existing = parent.Find("SwordSlashTrail");
            if (existing != null)
            {
                return existing.GetComponent<TrailRenderer>();
            }

            GameObject go = new GameObject("SwordSlashTrail");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = tipLocalPos;

            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.17f;
            tr.minVertexDistance = 0.015f;
            tr.startWidth = 0.115f;
            tr.endWidth = 0.0f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.sharedMaterial = GetAdditiveGlowMaterial();

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.82f, 0.95f, 1f), 0f),
                    new GradientColorKey(new Color(0.55f, 0.78f, 0.95f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.75f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            tr.colorGradient = grad;
            return tr;
        }

        public static void SpawnBurst(
            string name,
            Vector3 worldPos,
            Color colorA,
            Color colorB,
            int count,
            float minSpeed,
            float maxSpeed,
            float minSize,
            float maxSize,
            float lifetime,
            float gravity,
            float radius,
            bool additive = false)
        {
            GameObject fx = new GameObject(name);
            fx.transform.position = worldPos;

            ParticleSystem ps = fx.AddComponent<ParticleSystem>();
            // Configure while stopped to avoid "duration while playing" console spam
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = lifetime;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime * 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.gravityModifier = gravity;
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 4, 48)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(colorA, 0f), new GradientColorKey(colorB, 1f) },
                new[] { new GradientAlphaKey(colorA.a, 0f), new GradientAlphaKey(colorA.a * 0.55f, 0.45f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = g;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.9f, 1f, 0.08f));

            ParticleSystemRenderer pr = fx.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pr.sharedMaterial = additive ? GetAdditiveGlowMaterial() : GetSoftParticleMaterial();

            ps.Play();
            Object.Destroy(fx, lifetime + 0.6f);
        }

        public static void SpawnRifleImpactBurst(Vector3 worldPos, bool metallic)
        {
            SpawnBurst(
                "VFX_RifleImpact",
                worldPos,
                metallic ? new Color(1f, 0.85f, 0.35f, 1f) : new Color(0.82f, 0.74f, 0.60f, 0.85f),
                metallic ? new Color(1f, 0.42f, 0.12f, 0.8f) : new Color(0.45f, 0.40f, 0.35f, 0.25f),
                count: metallic ? 14 : 10,
                minSpeed: 1.8f,
                maxSpeed: metallic ? 6.2f : 3.8f,
                minSize: 0.04f,
                maxSize: 0.14f,
                lifetime: 0.35f,
                gravity: 1.2f,
                radius: 0.12f,
                additive: metallic);
        }

        public static void SpawnDungeonAmbientEmbers(Vector3 worldPos)
        {
            SpawnBurst(
                "VFX_DungeonEmbers",
                worldPos,
                new Color(1f, 0.64f, 0.18f, 0.9f),
                new Color(1f, 0.28f, 0.08f, 0.35f),
                count: 6,
                minSpeed: 0.3f,
                maxSpeed: 1.2f,
                minSize: 0.05f,
                maxSize: 0.12f,
                lifetime: 1.15f,
                gravity: -0.35f,
                radius: 0.65f,
                additive: true);
        }

        public static void SpawnShotgunMuzzleBlast(Vector3 worldPos, Vector3 forwardDir)
        {
            SpawnFireIgnitionFlash(worldPos, 0.85f);
            SpawnBurst(
                "VFX_ShotgunBlast",
                worldPos + forwardDir * 0.18f,
                new Color(1f, 0.84f, 0.34f, 1f),
                new Color(0.55f, 0.50f, 0.45f, 0.35f),
                count: 16,
                minSpeed: 3.5f,
                maxSpeed: 11f,
                minSize: 0.08f,
                maxSize: 0.24f,
                lifetime: 0.28f,
                gravity: -0.1f,
                radius: 0.14f,
                additive: true);
        }

        public static void SpawnDragonFireballExplosion(Vector3 worldPos, Color coreColor)
        {
            SpawnFireIgnitionFlash(worldPos, 2.2f);
            SpawnShockwaveRing("VFX_DragonImpactRing", worldPos, coreColor, new Color(0.28f, 0.16f, 0.12f, 0.65f), speed: 9.5f, size: 0.65f);
            SpawnBurst(
                "VFX_DragonFireball",
                worldPos,
                coreColor,
                new Color(0.20f, 0.16f, 0.16f, 0.4f),
                count: 24,
                minSpeed: 2.5f,
                maxSpeed: 9.5f,
                minSize: 0.28f,
                maxSize: 0.85f,
                lifetime: 0.85f,
                gravity: -0.3f,
                radius: 0.55f,
                additive: true);
        }

        public static void SpawnDragonPhaseAura(Vector3 worldPos, Color auraColor)
        {
            SpawnShockwaveRing("VFX_DragonPhasePulse", worldPos + Vector3.up * 0.4f, auraColor, Color.white, speed: 12f, size: 0.8f);
            SpawnBurst(
                "VFX_DragonPhaseEmbers",
                worldPos + Vector3.up * 1.6f,
                auraColor,
                new Color(1f, 0.82f, 0.28f, 0.85f),
                count: 28,
                minSpeed: 2.2f,
                maxSpeed: 7.5f,
                minSize: 0.12f,
                maxSize: 0.35f,
                lifetime: 1.25f,
                gravity: -1.4f,
                radius: 1.8f,
                additive: true);
        }

        public static void SpawnBobberRippleRing(Vector3 waterPos)
        {
            SpawnShockwaveRing(
                "VFX_BobberRipple",
                new Vector3(waterPos.x, 0.04f, waterPos.z),
                new Color(0.75f, 0.96f, 1f, 0.72f),
                new Color(0.35f, 0.82f, 1f, 0.15f),
                speed: 2.4f,
                size: 0.18f);
        }
    }
}
