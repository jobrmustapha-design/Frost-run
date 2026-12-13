// =============================================================================
// FROST RUN — RadioManager.cs
// Radio musicale type GTA : 6 stations originales synthétisées (aucun
// échantillon tiers), 3 gratuites, 3 déblocables Club Frost ou achat
// (achat SIMULÉ TEST étiqueté tant que Google Play Billing / StoreKit
// ne sont pas branchés — aucun paiement réel). Aperçu verrouillé 12 s,
// fondus croisés via AudioManager, pochette/nom/style par station,
// sélection automatique par circuit (option), volumes musique/effets/
// voix séparés, choix sauvegardé, catalogue/prix configurables OWNER.
// Menu rapide en course (bouton ♪ à droite) + paramètres (bouton Radio).
// Capture : -radio-capture -radio-out <dossier>.
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PereNoelDash
{
    public class RadioManager : MonoBehaviour
    {
        public static RadioManager Instance { get; private set; }
        public const float PreviewSeconds = 12f;

        private readonly Dictionary<string, AudioClip> _clips =
            new Dictionary<string, AudioClip>();
        private string _previewStationId;
        private float _previewUntil = -1f;
        private TrackId _lastTrack;
        private bool _trackKnown;
        private float _pollTimer;

        // UI
        private GameObject _quickRoot;
        private Text _quickLabel;
        private GameObject _modalRoot;
        private RectTransform _modalCard;
        private Text _statusLabel;
        private bool _modalOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("RadioManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<RadioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildQuickButton();
            StartCoroutine(CaptureModeIfRequested());
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ================= État / accès =================

        public RadioStation SelectedStation
        {
            get { return EffectiveStation(SaveManager.Data.RadioStationId); }
        }

        public string PreviewStationId { get { return _previewStationId; } }
        public bool IsPreviewing
        {
            get { return _previewStationId != null && Time.unscaledTime < _previewUntil; }
        }

        public bool ClubActive
        {
            get
            {
                try
                {
                    if (PremiumAccess.IsPremium) return true;
                    return MetaLogic.ClubActive(MetaStore.Data, DateTime.UtcNow);
                }
                catch { return false; }
            }
        }

        public RadioStationOverride OverrideFor(string stationId)
        {
            List<RadioStationOverride> list = AdminStore.Data.RadioStations;
            for (int i = 0; i < list.Count; i++)
                if (list[i].StationId == stationId) return list[i];
            return null;
        }

        public bool IsEnabled(RadioStation station)
        {
            RadioStationOverride o = OverrideFor(station.Id);
            return o == null || o.Enabled;
        }

        public RadioAccess EffectiveAccess(RadioStation station)
        {
            RadioStationOverride o = OverrideFor(station.Id);
            return o != null && o.Access >= 0
                ? (RadioAccess)o.Access : station.Access;
        }

        public int EffectivePriceCents(RadioStation station)
        {
            RadioStationOverride o = OverrideFor(station.Id);
            return o != null && o.PriceCents >= 0
                ? o.PriceCents : station.PriceCents;
        }

        public bool IsOwned(RadioStation station)
        {
            return SaveManager.Data.OwnedRadioStations.Contains(station.Id);
        }

        public bool IsUnlocked(RadioStation station)
        {
            return IsEnabled(station) && RadioCatalog.IsUnlocked(
                EffectiveAccess(station), IsOwned(station), ClubActive);
        }

        /// <summary>Station effective : repli première station débloquée
        /// si la station sauvegardée est verrouillée/désactivée OWNER.</summary>
        public RadioStation EffectiveStation(string id)
        {
            RadioStation station = RadioCatalog.Get(id);
            if (IsUnlocked(station)) return station;
            for (int i = 0; i < RadioCatalog.Stations.Length; i++)
                if (IsUnlocked(RadioCatalog.Stations[i]))
                    return RadioCatalog.Stations[i];
            return RadioCatalog.Stations[0];
        }

        // ================= Lecture =================

        private AudioClip ClipFor(RadioStation station)
        {
            AudioClip clip;
            if (_clips.TryGetValue(station.Id, out clip)) return clip;
            clip = AudioManager.Instance.CreateStationClip(station.Id,
                station.Bpm, station.RootFrequency, station.Wave,
                station.Seed, station.Minor);
            _clips[station.Id] = clip;
            return clip;
        }

        public bool PlaySelected()
        {
            RadioStation station = SelectedStation;
            return AudioManager.Instance.PlayMusicClip(
                ClipFor(station), "radio:" + station.Id, 1.6f);
        }

        /// <summary>Sélectionne et joue une station débloquée (sauvegardé).</summary>
        public bool SelectStation(string stationId, bool save = true)
        {
            RadioStation station = RadioCatalog.Get(stationId);
            if (!IsUnlocked(station)) return false;
            _previewStationId = null;
            _previewUntil = -1f;
            if (save)
            {
                SaveManager.Data.RadioStationId = station.Id;
                SaveManager.Save();
            }
            AudioManager.Instance.PlaySfx("radiostatic", 1f, 0.55f);
            bool ok = AudioManager.Instance.PlayMusicClip(
                ClipFor(station), "radio:" + station.Id, 1.8f);
            RefreshUi();
            return ok;
        }

        /// <summary>Aperçu d'une station verrouillée : 12 s puis retour
        /// automatique à la station choisie, en fondu.</summary>
        public bool PreviewStation(string stationId)
        {
            RadioStation station = RadioCatalog.Get(stationId);
            if (!IsEnabled(station)) return false;
            if (IsUnlocked(station)) return SelectStation(stationId);
            _previewStationId = station.Id;
            _previewUntil = Time.unscaledTime + PreviewSeconds;
            AudioManager.Instance.PlaySfx("radiostatic", 1f, 0.55f);
            bool ok = AudioManager.Instance.PlayMusicClip(
                ClipFor(station), "radio-preview:" + station.Id, 1.4f);
            RefreshUi();
            return ok;
        }

        /// <summary>
        /// Achat SIMULÉ TEST (aucun paiement réel) : débloque localement.
        /// À remplacer par Google Play Billing / StoreKit avant production
        /// monétisée ; l'UI l'étiquette TEST partout.
        /// </summary>
        public bool BuyStationTest(string stationId)
        {
            RadioStation station = RadioCatalog.Get(stationId);
            if (!IsEnabled(station) || IsOwned(station)) return false;
            SaveManager.Data.OwnedRadioStations.Add(station.Id);
            SaveManager.Save();
            AdminStore.Audit("radio_buy_test",
                station.Id + " débloquée (achat SIMULÉ TEST, aucun paiement réel).");
            AudioManager.Instance.PlaySfx("purchase", 1f);
            SelectStation(station.Id);
            return true;
        }

        public void SetAutoByCircuit(bool enabled)
        {
            SaveManager.Data.RadioAutoByCircuit = enabled;
            SaveManager.Save();
            if (enabled) ApplyCircuitStation(force: true);
            RefreshUi();
        }

        private void ApplyCircuitStation(bool force = false)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;
            if (!force && _trackKnown && gm.CurrentTrack == _lastTrack) return;
            _lastTrack = gm.CurrentTrack;
            _trackKnown = true;
            if (!SaveManager.Data.RadioAutoByCircuit) return;
            string id = RadioCatalog.StationIdForTrack(gm.CurrentTrack);
            RadioStation station = RadioCatalog.Get(id);
            if (IsUnlocked(station) && SaveManager.Data.RadioStationId != id)
                SelectStation(id);
        }

        private void Update()
        {
            if (IsPreviewing == false && _previewStationId != null)
            {
                _previewStationId = null;
                PlaySelected();
                RefreshUi();
            }
            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer <= 0f)
            {
                _pollTimer = 0.5f;
                ApplyCircuitStation();
                RefreshQuickVisibility();
            }
        }

        // ================= UI : bouton rapide en course =================

        private void BuildQuickButton()
        {
            _quickRoot = MakeCanvas("RadioQuick", 28500, true);
            Button button = UiFactory.ButtonAt(_quickRoot.transform,
                "RadioQuickButton", string.Empty,
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f),
                DesignSystem.SoftWhite,
                1f, 0.58f, -76f, 0f, 128f, 112f, 40, OpenMenu, radius: 36);
            _quickLabel = button.GetComponentInChildren<Text>();
            _quickRoot.SetActive(false);
            RefreshUi();
        }

        private void RefreshQuickVisibility()
        {
            GameManager gm = GameManager.Instance;
            bool show = !_modalOpen && gm != null &&
                (gm.State == GameState.Playing || gm.State == GameState.Paused);
            if (_quickRoot.activeSelf != show) _quickRoot.SetActive(show);
            if (show) RefreshUi();
        }

        // ================= UI : menu radio / paramètres =================

        public void OpenMenu()
        {
            _modalOpen = true;
            if (_modalRoot == null) BuildModal();
            _modalRoot.SetActive(true);
            RebuildModal();
            RefreshQuickVisibility();
        }

        public void CloseMenu()
        {
            _modalOpen = false;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            RefreshQuickVisibility();
        }

        private void BuildModal()
        {
            _modalRoot = MakeCanvas("RadioMenu", 31600, true);
            Image dim = UiFactory.Dim(_modalRoot.transform, 0.82f);
            dim.raycastTarget = true;
            _modalCard = UiFactory.Rect(_modalRoot.transform, "RadioCard",
                0.5f, 0.5f, 0f, 0f, 960f, 1560f);
            _modalRoot.SetActive(false);
        }

        private void RebuildModal()
        {
            if (_modalCard == null) return;
            for (int i = _modalCard.childCount - 1; i >= 0; i--)
                Destroy(_modalCard.GetChild(i).gameObject);
            bool fr = Localization.IsFrench;
            UiFactory.OutlinePanel(_modalCard, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.98f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.45f), 52, 5f);

            Text title = UiFactory.LabelAt(_modalCard, "Title",
                fr ? "♪  RADIO FROST RUN" : "♪  FROST RUN RADIO",
                58, DesignSystem.Hex(0xFFE9A8), 0.5f, 1f, 0f, -36f, 880f, 76f);
            title.font = UiFactory.FontDisplay;
            UiFactory.FitText(title, 38);

            RadioStation current = IsPreviewing
                ? RadioCatalog.Get(_previewStationId) : SelectedStation;
            _statusLabel = UiFactory.LabelAt(_modalCard, "Status",
                (fr ? "En écoute : " : "Now playing: ") +
                (fr ? current.NameFr : current.NameEn) +
                (IsPreviewing
                    ? (fr ? "  ·  aperçu verrouillé 12 s" : "  ·  locked preview 12s")
                    : ""),
                38, DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -118f, 880f, 54f);
            UiFactory.FitText(_statusLabel, 28);

            // Sélection automatique par circuit.
            Text autoLabel = UiFactory.LabelAt(_modalCard, "AutoLabel",
                fr ? "Station selon le circuit" : "Station by circuit",
                40, DesignSystem.SoftWhite, 0f, 1f, 52f, -184f, 620f, 58f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(autoLabel, 30);
            UiFactory.ToggleAt(_modalCard, "AutoToggle", 1f, 1f, -150f, -212f,
                SaveManager.Data.RadioAutoByCircuit, SetAutoByCircuit);

            // Grille stations 2 x 3 : pochette, nom, style, accès/action.
            for (int i = 0; i < RadioCatalog.Stations.Length; i++)
            {
                RadioStation station = RadioCatalog.Stations[i];
                int col = i % 2, row = i / 2;
                float x = col == 0 ? -232f : 232f;
                float y = -405f - row * 270f;
                BuildStationCard(station, x, y, fr);
            }

            // Volumes séparés musique / effets / voix.
            float sliderY = -1150f;
            AddVolumeRow(fr ? "Musique" : "Music", sliderY,
                AudioManager.Instance.MusicVolume,
                v => AudioManager.Instance.SetMusicVolume(v));
            AddVolumeRow(fr ? "Effets" : "Effects", sliderY - 92f,
                AudioManager.Instance.SfxVolume,
                v => AudioManager.Instance.SetSfxVolume(v));
            AddVolumeRow(fr ? "Voix" : "Voice", sliderY - 184f,
                VoiceReactions.VoiceVolume,
                v => VoiceReactions.VoiceVolume = v);

            UiFactory.ButtonAt(_modalCard, "Close",
                fr ? "Fermer" : "Close",
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f),
                DesignSystem.ElectricCyan,
                0.5f, 0f, 0f, 58f, 780f, 100f, 48, CloseMenu, radius: 50);
        }

        private void BuildStationCard(RadioStation station, float x, float y, bool fr)
        {
            RectTransform card = UiFactory.Rect(_modalCard, "Station_" + station.Id,
                0.5f, 1f, x, y, 432f, 262f);
            bool selected = SelectedStation.Id == station.Id && !IsPreviewing;
            bool preview = IsPreviewing && _previewStationId == station.Id;
            UiFactory.OutlinePanel(card, "Bg",
                DesignSystem.WithAlpha(selected || preview
                    ? DesignSystem.DeepBlue : DesignSystem.MidnightNavy, 0.98f),
                selected || preview
                    ? DesignSystem.PremiumGold
                    : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f),
                36, selected || preview ? 5f : 3f);

            // Pochette : dégradé de deux aplats + glyphe de la station.
            RectTransform cover = UiFactory.Rect(card, "Cover",
                0f, 1f, 78f, -78f, 124f, 124f);
            Image coverBg = cover.gameObject.AddComponent<Image>();
            coverBg.sprite = UiFactory.RoundedSprite(28);
            coverBg.type = Image.Type.Sliced;
            coverBg.color = DesignSystem.Hex(station.CoverColorA);
            coverBg.raycastTarget = false;
            RectTransform coverBand = UiFactory.Rect(cover, "Band",
                0.5f, 0f, 0f, 24f, 124f, 48f);
            Image band = coverBand.gameObject.AddComponent<Image>();
            band.color = DesignSystem.WithAlpha(
                DesignSystem.Hex(station.CoverColorB), 0.85f);
            band.raycastTarget = false;
            Text glyph = UiFactory.LabelAt(cover, "Glyph", station.Glyph, 64,
                DesignSystem.SoftWhite, 0.5f, 0.5f, 0f, 8f, 110f, 84f);
            UiFactory.AddShadow(glyph, 0f, -4f, 0.5f);
            if (!IsUnlocked(station))
            {
                Text lockLabel = UiFactory.LabelAt(cover, "Lock", "🔒", 38,
                    DesignSystem.SoftWhite, 1f, 1f, -8f, -8f, 52f, 52f);
                lockLabel.raycastTarget = false;
            }

            Text name = UiFactory.LabelAt(card, "Name",
                fr ? station.NameFr : station.NameEn, 42, DesignSystem.SoftWhite,
                0f, 1f, 158f, -34f, 258f, 56f, TextAnchor.MiddleLeft);
            name.font = UiFactory.FontButton;
            UiFactory.FitText(name, 28);
            Text style = UiFactory.LabelAt(card, "Style",
                fr ? station.StyleFr : station.StyleEn, 32,
                DesignSystem.ElectricCyan, 0f, 1f, 158f, -92f, 258f, 46f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(style, 24);
            Text hint = UiFactory.LabelAt(card, "Hint",
                fr ? station.CircuitHintFr : station.CircuitHintEn, 28,
                DesignSystem.MutedBlue, 0f, 1f, 158f, -138f, 258f, 42f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(hint, 22);

            string action;
            Color actionBg;
            Action onClick;
            if (!IsEnabled(station))
            {
                action = fr ? "Indisponible" : "Unavailable";
                actionBg = DesignSystem.MutedBlue;
                onClick = () => { };
            }
            else if (selected)
            {
                action = fr ? "♪ En écoute" : "♪ Playing";
                actionBg = DesignSystem.SuccessGreen;
                onClick = () => { };
            }
            else if (IsUnlocked(station))
            {
                action = fr ? "Écouter" : "Play";
                actionBg = DesignSystem.ElectricCyan;
                onClick = () => { SelectStation(station.Id); RebuildModal(); };
            }
            else if (preview)
            {
                action = fr ? "Aperçu…" : "Preview…";
                actionBg = DesignSystem.PremiumGold;
                onClick = () => { };
            }
            else
            {
                string price = RadioCatalog.PriceLabel(
                    EffectivePriceCents(station), fr);
                bool club = EffectiveAccess(station) != RadioAccess.PurchaseOnly;
                action = (fr ? "Aperçu · " : "Preview · ") + price +
                         (club ? " / Club" : "") + " TEST";
                actionBg = DesignSystem.PremiumGold;
                onClick = () => { PreviewStation(station.Id); RebuildModal(); };
            }
            bool canBuyTest = IsEnabled(station) && !IsUnlocked(station) &&
                EffectiveAccess(station) != RadioAccess.ClubOnly;
            Button button = UiFactory.ButtonAt(card, "Action", action,
                actionBg, DesignSystem.MidnightNavy,
                0.5f, 0f, canBuyTest ? -76f : 0f, 48f,
                canBuyTest ? 248f : 384f, 76f, 34, onClick, radius: 38);
            Text buttonLabel = button.GetComponentInChildren<Text>();
            if (buttonLabel != null) UiFactory.FitText(buttonLabel, 24);

            // Achat TEST séparé pour les stations verrouillées achetables.
            if (canBuyTest)
            {
                UiFactory.ButtonAt(card, "BuyTest",
                    fr ? "Acheter TEST" : "Buy TEST",
                    DesignSystem.WithAlpha(DesignSystem.CoralRed, 0.92f),
                    DesignSystem.SoftWhite,
                    0.5f, 0f, 142f, 48f, 132f, 76f, 24,
                    () => { BuyStationTest(station.Id); RebuildModal(); },
                    radius: 26);
            }
        }

        private void AddVolumeRow(string label, float y, float value,
            Action<float> onChanged)
        {
            Text rowLabel = UiFactory.LabelAt(_modalCard, "VolumeLabel", label,
                38, DesignSystem.SoftWhite, 0f, 1f, 52f, y, 220f, 54f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(rowLabel, 28);
            Text percent = UiFactory.LabelAt(_modalCard, "VolumeValue",
                Mathf.RoundToInt(value * 100f) + " %", 38,
                DesignSystem.ElectricCyan, 1f, 1f, -52f, y, 130f, 54f,
                TextAnchor.MiddleRight);
            UiFactory.SliderAt(_modalCard, "VolumeSlider", 0.5f, 1f,
                40f, y - 28f, 560f, value, v =>
                {
                    onChanged(v);
                    percent.text = Mathf.RoundToInt(v * 100f) + " %";
                });
        }

        private void RefreshUi()
        {
            if (_quickLabel != null)
            {
                RadioStation current = IsPreviewing
                    ? RadioCatalog.Get(_previewStationId) : SelectedStation;
                _quickLabel.text = "♪\n" + current.Glyph;
            }
            if (_modalOpen && _modalRoot != null && _modalRoot.activeSelf)
                RebuildModal();
        }

        private GameObject MakeCanvas(string name, int sortingOrder, bool raycast)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(transform, false);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            if (raycast) root.AddComponent<GraphicRaycaster>();
            return root;
        }

        // ================= Capture de contrôle =================

        private IEnumerator CaptureModeIfRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            string outDir = null;
            bool requested = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-radio-capture") requested = true;
                else if (args[i] == "-radio-out" && i + 1 < args.Length)
                    outDir = args[++i];
            }
            if (!requested) yield break;
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Application.persistentDataPath, "radio-capture");
            Directory.CreateDirectory(outDir);
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(3f);
            OpenMenu();
            yield return new WaitForSecondsRealtime(0.8f);
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "radio-menu.png"));
            yield return new WaitForSecondsRealtime(0.8f);
            PreviewStation("volcano-rock");
            RebuildModal();
            yield return new WaitForSecondsRealtime(0.8f);
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "radio-preview.png"));
            yield return new WaitForSecondsRealtime(0.8f);
            Debug.Log("[RadioManager] Captures écrites dans " + outDir);
            Application.Quit();
        }
    }
}
