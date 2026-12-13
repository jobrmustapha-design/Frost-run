using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    /// <summary>
    /// Directeur d'environnement automatique : fait alterner les zones
    /// du monde FROST RUN au fil de la distance SANS modifier
    /// SegmentSpawner (hors périmètre environnement).
    ///
    /// Principe : il observe les slots du spawner ; pour chaque slot, la
    /// distance de son centre = distance joueur + CenterZ. La zone et
    /// l'indice sont déduits via EnvironmentZones, le décor correspondant
    /// est pris dans un pool dédié (clé zone*8+index) et parenté au slot,
    /// pendant que le décor historique du spawner est masqué. Quand le
    /// circuit n'est pas le Royaume de glace, tout est restauré.
    ///
    /// Il assure aussi, chaque frame et sans allocation :
    ///  - le fondu d'ambiance fog/ambient entre zones (38 m),
    ///  - la pulsation des guirlandes (MaterialLibrary.TickPulsing),
    ///  - l'animation des aurores boréales (existante + ruban violet),
    ///  - le culling : arrière-plan Far_ coupé au-delà de 85 m,
    ///    ombres coupées au-delà de 48 m.
    ///
    /// DÉSACTIVATION : mettre EnvironmentZones.ManualIntegration = true
    /// avant le premier segment si SegmentSpawner pilote les zones
    /// lui-même via CreateZoneSegment (voir EnvironmentZones).
    /// </summary>
    public class EnvironmentDirector : MonoBehaviour
    {
        private SegmentSpawner _spawner;
        private Transform _poolRoot;
        private readonly Dictionary<int, Stack<GameObject>> _pool =
            new Dictionary<int, Stack<GameObject>>();

        private class SlotState
        {
            public GameObject Decor;
            public int Key = -1;
            public Renderer[] FarRenderers;
            public Renderer[] AllRenderers;
            public bool FarVisible = true;
            public bool ShadowsOn = true;
        }

        private SlotState[] _states;
        private bool _activeOnIce;
        private GameObject _aurora;
        private Material _auroraMaterial;
        private string _auroraColorProperty = "_Color";
        private Quaternion _auroraBaseRotation;
        private Transform _auroraRibbon;
        private Material _auroraRibbonMaterial;
        private float _searchTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (EnvironmentZones.ManualIntegration) return;
            if (FindFirstObjectByType<EnvironmentDirector>() != null) return;
            GameObject go = new GameObject("EnvironmentDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<EnvironmentDirector>();
        }

        /// <summary>
        /// API publique : applique immédiatement une zone à un slot
        /// (utilisable par un spawner intégré manuellement qui voudrait
        /// réutiliser le pool du directeur).
        /// </summary>
        public void ApplyZone(SegmentSpawner.SegmentSlot slot,
            EnvironmentZone zone, int segmentIndexInZone)
        {
            if (slot == null || slot.Root == null) return;
            EnsurePool();
            int key = EnvironmentZones.PoolKey(zone, segmentIndexInZone);
            GameObject decor = TakeFromPool(key);
            if (decor == null)
                decor = TrackEnvironmentFactory.CreateZoneSegment(
                    TrackId.IceKingdom, zone, segmentIndexInZone);
            decor.transform.SetParent(slot.Root, false);
            decor.transform.localPosition = Vector3.zero;
            decor.transform.localRotation = Quaternion.identity;
            decor.SetActive(true);
            if (slot.Decor != null) slot.Decor.SetActive(false);
        }

        private void EnsurePool()
        {
            if (_poolRoot != null) return;
            GameObject poolObject = new GameObject("EnvironmentZonePool");
            poolObject.transform.SetParent(transform, false);
            poolObject.SetActive(false);
            _poolRoot = poolObject.transform;
        }

        private GameObject TakeFromPool(int key)
        {
            Stack<GameObject> stack;
            if (_pool.TryGetValue(key, out stack) && stack.Count > 0)
                return stack.Pop();
            return null;
        }

        private void ReturnToPool(int key, GameObject decor)
        {
            if (decor == null) return;
            EnsurePool();
            decor.transform.SetParent(_poolRoot, false);
            decor.SetActive(false);
            Stack<GameObject> stack;
            if (!_pool.TryGetValue(key, out stack))
            {
                stack = new Stack<GameObject>();
                _pool[key] = stack;
            }
            stack.Push(decor);
        }

        private void LateUpdate()
        {
            if (EnvironmentZones.ManualIntegration)
            {
                RestoreSpawnerDecors();
                return;
            }

            // Pulsations + aurores : toujours, même hors course (menu).
            MaterialLibrary.TickPulsing(Time.time);
            AnimateAurora();

            if (_spawner == null)
            {
                _searchTimer -= Time.deltaTime;
                if (_searchTimer > 0f) return;
                _searchTimer = 0.5f;
                _spawner = FindFirstObjectByType<SegmentSpawner>();
                if (_spawner == null) return;
                _spawner.EnsureInitialized();
                _states = new SlotState[_spawner.Slots.Length];
                for (int i = 0; i < _states.Length; i++) _states[i] = new SlotState();
            }

            if (_spawner.CurrentTrack != TrackId.IceKingdom)
            {
                if (_activeOnIce) RestoreSpawnerDecors();
                return;
            }
            _activeOnIce = true;

            float distance = GameManager.Instance != null ? GameManager.Instance.Distance : 0f;
            EnvironmentZones.ApplyAmbienceForDistance(distance);

            SegmentSpawner.SegmentSlot[] slots = _spawner.Slots;
            for (int i = 0; i < slots.Length; i++)
            {
                SegmentSpawner.SegmentSlot slot = slots[i];
                SlotState state = _states[i];
                float centerDistance = distance + slot.CenterZ;
                EnvironmentZone zone = EnvironmentZones.GetZoneForDistance(centerDistance);
                int index = EnvironmentZones.GetSegmentIndexInZone(centerDistance);
                int key = EnvironmentZones.PoolKey(zone, index);

                if (state.Key != key || state.Decor == null)
                {
                    if (state.Decor != null) ReturnToPool(state.Key, state.Decor);
                    GameObject decor = TakeFromPool(key);
                    if (decor == null)
                        decor = TrackEnvironmentFactory.CreateZoneSegment(
                            TrackId.IceKingdom, zone, index);
                    decor.transform.SetParent(slot.Root, false);
                    decor.transform.localPosition = Vector3.zero;
                    decor.transform.localRotation = Quaternion.identity;
                    decor.SetActive(true);
                    state.Decor = decor;
                    state.Key = key;
                    CacheRenderers(state, decor);
                    state.FarVisible = true;
                    state.ShadowsOn = true;
                }
                // Le spawner réactive son décor au recyclage : on le remasque.
                if (slot.Decor != null && slot.Decor.activeSelf)
                    slot.Decor.SetActive(false);

                ApplyCulling(state, slot.CenterZ);
            }
        }

        private void CacheRenderers(SlotState state, GameObject decor)
        {
            // Allocations uniquement lors d'un changement de décor (recyclage).
            state.AllRenderers = decor.GetComponentsInChildren<Renderer>(true);
            var far = new List<Renderer>();
            for (int i = 0; i < state.AllRenderers.Length; i++)
            {
                if (state.AllRenderers[i].name.StartsWith("MergedFar_"))
                    far.Add(state.AllRenderers[i]);
            }
            state.FarRenderers = far.ToArray();
        }

        private void ApplyCulling(SlotState state, float centerZ)
        {
            bool farVisible = centerZ < 85f;
            if (farVisible != state.FarVisible && state.FarRenderers != null)
            {
                state.FarVisible = farVisible;
                for (int i = 0; i < state.FarRenderers.Length; i++)
                    if (state.FarRenderers[i] != null)
                        state.FarRenderers[i].enabled = farVisible;
            }
            bool shadowsOn = centerZ < 48f;
            if (shadowsOn != state.ShadowsOn && state.AllRenderers != null)
            {
                state.ShadowsOn = shadowsOn;
                for (int i = 0; i < state.AllRenderers.Length; i++)
                {
                    Renderer renderer = state.AllRenderers[i];
                    if (renderer == null) continue;
                    if (!shadowsOn)
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    // Réactivation : seuls les meshes fusionnés non transparents
                    // projettent (les pièces d'origine lointaines restent off,
                    // sans impact visible à cette distance).
                    else if (renderer.name.StartsWith("Merged_"))
                        renderer.shadowCastingMode = ShadowCastingMode.On;
                }
            }
        }

        private void RestoreSpawnerDecors()
        {
            if (!_activeOnIce && _spawner == null) return;
            _activeOnIce = false;
            if (_spawner == null || _states == null) return;
            SegmentSpawner.SegmentSlot[] slots = _spawner.Slots;
            for (int i = 0; i < slots.Length && i < _states.Length; i++)
            {
                if (_states[i].Decor != null)
                {
                    ReturnToPool(_states[i].Key, _states[i].Decor);
                    _states[i].Decor = null;
                    _states[i].Key = -1;
                }
                if (slots[i].Decor != null) slots[i].Decor.SetActive(true);
            }
        }

        // ---------- aurores boréales animées ----------
        private void AnimateAurora()
        {
            if (_aurora == null)
            {
                _aurora = GameObject.Find("Aurora");
                if (_aurora != null)
                {
                    _auroraBaseRotation = _aurora.transform.localRotation;
                    MeshRenderer renderer = _aurora.GetComponent<MeshRenderer>();
                    if (renderer != null)
                    {
                        _auroraMaterial = renderer.sharedMaterial;
                        if (_auroraMaterial != null)
                            _auroraColorProperty = _auroraMaterial.HasProperty("_Color")
                                ? "_Color" : "_BaseColor";
                    }
                    BuildAuroraRibbon();
                }
                else
                {
                    return;
                }
            }
            float time = Time.time;
            // Ondulation lente + respiration d'intensité de l'aurore existante.
            _aurora.transform.localRotation = _auroraBaseRotation *
                Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.11f) * 2.4f);
            if (_auroraMaterial != null)
            {
                float alpha = 0.13f + 0.045f * Mathf.Sin(time * 0.23f)
                            + 0.02f * Mathf.Sin(time * 0.71f);
                _auroraMaterial.SetColor(_auroraColorProperty,
                    new Color(0.25f, 0.95f, 0.72f, Mathf.Clamp(alpha, 0.05f, 0.22f)));
                // Défilement lent de la texture = voiles qui glissent.
                _auroraMaterial.mainTextureOffset =
                    new Vector2(Mathf.Repeat(time * 0.006f, 1f), 0f);
            }
            if (_auroraRibbon != null)
            {
                // Le ruban violet suit la visibilité de l'aurore du bootstrap
                // (masquée sur les circuits non-glace).
                if (_auroraRibbon.gameObject.activeSelf != _aurora.activeSelf)
                    _auroraRibbon.gameObject.SetActive(_aurora.activeSelf);
                _auroraRibbon.localRotation = Quaternion.Euler(0f, 0f,
                    9f + Mathf.Sin(time * 0.09f + 1.7f) * 3.0f);
                if (_auroraRibbonMaterial != null)
                {
                    float alpha = 0.10f + 0.04f * Mathf.Sin(time * 0.19f + 2.1f);
                    _auroraRibbonMaterial.SetColor("_Color",
                        new Color(0.62f, 0.38f, 1f, Mathf.Clamp(alpha, 0.04f, 0.18f)));
                    _auroraRibbonMaterial.mainTextureOffset =
                        new Vector2(Mathf.Repeat(-time * 0.0045f, 1f), 0f);
                }
            }
        }

        /// <summary>Second ruban d'aurore violet, en miroir du ruban vert du bootstrap.</summary>
        private void BuildAuroraRibbon()
        {
            if (_aurora == null || _aurora.transform.parent == null) return;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return;
            GameObject ribbon = new GameObject("AuroraRibbonViolet");
            ribbon.transform.SetParent(_aurora.transform.parent, false);
            ribbon.transform.localPosition = new Vector3(-14f, 40f, 104f);
            ribbon.transform.localRotation = Quaternion.Euler(0f, 0f, 9f);
            ribbon.transform.localScale = new Vector3(105f, 20f, 1f);
            MeshFilter sourceFilter = _aurora.GetComponent<MeshFilter>();
            if (sourceFilter != null)
                ribbon.AddComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
            MeshRenderer renderer = ribbon.AddComponent<MeshRenderer>();
            _auroraRibbonMaterial = new Material(shader)
            {
                name = "FrostRun_AuroraViolet",
                hideFlags = HideFlags.DontSave,
                renderQueue = 1075,
            };
            _auroraRibbonMaterial.SetColor("_Color", new Color(0.62f, 0.38f, 1f, 0.10f));
            MeshRenderer sourceRenderer = _aurora.GetComponent<MeshRenderer>();
            if (sourceRenderer != null && sourceRenderer.sharedMaterial != null)
            {
                Texture tex = sourceRenderer.sharedMaterial.mainTexture;
                if (tex != null) _auroraRibbonMaterial.mainTexture = tex;
            }
            renderer.sharedMaterial = _auroraRibbonMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _auroraRibbon = ribbon.transform;
        }
    }
}
