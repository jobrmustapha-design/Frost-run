// Tests sécurité ciblés ELARUSH 5.0.1 (agent 2, 2026-12-15), SANS Unity.
// Complètent OwnerGateTests (résolution d'environnement) et
// EntitlementIntegrityTests (état d'abonnement forgé) sur les points
// qui n'étaient pas couverts :
//   - invariants OWNER/TEST/QA sur TOUTES les combinaisons de symboles ;
//   - grants TEST MetaLogic refusés quand le gate est fermé, et aucun
//     droit d'abonnement naissant dans MetaData (boutique unique) ;
//   - mutation EN MÉMOIRE d'un état scellé (PlanId, IsTest/Source)
//     détectée à la lecture des droits ;
//   - état scellé avec le provider par défaut (matériau extractible du
//     binaire) rejeté par le provider lié à l'appareil ;
//   - reçu jamais octroyant si le vérificateur serveur n'est pas
//     configuré, stub StoreKit toujours indisponible ;
//   - édition de save.json rejetée (HMAC, repli .bak signé) et
//     downgrade legacy non signé rejeté après migration ;
//   - enveloppe meta.json forgée (tag inventé) et downgrade legacy
//     rejetés : AdsRemoved/Starter/Club legacy ne naissent pas d'un
//     fichier édité.
// Limite du harnais : EnvironmentConfig.Current est DEV ici (stub
// Debug.isDebugBuild=true), AdminStore/OwnerDashboard ne sont pas
// compilés dans ce projet : la fermeture OWNER/TEST en build Release
// PRODUCTION réelle n'est prouvée que par une vraie build + test
// appareil, pas par ces tests.
using System;
using System.Collections.Generic;
using System.IO;
using PereNoelDash;

