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
        ClubMonthly,    // abonnement Club Frost mensuel
        ClubYearly,     // abonnement Club Frost annuel
        StarterPack,    // pack de démarrage (une seule fois)
        Skin,           // cosmétique à l'unité (aussi gagnable en jouant)
    }

    /// <summary>Un produit de la config prix. Prix en centimes USD (indicatif).</summary>
    public class MetaProduct
    {
        public string Id;                 // futur identifiant store, ex. "frost_remove_ads"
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
        public string PriceLabel(bool fr)
        {
            double dollars = PriceUsdCents / 100.0;
            return fr
                ? dollars.ToString("0.00").Replace('.', ',') + " $"
                : "$" + dollars.ToString("0.00");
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
        public const int OnboardingRewardStars = 100;
        public const int OnboardingRewardGifts = 5;

        /// <summary>Bonus hebdomadaire réclamable une fois par semaine.</summary>
        public const int WeeklyBonusStars = 50;
        public const int WeeklyBonusGifts = 3;

        /// <summary>Traîneau offert au jour 7 du calendrier de connexion.</summary>
        public const string Day7SledId = "sled_polar";
        /// <summary>Étoiles de compensation si le traîneau du jour 7 est déjà possédé.</summary>
        public const int Day7DuplicateStars = 100;

        // ---------------- Boutique simulée (TEST) ----------------
        // Prix alignés sur l'analyse concurrentielle (voir doc) : sous les
        // seuils psychologiques des runners familiaux, rien > 19,99 $.
        public static readonly MetaProduct[] Products =
        {
            new MetaProduct {
                Id = "frost_starter_pack", Kind = MetaProductKind.StarterPack,
                NameFr = "Pack de démarrage", NameEn = "Starter Pack",
                DescFr = "300 étoiles + 20 cadeaux + traîneau Lutin. Une seule fois.",
                DescEn = "300 stars + 20 gifts + Elf Sled. One time only.",
                PriceUsdCents = 199, DurationDays = 0,
                GrantStars = 300, GrantGifts = 20, GrantSledId = "sled_elf",
                OneTimeOnly = true },
            new MetaProduct {
                Id = "frost_remove_ads", Kind = MetaProductKind.RemoveAds,
                NameFr = "Suppression des pubs", NameEn = "Remove Ads",
                DescFr = "Plus aucune pub forcée, pour toujours. Les pubs récompensées volontaires restent disponibles.",
                DescEn = "No forced ads, forever. Voluntary rewarded ads stay available.",
                PriceUsdCents = 499, DurationDays = 0 },
            new MetaProduct {
                Id = "frost_season_pass_30d", Kind = MetaProductKind.SeasonPass,
                NameFr = "Pass de saison (30 jours)", NameEn = "Season Pass (30 days)",
                DescFr = "Cosmétiques de saison + bonus quotidien doux. Aucun pouvoir exclusif.",
                DescEn = "Season cosmetics + gentle daily bonus. No exclusive power.",
                PriceUsdCents = 599, DurationDays = 30,
                GrantStars = 150, GrantGifts = 10 },
            new MetaProduct {
                Id = "frost_club_monthly", Kind = MetaProductKind.ClubMonthly,
                NameFr = "Club Frost — mensuel", NameEn = "Club Frost — Monthly",
                DescFr = "Sans pub + cosmétique mensuel + coffre bonus. Annulable à tout moment.",
                DescEn = "Ad-free + monthly cosmetic + bonus chest. Cancel anytime.",
                PriceUsdCents = 349, DurationDays = 30,
                GrantStars = 100, GrantGifts = 5 },
            new MetaProduct {
                Id = "frost_club_yearly", Kind = MetaProductKind.ClubYearly,
                NameFr = "Club Frost — annuel", NameEn = "Club Frost — Yearly",
                DescFr = "Le Club Frost pour un an : -40 % par rapport au mensuel.",
                DescEn = "Club Frost for a year: 40% off vs monthly.",
                PriceUsdCents = 1999, DurationDays = 365, // plafond 19,99 $ appliqué (cible 24,99 $ : voir note ci-dessous)
                GrantStars = 600, GrantGifts = 30 },
        };

        // NOTE prix Club annuel : la cible produit est 24,99 $/an, mais le
        // plafond dur de cette mission est « rien > 19,99 $ ». La config
        // applique donc 19,99 $ tant que le plafond n'est pas relevé par le
        // propriétaire. Le champ ci-dessus vaut 1999 centimes.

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
        public static readonly int[] LoginRewardStars = { 20, 30, 40, 60, 80, 120, 200 };
        public static readonly int[] LoginRewardGifts = { 0, 2, 0, 5, 0, 8, 15 };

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
                StarPrice = 150, PriceUsdCents = 299,
                BodyColorHex = 0x1F9D66, TrimColorHex = 0xFFF8EC, RunnerColorHex = 0x14532D,
                UnlockHintFr = "150 étoiles ou pack de démarrage", UnlockHintEn = "150 stars or Starter Pack" },
            new SledDefinition {
                Id = "sled_polar", NameFr = "Traîneau Polaire", NameEn = "Polar Sled",
                RarityFr = "Rare", RarityEn = "Rare",
                StarPrice = 250, PriceUsdCents = 399,
                BodyColorHex = 0x43C8FF, TrimColorHex = 0xFFFFFF, RunnerColorHex = 0x192B54,
                UnlockHintFr = "Jour 7 du calendrier ou 250 étoiles", UnlockHintEn = "Day 7 login reward or 250 stars" },
            new SledDefinition {
                Id = "sled_neon", NameFr = "Traîneau Néon", NameEn = "Neon Sled",
                RarityFr = "Épique", RarityEn = "Epic",
                StarPrice = 400, PriceUsdCents = 499,
                BodyColorHex = 0x7C3AED, TrimColorHex = 0xFF4FD8, RunnerColorHex = 0x12082E,
                UnlockHintFr = "400 étoiles gagnées en jouant", UnlockHintEn = "400 stars earned by playing" },
            new SledDefinition {
                Id = "sled_golden", NameFr = "Traîneau Doré", NameEn = "Golden Sled",
                RarityFr = "Épique", RarityEn = "Epic",
                StarPrice = 600, PriceUsdCents = 599,
                BodyColorHex = 0xFFC247, TrimColorHex = 0xFFF3C4, RunnerColorHex = 0x8B5E34,
                UnlockHintFr = "600 étoiles gagnées en jouant", UnlockHintEn = "600 stars earned by playing" },
            new SledDefinition {
                Id = "sled_frost_royal", NameFr = "Traîneau Royal de Givre", NameEn = "Frost Royal Sled",
                RarityFr = "Légendaire", RarityEn = "Legendary",
                StarPrice = 1000, PriceUsdCents = 699,
                BodyColorHex = 0x101A38, TrimColorHex = 0x43C8FF, RunnerColorHex = 0xFFC247,
                UnlockHintFr = "1 000 étoiles : le trophée des assidus", UnlockHintEn = "1,000 stars: the regulars' trophy" },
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
                TitleFr = "Bienvenue sur Frost Run !", TitleEn = "Welcome to Frost Run!",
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
                BodyFr = "100 étoiles + 5 cadeaux pour bien commencer. Reviens chaque jour : le calendrier de connexion t'attend !",
                BodyEn = "100 stars + 5 gifts to get you started. Come back daily: the login calendar awaits!" },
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

        // ---------------- Pubs récompensées (simulées TEST) ----------------
        // Uniquement volontaires, jamais forcées, jamais pendant une course.
        public static readonly RewardedPlacement[] RewardedPlacements =
        {
            new RewardedPlacement {
                Id = "double_daily", NameFr = "Doubler la récompense du jour",
                NameEn = "Double today's reward", RewardStars = 40, DailyCap = 1 },
            new RewardedPlacement {
                Id = "bonus_chest", NameFr = "Coffre bonus",
                NameEn = "Bonus chest", RewardStars = 30, DailyCap = 3 },
            new RewardedPlacement {
                Id = "collection_boost", NameFr = "Coup de pouce collection",
                NameEn = "Collection boost", RewardStars = 25, DailyCap = 3 },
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
            sb.AppendLine((fr ? "Plafond prix : " : "Price cap: ") + (MaxPriceCents / 100.0).ToString("0.00") + " $");
            for (int i = 0; i < Products.Length; i++)
            {
                MetaProduct p = Products[i];
                sb.AppendLine("- " + p.Id + " : " + p.PriceLabel(fr)
                    + (p.DurationDays > 0 ? " / " + p.DurationDays + (fr ? " j" : "d") : "")
                    + (p.OneTimeOnly ? (fr ? " (une fois)" : " (one-time)") : ""));
            }
            sb.AppendLine(fr ? "Traîneaux (étoiles / raccourci $) :" : "Sleds (stars / $ shortcut):");
            for (int i = 0; i < Sleds.Length; i++)
            {
                SledDefinition s = Sleds[i];
                sb.AppendLine("- " + s.Id + " : " + s.StarPrice + " ★"
                    + (s.PriceUsdCents > 0 ? " / " + (s.PriceUsdCents / 100.0).ToString("0.00") + " $" : ""));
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
    }
}
