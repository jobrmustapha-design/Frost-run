using System;

namespace PereNoelDash
{
    // =====================================================================
    // STRUCTURE PRÊTE POUR LE BILLING RÉEL GOOGLE PLAY (audit 5.0.0).
    // Logique pure, aucun compte, aucun secret, aucune URL inventée.
    //
    // Principe non négociable : le client seul ne peut JAMAIS déclarer un
    // reçu "valide". ValidateReceipt fait les contrôles structurels
    // locaux (produit attendu, token présent, ordre GPA, dates, ack),
    // puis exige un IServerReceiptVerifier (backend -> Google Play
    // Developer API purchases.subscriptionsv2 / products.get + RTDN).
    // Sans backend branché, le résultat est VerificationRequired, pas
    // un succès : aucun droit Premium ne doit être accordé dessus.
    //
    // Branchement futur (hors de ce fichier) :
    //  1. Produits Play Console : ids de SubscriptionCatalog
    //     (elarush_club_monthly, elarush_season_pass_30d,
    //     elarush_premium_lifetime) + base plans/offres essai Club.
    //  2. Play Billing Library via Unity IAP ou plugin natif :
    //     queryProductDetails, launchBillingFlow, acknowledge (obligatoire
    //     sous 3 jours sinon remboursement auto), consume pour le Pass
    //     seulement après octroi confirmé serveur.
    //  3. Envoi purchaseToken + obfuscatedAccountId au backend, qui
    //     vérifie, stocke l'entitlement et écoute les RTDN
    //     (renouvellement, grâce, hold, remboursement, révocation).
    //  4. Le client relit l'entitlement serveur ; le cache local scellé
    //     (EntitlementIntegrity) ne sert qu'hors-ligne, borné dans le temps.
    // =====================================================================

    /// <summary>Reçu store tel que remonté par le SDK de facturation.
    /// Le purchaseToken est un secret de transaction : ne jamais le
    /// journaliser en clair ni le persister sans chiffrement.</summary>
    public class StoreReceipt
    {
        public string Provider = "";       // "google-play" | "app-store"
        public string ProductId = "";      // id catalogue, ex. elarush_club_monthly
        public string PurchaseToken = "";  // Google Play purchaseToken / transaction JWS
        public string OrderId = "";        // ex. GPA.1234-5678-9012-34567
        public long PurchaseUtcTicks;
        public long ExpiryUtcTicks;        // 0 = sans fin (Lifetime)
        public bool Acknowledged;
        public bool AutoRenewing;
        public string ObfuscatedAccountId = ""; // liaison compte, jamais un e-mail en clair
    }

    public enum ReceiptValidationStatus
    {
        Valid = 0,                 // vérifié par le serveur uniquement
        Invalid = 1,               // structurellement faux / produit inattendu
        Expired = 2,               // période terminée
        RefundedOrRevoked = 3,     // signalé par le serveur / RTDN
        VerificationRequired = 4,  // structurellement plausible, serveur requis
        ProviderUnavailable = 5    // SDK/backend non branché
    }

    public class ReceiptValidationResult
    {
        public ReceiptValidationStatus Status;
        public string Reason = "";
        public SubscriptionPlanId Plan = SubscriptionPlanId.None;
        public long ExpiryUtcTicks;
        /// <summary>Seul un Valid serveur autorise l'octroi de droits.</summary>
        public bool GrantsEntitlement { get { return Status == ReceiptValidationStatus.Valid; } }

        public static ReceiptValidationResult Of(
            ReceiptValidationStatus status, string reason, SubscriptionPlanId plan)
        {
            return new ReceiptValidationResult { Status = status, Reason = reason, Plan = plan };
        }
    }

    /// <summary>Vérification serveur des reçus. Implémentation future :
    /// appel HTTPS au backend (URL par environnement, aucun secret client ;
    /// la clé de service Google Play vit uniquement sur le serveur).</summary>
    public interface IServerReceiptVerifier
    {
        bool IsConfigured { get; }
        ReceiptValidationResult Verify(StoreReceipt receipt, SubscriptionPlanId expectedPlan, DateTime nowUtc);
    }