public static class SecurityGate501Tests
{
    private sealed class UnconfiguredVerifier : IServerReceiptVerifier
    {
        public bool IsConfigured { get { return false; } }
        public ReceiptValidationResult Verify(
            StoreReceipt receipt, SubscriptionPlanId expectedPlan, DateTime nowUtc)
        {
            // Même un "Valid" ne doit pas être cru si non configuré.
            return ReceiptValidationResult.Of(
                ReceiptValidationStatus.Valid, "ne doit jamais octroyer", expectedPlan);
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
        Console.WriteLine("-- Sécurité 5.0.1 : gates, fichiers, mémoire --");
        DateTime now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var deviceA = new StaticEntitlementKeyProvider(
            new byte[] { 9, 8, 7, 6, 5, 4, 3, 2 }, "appareil-sec501");

        // 1) Invariants sur les 32 combinaisons symbole/éditeur/debug :
        // PRODUCTION => OWNER, grants TEST et QA mobile fermés ;
        // grants TEST => DEV uniquement ; FROST_PRODUCTION gagne toujours.
        bool invariants = true;
        for (int mask = 0; mask < 32; mask++)
        {
            bool prod = (mask & 1) != 0, staging = (mask & 2) != 0,
                 dev = (mask & 4) != 0, editor = (mask & 8) != 0,
                 debug = (mask & 16) != 0;
            FrostEnvironment env = EnvironmentConfig.Resolve(
                prod, staging, dev, editor, debug);
            if (prod && env != FrostEnvironment.Production) invariants = false;
            if (env == FrostEnvironment.Production
                && (EnvironmentConfig.OwnerToolsAllowedFor(env)
                    || EnvironmentConfig.TestGrantsAllowedFor(env)
                    || EnvironmentConfig.QaAutomationAllowedFor(env, true)))
                invariants = false;
            if (EnvironmentConfig.TestGrantsAllowedFor(env)
                && env != FrostEnvironment.Dev) invariants = false;
            if (!prod && !staging && !dev && !editor && !debug
                && env != FrostEnvironment.Production) invariants = false;
        }
        check("SEC501 invariants OWNER/TEST/QA sur 32 combinaisons d'environnement",
            invariants);
        check("SEC501 release sans symbole : PROD, OWNER+TEST+QA mobile fermés",
            EnvironmentConfig.Resolve(false, false, false, false, false)
                == FrostEnvironment.Production
            && !EnvironmentConfig.OwnerToolsAllowedFor(FrostEnvironment.Production)
            && !EnvironmentConfig.TestGrantsAllowedFor(FrostEnvironment.Production)
            && !EnvironmentConfig.QaAutomationAllowedFor(
                FrostEnvironment.Production, isMobileStorePlatform: true));

        // 2) MetaLogic : gate TEST fermé => aucun grant, aucun champ posé.
        var meta = new MetaData();
        MetaReward denied = MetaLogic.SimulatePurchase(
            meta, "elarush_remove_ads", now, testGrantsAllowed: false);
        check("SEC501 achat TEST Meta refusé gate fermé (sans-pub non posé)",
            !denied.Granted && !meta.AdsRemovedSimulated);
        check("SEC501 traîneau TEST refusé gate fermé",
            !MetaLogic.SimulateSledPurchase(
                meta, "sled_frost_royal", now, testGrantsAllowed: false).Granted
            && !MetaLogic.OwnsSled(meta, "sled_frost_royal"));
        // Même gate ouvert, la boutique Meta ne crée aucun droit
        // d'abonnement : source unique SubscriptionState/PremiumAccess.
        check("SEC501 Lifetime/Club/Pass invendables via Meta (droit unique)",
            !MetaLogic.SimulatePurchase(meta, "elarush_premium_lifetime", now, true).Granted
            && !MetaLogic.SimulatePurchase(meta, "elarush_club_monthly", now, true).Granted
            && !MetaLogic.SimulatePurchase(meta, "elarush_season_pass_30d", now, true).Granted
            && meta.ClubEndUtcTicks == 0 && meta.SeasonPassEndUtcTicks == 0);

        // 3) Mutation en mémoire d'un état scellé : revérifiée à chaque
        // lecture des droits, pas seulement au chargement.
        var club = new LocalSimulatedSubscriptionService(
            null, () => now, null, simulationAllowed: true, keyProvider: deviceA);
        club.Subscribe(SubscriptionPlanId.PremiumMonthly, false);
        club.State.PlanId = (int)SubscriptionPlanId.PremiumLifetime;
        check("SEC501 mutation mémoire PlanId->Lifetime détectée, droits coupés",
            !club.Entitlements.IsPremium
            && !club.Entitlements.MythicHeroesUnlocked
            && club.LastRejectionReason != null);

        var club2 = new LocalSimulatedSubscriptionService(
            null, () => now, null, simulationAllowed: true, keyProvider: deviceA);
        club2.Subscribe(SubscriptionPlanId.PremiumMonthly, false);
        club2.State.IsTest = false;
        club2.State.Source = "google-play";
        check("SEC501 mutation mémoire IsTest/Source->google-play rejetée",
            !club2.Entitlements.IsPremium
            && club2.LastRejectionReason != null);

        // 4) État scellé avec le provider par défaut (matériau présent
        // dans le binaire) : rejeté par le provider appareil réel.
        var defaultSealed = new LocalSimulatedSubscriptionService(
            null, () => now, null, simulationAllowed: true,
            keyProvider: EntitlementIntegrity.DefaultProvider);
        defaultSealed.GrantOwnerTestPremium();
        var presentedToDevice = new LocalSimulatedSubscriptionService(
            Clone(defaultSealed.State), () => now, null,
            simulationAllowed: true, keyProvider: deviceA);
        check("SEC501 tag provider par défaut rejeté par le provider appareil",
            !presentedToDevice.Entitlements.IsPremium
            && presentedToDevice.LastRejectionReason == "tag_hmac_invalide");

        // 5) Reçus : vérificateur non configuré ou stub iOS, jamais d'octroi.
        var receipt = new StoreReceipt
        {
            Provider = "google-play", ProductId = "elarush_club_monthly",
            PurchaseToken = "token-assez-long-pour-etre-plausible",
            OrderId = "GPA.1234-5678-9012-34567",
            PurchaseUtcTicks = now.Ticks,
            ExpiryUtcTicks = now.AddDays(30).Ticks,
            Acknowledged = true, AutoRenewing = true
        };
        var playUnconfigured = new GooglePlayBillingStub(new UnconfiguredVerifier());
        ReceiptValidationResult r = playUnconfigured.ValidateReceipt(
            receipt, SubscriptionPlanId.PremiumMonthly, now);
        check("SEC501 vérificateur serveur non configuré : aucun octroi",
            r.Status == ReceiptValidationStatus.VerificationRequired
            && !r.GrantsEntitlement);
        var storeKit = new StoreKitBillingStub();
        check("SEC501 StoreKit stub indisponible, reçu jamais octroyant",
            !storeKit.IsAvailable
            && !storeKit.ValidateReceipt(
                receipt, SubscriptionPlanId.PremiumMonthly, now).GrantsEntitlement
            && storeKit.Purchase(SubscriptionPlanId.PremiumMonthly).Code
                == BillingResultCode.StoreUnavailable);

        // 6) Fichiers locaux : save.json édité rejeté, downgrades rejetés.
        string tmpDir = Path.Combine(Path.GetTempPath(),
            "elarush-sec501-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmpDir);
        try
        {
            // save.json : édition du solde après scellement HMAC.
            SaveManager.ResetAll();
            SaveManager.Data.Stars = 123;
            SaveManager.Save();
            SaveManager.Save(); // .bak = version scellée à 123
            string savePath = SaveManager.FilePath;
            string sealedJson = File.ReadAllText(savePath);
            File.WriteAllText(savePath,
                sealedJson.Replace("\"Stars\": 123", "\"Stars\": 999999"));
            SaveManager.Load();
            check("SEC501 save.json édité rejeté (repli .bak signé, pas 999999)",
                SaveManager.Data.Stars == 123
                && SaveManager.LastLoadRestoredFromBackup);

            // Secret préexistant => fenêtre de migration legacy fermée.
            string secretPath = Path.Combine(
                tmpDir, "entitlement_install_secret.bin");
            byte[] secret = new byte[32];
            for (int i = 0; i < secret.Length; i++) secret[i] = (byte)(i + 1);
            File.WriteAllText(secretPath, Convert.ToBase64String(secret));
            DeviceEntitlementKeyProvider.SetSecretPathForTests(secretPath);

            File.WriteAllText(savePath, "{\"Stars\":777777,\"Checksum\":\"\"}");
            if (File.Exists(savePath + ".bak")) File.Delete(savePath + ".bak");
            SaveManager.Load();
            check("SEC501 save.json legacy non signé rejeté après migration",
                SaveManager.Data.Stars != 777777);

            // meta.json : enveloppe au tag inventé, puis legacy en clair.
            string metaPath = Path.Combine(tmpDir, "meta.json");
            MetaStore.SetFilePathForTests(metaPath);
            var forgedMeta = new MetaData
            {
                AdsRemovedSimulated = true,
                StarterPackOwnedSimulated = true,
                ClubEndUtcTicks = now.AddYears(1).Ticks,
                SeasonPassEndUtcTicks = now.AddYears(1).Ticks
            };
            string payload = UnityEngine.JsonUtility.ToJson(forgedMeta, true);
            string envelope = "{\"Version\":2,\"Payload\":"
                + System.Text.Json.JsonSerializer.Serialize(payload)
                + ",\"Tag\":\"" + new string('0', 64) + "\"}";
            File.WriteAllText(metaPath, envelope);
            if (File.Exists(metaPath + ".bak")) File.Delete(metaPath + ".bak");
            MetaStore.Load();
            check("SEC501 meta.json tag HMAC inventé rejeté (aucun droit simulé)",
                !MetaStore.Data.AdsRemovedSimulated
                && !MetaStore.Data.StarterPackOwnedSimulated
                && MetaStore.Data.ClubEndUtcTicks == 0);

            File.WriteAllText(metaPath, payload);
            if (File.Exists(metaPath + ".bak")) File.Delete(metaPath + ".bak");
            MetaStore.Load();
            check("SEC501 meta.json legacy non signé rejeté après migration",
                !MetaStore.Data.AdsRemovedSimulated
                && !MetaStore.Data.StarterPackOwnedSimulated
                && MetaStore.Data.ClubEndUtcTicks == 0);
        }
        finally
        {
            MetaStore.SetFilePathForTests(null);
            DeviceEntitlementKeyProvider.SetSecretPathForTests(null);
            SaveManager.ResetAll();
            try { Directory.Delete(tmpDir, true); } catch (Exception) { }
        }
    }
}
