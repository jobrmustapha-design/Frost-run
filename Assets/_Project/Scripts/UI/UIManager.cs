// =============================================================================
// FROST RUN — UIManager.cs  (agent UI/UX, refonte premium 2026-12-13)
// Construit TOUTE l'interface au runtime sous un Canvas uGUI (aucun prefab,
// aucun package externe). Référence portrait 1080x1920, safe areas, police
// Typographie premium V3.0 : Titan One (titres), Lilita One (boutons),
 // Baloo 2 ExtraBold/SemiBold (UI/texte) — voir UiFactory + docs/LICENSES.md.
// Le héros 3D est affiché par le bootstrap DERRIÈRE l'UI : menu et sélection
// laissent le centre transparent (présentation rotative tactile).
//
// ÉCRANS : Boot (logo), Accueil (logo glace/or + ruban rouge, neige, héros
// 3D, JOUER pulsant, monnaies pièces/cadeaux/étoiles, record, missions du
// jour, nav Personnages/Boutique/Missions/Stats + Réglages/Aide), Sélection
// 5 personnages (CharacterSelectionManager : panneaux diagonaux, rotation,
// jauges, phrase signature, déblocage), Boutique à onglets (Héros / Tenues
// + accessoires / Bonus / Monnaies), Missions (timer de reset, résumé,
// difficulté, récompenses XP+pièces, réclamer) + Statistiques, Réglages
// (musique/SFX/vibration/langue FR-EN), Aide, HUD (score, distance,
// pièces/cadeaux/étoiles de course, multiplicateur, bonus actif avec temps,
// indicateur de poursuite, pouvoir, pause), Pause, Game Over (compteur
// défilant, récompenses, record, missions réclamables, Continuer étoiles).
//
// API PUBLIQUE (contrat) : Initialize(GameManager), ShowScreen(GameState),
// RefreshHud(), ShowPhrase(string), ShowCountdown(Action), ShowBanner,
// ShowToast, ShowStats, CurrentScreen, RefreshBalances,
// NotifyPowerUp(UiPowerUpState), NotifyChaser(UiChaserState),
// NotifyStumble(), IsHeroPlayable(HeroId),
// ShowHudEvent(UiHudEventKind/UiHudEventState) + UpdateHudEventProgress
// + HideHudEvent (événements aléatoires), SetGameOverCapture(Sprite).
//
// INTÉGRATIONS PARALLÈLES : voir UiIntegration.cs (interfaces typées
// ICharacterRosterProvider / IPowerUpHudProvider / IChaserHudProvider +
// replis locaux persistés). Aucune réflexion pour les nouveaux systèmes ;
// l'ancien accès défensif aux services existants (Economy/Mission/Save/
// Audio via GameManager) est conservé tel quel car il fonctionne.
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
            public string Id; public HeroId Hero; public string HeroKey; public int Index; public int Price;
            public string NameFr; public string NameEn;
            public string DescFr; public string DescEn;
            public Color Primary; public Color Secondary; public Color Accent;
            public string Key => HeroKey ?? Hero.ToString().ToLowerInvariant();
            public string Name => Localization.IsFrench ? NameFr : NameEn;
            public string Desc => Localization.IsFrench ? DescFr : DescEn;
        }

        private static readonly SkinDef[] Skins =
        {
            new SkinDef { Id = "niko_classic", Hero = HeroId.Niko, Index = 0, Price = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Manteau turquoise et écharpe rouge, sa tenue signature.", DescEn = "Teal coat and red scarf, his signature outfit.",
                Primary = DesignSystem.Hex(0x14919B), Secondary = DesignSystem.CoralRed, Accent = DesignSystem.PremiumGold },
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

            // Santa : clé texte tant que HeroId ne le contient pas
            // (TODO-INTEGRATION personnages : HeroId.Santa + skins Economy).
            new SkinDef { Id = "santa_classic", HeroKey = "santa", Index = 0, Price = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Le manteau rouge légendaire et la grande barbe blanche.", DescEn = "The legendary red coat and big white beard.",
                Primary = DesignSystem.Hex(0xD62839), Secondary = DesignSystem.SoftWhite, Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "santa_aurora", HeroKey = "santa", Index = 1, Price = 150,
                NameFr = "Aurore polaire", NameEn = "Polar Aurora",
                DescFr = "Des reflets d'aurore boréale sur le manteau.", DescEn = "Northern-lights shimmer across the coat.",
                Primary = DesignSystem.Hex(0x0E7C86), Secondary = DesignSystem.SoftWhite, Accent = DesignSystem.ElectricCyan },
            new SkinDef { Id = "santa_golden", HeroKey = "santa", Index = 2, Price = 350,
                NameFr = "Père Noël doré", NameEn = "Golden Santa",
                DescFr = "Or, velours et majesté de la tournée.", DescEn = "Gold, velvet and gift-run majesty.",
                Primary = DesignSystem.PremiumGold, Secondary = DesignSystem.SoftWhite, Accent = DesignSystem.CoralRed },
        };

        // ------------------------------------------------------------------
        // Boutique : accessoires, améliorations de bonus, échanges monnaies
        // ------------------------------------------------------------------
        private class AccessoryDef
        {
            public string Id; public string NameKey; public string Glyph; public int Price;
            public Color Color;
        }

        private static readonly AccessoryDef[] Accessories =
        {
            new AccessoryDef { Id = "acc_glasses", NameKey = "acc_glasses", Glyph = "◉◉", Price = 60,
                Color = DesignSystem.ElectricCyan },
            new AccessoryDef { Id = "acc_scarf", NameKey = "acc_scarf", Glyph = "≋", Price = 90,
                Color = DesignSystem.SuccessGreen },
            new AccessoryDef { Id = "acc_helmet", NameKey = "acc_helmet", Glyph = "⬢", Price = 140,
                Color = DesignSystem.Hex(0xFF4FD8) },
            new AccessoryDef { Id = "acc_crown", NameKey = "acc_crown", Glyph = "♛", Price = 300,
                Color = DesignSystem.PremiumGold },
        };

        private class UpgradeDef
        {
            public string Id; public string NameKey; public string DescKey; public string Glyph;
            public Color Color;
        }

        private static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { Id = "magnet", NameKey = "upgrade_magnet", DescKey = "upgrade_magnet_desc",
                Glyph = "U", Color = DesignSystem.Hex(0xFF4FD8) },
            new UpgradeDef { Id = "shield", NameKey = "upgrade_shield", DescKey = "upgrade_shield_desc",
                Glyph = "◇", Color = DesignSystem.ElectricCyan },
            new UpgradeDef { Id = "boots", NameKey = "upgrade_boots", DescKey = "upgrade_boots_desc",
                Glyph = "»", Color = DesignSystem.SuccessGreen },
            new UpgradeDef { Id = "score_x2", NameKey = "upgrade_score_x2", DescKey = "upgrade_score_x2_desc",
                Glyph = "x2", Color = DesignSystem.PremiumGold },
        };

        // Échanges entre monnaies existantes (aucun achat réel / IAP ici :
        // TODO-INTEGRATION boutique : packs IAP via le store quand décidé).
        private class ExchangeDef
        {
            public string Id; public string TitleKey; public string Glyph; public Color Color;
            public int CostAmount; public string CostCurrency;   // "gifts" | "stars" | "coins"
            public int GainAmount; public string GainCurrency;
        }

        private static readonly ExchangeDef[] Exchanges =
        {
            new ExchangeDef { Id = "ex_gifts_stars", TitleKey = "currency_gifts_stars", Glyph = "★",
                Color = DesignSystem.PremiumGold, CostAmount = 10, CostCurrency = "gifts",
                GainAmount = 40, GainCurrency = "stars" },
            new ExchangeDef { Id = "ex_stars_coins", TitleKey = "currency_stars_coins", Glyph = "●",
                Color = DesignSystem.PremiumGold, CostAmount = 25, CostCurrency = "stars",
                GainAmount = 100, GainCurrency = "coins" },
            new ExchangeDef { Id = "ex_coins_gifts", TitleKey = "currency_coins_gifts", Glyph = "◆",
                Color = DesignSystem.CoralRed, CostAmount = 150, CostCurrency = "coins",
                GainAmount = 8, GainCurrency = "gifts" },
            new ExchangeDef { Id = "ex_stars_gifts", TitleKey = "currency_stars_gifts", Glyph = "◆",
                Color = DesignSystem.CoralRed, CostAmount = 60, CostCurrency = "stars",
                GainAmount = 12, GainCurrency = "gifts" },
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
        private bool _settingsFromPause;
        private bool _languageSubscribed;
        private readonly List<GameState> _returnStack = new List<GameState>();

        public GameState CurrentScreen => _current;

        // Références rafraîchies dynamiquement
        private readonly List<Text> _starBalanceTexts = new List<Text>();
        private readonly List<Text> _giftBalanceTexts = new List<Text>();
        private readonly List<Text> _coinBalanceTexts = new List<Text>();
        private Text _homeHeroName, _homeTrackName, _homeBestScore;
        private RectTransform _homeHeroAvatarHost;
        private readonly List<UiGauge> _homeMissionGauges = new List<UiGauge>();
        private readonly List<Text> _homeMissionLabels = new List<Text>();
        private readonly List<Text> _homeMissionProgress = new List<Text>();

        // Sélection personnages (déléguée à CharacterSelectionManager)
        private CharacterSelectionManager _characterSelect;

        // Sélection circuits (déléguée à CircuitSelectionManager, V2.0)
        private CircuitSelectionManager _circuitSelect;
        private List<UiCharacterInfo> _characters = new List<UiCharacterInfo>();
        private int _characterFocus;
        private HeroId _lastGameplayHero = HeroId.Niko;

        // Boutique à onglets : 0 Héros, 1 Tenues, 2 Bonus, 3 Monnaies
        private RectTransform _shopContent;
        private readonly List<Button> _shopTabButtons = new List<Button>();
        private int _shopTab = 1;
        private string _shopHeroKey = "niko";

        private RectTransform _missionsContent, _statsContent;
        private Button _missionsTabButton, _statsTabButton;
        private bool _statsTabActive;
        private Text _missionsResetLabel;
        private Text _missionsSummaryCompleted, _missionsSummaryProgress, _missionsSummaryLocked;

        // HUD
        private Text _hudScore, _hudDistance, _hudGifts, _hudStars, _hudCoins, _hudCombo;
        private RectTransform _hudPowerUpBar;
        private Text _hudPowerUpLabel, _hudPowerUpTime;
        private UiGauge _hudPowerUpGauge;
        private Image _hudPowerUpIconBg;
        private Text _hudPowerUpGlyph;
        private RectTransform _hudChaser;
        private Text _hudChaserLabel;
        private UiGauge _hudChaserGauge;
        private Image _hudChaserVignette;
        private UiPowerUpState _pushedPowerUp;
        private float _pushedPowerUpUntil;
        private UiChaserState _pushedChaser;
        private float _pushedChaserUntil;
        private float _stumbleFlashUntil;
        private RectTransform _hudComboBadge;
        private Image _abilityRing;
        private Text _abilityIcon, _abilityChargeLabel;
        private RectTransform _abilityReadyBadge;
        private UiPulse _abilityPulse;
        private RectTransform _hudPortraitHost;
        private string _hudPortraitHeroId;
        private int _lastScore = -1, _lastCombo = -1, _lastZone;
        private bool _lastAbilityReady;
        private float _lastDistance;

        // Pause / game over
        private Text _pauseSummary;
        private Text _goCause, _goScore, _goRecord, _goDistance, _goGifts, _goStars;
        private UiCountUp _goScoreCountUp;
        private Text _goSignature;
        private RectTransform _goRecordBadge, _goMissionsHost;
        private Button _continueButton;
        private RectTransform _goAvatarHost;
        private readonly List<Text> _goRatingStars = new List<Text>();
        private RectTransform _goCaptureFrame;
        private Image _goCaptureImage;
        private Sprite _goCaptureSprite;

        // Overlays
        private RectTransform _phraseBubble;
        private Text _phraseText;
        private Coroutine _phraseRoutine;
        private RectTransform _banner;
        private Text _bannerText;
        private Coroutine _bannerRoutine;
        private RectTransform _eventBanner;
        private Image _eventBannerOutline;
        private Image _eventIconBg;
        private Text _eventGlyph, _eventTitle, _eventSubtitle;
        private UiGauge _eventGauge;
        private Coroutine _eventRoutine;
        private bool _eventManualProgress;
        private RectTransform _toast;
        private Text _toastText;
        private Coroutine _toastRoutine;

        // Hiérarchie visuelle HUD (1.3.0) : alerte poursuivant (critique)
        // > badge d'action / pouvoir prêt > événement > combo/bonus/
        // bannière/phrase. Sous alerte critique, les éléments secondaires
        // passent en fondu (CanvasGroup) et les nouvelles bannières/phrases
        // non urgentes attendent en file (avec expiration) au lieu de
        // s'empiler sur l'alerte.
        private CanvasGroup _comboGroup, _powerUpGroup, _phraseGroup, _bannerGroup, _eventGroup;
        private bool _chaserCritical;
        private bool _chaserNear;
        private bool _bannerUrgent;
        private string _pendingBanner;
        private float _pendingBannerUntil;
        private string _pendingPhrase;
        private float _pendingPhraseUntil;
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
            // Héros sélectionné (5 personnages) : modèle de présentation aligné.
            _characters = UiIntegration.GetCharacters();
            UiCharacterInfo selected = SelectedCharacter();
            _characterFocus = Mathf.Max(0, _characters.IndexOf(selected));
            if (selected != null && selected.HasHeroId)
            {
                _lastGameplayHero = selected.Hero;
                PreviewHeroModel(selected.Hero);
            }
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
            if (_current == GameState.Missions && _missionsResetLabel != null && !_statsTabActive)
                _missionsResetLabel.text = Localization.T("missions_reset_in", MissionsResetCountdown());

            // Événements aléatoires notifiés via UiIntegration (gameplay).
            if (UiIntegration.HudEventClearRequested)
            {
                UiIntegration.HudEventClearRequested = false;
                HideHudEvent();
            }
            if (UiIntegration.PendingHudEvent != null && _current == GameState.Playing)
            {
                UiHudEventState pending = UiIntegration.PendingHudEvent;
                UiIntegration.PendingHudEvent = null;
                ShowHudEvent(pending);
            }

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
                case GameState.CircuitSelect:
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
            {
                _returnStack.Add(_current);
                // Réglages depuis la Pause : ne pas écraser l'état Paused du
                // GameManager, sinon Resume() refuse de reprendre.
                _settingsFromPause = _current == GameState.Paused;
            }
            if (state == GameState.Playing) _continueUsed = false;

            // Sortie sélection/boutique : le modèle 3D redevient le héros
            // sélectionné (l'aperçu d'un héros verrouillé ne doit pas fuiter
            // dans le menu ni dans la course) et sa rotation est remise à zéro.
            bool leavingPreview = (_current == GameState.CharacterSelect || _current == GameState.Shop)
                && state != GameState.CharacterSelect && state != GameState.Shop;
            if (leavingPreview)
            {
                if (_characterSelect != null && _characterSelect.DragRotate != null)
                    _characterSelect.DragRotate.ResetRotation();
                RestoreSelectedModel();
            }
            // Sortie sélection circuits (hors course) : l'aperçu 3D revient
            // au circuit choisi (un circuit verrouillé prévisualisé ne fuit pas).
            if (_current == GameState.CircuitSelect
                && state != GameState.CircuitSelect
                && state != GameState.Playing && state != GameState.Countdown)
                PreviewCircuit(CircuitCatalog.SelectedTrack);

            _current = state;
            foreach (KeyValuePair<GameState, RectTransform> pair in _screens)
            {
                bool active = pair.Key == state;
                if (pair.Value != null && pair.Value.gameObject.activeSelf != active)
                    pair.Value.gameObject.SetActive(active);
            }

            // Overlays de course : jamais par-dessus pause/menus/game over.
            if (state != GameState.Playing && state != GameState.Countdown)
            {
                if (_phraseBubble != null) _phraseBubble.gameObject.SetActive(false);
                if (_banner != null) _banner.gameObject.SetActive(false);
                HideHudEvent();
                // File d'attente et fondus de priorité : repartir à zéro
                // pour ne pas retrouver un HUD assombri à la course suivante.
                _pendingBanner = null;
                _pendingPhrase = null;
                _bannerUrgent = false;
                _chaserCritical = false;
                _chaserNear = false;
                ResetHudPriorityAlpha();
            }

            switch (state)
            {
                case GameState.Home: RefreshHome(); break;
                case GameState.CharacterSelect:
                    _characters = UiIntegration.GetCharacters();
                    _characterFocus = Mathf.Max(0, _characters.IndexOf(SelectedCharacter()));
                    OnCharacterFocusChanged(_characterFocus);
                    break;
                case GameState.Shop:
                    _shopHeroKey = SelectedCharacter().Id;
                    RefreshShop();
                    break;
                case GameState.CircuitSelect:
                    RefreshCircuitSelect();
                    break;
                case GameState.Missions: RefreshMissionsScreen(); break;
                case GameState.GameOver: RefreshGameOver(); break;
                case GameState.Paused:
                    if (_pauseSummary != null)
                        _pauseSummary.text = Localization.T("pause_score",
                            FormatNumber(_game != null ? _game.Score : 0),
                            FormatNumber(_game != null ? Mathf.FloorToInt(_game.Distance) : 0));
                    break;
                case GameState.Playing:
                case GameState.Countdown: RefreshHud(); break;
            }
            RefreshBalances();

            CanvasGroup group;
            RectTransform screenRt;
            if (_screenGroups.TryGetValue(state, out group) && group != null && isActiveAndEnabled
                && _screens.TryGetValue(state, out screenRt) && screenRt != null)
                StartCoroutine(UiFactory.SlideIn(screenRt, group,
                    state == GameState.Home ? -70f : 70f, 0.30f));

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
            // Game over : la cause du crash est déjà dans la carte.
            // Sélection : la phrase est déjà dans la bulle signature sous
            // l'archétype ; la bulle flottante recouvrait les jauges (1.1.0).
            if (_current == GameState.GameOver || _current == GameState.CharacterSelect
                || _current == GameState.CircuitSelect) return;
            if (_phraseBubble == null) return;
            // Alerte poursuivant critique : la phrase attend (file courte)
            // au lieu de concurrencer l'alerte en bas d'écran.
            if (_chaserCritical && _current == GameState.Playing)
            {
                _pendingPhrase = phrase;
                _pendingPhraseUntil = Time.unscaledTime + 4f;
                return;
            }
            _phraseText.text = phrase;
            _phraseBubble.gameObject.SetActive(true);
            if (_phraseRoutine != null) StopCoroutine(_phraseRoutine);
            _phraseRoutine = StartCoroutine(PhraseRoutine());
        }

        /// <summary>
        /// Bannière centrale (nouvelle zone, vitesse, événement).
        /// Sous alerte poursuivant critique, une bannière non urgente est
        /// mise en file (4 s max) puis affichée quand l'alerte retombe ;
        /// <paramref name="urgent"/> (trébuchement) s'affiche immédiatement
        /// et reste à pleine opacité.
        /// </summary>
        public void ShowBanner(string message, bool urgent = false)
        {
            if (string.IsNullOrEmpty(message)) return;
            EnsureBuilt();
            if (_banner == null || IsHudEventVisible) return;
            if (_chaserCritical && !urgent && _current == GameState.Playing)
            {
                _pendingBanner = message;
                _pendingBannerUntil = Time.unscaledTime + 4f;
                return;
            }
            _bannerUrgent = urgent;
            _bannerText.text = message;
            _banner.gameObject.SetActive(true);
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(BannerRoutine());
        }

        /// <summary>
        /// Petit message de confirmation. Positionné dans une bande libre
        /// selon l'écran (jamais sur un bouton/texte) : bas au-dessus de la
        /// nav en menu, zone héros en sélection, haut libre en game over.
        /// </summary>
        public void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            EnsureBuilt();
            if (_toast == null) return;
            if (_current == GameState.CharacterSelect)
                UiFactory.SetRect(_toast, 0.5f, 0.5f, 0f, 180f, 760f, 92f);
            else if (_current == GameState.CircuitSelect)
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, 452f, 860f, 92f);
            else if (_current == GameState.GameOver)
                UiFactory.SetRect(_toast, 0.5f, 1f, 0f, -96f, 760f, 80f);
            else
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, 198f, 800f, 72f);
            _toastText.text = message;
            _toast.gameObject.SetActive(true);
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine());
        }

        // ------------------------------------------------------------------
        // Événements aléatoires de course (tempête, pluie de cadeaux,
        // train doré) : bannière dédiée sous la barre de bonus, prioritaire
        // sur la bannière de zone. Branchement intégration :
        //   ShowHudEvent(UiHudEventKind.Storm);
        //   ShowHudEvent(new UiHudEventState { Kind = UiHudEventKind.GiftRain,
        //                                      DurationSeconds = 6f });
        //   UpdateHudEventProgress(remaining01); // optionnel, sinon auto
        //   HideHudEvent();                      // fin anticipée
        // ou sans référence UIManager : UiIntegration.NotifyHudEvent(...).
        // ------------------------------------------------------------------
        public bool IsHudEventVisible =>
            _eventBanner != null && _eventBanner.gameObject.activeSelf;

        public void ShowHudEvent(UiHudEventKind kind, string title = null,
            string subtitle = null, float durationSeconds = 3.5f)
        {
            ShowHudEvent(new UiHudEventState
            {
                Kind = kind,
                Title = title,
                Subtitle = subtitle,
                DurationSeconds = durationSeconds,
            });
        }

        public void ShowHudEvent(UiHudEventState state)
        {
            if (state == null) return;
            EnsureBuilt();
            if (_eventBanner == null) return;
            // Prioritaire sur la bannière de zone (même emplacement).
            if (_banner != null) _banner.gameObject.SetActive(false);
            if (_bannerRoutine != null) { StopCoroutine(_bannerRoutine); _bannerRoutine = null; }
            _bannerUrgent = false;
            _pendingBanner = null; // l'événement remplace la bannière en file

            string titleKey, subtitleKey, glyph;
            Color color;
            switch (state.Kind)
            {
                case UiHudEventKind.Storm:
                    titleKey = "event_storm_title"; subtitleKey = "event_storm_sub";
                    glyph = "≋"; color = DesignSystem.ElectricCyan; break;
                case UiHudEventKind.GiftRain:
                    titleKey = "event_gift_rain_title"; subtitleKey = "event_gift_rain_sub";
                    glyph = "◆"; color = DesignSystem.CoralRed; break;
                case UiHudEventKind.GoldenTrain:
                    titleKey = "event_golden_train_title"; subtitleKey = "event_golden_train_sub";
                    glyph = "★"; color = DesignSystem.PremiumGold; break;
                default:
                    titleKey = "event_custom_title"; subtitleKey = null;
                    glyph = "★"; color = DesignSystem.Hex(0xFF4FD8); break;
            }
            if (state.Color.HasValue) color = state.Color.Value;
            if (!string.IsNullOrEmpty(state.Glyph)) glyph = state.Glyph;

            if (_eventBannerOutline != null) _eventBannerOutline.color = color;
            if (_eventIconBg != null)
                _eventIconBg.color = DesignSystem.WithAlpha(color, 0.35f);
            if (_eventGlyph != null) { _eventGlyph.text = glyph; _eventGlyph.color = color; }
            if (_eventTitle != null)
                _eventTitle.text = string.IsNullOrEmpty(state.Title)
                    ? Localization.T(titleKey) : state.Title;
            if (_eventSubtitle != null)
                _eventSubtitle.text = !string.IsNullOrEmpty(state.Subtitle)
                    ? state.Subtitle
                    : subtitleKey != null ? Localization.T(subtitleKey) : string.Empty;
            _eventManualProgress = false;
            if (_eventGauge != null)
            {
                _eventGauge.SetColor(color);
                _eventGauge.Set01(1f, instant: true);
            }
            _eventBanner.gameObject.SetActive(true);
            if (_eventRoutine != null) StopCoroutine(_eventRoutine);
            _eventRoutine = state.DurationSeconds > 0.05f
                ? StartCoroutine(HudEventRoutine(state.DurationSeconds))
                : null;
        }

        /// <summary>Progression manuelle de l'événement (1 = début, 0 = fin).</summary>
        public void UpdateHudEventProgress(float remaining01)
        {
            _eventManualProgress = true;
            if (_eventGauge != null) _eventGauge.Set01(remaining01, instant: true);
        }

        public void HideHudEvent()
        {
            if (_eventRoutine != null) { StopCoroutine(_eventRoutine); _eventRoutine = null; }
            if (_eventBanner != null) _eventBanner.gameObject.SetActive(false);
        }

        private IEnumerator HudEventRoutine(float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                if (!_eventManualProgress && _eventGauge != null)
                    _eventGauge.Set01(1f - Mathf.Clamp01(t / duration), instant: true);
                yield return null;
            }
            _eventRoutine = null;
            if (_eventBanner != null) _eventBanner.gameObject.SetActive(false);
        }

        /// <summary>Ouvre l'écran Missions directement sur l'onglet Statistiques.</summary>
        public void ShowStats()
        {
            _statsTabActive = true;
            ShowScreen(GameState.Missions);
        }

        /// <summary>
        /// TODO-INTEGRATION gameplay : PowerUpManager peut pousser l'état du
        /// bonus actif ici (ou brancher UiIntegration.PowerUps). Le HUD
        /// affiche icône, nom, jauge et temps restant.
        /// </summary>
        public void NotifyPowerUp(UiPowerUpState state)
        {
            _pushedPowerUp = state;
            _pushedPowerUpUntil = state != null
                ? Time.unscaledTime + Mathf.Max(state.RemainingSeconds, 0.1f)
                : 0f;
            if (_current == GameState.Playing) RefreshHud();
        }

        /// <summary>
        /// TODO-INTEGRATION poursuite : ChaserController peut pousser son
        /// état ici (ou brancher UiIntegration.Chaser) à chaque changement
        /// d'alerte ; l'indicateur HUD suit distance et proximité.
        /// </summary>
        public void NotifyChaser(UiChaserState state)
        {
            _pushedChaser = state;
            _pushedChaserUntil = Time.unscaledTime + 1.5f;
            if (_current == GameState.Playing) RefreshHud();
        }

        /// <summary>Trébuchement : flash d'alerte poursuite + bannière + vibration.</summary>
        public void NotifyStumble()
        {
            _stumbleFlashUntil = Time.unscaledTime + 1.6f;
            if (_current == GameState.Playing)
            {
                // Urgente : c'est l'alerte elle-même, jamais mise en file.
                ShowBanner(Localization.T("chaser_stumble"), urgent: true);
                Haptics.Thud();
                RefreshHud();
            }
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
            // Match WIDTH (0), pas 0.5 : en portrait, la largeur du
            // canvas doit rester 1080 unités quel que soit l'aspect.
            // À 0.5 sur un 20:9 (Redmi 1080x2400), le canvas ne faisait
            // plus que ~966 unités de large : cartes de 960 bord à bord,
            // éléments ancrés gauche/droite écrasés les uns sur les
            // autres, textes repliés. En match width, un écran plus
            // haut ajoute simplement de la hauteur (1920 -> 2400
            // unités), absorbée par les ancrages haut/bas et la safe
            // area ci-dessous ; un écran 16:9 reste la référence.
            scaler.matchWidthOrHeight = 0f;

            _safeRoot = UiFactory.Stretch(canvasGo.transform, "SafeArea");
            _safeRoot.gameObject.AddComponent<UiSafeArea>();

            BuildScreens();
        }

        private void OnLanguageChanged()
        {
            if (!_built || _safeRoot == null) return;
            GameState restore = _current;
            if (_eventRoutine != null) { StopCoroutine(_eventRoutine); _eventRoutine = null; }
            if (_bannerRoutine != null) { StopCoroutine(_bannerRoutine); _bannerRoutine = null; }
            if (_toastRoutine != null) { StopCoroutine(_toastRoutine); _toastRoutine = null; }
            if (_phraseRoutine != null) { StopCoroutine(_phraseRoutine); _phraseRoutine = null; }
            for (int i = _safeRoot.childCount - 1; i >= 0; i--)
                Destroy(_safeRoot.GetChild(i).gameObject);
            _screens.Clear();
            _screenGroups.Clear();
            _starBalanceTexts.Clear();
            _giftBalanceTexts.Clear();
            _coinBalanceTexts.Clear();
            _homeMissionGauges.Clear();
            _homeMissionLabels.Clear();
            _homeMissionProgress.Clear();
            _shopTabButtons.Clear();
            _goRatingStars.Clear();
            _characterSelect = null;
            _circuitSelect = null;
            _pendingBanner = null; // textes dans l'ancienne langue
            _pendingPhrase = null;
            _bannerUrgent = false;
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
            BuildCircuitSelectScreen(NewScreen(GameState.CircuitSelect));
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
        /// <summary>Monnaies : pièces, cadeaux, étoiles (+ aide/réglages à droite).</summary>
        private void AddBalances(RectTransform screen, bool withSettingsAndHelp)
        {
            Text coins = UiFactory.CoinBalancePill(screen, "CoinsBalance",
                0f, 1f, 140f, -72f, 230f, 88f);
            _coinBalanceTexts.Add(coins);
            Text gifts = UiFactory.GiftBalancePill(screen, "GiftsBalance",
                0f, 1f, 385f, -72f, 230f, 88f);
            _giftBalanceTexts.Add(gifts);
            Text stars = UiFactory.BalancePill(screen, "StarsBalance", "★", DesignSystem.PremiumGold,
                0f, 1f, 630f, -72f, 230f, 88f);
            _starBalanceTexts.Add(stars);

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
            // Boîte décalée à droite du bouton retour (x <= 124) :
            // « CHOISIS TON HÉROS » ne passe plus sous la flèche.
            Text title = UiFactory.LabelAt(screen, "Title", Localization.T(titleKey), 72,
                DesignSystem.Hex(0xFFE9A8), 0.5f, 1f, 40f, -56f, 800f, 100f);
            UiFactory.ApplyDisplay(title, new Color(1f, 0.62f, 0.16f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 4f);
            UiFactory.FitText(title, 40);
        }

        private void AddBottomNav(RectTransform screen, GameState active)
        {
            RectTransform bar = UiFactory.Rect(screen, "BottomNav", 0.5f, 0f, 0f, 82f, 1000f, 144f);
            UiFactory.Panel(bar, "BarBg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f), 48);

            AddNavItem(bar, "NavCharacters", "☺", Localization.T("nav_characters"), -400f,
                active == GameState.CharacterSelect, () => ShowScreen(GameState.CharacterSelect));
            AddNavItem(bar, "NavCircuits", "⚑", Localization.T("nav_circuits"), -200f,
                active == GameState.CircuitSelect, () => ShowScreen(GameState.CircuitSelect));
            AddNavItem(bar, "NavShop", "★", Localization.T("nav_shop"), 0f,
                active == GameState.Shop, () => ShowScreen(GameState.Shop));
            RectTransform missionsItem = AddNavItem(bar, "NavMissions", "✓", Localization.T("nav_missions"), 200f,
                active == GameState.Missions && !_statsTabActive,
                () => { _statsTabActive = false; ShowScreen(GameState.Missions); });
            int claimable = ClaimableMissionCount();
            if (claimable > 0)
            {
                RectTransform badge = UiFactory.Badge(missionsItem, "ClaimableBadge",
                    claimable.ToString(), DesignSystem.CoralRed, DesignSystem.SoftWhite,
                    0.5f, 0.5f, 72f, 48f, 56f, 56f, 36);
                badge.gameObject.AddComponent<UiPulse>().Amplitude = 0.08f;
            }
            AddNavItem(bar, "NavStats", "▦", Localization.T("nav_stats"), 400f,
                active == GameState.Missions && _statsTabActive, ShowStats);
        }

        private RectTransform AddNavItem(RectTransform bar, string name, string glyph, string label, float posX, bool active, Action onClick)
        {
            RectTransform item = UiFactory.Rect(bar, name, 0.5f, 0.5f, posX, 0f, 192f, 134f);
            if (active)
                UiFactory.Panel(item, "ActiveBg", DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f), 40);
            Text icon = UiFactory.LabelAt(item, "Icon", glyph, 56,
                active ? DesignSystem.ElectricCyan : DesignSystem.MutedBlue, 0.5f, 0.5f, 0f, 28f, 120f, 70f);
            Text text = UiFactory.LabelAt(item, "Label", label, 31,
                active ? DesignSystem.SoftWhite : DesignSystem.MutedBlue, 0.5f, 0.5f, 0f, -38f, 198f, 50f);
            UiFactory.FitText(text, 19);
            UiFactory.AddShadow(icon, 0f, -3f, 0.4f);
            UiFactory.AddShadow(text, 0f, -3f, 0.4f);
            UiFactory.TapArea(item, () => { PlaySfx("ui_click"); onClick?.Invoke(); });
            return item;
        }

        private int ClaimableMissionCount()
        {
            int count = 0;
            foreach (MissionView mission in MissionViews(daily: true, max: 10))
                if (mission.Done && !mission.Claimed) count++;
            foreach (MissionView mission in MissionViews(daily: false, max: 10))
                if (mission.Done && !mission.Claimed) count++;
            return count;
        }

        // ==================================================================
        // Écran : démarrage
        // ==================================================================
        private void BuildBootScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.92f);
            UiFactory.CinematicBackdrop(screen, DesignSystem.ElectricCyan);
            UiFactory.HeroBurst(screen, "BootBurst", DesignSystem.PremiumGold,
                0.5f, 0.5f, 0f, 280f, 980f);
            UiFactory.Snowfall(screen, "BootSnow", 36);
            UiFactory.Sparkles(screen, "BootSparkles", 22);
            RectTransform logo = UiFactory.LogoImage(screen, "BootLogo", 0.5f, 0.5f, 0f, 280f, 700f);
            if (logo != null)
            {
                logo.gameObject.AddComponent<UiFloaty>().Amplitude = 8f;
            }
            else
            {
                Text title = UiFactory.LabelAt(screen, "BootTitle",
                    Localization.T("game_title_top") + " " + Localization.T("game_title_bottom"),
                    118, DesignSystem.Hex(0xEAF7FF), 0.5f, 0.5f, 0f, 220f, 1000f, 160f);
                UiFactory.ApplyDisplay(title, new Color(0.45f, 0.80f, 1f, 1f),
                    DesignSystem.WithAlpha(DesignSystem.Hex(0x0B2A5E), 0.95f), 5.5f);
                UiFactory.FitText(title, 60);
                UiFactory.RibbonBanner(screen, "BootRibbon", "ENDLESS ADVENTURE",
                    0.5f, 0.5f, 0f, 80f, 760f, 96f, 48);
            }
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
            // Présentation cinématographique : golden hour + néons +
            // rayons derrière le héros + étincelles (composition trailer).
            UiFactory.CinematicBackdrop(screen, DesignSystem.ElectricCyan);
            UiFactory.HeroBurst(screen, "HomeHeroBurst", DesignSystem.PremiumGold,
                0.5f, 0.5f, 0f, -60f, 1180f);
            UiFactory.TopGradient(screen, 820f, 0.62f);
            UiFactory.BottomGradient(screen, 1080f, 0.82f);
            UiFactory.Snowfall(screen, "HomeSnow", 40);
            UiFactory.Sparkles(screen, "HomeSparkles", 30);
            AddBalances(screen, withSettingsAndHelp: true);

            // Logo officiel FROST RUN (lettres de glace, contour or, ruban
            // rouge ENDLESS ADVENTURE) — repli titre texte si asset absent.
            UiFactory.Glow(screen, "LogoGlow", new Color(0.35f, 0.80f, 1f, 0.40f),
                0.5f, 1f, 0f, -382f, 920f, 720f);
            RectTransform logo = UiFactory.LogoImage(screen, "HomeLogo", 0.5f, 1f, 0f, -382f, 620f);
            if (logo != null)
            {
                logo.gameObject.AddComponent<UiFloaty>().Amplitude = 7f;
            }
            else
            {
                Text titleTop = UiFactory.LabelAt(screen, "TitleTop", Localization.T("game_title_top"),
                    158, DesignSystem.Hex(0xEAF7FF), 0.5f, 1f, 0f, -164f, 1000f, 180f);
                UiFactory.ApplyDisplay(titleTop, new Color(0.42f, 0.78f, 1f, 1f),
                    DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 6f);
                UiFactory.FitText(titleTop, 80);
                Text titleBottom = UiFactory.LabelAt(screen, "TitleBottom", Localization.T("game_title_bottom"),
                    178, DesignSystem.Hex(0xEAF7FF), 0.5f, 1f, 0f, -340f, 1000f, 200f);
                UiFactory.ApplyDisplay(titleBottom, new Color(0.42f, 0.78f, 1f, 1f),
                    DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 6f);
                UiFactory.FitText(titleBottom, 80);
                UiFactory.RibbonBanner(screen, "TitleRibbon", "ENDLESS ADVENTURE",
                    0.5f, 1f, 0f, -584f, 820f, 92f, 52);
            }
            RectTransform taglineBg = UiFactory.Rect(screen, "TaglineBg", 0.5f, 1f, 0f, -682f, 920f, 80f);
            UiFactory.OutlinePanel(taglineBg, "Bg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.65f), 36, 4f);
            Text tagline = UiFactory.LabelAt(screen, "Tagline", Localization.T("game_tagline"),
                46, DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -644f, 900f, 76f);
            UiFactory.ApplyButtonFont(tagline);
            UiFactory.FitText(tagline, 28);
            UiFactory.AddShadow(tagline, 0f, -4f, 0.5f);

            // Chip héros / circuit sélectionnés (centre bas, sous le héros 3D)
            RectTransform chip = UiFactory.Rect(screen, "HeroChip", 0.5f, 0f, 0f, 784f, 860f, 140f);
            UiFactory.OutlinePanel(chip, "ChipBg", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f), DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f), 64, 4f);
            _homeHeroAvatarHost = UiFactory.Rect(chip, "AvatarHost", 0f, 0.5f, 78f, 0f, 118f, 118f);
            _homeHeroName = UiFactory.LabelAt(chip, "HeroName", string.Empty, 56, DesignSystem.SoftWhite,
                0f, 0.5f, 165f, 30f, 555f, 64f, TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(_homeHeroName);
            UiFactory.FitText(_homeHeroName, 32);
            UiFactory.AddShadow(_homeHeroName, 0f, -3f, 0.45f);
            _homeTrackName = UiFactory.LabelAt(chip, "TrackName", string.Empty, 36, DesignSystem.ElectricCyan,
                0f, 0.5f, 165f, -34f, 555f, 54f, TextAnchor.MiddleLeft);
            UiFactory.FitText(_homeTrackName, 26);
            UiFactory.LabelAt(chip, "Chevron", "›", 72, DesignSystem.PremiumGold,
                1f, 0.5f, -52f, 4f, 70f, 90f);
            RectTransform heroTap = UiFactory.Rect(chip, "HeroTap", 0f, 0.5f, 215f, 0f, 430f, 140f);
            UiFactory.TapArea(heroTap, () => { PlaySfx("ui_click"); ShowScreen(GameState.CharacterSelect); });
            RectTransform circuitTap = UiFactory.Rect(chip, "CircuitTap", 1f, 0.5f, -215f, 0f, 430f, 140f);
            UiFactory.TapArea(circuitTap, () => { PlaySfx("ui_click"); ShowScreen(GameState.CircuitSelect); });

            // Missions du jour (carte compacte)
            RectTransform missionsCard = UiFactory.Rect(screen, "DailyMissions", 0.5f, 0f, 0f, 558f, 940f, 300f);
            UiFactory.OutlinePanel(missionsCard, "CardBg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.90f), DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.45f), 44, 4f);
            Text missionsTitle = UiFactory.LabelAt(missionsCard, "Title", "★  " + Localization.T("daily_missions"),
                50, DesignSystem.PremiumGold, 0f, 1f, 44f, -34f, 700f, 56f, TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(missionsTitle);
            UiFactory.FitText(missionsTitle, 30);
            UiFactory.AddShadow(missionsTitle, 0f, -3f, 0.45f);
            UiFactory.LabelAt(missionsCard, "Chevron", "›", 64, DesignSystem.MutedBlue,
                1f, 1f, -48f, -36f, 60f, 56f);

            List<MissionDef> daily = DailyMissions();
            for (int i = 0; i < daily.Count; i++)
            {
                // Ligne mission : libellé/progression puis jauge SOUS le texte
                // (aucun recouvrement texte/jauge, carte 300 de haut).
                float y = -104f - i * 62f;
                Text label = UiFactory.LabelAt(missionsCard, "MissionLabel" + i, string.Empty, 38,
                    DesignSystem.SoftWhite, 0f, 1f, 44f, y, 580f, 40f, TextAnchor.MiddleLeft);
                UiFactory.FitText(label, 26);
                Text progress = UiFactory.LabelAt(missionsCard, "MissionProgress" + i, string.Empty, 36,
                    DesignSystem.MutedBlue, 1f, 1f, -44f, y, 240f, 40f, TextAnchor.MiddleRight);
                UiFactory.FitText(progress, 24);
                UiGauge gauge = UiFactory.ProgressBar(missionsCard, "MissionGauge" + i, DesignSystem.SuccessGreen,
                    0.5f, 1f, 0f, y - 52f, 852f, 14f);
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
            RectTransform playGlow = UiFactory.Rect(screen, "PlayGlow", 0.5f, 0f, 0f, 330f, 740f, 164f);
            Image glowImage = UiFactory.Panel(playGlow, "GlowBg",
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.35f), 105);
            playGlow.gameObject.AddComponent<UiPulse>().Amplitude = 0.06f;
            UiGlowPulse glowPulse = playGlow.gameObject.AddComponent<UiGlowPulse>();
            glowPulse.Target = glowImage;
            // Pas de UiPulse sur le bouton : il écraserait l'échelle de
            // pression (UiButtonFx). Le halo doré pulse à la place.
            UiFactory.ButtonAt(screen, "PlayButton", "▶  " + Localization.T("play"),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 330f, 720f, 156f, 96, StartRun, radius: 78);

            // Record en pastille sous le slogan (libère la bande basse :
            // nav 10..154, toast 162..234, JOUER 258..402, missions 408..708).
            RectTransform bestPill = UiFactory.Rect(screen, "BestScorePill", 0.5f, 1f, 0f, -786f, 540f, 72f);
            UiFactory.OutlinePanel(bestPill, "PillBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f),
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.65f), 36, 4f);
            _homeBestScore = UiFactory.Label(bestPill, "BestScore", string.Empty, 40, DesignSystem.SoftWhite);
            _homeBestScore.rectTransform.offsetMin = new Vector2(24f, 4f);
            _homeBestScore.rectTransform.offsetMax = new Vector2(-24f, -4f);
            UiFactory.FitText(_homeBestScore, 28);
            UiFactory.AddShadow(_homeBestScore, 0f, -3f, 0.45f);

            AddBottomNav(screen, GameState.Home);
            // Vignette cinéma par-dessus tout (non interactive).
            UiFactory.Vignette(screen, 0.50f);
        }

        private void RefreshHome()
        {
            UiCharacterInfo hero = SelectedCharacter();
            if (hero == null) return;

            if (_homeHeroName != null) _homeHeroName.text = hero.DisplayName + " · " + hero.Archetype;
            if (_homeTrackName != null)
            {
                CircuitDefinition circuit = CircuitCatalog.Get(CircuitCatalog.SelectedTrack);
                _homeTrackName.text = circuit.Glyph + " "
                    + (Localization.IsFrench ? circuit.NameFr : circuit.NameEn)
                    + "  —  " + Localization.T("nav_circuits") + " ›";
            }
            if (_homeHeroAvatarHost != null)
            {
                for (int i = _homeHeroAvatarHost.childCount - 1; i >= 0; i--)
                    Destroy(_homeHeroAvatarHost.GetChild(i).gameObject);
                SkinDef skin = EquippedSkinForKey(hero.Id);
                UiFactory.HeroPortrait(_homeHeroAvatarHost, "Avatar", hero.Id,
                    skin != null ? skin.Primary : hero.PrimaryColor,
                    skin != null ? skin.Secondary : hero.SecondaryColor,
                    skin != null ? skin.Accent : hero.AccentColor,
                    0.5f, 0.5f, 0f, 0f, 118f, santaBeard: hero.Id == UiIntegration.SantaId,
                    skinIndex: skin != null ? skin.Index : 0);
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
        // Écran : sélection des 5 personnages (héros 3D rotatif au centre)
        // ==================================================================
        private void BuildCharacterSelectScreen(RectTransform screen)
        {
            _characterSelect = new CharacterSelectionManager
            {
                OnFocusChanged = OnCharacterFocusChanged,
                OnActionPressed = OnCharacterActionPressed,
                OnPlayPressed = OnCharacterPlayPressed,
                ModelTransform = PreviewModelTransform,
                PlaySfx = PlaySfx,
                FormatNumber = FormatNumber,
            };
            _characterSelect.Build(screen);
            AddHeader(screen, "choose_your_hero", () => ShowScreen(GameState.Home));
            Text stars = UiFactory.BalancePill(screen, "SelectStars", "★", DesignSystem.PremiumGold,
                0f, 1f, 165f, -190f, 270f, 88f);
            _starBalanceTexts.Add(stars);
        }

        // ==================================================================
        // Écran : sélection des 9 circuits (V2.0)
        // ==================================================================
        private void BuildCircuitSelectScreen(RectTransform screen)
        {
            _circuitSelect = new CircuitSelectionManager
            {
                OnCircuitFocused = PreviewCircuit,
                OnPlayPressed = StartRun,
                PlaySfx = PlaySfx,
                ShowToast = ShowToast,
            };
            _circuitSelect.Build(screen);
            AddHeader(screen, "choose_your_circuit", () => ShowScreen(GameState.Home));
            AddBottomNav(screen, GameState.CircuitSelect);
        }

        private void RefreshCircuitSelect()
        {
            if (_circuitSelect == null) return;
            // Nouveaux déblocages par progression : célébrer une fois.
            List<TrackId> newly = CircuitCatalog.RefreshUnlocks();
            if (newly.Count > 0)
            {
                CircuitDefinition def = CircuitCatalog.Get(newly[0]);
                ShowToast(Localization.T("circuit_unlocked_toast",
                    Localization.IsFrench ? def.NameFr : def.NameEn));
                PlaySfx("purchase");
            }
            _circuitSelect.FocusTrack(CircuitCatalog.SelectedTrack, notify: false);
            PreviewCircuit(CircuitCatalog.SelectedTrack);
            RefreshBalances();
        }

        /// <summary>Aperçu 3D d'un circuit : décor + atmosphère du circuit
        /// focalisé derrière l'écran de sélection (ou restauration).</summary>
        private void PreviewCircuit(TrackId track)
        {
            if (_game != null && _game.Track != null)
                _game.Track.BuildPreview(track);
            GameBootstrap bootstrap = FindAnyObjectByType<GameBootstrap>();
            if (bootstrap != null) bootstrap.ApplyTrackAtmosphere(track);
        }

        /// <summary>Focus circuit par API (playtest/automatisation).</summary>
        public void FocusCircuit(TrackId track)
        {
            if (_circuitSelect != null) _circuitSelect.FocusTrack(track, notify: true);
        }

        private Transform PreviewModelTransform()
        {
            if (_game != null && _game.Characters != null && _game.Characters.CurrentModel != null)
                return _game.Characters.CurrentModel.transform;
            return null;
        }

        /// <summary>Focus sélection par index (playtest/automatisation).</summary>
        public void FocusCharacter(int index)
        {
            _characters = UiIntegration.GetCharacters();
            if (_characters.Count == 0) return;
            _characterFocus = Mathf.Clamp(index, 0, _characters.Count - 1);
            if (_characterSelect != null)
                _characterSelect.Focus(_characterFocus, notify: true);
            RefreshCharacterSelect();
        }

        private void RefreshCharacterSelect()
        {
            _characters = UiIntegration.GetCharacters();
            if (_characterFocus < 0 || _characterFocus >= _characters.Count)
            {
                UiCharacterInfo selected = SelectedCharacter();
                _characterFocus = Mathf.Max(0, _characters.IndexOf(selected));
            }
            if (_characterSelect != null)
                _characterSelect.Refresh(_characters, _characterFocus, StarBalance());
            RefreshBalances();
        }

        private UiCharacterInfo FocusedCharacter()
        {
            if (_characters == null || _characters.Count == 0)
                _characters = UiIntegration.GetCharacters();
            return _characters[Mathf.Clamp(_characterFocus, 0, _characters.Count - 1)];
        }

        private UiCharacterInfo SelectedCharacter()
        {
            if (_characters == null || _characters.Count == 0)
                _characters = UiIntegration.GetCharacters();
            return UiIntegration.FindCharacter(_characters, UiIntegration.SelectedCharacterId);
        }

        private void OnCharacterFocusChanged(int index)
        {
            _characterFocus = index;
            UiCharacterInfo hero = FocusedCharacter();
            // Aperçu 3D du héros focalisé (même verrouillé), sans changer
            // le héros sélectionné pour la course.
            if (UiIntegration.Characters != null)
            {
                try { UiIntegration.Characters.TryPreview(hero.Id); }
                catch { /* repli modèle ci-dessous */ }
            }
            else if (hero.HasHeroId)
            {
                SetPreviewModelVisible(true);
                PreviewHeroModel(hero.Hero);
            }
            else
            {
                // Santa sans modèle 3D : on masque le modèle précédent
                // derrière le grand avatar de repli.
                SetPreviewModelVisible(false);
            }
            if (_characterSelect != null && _characterSelect.DragRotate != null)
                _characterSelect.DragRotate.ResetRotation();
            RefreshCharacterSelect();
            // Phrase signature : affichée dans la bulle dédiée de l'écran
            // sélection (CharacterSelectionManager), pas en bulle flottante.
        }

        private void OnCharacterActionPressed()
        {
            UiCharacterInfo hero = FocusedCharacter();
            if (!hero.IsOwned)
            {
                if (StarBalance() < hero.PriceStars)
                {
                    PlaySfx("error");
                    Haptics.Thud();
                    if (_characterSelect != null) _characterSelect.ShakeAction();
                    ShowToast(Localization.T("not_enough_stars") + "  ★ "
                        + FormatNumber(StarBalance()) + " / " + FormatNumber(hero.PriceStars));
                    return;
                }
                if (TryUnlockCharacter(hero))
                {
                    PlaySfx("purchase");
                    Haptics.Vibrate();
                    ShowToast(Localization.T("hero_unlocked", hero.DisplayName));
                    SelectCharacter(hero, celebrate: true);
                }
                else
                {
                    PlaySfx("error");
                    if (_characterSelect != null) _characterSelect.ShakeAction();
                }
                RefreshCharacterSelect();
                RefreshHome();
                RefreshBalances();
                return;
            }
            SelectCharacter(hero, celebrate: true);
            PlaySfx("equip");
            ShowToast(Localization.T("toast_hero_chosen", hero.DisplayName));
            RefreshCharacterSelect();
            RefreshHome();
        }

        private void OnCharacterPlayPressed()
        {
            UiCharacterInfo hero = FocusedCharacter();
            if (!hero.IsOwned)
            {
                PlaySfx("error");
                Haptics.Thud();
                if (_characterSelect != null) _characterSelect.ShakePlay();
                ShowToast(Localization.T("hero_locked_hint", hero.DisplayName));
                return;
            }
            SelectCharacter(hero, celebrate: false);
            StartRun();
        }

        /// <summary>
        /// Déblocage fonctionnel : provider personnages si branché, sinon
        /// débit d'étoiles via EconomyManager réel + possession persistée.
        /// </summary>
        private bool TryUnlockCharacter(UiCharacterInfo hero)
        {
            if (UiIntegration.Characters != null)
            {
                try { return UiIntegration.Characters.TryUnlock(hero.Id); }
                catch { return false; }
            }
            if (hero.PriceStars > 0)
            {
                object economy = ServiceObject("Economy");
                object result;
                bool spent = economy != null
                    && TryCallMethod(economy, "SpendStars", out result, hero.PriceStars)
                    && result is bool && (bool)result;
                if (!spent)
                {
                    if (StarBalance() < hero.PriceStars) return false;
                    AddStars(-hero.PriceStars);
                }
            }
            UiIntegration.MarkOwnedFallback(hero.Id);
            hero.IsOwned = true;
            PersistSave();
            return true;
        }

        /// <summary>Sélection persistée + modèle de course aligné.</summary>
        private void SelectCharacter(UiCharacterInfo hero, bool celebrate)
        {
            if (UiIntegration.Characters != null)
            {
                try { UiIntegration.Characters.TrySelect(hero.Id); }
                catch { /* repli ci-dessous */ }
            }
            UiIntegration.SelectedCharacterId = hero.Id;
            foreach (UiCharacterInfo info in _characters)
                info.IsSelected = info.Id == hero.Id;
            if (hero.HasHeroId)
            {
                _lastGameplayHero = hero.Hero;
                SetDataMember((int)hero.Hero, "SelectedHero");
                PersistSave();
                PreviewHeroModel(hero.Hero, celebrate);
            }
            else if (celebrate)
            {
                // Santa sans modèle 3D branché : phrase signature en attendant.
                ShowPhrase("« " + hero.Signature + " »");
            }
        }

        /// <summary>Affiche le modèle 3D d'un héros en présentation menu.</summary>
        private void PreviewHeroModel(HeroId heroId, bool celebrate = false)
        {
            if (_game == null) return;
            SkinDef skin = EquippedSkin(heroId);
            object characters = GetMember(_game, "Characters");
            if (characters != null)
                CallMethod(characters, "SelectHero", heroId, skin != null ? skin.Index : 0, celebrate);
        }

        private void SetPreviewModelVisible(bool visible)
        {
            Transform model = PreviewModelTransform();
            if (model != null && model.gameObject.activeSelf != visible)
                model.gameObject.SetActive(visible);
        }

        /// <summary>Le modèle redevient le héros sélectionné (sortie aperçu).</summary>
        private void RestoreSelectedModel()
        {
            SetPreviewModelVisible(true);
            UiCharacterInfo selected = SelectedCharacter();
            if (selected != null && selected.HasHeroId)
                PreviewHeroModel(selected.Hero);
            else
                PreviewHeroModel(_lastGameplayHero);
        }

        // ==================================================================
        // Écran : boutique à onglets (Héros / Tenues / Bonus / Monnaies)
        // ==================================================================
        private void BuildShopScreen(RectTransform screen)
        {
            UiFactory.TopGradient(screen, 560f, 0.82f);
            UiFactory.BottomGradient(screen, 1500f, 0.94f);
            UiFactory.Snowfall(screen, "ShopSnow", 24);
            AddHeader(screen, "shop_title", () => ShowScreen(GameState.Home));

            Text coins = UiFactory.CoinBalancePill(screen, "ShopCoins",
                0.5f, 1f, -330f, -192f, 300f, 88f);
            _coinBalanceTexts.Add(coins);
            Text gifts = UiFactory.GiftBalancePill(screen, "ShopGifts",
                0.5f, 1f, 0f, -192f, 300f, 88f);
            _giftBalanceTexts.Add(gifts);
            Text stars = UiFactory.BalancePill(screen, "ShopStars", "★", DesignSystem.PremiumGold,
                0.5f, 1f, 330f, -192f, 300f, 88f);
            _starBalanceTexts.Add(stars);

            string[] tabKeys = { "shop_tab_heroes", "shop_tab_skins", "shop_tab_upgrades", "shop_tab_currency" };
            for (int i = 0; i < tabKeys.Length; i++)
            {
                int captured = i;
                Button tab = UiFactory.ButtonAt(screen, "ShopTab" + i, Localization.T(tabKeys[i]),
                    DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                    0.5f, 1f, -363f + i * 242f, -308f, 230f, 104f, 42,
                    () => { PlaySfx("ui_click"); _shopTab = captured; RefreshShop(); }, radius: 52);
                _shopTabButtons.Add(tab);
            }

            _shopContent = UiFactory.Rect(screen, "ShopContent", 0.5f, 0.5f, 0f, -60f, 1000f, 1370f);
            AddBottomNav(screen, GameState.Shop);
        }

        /// <summary>Affiche la boutique sur un onglet (0 héros, 1 tenues,
        /// 2 bonus, 3 monnaies) — navigation directe pour captures/tests.</summary>
        public void ShowShopTab(int tab)
        {
            _shopTab = Mathf.Clamp(tab, 0, 3);
            ShowScreen(GameState.Shop);
        }

        private void RefreshShop()
        {
            if (_shopContent == null) return;
            for (int i = 0; i < _shopTabButtons.Count; i++)
                SetTabVisual(_shopTabButtons[i], i == _shopTab);
            ClearChildren(_shopContent);
            switch (_shopTab)
            {
                case 0: BuildShopHeroes(); break;
                case 2: BuildShopUpgrades(); break;
                case 3: BuildShopCurrency(); break;
                default: BuildShopSkins(); break;
            }
            RefreshBalances();
        }

        private RectTransform ShopCard(string name, float posY, float height, Color outline)
        {
            RectTransform card = UiFactory.Rect(_shopContent, name, 0.5f, 0.5f, 0f, posY, 960f, height);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f), outline, 44, 4f);
            card.gameObject.AddComponent<UiEntrance>().Configure(
                Mathf.Clamp((560f - posY) * 0.00035f, 0f, 0.28f), 0.94f, 28f, 0.3f);
            return card;
        }

        // --- Onglet Héros : débloquer / sélectionner les 5 personnages ---
        private void BuildShopHeroes()
        {
            _characters = UiIntegration.GetCharacters();
            float y = 536f;
            foreach (UiCharacterInfo hero in _characters)
            {
                UiCharacterInfo captured = hero;
                RectTransform card = ShopCard("ShopHero_" + hero.Id, y, 224f,
                    hero.IsSelected ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(hero.PrimaryColor, 0.8f));
                UiFactory.HeroPortrait(card, "Avatar", hero.Id, hero.PrimaryColor, hero.SecondaryColor,
                    hero.AccentColor, 0f, 0.5f, 118f, 0f, 168f,
                    santaBeard: hero.Id == UiIntegration.SantaId);
                // Nom et archétype sur DEUX lignes réservées (avant :
                // « Santa · Le livreur de cadeaux » replié sur le pouvoir).
                // Colonne texte 228..588, bouton à partir de 604.
                Text name = UiFactory.LabelAt(card, "Name", hero.DisplayName,
                    48, DesignSystem.SoftWhite, 0f, 1f, 228f, -30f, 360f, 54f, TextAnchor.MiddleLeft);
                UiFactory.FitText(name, 30);
                UiFactory.AddShadow(name, 0f, -3f, 0.45f);
                Text archetype = UiFactory.LabelAt(card, "Archetype", hero.Archetype,
                    36, Color.Lerp(hero.AccentColor, DesignSystem.SoftWhite, 0.35f),
                    0f, 1f, 228f, -82f, 360f, 46f, TextAnchor.MiddleLeft);
                UiFactory.FitText(archetype, 24);
                Text power = UiFactory.LabelAt(card, "Power", hero.PowerGlyph + " " + hero.PowerName,
                    36, DesignSystem.PremiumGold, 0f, 1f, 228f, -128f, 360f, 46f, TextAnchor.MiddleLeft);
                UiFactory.FitText(power, 24);
                Text track = UiFactory.LabelAt(card, "Track", "◆ " + hero.TrackName,
                    34, DesignSystem.ElectricCyan, 0f, 1f, 228f, -172f, 360f, 42f, TextAnchor.MiddleLeft);
                UiFactory.FitText(track, 22);

                string label;
                Color bg;
                Color fg = DesignSystem.MidnightNavy;
                bool interactable = true;
                if (hero.IsSelected)
                {
                    label = "✓ " + Localization.T("selected");
                    bg = DesignSystem.SuccessGreen;
                    interactable = false;
                }
                else if (hero.IsOwned)
                {
                    label = Localization.T("select_hero");
                    bg = DesignSystem.ElectricCyan;
                }
                else
                {
                    // Pas d'étoile en tête : le prix la porte déjà, et le
                    // libellé doit tenir en une ligne dans le bouton.
                    label = Localization.T("unlock", FormatNumber(hero.PriceStars));
                    bool affordable = StarBalance() >= hero.PriceStars;
                    bg = affordable ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f);
                    fg = affordable ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite;
                }
                Button button = UiFactory.ButtonAt(card, "Action", label, bg, fg,
                    1f, 0.5f, -186f, 0f, 340f, 120f, 42,
                    () => OnShopHeroAction(captured), radius: 60);
                button.interactable = interactable;
                y -= 248f;
            }
        }

        private void OnShopHeroAction(UiCharacterInfo hero)
        {
            if (!hero.IsOwned)
            {
                if (StarBalance() < hero.PriceStars || !TryUnlockCharacter(hero))
                {
                    PlaySfx("error");
                    Haptics.Thud();
                    ShowToast(Localization.T("not_enough_stars") + "  ★ "
                        + FormatNumber(StarBalance()) + " / " + FormatNumber(hero.PriceStars));
                    return;
                }
                PlaySfx("purchase");
                ShowToast(Localization.T("hero_unlocked", hero.DisplayName));
            }
            else
            {
                PlaySfx("equip");
            }
            SelectCharacter(hero, celebrate: false);
            _shopHeroKey = hero.Id;
            RefreshShop();
            RefreshHome();
            RefreshBalances();
        }

        // --- Onglet Tenues : skins par héros + accessoires ---
        private void BuildShopSkins()
        {
            _characters = UiIntegration.GetCharacters();
            if (UiIntegration.FindCharacter(_characters, _shopHeroKey) == null
                || _characters.TrueForAll(c => c.Id != _shopHeroKey))
                _shopHeroKey = SelectedCharacter().Id;

            // Chips héros (aperçu modèle pour les héros HeroId).
            for (int i = 0; i < _characters.Count; i++)
            {
                UiCharacterInfo hero = _characters[i];
                bool active = hero.Id == _shopHeroKey;
                float posX = (i - (_characters.Count - 1) * 0.5f) * 192f;
                RectTransform chip = UiFactory.Rect(_shopContent, "ShopHeroChip_" + hero.Id,
                    0.5f, 0.5f, posX, 560f, 176f, 176f);
                UiFactory.OutlinePanel(chip, "ChipBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, active ? 0.96f : 0.80f),
                    active ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(hero.PrimaryColor, 0.7f), 36, active ? 7f : 4f);
                UiFactory.HeroPortrait(chip, "ChipAvatar", hero.Id, hero.PrimaryColor, hero.SecondaryColor,
                    hero.AccentColor, 0.5f, 1f, 0f, -54f, 96f,
                    santaBeard: hero.Id == UiIntegration.SantaId);
                Text chipName = UiFactory.LabelAt(chip, "ChipName", hero.DisplayName, 36,
                    active ? DesignSystem.SoftWhite : DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.8f),
                    0.5f, 0f, 0f, 30f, 168f, 40f);
                UiFactory.FitText(chipName, 24);
                UiCharacterInfo captured = hero;
                UiFactory.TapArea(chip, () =>
                {
                    PlaySfx("ui_click");
                    _shopHeroKey = captured.Id;
                    if (captured.HasHeroId)
                    {
                        SetPreviewModelVisible(true);
                        PreviewHeroModel(captured.Hero);
                    }
                    else
                    {
                        SetPreviewModelVisible(false);
                    }
                    RefreshShop();
                });
            }

            UiCharacterInfo current = UiIntegration.FindCharacter(_characters, _shopHeroKey);
            float y = 324f;
            foreach (SkinDef skin in Skins)
            {
                if (skin.Key != _shopHeroKey) continue;
                BuildSkinRow(current, skin, y);
                y -= 268f;
            }

            // Accessoires (référence boutique Mustapha).
            Text accTitle = UiFactory.LabelAt(_shopContent, "AccessoriesTitle",
                "★  " + Localization.T("shop_accessories"), 44, DesignSystem.PremiumGold,
                0f, 0.5f, 30f, y + 64f, 700f, 56f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(accTitle, 0f, -3f, 0.45f);
            for (int i = 0; i < Accessories.Length; i++)
            {
                AccessoryDef acc = Accessories[i];
                bool owned = UiIntegration.IsStringItemOwned(acc.Id);
                bool equipped = UiIntegration.EquippedStringItem("accessory") == acc.Id;
                float posX = (i - (Accessories.Length - 1) * 0.5f) * 242f;
                RectTransform card = UiFactory.Rect(_shopContent, "Accessory_" + acc.Id,
                    0.5f, 0.5f, posX, y - 84f, 226f, 218f);
                UiFactory.OutlinePanel(card, "AccBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                    equipped ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(acc.Color, 0.7f), 36, equipped ? 6f : 4f);
                Text glyph = UiFactory.LabelAt(card, "AccGlyph", acc.Glyph, 56, acc.Color,
                    0.5f, 1f, 0f, -32f, 200f, 64f);
                UiFactory.AddShadow(glyph, 0f, -3f, 0.45f);
                Text accName = UiFactory.LabelAt(card, "AccName", Localization.T(acc.NameKey), 30,
                    DesignSystem.SoftWhite, 0.5f, 1f, 0f, -100f, 210f, 56f);
                UiFactory.FitText(accName, 17);
                string accLabel = equipped ? "✓ " + Localization.T("equipped")
                    : owned ? Localization.T("equip")
                    : "★ " + FormatNumber(acc.Price);
                AccessoryDef capturedAcc = acc;
                Button accButton = UiFactory.ButtonAt(card, "AccAction", accLabel,
                    equipped ? DesignSystem.SuccessGreen
                        : owned ? DesignSystem.ElectricCyan : DesignSystem.PremiumGold,
                    DesignSystem.MidnightNavy,
                    0.5f, 0f, 0f, 38f, 196f, 62f, 34,
                    () => OnAccessoryAction(capturedAcc), radius: 34);
                accButton.interactable = !equipped;
            }
        }

        private void OnAccessoryAction(AccessoryDef acc)
        {
            if (!UiIntegration.IsStringItemOwned(acc.Id))
            {
                if (StarBalance() < acc.Price)
                {
                    PlaySfx("error");
                    ShowToast(Localization.T("not_enough_stars"));
                    return;
                }
                AddStars(-acc.Price);
                UiIntegration.MarkStringItemOwned(acc.Id);
                PlaySfx("purchase");
            }
            else
            {
                PlaySfx("equip");
            }
            UiIntegration.SetEquippedStringItem("accessory", acc.Id);
            ShowToast(Localization.T("toast_accessory"));
            RefreshShop();
            RefreshBalances();
        }

        private void BuildSkinRow(UiCharacterInfo hero, SkinDef skin, float posY)
        {
            bool owned = IsSkinOwned(skin);
            bool equipped = EquippedSkinIdForKey(skin.Key) == skin.Id;

            RectTransform card = ShopCard("Skin_" + skin.Id, posY, 252f,
                equipped ? DesignSystem.SuccessGreen
                    : DesignSystem.WithAlpha(skin.Primary, 0.75f));
            // Bandeau couleur de la tenue (carte premium référence boutique).
            RectTransform stripe = UiFactory.Rect(card, "Stripe", 0f, 0.5f, 26f, 0f, 26f, 252f);
            UiFactory.Panel(stripe, "StripeBg", skin.Primary, 12);

            // Portrait du héros (identité) ; repli avatar aux couleurs
            // de la tenue tant que les portraits ne sont pas livrés.
            UiFactory.HeroPortrait(card, "Preview", hero != null ? hero.Id : skin.Key,
                skin.Primary, skin.Secondary, skin.Accent,
                0f, 0.5f, 152f, 0f, 200f, santaBeard: skin.Key == UiIntegration.SantaId,
                skinIndex: skin.Index);
            // Pastilles palette à droite du badge rareté (même ligne).
            AddColorDot(card, skin.Primary, 472f, 0f);
            AddColorDot(card, skin.Secondary, 516f, 0f);
            AddColorDot(card, skin.Accent, 560f, 0f);

            Text name = UiFactory.LabelAt(card, "Name", skin.Name, 48, DesignSystem.SoftWhite,
                0f, 1f, 268f, -38f, 330f, 60f, TextAnchor.MiddleLeft);
            UiFactory.FitText(name, 26);
            UiFactory.AddShadow(name, 0f, -4f, 0.45f);
            string rarityKey = skin.Index == 0 ? "rarity_classic"
                : skin.Index == 1 ? "rarity_rare" : "rarity_epic";
            UiFactory.Badge(card, "RarityBadge", Localization.T(rarityKey),
                skin.Index == 2 ? DesignSystem.PremiumGold
                    : skin.Index == 1 ? DesignSystem.ElectricCyan : DesignSystem.MutedBlue,
                DesignSystem.MidnightNavy, 0f, 1f, 352f, -126f, 168f, 50f, 30);
            Text desc = UiFactory.LabelAt(card, "Desc", skin.Desc, 29,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.85f),
                0f, 1f, 268f, -158f, 320f, 80f, TextAnchor.UpperLeft, bold: false);
            UiFactory.FitTextMultiline(desc, 22);

            string buttonLabel;
            Color buttonColor;
            Color labelColor = DesignSystem.MidnightNavy;
            bool interactable = true;
            if (equipped)
            {
                buttonLabel = "✓ " + Localization.T("equipped");
                buttonColor = DesignSystem.SuccessGreen;
                interactable = false;
            }
            else if (owned)
            {
                buttonLabel = Localization.T("equip");
                buttonColor = DesignSystem.ElectricCyan;
            }
            else if (skin.Price == 0)
            {
                buttonLabel = Localization.T("free");
                buttonColor = DesignSystem.SuccessGreen;
            }
            else
            {
                buttonLabel = Localization.T("buy", FormatNumber(skin.Price));
                bool affordable = StarBalance() >= skin.Price;
                buttonColor = affordable ? DesignSystem.PremiumGold
                    : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f);
                labelColor = affordable ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite;
            }

            SkinDef captured = skin;
            Button button = UiFactory.ButtonAt(card, "ActionButton", buttonLabel, buttonColor, labelColor,
                1f, 0.5f, -186f, 0f, 340f, 120f, 44, () => OnSkinAction(captured), radius: 60);
            button.interactable = interactable;
        }

        private void AddColorDot(RectTransform card, Color color, float posX, float posY)
        {
            RectTransform dot = UiFactory.Rect(card, "ColorDot", 0f, 0.5f, posX, posY, 34f, 34f);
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
                Haptics.Thud();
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

        // --- Onglet Bonus : améliorations de durée des power-ups ---
        private void BuildShopUpgrades()
        {
            float y = 520f;
            foreach (UpgradeDef upgrade in Upgrades)
            {
                UpgradeDef captured = upgrade;
                int level = UiIntegration.UpgradeLevel(upgrade.Id);
                bool maxed = level >= UiIntegration.MaxUpgradeLevel;
                int cost = maxed ? 0 : UiIntegration.UpgradeCost(level);
                RectTransform card = ShopCard("Upgrade_" + upgrade.Id, y, 264f,
                    DesignSystem.WithAlpha(upgrade.Color, 0.75f));

                RectTransform iconHost = UiFactory.Rect(card, "Icon", 0f, 0.5f, 118f, 0f, 168f, 168f);
                var iconBg = iconHost.gameObject.AddComponent<Image>();
                iconBg.sprite = UiFactory.CircleSprite();
                iconBg.color = DesignSystem.WithAlpha(upgrade.Color, 0.28f);
                iconBg.raycastTarget = false;
                Text glyph = UiFactory.Label(iconHost, "Glyph", upgrade.Glyph, 76, upgrade.Color);
                UiFactory.AddShadow(glyph, 0f, -4f, 0.45f);

                // Titre UNE ligne (auto-fit) dans 228..588 ; description
                // multi-lignes bornée à sa hauteur réservée (avant :
                // « Bouclier / prolongé » recouvrait la description).
                Text name = UiFactory.LabelAt(card, "Name", Localization.T(upgrade.NameKey), 46,
                    DesignSystem.SoftWhite, 0f, 1f, 228f, -34f, 360f, 56f, TextAnchor.MiddleLeft);
                UiFactory.FitText(name, 26);
                UiFactory.AddShadow(name, 0f, -3f, 0.45f);
                Text desc = UiFactory.LabelAt(card, "Desc", Localization.T(upgrade.DescKey), 32,
                    DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.85f),
                    0f, 1f, 228f, -94f, 360f, 96f, TextAnchor.UpperLeft, bold: false);
                UiFactory.FitTextMultiline(desc, 22);
                // Niveau + pips sur la même ligne basse, sous la description.
                Text levelLabel = UiFactory.LabelAt(card, "Level",
                    Localization.T("upgrade_level", level, UiIntegration.MaxUpgradeLevel),
                    32, DesignSystem.MutedBlue, 0f, 0f, 228f, 22f, 180f, 44f, TextAnchor.MiddleLeft);
                UiFactory.FitText(levelLabel, 24);
                for (int i = 0; i < UiIntegration.MaxUpgradeLevel; i++)
                {
                    RectTransform pip = UiFactory.Rect(card, "Pip" + i, 0f, 0f,
                        428f + i * 44f, 42f, 34f, 20f);
                    UiFactory.Panel(pip, "PipBg",
                        i < level ? upgrade.Color
                            : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.4f), 10);
                }

                string label = maxed ? "✓ " + Localization.T("upgrade_max")
                    : Localization.T("upgrade_buy", FormatNumber(cost));
                bool affordable = !maxed && StarBalance() >= cost;
                Button button = UiFactory.ButtonAt(card, "Action", label,
                    maxed ? DesignSystem.SuccessGreen
                        : affordable ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f),
                    affordable || maxed ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite,
                    1f, 0.5f, -186f, 0f, 340f, 120f, 42,
                    () => OnUpgradeAction(captured), radius: 60);
                button.interactable = !maxed;
                y -= 292f;
            }
        }

        private void OnUpgradeAction(UpgradeDef upgrade)
        {
            int level = UiIntegration.UpgradeLevel(upgrade.Id);
            if (level >= UiIntegration.MaxUpgradeLevel) return;
            int cost = UiIntegration.UpgradeCost(level);
            if (StarBalance() < cost)
            {
                PlaySfx("error");
                Haptics.Thud();
                ShowToast(Localization.T("not_enough_stars"));
                return;
            }
            AddStars(-cost);
            UiIntegration.SetUpgradeLevel(upgrade.Id, level + 1);
            PlaySfx("purchase");
            Haptics.Vibrate();
            ShowToast(Localization.T("upgrade_done", Localization.T(upgrade.NameKey), level + 1));
            RefreshShop();
            RefreshBalances();
        }

        // --- Onglet Monnaies : échanges pièces/cadeaux/étoiles ---
        private void BuildShopCurrency()
        {
            float y = 520f;
            foreach (ExchangeDef exchange in Exchanges)
            {
                ExchangeDef captured = exchange;
                RectTransform card = ShopCard("Exchange_" + exchange.Id, y, 264f,
                    DesignSystem.WithAlpha(exchange.Color, 0.75f));
                if (exchange.GainCurrency == "coins")
                    UiFactory.CoinIcon(card, "GainIcon", 0f, 0.5f, 118f, 0f, 150f);
                else if (exchange.GainCurrency == "gifts")
                    UiFactory.GiftIcon(card, "GainIcon", DesignSystem.CoralRed,
                        DesignSystem.PremiumGold, 0f, 0.5f, 118f, 0f, 150f);
                else
                {
                    Text star = UiFactory.LabelAt(card, "GainIcon", "★", 130, DesignSystem.PremiumGold,
                        0f, 0.5f, 118f, 0f, 170f, 170f);
                    UiFactory.AddShadow(star, 0f, -5f, 0.45f);
                }
                Text title = UiFactory.LabelAt(card, "Title", Localization.T(exchange.TitleKey), 46,
                    DesignSystem.SoftWhite, 0f, 1f, 228f, -56f, 360f, 64f, TextAnchor.MiddleLeft);
                UiFactory.FitText(title, 26);
                UiFactory.AddShadow(title, 0f, -3f, 0.45f);
                Text rate = UiFactory.LabelAt(card, "Rate",
                    CurrencyGlyph(exchange.CostCurrency) + " " + FormatNumber(exchange.CostAmount)
                        + "  →  " + CurrencyGlyph(exchange.GainCurrency) + " " + FormatNumber(exchange.GainAmount),
                    42, DesignSystem.ElectricCyan, 0f, 1f, 228f, -142f, 360f, 58f, TextAnchor.MiddleLeft);
                UiFactory.FitText(rate, 24);
                bool affordable = CurrencyBalance(exchange.CostCurrency) >= exchange.CostAmount;
                UiFactory.ButtonAt(card, "Action", Localization.T("exchange"),
                    affordable ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f),
                    affordable ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite,
                    1f, 0.5f, -186f, 0f, 340f, 120f, 46,
                    () => OnExchangeAction(captured), radius: 60);
                y -= 292f;
            }
        }

        private static string CurrencyGlyph(string currency)
        {
            switch (currency)
            {
                case "coins": return "●";
                case "gifts": return "◆";
                default: return "★";
            }
        }

        private int CurrencyBalance(string currency)
        {
            switch (currency)
            {
                case "coins": return UiIntegration.Coins;
                case "gifts": return GiftBalance();
                default: return StarBalance();
            }
        }

        private bool SpendCurrency(string currency, int amount)
        {
            switch (currency)
            {
                case "coins": return UiIntegration.SpendCoins(amount);
                case "gifts":
                    object economy = ServiceObject("Economy");
                    object result;
                    if (economy != null && TryCallMethod(economy, "SpendGifts", out result, amount)
                        && result is bool)
                        return (bool)result;
                    if (GiftBalance() < amount) return false;
                    AddGifts(-amount);
                    return true;
                default:
                    if (StarBalance() < amount) return false;
                    AddStars(-amount);
                    return true;
            }
        }

        private void GrantCurrency(string currency, int amount)
        {
            switch (currency)
            {
                case "coins": UiIntegration.AddCoins(amount); break;
                case "gifts": AddGifts(amount); break;
                default: AddStars(amount); break;
            }
        }

        private void OnExchangeAction(ExchangeDef exchange)
        {
            if (!SpendCurrency(exchange.CostCurrency, exchange.CostAmount))
            {
                PlaySfx("error");
                Haptics.Thud();
                ShowToast(Localization.T(exchange.CostCurrency == "gifts" ? "not_enough_gifts"
                    : exchange.CostCurrency == "coins" ? "not_enough_coins" : "not_enough_stars"));
                return;
            }
            GrantCurrency(exchange.GainCurrency, exchange.GainAmount);
            PlaySfx("purchase");
            ShowToast(Localization.T("exchange_done") + "  " + CurrencyGlyph(exchange.GainCurrency)
                + " +" + FormatNumber(exchange.GainAmount));
            RefreshShop();
            RefreshHome();
            RefreshBalances();
        }

        // ==================================================================
        // Écran : missions / statistiques
        // ==================================================================
        private void BuildMissionsScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.88f);
            UiFactory.BottomGradient(screen, 900f, 0.6f);
            UiFactory.Snowfall(screen, "MissionsSnow", 22);
            AddHeader(screen, "missions_title", () => ShowScreen(GameState.Home));

            Text coins = UiFactory.CoinBalancePill(screen, "MissionsCoins",
                0f, 1f, 165f, -190f, 270f, 88f);
            _coinBalanceTexts.Add(coins);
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

            // Carte reset + résumé (référence missions Mustapha).
            RectTransform summary = UiFactory.FrozenGlassPanel(screen, "MissionsSummary",
                0.5f, 1f, 0f, -470f, 960f, 190f, 44);
            _missionsResetLabel = UiFactory.LabelAt(summary, "ResetTimer",
                Localization.T("missions_reset_in", MissionsResetCountdown()), 40,
                DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -24f, 900f, 50f);
            UiFactory.FitText(_missionsResetLabel, 28);
            UiFactory.AddShadow(_missionsResetLabel, 0f, -3f, 0.45f);
            _missionsSummaryCompleted = AddMissionSummaryCell(summary, "✓", "missions_completed", -320f,
                DesignSystem.SuccessGreen);
            _missionsSummaryProgress = AddMissionSummaryCell(summary, "↗", "missions_in_progress", 0f,
                DesignSystem.ElectricCyan);
            _missionsSummaryLocked = AddMissionSummaryCell(summary, "○", "missions_locked", 320f,
                DesignSystem.MutedBlue);

            _missionsContent = UiFactory.Rect(screen, "MissionsContent", 0.5f, 0.5f, 0f, -188f, 1000f, 1070f);
            _statsContent = UiFactory.Rect(screen, "StatsContent", 0.5f, 0.5f, 0f, -188f, 1000f, 1070f);
            AddBottomNav(screen, GameState.Missions);
        }

        private Text AddMissionSummaryCell(RectTransform host, string glyph, string labelKey,
            float posX, Color color)
        {
            Text value = UiFactory.LabelAt(host, "SummaryValue_" + labelKey, glyph + " 0/0", 42, color,
                0.5f, 0f, posX, 56f, 300f, 52f);
            UiFactory.FitText(value, 28);
            UiFactory.AddShadow(value, 0f, -3f, 0.45f);
            Text cellLabel = UiFactory.LabelAt(host, "SummaryLabel_" + labelKey, Localization.T(labelKey), 32,
                DesignSystem.MutedBlue, 0.5f, 0f, posX, 14f, 300f, 40f);
            UiFactory.FitText(cellLabel, 22);
            return value;
        }

        /// <summary>Temps avant le reset quotidien (minuit UTC, comme MissionManager).</summary>
        private static string MissionsResetCountdown()
        {
            DateTime now = DateTime.UtcNow;
            TimeSpan remaining = now.Date.AddDays(1) - now;
            if (remaining.TotalHours >= 1)
                return (int)remaining.TotalHours + "h " + remaining.Minutes.ToString("00") + "m";
            return remaining.Minutes + "m " + remaining.Seconds.ToString("00") + "s";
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
            List<MissionView> daily = MissionViews(daily: true, max: 3);
            List<MissionView> longTerm = MissionViews(daily: false, max: 3);
            int total = daily.Count + longTerm.Count;
            int completed = 0;
            int inProgress = 0;
            foreach (MissionView mission in daily)
            {
                if (mission.Done) completed++;
                else if (mission.Progress > 0) inProgress++;
            }
            foreach (MissionView mission in longTerm)
            {
                if (mission.Done) completed++;
                else if (mission.Progress > 0) inProgress++;
            }
            int locked = Mathf.Max(0, total - completed - inProgress);
            if (_missionsSummaryCompleted != null)
                _missionsSummaryCompleted.text = "✓ " + completed + "/" + total;
            if (_missionsSummaryProgress != null)
                _missionsSummaryProgress.text = "↗ " + inProgress + "/" + total;
            if (_missionsSummaryLocked != null)
                _missionsSummaryLocked.text = "○ " + locked + "/" + total;
            if (_missionsResetLabel != null)
                _missionsResetLabel.text = Localization.T("missions_reset_in", MissionsResetCountdown());

            float y = 500f;
            y = AddMissionSection(_missionsContent, Localization.T("daily_missions"), daily, y);
            y -= 8f;
            AddMissionSection(_missionsContent, Localization.T("long_term_missions"), longTerm, y);
        }

        private float AddMissionSection(RectTransform host, string title, List<MissionView> missions, float startY)
        {
            Text header = UiFactory.LabelAt(host, "SectionTitle", "★  " + title, 50, DesignSystem.PremiumGold,
                0f, 0.5f, 30f, startY, 800f, 64f, TextAnchor.MiddleLeft);
            UiFactory.FitText(header, 32);
            UiFactory.AddShadow(header, 0f, -3f, 0.45f);
            float y = startY - 96f;
            foreach (MissionView mission in missions)
            {
                BuildMissionRow(host, mission, y);
                y -= 160f;
            }
            return y + 64f;
        }

        private void BuildMissionRow(RectTransform host, MissionView mission, float posY)
        {
            int progress = mission.Progress;
            bool done = mission.Done;
            bool claimed = mission.Claimed;

            RectTransform card = UiFactory.Rect(host, "Mission_" + mission.Id, 0.5f, 0.5f, 0f, posY, 960f, 150f);
            card.gameObject.AddComponent<UiEntrance>().Configure(
                Mathf.Clamp((420f - posY) * 0.0003f, 0f, 0.3f), 0.95f, 24f, 0.3f);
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

            // Titre UNE ligne dans 148..688 (avant : 460 de large,
            // « Aujourd'hui : 400 m en une course » replié sur XP).
            Text missionTitle = UiFactory.LabelAt(card, "Title", mission.Title,
                42, DesignSystem.SoftWhite, 0f, 1f, 148f, -24f, 540f, 50f, TextAnchor.MiddleLeft);
            UiFactory.FitText(missionTitle, 26);
            string difficultyKey = mission.Reward <= 40 ? "difficulty_easy"
                : mission.Reward <= 120 ? "difficulty_medium" : "difficulty_hard";
            UiFactory.Badge(card, "DifficultyBadge", Localization.T(difficultyKey),
                mission.Reward <= 40 ? DesignSystem.SuccessGreen
                    : mission.Reward <= 120 ? DesignSystem.PremiumGold : DesignSystem.CoralRed,
                DesignSystem.MidnightNavy, 0f, 1f, 800f, -26f, 168f, 42f, 30);
            Text reward = UiFactory.LabelAt(card, "Reward",
                Localization.T("mission_reward_xp_coins", mission.Reward, MissionCoinReward(mission)),
                34, DesignSystem.PremiumGold, 0f, 1f, 148f, -74f, 460f, 38f, TextAnchor.MiddleLeft);
            UiFactory.FitText(reward, 22);
            UiGauge gauge = UiFactory.ProgressBar(card, "Gauge",
                done ? DesignSystem.PremiumGold : DesignSystem.SuccessGreen,
                0f, 0f, 298f, 22f, 300f, 18f);
            gauge.Set01(mission.Target > 0 ? progress / (float)mission.Target : 1f);
            Text progressLabel = UiFactory.LabelAt(card, "Progress",
                FormatNumber(Mathf.Min(progress, mission.Target)) + " / " + FormatNumber(mission.Target),
                34, DesignSystem.MutedBlue, 0f, 0f, 464f, 12f, 144f, 40f, TextAnchor.MiddleLeft);
            UiFactory.FitText(progressLabel, 24);

            if (done && !claimed)
            {
                MissionView captured = mission;
                // Pas de UiPulse : il écraserait la pression du bouton.
                // Bouton en bas à droite, badge difficulté en haut :
                // zones disjointes (avant, le badge recouvrait le
                // libellé RÉCUPÉRER replié sur 2 lignes).
                UiFactory.ButtonAt(card, "ClaimButton",
                    Localization.T("claim", mission.Reward),
                    DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                    1f, 0.5f, -172f, -36f, 288f, 72f, 38, () => ClaimMission(captured), radius: 36);
            }
            else if (claimed)
            {
                UiFactory.Badge(card, "ClaimedBadge", "✓ " + Localization.T("claimed"),
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.5f), DesignSystem.SoftWhite,
                    1f, 0.5f, -172f, -36f, 288f, 72f, 38);
            }
        }

        /// <summary>Pièces bonus d'une mission (en plus des étoiles/XP).</summary>
        private static int MissionCoinReward(MissionView mission)
        {
            return Mathf.Max(10, mission.Reward / 2);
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
                int coins = MissionCoinReward(mission);
                UiIntegration.AddCoins(coins);
                PlaySfx("claim");
                Haptics.Vibrate();
                ShowToast("★ +" + granted + "   ● +" + coins);
            }
            else
            {
                PlayerPrefs.SetInt(MissionClaimKey(mission.Id, mission.Daily), 1);
                PlayerPrefs.Save();
                AddStars(mission.Reward);
                int coins = MissionCoinReward(mission);
                UiIntegration.AddCoins(coins);
                PlaySfx("claim");
                Haptics.Vibrate();
                ShowToast("★ +" + mission.Reward + "   ● +" + coins);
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
                new[] { "☺", Localization.T("stat_heroes"), OwnedHeroCount() + " / " + UiIntegration.GetCharacters().Count },
                new[] { "✓", Localization.T("stat_skins"), OwnedSkinCount() + " / " + Skins.Length },
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float posX = (i % 2 == 0) ? -248f : 248f;
                float posY = 456f - (i / 2) * 272f;
                RectTransform card = UiFactory.Rect(_statsContent, "StatCard" + i, 0.5f, 0.5f, posX, posY, 464f, 252f);
                card.gameObject.AddComponent<UiEntrance>().Configure(i * 0.05f, 0.9f, 26f, 0.32f);
                UiFactory.OutlinePanel(card, "CardBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.30f), 44, 4f);
                Text icon = UiFactory.LabelAt(card, "Icon", rows[i][0], 60, DesignSystem.ElectricCyan,
                    0.5f, 1f, 0f, -44f, 140f, 72f);
                UiFactory.AddShadow(icon, 0f, -4f, 0.45f);
                Text value = UiFactory.LabelAt(card, "Value", rows[i][2], 58, DesignSystem.SoftWhite,
                    0.5f, 1f, 0f, -120f, 440f, 76f);
                UiFactory.FitText(value, 34);
                UiFactory.AddShadow(value, 0f, -4f, 0.45f);
                Text statLabel = UiFactory.LabelAt(card, "Label", rows[i][1], 36, DesignSystem.MutedBlue,
                    0.5f, 1f, 0f, -200f, 440f, 44f);
                UiFactory.FitText(statLabel, 24);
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

            RectTransform card = UiFactory.Rect(screen, "SettingsCard", 0.5f, 0.5f, 0f, 40f, 940f, 1240f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.96f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 52, 5f);

            float music = MusicVolume();
            float sfx = SfxVolume();

            // Musique
            AddSettingsRowLabel(card, "♪  " + Localization.T("music"), 540f);
            Text musicValue = UiFactory.LabelAt(card, "MusicValue", Percent(music), 42, DesignSystem.ElectricCyan,
                1f, 0.5f, -70f, 540f, 150f, 60f, TextAnchor.MiddleRight);
            UiFactory.SliderAt(card, "MusicSlider", 0.5f, 0.5f, 0f, 448f, 780f, music, value =>
            {
                musicValue.text = Percent(value);
                ApplyVolumes(value, SfxVolume());
            });

            // Effets
            AddSettingsRowLabel(card, "★  " + Localization.T("sfx"), 318f);
            Text sfxValue = UiFactory.LabelAt(card, "SfxValue", Percent(sfx), 42, DesignSystem.ElectricCyan,
                1f, 0.5f, -70f, 318f, 150f, 60f, TextAnchor.MiddleRight);
            UiFactory.SliderAt(card, "SfxSlider", 0.5f, 0.5f, 0f, 226f, 780f, sfx, value =>
            {
                sfxValue.text = Percent(value);
                ApplyVolumes(MusicVolume(), value);
            });

            // Vibrations
            AddSettingsRowLabel(card, "≋  " + Localization.T("vibration"), 84f);
            UiFactory.ToggleAt(card, "VibrationToggle", 1f, 0.5f, -150f, 84f, VibrationEnabled(), value =>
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
            AddSettingsRowLabel(card, "Aa  " + Localization.T("language"), -84f);
            bool french = Localization.IsFrench;
            UiFactory.ButtonAt(card, "LanguageFr", "FR", french ? DesignSystem.ElectricCyan : DesignSystem.MidnightNavy,
                french ? DesignSystem.MidnightNavy : DesignSystem.MutedBlue,
                1f, 0.5f, -285f, -84f, 170f, 96f, 46, () => SetLanguage("fr"), radius: 48);
            UiFactory.ButtonAt(card, "LanguageEn", "EN", !french ? DesignSystem.ElectricCyan : DesignSystem.MidnightNavy,
                !french ? DesignSystem.MidnightNavy : DesignSystem.MutedBlue,
                1f, 0.5f, -95f, -84f, 170f, 96f, 46, () => SetLanguage("en"), radius: 48);

            // Tester les sons / tutoriel
            UiFactory.ButtonAt(card, "TestSoundsButton", "♪  " + Localization.T("test_sounds"),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0.5f, -202f, -272f, 388f, 124f, 42, TestSounds, radius: 62);
            UiFactory.ButtonAt(card, "RadioButton",
                Localization.IsFrench ? "♪  Radio" : "♪  Radio",
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 0.5f, 202f, -272f, 388f, 124f, 46,
                () => { PlaySfx("ui_click"); if (RadioManager.Instance != null) RadioManager.Instance.OpenMenu(); },
                radius: 62);
            UiFactory.ButtonAt(card, "TutorialButton", "?  " + Localization.T("replay_tutorial"),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f), DesignSystem.ElectricCyan,
                0.5f, 0.5f, 0f, -452f, 780f, 124f, 50,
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
                0.5f, 0f, 0f, 260f, 800f, 56f);
        }

        private void AddSettingsRowLabel(RectTransform card, string text, float posY)
        {
            Text label = UiFactory.LabelAt(card, "RowLabel", text, 50, DesignSystem.SoftWhite,
                0f, 0.5f, 64f, posY, 480f, 70f, TextAnchor.MiddleLeft);
            UiFactory.FitText(label, 32);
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

            float y = 660f;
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
                50, DesignSystem.PremiumGold, 0f, 0.5f, 56f, y + 10f, 800f, 64f, TextAnchor.MiddleLeft);
            UiFactory.AddShadow(powersTitle, 0f, -3f, 0.45f);
            y -= 84f;
            foreach (UiCharacterInfo hero in UiIntegration.GetCharacters())
            {
                UiFactory.HeroPortrait(card, "HelpAvatar_" + hero.Id, hero.Id,
                    hero.PrimaryColor, hero.SecondaryColor, hero.AccentColor,
                    0f, 0.5f, 96f, y, 104f, santaBeard: hero.Id == UiIntegration.SantaId);
                Text powerLine = UiFactory.LabelAt(card, "HelpPower_" + hero.Id,
                    hero.DisplayName + " — " + hero.PowerName,
                    40, DesignSystem.SoftWhite, 0f, 0.5f, 176f, y + 24f, 740f, 52f, TextAnchor.MiddleLeft);
                UiFactory.FitText(powerLine, 28);
                Text signatureLine = UiFactory.LabelAt(card, "HelpPowerDesc_" + hero.Id,
                    "« " + hero.Signature + " »",
                    34, DesignSystem.PremiumGold, 0f, 0.5f, 176f, y - 28f, 740f, 46f, TextAnchor.MiddleLeft, bold: false);
                UiFactory.FitText(signatureLine, 24);
                y -= 112f;
            }
        }

        private float AddHelpRow(RectTransform card, string badgeText, Color badgeColor, string glyph,
            string description, float posY)
        {
            UiFactory.Badge(card, "HelpBadge", badgeText, badgeColor,
                badgeColor == DesignSystem.CoralRed ? DesignSystem.SoftWhite : DesignSystem.MidnightNavy,
                0f, 0.5f, 150f, posY, 216f, 84f, 42);
            Text helpText = UiFactory.LabelAt(card, "HelpText", description, 38,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0f, 0.5f, 292f, posY, 620f, 118f, TextAnchor.MiddleLeft, bold: false);
            UiFactory.FitTextMultiline(helpText, 28);
            return posY - 132f;
        }

        // ==================================================================
        // Écran : HUD de course
        // ==================================================================
        private void BuildHudScreen(RectTransform screen)
        {
            // Vignette rouge d'alerte poursuite (opacité pilotée par RefreshHud).
            RectTransform vignetteRt = UiFactory.Stretch(screen, "ChaserVignette");
            _hudChaserVignette = vignetteRt.gameObject.AddComponent<Image>();
            _hudChaserVignette.color = new Color(0.85f, 0.08f, 0.12f, 0f);
            _hudChaserVignette.raycastTarget = false;
            UiFactory.TopGradient(screen, 420f, 0.55f);
            UiFactory.BottomGradient(screen, 520f, 0.45f);

            // Score + distance : une seule carte fermée, toutes les lignes
            // restent dans le cadre (QA Mustapha 3.0.0 : plus de chiffre qui
            // déborde ni de distance collée sous le panneau).
            RectTransform scorePanel = UiFactory.Rect(screen, "ScorePanel", 0f, 1f, 210f, -124f, 380f, 192f);
            UiFactory.OutlinePanel(scorePanel, "Bg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.86f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.38f), 44, 3f);
            UiFactory.LabelAt(scorePanel, "ScoreLabel", Localization.T("score"), 32, DesignSystem.MutedBlue,
                0f, 1f, 36f, -16f, 308f, 36f, TextAnchor.MiddleLeft);
            _hudScore = UiFactory.LabelAt(scorePanel, "ScoreValue", "0", 68, DesignSystem.SoftWhite,
                0f, 1f, 36f, -52f, 316f, 72f, TextAnchor.MiddleLeft);
            _hudScore.verticalOverflow = VerticalWrapMode.Truncate;
            UiFactory.ApplyDisplay(_hudScore, new Color(0.62f, 0.85f, 1f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x0B2A5E), 0.85f), 3f);
            UiFactory.FitText(_hudScore, 38);
            UiFactory.PanelAt(scorePanel, "ScoreDivider", 0f, 1f, 190f, -132f, 308f, 3f,
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.34f), 2);
            _hudDistance = UiFactory.LabelAt(scorePanel, "DistanceValue", Localization.T("distance_m", 0),
                40, DesignSystem.ElectricCyan, 0f, 1f, 36f, -138f, 316f, 42f, TextAnchor.MiddleLeft);
            _hudDistance.verticalOverflow = VerticalWrapMode.Truncate;
            UiFactory.ApplyButtonFont(_hudDistance);
            UiFactory.FitText(_hudDistance, 28);
            UiFactory.AddShadow(_hudDistance, 0f, -3f, 0.45f);

            // Cadeaux / étoiles de la course + pause (haut-droite)
            _hudGifts = UiFactory.GiftBalancePill(screen, "HudGifts", 1f, 1f, -416f, -72f, 240f, 88f);
            _hudStars = UiFactory.BalancePill(screen, "HudStars", "★", DesignSystem.PremiumGold,
                1f, 1f, -158f, -72f, 240f, 88f);
            UiFactory.IconButtonAt(screen, "PauseButton", "❚❚",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), DesignSystem.SoftWhite,
                1f, 1f, -82f, -196f, 108f, 44, PauseGame);
            _hudCoins = UiFactory.CoinBalancePill(screen, "HudCoins",
                0f, 1f, 136f, -274f, 220f, 80f);

            // Combo (centre haut)
            _hudComboBadge = UiFactory.Badge(screen, "ComboBadge", Localization.T("combo", 2),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -262f, 360f, 92f, 52);
            _hudCombo = _hudComboBadge.GetComponentInChildren<Text>();
            _comboGroup = PriorityGroup(_hudComboBadge);
            _hudComboBadge.gameObject.SetActive(false);

            // Bonus actif : icône + nom + jauge + temps restant (haut-centre).
            _hudPowerUpBar = UiFactory.FrozenGlassPanel(screen, "PowerUpBar",
                0.5f, 1f, 0f, -392f, 580f, 104f, 52);
            RectTransform powerIcon = UiFactory.Rect(_hudPowerUpBar, "PowerIcon",
                0f, 0.5f, 62f, 0f, 84f, 84f);
            _hudPowerUpIconBg = powerIcon.gameObject.AddComponent<Image>();
            _hudPowerUpIconBg.sprite = UiFactory.CircleSprite();
            _hudPowerUpIconBg.color = DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.35f);
            _hudPowerUpIconBg.raycastTarget = false;
            _hudPowerUpGlyph = UiFactory.Label(powerIcon, "PowerGlyph", "★", 48, DesignSystem.SoftWhite);
            UiFactory.AddShadow(_hudPowerUpGlyph, 0f, -3f, 0.45f);
            _hudPowerUpLabel = UiFactory.LabelAt(_hudPowerUpBar, "PowerName", string.Empty, 38,
                DesignSystem.SoftWhite, 0f, 1f, 124f, -16f, 320f, 50f, TextAnchor.MiddleLeft);
            UiFactory.FitText(_hudPowerUpLabel, 26);
            UiFactory.AddShadow(_hudPowerUpLabel, 0f, -3f, 0.45f);
            _hudPowerUpGauge = UiFactory.ProgressBar(_hudPowerUpBar, "PowerGauge",
                DesignSystem.ElectricCyan, 0f, 0f, 289f, 26f, 330f, 22f);
            _hudPowerUpTime = UiFactory.LabelAt(_hudPowerUpBar, "PowerTime", string.Empty, 42,
                DesignSystem.PremiumGold, 1f, 0.5f, -28f, 0f, 110f, 64f, TextAnchor.MiddleRight);
            UiFactory.AddShadow(_hudPowerUpTime, 0f, -3f, 0.45f);
            _powerUpGroup = PriorityGroup(_hudPowerUpBar);
            _hudPowerUpBar.gameObject.SetActive(false);

            // Indicateur de poursuite (bas-gauche) : alerte + proximité.
            _hudChaser = UiFactory.Rect(screen, "ChaserIndicator", 0f, 0f, 292f, 158f, 540f, 118f);
            UiFactory.OutlinePanel(_hudChaser, "ChaserBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.78f),
                DesignSystem.WithAlpha(DesignSystem.CoralRed, 0.85f), 44, 4f);
            _hudChaserLabel = UiFactory.LabelAt(_hudChaser, "ChaserLabel", string.Empty, 38,
                DesignSystem.CoralRed, 0f, 1f, 36f, -18f, 472f, 52f, TextAnchor.MiddleLeft);
            UiFactory.FitText(_hudChaserLabel, 26);
            UiFactory.AddShadow(_hudChaserLabel, 0f, -3f, 0.5f);
            _hudChaserGauge = UiFactory.ProgressBar(_hudChaser, "ChaserGauge",
                DesignSystem.CoralRed, 0f, 0f, 270f, 28f, 468f, 24f);
            _hudChaser.gameObject.SetActive(false);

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

            _abilityIcon = UiFactory.LabelAt(ability, "AbilityIcon", "◇", 98, DesignSystem.SoftWhite,
                0.5f, 0.5f, 0f, 32f, 200f, 124f);
            UiFactory.AddShadow(_abilityIcon, 0f, -5f, 0.5f);
            // Libellé dans le cercle : une seule ligne, jamais tronquée ni
            // repliée hors du cercle (« Bouclier de glace » coupé en 1.2.0).
            // Largeur 196 < corde du cercle à cette hauteur (~205) ; le
            // texte affiché quand prêt est le libellé court localisé
            // (AbilityShortName), l'auto-fit ne sert que de garde-fou.
            _abilityChargeLabel = UiFactory.LabelAt(ability, "AbilityCharge", Localization.T("ability_charge", 0),
                38, DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0.5f, 0.5f, 0f, -58f, 188f, 48f);
            _abilityChargeLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _abilityChargeLabel.verticalOverflow = VerticalWrapMode.Truncate;
            UiFactory.FitText(_abilityChargeLabel, 24);
            UiFactory.AddShadow(_abilityChargeLabel, 0f, -3f, 0.5f);

            var abilityButton = ability.gameObject.AddComponent<Button>();
            abilityButton.targetGraphic = abilityBg;
            abilityButton.transition = Selectable.Transition.ColorTint;
            abilityButton.onClick.AddListener(ActivateAbility);
            ability.gameObject.AddComponent<UiButtonFx>();
            _abilityPulse = ability.gameObject.AddComponent<UiPulse>();
            _abilityPulse.Amplitude = 0.05f;
            _abilityPulse.enabled = false;

            // Portrait fidèle du héros de course, à gauche du bouton
            // pouvoir (zone libre : ni phrase, ni poursuite, ni badge).
            _hudPortraitHost = UiFactory.Rect(screen, "HudHeroPortrait", 1f, 0f, -348f, 186f, 124f, 124f);
            UiFactory.Panel(_hudPortraitHost, "PortraitBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.72f), 62);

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
            if (_hudCoins != null) _hudCoins.text = FormatNumber(UiIntegration.Coins);
            RefreshHudPowerUp();
            RefreshHudChaser();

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

            // Pouvoir : jauge, icône du héros sélectionné, état prêt.
            UiCharacterInfo hero = SelectedCharacter();
            if (_abilityIcon != null && hero != null) _abilityIcon.text = hero.PowerGlyph;
            if (_hudPortraitHost != null && hero != null && _hudPortraitHeroId != hero.Id)
            {
                _hudPortraitHeroId = hero.Id;
                for (int i = _hudPortraitHost.childCount - 1; i >= 0; i--)
                    if (_hudPortraitHost.GetChild(i).name != "PortraitBg")
                        Destroy(_hudPortraitHost.GetChild(i).gameObject);
                SkinDef hudSkin = EquippedSkinForKey(hero.Id);
                UiFactory.HeroPortrait(_hudPortraitHost, "Portrait", hero.Id,
                    hero.PrimaryColor, hero.SecondaryColor, hero.AccentColor,
                    0.5f, 0.5f, 0f, 0f, 118f,
                    santaBeard: hero.Id == UiIntegration.SantaId,
                    skinIndex: hudSkin != null ? hudSkin.Index : 0);
            }
            if (_abilityRing != null)
            {
                _abilityRing.fillAmount = ready ? 1f : charge;
                _abilityRing.color = ready ? DesignSystem.SuccessGreen : DesignSystem.ElectricCyan;
            }
            if (_abilityChargeLabel != null)
            {
                // Prêt : libellé court (« Bouclier », « Shield »…) tenant en
                // une ligne dans le cercle ; le nom complet reste en
                // sélection héros. Auto-fit en garde-fou (plafond selon état).
                _abilityChargeLabel.text = ready && hero != null
                    ? AbilityShortName(hero)
                    : Localization.T("ability_charge", Mathf.RoundToInt(charge * 100f));
                _abilityChargeLabel.fontSize = 38;
                _abilityChargeLabel.resizeTextMaxSize = ready ? 32 : 38;
                _abilityChargeLabel.color = ready ? DesignSystem.SuccessGreen
                    : DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f);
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

        /// <summary>
        /// Libellé court du pouvoir pour le bouton circulaire HUD
        /// (clé ability_short_&lt;id&gt; FR/EN) ; repli : premier mot du
        /// nom complet, jamais le nom entier tronqué.
        /// </summary>
        private static string AbilityShortName(UiCharacterInfo hero)
        {
            if (hero == null) return string.Empty;
            string key = "ability_short_" + hero.Id;
            string shortName = Localization.T(key);
            if (!string.IsNullOrEmpty(shortName) && shortName != key) return shortName;
            string full = hero.PowerName ?? string.Empty;
            int space = full.IndexOf(' ');
            return space > 0 ? full.Substring(0, space) : full;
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

        /// <summary>Bonus actif : provider gameplay, sinon poussé, sinon PlayerController.</summary>
        private UiPowerUpState ResolvePowerUp()
        {
            if (UiIntegration.PowerUps != null)
            {
                try
                {
                    UiPowerUpState provided;
                    if (UiIntegration.PowerUps.TryGetActivePowerUp(out provided) && provided != null)
                        return provided;
                }
                catch { /* repli ci-dessous */ }
            }
            if (_pushedPowerUp != null && Time.unscaledTime < _pushedPowerUpUntil)
            {
                _pushedPowerUp.RemainingSeconds = Mathf.Max(0f, _pushedPowerUpUntil - Time.unscaledTime);
                return _pushedPowerUp;
            }
            // PowerUpManager réel (agent gameplay) : type principal actif.
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null && powerUps.PrimaryType != FrostPowerUpType.None
                && powerUps.PrimaryRemaining > 0.05f)
            {
                FrostPowerUpType type = powerUps.PrimaryType;
                return new UiPowerUpState
                {
                    Key = type.ToString(),
                    Glyph = FrostPowerUpGlyph(type),
                    NameFr = PowerUpManager.DisplayNameFr(type),
                    NameEn = PowerUpManager.DisplayNameEn(type),
                    Color = PowerUpManager.IconColor(type),
                    RemainingSeconds = powerUps.PrimaryRemaining,
                    DurationSeconds = Mathf.Max(powerUps.PrimaryDuration, powerUps.PrimaryRemaining),
                };
            }
            if (_game == null || _game.Player == null) return null;
            PlayerController player = _game.Player;
            UiPowerUpState best = null;
            best = BetterPowerUp(best, "boots", "»", "powerup_boots", DesignSystem.SuccessGreen,
                player.BootsRemaining, 8f);
            best = BetterPowerUp(best, "score_x2", "x2", "powerup_score_x2", DesignSystem.PremiumGold,
                player.ScoreX2Remaining, 10f);
            best = BetterPowerUp(best, "shield", "◇", "powerup_shield", DesignSystem.ElectricCyan,
                player.ShieldRemaining, 12f);
            best = BetterPowerUp(best, "magnet", "U", "powerup_magnet", DesignSystem.Hex(0xFF4FD8),
                player.MagnetRemaining, 8f);
            best = BetterPowerUp(best, "sprint", "»", "powerup_sprint", DesignSystem.CoralRed,
                player.SprintRemaining, 4f);
            return best;
        }

        private static string FrostPowerUpGlyph(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.Magnet: return "U";
                case FrostPowerUpType.IceShield: return "◇";
                case FrostPowerUpType.SuperJump: return "↑";
                case FrostPowerUpType.ChristmasRocket: return "▲";
                case FrostPowerUpType.ScoreX2: return "x2";
                case FrostPowerUpType.MysteryGift: return "◆";
                case FrostPowerUpType.Invincibility: return "★";
                case FrostPowerUpType.Hoverboard: return "≋";
                case FrostPowerUpType.JetpackPlane: return "✈";
                default: return "★";
            }
        }

        private static UiPowerUpState BetterPowerUp(UiPowerUpState current, string key, string glyph,
            string nameKey, Color color, float remaining, float duration)
        {
            if (remaining <= 0.05f) return current;
            // Durée prolongée par les améliorations boutique (+15 %/niveau).
            float upgradedDuration = duration * (1f + 0.15f * UiIntegration.UpgradeLevel(key));
            var candidate = new UiPowerUpState
            {
                Key = key,
                Glyph = glyph,
                NameFr = Localization.T(nameKey),
                NameEn = Localization.T(nameKey),
                Color = color,
                RemainingSeconds = remaining,
                DurationSeconds = Mathf.Max(upgradedDuration, remaining),
            };
            if (current == null || candidate.Ratio01 > current.Ratio01) return candidate;
            return current;
        }

        private void RefreshHudPowerUp()
        {
            if (_hudPowerUpBar == null) return;
            UiPowerUpState state = _current == GameState.Playing ? ResolvePowerUp() : null;
            _hudPowerUpBar.gameObject.SetActive(state != null);
            if (state == null) return;
            if (_hudPowerUpGlyph != null) _hudPowerUpGlyph.text = state.Glyph;
            if (_hudPowerUpIconBg != null)
                _hudPowerUpIconBg.color = DesignSystem.WithAlpha(state.Color, 0.40f);
            if (_hudPowerUpLabel != null) _hudPowerUpLabel.text = state.Name;
            if (_hudPowerUpGauge != null)
            {
                _hudPowerUpGauge.SetColor(state.Color);
                _hudPowerUpGauge.Set01(state.Ratio01, instant: true);
            }
            if (_hudPowerUpTime != null)
                _hudPowerUpTime.text = Mathf.CeilToInt(state.RemainingSeconds) + "s";
        }

        /// <summary>Poursuite : provider, sinon poussé, sinon flash trébuchement.</summary>
        private UiChaserState ResolveChaser()
        {
            if (UiIntegration.Chaser != null)
            {
                try
                {
                    UiChaserState provided;
                    if (UiIntegration.Chaser.TryGetChaser(out provided) && provided != null
                        && provided.IsChasing)
                        return provided;
                }
                catch { /* repli ci-dessous */ }
            }
            // ChaserController réel : implémente déjà IChaserHudProvider.
            if (ChaserController.Instance != null)
            {
                UiChaserState fromController;
                if (ChaserController.Instance.TryGetChaser(out fromController)
                    && fromController != null && fromController.IsChasing)
                    return fromController;
            }
            if (_pushedChaser != null && _pushedChaser.IsChasing
                && Time.unscaledTime < _pushedChaserUntil)
                return _pushedChaser;
            if (Time.unscaledTime < _stumbleFlashUntil)
            {
                return new UiChaserState
                {
                    IsChasing = true,
                    DistanceMeters = 2f,
                    Proximity01 = 0.92f,
                    Alert = UiChaserAlert.Danger,
                };
            }
            return null;
        }

        /// <summary>CanvasGroup de fondu de priorité (non interactif).</summary>
        private static CanvasGroup PriorityGroup(RectTransform rt)
        {
            if (rt == null) return null;
            CanvasGroup group = rt.gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private void ResetHudPriorityAlpha()
        {
            if (_comboGroup != null) _comboGroup.alpha = 1f;
            if (_powerUpGroup != null) _powerUpGroup.alpha = 1f;
            if (_phraseGroup != null) _phraseGroup.alpha = 1f;
            if (_bannerGroup != null) _bannerGroup.alpha = 1f;
            if (_eventGroup != null) _eventGroup.alpha = 1f;
        }

        /// <summary>
        /// Fondu des éléments secondaires selon l'alerte poursuivant :
        /// critique = combo/bannière/phrase très atténués, bonus et
        /// événement modérément (ils restent lisibles) ; proche = légère
        /// atténuation. L'alerte, le score et le pouvoir prêt restent
        /// toujours à pleine opacité. Appelé chaque frame via RefreshHud.
        /// </summary>
        private void ApplyHudPriority()
        {
            float combo = _chaserCritical ? 0.30f : _chaserNear ? 0.65f : 1f;
            float powerUp = _chaserCritical ? 0.45f : _chaserNear ? 0.80f : 1f;
            float phrase = _chaserCritical ? 0.15f : _chaserNear ? 0.70f : 1f;
            float banner = _bannerUrgent ? 1f
                : _chaserCritical ? 0.30f : _chaserNear ? 0.80f : 1f;
            float hudEvent = _chaserCritical ? 0.55f : _chaserNear ? 0.85f : 1f;
            float k = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            if (_comboGroup != null) _comboGroup.alpha = Mathf.Lerp(_comboGroup.alpha, combo, k);
            if (_powerUpGroup != null) _powerUpGroup.alpha = Mathf.Lerp(_powerUpGroup.alpha, powerUp, k);
            if (_phraseGroup != null) _phraseGroup.alpha = Mathf.Lerp(_phraseGroup.alpha, phrase, k);
            if (_bannerGroup != null) _bannerGroup.alpha = Mathf.Lerp(_bannerGroup.alpha, banner, k);
            if (_eventGroup != null) _eventGroup.alpha = Mathf.Lerp(_eventGroup.alpha, hudEvent, k);
        }

        /// <summary>Affiche bannière/phrase en file quand l'alerte retombe.</summary>
        private void FlushPendingHud()
        {
            if (_chaserCritical || _current != GameState.Playing) return;
            if (_pendingBanner != null)
            {
                string message = _pendingBanner;
                bool fresh = Time.unscaledTime <= _pendingBannerUntil;
                _pendingBanner = null;
                if (fresh) ShowBanner(message);
            }
            if (_pendingPhrase != null)
            {
                string phrase = _pendingPhrase;
                bool fresh = Time.unscaledTime <= _pendingPhraseUntil;
                _pendingPhrase = null;
                if (fresh) ShowPhrase(phrase);
            }
        }

        private void RefreshHudChaser()
        {
            UiChaserState state = _current == GameState.Playing ? ResolveChaser() : null;
            _chaserCritical = state != null
                && (state.Alert == UiChaserAlert.Danger || state.Alert == UiChaserAlert.Caught);
            _chaserNear = state != null && state.Alert == UiChaserAlert.Near;
            ApplyHudPriority();
            FlushPendingHud();
            if (_hudChaser != null) _hudChaser.gameObject.SetActive(state != null);
            if (_hudChaserVignette != null)
            {
                float alpha = 0f;
                if (state != null && state.Alert == UiChaserAlert.Danger)
                    alpha = 0.10f + 0.08f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f));
                else if (state != null && state.Alert == UiChaserAlert.Near)
                    alpha = 0.05f;
                Color c = _hudChaserVignette.color;
                c.a = alpha;
                _hudChaserVignette.color = c;
            }
            if (state == null) return;
            string key = state.Alert == UiChaserAlert.Danger || state.Alert == UiChaserAlert.Caught
                ? "chaser_danger"
                : state.Alert == UiChaserAlert.Near ? "chaser_near" : "chaser_far";
            if (_hudChaserLabel != null)
            {
                _hudChaserLabel.text = "⚠ " + Localization.T(key)
                    + (state.DistanceMeters > 0f
                        ? "  ·  " + FormatNumber(Mathf.RoundToInt(state.DistanceMeters)) + " m"
                        : string.Empty);
                _hudChaserLabel.color = state.Alert == UiChaserAlert.Danger
                    ? DesignSystem.CoralRed : DesignSystem.PremiumGold;
            }
            if (_hudChaserGauge != null)
            {
                _hudChaserGauge.SetColor(state.Alert == UiChaserAlert.Danger
                    ? DesignSystem.CoralRed : DesignSystem.PremiumGold);
                _hudChaserGauge.Set01(state.Proximity01, instant: true);
            }
            if (_hudChaser != null && state.Alert == UiChaserAlert.Danger)
            {
                float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 7f);
                _hudChaser.localScale = new Vector3(s, s, 1f);
            }
            else if (_hudChaser != null)
            {
                _hudChaser.localScale = Vector3.one;
            }
        }

        // ==================================================================
        // Écran : pause
        // ==================================================================
        private void BuildPauseScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.72f);
            RectTransform card = UiFactory.Rect(screen, "PauseCard", 0.5f, 0.5f, 0f, 0f, 860f, 1080f);
            UiEntrance pauseEntrance = card.gameObject.AddComponent<UiEntrance>();
            pauseEntrance.FromScale = 0.9f;
            pauseEntrance.Rise = 44f;
            pauseEntrance.Duration = 0.34f;
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.97f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 56, 5f);

            Text title = UiFactory.LabelAt(card, "PauseTitle", Localization.T("pause_title"), 96,
                DesignSystem.Hex(0xEAF7FF), 0.5f, 1f, 0f, -110f, 780f, 124f);
            UiFactory.ApplyDisplay(title, new Color(0.45f, 0.80f, 1f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x0B2A5E), 0.95f), 5f);
            UiFactory.FitText(title, 52);
            UiFactory.LabelAt(card, "PauseGlyph", "❚❚", 64, DesignSystem.ElectricCyan,
                0.5f, 1f, 0f, -208f, 300f, 76f);
            _pauseSummary = UiFactory.LabelAt(card, "PauseSummary", string.Empty, 42,
                DesignSystem.PremiumGold, 0.5f, 1f, 0f, -300f, 760f, 56f);
            UiFactory.FitText(_pauseSummary, 30);
            UiFactory.AddShadow(_pauseSummary, 0f, -3f, 0.45f);

            UiFactory.ButtonAt(card, "ResumeButton", "▶  " + Localization.T("resume"),
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -450f, 680f, 152f, 62, ResumeGame, radius: 76);
            UiFactory.ButtonAt(card, "RestartButton", "↻  " + Localization.T("restart"),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -624f, 680f, 140f, 56, StartRun, radius: 70);
            UiFactory.ButtonAt(card, "PauseSettingsButton", "⚙  " + Localization.T("settings"),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.20f), DesignSystem.ElectricCyan,
                0.5f, 1f, 0f, -800f, 680f, 140f, 56,
                () => { PlaySfx("ui_click"); ShowScreen(GameState.Settings); },
                radius: 70);
            UiFactory.ButtonAt(card, "PauseHomeButton", "⌂  " + Localization.T("home"),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.28f), DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -972f, 680f, 140f, 56, QuitToHome, radius: 70);
        }

        // ==================================================================
        // Écran : game over
        // ==================================================================
        private void BuildGameOverScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.66f);
            UiFactory.BottomGradient(screen, 900f, 0.7f);

            // Carte 1500 : avatar/capture, titre, cause, signature, étoiles,
            // record, score, stats, missions, continuer — zones réservées.
            RectTransform card = UiFactory.Rect(screen, "GameOverCard", 0.5f, 0.5f, 0f, 60f, 940f, 1500f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.97f),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), 56, 5f);

            // Portrait du héros (reconstruit à chaque game over : héros/tenue
            // à jour) + cadre capture optionnel à droite (SetGameOverCapture).
            _goAvatarHost = UiFactory.Rect(card, "GameOverHeroHost", 0.5f, 1f, 0f, -118f, 200f, 200f);
            _goCaptureFrame = UiFactory.Rect(card, "CaptureFrame", 1f, 1f, -150f, -118f, 240f, 150f);
            UiFactory.OutlinePanel(_goCaptureFrame, "CaptureBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.9f),
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.8f), 28, 5f);
            RectTransform captureInner = UiFactory.Stretch(_goCaptureFrame, "CaptureInner", 10f);
            _goCaptureImage = captureInner.gameObject.AddComponent<Image>();
            _goCaptureImage.preserveAspect = true;
            _goCaptureImage.raycastTarget = false;
            _goCaptureFrame.gameObject.SetActive(_goCaptureSprite != null);
            if (_goCaptureSprite != null) _goCaptureImage.sprite = _goCaptureSprite;

            Text title = UiFactory.LabelAt(card, "GameOverTitle", Localization.T("game_over_title"), 78,
                DesignSystem.Hex(0xFFE9A8), 0.5f, 1f, 0f, -228f, 880f, 92f);
            UiFactory.ApplyDisplay(title, new Color(1f, 0.58f, 0.20f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 4.5f);
            UiFactory.FitText(title, 44);
            _goCause = UiFactory.LabelAt(card, "CrashCause", Localization.T("crash_default"), 40,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.78f),
                0.5f, 1f, 0f, -318f, 820f, 64f, TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(_goCause, 28);
            _goSignature = UiFactory.LabelAt(card, "HeroSignature", string.Empty, 38,
                DesignSystem.PremiumGold, 0.5f, 1f, 0f, -388f, 840f, 48f);
            UiFactory.FitText(_goSignature, 26);
            _goSignature.fontStyle = FontStyle.Italic;
            UiFactory.AddShadow(_goSignature, 0f, -3f, 0.45f);

            // Note de tournée : 3 étoiles qui popent en cascade (Refresh).
            for (int i = 0; i < 3; i++)
            {
                Text star = UiFactory.LabelAt(card, "RatingStar" + i, "★", 84,
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f),
                    0.5f, 1f, (i - 1) * 112f, -450f, 104f, 84f);
                UiFactory.AddShadow(star, 0f, -5f, 0.5f);
                UiEntrance starEntrance = star.gameObject.AddComponent<UiEntrance>();
                starEntrance.Delay = 0.35f + i * 0.16f;
                starEntrance.FromScale = 0.15f;
                starEntrance.Rise = 0f;
                starEntrance.Duration = 0.34f;
                _goRatingStars.Add(star);
            }

            _goRecordBadge = UiFactory.Badge(card, "RecordBadge", "★ " + Localization.T("new_record") + " ★",
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -572f, 560f, 68f, 44);
            _goRecordBadge.gameObject.AddComponent<UiPulse>().Amplitude = 0.035f;
            _goRecordBadge.gameObject.SetActive(false);

            UiFactory.LabelAt(card, "ScoreLabel", Localization.T("score"), 36, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -622f, 500f, 48f);
            _goScore = UiFactory.LabelAt(card, "ScoreValue", "0", 126, DesignSystem.Hex(0xFFE9A8),
                0.5f, 1f, 0f, -674f, 820f, 134f);
            UiFactory.ApplyDisplay(_goScore, new Color(1f, 0.60f, 0.14f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 5f);
            UiFactory.FitText(_goScore, 64);
            _goScoreCountUp = _goScore.gameObject.AddComponent<UiCountUp>();
            _goScoreCountUp.Label = _goScore;
            _goScoreCountUp.Formatter = FormatNumber;
            _goScoreCountUp.Duration = 1.0f;
            _goScoreCountUp.Delay = 0.15f;

            // Ligne de stats : record / distance / cadeaux / étoiles
            _goRecord = AddGameOverStat(card, Localization.T("record_label"), -348f);
            _goDistance = AddGameOverStat(card, Localization.T("distance_label"), -116f);
            _goGifts = AddGameOverStat(card, Localization.T("gifts_won"), 116f);
            _goStars = AddGameOverStat(card, Localization.T("stars_won"), 348f);

            // Missions du jour (progression après la course)
            _goMissionsHost = UiFactory.Rect(card, "GameOverMissions", 0.5f, 1f, 0f, -1096f, 860f, 236f);

            _continueButton = UiFactory.ButtonAt(screen, "ContinueButton",
                Localization.T("continue_stars", ContinueCostValue),
                DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 412f, 760f, 148f, 58, ContinueWithStars, radius: 74);
            Text continueHint = UiFactory.LabelAt(screen, "ContinueHint", Localization.T("continue_hint"),
                36, DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                0.5f, 0f, 0f, 282f, 900f, 52f);
            UiFactory.FitText(continueHint, 26);
            UiFactory.AddShadow(continueHint, 0f, -3f, 0.55f);

            UiFactory.ButtonAt(screen, "ReplayButton", "↻  " + Localization.T("replay"),
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 0f, -248f, 168f, 452f, 156f, 58, StartRun, radius: 78);
            // Fond opaque : le cyan à 22 % laissait transparaître les
            // panneaux du monde (« SAUTE ») et rendait ACCUEIL illisible.
            UiFactory.ButtonAt(screen, "GameOverHomeButton", "⌂  " + Localization.T("home"),
                DesignSystem.Hex(0x1D3A66), DesignSystem.ElectricCyan,
                0.5f, 0f, 248f, 168f, 452f, 156f, 58, QuitToHome, radius: 78);
        }

        private Text AddGameOverStat(RectTransform card, string label, float posX)
        {
            RectTransform host = UiFactory.Rect(card, "Stat_" + label, 0.5f, 1f, posX, -892f, 216f, 156f);
            UiFactory.Panel(host, "Bg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.55f), 36);
            Text value = UiFactory.LabelAt(host, "Value", "0", 54, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -44f, 210f, 66f);
            UiFactory.ApplyButtonFont(value);
            UiFactory.FitText(value, 30);
            UiFactory.AddShadow(value, 0f, -3f, 0.45f);
            Text statLabel = UiFactory.LabelAt(host, "Label", label, 29, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -114f, 210f, 40f, TextAnchor.UpperCenter);
            UiFactory.FitText(statLabel, 20);
            UiEntrance entrance = host.gameObject.AddComponent<UiEntrance>();
            entrance.Delay = 0.45f + (posX + 348f) / 232f * 0.09f;
            entrance.FromScale = 0.82f;
            entrance.Rise = 30f;
            return value;
        }

        /// <summary>
        /// Capture de fin de course (optionnel, intégration gameplay) :
        /// affichée encadrée en haut à droite de la carte game over.
        /// Passer null pour masquer. Sans capture, seul le portrait s'affiche.
        /// </summary>
        public void SetGameOverCapture(Sprite capture)
        {
            _goCaptureSprite = capture;
            if (_goCaptureImage != null) _goCaptureImage.sprite = capture;
            if (_goCaptureFrame != null)
                _goCaptureFrame.gameObject.SetActive(capture != null);
        }

        public void SetGameOverCapture(Texture2D capture)
        {
            SetGameOverCapture(capture != null
                ? Sprite.Create(capture, new Rect(0f, 0f, capture.width, capture.height),
                    new Vector2(0.5f, 0.5f))
                : null);
        }

        private void SetStatCountUp(Text label, int value, string suffix, float delay,
            string prefix = "")
        {
            if (label == null) return;
            UiCountUp countUp = label.GetComponent<UiCountUp>();
            if (countUp == null) countUp = label.gameObject.AddComponent<UiCountUp>();
            countUp.Label = label;
            countUp.Duration = 0.7f;
            countUp.Delay = delay;
            string capturedPrefix = prefix;
            string capturedSuffix = suffix;
            countUp.Formatter = v => capturedPrefix + FormatNumber(v) + capturedSuffix;
            countUp.SetValue(value);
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
            UiCharacterInfo heroInfo = SelectedCharacter();
            if (_goSignature != null && heroInfo != null)
                _goSignature.text = "« " + heroInfo.Signature + " »";
            // Portrait à jour (héros + tenue équipée au moment du crash).
            if (_goAvatarHost != null && heroInfo != null)
            {
                ClearChildren(_goAvatarHost);
                SkinDef equippedSkin = EquippedSkinForKey(heroInfo.Id);
                RectTransform avatar = UiFactory.HeroPortrait(_goAvatarHost, "GameOverHero", heroInfo.Id,
                    equippedSkin != null ? equippedSkin.Primary : heroInfo.PrimaryColor,
                    equippedSkin != null ? equippedSkin.Secondary : heroInfo.SecondaryColor,
                    equippedSkin != null ? equippedSkin.Accent : heroInfo.AccentColor,
                    0.5f, 0.5f, 0f, 0f, 190f,
                    santaBeard: heroInfo.Id == UiIntegration.SantaId,
                    skinIndex: equippedSkin != null ? equippedSkin.Index : 0);
                avatar.localRotation = Quaternion.Euler(0f, 0f, -8f);
            }
            // Note 1-3 étoiles selon la proximité du record (pop en cascade
            // via UiEntrance posé à la construction).
            int record = Mathf.Max(BestScore(), score);
            float ratio = record > 0 ? score / (float)record : 0f;
            int rating = newRecord || ratio >= 0.999f ? 3 : ratio >= 0.65f ? 2 : 1;
            for (int i = 0; i < _goRatingStars.Count; i++)
            {
                if (_goRatingStars[i] == null) continue;
                _goRatingStars[i].color = i < rating
                    ? DesignSystem.PremiumGold
                    : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f);
            }
            if (_goScoreCountUp != null) _goScoreCountUp.SetValue(score);
            else if (_goScore != null) _goScore.text = FormatNumber(score);
            // Récompenses en compteurs défilants, en cascade après le score.
            SetStatCountUp(_goRecord, record, string.Empty, 0.55f);
            SetStatCountUp(_goDistance, Mathf.FloorToInt(distance), " m", 0.64f);
            SetStatCountUp(_goGifts, gifts, string.Empty, 0.73f, prefix: "+");
            SetStatCountUp(_goStars, stars, string.Empty, 0.82f, prefix: "+");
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
                // Largeur bornée à gauche des boutons RÉCUPÉRER (x >= 550) :
                // à 820, l'en-tête passait sous la première pastille.
                Text header = UiFactory.LabelAt(_goMissionsHost, "Header",
                    "★  " + Localization.T("rewards_title") + " · " + Localization.T("daily_missions"),
                    40, DesignSystem.PremiumGold,
                    0f, 1f, 20f, -18f, 520f, 50f, TextAnchor.MiddleLeft);
                UiFactory.FitText(header, 26);
                UiFactory.AddShadow(header, 0f, -3f, 0.45f);
                List<MissionView> daily = MissionViews(daily: true, max: 3);
                for (int i = 0; i < daily.Count; i++)
                {
                    MissionView mission = daily[i];
                    int progress = mission.Progress;
                    bool done = mission.Done;
                    float y = -82f - i * 60f;
                    Text missionLabel = UiFactory.LabelAt(_goMissionsHost, "MissionLabel" + i,
                        (done ? "✓ " : "· ") + mission.Title,
                        36, done ? DesignSystem.SuccessGreen : DesignSystem.SoftWhite,
                        0f, 1f, 20f, y, 500f, 44f, TextAnchor.MiddleLeft);
                    UiFactory.FitText(missionLabel, 26);
                    if (done && !mission.Claimed)
                    {
                        MissionView captured = mission;
                        // y - 22 : ButtonAt est centré sur posY alors que le
                        // libellé mission (pivot haut) est centré à y - 22 ;
                        // sans ce décalage la pastille flottait au-dessus de
                        // sa ligne, sur l'en-tête (capture gameover 1.2.0).
                        UiFactory.ButtonAt(_goMissionsHost, "ClaimMission" + i,
                            Localization.T("claim", mission.Reward),
                            DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                            1f, 1f, -155f, y - 22f, 300f, 52f, 30,
                            () => { ClaimMission(captured); RefreshGameOver(); }, radius: 24);
                    }
                    else
                    {
                        Text missionProgress = UiFactory.LabelAt(_goMissionsHost, "MissionProgress" + i,
                            mission.Claimed ? "✓ " + Localization.T("claimed")
                                : FormatNumber(Mathf.Min(progress, mission.Target))
                                    + " / " + FormatNumber(mission.Target),
                            36, DesignSystem.MutedBlue, 1f, 1f, -20f, y, 280f, 44f, TextAnchor.MiddleRight);
                        UiFactory.FitText(missionProgress, 26);
                    }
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
            UiFactory.ApplyDisplay(_countdownText, new Color(0.72f, 0.88f, 1f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x0B2A5E), 0.95f), 9f);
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
            // Bulle de phrase du héros : au-dessus de l'indicateur de
            // poursuite (99..217), à gauche du bouton pouvoir (x>=786).
            // Bulle tutoriel compacte dans le coin gauche : elle ne couvre
            // ni le héros ni la voie centrale (retour Mustapha).
            _phraseBubble = UiFactory.Rect(_safeRoot, "PhraseBubble", 0f, 0f, 196f, 452f, 360f, 92f);
            UiFactory.OutlinePanel(_phraseBubble, "BubbleBg",
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.25f), 40, 4f);
            _phraseText = UiFactory.Label(_phraseBubble, "PhraseText", string.Empty, 38, DesignSystem.MidnightNavy);
            UiFactory.FitTextMultiline(_phraseText, 26);
            _phraseText.rectTransform.offsetMin = new Vector2(28f, 12f);
            _phraseText.rectTransform.offsetMax = new Vector2(-28f, -12f);
            _phraseGroup = PriorityGroup(_phraseBubble);
            _phraseBubble.gameObject.SetActive(false);

            // Bannière centrale (zone / vitesse) : sous la barre de bonus
            // (bas à -444), jamais par-dessus combo/bonus.
            _banner = UiFactory.Rect(_safeRoot, "Banner", 0.5f, 1f, 0f, -672f, 840f, 112f);
            UiFactory.Panel(_banner, "BannerBg", DesignSystem.WithAlpha(DesignSystem.CoralRed, 0.94f), 59);
            _bannerText = UiFactory.Label(_banner, "BannerText", string.Empty, 56, DesignSystem.SoftWhite);
            UiFactory.ApplyButtonFont(_bannerText);
            _bannerText.rectTransform.offsetMin = new Vector2(36f, 8f);
            _bannerText.rectTransform.offsetMax = new Vector2(-36f, -8f);
            UiFactory.FitText(_bannerText, 32);
            UiFactory.AddShadow(_bannerText, 0f, -4f, 0.45f);
            _bannerGroup = PriorityGroup(_banner);
            _banner.gameObject.SetActive(false);

            // Bannière événement aléatoire (même emplacement, prioritaire) :
            // icône + titre + sous-titre + jauge de durée restante.
            _eventBanner = UiFactory.Rect(_safeRoot, "HudEventBanner", 0.5f, 1f, 0f, -672f, 880f, 140f);
            _eventBannerOutline = UiFactory.OutlinePanel(_eventBanner, "EventBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.94f),
                DesignSystem.ElectricCyan, 48, 5f);
            RectTransform eventIcon = UiFactory.Rect(_eventBanner, "EventIcon", 0f, 0.5f, 86f, 8f, 96f, 96f);
            _eventIconBg = eventIcon.gameObject.AddComponent<Image>();
            _eventIconBg.sprite = UiFactory.CircleSprite();
            _eventIconBg.color = DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.35f);
            _eventIconBg.raycastTarget = false;
            _eventGlyph = UiFactory.Label(eventIcon, "EventGlyph", "★", 56, DesignSystem.ElectricCyan);
            UiFactory.AddShadow(_eventGlyph, 0f, -3f, 0.45f);
            _eventTitle = UiFactory.LabelAt(_eventBanner, "EventTitle", string.Empty, 50,
                DesignSystem.SoftWhite, 0f, 1f, 156f, -20f, 724f, 54f, TextAnchor.MiddleLeft);
            UiFactory.FitText(_eventTitle, 32);
            UiFactory.AddShadow(_eventTitle, 0f, -3f, 0.5f);
            _eventSubtitle = UiFactory.LabelAt(_eventBanner, "EventSubtitle", string.Empty, 36,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                0f, 1f, 156f, -76f, 724f, 38f, TextAnchor.MiddleLeft, bold: false);
            UiFactory.FitText(_eventSubtitle, 26);
            _eventGauge = UiFactory.ProgressBar(_eventBanner, "EventGauge",
                DesignSystem.ElectricCyan, 0.5f, 0f, 0f, 20f, 840f, 16f);
            UiEntrance eventEntrance = _eventBanner.gameObject.AddComponent<UiEntrance>();
            eventEntrance.FromScale = 0.86f;
            eventEntrance.Rise = -42f;
            eventEntrance.Duration = 0.32f;
            _eventGroup = PriorityGroup(_eventBanner);
            _eventBanner.gameObject.SetActive(false);

            // Toast (confirmations) : bande basse libre, repositionné par écran.
            _toast = UiFactory.Rect(_safeRoot, "Toast", 0.5f, 0f, 0f, 198f, 800f, 72f);
            UiFactory.Panel(_toast, "ToastBg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.92f), 36);
            _toastText = UiFactory.Label(_toast, "ToastText", string.Empty, 42, DesignSystem.SoftWhite);
            _toastText.rectTransform.offsetMin = new Vector2(32f, 6f);
            _toastText.rectTransform.offsetMax = new Vector2(-32f, -6f);
            UiFactory.FitText(_toastText, 26);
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
            _bannerUrgent = false;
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
            Haptics.Vibrate();
            _continueUsed = false;
            _lastZone = 0;
            _lastCombo = -1;
            _pushedPowerUp = null;
            _pushedChaser = null;
            _stumbleFlashUntil = 0f;
            if (_characterSelect != null && _characterSelect.DragRotate != null)
                _characterSelect.DragRotate.ResetRotation();
            UiCharacterInfo selected = SelectedCharacter();
            if (selected != null && selected.HasHeroId)
            {
                _lastGameplayHero = selected.Hero;
                PreviewHeroModel(selected.Hero);
                if (_game != null) _game.StartRun(selected.Hero);
                else ShowCountdown(() => ShowScreen(GameState.Playing));
            }
            else if (UiIntegration.Characters != null && _game != null)
            {
                // Santa (1.2.0) : modèle 3D branché via l'adaptateur.
                // StartRun() sans argument utilise le personnage sélectionné
                // (proxy legacy Niko) et CharacterManager conserve le
                // modèle Santa. Ne pas appeler PreviewHeroModel ici :
                // SelectHero(dernier héros) écraserait la sélection Santa.
                _lastGameplayHero = HeroId.Niko;
                _game.StartRun();
            }
            else
            {
                // Repli sans adaptateur personnages : dernier héros 3D.
                ShowToast(Localization.T("santa_model_soon"));
                SetPreviewModelVisible(true);
                PreviewHeroModel(_lastGameplayHero);
                if (_game != null) _game.StartRun(_lastGameplayHero);
                else ShowCountdown(() => ShowScreen(GameState.Playing));
            }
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

        private float AbilityCharge01()
        {
            if (_game != null && _game.Player != null)
                return Mathf.Clamp01(_game.Player.AbilityCharge);
            return 0f;
        }

        private bool AbilityReady()
        {
            if (_game != null && _game.Player != null)
                return _game.Player.IsAbilityReady;
            return AbilityCharge01() >= 0.999f;
        }

        private void NotifyGameOfMenuState(GameState state)
        {
            if (_game == null || _notifyingGame) return;
            if (_settingsFromPause && (state == GameState.Settings || state == GameState.Help))
                return;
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
        /// <summary>Les 4 héros HeroId sont jouables (Santa via provider, voir UiIntegration).</summary>
        public static bool IsHeroPlayable(HeroId heroId)
        {
            return true;
        }

        private int OwnedHeroCount()
        {
            int count = 0;
            foreach (UiCharacterInfo hero in UiIntegration.GetCharacters())
                if (hero.IsOwned) count++;
            return count;
        }

        private HeroId SelectedHeroId()
        {
            UiCharacterInfo selected = SelectedCharacter();
            if (selected != null && selected.HasHeroId) return selected.Hero;
            return _lastGameplayHero;
        }

        public void RefreshBalances()
        {
            string stars = FormatNumber(StarBalance());
            string gifts = FormatNumber(GiftBalance());
            string coins = FormatNumber(UiIntegration.Coins);
            foreach (Text text in _starBalanceTexts)
                if (text != null) text.text = stars;
            foreach (Text text in _giftBalanceTexts)
                if (text != null) text.text = gifts;
            foreach (Text text in _coinBalanceTexts)
                if (text != null) text.text = coins;
            if (_hudCoins != null) _hudCoins.text = coins;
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

        private void AddGifts(int delta)
        {
            if (delta == 0) return;
            object economy = ServiceObject("Economy");
            if (economy != null && delta > 0 && CallMethod(economy, "AddGifts", delta)) { PersistSave(); return; }
            if (economy != null && delta < 0 && CallMethod(economy, "SpendGifts", -delta)) { PersistSave(); return; }
            object data = SaveDataObject();
            int? current = GetIntMember(data, "Gifts");
            if (data != null && current.HasValue
                && SetMember(data, Mathf.Max(0, current.Value + delta), "Gifts"))
            {
                PersistSave();
                return;
            }
            PlayerPrefs.SetInt("pnd_gifts", Mathf.Max(0, PlayerPrefs.GetInt("pnd_gifts", 0) + delta));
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
            if (skin.HeroKey != null)
                return UiIntegration.IsStringItemOwned(skin.Id)
                    || PlayerPrefs.GetInt("pnd_skin_" + skin.Id, 0) == 1;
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

        private string EquippedSkinIdForKey(string heroKey)
        {
            string fallback = PlayerPrefs.GetString("pnd_equipped_" + heroKey, string.Empty);
            string fromSave = null;
            HeroId heroId;
            if (Enum.TryParse(heroKey, ignoreCase: true, out heroId))
            {
                object equipped = GetMember(SaveDataObject(), "EquippedSkins", "EquippedSkin");
                // Format réel : int[4], index = (int)HeroId, valeur = index de skin.
                var list = equipped as System.Collections.IList;
                if (list != null && (int)heroId < list.Count && list[(int)heroId] != null)
                {
                    int skinIndex;
                    if (int.TryParse(list[(int)heroId].ToString(), out skinIndex))
                        foreach (SkinDef candidate in Skins)
                            if (candidate.Key == heroKey && candidate.Index == skinIndex)
                                fromSave = candidate.Id;
                }
                if (fromSave == null)
                    fromSave = DictionaryLookup(equipped, heroId.ToString())
                        ?? DictionaryLookup(equipped, ((int)heroId).ToString());
            }
            string id = !string.IsNullOrEmpty(fromSave) ? fromSave : fallback;
            foreach (SkinDef skin in Skins)
                if (skin.Key == heroKey && skin.Id == id && IsSkinOwned(skin))
                    return id;
            foreach (SkinDef skin in Skins)
                if (skin.Key == heroKey && skin.Price == 0)
                    return skin.Id;
            return string.Empty;
        }

        private SkinDef EquippedSkinForKey(string heroKey)
        {
            string id = EquippedSkinIdForKey(heroKey);
            foreach (SkinDef skin in Skins)
                if (skin.Id == id) return skin;
            foreach (SkinDef skin in Skins)
                if (skin.Key == heroKey) return skin;
            return Skins[0];
        }

        private SkinDef EquippedSkin(HeroId heroId)
        {
            return EquippedSkinForKey(heroId.ToString().ToLowerInvariant());
        }

        private bool TryBuySkin(SkinDef skin)
        {
            if (skin.HeroKey == null)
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
            }
            // Repli / Santa : l'UI débite les étoiles elle-même.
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
            if (skin.HeroKey != null)
            {
                UiIntegration.MarkStringItemOwned(skin.Id);
                return;
            }
            object owned = GetMember(SaveDataObject(), "OwnedSkins", "UnlockedSkins");
            string key = (int)skin.Hero + ":" + skin.Index;
            if (owned != null && !CollectionContains(owned, key))
                CallMethod(owned, "Add", key);
        }

        private void EquipSkin(SkinDef skin)
        {
            PlayerPrefs.SetString("pnd_equipped_" + skin.Key, skin.Id);
            PlayerPrefs.Save();
            if (skin.HeroKey == null)
            {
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
                // Rafraîchit le modèle 3D avec la tenue équipée (aperçu boutique).
                PreviewHeroModel(skin.Hero);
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
