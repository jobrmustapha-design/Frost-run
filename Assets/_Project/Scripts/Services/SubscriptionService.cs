using System;
using System.Collections.Generic;

namespace PereNoelDash
{
    // =====================================================================
    // ABONNEMENTS FROST RUN — couche d'abstraction + simulation locale.
    //
    // TRANSPARENCE (voir docs/OWNER_ADMIN.md) :
    //  - Il n'y a NI backend, NI compte Google Play / App Store branché.
    //  - La seule implémentation fonctionnelle est LOCALE et SIMULÉE :
    //    aucun paiement réel, aucune vérification de reçu, aucun droit
    //    opposable. Tout état issu d'elle est étiqueté TEST.
    //  - Les stubs GooglePlayBillingStub / StoreKitBillingStub marquent les
    //    points d'intégration futurs ; ils refusent proprement au lieu de
    //    simuler un succès de production.
    //  - La production exigera : produits créés dans Play Console / App
    //    Store Connect, SDK de facturation, et SURTOUT une vérification
    //    serveur des reçus (RTDN Google / App Store Server Notifications)
    //    avant d'accorder le Premium. Ne jamais accorder un droit payant
    //    sur la seule foi du client.
    //
    // Ce fichier est volontairement SANS dépendance UnityEngine : la
    // machine à états est testée hors Unity (tools/logic-tests).
    // Dates persistées en ticks UTC (long) : JsonUtility ne sérialise
    // pas DateTime.
    // =====================================================================

    /// <summary>Formules V4 — TROIS offres réellement différentes, et elles
    /// seules sont vendables (SubscriptionCatalog.Offers) :
    ///  - PremiumMonthly (1) : Frost Club 3,49 €/mois, abonnement
    ///    récurrent, annulable, droits jusqu'à la fin du mois payé ;
    ///  - SeasonPass (4) : 5,99 € / 30 jours, achat unique temporaire
    ///    SANS renouvellement, centré sur la progression saisonnière ;
    ///  - PremiumLifetime (5) : 19,99 €, achat unique DÉFINITIF, ni
    ///    annuel, ni renouvellement, droits qui n'expirent JAMAIS.
    /// PremiumYearly (2) est un LEGACY retiré de la vente en V4 : un
    /// détenteur existant garde ses droits jusqu'au terme déjà payé,
    /// sans renouvellement automatique. PremiumLifetimeTest (3) reste
    /// l'octroi OWNER/QA gratuit, jamais vendu. Valeurs conservées
    /// pour les sauvegardes existantes.</summary>
    public enum SubscriptionPlanId { None = 0, PremiumMonthly = 1, PremiumYearly = 2, PremiumLifetimeTest = 3, SeasonPass = 4, PremiumLifetime = 5 }

    /// <summary>Nature commerciale d'une offre (comparateur V4).</summary>
    public enum SubscriptionOfferKind
    {
        MonthlySubscription = 0, // Frost Club : récurrent mensuel
        SeasonPass30Days = 1,    // Season Pass : 30 j, sans renouvellement
        LifetimeOneTime = 2,     // Lifetime : unique, définitif, sans expiration
        LegacyYearly = 3,        // annuel retiré de la vente (droits honorés)
        OwnerTest = 4            // octroi OWNER/QA, jamais vendu
    }

    /// <summary>
    /// Cycle de vie d'un abonnement, aligné sur les états réels des stores :
    /// Active -> (annulation) CancelledButActive jusqu'à expiration ->
    /// GracePeriod (échec de paiement, droits maintenus) -> Expired.
    /// Refunded / Revoked coupent les droits immédiatement.
    /// </summary>
    public enum SubscriptionStatus
    {
        None = 0,          // jamais abonné
        Trial = 1,         // période d'essai (droits actifs)
        Active = 2,        // payé, renouvellement automatique actif
        Cancelled = 3,     // annulé mais droits jusqu'à la fin de période
        GracePeriod = 4,   // renouvellement échoué, droits maintenus temporairement
        OnHold = 5,        // renouvellement échoué hors grâce, droits suspendus
        Expired = 6,       // terminé sans renouvellement
        Refunded = 7,      // remboursé, droits retirés
        Revoked = 8        // révoqué (fraude / chargeback), droits retirés
    }

    [Serializable]
    public class SubscriptionPlan
    {
        public SubscriptionPlanId Id;
        public string ProductId;          // futur identifiant store, ex. "frost_premium_monthly"
        public string DisplayNameFr;
        public string DisplayNameEn;
        public string PriceLabelFr;       // indicatif tant que le store ne fournit pas le prix localisé
        public string PriceLabelEn;
        public int PeriodDays;            // 30 (Club/Pass) ; 0 = sans fin (Lifetime)
        public int TrialDays;
        public bool Recurring;            // true = renouvellement auto (Club seul)
        public bool TestOnly;             // jamais vendable (octroi OWNER/QA)
        // ---- V4 : comparateur complet, données de carte ----
        public SubscriptionOfferKind Kind;
        public int PriceEurCents;         // prix catalogue EUR (le store localisera)
        public bool Sellable;             // true = une des 3 offres V4 en vente
        public string TaglineFr;
        public string TaglineEn;
        public string DurationLabelFr;    // "1 mois renouvelable" / "30 jours" / "À vie"
        public string DurationLabelEn;
        public string TypeLabelFr;        // abonnement / achat unique temporaire / achat unique définitif
        public string TypeLabelEn;
        public string RenewalFr;          // règle de renouvellement explicite
        public string RenewalEn;
        public string CancellationFr;     // règle de résiliation explicite
        public string CancellationEn;
    }

    /// <summary>Une ligne du comparateur V4 (même critère, 3 offres).</summary>
    public class SubscriptionComparatorRow
    {
        public string LabelFr;
        public string LabelEn;
        public string ClubFr;
        public string ClubEn;
        public string PassFr;
        public string PassEn;
        public string LifetimeFr;
        public string LifetimeEn;
        public string Label(bool fr) { return fr ? LabelFr : LabelEn; }
        public string Club(bool fr) { return fr ? ClubFr : ClubEn; }
        public string Pass(bool fr) { return fr ? PassFr : PassEn; }
        public string Lifetime(bool fr) { return fr ? LifetimeFr : LifetimeEn; }
    }

