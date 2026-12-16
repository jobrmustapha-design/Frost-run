using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace PereNoelDash
{
    // =====================================================================
    // INTÉGRITÉ DES DROITS PREMIUM (audit 5.0.0, agent 2).
    // Logique pure (System.*), testable hors Unity.
    //
    // Avant : owner_admin.json n'avait AUCUN checksum et
    // LocalSimulatedSubscriptionService acceptait tout état restauré :
    // éditer PlanId=5 (Lifetime) / Status=2 (Active) suffisait à obtenir
    // Elaphe/Arsalan + VIP Paris/New York, y compris en PRODUCTION.
    //
    // Maintenant : tout état donnant des droits doit porter un tag
    // HMAC-SHA256 calculé avec une clé dérivée (PBKDF2, 50 000 itérations)
    // d'un secret d'installation aléatoire de 32 octets lié à l'appareil
    // (DeviceEntitlementKeyProvider). Copier le fichier sur un autre
    // appareil, modifier un champ, inventer un Lifetime ou rejouer un
    // état expiré fait échouer la vérification -> révocation +
    // reverrouillage (AdminStore.ReconcilePremiumGrants).
    //
    // LIMITE FRANCHE : ceci n'est PAS une protection serveur. Un
    // attaquant root qui lit à la fois le fichier admin, le secret
    // d'installation et l'identifiant d'appareil, ou qui patche le
    // binaire, peut reforger un tag valide. Le HMAC ferme l'édition
    // naïve, le partage de sauvegarde et la copie inter-appareils ;
    // seuls Google Play Billing + vérification serveur des reçus
    // (BillingReceiptValidation.cs) donneront des droits opposables.
    // =====================================================================

    /// <summary>Environnement d'exécution pour la facturation.
    /// La simulation TEST n'existe qu'en Dev ; Staging utilise la
    /// sandbox du store, Production le billing réel.</summary>
    public enum BillingEnvironment { Dev = 0, Staging = 1, Production = 2 }

    /// <summary>
    /// Fournisseur de clé d'intégrité. En jeu :
    /// DeviceEntitlementKeyProvider (secret d'installation + appareil).
    /// En test : implémentation déterministe injectée.
    /// DerivedKey/BindingHash sont calculés une fois puis mis en cache
    /// par l'implémentation (PBKDF2 ne doit pas tourner à chaque lecture).
    /// </summary>
    public interface IEntitlementKeyProvider
    {
        byte[] DerivedKey { get; }
        string BindingHash { get; } // SHA-256 hex de l'identifiant de liaison, jamais l'id brut
    }

    public sealed class StaticEntitlementKeyProvider : IEntitlementKeyProvider
    {
        private readonly byte[] _key;
        private readonly string _bindingHash;

        public StaticEntitlementKeyProvider(byte[] keyMaterial, string bindingId)
        {
            _bindingHash = EntitlementIntegrity.HashHex(bindingId ?? "");
            _key = EntitlementIntegrity.DeriveKey(keyMaterial, bindingId ?? "");
        }

        public byte[] DerivedKey { get { return _key; } }
        public string BindingHash { get { return _bindingHash; } }
    }

    public static class EntitlementIntegrity
    {
        public const int CurrentVersion = 1;
        private const int Pbkdf2Iterations = 50000;
        private const int KeyBytes = 32;

        // Matériau par défaut (tests / logique pure sans provider) :
        // assemblé par fragments transformés, jamais une chaîne unique
        // greppable. Il reste EXTRACTIBLE du binaire : c'est un repli,
        // le chemin réel du jeu injecte le secret d'installation.
        private static IEntitlementKeyProvider _defaultProvider;
        public static IEntitlementKeyProvider DefaultProvider
        {
            get
            {
                if (_defaultProvider == null)
                {
                    byte[] a = { 0x45, 0x4c, 0x41, 0x52, 0x55, 0x53, 0x48 };
                    byte[] b = { 0x1f, 0x3a, 0x55, 0x70, 0x8b, 0xa6, 0xc1, 0xdc };
                    byte[] material = new byte[a.Length + b.Length];
                    for (int i = 0; i < a.Length; i++) material[i] = (byte)(a[i] ^ 0x5a);
                    for (int i = 0; i < b.Length; i++) material[a.Length + i] = (byte)(b[i] + 0x11);
                    _defaultProvider = new StaticEntitlementKeyProvider(
                        material, "elarush-local-default-binding");
                }
                return _defaultProvider;
            }
        }

        /// <summary>Dérivation non triviale : PBKDF2-HMAC-SHA256, sel =
        /// SHA-256(domaine + liaison appareil). Même secret copié sur un
        /// autre appareil => autre clé => tag invalide.</summary>
        public static byte[] DeriveKey(byte[] keyMaterial, string bindingId)
        {
            if (keyMaterial == null || keyMaterial.Length == 0)
                keyMaterial = new byte[] { 0 };
            byte[] salt;
            using (SHA256 sha = SHA256.Create())
                salt = sha.ComputeHash(Encoding.UTF8.GetBytes(
                    "elarush-entitlement-v1|" + (bindingId ?? "")));
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(
                keyMaterial, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256))
                return pbkdf2.GetBytes(KeyBytes);
        }

        public static string HashHex(string text)
        {
            using (SHA256 sha = SHA256.Create())
                return ToHex(sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? "")));
        }

        /// <summary>Tag HMAC-SHA256 hex d'un payload canonique.</summary>
        public static string ComputeTag(string payload, byte[] derivedKey)
        {
            using (HMACSHA256 hmac = new HMACSHA256(derivedKey))
                return ToHex(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload ?? "")));
        }

        public static bool VerifyTag(string payload, string expectedTag, byte[] derivedKey)
        {
            if (string.IsNullOrEmpty(expectedTag) || derivedKey == null) return false;
            string actual = ComputeTag(payload, derivedKey);
            if (actual.Length != expectedTag.Length) return false;
            int diff = 0;
            for (int i = 0; i < actual.Length; i++)
                diff |= actual[i] ^ expectedTag[i];
            return diff == 0;
        }

        private static string ToHex(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        // ---------------- scellement de l'état d'abonnement ----------------

        /// <summary>Forme canonique signée : tous les champs qui donnent
        /// ou bornent des droits, plus l'empreinte de l'historique.
        /// Modifier un seul champ invalide le tag.</summary>
        public static string Canonical(SubscriptionState s, string bindingHash)
        {
            StringBuilder history = new StringBuilder();
            if (s.History != null)
                foreach (SubscriptionEvent e in s.History)
                    history.Append(e.UtcTicks).Append(':').Append(e.Kind)
                           .Append(':').Append(e.IsTest ? '1' : '0').Append(';');
            return string.Join("|", new[]
            {
                "v" + CurrentVersion,
                s.PlanId.ToString(), s.Status.ToString(),
                s.StartedUtcTicks.ToString(),
                s.CurrentPeriodEndUtcTicks.ToString(),
                s.GraceEndUtcTicks.ToString(),
                s.AutoRenew ? "1" : "0", s.IsTest ? "1" : "0",
                s.Source ?? "", s.TransactionId ?? "",
                s.RenewalCount.ToString(), s.LastSeenUtcTicks.ToString(),
                // Registre store simulé (restauration TEST) : scellé
                // aussi, sinon on forgerait un achat restaurable.
                // NOTE : l'ajout de ces champs invalide les tags des
                // états scellés avant cette version -> révocation au
                // premier chargement, droits TEST à réactiver en DEV
                // (aucun droit PRODUCTION n'est concerné : la PROD ne
                // scelle aucun droit simulé).
                s.LedgerPlanId.ToString(),
                s.LedgerPeriodEndUtcTicks.ToString(),
                s.LedgerAutoRenew ? "1" : "0",
                bindingHash ?? "", HashHex(history.ToString())
            });
        }

        public static void Seal(SubscriptionState s, IEntitlementKeyProvider provider)
        {
            if (s == null || provider == null) return;
            s.IntegrityVersion = CurrentVersion;
            s.IntegrityTag = ComputeTag(Canonical(s, provider.BindingHash), provider.DerivedKey);
        }

        public static bool Verify(SubscriptionState s, IEntitlementKeyProvider provider)
        {
            if (s == null || provider == null) return false;
            if (s.IntegrityVersion != CurrentVersion) return false;
            return VerifyTag(Canonical(s, provider.BindingHash), s.IntegrityTag, provider.DerivedKey);
        }

        /// <summary>Statuts qui donnent des droits maintenant, plus OnHold
        /// (réactivable par renouvellement) : tous exigent un tag valide.</summary>
        public static bool RequiresSeal(SubscriptionStatus status)
        {
            return status == SubscriptionStatus.Trial
                || status == SubscriptionStatus.Active
                || status == SubscriptionStatus.Cancelled
                || status == SubscriptionStatus.GracePeriod
                || status == SubscriptionStatus.OnHold;
        }

        /// <summary>
        /// Validation structurelle d'un état SIMULÉ, indépendante du tag :
        /// un état même bien scellé mais incohérent (Lifetime avec date de
        /// fin, Pass auto-renouvelable, essai de 300 jours, source
        /// "google-play" dans le service de simulation, début dans le
        /// futur…) est rejeté. Retourne null si valide, sinon la raison.
        /// </summary>
        public static string ValidateSimulationState(
            SubscriptionState s, DateTime nowUtc, bool simulationAllowed)
        {
            if (s == null) return "etat_absent";
            if (!Enum.IsDefined(typeof(SubscriptionPlanId), s.PlanId)) return "plan_inconnu";
            if (!Enum.IsDefined(typeof(SubscriptionStatus), s.Status)) return "statut_inconnu";
            if (s.History != null && s.History.Count > 200) return "historique_abusif";
            if (s.RenewalCount < 0 || s.RenewalCount > 1200) return "renouvellements_abusifs";
            // Registre store simulé : cohérence vérifiée même sans droit
            // local actif (il deviendrait des droits via Restore, DEV).
            if (!Enum.IsDefined(typeof(SubscriptionPlanId), s.LedgerPlanId))
                return "registre_plan_inconnu";
            if (s.LedgerPlanId != (int)SubscriptionPlanId.None)
            {
                SubscriptionPlan ledgerPlan =
                    SubscriptionCatalog.Get((SubscriptionPlanId)s.LedgerPlanId);
                if (ledgerPlan == null) return "registre_plan_inconnu";
                bool ledgerLifetime =
                    SubscriptionCatalog.IsLifetimePlan(ledgerPlan.Id);
                if (ledgerLifetime && s.LedgerPeriodEndUtcTicks != 0)
                    return "registre_lifetime_avec_expiration";
                if (!ledgerLifetime && s.LedgerPeriodEndUtcTicks <= 0)
                    return "registre_fin_absente";
                if (!ledgerPlan.Recurring && s.LedgerAutoRenew)
                    return "registre_auto_renouvellement_interdit";
            }
            if (!RequiresSeal(s.StatusEnum)) return null; // aucun droit actif : rien d'autre à protéger
            if (!simulationAllowed) return "simulation_interdite_production";
            if (s.Plan == SubscriptionPlanId.None) return "plan_absent";
            // Le service de simulation n'accepte QUE des droits TEST
            // étiquetés comme tels : un état se prétendant "google-play"
            // ici est un faux, le vrai billing aura son propre service.
            if (!s.IsTest) return "droit_non_test_dans_simulation";
            if (s.Source != "local-simulation" && s.Source != "legacy-meta-migration")
                return "source_non_simulation";
            if (string.IsNullOrEmpty(s.TransactionId)
                || !s.TransactionId.StartsWith("TEST-", StringComparison.Ordinal))
                return "transaction_non_test";
            if (s.StartedUtcTicks <= 0) return "debut_absent";
            if (s.StartedUtcTicks > nowUtc.AddDays(1).Ticks) return "debut_dans_le_futur";
            if (s.LastSeenUtcTicks > 0 && s.LastSeenUtcTicks < s.StartedUtcTicks - TimeSpan.TicksPerDay)
                return "horloge_incoherente";

            SubscriptionPlan plan = SubscriptionCatalog.Get(s.Plan);
            if (plan == null) return "plan_inconnu";
            bool lifetime = SubscriptionCatalog.IsLifetimePlan(s.Plan);
            if (lifetime)
            {
                if (s.CurrentPeriodEndUtcTicks != 0) return "lifetime_avec_expiration";
                if (s.AutoRenew) return "lifetime_auto_renouvelable";
                if (s.StatusEnum == SubscriptionStatus.Trial
                    || s.StatusEnum == SubscriptionStatus.GracePeriod
                    || s.StatusEnum == SubscriptionStatus.OnHold)
                    return "lifetime_statut_incoherent";
                return null;
            }
            // Formules à durée : fin obligatoire, bornée par le nombre de
            // périodes réellement renouvelées (+ essai Club + tolérance).
            if (s.CurrentPeriodEndUtcTicks <= s.StartedUtcTicks) return "fin_incoherente";
            long maxDays = (long)(s.RenewalCount + 1) * Math.Max(1, plan.PeriodDays)
                + plan.TrialDays + 2;
            long spanDays = (s.CurrentPeriodEndUtcTicks - s.StartedUtcTicks) / TimeSpan.TicksPerDay;
            if (spanDays > maxDays) return "duree_forgee";
            if (s.StatusEnum == SubscriptionStatus.Trial)
            {
                if (plan.TrialDays <= 0) return "essai_non_prevu";
                if (spanDays > plan.TrialDays + 1) return "essai_trop_long";
            }
            if (!plan.Recurring && s.AutoRenew) return "auto_renouvellement_interdit";
            if (s.Plan == SubscriptionPlanId.PremiumYearly && s.AutoRenew)
                return "annuel_legacy_auto_renouvelable";
            if (s.StatusEnum == SubscriptionStatus.GracePeriod
                && (s.GraceEndUtcTicks <= 0
                    || s.GraceEndUtcTicks > nowUtc.AddDays(31).Ticks))
                return "grace_incoherente";
            return null;
        }
    }
}
