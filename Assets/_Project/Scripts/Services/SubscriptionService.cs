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

    /// <summary>Formules proposées (prix indicatifs cahier V4 §12, à créer
    /// dans les stores). Valeurs 1/2 conservées pour les sauvegardes :
    /// PremiumMonthly = Club Frost mensuel, PremiumYearly = Club annuel.
    /// SeasonPass (4) ajouté en 3.1 : 30 jours, NON récurrent.</summary>
    public enum SubscriptionPlanId { None = 0, PremiumMonthly = 1, PremiumYearly = 2, PremiumLifetimeTest = 3, SeasonPass = 4 }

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
        public int PeriodDays;            // 30 / 365 ; 0 = à vie (TEST uniquement)
        public int TrialDays;
        public bool Recurring;            // true = renouvellement auto (Club) ; false = pass 30 j
        public bool TestOnly;             // jamais vendable en production
    }

    public static class SubscriptionCatalog
    {
        // Prix alignés cahier V4 §12 + MetaConfig (mêmes montants partout) :
        // Club Frost 3,49 $/mois, Pass de saison 5,99 $/30 j. Annuel :
        // cible cahier 24,99 $/an ramenée à 19,99 $ par le plafond dur
        // MetaConfig.MaxPriceCents (arbitrage Mustapha si le plafond saute).
        public static readonly SubscriptionPlan[] Plans =
        {
            new SubscriptionPlan { Id = SubscriptionPlanId.PremiumMonthly,
                ProductId = "frost_club_monthly",
                DisplayNameFr = "Club Frost — mensuel", DisplayNameEn = "Club Frost — Monthly",
                PriceLabelFr = "3,49 $/mois (indicatif)", PriceLabelEn = "$3.49/month (indicative)",
                PeriodDays = 30, TrialDays = 7, Recurring = true, TestOnly = false },
            new SubscriptionPlan { Id = SubscriptionPlanId.PremiumYearly,
                ProductId = "frost_club_yearly",
                DisplayNameFr = "Club Frost — annuel", DisplayNameEn = "Club Frost — Yearly",
                PriceLabelFr = "19,99 $/an (indicatif)", PriceLabelEn = "$19.99/year (indicative)",
                PeriodDays = 365, TrialDays = 7, Recurring = true, TestOnly = false },
            new SubscriptionPlan { Id = SubscriptionPlanId.SeasonPass,
                ProductId = "frost_season_pass_30d",
                DisplayNameFr = "Pass de saison (30 jours)", DisplayNameEn = "Season Pass (30 days)",
                PriceLabelFr = "5,99 $ / 30 jours (indicatif)", PriceLabelEn = "$5.99 / 30 days (indicative)",
                PeriodDays = 30, TrialDays = 0, Recurring = false, TestOnly = false },
            new SubscriptionPlan { Id = SubscriptionPlanId.PremiumLifetimeTest,
                ProductId = "frost_premium_lifetime_TEST",
                DisplayNameFr = "Premium à vie (TEST OWNER)", DisplayNameEn = "Premium Lifetime (OWNER TEST)",
                PriceLabelFr = "TEST — aucun paiement", PriceLabelEn = "TEST — no payment",
                PeriodDays = 0, TrialDays = 0, Recurring = false, TestOnly = true },
        };

        /// <summary>Avantages Club Frost (mensuel/annuel) — accès rapide complet.
        /// Tout reste aussi déblocable gratuitement en jouant (cahier §11).</summary>
        public static readonly string[] PremiumPerksFr =
        {
            "Les 5 héros débloqués tout de suite",
            "Toutes les tenues incluses",
            "Les 9 circuits ouverts",
            "Étoiles et cadeaux x2 en course",
            "Aucune pub forcée + radios premium (pub volontaire +25 conservée)",
            "Badge Club Frost sur le profil",
        };
        public static readonly string[] PremiumPerksEn =
        {
            "All 5 heroes unlocked right away",
            "All outfits included",
            "All 9 tracks open",
            "2x stars and gifts in runs",
            "No forced ads + premium radio (voluntary +25 ad kept)",
            "Club Frost profile badge",
        };

        /// <summary>Avantages Pass de saison (30 jours, sans renouvellement) :
        /// accès rapide héros + circuits, tenues NON incluses (différence Club).</summary>
        public static readonly string[] PassPerksFr =
        {
            "Les 5 héros débloqués pendant 30 jours",
            "Les 9 circuits ouverts pendant 30 jours",
            "Étoiles et cadeaux x2 en course",
            "Sans renouvellement automatique",
            "Tenues non incluses (voir Club Frost)",
        };
        public static readonly string[] PassPerksEn =
        {
            "All 5 heroes unlocked for 30 days",
            "All 9 tracks open for 30 days",
            "2x stars and gifts in runs",
            "No auto-renewal",
            "Outfits not included (see Club Frost)",
        };

        public static string[] PerksFr(SubscriptionPlanId id)
        {
            return id == SubscriptionPlanId.SeasonPass ? PassPerksFr : PremiumPerksFr;
        }
        public static string[] PerksEn(SubscriptionPlanId id)
        {
            return id == SubscriptionPlanId.SeasonPass ? PassPerksEn : PremiumPerksEn;
        }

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
        public bool AllSkinsUnlocked;
        public bool AllTracksUnlocked;
        public float RewardMultiplier; // 2 en Premium, 1 sinon
        public bool AdsDisabled;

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
        private SubscriptionState _state;

        public event Action<SubscriptionState> OnChanged;

        public LocalSimulatedSubscriptionService(SubscriptionState restored,
            Func<DateTime> clockUtc = null, Action<SubscriptionState> onPersist = null)
        {
            _state = restored ?? new SubscriptionState();
            if (_state.History == null) _state.History = new List<SubscriptionEvent>();
            _clockUtc = clockUtc ?? (() => DateTime.UtcNow);
            _onPersist = onPersist;
        }

        public string SourceName { get { return "local-simulation"; } }
        public bool IsSimulation { get { return true; } }
        public bool IsAvailable { get { return true; } }
        public SubscriptionState State { get { Refresh(); return _state; } }

        private DateTime Now { get { return _clockUtc(); } }

        public PremiumEntitlements Entitlements
        {
            get
            {
                Refresh();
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
                    // Pass : tenues et sans-pub réservés au Club Frost.
                    AllSkinsUnlocked = !isPass,
                    AllTracksUnlocked = true,
                    RewardMultiplier = 2f,
                    AdsDisabled = !isPass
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
            SubscriptionPlan plan = SubscriptionCatalog.Get(planId);
            if (plan == null) return BillingResult.Of(BillingResultCode.Error, "Formule inconnue.");
            Refresh();
            if (Entitlements.IsPremium && _state.Plan == planId)
                return BillingResult.Of(BillingResultCode.AlreadyOwned, "Déjà abonné à cette formule (TEST).");

            DateTime now = Now;
            bool trial = withTrial && plan.TrialDays > 0;
            _state.PlanId = (int)planId;
            _state.Status = (int)(trial ? SubscriptionStatus.Trial : SubscriptionStatus.Active);
            _state.StartedUtcTicks = now.Ticks;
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
            Refresh();
            if (!Entitlements.IsPremium)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement actif à annuler.");
            _state.AutoRenew = false;
            if (_state.StatusEnum == SubscriptionStatus.Active || _state.StatusEnum == SubscriptionStatus.Trial)
                _state.Status = (int)SubscriptionStatus.Cancelled;
            Log("cancelled", "Renouvellement annulé (TEST) ; droits jusqu'à la fin de période.");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                "Annulation TEST enregistrée ; Premium actif jusqu'à la fin de période.");
        }

        public BillingResult Restore()
        {
            // En production : interroger le store puis vérifier les reçus
            // côté serveur. Ici : on relit simplement l'état local simulé.
            Refresh();
            Log("restored", Entitlements.IsPremium
                ? "Restauration TEST : abonnement local retrouvé."
                : "Restauration TEST : aucun abonnement local.");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess,
                Entitlements.IsPremium ? "Abonnement TEST restauré." : "Aucun abonnement TEST à restaurer.");
        }

        public BillingResult Purchase(SubscriptionPlanId plan) { return Subscribe(plan, withTrial: true); }
        public BillingResult RestorePurchases() { return Restore(); }

        // ---------------- simulations OWNER (dashboard) ----------------
        // Chaque méthode reproduit un événement store pour tester le jeu
        // dans tous les états. Toutes sont étiquetées TEST et journalisées.

        /// <summary>Renouvellement réussi : prolonge d'une période.</summary>
        public BillingResult SimulateRenewal()
        {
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
            if (!Entitlements.IsPremium)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement actif.");
            _state.Status = (int)SubscriptionStatus.GracePeriod;
            _state.GraceEndUtcTicks = Now.AddDays(Math.Max(1, graceDays)).Ticks;
            Log("grace", "Échec de paiement simulé : période de grâce " + graceDays + " j (TEST).");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess, "Période de grâce TEST simulée.");
        }

        /// <summary>Expiration immédiate (fin de période sans renouvellement).</summary>
        public BillingResult SimulateExpiration()
        {
            if (_state.StatusEnum == SubscriptionStatus.None)
                return BillingResult.Of(BillingResultCode.NotOwned, "Aucun abonnement.");
            _state.Status = (int)SubscriptionStatus.Expired;
            _state.AutoRenew = false;
            Log("expired", "Expiration simulée (TEST) ; droits Premium retirés.");
            Commit();
            return BillingResult.Of(BillingResultCode.SimulatedSuccess, "Expiration TEST simulée.");
        }

        /// <summary>Remboursement : droits retirés immédiatement (comme les stores).</summary>
        public BillingResult SimulateRefund()
        {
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

        /// <summary>Retire tout abonnement simulé (retour à l'état joueur gratuit).</summary>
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
            DateTime now = Now;
            bool changed = false;
            SubscriptionStatus s = _state.StatusEnum;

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
                if (_state.AutoRenew && s != SubscriptionStatus.Cancelled)
                {
                    // En production, ce renouvellement viendrait du store +
                    // vérification serveur, jamais d'une horloge locale.
                    SubscriptionPlan plan = SubscriptionCatalog.Get(_state.Plan);
                    int days = plan != null && plan.PeriodDays > 0 ? plan.PeriodDays : 30;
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

        private void Commit()
        {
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
    public class GooglePlayBillingStub : IBillingService
    {
        public string SourceName { get { return "google-play"; } }
        public bool IsSimulation { get { return false; } }
        public bool IsAvailable { get { return false; } }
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
    public class StoreKitBillingStub : IBillingService
    {
        public string SourceName { get { return "app-store"; } }
        public bool IsSimulation { get { return false; } }
        public bool IsAvailable { get { return false; } }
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
        /// <summary>Club Frost actif (mensuel/annuel/à vie TEST) : tenues,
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
        /// <summary>True si les droits viennent d'une simulation locale (badge TEST obligatoire).</summary>
        public static bool IsTestPremium { get { return Entitlements.IsPremium && Entitlements.IsTest; } }
    }
}
