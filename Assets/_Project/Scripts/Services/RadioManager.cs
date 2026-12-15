// =============================================================================
// FROST RUN — RadioManager.cs
// Radio musicale type GTA : bibliothèque V4 de 11 stations originales
// synthétisées (aucun échantillon tiers, droits dans RadioCatalog),
// une par ambiance (hiver/synthwave/tropical/rock/chill/funk/
// electronic/EDM/ambient/futuriste/épique), 5 gratuites, 6 déblocables
// Club Frost ou achat. Lecteur : play/pause, précédent/suivant (stations
// débloquées), favoris + historique persistés (PlayerPrefs, hors
// SaveData), filtre par ambiance, pagination, volumes musique/effets
// indépendants. Station auto par circuit : voir RadioCatalog.
// (achat SIMULÉ TEST étiqueté, builds dev uniquement, tant que Google
// Play Billing / StoreKit ne sont pas branchés — aucun paiement réel,
// aucun bouton d'achat TEST en build store). Aperçu verrouillé 12 s,
// 1 seul par station premium et par session (non répétable en boucle),
// fondus croisés via AudioManager, pochette/nom/style par station,
// sélection automatique par circuit (option), volumes musique/effets
// séparés, choix sauvegardé, catalogue/prix configurables OWNER.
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
        // Budget d'aperçu par station verrouillée, session en cours
        // (voir RadioCatalog.MaxPreviewsPerStationPerSession).
        private readonly Dictionary<string, int> _previewsUsed =
            new Dictionary<string, int>();
        // Favoris/historique V4 : PlayerPrefs (clés propres radio, aucun
        // champ SaveData requis), ids séparés par ';'.
        private const string FavoritesKey = "frost_radio_favorites";
        private const string HistoryKey = "frost_radio_history";
        private List<string> _favorites;
        private List<string> _history;
        private int _page;
        private int _filterAmbiance = -1; // -1 = toutes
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

        public int PreviewsUsed(string stationId)
        {
            int used;
            return _previewsUsed.TryGetValue(stationId, out used) ? used : 0;
        }

        private static List<string> LoadIdList(string key)
        {
            List<string> list = new List<string>();
            string raw = PlayerPrefs.GetString(key, "");
            if (!string.IsNullOrEmpty(raw))
                foreach (string id in raw.Split(';'))
                    if (!string.IsNullOrEmpty(id)
                        && RadioCatalog.Get(id).Id == id
                        && !list.Contains(id)) list.Add(id);
            return list;
        }

        private static void SaveIdList(string key, List<string> list)
        {
            PlayerPrefs.SetString(key, string.Join(";", list.ToArray()));
            PlayerPrefs.Save();
        }

        public List<string> Favorites
        {
            get
            {
                if (_favorites == null) _favorites = LoadIdList(FavoritesKey);
                return _favorites;
            }
        }

        /// <summary>Historique d'écoute, plus récent en tête (max 10).</summary>
        public List<string> History
        {
            get
            {
                if (_history == null) _history = LoadIdList(HistoryKey);
                return _history;
            }
        }

        public bool IsFavorite(string stationId)
        {
            return Favorites.Contains(stationId);
        }

        public bool ToggleFavorite(string stationId)
        {
            bool now = RadioCatalog.ToggleFavorite(Favorites, stationId);
            SaveIdList(FavoritesKey, Favorites);
            RefreshUi();
            return now;
        }

        private void RecordHistory(string stationId)
        {
            _history = RadioCatalog.PushHistory(History, stationId, 10);
            SaveIdList(HistoryKey, _history);
        }

        /// <summary>Lecteur : musique en pause par le joueur ?</summary>
        public bool IsPlayerPaused
        {
            get { return AudioManager.Instance.IsUserMusicPaused; }
        }

        /// <summary>Play/pause du lecteur (ne touche pas aux effets).</summary>
        public void TogglePlayPause()
        {
            if (IsPlayerPaused)
            {
                AudioManager.Instance.SetUserMusicPaused(false);
                PlaySelected();
            }
            else AudioManager.Instance.SetUserMusicPaused(true);
            RefreshUi();
        }

        /// <summary>Station débloquée suivante/précédente (bouclage,
        /// stations verrouillées/désactivées sautées).</summary>
        public bool StepStation(int direction)
        {
            int current = RadioCatalog.IndexOf(SelectedStation.Id);
            int next = RadioCatalog.StepIndex(current, direction,
                st => IsUnlocked(st));
            if (next == current) return false;
            return SelectStation(RadioCatalog.Stations[next].Id);
        }

        /// <summary>Aperçu encore disponible pour cette station ?</summary>
        public bool CanPreview(RadioStation station)
        {
            return IsEnabled(station) && !IsUnlocked(station)
                && RadioCatalog.PreviewAllowed(PreviewsUsed(station.Id));
        }
        public bool IsPreviewing
        {
            get { return _previewStationId != null && Time.unscaledTime < _previewUntil; }
        }

        public bool ClubActive
        {
            get
            {
                // Source unique (fusion 3.1) : Club Frost uniquement.
                // Le Pass de saison n'inclut pas les radios premium.
                try { return PremiumAccess.IsClub; }
                catch { return false; }
            }
        }

        public RadioStationOverride OverrideFor(string stationId)
        {
            // PRODUCTION : surcharge OWNER radio inerte (catalogue),
            // même si un owner_admin.json de build DEV traîne.
            if (!EnvironmentConfig.OwnerToolsAllowed) return null;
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
            AudioManager.Instance.SetUserMusicPaused(false);
            RecordHistory(station.Id);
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
        /// automatique à la station choisie, en fondu. UN seul aperçu par
        /// station et par session : ni prolongation en re-tapant pendant
        /// l'aperçu, ni boucle d'aperçus pour écouter gratuitement.</summary>
        public bool PreviewStation(string stationId)
        {
            RadioStation station = RadioCatalog.Get(stationId);
            if (!IsEnabled(station)) return false;
            if (IsUnlocked(station)) return SelectStation(stationId);
            if (IsPreviewing) return false; // pas de prolongation/re-tap
            if (!RadioCatalog.PreviewAllowed(PreviewsUsed(station.Id)))
                return false;
            AudioManager.Instance.SetUserMusicPaused(false);
            _previewsUsed[station.Id] = PreviewsUsed(station.Id) + 1;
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
            if (!DevTools.Enabled) return false;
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
                fr ? "♪  RADIO ELARUSH" : "♪  ELARUSH RADIO",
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
                38, DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -112f, 880f, 48f);
            UiFactory.FitText(_statusLabel, 28);

            BuildPlayerBar(current, fr);

            // Sélection automatique par circuit + filtre par ambiance.
            Text autoLabel = UiFactory.LabelAt(_modalCard, "AutoLabel",
                fr ? "Auto par circuit" : "Auto by circuit",
                36, DesignSystem.SoftWhite, 0f, 1f, 52f, -292f, 340f, 54f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(autoLabel, 26);
            UiFactory.ToggleAt(_modalCard, "AutoToggle", 0f, 1f, 495f, -316f,
                SaveManager.Data.RadioAutoByCircuit, SetAutoByCircuit);
            string filterLabel = _filterAmbiance < 0
                ? (fr ? "Ambiance : toutes" : "Mood: all")
                : RadioCatalog.AmbianceLabel(
                    (RadioAmbiance)_filterAmbiance, fr);
            UiFactory.ButtonAt(_modalCard, "AmbianceFilter", filterLabel,
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f),
                DesignSystem.ElectricCyan,
                1f, 1f, -205f, -316f, 330f, 64f, 30,
                () =>
                {
                    _filterAmbiance++;
                    if (_filterAmbiance > (int)RadioAmbiance.Epique)
                        _filterAmbiance = -1;
                    _page = 0;
                    RebuildModal();
                }, radius: 32);

            // Grille stations 2 x 3 paginée (11 stations / filtre).
            List<RadioStation> visible = VisibleStations();
            int pages = Mathf.Max(1, (visible.Count + 5) / 6);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            for (int i = 0; i < 6; i++)
            {
                int index = _page * 6 + i;
                if (index >= visible.Count) break;
                int col = i % 2, row = i / 2;
                float x = col == 0 ? -232f : 232f;
                float y = -486f - row * 240f;
                BuildStationCard(visible[index], x, y, fr);
            }
            if (pages > 1)
            {
                UiFactory.ButtonAt(_modalCard, "PagePrev", "‹",
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.85f),
                    DesignSystem.SoftWhite,
                    0.5f, 1f, -150f, -1116f, 110f, 60f, 40,
                    () => { _page = (_page + pages - 1) % pages; RebuildModal(); },
                    radius: 30);
                Text pageLabel = UiFactory.LabelAt(_modalCard, "PageLabel",
                    (_page + 1) + " / " + pages, 34,
                    DesignSystem.MutedBlue, 0.5f, 1f, 0f, -1096f, 160f, 48f);
                UiFactory.FitText(pageLabel, 26);
                UiFactory.ButtonAt(_modalCard, "PageNext", "›",
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.85f),
                    DesignSystem.SoftWhite,
                    0.5f, 1f, 150f, -1116f, 110f, 60f, 40,
                    () => { _page = (_page + 1) % pages; RebuildModal(); },
                    radius: 30);
            }

            // Historique d'écoute (3 dernières, noms seulement).
            if (History.Count > 0)
            {
                List<string> names = new List<string>();
                for (int i = 0; i < Mathf.Min(3, History.Count); i++)
                {
                    RadioStation h = RadioCatalog.Get(History[i]);
                    names.Add(fr ? h.NameFr : h.NameEn);
                }
                Text historyLabel = UiFactory.LabelAt(_modalCard, "History",
                    (fr ? "Récentes : " : "Recent: ")
                        + string.Join(" · ", names.ToArray()),
                    30, DesignSystem.MutedBlue, 0.5f, 1f, 0f, -1152f,
                    880f, 44f);
                UiFactory.FitText(historyLabel, 22);
            }

            // Volumes séparés musique / effets (plus de volume voix :
            // réactions vocales supprimées le 2026-12-13).
            float sliderY = -1224f;
            AddVolumeRow(fr ? "Musique" : "Music", sliderY,
                AudioManager.Instance.MusicVolume,
                v => AudioManager.Instance.SetMusicVolume(v));
            AddVolumeRow(fr ? "Effets" : "Effects", sliderY - 84f,
                AudioManager.Instance.SfxVolume,
                v => AudioManager.Instance.SetSfxVolume(v));

            UiFactory.ButtonAt(_modalCard, "Close",
                fr ? "Fermer" : "Close",
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f),
                DesignSystem.ElectricCyan,
                0.5f, 0f, 0f, 92f, 780f, 100f, 44, CloseMenu, radius: 50);
        }

        private List<RadioStation> VisibleStations()
        {
            if (_filterAmbiance < 0)
                return new List<RadioStation>(RadioCatalog.Stations);
            return RadioCatalog.ByAmbiance((RadioAmbiance)_filterAmbiance);
        }

        /// <summary>Barre lecteur V4 : précédent, play/pause, suivant,
        /// favori de la station en écoute. Volumes ci-dessous, séparés
        /// musique/effets.</summary>
        private void BuildPlayerBar(RadioStation current, bool fr)
        {
            Color bg = DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f);
            UiFactory.ButtonAt(_modalCard, "PlayerPrev", fr ? "Préc." : "Prev", bg,
                DesignSystem.SoftWhite, 0.5f, 1f, -300f, -232f, 130f, 72f, 30,
                () => { StepStation(-1); RebuildModal(); }, radius: 36);
            UiFactory.ButtonAt(_modalCard, "PlayerPlayPause",
                IsPlayerPaused ? (fr ? "Lecture" : "Play") : "Pause",
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 1f, -120f, -232f, 150f, 72f, 30,
                () => { TogglePlayPause(); RebuildModal(); }, radius: 36);
            UiFactory.ButtonAt(_modalCard, "PlayerNext", fr ? "Suiv." : "Next", bg,
                DesignSystem.SoftWhite, 0.5f, 1f, 60f, -232f, 130f, 72f, 30,
                () => { StepStation(1); RebuildModal(); }, radius: 36);
            bool fav = IsFavorite(current.Id);
            UiFactory.ButtonAt(_modalCard, "PlayerFavorite",
                fav ? "♥" : "♡",
                fav ? DesignSystem.CoralRed : bg,
                DesignSystem.SoftWhite, 0.5f, 1f, 240f, -232f, 130f, 72f, 44,
                () => { ToggleFavorite(current.Id); RebuildModal(); },
                radius: 36);
            Text rights = UiFactory.LabelAt(_modalCard, "Rights",
                fr ? current.RightsFr : current.RightsEn, 24,
                DesignSystem.MutedBlue, 0.5f, 1f, 0f, -160f, 880f, 32f);
            UiFactory.FitText(rights, 18);
        }

        private void BuildStationCard(RadioStation station, float x, float y, bool fr)
        {
            RectTransform card = UiFactory.Rect(_modalCard, "Station_" + station.Id,
                0.5f, 1f, x, y, 432f, 238f);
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
                RadioCatalog.AmbianceLabel(station.Ambiance, fr) + " · "
                    + (fr ? station.CircuitHintFr : station.CircuitHintEn)
                    + (IsFavorite(station.Id) ? "  ♥" : ""), 28,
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
            else if (!CanPreview(station))
            {
                // Aperçu de session déjà consommé : plus d'écoute
                // gratuite, il reste Club / achat (billing réel à venir).
                string price = RadioCatalog.PriceLabel(
                    EffectivePriceCents(station), fr);
                bool club = EffectiveAccess(station) != RadioAccess.PurchaseOnly;
                action = (fr ? "Aperçu utilisé · " : "Preview used · ") + price +
                         (club ? " / Club" : "");
                actionBg = DesignSystem.MutedBlue;
                onClick = () => { };
            }
            else
            {
                string price = RadioCatalog.PriceLabel(
                    EffectivePriceCents(station), fr);
                bool club = EffectiveAccess(station) != RadioAccess.PurchaseOnly;
                action = (fr ? "Aperçu · " : "Preview · ") + price +
                         (club ? " / Club" : "") +
                         (DevTools.Enabled ? " TEST" : "");
                actionBg = DesignSystem.PremiumGold;
                onClick = () => { PreviewStation(station.Id); RebuildModal(); };
            }
            // Achat TEST : builds dev uniquement. En build store, aucun
            // bouton d'achat tant que le billing réel n'est pas branché
            // (pas de bouton mort ni de grant gratuit).
            bool canBuyTest = DevTools.Enabled && IsEnabled(station) &&
                !IsUnlocked(station) &&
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
                    () => ShowBuyConfirm(station, fr),
                    radius: 26);
            }
        }

        /// <summary>Confirmation explicite avant tout achat radio TEST
        /// (fusion 3.1 : aucun achat en 1 tap, nulle part).</summary>
        private void ShowBuyConfirm(RadioStation station, bool fr)
        {
            if (_modalRoot == null) return;
            string price = RadioCatalog.PriceLabel(EffectivePriceCents(station), fr);
            RectTransform overlay = UiFactory.Stretch(_modalRoot.transform, "RadioBuyConfirm");
            Image dim = UiFactory.Dim(overlay, 0.78f);
            dim.raycastTarget = true;
            RectTransform card = UiFactory.Rect(overlay, "ConfirmCard",
                0.5f, 0.5f, 0f, 0f, 880f, 640f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.98f),
                DesignSystem.PremiumGold, 48, 5f);
            UiFactory.Badge(card, "TestBadge", "TEST", DesignSystem.CoralRed,
                DesignSystem.SoftWhite, 0.5f, 1f, 0f, -64f, 200f, 68f, 38);
            Text title = UiFactory.LabelAt(card, "Title",
                fr ? "Confirmer l'achat ?" : "Confirm purchase?",
                52, DesignSystem.SoftWhite, 0.5f, 1f, 0f, -150f, 800f, 72f);
            UiFactory.ApplyButtonFont(title);
            UiFactory.FitText(title, 32);
            Text body = UiFactory.LabelAt(card, "Body",
                (fr ? station.NameFr : station.NameEn) + "\n" + price
                + (fr ? " — simulation TEST, aucun paiement réel.\n"
                        + "La station sera débloquée définitivement sur cet appareil."
                      : " — TEST simulation, no real payment.\n"
                        + "The station will be unlocked permanently on this device."),
                38, DesignSystem.MutedBlue, 0.5f, 1f, 0f, -250f, 780f, 170f,
                TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(body, 26);
            UiFactory.ButtonAt(card, "Confirm",
                (fr ? "Confirmer TEST · " : "Confirm TEST · ") + price,
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 196f, 740f, 104f, 40,
                () =>
                {
                    Destroy(overlay.gameObject);
                    BuyStationTest(station.Id);
                    RebuildModal();
                }, radius: 48);
            UiFactory.ButtonAt(card, "Cancel",
                fr ? "Annuler" : "Cancel",
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.85f),
                DesignSystem.SoftWhite,
                0.5f, 0f, 0f, 72f, 740f, 96f, 40,
                () => Destroy(overlay.gameObject), radius: 44);
            overlay.SetAsLastSibling();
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
            // PRODUCTION Android/iOS : capture QA fermée (argument
            // injectable via l'intent ; ce mode quitte l'application).
            if (!EnvironmentConfig.QaAutomationAllowed) yield break;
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
