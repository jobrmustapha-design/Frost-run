// =============================================================================
// Père Noël Dash — UIManager.cs  (expert UX/UI)
// Construit TOUTE l'interface au runtime sous un Canvas uGUI (aucun prefab,
// aucun package externe). Référence portrait 1080x1920, safe areas, police
// Baloo2 via Resources ("Fonts/Baloo2", repli Arial — voir UiFactory).
// Le héros 3D est affiché par le bootstrap DERRIÈRE l'UI : les écrans Accueil
// et Personnages laissent volontairement le centre transparent.
// PRIORITÉ MUSTAPHA : Niko + Royaume de glace sont le seul contenu jouable.
// Zia / Kai / Amira sont affichés « Bientôt » : cartes d'aperçu (personnalité,
// pouvoir, circuit) NON sélectionnables pour jouer — aucun SelectHero ne leur
// est envoyé. Voir IsHeroPlayable().
//
// API PUBLIQUE (contrat avec les autres experts) :
//   Initialize(GameManager game)
//   ShowScreen(GameState state)
//   RefreshHud()
//   ShowPhrase(string phrase)
//   ShowCountdown(Action onDone)
//   + bonus : ShowBanner(string), ShowToast(string), ShowStats(),
//             CurrentScreen, RefreshBalances()
//
// API GameManager RÉELLE (alignée sur Core/GameManager.cs déposé par
// l'expert gameplay, qui diffère de l'hypothèse initiale du brief) :
//   Propriétés : State, Score, Distance, RunGifts, RunStars,
//     ComboMultiplier, CurrentHero, CurrentTrack, BestScore, IsNewRecord,
//     LastCrashCause (déjà localisée), ContinueCost (25, 50, 75…).
//   Méthodes : StartRun(), Pause(), Resume(), QuitToHome(),
//     ContinueWithStars() -> bool, ActivateAbility(), SetState(GameState).
//   Jauge pouvoir : game.Player.AbilityCharge / IsAbilityReady (réflexion).
//   Sélection héros : game.Characters.SelectHero(HeroId, skinIndex, bool).
//   Si game == null (aperçu UI seul), les boutons simulent la navigation.
//
// SERVICES RÉELS (Services/*.cs) — accès défensif par réflexion + replis typés :
//   SaveManager.Data (statique) : Stars, Gifts, BestScore, BestDistance,
//     SelectedHero (int), Language, MusicVolume, SfxVolume, Vibration,
//     OwnedSkins (clés "hero:skin"), EquippedSkins (int[4]),
//     TotalRuns/TotalGifts/TotalStars/TotalDistance (champs plats).
//   EconomyManager : TryBuySkin(HeroId, skinIndex) -> bool (équipe aussi),
//     EquipSkin(HeroId, skinIndex), AddStars/SpendStars. Prix réels {0,100,250}.
//   MissionManager : Missions (quotidiennes + paliers), Claim(id) crédite
//     lui-même les étoiles. L'UI affiche les 3 quotidiennes et 3 paliers
//     les plus pertinents (réclamables d'abord). Repli : missions locales.
//   AudioManager : PlaySfx(string), SetVolumes(music, sfx). Noms UI traduits
//     vers les clips réels : click, powerup, mission, combo, countdown, go…
//   Navigation menus : si GameManager expose SetState(GameState) ou
//     ChangeState(GameState), l'UI l'appelle pour Home/Personnages/Boutique/
//     Missions/Réglages/Aide (jamais pour Playing/Paused/GameOver/Countdown,
//     qui appartiennent au gameplay). Garde anti-récursion incluse.
//   Replis PlayerPrefs : langue, volumes, vibrations, skins possédés/équipés,
//     missions récupérées — l'UI reste fonctionnelle sans les services.
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PereNoelDash
{
    public class UIManager : MonoBehaviour
    {
        // ------------------------------------------------------------------
        // Catalogue boutique (3 tenues par héros, la 1re est gratuite)
        // Ids stables : à stocker tels quels dans SaveData.OwnedSkins.
        // ------------------------------------------------------------------
        private class SkinDef
        {
            public string Id; public HeroId Hero; public int Index; public int Price;
            public string NameFr; public string NameEn;
            public string DescFr; public string DescEn;
            public Color Primary; public Color Secondary; public Color Accent;
            public string Name => Localization.IsFrench ? NameFr : NameEn;
            public string Desc => Localization.IsFrench ? DescFr : DescEn;
        }

        private static readonly SkinDef[] Skins =
        {
            new SkinDef { Id = "niko_classic", Hero = HeroId.Niko, Index = 0, Price = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Le manteau rouge légendaire de Niko.", DescEn = "Niko's legendary red coat.",
                Primary = DesignSystem.Hex(0xD62839), Secondary = DesignSystem.Hex(0x2B6CB0), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "niko_aurora", Hero = HeroId.Niko, Index = 1, Price = 100,
                NameFr = "Aurore boréale", NameEn = "Northern Lights",
                DescFr = "Des reflets polaires qui dansent dans la nuit.", DescEn = "Polar lights dancing through the night.",
                Primary = DesignSystem.Hex(0x0E7C86), Secondary = DesignSystem.Hex(0x37D995), Accent = DesignSystem.ElectricCyan },
            new SkinDef { Id = "niko_iceking", Hero = HeroId.Niko, Index = 2, Price = 250,
                NameFr = "Roi des glaces", NameEn = "Ice King",
                DescFr = "Cristal, or et majesté du Grand Nord.", DescEn = "Crystal, gold and far-north majesty.",
                Primary = DesignSystem.Hex(0xBFE9FF), Secondary = DesignSystem.Hex(0x2B6CB0), Accent = DesignSystem.PremiumGold },

            new SkinDef { Id = "zia_classic", Hero = HeroId.Zia, Index = 0, Price = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Violet électrique, attitude incluse.", DescEn = "Electric purple, attitude included.",
                Primary = DesignSystem.Hex(0x7C3AED), Secondary = DesignSystem.ElectricCyan, Accent = DesignSystem.Hex(0xFF4FD8) },
            new SkinDef { Id = "zia_neonpop", Hero = HeroId.Zia, Index = 1, Price = 100,
                NameFr = "Néon pop", NameEn = "Neon Pop",
                DescFr = "Rose fluo et cyan : impossible à rater.", DescEn = "Hot pink and cyan: impossible to miss.",
                Primary = DesignSystem.Hex(0xFF4FD8), Secondary = DesignSystem.Hex(0x2A1454), Accent = DesignSystem.ElectricCyan },
            new SkinDef { Id = "zia_cyberstar", Hero = HeroId.Zia, Index = 2, Price = 250,
                NameFr = "Cyber étoile", NameEn = "Cyber Star",
                DescFr = "Noir carbone, circuits lumineux, star de la métropole.", DescEn = "Carbon black, glowing circuits, city star.",
                Primary = DesignSystem.Hex(0x16162A), Secondary = DesignSystem.Hex(0xFF4FD8), Accent = DesignSystem.ElectricCyan },

            new SkinDef { Id = "kai_classic", Hero = HeroId.Kai, Index = 0, Price = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Vert jungle et cuir d'explorateur.", DescEn = "Jungle green and explorer leather.",
                Primary = DesignSystem.Hex(0x1F9D66), Secondary = DesignSystem.Hex(0x8B5E34), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "kai_spirit", Hero = HeroId.Kai, Index = 1, Price = 100,
                NameFr = "Esprit de la jungle", NameEn = "Jungle Spirit",
                DescFr = "Feuilles d'émeraude et lumière des lucioles.", DescEn = "Emerald leaves and firefly light.",
                Primary = DesignSystem.Hex(0x14532D), Secondary = DesignSystem.Hex(0xA3E635), Accent = DesignSystem.Hex(0xFDE68A) },
            new SkinDef { Id = "kai_goldenkeeper", Hero = HeroId.Kai, Index = 2, Price = 250,
                NameFr = "Gardien doré", NameEn = "Golden Keeper",
                DescFr = "L'or des trésors cachés, porté avec fierté.", DescEn = "Hidden-treasure gold, worn with pride.",
                Primary = DesignSystem.Hex(0x8B5E34), Secondary = DesignSystem.Hex(0x1F9D66), Accent = DesignSystem.PremiumGold },

            new SkinDef { Id = "amira_classic", Hero = HeroId.Amira, Index = 0, Price = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Orange solaire de championne.", DescEn = "A champion's solar orange.",
                Primary = DesignSystem.Hex(0xF97316), Secondary = DesignSystem.PremiumGold, Accent = DesignSystem.Hex(0x14B8A6) },
            new SkinDef { Id = "amira_sunset", Hero = HeroId.Amira, Index = 1, Price = 100,
                NameFr = "Soleil couchant", NameEn = "Sunset Runner",
                DescFr = "Les couleurs du désert à l'heure dorée.", DescEn = "Desert colors at golden hour.",
                Primary = DesignSystem.Hex(0xE11D63), Secondary = DesignSystem.Hex(0xF97316), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "amira_desertqueen", Hero = HeroId.Amira, Index = 2, Price = 250,
                NameFr = "Reine du désert", NameEn = "Desert Queen",
                DescFr = "Or, turquoise et sable blanc : la royauté des dunes.", DescEn = "Gold, turquoise and white sand: dune royalty.",
                Primary = DesignSystem.PremiumGold, Secondary = DesignSystem.Hex(0x14B8A6), Accent = DesignSystem.SoftWhite },
        };

        // ------------------------------------------------------------------
        // Missions (rotation quotidienne + grands objectifs)
        // ------------------------------------------------------------------
        private enum MissionKind { Gifts, Stars, Distance, Score, Runs, Combo }

        private class MissionDef
        {
            public string Id; public MissionKind Kind; public int Target; public int Reward; public bool Daily;
            public string TitleKey
            {
                get
                {
                    switch (Kind)
                    {
                        case MissionKind.Gifts: return "mission_gifts";
                        case MissionKind.Stars: return "mission_stars";
                        case MissionKind.Distance: return "mission_distance";
                        case MissionKind.Score: return "mission_score";
                        case MissionKind.Runs: return "mission_runs";
                        default: return "mission_combo";
                    }
                }
            }
        }

        private static List<MissionDef> DailyMissions()
        {
            var pool = new[]
            {
                new MissionDef { Id = "d_gifts", Kind = MissionKind.Gifts, Target = 25, Reward = 30, Daily = true },
                new MissionDef { Id = "d_stars", Kind = MissionKind.Stars, Target = 15, Reward = 30, Daily = true },
                new MissionDef { Id = "d_distance", Kind = MissionKind.Distance, Target = 800, Reward = 40, Daily = true },
                new MissionDef { Id = "d_score", Kind = MissionKind.Score, Target = 5000, Reward = 40, Daily = true },
                new MissionDef { Id = "d_runs", Kind = MissionKind.Runs, Target = 3, Reward = 25, Daily = true },
                new MissionDef { Id = "d_combo", Kind = MissionKind.Combo, Target = 5, Reward = 50, Daily = true },
            };
            int offset = DateTime.Now.DayOfYear % pool.Length;
            var result = new List<MissionDef>();
            for (int i = 0; i < 3; i++) result.Add(pool[(offset + i * 2) % pool.Length]);
            return result;
        }

        private static readonly MissionDef[] LongTermMissions =
        {
            new MissionDef { Id = "lt_gifts", Kind = MissionKind.Gifts, Target = 500, Reward = 200 },
            new MissionDef { Id = "lt_distance", Kind = MissionKind.Distance, Target = 3000, Reward = 250 },
            new MissionDef { Id = "lt_score", Kind = MissionKind.Score, Target = 25000, Reward = 300 },
        };

        /// <summary>Vue unifiée d'une mission (réelle MissionManager ou repli local).</summary>
        private class MissionView
        {
            public string Id; public string Title; public int Target; public int Progress;
            public int Reward; public bool Daily; public bool Claimed; public bool Real;
            public bool Done => Progress >= Target;
        }

        /// <summary>
        /// Missions à afficher : celles du MissionManager réel si disponible
        /// (réclamables d'abord, puis plus proches d'être terminées),
        /// sinon définitions locales de repli.
        /// </summary>
        private List<MissionView> MissionViews(bool daily, int max)
        {
            var views = new List<MissionView>();
            object manager = ServiceObject("Missions");
            var missions = manager != null
                ? GetMember(manager, "Missions") as System.Collections.IEnumerable
                : null;
            if (missions != null)
            {
                foreach (object mission in missions)
                {
                    bool isDaily = GetBoolMember(mission, "IsDaily") ?? false;
                    if (isDaily != daily) continue;
                    string title = Localization.IsFrench
                        ? GetStringMember(mission, "TitleFr")
                        : GetStringMember(mission, "TitleEn");
                    views.Add(new MissionView
                    {
                        Id = GetStringMember(mission, "Id"),
                        Title = title ?? string.Empty,
                        Target = GetIntMember(mission, "Target") ?? 0,
                        Progress = GetIntMember(mission, "Progress") ?? 0,
                        Reward = GetIntMember(mission, "RewardStars", "Reward") ?? 0,
                        Daily = isDaily,
                        Claimed = GetBoolMember(mission, "Claimed") ?? false,
                        Real = true,
                    });
                }
            }
            if (views.Count == 0)
            {
                List<MissionDef> fallback = daily
                    ? DailyMissions()
                    : new List<MissionDef>(LongTermMissions);
                foreach (MissionDef def in fallback)
                {
                    views.Add(new MissionView
                    {
                        Id = def.Id,
                        Title = Localization.T(def.TitleKey, FormatNumber(def.Target)),
                        Target = def.Target,
                        Progress = MissionProgress(def),
                        Reward = def.Reward,
                        Daily = def.Daily,
                        Claimed = IsMissionClaimed(def),
                        Real = false,
                    });
                }
            }
            views.Sort((a, b) =>
            {
                int rankA = a.Done && !a.Claimed ? 0 : a.Claimed ? 2 : 1;
                int rankB = b.Done && !b.Claimed ? 0 : b.Claimed ? 2 : 1;
                if (rankA != rankB) return rankA.CompareTo(rankB);
                float ratioA = a.Target > 0 ? a.Progress / (float)a.Target : 1f;
                float ratioB = b.Target > 0 ? b.Progress / (float)b.Target : 1f;
                return ratioB.CompareTo(ratioA);
            });
            if (views.Count > max) views.RemoveRange(max, views.Count - max);
            return views;
        }

        // ------------------------------------------------------------------
        // État interne
        // ------------------------------------------------------------------
        private GameManager _game;
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private readonly Dictionary<GameState, RectTransform> _screens = new Dictionary<GameState, RectTransform>();
        private readonly Dictionary<GameState, CanvasGroup> _screenGroups = new Dictionary<GameState, CanvasGroup>();
        private GameState _current = GameState.Boot;
        private GameState _previousMenu = GameState.Home;
        private bool _built;
        private bool _notifyingGame;
        private bool _continueUsed;
        private bool _languageSubscribed;
        private readonly List<GameState> _returnStack = new List<GameState>();

        public GameState CurrentScreen => _current;

        // Références rafraîchies dynamiquement
        private readonly List<Text> _starBalanceTexts = new List<Text>();
        private readonly List<Text> _giftBalanceTexts = new List<Text>();
        private Text _homeHeroName, _homeTrackName, _homeBestScore;
        private RectTransform _homeHeroAvatarHost;
        private readonly List<UiGauge> _homeMissionGauges = new List<UiGauge>();
        private readonly List<Text> _homeMissionLabels = new List<Text>();
        private readonly List<Text> _homeMissionProgress = new List<Text>();

        private readonly List<Image> _heroCardOutlines = new List<Image>();
        private readonly List<RectTransform> _heroCardBadges = new List<RectTransform>();
        private Text _selectPreviewName, _selectPreviewTrack;
        private Button _chooseButton, _playWithButton;

        private RectTransform _shopContent;
        private readonly List<Button> _shopHeroTabs = new List<Button>();
        private HeroId _shopHero = HeroId.Niko;

        private RectTransform _missionsContent, _statsContent;
        private Button _missionsTabButton, _statsTabButton;
        private bool _statsTabActive;

        // HUD
        private Text _hudScore, _hudDistance, _hudGifts, _hudStars, _hudCombo;
        private RectTransform _hudComboBadge;
        private Image _abilityRing;
        private Text _abilityIcon, _abilityChargeLabel;
        private RectTransform _abilityReadyBadge;
        private UiPulse _abilityPulse;
        private int _lastScore = -1, _lastCombo = -1, _lastZone;
        private bool _lastAbilityReady;
        private float _lastDistance;

        // Game over
        private Text _goCause, _goScore, _goRecord, _goDistance, _goGifts, _goStars;
        private RectTransform _goRecordBadge, _goMissionsHost;
        private Button _continueButton;

        // Overlays
        private RectTransform _phraseBubble;
        private Text _phraseText;
        private Coroutine _phraseRoutine;
        private RectTransform _banner;
        private Text _bannerText;
        private Coroutine _bannerRoutine;
        private RectTransform _toast;
        private Text _toastText;
        private Coroutine _toastRoutine;
        private Text _countdownText;
        private Coroutine _countdownRoutine;
        private UiGauge _bootGauge;

        private int ContinueCostValue => _game != null ? _game.ContinueCost : 25;

        // ==================================================================
        // Cycle de vie / API publique
        // ==================================================================
        public void Initialize(GameManager game)
        {
            _game = game;
            LoadLanguagePreference();
            EnsureBuilt();
            // Priorité Niko : si une sauvegarde pointe sur un héros « Bientôt »,
            // on resélectionne le héros jouable.
            if (_game != null && !IsHeroPlayable(_game.CurrentHero))
                SelectHero(HeroId.Niko);
            RefreshAll();
        }

        private void Awake()
        {
            if (!_languageSubscribed)
            {
                Localization.Changed += OnLanguageChanged;
                _languageSubscribed = true;
            }
            if (_game == null)
            {
                // Repli : le bootstrap peut aussi poser le GameManager dans la scène.
                _game = FindObjectOfType<GameManager>();
            }
            LoadLanguagePreference();
            EnsureBuilt();
        }

        private void OnDestroy()
        {
            if (_languageSubscribed) Localization.Changed -= OnLanguageChanged;
            _languageSubscribed = false;
        }

        private void Update()
        {
            if (!_built) return;
            if (_current == GameState.Playing || _current == GameState.Countdown)
                RefreshHud();
            if (_current == GameState.Boot && _bootGauge != null)
                _bootGauge.Set01(0.15f + 0.85f * Mathf.PingPong(Time.unscaledTime * 0.45f, 1f));

            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
        }

        private void HandleBack()
        {
            switch (_current)
            {
                case GameState.Playing: PauseGame(); break;
                case GameState.Paused: ResumeGame(); break;
                case GameState.Settings:
                case GameState.Help: GoBack(); PlaySfx("ui_back"); break;
                case GameState.CharacterSelect:
                case GameState.Shop:
                case GameState.Missions: ShowScreen(GameState.Home); PlaySfx("ui_back"); break;
            }
        }

        /// <summary>Retour depuis Réglages/Aide vers l'écran d'origine (pile).</summary>
        private void GoBack()
        {
            GameState target = GameState.Home;
            if (_returnStack.Count > 0)
            {
                target = _returnStack[_returnStack.Count - 1];
                _returnStack.RemoveAt(_returnStack.Count - 1);
            }
            if (target == GameState.Boot || target == GameState.Countdown)
                target = GameState.Home;
            ShowScreen(target);
        }

        /// <summary>Affiche un écran (fondu d'entrée, rafraîchissement des données).</summary>
        public void ShowScreen(GameState state)
        {
            EnsureBuilt();
            if (state != GameState.Settings && state != GameState.Help &&
                state != GameState.Playing && state != GameState.Paused &&
                state != GameState.Countdown && state != GameState.GameOver)
                _previousMenu = state;
            if ((state == GameState.Settings || state == GameState.Help) && _current != state)
                _returnStack.Add(_current);
            if (state == GameState.Playing) _continueUsed = false;

            _current = state;
            foreach (KeyValuePair<GameState, RectTransform> pair in _screens)
            {
                bool active = pair.Key == state;
                if (pair.Value != null && pair.Value.gameObject.activeSelf != active)
                    pair.Value.gameObject.SetActive(active);
            }

            if (state == GameState.GameOver && _phraseBubble != null)
                _phraseBubble.gameObject.SetActive(false);

            switch (state)
            {
                case GameState.Home: RefreshHome(); break;
                case GameState.CharacterSelect: RefreshCharacterSelect(); break;
                case GameState.Shop: RefreshShop(); break;
                case GameState.Missions: RefreshMissionsScreen(); break;
                case GameState.GameOver: RefreshGameOver(); break;
                case GameState.Playing:
                case GameState.Countdown: RefreshHud(); break;
            }
            RefreshBalances();

            CanvasGroup group;
            if (_screenGroups.TryGetValue(state, out group) && group != null && isActiveAndEnabled)
                StartCoroutine(UiFactory.FadeIn(group));

            NotifyGameOfMenuState(state);
        }

        /// <summary>Compte à rebours 3-2-1-GO animé, puis callback (démarrage course).</summary>
        public void ShowCountdown(Action onDone)
        {
            EnsureBuilt();
            ShowScreen(GameState.Countdown);
            if (_countdownRoutine != null) StopCoroutine(_countdownRoutine);
            _countdownRoutine = StartCoroutine(CountdownRoutine(onDone));
        }

        /// <summary>Bulle de phrase du héros (bas-gauche, auto-masquée).</summary>
        public void ShowPhrase(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return;
            EnsureBuilt();
            // Game over : la cause du crash est déjà dans la carte, pas de bulle par-dessus les boutons.
            if (_current == GameState.GameOver) return;
            if (_phraseBubble == null) return;
            _phraseText.text = phrase;
            _phraseBubble.gameObject.SetActive(true);
            if (_phraseRoutine != null) StopCoroutine(_phraseRoutine);
            _phraseRoutine = StartCoroutine(PhraseRoutine());
        }

        /// <summary>Bannière centrale (nouvelle zone, vitesse, événement).</summary>
        public void ShowBanner(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            EnsureBuilt();
            if (_banner == null) return;
            _bannerText.text = message;
            _banner.gameObject.SetActive(true);
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(BannerRoutine());
        }

        /// <summary>Petit message de confirmation en haut de l'écran.</summary>
        public void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            EnsureBuilt();
            if (_toast == null) return;
            _toastText.text = message;
            _toast.gameObject.SetActive(true);
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine());
        }

        /// <summary>Ouvre l'écran Missions directement sur l'onglet Statistiques.</summary>
        public void ShowStats()
        {
            _statsTabActive = true;
            ShowScreen(GameState.Missions);
        }

        // ==================================================================
        // Construction du Canvas + écrans
        // ==================================================================
        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            if (FindObjectOfType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                eventSystem.transform.SetParent(transform, false);
            }

            var canvasGo = new GameObject("UICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _safeRoot = UiFactory.Stretch(canvasGo.transform, "SafeArea");
            _safeRoot.gameObject.AddComponent<UiSafeArea>();

            BuildScreens();
        }

        private void OnLanguageChanged()
        {
            if (!_built || _safeRoot == null) return;
            GameState restore = _current;
            for (int i = _safeRoot.childCount - 1; i >= 0; i--)
                Destroy(_safeRoot.GetChild(i).gameObject);
            _screens.Clear();
            _screenGroups.Clear();
            _starBalanceTexts.Clear();
            _giftBalanceTexts.Clear();
            _homeMissionGauges.Clear();
            _homeMissionLabels.Clear();
            _homeMissionProgress.Clear();
            _heroCardOutlines.Clear();
            _heroCardBadges.Clear();
            _shopHeroTabs.Clear();
            _lastScore = -1;
            _lastCombo = -1;
            BuildScreens();
            ShowScreen(restore);
        }

        private RectTransform NewScreen(GameState state)
        {
            RectTransform rt = UiFactory.Stretch(_safeRoot, "Screen_" + state);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            _screens[state] = rt;
            _screenGroups[state] = group;
            rt.gameObject.SetActive(false);
            return rt;
        }

        private void BuildScreens()
        {
            BuildBootScreen(NewScreen(GameState.Boot));
            BuildHomeScreen(NewScreen(GameState.Home));
            BuildCharacterSelectScreen(NewScreen(GameState.CharacterSelect));
            BuildShopScreen(NewScreen(GameState.Shop));
            BuildMissionsScreen(NewScreen(GameState.Missions));
            BuildSettingsScreen(NewScreen(GameState.Settings));
            BuildHelpScreen(NewScreen(GameState.Help));
            BuildHudScreen(NewScreen(GameState.Playing));
            BuildPauseScreen(NewScreen(GameState.Paused));
            BuildGameOverScreen(NewScreen(GameState.GameOver));
            BuildCountdownScreen(NewScreen(GameState.Countdown));
            BuildOverlays();
            RefreshAll();
        }

        private void RefreshAll()
        {
            RefreshBalances();
            RefreshHome();
            RefreshCharacterSelect();
            RefreshHud();
        }

        // ------------------------------------------------------------------
        // Éléments communs
        // ------------------------------------------------------------------
        private void AddBalances(RectTransform screen, bool withSettingsAndHelp)
        {
            Text stars = UiFactory.BalancePill(screen, "StarsBalance", "★", DesignSystem.PremiumGold,
                0f, 1f, 165f, -72f, 270f, 88f);
            _starBalanceTexts.Add(stars);
            Text gifts = UiFactory.GiftBalancePill(screen, "GiftsBalance",
                0f, 1f, 455f, -72f, 270f, 88f);
            _giftBalanceTexts.Add(gifts);

            if (withSettingsAndHelp)
            {
                UiFactory.IconButtonAt(screen, "HelpButton", "?", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                    DesignSystem.ElectricCyan, 1f, 1f, -196f, -72f, 96f, 58,
                    () => { PlaySfx("ui_click"); ShowScreen(GameState.Help); });
                UiFactory.IconButtonAt(screen, "SettingsButton", "⚙", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                    DesignSystem.SoftWhite, 1f, 1f, -76f, -72f, 96f, 54,
                    () => { PlaySfx("ui_click"); ShowScreen(GameState.Settings); });
            }
        }

        private void AddHeader(RectTransform screen, string titleKey, Action onBack)
        {
            UiFactory.TopGradient(screen, 340f, 0.75f);
            UiFactory.IconButtonAt(screen, "BackButton", "‹", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                DesignSystem.SoftWhite, 0f, 1f, 76f, -82f, 96f, 72,
                () => { PlaySfx("ui_back"); onBack?.Invoke(); });
            Text title = UiFactory.LabelAt(screen, "Title", Localization.T(titleKey), 76, DesignSystem.SoftWhite,
                0.5f, 1f, 30f, -84f, 760f, 110f);
            UiFactory.AddShadow(title, 0f, -5f, 0.5f);
        }

        private void AddBottomNav(RectTransform screen, GameState active)
        {
            RectTransform bar = UiFactory.Rect(screen, "BottomNav", 0.5f, 0f, 0f, 82f, 1000f, 144f);
            UiFactory.Panel(bar, "BarBg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f), 48);

            AddNavItem(bar, "NavCharacters", "☺", Localization.T("nav_characters"), -375f,
                active == GameState.CharacterSelect, () => ShowScreen(GameState.CharacterSelect));
            AddNavItem(bar, "NavShop", "★", Localization.T("nav_shop"), -125f,
                active == GameState.Shop, () => ShowScreen(GameState.Shop));
            AddNavItem(bar, "NavMissions", "✓", Localization.T("nav_missions"), 125f,
                active == GameState.Missions && !_statsTabActive,
                () => { _statsTabActive = false; ShowScreen(GameState.Missions); });
            AddNavItem(bar, "NavStats", "▦", Localization.T("nav_stats"), 375f,
                active == GameState.Missions && _statsTabActive, ShowStats);
        }

        private void AddNavItem(RectTransform bar, string name, string glyph, string label, float posX, bool active, Action onClick)
        {
            RectTransform item = UiFactory.Rect(bar, name, 0.5f, 0.5f, posX, 0f, 230f, 134f);
            if (active)
                UiFactory.Panel(item, "ActiveBg", DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f), 40);
            Text icon = UiFactory.LabelAt(item, "Icon", glyph, 56,
                active ? DesignSystem.ElectricCyan : DesignSystem.MutedBlue, 0.5f, 0.5f, 0f, 28f, 120f, 70f);
            Text text = UiFactory.LabelAt(item, "Label", label, 34,
                active ? DesignSystem.SoftWhite : DesignSystem.MutedBlue, 0.5f, 0.5f, 0f, -38f, 230f, 50f);
            UiFactory.AddShadow(icon, 0f, -3f, 0.4f);
            UiFactory.AddShadow(text, 0f, -3f, 0.4f);
            UiFactory.TapArea(item, () => { PlaySfx("ui_click"); onClick?.Invoke(); });
        }

        // ==================================================================
        // Écran : démarrage
        // ==================================================================
        private void BuildBootScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.92f);
            HeroDefinition hero = GameCatalog.Hero(HeroId.Niko);
            RectTransform avatar = UiFactory.HeroAvatar(screen, "BootHero", hero, 0.5f, 0.5f, 0f, 300f, 420f);
            avatar.gameObject.AddComponent<UiFloaty>();
            Text title = UiFactory.LabelAt(screen, "BootTitle",
                Localization.T("game_title_top") + " " + Localization.T("game_title_bottom"),
                96, DesignSystem.SoftWhite, 0.5f, 0.5f, 0f, -40f, 980f, 130f);
            UiFactory.AddShadow(title, 0f, -6f, 0.55f);
            _bootGauge = UiFactory.ProgressBar(screen, "BootGauge", DesignSystem.PremiumGold,
                0.5f, 0.5f, 0f, -190f, 620f, 34f);
            UiFactory.LabelAt(screen, "BootLoading", Localization.T("loading"), 42, DesignSystem.MutedBlue,
                0.5f, 0.5f, 0f, -275f, 900f, 70f);
        }

        // ==================================================================
        // Écran : accueil (héros 3D visible au centre)
        // ==================================================================
        private void BuildHomeScreen(RectTransform screen)
        {
            UiFactory.TopGradient(screen, 760f, 0.72f);
            UiFactory.BottomGradient(screen, 1080f, 0.88f);
            AddBalances(screen, withSettingsAndHelp: true);

            // Titre
            RectTransform titleHost = UiFactory.Rect(screen, "TitleHost", 0.5f, 1f, 0f, -300f, 1000f, 330f);
            titleHost.gameObject.AddComponent<UiFloaty>().Amplitude = 7f;
            Text titleTop = UiFactory.LabelAt(titleHost, "TitleTop", Localization.T("game_title_top"),
                118, DesignSystem.SoftWhite, 0.5f, 0.5f, 0f, 78f, 1000f, 150f);
            UiFactory.AddOutline(titleTop, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.85f), 3f);
            UiFactory.AddShadow(titleTop, 0f, -7f, 0.55f);
            Text titleBottom = UiFactory.LabelAt(titleHost, "TitleBottom", Localization.T("game_title_bottom"),
                150, DesignSystem.PremiumGold, 0.5f, 0.5f, 0f, -72f, 1000f, 180f);
            UiFactory.AddOutline(titleBottom, DesignSystem.WithAlpha(DesignSystem.Hex(0x8A4B00), 0.9f), 3f);
            UiFactory.AddShadow(titleBottom, 0f, -8f, 0.55f);
            RectTransform taglineBg = UiFactory.Rect(screen, "TaglineBg", 0.5f, 1f, 0f, -502f, 920f, 80f);
            UiFactory.OutlinePanel(taglineBg, "Bg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.96f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.65f), 36, 4f);
            Text tagline = UiFactory.LabelAt(screen, "Tagline", Localization.T("game_tagline"),
                44, DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -464f, 900f, 76f);
            UiFactory.AddShadow(tagline, 0f, -4f, 0.5f);

            // Chip héros / circuit sélectionnés (centre bas, sous le héros 3D)
            RectTransform chip = UiFactory.Rect(screen, "HeroChip", 0.5f, 0f, 0f, 778f, 860f, 140f);
            UiFactory.OutlinePanel(chip, "ChipBg", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f), DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f), 64, 4f);
            _homeHeroAvatarHost = UiFactory.Rect(chip, "AvatarHost", 0f, 0.5f, 78f, 0f, 118f, 118f);
            _homeHeroName = UiFactory.LabelAt(chip, "HeroName", string.Empty, 52, DesignSystem.SoftWhite,
                0f, 0.5f, 165f, 30f, 600f, 64f, TextAnchor.MiddleLeft);
            _homeTrackName = UiFactory.LabelAt(chip, "TrackName", string.Empty, 36, DesignSystem.ElectricCyan,
                0f, 0.5f, 165f, -34f, 600f, 54f, TextAnchor.MiddleLeft);
            UiFactory.LabelAt(chip, "Chevron", "›", 72, DesignSystem.PremiumGold,
                1f, 0.5f, -52f, 4f, 70f, 90f);
            UiFactory.TapArea(chip, () => { PlaySfx("ui_click"); ShowScreen(GameState.CharacterSelect); });

            // Missions du jour (carte compacte)
            RectTransform missionsCard = UiFactory.Rect(screen, "DailyMissions", 0.5f, 0f, 0f, 548f, 940f, 300f);
            UiFactory.OutlinePanel(missionsCard, "CardBg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.90f), DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.45f), 44, 4f);
            Text missionsTitle = UiFactory.LabelAt(missionsCard, "Title", "★  " + Localization.T("daily_missions"),
                46, DesignSystem.PremiumGold, 0f, 1f, 44f, -48f, 700f, 64f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(missionsTitle, 0f, -3f, 0.45f);
            UiFactory.LabelAt(missionsCard, "Chevron", "›", 64, DesignSystem.MutedBlue,
                1f, 1f, -48f, -50f, 60f, 70f);

            List<MissionDef> daily = DailyMissions();
            for (int i = 0; i < daily.Count; i++)
            {
                float y = -106f - i * 60f;
                Text label = UiFactory.LabelAt(missionsCard, "MissionLabel" + i, string.Empty, 38,
                    DesignSystem.SoftWhite, 0f, 1f, 44f, y, 560f, 54f, TextAnchor.MiddleLeft);
                Text progress = UiFactory.LabelAt(missionsCard, "MissionProgress" + i, string.Empty, 36,
                    DesignSystem.MutedBlue, 1f, 1f, -44f, y, 260f, 54f, TextAnchor.MiddleRight);
                UiGauge gauge = UiFactory.ProgressBar(missionsCard, "MissionGauge" + i, DesignSystem.SuccessGreen,
                    0.5f, 1f, 0f, y - 40f, 852f, 16f);
                _homeMissionLabels.Add(label);
                _homeMissionProgress.Add(progress);
                _homeMissionGauges.Add(gauge);
            }
            UiFactory.TapArea(missionsCard, () =>
            {
                PlaySfx("ui_click");
                _statsTabActive = false;
                ShowScreen(GameState.Missions);
            });

            // Gros bouton JOUER (halo doré pulsant derrière)
            RectTransform playGlow = UiFactory.Rect(screen, "PlayGlow", 0.5f, 0f, 0f, 302f, 740f, 196f);
            UiFactory.Panel(playGlow, "GlowBg",
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.35f), 98);
            playGlow.gameObject.AddComponent<UiPulse>().Amplitude = 0.06f;
            Button play = UiFactory.ButtonAt(screen, "PlayButton", "▶  " + Localization.T("play"),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 302f, 680f, 152f, 84, StartRun, radius: 76);
            play.gameObject.AddComponent<UiPulse>();

            _homeBestScore = UiFactory.LabelAt(screen, "BestScore", string.Empty, 40, DesignSystem.SoftWhite,
                0.5f, 0f, 0f, 192f, 800f, 54f);
            UiFactory.AddShadow(_homeBestScore, 0f, -3f, 0.45f);

            AddBottomNav(screen, GameState.Home);
        }

        private void RefreshHome()
        {
            HeroId heroId = SelectedHeroId();
            HeroDefinition hero = GameCatalog.Hero(heroId);
            TrackDefinition track = GameCatalog.Track(SelectedTrackId());

            if (_homeHeroName != null) _homeHeroName.text = hero.DisplayName + " · " + hero.Archetype;
            if (_homeTrackName != null)
                _homeTrackName.text = (Localization.IsFrench ? track.DisplayNameFr : track.DisplayNameEn)
                    + "  —  " + Localization.T("tap_to_change_hero");
            if (_homeHeroAvatarHost != null)
            {
                for (int i = _homeHeroAvatarHost.childCount - 1; i >= 0; i--)
                    Destroy(_homeHeroAvatarHost.GetChild(i).gameObject);
                SkinDef skin = EquippedSkin(heroId);
                UiFactory.HeroAvatar(_homeHeroAvatarHost, "Avatar", hero, 0.5f, 0.5f, 0f, 0f, 118f,
                    skin.Primary, skin.Secondary, skin.Accent);
            }
            if (_homeBestScore != null)
                _homeBestScore.text = "★ " + Localization.T("best_score", FormatNumber(BestScore()));

            List<MissionView> daily = MissionViews(daily: true, max: 3);
            for (int i = 0; i < daily.Count && i < _homeMissionLabels.Count; i++)
            {
                MissionView mission = daily[i];
                int progress = mission.Progress;
                bool done = mission.Done;
                if (_homeMissionLabels[i] != null)
                {
                    _homeMissionLabels[i].text = (done ? "✓ " : string.Empty) + mission.Title;
                    _homeMissionLabels[i].color = done ? DesignSystem.SuccessGreen : DesignSystem.SoftWhite;
                }
                if (_homeMissionProgress[i] != null)
                    _homeMissionProgress[i].text = FormatNumber(Mathf.Min(progress, mission.Target))
                        + " / " + FormatNumber(mission.Target);
                if (_homeMissionGauges[i] != null)
                {
                    _homeMissionGauges[i].SetColor(done ? DesignSystem.PremiumGold : DesignSystem.SuccessGreen);
                    _homeMissionGauges[i].Set01(mission.Target > 0 ? progress / (float)mission.Target : 1f);
                }
            }
        }

        // ==================================================================
        // Écran : sélection des personnages (héros 3D visible en haut)
        // ==================================================================
        private void BuildCharacterSelectScreen(RectTransform screen)
        {
            UiFactory.TopGradient(screen, 560f, 0.78f);
            UiFactory.BottomGradient(screen, 1500f, 0.92f);
            AddHeader(screen, "choose_hero", () => ShowScreen(GameState.Home));

            // Nom du héros affiché en 3D derrière l'UI
            _selectPreviewName = UiFactory.LabelAt(screen, "PreviewName", string.Empty, 92,
                DesignSystem.SoftWhite, 0.5f, 1f, 0f, -232f, 900f, 120f);
            UiFactory.AddOutline(_selectPreviewName, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.85f), 3f);
            UiFactory.AddShadow(_selectPreviewName, 0f, -6f, 0.55f);
            _selectPreviewTrack = UiFactory.LabelAt(screen, "PreviewTrack", string.Empty, 44,
                DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -322f, 900f, 64f);
            UiFactory.AddShadow(_selectPreviewTrack, 0f, -4f, 0.5f);

            // 4 cartes héros (2x2)
            for (int i = 0; i < GameCatalog.Heroes.Length; i++)
            {
                HeroDefinition hero = GameCatalog.Heroes[i];
                float posX = (i % 2 == 0) ? -248f : 248f;
                float posY = (i < 2) ? 168f : -392f;
                BuildHeroCard(screen, hero, posX, posY);
            }

            _chooseButton = UiFactory.ButtonAt(screen, "ChooseButton", Localization.T("choose"),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 0f, -248f, 118f, 452f, 150f, 56, ChooseSelectedHero, radius: 75);
            _playWithButton = UiFactory.ButtonAt(screen, "PlayWithButton", Localization.T("play"),
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 0f, 248f, 118f, 452f, 150f, 52, StartRun, radius: 75);
        }

        private void BuildHeroCard(RectTransform screen, HeroDefinition hero, float posX, float posY)
        {
            RectTransform card = UiFactory.Rect(screen, "HeroCard_" + hero.Id, 0.5f, 0.5f, posX, posY, 464f, 528f);
            Image outline = UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 44, 5f);
            _heroCardOutlines.Add(outline);

            SkinDef skin = EquippedSkin(hero.Id);
            UiFactory.HeroAvatar(card, "Avatar", hero, 0.5f, 1f, 0f, -118f, 190f,
                skin.Primary, skin.Secondary, skin.Accent);

            Text name = UiFactory.LabelAt(card, "Name", hero.DisplayName, 60, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -252f, 420f, 76f);
            UiFactory.AddShadow(name, 0f, -4f, 0.5f);
            UiFactory.LabelAt(card, "Archetype", hero.Archetype.ToUpperInvariant(), 34, hero.AccentColor,
                0.5f, 1f, 0f, -306f, 420f, 48f);
            UiFactory.LabelAt(card, "Personality",
                Localization.IsFrench ? hero.PersonalityFr : hero.PersonalityEn,
                31, DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                0.5f, 1f, 0f, -378f, 408f, 96f, TextAnchor.UpperCenter, bold: false);

            TrackDefinition track = GameCatalog.Track(hero.Track);
            UiFactory.LabelAt(card, "Track",
                "◆ " + (Localization.IsFrench ? track.DisplayNameFr : track.DisplayNameEn),
                34, DesignSystem.ElectricCyan, 0.5f, 0f, 0f, 92f, 420f, 48f);
            UiFactory.LabelAt(card, "Ability",
                "★ " + (Localization.IsFrench ? hero.AbilityNameFr : hero.AbilityNameEn)
                    + " — " + (Localization.IsFrench ? hero.AbilityDescriptionFr : hero.AbilityDescriptionEn),
                30, DesignSystem.PremiumGold, 0.5f, 0f, 0f, 42f, 416f, 64f, TextAnchor.UpperCenter, bold: false);

            bool playable = IsHeroPlayable(hero.Id);
            if (!playable)
            {
                // Carte d'aperçu « Bientôt » : voile + badge, non sélectionnable.
                RectTransform veil = UiFactory.Stretch(card, "SoonVeil");
                Image veilImage = veil.gameObject.AddComponent<Image>();
                veilImage.sprite = UiFactory.RoundedSprite(44);
                veilImage.type = Image.Type.Sliced;
                veilImage.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.48f);
                veilImage.raycastTarget = false;
            }
            RectTransform badge = UiFactory.Badge(card, "StateBadge",
                playable ? "▶ " + Localization.T("playable") : "★ " + Localization.T("soon").ToUpperInvariant(),
                playable ? DesignSystem.SuccessGreen : DesignSystem.PremiumGold,
                DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -34f, 320f, 62f, 34);
            if (playable) badge.gameObject.AddComponent<UiPulse>().Amplitude = 0.03f;
            _heroCardBadges.Add(badge);

            HeroId captured = hero.Id;
            UiFactory.TapArea(card, () => SelectHero(captured));
        }

        private void RefreshCharacterSelect()
        {
            HeroId selected = SelectedHeroId();
            HeroDefinition hero = GameCatalog.Hero(selected);
            TrackDefinition track = GameCatalog.Track(hero.Track);
            if (_selectPreviewName != null) _selectPreviewName.text = hero.DisplayName;
            if (_selectPreviewTrack != null)
                _selectPreviewTrack.text = Localization.T("track_label") + " : "
                    + (Localization.IsFrench ? track.DisplayNameFr : track.DisplayNameEn);
            for (int i = 0; i < _heroCardOutlines.Count; i++)
            {
                bool isSelected = (HeroId)i == selected;
                if (_heroCardOutlines[i] != null)
                    _heroCardOutlines[i].color = isSelected
                        ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f);
                if (i < _heroCardBadges.Count && _heroCardBadges[i] != null)
                    _heroCardBadges[i].gameObject.SetActive(true); // JOUABLE / BIENTÔT toujours visibles
            }
            if (_playWithButton != null)
            {
                Text label = _playWithButton.GetComponentInChildren<Text>();
                if (label != null) label.text = "▶ " + Localization.T("play_with", hero.DisplayName.ToUpperInvariant());
            }
        }

        private void ChooseSelectedHero()
        {
            PlaySfx("equip");
            HeroDefinition hero = GameCatalog.Hero(SelectedHeroId());
            ShowScreen(GameState.Home);
            ShowToast(Localization.T("toast_hero_chosen", hero.DisplayName));
        }

        // ==================================================================
        // Écran : boutique (aperçu = héros 3D affiché derrière, en haut)
        // ==================================================================
        private void BuildShopScreen(RectTransform screen)
        {
            UiFactory.TopGradient(screen, 700f, 0.80f);
            UiFactory.BottomGradient(screen, 1380f, 0.94f);
            AddHeader(screen, "shop_title", () => ShowScreen(GameState.Home));
            Text subtitle = UiFactory.LabelAt(screen, "Subtitle", Localization.T("shop_subtitle"),
                42, DesignSystem.MutedBlue, 0.5f, 1f, 0f, -178f, 900f, 60f);
            UiFactory.AddShadow(subtitle, 0f, -3f, 0.45f);

            Text stars = UiFactory.BalancePill(screen, "ShopStars", "★", DesignSystem.PremiumGold,
                0.5f, 1f, -150f, -268f, 270f, 88f);
            _starBalanceTexts.Add(stars);
            Text gifts = UiFactory.GiftBalancePill(screen, "ShopGifts",
                0.5f, 1f, 150f, -268f, 270f, 88f);
            _giftBalanceTexts.Add(gifts);

            // Onglets héros : toucher un onglet sélectionne le héros affiché en 3D.
            for (int i = 0; i < GameCatalog.Heroes.Length; i++)
            {
                HeroDefinition hero = GameCatalog.Heroes[i];
                float posX = -375f + i * 250f;
                RectTransform tab = UiFactory.Rect(screen, "ShopTab_" + hero.Id, 0.5f, 1f, posX, -452f, 232f, 196f);
                Image bg = UiFactory.Panel(tab, "TabBg", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f), 40);
                SkinDef skin = EquippedSkin(hero.Id);
                UiFactory.HeroAvatar(tab, "Avatar", hero, 0.5f, 0.5f, 0f, 26f, 118f,
                    skin.Primary, skin.Secondary, skin.Accent);
                UiFactory.LabelAt(tab, "Name", hero.DisplayName, 40, DesignSystem.SoftWhite,
                    0.5f, 0.5f, 0f, -68f, 220f, 54f);
                if (!IsHeroPlayable(hero.Id))
                {
                    UiFactory.Badge(tab, "SoonBadge", Localization.T("soon").ToUpperInvariant(),
                        DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                        0.5f, 1f, 0f, -24f, 210f, 52f, 30);
                }
                HeroId captured = hero.Id;
                Button button = UiFactory.TapArea(tab, () =>
                {
                    if (!IsHeroPlayable(captured))
                    {
                        // Aperçu seulement : on n'envoie pas ce héros au gameplay.
                        PlaySfx("error");
                        ShowToast(GameCatalog.Hero(captured).DisplayName + " — " + Localization.T("soon_desc"));
                        return;
                    }
                    _shopHero = captured;
                    SelectHero(captured); // aperçu 3D = héros sélectionné
                    RefreshShop();
                });
                button.targetGraphic = bg;
                _shopHeroTabs.Add(button);
            }

            _shopContent = UiFactory.Rect(screen, "ShopContent", 0.5f, 0.5f, 0f, -330f, 1000f, 1020f);
            AddBottomNav(screen, GameState.Shop);
        }

        private void RefreshShop()
        {
            if (_shopContent == null) return;
            _shopHero = SelectedHeroId(); // Niko tant que les autres héros sont « Bientôt »
            for (int i = 0; i < _shopHeroTabs.Count; i++)
            {
                if (_shopHeroTabs[i] == null) continue;
                Image bg = _shopHeroTabs[i].targetGraphic as Image;
                if (bg != null)
                    bg.color = (HeroId)i == _shopHero
                        ? DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.38f)
                        : DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f);
            }

            for (int i = _shopContent.childCount - 1; i >= 0; i--)
                Destroy(_shopContent.GetChild(i).gameObject);

            HeroDefinition hero = GameCatalog.Hero(_shopHero);
            int row = 0;
            foreach (SkinDef skin in Skins)
            {
                if (skin.Hero != _shopHero) continue;
                BuildSkinRow(hero, skin, 330f - row * 330f);
                row++;
            }
            RefreshBalances();
        }

        private void BuildSkinRow(HeroDefinition hero, SkinDef skin, float posY)
        {
            bool owned = IsSkinOwned(skin);
            bool equipped = EquippedSkinId(skin.Hero) == skin.Id;

            RectTransform card = UiFactory.Rect(_shopContent, "Skin_" + skin.Id, 0.5f, 0.5f, 0f, posY, 960f, 300f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                equipped ? DesignSystem.SuccessGreen : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f),
                44, equipped ? 6f : 4f);

            // Aperçu avatar aux couleurs de la tenue + pastilles de couleurs.
            UiFactory.HeroAvatar(card, "Preview", hero, 0f, 0.5f, 165f, 0f, 240f,
                skin.Primary, skin.Secondary, skin.Accent);
            AddColorDot(card, skin.Primary, 330f, -104f);
            AddColorDot(card, skin.Secondary, 386f, -104f);
            AddColorDot(card, skin.Accent, 442f, -104f);

            Text name = UiFactory.LabelAt(card, "Name", skin.Name, 54, DesignSystem.SoftWhite,
                0f, 1f, 330f, -62f, 600f, 70f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(name, 0f, -4f, 0.45f);
            UiFactory.LabelAt(card, "Desc", skin.Desc, 34,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.85f),
                0f, 1f, 330f, -140f, 590f, 84f, TextAnchor.UpperLeft, bold: false);

            string buttonLabel;
            Color buttonColor;
            Color labelColor = DesignSystem.SoftWhite;
            bool interactable = true;
            if (equipped)
            {
                buttonLabel = "✓ " + Localization.T("equipped");
                buttonColor = DesignSystem.SuccessGreen;
                labelColor = DesignSystem.MidnightNavy;
                interactable = false;
            }
            else if (owned)
            {
                buttonLabel = Localization.T("equip");
                buttonColor = DesignSystem.ElectricCyan;
                labelColor = DesignSystem.MidnightNavy;
            }
            else if (skin.Price == 0)
            {
                buttonLabel = Localization.T("free");
                buttonColor = DesignSystem.SuccessGreen;
                labelColor = DesignSystem.MidnightNavy;
            }
            else
            {
                buttonLabel = Localization.T("buy", FormatNumber(skin.Price));
                buttonColor = StarBalance() >= skin.Price ? DesignSystem.PremiumGold : DesignSystem.MutedBlue;
                labelColor = DesignSystem.MidnightNavy;
            }

            SkinDef captured = skin;
            Button button = UiFactory.ButtonAt(card, "ActionButton", buttonLabel, buttonColor, labelColor,
                1f, 0f, -215f, 66f, 390f, 104f, 44, () => OnSkinAction(captured), radius: 52);
            button.interactable = interactable;
        }

        private void AddColorDot(RectTransform card, Color color, float posX, float posY)
        {
            RectTransform dot = UiFactory.Rect(card, "ColorDot", 0f, 0.5f, posX, posY, 42f, 42f);
            var image = dot.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.CircleSprite();
            image.color = color;
            image.raycastTarget = false;
            RectTransform ring = UiFactory.Stretch(dot, "Ring", 2f);
            var ringImage = ring.gameObject.AddComponent<Image>();
            ringImage.sprite = UiFactory.RingSprite();
            ringImage.color = new Color(1f, 1f, 1f, 0.35f);
            ringImage.raycastTarget = false;
        }

        private void OnSkinAction(SkinDef skin)
        {
            if (IsSkinOwned(skin))
            {
                EquipSkin(skin);
                PlaySfx("equip");
                ShowToast(Localization.T("toast_equipped"));
                RefreshShop();
                RefreshHome();
                return;
            }
            if (StarBalance() < skin.Price)
            {
                PlaySfx("error");
                ShowToast(Localization.T("not_enough_stars") + "  ★ " + FormatNumber(StarBalance())
                    + " / " + FormatNumber(skin.Price));
                return;
            }
            if (TryBuySkin(skin))
            {
                EquipSkin(skin);
                PlaySfx("purchase");
                ShowToast(Localization.T("toast_bought"));
                RefreshShop();
                RefreshHome();
                RefreshBalances();
            }
            else
            {
                PlaySfx("error");
                ShowToast(Localization.T("not_enough_stars"));
            }
        }

        // ==================================================================
        // Écran : missions / statistiques
        // ==================================================================
        private void BuildMissionsScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.88f);
            UiFactory.BottomGradient(screen, 900f, 0.6f);
            AddHeader(screen, "missions_title", () => ShowScreen(GameState.Home));

            Text stars = UiFactory.BalancePill(screen, "MissionsStars", "★", DesignSystem.PremiumGold,
                1f, 1f, -165f, -190f, 270f, 88f);
            _starBalanceTexts.Add(stars);

            // Onglets Missions | Statistiques
            _missionsTabButton = UiFactory.ButtonAt(screen, "MissionsTab", Localization.T("missions_title"),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 1f, -238f, -302f, 452f, 112f, 50,
                () => { PlaySfx("ui_click"); _statsTabActive = false; RefreshMissionsScreen(); }, radius: 56);
            _statsTabButton = UiFactory.ButtonAt(screen, "StatsTab", Localization.T("stats_title"),
                DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                0.5f, 1f, 238f, -302f, 452f, 112f, 50,
                () => { PlaySfx("ui_click"); _statsTabActive = true; RefreshMissionsScreen(); }, radius: 56);

            _missionsContent = UiFactory.Rect(screen, "MissionsContent", 0.5f, 0.5f, 0f, -210f, 1000f, 1240f);
            _statsContent = UiFactory.Rect(screen, "StatsContent", 0.5f, 0.5f, 0f, -210f, 1000f, 1240f);
            AddBottomNav(screen, GameState.Missions);
        }

        private void RefreshMissionsScreen()
        {
            if (_missionsContent == null || _statsContent == null) return;
            _missionsContent.gameObject.SetActive(!_statsTabActive);
            _statsContent.gameObject.SetActive(_statsTabActive);
            SetTabVisual(_missionsTabButton, !_statsTabActive);
            SetTabVisual(_statsTabButton, _statsTabActive);
            if (_statsTabActive) BuildStatsContent();
            else BuildMissionsContent();
            RefreshBalances();
        }

        private void SetTabVisual(Button button, bool active)
        {
            if (button == null) return;
            Image bg = button.targetGraphic as Image;
            if (bg != null) bg.color = active ? DesignSystem.ElectricCyan : DesignSystem.DeepBlue;
            Text label = button.GetComponentInChildren<Text>();
            if (label != null) label.color = active ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite;
        }

        private void ClearChildren(RectTransform host)
        {
            if (host == null) return;
            for (int i = host.childCount - 1; i >= 0; i--)
                Destroy(host.GetChild(i).gameObject);
        }

        private void BuildMissionsContent()
        {
            ClearChildren(_missionsContent);
            float y = 560f;
            y = AddMissionSection(_missionsContent, Localization.T("daily_missions"),
                MissionViews(daily: true, max: 3), y);
            y -= 26f;
            AddMissionSection(_missionsContent, Localization.T("long_term_missions"),
                MissionViews(daily: false, max: 3), y);
        }

        private float AddMissionSection(RectTransform host, string title, List<MissionView> missions, float startY)
        {
            Text header = UiFactory.LabelAt(host, "SectionTitle", "★  " + title, 50, DesignSystem.PremiumGold,
                0f, 0.5f, 30f, startY, 800f, 70f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(header, 0f, -3f, 0.45f);
            float y = startY - 104f;
            foreach (MissionView mission in missions)
            {
                BuildMissionRow(host, mission, y);
                y -= 164f;
            }
            return y + 44f;
        }

        private void BuildMissionRow(RectTransform host, MissionView mission, float posY)
        {
            int progress = mission.Progress;
            bool done = mission.Done;
            bool claimed = mission.Claimed;

            RectTransform card = UiFactory.Rect(host, "Mission_" + mission.Id, 0.5f, 0.5f, 0f, posY, 960f, 150f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                done && !claimed ? DesignSystem.PremiumGold : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.30f),
                40, done && !claimed ? 6f : 4f);

            // Icône d'état
            RectTransform iconHost = UiFactory.Rect(card, "StateIcon", 0f, 0.5f, 82f, 0f, 84f, 84f);
            var iconBg = iconHost.gameObject.AddComponent<Image>();
            iconBg.sprite = UiFactory.CircleSprite();
            iconBg.color = claimed ? DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.4f)
                : done ? DesignSystem.SuccessGreen : DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.25f);
            iconBg.raycastTarget = false;
            UiFactory.Label(iconHost, "Glyph", done ? "✓" : "★", 56,
                done ? DesignSystem.MidnightNavy : DesignSystem.ElectricCyan);

            UiFactory.LabelAt(card, "Title", mission.Title,
                42, DesignSystem.SoftWhite, 0f, 1f, 160f, -38f, 560f, 56f, TextAnchor.MiddleLeft);
            UiFactory.LabelAt(card, "Reward", Localization.T("mission_reward", mission.Reward),
                34, DesignSystem.PremiumGold, 0f, 1f, 160f, -84f, 560f, 46f, TextAnchor.MiddleLeft);
            UiGauge gauge = UiFactory.ProgressBar(card, "Gauge",
                done ? DesignSystem.PremiumGold : DesignSystem.SuccessGreen,
                0f, 0f, 160f, 24f, 520f, 18f);
            gauge.Set01(mission.Target > 0 ? progress / (float)mission.Target : 1f);
            UiFactory.LabelAt(card, "Progress",
                FormatNumber(Mathf.Min(progress, mission.Target)) + " / " + FormatNumber(mission.Target),
                34, DesignSystem.MutedBlue, 0f, 0f, 700f, 24f, 220f, 46f, TextAnchor.MiddleLeft);

            if (done && !claimed)
            {
                MissionView captured = mission;
                Button claim = UiFactory.ButtonAt(card, "ClaimButton",
                    Localization.T("claim", mission.Reward),
                    DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                    1f, 0.5f, -178f, 0f, 316f, 104f, 38, () => ClaimMission(captured), radius: 52);
                claim.gameObject.AddComponent<UiPulse>().Amplitude = 0.03f;
            }
            else if (claimed)
            {
                UiFactory.Badge(card, "ClaimedBadge", "✓ " + Localization.T("claimed"),
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.5f), DesignSystem.SoftWhite,
                    1f, 0.5f, -178f, 0f, 316f, 84f, 38);
            }
        }

        private void ClaimMission(MissionView mission)
        {
            if (mission.Claimed || !mission.Done) return;
            if (mission.Real)
            {
                // MissionManager.Claim crédite lui-même les étoiles.
                object manager = ServiceObject("Missions");
                object result;
                int granted = 0;
                if (manager != null && TryCallMethod(manager, "Claim", out result, mission.Id)
                    && result != null)
                {
                    try { granted = Convert.ToInt32(result, CultureInfo.InvariantCulture); }
                    catch { granted = 0; }
                }
                if (granted <= 0) { PlaySfx("error"); RefreshMissionsScreen(); return; }
                PlaySfx("claim");
                ShowToast("★ +" + granted);
            }
            else
            {
                PlayerPrefs.SetInt(MissionClaimKey(mission.Id, mission.Daily), 1);
                PlayerPrefs.Save();
                AddStars(mission.Reward);
                PlaySfx("claim");
                ShowToast("★ +" + mission.Reward);
            }
            RefreshMissionsScreen();
            RefreshHome();
            RefreshBalances();
        }

        private string MissionClaimKey(string missionId, bool daily)
        {
            return daily
                ? "pnd_claim_" + DateTime.Now.ToString("yyyyMMdd") + "_" + missionId
                : "pnd_claim_" + missionId;
        }

        private bool IsMissionClaimed(MissionDef mission)
        {
            return PlayerPrefs.GetInt(MissionClaimKey(mission.Id, mission.Daily), 0) == 1;
        }

        private void BuildStatsContent()
        {
            ClearChildren(_statsContent);
            var rows = new[]
            {
                new[] { "★", Localization.T("stat_best_score"), FormatNumber(BestScore()) },
                new[] { "◆", Localization.T("stat_best_distance"), FormatNumber(BestDistance()) + " m" },
                new[] { "▶", Localization.T("stat_total_runs"), FormatNumber(StatInt("TotalRuns", "RunsPlayed", "GamesPlayed")) },
                new[] { "◆", Localization.T("stat_total_gifts"), FormatNumber(StatInt("TotalGifts", "GiftsCollected")) },
                new[] { "★", Localization.T("stat_total_stars"), FormatNumber(StatInt("TotalStars", "StarsCollected")) },
                new[] { "»", Localization.T("stat_total_distance"), FormatNumber(StatInt("TotalDistance", "DistanceTotal")) + " m" },
                new[] { "☺", Localization.T("stat_heroes"), PlayableHeroCount() + " / " + GameCatalog.Heroes.Length },
                new[] { "✓", Localization.T("stat_skins"), OwnedSkinCount() + " / " + Skins.Length },
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float posX = (i % 2 == 0) ? -248f : 248f;
                float posY = 470f - (i / 2) * 300f;
                RectTransform card = UiFactory.Rect(_statsContent, "StatCard" + i, 0.5f, 0.5f, posX, posY, 464f, 264f);
                UiFactory.OutlinePanel(card, "CardBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.30f), 44, 4f);
                Text icon = UiFactory.LabelAt(card, "Icon", rows[i][0], 64, DesignSystem.ElectricCyan,
                    0.5f, 1f, 0f, -58f, 140f, 84f);
                UiFactory.AddShadow(icon, 0f, -4f, 0.45f);
                Text value = UiFactory.LabelAt(card, "Value", rows[i][2], 62, DesignSystem.SoftWhite,
                    0.5f, 1f, 0f, -148f, 440f, 84f);
                UiFactory.AddShadow(value, 0f, -4f, 0.45f);
                UiFactory.LabelAt(card, "Label", rows[i][1], 36, DesignSystem.MutedBlue,
                    0.5f, 1f, 0f, -218f, 440f, 56f);
            }
        }

        // ==================================================================
        // Écran : réglages
        // ==================================================================
        private void BuildSettingsScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.90f);
            UiFactory.BottomGradient(screen, 800f, 0.55f);
            AddHeader(screen, "settings_title", GoBack);

            RectTransform card = UiFactory.Rect(screen, "SettingsCard", 0.5f, 0.5f, 0f, 60f, 940f, 1330f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.96f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 52, 5f);

            float music = MusicVolume();
            float sfx = SfxVolume();

            // Musique
            AddSettingsRowLabel(card, "♪  " + Localization.T("music"), 560f);
            Text musicValue = UiFactory.LabelAt(card, "MusicValue", Percent(music), 42, DesignSystem.ElectricCyan,
                1f, 0.5f, -70f, 560f, 150f, 60f, TextAnchor.MiddleRight);
            UiFactory.SliderAt(card, "MusicSlider", 0.5f, 0.5f, 0f, 470f, 780f, music, value =>
            {
                musicValue.text = Percent(value);
                ApplyVolumes(value, SfxVolume());
            });

            // Effets
            AddSettingsRowLabel(card, "★  " + Localization.T("sfx"), 340f);
            Text sfxValue = UiFactory.LabelAt(card, "SfxValue", Percent(sfx), 42, DesignSystem.ElectricCyan,
                1f, 0.5f, -70f, 340f, 150f, 60f, TextAnchor.MiddleRight);
            UiFactory.SliderAt(card, "SfxSlider", 0.5f, 0.5f, 0f, 250f, 780f, sfx, value =>
            {
                sfxValue.text = Percent(value);
                ApplyVolumes(MusicVolume(), value);
            });

            // Vibrations
            AddSettingsRowLabel(card, "≋  " + Localization.T("vibration"), 90f);
            UiFactory.ToggleAt(card, "VibrationToggle", 1f, 0.5f, -150f, 90f, VibrationEnabled(), value =>
            {
                PlayerPrefs.SetInt("pnd_vibration", value ? 1 : 0);
                PlayerPrefs.Save();
                SetDataMember(value, "Vibration", "Vibrations", "Haptics");
                PersistSave();
                PlaySfx("ui_click");
                if (value)
                {
                    Haptics.Vibrate();
                }
            });

            // Langue FR / EN
            AddSettingsRowLabel(card, "Aa  " + Localization.T("language"), -70f);
            bool french = Localization.IsFrench;
            UiFactory.ButtonAt(card, "LanguageFr", "FR", french ? DesignSystem.ElectricCyan : DesignSystem.MidnightNavy,
                french ? DesignSystem.MidnightNavy : DesignSystem.MutedBlue,
                1f, 0.5f, -285f, -70f, 170f, 96f, 46, () => SetLanguage("fr"), radius: 48);
            UiFactory.ButtonAt(card, "LanguageEn", "EN", !french ? DesignSystem.ElectricCyan : DesignSystem.MidnightNavy,
                !french ? DesignSystem.MidnightNavy : DesignSystem.MutedBlue,
                1f, 0.5f, -95f, -70f, 170f, 96f, 46, () => SetLanguage("en"), radius: 48);

            // Tester les sons / tutoriel
            UiFactory.ButtonAt(card, "TestSoundsButton", "♪  " + Localization.T("test_sounds"),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0.5f, 0f, -250f, 780f, 124f, 50, TestSounds, radius: 62);
            UiFactory.ButtonAt(card, "TutorialButton", "?  " + Localization.T("replay_tutorial"),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f), DesignSystem.ElectricCyan,
                0.5f, 0.5f, 0f, -410f, 780f, 124f, 50,
                () =>
                {
                    PlaySfx("ui_click");
                    PlayerPrefs.SetInt("pnd_tutorial_seen", 0);
                    PlayerPrefs.Save();
                    SetDataMember(false, "TutorialDone");
                    PersistSave();
                    ShowScreen(GameState.Help);
                }, radius: 62);

            UiFactory.LabelAt(screen, "Version", Localization.T("version"), 36, DesignSystem.MutedBlue,
                0.5f, 0f, 0f, 84f, 800f, 56f);
        }

        private void AddSettingsRowLabel(RectTransform card, string text, float posY)
        {
            Text label = UiFactory.LabelAt(card, "RowLabel", text, 50, DesignSystem.SoftWhite,
                0f, 0.5f, 64f, posY, 520f, 70f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(label, 0f, -3f, 0.45f);
        }

        private static string Percent(float value)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + " %";
        }

        private void SetLanguage(string language)
        {
            PlaySfx("ui_click");
            PlayerPrefs.SetString("pnd_language", language);
            PlayerPrefs.Save();
            SetDataMember(language, "Language", "Locale");
            if (_game != null) _game.Language = language;
            PersistSave();
            Localization.SetLanguage(language); // déclenche la reconstruction de l'UI
        }

        private void TestSounds()
        {
            StartCoroutine(TestSoundsRoutine());
        }

        private IEnumerator TestSoundsRoutine()
        {
            string[] names = { "gift", "star", "ability_ready", "go" };
            foreach (string name in names)
            {
                PlaySfx(name);
                yield return new WaitForSecondsRealtime(0.28f);
            }
        }

        // ==================================================================
        // Écran : comment jouer
        // ==================================================================
        private void BuildHelpScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.92f);
            UiFactory.BottomGradient(screen, 800f, 0.55f);
            AddHeader(screen, "help_title", GoBack);

            RectTransform card = UiFactory.Rect(screen, "HelpCard", 0.5f, 0.5f, 0f, -40f, 960f, 1560f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.96f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 52, 5f);

            float y = 640f;
            y = AddHelpRow(card, Localization.T("badge_jump"), DesignSystem.SuccessGreen, "↑",
                Localization.T("help_jump"), y);
            y = AddHelpRow(card, Localization.T("badge_slide"), DesignSystem.ElectricCyan, "↓",
                Localization.T("help_slide"), y);
            y = AddHelpRow(card, Localization.T("badge_dodge"), DesignSystem.CoralRed, "↔",
                Localization.T("help_dodge"), y);
            y = AddHelpRow(card, "★", DesignSystem.PremiumGold, "★",
                Localization.T("help_ability"), y);
            y = AddHelpRow(card, "◆", DesignSystem.CoralRed, "◆",
                Localization.T("help_collect"), y);
            y = AddHelpRow(card, "x5", DesignSystem.Hex(0xFF4FD8), "x5",
                Localization.T("help_combo"), y);

            Text powersTitle = UiFactory.LabelAt(card, "PowersTitle", Localization.T("help_powers_title"),
                50, DesignSystem.PremiumGold, 0f, 0.5f, 56f, y + 10f, 800f, 70f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(powersTitle, 0f, -3f, 0.45f);
            y -= 84f;
            foreach (HeroDefinition hero in GameCatalog.Heroes)
            {
                SkinDef skin = EquippedSkin(hero.Id);
                UiFactory.HeroAvatar(card, "HelpAvatar_" + hero.Id, hero, 0f, 0.5f, 96f, y, 104f,
                    skin.Primary, skin.Secondary, skin.Accent);
                string soon = IsHeroPlayable(hero.Id) ? string.Empty : "  ·  " + Localization.T("soon");
                UiFactory.LabelAt(card, "HelpPower_" + hero.Id,
                    hero.DisplayName + " — " + (Localization.IsFrench ? hero.AbilityNameFr : hero.AbilityNameEn) + soon,
                    40, DesignSystem.SoftWhite, 0f, 0.5f, 176f, y + 24f, 740f, 56f, TextAnchor.MiddleLeft);
                UiFactory.LabelAt(card, "HelpPowerDesc_" + hero.Id,
                    Localization.IsFrench ? hero.AbilityDescriptionFr : hero.AbilityDescriptionEn,
                    34, DesignSystem.MutedBlue, 0f, 0.5f, 176f, y - 28f, 740f, 50f, TextAnchor.MiddleLeft, bold: false);
                y -= 118f;
            }
        }

        private float AddHelpRow(RectTransform card, string badgeText, Color badgeColor, string glyph,
            string description, float posY)
        {
            UiFactory.Badge(card, "HelpBadge", badgeText, badgeColor,
                badgeColor == DesignSystem.CoralRed ? DesignSystem.SoftWhite : DesignSystem.MidnightNavy,
                0f, 0.5f, 150f, posY, 216f, 84f, 42);
            UiFactory.LabelAt(card, "HelpText", description, 38,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0f, 0.5f, 292f, posY, 620f, 118f, TextAnchor.MiddleLeft, bold: false);
            return posY - 142f;
        }

        // ==================================================================
        // Écran : HUD de course
        // ==================================================================
        private void BuildHudScreen(RectTransform screen)
        {
            UiFactory.TopGradient(screen, 420f, 0.55f);
            UiFactory.BottomGradient(screen, 520f, 0.45f);

            // Score + distance (haut-gauche)
            RectTransform scorePanel = UiFactory.Rect(screen, "ScorePanel", 0f, 1f, 206f, -104f, 372f, 152f);
            UiFactory.Panel(scorePanel, "Bg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.68f), 44);
            UiFactory.LabelAt(scorePanel, "ScoreLabel", Localization.T("score"), 34, DesignSystem.MutedBlue,
                0f, 1f, 36f, -38f, 300f, 48f, TextAnchor.MiddleLeft);
            _hudScore = UiFactory.LabelAt(scorePanel, "ScoreValue", "0", 68, DesignSystem.SoftWhite,
                0f, 1f, 36f, -94f, 320f, 84f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(_hudScore, 0f, -4f, 0.5f);
            _hudDistance = UiFactory.LabelAt(screen, "DistanceValue", Localization.T("distance_m", 0),
                44, DesignSystem.ElectricCyan, 0f, 1f, 56f, -222f, 340f, 60f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(_hudDistance, 0f, -4f, 0.55f);

            // Cadeaux / étoiles de la course + pause (haut-droite)
            _hudGifts = UiFactory.GiftBalancePill(screen, "HudGifts", 1f, 1f, -416f, -72f, 240f, 88f);
            _hudStars = UiFactory.BalancePill(screen, "HudStars", "★", DesignSystem.PremiumGold,
                1f, 1f, -158f, -72f, 240f, 88f);
            UiFactory.IconButtonAt(screen, "PauseButton", "❚❚",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), DesignSystem.SoftWhite,
                1f, 1f, -82f, -196f, 108f, 44, PauseGame);

            // Combo (centre haut)
            _hudComboBadge = UiFactory.Badge(screen, "ComboBadge", Localization.T("combo", 2),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -268f, 380f, 92f, 52);
            _hudCombo = _hudComboBadge.GetComponentInChildren<Text>();
            _hudComboBadge.gameObject.SetActive(false);

            // Bouton pouvoir + jauge radiale (bas-droite)
            RectTransform ability = UiFactory.Rect(screen, "AbilityButton", 1f, 0f, -168f, 252f, 252f, 252f);
            var abilityBg = ability.gameObject.AddComponent<Image>();
            abilityBg.sprite = UiFactory.CircleSprite();
            abilityBg.color = DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f);
            abilityBg.raycastTarget = true;

            RectTransform ringTrack = UiFactory.Stretch(ability, "RingTrack", 4f);
            var trackImage = ringTrack.gameObject.AddComponent<Image>();
            trackImage.sprite = UiFactory.RingSprite();
            trackImage.color = DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f);
            trackImage.raycastTarget = false;

            RectTransform ringFill = UiFactory.Stretch(ability, "RingFill", 4f);
            _abilityRing = ringFill.gameObject.AddComponent<Image>();
            _abilityRing.sprite = UiFactory.RingSprite();
            _abilityRing.color = DesignSystem.ElectricCyan;
            _abilityRing.type = Image.Type.Filled;
            _abilityRing.fillMethod = Image.FillMethod.Radial360;
            _abilityRing.fillOrigin = (int)Image.Origin360.Top;
            _abilityRing.fillClockwise = true;
            _abilityRing.fillAmount = 0f;
            _abilityRing.raycastTarget = false;

            _abilityIcon = UiFactory.LabelAt(ability, "AbilityIcon", "◇", 104, DesignSystem.SoftWhite,
                0.5f, 0.5f, 0f, 26f, 200f, 130f);
            UiFactory.AddShadow(_abilityIcon, 0f, -5f, 0.5f);
            _abilityChargeLabel = UiFactory.LabelAt(ability, "AbilityCharge", Localization.T("ability_charge", 0),
                40, DesignSystem.MutedBlue, 0.5f, 0.5f, 0f, -66f, 220f, 56f);
            UiFactory.AddShadow(_abilityChargeLabel, 0f, -3f, 0.5f);

            var abilityButton = ability.gameObject.AddComponent<Button>();
            abilityButton.targetGraphic = abilityBg;
            abilityButton.transition = Selectable.Transition.ColorTint;
            abilityButton.onClick.AddListener(ActivateAbility);
            ability.gameObject.AddComponent<UiButtonFx>();
            _abilityPulse = ability.gameObject.AddComponent<UiPulse>();
            _abilityPulse.Amplitude = 0.05f;
            _abilityPulse.enabled = false;

            _abilityReadyBadge = UiFactory.Badge(screen, "AbilityReadyBadge", Localization.T("ability_ready"),
                DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                1f, 0f, -168f, 424f, 240f, 76f, 44);
            _abilityReadyBadge.gameObject.SetActive(false);
        }

        /// <summary>Met à jour le HUD depuis GameManager (appelable chaque frame).</summary>
        public void RefreshHud()
        {
            if (!_built || _hudScore == null) return;
            int score = _game != null ? _game.Score : 0;
            float distance = _game != null ? _game.Distance : 0f;
            int gifts = _game != null ? _game.RunGifts : 0;
            int stars = _game != null ? _game.RunStars : 0;
            int combo = _game != null ? _game.ComboMultiplier : 0;
            float charge = AbilityCharge01();
            bool ready = AbilityReady();

            if (score != _lastScore)
            {
                _lastScore = score;
                _hudScore.text = FormatNumber(score);
            }
            _hudDistance.text = Localization.T("distance_m", FormatNumber(Mathf.FloorToInt(distance)));
            _hudGifts.text = FormatNumber(gifts);
            _hudStars.text = FormatNumber(stars);

            // Combo : apparition + pop à chaque palier.
            if (combo != _lastCombo)
            {
                bool increased = combo > _lastCombo;
                _lastCombo = combo;
                if (_hudComboBadge != null)
                {
                    _hudComboBadge.gameObject.SetActive(combo >= 2);
                    if (_hudCombo != null) _hudCombo.text = Localization.T("combo", combo);
                    if (combo >= 2 && increased && isActiveAndEnabled)
                        StartCoroutine(UiFactory.PopIn(_hudComboBadge, 0.26f, 1.35f));
                }
            }

            // Pouvoir : jauge, icône du héros, état prêt.
            HeroDefinition hero = GameCatalog.Hero(SelectedHeroId());
            if (_abilityIcon != null) _abilityIcon.text = AbilityGlyph(hero.Ability);
            if (_abilityRing != null)
            {
                _abilityRing.fillAmount = ready ? 1f : charge;
                _abilityRing.color = ready ? DesignSystem.SuccessGreen : DesignSystem.ElectricCyan;
            }
            if (_abilityChargeLabel != null)
            {
                _abilityChargeLabel.text = ready
                    ? (Localization.IsFrench ? hero.AbilityNameFr : hero.AbilityNameEn)
                    : Localization.T("ability_charge", Mathf.RoundToInt(charge * 100f));
                _abilityChargeLabel.fontSize = ready ? 32 : 40;
                _abilityChargeLabel.color = ready ? DesignSystem.SuccessGreen : DesignSystem.MutedBlue;
            }
            if (ready != _lastAbilityReady)
            {
                _lastAbilityReady = ready;
                if (_abilityReadyBadge != null) _abilityReadyBadge.gameObject.SetActive(ready);
                if (_abilityPulse != null) _abilityPulse.enabled = ready;
                if (ready && _current == GameState.Playing)
                {
                    PlaySfx("ability_ready");
                    if (isActiveAndEnabled && _abilityReadyBadge != null)
                        StartCoroutine(UiFactory.PopIn(_abilityReadyBadge, 0.3f, 0.6f));
                }
            }

            // Bannière de zone tous les 500 m.
            if (distance < _lastDistance - 1f) _lastZone = 0; // nouvelle course
            _lastDistance = distance;
            int zone = Mathf.FloorToInt(distance / 500f);
            if (_current == GameState.Playing && zone > _lastZone && zone >= 1)
            {
                _lastZone = zone;
                ShowBanner(Localization.T("zone_banner", zone + 1));
            }
        }

        private static string AbilityGlyph(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.IceShield: return "◇";
                case AbilityType.Magnet: return "U";
                case AbilityType.Grapple: return "↗";
                case AbilityType.Sprint: return "»";
                default: return "★";
            }
        }

        // ==================================================================
        // Écran : pause
        // ==================================================================
        private void BuildPauseScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.72f);
            RectTransform card = UiFactory.Rect(screen, "PauseCard", 0.5f, 0.5f, 0f, 0f, 860f, 1080f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.97f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 56, 5f);

            Text title = UiFactory.LabelAt(card, "PauseTitle", Localization.T("pause_title"), 92,
                DesignSystem.SoftWhite, 0.5f, 1f, 0f, -110f, 760f, 120f);
            UiFactory.AddShadow(title, 0f, -6f, 0.5f);
            UiFactory.LabelAt(card, "PauseGlyph", "❚❚", 64, DesignSystem.ElectricCyan,
                0.5f, 1f, 0f, -212f, 300f, 84f);

            UiFactory.ButtonAt(card, "ResumeButton", "▶  " + Localization.T("resume"),
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -360f, 680f, 152f, 62, ResumeGame, radius: 76);
            UiFactory.ButtonAt(card, "RestartButton", "↻  " + Localization.T("restart"),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -552f, 680f, 140f, 56, StartRun, radius: 70);
            UiFactory.ButtonAt(card, "PauseSettingsButton", "⚙  " + Localization.T("settings"),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.20f), DesignSystem.ElectricCyan,
                0.5f, 1f, 0f, -732f, 680f, 140f, 56,
                () => { PlaySfx("ui_click"); ShowScreen(GameState.Settings); },
                radius: 70);
            UiFactory.ButtonAt(card, "PauseHomeButton", "⌂  " + Localization.T("home"),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.28f), DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -912f, 680f, 140f, 56, QuitToHome, radius: 70);
        }

        // ==================================================================
        // Écran : game over
        // ==================================================================
        private void BuildGameOverScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.66f);
            UiFactory.BottomGradient(screen, 900f, 0.7f);

            RectTransform card = UiFactory.Rect(screen, "GameOverCard", 0.5f, 0.5f, 0f, 30f, 940f, 1460f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.97f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 56, 5f);

            HeroDefinition hero = GameCatalog.Hero(HeroId.Niko);
            SkinDef equippedSkin = EquippedSkin(HeroId.Niko);
            RectTransform avatar = UiFactory.HeroAvatar(card, "GameOverHero", hero, 0.5f, 1f, 0f, -128f, 210f,
                equippedSkin.Primary, equippedSkin.Secondary, equippedSkin.Accent);
            avatar.localRotation = Quaternion.Euler(0f, 0f, -8f);

            Text title = UiFactory.LabelAt(card, "GameOverTitle", Localization.T("game_over_title"), 72,
                DesignSystem.SoftWhite, 0.5f, 1f, 0f, -292f, 860f, 96f);
            UiFactory.AddShadow(title, 0f, -5f, 0.5f);
            _goCause = UiFactory.LabelAt(card, "CrashCause", Localization.T("crash_default"), 40,
                DesignSystem.MutedBlue, 0.5f, 1f, 0f, -366f, 820f, 104f, TextAnchor.UpperCenter, bold: false);

            _goRecordBadge = UiFactory.Badge(card, "RecordBadge", "★ " + Localization.T("new_record") + " ★",
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -478f, 560f, 84f, 46);
            _goRecordBadge.gameObject.AddComponent<UiPulse>().Amplitude = 0.035f;
            _goRecordBadge.gameObject.SetActive(false);

            UiFactory.LabelAt(card, "ScoreLabel", Localization.T("score"), 36, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -566f, 500f, 52f);
            _goScore = UiFactory.LabelAt(card, "ScoreValue", "0", 118, DesignSystem.PremiumGold,
                0.5f, 1f, 0f, -652f, 800f, 140f);
            UiFactory.AddOutline(_goScore, DesignSystem.WithAlpha(DesignSystem.Hex(0x8A4B00), 0.9f), 3f);
            UiFactory.AddShadow(_goScore, 0f, -7f, 0.55f);

            // Ligne de stats : record / distance / cadeaux / étoiles
            _goRecord = AddGameOverStat(card, Localization.T("record_label"), -348f);
            _goDistance = AddGameOverStat(card, Localization.T("distance_label"), -116f);
            _goGifts = AddGameOverStat(card, Localization.T("gifts_won"), 116f);
            _goStars = AddGameOverStat(card, Localization.T("stars_won"), 348f);

            // Missions du jour (progression après la course)
            _goMissionsHost = UiFactory.Rect(card, "GameOverMissions", 0.5f, 1f, 0f, -1035f, 860f, 250f);

            _continueButton = UiFactory.ButtonAt(screen, "ContinueButton",
                Localization.T("continue_stars", ContinueCostValue),
                DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 412f, 760f, 148f, 58, ContinueWithStars, radius: 74);
            UiFactory.LabelAt(screen, "ContinueHint", Localization.T("continue_hint"), 36, DesignSystem.MutedBlue,
                0.5f, 0f, 0f, 312f, 900f, 52f);

            UiFactory.ButtonAt(screen, "ReplayButton", "↻  " + Localization.T("replay"),
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 0f, -248f, 168f, 452f, 156f, 58, StartRun, radius: 78);
            UiFactory.ButtonAt(screen, "GameOverHomeButton", "⌂  " + Localization.T("home"),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f), DesignSystem.ElectricCyan,
                0.5f, 0f, 248f, 168f, 452f, 156f, 58, QuitToHome, radius: 78);
        }

        private Text AddGameOverStat(RectTransform card, string label, float posX)
        {
            RectTransform host = UiFactory.Rect(card, "Stat_" + label, 0.5f, 1f, posX, -810f, 216f, 150f);
            UiFactory.Panel(host, "Bg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.55f), 36);
            Text value = UiFactory.LabelAt(host, "Value", "0", 52, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -48f, 210f, 70f);
            UiFactory.AddShadow(value, 0f, -3f, 0.45f);
            UiFactory.LabelAt(host, "Label", label, 29, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -112f, 210f, 66f, TextAnchor.UpperCenter);
            return value;
        }

        private void RefreshGameOver()
        {
            int score = _game != null ? _game.Score : 0;
            float distance = _game != null ? _game.Distance : 0f;
            int gifts = _game != null ? _game.RunGifts : 0;
            int stars = _game != null ? _game.RunStars : 0;
            bool newRecord = _game != null && _game.IsNewRecord;
            string cause = _game != null ? _game.LastCrashCause : null;

            if (_goCause != null)
                _goCause.text = string.IsNullOrEmpty(cause) ? Localization.T("crash_default") : cause;
            if (_goScore != null) _goScore.text = FormatNumber(score);
            if (_goRecord != null) _goRecord.text = FormatNumber(Mathf.Max(BestScore(), score));
            if (_goDistance != null) _goDistance.text = FormatNumber(Mathf.FloorToInt(distance)) + " m";
            if (_goGifts != null) _goGifts.text = "+" + FormatNumber(gifts);
            if (_goStars != null) _goStars.text = "+" + FormatNumber(stars);
            if (_goRecordBadge != null)
            {
                _goRecordBadge.gameObject.SetActive(newRecord);
                if (newRecord && isActiveAndEnabled)
                    StartCoroutine(UiFactory.PopIn(_goRecordBadge, 0.4f, 0.5f));
            }

            if (_continueButton != null)
            {
                // Reprise répétable : le coût augmente à chaque fois (25, 50, 75…).
                bool canContinue = StarBalance() >= ContinueCostValue;
                _continueButton.gameObject.SetActive(true);
                // Reste cliquable (toast explicatif) mais visuellement grisé si pas assez d'étoiles.
                _continueButton.interactable = true;
                Image continueBg = _continueButton.targetGraphic as Image;
                if (continueBg != null)
                    continueBg.color = canContinue ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.55f);
                Text label = _continueButton.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = canContinue
                        ? Localization.T("continue_stars", ContinueCostValue)
                        : Localization.T("continue_stars", ContinueCostValue) + " — " + Localization.T("not_enough_stars");
                if (label != null)
                {
                    label.fontSize = canContinue ? 58 : 42;
                    label.color = canContinue ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite;
                }
            }

            // Missions du jour après la course
            if (_goMissionsHost != null)
            {
                ClearChildren(_goMissionsHost);
                Text header = UiFactory.LabelAt(_goMissionsHost, "Header",
                    "★  " + Localization.T("daily_missions"), 40, DesignSystem.PremiumGold,
                    0f, 1f, 20f, -30f, 700f, 56f, TextAnchor.MiddleLeft);
                UiFactory.AddShadow(header, 0f, -3f, 0.45f);
                List<MissionView> daily = MissionViews(daily: true, max: 3);
                for (int i = 0; i < daily.Count; i++)
                {
                    MissionView mission = daily[i];
                    int progress = mission.Progress;
                    bool done = mission.Done;
                    float y = -96f - i * 56f;
                    UiFactory.LabelAt(_goMissionsHost, "MissionLabel" + i,
                        (done ? "✓ " : "· ") + mission.Title,
                        36, done ? DesignSystem.SuccessGreen : DesignSystem.SoftWhite,
                        0f, 1f, 20f, y, 600f, 50f, TextAnchor.MiddleLeft);
                    UiFactory.LabelAt(_goMissionsHost, "MissionProgress" + i,
                        FormatNumber(Mathf.Min(progress, mission.Target)) + " / " + FormatNumber(mission.Target),
                        36, DesignSystem.MutedBlue, 1f, 1f, -20f, y, 240f, 50f, TextAnchor.MiddleRight);
                }
            }
            RefreshBalances();
        }

        // ==================================================================
        // Écran : compte à rebours + overlays (phrase, bannière, toast)
        // ==================================================================
        private void BuildCountdownScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.35f);
            _countdownText = UiFactory.LabelAt(screen, "CountdownNumber", "3", 420, DesignSystem.SoftWhite,
                0.5f, 0.5f, 0f, 120f, 900f, 520f);
            UiFactory.AddOutline(_countdownText, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.9f), 6f);
            UiFactory.AddShadow(_countdownText, 0f, -14f, 0.6f);
        }

        private IEnumerator CountdownRoutine(Action onDone)
        {
            string[] steps = { "3", "2", "1" };
            Color[] colors = { DesignSystem.ElectricCyan, DesignSystem.PremiumGold, DesignSystem.CoralRed };
            for (int i = 0; i < steps.Length; i++)
            {
                if (_countdownText != null)
                {
                    _countdownText.text = steps[i];
                    _countdownText.fontSize = 420;
                    _countdownText.color = colors[i];
                    StartCoroutine(UiFactory.PopIn(_countdownText.rectTransform, 0.45f, 1.9f));
                }
                PlaySfx("countdown");
                yield return new WaitForSecondsRealtime(0.72f);
            }
            if (_countdownText != null)
            {
                _countdownText.text = Localization.T("go");
                _countdownText.fontSize = 300;
                _countdownText.color = DesignSystem.SuccessGreen;
                StartCoroutine(UiFactory.PopIn(_countdownText.rectTransform, 0.4f, 1.7f));
            }
            PlaySfx("go");
            yield return new WaitForSecondsRealtime(0.45f);
            _countdownRoutine = null;
            onDone?.Invoke();
        }

        private void BuildOverlays()
        {
            // Bulle de phrase du héros (bas-gauche)
            _phraseBubble = UiFactory.Rect(_safeRoot, "PhraseBubble", 0f, 0f, 384f, 318f, 640f, 118f);
            UiFactory.OutlinePanel(_phraseBubble, "BubbleBg",
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.96f),
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.25f), 44, 4f);
            _phraseText = UiFactory.Label(_phraseBubble, "PhraseText", string.Empty, 44, DesignSystem.MidnightNavy);
            _phraseText.rectTransform.offsetMin = new Vector2(36f, 16f);
            _phraseText.rectTransform.offsetMax = new Vector2(-36f, -16f);
            _phraseBubble.gameObject.SetActive(false);

            // Bannière centrale (zone / vitesse)
            _banner = UiFactory.Rect(_safeRoot, "Banner", 0.5f, 1f, 0f, -470f, 880f, 118f);
            UiFactory.Panel(_banner, "BannerBg", DesignSystem.WithAlpha(DesignSystem.CoralRed, 0.94f), 59);
            _bannerText = UiFactory.Label(_banner, "BannerText", string.Empty, 52, DesignSystem.SoftWhite);
            UiFactory.AddShadow(_bannerText, 0f, -4f, 0.45f);
            _banner.gameObject.SetActive(false);

            // Toast (confirmations boutique / missions)
            _toast = UiFactory.Rect(_safeRoot, "Toast", 0.5f, 1f, 0f, -150f, 860f, 104f);
            UiFactory.Panel(_toast, "ToastBg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.92f), 52);
            _toastText = UiFactory.Label(_toast, "ToastText", string.Empty, 44, DesignSystem.SoftWhite);
            UiFactory.AddShadow(_toastText, 0f, -3f, 0.45f);
            _toast.gameObject.SetActive(false);
        }

        private IEnumerator PhraseRoutine()
        {
            yield return StartCoroutine(UiFactory.PopIn(_phraseBubble, 0.28f, 0.7f));
            yield return new WaitForSecondsRealtime(2.4f);
            if (_phraseBubble != null) _phraseBubble.gameObject.SetActive(false);
            _phraseRoutine = null;
        }

        private IEnumerator BannerRoutine()
        {
            yield return StartCoroutine(UiFactory.PopIn(_banner, 0.3f, 0.75f));
            yield return new WaitForSecondsRealtime(1.7f);
            if (_banner != null) _banner.gameObject.SetActive(false);
            _bannerRoutine = null;
        }

        private IEnumerator ToastRoutine()
        {
            yield return StartCoroutine(UiFactory.PopIn(_toast, 0.26f, 0.8f));
            yield return new WaitForSecondsRealtime(2.0f);
            if (_toast != null) _toast.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        // ==================================================================
        // Actions (déléguées à GameManager, repli navigation si absent)
        // ==================================================================
        private void StartRun()
        {
            PlaySfx("ui_click");
            _continueUsed = false;
            _lastZone = 0;
            _lastCombo = -1;
            if (_game != null) _game.StartRun();
            else ShowCountdown(() => ShowScreen(GameState.Playing));
        }

        private void PauseGame()
        {
            PlaySfx("ui_click");
            if (_game != null) _game.Pause();
            ShowScreen(GameState.Paused);
        }

        private void ResumeGame()
        {
            PlaySfx("ui_click");
            if (_game != null) _game.Resume();
            ShowScreen(GameState.Playing);
        }

        private void QuitToHome()
        {
            PlaySfx("ui_back");
            if (_game != null) _game.QuitToHome();
            ShowScreen(GameState.Home);
        }

        private void ContinueWithStars()
        {
            if (StarBalance() < ContinueCostValue)
            {
                PlaySfx("error");
                ShowToast(Localization.T("not_enough_stars"));
                return;
            }
            PlaySfx("purchase");
            if (_game != null)
            {
                if (!_game.ContinueWithStars())
                {
                    PlaySfx("error");
                    RefreshGameOver();
                }
            }
            else
            {
                AddStars(-ContinueCostValue);
                ShowCountdown(() => ShowScreen(GameState.Playing));
            }
        }

        private void ActivateAbility()
        {
            if (_game != null && !AbilityReady())
            {
                PlaySfx("error");
                if (_abilityReadyBadge != null) { /* badge masqué : simple retour sonore */ }
                return;
            }
            PlaySfx("ability");
            if (_game != null) _game.ActivateAbility();
            RefreshHud();
        }

        /// <summary>
        /// Sélection d'un héros jouable. Les héros « Bientôt » ne sont JAMAIS
        /// envoyés au gameplay : leur carte sert d'aperçu (personnalité/pouvoir).
        /// </summary>
        private void SelectHero(HeroId heroId)
        {
            if (!IsHeroPlayable(heroId))
            {
                PlaySfx("error");
                HeroDefinition soon = GameCatalog.Hero(heroId);
                ShowToast(soon.DisplayName + " — " + Localization.T("soon_desc"));
                ShowPhrase(Localization.IsFrench ? soon.PersonalityFr : soon.PersonalityEn);
                return;
            }
            PlaySfx("ui_click");
            if (_game != null)
            {
                object characters = GetMember(_game, "Characters");
                bool sent = characters != null && CallMethod(characters, "SelectHero",
                    heroId, EquippedSkin(heroId).Index, true);
                if (!sent) CallMethod(_game, "SelectHero", heroId);
            }
            RefreshCharacterSelect();
            RefreshHome();
            RefreshHud();
        }

        private float AbilityCharge01()
        {
            object player = _game != null ? GetMember(_game, "Player") : null;
            float? charge = GetFloatMember(player, "AbilityCharge", "AbilityCharge01");
            return charge.HasValue ? Mathf.Clamp01(charge.Value) : 0f;
        }

        private bool AbilityReady()
        {
            object player = _game != null ? GetMember(_game, "Player") : null;
            bool? ready = GetBoolMember(player, "IsAbilityReady", "AbilityReady");
            if (ready.HasValue) return ready.Value;
            return AbilityCharge01() >= 0.999f;
        }

        private void NotifyGameOfMenuState(GameState state)
        {
            if (_game == null || _notifyingGame) return;
            // Évite la récursion ShowScreen <-> SetState (Home n'a pas de
            // garde d'égalité côté GameManager).
            if (_game.State == state) return;
            if (state == GameState.Playing || state == GameState.Paused ||
                state == GameState.Countdown || state == GameState.GameOver ||
                state == GameState.Boot)
                return;
            _notifyingGame = true;
            try
            {
                if (!CallMethod(_game, "SetState", state))
                    CallMethod(_game, "ChangeState", state);
            }
            finally
            {
                _notifyingGame = false;
            }
        }

        // ==================================================================
        // Données : héros jouables, soldes, skins, stats (défensif)
        // ==================================================================
        /// <summary>
        /// Priorité Mustapha : seul Niko (Royaume de glace) est jouable.
        /// Zia / Kai / Amira sont affichés « Bientôt » (architecture prête).
        /// Ajouter un HeroId ici quand son circuit est développé.
        /// </summary>
        public static bool IsHeroPlayable(HeroId heroId)
        {
            return heroId == HeroId.Niko;
        }

        private static int PlayableHeroCount()
        {
            int count = 0;
            foreach (HeroDefinition hero in GameCatalog.Heroes)
                if (IsHeroPlayable(hero.Id)) count++;
            return count;
        }

        private HeroId SelectedHeroId()
        {
            if (_game != null)
            {
                object characters = GetMember(_game, "Characters");
                object selected = characters != null ? GetMember(characters, "SelectedHero") : null;
                if (selected is HeroId && IsHeroPlayable((HeroId)selected))
                    return (HeroId)selected;
                if (IsHeroPlayable(_game.CurrentHero))
                    return _game.CurrentHero;
            }
            return HeroId.Niko; // repli sûr : héros jouable
        }

        private TrackId SelectedTrackId()
        {
            // Le circuit suit le héros jouable (Niko -> Royaume de glace).
            return GameCatalog.Hero(SelectedHeroId()).Track;
        }

        public void RefreshBalances()
        {
            string stars = FormatNumber(StarBalance());
            string gifts = FormatNumber(GiftBalance());
            foreach (Text text in _starBalanceTexts)
                if (text != null) text.text = stars;
            foreach (Text text in _giftBalanceTexts)
                if (text != null) text.text = gifts;
        }

        private int StarBalance()
        {
            object data = SaveDataObject();
            int? value = GetIntMember(data, "Stars", "TotalStars", "StarBalance");
            if (value.HasValue) return value.Value;
            value = GetIntMember(ServiceObject("Economy"), "Stars", "StarBalance");
            if (value.HasValue) return value.Value;
            return PlayerPrefs.GetInt("pnd_stars", 0);
        }

        private int GiftBalance()
        {
            object data = SaveDataObject();
            int? value = GetIntMember(data, "Gifts", "TotalGifts", "GiftBalance");
            if (value.HasValue) return value.Value;
            return PlayerPrefs.GetInt("pnd_gifts", 0);
        }

        private void AddStars(int delta)
        {
            if (delta == 0) return;
            object economy = ServiceObject("Economy");
            if (economy != null && delta > 0 && CallMethod(economy, "AddStars", delta)) { PersistSave(); return; }
            if (economy != null && delta < 0 && CallMethod(economy, "SpendStars", -delta)) { PersistSave(); return; }
            object data = SaveDataObject();
            int? current = GetIntMember(data, "Stars", "TotalStars", "StarBalance");
            if (data != null && current.HasValue &&
                SetMember(data, Mathf.Max(0, current.Value + delta), "Stars", "TotalStars", "StarBalance"))
            {
                PersistSave();
                return;
            }
            PlayerPrefs.SetInt("pnd_stars", Mathf.Max(0, PlayerPrefs.GetInt("pnd_stars", 0) + delta));
            PlayerPrefs.Save();
        }

        private int BestScore()
        {
            int best = PlayerPrefs.GetInt("pnd_best_score", 0);
            int? value = GetIntMember(SaveDataObject(), "BestScore", "HighScore");
            if (value.HasValue) best = Mathf.Max(best, value.Value);
            if (_game != null) best = Mathf.Max(best, _game.BestScore);
            return best;
        }

        private int BestDistance()
        {
            int? value = GetIntMember(StatsObject(), "BestDistance", "MaxDistance");
            if (value.HasValue) return value.Value;
            value = GetIntMember(SaveDataObject(), "BestDistance", "MaxDistance");
            return value ?? 0;
        }

        private int StatInt(params string[] names)
        {
            int? value = GetIntMember(StatsObject(), names);
            if (value.HasValue) return value.Value;
            value = GetIntMember(SaveDataObject(), names);
            return value ?? 0;
        }

        private int MissionProgress(MissionDef mission)
        {
            switch (mission.Kind)
            {
                case MissionKind.Gifts:
                    return Mathf.Max(StatInt("TotalGifts", "GiftsCollected"), GiftBalance());
                case MissionKind.Stars:
                    return Mathf.Max(StatInt("TotalStars", "StarsCollected"), StarBalance());
                case MissionKind.Distance:
                    return Mathf.Max(BestDistance(),
                        _game != null ? Mathf.FloorToInt(_game.Distance) : 0);
                case MissionKind.Score:
                    return Mathf.Max(BestScore(), _game != null ? _game.Score : 0);
                case MissionKind.Runs:
                    return StatInt("TotalRuns", "RunsPlayed", "GamesPlayed");
                case MissionKind.Combo:
                    return Mathf.Max(StatInt("BestCombo", "MaxCombo"),
                        _game != null ? _game.ComboMultiplier : 0);
                default:
                    return 0;
            }
        }

        // --- Skins -------------------------------------------------------
        private bool IsSkinOwned(SkinDef skin)
        {
            if (skin.Index == 0) return true;
            object economy = ServiceObject("Economy");
            object result;
            if (economy != null && TryCallMethod(economy, "IsSkinOwned", out result, skin.Hero, skin.Index)
                && result is bool)
                return (bool)result;
            if (PlayerPrefs.GetInt("pnd_skin_" + skin.Id, 0) == 1) return true;
            object owned = GetMember(SaveDataObject(), "OwnedSkins", "UnlockedSkins");
            // Clé réelle SaveData : "hero:skin" (ex. "0:1").
            return CollectionContains(owned, (int)skin.Hero + ":" + skin.Index)
                || CollectionContains(owned, skin.Id);
        }

        private int OwnedSkinCount()
        {
            int count = 0;
            foreach (SkinDef skin in Skins)
                if (IsSkinOwned(skin)) count++;
            return count;
        }

        private string EquippedSkinId(HeroId heroId)
        {
            string fallback = PlayerPrefs.GetString("pnd_equipped_" + heroId, string.Empty);
            object equipped = GetMember(SaveDataObject(), "EquippedSkins", "EquippedSkin");
            string fromSave = null;
            // Format réel : int[4], index = (int)HeroId, valeur = index de skin.
            var list = equipped as System.Collections.IList;
            if (list != null && (int)heroId < list.Count && list[(int)heroId] != null)
            {
                int skinIndex;
                if (int.TryParse(list[(int)heroId].ToString(), out skinIndex))
                    foreach (SkinDef candidate in Skins)
                        if (candidate.Hero == heroId && candidate.Index == skinIndex)
                            fromSave = candidate.Id;
            }
            if (fromSave == null)
                fromSave = DictionaryLookup(equipped, heroId.ToString())
                    ?? DictionaryLookup(equipped, ((int)heroId).ToString());
            string id = !string.IsNullOrEmpty(fromSave) ? fromSave : fallback;
            foreach (SkinDef skin in Skins)
                if (skin.Hero == heroId && skin.Id == id && IsSkinOwned(skin))
                    return id;
            foreach (SkinDef skin in Skins)
                if (skin.Hero == heroId && skin.Price == 0)
                    return skin.Id;
            return string.Empty;
        }

        private SkinDef EquippedSkin(HeroId heroId)
        {
            string id = EquippedSkinId(heroId);
            foreach (SkinDef skin in Skins)
                if (skin.Id == id) return skin;
            foreach (SkinDef skin in Skins)
                if (skin.Hero == heroId) return skin;
            return Skins[0];
        }

        private bool TryBuySkin(SkinDef skin)
        {
            object economy = ServiceObject("Economy");
            object result;
            // API réelle : TryBuySkin(HeroId, skinIndex), équipe automatiquement.
            if (economy != null && TryCallMethod(economy, "TryBuySkin", out result, skin.Hero, skin.Index))
            {
                if (result is bool && !(bool)result) return false;
                MarkSkinOwned(skin);
                PersistSave();
                return true;
            }
            // Repli : l'UI débite les étoiles elle-même.
            if (StarBalance() < skin.Price) return false;
            AddStars(-skin.Price);
            MarkSkinOwned(skin);
            PersistSave();
            return true;
        }

        private void MarkSkinOwned(SkinDef skin)
        {
            PlayerPrefs.SetInt("pnd_skin_" + skin.Id, 1);
            PlayerPrefs.Save();
            object owned = GetMember(SaveDataObject(), "OwnedSkins", "UnlockedSkins");
            string key = (int)skin.Hero + ":" + skin.Index;
            if (owned != null && !CollectionContains(owned, key))
                CallMethod(owned, "Add", key);
        }

        private void EquipSkin(SkinDef skin)
        {
            PlayerPrefs.SetString("pnd_equipped_" + skin.Hero, skin.Id);
            PlayerPrefs.Save();
            object economy = ServiceObject("Economy");
            if (economy == null || !CallMethod(economy, "EquipSkin", skin.Hero, skin.Index))
            {
                object equipped = GetMember(SaveDataObject(), "EquippedSkins", "EquippedSkin");
                var list = equipped as System.Collections.IList;
                if (list != null && (int)skin.Hero < list.Count)
                {
                    try { list[(int)skin.Hero] = skin.Index; } catch { /* repli PlayerPrefs déjà fait */ }
                }
                else
                {
                    DictionarySet(equipped, skin.Hero.ToString(), skin.Id);
                }
            }
            // Rafraîchit le modèle 3D avec la tenue équipée.
            if (_game != null)
            {
                object characters = GetMember(_game, "Characters");
                if (characters != null)
                    CallMethod(characters, "SelectHero", skin.Hero, skin.Index, false);
            }
            PersistSave();
        }

        // --- Réglages ----------------------------------------------------
        private void LoadLanguagePreference()
        {
            string language = GetStringMember(SaveDataObject(), "Language", "Locale");
            if (string.IsNullOrEmpty(language))
                language = PlayerPrefs.GetString("pnd_language", "fr");
            // Sans déclencher de reconstruction pendant la construction initiale.
            if (_languageSubscribed) Localization.Changed -= OnLanguageChanged;
            Localization.SetLanguage(language);
            if (_languageSubscribed) Localization.Changed += OnLanguageChanged;
        }

        private float MusicVolume()
        {
            float? value = GetFloatMember(SaveDataObject(), "MusicVolume", "Music");
            if (value.HasValue) return Mathf.Clamp01(value.Value);
            return PlayerPrefs.GetFloat("pnd_volume_music", PlayerPrefs.GetFloat("pnd_music_volume", 0.8f));
        }

        private float SfxVolume()
        {
            float? value = GetFloatMember(SaveDataObject(), "SfxVolume", "Sfx", "SoundVolume");
            if (value.HasValue) return Mathf.Clamp01(value.Value);
            return PlayerPrefs.GetFloat("pnd_volume_sfx", PlayerPrefs.GetFloat("pnd_sfx_volume", 0.9f));
        }

        private bool VibrationEnabled()
        {
            bool? value = GetBoolMember(SaveDataObject(), "Vibration", "Vibrations", "Haptics");
            if (value.HasValue) return value.Value;
            return PlayerPrefs.GetInt("pnd_vibration", 1) == 1;
        }

        private void ApplyVolumes(float music, float sfx)
        {
            music = Mathf.Clamp01(music);
            sfx = Mathf.Clamp01(sfx);
            PlayerPrefs.SetFloat("pnd_volume_music", music);
            PlayerPrefs.SetFloat("pnd_volume_sfx", sfx);
            PlayerPrefs.SetFloat("pnd_music_volume", music);
            PlayerPrefs.SetFloat("pnd_sfx_volume", sfx);
            PlayerPrefs.Save();
            SetDataMember(music, "MusicVolume");
            SetDataMember(sfx, "SfxVolume");
            object audio = ServiceObject("Audio");
            if (audio != null && !CallMethod(audio, "SetVolumes", music, sfx))
            {
                CallMethod(audio, "SetMusicVolume", music);
                CallMethod(audio, "SetSfxVolume", sfx);
            }
            PersistSave();
        }

        private void PlaySfx(string name)
        {
            object audio = ServiceObject("Audio");
            if (audio == null) return;
            // Traduction vers les noms de clips réels d'AudioManager.
            string mapped;
            switch (name)
            {
                case "ui_click": case "ui_back": case "equip": mapped = "click"; break;
                case "purchase": case "ability": mapped = "powerup"; break;
                case "claim": mapped = "mission"; break;
                case "ability_ready": mapped = "combo"; break;
                case "error": mapped = "land"; break;
                default: mapped = name; break;
            }
            CallMethod(audio, "PlaySfx", mapped);
        }

        // ==================================================================
        // Accès défensif aux services (réflexion, jamais de crash)
        // ==================================================================
        private object ServiceObject(string propertyName)
        {
            object service = _game != null ? GetMember(_game, propertyName) : null;
            if (service != null) return service;
            // Replis sur les singletons réels des services.
            try
            {
                if (propertyName == "Economy") return EconomyManager.Instance;
                if (propertyName == "Missions") return MissionManager.Instance;
            }
            catch { /* service indisponible : l'UI utilise ses replis */ }
            return null;
        }

        private object SaveDataObject()
        {
            // SaveManager est statique : accès direct à la source de vérité.
            try { return SaveManager.Data; }
            catch { return null; }
        }

        private object StatsObject()
        {
            object data = SaveDataObject();
            return data != null ? GetMember(data, "Stats") : null;
        }

        private void SetDataMember(object value, params string[] names)
        {
            object data = SaveDataObject();
            if (data != null) SetMember(data, value, names);
        }

        private void PersistSave()
        {
            try { SaveManager.Save(); }
            catch { /* sauvegarde indisponible : replis PlayerPrefs déjà écrits */ }
        }

        private static object GetMember(object target, params string[] names)
        {
            if (target == null) return null;
            Type type = target.GetType();
            foreach (string name in names)
            {
                try
                {
                    PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                    if (property != null && property.CanRead) return property.GetValue(target, null);
                    FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (field != null) return field.GetValue(target);
                }
                catch { /* membre inaccessible : on essaie le suivant */ }
            }
            return null;
        }

        private static bool SetMember(object target, object value, params string[] names)
        {
            if (target == null || value == null) return false;
            Type type = target.GetType();
            foreach (string name in names)
            {
                try
                {
                    PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                    if (property != null && property.CanWrite)
                    {
                        property.SetValue(target, ConvertValue(value, property.PropertyType), null);
                        return true;
                    }
                    FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (field != null)
                    {
                        field.SetValue(target, ConvertValue(value, field.FieldType));
                        return true;
                    }
                }
                catch { /* type incompatible : on essaie le suivant */ }
            }
            return false;
        }

        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null || targetType.IsInstanceOfType(value)) return value;
            if (targetType.IsEnum) return Enum.Parse(targetType, value.ToString(), ignoreCase: true);
            return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }

        private static int? GetIntMember(object target, params string[] names)
        {
            object value = GetMember(target, names);
            if (value == null) return null;
            try { return Convert.ToInt32(value, CultureInfo.InvariantCulture); }
            catch { return null; }
        }

        private static float? GetFloatMember(object target, params string[] names)
        {
            object value = GetMember(target, names);
            if (value == null) return null;
            try { return Convert.ToSingle(value, CultureInfo.InvariantCulture); }
            catch { return null; }
        }

        private static bool? GetBoolMember(object target, params string[] names)
        {
            object value = GetMember(target, names);
            if (value is bool) return (bool)value;
            return null;
        }

        private static string GetStringMember(object target, params string[] names)
        {
            object value = GetMember(target, names);
            return value != null ? value.ToString() : null;
        }

        private static bool CallMethod(object target, string name, params object[] args)
        {
            object ignored;
            return TryCallMethod(target, name, out ignored, args);
        }

        private static bool TryCallMethod(object target, string name, out object result, params object[] args)
        {
            result = null;
            if (target == null) return false;
            try
            {
                foreach (MethodInfo method in target.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (method.Name != name) continue;
                    ParameterInfo[] parameters = method.GetParameters();
                    if (parameters.Length < args.Length) continue;
                    var converted = new object[parameters.Length];
                    bool compatible = true;
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        if (i < args.Length)
                        {
                            try { converted[i] = ConvertValue(args[i], parameters[i].ParameterType); }
                            catch { compatible = false; break; }
                        }
                        else if (parameters[i].HasDefaultValue)
                        {
                            converted[i] = parameters[i].DefaultValue;
                        }
                        else { compatible = false; break; }
                    }
                    if (!compatible) continue;
                    result = method.Invoke(target, converted);
                    return true;
                }
            }
            catch { /* service absent ou en erreur : l'UI continue sans lui */ }
            return false;
        }

        private static bool CollectionContains(object collection, string item)
        {
            if (collection == null) return false;
            var enumerable = collection as System.Collections.IEnumerable;
            if (enumerable == null) return false;
            foreach (object entry in enumerable)
                if (entry != null && entry.ToString() == item) return true;
            return false;
        }

        private static string DictionaryLookup(object dictionary, string key)
        {
            if (dictionary == null || key == null) return null;
            var dict = dictionary as System.Collections.IDictionary;
            if (dict == null) return null;
            foreach (System.Collections.DictionaryEntry entry in dict)
                if (entry.Key != null && entry.Key.ToString() == key && entry.Value != null)
                    return entry.Value.ToString();
            return null;
        }

        private static void DictionarySet(object dictionary, string key, string value)
        {
            var dict = dictionary as System.Collections.IDictionary;
            if (dict == null) return;
            try
            {
                // Clé HeroId si le dictionnaire est typé ainsi, sinon string.
                foreach (System.Collections.DictionaryEntry entry in dict)
                {
                    if (entry.Key is HeroId)
                    {
                        HeroId heroId;
                        if (Enum.TryParse(key, out heroId)) dict[heroId] = value;
                        return;
                    }
                    break;
                }
                dict[key] = value;
            }
            catch { /* dictionnaire non modifiable : repli PlayerPrefs déjà fait */ }
        }

        private static string FormatNumber(int value)
        {
            CultureInfo culture = Localization.IsFrench
                ? CultureInfo.GetCultureInfo("fr-FR")
                : CultureInfo.GetCultureInfo("en-US");
            return value.ToString("N0", culture);
        }
    }
}
