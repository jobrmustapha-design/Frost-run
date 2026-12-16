// Tests anti-forge des droits Premium (audit 5.0.0, agent 2), SANS Unity.
// Valident : rejet d'un Lifetime forgé non signé, tag HMAC lié à
// l'appareil, simulation TEST refusée en PRODUCTION (autorisée
// DEV/STAGING), expiration/reverrouillage mythiques, recul d'horloge,
// plafond d'auto-renouvellement, grâce refusée sur achat unique, et
// validation de reçus Google Play jamais "valide" sans serveur.
using System;
using System.Collections.Generic;
using PereNoelDash;

public static class EntitlementIntegrityTests
{
    private sealed class FakeServerVerifier : IServerReceiptVerifier
    {
        public bool IsConfigured { get { return true; } }
        public ReceiptValidationResult Verify(
            StoreReceipt receipt, SubscriptionPlanId expectedPlan, DateTime nowUtc)
        {
            return ReceiptValidationResult.Of(
                ReceiptValidationStatus.Valid, "Vérifié par le faux serveur de test.",
                expectedPlan);
        }
    }

    private static SubscriptionState Clone(SubscriptionState s)
    {
        return new SubscriptionState
        {
            PlanId = s.PlanId, Status = s.Status,
            StartedUtcTicks = s.StartedUtcTicks,
            CurrentPeriodEndUtcTicks = s.CurrentPeriodEndUtcTicks,
            GraceEndUtcTicks = s.GraceEndUtcTicks,
            AutoRenew = s.AutoRenew, IsTest = s.IsTest,
            Source = s.Source, TransactionId = s.TransactionId,
            RenewalCount = s.RenewalCount,
            IntegrityVersion = s.IntegrityVersion,
            IntegrityTag = s.IntegrityTag,
            LastSeenUtcTicks = s.LastSeenUtcTicks,
            LedgerPlanId = s.LedgerPlanId,
            LedgerPeriodEndUtcTicks = s.LedgerPeriodEndUtcTicks,
            LedgerAutoRenew = s.LedgerAutoRenew,
            History = new List<SubscriptionEvent>(s.History)
        };
    }

    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("-- Intégrité droits Premium / anti-forge --");
        DateTime now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var deviceA = new StaticEntitlementKeyProvider(
            new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, "appareil-A");
        var deviceB = new StaticEntitlementKeyProvider(
            new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, "appareil-B");

        // 1) Forgerie naïve historique : Lifetime actif édité dans le JSON.
        var forged = new SubscriptionState
        {
            PlanId = (int)SubscriptionPlanId.PremiumLifetime,
            Status = (int)SubscriptionStatus.Active,
            StartedUtcTicks = now.Ticks, CurrentPeriodEndUtcTicks = 0,
            IsTest = false, Source = "google-play", TransactionId = "GPA.faux"
        };
        var forgedSvc = new LocalSimulatedSubscriptionService(
            forged, () => now, null, simulationAllowed: true, keyProvider: deviceA);
        check("Lifetime forgé non signé rejeté (aucun droit, mythiques verrouillés)",
            !forgedSvc.Entitlements.IsPremium
            && !forgedSvc.Entitlements.MythicHeroesUnlocked
            && forgedSvc.State.StatusEnum == SubscriptionStatus.Revoked
            && forgedSvc.LastRejectionReason != null);

        // 2) État légitime scellé : restauré sur le même appareil = droits.
        DateTime clock = now;
        var club = new LocalSimulatedSubscriptionService(
            null, () => clock, null, simulationAllowed: true, keyProvider: deviceA);
        check("Club TEST scellé à l'activation",
            club.Subscribe(SubscriptionPlanId.PremiumMonthly, false).Ok
            && club.State.IntegrityVersion == EntitlementIntegrity.CurrentVersion
            && club.State.IntegrityTag.Length == 64
            && club.Entitlements.MythicHeroesUnlocked);
        var restored = new LocalSimulatedSubscriptionService(
            Clone(club.State), () => clock, null, true, deviceA);
        check("Club scellé restauré même appareil : droits + mythiques",
            restored.Entitlements.IsPremium && restored.Entitlements.MythicHeroesUnlocked);

        // 3) Copie sur un autre appareil : tag invalide.
        var copied = new LocalSimulatedSubscriptionService(
            Clone(club.State), () => clock, null, true, deviceB);
        check("Copie inter-appareils rejetée",
            !copied.Entitlements.IsPremium
            && copied.LastRejectionReason == "tag_hmac_invalide");

        // 4) Altération d'un champ scellé (prolongation forgée).
        SubscriptionState tampered = Clone(club.State);
        tampered.CurrentPeriodEndUtcTicks = now.AddYears(10).Ticks;
        var tamperedSvc = new LocalSimulatedSubscriptionService(
            tampered, () => clock, null, true, deviceA);
        check("Prolongation forgée rejetée",
            !tamperedSvc.Entitlements.IsPremium
            && tamperedSvc.LastRejectionReason != null);

