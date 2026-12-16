// Tests achats TEST DEV (correctif DEV/STAGING, agent 1) : cycle complet
// testable par Mustapha sur le Redmi en build FROST_DEV, et refus total
// hors DEV (STAGING = sandbox store, PRODUCTION = billing réel).
// Couvre : Club mensuel (essai/sans essai), Season Pass (sans mythiques
// ni VIP), Lifetime, annulation d'achat avant confirmation, annulation
// du renouvellement, renouvellement, expiration forcée, remboursement,
// restauration après reset (registre store simulé), reset droits TEST,
// rejet d'un état TEST restauré hors DEV et d'un registre forgé.
using System;
using System.Collections.Generic;
using PereNoelDash;

public static class DevPurchaseTestTests
{
    private static DateTime _now;
    private static SubscriptionState _persisted;

    private static LocalSimulatedSubscriptionService NewService(
        bool simulationAllowed, SubscriptionState restored = null)
    {
        _now = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
        _persisted = null;
        return new LocalSimulatedSubscriptionService(
            restored ?? new SubscriptionState(), () => _now,
            state => _persisted = state,
            simulationAllowed, EntitlementIntegrity.DefaultProvider);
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
        Console.WriteLine("-- Achats TEST DEV (panneau DevTools) --");

        // Gate environnement : DEV seul simule.
        check("DEVTEST grants TEST : DEV oui, STAGING/PROD non",
            EnvironmentConfig.TestGrantsAllowedFor(FrostEnvironment.Dev)
            && !EnvironmentConfig.TestGrantsAllowedFor(FrostEnvironment.Staging)
            && !EnvironmentConfig.TestGrantsAllowedFor(FrostEnvironment.Production));

        // Annulation d'achat avant confirmation : aucun droit.
        var svc = NewService(true);
        PurchaseConfirmation pending =
            svc.BeginPurchase(SubscriptionPlanId.PremiumMonthly, false);
        check("DEVTEST BeginPurchase ne donne aucun droit",
            pending != null && pending.IsTestSimulation
            && !svc.Entitlements.IsPremium);
        svc.CancelPendingPurchase();
        check("DEVTEST achat annulé avant confirmation : aucun droit",
            !svc.ConfirmPurchase(pending.Token, true).Ok
            && !svc.Entitlements.IsPremium);
        pending = svc.BeginPurchase(SubscriptionPlanId.PremiumMonthly, false);
        check("DEVTEST confirmation refusée par l'utilisateur : aucun droit",
            svc.ConfirmPurchase(pending.Token, false).Code
                == BillingResultCode.UserCancelled
            && !svc.Entitlements.IsPremium);

        // Club mensuel sans essai : mythiques + VIP ouverts.
        pending = svc.BeginPurchase(SubscriptionPlanId.PremiumMonthly, false);
        check("DEVTEST Club mensuel confirmé : mythiques + VIP Paris/NY",
            svc.ConfirmPurchase(pending.Token, true).Ok
            && svc.Entitlements.MythicHeroesUnlocked
            && svc.Entitlements.VipTracksUnlocked
            && svc.Entitlements.IsTest && svc.State.AutoRenew);

        // Annulation du renouvellement : droits jusqu'à fin de période.
        check("DEVTEST annulation renouvellement : droits conservés, auto-renouvellement coupé",
            svc.Cancel().Ok && svc.Entitlements.IsPremium
            && !svc.State.AutoRenew
            && svc.State.StatusEnum == SubscriptionStatus.Cancelled);
        _now = _now.AddDays(31);
        check("DEVTEST fin de période après annulation : expiration + reverrouillage mythiques/VIP",
            !svc.Entitlements.IsPremium
            && !svc.Entitlements.MythicHeroesUnlocked
            && !svc.Entitlements.VipTracksUnlocked);
        check("DEVTEST restauration après expiration naturelle : rien ne revient",
            svc.Restore().Ok && !svc.Entitlements.IsPremium);

        // Club avec essai puis renouvellement simulé.
        svc = NewService(true);
        check("DEVTEST Club essai 7 jours actif",
            svc.Subscribe(SubscriptionPlanId.PremiumMonthly, true).Ok
            && svc.State.StatusEnum == SubscriptionStatus.Trial
            && svc.Entitlements.VipTracksUnlocked);
        long endBefore = svc.State.CurrentPeriodEndUtcTicks;
        check("DEVTEST renouvellement simulé prolonge la période",
            svc.SimulateRenewal().Ok
            && svc.State.CurrentPeriodEndUtcTicks > endBefore
            && svc.State.StatusEnum == SubscriptionStatus.Active);

        // Reset local puis restauration depuis le registre store simulé.
        check("DEVTEST reset droits TEST : joueur gratuit immédiat",
            svc.ResetTestEntitlements().Ok && !svc.Entitlements.IsPremium
            && !svc.Entitlements.MythicHeroesUnlocked);
        check("DEVTEST restauration après reset : Club + mythiques/VIP reviennent",
            svc.Restore().Ok && svc.Entitlements.IsPremium
            && svc.Entitlements.MythicHeroesUnlocked
            && svc.Entitlements.VipTracksUnlocked);
        check("DEVTEST reset + oublier l'achat : restauration vide",
            svc.ResetTestEntitlements(clearStoreLedger: true).Ok
            && svc.Restore().Ok && !svc.Entitlements.IsPremium);

        // Season Pass : ni mythiques, ni VIP, ni tenues ; expiration forcée.
        svc = NewService(true);
        check("DEVTEST Season Pass : saison oui, mythiques/VIP/tenues non",
            svc.Subscribe(SubscriptionPlanId.SeasonPass, false).Ok
            && svc.Entitlements.IsPremium
            && svc.Entitlements.SeasonPremiumTrack
            && !svc.Entitlements.MythicHeroesUnlocked
            && !svc.Entitlements.VipTracksUnlocked
            && !svc.Entitlements.AllSkinsUnlocked
            && !svc.State.AutoRenew);
        check("DEVTEST expiration forcée du Pass : droits retirés, restauration vide",
            svc.SimulateExpiration().Ok && !svc.Entitlements.IsPremium
            && svc.Restore().Ok && !svc.Entitlements.IsPremium);

        // Lifetime : définitif, expiration/annulation refusées, remboursement retire.
        svc = NewService(true);
        check("DEVTEST Lifetime : mythiques + VIP à vie",
            svc.Subscribe(SubscriptionPlanId.PremiumLifetime, false).Ok
            && svc.Entitlements.IsLifetime
            && svc.Entitlements.MythicHeroesUnlocked
            && svc.Entitlements.VipTracksUnlocked
            && svc.State.CurrentPeriodEndUtcTicks == 0);
        check("DEVTEST Lifetime : expiration forcée et annulation refusées, droits gardés",
            !svc.SimulateExpiration().Ok && !svc.Cancel().Ok
            && svc.Entitlements.IsPremium);
        check("DEVTEST Lifetime reset + restauration : droits définitifs reviennent",
            svc.ResetTestEntitlements().Ok && !svc.Entitlements.IsPremium
            && svc.Restore().Ok && svc.Entitlements.IsLifetime
            && svc.Entitlements.VipTracksUnlocked);
        check("DEVTEST remboursement : retrait immédiat, restauration vide",
            svc.SimulateRefund().Ok && !svc.Entitlements.IsPremium
            && svc.Restore().Ok && !svc.Entitlements.IsPremium);

        // Hors DEV (STAGING sandbox / PRODUCTION) : tout refuse.
        var locked = NewService(false);
        check("DEVTEST hors DEV : achat/confirmation/restauration/reset refusés",
            !locked.SimulationAllowed
            && locked.BeginPurchase(SubscriptionPlanId.PremiumMonthly, false) == null
            && !locked.Subscribe(SubscriptionPlanId.PremiumMonthly, false).Ok
            && !locked.Restore().Ok
            && !locked.ResetTestEntitlements().Ok
            && !locked.Cancel().Ok
            && !locked.Entitlements.IsPremium);

        // État TEST scellé en DEV, restauré hors DEV : rejeté/révoqué.
        svc = NewService(true);
        svc.Subscribe(SubscriptionPlanId.PremiumLifetime, false);
        SubscriptionState sealedTest = Clone(_persisted);
        var prod = NewService(false, sealedTest);
        check("DEVTEST état TEST restauré en PROD/STAGING : rejeté, aucun droit",
            !prod.Entitlements.IsPremium
            && !prod.Entitlements.MythicHeroesUnlocked
            && prod.LastRejectionReason == "simulation_interdite_production");

        // Registre store forgé (achat inventé après reset) : rejeté.
        svc = NewService(true);
        svc.Subscribe(SubscriptionPlanId.PremiumMonthly, false);
        svc.ResetTestEntitlements(clearStoreLedger: true);
        SubscriptionState forged = Clone(_persisted);
        forged.LedgerPlanId = (int)SubscriptionPlanId.PremiumLifetime;
        forged.LedgerPeriodEndUtcTicks = 0;
        var forgedSvc = NewService(true, forged);
        check("DEVTEST registre store forgé : rejeté, restauration sans droit",
            forgedSvc.LastRejectionReason == "tag_hmac_invalide"
            && forgedSvc.Restore().Ok
            && !forgedSvc.Entitlements.IsPremium);
    }
}
