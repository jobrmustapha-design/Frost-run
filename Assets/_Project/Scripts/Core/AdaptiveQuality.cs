using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PereNoelDash
{
    /// <summary>
    /// Qualité adaptative runtime (1.3.0) : FPS glissant → paliers de
    /// render scale / MSAA / distance d'ombre / post / particules /
    /// culling, avec remontée prudente (hystérésis large, un palier à
    /// la fois, cooldown). Objectif : tenir la cadence cible (60/90/120) sur mobile moyen
    /// sans dégrader l'image sur les appareils qui le peuvent.
    ///
    /// Paliers (0 = plein régime) :
    ///   0 : renderScale 1,00 · MSAA x4 · ombres 48 m · particules 100 %
    ///   1 : renderScale 0,90 · MSAA x4 · ombres 40 m · particules 75 %
    ///   2 : renderScale 0,80 · MSAA x2 · ombres 32 m · particules 50 %
    ///   3 : renderScale 0,68 · MSAA x2 · ombres 24 m · particules 30 %
    /// Le culling décor/particules lit les valeurs statiques ci-dessous
    /// (DecorCulling, TrackManager) : aucun couplage inverse.
    ///
    /// Seuils relatifs au budget de la cadence cible
    /// (FrameRateManager : 60/90/120 Hz) : descente rapide (frame
    /// moyen &gt; 114 % du budget sur 1,5 s — 19,0 ms à 60 Hz, 12,7 à
    /// 90, 9,5 à 120), remontée lente. La remontée ne peut pas se
    /// fier au frame time mesuré sous cap (il vaut le budget même
    /// avec une large marge) : elle exige soit un temps de travail
    /// CPU/GPU prouvé &lt; 78 % du budget (6 s), soit une sonde
    /// prudente après 14 s de cadence tenue, avec cooldown qui
    /// double si la sonde échoue (anti-oscillation). Tenir 90/120
    /// passe donc d'abord par renderScale/ombres/post ; la baisse
    /// de cadence (Auto) n'intervient qu'au palier maximal.
    /// Les pics isolés (construction de segment, chargement) sont
    /// écrêtés. Palier initial estimé depuis l'appareil, +1 si la
    /// cible est 120 Hz. Aucune allocation par frame.
    /// </summary>
    public class AdaptiveQuality : MonoBehaviour
    {
        public const int TierCount = 4;

        private static readonly float[] RenderScales = { 1f, 0.90f, 0.80f, 0.68f };
        private static readonly MsaaQuality[] MsaaLevels =
        {
            MsaaQuality._4x, MsaaQuality._4x,
            MsaaQuality._2x, MsaaQuality._2x,
        };
        private static readonly float[] ShadowDistances = { 48f, 40f, 32f, 24f };
        private static readonly float[] ParticleScales = { 1f, 0.75f, 0.5f, 0.3f };
        private static readonly float[] FarCullDistances = { 72f, 66f, 58f, 50f };
        private static readonly float[] ShadowCullDistances = { 42f, 36f, 30f, 24f };
        private static readonly float[] CullDistances = { 130f, 112f, 98f, 86f };
        private static readonly float[] BloomScales = { 1f, 1f, 0.8f, 0.55f };
        // Coût fragment par palier (revue visuelle P1) : au-delà du
        // renderScale/MSAA/SSAO, les lumières additionnelles par objet
        // et les cascades/résolution d'ombres sont les postes fragment
        // dominants sur GPU tuile. Palier 0 = réglage asset (3 lumières,
        // 2 cascades, 2048) ; les paliers bas les réduisent vraiment.
        private static readonly int[] AdditionalLightLimits = { 3, 3, 2, 1 };
        private static readonly int[] ShadowCascades = { 2, 2, 1, 1 };
        private static readonly int[] ShadowResolutions =
            { 2048, 2048, 1024, 1024 };

        private static int _tier;
        private static AdaptiveQuality _instance;

        public static int Tier { get { return _tier; } }
        public static float ParticleScale { get { return ParticleScales[_tier]; } }
        public static float FarCullDistance { get { return FarCullDistances[_tier]; } }
        public static float ShadowCullDistance { get { return ShadowCullDistances[_tier]; } }
        /// <summary>Plafond de visibilité décor/items (le brouillard
        /// peut resserrer davantage, jamais l'inverse).</summary>
        public static float CullDistance { get { return CullDistances[_tier]; } }

        public static event Action<int> OnTierChanged;

        private float _emaFrameMs = 16.7f;
        private float _slowTime;
        private float _fastTime;
        private float _cooldown;
        private float _cooldownDuration = 8f;
        private float _lastUpgradeAt = -100f;
        private int _lastTargetFps = 60;
        private float _warmup = 3f;
        private UniversalRenderPipelineAsset _pipeline;
        private Bloom _bloom;
        private float _bloomBaseIntensity = -1f;
        private float _volumeSearchTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            Ensure();
        }

        public static AdaptiveQuality Ensure()
        {
            if (_instance != null) return _instance;
            var existing = FindFirstObjectByType<AdaptiveQuality>();
            if (existing != null)
            {
                _instance = existing;
                return _instance;
            }
            var go = new GameObject("AdaptiveQuality");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AdaptiveQuality>();
            return _instance;
        }

        private void Awake()
        {
            _instance = this;
            FrameRateManager.Ensure();
            _lastTargetFps = FrameRateManager.TargetFps;
            _tier = InitialTier();
            ApplyTier(_tier, true);
            FrameRateManager.OnChanged += HandleFrameRateChanged;
        }

        private void OnDestroy()
        {
            FrameRateManager.OnChanged -= HandleFrameRateChanged;
            if (_instance == this) _instance = null;
        }

        /// <summary>
        /// Changement de cadence cible : monter en Hz coûte des
        /// frames, on dégrade préventivement d'un palier (la sonde
        /// de remontée récupérera si la marge existe) ; descendre
        /// libère du budget, on autorise une remontée rapide.
        /// </summary>
        private void HandleFrameRateChanged()
        {
            int target = FrameRateManager.TargetFps;
            if (target == _lastTargetFps) return;
            int previous = _lastTargetFps;
            _lastTargetFps = target;
            _slowTime = 0f;
            _fastTime = 0f;
            _warmup = Mathf.Max(_warmup, 1f);
            if (target > previous && _tier < TierCount - 1)
                SetTier(_tier + 1);
            else if (target < previous)
                _cooldown = 0f;
        }

        private static int InitialTier()
        {
            // Estimation prudente, corrigée ensuite par la mesure.
            // Éditeur/desktop : plein régime (la mesure décidera).
            if (SystemInfo.deviceType != DeviceType.Handheld) return 0;
            int gpuMemory = SystemInfo.graphicsMemorySize;
            int cores = SystemInfo.processorCount;
            int tier = 0;
            if (gpuMemory > 0 && gpuMemory < 1536) tier = 2;
            else if (gpuMemory > 0 && gpuMemory < 2560) tier = 1;
            else if (cores > 0 && cores <= 4) tier = 1;
            // 120 Hz : partir un palier plus bas protège la cadence,
            // la remontée par marge/sonde rendra la qualité si possible.
            if (FrameRateManager.TargetFps >= 120) tier++;
            return Mathf.Min(tier, TierCount - 1);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            // Reprise de veille/arrière-plan (4.0.1) : la première frame
            // après des minutes en pause a un dt énorme. Sans garde,
            // _slowTime += dt dégradait d'un palier immédiatement et
            // l'EMA sautait au plafond — le joueur revenait sur une
            // image dégradée sans aucun rapport avec la fluidité réelle.
            // On ignore cette frame et on réarme un court warmup.
            if (dt > 0.25f)
            {
                _warmup = Mathf.Max(_warmup, 1f);
                _slowTime = 0f;
                _fastTime = 0f;
                return;
            }
            // Écrêter les pics (build de segment, GC, chargement) :
            // un hoquet isolé ne doit pas dégrader durablement l'image.
            float sampleMs = Mathf.Min(dt * 1000f, 50f);
            float alpha = 1f - Mathf.Exp(-dt / 0.75f); // fenêtre ~0,75 s
            _emaFrameMs += (sampleMs - _emaFrameMs) * alpha;

            if (_warmup > 0f)
            {
                _warmup -= dt;
                return;
            }
            if (_cooldown > 0f) _cooldown -= dt;

            // Décisions seulement en course (le menu, léger, ferait
            // remonter le palier juste avant l'effort réel).
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Playing &&
                gm.State != GameState.Countdown)
            {
                _slowTime = 0f;
                _fastTime = 0f;
            }
            else
            {
                int target = FrameRateManager.TargetFps;
                float budgetMs = FrameRateManager.BudgetMs;
                float slowMs = (float)FrameRatePolicy.SlowThresholdMs(target);

                if (_emaFrameMs > slowMs)
                {
                    _slowTime += dt;
                    _fastTime = 0f;
                    if (_slowTime >= 1.5f && _tier < TierCount - 1)
                    {
                        // Sonde de remontée ratée récemment : espacer
                        // les tentatives (cooldown doublé, plafond 64 s).
                        if (Time.unscaledTime - _lastUpgradeAt < 25f)
                            _cooldownDuration = Mathf.Min(
                                _cooldownDuration * 2f, 64f);
                        SetTier(_tier + 1);
                        _slowTime = 0f;
                        _cooldown = _cooldownDuration;
                    }
                }
                else if (_emaFrameMs <= budgetMs * 1.03f && _tier > 0)
                {
                    // Cadence tenue. Marge prouvée (travail CPU/GPU
                    // hors attente) : remontée après 6 s. Sans mesure
                    // de travail : sonde prudente après 14 s.
                    FrameRateManager fr = FrameRateManager.Instance;
                    float workMs = fr != null ? fr.WorkMs : -1f;
                    bool proven = workMs > 0f && workMs <
                        (float)FrameRatePolicy.HeadroomThresholdMs(target);
                    _fastTime += dt;
                    _slowTime = 0f;
                    float required = proven ? 6f : 14f;
                    if (_fastTime >= required && _cooldown <= 0f)
                    {
                        SetTier(_tier - 1);
                        _lastUpgradeAt = Time.unscaledTime;
                        _fastTime = 0f;
                        _cooldown = _cooldownDuration;
                    }
                }
                else
                {
                    _slowTime = 0f;
                    _fastTime = 0f;
                }
            }

            // Le volume runtime est créé par GameBootstrap : le retrouver
            // une fois pour piloter le bloom aux paliers bas.
            if (_bloom == null)
            {
                _volumeSearchTimer -= dt;
                if (_volumeSearchTimer <= 0f)
                {
                    _volumeSearchTimer = 1f;
                    FindBloom();
                }
            }
        }

        /// <summary>Force un palier (réglages manuels futurs, tests).</summary>
        public static void SetTier(int tier)
        {
            tier = Mathf.Clamp(tier, 0, TierCount - 1);
            if (tier == _tier && _instance != null) return;
            _tier = tier;
            if (_instance != null) _instance.ApplyTier(tier, false);
            if (OnTierChanged != null) OnTierChanged.Invoke(tier);
            Debug.Log("[AdaptiveQuality] palier " + tier +
                      " renderScale=" + RenderScales[tier].ToString("F2") +
                      " ombres=" + ShadowDistances[tier] + "m" +
                      " particules=" + ParticleScales[tier].ToString("P0"));
        }

        private void ApplyTier(int tier, bool initial)
        {
            if (_pipeline == null)
            {
                _pipeline = GraphicsSettings.currentRenderPipeline
                    as UniversalRenderPipelineAsset;
            }
            if (_pipeline != null)
            {
                _pipeline.renderScale = RenderScales[tier];
                _pipeline.shadowDistance = ShadowDistances[tier];
                // Le MSAA réalloue les cibles : ne le toucher qu'au
                // changement effectif de niveau.
                if (_pipeline.msaaSampleCount != (int)MsaaLevels[tier])
                    _pipeline.msaaSampleCount = (int)MsaaLevels[tier];
                _pipeline.maxAdditionalLightsCount =
                    AdditionalLightLimits[tier];
                _pipeline.shadowCascadeCount = ShadowCascades[tier];
                _pipeline.mainLightShadowmapResolution =
                    ShadowResolutions[tier];
                // SSAO léger seulement aux paliers hauts : le contact du
                // décor reste premium sans taxer les appareils en difficulté.
                var rendererData = _pipeline.rendererDataList != null
                    && _pipeline.rendererDataList.Length > 0
                    ? _pipeline.rendererDataList[0] : null;
                if (rendererData != null)
                {
                    for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
                    {
                        var ssao = rendererData.rendererFeatures[i]
                            as ScreenSpaceAmbientOcclusion;
                        if (ssao != null) ssao.SetActive(tier <= 1);
                    }
                }
            }
            if (_bloom == null) FindBloom();
            if (_bloom != null && _bloomBaseIntensity >= 0f)
            {
                _bloom.intensity.Override(
                    _bloomBaseIntensity * BloomScales[tier]);
            }
            if (initial)
                Debug.Log("[AdaptiveQuality] palier initial " + tier);
        }

        private void FindBloom()
        {
            Volume[] volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
            Volume best = null;
            for (int i = 0; i < volumes.Length; i++)
            {
                if (volumes[i] == null || !volumes[i].isGlobal) continue;
                if (best == null || volumes[i].priority > best.priority)
                    best = volumes[i];
            }
            if (best == null || best.profile == null) return;
            Bloom bloom;
            if (best.profile.TryGet(out bloom) && bloom != null)
            {
                _bloom = bloom;
                if (_bloomBaseIntensity < 0f)
                    _bloomBaseIntensity = bloom.intensity.value;
                _bloom.intensity.Override(
                    _bloomBaseIntensity * BloomScales[_tier]);
            }
        }

        /// <summary>FPS glissant estimé (diagnostic/sonde perf).</summary>
        public float EstimatedFps
        {
            get { return _emaFrameMs > 0.01f ? 1000f / _emaFrameMs : 0f; }
        }

        /// <summary>Frame time moyen glissant (ms).</summary>
        public float FrameMsEma { get { return _emaFrameMs; } }
    }
}