        // 5) PRODUCTION : aucune simulation, état TEST restauré révoqué.
        var prod = new LocalSimulatedSubscriptionService(
            Clone(club.State), () => clock, null, simulationAllowed: false, keyProvider: deviceA);
        check("PRODUCTION : état TEST restauré révoqué, mythiques reverrouillés",
            !prod.Entitlements.IsPremium && !prod.Entitlements.MythicHeroesUnlocked
            && !prod.IsAvailable);
        check("PRODUCTION : Subscribe/Grant/BeginPurchase/Import refusés",
            !prod.Subscribe(SubscriptionPlanId.PremiumMonthly, false).Ok
            && !prod.GrantOwnerTestPremium().Ok
            && prod.BeginPurchase(SubscriptionPlanId.PremiumLifetime, false) == null
            && !prod.ImportLegacyTestEntitlement(
                SubscriptionPlanId.PremiumMonthly, now.AddDays(30).Ticks).Ok
            && !prod.SimulateRenewal().Ok
            && !prod.Restore().Ok);

        // 6) STAGING : simulation autorisée (comme DEV), jamais PROD.
        var staging = new LocalSimulatedSubscriptionService(
            null, () => clock, null, simulationAllowed: true, keyProvider: deviceA);
        check("STAGING/DEV : simulation TEST autorisée et étiquetée",
            staging.Subscribe(SubscriptionPlanId.SeasonPass, false).Ok
            && staging.Entitlements.IsTest
            && !staging.Entitlements.MythicHeroesUnlocked); // Pass : pas de mythiques/VIP

        // 7) Expiration Pass : reverrouillage complet.
        clock = clock.AddDays(31);
        check("Pass expiré : droits retirés",
            staging.State.StatusEnum == SubscriptionStatus.Expired
            && !staging.Entitlements.IsPremium);

        // 8) Recul d'horloge : Club expiré au lieu d'être prolongé.
        DateTime clock2 = now;
        var club2 = new LocalSimulatedSubscriptionService(
            null, () => clock2, null, true, deviceA);
        club2.Subscribe(SubscriptionPlanId.PremiumMonthly, false);
        clock2 = now.AddDays(10);
        club2.Restore(); // écriture scellée à J+10 (LastSeen)
        clock2 = now.AddDays(-5); // recul massif
        check("Recul d'horloge : Club coupé, mythiques reverrouillés",
            !club2.Entitlements.IsPremium
            && !club2.Entitlements.MythicHeroesUnlocked
            && (club2.State.StatusEnum == SubscriptionStatus.Expired
                || club2.State.StatusEnum == SubscriptionStatus.Revoked));

        // 9) Auto-renouvellement borné : retour après 200 jours = expiré,
        //    pas un Club éternel par boucle d'horloge locale.
        DateTime clock3 = now;
        var club3 = new LocalSimulatedSubscriptionService(
            null, () => clock3, null, true, deviceA);
        club3.Subscribe(SubscriptionPlanId.PremiumMonthly, false);
        clock3 = now.AddDays(200);
        check("Retour après 200 j : pas d'auto-renouvellement infini",
            !club3.Entitlements.IsPremium
            && club3.State.StatusEnum == SubscriptionStatus.Expired);

        // 10) Grâce refusée sur achat unique (Lifetime/Pass intacts).
        var life = new LocalSimulatedSubscriptionService(
            null, () => now, null, true, deviceA);
        life.Subscribe(SubscriptionPlanId.PremiumLifetime, false);
        check("Échec paiement simulé sur Lifetime refusé, droits intacts",
            !life.SimulatePaymentFailure().Ok && life.Entitlements.IsPremium
            && life.Entitlements.IsLifetime);

        // 11) Reçus Google Play : jamais valides sans serveur.
        var play = new GooglePlayBillingStub();
        var receipt = new StoreReceipt
        {
            Provider = "google-play",
            ProductId = "elarush_club_monthly",
            PurchaseToken = "token-assez-long-pour-etre-plausible",
            OrderId = "GPA.1234-5678-9012-34567",
            PurchaseUtcTicks = now.Ticks,
            ExpiryUtcTicks = now.AddDays(30).Ticks,
            Acknowledged = true, AutoRenewing = true
        };
        ReceiptValidationResult noServer = play.ValidateReceipt(
            receipt, SubscriptionPlanId.PremiumMonthly, now);
        check("Reçu plausible sans backend : VerificationRequired, aucun octroi",
            noServer.Status == ReceiptValidationStatus.VerificationRequired
            && !noServer.GrantsEntitlement);
        var wrongProduct = new StoreReceipt
        {
            Provider = "google-play", ProductId = "elarush_premium_lifetime",
            PurchaseToken = receipt.PurchaseToken, OrderId = receipt.OrderId,
            PurchaseUtcTicks = now.Ticks, ExpiryUtcTicks = 0
        };
        check("Reçu produit inattendu rejeté",
            play.ValidateReceipt(wrongProduct, SubscriptionPlanId.PremiumMonthly, now)
                .Status == ReceiptValidationStatus.Invalid);
        receipt.ExpiryUtcTicks = now.AddDays(-1).Ticks;
        check("Reçu expiré rejeté",
            play.ValidateReceipt(receipt, SubscriptionPlanId.PremiumMonthly, now)
                .Status == ReceiptValidationStatus.Expired);
        receipt.ExpiryUtcTicks = now.AddDays(30).Ticks;
        var playWithServer = new GooglePlayBillingStub(new FakeServerVerifier());
        check("Reçu validé par le serveur : seul cas d'octroi",
            playWithServer.ValidateReceipt(receipt, SubscriptionPlanId.PremiumMonthly, now)
                .GrantsEntitlement);
        check("Provider Google Play toujours indisponible sans SDK/compte",
            !play.IsAvailable
            && play.Purchase(SubscriptionPlanId.PremiumMonthly).Code
                == BillingResultCode.StoreUnavailable);
    }
}
