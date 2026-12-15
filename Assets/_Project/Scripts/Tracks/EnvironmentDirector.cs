using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    /// <summary>
    /// Directeur d'environnement automatique (11 circuits dont Paris/NY VIP) :
    ///  - circuits à zones internes (glace, village) : alternance de zones
    ///    DANS le circuit choisi, jamais d'alternance entre circuits ;
    ///  - autres circuits : décor du spawner (variantes signatures),
    ///    ambiance fog/ambient signature appliquée chaque frame ;
    ///  - météo effective appliquée (neige globale uniquement si le profil
    ///    du circuit prévoit de la neige : glace + village en Auto) ;
    ///  - branchement des surcharges OWNER sur CircuitCatalog.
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
    ///  - le culling générique (DecorCulling) : décor masqué au-delà
    ///    du brouillard, Far_ et ombres coupés par paliers, particules
    ///    budgétées par distance et qualité adaptative,
    ///  - l'overlay fog de tempête (rafales) si la météo prévoit la neige.
    ///
    /// DÉSACTIVATION : mettre EnvironmentZones.ManualIntegration = true
    /// avant le premier segment si SegmentSpawner pilote les zones
    /// lui-même via CreateZoneSegment (voir EnvironmentZones).
    /// </summary>
    // Ordre tardif : l'overlay tempête s'applique après l'ambiance des
    // zones et après le fog de PowerUpManager.
    [DefaultExecutionOrder(500)]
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
            public readonly DecorCullingState Culling = new DecorCullingState();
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
            WireOwnerOverrides();
            if (EnvironmentZones.ManualIntegration) return;
            if (FindFirstObjectByType<EnvironmentDirector>() != null) return;
            GameObject go = new GameObject("EnvironmentDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<EnvironmentDirector>();
        }

        /// <summary>
        /// Branche les surcharges OWNER (dashboard admin) sur les délégués
        /// de CircuitCatalog : déblocage forcé, activation, difficulté,
        /// récompenses, météo (enabled + mode) et mode TEST.
        /// </summary>
        public static void WireOwnerOverrides()
        {
            CircuitCatalog.OwnerTestMode = () => OwnerOverrides.TestModeEnabled;
            CircuitCatalog.OwnerForceUnlocked = OwnerOverrides.IsTrackForceUnlocked;
            CircuitCatalog.OwnerTrackEnabled = OwnerOverrides.IsTrackEnabled;
            CircuitCatalog.OwnerDifficultyMultiplier =
                OwnerOverrides.TrackDifficultyMultiplier;
            CircuitCatalog.OwnerRewardMultiplier =
                OwnerOverrides.TrackRewardMultiplier;
            CircuitCatalog.OwnerWeatherEnabled = OwnerOverrides.WeatherEnabledFor;
            CircuitCatalog.OwnerWeatherMode =
                track => (int)OwnerOverrides.WeatherModeFor(track);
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
            TrackId track = _spawner != null ? _spawner.CurrentTrack : TrackId.IceKingdom;
            int key = EnvironmentZones.PoolKey(track, zone, segmentIndexInZone);
            GameObject decor = TakeFromPool(key);
            if (decor == null)
                decor = TrackEnvironmentFactory.CreateZoneSegment(
                    track, zone, segmentIndexInZone);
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

            // Pulsations toujours ; aurores uniquement sur circuits neige.
            MaterialLibrary.TickPulsing(Time.time);
            TrackId auroraTrack = _spawner != null
                ? _spawner.CurrentTrack : CircuitCatalog.SelectedTrack;
            if (CircuitCatalog.SnowAllowed(auroraTrack)) AnimateAurora();
            else HideAurora();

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

            TrackId track = _spawner.CurrentTrack;
            float distance = GameManager.Instance != null ? GameManager.Instance.Distance : 0f;

            // Ambiance signature du circuit (fondu de zones ou palette fixe)
            // + météo effective (neige globale strictement conditionnée).
            EnvironmentZones.ApplyAmbienceForDistance(distance, track);
            ApplyWeather(track, distance);
            ApplyStars(track);
            CircuitAmbience.Update(track);

            if (!EnvironmentZones.HasInternalZones(track))
            {
                if (_activeOnIce) RestoreSpawnerDecors();
                ApplyStormOverlay(Time.deltaTime);
                return;
            }
            _activeOnIce = true;

            SegmentSpawner.SegmentSlot[] slots = _spawner.Slots;
            for (int i = 0; i < slots.Length; i++)
            {
                SegmentSpawner.SegmentSlot slot = slots[i];
                SlotState state = _states[i];
                float centerDistance = distance + slot.CenterZ;
                EnvironmentZone zone = EnvironmentZones.GetZoneForDistance(centerDistance, track);
                int index = EnvironmentZones.GetSegmentIndexInZone(centerDistance);
                int key = EnvironmentZones.PoolKey(track, zone, index);

                if (state.Key != key || state.Decor == null)
                {
                    if (state.Decor != null) ReturnToPool(state.Key, state.Decor);
                    GameObject decor = TakeFromPool(key);
                    if (decor == null)
                        decor = TrackEnvironmentFactory.CreateZoneSegment(
                            track, zone, index);
                    decor.transform.SetParent(slot.Root, false);
                    decor.transform.localPosition = Vector3.zero;
                    decor.transform.localRotation = Quaternion.identity;
                    decor.SetActive(true);
                    state.Decor = decor;
                    state.Key = key;
                    state.Culling.Cache(decor);
                }
                // Le spawner réactive son décor au recyclage : on le remasque.
                if (slot.Decor != null && slot.Decor.activeSelf)
                    slot.Decor.SetActive(false);

                state.Culling.Apply(slot.CenterZ);
            }
            ApplyStormOverlay(Time.deltaTime);
        }

        // ---------- météo effective (règle neige absolue) ----------
        // La neige ambiante globale suit le profil du circuit choisi,
        // modulé par l'occasion (village) et l'état de course. Hors
        // circuits neige (Auto) : débit strictement nul, aucun flocon.
        private GameObject _stars;
        private bool _starsSearched;

        /// <summary>Étoiles du ciel uniquement la nuit : désert et île en
        /// plein soleil n'ont ni étoiles ni points blancs type neige.</summary>
        private void ApplyStars(TrackId track)
        {
            if (!_starsSearched)
            {
                _starsSearched = true;
                _stars = GameObject.Find("Stars");
            }
            if (_stars == null) return;
            bool night = track != TrackId.GoldenDesert
                && track != TrackId.TropicalIsland
                && track != TrackId.VolcanoKingdom; // ciel de fumée, pas d'étoiles
            if (_stars.activeSelf != night) _stars.SetActive(night);
        }

        private void ApplyWeather(TrackId track, float distance)
        {
            EffectsManager effects = EffectsManager.Instance;
            if (effects == null) return;
            WeatherProfile weather = EnvironmentZones.GetTrackWeatherAt(track, distance);
            GameManager gm = GameManager.Instance;
            bool racing = gm != null &&
                (gm.State == GameState.Playing || gm.State == GameState.Countdown);
            float intensity = weather.HasSnow
                ? Mathf.Clamp01(weather.Intensity) * (racing ? 1f : 0.45f)
                    * AdaptiveQuality.ParticleScale
                : 0f;
            effects.SetAmbientSnow(weather.HasSnow && intensity > 0.01f, intensity);
        }

        // ---------- overlay tempête (polish fog, météo pilotable) ----------
        // Renforce le fog de PowerUpManager : densité qui respire par
        // rafales, couleur blanc-bleu lumineuse, ambiance refroidie.
        // Ne s'applique que si la météo du circuit prévoit de la neige
        // (V2.0 : pas de tempête de neige sur un circuit non-neige).
        private float _stormBlend;

        private void ApplyStormOverlay(float dt)
        {
            PowerUpManager powerUps = PowerUpManager.Instance;
            bool storm = powerUps != null &&
                         powerUps.ActiveEvent == WorldEventType.Snowstorm &&
                         EnvironmentZones.GetTrackWeather(
                             _spawner != null ? _spawner.CurrentTrack
                                              : TrackId.IceKingdom).HasSnow;
            float target = storm ? 1f : 0f;
            _stormBlend = Mathf.MoveTowards(_stormBlend, target, dt * 0.45f);
            if (_stormBlend <= 0.001f) return;

            float time = Time.time;
            // Rafales : deux sinusoïdes désynchronisées = voile vivant.
            float gust = 0.5f + 0.5f * Mathf.Sin(time * 0.55f) *
                         Mathf.Sin(time * 0.23f + 1.7f);
            float fogStart = Mathf.Lerp(14f, 7f, gust);
            float fogEnd = Mathf.Lerp(52f, 38f, gust);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = Mathf.Lerp(
                RenderSettings.fogStartDistance, fogStart, _stormBlend);
            RenderSettings.fogEndDistance = Mathf.Lerp(
                RenderSettings.fogEndDistance, fogEnd, _stormBlend);
            RenderSettings.fogColor = Color.Lerp(
                RenderSettings.fogColor,
                new Color(0.80f, 0.88f, 1f), 0.75f * _stormBlend);
            // Ambiance refroidie/assombrie : les guirlandes ressortent.
            RenderSettings.ambientSkyColor = Color.Lerp(
                RenderSettings.ambientSkyColor,
                new Color(0.22f, 0.32f, 0.55f), 0.5f * _stormBlend);
            RenderSettings.ambientEquatorColor = Color.Lerp(
                RenderSettings.ambientEquatorColor,
                new Color(0.20f, 0.28f, 0.45f), 0.5f * _stormBlend);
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

        // ---------- aurores boréales animées (circuits neige uniquement) ----------
        private void HideAurora()
        {
            if (_aurora == null) _aurora = GameObject.Find("Aurora");
            if (_aurora != null && _aurora.activeSelf) _aurora.SetActive(false);
            if (_auroraRibbon != null && _auroraRibbon.gameObject.activeSelf)
                _auroraRibbon.gameObject.SetActive(false);
        }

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
            if (!_aurora.activeSelf) _aurora.SetActive(true);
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
