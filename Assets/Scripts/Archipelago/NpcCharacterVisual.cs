using UnityEngine;

namespace Gamora.LastSignal
{
    public enum NpcRoleStyle
    {
        HarborCaptain = 0,
        MerchantTrader = 1,
        FisherOldSalt = 2,
        ForgeMaster = 3
    }

    /// <summary>
    /// Grounded survivor/trader/craftsman NPC visual with overhead marker crystal
    /// and gentle look-toward-player idle animation. Swaps cleanly if an Asset Store NPC
    /// prefab is bound on NpcCharacterVisual.
    /// </summary>
    public class NpcCharacterVisual : MonoBehaviour
    {
        [SerializeField] private NpcRoleStyle roleStyle = NpcRoleStyle.HarborCaptain;
        [SerializeField] private GameObject customNpcPrefab;

        private Transform visualRoot;
        private Transform headTf;
        private Transform markerCrystal;
        private Light markerLight;
        private MaterialPropertyBlock markerPb;
        private float seed;

        public void Configure(NpcRoleStyle style, GameObject optionalPrefab = null)
        {
            roleStyle = style;
            customNpcPrefab = optionalPrefab;
            BuildIfNeeded();
        }

        private void Awake()
        {
            seed = Random.Range(0f, 50f);
            BuildIfNeeded();
        }

        private void Start()
        {
            if (visualRoot != null)
            {
                Animator anim = visualRoot.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.applyRootMotion = false;
                    int idleHash = Animator.StringToHash("metarig|Idle");
                    if (anim.HasState(0, idleHash))
                    {
                        anim.Play(idleHash, 0, Random.value);
                    }
                }
            }
        }

        private FirstPersonPlayerController cachedPlayer;
        private float nextPlayerLookupTime;