    /// <summary>Provider de facturation store (Google Play / StoreKit).
    /// Remplace à terme IBillingService quand le SDK sera branché ;
    /// Purchase/Restore restent refusés tant que IsAvailable est faux.</summary>
    public interface IStoreBillingProvider
    {
        string SourceName { get; }
        bool IsAvailable { get; }
        bool IsSimulation { get; }
        BillingResult Purchase(SubscriptionPlanId plan);
        BillingResult RestorePurchases();
        ReceiptValidationResult ValidateReceipt(
            StoreReceipt receipt, SubscriptionPlanId expectedPlan, DateTime nowUtc);
    }

    /// <summary>
    /// Contrôles client d'un reçu Google Play + délégation serveur.
    /// Ne retourne Valid que si le vérificateur serveur le confirme.
    /// </summary>
    public class GooglePlayReceiptValidator
    {
        private readonly IServerReceiptVerifier _serverVerifier; // null = pas de backend

        public GooglePlayReceiptValidator(IServerReceiptVerifier serverVerifier = null)
        {
            _serverVerifier = serverVerifier;
        }

        public ReceiptValidationResult Validate(
            StoreReceipt receipt, SubscriptionPlanId expectedPlan, DateTime nowUtc)
        {
            SubscriptionPlan plan = SubscriptionCatalog.Get(expectedPlan);
            if (plan == null || !plan.Sellable)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Formule non vendable ou inconnue.", expectedPlan);
            if (receipt == null)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Reçu absent.", expectedPlan);
            if (receipt.Provider != "google-play")
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Provider inattendu.", expectedPlan);
            if (receipt.ProductId != plan.ProductId)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Produit du reçu différent de la formule attendue.", expectedPlan);
            if (string.IsNullOrEmpty(receipt.PurchaseToken)
                || receipt.PurchaseToken.Length < 16)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Purchase token absent ou tronqué.", expectedPlan);
            if (string.IsNullOrEmpty(receipt.OrderId)
                || !receipt.OrderId.StartsWith("GPA.", StringComparison.Ordinal))
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Order id Google Play invalide.", expectedPlan);
            if (receipt.PurchaseUtcTicks <= 0
                || receipt.PurchaseUtcTicks > nowUtc.AddDays(1).Ticks)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Date d'achat incohérente.", expectedPlan);
            bool lifetime = SubscriptionCatalog.IsLifetimePlan(expectedPlan);
            if (lifetime && receipt.ExpiryUtcTicks != 0)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Lifetime avec date d'expiration : incohérent.", expectedPlan);
            if (!lifetime && receipt.ExpiryUtcTicks <= nowUtc.Ticks)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Expired,
                    "Période du reçu terminée.", expectedPlan);
            if (plan.Recurring != receipt.AutoRenewing && expectedPlan == SubscriptionPlanId.SeasonPass
                && receipt.AutoRenewing)
                return ReceiptValidationResult.Of(ReceiptValidationStatus.Invalid,
                    "Season Pass auto-renouvelable : incohérent.", expectedPlan);

            // Structurellement plausible != payé. Sans serveur, on refuse
            // d'accorder quoi que ce soit sur la seule foi du client.
            if (_serverVerifier == null || !_serverVerifier.IsConfigured)
                return ReceiptValidationResult.Of(
                    ReceiptValidationStatus.VerificationRequired,
                    "Reçu plausible localement ; vérification serveur Google Play requise avant tout octroi.",
                    expectedPlan);
            ReceiptValidationResult server = _serverVerifier.Verify(receipt, expectedPlan, nowUtc);
            if (server == null)
                return ReceiptValidationResult.Of(
                    ReceiptValidationStatus.VerificationRequired,
                    "Vérificateur serveur sans réponse : aucun octroi.", expectedPlan);
            return server;
        }
    }
}
