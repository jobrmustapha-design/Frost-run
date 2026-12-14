// Tests logiques OWNER / abonnements / auth simulée, SANS Unity.
// Valident : hash PIN salé + verrouillage, cycle de vie complet de
// l'abonnement SIMULÉ (essai, renouvellement, annulation, grâce,
// expiration, restauration, remboursement), refus des stubs stores,
// annuaire utilisateurs simulé (recherche, suspension, rôles protégés).
// Aucun paiement réel n'est testé : il n'y en a pas (voir
// docs/OWNER_ADMIN.md).
using System;
using PereNoelDash;

public static class OwnerAdminTests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("-- OWNER / abonnements (simulation TEST) --");
        DateTime now = new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

        // ---------- PIN OWNER ----------
        check("PIN format refusé (trop court)", !OwnerPin.IsValidFormat("123"));
        check("PIN format refusé (lettres)", !OwnerPin.IsValidFormat("12ab"));
        check("PIN format accepté", OwnerPin.IsValidFormat("482916"));
        OwnerPinRecord record = OwnerPin.Create("482916", now);
        check("PIN créé hashé (pas en clair)",
            record != null && record.IsSet
            && record.HashBase64.IndexOf("482916") < 0
            && record.SaltBase64.Length > 0 && record.Iterations >= 50000);
        OwnerPinRecord record2 = OwnerPin.Create("482916", now);
        check("sel aléatoire (hash différent)", record.HashBase64 != record2.HashBase64);
        check("PIN correct accepté", OwnerPin.Verify(record, "482916", now) == PinCheckResult.Ok);
        check("PIN incorrect refusé", OwnerPin.Verify(record, "000000", now) == PinCheckResult.WrongPin);
        check("PIN non défini", OwnerPin.Verify(new OwnerPinRecord(), "482916", now) == PinCheckResult.NotSet);
        // Verrouillage après 5 échecs.
        OwnerPinRecord lockRecord = OwnerPin.Create("1234", now);
        PinCheckResult last = PinCheckResult.WrongPin;
        for (int i = 0; i < OwnerPin.MaxFailedAttempts; i++)
            last = OwnerPin.Verify(lockRecord, "9999", now);
        check("verrouillage après échecs répétés", last == PinCheckResult.LockedOut);
        check("bon PIN refusé pendant verrouillage",
            OwnerPin.Verify(lockRecord, "1234", now) == PinCheckResult.LockedOut);
        check("déverrouillage après délai",
            OwnerPin.Verify(lockRecord, "1234", now.AddSeconds(OwnerPin.LockoutSeconds + 1)) == PinCheckResult.Ok);

        // ---------- Abonnement simulé : cycle de vie ----------
        DateTime clock = now;
        var subs = new LocalSimulatedSubscriptionService(null, () => clock);
        check("gratuit au départ", !subs.Entitlements.IsPremium);
        check("essai TEST activé", subs.Subscribe(SubscriptionPlanId.PremiumMonthly, true).Ok
            && subs.State.StatusEnum == SubscriptionStatus.Trial
            && subs.Entitlements.IsPremium && subs.Entitlements.IsTest
            && subs.Entitlements.RewardMultiplier == 2f);
        check("double abonnement refusé",
            subs.Subscribe(SubscriptionPlanId.PremiumMonthly, false).Code == BillingResultCode.AlreadyOwned);
        clock = clock.AddDays(8); // fin d'essai (7 j) + renouvellement auto simulé
        check("renouvellement auto après essai",
            subs.State.StatusEnum == SubscriptionStatus.Active && subs.Entitlements.IsPremium);
        check("annulation garde les droits jusqu'à fin de période",
            subs.Cancel().Ok && subs.State.StatusEnum == SubscriptionStatus.Cancelled
            && subs.Entitlements.IsPremium && !subs.State.AutoRenew);
        clock = clock.AddDays(31); // fin de période sans renouvellement
        check("expiration après annulation",
            subs.State.StatusEnum == SubscriptionStatus.Expired && !subs.Entitlements.IsPremium);
        check("restauration sans abonnement = gratuit",
            subs.Restore().Ok && !subs.Entitlements.IsPremium);

        // Grâce puis suspension puis renouvellement.
        subs.Subscribe(SubscriptionPlanId.PremiumMonthly, false); // V4 : annuel retiré, grâce testée sur le mensuel
        check("échec paiement -> grâce (droits maintenus)",
            subs.SimulatePaymentFailure(7).Ok
            && subs.State.StatusEnum == SubscriptionStatus.GracePeriod
            && subs.Entitlements.IsPremium);
        clock = clock.AddDays(8);
        check("fin de grâce -> droits suspendus",
            subs.State.StatusEnum == SubscriptionStatus.OnHold && !subs.Entitlements.IsPremium);
        check("renouvellement simulé réactive",
            subs.SimulateRenewal().Ok && subs.Entitlements.IsPremium
            && subs.State.RenewalCount >= 1);
        check("remboursement coupe les droits immédiatement",
            subs.SimulateRefund().Ok
            && subs.State.StatusEnum == SubscriptionStatus.Refunded
            && !subs.Entitlements.IsPremium);

        // Premium OWNER TEST à vie + effacement.
        check("Premium OWNER TEST à vie",
            subs.GrantOwnerTestPremium().Ok && subs.Entitlements.IsPremium
            && subs.Entitlements.AllCharactersUnlocked && subs.State.IsTest);
        clock = clock.AddDays(3650);
        check("Premium TEST sans expiration", subs.Entitlements.IsPremium);
        subs.ClearSimulation();
        check("simulation effacée = gratuit",
            !subs.Entitlements.IsPremium && subs.State.StatusEnum == SubscriptionStatus.None);
        check("historique conservé et étiqueté TEST",
            subs.State.History.Count > 5 && subs.State.History.TrueForAll(e => e.IsTest));

        // ---------- Formules 3.1 : Club Frost / Pass de saison ----------
        check("Club Frost 3,49 $/mois récurrent",
            SubscriptionCatalog.Get(SubscriptionPlanId.PremiumMonthly).PriceLabelEn.Contains("3.49")
            && SubscriptionCatalog.Get(SubscriptionPlanId.PremiumMonthly).Recurring);
        check("Pass de saison 5,99 $ / 30 j non récurrent",
            SubscriptionCatalog.Get(SubscriptionPlanId.SeasonPass).PriceLabelEn.Contains("5.99")
            && SubscriptionCatalog.Get(SubscriptionPlanId.SeasonPass).PeriodDays == 30
            && !SubscriptionCatalog.Get(SubscriptionPlanId.SeasonPass).Recurring);
        DateTime clock2 = now;
        var pass = new LocalSimulatedSubscriptionService(null, () => clock2);
        check("Pass actif : héros+circuits, tenues NON incluses, pas de renouvellement",
            pass.Subscribe(SubscriptionPlanId.SeasonPass, false).Ok
            && pass.Entitlements.AllCharactersUnlocked
            && pass.Entitlements.AllTracksUnlocked
            && !pass.Entitlements.AllSkinsUnlocked
            && !pass.State.AutoRenew);
        clock2 = clock2.AddDays(31);
        check("Pass expiré après 30 j sans renouvellement auto",
            pass.State.StatusEnum == SubscriptionStatus.Expired
            && !pass.Entitlements.IsPremium);
        var club = new LocalSimulatedSubscriptionService(null, () => now);
        check("Club actif : tenues incluses + sans pub",
            club.Subscribe(SubscriptionPlanId.PremiumMonthly, false).Ok
            && club.Entitlements.AllSkinsUnlocked
            && club.Entitlements.AdsDisabled);

        // ---------- Stubs stores : refus propre, jamais de faux succès ----------
        var play = new GooglePlayBillingStub();
        var storeKit = new StoreKitBillingStub();
        check("Google Play stub indisponible",
            !play.IsAvailable && !play.IsSimulation
            && play.Purchase(SubscriptionPlanId.PremiumMonthly).Code == BillingResultCode.StoreUnavailable);
        check("StoreKit stub indisponible",
            !storeKit.IsAvailable && !storeKit.IsSimulation
            && storeKit.RestorePurchases().Code == BillingResultCode.StoreUnavailable);

        // ---------- Auth simulée ----------
        var auth = new LocalSimulatedAuthService(null);
        check("utilisateurs TEST semés et étiquetés",
            auth.Users.Count >= 5 && auth.IsSimulation);
        bool allTest = true;
        foreach (UserAccount u in auth.Users) if (!u.IsSimulated) allTest = false;
        check("aucun faux utilisateur réel", allTest);
        check("recherche utilisateurs", auth.Search("léa").Count == 1 && auth.Search("").Count == auth.Users.Count);
        UserAccount target = auth.Search("omar")[0];
        check("suspension simulée", auth.SetStatus(target.Id, AccountStatus.Suspended, "test")
            && auth.GetById(target.Id).StatusEnum == AccountStatus.Suspended);
        check("réactivation simulée", auth.SetStatus(target.Id, AccountStatus.Active, "")
            && auth.GetById(target.Id).StatusEnum == AccountStatus.Active);
        check("rôle OWNER non attribuable", !auth.SetRole(target.Id, UserRole.Owner));
        check("changement de rôle simulé", auth.SetRole(target.Id, UserRole.Moderator)
            && auth.GetById(target.Id).RoleEnum == UserRole.Moderator);
        UserAccount added = auth.AddSimulatedUser("Nouveau TEST", "FR");
        check("ajout utilisateur TEST", added.IsSimulated && auth.GetById(added.Id) != null);
    }
}
