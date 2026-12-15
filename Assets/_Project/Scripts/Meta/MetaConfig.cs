// =============================================================================
// FROST RUN V3 — MetaConfig.cs (équipe Méta / boucle quotidienne)
// Catalogue de configuration MÉTA : prix (SIMULATION TEST uniquement, aucun
// store réel), récompenses quotidiennes, coffre, événement hebdomadaire,
// collection cosmétique, étapes d'onboarding, emplacements pub récompensée.
//
// Principes d'équité (non négociables, voir docs/MONETISATION_LIVEOPS.md) :
//  - Tout contenu de gameplay est déblocable en jouant ; l'argent n'achète
//    que du confort (suppression pubs) et du cosmétique.
//  - Aucun pouvoir payant exclusif, aucun pay-to-win.
//  - Plafond dur : rien au-dessus de 19,99 $ (MaxPriceCents).
//  - Aucun prix n'est encaissé ici : les achats sont simulés et étiquetés
//    TEST tant qu'aucun backend/store réel n'est branché.
// Fichier de logique pure (aucune dépendance Unity) : testable sous dotnet.
// =============================================================================
using System;
using System.Text;

namespace PereNoelDash
{
    /// <summary>Catégorie d'un produit de la boutique simulée.</summary>
    public enum MetaProductKind
    {
        RemoveAds,      // achat unique : suppression des pubs (confort)
        SeasonPass,     // pass saison 30 jours (cosmétique + bonus doux)
        ClubMonthly,    // abonnement Frost Club mensuel 3,49 €/mois
        ClubYearly,     // LEGACY V4 : annuel retiré de la vente (plus dans Products)
        Lifetime,       // achat unique définitif 19,99 €, jamais renouvelé
        StarterPack,    // pack de démarrage (une seule fois)
        Skin,           // cosmétique à l'unité (aussi gagnable en jouant)
    }

    /// <summary>Un produit de la config prix. Prix en centimes USD (indicatif).</summary>
    public class MetaProduct
    {
        public string Id;                 // futur identifiant store, ex. "elarush_remove_ads"
        public MetaProductKind Kind;
        public string NameFr;
        public string NameEn;
        public string DescFr;
        public string DescEn;
        public int PriceUsdCents;         // prix indicatif, jamais encaissé en TEST
        public int DurationDays;          // 0 = permanent / achat unique
        public int GrantStars;            // étoiles créditées à l'achat simulé
        public int GrantGifts;            // cadeaux crédités à l'achat simulé
        public string GrantSledId;        // traîneau cosmétique offert (ou null)
        public bool OneTimeOnly;          // pack démarrage : une seule fois

        public string Name(bool fr) { return fr ? NameFr : NameEn; }
        public string Desc(bool fr) { return fr ? DescFr : DescEn; }
        // V4 : prix catalogue en EUROS (champ historique PriceUsdCents
        // conservé pour compatibilité, il contient des centimes EUR ;
        // le store fournira le prix localisé réel au branchement billing).
        public int PriceEurCents { get { return PriceUsdCents; } }
        public string PriceLabel(bool fr)
        {
            double euros = PriceUsdCents / 100.0;
            return fr
                ? euros.ToString("0.00").Replace('.', ',') + " €"
                : "€" + euros.ToString("0.00");
        }
    }

    /// <summary>Un traîneau cosmétique de la collection (données + aperçu UI).</summary>
    public class SledDefinition
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string RarityFr;           // Commun / Rare / Épique / Légendaire
        public string RarityEn;
        public int StarPrice;             // prix en étoiles : TOUJOURS gagnable en jouant
        public int PriceUsdCents;         // raccourci payant optionnel (0 = pas de vente directe)
        public int BodyColorHex;          // couleurs d'aperçu (0xRRGGBB)
        public int TrimColorHex;
        public int RunnerColorHex;
        public string UnlockHintFr;       // comment le gagner sans payer
        public string UnlockHintEn;