    public static class SubscriptionCatalog
    {
        // Prix V4 (EUR, indicatifs tant que le store ne fournit pas le
        // prix localisé ; mêmes montants dans MetaConfig) :
        // Frost Club 3,49 €/mois récurrent, Season Pass 5,99 €/30 j
        // sans renouvellement, Lifetime 19,99 € une seule fois, définitif.
        // L'ancien annuel 19,99 €/an est RETIRÉ : ce n'est pas le Lifetime.
        public static readonly SubscriptionPlan[] Plans =
        {
            new SubscriptionPlan { Id = SubscriptionPlanId.PremiumMonthly,
                ProductId = "elarush_club_monthly",
                DisplayNameFr = "Club ELARUSH", DisplayNameEn = "ELARUSH Club",
                PriceLabelFr = "3,49 €/mois", PriceLabelEn = "€3.49/month",
                PeriodDays = 30, TrialDays = 7, Recurring = true, TestOnly = false,
                Kind = SubscriptionOfferKind.MonthlySubscription,
                PriceEurCents = 349, Sellable = true,
                TaglineFr = "Tout le jeu, chaque mois, sans engagement.",
                TaglineEn = "The whole game, every month, no commitment.",
                DurationLabelFr = "1 mois, renouvelable", DurationLabelEn = "1 month, renewable",
                TypeLabelFr = "Abonnement mensuel", TypeLabelEn = "Monthly subscription",
                RenewalFr = "Renouvellement automatique chaque mois au même prix, jusqu'à résiliation.",
                RenewalEn = "Auto-renews monthly at the same price until cancelled.",
                CancellationFr = "Résiliable à tout moment dans le store ; droits conservés jusqu'à la fin du mois payé, aucun remboursement du mois en cours.",
                CancellationEn = "Cancel anytime in the store; rights kept until the end of the paid month, no refund for the current month." },
            new SubscriptionPlan { Id = SubscriptionPlanId.SeasonPass,
                ProductId = "elarush_season_pass_30d",
                DisplayNameFr = "Pass de saison ELARUSH", DisplayNameEn = "ELARUSH Season Pass",
                PriceLabelFr = "5,99 € / 30 jours", PriceLabelEn = "€5.99 / 30 days",
                PeriodDays = 30, TrialDays = 0, Recurring = false, TestOnly = false,
                Kind = SubscriptionOfferKind.SeasonPass30Days,
                PriceEurCents = 599, Sellable = true,
                TaglineFr = "La saison en entier : progression saisonnière premium pendant 30 jours.",
                TaglineEn = "The full season: premium seasonal progression for 30 days.",
                DurationLabelFr = "30 jours, puis fin automatique", DurationLabelEn = "30 days, then ends automatically",
                TypeLabelFr = "Achat unique temporaire (30 jours)", TypeLabelEn = "One-time purchase (30 days)",
                RenewalFr = "Aucun renouvellement automatique : jamais débité à nouveau sans un nouvel achat confirmé par vous.",
                RenewalEn = "No auto-renewal: never charged again without a new purchase confirmed by you.",
                CancellationFr = "Rien à résilier : le pass s'arrête seul au bout de 30 jours. Les récompenses saisonnières déjà gagnées restent acquises.",
                CancellationEn = "Nothing to cancel: the pass ends by itself after 30 days. Seasonal rewards already earned stay yours." },
            new SubscriptionPlan { Id = SubscriptionPlanId.PremiumLifetime,
                ProductId = "elarush_premium_lifetime",
                DisplayNameFr = "ELARUSH à vie", DisplayNameEn = "ELARUSH Lifetime",
                PriceLabelFr = "19,99 € une seule fois", PriceLabelEn = "€19.99 one time",
                PeriodDays = 0, TrialDays = 0, Recurring = false, TestOnly = false,
                Kind = SubscriptionOfferKind.LifetimeOneTime,
                PriceEurCents = 1999, Sellable = true,
                TaglineFr = "Payé une fois, à vous pour toujours. Pas un abonnement annuel.",
                TaglineEn = "Pay once, yours forever. Not a yearly subscription.",
                DurationLabelFr = "À vie, sans date de fin", DurationLabelEn = "Lifetime, no end date",
                TypeLabelFr = "Achat unique définitif", TypeLabelEn = "One-time purchase, permanent",
                RenewalFr = "Aucun renouvellement, jamais : un seul paiement, aucun débit futur.",
                RenewalEn = "No renewal, ever: a single payment, no future charge.",
                CancellationFr = "Rien à résilier et droits jamais expirés. Remboursement uniquement selon la politique du store (les droits sont alors retirés).",
                CancellationEn = "Nothing to cancel and rights never expire. Refunds only under store policy (rights are then removed)." },
            // LEGACY : plus vendu (Sellable=false, absent de Offers et du
            // comparateur). Droits existants honorés jusqu'au terme payé,
            // renouvellement automatique coupé en V4 (voir Refresh).
            new SubscriptionPlan { Id = SubscriptionPlanId.PremiumYearly,
                ProductId = "elarush_club_yearly",
                DisplayNameFr = "Club ELARUSH — annuel (retiré)", DisplayNameEn = "ELARUSH Club — Yearly (discontinued)",
                PriceLabelFr = "Retiré de la vente", PriceLabelEn = "No longer sold",
                PeriodDays = 365, TrialDays = 0, Recurring = false, TestOnly = false,
                Kind = SubscriptionOfferKind.LegacyYearly,
                PriceEurCents = 1999, Sellable = false,
                TaglineFr = "Ancienne formule : droits honorés jusqu'au terme payé.",
                TaglineEn = "Former plan: rights honoured until the paid term ends.",
                DurationLabelFr = "Jusqu'au terme déjà payé", DurationLabelEn = "Until the already-paid term ends",
                TypeLabelFr = "Ancien abonnement annuel (retiré)", TypeLabelEn = "Former yearly subscription (discontinued)",
                RenewalFr = "Ne se renouvelle plus.",
                RenewalEn = "No longer renews.",
                CancellationFr = "Rien à faire : fin automatique au terme payé, puis choix Club ELARUSH / Pass de saison / À vie.",
                CancellationEn = "Nothing to do: ends automatically at the paid term, then choose ELARUSH Club / Season Pass / Lifetime." },
            new SubscriptionPlan { Id = SubscriptionPlanId.PremiumLifetimeTest,
                ProductId = "elarush_premium_lifetime_TEST",
                DisplayNameFr = "Premium à vie (TEST OWNER)", DisplayNameEn = "Premium Lifetime (OWNER TEST)",
                PriceLabelFr = "TEST — aucun paiement", PriceLabelEn = "TEST — no payment",
                PeriodDays = 0, TrialDays = 0, Recurring = false, TestOnly = true,
                Kind = SubscriptionOfferKind.OwnerTest,
                PriceEurCents = 0, Sellable = false,
                TaglineFr = "Octroi de test propriétaire, jamais vendu.",
                TaglineEn = "Owner test grant, never sold.",
                DurationLabelFr = "À vie (TEST)", DurationLabelEn = "Lifetime (TEST)",
                TypeLabelFr = "Simulation TEST", TypeLabelEn = "TEST simulation",
                RenewalFr = "Aucun.", RenewalEn = "None.",
                CancellationFr = "Retrait par le OWNER (dashboard).",
                CancellationEn = "Removed by the OWNER (dashboard)." },
        };

        /// <summary>Les 3 seules offres vendables V4, dans l'ordre
        /// d'affichage boutique : Frost Club, Season Pass, Lifetime.</summary>
        public static SubscriptionPlan[] Offers
        {
            get
            {
                var list = new List<SubscriptionPlan>();
                foreach (SubscriptionPlan p in Plans) if (p.Sellable) list.Add(p);
                return list.ToArray();
            }
        }

        public static bool IsLifetimePlan(SubscriptionPlanId id)
        {
            return id == SubscriptionPlanId.PremiumLifetime
                || id == SubscriptionPlanId.PremiumLifetimeTest;
        }

        /// <summary>Avantages Frost Club (mensuel). Les héros classiques
        /// restent aussi déblocables gratuitement en jouant ; Elaphe et
        /// Arsalan (MYTHIQUES) exigent un droit actif Club/Pass/Lifetime
        /// et se reverrouillent à l'expiration (Lifetime excepté).</summary>
        public static readonly string[] PremiumPerksFr =
        {
            "Les 7 héros débloqués tout de suite, dont Elaphe et Arsalan (MYTHIQUES ELARUSH, abonnement requis)",
            "Toutes les tenues incluses",
            "Les 9 circuits + Paris et New York VIP ouverts",
            "Étoiles et cadeaux x2 en course",
            "Piste premium de progression saisonnière incluse",
            "Aucune pub forcée + radios premium (pub volontaire +25 conservée)",
            "Badge Club ELARUSH sur le profil",
        };
        public static readonly string[] PremiumPerksEn =
        {
            "All 7 heroes unlocked right away, including Elaphe and Arsalan (ELARUSH MYTHIC, subscription required)",
            "All outfits included",
            "All 9 tracks + Paris and New York VIP open",
            "2x stars and gifts in runs",
            "Premium seasonal progression track included",
            "No forced ads + premium radio (voluntary +25 ad kept)",
            "ELARUSH Club profile badge",
        };

        /// <summary>Avantages Season Pass — DIFFÉRENTS du Club : le cœur
        /// est la progression saisonnière (missions de saison + piste
        /// premium de paliers), pas le catalogue complet. Tenues du
        /// catalogue, suppression des pubs et radios premium NON incluses.</summary>
        public static readonly string[] PassPerksFr =
        {
            "Les 5 héros classiques et les 9 circuits ouverts pendant 30 jours (Elaphe/Arsalan MYTHIQUES et VIP Paris/New York : Club ou À vie uniquement)",
            "Progression saisonnière premium : paliers et récompenses de saison exclusifs à gagner en jouant",
            "Missions saisonnières premium pendant 30 jours",
            "Étoiles et cadeaux x2 en course pendant 30 jours",
            "Récompenses de saison déjà gagnées conservées après la fin du pass",
            "Sans renouvellement automatique, rien à résilier",
            "Tenues, sans-pub, radios premium et circuits VIP Paris/New York non inclus (voir Club ELARUSH / À vie)",
        };
        public static readonly string[] PassPerksEn =
        {
            "5 classic heroes and 9 tracks open for 30 days (MYTHIC Elaphe/Arsalan and Paris/New York VIP not included)",
            "Premium seasonal progression: exclusive season tiers and rewards earned by playing",
            "Premium seasonal missions for 30 days",
            "2x stars and gifts in runs for 30 days",
            "Season rewards already earned are kept after the pass ends",
            "No auto-renewal, nothing to cancel",
            "Outfits, ad removal, premium radio and Paris/New York VIP tracks not included (see ELARUSH Club / Lifetime)",
        };