        private void Update()
        {
            if (cachedPlayer == null && Time.unscaledTime >= nextPlayerLookupTime)
            {
                nextPlayerLookupTime = Time.unscaledTime + 1.0f;
                cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            }

            FirstPersonPlayerController player = cachedPlayer;
            if (visualRoot != null && player != null)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                float sq = toPlayer.sqrMagnitude;
                if (sq > 0.25f && sq < 14f * 14f)
                {
                    Quaternion look = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 3.2f);
                }
            }

            if (headTf != null)
            {
                float nod = Mathf.Sin(Time.time * 1.9f + seed) * 2.5f;
                headTf.localRotation = Quaternion.Euler(nod, Mathf.Sin(Time.time * 0.8f + seed) * 6f, 0f);
            }

            if (markerCrystal != null)
            {
                markerCrystal.Rotate(0f, 58f * Time.deltaTime, 0f, Space.World);
                markerCrystal.localPosition = new Vector3(0f, 2.22f + Mathf.Sin(Time.time * 2.8f + seed) * 0.08f, 0f);
            }
        }

        public void SetMarkerColor(Color color)
        {
            if (markerLight != null)
            {
                markerLight.color = color;
            }

            if (markerCrystal != null)
            {
                Renderer r = markerCrystal.GetComponent<Renderer>();
                if (r != null)
                {
                    if (markerPb == null) markerPb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(markerPb);
                    markerPb.SetColor("_BaseColor", color);
                    markerPb.SetColor("_Color", color);
                    markerPb.SetColor("_EmissionColor", color * 2.1f);
                    r.SetPropertyBlock(markerPb);
                }
            }
        }

        private void BuildIfNeeded()
        {
            if (visualRoot != null) return;
            Transform existing = transform.Find("NpcVisual");
            if (existing != null)
            {
                visualRoot = existing;
                headTf = existing.Find("HeadPivot");
                markerCrystal = transform.Find("MarkerCrystal");
                if (markerCrystal != null) markerLight = markerCrystal.GetComponent<Light>();
                return;
            }

            if (customNpcPrefab != null)
            {
                GameObject spawned = Instantiate(customNpcPrefab, transform, false);
                spawned.name = "NpcVisual";
                Collider[] cols = spawned.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Destroy(cols[i]);
                Animator anim = spawned.GetComponentInChildren<Animator>(true);
                if (anim != null) anim.applyRootMotion = false;
                SkinnedMeshRenderer[] smrs = spawned.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++) if (smrs[i] != null) smrs[i].updateWhenOffscreen = true;
                NormalizeToGround(spawned, 1.82f);
                visualRoot = spawned.transform;
            }
            else
            {
                visualRoot = BuildArticulatedSurvivorRig().transform;
            }

            CreateMarkerCrystal();
        }

        private GameObject BuildArticulatedSurvivorRig()
        {
            GameObject root = new GameObject("NpcVisual");
            root.transform.SetParent(transform, false);

            Color jacket = roleStyle switch
            {
                NpcRoleStyle.MerchantTrader => new Color(0.76f, 0.28f, 0.16f),
                NpcRoleStyle.FisherOldSalt => new Color(0.18f, 0.44f, 0.62f),
                NpcRoleStyle.ForgeMaster => new Color(0.32f, 0.24f, 0.20f),
                _ => new Color(0.22f, 0.36f, 0.52f)
            };
            Color pants = new Color(0.20f, 0.22f, 0.26f);
            Color skin = new Color(0.82f, 0.64f, 0.50f);
            Color hat = roleStyle switch
            {
                NpcRoleStyle.MerchantTrader => new Color(0.88f, 0.72f, 0.24f),
                NpcRoleStyle.FisherOldSalt => new Color(0.86f, 0.68f, 0.18f),
                NpcRoleStyle.ForgeMaster => new Color(0.45f, 0.24f, 0.12f),
                _ => new Color(0.15f, 0.24f, 0.36f)
            };

            Material mJacket = MakeLitMat(jacket);
            Material mPants = MakeLitMat(pants);
            Material mSkin = MakeLitMat(skin);
            Material mHat = MakeLitMat(hat);

            // Legs
            CreatePart(PrimitiveType.Capsule, root.transform, "LegL", new Vector3(-0.12f, 0.42f, 0f), new Vector3(0.16f, 0.42f, 0.16f), mPants);
            CreatePart(PrimitiveType.Capsule, root.transform, "LegR", new Vector3(0.12f, 0.42f, 0f), new Vector3(0.16f, 0.42f, 0.16f), mPants);
            // Torso & Backpack
            CreatePart(PrimitiveType.Cube, root.transform, "Torso", new Vector3(0f, 1.06f, 0f), new Vector3(0.44f, 0.56f, 0.26f), mJacket);
            CreatePart(PrimitiveType.Cube, root.transform, "Pack", new Vector3(0f, 1.08f, -0.17f), new Vector3(0.32f, 0.40f, 0.12f), mHat);
            // Arms
            CreatePart(PrimitiveType.Capsule, root.transform, "ArmL", new Vector3(-0.30f, 1.02f, 0.04f), new Vector3(0.12f, 0.32f, 0.12f), mJacket);
            CreatePart(PrimitiveType.Capsule, root.transform, "ArmR", new Vector3(0.30f, 1.02f, 0.04f), new Vector3(0.12f, 0.32f, 0.12f), mJacket);
            // Head + Hat
            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(root.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 1.44f, 0f);
            headTf = headPivot.transform;
            CreatePart(PrimitiveType.Sphere, headPivot.transform, "Head", new Vector3(0f, 0.12f, 0f), new Vector3(0.28f, 0.30f, 0.28f), mSkin);
            CreatePart(PrimitiveType.Cylinder, headPivot.transform, "HatBrim", new Vector3(0f, 0.24f, 0f), new Vector3(0.42f, 0.03f, 0.42f), mHat);
            CreatePart(PrimitiveType.Cylinder, headPivot.transform, "HatTop", new Vector3(0f, 0.31f, 0f), new Vector3(0.26f, 0.08f, 0.26f), mHat);

            return root;
        }

        private void CreateMarkerCrystal()
        {
            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "MarkerCrystal";
            crystal.transform.SetParent(transform, false);
            crystal.transform.localPosition = new Vector3(0f, 2.22f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            crystal.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
            Collider c = crystal.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = crystal.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = MakeLitMat(new Color(1f, 0.85f, 0.22f));
            markerLight = crystal.AddComponent<Light>();
            markerLight.type = LightType.Point;
            markerLight.range = 4.2f;
            markerLight.intensity = 1.2f;
            markerLight.color = new Color(1f, 0.85f, 0.22f);
            markerCrystal = crystal.transform;
        }

        private static GameObject CreatePart(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private static Material MakeLitMat(Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            m.EnableKeyword("_EMISSION");
            return m;
        }

        private static void NormalizeToGround(GameObject go, float targetHeight)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            if (b.size.y > 0.01f)
            {
                float s = targetHeight / b.size.y;
                go.transform.localScale *= s;
            }
            rs = go.GetComponentsInChildren<Renderer>(true);
            float minY = float.MaxValue;
            for (int i = 0; i < rs.Length; i++) if (rs[i] != null) minY = Mathf.Min(minY, rs[i].bounds.min.y);
            if (minY < float.MaxValue)
            {
                go.transform.position += new Vector3(0f, go.transform.parent.position.y - minY, 0f);
            }
        }
    }
}
