// =============================================================================
// FROST RUN — UIManager.cs  (agent UI/UX, refonte premium 2026-12-13)
// Construit TOUTE l'interface au runtime sous un Canvas uGUI (aucun prefab,
// aucun package externe). Référence portrait 1080x1920, safe areas, police
// Typographie premium V3.0 : Titan One (titres), Lilita One (boutons),
 // Baloo 2 ExtraBold/SemiBold (UI/texte) — voir UiFactory + docs/LICENSES.md.
// Le héros 3D est affiché par le bootstrap DERRIÈRE l'UI : menu et sélection
// laissent le centre transparent (présentation rotative tactile).
//
// V4 (agent 2) : navigation 8 sections, écrans Profil + Mon abonnement
// en superposition (état de l'écran dessous préservé, y compris fin de
// course), défilement fluide, retour fonctionnel partout, CONTINUER
// avec options monnaie/pub/Premium sans perdre la course en attente.
// ÉCRANS : Boot (logo), Accueil (logo glace/or + ruban rouge, neige, héros
// 3D, JOUER pulsant, monnaies pièces/cadeaux/étoiles, record, missions du
// jour, nav Personnages/Boutique/Missions/Stats + Réglages/Aide), Sélection
// 7 personnages (CharacterSelectionManager : panneaux diagonaux, rotation,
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
            public string Id; public HeroId Hero; public string HeroKey; public int Index;
            // Prix lu dans EconomyManager (source unique, grille 3.1) :
            // affiché == débité, y compris Santa (avant : copie divergente).
            public int Price => EconomyManager.GetSkinPrice(Key, Index);
            public string NameFr; public string NameEn;
            public string DescFr; public string DescEn;
            public Color Primary; public Color Secondary; public Color Accent;
            public string Key => HeroKey ?? Hero.ToString().ToLowerInvariant();
            public string Name => Localization.IsFrench ? NameFr : NameEn;
            public string Desc => Localization.IsFrench ? DescFr : DescEn;
        }

        private static readonly SkinDef[] Skins =
        {
            new SkinDef { Id = "niko_classic", Hero = HeroId.Niko, Index = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Manteau turquoise et écharpe rouge, sa tenue signature.", DescEn = "Teal coat and red scarf, his signature outfit.",
                Primary = DesignSystem.Hex(0x14919B), Secondary = DesignSystem.CoralRed, Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "niko_aurora", Hero = HeroId.Niko, Index = 1,
                NameFr = "Aurore boréale", NameEn = "Northern Lights",
                DescFr = "Des reflets polaires qui dansent dans la nuit.", DescEn = "Polar lights dancing through the night.",
                Primary = DesignSystem.Hex(0x0E7C86), Secondary = DesignSystem.Hex(0x37D995), Accent = DesignSystem.ElectricCyan },
            new SkinDef { Id = "niko_iceking", Hero = HeroId.Niko, Index = 2,
                NameFr = "Roi des glaces", NameEn = "Ice King",
                DescFr = "Cristal, or et majesté du Grand Nord.", DescEn = "Crystal, gold and far-north majesty.",
                Primary = DesignSystem.Hex(0xBFE9FF), Secondary = DesignSystem.Hex(0x2B6CB0), Accent = DesignSystem.PremiumGold },

            new SkinDef { Id = "zia_classic", Hero = HeroId.Zia, Index = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Violet électrique, attitude incluse.", DescEn = "Electric purple, attitude included.",
                Primary = DesignSystem.Hex(0x7C3AED), Secondary = DesignSystem.ElectricCyan, Accent = DesignSystem.Hex(0xFF4FD8) },
            new SkinDef { Id = "zia_neonpop", Hero = HeroId.Zia, Index = 1,
                NameFr = "Néon pop", NameEn = "Neon Pop",
                DescFr = "Rose fluo et cyan : impossible à rater.", DescEn = "Hot pink and cyan: impossible to miss.",
                Primary = DesignSystem.Hex(0xFF4FD8), Secondary = DesignSystem.Hex(0x2A1454), Accent = DesignSystem.ElectricCyan },
            new SkinDef { Id = "zia_cyberstar", Hero = HeroId.Zia, Index = 2,
                NameFr = "Cyber étoile", NameEn = "Cyber Star",
                DescFr = "Noir carbone, circuits lumineux, star de la métropole.", DescEn = "Carbon black, glowing circuits, city star.",
                Primary = DesignSystem.Hex(0x16162A), Secondary = DesignSystem.Hex(0xFF4FD8), Accent = DesignSystem.ElectricCyan },

            new SkinDef { Id = "kai_classic", Hero = HeroId.Kai, Index = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Vert jungle et cuir d'explorateur.", DescEn = "Jungle green and explorer leather.",
                Primary = DesignSystem.Hex(0x1F9D66), Secondary = DesignSystem.Hex(0x8B5E34), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "kai_spirit", Hero = HeroId.Kai, Index = 1,
                NameFr = "Esprit de la jungle", NameEn = "Jungle Spirit",
                DescFr = "Feuilles d'émeraude et lumière des lucioles.", DescEn = "Emerald leaves and firefly light.",
                Primary = DesignSystem.Hex(0x14532D), Secondary = DesignSystem.Hex(0xA3E635), Accent = DesignSystem.Hex(0xFDE68A) },
            new SkinDef { Id = "kai_goldenkeeper", Hero = HeroId.Kai, Index = 2,
                NameFr = "Gardien doré", NameEn = "Golden Keeper",
                DescFr = "L'or des trésors cachés, porté avec fierté.", DescEn = "Hidden-treasure gold, worn with pride.",
                Primary = DesignSystem.Hex(0x8B5E34), Secondary = DesignSystem.Hex(0x1F9D66), Accent = DesignSystem.PremiumGold },

            new SkinDef { Id = "amira_classic", Hero = HeroId.Amira, Index = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Orange solaire de championne.", DescEn = "A champion's solar orange.",
                Primary = DesignSystem.Hex(0xF97316), Secondary = DesignSystem.PremiumGold, Accent = DesignSystem.Hex(0x14B8A6) },
            new SkinDef { Id = "amira_sunset", Hero = HeroId.Amira, Index = 1,
                NameFr = "Soleil couchant", NameEn = "Sunset Runner",
                DescFr = "Les couleurs du désert à l'heure dorée.", DescEn = "Desert colors at golden hour.",
                Primary = DesignSystem.Hex(0xE11D63), Secondary = DesignSystem.Hex(0xF97316), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "amira_desertqueen", Hero = HeroId.Amira, Index = 2,
                NameFr = "Reine du désert", NameEn = "Desert Queen",
                DescFr = "Or, turquoise et sable blanc : la royauté des dunes.", DescEn = "Gold, turquoise and white sand: dune royalty.",
                Primary = DesignSystem.PremiumGold, Secondary = DesignSystem.Hex(0x14B8A6), Accent = DesignSystem.SoftWhite },

            // Santa : clé texte tant que HeroId ne le contient pas
            // (TODO-INTEGRATION personnages : HeroId.Santa + skins Economy).
            new SkinDef { Id = "santa_classic", HeroKey = "santa", Index = 0,
                NameFr = "Classique", NameEn = "Classic",
                DescFr = "Le manteau rouge légendaire et la grande barbe blanche.", DescEn = "The legendary red coat and big white beard.",
                Primary = DesignSystem.Hex(0xD62839), Secondary = DesignSystem.SoftWhite, Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "santa_aurora", HeroKey = "santa", Index = 1,
                NameFr = "Aurore polaire", NameEn = "Polar Aurora",
                DescFr = "Des reflets d'aurore boréale sur le manteau.", DescEn = "Northern-lights shimmer across the coat.",
                Primary = DesignSystem.Hex(0x0E7C86), Secondary = DesignSystem.SoftWhite, Accent = DesignSystem.ElectricCyan },
            new SkinDef { Id = "santa_golden", HeroKey = "santa", Index = 2,
                NameFr = "Père Noël doré", NameEn = "Golden Santa",
                DescFr = "Or, velours et majesté de la tournée.", DescEn = "Gold, velvet and gift-run majesty.",
                Primary = DesignSystem.PremiumGold, Secondary = DesignSystem.SoftWhite, Accent = DesignSystem.CoralRed },

            // Elaphe / Arsalan MYTHIQUES : clé texte (pas de HeroId),
            // grille mythique EconomyManager 800/2 000, achat refusé
            // sans abonnement actif (héros non jouable).
            new SkinDef { Id = "elaphe_classic", HeroKey = "elaphe", Index = 0,
                NameFr = "Classique ELARUSH", NameEn = "ELARUSH Classic",
                DescFr = "Hoodie cyan et rose du logo, tenue signature d'Elaphe.", DescEn = "Cyan and pink logo hoodie, Elaphe's signature outfit.",
                Primary = DesignSystem.Hex(0x12B5C9), Secondary = DesignSystem.Hex(0xF04E8C), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "elaphe_stardust", HeroKey = "elaphe", Index = 1,
                NameFr = "Poussière d'étoiles", NameEn = "Stardust",
                DescFr = "Rose étoilé et reflets dorés du dash.", DescEn = "Starry pink with golden dash sparkles.",
                Primary = DesignSystem.Hex(0xF04E8C), Secondary = DesignSystem.PremiumGold, Accent = DesignSystem.ElectricCyan },
            new SkinDef { Id = "elaphe_mythic", HeroKey = "elaphe", Index = 2,
                NameFr = "Étoile mythique", NameEn = "Mythic Star",
                DescFr = "Violet royal, or et cyan : la tenue MYTHIQUE d'Elaphe.", DescEn = "Royal purple, gold and cyan: Elaphe's MYTHIC outfit.",
                Primary = DesignSystem.Hex(0x7C5CD6), Secondary = DesignSystem.PremiumGold, Accent = DesignSystem.ElectricCyan },

            new SkinDef { Id = "arsalan_classic", HeroKey = "arsalan", Index = 0,
                NameFr = "Classique ELARUSH", NameEn = "ELARUSH Classic",
                DescFr = "Hoodie bleu et orange du logo, tenue signature d'Arsalan.", DescEn = "Blue and orange logo hoodie, Arsalan's signature outfit.",
                Primary = DesignSystem.Hex(0x1E9BD7), Secondary = DesignSystem.Hex(0xF97316), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "arsalan_comet", HeroKey = "arsalan", Index = 1,
                NameFr = "Traînée de comète", NameEn = "Comet Trail",
                DescFr = "Orange comète et bleu nuit du bouclier.", DescEn = "Comet orange and shield night-blue.",
                Primary = DesignSystem.Hex(0xF97316), Secondary = DesignSystem.Hex(0x1E9BD7), Accent = DesignSystem.PremiumGold },
            new SkinDef { Id = "arsalan_mythic", HeroKey = "arsalan", Index = 2,
                NameFr = "Comète mythique", NameEn = "Mythic Comet",
                DescFr = "Bleu royal, rose et cyan : la tenue MYTHIQUE d'Arsalan.", DescEn = "Royal blue, pink and cyan: Arsalan's MYTHIC outfit.",
                Primary = DesignSystem.Hex(0x1456A0), Secondary = DesignSystem.Hex(0xF04E8C), Accent = DesignSystem.ElectricCyan },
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
            new AccessoryDef { Id = "acc_glasses", NameKey = "acc_glasses", Glyph = "◉◉", Price = 250,
                Color = DesignSystem.ElectricCyan },
            new AccessoryDef { Id = "acc_scarf", NameKey = "acc_scarf", Glyph = "≋", Price = 400,
                Color = DesignSystem.SuccessGreen },
            new AccessoryDef { Id = "acc_helmet", NameKey = "acc_helmet", Glyph = "⬢", Price = 600,
                Color = DesignSystem.Hex(0xFF4FD8) },
            new AccessoryDef { Id = "acc_crown", NameKey = "acc_crown", Glyph = "♛", Price = 1200,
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
            // Lots x5 (grille 3.1), taux inchangés : 1 cadeau = 4 étoiles,
            // 1 étoile = 4 pièces. Le prix héros en cadeaux suit ce taux.
            new ExchangeDef { Id = "ex_gifts_stars", TitleKey = "currency_gifts_stars", Glyph = "★",
                Color = DesignSystem.PremiumGold, CostAmount = 50, CostCurrency = "gifts",
                GainAmount = 200, GainCurrency = "stars" },
            new ExchangeDef { Id = "ex_stars_coins", TitleKey = "currency_stars_coins", Glyph = "●",
                Color = DesignSystem.PremiumGold, CostAmount = 125, CostCurrency = "stars",
                GainAmount = 500, GainCurrency = "coins" },
            new ExchangeDef { Id = "ex_coins_gifts", TitleKey = "currency_coins_gifts", Glyph = "◆",
                Color = DesignSystem.CoralRed, CostAmount = 750, CostCurrency = "coins",
                GainAmount = 40, GainCurrency = "gifts" },
            new ExchangeDef { Id = "ex_stars_gifts", TitleKey = "currency_stars_gifts", Glyph = "◆",
                Color = DesignSystem.CoralRed, CostAmount = 300, CostCurrency = "stars",
                GainAmount = 60, GainCurrency = "gifts" },
        };

        // ------------------------------------------------------------------
        // Missions (rotation quotidienne + grands objectifs)
        // ------------------------------------------------------------------
        private enum MissionMetricKind { Gifts, Stars, Distance, Score, Runs, Combo }

        private class MissionDef
        {
            public string Id; public MissionMetricKind Kind; public int Target; public int Reward; public bool Daily;
            public string TitleKey
            {
                get
                {
                    switch (Kind)
                    {
                        case MissionMetricKind.Gifts: return "mission_gifts";
                        case MissionMetricKind.Stars: return "mission_stars";
                        case MissionMetricKind.Distance: return "mission_distance";
                        case MissionMetricKind.Score: return "mission_score";
                        case MissionMetricKind.Runs: return "mission_runs";
                        default: return "mission_combo";
                    }
                }
            }
        }

        private static List<MissionDef> DailyMissions()
        {
            var pool = new[]
            {
                new MissionDef { Id = "d_gifts", Kind = MissionMetricKind.Gifts, Target = 25, Reward = 90, Daily = true },
                new MissionDef { Id = "d_stars", Kind = MissionMetricKind.Stars, Target = 15, Reward = 90, Daily = true },
                new MissionDef { Id = "d_distance", Kind = MissionMetricKind.Distance, Target = 800, Reward = 120, Daily = true },
                new MissionDef { Id = "d_score", Kind = MissionMetricKind.Score, Target = 5000, Reward = 120, Daily = true },
                new MissionDef { Id = "d_runs", Kind = MissionMetricKind.Runs, Target = 3, Reward = 75, Daily = true },
                new MissionDef { Id = "d_combo", Kind = MissionMetricKind.Combo, Target = 5, Reward = 150, Daily = true },
            };
            int offset = DateTime.Now.DayOfYear % pool.Length;
            var result = new List<MissionDef>();
            for (int i = 0; i < 3; i++) result.Add(pool[(offset + i * 2) % pool.Length]);
            return result;
        }

        private static readonly MissionDef[] LongTermMissions =
        {
            new MissionDef { Id = "lt_gifts", Kind = MissionMetricKind.Gifts, Target = 500, Reward = 600 },
            new MissionDef { Id = "lt_distance", Kind = MissionMetricKind.Distance, Target = 3000, Reward = 750 },
            new MissionDef { Id = "lt_score", Kind = MissionMetricKind.Score, Target = 25000, Reward = 900 },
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
        private CanvasScaler _canvasScaler;

        // V4 : écrans superposés Profil / Mon abonnement. Ils ne changent
        // pas le GameState du GameManager : fermer revient exactement à
        // l'écran dessous (sélection héros/circuit, fin de course et
        // CONTINUER préservés). GameState n'a pas d'entrée Profil dans
        // Core (hors périmètre UI), d'où la superposition.
        private enum UiOverlay { None, Profile, Subscription }
        private UiOverlay _overlay = UiOverlay.None;
        private bool _subscriptionFromProfile;
        private RectTransform _profileScreen;
        private RectTransform _subscriptionScreen;
        private RectTransform _profileContent;
        private RectTransform _subscriptionContent;
        private ScrollRect _profileScroll;
        private ScrollRect _subscriptionScroll;
        private Text _homeProfileName;
        private RectTransform _homeProfileAvatarHost;
        // Fin de course en attente pendant un détour boutique/missions :
        // le retour ramène au game over (état GameManager restauré).
        private bool _gameOverReturnPending;
        private RectTransform _gameOverReturnPill;
        private Text _goSelectionLabel;

        /// <summary>Profil/Abonnement ouvert (badge TEST OWNER : position
        /// dédiée dans OwnerDashboard, sans recouvrir le contenu).</summary>
        public static bool IsOverlayOpen { get; private set; }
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
        private Text _homeHeroName, _homeTrackName, _homeBestScore, _homeClubLabel;
        private RectTransform _homeHeroAvatarHost;
        // Accueil responsive 3.1 : éléments repositionnés sur écran court
        // (1080x1920 / 720x1280) pour libérer la fenêtre du héros 3D.
        private RectTransform _homeLogo, _homeLogoGlow, _homeTaglineBg, _homeTagline;
        private RectTransform _homeLogoBackdrop, _homeTitleFallback;
        private float _lastLayoutWidth = -1f;
        private float _goTopMargin = 120f;
        // Anti double-clic / double-débit (4.0.1) : une confirmation
        // modale ne s'exécute qu'une fois, une reprise CONTINUER en
        // cours bloque toute seconde reprise, une mission réclamée
        // dans la session ne recrédite jamais.
        private bool _continueInFlight;
        private bool _subscriptionInFlight;
        private float _lastRestoreAt = -10f;
        private readonly HashSet<string> _claimedMissionKeys =
            new HashSet<string>();
        private RectTransform _homeBestPill, _homeHeroChip, _homeMissionsCard;
        private RectTransform _homePlayGlow, _homePlayButton, _homeClubPill;
        // Accueil : flèches gauche/droite autour du héros 3D (changement
        // direct parmi les héros jouables), zone tactile du personnage
        // (clic -> page Héros existante) et compteur position/total dans
        // la fiche héros. Repositionnés par ApplyResponsiveLayouts.
        private Button _homeHeroPrevButton, _homeHeroNextButton;
        private RectTransform _homeHeroTap;
        private Text _homeHeroCounter;
        private float _lastLayoutHeight = -1f;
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

        // Boutique à onglets : 0 Héros, 1 Tenues, 2 Bonus, 3 Monnaies, 4 Club Frost
        private RectTransform _shopContent;
        private readonly List<Button> _shopTabButtons = new List<Button>();
        private int _shopTab = 0;
        private string _shopHeroKey = "niko";
        // Sélection préservée solde insuffisant (V4) : article + exécuteur
        // en attente, rouvert pour confirmation quand le solde suffit.
        private string _pendingItemName;
        private int _pendingPriceStars;
        private Action _pendingBuy;
        private int _pendingReturnTab;
        private bool _pendingSubscribed;
        private bool _wardrobeFavoritesOnly;
        private int _missionFamily; // 0 quotidien … 4 succès, 5 paliers

        private RectTransform _missionsContent, _statsContent;
        private Button _missionsTabButton, _statsTabButton;
        private bool _statsTabActive;
        private Text _missionsResetLabel;
        private Text _missionsSummaryCompleted, _missionsSummaryProgress, _missionsSummaryLocked;

        // HUD
        private Text _hudScore, _hudDistance, _hudGifts, _hudStars, _hudCoins, _hudCombo;
        // Countdown super-pouvoirs (corrective DEV) : UNE ligne par pouvoir
        // actif simultanément (avion/véhicules compris), icône + nom +
        // jauge + secondes en gros (15, 14, … 1, puis 0 maintenu 0,65 s).
        // Géométrie réf. 1080 : pile x 360..904 (décalée à droite pour ne
        // jamais recouvrir la pastille réaction héros x 16..356 y 452..556),
        // 1re ligne y 336..412 sous le combo (bas 308), lignes de 76 + 8
        // d'écart ; bannière/événement repoussés sous la pile si besoin
        // (voir RefreshHudPowerUp). Ancrage haut : stable 540x960 ->
        // 1080x2400, safe area du _safeRoot comme le reste du HUD.
        private const float PowerRowTop = 336f;
        private const float PowerRowHeight = 76f;
        private const float PowerRowPitch = 84f;
        private const float PowerRowWidth = 544f;
        private const float PowerStackCenterX = 132f;
        private const int PowerRowMax = 10;
        private const float PowerZeroHoldSeconds = 0.65f;
        private const float BannerBaseCenterY = -672f;
        private class PowerCountdownRow
        {
            public RectTransform Root;
            public Image IconBg;
            public Text Glyph, Name, Time;
            public UiGauge Gauge;
            public string Key;
            public string LastName;
            public int LastSec = -1;
            public bool Urgent;
        }
        private RectTransform _hudPowerUpStack;
        private readonly List<PowerCountdownRow> _powerRows =
            new List<PowerCountdownRow>(PowerRowMax);
        private readonly Dictionary<string, UiPowerUpState> _powerStates =
            new Dictionary<string, UiPowerUpState>();
        private readonly Dictionary<string, float> _powerPeak =
            new Dictionary<string, float>();
        private readonly Dictionary<string, float> _powerZeroUntil =
            new Dictionary<string, float>();
        private readonly Dictionary<string, int> _powerPriority =
            new Dictionary<string, int>();
        private readonly HashSet<string> _powerSeen = new HashSet<string>();
        private readonly List<UiPowerUpState> _powerList =
            new List<UiPowerUpState>(PowerRowMax);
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
        // Caches HUD 5.0.1 : RefreshHud tourne chaque frame ; ne
        // reformater/réaffecter les textes que si la valeur affichée
        // change (même garde que le score). -1 = jamais affiché.
        private int _lastHudDistanceM = -1, _lastHudGifts = -1,
            _lastHudStars = -1, _lastHudCoins = -1,
            _lastHudChargePct = -1;
        private string _lastHudAbilityText, _lastHudChaserText;
        private bool _lastAbilityReady;
        private float _lastDistance;

        // Pause / game over
        private Text _pauseSummary;
        private Text _goCause, _goScore, _goRecord, _goDistance, _goGifts, _goStars;
        private UiCountUp _goScoreCountUp;
        private Text _goSignature;
        private RectTransform _goRecordBadge, _goMissionsHost;
        private RectTransform _goCard;
        private Button _continueButton;
        private Button _gameOverAdButton;
        private Button _privacyOptionsButton;
        private Button _goReplayButton, _goHomeButton;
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
        // Modale proposition/confirmation d'achat (3.1) : au-dessus de tout.
        private RectTransform _offerModal;
        private RectTransform _offerCard;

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
            // Héros sélectionné (7 personnages) : focus + proxy alignés.
            // Pas de re-sélection forcée ici : le provider personnages
            // n'est branché qu'après Initialize (GameBootstrap), la
            // source de vérité à cet instant est CharacterManager ;
            // la resynchronisation modèle complète a lieu à l'arrivée
            // sur l'accueil (ShowScreen Home -> RestoreSelectedModel),
            // y compris Santa/Elaphe/Arsalan.
            _characters = UiIntegration.GetCharacters();
            UiCharacterInfo selected = SelectedCharacter();
            _characterFocus = Mathf.Max(0, _characters.IndexOf(selected));
            if (selected != null)
            {
                _lastGameplayHero = selected.Hero;
                if (selected.HasHeroId)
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
            if (!_pendingSubscribed)
            {
                EconomyManager.Instance.OnPendingPurchaseAffordable +=
                    OnPendingAffordable;
                _pendingSubscribed = true;
            }
        }

        private void OnPendingAffordable(InsufficientFundsOffer offer)
        {
            // Sélection préservée devenue payable : retour sur l'article
            // pour CONFIRMATION explicite (aucun achat automatique).
            if (_pendingBuy == null || offer == null) return;
            string itemName = _pendingItemName;
            int price = _pendingPriceStars;
            Action buy = _pendingBuy;
            int returnTab = _pendingReturnTab;
            _pendingBuy = null;
            ShowShopTab(returnTab);
            ShowPurchaseConfirm(itemName,
                "★ " + FormatNumber(price),
                Localization.T("offer_balance_after",
                    "★ " + FormatNumber(StarBalance() - price)),
                () => EconomyManager.Instance.ConfirmPendingPurchase(
                    userConfirmed: true,
                    executor: () => { buy(); return true; }));
        }

        private void OnDestroy()
        {
            if (_languageSubscribed) Localization.Changed -= OnLanguageChanged;
            _languageSubscribed = false;
        }

        /// <summary>Match width/height selon l'aspect réel (rotation,
        /// pliable, multi-fenêtre) : voir EnsureBuilt.</summary>
        private void UpdateCanvasMatch()
        {
            if (_canvasScaler == null || Screen.height <= 0) return;
            float aspect = Screen.width / (float)Screen.height;
            float match = aspect > 1080f / 1920f ? 1f : 0f;
            if (Mathf.Abs(_canvasScaler.matchWidthOrHeight - match) > 0.01f)
                _canvasScaler.matchWidthOrHeight = match;
        }

        private void Update()
        {
            if (!_built) return;
            UpdateCanvasMatch();
            // Responsive 3.1 : réappliquer les layouts accueil/boutique/
            // game over quand la hauteur utile change (rotation, pliable,
            // safe area) — aucun recouvrement aux formats de référence.
            if (_safeRoot != null && (Mathf.Abs(_safeRoot.rect.height - _lastLayoutHeight) > 1f
                    || Mathf.Abs(_safeRoot.rect.width - _lastLayoutWidth) > 1f))
                ApplyResponsiveLayouts();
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
            // Modale d'achat ouverte : retour = fermer, jamais acheter.
            if (_offerModal != null && _offerModal.gameObject.activeSelf)
            {
                CloseOfferModal();
                PlaySfx("ui_back");
                return;
            }
            // Profil / Abonnement superposés : retour = fermer la
            // superposition, l'écran dessous est intact.
            if (_overlay != UiOverlay.None)
            {
                PlaySfx("ui_back");
                CloseOverlay();
                return;
            }
            switch (_current)
            {
                case GameState.Playing: PauseGame(); break;
                case GameState.Paused: ResumeGame(); break;
                case GameState.Settings:
                case GameState.Help: GoBack(); PlaySfx("ui_back"); break;
                case GameState.CharacterSelect:
                case GameState.CircuitSelect:
                case GameState.Shop:
                case GameState.Missions:
                    NavigateBackFromSection();
                    PlaySfx("ui_back");
                    break;
                case GameState.GameOver:
                    // Retour système en fin de course = accueil explicite
                    // (même effet que le bouton ACCUEIL, course abandonnée).
                    QuitToHome();
                    break;
            }
        }

        /// <summary>Retour d'une section menu : fin de course en attente
        /// si un détour (boutique/missions) l'a laissée ouverte, sinon
        /// accueil. Retour fonctionnel partout (V4).</summary>
        private void NavigateBackFromSection()
        {
            if (_gameOverReturnPending && _current != GameState.GameOver)
                ReturnToGameOver();
            else
                ShowScreen(GameState.Home);
        }

        /// <summary>Revient à l'écran de fin de course en restaurant
        /// l'état GameManager GameOver (indispensable : ContinueWithStars
        /// refuse si l'état est Shop/Missions). Score, distance,
        /// récompenses, héros et circuit sont ceux de la course.</summary>
        private void ReturnToGameOver()
        {
            _gameOverReturnPending = false;
            UpdateGameOverReturnPill();
            if (_game != null && _game.State != GameState.GameOver)
                _game.SetState(GameState.GameOver); // appelle ShowScreen
            else
                ShowScreen(GameState.GameOver);
        }

        private void UpdateGameOverReturnPill()
        {
            if (_gameOverReturnPill == null) return;
            bool show = _gameOverReturnPending
                && _overlay == UiOverlay.None
                && (_current == GameState.Shop
                    || _current == GameState.Missions
                    || _current == GameState.CircuitSelect);
            _gameOverReturnPill.gameObject.SetActive(show);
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
            if (target == GameState.GameOver)
            {
                ReturnToGameOver();
                return;
            }
            if (_gameOverReturnPending && _returnStack.Count == 0
                && target == GameState.Home
                && _current != GameState.Home)
            {
                // Réglages ouverts depuis la boutique pendant un détour
                // fin de course, pile épuisée : retour au game over.
                ReturnToGameOver();
                return;
            }
            ShowScreen(target);
        }

        /// <summary>Affiche un écran (fondu d'entrée, rafraîchissement des données).</summary>
        public void ShowScreen(GameState state)
        {
            EnsureBuilt();
            // Navigation réelle : la superposition Profil/Abonnement se
            // ferme (elle ne survit pas à un changement de section).
            if (state != _current && _overlay != UiOverlay.None)
                SetOverlay(UiOverlay.None);
            if (state == GameState.Playing || state == GameState.Countdown
                || state == GameState.Home)
                _gameOverReturnPending = false;
            // Détour depuis la fin de course (boutique, missions, circuits,
            // héros, réglages, aide) : la course reste en attente, le
            // retour ramène au game over avec sélection/état préservés.
            if (_current == GameState.GameOver && state != GameState.GameOver
                && state != GameState.Home && state != GameState.Playing
                && state != GameState.Countdown && state != GameState.Boot)
                _gameOverReturnPending = true;
            // Toute navigation ferme la modale d'offre/confirmation :
            // elle ne doit jamais survivre à un changement d'écran
            // (constaté en QA 3.1 : confirmation Continuer restée
            // ouverte sur la sélection héros puis en pleine course).
            if (state != _current) CloseOfferModal();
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
            if (state == GameState.GameOver || state == GameState.Playing
                || state == GameState.Home || state == GameState.Countdown)
                _continueInFlight = false;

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
            // Grille circuits (3.1) : le modèle héros ne doit pas rester
            // visible derrière les cartes ; restauré sur tout autre écran
            // (accueil/sélection/boutique/course le réaffichent).
            SetPreviewModelVisible(state != GameState.CircuitSelect);
            if (_circuitSelect != null)
                _circuitSelect.SetPreviewActive(
                    state == GameState.CircuitSelect);
            if (state != GameState.Shop) WardrobeCatalog.EndTryOn();
            // Scène de présentation 3D (arche/anneau/lumières portrait) :
            // sélection uniquement, jamais en course ni sur les autres menus.
            HeroStage.SetVisible(state == GameState.CharacterSelect);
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
                case GameState.Home:
                    // Arrivée accueil : le modèle 3D redevient le héros
                    // sélectionné (un aperçu de la page Héros/boutique,
                    // p. ex. Zia verrouillée, ne fuit jamais sur
                    // l'accueil) avant de rafraîchir nom/portrait/fiche.
                    RestoreSelectedModel();
                    RefreshHome();
                    break;
                case GameState.CharacterSelect:
                    _characters = UiIntegration.GetCharacters();
                    _characterFocus = Mathf.Max(0, _characters.IndexOf(SelectedCharacter()));
                    OnCharacterFocusChanged(_characterFocus);
                    break;
                case GameState.Shop:
                    if (_shopTab == 1) _shopHeroKey = SelectedCharacter().Id;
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
                case GameState.Settings:
                    // Réglages depuis la Pause : pas de barre de sections
                    // (elle permettrait de quitter la course sans abandon
                    // propre) ; retour = reprise de la pause.
                    RectTransform settingsScreen;
                    if (_screens.TryGetValue(GameState.Settings, out settingsScreen)
                        && settingsScreen != null)
                    {
                        Transform settingsNav = settingsScreen.Find("BottomNav");
                        if (settingsNav != null)
                            settingsNav.gameObject.SetActive(!_settingsFromPause);
                    }
                    // Options de confidentialité UMP (RGPD) : visibles
                    // uniquement si le statut UMP l'exige, réévalué à
                    // chaque ouverture (le consentement arrive après la
                    // construction de l'écran).
                    if (_privacyOptionsButton != null)
                        _privacyOptionsButton.gameObject.SetActive(
                            RewardedAdService.PrivacyOptionsRequired);
                    break;
            }
            RefreshBalances();

            CanvasGroup group;
            RectTransform screenRt;
            if (_screenGroups.TryGetValue(state, out group) && group != null && isActiveAndEnabled
                && _screens.TryGetValue(state, out screenRt) && screenRt != null)
                StartCoroutine(UiFactory.SlideIn(screenRt, group,
                    state == GameState.Home ? -70f : 70f, 0.30f));

            UpdateGameOverReturnPill();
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
        /// selon l'écran (jamais sur un bouton/texte ni sur le héros) :
        /// bas au-dessus de la nav en menu, bande de l'indice de rotation
        /// en sélection (sous les pieds, 3.1 : avant il barrait le corps
        /// du héros — capture Amira 3.0.0), haut libre en game over.
        /// </summary>
        public void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            EnsureBuilt();
            if (_toast == null) return;
            if (_overlay != UiOverlay.None)
                // Bande libre sous l'en-tête Profil/Abonnement (scroll
                // commence à -250, badge TEST OWNER à droite).
                UiFactory.SetRect(_toast, 0.5f, 1f, -60f, -180f, 760f, 64f);
            else if (_current == GameState.CharacterSelect)
            {
                // Bande de l'indice de rotation, indice masqué le temps
                // du toast (avant : toast posé SUR l'indice, 3.1).
                float hintY = _characterSelect != null
                    ? _characterSelect.HintCenterY : 734f;
                if (_characterSelect != null)
                    _characterSelect.SetHintVisible(false);
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, hintY, 780f, 56f);
            }
            else if (_current == GameState.CircuitSelect)
                // Bande libre entre navigation (<= 154) et bouton JOUER
                // circuits (>= 234) ; le badge MODE TEST est à 380..436,
                // la grille resserrée au-dessus : aucun recouvrement.
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, 194f, 780f, 64f);
            else if (_current == GameState.GameOver)
                // Bande libre AU-DESSUS de la carte (marge haute calculée
                // par le layout responsive) : avant, à -248 le toast
                // recouvrait le haut de la carte en écran court.
                UiFactory.SetRect(_toast, 0.5f, 1f, 0f,
                    -Mathf.Clamp(_goTopMargin * 0.5f, 40f, 110f), 760f, 64f);
            else if ((_current == GameState.Home && _safeRoot != null
                      && _safeRoot.rect.height < 2320f)
                     || _current == GameState.Help)
                // Accueil non long : la bande toast habituelle est prise
                // par le bouton JOUER resserré (bas à 161 en court, 247
                // en long) ; aide : la carte descend à 140 en court.
                // Le toast éphémère couvre le centre de la navigation
                // (non interactif, 2 s).
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, 82f, 760f, 64f);
            else if (_current == GameState.Playing || _current == GameState.Countdown)
                // Bande libre gauche : ne couvre jamais le bouton pouvoir (x>=786).
                UiFactory.SetRect(_toast, 0f, 0f, 196f, 298f, 360f, 72f);
            else
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, 198f, 760f, 64f);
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
        /// Appoint optionnel : le HUD lit déjà TOUS les pouvoirs actifs
        /// (PowerUpManager.GetActiveAt + timers PlayerController, avion
        /// compris) et affiche un countdown par pouvoir. Un état poussé
        /// ici (ou via UiIntegration.PowerUps) s'ajoute en ligne
        /// supplémentaire s'il ne duplique pas un pouvoir déjà affiché.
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
            _canvasScaler = scaler;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Match adaptatif (V4, petits écrans / pliables / tablettes) :
            // écran plus haut que 16:9 -> match WIDTH (0), la hauteur
            // canvas grandit (1920 -> 2400) ; écran plus large/court
            // que 16:9 -> match HEIGHT (1), la largeur canvas grandit.
            // Dans les deux cas le canvas fait AU MOINS 1080x1920
            // unités : aucun élément ancré haut/bas ne se recouvre sur
            // un petit écran, les marges absorbent l'excédent. Au seuil
            // 16:9 les deux modes donnent le même canvas (continu).
            scaler.matchWidthOrHeight = 0f;
            UpdateCanvasMatch();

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
            _profileScreen = null;
            _subscriptionScreen = null;
            _profileContent = null;
            _subscriptionContent = null;
            _profileScroll = null;
            _subscriptionScroll = null;
            _gameOverReturnPill = null;
            _overlay = UiOverlay.None;
            IsOverlayOpen = false;
            _pendingBanner = null; // textes dans l'ancienne langue
            _pendingPhrase = null;
            _bannerUrgent = false;
            _lastScore = -1;
            _lastCombo = -1;
            _lastHudDistanceM = -1; _lastHudGifts = -1;
            _lastHudStars = -1; _lastHudCoins = -1;
            _lastHudChargePct = -1;
            _lastHudAbilityText = null;
            ClearPowerCountdown();
            _lastHudChaserText = null;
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
            BuildProfileScreen();
            BuildSubscriptionScreen();
            BuildOverlays();
            // Layouts responsive une fois tous les écrans construits
            // (l'appel dans BuildHomeScreen ne couvre que l'accueil).
            _lastLayoutHeight = -1f;
            _lastLayoutWidth = -1f;
            ApplyResponsiveLayouts();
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
        /// <summary>Monnaies : pièces, cadeaux, étoiles (+ accès rapide
        /// profil et réglages à droite, V4 ; l'aide reste dans
        /// Réglages > Rejouer le tutoriel).</summary>
        private void AddBalances(RectTransform screen, bool withSettingsAndHelp)
        {
            // Rangée haute 4.0.1 : monnaies resserrées (220) pour
            // élargir la pastille profil et dégager le titre en dessous.
            // Zones x (canvas 1080) : monnaies 20..704, profil
            // 746..962, réglages 972..1060 — disjointes, marges >= 10.
            Text coins = UiFactory.CoinBalancePill(screen, "CoinsBalance",
                0f, 1f, 130f, -72f, 220f, 88f);
            _coinBalanceTexts.Add(coins);
            Text gifts = UiFactory.GiftBalancePill(screen, "GiftsBalance",
                0f, 1f, 362f, -72f, 220f, 88f);
            _giftBalanceTexts.Add(gifts);
            Text stars = UiFactory.BalancePill(screen, "StarsBalance", "★", DesignSystem.PremiumGold,
                0f, 1f, 594f, -72f, 220f, 88f);
            _starBalanceTexts.Add(stars);

            if (withSettingsAndHelp)
            {
                // Accès rapide profil : avatar + pseudo élargi
                // (x 746..962), disjoint monnaies (<= 704) / réglages.
                RectTransform profileChip = UiFactory.Rect(screen, "ProfileChip",
                    1f, 1f, -218f, -72f, 216f, 88f);
                UiFactory.OutlinePanel(profileChip, "ProfileChipBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                    DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f), 44, 4f);
                _homeProfileAvatarHost = UiFactory.Rect(profileChip, "AvatarHost",
                    0f, 0.5f, 42f, 0f, 68f, 68f);
                _homeProfileName = UiFactory.LabelAt(profileChip, "ProfileName",
                    PlayerName(), 30, DesignSystem.SoftWhite,
                    0f, 0.5f, 84f, 0f, 122f, 64f, TextAnchor.MiddleLeft);
                UiFactory.ApplyButtonFont(_homeProfileName);
                UiFactory.FitText(_homeProfileName, 16);
                UiFactory.AddShadow(_homeProfileName, 0f, -3f, 0.45f);
                UiFactory.TapArea(profileChip, () =>
                {
                    PlaySfx("ui_click");
                    ShowProfile();
                });
                UiFactory.IconButtonAt(screen, "SettingsButton", "⚙", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                    DesignSystem.SoftWhite, 1f, 1f, -64f, -72f, 88f, 50,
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

        /// <summary>
        /// Navigation principale 8 sections (V4) : Accueil, Héros,
        /// Circuits, Boutique, Missions, Stats, Profil, Réglages.
        /// Icônes uniformes (même taille/graisse), libellés courts
        /// auto-fit, badge missions réclamables. Présente sur accueil,
        /// circuits, boutique, missions/stats, profil, abonnement et
        /// réglages ; la sélection héros garde ses boutons d'action en
        /// bas (retour d'en-tête + retour système fonctionnels).
        /// </summary>
        private void AddBottomNav(RectTransform screen, string active)
        {
            RectTransform bar = UiFactory.Rect(screen, "BottomNav", 0.5f, 0f, 0f, 82f, 1000f, 144f);
            UiFactory.Panel(bar, "BarBg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f), 48);

            AddNavItem(bar, "NavHome", "⌂", Localization.T("nav_home"), -434f,
                active == "home", () => NavigateToSection(GameState.Home));
            AddNavItem(bar, "NavCharacters", "☺", Localization.T("nav_heroes"), -310f,
                active == "characters", () => NavigateToSection(GameState.CharacterSelect));
            AddNavItem(bar, "NavCircuits", "⚑", Localization.T("nav_circuits"), -186f,
                active == "circuits", () => NavigateToSection(GameState.CircuitSelect));
            AddNavItem(bar, "NavShop", "★", Localization.T("nav_shop"), -62f,
                active == "shop", () => NavigateToSection(GameState.Shop));
            RectTransform missionsItem = AddNavItem(bar, "NavMissions", "✓", Localization.T("nav_missions"), 62f,
                active == "missions",
                () => { _statsTabActive = false; NavigateToSection(GameState.Missions); });
            int claimable = ClaimableMissionCount();
            if (claimable > 0)
            {
                RectTransform badge = UiFactory.Badge(missionsItem, "ClaimableBadge",
                    claimable.ToString(), DesignSystem.CoralRed, DesignSystem.SoftWhite,
                    0.5f, 0.5f, 42f, 46f, 50f, 50f, 32);
                badge.gameObject.AddComponent<UiPulse>().Amplitude = 0.08f;
            }
            AddNavItem(bar, "NavStats", "▦", Localization.T("nav_stats"), 186f,
                active == "stats", () => { SetOverlay(UiOverlay.None); ShowStats(); });
            AddNavItem(bar, "NavProfile", "◉", Localization.T("nav_profile"), 310f,
                active == "profile", ShowProfile);
            AddNavItem(bar, "NavSettings", "⚙", Localization.T("nav_settings"), 434f,
                active == "settings", () =>
                {
                    SetOverlay(UiOverlay.None);
                    if (_current != GameState.Settings)
                        ShowScreen(GameState.Settings);
                });
        }

        /// <summary>Navigation par la barre des sections : ferme la
        /// superposition, et quitter explicitement vers l'accueil pendant
        /// un détour fin de course abandonne le CONTINUER en attente.</summary>
        private void NavigateToSection(GameState state)
        {
            SetOverlay(UiOverlay.None);
            if (state == GameState.Home) _gameOverReturnPending = false;
            // Quitter une course en pause (ou fin de course vers
            // l'accueil) par la navigation = abandon explicite propre
            // (reset joueur et aperçu piste). Fin de course vers une
            // autre section = détour préservé (pastille retour).
            if ((_current == GameState.Paused
                    || (_current == GameState.GameOver
                        && state == GameState.Home))
                && state != _current)
            {
                _gameOverReturnPending = false;
                if (_game != null) _game.QuitToHome();
                if (state != GameState.Home) ShowScreen(state);
                else ShowScreen(GameState.Home);
                return;
            }
            if (state != _current) ShowScreen(state);
            else UpdateGameOverReturnPill();
        }

        private RectTransform AddNavItem(RectTransform bar, string name, string glyph, string label, float posX, bool active, Action onClick)
        {
            RectTransform item = UiFactory.Rect(bar, name, 0.5f, 0.5f, posX, 0f, 124f, 134f);
            if (active)
                UiFactory.Panel(item, "ActiveBg", DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f), 36);
            Text icon = UiFactory.LabelAt(item, "Icon", glyph, 48,
                active ? DesignSystem.ElectricCyan : DesignSystem.MutedBlue, 0.5f, 0.5f, 0f, 30f, 110f, 62f);
            Text text = UiFactory.LabelAt(item, "Label", label, 25, // 8 onglets : libellés voisins se touchaient à 28
                active ? DesignSystem.SoftWhite : DesignSystem.MutedBlue, 0.5f, 0.5f, 0f, -36f, 122f, 46f);
            UiFactory.ApplyButtonFont(text);
            UiFactory.FitText(text, 17);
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
            RectTransform logo = UiFactory.LogoImage(screen, "BootLogo", 0.5f, 0.5f, 0f, 260f, 620f);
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
                UiFactory.RibbonBanner(screen, "BootRibbon", "ENDLESS RUNNER",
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
            // Présentation 3.1 : le héros 3D est derrière le Canvas, donc
            // aucun voile UI sur sa fenêtre (avant : rayons de soleil sur
            // le torse, dégradés 820/1080, neige/étincelles sur le visage,
            // vignette). Ambiance en coins uniquement, dégradés bornés
            // aux bandes logo (haut) et cartes/nav (bas).
            // Glows de coin resserrés (3.1, comme la sélection) : bord
            // intérieur à x ~80/1000, hors bras levés de Santa.
            UiFactory.Glow(screen, "HomeGlowTopLeft",
                new Color(1f, 0.62f, 0.28f, 0.13f), 0f, 1f, -150f, -110f, 460f, 460f);
            UiFactory.Glow(screen, "HomeGlowTopRight",
                new Color(0.15f, 0.75f, 1f, 0.12f), 1f, 1f, 150f, -110f, 460f, 460f);
            UiFactory.Glow(screen, "HomeGlowBottomLeft",
                new Color(0.15f, 0.75f, 1f, 0.09f), 0f, 0f, -150f, 30f, 460f, 460f);
            UiFactory.Glow(screen, "HomeGlowBottomRight",
                new Color(1f, 0.30f, 0.72f, 0.08f), 1f, 0f, 150f, 30f, 460f, 460f);
            // Voile haut prolongé sous tout le bloc titre (860) : la
            // barre/fil du décor Neon City ne coupe plus le titre RUN
            // (capture Redmi 4.0.0), le décor reste visible en dessous.
            UiFactory.TopGradient(screen, 860f, 0.66f);
            UiFactory.BottomGradient(screen, 700f, 0.82f);
            AddBalances(screen, withSettingsAndHelp: true);

            // Logo officiel ELARUSH (carte carrée duo Ela+garçon) — repli
            // titre texte si asset absent. Panneau verre gelé derrière
            // le titre : sépare ELARUSH
            // du décor 3D (barre Neon City) quel que soit le circuit.
            // Dimensionné/positionné par ApplyResponsiveLayouts, sous
            // la rangée profil/réglages et à gauche du badge Club.
            // ELARUSH 4.0.2 (agent 6 P1) : pas de panneau verre derrière
            // la carte blanche du logo (double cadre « autocollant » et
            // chevauchement du slogan) — logo seul + glow, marge slogan
            // >= 15 unités au point bas du flottement (amplitude 5).
            _homeLogoBackdrop = null;
            _homeLogoGlow = UiFactory.Glow(screen, "LogoGlow",
                new Color(0.35f, 0.80f, 1f, 0.28f),
                0.5f, 1f, 0f, -396f, 720f, 520f).rectTransform;
            RectTransform logo = UiFactory.LogoImage(screen, "HomeLogo", 0.5f, 1f, 0f, -396f, 520f);
            _homeLogo = logo;
            if (logo != null)
            {
                logo.gameObject.AddComponent<UiFloaty>().Amplitude = 5f;
            }
            else
            {
                // Repli titre texte dans le même conteneur responsive
                // que le logo (avant : FROST à -164 sous profil/Club).
                _homeTitleFallback = UiFactory.Rect(screen, "TitleFallback",
                    0.5f, 1f, 0f, -396f, 520f, 437f);
                Text titleTop = UiFactory.LabelAt(_homeTitleFallback, "TitleTop", Localization.T("game_title_top"),
                    140, DesignSystem.Hex(0xEAF7FF), 0.5f, 1f, 0f, -8f, 500f, 150f);
                UiFactory.ApplyDisplay(titleTop, new Color(0.42f, 0.78f, 1f, 1f),
                    DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 6f);
                UiFactory.FitText(titleTop, 70);
                Text titleBottom = UiFactory.LabelAt(_homeTitleFallback, "TitleBottom", Localization.T("game_title_bottom"),
                    150, DesignSystem.Hex(0xEAF7FF), 0.5f, 1f, 0f, -152f, 500f, 160f);
                UiFactory.ApplyDisplay(titleBottom, new Color(0.42f, 0.78f, 1f, 1f),
                    DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 6f);
                UiFactory.FitText(titleBottom, 70);
                UiFactory.RibbonBanner(_homeTitleFallback, "TitleRibbon", "ENDLESS RUNNER",
                    0.5f, 1f, 0f, -372f, 460f, 84f, 46);
            }
            // Accès Club Frost depuis l'accueil (même prix qu'en boutique).
            // 4.0.1 : badge sous réglages, à droite du panneau titre
            // (x >= 808 en long, titre <= 818 panneau / <= 800 logo,
            // badge y -144..-216 sous la rangée haute -28..-116).
            RectTransform clubPill = UiFactory.Rect(screen, "ClubPill", 1f, 1f, -148f, -180f, 260f, 80f);
            _homeClubPill = clubPill;
            UiFactory.OutlinePanel(clubPill, "ClubPillBg",
                DesignSystem.WithAlpha(DesignSystem.Hex(0x7C3AED), 0.92f),
                DesignSystem.PremiumGold, 40, 4f);
            _homeClubLabel = UiFactory.Label(clubPill, "ClubPillLabel",
                Localization.T("club_home_pill"), 38, DesignSystem.SoftWhite);
            UiFactory.ApplyButtonFont(_homeClubLabel);
            _homeClubLabel.rectTransform.offsetMin = new Vector2(16f, 4f);
            _homeClubLabel.rectTransform.offsetMax = new Vector2(-16f, -4f);
            UiFactory.FitText(_homeClubLabel, 24);
            UiFactory.AddShadow(_homeClubLabel, 0f, -3f, 0.45f);
            UiFactory.TapArea(clubPill, () =>
            {
                PlaySfx("ui_click");
                ShowSubscription();
            });

            RectTransform taglineBg = UiFactory.Rect(screen, "TaglineBg", 0.5f, 1f, 0f, -662f, 920f, 80f);
            _homeTaglineBg = taglineBg;
            UiFactory.OutlinePanel(taglineBg, "Bg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.65f), 36, 4f);
            Text tagline = UiFactory.LabelAt(screen, "Tagline", Localization.T("game_tagline"),
                46, DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -624f, 900f, 76f);
            UiFactory.ApplyButtonFont(tagline);
            _homeTagline = tagline.rectTransform;
            UiFactory.FitText(tagline, 28);
            UiFactory.AddShadow(tagline, 0f, -4f, 0.5f);

            // Chip héros / circuit sélectionnés (centre bas, sous le héros 3D)
            RectTransform chip = UiFactory.Rect(screen, "HeroChip", 0.5f, 0f, 0f, 784f, 860f, 140f);
            _homeHeroChip = chip;
            UiFactory.OutlinePanel(chip, "ChipBg", DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f), DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f), 64, 4f);
            _homeHeroAvatarHost = UiFactory.Rect(chip, "AvatarHost", 0f, 0.5f, 78f, 0f, 118f, 118f);
            // Textes bornés x 165..725 : jamais sous le chevron/compteur
            // (boîtes x 738..808), auto-fit avec plancher lisible.
            _homeHeroName = UiFactory.LabelAt(chip, "HeroName", string.Empty, 56, DesignSystem.SoftWhite,
                0f, 0.5f, 165f, 30f, 560f, 64f, TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(_homeHeroName);
            UiFactory.FitText(_homeHeroName, 32);
            UiFactory.AddShadow(_homeHeroName, 0f, -3f, 0.45f);
            _homeTrackName = UiFactory.LabelAt(chip, "TrackName", string.Empty, 36, DesignSystem.ElectricCyan,
                0f, 0.5f, 165f, -34f, 560f, 54f, TextAnchor.MiddleLeft);
            UiFactory.FitText(_homeTrackName, 26);
            UiFactory.LabelAt(chip, "Chevron", "›", 72, DesignSystem.PremiumGold,
                1f, 0.5f, -52f, 22f, 70f, 80f);
            // Position du héros affiché parmi les héros jouables
            // (flèches accueil) : sous le chevron, sans recouvrement.
            _homeHeroCounter = UiFactory.LabelAt(chip, "HeroCounter", string.Empty, 30,
                DesignSystem.MutedBlue, 1f, 0.5f, -52f, -44f, 70f, 40f);
            UiFactory.ApplyButtonFont(_homeHeroCounter);
            UiFactory.FitText(_homeHeroCounter, 24);
            // Fiche entière cliquable -> page Héros existante (avant :
            // moitié droite = circuits, un tap au centre de la fiche
            // ouvrait les circuits au lieu des héros ; les circuits
            // restent accessibles par la navigation ⚑).
            UiFactory.TapArea(chip, () => { PlaySfx("ui_click"); ShowScreen(GameState.CharacterSelect); });

            // Missions du jour (carte compacte)
            RectTransform missionsCard = UiFactory.Rect(screen, "DailyMissions", 0.5f, 0f, 0f, 558f, 940f, 300f);
            _homeMissionsCard = missionsCard;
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
            _homePlayGlow = playGlow;
            Image glowImage = UiFactory.Panel(playGlow, "GlowBg",
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.35f), 105);
            playGlow.gameObject.AddComponent<UiPulse>().Amplitude = 0.06f;
            UiGlowPulse glowPulse = playGlow.gameObject.AddComponent<UiGlowPulse>();
            glowPulse.Target = glowImage;
            // Pas de UiPulse sur le bouton : il écraserait l'échelle de
            // pression (UiButtonFx). Le halo doré pulse à la place.
            Button playButton = UiFactory.ButtonAt(screen, "PlayButton", "▶  " + Localization.T("play"),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 330f, 720f, 156f, 96, StartRun, radius: 78);
            _homePlayButton = playButton.GetComponent<RectTransform>();

            // Record en pastille sous le slogan (libère la bande basse :
            // nav 10..154, toast 162..234, JOUER 258..402, missions 408..708).
            RectTransform bestPill = UiFactory.Rect(screen, "BestScorePill", 0.5f, 1f, 0f, -772f, 540f, 72f);
            _homeBestPill = bestPill;
            UiFactory.OutlinePanel(bestPill, "PillBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f),
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.65f), 36, 4f);
            _homeBestScore = UiFactory.Label(bestPill, "BestScore", string.Empty, 40, DesignSystem.SoftWhite);
            _homeBestScore.rectTransform.offsetMin = new Vector2(24f, 4f);
            _homeBestScore.rectTransform.offsetMax = new Vector2(-24f, -4f);
            UiFactory.FitText(_homeBestScore, 28);
            UiFactory.AddShadow(_homeBestScore, 0f, -3f, 0.45f);

            // Personnage cliquable + flèches de changement direct.
            // Fenêtre héros libre entre record (bas à 1606 en long,
            // 1212 en court, depuis le bas) et fiche héros (haut à
            // ~834 en long, ~684 en court) : zone tactile centrale
            // 640 de large (x 220..860), flèches Ø144 aux bords
            // (x 20..164 et 916..1060) — aucun recouvrement entre
            // zone, flèches, record et fiche, aux deux formats
            // (positions/hauteur ajustées par ApplyResponsiveLayouts).
            // Clic personnage -> page Héros existante réutilisée,
            // aucune deuxième interface de sélection.
            _homeHeroTap = UiFactory.Rect(screen, "HomeHeroTap",
                0.5f, 0f, 0f, 1220f, 640f, 700f);
            UiFactory.TapArea(_homeHeroTap, () =>
            {
                PlaySfx("ui_click");
                ShowScreen(GameState.CharacterSelect);
            });
            _homeHeroPrevButton = UiFactory.IconButtonAt(screen, "HomeHeroPrev", "‹",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                DesignSystem.PremiumGold, 0.5f, 0f, -448f, 1220f, 144f, 84,
                () => CycleHomeHero(-1));
            _homeHeroNextButton = UiFactory.IconButtonAt(screen, "HomeHeroNext", "›",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                DesignSystem.PremiumGold, 0.5f, 0f, 448f, 1220f, 144f, 84,
                () => CycleHomeHero(1));

            AddBottomNav(screen, "home");
            // Pas de vignette plein écran : elle assombrissait le héros.
            ApplyResponsiveLayouts();
        }

        private void RefreshHome()
        {
            // Roster frais à chaque affichage : possession/abonnement
            // (MYTHIQUES), nom, portrait, compteur et flèches décrivent
            // toujours le même héros, jamais un état périmé.
            _characters = UiIntegration.GetCharacters();
            UiCharacterInfo hero = SelectedCharacter();
            if (hero == null) return;

            if (_homeHeroName != null) _homeHeroName.text = hero.DisplayName + " · " + hero.Archetype;
            if (_homeTrackName != null)
            {
                // Circuit de la prochaine course (sélection circuits,
                // relu à chaque rafraîchissement : jamais périmé après
                // un changement de héros ou de circuit) + pouvoir du
                // héros affiché : les deux infos changent ensemble,
                // immédiatement, avec le personnage.
                CircuitDefinition circuit = CircuitCatalog.Get(CircuitCatalog.SelectedTrack);
                _homeTrackName.text = circuit.Glyph + " "
                    + (Localization.IsFrench ? circuit.NameFr : circuit.NameEn)
                    + "  ·  " + hero.PowerGlyph + " " + hero.PowerName;
            }
            // Compteur + état des flèches : position parmi les héros
            // jouables (possédés ; MYTHIQUES seulement si abonnement
            // actif). Un seul héros jouable = flèches désactivées
            // (rien à changer ; déblocage via la page Héros).
            {
                int ownedCount = 0;
                int ownedIndex = -1;
                for (int i = 0; i < _characters.Count; i++)
                {
                    if (_characters[i] == null || !_characters[i].IsOwned) continue;
                    if (_characters[i].Id == hero.Id) ownedIndex = ownedCount;
                    ownedCount++;
                }
                if (_homeHeroCounter != null)
                    _homeHeroCounter.text = ownedCount > 0
                        ? (ownedIndex >= 0 ? (ownedIndex + 1).ToString() : "—")
                            + "/" + ownedCount
                        : string.Empty;
                bool canCycle = ownedCount > 1;
                if (_homeHeroPrevButton != null)
                    _homeHeroPrevButton.interactable = canCycle;
                if (_homeHeroNextButton != null)
                    _homeHeroNextButton.interactable = canCycle;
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
            if (_homeClubLabel != null)
                _homeClubLabel.text = PremiumAccess.IsPremium
                    ? PlanBadgeText() + (Localization.IsFrench
                        ? " · TEST ACTIF" : " · TEST ACTIVE")
                    : Localization.T("club_home_pill");
            if (_homeProfileName != null)
                _homeProfileName.text = PlayerName();
            if (_homeProfileAvatarHost != null)
            {
                ClearChildren(_homeProfileAvatarHost);
                UiCharacterInfo avatar = AvatarCharacter();
                if (avatar != null)
                    UiFactory.HeroPortrait(_homeProfileAvatarHost, "Avatar",
                        avatar.Id, avatar.PrimaryColor, avatar.SecondaryColor,
                        avatar.AccentColor, 0.5f, 0.5f, 0f, 0f, 68f,
                        santaBeard: avatar.Id == UiIntegration.SantaId,
                        skinIndex: HeroPortraitProvider.EquippedSkinIndex(avatar.Id));
            }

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

        /// <summary>
        /// Flèches accueil : changement direct du héros, en boucle,
        /// parmi les héros JOUABLES uniquement (possédés ; Elaphe/
        /// Arsalan MYTHIQUES seulement avec abonnement actif, relu à
        /// l'instant du tap). Le héros affiché est donc toujours le
        /// héros sélectionné que JOUER lance ; les héros verrouillés
        /// se débloquent sur la page Héros existante (clic personnage
        /// ou fiche), pas dans une deuxième interface d'accueil.
        /// SelectCharacter persiste + aligne le modèle 3D, RefreshHome
        /// aligne nom/portrait/circuit/pouvoir/compteur : tout change
        /// dans le même tap, sans écran intermédiaire.
        /// </summary>
        private void CycleHomeHero(int direction)
        {
            _characters = UiIntegration.GetCharacters();
            var owned = new List<UiCharacterInfo>();
            foreach (UiCharacterInfo info in _characters)
                if (info != null && info.IsOwned) owned.Add(info);
            if (owned.Count == 0) return;

            UiCharacterInfo current = SelectedCharacter();
            int index = owned.FindIndex(
                info => current != null && info.Id == current.Id);
            // Sélection actuelle non jouable (abonnement MYTHIQUE
            // expiré) : la flèche ramène au premier/dernier jouable.
            int nextIndex = index < 0
                ? (direction > 0 ? 0 : owned.Count - 1)
                : (index + direction + owned.Count) % owned.Count;
            UiCharacterInfo next = owned[nextIndex];
            if (current != null && next.Id == current.Id)
            {
                RefreshHome();
                return;
            }
            // SelectCharacter relit le droit (FreshHero) : un MYTHIQUE
            // reverrouillé entre l'affichage et le tap n'est jamais
            // sélectionné, l'écran abonnement existant s'ouvre.
            if (!SelectCharacter(next, celebrate: false))
            {
                RefreshHome();
                return;
            }
            PlaySfx("ui_click");
            Haptics.Vibrate();
            // Focus page Héros aligné : un clic personnage/fiche juste
            // après ouvre la sélection sur le héros affiché.
            _characters = UiIntegration.GetCharacters();
            _characterFocus = Mathf.Max(0, _characters.FindIndex(
                info => info != null && info.Id == next.Id));
            RefreshHome();
        }

        // ==================================================================
        // Layouts responsive 3.1 (accueil / boutique / game over)
        // Canvas match-width : la hauteur utile vaut 1920 en 1080x1920 et
        // 720x1280, 2400 en 1080x2400. Les écrans sont dessinés pour
        // 2400 ; sur écran court on resserre les blocs haut/bas pour
        // qu'aucun élément ne recouvre le héros ni un autre élément
        // (avant : record sur le visage et chip sur le torse à l'accueil
        // 1080x1920, Continuer dans les missions au game over, cartes
        // accessoires sous le toast en boutique). t = 0 (long) -> 1 (court).
        // ==================================================================
        private void ApplyResponsiveLayouts()
        {
            if (_safeRoot == null) return;
            float height = _safeRoot.rect.height;
            float width = _safeRoot.rect.width;
            if (height < 100f || width < 100f) return;
            _lastLayoutHeight = height;
            _lastLayoutWidth = width;
            // t aligné sur l'aspect caméra (GameBootstrap.MenuFraming
            // interpole entre aspect 1,78 et 2,22, soit hauteur canvas
            // 1920..2400 en match-width) : l'ancien t saturé dès 2250
            // laissait le chip trop haut aux formats intermédiaires
            // (marge pieds 22 à 2220, revue P0-2).
            float t = Mathf.Clamp01((2400f - height) / 480f);

            // --- Accueil 4.0.1 : bloc titre ENTIÈREMENT sous la rangée
            // haute (monnaies/profil/réglages, bas à -116) et à gauche
            // du badge Club, à tous les formats. Avant (Redmi) : logo
            // 580 centré -370 => haut à -126, x 250..830 : recouvrait
            // profil (746..962) et touchait Club (dès 830).
            // Long 2400 : logo 520x437 centré -396 (haut -178, bas
            // -614, x 280..800), panneau titre x 262..818, Club
            // x 818..1046 y -144..-216, slogan haut -630, record -758.
            // Court 1920 : logo 410x345 centré -356 (haut -184, bas
            // -528, x 335..745), Club x 844..1052, slogan haut -542.
            // ELARUSH 4.0.2 : logo carré, largeur réduite pour garder la
            // même hauteur de bloc que l'ancien logo 520x437/410x345.
            float logoWidth = Mathf.Lerp(460f, 360f, t);
            float logoHeight = logoWidth;
            Vector2 logoPos = new Vector2(0f, Mathf.Lerp(-380f, -342f, t));
            if (_homeLogo != null)
            {
                _homeLogo.sizeDelta = new Vector2(logoWidth, logoHeight);
                _homeLogo.anchoredPosition = logoPos;
                UiFloaty floaty = _homeLogo.GetComponent<UiFloaty>();
                if (floaty != null) floaty.SetBasePosition(logoPos);
            }
            if (_homeTitleFallback != null)
            {
                _homeTitleFallback.anchoredPosition = logoPos;
                SetResponsiveScale(_homeTitleFallback, logoWidth / 520f);
            }
            if (_homeLogoBackdrop != null)
            {
                _homeLogoBackdrop.sizeDelta =
                    new Vector2(logoWidth + 36f, logoHeight + 36f);
                _homeLogoBackdrop.anchoredPosition = logoPos;
            }
            if (_homeLogoGlow != null)
            {
                _homeLogoGlow.sizeDelta = new Vector2(
                    Mathf.Lerp(720f, 580f, t), Mathf.Lerp(520f, 420f, t));
                _homeLogoGlow.anchoredPosition = logoPos;
            }
            if (_homeClubPill != null)
            {
                _homeClubPill.anchoredPosition = new Vector2(
                    Mathf.Lerp(-148f, -132f, t), -180f);
                SetResponsiveScale(_homeClubPill, Mathf.Lerp(0.88f, 0.80f, t));
            }
            SetRectY(_homeTaglineBg, Mathf.Lerp(-670f, -582f, t));
            SetRectY(_homeTagline, Mathf.Lerp(-630f, -542f, t));
            SetRectY(_homeBestPill, Mathf.Lerp(-758f, -672f, t));
            SetRectY(_homeHeroChip, Mathf.Lerp(770f, 622f, t));
            SetResponsiveScale(_homeHeroChip, Mathf.Lerp(0.92f, 0.88f, t));
            SetRectY(_homeMissionsCard, Mathf.Lerp(550f, 430f, t));
            SetResponsiveScale(_homeMissionsCard, Mathf.Lerp(0.92f, 0.80f, t));
            SetRectY(_homePlayGlow, Mathf.Lerp(322f, 230f, t));
            SetResponsiveScale(_homePlayGlow, Mathf.Lerp(0.96f, 0.88f, t));
            SetRectY(_homePlayButton, Mathf.Lerp(322f, 230f, t));
            SetResponsiveScale(_homePlayButton, Mathf.Lerp(0.96f, 0.88f, t));
            // Flèches + zone personnage : centrées dans la fenêtre
            // héros libre (record -> fiche), jamais sur le record, la
            // fiche, les missions ou JOUER. Long : centre 1220,
            // zone 870..1570 (fiche haut ~834, record bas 1606).
            // Court : centre 948, zone 728..1168 (fiche haut ~684,
            // record bas 1212). Flèches Ø144 : 1148..1292 en long,
            // 876..1020 en court, x 20..164 / 916..1060.
            float heroWindowY = Mathf.Lerp(1220f, 948f, t);
            if (_homeHeroTap != null)
            {
                SetRectY(_homeHeroTap, heroWindowY);
                _homeHeroTap.sizeDelta = new Vector2(
                    640f, Mathf.Lerp(700f, 440f, t));
            }
            // Flèches décalées de 90 sous le centre héros : la flèche
            // droite passait sous le bouton JOUR (capture QA 720x1280).
            if (_homeHeroPrevButton != null)
                SetRectY(_homeHeroPrevButton.GetComponent<RectTransform>(),
                    heroWindowY - 90f);
            if (_homeHeroNextButton != null)
                SetRectY(_homeHeroNextButton.GetComponent<RectTransform>(),
                    heroWindowY - 90f);

            // --- Sélections héros / circuits : piles resserrées en
            // écran court (fenêtre héros et badge MODE TEST libérés).
            if (_characterSelect != null) _characterSelect.ApplyResponsive(t);
            if (_circuitSelect != null) _circuitSelect.ApplyResponsive(t);

            // --- Boutique : contenu resserré sur écran court (cartes
            // accessoires au-dessus du toast, chips sous les onglets).
            if (_shopContent != null)
            {
                // Bannière abonnements + onglets occupent le haut :
                // contenu décalé/resserré, jamais sous la navigation.
                _shopContent.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, t);
                SetRectY(_shopContent, Mathf.Lerp(-120f, -150f, t));
            }

            // --- Game over 4.0.1 : pile complète calculée depuis la
            // hauteur SAFE réelle, centrée verticalement. Avant :
            // carte 1500 (contenu ~1224, ~280 de vide en bas), écarts
            // de 8-28 entre carte/CONTINUER/pub et REJOUER/ACCUEIL
            // collés au bas (capture Redmi).
            // Pile : carte 900x1296 (échelle 1,00 court -> 1,12 long,
            // bornée par hauteur ET largeur safe) + 24 + CONTINUER
            // 148 (2 lignes) + 18 + pub 96 + 18 + REJOUER/ACCUEIL 132.
            // Marges haut/bas égales : 94 en 1920, ~256 en 2400,
            // >= 24 même si la safe area est très réduite (la carte
            // rétrécit alors au lieu de recouvrir les boutons).
            {
                float desiredScale = 1f + 0.12f * Mathf.Clamp01((height - 1920f) / 480f);
                float fitScale = Mathf.Min((height - 436f - 48f) / 1296f,
                    (width - 48f) / 900f);
                float cardScale = Mathf.Clamp(Mathf.Min(desiredScale, fitScale), 0.72f, 1.12f);
                float cardHeight = 1296f * cardScale;
                float stackHeight = cardHeight + 436f;
                float margin = Mathf.Max(24f, (height - stackHeight) * 0.5f);
                _goTopMargin = margin;
                float replayY = margin + 66f;
                float adY = margin + 132f + 18f + 48f;
                float continueY = margin + 132f + 18f + 96f + 18f + 74f;
                float cardY = margin + 436f + cardHeight * 0.5f;
                if (_goCard != null)
                {
                    _goCard.anchorMin = _goCard.anchorMax = new Vector2(0.5f, 0f);
                    _goCard.pivot = new Vector2(0.5f, 0.5f);
                    _goCard.sizeDelta = new Vector2(900f, 1296f);
                    _goCard.anchoredPosition = new Vector2(0f, cardY);
                    _goCard.localScale = Vector3.one * cardScale;
                }
                float wideButton = Mathf.Min(880f, width - 140f);
                SetButtonRect(_continueButton, 0f, continueY, wideButton, 148f);
                SetButtonRect(_gameOverAdButton, 0f, adY, wideButton, 96f);
                float halfButton = Mathf.Min(460f, (width - 160f) * 0.5f);
                float halfX = halfButton * 0.5f + 12f;
                SetButtonRect(_goReplayButton, -halfX, replayY, halfButton, 132f);
                SetButtonRect(_goHomeButton, halfX, replayY, halfButton, 132f);
            }
        }

        private static void SetRectY(RectTransform rt, float y)
        {
            if (rt == null) return;
            Vector2 pos = rt.anchoredPosition;
            pos.y = y;
            rt.anchoredPosition = pos;
        }

        private static void SetButtonRect(Button button, float x, float y, float width, float height)
        {
            if (button == null) return;
            RectTransform rt = button.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        /// <summary>Échelle responsive + échelles de repos des animations
        /// attachées (pression/pulsation), sinon elles reviennent à 1.</summary>
        private static void SetResponsiveScale(RectTransform rt, float scale)
        {
            if (rt == null) return;
            Vector3 value = Vector3.one * scale;
            rt.localScale = value;
            UiButtonFx fx = rt.GetComponent<UiButtonFx>();
            if (fx != null) fx.SetBaseScale(value);
            UiPulse pulse = rt.GetComponent<UiPulse>();
            if (pulse != null) pulse.SetBaseScale(value);
        }

        // ==================================================================
        // Écran : sélection des 7 personnages (héros 3D rotatif au centre)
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
            AddHeader(screen, "choose_your_hero", NavigateBackFromSection);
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
                OnSubscriptionRequested = _ => ShowSubscription(),
                PlaySfx = PlaySfx,
                ShowToast = ShowToast,
            };
            _circuitSelect.Build(screen);
            AddHeader(screen, "choose_your_circuit", NavigateBackFromSection);
            AddBottomNav(screen, "circuits");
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

        /// <summary>État frais d'un héros (droit d'abonnement relu à
        /// l'instant du tap : une expiration entre l'affichage et le
        /// tap ne doit ni sélectionner ni lancer un MYTHIQUE).</summary>
        private UiCharacterInfo FreshHero(UiCharacterInfo hero)
        {
            if (hero == null) return null;
            _characters = UiIntegration.GetCharacters();
            UiCharacterInfo fresh = UiIntegration.FindCharacter(
                _characters, hero.Id);
            return fresh != null && fresh.Id == hero.Id ? fresh : hero;
        }

        private static bool HeroRequiresSubscription(UiCharacterInfo hero)
        {
            return UiIntegration.RequiresSubscription(hero);
        }

        /// <summary>
        /// Écran droits insuffisants MYTHIQUE : Elaphe/Arsalan ne
        /// s'achètent pas en étoiles/cadeaux. Les 3 offres sont
        /// proposées aux prix catalogue inchangés ; le tap mène à
        /// l'écran abonnement existant où l'activation exige la
        /// confirmation explicite (jeton à usage unique, simulation
        /// TEST étiquetée, aucun débit sur simple tap ici).
        /// </summary>
        private void ShowSubscriptionRequired(UiCharacterInfo hero)
        {
            bool fr = Localization.IsFrench;
            PlaySfx("error");
            Haptics.Thud();
            var options = new List<OfferOption>();
            SubscriptionPlanId[] planIds =
            {
                SubscriptionPlanId.PremiumMonthly,
                SubscriptionPlanId.SeasonPass,
                SubscriptionPlanId.PremiumLifetime,
            };
            Color[] colors =
            {
                DesignSystem.Hex(0x7C3AED), DesignSystem.Hex(0xB45309),
                DesignSystem.PremiumGold,
            };
            for (int i = 0; i < planIds.Length; i++)
            {
                SubscriptionPlan plan = SubscriptionCatalog.Get(planIds[i]);
                if (plan == null) continue;
                string label = (fr ? plan.DisplayNameFr : plan.DisplayNameEn)
                    + " · " + (fr ? plan.PriceLabelFr : plan.PriceLabelEn);
                string sub = (fr ? plan.DurationLabelFr : plan.DurationLabelEn)
                    + " · " + (fr
                        ? "débloque Elaphe + Arsalan"
                        : "unlocks Elaphe + Arsalan");
                SubscriptionPlan capturedPlan = plan;
                options.Add(Option(label, sub, colors[i],
                    () => RequestSubscription(capturedPlan, withTrial: false)));
                if (planIds[i] != SubscriptionPlanId.PremiumLifetime)
                    options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            }
            options.Add(Option(Localization.T("offer_cancel"), null,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f), null));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            string body = fr
                ? hero.DisplayName + " est un héros MYTHIQUE ELARUSH (valeur catalogue ★ "
                    + FormatNumber(hero.PriceStars) + ", la plus élevée du jeu).\n"
                    + "Il n'est pas achetable en étoiles ni en cadeaux : un abonnement actif est requis.\n"
                    + "À l'expiration du Club ou du Season Pass, Elaphe et Arsalan se reverrouillent ; le Lifetime les garde pour toujours.\n"
                    + "Aucun achat sans confirmation explicite."
                : hero.DisplayName + " is an ELARUSH MYTHIC hero (catalogue value ★ "
                    + FormatNumber(hero.PriceStars) + ", the highest in the game).\n"
                    + "It cannot be bought with stars or gifts: an active subscription is required.\n"
                    + "When Club or Season Pass expires, Elaphe and Arsalan relock; Lifetime keeps them forever.\n"
                    + "No purchase without explicit confirmation.";
            ShowOfferModal(
                fr ? "♛ ABONNEMENT REQUIS" : "♛ SUBSCRIPTION REQUIRED",
                body, -1f, null, options,
                Localization.T("offer_test_note"));
        }

        private void OnCharacterActionPressed()
        {
            UiCharacterInfo hero = FreshHero(FocusedCharacter());
            if (!hero.IsOwned)
            {
                if (HeroRequiresSubscription(hero))
                {
                    if (_characterSelect != null) _characterSelect.ShakeAction();
                    ShowSubscriptionRequired(hero);
                    RefreshCharacterSelect();
                    return;
                }
                if (_characterSelect != null && StarBalance() < hero.PriceStars)
                    _characterSelect.ShakeAction();
                RequestHeroPurchase(hero);
                return;
            }
            if (!SelectCharacter(hero, celebrate: true))
            {
                RefreshCharacterSelect();
                return;
            }
            PlaySfx("equip");
            ShowToast(Localization.T("toast_hero_chosen", hero.DisplayName));
            RefreshCharacterSelect();
            RefreshHome();
        }

        private void OnCharacterPlayPressed()
        {
            UiCharacterInfo hero = FreshHero(FocusedCharacter());
            if (!hero.IsOwned)
            {
                if (_characterSelect != null) _characterSelect.ShakePlay();
                // Héros verrouillé : proposition commerciale claire, pas un refus sec.
                if (HeroRequiresSubscription(hero))
                    ShowSubscriptionRequired(hero);
                else
                    RequestHeroPurchase(hero);
                RefreshCharacterSelect();
                return;
            }
            if (!SelectCharacter(hero, celebrate: false))
            {
                RefreshCharacterSelect();
                return;
            }
            StartRun();
        }

        /// <summary>
        /// Déblocage fonctionnel : provider personnages si branché, sinon
        /// débit d'étoiles via EconomyManager réel + possession persistée.
        /// </summary>
        private bool TryUnlockCharacter(UiCharacterInfo hero, bool withGifts = false)
        {
            // MYTHIQUE : aucun débit étoiles/cadeaux, aucun repli
            // PlayerPrefs. Seul un droit d'abonnement actif débloque.
            if (HeroRequiresSubscription(hero)) return false;
            if (UiIntegration.Characters != null)
            {
                try
                {
                    CharacterRosterAdapter adapter = UiIntegration.Characters as CharacterRosterAdapter;
                    if (withGifts && adapter != null) return adapter.TryUnlockWithGifts(hero.Id);
                    if (withGifts) return false;
                    return UiIntegration.Characters.TryUnlock(hero.Id);
                }
                catch { return false; }
            }
            int price = withGifts ? hero.PriceGifts : hero.PriceStars;
            if (price > 0)
            {
                if (withGifts)
                {
                    if (GiftBalance() < price) return false;
                    AddGifts(-price);
                }
                else
                {
                    object economy = ServiceObject("Economy");
                    object result;
                    bool spent = economy != null
                        && TryCallMethod(economy, "SpendStars", out result, price)
                        && result is bool && (bool)result;
                    if (!spent)
                    {
                        if (StarBalance() < price) return false;
                        AddStars(-price);
                    }
                }
            }
            UiIntegration.MarkOwnedFallback(hero.Id);
            hero.IsOwned = true;
            PersistSave();
            return true;
        }

        /// <summary>Sélection persistée + modèle de course aligné.
        /// False sans rien persister si le héros n'est pas jouable
        /// maintenant (MYTHIQUE sans abonnement actif, droit expiré
        /// entre affichage et tap, refus du provider).</summary>
        private bool SelectCharacter(UiCharacterInfo hero, bool celebrate)
        {
            hero = FreshHero(hero);
            if (hero == null || !hero.IsOwned)
            {
                if (hero != null && HeroRequiresSubscription(hero))
                    ShowSubscriptionRequired(hero);
                return false;
            }
            if (UiIntegration.Characters != null)
            {
                bool selected = false;
                try { selected = UiIntegration.Characters.TrySelect(hero.Id); }
                catch { selected = false; }
                if (!selected)
                {
                    if (HeroRequiresSubscription(hero))
                        ShowSubscriptionRequired(hero);
                    return false;
                }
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
            else
            {
                // Non-legacy (Santa/Elaphe/Arsalan) : proxy gameplay
                // aligné, modèle géré par CharacterManager.
                _lastGameplayHero = hero.Hero;
                if (celebrate)
                    ShowPhrase("« " + hero.Signature + " »");
            }
            return true;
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

        /// <summary>
        /// Le modèle 3D redevient le héros sélectionné (sortie aperçu,
        /// arrivée accueil, départ de course). Avant : un héros
        /// non-legacy (Santa/Elaphe/Arsalan) réaffichait le dernier
        /// héros legacy connu — modèle d'un autre personnage (p. ex.
        /// Zia) sous le nom/portrait du héros sélectionné, et
        /// SelectHero pouvait même écraser la sélection MYTHIQUE.
        /// Maintenant : re-sélection sans célébration du héros exact
        /// (efface tout aperçu verrouillé, modèle + sélection +
        /// sauvegarde alignés) ; héros sélectionné non jouable
        /// (abonnement expiré) : simple fin d'aperçu, aucun
        /// déblocage forcé, JOUER reste bloqué par StartRun.
        /// </summary>
        private void RestoreSelectedModel()
        {
            SetPreviewModelVisible(true);
            UiCharacterInfo selected = FreshHero(SelectedCharacter());
            if (selected == null) return;
            _lastGameplayHero = selected.Hero;
            _characterFocus = Mathf.Max(0, _characters.FindIndex(
                info => info != null && info.Id == selected.Id));
            if (_game != null && _game.Characters != null)
            {
                CharacterId id;
                if (selected.IsOwned
                    && CharacterCatalog.TryParseId(selected.Id, out id))
                    _game.Characters.TrySelectCharacter(
                        id, -1, celebrate: false);
                else
                    _game.Characters.EndPreview();
                return;
            }
            // Sans CharacterManager (repli) : modèle legacy exact, ou
            // aucun modèle plutôt qu'un proxy trompeur.
            if (selected.HasHeroId)
                PreviewHeroModel(selected.Hero);
            else
                SetPreviewModelVisible(false);
        }

        // ==================================================================
        // Écran : boutique à onglets (Héros / Tenues / Bonus / Monnaies)
        // ==================================================================
        private void BuildShopScreen(RectTransform screen)
        {
            // Fond assombri uniforme (3.1) : avant, le héros 3D et la
            // piste perçaient entre les cartes (visage en lambeau entre
            // deux tenues, capture Redmi) — la boutique est un écran de
            // cartes, pas de présentation héros.
            UiFactory.Dim(screen, 0.62f);
            UiFactory.TopGradient(screen, 420f, 0.82f);
            UiFactory.BottomGradient(screen, 900f, 0.88f);
            UiFactory.Snowfall(screen, "ShopSnow", 12);
            AddHeader(screen, "shop_title", NavigateBackFromSection);

            Text coins = UiFactory.CoinBalancePill(screen, "ShopCoins",
                0.5f, 1f, -330f, -192f, 300f, 88f);
            _coinBalanceTexts.Add(coins);
            Text gifts = UiFactory.GiftBalancePill(screen, "ShopGifts",
                0.5f, 1f, 0f, -192f, 300f, 88f);
            _giftBalanceTexts.Add(gifts);
            Text stars = UiFactory.BalancePill(screen, "ShopStars", "★", DesignSystem.PremiumGold,
                0.5f, 1f, 330f, -192f, 300f, 88f);
            _starBalanceTexts.Add(stars);

            // MES ABONNEMENTS visible directe (4.0.1) : bannière
            // permanente sous les soldes, prix des 3 offres lisibles
            // d'un coup d'œil, 1 tap vers statut/offres/gestion.
            // Parcours achat : boutique -> bannière (ou onglet Club)
            // -> CTA de l'offre -> confirmation prix -> fait (<= 5).
            Button subsBanner = UiFactory.ButtonAt(screen, "MySubscriptionsBanner",
                Localization.T("shop_subscriptions_banner") + "\n"
                    + Localization.T("shop_subscriptions_banner_sub"),
                DesignSystem.Hex(0x7C3AED), DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -290f, 960f, 104f, 40,
                () => { PlaySfx("ui_click"); ShowSubscription(); }, radius: 48);
            Text bannerLabel = subsBanner.GetComponentInChildren<Text>();
            if (bannerLabel != null) bannerLabel.lineSpacing = 0.95f;

            // 7 catégories V4 : héros, tenues, bonus, monnaies,
            // véhicules/pouvoirs, audio/radio, Club Premium.
            string[] tabKeys = { "shop_tab_heroes", "shop_tab_skins", "shop_tab_upgrades", "shop_tab_currency", "shop_tab_vehicles", "shop_tab_radio", "shop_tab_club" };
            for (int i = 0; i < tabKeys.Length; i++)
            {
                int captured = i;
                Button tab = UiFactory.ButtonAt(screen, "ShopTab" + i, Localization.T(tabKeys[i]),
                    i == 6 ? DesignSystem.Hex(0x7C3AED) : DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                    0.5f, 1f, -414f + i * 138f, -400f, 130f, 100f, 30,
                    () => { PlaySfx("ui_click"); _shopTab = captured; RefreshShop(); }, radius: 50);
                _shopTabButtons.Add(tab);
            }

            _shopContent = UiFactory.Rect(screen, "ShopContent", 0.5f, 0.5f, 0f, -130f, 1000f, 1370f);
            AddBottomNav(screen, "shop");
        }

        /// <summary>Affiche la boutique sur un onglet (0 héros, 1 tenues,
        /// 2 bonus, 3 monnaies, 4 véhicules/pouvoirs, 5 radio, 6 Club)
        /// — navigation directe captures/tests.</summary>
        public void ShowShopTab(int tab)
        {
            _shopTab = Mathf.Clamp(tab, 0, 6);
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
                case 4: BuildShopVehicles(); break;
                case 5: BuildShopRadio(); break;
                case 6: BuildShopClub(); break;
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

        /// <summary>Carte dans un contenu défilant (ancré haut, y négatif).</summary>
        private RectTransform ShopScrollCard(RectTransform content, string name,
            float topY, float height, Color outline)
        {
            RectTransform card = UiFactory.Rect(content, name, 0.5f, 1f, 0f,
                topY - height * 0.5f, 940f, height);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f), outline, 40, 4f);
            return card;
        }

        private RectTransform ShopScroll(float contentHeight)
        {
            ScrollRect scroll;
            return UiFactory.ScrollView(_shopContent, "ShopScroll", 0.5f, 0.5f,
                0f, 0f, 1000f, 1370f, contentHeight, out scroll);
        }

        // --- Onglet Héros : 7 personnages défilants, MYTHIQUES en vedette ---
        private void BuildShopHeroes()
        {
            _characters = UiIntegration.GetCharacters();
            // 7 cartes : contenu défilant (à 5 cartes fixes, Elaphe/
            // Arsalan repoussaient les dernières hors écran).
            RectTransform content = ShopScroll(
                _characters.Count * 248f + 40f);
            float y = -16f;
            foreach (UiCharacterInfo hero in _characters)
            {
                UiCharacterInfo captured = hero;
                RectTransform card = ShopScrollCard(content,
                    "ShopHero_" + hero.Id, y, 224f,
                    hero.IsSelected ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(hero.PrimaryColor, 0.8f));
                UiFactory.HeroPortrait(card, "Avatar", hero.Id, hero.PrimaryColor, hero.SecondaryColor,
                    hero.AccentColor, 0f, 0.5f, 118f, 0f, 168f,
                    santaBeard: hero.Id == UiIntegration.SantaId,
                    skinIndex: HeroPortraitProvider.EquippedSkinIndex(hero.Id));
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
                // Rareté + prix : mêmes chiffres en boutique, sélection
                // et proposition commerciale. MYTHIQUE : valeur catalogue
                // + badge abonnement, jamais un prix payable.
                bool mythic = HeroRequiresSubscription(hero);
                string rarityLine = hero.IsOwned
                    ? "◆ " + hero.TrackName + (mythic
                        ? "  ·  ♛ " + (Localization.IsFrench
                            ? "ABONNEMENT ACTIF" : "SUBSCRIPTION ACTIVE")
                        : string.Empty)
                    : mythic
                        ? hero.Rarity + "  ·  ★ " + FormatNumber(hero.PriceStars)
                            + "  ·  ♛ " + (Localization.IsFrench
                                ? "ABONNEMENT REQUIS" : "SUBSCRIPTION REQUIRED")
                        : hero.Rarity + "  ·  ◆ " + FormatNumber(hero.PriceGifts);
                Text track = UiFactory.LabelAt(card, "Track", rarityLine,
                    34, hero.IsOwned ? DesignSystem.ElectricCyan : DesignSystem.PremiumGold,
                    0f, 1f, 228f, -172f, 360f, 42f, TextAnchor.MiddleLeft);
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
                else if (mythic)
                {
                    label = "♛ " + (Localization.IsFrench
                        ? "ABONNEMENT" : "SUBSCRIPTION");
                    bg = DesignSystem.Hex(0x7C3AED);
                    fg = DesignSystem.SoftWhite;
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
            hero = FreshHero(hero);
            if (!hero.IsOwned)
            {
                if (HeroRequiresSubscription(hero))
                    ShowSubscriptionRequired(hero);
                else
                    RequestHeroPurchase(hero);
                return;
            }
            if (!SelectCharacter(hero, celebrate: false)) return;
            PlaySfx("equip");
            _shopHeroKey = hero.Id;
            RefreshShop();
            RefreshHome();
            RefreshBalances();
        }

        /// <summary>Déblocage héros : confirmation si payable, sinon
        /// proposition (cadeaux / échange / pub +25 / Club / Pass / gratuit).</summary>
        private void RequestHeroPurchase(UiCharacterInfo hero)
        {
            // Défense en profondeur : aucun chemin étoiles/cadeaux
            // (confirmation, solde insuffisant, échange, pub) pour un
            // MYTHIQUE, quel que soit l'appelant.
            if (HeroRequiresSubscription(hero))
            {
                ShowSubscriptionRequired(FreshHero(hero));
                return;
            }
            RequestStarPurchase(
                hero.DisplayName + " · " + hero.Rarity,
                hero.PriceStars, hero.PriceGifts,
                () => CompleteHeroUnlock(hero, withGifts: false),
                () => CompleteHeroUnlock(hero, withGifts: true),
                returnTab: 0);
        }

        private void CompleteHeroUnlock(UiCharacterInfo hero, bool withGifts)
        {
            if (TryUnlockCharacter(hero, withGifts))
            {
                PlaySfx("purchase");
                Haptics.Vibrate();
                ShowToast(Localization.T("hero_unlocked", hero.DisplayName));
                SelectCharacter(hero, celebrate: true);
                _shopHeroKey = hero.Id;
            }
            else
            {
                PlaySfx("error");
                ShowToast(Localization.T(withGifts ? "not_enough_gifts" : "not_enough_stars"));
            }
            RefreshCharacterSelect();
            if (_current == GameState.Shop) RefreshShop();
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

            // Chips héros (aperçu modèle pour les héros HeroId) :
            // 7 chips entièrement visibles, taille dynamique.
            float chipSpacing = _characters.Count > 1
                ? Mathf.Min(192f, 1000f / _characters.Count) : 192f;
            float chipWidth = Mathf.Min(176f, chipSpacing - 10f);
            for (int i = 0; i < _characters.Count; i++)
            {
                UiCharacterInfo hero = _characters[i];
                bool active = hero.Id == _shopHeroKey;
                float posX = (i - (_characters.Count - 1) * 0.5f) * chipSpacing;
                RectTransform chip = UiFactory.Rect(_shopContent, "ShopHeroChip_" + hero.Id,
                    0.5f, 0.5f, posX, 560f, chipWidth, 176f);
                UiFactory.OutlinePanel(chip, "ChipBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, active ? 0.96f : 0.80f),
                    active ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(hero.PrimaryColor, 0.7f), 36, active ? 7f : 4f);
                UiFactory.HeroPortrait(chip, "ChipAvatar", hero.Id, hero.PrimaryColor, hero.SecondaryColor,
                    hero.AccentColor, 0.5f, 1f, 0f, -54f,
                    Mathf.Min(96f, chipWidth - 28f),
                    santaBeard: hero.Id == UiIntegration.SantaId,
                    skinIndex: HeroPortraitProvider.EquippedSkinIndex(hero.Id));
                Text chipName = UiFactory.LabelAt(chip, "ChipName", hero.DisplayName, 36,
                    active ? DesignSystem.SoftWhite : DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.8f),
                    0.5f, 0f, 0f, 30f, chipWidth - 8f, 40f);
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
            CharacterId character;
            if (!CharacterCatalog.TryParseId(_shopHeroKey, out character))
                character = CharacterId.Niko;
            bool fr = Localization.IsFrench;
            // Vestiaire V4 (WardrobeCatalog) : 7 tenues du héros +
            // 8 accessoires, favoris, essayage, équipement immédiat.
            // Zone défilante sous les chips héros.
            List<OutfitDefinition> outfits = WardrobeCatalog.OutfitsFor(
                character, favoritesOnly: _wardrobeFavoritesOnly);
            List<AccessoryDefinition> accessories =
                WardrobeCatalog.AccessoriesFor(
                    favoritesOnly: _wardrobeFavoritesOnly);
            float contentHeight = 120f + outfits.Count * 224f + 96f
                + accessories.Count * 224f + 40f;
            ScrollRect wardrobeScroll;
            RectTransform content = UiFactory.ScrollView(_shopContent,
                "WardrobeScroll", 0.5f, 0.5f, 0f, -108f, 1000f, 1156f,
                contentHeight, out wardrobeScroll);
            float y = -12f;
            UiFactory.ButtonAt(content, "WardrobeFavFilter",
                (_wardrobeFavoritesOnly ? "♥ " : "♡ ")
                    + Localization.T("wardrobe_favorites")
                    + (_wardrobeFavoritesOnly
                        ? " · " + Localization.T("wardrobe_all") : ""),
                _wardrobeFavoritesOnly ? DesignSystem.CoralRed
                    : DesignSystem.DeepBlue,
                DesignSystem.SoftWhite,
                0.5f, 1f, 0f, y - 44f, 620f, 88f, 38,
                () =>
                {
                    PlaySfx("ui_click");
                    _wardrobeFavoritesOnly = !_wardrobeFavoritesOnly;
                    RefreshShop();
                }, radius: 44);
            y -= 108f;
            foreach (OutfitDefinition outfit in outfits)
            {
                OutfitDefinition captured = outfit;
                bool owned = WardrobeCatalog.IsOwned(outfit);
                bool equipped = WardrobeCatalog.IsEquipped(outfit);
                bool favorite = WardrobeCatalog.IsFavorite(outfit.Id);
                WardrobeBlock block = WardrobeCatalog.UnlockBlock(
                    outfit, UnlockCurrency.Stars);
                RectTransform card = ShopScrollCard(content,
                    "Outfit_" + outfit.Id, y, 204f,
                    equipped ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(outfit.AccentColor, 0.85f));
                RectTransform stripe = UiFactory.Rect(card, "Stripe",
                    0f, 0.5f, 24f, 0f, 24f, 204f);
                UiFactory.Panel(stripe, "StripeBg", outfit.PrimaryColor, 12);
                Text name = UiFactory.LabelAt(card, "Name",
                    (fr ? outfit.NameFr : outfit.NameEn) + "  ·  "
                        + (fr ? outfit.RarityFr : outfit.RarityEn),
                    42, DesignSystem.SoftWhite, 0f, 1f, 64f, -24f, 520f,
                    54f, TextAnchor.MiddleLeft);
                UiFactory.FitText(name, 26);
                string detail = fr ? outfit.DescriptionFr : outfit.DescriptionEn;
                if (block == WardrobeBlock.MissionIncomplete)
                    detail += "\n" + (fr ? outfit.MissionLabelFr
                        : outfit.MissionLabelEn);
                else if (block == WardrobeBlock.SeasonClosed)
                    detail += fr ? "\nHors saison (15 nov. – 6 jan.)"
                        : "\nOut of season (Nov 15 – Jan 6)";
                else if (block == WardrobeBlock.SubscriptionRequired)
                    detail += fr
                        ? "\n♛ Héros MYTHIQUE : abonnement actif requis (tenue conservée après expiration)."
                        : "\n♛ MYTHIC hero: active subscription required (outfit kept after expiry).";
                Text desc = UiFactory.LabelAt(card, "Desc", detail, 30,
                    DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                    0f, 1f, 64f, -84f, 520f, 104f, TextAnchor.UpperLeft,
                    bold: false);
                UiFactory.FitTextMultiline(desc, 22);
                string mainLabel = equipped
                    ? "✓ " + Localization.T("equipped")
                    : owned ? Localization.T("equip")
                    : block == WardrobeBlock.SubscriptionRequired
                        ? (fr ? "♛ ABONNEMENT" : "♛ SUBSCRIPTION")
                    : block == WardrobeBlock.MissionIncomplete
                        || block == WardrobeBlock.SeasonClosed
                        ? (fr ? "VERROUILLÉ" : "LOCKED")
                        : "★ " + FormatNumber(outfit.PriceStars);
                Button main = UiFactory.ButtonAt(card, "Action", mainLabel,
                    equipped ? DesignSystem.SuccessGreen
                        : owned ? DesignSystem.ElectricCyan
                        : DesignSystem.PremiumGold,
                    DesignSystem.MidnightNavy,
                    1f, 1f, -186f, -62f, 320f, 92f, 38,
                    () => OnOutfitAction(captured), radius: 46);
                main.interactable = !equipped
                    && block != WardrobeBlock.MissionIncomplete
                    && block != WardrobeBlock.SeasonClosed;
                UiFactory.ButtonAt(card, "Favorite",
                    favorite ? "♥" : "♡",
                    favorite ? DesignSystem.CoralRed : DesignSystem.DeepBlue,
                    DesignSystem.SoftWhite,
                    1f, 0f, -270f, 52f, 140f, 80f, 40,
                    () =>
                    {
                        WardrobeCatalog.ToggleFavorite(captured.Id);
                        PlaySfx("ui_click");
                        RefreshShop();
                    }, radius: 40);
                UiFactory.ButtonAt(card, "TryOn",
                    Localization.T("wardrobe_try_on"),
                    DesignSystem.DeepBlue, DesignSystem.ElectricCyan,
                    1f, 0f, -102f, 52f, 176f, 80f, 32,
                    () => OnOutfitTryOn(captured), radius: 40);
                y -= 224f;
            }
            Text accTitle = UiFactory.LabelAt(content, "AccessoriesTitle",
                "★  " + Localization.T("shop_accessories"), 46,
                DesignSystem.PremiumGold, 0f, 1f, 30f, y - 12f, 800f, 60f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(accTitle, 30);
            y -= 88f;
            foreach (AccessoryDefinition accessory in accessories)
            {
                AccessoryDefinition captured = accessory;
                bool owned = WardrobeCatalog.IsOwned(accessory);
                bool equipped = WardrobeCatalog.IsEquipped(character, accessory);
                bool favorite = WardrobeCatalog.IsFavorite(accessory.Id);
                WardrobeBlock block = WardrobeCatalog.UnlockBlock(
                    accessory, UnlockCurrency.Stars);
                RectTransform card = ShopScrollCard(content,
                    "WardrobeAcc_" + accessory.Id, y, 204f,
                    equipped ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(accessory.AccentColor, 0.85f));
                Text name = UiFactory.LabelAt(card, "Name",
                    (fr ? accessory.NameFr : accessory.NameEn) + "  ·  "
                        + (fr ? accessory.RarityFr : accessory.RarityEn),
                    42, DesignSystem.SoftWhite, 0f, 1f, 40f, -24f, 544f,
                    54f, TextAnchor.MiddleLeft);
                UiFactory.FitText(name, 26);
                string detail = fr ? accessory.DescriptionFr
                    : accessory.DescriptionEn;
                if (block == WardrobeBlock.MissionIncomplete)
                    detail += "\n" + (fr ? accessory.MissionLabelFr
                        : accessory.MissionLabelEn);
                Text desc = UiFactory.LabelAt(card, "Desc", detail, 30,
                    DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                    0f, 1f, 40f, -84f, 544f, 104f, TextAnchor.UpperLeft,
                    bold: false);
                UiFactory.FitTextMultiline(desc, 22);
                string mainLabel = equipped
                    ? "✓ " + Localization.T("equipped")
                    : owned ? Localization.T("equip")
                    : block == WardrobeBlock.MissionIncomplete
                        || block == WardrobeBlock.SeasonClosed
                        ? (fr ? "VERROUILLÉ" : "LOCKED")
                        : "★ " + FormatNumber(accessory.PriceStars);
                Button main = UiFactory.ButtonAt(card, "Action", mainLabel,
                    equipped ? DesignSystem.SuccessGreen
                        : owned ? DesignSystem.ElectricCyan
                        : DesignSystem.PremiumGold,
                    DesignSystem.MidnightNavy,
                    1f, 1f, -186f, -62f, 320f, 92f, 38,
                    () => OnWardrobeAccessoryAction(character, captured),
                    radius: 46);
                main.interactable = !equipped
                    && block != WardrobeBlock.MissionIncomplete
                    && block != WardrobeBlock.SeasonClosed;
                UiFactory.ButtonAt(card, "Favorite",
                    favorite ? "♥" : "♡",
                    favorite ? DesignSystem.CoralRed : DesignSystem.DeepBlue,
                    DesignSystem.SoftWhite,
                    1f, 0f, -270f, 52f, 140f, 80f, 40,
                    () =>
                    {
                        WardrobeCatalog.ToggleFavorite(captured.Id);
                        PlaySfx("ui_click");
                        RefreshShop();
                    }, radius: 40);
                UiFactory.ButtonAt(card, "TryOn",
                    Localization.T("wardrobe_try_on"),
                    DesignSystem.DeepBlue, DesignSystem.ElectricCyan,
                    1f, 0f, -102f, 52f, 176f, 80f, 32,
                    () => OnAccessoryTryOn(character, captured), radius: 40);
                y -= 224f;
            }
        }

        private void OnOutfitAction(OutfitDefinition outfit)
        {
            bool fr = Localization.IsFrench;
            string name = fr ? outfit.NameFr : outfit.NameEn;
            // Tenue d'un héros MYTHIQUE non jouable : pas d'achat
            // étoiles/cadeaux en piège, écran abonnement requis.
            if (!WardrobeCatalog.IsOwned(outfit)
                && CharacterCatalog.RequiresSubscription(outfit.Character)
                && !PremiumAccess.Entitlements.MythicHeroesUnlocked)
            {
                _characters = UiIntegration.GetCharacters();
                UiCharacterInfo hero = UiIntegration.FindCharacter(
                    _characters, CharacterCatalog.IdString(outfit.Character));
                if (hero != null) ShowSubscriptionRequired(hero);
                return;
            }
            if (WardrobeCatalog.IsOwned(outfit))
            {
                if (WardrobeCatalog.TryEquipOutfit(outfit.Id))
                {
                    WardrobeCatalog.EndTryOn();
                    PlaySfx("equip");
                    ShowToast(Localization.T("toast_equipped"));
                }
                else PlaySfx("error");
                RefreshShop();
                RefreshHome();
                return;
            }
            RequestStarPurchase(name, outfit.PriceStars, outfit.PriceGifts,
                () =>
                {
                    if (WardrobeCatalog.TryUnlockOutfit(
                            outfit.Id, UnlockCurrency.Stars))
                    {
                        WardrobeCatalog.TryEquipOutfit(outfit.Id);
                        PlaySfx("purchase");
                        Haptics.Vibrate();
                        ShowToast(Localization.T("toast_bought"));
                    }
                    else
                    {
                        PlaySfx("error");
                        ShowToast(Localization.T("not_enough_stars"));
                    }
                    RefreshShop();
                    RefreshHome();
                    RefreshBalances();
                },
                () =>
                {
                    if (WardrobeCatalog.TryUnlockOutfit(
                            outfit.Id, UnlockCurrency.Gifts))
                    {
                        WardrobeCatalog.TryEquipOutfit(outfit.Id);
                        PlaySfx("purchase");
                        ShowToast(Localization.T("toast_bought"));
                    }
                    else PlaySfx("error");
                    RefreshShop();
                    RefreshBalances();
                }, returnTab: 1);
        }

        private void OnWardrobeAccessoryAction(CharacterId character,
            AccessoryDefinition accessory)
        {
            bool fr = Localization.IsFrench;
            string name = fr ? accessory.NameFr : accessory.NameEn;
            if (WardrobeCatalog.IsOwned(accessory))
            {
                if (WardrobeCatalog.TryEquipAccessory(character, accessory.Id))
                {
                    WardrobeCatalog.EndTryOn();
                    PlaySfx("equip");
                    ShowToast(Localization.T("toast_accessory"));
                }
                else PlaySfx("error");
                RefreshShop();
                return;
            }
            RequestStarPurchase(name, accessory.PriceStars,
                accessory.PriceGifts,
                () =>
                {
                    if (WardrobeCatalog.TryUnlockAccessory(
                            accessory.Id, UnlockCurrency.Stars))
                    {
                        WardrobeCatalog.TryEquipAccessory(
                            character, accessory.Id);
                        PlaySfx("purchase");
                        Haptics.Vibrate();
                        ShowToast(Localization.T("toast_bought"));
                    }
                    else PlaySfx("error");
                    RefreshShop();
                    RefreshBalances();
                },
                () =>
                {
                    if (WardrobeCatalog.TryUnlockAccessory(
                            accessory.Id, UnlockCurrency.Gifts))
                    {
                        WardrobeCatalog.TryEquipAccessory(
                            character, accessory.Id);
                        PlaySfx("purchase");
                        ShowToast(Localization.T("toast_bought"));
                    }
                    else PlaySfx("error");
                    RefreshShop();
                    RefreshBalances();
                }, returnTab: 1);
        }

        private void OnOutfitTryOn(OutfitDefinition outfit)
        {
            // Essayage session : aucun achat, aucune persistance ;
            // le modèle de présentation porte la tenue essayée.
            if (WardrobeCatalog.BeginTryOn(outfit.Character, outfit.Id, null))
            {
                PlaySfx("ui_click");
                SetPreviewModelVisible(true);
                WardrobeCatalog.RefreshLiveModel(outfit.Character);
                ShowToast(Localization.T("wardrobe_trying") + " "
                    + (Localization.IsFrench ? outfit.NameFr : outfit.NameEn));
            }
            else PlaySfx("error");
        }

        private void OnAccessoryTryOn(CharacterId character,
            AccessoryDefinition accessory)
        {
            OutfitDefinition equipped =
                WardrobeCatalog.EquippedOutfit(character);
            var ids = new List<string> { accessory.Id };
            if (WardrobeCatalog.BeginTryOn(character,
                    equipped != null ? equipped.Id : null, ids))
            {
                PlaySfx("ui_click");
                SetPreviewModelVisible(true);
                WardrobeCatalog.RefreshLiveModel(character);
                ShowToast(Localization.T("wardrobe_trying") + " "
                    + (Localization.IsFrench
                        ? accessory.NameFr : accessory.NameEn));
            }
            else PlaySfx("error");
        }

        private void OnAccessoryAction(AccessoryDef acc)
        {
            if (!UiIntegration.IsStringItemOwned(acc.Id))
            {
                RequestStarPurchase(Localization.T(acc.NameKey), acc.Price, 0,
                    () =>
                    {
                        AddStars(-acc.Price);
                        UiIntegration.MarkStringItemOwned(acc.Id);
                        PlaySfx("purchase");
                        UiIntegration.SetEquippedStringItem("accessory", acc.Id);
                        ShowToast(Localization.T("toast_accessory"));
                        RefreshShop();
                        RefreshBalances();
                    }, null, returnTab: 1);
                return;
            }
            PlaySfx("equip");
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
            RequestStarPurchase(skin.Name, skin.Price, 0,
                () =>
                {
                    if (TryBuySkin(skin))
                    {
                        EquipSkin(skin);
                        PlaySfx("purchase");
                        ShowToast(Localization.T("toast_bought"));
                    }
                    else
                    {
                        PlaySfx("error");
                        ShowToast(Localization.T("not_enough_stars"));
                    }
                    RefreshShop();
                    RefreshHome();
                    RefreshBalances();
                }, null, returnTab: 1);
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
            RequestStarPurchase(
                Localization.T(upgrade.NameKey) + " · "
                    + Localization.T("upgrade_level", level + 1, UiIntegration.MaxUpgradeLevel),
                cost, 0,
                () =>
                {
                    AddStars(-cost);
                    UiIntegration.SetUpgradeLevel(upgrade.Id, level + 1);
                    PlaySfx("purchase");
                    Haptics.Vibrate();
                    ShowToast(Localization.T("upgrade_done",
                        Localization.T(upgrade.NameKey), level + 1));
                    RefreshShop();
                    RefreshBalances();
                }, null, returnTab: 2);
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
            string itemName = Localization.T(exchange.TitleKey);
            int balance = CurrencyBalance(exchange.CostCurrency);
            if (balance >= exchange.CostAmount)
            {
                ShowPurchaseConfirm(
                    Localization.T("exchange_confirm_body",
                        CurrencyGlyph(exchange.CostCurrency), FormatNumber(exchange.CostAmount),
                        CurrencyGlyph(exchange.GainCurrency), FormatNumber(exchange.GainAmount)),
                    CurrencyGlyph(exchange.CostCurrency) + " " + FormatNumber(exchange.CostAmount),
                    Localization.T("offer_balance_after",
                        CurrencyGlyph(exchange.CostCurrency) + " "
                        + FormatNumber(balance - exchange.CostAmount)),
                    () => CompleteExchange(exchange));
                return;
            }
            // Solde insuffisant : même proposition commerciale (pub +25 si
            // ce sont les étoiles qui manquent, Club/Pass, gratuit, retour).
            var options = new List<OfferOption>();
            if (exchange.CostCurrency == "stars" && RewardedAdService.CanWatch)
                options.Add(Option(Localization.T("ad_offer"),
                    Localization.T(RewardedAdService.RealAdReady ? "ad_offer_sub_real" : "ad_offer_sub", RewardedAdService.RemainingToday),
                    DesignSystem.SuccessGreen, () => RequestRewardedAd(null)));
            options.Add(Option(Localization.T("offer_club"),
                Localization.T("offer_club_sub"),
                DesignSystem.Hex(0x7C3AED), () => ShowSubscription()));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            options.Add(Option(Localization.T("offer_earn_free"),
                Localization.T("offer_earn_free_sub"),
                DesignSystem.DeepBlue, () =>
                {
                    _statsTabActive = false;
                    ShowScreen(GameState.Missions);
                }));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            options.Add(Option(Localization.T("offer_back_shop"), null,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f),
                () => ShowShopTab(3)));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            string bodyKey = exchange.CostCurrency == "gifts" ? "offer_missing_gifts_body"
                : exchange.CostCurrency == "coins" ? "offer_missing_coins_body"
                : "offer_missing_body";
            PlaySfx("error");
            Haptics.Thud();
            ShowOfferModal(Localization.T("offer_missing_title"),
                Localization.T(bodyKey, itemName, FormatNumber(exchange.CostAmount),
                    FormatNumber(balance), FormatNumber(exchange.CostAmount - balance)),
                exchange.CostAmount > 0 ? balance / (float)exchange.CostAmount : 1f,
                CurrencyGlyph(exchange.CostCurrency) + " " + FormatNumber(balance)
                    + " / " + FormatNumber(exchange.CostAmount),
                options, Localization.T("offer_test_note"));
        }

        private void CompleteExchange(ExchangeDef exchange)
        {
            if (!SpendCurrency(exchange.CostCurrency, exchange.CostAmount))
            {
                PlaySfx("error");
                ShowToast(Localization.T("not_enough_stars"));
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
        // Proposition commerciale + confirmation d'achat (3.1)
        // Règle Mustapha : aucun achat sans confirmation explicite. Si le
        // solde ne suffit pas, proposition claire : payer avec les cadeaux
        // disponibles, compléter par échange, pub récompensée volontaire
        // +25 étoiles, découvrir Club Frost / Pass, gagner gratuitement
        // (missions), ou retour boutique. Achats $ = simulation TEST.
        // ==================================================================
        private class OfferOption
        {
            public string Label;
            public string Sub;
            public Color Bg;
            public Color Fg;
            public Action OnTap;
        }

        private Coroutine _adRoutine;

        private void CloseOfferModal(bool cancelPending = true)
        {
            if (_adRoutine != null) { StopCoroutine(_adRoutine); _adRoutine = null; }
            if (_offerModal != null) _offerModal.gameObject.SetActive(false);
            // Fermeture ✕/retour/changement d'écran = abandon : le jeton
            // de confirmation en attente est purgé (agent 5). Le tap sur
            // une option passe cancelPending:false car l'action enchaîne
            // (confirmation abonnement, achat) juste après la fermeture.
            if (cancelPending)
                AdminStore.Subscriptions.CancelPendingPurchase();
        }

        private void ShowOfferModal(string title, string body, float progress01,
            string progressLabel, List<OfferOption> options, string footer)
        {
            if (_offerModal == null || _offerCard == null) return;
            if (_adRoutine != null) { StopCoroutine(_adRoutine); _adRoutine = null; }
            ClearChildren(_offerCard);
            int count = options != null ? options.Count : 0;
            // Corps dynamique : la confirmation abonnement affiche
            // prix/type/renouvellement/résiliation/avantages sans
            // troncature (avant : boîte fixe 150, texte écrasé).
            int bodyLines = string.IsNullOrEmpty(body) ? 1
                : body.Split('\n').Length + body.Length / 58;
            float bodyHeight = Mathf.Clamp(70f + bodyLines * 40f, 150f, 560f);
            float height = 470f + count * 146f + 84f + (bodyHeight - 150f);
            UiFactory.SetRect(_offerCard, 0.5f, 0.5f, 0f, 0f, 960f, height);
            UiFactory.OutlinePanel(_offerCard, "OfferBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.98f),
                DesignSystem.PremiumGold, 52, 6f);
            Text titleText = UiFactory.LabelAt(_offerCard, "OfferTitle", title, 56,
                DesignSystem.PremiumGold, 0.5f, 1f, 0f, -44f, 800f, 72f);
            UiFactory.ApplyButtonFont(titleText);
            UiFactory.FitText(titleText, 34);
            UiFactory.AddShadow(titleText, 0f, -4f, 0.5f);
            UiFactory.IconButtonAt(_offerCard, "OfferClose", "✕",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.9f),
                DesignSystem.SoftWhite, 1f, 1f, -64f, -64f, 84f, 44,
                () => { PlaySfx("ui_back"); CloseOfferModal(); });
            Text bodyText = UiFactory.LabelAt(_offerCard, "OfferBody", body, 38,
                DesignSystem.SoftWhite, 0.5f, 1f, 0f, -140f, 840f, bodyHeight,
                TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(bodyText, 26);
            float y = -168f - bodyHeight;
            if (progress01 >= 0f)
            {
                UiGauge gauge = UiFactory.ProgressBar(_offerCard, "OfferProgress",
                    DesignSystem.PremiumGold, 0.5f, 1f, 0f, y - 18f, 800f, 30f);
                gauge.Set01(Mathf.Clamp01(progress01));
                Text progressText = UiFactory.LabelAt(_offerCard, "OfferProgressLabel",
                    progressLabel, 36, DesignSystem.ElectricCyan,
                    0.5f, 1f, 0f, y - 58f, 840f, 48f);
                UiFactory.FitText(progressText, 26);
                y -= 128f;
            }
            // Exécution unique : le premier tap consomme la modale,
            // tous les boutons sont désactivés avant l'action — un
            // double-clic ne peut ni débiter ni créditer deux fois
            // (CONTINUER, abonnement, achat étoiles, pub).
            bool modalConsumed = false;
            var modalButtons = new List<Button>();
            for (int i = 0; i < count; i++)
            {
                OfferOption option = options[i];
                string label = string.IsNullOrEmpty(option.Sub)
                    ? option.Label : option.Label + "\n" + option.Sub;
                OfferOption captured = option;
                Button optionButton = UiFactory.ButtonAt(_offerCard,
                    "OfferOption" + i, label,
                    option.Bg, option.Fg, 0.5f, 1f, 0f, y - 62f, 860f, 124f, 40,
                    () =>
                    {
                        if (modalConsumed) return;
                        modalConsumed = true;
                        foreach (Button b in modalButtons)
                            if (b != null) b.interactable = false;
                        PlaySfx("ui_click");
                        CloseOfferModal(cancelPending: false);
                        if (captured.OnTap != null) captured.OnTap();
                    }, radius: 44);
                modalButtons.Add(optionButton);
                if (!string.IsNullOrEmpty(option.Sub))
                {
                    // Libellé + sous-texte : FitText mono-ligne de ButtonAt
                    // écrasait tout à ~18 px (capture QA proposition).
                    // Multi-ligne borné, plancher lisible 26.
                    Text optionLabel =
                        optionButton.GetComponentInChildren<Text>(true);
                    if (optionLabel != null)
                    {
                        UiAutoFit autoFit =
                            optionLabel.GetComponent<UiAutoFit>();
                        if (autoFit != null) Destroy(autoFit);
                        optionLabel.fontSize = 36;
                        UiFactory.FitTextMultiline(optionLabel, 26);
                    }
                }
                y -= 146f;
            }
            if (!string.IsNullOrEmpty(footer))
            {
                Text footerText = UiFactory.LabelAt(_offerCard, "OfferFooter", footer, 30,
                    DesignSystem.MutedBlue, 0.5f, 0f, 0f, 26f, 860f, 64f,
                    TextAnchor.MiddleCenter, bold: false);
                UiFactory.FitTextMultiline(footerText, 22);
            }
            _offerModal.gameObject.SetActive(true);
            _offerModal.SetAsLastSibling();
            StartCoroutine(UiFactory.PopIn(_offerCard, 0.28f, 0.9f));
        }

        private OfferOption Option(string label, string sub, Color bg, Action onTap)
        {
            return new OfferOption
            {
                Label = label, Sub = sub, Bg = bg,
                Fg = DesignSystem.MidnightNavy, OnTap = onTap
            };
        }

        /// <summary>Confirmation explicite générique (aucun débit avant ce tap).</summary>
        private void ShowPurchaseConfirm(string itemName, string priceLabel,
            string balanceAfterLabel, Action onConfirm)
        {
            var options = new List<OfferOption>
            {
                Option(Localization.T("offer_confirm", priceLabel), balanceAfterLabel,
                    DesignSystem.PremiumGold, onConfirm),
                Option(Localization.T("offer_cancel"), null,
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f), null),
            };
            options[1].Fg = DesignSystem.SoftWhite;
            ShowOfferModal(Localization.T("offer_confirm_title"), itemName,
                -1f, null, options, Localization.T("offer_free_note"));
        }

        /// <summary>
        /// Point d'entrée unique des achats en étoiles (héros, tenues,
        /// accessoires, bonus). Solde suffisant : confirmation explicite.
        /// Solde insuffisant : proposition commerciale complète.
        /// buyWithStars/buyWithGifts ne sont appelés qu'après confirmation.
        /// </summary>
        private void RequestStarPurchase(string itemName, int priceStars, int priceGifts,
            Action buyWithStars, Action buyWithGifts, int returnTab)
        {
            int stars = StarBalance();
            if (stars >= priceStars)
            {
                ShowPurchaseConfirm(itemName,
                    "★ " + FormatNumber(priceStars),
                    Localization.T("offer_balance_after",
                        "★ " + FormatNumber(stars - priceStars)),
                    buyWithStars);
                return;
            }
            int missing = priceStars - stars;
            // Fenêtre solde insuffisant V4 : sélection préservée côté
            // EconomyManager (options, manquant, jauge) + exécuteur UI.
            // Tout crédit ultérieur (pub, échange, mission) rouvre
            // l'article pour confirmation via OnPendingAffordable.
            _pendingItemName = itemName;
            _pendingPriceStars = priceStars;
            _pendingBuy = buyWithStars;
            _pendingReturnTab = returnTab;
            EconomyManager.Instance.BeginInsufficientFunds(new ShopCard
            {
                Id = "pending_" + itemName,
                NameFr = itemName, NameEn = itemName,
                PriceStars = priceStars, PriceGifts = priceGifts,
            });
            var options = new List<OfferOption>();
            // 1) Payer avec les cadeaux disponibles (héros).
            if (buyWithGifts != null && priceGifts > 0 && GiftBalance() >= priceGifts)
            {
                options.Add(Option(
                    Localization.T("offer_pay_gifts", FormatNumber(priceGifts)),
                    Localization.T("offer_pay_gifts_sub", FormatNumber(GiftBalance())),
                    DesignSystem.CoralRed, () => ShowPurchaseConfirm(itemName,
                        "◆ " + FormatNumber(priceGifts),
                        Localization.T("offer_balance_after",
                            "◆ " + FormatNumber(GiftBalance() - priceGifts)),
                        () =>
                        {
                            _pendingBuy = null;
                            EconomyManager.Instance.CancelPendingOffer();
                            buyWithGifts();
                        })));
                options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            }
            // 2) Compléter par échange cadeaux -> étoiles (50 ◆ = 200 ★).
            int lots = Mathf.CeilToInt(missing / 200f);
            int giftsNeeded = lots * 50;
            if (buyWithStars != null && GiftBalance() >= giftsNeeded)
            {
                options.Add(Option(
                    Localization.T("offer_complete_exchange",
                        FormatNumber(giftsNeeded), FormatNumber(lots * 200)),
                    Localization.T("offer_complete_exchange_sub"),
                    DesignSystem.ElectricCyan, () => ShowPurchaseConfirm(itemName,
                        "◆ " + FormatNumber(giftsNeeded) + " → ★ " + FormatNumber(priceStars),
                        Localization.T("offer_balance_after",
                            "★ " + FormatNumber(stars + lots * 200 - priceStars)),
                        () =>
                        {
                            // Achat direct après échange confirmé :
                            // effacer la sélection en attente AVANT le
                            // crédit (sinon réouverture en double).
                            _pendingBuy = null;
                            EconomyManager.Instance.CancelPendingOffer();
                            AddGifts(-giftsNeeded);
                            AddStars(lots * 200);
                            buyWithStars();
                        })));
            }
            // 3) Pub récompensée volontaire +25 étoiles (TEST).
            if (RewardedAdService.CanWatch)
            {
                options.Add(Option(Localization.T("ad_offer"),
                    Localization.T(RewardedAdService.RealAdReady ? "ad_offer_sub_real" : "ad_offer_sub", RewardedAdService.RemainingToday),
                    DesignSystem.SuccessGreen, () => RequestRewardedAd(null)));
            }
            // 4) Offres de déblocage : Club Frost puis Pass de saison.
            options.Add(Option(Localization.T("offer_club"),
                Localization.T("offer_club_sub"),
                DesignSystem.Hex(0x7C3AED), () => ShowSubscription()));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            options.Add(Option(Localization.T("offer_pass"),
                Localization.T("offer_pass_sub"),
                DesignSystem.Hex(0xB45309), () => ShowSubscription()));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            if (!PremiumAccess.IsLifetime)
            {
                SubscriptionPlan lifetime = SubscriptionCatalog.Get(
                    SubscriptionPlanId.PremiumLifetime);
                options.Add(Option(
                    (lifetime != null
                        ? (Localization.IsFrench ? lifetime.DisplayNameFr
                            : lifetime.DisplayNameEn)
                        : (Localization.IsFrench ? "ELARUSH à vie" : "ELARUSH Lifetime"))
                    + " · " + (lifetime != null
                        ? (Localization.IsFrench ? lifetime.PriceLabelFr
                            : lifetime.PriceLabelEn) : ""),
                    Localization.T("offer_test_note"),
                    DesignSystem.PremiumGold, () => ShowSubscription()));
            }
            // 5) Progression gratuite + retour boutique.
            options.Add(Option(Localization.T("offer_earn_free"),
                Localization.T("offer_earn_free_sub"),
                DesignSystem.DeepBlue, () =>
                {
                    _statsTabActive = false;
                    ShowScreen(GameState.Missions);
                }));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;
            options.Add(Option(Localization.T("offer_back_shop"), null,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f),
                () => ShowShopTab(returnTab)));
            options[options.Count - 1].Fg = DesignSystem.SoftWhite;

            PlaySfx("error");
            Haptics.Thud();
            ShowOfferModal(Localization.T("offer_missing_title"),
                Localization.T("offer_missing_body", itemName,
                    FormatNumber(priceStars), FormatNumber(stars), FormatNumber(missing)),
                priceStars > 0 ? stars / (float)priceStars : 1f,
                "★ " + FormatNumber(stars) + " / " + FormatNumber(priceStars),
                options, Localization.T("offer_test_note"));
        }

        // ------------------------------------------------------------------
        // Pub récompensée volontaire +25 étoiles (simulation TEST)
        // ------------------------------------------------------------------
        /// <summary>Confirmation explicite, puis visionnage simulé complet.</summary>
        public void RequestRewardedAd(Action afterReward)
        {
            if (_offerModal != null && _offerModal.gameObject.activeSelf
                && afterReward == null) return;
            if (!RewardedAdService.CanWatch)
            {
                PlaySfx("error");
                ShowToast(Localization.T("ad_limit_toast"));
                return;
            }
            // Mode FIGÉ à la confirmation (revue économie P1) : le texte
            // confirmé (vraie pub AdMob ou simulation TEST) est celui qui
            // s'exécute. Si l'état change entre-temps, on refuse proprement
            // au lieu de basculer en silence (vraie pub non consentie, ou
            // crédit TEST gratuit après confirmation « vraie pub »).
            bool real = RewardedAdService.RealAdReady;
            var options = new List<OfferOption>
            {
                Option(Localization.T(real ? "ad_confirm_yes_real"
                        : "ad_confirm_yes"), null,
                    DesignSystem.SuccessGreen,
                    () => ShowRewardedAd(afterReward, real)),
                Option(Localization.T("offer_cancel"), null,
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f), null),
            };
            options[1].Fg = DesignSystem.SoftWhite;
            ShowOfferModal(Localization.T("ad_confirm_title"),
                Localization.T(real ? "ad_confirm_body_real"
                        : "ad_confirm_body",
                    RewardedAdService.RemainingToday),
                -1f, null, options,
                real ? null : Localization.T("offer_test_note"));
        }

        /// <summary>Vraie pub AdMob si prête (crédit uniquement depuis le
        /// callback récompense SDK), sinon simulation TEST étiquetée.</summary>
        private void ShowRewardedAd(Action afterReward, bool confirmedReal)
        {
            if (!confirmedReal)
            {
                // Simulation TEST confirmée : jamais remplacée par la
                // vraie pub devenue prête entre-temps.
                if (!DevTools.Enabled)
                {
                    ShowToast(Localization.T("ad_failed_toast"));
                    return;
                }
                ShowAdSimulation(afterReward);
                return;
            }
            bool shown = RewardedAdService.TryShowRealAd(
                () => CompleteRewardedAd(afterReward, realAd: true),
                () =>
                {
                    PlaySfx("ui_back");
                    ShowToast(Localization.T("ad_abandoned_toast"));
                },
                () => ShowToast(Localization.T("ad_failed_toast")));
            if (!shown)
            {
                // Vraie pub confirmée mais plus prête : aucun repli
                // simulation, aucun crédit. L'utilisateur peut retenter.
                ShowToast(Localization.T("ad_failed_toast"));
            }
        }

        /// <summary>Crédit +25 après visionnage complet validé (simulation
        /// TEST terminée ou récompense SDK AdMob). Seul chemin de crédit.</summary>
        private void CompleteRewardedAd(Action afterReward, bool realAd = false)
        {
            if (RewardedAdService.CompleteWatch(realAd))
            {
                PlaySfx("purchase");
                Haptics.Vibrate();
                ShowToast(Localization.T("ad_reward_toast",
                    RewardedAdService.RemainingToday));
            }
            else
            {
                ShowToast(Localization.T("ad_limit_toast"));
            }
            RefreshBalances();
            RefreshHome();
            if (_current == GameState.Shop) RefreshShop();
            if (_current == GameState.Missions) RefreshMissionsScreen();
            if (_current == GameState.GameOver) RefreshGameOver();
            if (_current == GameState.CharacterSelect) RefreshCharacterSelect();
            if (afterReward != null) afterReward();
        }

        /// <summary>Visionnage simulé TEST : compte à rebours, abandon = rien,
        /// récompense créditée uniquement à l'état complet.</summary>
        private void ShowAdSimulation(Action afterReward)
        {
            if (_offerModal == null || _offerCard == null) return;
            ClearChildren(_offerCard);
            UiFactory.SetRect(_offerCard, 0.5f, 0.5f, 0f, 0f, 960f, 900f);
            UiFactory.OutlinePanel(_offerCard, "AdBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.98f),
                DesignSystem.CoralRed, 52, 6f);
            UiFactory.Badge(_offerCard, "AdTestBadge", "TEST",
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -84f, 240f, 76f, 42);
            Text title = UiFactory.LabelAt(_offerCard, "AdTitle",
                Localization.T("ad_watching_title"), 56, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -196f, 840f, 76f);
            UiFactory.ApplyButtonFont(title);
            UiFactory.FitText(title, 34);
            Text body = UiFactory.LabelAt(_offerCard, "AdBody",
                Localization.T("ad_watching_body"), 38, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -300f, 820f, 130f, TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(body, 27);
            Text countdown = UiFactory.LabelAt(_offerCard, "AdCountdown", "★ +25", 110,
                DesignSystem.PremiumGold, 0.5f, 1f, 0f, -470f, 700f, 140f);
            UiFactory.ApplyButtonFont(countdown);
            UiGauge gauge = UiFactory.ProgressBar(_offerCard, "AdGauge",
                DesignSystem.SuccessGreen, 0.5f, 1f, 0f, -640f, 800f, 34f);
            gauge.Set01(0f);
            UiFactory.ButtonAt(_offerCard, "AdAbandon",
                Localization.T("ad_abandon"),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.85f),
                DesignSystem.SoftWhite, 0.5f, 0f, 0f, 96f, 760f, 110f, 42,
                () =>
                {
                    // Abandon : aucune étoile, compteur non consommé.
                    CloseOfferModal();
                    PlaySfx("ui_back");
                    ShowToast(Localization.T("ad_abandoned_toast"));
                }, radius: 44);
            _offerModal.gameObject.SetActive(true);
            _offerModal.SetAsLastSibling();
            if (_adRoutine != null) StopCoroutine(_adRoutine);
            _adRoutine = StartCoroutine(AdSimulationRoutine(countdown, gauge, afterReward));
        }

        private IEnumerator AdSimulationRoutine(Text countdown, UiGauge gauge, Action afterReward)
        {
            float duration = RewardedAdService.SimulatedWatchSeconds;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(elapsed / duration);
                if (gauge != null) gauge.Set01(ratio);
                if (countdown != null)
                    countdown.text = "★ +25 · " + Mathf.Max(0,
                        Mathf.CeilToInt(duration - elapsed)) + "s";
                yield return null;
            }
            _adRoutine = null;
            CloseOfferModal();
            CompleteRewardedAd(afterReward);
        }

        // --- Onglet Véhicules / pouvoirs (catégorie 5 V4) ---
        // Cartes PowerCatalog (17 véhicules/pouvoirs, effet complet
        // gratuit en course, améliorations étoiles) + traîneaux
        // ShopCards(VehiclesPowers) achetables/équipables en étoiles.
        private void BuildShopVehicles()
        {
            bool fr = Localization.IsFrench;
            int sledCount = EconomyManager.Instance
                .ShopCards(ShopCategory.VehiclesPowers).Count;
            float contentHeight = 150f + PowerCatalog.Count * 236f
                + 110f + sledCount * 236f + 40f;
            RectTransform content = ShopScroll(contentHeight);
            float y = -16f;
            RectTransform noteBg = UiFactory.Rect(content, "VehiclesNoteBg",
                0.5f, 1f, 0f, y - 62f, 940f, 124f);
            UiFactory.OutlinePanel(noteBg, "Bg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.92f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.5f), 36, 3f);
            Text note = UiFactory.LabelAt(content, "VehiclesNote",
                Localization.T("shop_vehicles_note"), 34,
                DesignSystem.ElectricCyan, 0.5f, 1f, 0f, y - 8f, 900f, 110f,
                TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(note, 26);
            y -= 134f;
            foreach (PowerCatalogEntry entry in PowerCatalog.All)
            {
                PowerCatalogEntry captured = entry;
                int level = UiIntegration.UpgradeLevel(entry.Id);
                bool maxed = PowerCatalog.IsMaxed(level);
                int cost = PowerCatalog.CostToNext(entry, level);
                RectTransform card = ShopScrollCard(content,
                    "Power_" + entry.Id, y, 216f,
                    entry.IsVehicle ? DesignSystem.ElectricCyan
                        : DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.8f));
                Text name = UiFactory.LabelAt(card, "Name",
                    (entry.IsVehicle ? "◆ " : "★ ")
                        + (fr ? entry.NameFr : entry.NameEn)
                        + "  ·  " + Localization.T("upgrade_level", level,
                            PowerCatalog.MaxLevel),
                    42, DesignSystem.SoftWhite, 0f, 1f, 40f, -26f, 560f, 54f,
                    TextAnchor.MiddleLeft);
                UiFactory.FitText(name, 26);
                Text desc = UiFactory.LabelAt(card, "Desc",
                    fr ? entry.DescFr : entry.DescEn, 31,
                    DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                    0f, 1f, 40f, -88f, 560f, 110f, TextAnchor.UpperLeft,
                    bold: false);
                UiFactory.FitTextMultiline(desc, 23);
                string label = maxed
                    ? "✓ " + Localization.T("upgrade_max")
                    : Localization.T("upgrade_buy", FormatNumber(cost));
                bool affordable = !maxed && StarBalance() >= cost;
                Button button = UiFactory.ButtonAt(card, "Action", label,
                    maxed ? DesignSystem.SuccessGreen
                        : affordable ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f),
                    affordable || maxed ? DesignSystem.MidnightNavy
                        : DesignSystem.SoftWhite,
                    1f, 0.5f, -186f, 0f, 320f, 116f, 40,
                    () => OnPowerUpgradeAction(captured), radius: 56);
                button.interactable = !maxed;
                y -= 236f;
            }
            Text sledTitle = UiFactory.LabelAt(content, "SledTitle",
                "★  " + (fr ? "Traîneaux" : "Sleds"), 46,
                DesignSystem.PremiumGold, 0f, 1f, 30f, y - 10f, 800f, 60f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(sledTitle, 30);
            y -= 94f;
            foreach (ShopCard sled in EconomyManager.Instance
                         .ShopCards(ShopCategory.VehiclesPowers))
            {
                ShopCard captured = sled;
                bool owned = sled.Status == ShopCardStatus.Owned;
                bool equipped = MetaStore.Data.EquippedSledId == sled.Id;
                RectTransform card = ShopScrollCard(content,
                    "Sled_" + sled.Id, y, 216f,
                    equipped ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.7f));
                Text name = UiFactory.LabelAt(card, "Name", sled.Name(fr),
                    42, DesignSystem.SoftWhite, 0f, 1f, 40f, -26f, 560f, 54f,
                    TextAnchor.MiddleLeft);
                UiFactory.FitText(name, 26);
                Text desc = UiFactory.LabelAt(card, "Desc", sled.Desc(fr),
                    31, DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                    0f, 1f, 40f, -88f, 560f, 110f, TextAnchor.UpperLeft,
                    bold: false);
                UiFactory.FitTextMultiline(desc, 23);
                string label = equipped ? "✓ " + Localization.T("equipped")
                    : owned ? Localization.T("equip")
                    : "★ " + FormatNumber(sled.PriceStars);
                Button button = UiFactory.ButtonAt(card, "Action", label,
                    equipped ? DesignSystem.SuccessGreen
                        : owned ? DesignSystem.ElectricCyan
                        : DesignSystem.PremiumGold,
                    DesignSystem.MidnightNavy,
                    1f, 0.5f, -186f, 0f, 320f, 116f, 40,
                    () => OnSledAction(captured), radius: 56);
                button.interactable = !equipped;
                y -= 236f;
            }
        }

        private void OnPowerUpgradeAction(PowerCatalogEntry entry)
        {
            int level = UiIntegration.UpgradeLevel(entry.Id);
            if (PowerCatalog.IsMaxed(level)) return;
            int cost = PowerCatalog.CostToNext(entry, level);
            string name = Localization.IsFrench ? entry.NameFr : entry.NameEn;
            RequestStarPurchase(
                name + " · " + Localization.T("upgrade_level", level + 1,
                    PowerCatalog.MaxLevel),
                cost, 0,
                () =>
                {
                    AddStars(-cost);
                    UiIntegration.SetUpgradeLevel(entry.Id, level + 1);
                    PlaySfx("purchase");
                    Haptics.Vibrate();
                    ShowToast(Localization.T("upgrade_done", name, level + 1));
                    RefreshShop();
                    RefreshBalances();
                }, null, returnTab: 4);
        }

        private void OnSledAction(ShopCard sled)
        {
            if (MetaLogic.OwnsSled(MetaStore.Data, sled.Id))
            {
                if (MetaLogic.EquipSled(MetaStore.Data, sled.Id))
                {
                    MetaStore.Save();
                    PlaySfx("equip");
                }
                RefreshShop();
                return;
            }
            RequestStarPurchase(sled.Name(Localization.IsFrench),
                sled.PriceStars, 0,
                () =>
                {
                    bool ok = MetaLogic.TryBuySledWithStars(
                        MetaStore.Data, sled.Id,
                        amount => EconomyManager.Instance.SpendStars(amount));
                    if (ok)
                    {
                        MetaStore.Save();
                        PlaySfx("purchase");
                        Haptics.Vibrate();
                    }
                    else PlaySfx("error");
                    RefreshShop();
                    RefreshBalances();
                }, null, returnTab: 4);
        }

        // --- Onglet Audio / radio (catégorie 6 V4) ---
        // Cartes ShopCards(AudioRadio) : 11 stations, 5 gratuites,
        // premium verrouillées avec raison ; le lecteur complet
        // (play/pause, favoris, historique, filtre) s'ouvre d'ici.
        private void BuildShopRadio()
        {
            bool fr = Localization.IsFrench;
            List<ShopCard> cards = EconomyManager.Instance
                .ShopCards(ShopCategory.AudioRadio);
            float contentHeight = 280f + cards.Count * 216f + 40f;
            RectTransform content = ShopScroll(contentHeight);
            float y = -16f;
            RectTransform noteBg = UiFactory.Rect(content, "RadioNoteBg",
                0.5f, 1f, 0f, y - 56f, 940f, 112f);
            UiFactory.OutlinePanel(noteBg, "Bg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.92f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.5f), 36, 3f);
            Text note = UiFactory.LabelAt(content, "RadioNote",
                Localization.T("shop_radio_note"), 34,
                DesignSystem.ElectricCyan, 0.5f, 1f, 0f, y - 8f, 900f, 100f,
                TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(note, 26);
            y -= 118f;
            UiFactory.ButtonAt(content, "OpenRadioPlayer",
                "♪  " + (fr ? "OUVRIR LE LECTEUR RADIO" : "OPEN RADIO PLAYER"),
                DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, y - 58f, 860f, 116f, 42,
                () =>
                {
                    PlaySfx("ui_click");
                    if (RadioManager.Instance != null)
                        RadioManager.Instance.OpenMenu();
                }, radius: 56);
            y -= 146f;
            foreach (ShopCard station in cards)
            {
                bool unlocked = station.Status == ShopCardStatus.Owned;
                RectTransform card = ShopScrollCard(content,
                    "Radio_" + station.Id, y, 196f,
                    unlocked ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.7f));
                Text name = UiFactory.LabelAt(card, "Name",
                    "♪ " + station.Name(fr), 42, DesignSystem.SoftWhite,
                    0f, 1f, 40f, -24f, 560f, 54f, TextAnchor.MiddleLeft);
                UiFactory.FitText(name, 26);
                string detail = station.Desc(fr)
                    + (unlocked ? "" : "\n" + station.LockReason(fr));
                Text desc = UiFactory.LabelAt(card, "Desc", detail, 30,
                    DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f),
                    0f, 1f, 40f, -84f, 560f, 100f, TextAnchor.UpperLeft,
                    bold: false);
                UiFactory.FitTextMultiline(desc, 22);
                UiFactory.Badge(card, "Price", station.PriceLabel(fr),
                    unlocked ? DesignSystem.SuccessGreen
                        : DesignSystem.PremiumGold,
                    DesignSystem.MidnightNavy,
                    1f, 0.5f, -186f, 0f, 320f, 92f, 36);
                y -= 216f;
            }
        }

        /// <summary>Comparateur des 3 offres (SubscriptionCatalog.Comparator,
        /// source unique) rendu dans un contenu défilant à partir de topY.
        /// Retourne le y suivant.</summary>
        private float BuildComparator(RectTransform content, float topY)
        {
            bool fr = Localization.IsFrench;
            Text title = UiFactory.LabelAt(content, "ComparatorTitle",
                Localization.T("shop_compare_title"), 46,
                DesignSystem.PremiumGold, 0.5f, 1f, 0f, topY - 34f,
                900f, 62f);
            UiFactory.FitText(title, 30);
            float y = topY - 86f;
            // En-tête colonnes
            RectTransform head = ShopScrollCard(content, "ComparatorHead",
                y, 84f, DesignSystem.Hex(0x7C3AED));
            string[] heads = fr
                ? new[] { "", "Club", "Pass", "Lifetime" }
                : new[] { "", "Club", "Pass", "Lifetime" };
            float[] xs = { 24f, 330f, 540f, 720f };
            float[] ws = { 300f, 200f, 170f, 200f };
            for (int i = 1; i < 4; i++)
            {
                Text h = UiFactory.LabelAt(head, "Head" + i, heads[i], 36,
                    DesignSystem.PremiumGold, 0f, 0.5f, xs[i], 0f, ws[i],
                    64f, TextAnchor.MiddleLeft);
                UiFactory.FitText(h, 24);
            }
            y -= 100f;
            foreach (SubscriptionComparatorRow row
                     in SubscriptionCatalog.Comparator)
            {
                RectTransform card = ShopScrollCard(content,
                    "ComparatorRow", y, 118f,
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f));
                string[] cells =
                    { row.Label(fr), row.Club(fr), row.Pass(fr), row.Lifetime(fr) };
                for (int i = 0; i < 4; i++)
                {
                    Text cell = UiFactory.LabelAt(card, "Cell" + i, cells[i],
                        i == 0 ? 32 : 29,
                        i == 0 ? DesignSystem.ElectricCyan
                            : DesignSystem.SoftWhite,
                        0f, 0.5f, xs[i], 0f, ws[i], 108f,
                        TextAnchor.MiddleLeft, bold: i == 0);
                    UiFactory.FitTextMultiline(cell, 20);
                }
                y -= 132f;
            }
            return y;
        }

        /// <summary>CTA explicite par offre (4.0.1) : jamais un
        /// « ACTIVER » générique, jamais Lifetime présenté mensuel.</summary>
        private static string PlanCtaText(SubscriptionPlan plan)
        {
            switch (plan.Id)
            {
                case SubscriptionPlanId.PremiumMonthly:
                    return Localization.T("plan_cta_club");
                case SubscriptionPlanId.SeasonPass:
                    return Localization.T("plan_cta_pass");
                case SubscriptionPlanId.PremiumLifetime:
                    return Localization.T("plan_cta_lifetime");
                default:
                    return Localization.T("club_activate_test");
            }
        }

        private static string PlanCtaLabel(SubscriptionPlan plan)
        {
            string price = Localization.IsFrench
                ? plan.PriceLabelFr : plan.PriceLabelEn;
            // Ligne 1 action, ligne 2 prix + TEST : lisible en gros
            // caractères, jamais un achat réel simulé sans étiquette.
            return PlanCtaText(plan) + "\n" + price + " · TEST";
        }

        /// <summary>Carte d'offre unique boutique + Mon abonnement :
        /// nom, prix, type/durée, avantages, renouvellement, CTA prix.
        /// Compris en moins de 10 s, prix avant toute confirmation.</summary>
        /// <summary>Badge premium par offre RÉELLE (agent 5) : un abonné
        /// Pass ou À vie ne porte plus un badge « Club ».</summary>
        private static string PlanBadgeText()
        {
            bool fr = Localization.IsFrench;
            string suffix = PremiumAccess.IsTestPremium ? " · TEST" : "";
            switch (AdminStore.Subscriptions.State.Plan)
            {
                case SubscriptionPlanId.SeasonPass:
                    return "♛ PASS ELARUSH" + suffix;
                case SubscriptionPlanId.PremiumLifetime:
                case SubscriptionPlanId.PremiumLifetimeTest:
                    return (fr ? "♛ ELARUSH À VIE" : "♛ ELARUSH LIFETIME") + suffix;
                default:
                    return (fr ? "♛ CLUB ELARUSH" : "♛ ELARUSH CLUB") + suffix;
            }
        }

        private void BuildPlanCard(RectTransform card, SubscriptionPlan plan,
            bool activePlan)
        {
            string planName = Localization.IsFrench
                ? plan.DisplayNameFr : plan.DisplayNameEn;
            string price = Localization.IsFrench
                ? plan.PriceLabelFr : plan.PriceLabelEn;
            Text name = UiFactory.LabelAt(card, "PlanName", planName, 48,
                DesignSystem.SoftWhite, 0f, 1f, 44f, -28f, 520f, 60f,
                TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(name);
            UiFactory.FitText(name, 28);
            UiFactory.AddShadow(name, 0f, -3f, 0.45f);
            Text priceLabel = UiFactory.LabelAt(card, "PlanPrice", price, 44,
                DesignSystem.PremiumGold, 0f, 1f, 44f, -90f, 520f, 56f,
                TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(priceLabel);
            UiFactory.FitText(priceLabel, 26);
            string typeLine = (Localization.IsFrench
                    ? plan.TypeLabelFr : plan.TypeLabelEn)
                + " · " + (Localization.IsFrench
                    ? plan.DurationLabelFr : plan.DurationLabelEn);
            Text typeLabel = UiFactory.LabelAt(card, "PlanType", typeLine, 31,
                DesignSystem.ElectricCyan, 0f, 1f, 44f, -148f, 520f, 44f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(typeLabel, 22);
            string[] perks = Localization.IsFrench
                ? SubscriptionCatalog.PerksFr(plan.Id)
                : SubscriptionCatalog.PerksEn(plan.Id);
            string perkText = "";
            for (int i = 0; i < perks.Length && i < 3; i++)
                perkText += (i > 0 ? "\n" : "") + "✓ " + perks[i];
            // Boîte élargie : 3 avantages x 2 lignes étaient coupés en
            // pleine phrase (cartes Club/Pass/À vie, captures 5.0.0).
            Text perksLabel = UiFactory.LabelAt(card, "PlanPerks", perkText, 27,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.9f),
                0f, 1f, 44f, -192f, 520f, 132f, TextAnchor.UpperLeft,
                bold: false);
            UiFactory.FitTextMultiline(perksLabel, 20);
            // Portraits des héros MYTHIQUES inclus (agent 5) : présence
            // visuelle sur les 3 cartes, pas seulement du texte.
            foreach (UiCharacterInfo mythic in UiIntegration.GetCharacters())
            {
                if (plan.Id == SubscriptionPlanId.SeasonPass) break;
                if (mythic.Id != UiIntegration.ElapheId
                    && mythic.Id != UiIntegration.ArsalanId) continue;
                float px = mythic.Id == UiIntegration.ElapheId ? 84f : 172f;
                UiFactory.HeroPortrait(card, "Mythic_" + mythic.Id, mythic.Id,
                    mythic.PrimaryColor, mythic.SecondaryColor,
                    mythic.AccentColor, 0f, 1f, px, -368f, 72f,
                    skinIndex: HeroPortraitProvider.EquippedSkinIndex(mythic.Id));
            }
            // Le Pass de saison n'inclut PAS Elaphe/Arsalan (conditions
            // affichées ailleurs) : badge/portraits réservés Club/À vie,
            // sinon la carte Pass promettait l'inverse (capture 5.0.0).
            bool includesMythics = plan.Id != SubscriptionPlanId.SeasonPass;
            Text mythicBadge = UiFactory.LabelAt(card, "MythicBadge",
                includesMythics
                    ? (Localization.IsFrench
                        ? "♛ ELAPHE + ARSALAN INCLUS"
                        : "♛ ELAPHE + ARSALAN INCLUDED")
                    : (Localization.IsFrench
                        ? "5 héros classiques + 9 circuits"
                        : "5 classic heroes + 9 tracks"),
                30, DesignSystem.Hex(0xA78BFA), 0f, 1f,
                includesMythics ? 228f : 44f, -368f,
                includesMythics ? 336f : 520f, 44f, TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(mythicBadge);
            UiFactory.FitText(mythicBadge, 22);
            SubscriptionPlan capturedPlan = plan;
            Button button = UiFactory.ButtonAt(card, "PlanAction",
                activePlan
                    ? "✓ " + Localization.T("club_active_badge")
                    : PlanCtaLabel(plan),
                activePlan ? DesignSystem.SuccessGreen
                    : DesignSystem.PremiumGold,
                DesignSystem.MidnightNavy, 1f, 0.5f, -196f, 56f, 360f, 116f,
                34, () => RequestSubscription(capturedPlan, withTrial: false),
                radius: 48);
            button.interactable = !activePlan;
            Text ctaLabel = button.GetComponentInChildren<Text>();
            if (ctaLabel != null) ctaLabel.lineSpacing = 0.95f;
            if (!activePlan && plan.TrialDays > 0)
            {
                UiFactory.ButtonAt(card, "PlanTrial",
                    Localization.T("club_trial_test"),
                    DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                    1f, 0.5f, -196f, -62f, 360f, 88f, 31,
                    () => RequestSubscription(capturedPlan, withTrial: true),
                    radius: 44);
            }
        }

        // ------------------------------------------------------------------
        // Onglet Club Frost : formules, avantages, achat TEST confirmé
        // ------------------------------------------------------------------
        private void BuildShopClub()
        {
            SubscriptionState state = AdminStore.Subscriptions.State;
            PremiumEntitlements ent = PremiumAccess.Entitlements;
            // Contenu défilant : statut + 3 offres + comparateur + gestion.
            RectTransform content = ShopScroll(4200f); // hauteur recalculée en fin de BuildShopClub (agent 5)
            float y = -16f;
            RectTransform status = ShopScrollCard(content, "ClubStatus", y, 132f, DesignSystem.PremiumGold);
            string statusText;
            if (ent.IsPremium && state.CurrentPeriodEndUtcTicks > 0)
            {
                SubscriptionPlan current = SubscriptionCatalog.Get(state.Plan);
                statusText = Localization.T("club_status_active",
                    current != null ? (Localization.IsFrench ? current.DisplayNameFr : current.DisplayNameEn) : (Localization.IsFrench ? "Club ELARUSH" : "ELARUSH Club"),
                    new DateTime(state.CurrentPeriodEndUtcTicks, DateTimeKind.Utc)
                        .ToLocalTime().ToString("dd/MM/yyyy"));
            }
            else if (ent.IsPremium)
            {
                SubscriptionPlan current = SubscriptionCatalog.Get(state.Plan);
                statusText = Localization.T("club_status_lifetime",
                    current != null ? (Localization.IsFrench ? current.DisplayNameFr : current.DisplayNameEn) : (Localization.IsFrench ? "Club ELARUSH" : "ELARUSH Club"));
            }
            else
            {
                statusText = Localization.T("club_status_free");
            }
            Text statusLabel = UiFactory.LabelAt(status, "Status", statusText, 38,
                DesignSystem.SoftWhite, 0f, 0.5f, 44f, 30f, 540f, 72f,
                TextAnchor.MiddleLeft);
            UiFactory.FitTextMultiline(statusLabel, 27);
            Text testLabel = UiFactory.LabelAt(status, "TestNote",
                Localization.T("offer_test_note"), 30, DesignSystem.CoralRed,
                0f, 0f, 44f, 8f, 540f, 38f, TextAnchor.MiddleLeft);
            UiFactory.FitText(testLabel, 22);
            UiFactory.ButtonAt(status, "MySubscriptionButton",
                Localization.T("my_subscriptions"),
                DesignSystem.Hex(0x7C3AED), DesignSystem.SoftWhite,
                1f, 0.5f, -196f, 0f, 330f, 104f, 34,
                () => { PlaySfx("ui_click"); ShowSubscription(); },
                radius: 48);
            y -= 152f;

            // V4 : Lifetime remplace l'ancien annuel (retiré de la vente).
            SubscriptionPlanId[] planIds =
            {
                SubscriptionPlanId.PremiumMonthly,
                SubscriptionPlanId.SeasonPass,
                SubscriptionPlanId.PremiumLifetime,
            };
            foreach (SubscriptionPlanId planId in planIds)
            {
                SubscriptionPlan plan = SubscriptionCatalog.Get(planId);
                if (plan == null) continue;
                bool activePlan = ent.IsPremium && state.Plan == planId;
                RectTransform card = ShopScrollCard(content, "ClubPlan_" + planId, y, 416f,
                    activePlan ? DesignSystem.SuccessGreen : DesignSystem.Hex(0x7C3AED));
                BuildPlanCard(card, plan, activePlan);
                y -= 436f;
            }

            // Pub récompensée quotidienne + gestion TEST (annuler/restaurer).
            y = BuildComparator(content, y - 8f) - 16f;
            RectTransform adCard = ShopScrollCard(content, "ClubAd", y, 128f, DesignSystem.SuccessGreen);
            UiFactory.ButtonAt(adCard, "AdAction",
                Localization.T("ad_offer_daily", RewardedAdService.RemainingToday),
                RewardedAdService.CanWatch
                    ? DesignSystem.SuccessGreen
                    : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f),
                DesignSystem.MidnightNavy, 0.5f, 0.5f, 0f, 0f, 860f, 110f, 40,
                () => RequestRewardedAd(null), radius: 48);
            y -= 148f;
            RectTransform manage = ShopScrollCard(content, "ClubManage", y, 128f,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.7f));
            UiFactory.ButtonAt(manage, "ClubCancel", Localization.T("club_cancel_test"),
                DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                0f, 0.5f, 240f, 0f, 430f, 104f, 34, RequestCancelSubscription, radius: 44);
            UiFactory.ButtonAt(manage, "ClubRestore", Localization.T("club_restore_test"),
                DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                1f, 0.5f, -240f, 0f, 430f, 104f, 34, RestoreSubscriptionTest, radius: 44);
            y -= 148f;
            // Hauteur défilante exacte : statut + 3 cartes + comparateur
            // + pub + gestion, jamais de carte coupée hors zone (agent 5).
            content.sizeDelta = new Vector2(content.sizeDelta.x, -y + 30f);
        }

        /// <summary>Abonnement : confirmation explicite TEST avant activation.</summary>
        private void RequestSubscription(SubscriptionPlan plan, bool withTrial)
        {
            if (_offerModal != null && _offerModal.gameObject.activeSelf) return;
            string planName = Localization.IsFrench ? plan.DisplayNameFr : plan.DisplayNameEn;
            string price = Localization.IsFrench ? plan.PriceLabelFr : plan.PriceLabelEn;
            string[] perks = Localization.IsFrench
                ? SubscriptionCatalog.PerksFr(plan.Id)
                : SubscriptionCatalog.PerksEn(plan.Id);
            // V4 Begin/Confirm : le clic ne crée qu'une confirmation
            // (jeton à usage unique), aucun droit avant confirmation
            // explicite. Annulation = CancelPendingPurchase.
            PurchaseConfirmation pending =
                AdminStore.Subscriptions.BeginPurchase(plan.Id, withTrial);
            if (pending == null)
            {
                PlaySfx("error");
                ShowToast(Localization.T("dev_only_toast"));
                return;
            }
            // Prix, type, renouvellement et résiliation AVANT
            // confirmation (4.0.1) : Lifetime = unique, jamais mensuel.
            string body = Localization.T("club_confirm_body", planName, price)
                + "\n" + (Localization.IsFrench
                    ? plan.TypeLabelFr : plan.TypeLabelEn)
                + " · " + (Localization.IsFrench
                    ? plan.DurationLabelFr : plan.DurationLabelEn)
                + "\n" + (Localization.IsFrench
                    ? plan.RenewalFr : plan.RenewalEn)
                + "\n" + (Localization.IsFrench
                    ? plan.CancellationFr : plan.CancellationEn)
                + "\n✓ " + string.Join("\n✓ ",
                    System.Array.FindAll(perks,
                        p => System.Array.IndexOf(perks, p) < 3));
            // Changement de formule averti (revue économie P1) : si un
            // autre plan est actif, dire explicitement qu'il est remplacé
            // et ce qui est perdu (ex. Club -> Pass : tenues retirées).
            SubscriptionState currentState = AdminStore.Subscriptions.State;
            if (PremiumAccess.IsPremium && currentState.Plan != plan.Id
                && currentState.Plan != SubscriptionPlanId.None)
            {
                SubscriptionPlan currentPlan =
                    SubscriptionCatalog.Get(currentState.Plan);
                string currentName = currentPlan == null ? (Localization.IsFrench ? "Club ELARUSH" : "ELARUSH Club")
                    : (Localization.IsFrench
                        ? currentPlan.DisplayNameFr
                        : currentPlan.DisplayNameEn);
                body += "\n\n⚠ " + Localization.T("club_switch_warning",
                    currentName, planName);
                if (PremiumAccess.IsClub
                    && plan.Id == SubscriptionPlanId.SeasonPass)
                    body += "\n⚠ " + Localization.T(
                        "club_switch_lose_outfits");
            }
            var options = new List<OfferOption>
            {
                Option(withTrial ? Localization.T("club_trial_test")
                        : PlanCtaText(plan) + " · " + price,
                    Localization.T("offer_test_note"),
                    DesignSystem.PremiumGold,
                    () => ActivateSubscriptionTest(plan, withTrial, pending.Token)),
                Option(Localization.T("offer_cancel"), null,
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f),
                    () => AdminStore.Subscriptions.CancelPendingPurchase()),
            };
            options[1].Fg = DesignSystem.SoftWhite;
            ShowOfferModal(planName, body, -1f, null, options,
                Localization.T("offer_free_note"));
        }

        private void ActivateSubscriptionTest(SubscriptionPlan plan, bool withTrial,
            string confirmationToken = null)
        {
            if (_subscriptionInFlight) return;
            _subscriptionInFlight = true;
            try { ActivateSubscriptionTestOnce(plan, withTrial, confirmationToken); }
            finally { _subscriptionInFlight = false; }
        }

        private void ActivateSubscriptionTestOnce(SubscriptionPlan plan, bool withTrial,
            string confirmationToken = null)
        {
            if (!DevTools.Enabled)
            {
                PlaySfx("error");
                ShowToast(Localization.T("dev_only_toast"));
                return;
            }
            // Changement de formule : retirer les anciens grants TEST avant
            // d'appliquer ceux de la nouvelle (ex. Club -> Pass sans tenues).
            AdminStore.RevertPremiumTestGrants();
            BillingResult result = confirmationToken != null
                ? AdminStore.Subscriptions.ConfirmPurchase(
                    confirmationToken, userConfirmed: true)
                : AdminStore.Subscriptions.Subscribe(plan.Id, withTrial);
            if (result.Ok && PremiumAccess.IsPremium) AdminStore.ApplyPremiumTestGrants();
            AdminStore.Audit("shop_subscribe_test", plan.Id + " : " + result.Message);
            PlaySfx(result.Ok ? "purchase" : "error");
            string planName = Localization.IsFrench ? plan.DisplayNameFr : plan.DisplayNameEn;
            ShowToast(result.Ok
                ? Localization.T("club_activated_toast", planName)
                : result.Message);
            RefreshShop();
            RefreshHome();
            RefreshCharacterSelect();
            RefreshBalances();
            if (_overlay == UiOverlay.Subscription) RefreshSubscription();
            if (_overlay == UiOverlay.Profile) RefreshProfile();
        }

        private void RequestCancelSubscription()
        {
            if (!PremiumAccess.IsPremium)
            {
                ShowToast(Localization.T("club_status_free"));
                return;
            }
            var options = new List<OfferOption>
            {
                Option(Localization.T("offer_confirm", "TEST"), null,
                    DesignSystem.CoralRed, () =>
                    {
                        BillingResult result = AdminStore.Subscriptions.Cancel();
                        AdminStore.Audit("shop_cancel_test", result.Message);
                        ShowToast(Localization.T("club_cancelled_toast"));
                        RefreshShop();
                        RefreshHome();
                        if (_overlay == UiOverlay.Subscription)
                            RefreshSubscription();
                    }),
                Option(Localization.T("offer_cancel"), null,
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f), null),
            };
            options[0].Fg = DesignSystem.SoftWhite;
            options[1].Fg = DesignSystem.SoftWhite;
            ShowOfferModal(Localization.T("club_cancel_test"),
                Localization.T("club_cancel_body"), -1f, null, options,
                Localization.T("offer_test_note"));
        }

        private void RestoreSubscriptionTest()
        {
            // Anti double-tap : une restauration par seconde max.
            if (Time.unscaledTime - _lastRestoreAt < 1f) return;
            _lastRestoreAt = Time.unscaledTime;
            BillingResult result = AdminStore.Subscriptions.Restore();
            if (PremiumAccess.IsPremium) AdminStore.ApplyPremiumTestGrants();
            AdminStore.Audit("shop_restore_test", result.Message);
            ShowToast(Localization.T("club_restored_toast", result.Message));
            RefreshShop();
            RefreshHome();
            RefreshBalances();
            if (_overlay == UiOverlay.Subscription) RefreshSubscription();
            if (_overlay == UiOverlay.Profile) RefreshProfile();
        }

        // ==================================================================
        // V4 : Profil + Mon abonnement (superpositions défilantes)
        // Données réelles existantes : SaveManager (stats, records),
        // UiIntegration (héros/tenues/pièces), CircuitCatalog,
        // AdminStore.Subscriptions + PremiumAccess (simulation TEST
        // étiquetée tant que le billing store n'est pas branché).
        // Pseudo/avatar : PlayerPrefs local (aucun champ SaveData
        // n'existe pour eux, SaveManager hors périmètre UI ; à migrer
        // dans la sauvegarde quand le champ existera).
        // Niveau/XP et succès : calculés depuis les stats réelles,
        // formule affichée dans le profil, rien de simulé.
        // ==================================================================
        private InputField _profileNameInput;

        /// <summary>Ouvre le profil par-dessus l'écran courant.</summary>
        public void ShowProfile()
        {
            EnsureBuilt();
            _subscriptionFromProfile = false;
            RefreshProfile(resetScroll: true);
            SetOverlay(UiOverlay.Profile);
        }

        /// <summary>Ouvre « Mon abonnement » par-dessus l'écran courant
        /// (accueil Club, boutique, profil, fin de course : l'écran
        /// dessous et son état sont préservés).</summary>
        public void ShowSubscription()
        {
            EnsureBuilt();
            _subscriptionFromProfile = _overlay == UiOverlay.Profile;
            RefreshSubscription(resetScroll: true);
            SetOverlay(UiOverlay.Subscription);
        }

        private void CloseOverlay()
        {
            if (_overlay == UiOverlay.Subscription && _subscriptionFromProfile)
            {
                _subscriptionFromProfile = false;
                RefreshProfile();
                SetOverlay(UiOverlay.Profile);
                return;
            }
            SetOverlay(UiOverlay.None);
            // Rafraîchir l'écran dessous : pseudo/avatar accueil, bouton
            // CONTINUER fin de course, statut Club boutique.
            if (_current == GameState.Home) RefreshHome();
            else if (_current == GameState.GameOver) RefreshGameOver();
            else if (_current == GameState.Shop) RefreshShop();
            RefreshBalances();
        }

        private void SetOverlay(UiOverlay overlay)
        {
            _overlay = overlay;
            IsOverlayOpen = overlay != UiOverlay.None;
            if (_profileScreen != null)
                _profileScreen.gameObject.SetActive(overlay == UiOverlay.Profile);
            if (_subscriptionScreen != null)
                _subscriptionScreen.gameObject.SetActive(overlay == UiOverlay.Subscription);
            RectTransform active = overlay == UiOverlay.Profile ? _profileScreen
                : overlay == UiOverlay.Subscription ? _subscriptionScreen : null;
            if (active != null && isActiveAndEnabled)
            {
                CanvasGroup group = active.GetComponent<CanvasGroup>();
                if (group != null)
                    StartCoroutine(UiFactory.SlideIn(active, group, 70f, 0.30f));
                active.SetAsLastSibling();
                // Empilement : superposition < pastille retour < toast
                // < modale d'offre (jamais l'inverse).
                if (_gameOverReturnPill != null)
                    _gameOverReturnPill.SetAsLastSibling();
                if (_toast != null) _toast.SetAsLastSibling();
                if (_offerModal != null) _offerModal.SetAsLastSibling();
            }
            UpdateGameOverReturnPill();
        }

        private RectTransform BuildOverlayScreen(string name, string titleKey)
        {
            RectTransform screen = UiFactory.Stretch(_safeRoot, name);
            screen.gameObject.AddComponent<CanvasGroup>();
            // Quasi opaque : à 0,94 le titre et les soldes de l'écran
            // dessous restaient lisibles en fantôme (profil/abonnement).
            UiFactory.Dim(screen, 0.985f);
            UiFactory.TopGradient(screen, 420f, 0.82f);
            UiFactory.BottomGradient(screen, 700f, 0.80f);
            UiFactory.Snowfall(screen, name + "Snow", 14);
            UiFactory.IconButtonAt(screen, "BackButton", "‹",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f),
                DesignSystem.SoftWhite, 0f, 1f, 76f, -82f, 96f, 72,
                () => { PlaySfx("ui_back"); CloseOverlay(); });
            // Titre borné à 640 : le coin haut-droit reste libre pour le
            // badge MODE TEST OWNER (OwnerDashboard, superposition).
            Text title = UiFactory.LabelAt(screen, "Title",
                Localization.T(titleKey), 68, DesignSystem.Hex(0xFFE9A8),
                0.5f, 1f, -40f, -56f, 640f, 100f);
            UiFactory.ApplyDisplay(title, new Color(1f, 0.62f, 0.16f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 4f);
            UiFactory.FitText(title, 38);
            AddBottomNav(screen, "profile");
            screen.gameObject.SetActive(false);
            return screen;
        }

        private void BuildProfileScreen()
        {
            _profileScreen = BuildOverlayScreen("ProfileScreen", "profile_title");
            _profileContent = UiFactory.ScrollViewBetween(_profileScreen,
                "ProfileScroll", 1000f, 250f, 170f, 3400f, out _profileScroll);
            // Navigation au-dessus du défilement.
            Transform nav = _profileScreen.Find("BottomNav");
            if (nav != null) nav.SetAsLastSibling();
        }

        private void BuildSubscriptionScreen()
        {
            _subscriptionScreen = BuildOverlayScreen(
                "SubscriptionScreen", "subscription_title");
            _subscriptionContent = UiFactory.ScrollViewBetween(
                _subscriptionScreen, "SubscriptionScroll", 1000f, 250f, 170f,
                3000f, out _subscriptionScroll);
            Transform nav = _subscriptionScreen.Find("BottomNav");
            if (nav != null) nav.SetAsLastSibling();
        }

        /// <summary>Carte dans un contenu défilant ; avance le curseur.</summary>
        private RectTransform ScrollCard(RectTransform content, string name,
            ref float cursor, float height, Color outline)
        {
            RectTransform card = UiFactory.Rect(content, name, 0.5f, 1f,
                0f, cursor - height * 0.5f, 940f, height);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.96f),
                outline, 44, 4f);
            card.gameObject.AddComponent<UiEntrance>().Configure(
                Mathf.Clamp(-cursor * 0.00008f, 0f, 0.25f), 0.96f, 26f, 0.32f);
            cursor -= height + 26f;
            return card;
        }

        private Text ScrollCardTitle(RectTransform card, string text, Color color)
        {
            Text title = UiFactory.LabelAt(card, "CardTitle", text, 46, color,
                0f, 1f, 44f, -26f, 852f, 58f, TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(title);
            UiFactory.FitText(title, 28);
            UiFactory.AddShadow(title, 0f, -3f, 0.45f);
            return title;
        }

        // ---------------- Données profil ----------------
        private string PlayerName()
        {
            string name = PlayerPrefs.GetString("pnd_player_name", string.Empty);
            return string.IsNullOrEmpty(name)
                ? Localization.T("profile_default_name") : name;
        }

        private bool TrySavePlayerName(string raw)
        {
            string name = (raw ?? string.Empty).Trim();
            bool valid = name.Length >= 3 && name.Length <= 16;
            if (valid)
            {
                foreach (char c in name)
                {
                    if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-' && c != '_')
                    {
                        valid = false;
                        break;
                    }
                }
            }
            if (!valid)
            {
                PlaySfx("error");
                ShowToast(Localization.T("profile_name_invalid"));
                if (_profileNameInput != null) _profileNameInput.text = PlayerName();
                return false;
            }
            // Validation clavier puis tap ENREGISTRER : un seul toast.
            if (name == PlayerPrefs.GetString("pnd_player_name", string.Empty))
                return true;
            PlayerPrefs.SetString("pnd_player_name", name);
            PlayerPrefs.Save();
            PlaySfx("equip");
            ShowToast(Localization.T("profile_saved", name));
            RefreshHome();
            return true;
        }

        private UiCharacterInfo AvatarCharacter()
        {
            _characters = UiIntegration.GetCharacters();
            string id = PlayerPrefs.GetString("pnd_avatar_hero", string.Empty);
            UiCharacterInfo avatar = UiIntegration.FindCharacter(_characters, id);
            if (avatar == null || !avatar.IsOwned) avatar = SelectedCharacter();
            return avatar;
        }

        /// <summary>XP totale depuis les stats réelles (formule affichée).</summary>
        private int PlayerXpTotal()
        {
            int claimed = 0;
            foreach (MissionView mission in MissionViews(daily: true, max: 10))
                if (mission.Claimed) claimed++;
            foreach (MissionView mission in MissionViews(daily: false, max: 10))
                if (mission.Claimed) claimed++;
            long xp = (long)StatInt("TotalRuns", "RunsPlayed", "GamesPlayed") * 50
                + StatInt("TotalDistance", "DistanceTotal") / 10
                + (long)StatInt("TotalGifts", "GiftsCollected") * 5
                + (long)StatInt("TotalStars", "StarsCollected") * 2
                + (long)claimed * 100;
            return (int)Mathf.Clamp(xp, 0, int.MaxValue);
        }

        private int PlayerLevel(out int xpIntoLevel, out int xpForNextLevel)
        {
            int xp = PlayerXpTotal();
            int level = 1;
            int threshold = 500;
            while (xp >= threshold)
            {
                xp -= threshold;
                level++;
                threshold = 500 + (level - 1) * 250;
            }
            xpIntoLevel = xp;
            xpForNextLevel = threshold;
            return level;
        }

        private int UnlockedCircuitCount()
        {
            var unlocked = new HashSet<int>();
            foreach (TrackId track in CircuitCatalog.DisplayOrder)
                if (CircuitCatalog.Get(track).IsFree) unlocked.Add((int)track);
            if (SaveManager.Data.UnlockedCircuits != null)
                foreach (int track in SaveManager.Data.UnlockedCircuits)
                    if (track >= 0 && track < CircuitCatalog.CircuitCount)
                        unlocked.Add(track);
            return unlocked.Count;
        }

        private class AchievementView
        {
            public string TitleKey;
            public string Glyph;
            public int Progress;
            public int Target;
        }

        private List<AchievementView> Achievements()
        {
            return new List<AchievementView>
            {
                new AchievementView { TitleKey = "ach_first_run", Glyph = "▶",
                    Progress = StatInt("TotalRuns", "RunsPlayed", "GamesPlayed"), Target = 1 },
                new AchievementView { TitleKey = "ach_runs10", Glyph = "▶",
                    Progress = StatInt("TotalRuns", "RunsPlayed", "GamesPlayed"), Target = 10 },
                new AchievementView { TitleKey = "ach_best1000", Glyph = "◆",
                    Progress = BestDistance(), Target = 1000 },
                new AchievementView { TitleKey = "ach_distance5000", Glyph = "»",
                    Progress = StatInt("TotalDistance", "DistanceTotal"), Target = 5000 },
                new AchievementView { TitleKey = "ach_gifts100", Glyph = "◆",
                    Progress = StatInt("TotalGifts", "GiftsCollected"), Target = 100 },
                new AchievementView { TitleKey = "ach_stars250", Glyph = "★",
                    Progress = StatInt("TotalStars", "StarsCollected"), Target = 250 },
                new AchievementView { TitleKey = "ach_heroes3", Glyph = "☺",
                    Progress = OwnedHeroCount(), Target = 3 },
                new AchievementView { TitleKey = "ach_circuits5", Glyph = "⚑",
                    Progress = UnlockedCircuitCount(), Target = 5 },
                new AchievementView { TitleKey = "ach_skins6", Glyph = "✓",
                    Progress = OwnedSkinCount(), Target = 6 },
            };
        }

        // ---------------- Écran Profil ----------------
        private void RefreshProfile(bool resetScroll = false)
        {
            if (_profileContent == null) return;
            float scrollPos = resetScroll || _profileScroll == null
                ? 1f : _profileScroll.verticalNormalizedPosition;
            ClearChildren(_profileContent);
            float cursor = -14f;
            UiCharacterInfo avatar = AvatarCharacter();
            UiCharacterInfo selected = SelectedCharacter();
            int xpInto, xpNext;
            int level = PlayerLevel(out xpInto, out xpNext);
            bool premium = PremiumAccess.IsPremium;

            // Identité : avatar, pseudo, niveau/XP, sélection, badge Club.
            RectTransform identity = ScrollCard(_profileContent, "Identity",
                ref cursor, 372f, DesignSystem.PremiumGold);
            RectTransform avatarHost = UiFactory.Rect(identity, "AvatarHost",
                0f, 0.5f, 150f, 0f, 236f, 236f);
            if (avatar != null)
            {
                SkinDef skin = EquippedSkinForKey(avatar.Id);
                UiFactory.HeroPortrait(avatarHost, "Avatar", avatar.Id,
                    skin != null ? skin.Primary : avatar.PrimaryColor,
                    skin != null ? skin.Secondary : avatar.SecondaryColor,
                    skin != null ? skin.Accent : avatar.AccentColor,
                    0.5f, 0.5f, 0f, 0f, 236f,
                    santaBeard: avatar.Id == UiIntegration.SantaId,
                    skinIndex: skin != null ? skin.Index : 0);
            }
            Text name = UiFactory.LabelAt(identity, "PlayerName", PlayerName(),
                64, DesignSystem.SoftWhite, 0f, 1f, 300f, -30f, 420f, 76f,
                TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(name);
            UiFactory.FitText(name, 34);
            UiFactory.AddShadow(name, 0f, -4f, 0.5f);
            UiFactory.Badge(identity, "LevelBadge",
                Localization.T("profile_level", level),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0f, 1f, 398f, -126f, 196f, 60f, 38);
            if (premium)
                UiFactory.Badge(identity, "ClubBadge",
                    PlanBadgeText(),
                    DesignSystem.Hex(0x7C3AED), DesignSystem.SoftWhite,
                    0f, 1f, 660f, -126f, 312f, 60f, 34);
            Text xpLabel = UiFactory.LabelAt(identity, "XpLabel",
                Localization.T("profile_xp", FormatNumber(xpInto),
                    FormatNumber(xpNext))
                + "   ·   " + Localization.T("profile_xp_total",
                    FormatNumber(PlayerXpTotal())),
                36, DesignSystem.PremiumGold, 0f, 1f, 300f, -196f, 596f, 48f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(xpLabel, 24);
            UiGauge xpGauge = UiFactory.ProgressBar(identity, "XpGauge",
                DesignSystem.PremiumGold, 0f, 1f, 598f, -258f, 596f, 30f);
            xpGauge.Set01(xpNext > 0 ? xpInto / (float)xpNext : 1f);
            CircuitDefinition circuit =
                CircuitCatalog.Get(CircuitCatalog.SelectedTrack);
            Text selection = UiFactory.LabelAt(identity, "Selection",
                Localization.T("gameover_selection",
                    selected != null ? selected.DisplayName : string.Empty,
                    Localization.IsFrench ? circuit.NameFr : circuit.NameEn),
                36, DesignSystem.ElectricCyan, 0f, 1f, 300f, -302f, 596f, 48f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(selection, 24);

            // Pseudo modifiable.
            RectTransform pseudo = ScrollCard(_profileContent, "Pseudo",
                ref cursor, 252f,
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f));
            ScrollCardTitle(pseudo, "✎  " + Localization.T("profile_pseudo"),
                DesignSystem.ElectricCyan);
            _profileNameInput = UiFactory.TextInputAt(pseudo, "NameInput",
                Localization.T("profile_pseudo_hint"), PlayerName(),
                0f, 0.5f, 324f, -34f, 560f, 104f, 44, 16,
                value => TrySavePlayerName(value));
            UiFactory.ButtonAt(pseudo, "SaveNameButton",
                Localization.T("profile_save"),
                DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                1f, 0.5f, -196f, -34f, 300f, 104f, 42,
                () => TrySavePlayerName(
                    _profileNameInput != null ? _profileNameInput.text : null),
                radius: 52);

            // Avatar parmi les héros débloqués.
            RectTransform avatarCard = ScrollCard(_profileContent, "AvatarChoice",
                ref cursor, 316f,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f));
            ScrollCardTitle(avatarCard, "☺  " + Localization.T("profile_avatar"),
                DesignSystem.SoftWhite);
            _characters = UiIntegration.GetCharacters();
            float avatarSpacing = _characters.Count > 1
                ? Mathf.Min(184f, 940f / _characters.Count) : 184f;
            float avatarWidth = Mathf.Min(172f, avatarSpacing - 10f);
            for (int i = 0; i < _characters.Count; i++)
            {
                UiCharacterInfo hero = _characters[i];
                bool active = avatar != null && hero.Id == avatar.Id;
                float posX = (i - (_characters.Count - 1) * 0.5f) * avatarSpacing;
                RectTransform chip = UiFactory.Rect(avatarCard, "Avatar_" + hero.Id,
                    0.5f, 0f, posX, 112f, avatarWidth, 196f);
                UiFactory.OutlinePanel(chip, "ChipBg",
                    DesignSystem.WithAlpha(DesignSystem.DeepBlue, active ? 0.98f : 0.82f),
                    active ? DesignSystem.PremiumGold
                        : DesignSystem.WithAlpha(hero.PrimaryColor, 0.7f),
                    34, active ? 7f : 4f);
                UiFactory.HeroPortrait(chip, "ChipAvatar", hero.Id,
                    hero.PrimaryColor, hero.SecondaryColor, hero.AccentColor,
                    0.5f, 1f, 0f, -62f, Mathf.Min(104f, avatarWidth - 24f),
                    santaBeard: hero.Id == UiIntegration.SantaId,
                    skinIndex: HeroPortraitProvider.EquippedSkinIndex(hero.Id));
                Text chipName = UiFactory.LabelAt(chip, "ChipName",
                    hero.IsOwned ? hero.DisplayName : "🔒 " + hero.DisplayName,
                    34, DesignSystem.SoftWhite, 0.5f, 0f, 0f, 34f,
                    avatarWidth - 8f, 42f);
                UiFactory.ApplyButtonFont(chipName);
                UiFactory.FitText(chipName, 22);
                UiCharacterInfo captured = hero;
                UiFactory.TapArea(chip, () =>
                {
                    if (!captured.IsOwned)
                    {
                        PlaySfx("error");
                        ShowToast(Localization.T("profile_avatar_locked",
                            captured.DisplayName));
                        return;
                    }
                    PlayerPrefs.SetString("pnd_avatar_hero", captured.Id);
                    PlayerPrefs.Save();
                    PlaySfx("equip");
                    ShowToast(Localization.T("profile_avatar_saved",
                        captured.DisplayName));
                    RefreshProfile();
                    RefreshHome();
                });
            }

            // Abonnement résumé + accès.
            RectTransform sub = ScrollCard(_profileContent, "SubscriptionSummary",
                ref cursor, 300f, DesignSystem.Hex(0x7C3AED));
            ScrollCardTitle(sub, "♛  " + Localization.T("profile_subscription"),
                DesignSystem.PremiumGold);
            Text subLine = UiFactory.LabelAt(sub, "SubLine",
                SubscriptionSummaryLine(), 38, DesignSystem.SoftWhite,
                0f, 1f, 44f, -96f, 852f, 88f, TextAnchor.UpperLeft, bold: false);
            UiFactory.FitTextMultiline(subLine, 26);
            UiFactory.ButtonAt(sub, "MySubscriptionButton",
                Localization.T("my_subscriptions"),
                DesignSystem.Hex(0x7C3AED), DesignSystem.SoftWhite,
                0.5f, 0f, 0f, 62f, 760f, 96f, 42,
                () => { PlaySfx("ui_click"); ShowSubscription(); }, radius: 48);

            // Statistiques réelles (grille 2 x 4).
            RectTransform stats = ScrollCard(_profileContent, "Stats",
                ref cursor, 852f,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f));
            ScrollCardTitle(stats, "▦  " + Localization.T("profile_stats"),
                DesignSystem.ElectricCyan);
            var rows = new[]
            {
                new[] { "★", Localization.T("stat_best_score"), FormatNumber(BestScore()) },
                new[] { "◆", Localization.T("stat_best_distance"), FormatNumber(BestDistance()) + " m" },
                new[] { "▶", Localization.T("stat_total_runs"), FormatNumber(StatInt("TotalRuns", "RunsPlayed", "GamesPlayed")) },
                new[] { "»", Localization.T("stat_total_distance"), FormatNumber(StatInt("TotalDistance", "DistanceTotal")) + " m" },
                new[] { "◆", Localization.T("stat_total_gifts"), FormatNumber(StatInt("TotalGifts", "GiftsCollected")) },
                new[] { "★", Localization.T("stat_total_stars"), FormatNumber(StatInt("TotalStars", "StarsCollected")) },
                new[] { "☺", Localization.T("stat_heroes"), OwnedHeroCount() + " / " + _characters.Count },
                new[] { "⚑", Localization.T("nav_circuits"), UnlockedCircuitCount() + " / " + CircuitCatalog.CircuitCount },
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float posX = (i % 2 == 0) ? -226f : 226f;
                float posY = -196f - (i / 2) * 158f;
                RectTransform cell = UiFactory.Rect(stats, "StatCell" + i,
                    0.5f, 1f, posX, posY, 428f, 142f);
                UiFactory.Panel(cell, "CellBg",
                    DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.55f), 34);
                Text value = UiFactory.LabelAt(cell, "Value",
                    rows[i][0] + "  " + rows[i][2], 48, DesignSystem.SoftWhite,
                    0.5f, 1f, 0f, -18f, 408f, 62f);
                UiFactory.ApplyButtonFont(value);
                UiFactory.FitText(value, 28);
                Text cellLabel = UiFactory.LabelAt(cell, "Label", rows[i][1],
                    32, DesignSystem.MutedBlue, 0.5f, 1f, 0f, -84f, 408f, 44f);
                UiFactory.FitText(cellLabel, 22);
            }
            Text formula = UiFactory.LabelAt(stats, "XpFormula",
                Localization.T("profile_xp_formula"), 29, DesignSystem.MutedBlue,
                0.5f, 0f, 0f, 18f, 852f, 64f, TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(formula, 22);

            // Succès calculés depuis les stats réelles.
            List<AchievementView> achievements = Achievements();
            RectTransform ach = ScrollCard(_profileContent, "Achievements",
                ref cursor, 132f + achievements.Count * 104f,
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.55f));
            ScrollCardTitle(ach, "★  " + Localization.T("profile_achievements"),
                DesignSystem.PremiumGold);
            for (int i = 0; i < achievements.Count; i++)
            {
                AchievementView item = achievements[i];
                bool done = item.Progress >= item.Target;
                float y = -142f - i * 104f;
                Text glyph = UiFactory.LabelAt(ach, "AchGlyph" + i, item.Glyph,
                    48, done ? DesignSystem.PremiumGold : DesignSystem.MutedBlue,
                    0f, 1f, 44f, y, 72f, 56f);
                UiFactory.AddShadow(glyph, 0f, -3f, 0.45f);
                Text achTitle = UiFactory.LabelAt(ach, "AchTitle" + i,
                    Localization.T(item.TitleKey), 38,
                    done ? DesignSystem.SoftWhite : DesignSystem.MutedBlue,
                    0f, 1f, 128f, y, 500f, 52f, TextAnchor.MiddleLeft);
                UiFactory.FitText(achTitle, 25);
                if (done)
                {
                    UiFactory.Badge(ach, "AchDone" + i,
                        Localization.T("achievement_done"),
                        DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                        1f, 1f, -164f, y - 6f, 240f, 56f, 34);
                }
                else
                {
                    Text progress = UiFactory.LabelAt(ach, "AchProgress" + i,
                        FormatNumber(Mathf.Min(item.Progress, item.Target))
                        + " / " + FormatNumber(item.Target),
                        36, DesignSystem.ElectricCyan,
                        1f, 1f, -44f, y, 240f, 52f, TextAnchor.MiddleRight);
                    UiFactory.FitText(progress, 24);
                }
                UiGauge gauge = UiFactory.ProgressBar(ach, "AchGauge" + i,
                    done ? DesignSystem.PremiumGold : DesignSystem.SuccessGreen,
                    0f, 1f, 378f, y - 62f, 500f, 16f);
                gauge.Set01(item.Target > 0
                    ? item.Progress / (float)item.Target : 1f);
            }

            _profileContent.sizeDelta = new Vector2(0f, -cursor + 30f);
            if (_profileScroll != null)
                _profileScroll.verticalNormalizedPosition =
                    Mathf.Clamp01(scrollPos);
        }

        // ---------------- Données abonnement ----------------
        private string SubscriptionStatusText(SubscriptionState state)
        {
            string key;
            switch (state != null ? state.StatusEnum : SubscriptionStatus.None)
            {
                case SubscriptionStatus.Trial: key = "sub_status_trial"; break;
                case SubscriptionStatus.Active: key = "sub_status_active"; break;
                case SubscriptionStatus.Cancelled: key = "sub_status_cancelled"; break;
                case SubscriptionStatus.GracePeriod: key = "sub_status_grace"; break;
                case SubscriptionStatus.OnHold: key = "sub_status_onhold"; break;
                case SubscriptionStatus.Expired: key = "sub_status_expired"; break;
                case SubscriptionStatus.Refunded: key = "sub_status_refunded"; break;
                case SubscriptionStatus.Revoked: key = "sub_status_revoked"; break;
                default: key = "sub_status_none"; break;
            }
            string text = Localization.T(key);
            if (state != null && state.IsTest && state.Plan != SubscriptionPlanId.None)
                text += " (TEST)";
            return text;
        }

        private static string FormatDateTicks(long ticks)
        {
            if (ticks <= 0) return "—";
            return new DateTime(ticks, DateTimeKind.Utc).ToLocalTime()
                .ToString("dd/MM/yyyy");
        }

        private string CurrentPlanName(SubscriptionState state)
        {
            if (state == null || state.Plan == SubscriptionPlanId.None
                || !PremiumAccess.IsPremium)
                return Localization.T("profile_free_offer");
            SubscriptionPlan plan = SubscriptionCatalog.Get(state.Plan);
            if (plan == null) return Localization.IsFrench ? "Club ELARUSH" : "ELARUSH Club";
            return Localization.IsFrench ? plan.DisplayNameFr : plan.DisplayNameEn;
        }

        private string SubscriptionSummaryLine()
        {
            SubscriptionState state = AdminStore.Subscriptions.State;
            if (!PremiumAccess.IsPremium)
                return Localization.T("subscription_free");
            string line = CurrentPlanName(state) + " · "
                + SubscriptionStatusText(state);
            if (state.CurrentPeriodEndUtcTicks > 0)
                line += "\n" + Localization.T(state.AutoRenew
                    ? "subscription_renews" : "subscription_ends",
                    FormatDateTicks(state.CurrentPeriodEndUtcTicks));
            else
                line += "\n" + Localization.T("subscription_no_end");
            return line;
        }

        // ---------------- Écran Mon abonnement ----------------
        private void RefreshSubscription(bool resetScroll = false)
        {
            if (_subscriptionContent == null) return;
            float scrollPos = resetScroll || _subscriptionScroll == null
                ? 1f : _subscriptionScroll.verticalNormalizedPosition;
            ClearChildren(_subscriptionContent);
            float cursor = -14f;
            SubscriptionState state = AdminStore.Subscriptions.State;
            PremiumEntitlements ent = PremiumAccess.Entitlements;
            bool premium = ent.IsPremium;
            bool simulation = state.IsTest || !premium
                || string.IsNullOrEmpty(state.Source)
                || state.Source == "local-simulation";

            // Offre actuelle : nom, statut, dates, renouvellement, source.
            RectTransform current = ScrollCard(_subscriptionContent, "CurrentPlan",
                ref cursor, 620f, DesignSystem.PremiumGold);
            ScrollCardTitle(current,
                "♛  " + Localization.T("subscription_current"),
                DesignSystem.PremiumGold);
            Text planName = UiFactory.LabelAt(current, "PlanName",
                CurrentPlanName(state), 60, DesignSystem.SoftWhite,
                0f, 1f, 44f, -96f, 852f, 76f, TextAnchor.MiddleLeft);
            UiFactory.ApplyButtonFont(planName);
            UiFactory.FitText(planName, 34);
            UiFactory.AddShadow(planName, 0f, -4f, 0.5f);
            SubscriptionPlan currentPlan = premium
                ? SubscriptionCatalog.Get(state.Plan) : null;
            string details = Localization.T("subscription_status") + " : "
                + SubscriptionStatusText(state);
            if (currentPlan != null)
                details += "\n" + (Localization.IsFrench
                        ? currentPlan.PriceLabelFr : currentPlan.PriceLabelEn)
                    + " · " + (Localization.IsFrench
                        ? currentPlan.TypeLabelFr : currentPlan.TypeLabelEn)
                    + "\n" + (Localization.IsFrench
                        ? currentPlan.RenewalFr : currentPlan.RenewalEn)
                    + "\n" + (Localization.IsFrench
                        ? currentPlan.CancellationFr
                        : currentPlan.CancellationEn);
            if (premium && state.StartedUtcTicks > 0)
                details += "\n" + Localization.T("subscription_started",
                    FormatDateTicks(state.StartedUtcTicks));
            if (premium && state.CurrentPeriodEndUtcTicks > 0)
                details += "\n" + Localization.T(state.AutoRenew
                    ? "subscription_renews" : "subscription_ends",
                    FormatDateTicks(state.CurrentPeriodEndUtcTicks));
            else if (premium)
                details += "\n" + Localization.T("subscription_no_end");
            if (premium)
                details += "\n" + Localization.T(state.AutoRenew
                    ? "subscription_auto_renew_yes"
                    : "subscription_auto_renew_no");
            Text detailLabel = UiFactory.LabelAt(current, "PlanDetails",
                details, 37, DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f),
                0f, 1f, 44f, -182f, 852f, 330f, TextAnchor.UpperLeft, bold: false);
            UiFactory.FitTextMultiline(detailLabel, 27);
            Text source = UiFactory.LabelAt(current, "PlanSource",
                simulation
                    ? Localization.T("subscription_source_test")
                    : Localization.T("subscription_source_store", state.Source),
                33, simulation ? DesignSystem.CoralRed : DesignSystem.SuccessGreen,
                0.5f, 0f, 0f, 24f, 852f, 76f, TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(source, 24);

            // Avantages de l'offre actuelle (ou du Club si gratuit).
            SubscriptionPlanId perksPlan = premium && state.Plan != SubscriptionPlanId.None
                ? state.Plan : SubscriptionPlanId.PremiumMonthly;
            string[] perks = Localization.IsFrench
                ? SubscriptionCatalog.PerksFr(perksPlan)
                : SubscriptionCatalog.PerksEn(perksPlan);
            RectTransform perksCard = ScrollCard(_subscriptionContent, "Perks",
                ref cursor, 108f + perks.Length * 66f,
                DesignSystem.WithAlpha(DesignSystem.SuccessGreen, 0.55f));
            ScrollCardTitle(perksCard,
                "✓  " + Localization.T("subscription_perks"),
                DesignSystem.SuccessGreen);
            for (int i = 0; i < perks.Length; i++)
            {
                Text perk = UiFactory.LabelAt(perksCard, "Perk" + i,
                    "✓  " + perks[i], 37, DesignSystem.SoftWhite,
                    0f, 1f, 44f, -100f - i * 66f, 852f, 58f,
                    TextAnchor.MiddleLeft, bold: false);
                UiFactory.FitText(perk, 24);
            }

            // Gérer AVANT les offres (4.0.1) : restaurer/résilier
            // visibles sans défiler tout le comparateur.
            Text manageTitle = UiFactory.LabelAt(_subscriptionContent,
                "ManageTitle", Localization.T("subscription_manage"), 48,
                DesignSystem.PremiumGold, 0.5f, 1f, 0f, cursor - 34f,
                900f, 64f);
            UiFactory.ApplyButtonFont(manageTitle);
            UiFactory.FitText(manageTitle, 30);
            cursor -= 112f;
            RectTransform manage = ScrollCard(_subscriptionContent, "Manage",
                ref cursor, 292f,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.55f));
            UiFactory.ButtonAt(manage, "RestoreButton",
                Localization.T("subscription_restore") + " (TEST)",
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 1f, 0f, -82f, 820f, 104f, 40,
                () => { PlaySfx("ui_click"); RestoreSubscriptionTest(); },
                radius: 48);
            Button cancel = UiFactory.ButtonAt(manage, "CancelButton",
                Localization.T("subscription_cancel") + " (TEST)",
                premium ? DesignSystem.CoralRed
                    : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.55f),
                DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -210f, 820f, 104f, 38,
                () => { PlaySfx("ui_click"); RequestCancelSubscription(); },
                radius: 48);
            // Résiliation seulement si renouvellement réel (Frost Club) :
            // Pass/Lifetime/gratuit = rien à résilier, bouton inactif.
            cancel.interactable = premium && PremiumAccess.IsClub
                && !PremiumAccess.IsLifetime;

            // Formules : activation TEST confirmée (même flux boutique).
            Text plansTitle = UiFactory.LabelAt(_subscriptionContent, "PlansTitle",
                Localization.T("subscription_plans"), 48, DesignSystem.PremiumGold,
                0.5f, 1f, 0f, cursor - 34f, 900f, 64f);
            UiFactory.ApplyButtonFont(plansTitle);
            UiFactory.FitText(plansTitle, 30);
            cursor -= 112f;
            SubscriptionPlanId[] planIds =
            {
                SubscriptionPlanId.PremiumMonthly,
                SubscriptionPlanId.SeasonPass,
                SubscriptionPlanId.PremiumLifetime,
            };
            foreach (SubscriptionPlanId planId in planIds)
            {
                SubscriptionPlan plan = SubscriptionCatalog.Get(planId);
                if (plan == null) continue;
                bool activePlan = premium && state.Plan == planId;
                RectTransform card = ScrollCard(_subscriptionContent,
                    "Plan_" + planId, ref cursor, 380f,
                    activePlan ? DesignSystem.SuccessGreen
                        : DesignSystem.Hex(0x7C3AED));
                BuildPlanCard(card, plan, activePlan);
            }

            // Comparateur des 3 offres (source unique catalogue).
            cursor = BuildComparator(_subscriptionContent, cursor - 8f) - 16f;

            // Conditions toujours visibles (pas de bouton décoratif).
            RectTransform terms = ScrollCard(_subscriptionContent, "Terms",
                ref cursor, 430f,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f));
            ScrollCardTitle(terms, Localization.T("subscription_conditions"),
                DesignSystem.SoftWhite);
            Text termsBody = UiFactory.LabelAt(terms, "TermsBody",
                Localization.T("subscription_conditions_body"), 34,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.9f),
                0f, 1f, 44f, -96f, 852f, 300f, TextAnchor.UpperLeft, bold: false);
            UiFactory.FitTextMultiline(termsBody, 25);

            _subscriptionContent.sizeDelta = new Vector2(0f, -cursor + 30f);
            if (_subscriptionScroll != null)
                _subscriptionScroll.verticalNormalizedPosition =
                    Mathf.Clamp01(scrollPos);
        }

        // ==================================================================
        // Écran : missions / statistiques
        // ==================================================================
        private void BuildMissionsScreen(RectTransform screen)
        {
            UiFactory.Dim(screen, 0.88f);
            UiFactory.BottomGradient(screen, 900f, 0.6f);
            UiFactory.Snowfall(screen, "MissionsSnow", 22);
            AddHeader(screen, "missions_title", NavigateBackFromSection);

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
            AddBottomNav(screen, _statsTabActive ? "stats" : "missions");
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
            // Pastille active de la navigation 8 sections suit l'onglet
            // Missions/Statistiques (barre reconstruite, badge à jour).
            RectTransform missionsScreen = _missionsContent.parent as RectTransform;
            if (missionsScreen != null)
            {
                Transform oldNav = missionsScreen.Find("BottomNav");
                if (oldNav != null) Destroy(oldNav.gameObject);
                AddBottomNav(missionsScreen, _statsTabActive ? "stats" : "missions");
            }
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
            // Familles V4 : quotidiennes, hebdomadaires, saisonnières,
            // défis, succès + paliers de saison (MissionManager réel).
            MissionManager manager = MissionManager.Instance;
            string[] familyKeys =
            {
                "daily_missions", "mission_weekly", "mission_seasonal",
                "mission_challenges", "mission_achievements", "season_tiers"
            };
            // Libellés courts d'onglet : les clés longues (« Missions du
            // jour », « Hebdomadaires ») étaient écrasées en micro-texte
            // sur 152 px (capture missions 5.0.0).
            string[] familyShort = Localization.IsFrench
                ? new[] { "Jour", "Semaine", "Saison", "Défis", "Succès", "Paliers" }
                : new[] { "Daily", "Weekly", "Season", "Challenges", "Badges", "Tiers" };
            for (int i = 0; i < familyKeys.Length; i++)
            {
                int captured = i;
                bool active = _missionFamily == i;
                UiFactory.ButtonAt(_missionsContent, "MissionFamily" + i,
                    familyShort[i],
                    active ? DesignSystem.ElectricCyan : DesignSystem.DeepBlue,
                    active ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite,
                    0.5f, 0.5f, -400f + i * 160f, 472f, 152f, 92f, 28,
                    () =>
                    {
                        PlaySfx("ui_click");
                        _missionFamily = captured;
                        RefreshMissionsScreen();
                    }, radius: 46);
            }
            // Résumé global (toutes familles réelles).
            int total = 0, completed = 0, inProgress = 0;
            foreach (MissionKind kind in Enum.GetValues(typeof(MissionKind)))
            {
                foreach (Mission mission in manager.MissionsOfKind(kind))
                {
                    total++;
                    if (mission.IsComplete) completed++;
                    else if (mission.Progress > 0) inProgress++;
                }
            }
            if (_missionsSummaryCompleted != null)
                _missionsSummaryCompleted.text = "✓ " + completed + "/" + total;
            if (_missionsSummaryProgress != null)
                _missionsSummaryProgress.text = "↗ " + inProgress + "/" + total;
            if (_missionsSummaryLocked != null)
                _missionsSummaryLocked.text = "○ "
                    + Mathf.Max(0, total - completed - inProgress) + "/" + total;
            if (_missionsResetLabel != null)
                _missionsResetLabel.text = Localization.T("missions_reset_in",
                    MissionsResetCountdown());

            bool tiers = _missionFamily == 5;
            List<Mission> missions = tiers
                ? new List<Mission>()
                : manager.MissionsOfKind((MissionKind)_missionFamily);
            float contentHeight = tiers
                ? 170f + MissionManager.SeasonTierXp.Length * 176f + 170f
                : missions.Count * 162f + 170f;
            ScrollRect missionScroll;
            RectTransform content = UiFactory.ScrollView(_missionsContent,
                "MissionsScroll", 0.5f, 0.5f, 0f, -62f, 1000f, 946f,
                contentHeight, out missionScroll);
            float y = -12f;
            if (tiers)
            {
                Text xpLabel = UiFactory.LabelAt(content, "SeasonXp",
                    Localization.T("season_xp", manager.SeasonXp), 42,
                    DesignSystem.PremiumGold, 0.5f, 1f, 0f, y - 30f, 900f,
                    60f);
                UiFactory.FitText(xpLabel, 28);
                y -= 92f;
                for (int tier = 1; tier <= MissionManager.SeasonTierXp.Length;
                     tier++)
                {
                    int capturedTier = tier;
                    bool reached = manager.SeasonXp
                        >= MissionManager.SeasonTierXp[tier - 1];
                    RectTransform card = ShopScrollCard(content,
                        "SeasonTier" + tier, y, 156f,
                        reached ? DesignSystem.PremiumGold
                            : DesignSystem.WithAlpha(
                                DesignSystem.MutedBlue, 0.5f));
                    Text label = UiFactory.LabelAt(card, "TierLabel",
                        reached
                            ? Localization.T("season_tier_free", tier,
                                MissionManager.SeasonTierFreeStars[tier - 1])
                            : Localization.T("season_tier_locked", tier,
                                MissionManager.SeasonTierXp[tier - 1]),
                        36, DesignSystem.SoftWhite, 0f, 1f, 40f, -24f, 500f,
                        52f, TextAnchor.MiddleLeft);
                    UiFactory.FitText(label, 24);
                    Text premiumLabel = UiFactory.LabelAt(card, "TierPremium",
                        Localization.T("season_tier_premium", tier,
                            MissionManager.SeasonTierPremiumStars[tier - 1]),
                        32, DesignSystem.Hex(0xC4B5FD), 0f, 1f, 40f, -84f,
                        500f, 48f, TextAnchor.MiddleLeft);
                    UiFactory.FitText(premiumLabel, 22);
                    Button freeButton = UiFactory.ButtonAt(card, "ClaimFree",
                        Localization.T("claim",
                            MissionManager.SeasonTierFreeStars[tier - 1]),
                        DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                        1f, 1f, -186f, -46f, 320f, 72f, 34,
                        () => ClaimSeasonTierUi(capturedTier, premium: false),
                        radius: 36);
                    freeButton.interactable = reached;
                    Button premiumButton = UiFactory.ButtonAt(card,
                        "ClaimPremium",
                        Localization.T("claim",
                            MissionManager.SeasonTierPremiumStars[tier - 1]),
                        DesignSystem.Hex(0x7C3AED), DesignSystem.SoftWhite,
                        1f, 0f, -186f, 44f, 320f, 72f, 34,
                        () => ClaimSeasonTierUi(capturedTier, premium: true),
                        radius: 36);
                    premiumButton.interactable = reached
                        && PremiumAccess.HasSeasonPremiumTrack;
                    y -= 176f;
                }
            }
            else
            {
                foreach (Mission mission in missions)
                {
                    Mission captured = mission;
                    var view = new MissionView
                    {
                        Id = mission.Id,
                        Title = mission.Title(Localization.IsFrench
                            ? "fr" : "en")
                            + (mission.PremiumOnly ? "  ♛" : ""),
                        Target = mission.Target,
                        Progress = mission.Progress,
                        Reward = mission.RewardStars,
                        Daily = mission.Kind == MissionKind.Daily,
                        Claimed = mission.Claimed,
                        Real = true,
                    };
                    // Ligne réutilisée dans le contenu défilant : la
                    // carte est ancrée haut du contenu (y négatif).
                    RectTransform rowHost = UiFactory.Rect(content,
                        "MissionRowHost_" + mission.Id, 0.5f, 1f, 0f,
                        y - 69f, 1000f, 138f);
                    BuildMissionRow(rowHost, view, 0f);
                    y -= 162f;
                    if (captured.PremiumOnly
                        && !PremiumAccess.HasSeasonPremiumTrack
                        && captured.IsComplete && !captured.Claimed)
                    {
                        // Réclamation premium verrouillée : le bouton
                        // RÉCUPÉRER mène à l'abonnement, aucun crédit.
                    }
                }
            }
            UiFactory.ButtonAt(content, "DailyAdButton",
                Localization.T("ad_offer_daily",
                    RewardedAdService.RemainingToday),
                RewardedAdService.CanWatch
                    ? DesignSystem.SuccessGreen
                    : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.65f),
                DesignSystem.MidnightNavy, 0.5f, 1f, 0f, y - 62f, 860f,
                104f, 40, () => RequestRewardedAd(null), radius: 48);
        }

        private void ClaimSeasonTierUi(int tier, bool premium)
        {
            int granted = MissionManager.Instance.ClaimSeasonTier(tier, premium);
            if (granted > 0)
            {
                PlaySfx("claim");
                Haptics.Vibrate();
                ShowToast("★ +" + granted);
            }
            else
            {
                PlaySfx("error");
                if (premium && !PremiumAccess.HasSeasonPremiumTrack)
                    ShowSubscription();
            }
            RefreshMissionsScreen();
            RefreshBalances();
        }

        private void BuildMissionRow(RectTransform host, MissionView mission, float posY)
        {
            int progress = mission.Progress;
            bool done = mission.Done;
            bool claimed = mission.Claimed;

            RectTransform card = UiFactory.Rect(host, "Mission_" + mission.Id, 0.5f, 0.5f, 0f, posY, 960f, 138f);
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
            string claimKey = (mission.Daily ? "d:" : "w:") + mission.Id;
            if (_claimedMissionKeys.Contains(claimKey)) return;
            _claimedMissionKeys.Add(claimKey);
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
                int coins = MissionCoinReward(mission); // déjà créditées par MissionManager.Claim (anti-double)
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

            // Options de confidentialité UMP (pubs) : bouton masqué par
            // défaut, affiché dans ShowScreen si UMP l'exige (RGPD).
            _privacyOptionsButton = UiFactory.ButtonAt(screen,
                "PrivacyOptionsButton",
                Localization.T("privacy_options"),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f),
                DesignSystem.ElectricCyan,
                0.5f, 0f, 0f, 372f, 780f, 104f, 42,
                () =>
                {
                    PlaySfx("ui_click");
                    RewardedAdService.ShowPrivacyOptions();
                }, radius: 52);
            _privacyOptionsButton.gameObject.SetActive(false);

            UiFactory.LabelAt(screen, "Version",
                "ELARUSH — Endless Runner · v" + Application.version,
                36, DesignSystem.MutedBlue,
                0.5f, 0f, 0f, 260f, 800f, 56f);
            AddBottomNav(screen, "settings");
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
                    0f, 0.5f, 96f, y, 104f, santaBeard: hero.Id == UiIntegration.SantaId,
                    skinIndex: HeroPortraitProvider.EquippedSkinIndex(hero.Id));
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

            // Countdown super-pouvoirs : pile de lignes (une par pouvoir
            // actif, voir champs PowerRow*). Lignes pré-construites
            // inactives : zéro création pendant la course.
            _hudPowerUpStack = UiFactory.Rect(screen, "PowerUpCountdownStack",
                0.5f, 1f, PowerStackCenterX, -PowerRowTop, PowerRowWidth, 0f);
            _powerUpGroup = PriorityGroup(_hudPowerUpStack);
            _powerRows.Clear();
            for (int i = 0; i < PowerRowMax; i++)
                _powerRows.Add(BuildPowerCountdownRow(_hudPowerUpStack, i));
            _hudPowerUpStack.gameObject.SetActive(false);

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
            _hudPortraitHost = UiFactory.Rect(screen, "HudHeroPortrait", 1f, 0f, -364f, 186f, 124f, 124f);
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
            int distanceM = Mathf.FloorToInt(distance);
            if (distanceM != _lastHudDistanceM)
            {
                _lastHudDistanceM = distanceM;
                _hudDistance.text = Localization.T("distance_m", FormatNumber(distanceM));
            }
            if (gifts != _lastHudGifts)
            {
                _lastHudGifts = gifts;
                _hudGifts.text = FormatNumber(gifts);
            }
            if (stars != _lastHudStars)
            {
                _lastHudStars = stars;
                _hudStars.text = FormatNumber(stars);
            }
            if (_hudCoins != null && UiIntegration.Coins != _lastHudCoins)
            {
                _lastHudCoins = UiIntegration.Coins;
                _hudCoins.text = FormatNumber(_lastHudCoins);
            }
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
                int chargePct = Mathf.RoundToInt(charge * 100f);
                string abilityText = ready && hero != null
                    ? AbilityShortName(hero)
                    : (chargePct != _lastHudChargePct
                        ? Localization.T("ability_charge", chargePct)
                        : _lastHudAbilityText);
                // Prêt : invalider le % pour forcer le reformatage au retour charge.
                _lastHudChargePct = ready ? -1 : chargePct;
                if (abilityText != _lastHudAbilityText)
                {
                    _lastHudAbilityText = abilityText;
                    _abilityChargeLabel.text = abilityText;
                }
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
            if (distance < _lastDistance - 1f)
            {
                _lastZone = 0; // nouvelle course
                ClearPowerCountdown();
            }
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

        /// <summary>Une ligne countdown : icône + nom + jauge + secondes.</summary>
        private PowerCountdownRow BuildPowerCountdownRow(RectTransform stack, int index)
        {
            RectTransform bar = UiFactory.FrozenGlassPanel(stack,
                "PowerCountdown" + index, 0.5f, 1f, 0f,
                -(PowerRowHeight * 0.5f + index * PowerRowPitch),
                PowerRowWidth, PowerRowHeight, 38);
            RectTransform icon = UiFactory.Rect(bar, "PowerIcon",
                0f, 0.5f, 40f, 4f, 62f, 62f);
            var row = new PowerCountdownRow { Root = bar };
            row.IconBg = icon.gameObject.AddComponent<Image>();
            row.IconBg.sprite = UiFactory.CircleSprite();
            row.IconBg.color = DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.40f);
            row.IconBg.raycastTarget = false;
            row.Glyph = UiFactory.Label(icon, "PowerGlyph", "★", 38, DesignSystem.SoftWhite);
            UiFactory.AddShadow(row.Glyph, 0f, -3f, 0.45f);
            row.Name = UiFactory.LabelAt(bar, "PowerName", string.Empty, 36,
                DesignSystem.SoftWhite, 0f, 1f, 84f, -8f, 292f, 44f,
                TextAnchor.MiddleLeft);
            UiFactory.FitText(row.Name, 24);
            UiFactory.AddShadow(row.Name, 0f, -3f, 0.45f);
            row.Gauge = UiFactory.ProgressBar(bar, "PowerGauge",
                DesignSystem.ElectricCyan, 0f, 0f, 230f, 14f, 292f, 16f);
            // Secondes en GROS (56, police bouton) : lisibles en course,
            // boîte réservée 132 de large, jamais sur le nom (fin 376).
            row.Time = UiFactory.LabelAt(bar, "PowerTime", string.Empty, 56,
                DesignSystem.PremiumGold, 1f, 0.5f, -16f, 0f, 132f, 68f,
                TextAnchor.MiddleRight);
            UiFactory.ApplyButtonFont(row.Time);
            UiFactory.AddShadow(row.Time, 0f, -3f, 0.45f);
            bar.gameObject.SetActive(false);
            return row;
        }

        private void ClearPowerCountdown()
        {
            _powerPeak.Clear();
            _powerZeroUntil.Clear();
            _powerSeen.Clear();
            _powerList.Clear();
        }

        /// <summary>
        /// Ajoute/fusionne un pouvoir actif dans la collecte du frame.
        /// Même clé vue deux fois (manager + timer joueur) : on garde le
        /// temps restant le plus long, jamais un doublon de ligne.
        /// </summary>
        private void UpsertPowerCountdown(string key, string glyph,
            string nameFr, string nameEn, Color color,
            float remaining, float duration, int priority)
        {
            if (string.IsNullOrEmpty(key) || remaining <= 0.001f) return;
            UiPowerUpState state;
            if (!_powerStates.TryGetValue(key, out state))
            {
                state = new UiPowerUpState { Key = key };
                _powerStates[key] = state;
            }
            if (_powerSeen.Contains(key))
            {
                state.RemainingSeconds = Mathf.Max(state.RemainingSeconds, remaining);
                state.DurationSeconds = Mathf.Max(state.DurationSeconds, duration);
            }
            else
            {
                _powerSeen.Add(key);
                state.Glyph = glyph;
                state.NameFr = nameFr;
                state.NameEn = nameEn;
                state.Color = color;
                state.RemainingSeconds = remaining;
                state.DurationSeconds = Mathf.Max(duration, remaining);
                _powerPriority[key] = priority;
                _powerZeroUntil.Remove(key);
            }
            float peak;
            _powerPeak.TryGetValue(key, out peak);
            _powerPeak[key] = Mathf.Max(peak,
                Mathf.Max(state.RemainingSeconds, state.DurationSeconds));
        }

        private void UpsertFrostPower(FrostPowerUpType type, float remaining,
            float duration, int priority)
        {
            if (type == FrostPowerUpType.None
                || type == FrostPowerUpType.MysteryGift
                || type == FrostPowerUpType.Resurrection) return;
            UpsertPowerCountdown(type.ToString(), FrostPowerUpGlyph(type),
                PowerUpManager.DisplayNameFr(type),
                PowerUpManager.DisplayNameEn(type),
                PowerUpManager.IconColor(type), remaining, duration, priority);
        }

        private static bool IsVehiclePower(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.Hoverboard:
                case FrostPowerUpType.JetpackPlane:
                case FrostPowerUpType.Scooter:
                case FrostPowerUpType.Skate:
                case FrostPowerUpType.Moto:
                case FrostPowerUpType.FlyingVehicle:
                case FrostPowerUpType.Jetpack:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Collecte TOUS les pouvoirs actifs : énumération complète du
        /// PowerUpManager (GetActiveAt, avion compris), fusionnée avec les
        /// timers PlayerController (pouvoir héros bouclier/aimant/dash et
        /// prolongations véhicule), puis provider/poussé en appoint.
        /// Résurrection (charge, pas de timer) et cadeau mystère
        /// (instantané) n'ont pas de countdown, par nature.
        /// </summary>
        private void CollectPowerCountdowns()
        {
            _powerSeen.Clear();
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null)
            {
                for (int i = 0; i < powerUps.ActiveCount; i++)
                {
                    FrostPowerUpType type;
                    float remaining, duration;
                    if (powerUps.GetActiveAt(i, out type, out remaining, out duration))
                        UpsertFrostPower(type, remaining, duration,
                            IsVehiclePower(type) ? 0 : 1);
                }
            }
            if (_game != null && _game.Player != null)
            {
                PlayerController player = _game.Player;
                // Timers fusionnés max(manager, joueur) par les getters :
                // couvre le pouvoir héros (bouclier Niko/Arsalan, aimant
                // Zia/Elaphe) même sans ramassage du même type.
                UpsertFrostPower(FrostPowerUpType.IceShield,
                    player.ShieldRemaining, player.ShieldRemaining, 1);
                UpsertFrostPower(FrostPowerUpType.Magnet,
                    player.MagnetRemaining, player.MagnetRemaining, 1);
                UpsertFrostPower(FrostPowerUpType.SuperJump,
                    player.BootsRemaining, player.BootsRemaining, 1);
                UpsertFrostPower(FrostPowerUpType.ScoreX2,
                    player.ScoreX2Remaining, player.ScoreX2Remaining, 1);
                UpsertFrostPower(FrostPowerUpType.ChristmasRocket,
                    player.RocketRemaining, player.RocketRemaining, 1);
                UpsertFrostPower(FrostPowerUpType.Invincibility,
                    player.InvincibilityRemaining, player.InvincibilityRemaining, 1);
                UpsertFrostPower(FrostPowerUpType.Hoverboard,
                    player.HoverboardRemaining, player.HoverboardRemaining, 0);
                // Avion / véhicule volant / jetpack : le type RÉELLEMENT
                // piloté, avec son timer joueur (prolongé en vol).
                if (player.FlightVehicleType != FrostPowerUpType.None)
                    UpsertFrostPower(player.FlightVehicleType,
                        player.JetRemaining, player.JetRemaining, 0);
                if (player.GroundVehicleType != FrostPowerUpType.None)
                    UpsertFrostPower(player.GroundVehicleType,
                        player.GroundVehicleRemaining,
                        player.GroundVehicleRemaining, 0);
                UpsertFrostPower(FrostPowerUpType.DoubleJump,
                    player.DoubleJumpRemaining, player.DoubleJumpRemaining, 1);
                UpsertFrostPower(FrostPowerUpType.SlowTime,
                    player.SlowTimeRemaining, player.SlowTimeRemaining, 1);
                UpsertFrostPower(FrostPowerUpType.Turbo,
                    player.TurboRemaining, player.TurboRemaining, 1);
                // Dash/sprint héros (Amira/Elaphe) : hors PowerUpManager.
                if (player.SprintRemaining > 0.001f)
                {
                    UiCharacterInfo hero = SelectedCharacter();
                    UpsertPowerCountdown("hero_sprint",
                        hero != null ? hero.PowerGlyph : "»",
                        hero != null ? hero.PowerNameFr : "Dash",
                        hero != null ? hero.PowerNameEn : "Dash",
                        hero != null ? hero.AccentColor : DesignSystem.CoralRed,
                        player.SprintRemaining, player.SprintRemaining, 1);
                }
            }
            // Appoint : provider branché / état poussé, sans doublon si le
            // même pouvoir est déjà collecté (clé type ou id catalogue).
            UiPowerUpState extra = null;
            if (UiIntegration.PowerUps != null)
            {
                try
                {
                    UiPowerUpState provided;
                    if (UiIntegration.PowerUps.TryGetActivePowerUp(out provided)
                        && provided != null && provided.RemainingSeconds > 0.001f)
                        extra = provided;
                }
                catch { /* appoint seulement */ }
            }
            if (extra == null && _pushedPowerUp != null
                && Time.unscaledTime < _pushedPowerUpUntil)
            {
                _pushedPowerUp.RemainingSeconds =
                    Mathf.Max(0f, _pushedPowerUpUntil - Time.unscaledTime);
                extra = _pushedPowerUp;
            }
            if (extra != null && !string.IsNullOrEmpty(extra.Key))
            {
                bool duplicate = false;
                foreach (string seen in _powerSeen)
                    if (string.Equals(seen, extra.Key,
                            StringComparison.OrdinalIgnoreCase))
                    { duplicate = true; break; }
                if (!duplicate)
                    UpsertPowerCountdown(extra.Key, extra.Glyph,
                        extra.NameFr, extra.NameEn, extra.Color,
                        extra.RemainingSeconds, extra.DurationSeconds, 2);
            }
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
                case FrostPowerUpType.Scooter: return "◉";
                case FrostPowerUpType.Skate: return "≋";
                case FrostPowerUpType.Moto: return "⬢";
                case FrostPowerUpType.FlyingVehicle: return "✈";
                case FrostPowerUpType.Jetpack: return "▲";
                case FrostPowerUpType.DoubleJump: return "↑";
                case FrostPowerUpType.SlowTime: return "●";
                case FrostPowerUpType.Resurrection: return "♥";
                case FrostPowerUpType.Turbo: return "»";
                default: return "★";
            }
        }

        /// <summary>
        /// Affiche la pile countdown : véhicules d'abord (avion toujours
        /// visible), puis fin la plus proche. Secondes = plafond du temps
        /// restant (15,0 -> « 15s », …, 0,2 -> « 1s »), puis « 0s »
        /// maintenu 0,65 s à l'expiration/consommation avant disparition.
        /// Bannière zone et bannière événement sont repoussées sous la
        /// pile : aucun chevauchement, quelle que soit la taille d'écran
        /// (ancrage haut + safe area, comme le reste du HUD).
        /// </summary>
        private void RefreshHudPowerUp()
        {
            if (_hudPowerUpStack == null) return;
            _powerList.Clear();
            if (_current == GameState.Playing)
            {
                CollectPowerCountdowns();
                float now = Time.unscaledTime;
                foreach (KeyValuePair<string, UiPowerUpState> pair in _powerStates)
                {
                    UiPowerUpState state = pair.Value;
                    if (_powerSeen.Contains(pair.Key))
                    {
                        _powerList.Add(state);
                        continue;
                    }
                    float peak;
                    if (!_powerPeak.TryGetValue(pair.Key, out peak) || peak <= 0f)
                        continue;
                    float zeroUntil;
                    if (!_powerZeroUntil.TryGetValue(pair.Key, out zeroUntil))
                    {
                        // Vient d'expirer (ou d'être consommé) : montrer 0.
                        zeroUntil = now + PowerZeroHoldSeconds;
                        _powerZeroUntil[pair.Key] = zeroUntil;
                    }
                    if (now < zeroUntil)
                    {
                        state.RemainingSeconds = 0f;
                        _powerList.Add(state);
                    }
                    else
                    {
                        _powerPeak.Remove(pair.Key);
                        _powerZeroUntil.Remove(pair.Key);
                    }
                }
                _powerList.Sort((a, b) =>
                {
                    int pa, pb;
                    _powerPriority.TryGetValue(a.Key, out pa);
                    _powerPriority.TryGetValue(b.Key, out pb);
                    if (pa != pb) return pa.CompareTo(pb);
                    return a.RemainingSeconds.CompareTo(b.RemainingSeconds);
                });
            }
            else
            {
                ClearPowerCountdown();
            }

            int shown = Mathf.Min(_powerList.Count, _powerRows.Count);
            _hudPowerUpStack.gameObject.SetActive(shown > 0);
            for (int i = 0; i < _powerRows.Count; i++)
            {
                PowerCountdownRow row = _powerRows[i];
                if (i >= shown)
                {
                    row.Root.gameObject.SetActive(false);
                    row.Key = null;
                    row.LastSec = -1;
                    row.LastName = null;
                    continue;
                }
                UiPowerUpState state = _powerList[i];
                row.Root.gameObject.SetActive(true);
                row.Root.anchoredPosition = new Vector2(0f,
                    -(PowerRowHeight * 0.5f + i * PowerRowPitch));
                if (row.Key != state.Key)
                {
                    row.Key = state.Key;
                    row.LastSec = -1;
                    row.LastName = null;
                    row.Glyph.text = state.Glyph;
                    row.IconBg.color =
                        DesignSystem.WithAlpha(state.Color, 0.40f);
                    row.Gauge.SetColor(state.Color);
                }
                if (row.LastName != state.Name)
                {
                    row.LastName = state.Name;
                    row.Name.text = state.Name;
                }
                float peak;
                _powerPeak.TryGetValue(state.Key, out peak);
                row.Gauge.Set01(peak > 0.01f
                    ? Mathf.Clamp01(state.RemainingSeconds / peak) : 0f,
                    instant: true);
                int sec = Mathf.CeilToInt(Mathf.Max(0f, state.RemainingSeconds));
                if (sec != row.LastSec)
                {
                    row.LastSec = sec;
                    row.Time.text = sec + "s";
                }
                bool urgent = sec <= 3;
                if (urgent != row.Urgent)
                {
                    row.Urgent = urgent;
                    row.Time.color = urgent
                        ? DesignSystem.CoralRed : DesignSystem.PremiumGold;
                }
            }

            // Bannière/événement sous la pile (base -672 inchangée si la
            // pile tient au-dessus, cas 1-2 pouvoirs).
            float stackBottom = shown > 0
                ? PowerRowTop + shown * PowerRowHeight
                    + (shown - 1) * (PowerRowPitch - PowerRowHeight)
                : 0f;
            if (_banner != null)
            {
                float centerY = -Mathf.Max(-BannerBaseCenterY,
                    stackBottom + 16f + 56f);
                _banner.anchoredPosition =
                    new Vector2(_banner.anchoredPosition.x, centerY);
            }
            if (_eventBanner != null)
            {
                float centerY = -Mathf.Max(-BannerBaseCenterY,
                    stackBottom + 16f + 70f);
                _eventBanner.anchoredPosition =
                    new Vector2(_eventBanner.anchoredPosition.x, centerY);
            }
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
            // Countdown pouvoirs : quasi pleine opacité même en alerte
            // critique (exigence Mustapha : secondes toujours lisibles).
            float powerUp = _chaserCritical ? 0.92f : 1f;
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
                string chaserText = "⚠ " + Localization.T(key)
                    + (state.DistanceMeters > 0f
                        ? "  ·  " + FormatNumber(Mathf.RoundToInt(state.DistanceMeters)) + " m"
                        : string.Empty);
                if (chaserText != _lastHudChaserText)
                {
                    _lastHudChaserText = chaserText;
                    _hudChaserLabel.text = chaserText;
                }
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

            // Carte 900x1296 (4.0.1) : contenu réel ~1224 de haut,
            // plus les ~280 de vide de l'ancienne carte 1500. Ancrée
            // bas, échelle/position par ApplyResponsiveLayouts.
            RectTransform card = UiFactory.Rect(screen, "GameOverCard", 0.5f, 0f, 0f, 1084f, 900f, 1296f);
            _goCard = card;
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
            // Héros + circuit de la course (zone libre à gauche de
            // l'avatar) : la sélection préservée est visible, y compris
            // après un détour boutique/missions/abonnement.
            _goSelectionLabel = UiFactory.LabelAt(card, "SelectionLabel",
                string.Empty, 36, DesignSystem.ElectricCyan,
                0f, 1f, 36f, -52f, 300f, 110f, TextAnchor.UpperLeft);
            UiFactory.ApplyButtonFont(_goSelectionLabel);
            UiFactory.FitTextMultiline(_goSelectionLabel, 24);
            UiFactory.AddShadow(_goSelectionLabel, 0f, -3f, 0.45f);

            Text title = UiFactory.LabelAt(card, "GameOverTitle", Localization.T("game_over_title"), 78,
                DesignSystem.Hex(0xFFE9A8), 0.5f, 1f, 0f, -228f, 840f, 92f);
            UiFactory.ApplyDisplay(title, new Color(1f, 0.58f, 0.20f, 1f),
                DesignSystem.WithAlpha(DesignSystem.Hex(0x6E3800), 0.95f), 4.5f);
            UiFactory.FitText(title, 44);
            _goCause = UiFactory.LabelAt(card, "CrashCause", Localization.T("crash_default"), 40,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.78f),
                0.5f, 1f, 0f, -318f, 820f, 64f, TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(_goCause, 28);
            _goSignature = UiFactory.LabelAt(card, "HeroSignature", string.Empty, 38,
                DesignSystem.PremiumGold, 0.5f, 1f, 0f, -388f, 820f, 48f);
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
            // Stats dans la carte 900 : centres ±332/±111, hôtes 208
            // => bords à ±436 (marge 14), écarts 13 entre cartes.
            _goRecord = AddGameOverStat(card, Localization.T("record_label"), -332f);
            _goDistance = AddGameOverStat(card, Localization.T("distance_label"), -111f);
            _goGifts = AddGameOverStat(card, Localization.T("gifts_won"), 111f);
            _goStars = AddGameOverStat(card, Localization.T("stars_won"), 332f);

            // Missions du jour (progression après la course)
            _goMissionsHost = UiFactory.Rect(card, "GameOverMissions", 0.5f, 1f, 0f, -1096f, 820f, 236f);

            // CONTINUER 2 lignes (4.0.1) : ligne 1 action + coût,
            // ligne 2 continuations restantes. Avant, tout sur une
            // ligne débordait des deux côtés du bouton vert (Redmi).
            _continueButton = UiFactory.ButtonAt(screen, "ContinueButton",
                Localization.T("continue_stars", ContinueCostValue),
                DesignSystem.SuccessGreen, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 472f, 880f, 148f, 56, ContinueWithStars, radius: 64);
            Text continueLabel = _continueButton.GetComponentInChildren<Text>();
            if (continueLabel != null)
            {
                continueLabel.lineSpacing = 0.95f;
                continueLabel.rectTransform.offsetMin = new Vector2(32f, 10f);
                continueLabel.rectTransform.offsetMax = new Vector2(-32f, -10f);
            }
            // Pub récompensée volontaire +25 étoiles (TEST, confirmation
            // explicite, jamais forcée) : aide à payer le Continuer.
            _gameOverAdButton = UiFactory.ButtonAt(screen, "GameOverAdButton",
                Localization.T("ad_offer"),
                DesignSystem.Hex(0x1D3A66), DesignSystem.SuccessGreen,
                0.5f, 0f, 0f, 332f, 880f, 96f, 42,
                () => RequestRewardedAd(null), radius: 44);

            _goReplayButton = UiFactory.ButtonAt(screen, "ReplayButton", "↻  " + Localization.T("replay"),
                DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 0f, -242f, 160f, 460f, 132f, 58, StartRun, radius: 64);
            // Fond opaque : le cyan à 22 % laissait transparaître les
            // panneaux du monde (« SAUTE ») et rendait ACCUEIL illisible.
            _goHomeButton = UiFactory.ButtonAt(screen, "GameOverHomeButton", "⌂  " + Localization.T("home"),
                DesignSystem.Hex(0x1D3A66), DesignSystem.ElectricCyan,
                0.5f, 0f, 242f, 160f, 460f, 132f, 58, QuitToHome, radius: 64);
            // Boutons au premier plan de l'écran : rien (carte, voile)
            // ne peut masquer REJOUER/ACCUEIL.
            _continueButton.transform.SetAsLastSibling();
            _gameOverAdButton.transform.SetAsLastSibling();
            _goReplayButton.transform.SetAsLastSibling();
            _goHomeButton.transform.SetAsLastSibling();
        }

        private Text AddGameOverStat(RectTransform card, string label, float posX)
        {
            RectTransform host = UiFactory.Rect(card, "Stat_" + label, 0.5f, 1f, posX, -892f, 208f, 156f);
            UiFactory.Panel(host, "Bg", DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.55f), 36);
            Text value = UiFactory.LabelAt(host, "Value", "0", 54, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -44f, 200f, 66f);
            UiFactory.ApplyButtonFont(value);
            UiFactory.FitText(value, 30);
            UiFactory.AddShadow(value, 0f, -3f, 0.45f);
            Text statLabel = UiFactory.LabelAt(host, "Label", label, 29, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -114f, 200f, 40f, TextAnchor.UpperCenter);
            UiFactory.FitText(statLabel, 20);
            UiEntrance entrance = host.gameObject.AddComponent<UiEntrance>();
            entrance.Delay = 0.45f + (posX + 332f) / 221f * 0.09f;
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
            if (_goSelectionLabel != null && heroInfo != null)
            {
                CircuitDefinition goCircuit =
                    CircuitCatalog.Get(CircuitCatalog.SelectedTrack);
                _goSelectionLabel.text = heroInfo.DisplayName + "\n"
                    + goCircuit.Glyph + " " + (Localization.IsFrench
                        ? goCircuit.NameFr : goCircuit.NameEn);
            }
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
                ContinueOffer goOffer = _game != null
                    ? _game.CurrentContinueOffer()
                    : ContinuePolicy.Evaluate(0, 0, 0,
                        PremiumAccess.IsPremium, StarBalance(),
                        RewardedAdService.CanWatch);
                bool canContinue = goOffer.CanContinue;
                _continueButton.gameObject.SetActive(true);
                // Reste cliquable (toast explicatif) mais visuellement grisé si pas assez d'étoiles.
                _continueButton.interactable = true;
                Image continueBg = _continueButton.targetGraphic as Image;
                if (continueBg != null)
                    continueBg.color = canContinue ? DesignSystem.SuccessGreen
                        : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.55f);
                Text label = _continueButton.GetComponentInChildren<Text>();
                if (label != null)
                {
                    // 2 lignes contenues dans le bouton (auto-fit par
                    // ligne + hauteur) : jamais le débordement 4.0.0.
                    label.text = goOffer.RemainingContinues <= 0
                        ? Localization.T("continue_limit_reached",
                            goOffer.ContinuesUsed, goOffer.MaxContinues)
                        : Localization.T("continue_stars", goOffer.StarCost)
                            + "\n" + Localization.T("continue_remaining",
                                goOffer.ContinuesUsed, goOffer.MaxContinues)
                            + (canContinue ? ""
                                : " · " + Localization.T("not_enough_stars"));
                    label.color = canContinue ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite;
                    UiFactory.SetFitMaxSize(label, canContinue ? 56 : 44);
                }
            }

            if (_gameOverAdButton != null)
            {
                Text adLabel = _gameOverAdButton.GetComponentInChildren<Text>();
                if (adLabel != null)
                    adLabel.text = RewardedAdService.CanWatch
                        ? Localization.T("ad_offer") + " (" + RewardedAdService.RemainingToday + ")"
                        : Localization.T("ad_limit_continue_paid");
                _gameOverAdButton.interactable = RewardedAdService.CanWatch;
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

            // Pastille retour fin de course (V4) : visible pendant un
            // détour boutique/missions/circuits depuis le CONTINUER,
            // dans la bande libre au-dessus de la navigation.
            _gameOverReturnPill = UiFactory.Rect(_safeRoot, "GameOverReturnPill",
                0.5f, 0f, 0f, 198f, 760f, 64f);
            UiFactory.OutlinePanel(_gameOverReturnPill, "PillBg",
                DesignSystem.WithAlpha(DesignSystem.SuccessGreen, 0.94f),
                DesignSystem.PremiumGold, 32, 4f);
            Text returnLabel = UiFactory.Label(_gameOverReturnPill, "Label",
                Localization.T("gameover_return"), 38, DesignSystem.MidnightNavy);
            UiFactory.ApplyButtonFont(returnLabel);
            returnLabel.rectTransform.offsetMin = new Vector2(24f, 4f);
            returnLabel.rectTransform.offsetMax = new Vector2(-24f, -4f);
            UiFactory.FitText(returnLabel, 24);
            UiFactory.TapArea(_gameOverReturnPill, () =>
            {
                PlaySfx("ui_click");
                ReturnToGameOver();
            });
            _gameOverReturnPill.gameObject.SetActive(false);

            // Modale proposition/confirmation (3.1) : voile bloquant +
            // carte reconstruite à chaque affichage (ShowOfferModal).
            _offerModal = UiFactory.Stretch(_safeRoot, "OfferModal");
            UiFactory.Dim(_offerModal, 0.72f);
            _offerCard = UiFactory.Rect(_offerModal, "OfferCard", 0.5f, 0.5f, 0f, 0f, 960f, 1240f);
            _offerModal.gameObject.SetActive(false);
            // Ordre d'empilement : pastille retour < toast < modale.
            if (_gameOverReturnPill != null)
                _gameOverReturnPill.SetAsLastSibling();
            if (_toast != null) _toast.SetAsLastSibling();
            _offerModal.SetAsLastSibling();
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
            if (_characterSelect != null)
                _characterSelect.SetHintVisible(true);
            _toastRoutine = null;
        }

        // ==================================================================
        // Actions (déléguées à GameManager, repli navigation si absent)
        // ==================================================================
        private void StartRun()
        {
            PlaySfx("ui_click");
            Haptics.Vibrate();
            _gameOverReturnPending = false;
            UpdateGameOverReturnPill();
            _continueUsed = false;
            _lastZone = 0;
            _lastCombo = -1;
            _pushedPowerUp = null;
            _pushedChaser = null;
            _stumbleFlashUntil = 0f;
            if (_characterSelect != null && _characterSelect.DragRotate != null)
                _characterSelect.DragRotate.ResetRotation();
            UiCharacterInfo selected = FreshHero(SelectedCharacter());
            // Droit relu à chaque départ (accueil, sélection, rejouer) :
            // MYTHIQUE sans abonnement actif = écran offres, pas de course.
            if (selected != null && !selected.IsOwned
                && HeroRequiresSubscription(selected))
            {
                ShowSubscriptionRequired(selected);
                return;
            }
            // JOUER lance le héros affiché/sélectionné, pour les 7
            // héros : resynchronisation exacte avant départ (efface
            // tout aperçu d'un autre héros, p. ex. Zia focalisée sur
            // la page Héros, et aligne CharacterManager sur la
            // sélection UI — indispensable en non-legacy où
            // GameManager.StartRun() lit Characters.SelectedHero).
            if (selected != null && selected.IsOwned)
                RestoreSelectedModel();
            if (selected != null && selected.HasHeroId)
            {
                _lastGameplayHero = selected.Hero;
                PreviewHeroModel(selected.Hero);
                if (_game != null) _game.StartRun(selected.Hero);
                else ShowCountdown(() => ShowScreen(GameState.Playing));
            }
            else if (UiIntegration.Characters != null && _game != null)
            {
                // Non-legacy (Santa/Elaphe/Arsalan) : modèle 3D via
                // l'adaptateur. StartRun() sans argument utilise le
                // personnage sélectionné (proxy legacy) et
                // CharacterManager conserve le modèle, après re-contrôle
                // du droit d'abonnement au départ. Ne pas appeler
                // PreviewHeroModel ici : SelectHero écraserait la sélection.
                _lastGameplayHero = selected != null
                    ? selected.Hero : HeroId.Niko;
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
            _gameOverReturnPending = false;
            UpdateGameOverReturnPill();
            PlaySfx("ui_back");
            if (_game != null) _game.QuitToHome();
            ShowScreen(GameState.Home);
        }

        private void ContinueWithStars()
        {
            if (_continueInFlight) return;
            if (_offerModal != null && _offerModal.gameObject.activeSelf) return;
            // Tracker V4 consulté AVANT tout débit : limite 3/course
            // (4 Premium), pub 1/course, Premium 1 offerte/course.
            ContinueOffer offer = _game != null
                ? _game.CurrentContinueOffer()
                : ContinuePolicy.Evaluate(0, 0, 0, PremiumAccess.IsPremium,
                    StarBalance(), RewardedAdService.CanWatch);
            if (offer.RemainingContinues <= 0)
            {
                PlaySfx("error");
                ShowToast(Localization.T("continue_limit_reached",
                    offer.ContinuesUsed, offer.MaxContinues));
                RefreshGameOver();
                return;
            }
            if (StarBalance() < ContinueCostValue)
            {
                // Pas assez d'étoiles pour continuer : proposition claire
                // (échange ◆→★, pub volontaire +25, Club/Pass, gratuit, retour) — le
                // bouton Continuer payé reste, lui, une confirmation en soi.
                var options = new List<OfferOption>();
                if (offer.PremiumFreeAvailable)
                {
                    options.Add(Option(
                        Localization.T("continue_free_premium"),
                        Localization.T("continue_free_premium_sub"),
                        DesignSystem.Hex(0x7C3AED),
                        () => ContinueWithMethodUi(
                            ContinueMethod.PremiumFree)));
                    options[options.Count - 1].Fg = DesignSystem.SoftWhite;
                }
                if (offer.AdOptionAvailable)
                {
                    options.Add(Option(Localization.T("continue_ad"),
                        Localization.T("continue_ad_continue_sub"),
                        DesignSystem.SuccessGreen,
                        () => RequestRewardedAd(() =>
                            ContinueWithMethodUi(ContinueMethod.RewardedAd,
                                adCompleted: true))));
                }
                // Compléter par échange cadeaux -> étoiles (50 ◆ = 200 ★),
                // même règle que la boutique (signal économie 3.1 : cette
                // option et le Pass manquaient sur le Continuer game-over).
                // Confirmation d'échange explicite, puis confirmation du
                // Continuer lui-même : aucun débit en 1 tap.
                int missingStars = ContinueCostValue - StarBalance();
                int lots = Mathf.CeilToInt(missingStars / 200f);
                int giftsNeeded = lots * 50;
                if (GiftBalance() >= giftsNeeded)
                {
                    options.Add(Option(
                        Localization.T("offer_complete_exchange",
                            FormatNumber(giftsNeeded), FormatNumber(lots * 200)),
                        Localization.T("offer_complete_exchange_sub"),
                        DesignSystem.ElectricCyan, () => ShowPurchaseConfirm(
                            Localization.T("continue_stars", ContinueCostValue),
                            "◆ " + FormatNumber(giftsNeeded) + " → ★ " + FormatNumber(lots * 200),
                            Localization.T("offer_balance_after",
                                "★ " + FormatNumber(StarBalance() + lots * 200)),
                            () =>
                            {
                                AddGifts(-giftsNeeded);
                                AddStars(lots * 200);
                                RefreshBalances();
                                ContinueWithStars();
                            })));
                }
                if (RewardedAdService.CanWatch)
                    options.Add(Option(Localization.T("ad_offer"),
                        Localization.T(RewardedAdService.RealAdReady ? "ad_offer_sub_real" : "ad_offer_sub", RewardedAdService.RemainingToday),
                        DesignSystem.SuccessGreen, () => RequestRewardedAd(null)));
                options.Add(Option(Localization.T("offer_club"),
                    Localization.T("offer_club_sub"),
                    DesignSystem.Hex(0x7C3AED), () => ShowSubscription()));
                options[options.Count - 1].Fg = DesignSystem.SoftWhite;
                options.Add(Option(Localization.T("offer_pass"),
                    Localization.T("offer_pass_sub"),
                    DesignSystem.Hex(0xB45309), () => ShowSubscription()));
                options[options.Count - 1].Fg = DesignSystem.SoftWhite;
                options.Add(Option(Localization.T("offer_earn_free"),
                    Localization.T("offer_earn_free_sub"),
                    DesignSystem.DeepBlue, () =>
                    {
                        // Détour missions : la fin de course reste en
                        // attente, retour par pastille ou bouton retour.
                        _gameOverReturnPending = true;
                        _statsTabActive = false;
                        ShowScreen(GameState.Missions);
                    }));
                options[options.Count - 1].Fg = DesignSystem.SoftWhite;
                options.Add(Option(Localization.T("offer_back"), null,
                    DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f), null));
                options[options.Count - 1].Fg = DesignSystem.SoftWhite;
                PlaySfx("error");
                ShowOfferModal(Localization.T("offer_missing_title"),
                    Localization.T("offer_missing_body",
                        Localization.T("continue_stars", ContinueCostValue),
                        FormatNumber(ContinueCostValue), FormatNumber(StarBalance()),
                        FormatNumber(ContinueCostValue - StarBalance())),
                    ContinueCostValue > 0 ? StarBalance() / (float)ContinueCostValue : 1f,
                    "★ " + FormatNumber(StarBalance()) + " / " + FormatNumber(ContinueCostValue),
                    options, Localization.T("offer_test_note"));
                return;
            }
            // Confirmation explicite avant dépense (revue économie P1) :
            // aucun achat en 1 tap, Continuer compris. Coût, solde après
            // et effet sont affichés avant tout débit.
            int cost = ContinueCostValue;
            int balance = StarBalance();
            // Options CONTINUER (V4) : payer en étoiles (confirmation),
            // pub volontaire +25, Premium/Mon abonnement en superposition
            // (la course reste en attente dessous), annuler. Aucun débit
            // en 1 tap, aucun achat réel (TEST étiqueté).
            var confirmOptions = new List<OfferOption>
            {
                Option(Localization.T("offer_confirm",
                        Localization.T("continue_stars", cost)),
                    Localization.T("offer_balance_after",
                        "★ " + FormatNumber(balance - cost)),
                    DesignSystem.SuccessGreen, () =>
                    {
                        if (_continueInFlight) return;
                        _continueInFlight = true;
                        // Re-vérification au moment du débit : solde et
                        // coût courants, jamais le montant capturé si
                        // l'état a changé entre l'ouverture et le tap.
                        if (StarBalance() < ContinueCostValue)
                        {
                            _continueInFlight = false;
                            PlaySfx("error");
                            RefreshGameOver();
                            return;
                        }
                        PlaySfx("purchase");
                        if (_game != null)
                        {
                            if (!_game.ContinueWithStars())
                            {
                                _continueInFlight = false;
                                PlaySfx("error");
                                RefreshGameOver();
                            }
                        }
                        else
                        {
                            AddStars(-ContinueCostValue);
                            ShowCountdown(() => ShowScreen(GameState.Playing));
                        }
                    }),
            };
            confirmOptions[0].Fg = DesignSystem.MidnightNavy;
            if (offer.PremiumFreeAvailable)
            {
                confirmOptions.Add(Option(
                    Localization.T("continue_free_premium"),
                    Localization.T("continue_free_premium_sub"),
                    DesignSystem.Hex(0x7C3AED),
                    () => ContinueWithMethodUi(ContinueMethod.PremiumFree)));
                confirmOptions[confirmOptions.Count - 1].Fg =
                    DesignSystem.SoftWhite;
            }
            if (offer.AdOptionAvailable)
            {
                confirmOptions.Add(Option(Localization.T("continue_ad"),
                    Localization.T("continue_ad_continue_sub"),
                    DesignSystem.Hex(0x1D3A66),
                    () => RequestRewardedAd(() =>
                        ContinueWithMethodUi(ContinueMethod.RewardedAd,
                            adCompleted: true))));
                confirmOptions[confirmOptions.Count - 1].Fg =
                    DesignSystem.SuccessGreen;
            }
            confirmOptions.Add(Option(Localization.T("continue_premium"),
                Localization.T("continue_premium_sub"),
                DesignSystem.Hex(0x7C3AED), () => ShowSubscription()));
            confirmOptions[confirmOptions.Count - 1].Fg = DesignSystem.SoftWhite;
            confirmOptions.Add(Option(Localization.T("offer_cancel"), null,
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.8f), null));
            confirmOptions[confirmOptions.Count - 1].Fg = DesignSystem.SoftWhite;
            ShowOfferModal(Localization.T("offer_confirm_title"),
                Localization.T("continue_confirm_body",
                    FormatNumber(cost), FormatNumber(balance),
                    FormatNumber(balance - cost)),
                -1f, null, confirmOptions, null);
        }

        private void ContinueWithMethodUi(ContinueMethod method,
            bool adCompleted = false)
        {
            if (_continueInFlight) return;
            _continueInFlight = true;
            if (_game != null
                && _game.ContinueWithMethod(method, adCompleted))
            {
                PlaySfx("purchase");
            }
            else
            {
                _continueInFlight = false; // échec : nouvel essai possible
                PlaySfx("error");
                RefreshGameOver();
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
                case MissionMetricKind.Gifts:
                    return Mathf.Max(StatInt("TotalGifts", "GiftsCollected"), GiftBalance());
                case MissionMetricKind.Stars:
                    return Mathf.Max(StatInt("TotalStars", "StarsCollected"), StarBalance());
                case MissionMetricKind.Distance:
                    return Mathf.Max(BestDistance(),
                        _game != null ? Mathf.FloorToInt(_game.Distance) : 0);
                case MissionMetricKind.Score:
                    return Mathf.Max(BestScore(), _game != null ? _game.Score : 0);
                case MissionMetricKind.Runs:
                    return StatInt("TotalRuns", "RunsPlayed", "GamesPlayed");
                case MissionMetricKind.Combo:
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
            if (PremiumAccess.Entitlements.AllSkinsUnlocked) return true; // Club Frost
            if (skin.HeroKey != null)
            {
                CharacterId character;
                if (CharacterCatalog.TryParseId(skin.HeroKey, out character)
                    && EconomyManager.Instance.IsSkinOwned(character, skin.Index))
                    return true;
                return UiIntegration.IsStringItemOwned(skin.Id)
                    || PlayerPrefs.GetInt("pnd_skin_" + skin.Id, 0) == 1;
            }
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
            // Non-legacy (Santa/Elaphe/Arsalan) : achat via
            // EconomyManager.TryBuySkin(CharacterId) — grille du héros
            // (Santa 600/1 500, MYTHIQUE 800/2 000), possession
            // "<id>:<skin>" et équipement "frost:skin:<id>:<skin>".
            // MYTHIQUE sans abonnement actif : refus sans débit là-bas.
            CharacterId character;
            if (skin.HeroKey != null
                && CharacterCatalog.TryParseId(skin.HeroKey, out character)
                && !CharacterCatalog.HasLegacyHero(character))
            {
                if (!EconomyManager.Instance.TryBuySkin(character, skin.Index))
                    return false;
                MarkSkinOwned(skin);
                PersistSave();
                return true;
            }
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
            // Repli (Economy introuvable par réflexion) : débit UI.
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
            CharacterId character;
            if (skin.HeroKey != null
                && CharacterCatalog.TryParseId(skin.HeroKey, out character)
                && !CharacterCatalog.HasLegacyHero(character))
            {
                // Équipement réel lu par CharacterManager (clé frost:).
                EconomyManager.Instance.EquipSkin(character, skin.Index);
            }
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