        /// <summary>Avantages Lifetime — tout le Club, définitivement,
        /// y compris les futurs héros/circuits/saisons, sans expiration.</summary>
        public static readonly string[] LifetimePerksFr =
        {
            "Tout le Club ELARUSH, pour toujours : 7 héros dont Elaphe et Arsalan MYTHIQUES, toutes les tenues, 9 circuits + Paris et New York VIP",
            "Futurs héros, circuits et saisons inclus sans repayer",
            "Étoiles et cadeaux x2 en course, à vie",
            "Piste premium de progression saisonnière incluse chaque saison",
            "Aucune pub forcée + radios premium, à vie (pub volontaire +25 conservée)",
            "Badge ELARUSH à vie sur le profil",
            "Un seul paiement : aucun renouvellement, aucune expiration, rien à résilier",
        };
        public static readonly string[] LifetimePerksEn =
        {
            "All of ELARUSH Club, forever: 7 heroes including MYTHIC Elaphe and Arsalan, all outfits, 9 tracks + Paris and New York VIP",
            "Future heroes, tracks and seasons included at no extra cost",
            "2x stars and gifts in runs, for life",
            "Premium seasonal progression track included every season",
            "No forced ads + premium radio, for life (voluntary +25 ad kept)",
            "ELARUSH Lifetime profile badge",
            "One single payment: no renewal, no expiry, nothing to cancel",
        };

        public static string[] PerksFr(SubscriptionPlanId id)
        {
            if (id == SubscriptionPlanId.SeasonPass) return PassPerksFr;
            if (IsLifetimePlan(id)) return LifetimePerksFr;
            return PremiumPerksFr;
        }
        public static string[] PerksEn(SubscriptionPlanId id)
        {
            if (id == SubscriptionPlanId.SeasonPass) return PassPerksEn;
            if (IsLifetimePlan(id)) return LifetimePerksEn;
            return PremiumPerksEn;
        }

        /// <summary>Comparateur complet V4 : prix / durée / type /
        /// avantages / renouvellement / résiliation, ligne par critère.
        /// Source unique pour l'UI boutique (aucun texte prix en dur ailleurs).</summary>
        public static readonly SubscriptionComparatorRow[] Comparator =
        {
            new SubscriptionComparatorRow {
                LabelFr = "Prix", LabelEn = "Price",
                ClubFr = "3,49 €/mois", ClubEn = "€3.49/month",
                PassFr = "5,99 € / 30 jours", PassEn = "€5.99 / 30 days",
                LifetimeFr = "19,99 € une seule fois", LifetimeEn = "€19.99 one time" },
            new SubscriptionComparatorRow {
                LabelFr = "Durée", LabelEn = "Duration",
                ClubFr = "1 mois, renouvelable", ClubEn = "1 month, renewable",
                PassFr = "30 jours", PassEn = "30 days",
                LifetimeFr = "À vie, sans fin", LifetimeEn = "Lifetime, no end" },
            new SubscriptionComparatorRow {
                LabelFr = "Type", LabelEn = "Type",
                ClubFr = "Abonnement mensuel", ClubEn = "Monthly subscription",
                PassFr = "Achat unique temporaire", PassEn = "One-time purchase (temporary)",
                LifetimeFr = "Achat unique définitif", LifetimeEn = "One-time purchase (permanent)" },
            new SubscriptionComparatorRow {
                LabelFr = "Héros + circuits", LabelEn = "Heroes + tracks",
                ClubFr = "7 héros (dont Elaphe + Arsalan MYTHIQUES) + 9 circuits + Paris/New York VIP", ClubEn = "7 heroes (incl. MYTHIC Elaphe + Arsalan) + 9 tracks + Paris/New York VIP",
                PassFr = "5 héros classiques + 9 circuits 30 j (MYTHIQUES et VIP non inclus)", PassEn = "5 classic heroes + 9 tracks for 30 days (MYTHIC heroes and VIP not included)",
                LifetimeFr = "Elaphe + Arsalan, à vie + 7 héros + 9 circuits + Paris/New York VIP + futurs", LifetimeEn = "Elaphe + Arsalan, for life + 7 heroes + 9 tracks + Paris/New York VIP + future ones" },
            new SubscriptionComparatorRow {
                LabelFr = "Tenues", LabelEn = "Outfits",
                ClubFr = "Toutes incluses", ClubEn = "All included",
                PassFr = "Non incluses (récompenses de saison à gagner)", PassEn = "Not included (season rewards to earn)",
                LifetimeFr = "Toutes incluses, à vie", LifetimeEn = "All included, for life" },
            new SubscriptionComparatorRow {
                LabelFr = "Progression saisonnière premium", LabelEn = "Premium seasonal progression",
                ClubFr = "Incluse", ClubEn = "Included",
                PassFr = "Incluse (cœur du pass, 30 j)", PassEn = "Included (core of the pass, 30 days)",
                LifetimeFr = "Incluse chaque saison, à vie", LifetimeEn = "Included every season, for life" },
            new SubscriptionComparatorRow {
                LabelFr = "Étoiles / cadeaux en course", LabelEn = "Stars / gifts in runs",
                ClubFr = "x2", ClubEn = "2x",
                PassFr = "x2 (30 j)", PassEn = "2x (30 days)",
                LifetimeFr = "x2, à vie", LifetimeEn = "2x, for life" },
            new SubscriptionComparatorRow {
                LabelFr = "Pub forcée / radios premium", LabelEn = "Forced ads / premium radio",
                ClubFr = "Aucune pub forcée, radios premium", ClubEn = "No forced ads, premium radio",
                PassFr = "Non inclus", PassEn = "Not included",
                LifetimeFr = "Aucune pub forcée, radios premium, à vie", LifetimeEn = "No forced ads, premium radio, for life" },
            new SubscriptionComparatorRow {
                LabelFr = "Renouvellement", LabelEn = "Renewal",
                ClubFr = "Automatique chaque mois", ClubEn = "Automatic every month",
                PassFr = "Aucun : fin après 30 jours", PassEn = "None: ends after 30 days",
                LifetimeFr = "Aucun, jamais", LifetimeEn = "None, ever" },
            new SubscriptionComparatorRow {
                LabelFr = "Résiliation", LabelEn = "Cancellation",
                ClubFr = "À tout moment dans le store, droits jusqu'à la fin du mois payé", ClubEn = "Anytime in the store, rights until the end of the paid month",
                PassFr = "Rien à résilier", PassEn = "Nothing to cancel",
                LifetimeFr = "Rien à résilier, droits jamais expirés", LifetimeEn = "Nothing to cancel, rights never expire" },
            new SubscriptionComparatorRow {
                LabelFr = "Essai gratuit", LabelEn = "Free trial",
                ClubFr = "7 jours (store, si éligible)", ClubEn = "7 days (store, if eligible)",
                PassFr = "Non", PassEn = "No",
                LifetimeFr = "Non", LifetimeEn = "No" },
        };

        public static SubscriptionPlan Get(SubscriptionPlanId id)
        {
            for (int i = 0; i < Plans.Length; i++) if (Plans[i].Id == id) return Plans[i];
            return null;
        }
    }

    /// <summary>État persisté d'un abonnement (JsonUtility-safe : que des types simples).</summary>
    [Serializable]
    public class SubscriptionState
    {
        public int PlanId;                 // (int)SubscriptionPlanId
        public int Status;                 // (int)SubscriptionStatus
        public long StartedUtcTicks;
        public long CurrentPeriodEndUtcTicks; // 0 = sans fin (à vie TEST)
        public long GraceEndUtcTicks;
        public bool AutoRenew;
        public bool IsTest;                // true = simulation locale, jamais un droit de production
        public string Source = "";         // "local-simulation" | "google-play" | "app-store"
        public string TransactionId = "";  // id store futur ; "TEST-..." en simulation
        public int RenewalCount;
        // Intégrité (audit 5.0.0) : tag HMAC-SHA256 de tous les champs
        // de droits, clé dérivée du secret d'installation lié à
        // l'appareil (EntitlementIntegrity). Un état donnant des droits
        // sans tag valide est rejeté/révoqué, jamais honoré.
        public int IntegrityVersion;
        public string IntegrityTag = "";
        // Dernière horloge UTC vue lors d'une écriture scellée : détecte
        // le recul d'horloge destiné à prolonger Club/Pass.
        public long LastSeenUtcTicks;
        // Registre « compte store » SIMULÉ (DEV uniquement) : dernier
        // achat TEST connu du faux store, pour tester la restauration
        // après un reset local des droits (comme un vrai store qui
        // retient l'achat hors de l'app). Ne donne AUCUN droit par
        // lui-même : seul Restore(), gaté DEV, le réapplique. Scellé
        // HMAC comme le reste (EntitlementIntegrity.Canonical).
        // Expiration forcée / remboursement / révocation l'effacent :
        // restaurer après ne ressuscite rien, comme sur un vrai store.
        public int LedgerPlanId;           // (int)SubscriptionPlanId, 0 = aucun achat TEST
        public long LedgerPeriodEndUtcTicks; // 0 = sans fin (Lifetime)
        public bool LedgerAutoRenew;
        public List<SubscriptionEvent> History = new List<SubscriptionEvent>();