        public string Name(bool fr) { return fr ? NameFr : NameEn; }
        public string Rarity(bool fr) { return fr ? RarityFr : RarityEn; }
        public string UnlockHint(bool fr) { return fr ? UnlockHintFr : UnlockHintEn; }
    }

    /// <summary>Une étape du tutoriel guidé de première partie (90 s max).</summary>
    public class OnboardingStep
    {
        public string Id;
        public string Glyph;              // pictogramme texte (pas d'emoji UI)
        public string TitleFr;
        public string TitleEn;
        public string BodyFr;
        public string BodyEn;
        public string Title(bool fr) { return fr ? TitleFr : TitleEn; }
        public string Body(bool fr) { return fr ? BodyFr : BodyEn; }
    }

    /// <summary>Thème d'événement hebdomadaire rotatif (rotation locale).</summary>
    public class WeeklyTheme
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string BonusFr;
        public string BonusEn;
        public string Name(bool fr) { return fr ? NameFr : NameEn; }
        public string Bonus(bool fr) { return fr ? BonusFr : BonusEn; }
    }

    /// <summary>Emplacement de pub récompensée volontaire (simulé TEST).</summary>
    public class RewardedPlacement
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public int RewardStars;
        public int DailyCap;              // plafond quotidien anti-abus
        public string Name(bool fr) { return fr ? NameFr : NameEn; }
    }


    /// <summary>Les 7 catégories de la boutique V4 (ordre d'onglets).</summary>
    public enum ShopCategory
    {
        Heroes = 0, Outfits = 1, Bonuses = 2, Currencies = 3,
        VehiclesPowers = 4, AudioRadio = 5, PremiumClub = 6
    }

    /// <summary>Statut d'une carte boutique pour le joueur courant.</summary>
    public enum ShopCardStatus { Owned = 0, Available = 1, Locked = 2 }

    /// <summary>Définition statique d'une carte (bonus/monnaies).</summary>
    public class ShopCardDefinition
    {
        public string Id;
        public ShopCategory Category;
        public string NameFr; public string NameEn;
        public string DescFr; public string DescEn;
        public string[] BenefitsFr; public string[] BenefitsEn;
        public int BaseStarPrice;   // bonus/accessoire (niveau 1)
        public int MaxLevel;        // 1 = achat unique, 5 = amélioration
        public int CostStars; public int CostGifts; public int CostCoins;
        public int GainStars; public int GainGifts; public int GainCoins;
        public int PriceEurCents;   // pack € (TEST tant que billing non branché)
        public bool OneTimeOnly;
    }

    /// <summary>
    /// Carte boutique complète, prête à afficher (V4) : nom, description,
    /// prix (étoiles/cadeaux/€), avantages, statut possédé/disponible/
    /// verrouillé + raison du verrouillage. Construite par
    /// EconomyManager.BuildShopCards() avec les soldes temps réel.
    /// </summary>
    public class ShopCard
    {
        public string Id;
        public ShopCategory Category;
        public string NameFr; public string NameEn;
        public string DescFr; public string DescEn;
        public string[] BenefitsFr; public string[] BenefitsEn;
        public int PriceStars;      // -1 = non vendu en étoiles
        public int PriceGifts;      // -1 = non vendu en cadeaux
        public int PriceEurCents;   // 0 = pas de prix €
        public string PriceLabelFr; public string PriceLabelEn;
        public ShopCardStatus Status;
        public string LockReasonFr; // si Locked (ex. niveau, Club requis)
        public string LockReasonEn;
        public bool IsTestSimulation; // achat € simulé TEST (billing non branché)
        public bool Affordable;     // solde actuel suffisant (monnaie de jeu)
        public string Name(bool fr) { return fr ? NameFr : NameEn; }
        public string Desc(bool fr) { return fr ? DescFr : DescEn; }
        public string[] Benefits(bool fr) { return fr ? BenefitsFr : BenefitsEn; }
        public string PriceLabel(bool fr) { return fr ? PriceLabelFr : PriceLabelEn; }
        public string LockReason(bool fr) { return fr ? LockReasonFr : LockReasonEn; }
    }

    /// <summary>
    /// Configuration centrale Méta / monétisation. Source unique de vérité
    /// pour les prix simulés et les récompenses ; lisible par l'admin via
    /// <see cref="AdminSummary"/> (le dashboard OWNER n'expose pas de point
    /// d'extension : aucun fichier Admin n'est modifié par cette équipe).
    /// </summary>
    public static class MetaConfig
    {
        /// <summary>Plafond dur : aucun produit au-dessus de 19,99 $.</summary>
        public const int MaxPriceCents = 1999;

        /// <summary>Première récompense garantie de l'onboarding.</summary>
        public const int OnboardingRewardStars = 250;
        public const int OnboardingRewardGifts = 5;

        /// <summary>Bonus hebdomadaire réclamable une fois par semaine.</summary>
        public const int WeeklyBonusStars = 150;
        public const int WeeklyBonusGifts = 3;

        /// <summary>Traîneau offert au jour 7 du calendrier de connexion.</summary>
        public const string Day7SledId = "sled_polar";
        /// <summary>Étoiles de compensation si le traîneau du jour 7 est déjà possédé.</summary>
        public const int Day7DuplicateStars = 300;

        // ---------------- Boutique simulée (TEST) ----------------
        // Prix alignés sur l'analyse concurrentielle (voir doc) : sous les
        // seuils psychologiques des runners familiaux, rien > 19,99 $.
        public static readonly MetaProduct[] Products =
        {
            new MetaProduct {
                Id = "elarush_starter_pack", Kind = MetaProductKind.StarterPack,
                NameFr = "Pack de démarrage", NameEn = "Starter Pack",
                DescFr = "800 étoiles + 60 cadeaux + traîneau Lutin : de quoi débloquer Zia. Une seule fois.",
                DescEn = "800 stars + 60 gifts + Elf Sled: enough to unlock Zia. One time only.",
                PriceUsdCents = 199, DurationDays = 0,
                GrantStars = 800, GrantGifts = 60, GrantSledId = "sled_elf",
                OneTimeOnly = true },
            new MetaProduct {
                Id = "elarush_remove_ads", Kind = MetaProductKind.RemoveAds,
                NameFr = "Suppression des pubs", NameEn = "Remove Ads",
                DescFr = "Plus aucune pub forcée, pour toujours. Les pubs récompensées volontaires restent disponibles.",
                DescEn = "No forced ads, forever. Voluntary rewarded ads stay available.",
                PriceUsdCents = 499, DurationDays = 0 },
            new MetaProduct {
                Id = "elarush_season_pass_30d", Kind = MetaProductKind.SeasonPass,
                NameFr = "Pass de saison (30 jours)", NameEn = "Season Pass (30 days)",
                DescFr = "Progression saisonnière premium + 5 héros classiques et 9 circuits pendant 30 jours, étoiles x2. Sans renouvellement ; Elaphe/Arsalan MYTHIQUES, tenues et circuits VIP Paris/New York non inclus (Club ou À vie).",
                DescEn = "Premium seasonal progression + 5 classic heroes and 9 tracks for 30 days, 2x stars. No auto-renewal; MYTHIC Elaphe/Arsalan, outfits and Paris/New York VIP tracks not included (Club or Lifetime).",
                PriceUsdCents = 599, DurationDays = 30,
                // Fusion 3.1 : référence prix uniquement, vendu dans la
                // boutique principale (onglet Club) via SubscriptionCatalog.
                GrantStars = 0, GrantGifts = 0 },
            new MetaProduct {
                Id = "elarush_club_monthly", Kind = MetaProductKind.ClubMonthly,
                NameFr = "Club ELARUSH — mensuel", NameEn = "ELARUSH Club — Monthly",
                DescFr = "Les 7 héros dont Elaphe et Arsalan MYTHIQUES, toutes les tenues, les 9 circuits + Paris et New York VIP, étoiles x2, aucune pub forcée (la pub volontaire +25 reste disponible). Annulable à tout moment.",
                DescEn = "All 7 heroes including MYTHIC Elaphe and Arsalan, all outfits, the 9 tracks + Paris and New York VIP, 2x stars, no forced ads (the voluntary +25 ad stays available). Cancel anytime.",
                PriceUsdCents = 349, DurationDays = 30,
                GrantStars = 0, GrantGifts = 0 },
            new MetaProduct {
                Id = "elarush_premium_lifetime", Kind = MetaProductKind.Lifetime,
                NameFr = "ELARUSH à vie", NameEn = "ELARUSH Lifetime",
                DescFr = "Tout le Club ELARUSH pour toujours, futurs héros/circuits/saisons inclus. Un seul paiement de 19,99 € : pas un abonnement annuel, aucun renouvellement, droits jamais expirés.",
                DescEn = "All of ELARUSH Club forever, future heroes/tracks/seasons included. One single €19.99 payment: not a yearly subscription, no renewal, rights never expire.",
                PriceUsdCents = 1999, DurationDays = 0,
                // Vendu dans la boutique principale (onglet Club Premium)
                // via SubscriptionCatalog, comme Club/Pass.
                GrantStars = 0, GrantGifts = 0, OneTimeOnly = true },
        };

        // V4 : l'ancien Club annuel 19,99 €/an est supprimé du catalogue.
        // 19,99 € = Lifetime définitif (une fois). Ne jamais réintroduire
        // un annuel au même prix : confusion joueur garantie.

        public static MetaProduct Product(string id)
        {
            for (int i = 0; i < Products.Length; i++)
                if (Products[i].Id == id) return Products[i];
            return null;
        }

        // ---------------- Calendrier de connexion 7 jours ----------------
        // Récompenses croissantes ; jour 7 = traîneau cosmétique (ou
        // compensation en étoiles). Règle de reset documentée dans
        // MetaLogic.LoginStateFor : un jour manqué repart au jour 1,
        // après le jour 7 le cycle recommence au jour 1.
        public static readonly int[] LoginRewardStars = { 50, 75, 100, 150, 200, 300, 500 };
        public static readonly int[] LoginRewardGifts = { 0, 5, 0, 10, 0, 15, 30 };

        // ---------------- Collection : traîneaux cosmétiques ----------------
        // Tous déblocables en jouant (étoiles gagnées en course/missions).
        // Le prix USD optionnel n'est qu'un raccourci, jamais une exclusivité.
        public static readonly SledDefinition[] Sleds =
        {
            new SledDefinition {
                Id = "sled_classic", NameFr = "Traîneau Classique", NameEn = "Classic Sled",
                RarityFr = "Commun", RarityEn = "Common",
                StarPrice = 0, PriceUsdCents = 0,
                BodyColorHex = 0xC0392B, TrimColorHex = 0xFFC247, RunnerColorHex = 0x8B5E34,
                UnlockHintFr = "Offert dès le départ", UnlockHintEn = "Yours from the start" },
            new SledDefinition {
                Id = "sled_elf", NameFr = "Traîneau Lutin", NameEn = "Elf Sled",
                RarityFr = "Rare", RarityEn = "Rare",
                StarPrice = 450, PriceUsdCents = 299,
                BodyColorHex = 0x1F9D66, TrimColorHex = 0xFFF8EC, RunnerColorHex = 0x14532D,
                UnlockHintFr = "450 étoiles ou pack de démarrage", UnlockHintEn = "450 stars or Starter Pack" },
            new SledDefinition {
                Id = "sled_polar", NameFr = "Traîneau Polaire", NameEn = "Polar Sled",
                RarityFr = "Rare", RarityEn = "Rare",
                StarPrice = 750, PriceUsdCents = 399,
                BodyColorHex = 0x43C8FF, TrimColorHex = 0xFFFFFF, RunnerColorHex = 0x192B54,
                UnlockHintFr = "Jour 7 du calendrier ou 750 étoiles", UnlockHintEn = "Day 7 login reward or 750 stars" },
            new SledDefinition {
                Id = "sled_neon", NameFr = "Traîneau Néon", NameEn = "Neon Sled",
                RarityFr = "Épique", RarityEn = "Epic",
                StarPrice = 1200, PriceUsdCents = 499,
                BodyColorHex = 0x7C3AED, TrimColorHex = 0xFF4FD8, RunnerColorHex = 0x12082E,
                UnlockHintFr = "1 200 étoiles gagnées en jouant", UnlockHintEn = "1,200 stars earned by playing" },
            new SledDefinition {
                Id = "sled_golden", NameFr = "Traîneau Doré", NameEn = "Golden Sled",
                RarityFr = "Épique", RarityEn = "Epic",
                StarPrice = 1800, PriceUsdCents = 599,
                BodyColorHex = 0xFFC247, TrimColorHex = 0xFFF3C4, RunnerColorHex = 0x8B5E34,
                UnlockHintFr = "1 800 étoiles gagnées en jouant", UnlockHintEn = "1,800 stars earned by playing" },
            new SledDefinition {
                Id = "sled_frost_royal", NameFr = "Traîneau Royal de Givre", NameEn = "Frost Royal Sled",
                RarityFr = "Légendaire", RarityEn = "Legendary",
                StarPrice = 3000, PriceUsdCents = 699,
                BodyColorHex = 0x101A38, TrimColorHex = 0x43C8FF, RunnerColorHex = 0xFFC247,
                UnlockHintFr = "3 000 étoiles : le trophée des assidus", UnlockHintEn = "3,000 stars: the regulars' trophy" },
        };

        public static SledDefinition Sled(string id)
        {
            for (int i = 0; i < Sleds.Length; i++)
                if (Sleds[i].Id == id) return Sleds[i];
            return null;
        }

        // ---------------- Onboarding 90 s ----------------
        // 6 écrans courts, skippable à tout moment, récompense garantie
        // même en cas de skip (jamais de punition pour les pressés).
        public static readonly OnboardingStep[] OnboardingSteps =
        {
            new OnboardingStep {
                Id = "welcome", Glyph = "★",
                TitleFr = "Bienvenue sur ELARUSH !", TitleEn = "Welcome to ELARUSH!",
                BodyFr = "Cours, distribue les cadeaux et sème le Givre qui te poursuit. 30 secondes pour tout comprendre.",
                BodyEn = "Run, deliver gifts and shake off the Frost chasing you. 30 seconds to learn it all." },
            new OnboardingStep {
                Id = "swipe", Glyph = "◀ ▶",
                TitleFr = "Glisse pour changer de voie", TitleEn = "Swipe to change lanes",
                BodyFr = "Balaye vers la gauche ou la droite pour esquiver et attraper les cadeaux.",
                BodyEn = "Swipe left or right to dodge obstacles and grab gifts." },
            new OnboardingStep {
                Id = "jump_slide", Glyph = "▲ ▼",
                TitleFr = "Saute et glisse", TitleEn = "Jump and slide",
                BodyFr = "Balaye vers le haut pour sauter par-dessus les barrières, vers le bas pour glisser sous les arches.",
                BodyEn = "Swipe up to jump over barriers, down to slide under arches." },
            new OnboardingStep {
                Id = "power", Glyph = "◆",
                TitleFr = "Ton pouvoir de héros", TitleEn = "Your hero power",
                BodyFr = "Chaque héros a un vrai pouvoir : bouclier de glace, aimant, grappin, sprint… Touche le bouton pouvoir quand il brille.",
                BodyEn = "Every hero has a real power: ice shield, magnet, grapple, sprint… Tap the power button when it glows." },
            new OnboardingStep {
                Id = "chase", Glyph = "❄",
                TitleFr = "Le Givre te poursuit !", TitleEn = "The Frost is chasing you!",
                BodyFr = "Trébucher le rapproche. Enchaîne les frôlements pour le semer et multiplier ton score.",
                BodyEn = "Stumbling lets it close in. Chain near misses to shake it off and multiply your score." },
            new OnboardingStep {
                Id = "reward", Glyph = "✦",
                TitleFr = "Ton premier cadeau", TitleEn = "Your first gift",
                BodyFr = "250 étoiles + 5 cadeaux pour bien commencer. Reviens chaque jour : le calendrier de connexion t'attend !",
                BodyEn = "250 stars + 5 gifts to get you started. Come back daily: the login calendar awaits!" },
        };

        // ---------------- Événement hebdomadaire rotatif ----------------
        // Rotation locale déterministe (semaine ISO) : même événement pour
        // tous les joueurs hors-ligne, aucun serveur requis.
        public static readonly WeeklyTheme[] WeeklyThemes =
        {
            new WeeklyTheme {
                Id = "gift_rush", NameFr = "Ruée aux cadeaux", NameEn = "Gift Rush",
                BonusFr = "Circuit à l'honneur : cadeaux mis en avant toute la semaine.",
                BonusEn = "Featured circuit: gifts in the spotlight all week." },
            new WeeklyTheme {
                Id = "star_festival", NameFr = "Festival d'étoiles", NameEn = "Star Festival",
                BonusFr = "Circuit à l'honneur : étoiles mises en avant toute la semaine.",
                BonusEn = "Featured circuit: stars in the spotlight all week." },
            new WeeklyTheme {
                Id = "near_miss_week", NameFr = "Semaine des frôlements", NameEn = "Near-Miss Week",
                BonusFr = "Circuit à l'honneur : frôle les obstacles pour le bonus.",
                BonusEn = "Featured circuit: near misses earn the spotlight." },
            new WeeklyTheme {
                Id = "frost_chase", NameFr = "Poursuite de Givre", NameEn = "Frost Chase",
                BonusFr = "Circuit à l'honneur : le Givre est plus présent, seme-le !",
                BonusEn = "Featured circuit: the Frost is closer — shake it off!" },
        };

        // ---------------- Pub récompensée volontaire ----------------
        // UN SEUL système (revue P0-3) : RewardedAdService, +25 étoiles,
        // limite quotidienne OWNER (défaut 5/jour, dashboard Économie),
        // compteur persistant SaveData, AdMob réel ou repli TEST gaté
        // dev. Les anciens placements MetaHub (double_daily +100,
        // bonus_chest +75, collection_boost +60, caps séparés)
        // contournaient cette limite : supprimés, aucun grant possible.
        // Ce placement ne fait que documenter l'offre côté Méta ;
        // DailyCap = valeur par défaut, la limite effective est lue
        // dans RewardedAdService.DailyLimit.
        public static readonly RewardedPlacement[] RewardedPlacements =
        {
            new RewardedPlacement {
                Id = "stars_25", NameFr = "Regarder une pub = +25 étoiles",
                NameEn = "Watch an ad = +25 stars", RewardStars = 25, DailyCap = 5 },
        };

        public static RewardedPlacement Placement(string id)
        {
            for (int i = 0; i < RewardedPlacements.Length; i++)
                if (RewardedPlacements[i].Id == id) return RewardedPlacements[i];
            return null;
        }

        /// <summary>
        /// Résumé lisible de la config pour l'admin/propriétaire (texte
        /// simple, affichable dans un futur onglet du dashboard OWNER).
        /// </summary>
        public static string AdminSummary(bool fr)
        {
            var sb = new StringBuilder();
            sb.AppendLine(fr ? "CONFIG MÉTA (SIMULATION TEST — aucun encaissement)"
                             : "META CONFIG (TEST SIMULATION — no real charges)");
            sb.AppendLine((fr ? "Plafond prix : " : "Price cap: ") + (MaxPriceCents / 100.0).ToString("0.00") + " €");
            for (int i = 0; i < Products.Length; i++)
            {
                MetaProduct p = Products[i];
                sb.AppendLine("- " + p.Id + " : " + p.PriceLabel(fr)
                    + (p.DurationDays > 0 ? " / " + p.DurationDays + (fr ? " j" : "d") : "")
                    + (p.OneTimeOnly ? (fr ? " (une fois)" : " (one-time)") : ""));
            }
            sb.AppendLine(fr ? "Traîneaux (étoiles / raccourci €) :" : "Sleds (stars / € shortcut):");
            for (int i = 0; i < Sleds.Length; i++)
            {
                SledDefinition s = Sleds[i];
                sb.AppendLine("- " + s.Id + " : " + s.StarPrice + " ★"
                    + (s.PriceUsdCents > 0 ? " / " + (s.PriceUsdCents / 100.0).ToString("0.00") + " €" : ""));
            }
            sb.AppendLine((fr ? "Connexion 7 jours (étoiles) : " : "7-day login (stars): ")
                + string.Join(", ", Array.ConvertAll(LoginRewardStars, v => v.ToString())));
            return sb.ToString();
        }

        /// <summary>Vrai si toute la config respecte le plafond de prix.</summary>
        public static bool ValidatePriceCap()
        {
            for (int i = 0; i < Products.Length; i++)
                if (Products[i].PriceUsdCents > MaxPriceCents) return false;
            for (int i = 0; i < Sleds.Length; i++)
                if (Sleds[i].PriceUsdCents > MaxPriceCents) return false;
            return true;
        }

        // =================================================================
        // BOUTIQUE V4 — 7 catégories, cartes données complètes.
        // Les cartes héros/tenues/véhicules/audio/club sont assemblées
        // par EconomyManager.BuildShopCards() depuis leurs sources
        // uniques (CharacterCatalog, GetSkinPrice, Sleds, RadioCatalog,
        // SubscriptionCatalog) pour que prix affiché == prix débité.
        // Bonus/accessoires/échanges/packs sont définis ici (source unique
        // V4 ; l'UI doit lire ces définitions, plus de copie locale).
        // =================================================================
        public static string CategoryLabelFr(ShopCategory c)
        {
            switch (c)
            {
                case ShopCategory.Heroes: return "Héros";
                case ShopCategory.Outfits: return "Tenues";
                case ShopCategory.Bonuses: return "Bonus";
                case ShopCategory.Currencies: return "Monnaies";
                case ShopCategory.VehiclesPowers: return "Véhicules / pouvoirs";
                case ShopCategory.AudioRadio: return "Audio / radio";
                default: return "Club Premium";
            }
        }
        public static string CategoryLabelEn(ShopCategory c)
        {
            switch (c)
            {
                case ShopCategory.Heroes: return "Heroes";
                case ShopCategory.Outfits: return "Outfits";
                case ShopCategory.Bonuses: return "Bonuses";
                case ShopCategory.Currencies: return "Currencies";
                case ShopCategory.VehiclesPowers: return "Vehicles / powers";
                case ShopCategory.AudioRadio: return "Audio / radio";
                default: return "Premium Club";
            }
        }

        /// <summary>Bonus permanents (améliorations) + accessoires.
        /// Prix étoiles gagnables en jouant ; niveaux bonus 1..5,
        /// coût du niveau n = BaseStarPrice * n (voir EconomyManager).</summary>
        public static readonly ShopCardDefinition[] BonusCards =
        {
            new ShopCardDefinition { Id = "upgrade_magnet", Category = ShopCategory.Bonuses,
                NameFr = "Aimant à cadeaux", NameEn = "Gift Magnet",
                DescFr = "Attire cadeaux et étoiles proches pendant la course.",
                DescEn = "Pulls nearby gifts and stars toward you during runs.",
                BenefitsFr = new[] { "Durée +15 % par niveau", "5 niveaux, permanent" },
                BenefitsEn = new[] { "+15% duration per level", "5 levels, permanent" },
                BaseStarPrice = 300, MaxLevel = 5 },
            new ShopCardDefinition { Id = "upgrade_shield", Category = ShopCategory.Bonuses,
                NameFr = "Bouclier de glace", NameEn = "Ice Shield",
                DescFr = "Absorbe un choc sans que Givre gagne du terrain.",
                DescEn = "Absorbs one hit without the Frost gaining ground.",
                BenefitsFr = new[] { "Durée +15 % par niveau", "5 niveaux, permanent" },
                BenefitsEn = new[] { "+15% duration per level", "5 levels, permanent" },
                BaseStarPrice = 350, MaxLevel = 5 },
            new ShopCardDefinition { Id = "upgrade_boots", Category = ShopCategory.Bonuses,
                NameFr = "Bottes turbo", NameEn = "Turbo Boots",
                DescFr = "Sprint plus long et plus rapide.",
                DescEn = "Longer, faster sprint.",
                BenefitsFr = new[] { "Durée +15 % par niveau", "5 niveaux, permanent" },
                BenefitsEn = new[] { "+15% duration per level", "5 levels, permanent" },
                BaseStarPrice = 300, MaxLevel = 5 },
            new ShopCardDefinition { Id = "upgrade_score_x2", Category = ShopCategory.Bonuses,
                NameFr = "Score x2", NameEn = "Score x2",
                DescFr = "Double les points pendant son activation.",
                DescEn = "Doubles points while active.",
                BenefitsFr = new[] { "Durée +15 % par niveau", "5 niveaux, permanent" },
                BenefitsEn = new[] { "+15% duration per level", "5 levels, permanent" },
                BaseStarPrice = 500, MaxLevel = 5 },
            new ShopCardDefinition { Id = "acc_glasses", Category = ShopCategory.Bonuses,
                NameFr = "Lunettes aurore", NameEn = "Aurora Glasses",
                DescFr = "Accessoire cosmétique pour tous les héros.",
                DescEn = "Cosmetic accessory for every hero.",
                BenefitsFr = new[] { "Cosmétique, aucun avantage de gameplay" },
                BenefitsEn = new[] { "Cosmetic, no gameplay advantage" },
                BaseStarPrice = 250, MaxLevel = 1 },
            new ShopCardDefinition { Id = "acc_scarf", Category = ShopCategory.Bonuses,
                NameFr = "Écharpe tempête", NameEn = "Storm Scarf",
                DescFr = "Accessoire cosmétique pour tous les héros.",
                DescEn = "Cosmetic accessory for every hero.",
                BenefitsFr = new[] { "Cosmétique, aucun avantage de gameplay" },
                BenefitsEn = new[] { "Cosmetic, no gameplay advantage" },
                BaseStarPrice = 400, MaxLevel = 1 },
            new ShopCardDefinition { Id = "acc_helmet", Category = ShopCategory.Bonuses,
                NameFr = "Casque néon", NameEn = "Neon Helmet",
                DescFr = "Accessoire cosmétique pour tous les héros.",
                DescEn = "Cosmetic accessory for every hero.",
                BenefitsFr = new[] { "Cosmétique, aucun avantage de gameplay" },
                BenefitsEn = new[] { "Cosmetic, no gameplay advantage" },
                BaseStarPrice = 600, MaxLevel = 1 },
            new ShopCardDefinition { Id = "acc_crown", Category = ShopCategory.Bonuses,
                NameFr = "Couronne de givre", NameEn = "Frost Crown",
                DescFr = "Accessoire cosmétique légendaire pour tous les héros.",
                DescEn = "Legendary cosmetic accessory for every hero.",
                BenefitsFr = new[] { "Cosmétique, aucun avantage de gameplay" },
                BenefitsEn = new[] { "Cosmetic, no gameplay advantage" },
                BaseStarPrice = 1200, MaxLevel = 1 },
        };

        /// <summary>Monnaies : échanges entre monnaies gagnées en jouant
        /// (taux publics, aucun piège) + packs. Taux : 1 cadeau = 4 étoiles,
        /// 1 étoile = 4 pièces. Les packs € sont en simulation TEST tant
        /// que le billing store n'est pas branché (jamais présentés réels).</summary>
        public static readonly ShopCardDefinition[] CurrencyCards =
        {
            new ShopCardDefinition { Id = "ex_gifts_stars", Category = ShopCategory.Currencies,
                NameFr = "50 cadeaux → 200 étoiles", NameEn = "50 gifts → 200 stars",
                DescFr = "Échange au taux public 1 cadeau = 4 étoiles.",
                DescEn = "Exchange at the public rate 1 gift = 4 stars.",
                BenefitsFr = new[] { "Confirmation avant échange", "Aucun argent réel" },
                BenefitsEn = new[] { "Confirmation before exchange", "No real money" },
                CostGifts = 50, GainStars = 200 },
            new ShopCardDefinition { Id = "ex_stars_gifts", Category = ShopCategory.Currencies,
                NameFr = "300 étoiles → 60 cadeaux", NameEn = "300 stars → 60 gifts",
                DescFr = "Échange inverse, taux public affiché avant confirmation.",
                DescEn = "Reverse exchange, public rate shown before confirmation.",
                BenefitsFr = new[] { "Confirmation avant échange", "Aucun argent réel" },
                BenefitsEn = new[] { "Confirmation before exchange", "No real money" },
                CostStars = 300, GainGifts = 60 },
            new ShopCardDefinition { Id = "ex_stars_coins", Category = ShopCategory.Currencies,
                NameFr = "125 étoiles → 500 pièces", NameEn = "125 stars → 500 coins",
                DescFr = "Échange au taux public 1 étoile = 4 pièces.",
                DescEn = "Exchange at the public rate 1 star = 4 coins.",
                BenefitsFr = new[] { "Confirmation avant échange", "Aucun argent réel" },
                BenefitsEn = new[] { "Confirmation before exchange", "No real money" },
                CostStars = 125, GainCoins = 500 },
            new ShopCardDefinition { Id = "ex_coins_gifts", Category = ShopCategory.Currencies,
                NameFr = "750 pièces → 40 cadeaux", NameEn = "750 coins → 40 gifts",
                DescFr = "Échange au taux public affiché avant confirmation.",
                DescEn = "Exchange at the public rate shown before confirmation.",
                BenefitsFr = new[] { "Confirmation avant échange", "Aucun argent réel" },
                BenefitsEn = new[] { "Confirmation before exchange", "No real money" },
                CostCoins = 750, GainGifts = 40 },
            new ShopCardDefinition { Id = "elarush_starter_pack", Category = ShopCategory.Currencies,
                NameFr = "Pack de démarrage", NameEn = "Starter Pack",
                DescFr = "800 étoiles + 60 cadeaux + traîneau Lutin. Une seule fois. Simulation TEST tant que le billing n'est pas branché.",
                DescEn = "800 stars + 60 gifts + Elf Sled. One time only. TEST simulation until store billing is connected.",
                BenefitsFr = new[] { "De quoi débloquer Zia", "Une seule fois" },
                BenefitsEn = new[] { "Enough to unlock Zia", "One time only" },
                PriceEurCents = 199, GainStars = 800, GainGifts = 60, OneTimeOnly = true },
            new ShopCardDefinition { Id = "frost_stars_1000", Category = ShopCategory.Currencies,
                NameFr = "1 000 étoiles", NameEn = "1,000 stars",
                DescFr = "Pack d'étoiles. Simulation TEST tant que le billing n'est pas branché ; les étoiles restent gagnables gratuitement.",
                DescEn = "Star pack. TEST simulation until store billing is connected; stars stay earnable for free.",
                BenefitsFr = new[] { "Crédit immédiat après confirmation" },
                BenefitsEn = new[] { "Credited right after confirmation" },
                PriceEurCents = 199, GainStars = 1000 },
            new ShopCardDefinition { Id = "frost_stars_3000", Category = ShopCategory.Currencies,
                NameFr = "3 000 étoiles", NameEn = "3,000 stars",
                DescFr = "Pack d'étoiles. Simulation TEST tant que le billing n'est pas branché ; les étoiles restent gagnables gratuitement.",
                DescEn = "Star pack. TEST simulation until store billing is connected; stars stay earnable for free.",
                BenefitsFr = new[] { "Crédit immédiat après confirmation" },
                BenefitsEn = new[] { "Credited right after confirmation" },
                PriceEurCents = 499, GainStars = 3000 },
        };
    }
}
