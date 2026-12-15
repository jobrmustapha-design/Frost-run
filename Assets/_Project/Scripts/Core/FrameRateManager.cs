using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PereNoelDash
{
    /// <summary>
    /// Haut rafraîchissement 60 / 90 / 120 Hz (V3).
    ///
    /// Remplace l'ancien cap codé en dur (Application.targetFrameRate
    /// = 60 dans GameBootstrap) : détection du taux d'écran
    /// (Screen.currentResolution.refreshRateRatio + modes supportés à
    /// la même résolution), réglage joueur Auto / 60 / 90 / 120
    /// persisté, régulation Auto (FrameRatePolicy.Governor) pilotée
    /// par le frame time mesuré, le temps de travail CPU/GPU
    /// (FrameTimingManager, hors attente vsync) et la batterie.
    ///
    /// Frame pacing : vSyncCount forcé à 0 (sinon targetFrameRate est
    /// ignoré sur plusieurs plateformes) ; sur Android, l'Optimized
    /// Frame Pacing (Swappy, ProjectSettings androidUseSwappy = 1)
    /// synchronise la présentation et demande le taux cible au
    /// système. Si l'écran est dans un mode inférieur à la cible
    /// alors qu'un mode supérieur existe à la même résolution, on
    /// demande ce mode une fois par changement de cible
    /// (Screen.SetResolution, appareils portables uniquement).
    ///
    /// La qualité adaptative (AdaptiveQuality) lit TargetFps/BudgetMs
    /// et dégrade renderScale/ombres/post avant toute baisse de
    /// cadence en Auto. En manuel, la cadence choisie est respectée :
    /// seule la qualité absorbe.
    ///
    /// API réglages/dashboard : Mode, SetMode, TargetFps, DisplayHz,
    /// MaxSupportedFps, MeasuredFps, FrameMsEma, FrameMsP95, WorkMs,
    /// OverlayEnabled/SetOverlay, DiagnosticsSummary(), OnChanged.
    /// Aucune allocation par frame (buffers pré-alloués).
    /// </summary>
    public class FrameRateManager : MonoBehaviour
    {
        private const string ModeKey = "pnd_framerate_mode";       // 0=Auto, 60/90/120
        private const string OverlayKey = "pnd_fps_overlay";       // 0/1
        private const string RememberedKey = "pnd_framerate_auto_last";

        private static FrameRateManager _instance;

        /// <summary>Mode joueur : 0 = Auto, sinon 60/90/120.</summary>
        public static int Mode { get; private set; }
        /// <summary>Cadence cible effective (après clamp écran/Auto).</summary>
        public static int TargetFps { get; private set; }
        /// <summary>Taux du mode d'écran courant (Hz, 0 si inconnu).</summary>
        public static double DisplayHz { get; private set; }
        /// <summary>Meilleur taux supporté à la résolution courante.</summary>
        public static double MaxDisplayHz { get; private set; }
        public static int MaxSupportedFps
        {
            get { return FrameRatePolicy.MaxSupportedTarget(MaxDisplayHz); }
        }
        public static float BudgetMs
        {
            get { return (float)FrameRatePolicy.BudgetMs(TargetFps); }
        }
        public static bool OverlayEnabled { get; private set; }

        /// <summary>Émis à tout changement mode/cible/overlay.</summary>
        public static event Action OnChanged;

        private readonly FrameRatePolicy.Governor _governor =
            new FrameRatePolicy.Governor();
        private readonly FrameTiming[] _timings = new FrameTiming[1];
        private readonly float[] _ring = new float[240];
        private readonly float[] _ringSorted = new float[240];
        private int _ringHead;
        private int _ringCount;

        private float _emaFrameMs = 16.7f;
        private float _workMsEma = -1f;
        private float _warmup = 2f;
        private float _displayPollTimer;
        private float _batteryTimer;
        private bool _batteryCapped;
        private float _stableTime;
        private int _stableTarget;
        private bool _modeRequestDoneForTarget;

        private GameObject _overlayRoot;
        private Text _overlayText;
        private float _overlayTimer;

        static FrameRateManager()
        {
            Mode = FrameRatePolicy.ModeAuto;
            TargetFps = 60;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            Ensure();
        }

        public static FrameRateManager Ensure()
        {
            if (_instance != null) return _instance;
            var existing = FindFirstObjectByType<FrameRateManager>();
            if (existing != null)
            {
                _instance = existing;
                return _instance;
            }
            var go = new GameObject("FrameRateManager");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<FrameRateManager>();
            return _instance;
        }

        public static FrameRateManager Instance
        {
            get { return _instance; }
        }

        private void Awake()
        {
            _instance = this;
            Mode = PlayerPrefs.GetInt(ModeKey, FrameRatePolicy.ModeAuto);
            if (Mode != 0 && Mode != 60 && Mode != 90 && Mode != 120)
                Mode = FrameRatePolicy.ModeAuto;
            OverlayEnabled = PlayerPrefs.GetInt(OverlayKey, 0) == 1;

            DetectDisplay();
            RefreshBatteryCap();
            int initial = Mode == FrameRatePolicy.ModeAuto
                ? FrameRatePolicy.InitialAutoTarget(MaxDisplayHz,
                    PlayerPrefs.GetInt(RememberedKey, 0), _batteryCapped)
                : FrameRatePolicy.ClampToDisplay(Mode, MaxDisplayHz);
            ApplyTarget(initial, "démarrage");
            if (OverlayEnabled) BuildOverlay();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        // ============================================================
        // API publique
        // ============================================================

        /// <summary>Réglage joueur : 0 = Auto, sinon 60/90/120.
        /// Persisté, appliqué immédiatement (clampé à l'écran).</summary>
        public static void SetMode(int mode)
        {
            Ensure();
            if (mode != 0 && mode != 60 && mode != 90 && mode != 120)
                mode = FrameRatePolicy.ModeAuto;
            Mode = mode;
            PlayerPrefs.SetInt(ModeKey, mode);
            PlayerPrefs.Save();
            _instance.DetectDisplay();
            _instance.RefreshBatteryCap();
            _instance._governor.Reset();
            _instance._warmup = 1.5f;
            int target = mode == FrameRatePolicy.ModeAuto
                ? FrameRatePolicy.InitialAutoTarget(MaxDisplayHz,
                    PlayerPrefs.GetInt(RememberedKey, 0),
                    _instance._batteryCapped)
                : FrameRatePolicy.ClampToDisplay(mode, MaxDisplayHz);
            _instance.ApplyTarget(target, "réglage joueur");
            NotifyChanged();
        }

        public static void SetOverlay(bool enabled)
        {
            Ensure();
            OverlayEnabled = enabled;
            PlayerPrefs.SetInt(OverlayKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (enabled) _instance.BuildOverlay();
            else if (_instance._overlayRoot != null)
                _instance._overlayRoot.SetActive(false);
            NotifyChanged();
        }

        /// <summary>FPS mesuré (moyenne glissante, cap inclus).</summary>
        public float MeasuredFps
        {
            get { return _emaFrameMs > 0.01f ? 1000f / _emaFrameMs : 0f; }
        }

        public float FrameMsEma { get { return _emaFrameMs; } }

        /// <summary>Temps de travail CPU/GPU hors attente (ms),
        /// -1 si FrameTimingManager ne fournit rien sur l'appareil.</summary>
        public float WorkMs { get { return _workMsEma; } }

        /// <summary>p95 du frame time sur les ~240 dernières frames.</summary>
        public float FrameMsP95
        {
            get
            {
                if (_ringCount == 0) return 0f;
                Array.Copy(_ring, _ringSorted, _ringCount);
                Array.Sort(_ringSorted, 0, _ringCount);
                int idx = Mathf.Min(_ringCount - 1,
                    (int)(_ringCount * 0.95f));
                return _ringSorted[idx];
            }
        }

        /// <summary>Ligne de diagnostic pour dashboard owner/playtest.</summary>
        public string DiagnosticsSummary()
        {
            return "mode=" + (Mode == 0 ? "Auto" : Mode.ToString()) +
                " cible=" + TargetFps + "Hz" +
                " ecran=" + DisplayHz.ToString("F1") + "/" +
                MaxDisplayHz.ToString("F1") + "Hz" +
                " mesure=" + MeasuredFps.ToString("F0") + "fps" +
                " frameMs=" + _emaFrameMs.ToString("F2") +
                " p95Ms=" + FrameMsP95.ToString("F2") +
                " travailMs=" + (_workMsEma >= 0f
                    ? _workMsEma.ToString("F2") : "?") +
                " qualitePalier=" + AdaptiveQuality.Tier +
                " batterie=" + (SystemInfo.batteryLevel >= 0f
                    ? (SystemInfo.batteryLevel * 100f).ToString("F0") + "%"
                    : "?") +
                (SystemInfo.batteryStatus == BatteryStatus.Charging ||
                 SystemInfo.batteryStatus == BatteryStatus.Full
                    ? " (charge)" : "");
        }

        // ============================================================
        // Détection écran / application de la cible
        // ============================================================

        private void DetectDisplay()
        {
            Resolution current = Screen.currentResolution;
            double hz = current.refreshRateRatio.value;
            DisplayHz = hz;

            // Meilleur mode à la même résolution (orientation incluse :
            // certains appareils rapportent les modes en paysage).
            double best = hz;
            Resolution[] modes = Screen.resolutions;
            for (int i = 0; i < modes.Length; i++)
            {
                bool sameSize =
                    (modes[i].width == current.width &&
                     modes[i].height == current.height) ||
                    (modes[i].width == current.height &&
                     modes[i].height == current.width);
                if (!sameSize) continue;
                double modeHz = modes[i].refreshRateRatio.value;
                if (modeHz > best) best = modeHz;
            }
            MaxDisplayHz = best;
        }

        private void ApplyTarget(int fps, string reason)
        {
            fps = FrameRatePolicy.ClampToDisplay(fps, MaxDisplayHz);
            bool changed = fps != TargetFps;
            TargetFps = fps;

            // vSync 0 : indispensable pour que targetFrameRate pilote
            // la cadence (Android : Swappy/Optimized Frame Pacing
            // synchronise la présentation sur le taux demandé).
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = fps;

            if (changed) _modeRequestDoneForTarget = false;
            RequestDisplayModeIfNeeded(fps);

            _stableTarget = fps;
            _stableTime = 0f;
            Debug.Log("[FrameRate] cible " + fps + " Hz (" + reason +
                      ") mode=" + (Mode == 0 ? "Auto" : Mode.ToString()) +
                      " écran=" + DisplayHz.ToString("F1") + "/" +
                      MaxDisplayHz.ToString("F1") + " Hz");
            if (changed) NotifyChanged();
        }

        /// <summary>
        /// Si l'écran est dans un mode inférieur à la cible alors
        /// qu'un mode supérieur existe à cette résolution, demande ce
        /// mode (une fois par cible, portables uniquement : ne pas
        /// redimensionner la fenêtre de l'éditeur/desktop).
        /// </summary>
        private void RequestDisplayModeIfNeeded(int fps)
        {
            if (_modeRequestDoneForTarget) return;
            if (Application.isEditor) return;
            if (SystemInfo.deviceType != DeviceType.Handheld) return;
            if (DisplayHz >= fps - 1.0) return;
            if (MaxDisplayHz < fps - 1.0) return;
            _modeRequestDoneForTarget = true;
            try
            {
                Screen.SetResolution(Screen.width, Screen.height,
                    FullScreenMode.FullScreenWindow,
                    new RefreshRate
                    {
                        numerator = (uint)fps,
                        denominator = 1,
                    });
                Debug.Log("[FrameRate] demande mode écran " + fps +
                          " Hz (mode courant " +
                          DisplayHz.ToString("F1") + " Hz)");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FrameRate] demande mode écran " +
                                 "refusée : " + e.Message);
            }
        }

        private void RefreshBatteryCap()
        {
            bool charging =
                SystemInfo.batteryStatus == BatteryStatus.Charging ||
                SystemInfo.batteryStatus == BatteryStatus.Full;
            _batteryCapped = FrameRatePolicy.BatteryCapsAuto(
                SystemInfo.batteryLevel, charging);
        }

        private static void NotifyChanged()
        {
            if (OnChanged != null) OnChanged.Invoke();
        }

        // ============================================================
        // Mesure + régulation Auto
        // ============================================================

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            // Reprise de veille/arrière-plan (4.0.1) : dt énorme sur la
            // première frame. Sans garde, le Governor Auto recevait un
            // tick de plusieurs minutes (baisse de cadence immédiate),
            // l'EMA sautait au plafond et _stableTime validait 90 s de
            // stabilité fictive. On ignore la frame et on réarme le
            // warmup ; la cible affichée ne change pas au retour.
            if (dt > 0.25f)
            {
                _warmup = Mathf.Max(_warmup, 1.5f);
                _stableTime = 0f;
                return;
            }

            float sampleMs = dt * 1000f;
            _ring[_ringHead] = sampleMs;
            _ringHead = (_ringHead + 1) % _ring.Length;
            if (_ringCount < _ring.Length) _ringCount++;

            // Écrêter les pics isolés (chargement, build de segment).
            float clamped = Mathf.Min(sampleMs, 50f);
            float alpha = 1f - Mathf.Exp(-dt / 0.75f);
            _emaFrameMs += (clamped - _emaFrameMs) * alpha;

            SampleWorkTime(alpha);

            // Le mode d'écran peut changer (demande acceptée, pliable,
            // taux adaptatif système) : relire le taux courant 1×/s.
            _displayPollTimer -= dt;
            if (_displayPollTimer <= 0f)
            {
                _displayPollTimer = 1f;
                double hz = Screen.currentResolution.refreshRateRatio.value;
                if (hz > 0.0) DisplayHz = hz;
                if (DisplayHz > MaxDisplayHz) MaxDisplayHz = DisplayHz;
            }

            _batteryTimer -= dt;
            if (_batteryTimer <= 0f)
            {
                _batteryTimer = 5f;
                RefreshBatteryCap();
            }

            if (_warmup > 0f)
            {
                _warmup -= dt;
            }
            else if (Mode == FrameRatePolicy.ModeAuto)
            {
                var action = _governor.Tick(dt, _emaFrameMs,
                    _workMsEma, TargetFps, MaxDisplayHz,
                    AdaptiveQuality.Tier, AdaptiveQuality.TierCount - 1,
                    _batteryCapped);
                if (action == FrameRatePolicy.GovernorAction.DropRate)
                {
                    int next = _batteryCapped
                        ? 60
                        : FrameRatePolicy.NextLower(TargetFps);
                    if (!_batteryCapped)
                    {
                        // Mémoriser la cadence tenable : la prochaine
                        // session Auto démarrera directement dessus.
                        PlayerPrefs.SetInt(RememberedKey, next);
                        PlayerPrefs.Save();
                    }
                    ApplyTarget(next, _batteryCapped
                        ? "Auto, batterie faible"
                        : "Auto, frame time durablement au-dessus du budget");
                    _warmup = 2f;
                }
                else if (action == FrameRatePolicy.GovernorAction.RaiseRate)
                {
                    int next = FrameRatePolicy.NextHigher(
                        TargetFps, MaxDisplayHz);
                    if (next > 0)
                    {
                        ApplyTarget(next, "Auto, marge de travail prouvée");
                        _warmup = 2f;
                    }
                }
            }

            // Cadence Auto tenue 90 s : la mémoriser comme tenable
            // (permet de re-tenter 120 à la session suivante après
            // une ancienne baisse, sans boucle de baisse/remontée).
            if (Mode == FrameRatePolicy.ModeAuto && !_batteryCapped &&
                TargetFps == _stableTarget &&
                _emaFrameMs <= BudgetMs * 1.05f)
            {
                _stableTime += dt;
                if (_stableTime >= 90f &&
                    PlayerPrefs.GetInt(RememberedKey, 0) != TargetFps)
                {
                    PlayerPrefs.SetInt(RememberedKey, TargetFps);
                    PlayerPrefs.Save();
                }
            }
            else if (TargetFps != _stableTarget)
            {
                _stableTarget = TargetFps;
                _stableTime = 0f;
            }

            if (OverlayEnabled && _overlayRoot != null &&
                _overlayRoot.activeSelf)
            {
                _overlayTimer -= dt;
                if (_overlayTimer <= 0f)
                {
                    _overlayTimer = 0.25f;
                    RefreshOverlay();
                }
            }
        }

        /// <summary>
        /// Temps de travail réel (max CPU/GPU, hors attente vsync)
        /// via FrameTimingManager. Nécessite « Frame Timing Stats »
        /// (ProjectSettings enableFrameTimingStats = 1). Sur les
        /// appareils qui ne le fournissent pas, WorkMs reste -1 et
        /// Auto ne remonte jamais de cadence en session (il démarre
        /// à la meilleure mémorisée/supportée et ne fait que baisser
        /// si nécessaire : comportement sûr).
        /// </summary>
        private void SampleWorkTime(float alpha)
        {
            FrameTimingManager.CaptureFrameTimings();
            uint count = FrameTimingManager.GetLatestTimings(1, _timings);
            if (count == 0) return;
            double work = Math.Max(_timings[0].cpuFrameTime,
                _timings[0].gpuFrameTime);
            if (work <= 0.0) return;
            float workMs = (float)Math.Min(work, 50.0);
            if (_workMsEma < 0f) _workMsEma = workMs;
            else _workMsEma += (workMs - _workMsEma) * alpha;
        }

        // ============================================================
        // Overlay FPS optionnel (vérification sur appareil)
        // ============================================================

        private void BuildOverlay()
        {
            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(true);
                RefreshOverlay();
                return;
            }
            _overlayRoot = new GameObject("FpsOverlay");
            DontDestroyOnLoad(_overlayRoot);
            var canvas = _overlayRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = _overlayRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var textGo = new GameObject("FpsText");
            textGo.transform.SetParent(_overlayRoot.transform, false);
            var rect = textGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(24f, -148f); // 3.0.0 : sous la barre monnaie HUD
            rect.sizeDelta = new Vector2(620f, 120f);
            _overlayText = textGo.AddComponent<Text>();
            _overlayText.font = Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf");
            _overlayText.fontSize = 40;
            _overlayText.alignment = TextAnchor.UpperLeft;
            _overlayText.raycastTarget = false;
            var outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            RefreshOverlay();
        }

        private void RefreshOverlay()
        {
            if (_overlayText == null) return;
            float fps = MeasuredFps;
            _overlayText.text =
                fps.ToString("F0") + " FPS · " +
                _emaFrameMs.ToString("F1") + " ms (p95 " +
                FrameMsP95.ToString("F1") + ")\n" +
                "cible " + TargetFps + " Hz · écran " +
                DisplayHz.ToString("F0") + "/" +
                MaxDisplayHz.ToString("F0") + " Hz · qualité " +
                AdaptiveQuality.Tier;
            _overlayText.color = fps >= TargetFps * 0.92f
                ? new Color(0.45f, 1f, 0.55f)
                : fps >= TargetFps * 0.75f
                    ? new Color(1f, 0.85f, 0.35f)
                    : new Color(1f, 0.45f, 0.40f);
        }
    }
}