        public SubscriptionPlanId Plan { get { return (SubscriptionPlanId)PlanId; } }
        public SubscriptionStatus StatusEnum { get { return (SubscriptionStatus)Status; } }
    }

    [Serializable]
    public class SubscriptionEvent
    {
        public long UtcTicks;
        public string Kind = "";    // subscribed, trial_started, renewed, cancelled, grace, expired, restored, refunded, revoked, test_granted...
        public string Detail = "";
        public bool IsTest;
    }

    /// <summary>Droits effectifs dérivés de l'état (source unique pour le gameplay).</summary>
    public struct PremiumEntitlements
    {
        public bool IsPremium;
        public bool IsTest;            // droits issus d'une simulation locale
        public bool AllCharactersUnlocked;
        /// <summary>Elaphe + Arsalan (MYTHIQUES) jouables : vrai pour
        /// Club mensuel ou Lifetime actif (PAS le Season Pass) et
        /// l'octroi OWNER TEST. Lu en direct à chaque sélection/course,
        /// jamais persisté : expiration = reverrouillage immédiat.</summary>
        public bool MythicHeroesUnlocked;
        /// <summary>Circuits VIP Paris (Elaphe) + New York (Arsalan)
        /// ouverts : même règle que les mythiques — Club mensuel ou
        /// Lifetime actif, JAMAIS le Season Pass seul. Explicite pour
        /// que l'UI test DEV et les contrôles n'aient pas à redériver
        /// la règle depuis IsClub.</summary>
        public bool VipTracksUnlocked;
        public bool AllSkinsUnlocked;
        public bool AllTracksUnlocked;
        public float RewardMultiplier; // 2 en Premium, 1 sinon
        public bool AdsDisabled;
        public bool IsLifetime;        // droits définitifs, sans expiration
        public bool SeasonPremiumTrack; // piste premium de progression saisonnière

        public static PremiumEntitlements None
        {
            get { return new PremiumEntitlements { IsPremium = false, RewardMultiplier = 1f }; }
        }
    }

    public enum BillingResultCode
    {
        Success = 0,
        SimulatedSuccess = 1,   // succès de simulation locale (TEST)
        UserCancelled = 2,
        AlreadyOwned = 3,
        NotOwned = 4,
        StoreUnavailable = 5,   // SDK/store non branché (stub)
        VerificationRequired = 6, // reçu à vérifier côté serveur avant octroi
        Error = 7
    }

    public class BillingResult
    {
        public BillingResultCode Code;
        public string Message;
        public bool Ok { get { return Code == BillingResultCode.Success || Code == BillingResultCode.SimulatedSuccess; } }
        public static BillingResult Of(BillingResultCode code, string message)
        {
            return new BillingResult { Code = code, Message = message };
        }
    }

    /// <summary>
    /// Facturation store. En production : Google Play Billing (Android) /
    /// StoreKit 2 (iOS). Le résultat d'un achat ne doit JAMAIS accorder le
    /// Premium sans vérification serveur du reçu (voir docs/OWNER_ADMIN.md).
    /// </summary>
    public interface IBillingService
    {
        string SourceName { get; }        // "local-simulation" | "google-play" | "app-store"
        bool IsSimulation { get; }
        bool IsAvailable { get; }
        BillingResult Purchase(SubscriptionPlanId plan);
        BillingResult RestorePurchases();
    }

    /// <summary>Gestion des droits d'abonnement du compte courant.</summary>
    public interface ISubscriptionService
    {
        SubscriptionState State { get; }
        PremiumEntitlements Entitlements { get; }
        event Action<SubscriptionState> OnChanged;
        BillingResult Subscribe(SubscriptionPlanId plan, bool withTrial);
        BillingResult Cancel();            // annule le renouvellement, droits jusqu'à fin de période
        BillingResult Restore();
        void Refresh();                    // applique expiration / fin de grâce selon l'horloge
    }


    /// <summary>
    /// Confirmation d'achat en attente (V4, PRIORITAIRE) : un simple clic
    /// sur une offre ne crée que CET objet, sans aucun droit. Le Premium
    /// ne s'active qu'après ConfirmPurchase(token, userConfirmed: true),
    /// c'est-à-dire après la modale explicite (offre, prix, durée,
    /// renouvellement, résiliation, mention TEST tant que le billing
    /// store n'est pas branché). Jeton à usage unique.
    /// </summary>
    public class PurchaseConfirmation
    {
        public string Token;
        public SubscriptionPlanId Plan;
        public bool WithTrial;
        public bool IsTestSimulation; // true tant que le billing réel n'est pas branché
        public string SummaryFr;
        public string SummaryEn;
    }

    /// <summary>
    /// Implémentation LOCALE SIMULÉE (TEST). Reproduit fidèlement le cycle
    /// de vie store (essai, renouvellement, annulation, grâce, expiration,
    /// restauration, remboursement) sans aucun paiement ni vérification.
    /// Horloge injectable pour les tests. Persistance déléguée à l'appelant
    /// via le callback onPersist (AdminStore en jeu).
    /// </summary>
    public class LocalSimulatedSubscriptionService : ISubscriptionService, IBillingService
    {
        private readonly Func<DateTime> _clockUtc;
        private readonly Action<SubscriptionState> _onPersist;
        private readonly bool _simulationAllowed;
        private readonly IEntitlementKeyProvider _keyProvider;
        private SubscriptionState _state;

        public event Action<SubscriptionState> OnChanged;

        /// <summary>Raison du dernier rejet d'état non fiable (forgerie,
        /// copie inter-appareils, simulation en PRODUCTION…), pour audit.
        /// Null si aucun rejet.</summary>
        public string LastRejectionReason { get; private set; }

        /// <summary>Simulation autorisée dans cet environnement ?
        /// DEV uniquement (FROST_DEV / éditeur / development build).
        /// STAGING passe par la sandbox du store et ne simule JAMAIS
        /// localement ; PRODUCTION ne simule rien.</summary>
        public bool SimulationAllowed { get { return _simulationAllowed; } }

        // Gate COMPILÉ, fail-closed et non contournable par l'appelant :
        // un build FROST_STAGING ou FROST_PRODUCTION refuse la
        // simulation même si un appelant passe simulationAllowed: true
        // (c'était le cas via AdminStore/OwnerToolsAllowed, qui couvre
        // DEV+STAGING pour le dashboard OWNER — le dashboard STAGING
        // reste ouvert, mais ses actions d'abonnement simulées
        // refusent proprement, la sandbox store étant la voie STAGING).
        // Sans symbole explicite, seul l'éditeur ou un development
        // build simule ; un build release nu refuse.
        private static bool CompiledSimulationAllowed
        {
            get
            {
#if FROST_PRODUCTION || FROST_STAGING
                return false;
#elif FROST_DEV || UNITY_EDITOR || DEVELOPMENT_BUILD
                return true;
#else
                return false;
#endif
            }
        }

        private static bool DefaultSimulationAllowed
        {
            get { return CompiledSimulationAllowed; }
        }

        public LocalSimulatedSubscriptionService(SubscriptionState restored,
            Func<DateTime> clockUtc = null, Action<SubscriptionState> onPersist = null)
            : this(restored, clockUtc, onPersist,
                   DefaultSimulationAllowed, EntitlementIntegrity.DefaultProvider)
        {
        }

        public LocalSimulatedSubscriptionService(SubscriptionState restored,
            Func<DateTime> clockUtc, Action<SubscriptionState> onPersist,
            bool simulationAllowed, IEntitlementKeyProvider keyProvider)
        {
            _state = restored ?? new SubscriptionState();
            if (_state.History == null) _state.History = new List<SubscriptionEvent>();
            if (_state.History.Count > 200)
                _state.History.RemoveRange(0, _state.History.Count - 200);
            _clockUtc = clockUtc ?? (() => DateTime.UtcNow);
            _onPersist = onPersist;
            // Le gate compilé prime sur l'appelant (voir ci-dessus).
            _simulationAllowed = simulationAllowed && CompiledSimulationAllowed;
            _keyProvider = keyProvider ?? EntitlementIntegrity.DefaultProvider;
            // Anti-forge dès la restauration : un état donnant des droits
            // sans tag HMAC valide (édition JSON, copie d'un autre
            // appareil, ancien état non signé, TEST en PRODUCTION) est
            // révoqué immédiatement, avant tout accès aux droits.
            string rejection = UntrustedReason();
            if (rejection != null) RevokeUntrusted(rejection);
        }

        /// <summary>Null si l'état courant est fiable, sinon la raison du
        /// rejet. Vérifié à la restauration ET à chaque Refresh : une
        /// mutation en mémoire de l'état exposé est aussi détectée.</summary>
        private string UntrustedReason()
        {
            string structural = EntitlementIntegrity.ValidateSimulationState(
                _state, Now, _simulationAllowed);
            if (structural != null) return structural;
            // Le registre store TEST est aussi scellé : un ledger forgé
            // (état local reset, achat inventé) ne doit pas pouvoir être
            // « restauré » en droits, même en DEV.
            if ((EntitlementIntegrity.RequiresSeal(_state.StatusEnum)
                    || _state.LedgerPlanId != (int)SubscriptionPlanId.None)
                && !EntitlementIntegrity.Verify(_state, _keyProvider))
                return "tag_hmac_invalide";
            return null;
        }

        private void RevokeUntrusted(string reason)
        {
            LastRejectionReason = reason;
            _state.Status = (int)SubscriptionStatus.Revoked;
            _state.AutoRenew = false;
            Log("untrusted_entitlement_rejected",
                "Droit local rejeté (" + reason + ") : révocation et reverrouillage.");
            Commit();
        }

        private BillingResult SimulationRefused()
        {
            return BillingResult.Of(BillingResultCode.StoreUnavailable,
                "Simulation TEST interdite hors DEV (STAGING = sandbox store, PRODUCTION = billing réel).");
        }

        public string SourceName { get { return "local-simulation"; } }
        public bool IsSimulation { get { return true; } }
        public bool IsAvailable { get { return _simulationAllowed; } }
        public SubscriptionState State { get { Refresh(); return _state; } }

        private DateTime Now { get { return _clockUtc(); } }

        public PremiumEntitlements Entitlements
        {
            get
            {
                Refresh();
                // Défense en profondeur : aucun droit TEST en PRODUCTION,
                // même si l'état était muté en mémoire après restauration.
                if (_state.IsTest && !_simulationAllowed)
                    return PremiumEntitlements.None;
                bool active = _state.StatusEnum == SubscriptionStatus.Trial
                    || _state.StatusEnum == SubscriptionStatus.Active
                    || _state.StatusEnum == SubscriptionStatus.Cancelled
                    || _state.StatusEnum == SubscriptionStatus.GracePeriod;
                if (!active) return PremiumEntitlements.None;
                bool isPass = _state.Plan == SubscriptionPlanId.SeasonPass;
                return new PremiumEntitlements
                {
                    IsPremium = true,
                    IsTest = _state.IsTest,
                    AllCharactersUnlocked = true,
                    MythicHeroesUnlocked = !isPass, // Club/Lifetime uniquement : le Season Pass (achat 30 j, pas un abonnement) n'ouvre ni mythiques ni VIP
                    VipTracksUnlocked = !isPass,    // Paris + New York VIP : même règle, Pass exclu
                    // Pass : tenues et sans-pub réservés au Club/Lifetime.
                    AllSkinsUnlocked = !isPass,
                    AllTracksUnlocked = true,
                    RewardMultiplier = 2f,
                    AdsDisabled = !isPass,
                    IsLifetime = SubscriptionCatalog.IsLifetimePlan(_state.Plan),
                    // Les 3 offres incluent la piste saisonnière premium ;
                    // chez le Pass c'est le cœur, Club/Lifetime l'incluent.
                    SeasonPremiumTrack = true
                };
            }
        }

        // ---------------- opérations joueur (simulées) ----------------

        /// <summary>
        /// Activation SIMULÉE TEST. Gate P0-2 à la charge de l'appelant
        /// (logique pure sans Unity) : boutique = DevTools.Enabled
        /// uniquement, dashboard = PIN OWNER, QA = directeurs. Aucun
        /// appelant joueur en build store. Changement de formule :
        /// remplace le plan courant sans remboursement du temps restant
        /// — l'UI avertit explicitement avant confirmation (P1), y
        /// compris la perte des tenues Club -> Pass ; les grants
        /// persistés sont réconciliés par AdminStore via OnChanged.
        /// </summary>
        public BillingResult Subscribe(SubscriptionPlanId planId, bool withTrial)
        {
            if (!_simulationAllowed) return SimulationRefused();
            SubscriptionPlan plan = SubscriptionCatalog.Get(planId);
            if (plan == null) return BillingResult.Of(BillingResultCode.Error, "Formule inconnue.");
            Refresh();
            // V4 : l'annuel legacy n'est plus vendu, même en simulation.
            if (planId == SubscriptionPlanId.PremiumYearly)
                return BillingResult.Of(BillingResultCode.Error,
                    "Formule annuelle retirée de la vente (V4) : Club ELARUSH, Pass de saison ou À vie.");
            // Lifetime actif : définitif. Aucune autre formule ne peut le
            // remplacer, le raccourcir ou le faire expirer.
            if (Entitlements.IsPremium && SubscriptionCatalog.IsLifetimePlan(_state.Plan))
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "ELARUSH à vie déjà actif : droits définitifs, rien d'autre à acheter (TEST).");
            if (Entitlements.IsPremium && _state.Plan == planId)
                return BillingResult.Of(BillingResultCode.AlreadyOwned, "Déjà abonné à cette formule (TEST).");

            DateTime now = Now;
            bool trial = withTrial && plan.TrialDays > 0;
            _state.PlanId = (int)planId;
            _state.Status = (int)(trial ? SubscriptionStatus.Trial : SubscriptionStatus.Active);
            _state.StartedUtcTicks = now.Ticks;
            _state.LastSeenUtcTicks = now.Ticks; // nouveau droit : horloge de référence réinitialisée
            int days = trial ? plan.TrialDays : plan.PeriodDays;
            _state.CurrentPeriodEndUtcTicks = plan.PeriodDays == 0 && !trial
                ? 0 : now.AddDays(days).Ticks;
            _state.GraceEndUtcTicks = 0;
            _state.AutoRenew = plan.Recurring && plan.PeriodDays > 0; // Pass : jamais de renouvellement auto
            _state.IsTest = true;
            _state.Source = SourceName;
            _state.TransactionId = "TEST-" + now.Ticks.ToString("X");
            _state.RenewalCount = 0;
            Log(trial ? "trial_started" : "subscribed",
                plan.DisplayNameFr + " — SIMULATION locale, aucun paiement.");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                "Abonnement TEST activé (simulation, aucun paiement réel).");
        }

        public BillingResult Cancel()
        {
            if (!_simulationAllowed) return SimulationRefused();
            Refresh();
            if (!Entitlements.IsPremium)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement actif à annuler.");
            // Lifetime / Pass : achats uniques, rien à résilier, et la
            // résiliation ne doit JAMAIS retirer des droits définitifs.
            if (SubscriptionCatalog.IsLifetimePlan(_state.Plan))
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "ELARUSH à vie : achat unique définitif, rien à résilier, droits conservés à vie (TEST).");
            if (_state.Plan == SubscriptionPlanId.SeasonPass)
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "Season Pass : aucun renouvellement, rien à résilier ; fin automatique après 30 jours (TEST).");
            _state.AutoRenew = false;
            if (_state.StatusEnum == SubscriptionStatus.Active || _state.StatusEnum == SubscriptionStatus.Trial)
                _state.Status = (int)SubscriptionStatus.Cancelled;
            Log("cancelled", "Renouvellement annulé (TEST) ; droits jusqu'à la fin de période.");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                "Annulation TEST enregistrée ; Premium actif jusqu'à la fin de période.");
        }

        /// <summary>Restauration TEST (DEV) : réapplique le dernier
        /// achat du registre « compte store » simulé, comme un vrai
        /// store après réinstallation / reset local. Un achat expiré,
        /// remboursé ou révoqué a été effacé du registre et ne revient
        /// pas. En production : interroger le store puis vérifier les
        /// reçus côté serveur, jamais ce registre local.</summary>
        public BillingResult Restore()
        {
            if (!_simulationAllowed) return SimulationRefused();
            Refresh();
            if (Entitlements.IsPremium)
            {
                Log("restored", "Restauration TEST : droits déjà actifs localement.");
                Commit();
                return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                    "Abonnement TEST déjà actif (restauration sans changement).");
            }
            SubscriptionPlanId ledgerPlan = (SubscriptionPlanId)_state.LedgerPlanId;
            SubscriptionPlan plan = SubscriptionCatalog.Get(ledgerPlan);
            bool ledgerLive = plan != null
                && (SubscriptionCatalog.IsLifetimePlan(ledgerPlan)
                    || _state.LedgerPeriodEndUtcTicks > Now.Ticks);
            if (!ledgerLive)
            {
                Log("restored", "Restauration TEST : aucun achat TEST restaurable.");
                Commit();
                return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                    "Aucun achat TEST à restaurer (registre store simulé vide ou expiré).");
            }
            DateTime now = Now;
            _state.PlanId = (int)ledgerPlan;
            _state.Status = (int)(_state.LedgerAutoRenew
                ? SubscriptionStatus.Active : SubscriptionStatus.Cancelled);
            // Lifetime restauré : définitif, jamais « annulé ».
            if (SubscriptionCatalog.IsLifetimePlan(ledgerPlan)
                || ledgerPlan == SubscriptionPlanId.SeasonPass)
                _state.Status = (int)SubscriptionStatus.Active;
            _state.StartedUtcTicks = now.Ticks;
            _state.LastSeenUtcTicks = now.Ticks;
            _state.CurrentPeriodEndUtcTicks = _state.LedgerPeriodEndUtcTicks;
            _state.GraceEndUtcTicks = 0;
            _state.AutoRenew = _state.LedgerAutoRenew;
            _state.IsTest = true;
            _state.Source = SourceName;
            _state.TransactionId = "TEST-RESTORE-" + now.Ticks.ToString("X");
            // Un achat renouvelé plusieurs fois peut finir loin dans le
            // futur : le compteur doit couvrir la durée restaurée,
            // sinon la validation structurelle la rejette (durée forgée).
            _state.RenewalCount = plan.PeriodDays > 0
                && _state.CurrentPeriodEndUtcTicks > now.Ticks
                ? (int)((_state.CurrentPeriodEndUtcTicks - now.Ticks)
                    / (TimeSpan.TicksPerDay * plan.PeriodDays)) + 1
                : 0;
            Log("restored", plan.DisplayNameFr
                + " restauré depuis le registre store simulé (TEST, aucun paiement).");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                "Achat TEST restauré : " + plan.DisplayNameFr + " (simulation, aucun paiement réel).");
        }

        /// <summary>Reset des droits TEST locaux (DEV) : retour joueur
        /// gratuit immédiat, mythiques/VIP reverrouillés. Par défaut le
        /// registre store simulé est conservé, donc Restore() peut
        /// réappliquer l'achat (scénario réinstallation) ;
        /// clearStoreLedger: true oublie aussi l'achat TEST.</summary>
        public BillingResult ResetTestEntitlements(bool clearStoreLedger = false)
        {
            if (!_simulationAllowed) return SimulationRefused();
            _pendingPurchase = null;
            Log("test_reset", clearStoreLedger
                ? "Droits TEST réinitialisés et registre store simulé effacé."
                : "Droits TEST réinitialisés (registre store simulé conservé pour restauration).");
            SubscriptionState fresh = new SubscriptionState
            {
                History = _state.History,
                LedgerPlanId = clearStoreLedger ? 0 : _state.LedgerPlanId,
                LedgerPeriodEndUtcTicks = clearStoreLedger
                    ? 0 : _state.LedgerPeriodEndUtcTicks,
                LedgerAutoRenew = !clearStoreLedger && _state.LedgerAutoRenew,
            };
            _state = fresh;
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                clearStoreLedger
                    ? "Droits TEST réinitialisés, achat TEST oublié."
                    : "Droits TEST réinitialisés (restauration TEST possible).");
        }

        public BillingResult Purchase(SubscriptionPlanId plan) { return Subscribe(plan, withTrial: true); }
        public BillingResult RestorePurchases() { return Restore(); }


        // ---------------- achat confirmé (jamais sur simple clic) ----------------
        private PurchaseConfirmation _pendingPurchase;
        private int _pendingNonce;

        /// <summary>Étape 1 (clic sur l'offre) : prépare la confirmation,
        /// n'active RIEN, ne débite RIEN. Retourne null si formule
        /// inconnue/non vendable (annuel legacy, TEST OWNER).</summary>
        public PurchaseConfirmation BeginPurchase(SubscriptionPlanId planId, bool withTrial)
        {
            if (!_simulationAllowed) { _pendingPurchase = null; return null; }
            SubscriptionPlan plan = SubscriptionCatalog.Get(planId);
            if (plan == null || !plan.Sellable) { _pendingPurchase = null; return null; }
            _pendingNonce++;
            bool trial = withTrial && plan.TrialDays > 0;
            _pendingPurchase = new PurchaseConfirmation
            {
                Token = "confirm-" + planId + "-" + _pendingNonce + "-" + Now.Ticks.ToString("X"),
                Plan = planId,
                WithTrial = trial,
                IsTestSimulation = true, // billing store non branché
                SummaryFr = plan.DisplayNameFr + " — " + plan.PriceLabelFr + " · "
                    + plan.DurationLabelFr + ". " + plan.RenewalFr + " " + plan.CancellationFr
                    + " SIMULATION TEST : aucun paiement réel, aucun débit.",
                SummaryEn = plan.DisplayNameEn + " — " + plan.PriceLabelEn + " · "
                    + plan.DurationLabelEn + ". " + plan.RenewalEn + " " + plan.CancellationEn
                    + " TEST SIMULATION: no real payment, no charge.",
            };
            return _pendingPurchase;
        }

        /// <summary>Étape 2 : activation uniquement si l'utilisateur a
        /// explicitement confirmé (userConfirmed) avec le jeton en cours.
        /// Sans confirmation, mauvais jeton ou rejeu : refus, aucun droit.</summary>
        public BillingResult ConfirmPurchase(string token, bool userConfirmed)
        {
            if (_pendingPurchase == null || token == null || token != _pendingPurchase.Token)
                return BillingResult.Of(BillingResultCode.Error,
                    "Confirmation expirée ou invalide : aucun achat effectué.");
            PurchaseConfirmation pending = _pendingPurchase;
            _pendingPurchase = null; // usage unique, même en cas de refus
            if (!userConfirmed)
                return BillingResult.Of(BillingResultCode.UserCancelled,
                    "Achat non confirmé : aucun droit activé, aucun débit.");
            return Subscribe(pending.Plan, pending.WithTrial);
        }

        /// <summary>Abandon de la modale (retour Android inclus) : aucun achat.</summary>
        public void CancelPendingPurchase() { _pendingPurchase = null; }

        public bool HasPendingPurchase { get { return _pendingPurchase != null; } }

        // ---------------- simulations OWNER (dashboard) ----------------
        // Chaque méthode reproduit un événement store pour tester le jeu
        // dans tous les états. Toutes sont étiquetées TEST et journalisées.

        /// <summary>Renouvellement réussi : prolonge d'une période.</summary>
        public BillingResult SimulateRenewal()
        {
            if (!_simulationAllowed) return SimulationRefused();
            Refresh();
            if (SubscriptionCatalog.IsLifetimePlan(_state.Plan))
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "ELARUSH à vie : aucun renouvellement, droits définitifs (TEST).");
            SubscriptionPlan plan = SubscriptionCatalog.Get(_state.Plan);
            // Renouvellement possible aussi depuis GracePeriod/OnHold :
            // c'est le paiement de rattrapage qui réactive les droits.
            SubscriptionStatus s = _state.StatusEnum;
            bool renewable = s == SubscriptionStatus.Trial || s == SubscriptionStatus.Active
                || s == SubscriptionStatus.Cancelled || s == SubscriptionStatus.GracePeriod
                || s == SubscriptionStatus.OnHold;
            if (plan == null || !renewable)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement actif à renouveler.");
            DateTime end = _state.CurrentPeriodEndUtcTicks > 0
                ? new DateTime(_state.CurrentPeriodEndUtcTicks, DateTimeKind.Utc) : Now;
            if (end < Now) end = Now;
            _state.CurrentPeriodEndUtcTicks = plan.PeriodDays == 0 ? 0 : end.AddDays(plan.PeriodDays).Ticks;
            _state.Status = (int)SubscriptionStatus.Active;
            // Pass de saison : JAMAIS de renouvellement automatique,
            // même après un renouvellement simulé OWNER (sinon Refresh
            // le prolongerait indéfiniment à l'horloge).
            _state.AutoRenew = plan.Recurring && plan.PeriodDays > 0;
            _state.GraceEndUtcTicks = 0;
            _state.RenewalCount++;
            Log("renewed", "Renouvellement simulé n°" + _state.RenewalCount + " (TEST).");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess, "Renouvellement TEST simulé.");
        }

        /// <summary>Échec de paiement au renouvellement : période de grâce (droits maintenus).</summary>
        public BillingResult SimulatePaymentFailure(int graceDays = 7)
        {
            if (!_simulationAllowed) return SimulationRefused();
            if (!Entitlements.IsPremium)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement actif.");
            // Grâce = échec de renouvellement : seuls les abonnements
            // récurrents (Club) y ont droit. Lifetime/Pass sont des
            // achats uniques, un "échec" ne doit jamais les suspendre.
            SubscriptionPlan current = SubscriptionCatalog.Get(_state.Plan);
            if (current == null || !current.Recurring)
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "Achat unique (Pass/Lifetime) : aucune période de grâce, droits inchangés (TEST).");
            _state.Status = (int)SubscriptionStatus.GracePeriod;
            _state.GraceEndUtcTicks = Now.AddDays(Math.Max(1, graceDays)).Ticks;
            Log("grace", "Échec de paiement simulé : période de grâce " + graceDays + " j (TEST).");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess, "Période de grâce TEST simulée.");
        }

        /// <summary>Expiration immédiate (fin de période sans renouvellement).</summary>
        public BillingResult SimulateExpiration()
        {
            if (!_simulationAllowed) return SimulationRefused();
            if (_state.StatusEnum == SubscriptionStatus.None)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement.");
            if (SubscriptionCatalog.IsLifetimePlan(_state.Plan))
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "ELARUSH à vie n'expire jamais : expiration refusée (TEST).");
            _state.Status = (int)SubscriptionStatus.Expired;
            _state.AutoRenew = false;
            Log("expired", "Expiration simulée (TEST) ; droits Premium retirés.");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess, "Expiration TEST simulée.");
        }

        /// <summary>Remboursement : droits retirés immédiatement (comme les stores).</summary>
        public BillingResult SimulateRefund()
        {
            if (!_simulationAllowed) return SimulationRefused();
            if (_state.StatusEnum == SubscriptionStatus.None)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement.");
            _state.Status = (int)SubscriptionStatus.Refunded;
            _state.AutoRenew = false;
            Log("refunded", "Remboursement simulé (TEST) ; droits Premium retirés immédiatement.");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess, "Remboursement TEST simulé.");
        }

        /// <summary>Octroi OWNER direct du Premium complet TEST (mode test propriétaire).</summary>
        public BillingResult GrantOwnerTestPremium()
        {
            BillingResult r = Subscribe(SubscriptionPlanId.PremiumLifetimeTest, withTrial: false);
            if (r.Ok) { Log("test_granted", "Premium complet accordé par le OWNER (TEST, sans paiement)."); Commit(); }
            return r;
        }

        /// <summary>
        /// Migration 3.1 (fusion du double système) : importe un droit
        /// Club/Pass acheté dans l'ancien MetaHub (MetaData.ClubEndUtcTicks /
        /// SeasonPassEndUtcTicks) dans l'état unique, en conservant la date
        /// de fin d'origine. Sans renouvellement automatique : l'ancien
        /// système n'en avait pas. Refuse si un droit actif couvre déjà
        /// au-delà de la date importée (jamais de régression).
        /// </summary>
        public BillingResult ImportLegacyTestEntitlement(SubscriptionPlanId planId, long endUtcTicks)
        {
            if (!_simulationAllowed) return SimulationRefused();
            SubscriptionPlan plan = SubscriptionCatalog.Get(planId);
            if (plan == null || endUtcTicks <= Now.Ticks)
                return BillingResult.Of(BillingResultCode.Error, "Droit legacy expiré ou formule inconnue.");
            Refresh();
            if (Entitlements.IsPremium && _state.CurrentPeriodEndUtcTicks >= endUtcTicks)
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "Un abonnement actif couvre déjà cette période (TEST).");
            // Jamais de rétrogradation silencieuse : un Club actif
            // (tenues + sans-pub) n'est pas remplacé par un Pass legacy
            // plus long ; le Club ira à son terme, migration ensuite.
            if (Entitlements.IsPremium
                && _state.Plan != SubscriptionPlanId.SeasonPass
                && planId == SubscriptionPlanId.SeasonPass)
                return BillingResult.Of(BillingResultCode.AlreadyOwned,
                    "Club actif : migration Pass legacy refusée (pas de rétrogradation).");
            _state.PlanId = (int)planId;
            _state.Status = (int)SubscriptionStatus.Active;
            _state.StartedUtcTicks = Now.Ticks;
            _state.LastSeenUtcTicks = Now.Ticks;
            _state.CurrentPeriodEndUtcTicks = endUtcTicks;
            _state.GraceEndUtcTicks = 0;
            _state.AutoRenew = false;
            _state.IsTest = true;
            _state.Source = "legacy-meta-migration";
            _state.TransactionId = "TEST-LEGACY-" + Now.Ticks.ToString("X");
            Log("legacy_migrated",
                plan.DisplayNameFr + " importé de l'ancien MetaHub (TEST, fin conservée).");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                "Abonnement TEST migré depuis l'ancien système.");
        }

        /// <summary>Retire tout abonnement simulé, registre store
        /// inclus (retour joueur gratuit, rien à restaurer). Volontairement
        /// non gaté : ne fait que RETIRER des droits, donc aussi
        /// utilisable en STAGING/PRODUCTION pour purger un état TEST.</summary>
        public void ClearSimulation()
        {
            Log("simulation_cleared", "Simulation d'abonnement effacée par le OWNER.");
            SubscriptionState fresh = new SubscriptionState { History = _state.History };
            _state = fresh;
            Commit();
        }

        // ---------------- horloge / transitions automatiques ----------------

        public void Refresh()
        {
            // Anti-forge continu : tag/structure revérifiés à chaque
            // lecture des droits, pas seulement au chargement.
            string rejection = UntrustedReason();
            if (rejection != null) { RevokeUntrusted(rejection); return; }

            DateTime now = Now;
            bool changed = false;
            SubscriptionStatus s = _state.StatusEnum;

            // Recul d'horloge > 1 jour par rapport à la dernière écriture
            // scellée : tentative de prolonger Club/Pass en trichant sur
            // la date. Expiration immédiate (Lifetime non concerné : il
            // n'a pas de date de fin à protéger). Un vrai abonnement se
            // revaliderait auprès du store/serveur.
            if (EntitlementIntegrity.RequiresSeal(s)
                && !SubscriptionCatalog.IsLifetimePlan(_state.Plan)
                && _state.LastSeenUtcTicks > 0
                && now.Ticks < _state.LastSeenUtcTicks - TimeSpan.TicksPerDay)
            {
                _state.Status = (int)SubscriptionStatus.Expired;
                _state.AutoRenew = false;
                Log("clock_rollback_expired",
                    "Recul d'horloge détecté (TEST) ; droits expirés et reverrouillés.");
                Commit();
                return;
            }

            if (s == SubscriptionStatus.GracePeriod && _state.GraceEndUtcTicks > 0
                && now.Ticks > _state.GraceEndUtcTicks)
            {
                // Grâce écoulée sans paiement : compte en attente (droits coupés),
                // comme Google Play "account hold". Un renouvellement simulé réactive.
                _state.Status = (int)SubscriptionStatus.OnHold;
                Log("on_hold", "Fin de période de grâce (TEST) ; droits suspendus.");
                changed = true;
            }
            else if ((s == SubscriptionStatus.Trial || s == SubscriptionStatus.Active
                      || s == SubscriptionStatus.Cancelled)
                     && _state.CurrentPeriodEndUtcTicks > 0
                     && now.Ticks > _state.CurrentPeriodEndUtcTicks)
            {
                // V4 : l'annuel legacy ne se renouvelle plus, même si un
                // ancien état porte encore AutoRenew=true.
                SubscriptionPlan plan = SubscriptionCatalog.Get(_state.Plan);
                int days = plan != null && plan.PeriodDays > 0 ? plan.PeriodDays : 30;
                // Rattrapage borné : au-delà de 2 périodes sans aucune
                // revalidation, l'horloge locale ne prolonge plus rien
                // (avant : boucle infinie, Club éternel hors-ligne).
                bool withinCatchUp = now.Ticks
                    <= _state.CurrentPeriodEndUtcTicks + 2L * days * TimeSpan.TicksPerDay;
                if (_state.AutoRenew && s != SubscriptionStatus.Cancelled
                    && _state.Plan != SubscriptionPlanId.PremiumYearly
                    && withinCatchUp)
                {
                    // En production, ce renouvellement viendrait du store +
                    // vérification serveur, jamais d'une horloge locale.
                    DateTime end = new DateTime(_state.CurrentPeriodEndUtcTicks, DateTimeKind.Utc);
                    while (end.Ticks <= now.Ticks) { end = end.AddDays(days); _state.RenewalCount++; }
                    _state.CurrentPeriodEndUtcTicks = end.Ticks;
                    _state.Status = (int)SubscriptionStatus.Active;
                    Log("renewed", "Renouvellement automatique simulé (TEST).");
                }
                else
                {
                    _state.Status = (int)SubscriptionStatus.Expired;
                    Log("expired", "Fin de période sans renouvellement (TEST).");
                }
                changed = true;
            }
            if (changed) Commit();
        }

        private void Log(string kind, string detail)
        {
            _state.History.Add(new SubscriptionEvent
            {
                UtcTicks = Now.Ticks, Kind = kind, Detail = detail, IsTest = true
            });
            if (_state.History.Count > 200)
                _state.History.RemoveRange(0, _state.History.Count - 200);
        }

        /// <summary>Aligne le registre store simulé sur l'état courant
        /// avant scellement : droit vivant (essai/actif/annulé/grâce/
        /// attente) = achat restaurable ; expiré/remboursé/révoqué =
        /// achat effacé du registre ; aucun droit local (None, ex.
        /// reset) = registre inchangé, la restauration reste possible.</summary>
        private void SyncLedger()
        {
            switch (_state.StatusEnum)
            {
                case SubscriptionStatus.Trial:
                case SubscriptionStatus.Active:
                case SubscriptionStatus.Cancelled:
                case SubscriptionStatus.GracePeriod:
                case SubscriptionStatus.OnHold:
                    _state.LedgerPlanId = _state.PlanId;
                    _state.LedgerPeriodEndUtcTicks = _state.CurrentPeriodEndUtcTicks;
                    _state.LedgerAutoRenew = _state.AutoRenew;
                    break;
                case SubscriptionStatus.Expired:
                case SubscriptionStatus.Refunded:
                case SubscriptionStatus.Revoked:
                    _state.LedgerPlanId = (int)SubscriptionPlanId.None;
                    _state.LedgerPeriodEndUtcTicks = 0;
                    _state.LedgerAutoRenew = false;
                    break;
            }
        }

        private void Commit()
        {
            SyncLedger();
            // Toute écriture est scellée AVANT persistance : aucun état
            // donnant des droits ne touche le disque sans tag HMAC.
            if (Now.Ticks > _state.LastSeenUtcTicks)
                _state.LastSeenUtcTicks = Now.Ticks;
            EntitlementIntegrity.Seal(_state, _keyProvider);
            if (_onPersist != null) _onPersist(_state);
            Action<SubscriptionState> handler = OnChanged;
            if (handler != null) handler(_state);
        }
    }

    // =====================================================================
    // STUBS STORES — points d'intégration, AUCUN comportement simulé.
    // Ils refusent proprement tant que les comptes stores, les produits et
    // la vérification serveur n'existent pas. Voir docs/OWNER_ADMIN.md.
    // =====================================================================

    /// <summary>
    /// Google Play Billing (futur). Intégration prévue :
    ///  1. Produits d'abonnement créés dans Play Console (ids du catalogue).
    ///  2. SDK Play Billing Library (ou Unity IAP) : queryProductDetails,
    ///     launchBillingFlow, acknowledge/consume.
    ///  3. Envoi du purchaseToken au backend -> vérification via
    ///     Google Play Developer API (purchases.subscriptionsv2.get).
    ///  4. Real-time Developer Notifications (Pub/Sub) pour renouvellements,
    ///     annulations, remboursements, période de grâce.
    /// Tant que 1-4 n'existent pas, ce stub ne vend rien.
    /// </summary>
    public class GooglePlayBillingStub : IBillingService, IStoreBillingProvider
    {
        private readonly GooglePlayReceiptValidator _validator;

        public GooglePlayBillingStub(IServerReceiptVerifier serverVerifier = null)
        {
            _validator = new GooglePlayReceiptValidator(serverVerifier);
        }

        public string SourceName { get { return "google-play"; } }
        public bool IsSimulation { get { return false; } }
        public bool IsAvailable { get { return false; } }

        /// <summary>Contrôles structurels client + délégation serveur.
        /// Sans backend configuré : VerificationRequired, jamais Valid.</summary>
        public ReceiptValidationResult ValidateReceipt(
            StoreReceipt receipt, SubscriptionPlanId expectedPlan, DateTime nowUtc)
        {
            return _validator.Validate(receipt, expectedPlan, nowUtc);
        }
        public BillingResult Purchase(SubscriptionPlanId plan)
        {
            return BillingResult.Of(BillingResultCode.StoreUnavailable,
                "Google Play Billing non branché : compte Play Console, produits et vérification serveur requis (docs/OWNER_ADMIN.md).");
        }
        public BillingResult RestorePurchases()
        {
            return BillingResult.Of(BillingResultCode.StoreUnavailable,
                "Google Play Billing non branché : restauration impossible sans SDK ni backend.");
        }
    }

    /// <summary>
    /// StoreKit 2 (futur, iOS). Intégration prévue :
    ///  1. Produits auto-renouvelables dans App Store Connect + groupe
    ///     d'abonnement, Sandbox testers pour les tests.
    ///  2. StoreKit 2 : Product.products, purchase(), Transaction.updates,
    ///     AppStore.sync() pour la restauration.
    ///  3. Vérification serveur : App Store Server API + notifications
    ///     V2 (signedPayload JWS) avant tout octroi Premium.
    /// Tant que 1-3 n'existent pas, ce stub ne vend rien.
    /// </summary>
    public class StoreKitBillingStub : IBillingService, IStoreBillingProvider
    {
        public string SourceName { get { return "app-store"; } }
        public bool IsSimulation { get { return false; } }
        public bool IsAvailable { get { return false; } }
        public ReceiptValidationResult ValidateReceipt(
            StoreReceipt receipt, SubscriptionPlanId expectedPlan, DateTime nowUtc)
        {
            return ReceiptValidationResult.Of(
                ReceiptValidationStatus.ProviderUnavailable,
                "StoreKit non branché : vérification serveur App Store requise.",
                expectedPlan);
        }
        public BillingResult Purchase(SubscriptionPlanId plan)
        {
            return BillingResult.Of(BillingResultCode.StoreUnavailable,
                "StoreKit non branché : compte App Store Connect, produits Sandbox et vérification serveur requis (docs/OWNER_ADMIN.md).");
        }
        public BillingResult RestorePurchases()
        {
            return BillingResult.Of(BillingResultCode.StoreUnavailable,
                "StoreKit non branché : restauration impossible sans SDK ni backend.");
        }
    }

    /// <summary>
    /// Point d'accès unique du gameplay aux droits Premium.
    /// Aujourd'hui : alimenté par la simulation locale (TEST) via AdminStore.
    /// Demain : alimenté par l'état vérifié serveur, même API.
    /// Le gameplay ne doit jamais lire SubscriptionState directement.
    /// </summary>
    public static class PremiumAccess
    {
        private static ISubscriptionService _service;
        public static void Bind(ISubscriptionService service) { _service = service; }
        public static ISubscriptionService Service { get { return _service; } }
        public static PremiumEntitlements Entitlements
        {
            get { return _service != null ? _service.Entitlements : PremiumEntitlements.None; }
        }
        public static bool IsPremium { get { return Entitlements.IsPremium; } }
        /// <summary>Formule courante (None si aucun service lié).</summary>
        public static SubscriptionPlanId Plan
        {
            get { return _service != null ? _service.State.Plan : SubscriptionPlanId.None; }
        }
        /// <summary>Club/Lifetime actif (mensuel, Lifetime, legacy annuel, à vie TEST) : tenues,
        /// sans-pub et radios premium inclus. Le Pass n'est PAS un Club.</summary>
        public static bool IsClub
        {
            get { return Entitlements.IsPremium && Plan != SubscriptionPlanId.SeasonPass; }
        }
        /// <summary>Pass de saison actif (héros/circuits 30 j, sans tenues).</summary>
        public static bool IsPass
        {
            get { return Entitlements.IsPremium && Plan == SubscriptionPlanId.SeasonPass; }
        }
        /// <summary>Lifetime actif : droits définitifs, jamais expirés.</summary>
        public static bool IsLifetime { get { return Entitlements.IsLifetime; } }
        /// <summary>Elaphe/Arsalan jouables maintenant (droit actif
        /// Club/Pass/Lifetime/TEST). À relire à chaque sélection et
        /// chaque départ de course : jamais mis en cache côté héros.</summary>
        public static bool HasMythicHeroes
        {
            get { return Entitlements.MythicHeroesUnlocked; }
        }
        /// <summary>Paris + New York VIP ouverts maintenant (Club ou
        /// Lifetime actif, jamais le Season Pass seul).</summary>
        public static bool HasVipTracks
        {
            get { return Entitlements.VipTracksUnlocked; }
        }
        /// <summary>Piste premium de progression saisonnière (3 offres).</summary>
        public static bool HasSeasonPremiumTrack
        {
            get { return Entitlements.SeasonPremiumTrack; }
        }
        /// <summary>True si les droits viennent d'une simulation locale (badge TEST obligatoire).</summary>
        public static bool IsTestPremium { get { return Entitlements.IsPremium && Entitlements.IsTest; } }
    }
}
