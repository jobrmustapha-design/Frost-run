// Tests logiques Méta V3 (onboarding, boucle quotidienne, collection,
// achats/pub SIMULÉS, analytics locale) — sans Unity, horloge injectée.
using System;
using System.IO;
using PereNoelDash;

public static class MetaTests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("-- Méta V3 : onboarding / quotidien / monétisation TEST --");
        DateTime day0 = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc); // lundi

        // Config prix : plafond 19,99 $, prix imposés respectés.
        check("plafond prix 19,99 $ respecté partout", MetaConfig.ValidatePriceCap());
        check("suppression pubs 4,99 $", MetaConfig.Product("elarush_remove_ads").PriceUsdCents == 499);
        check("pass saison 30 j 5,99 $", MetaConfig.Product("elarush_season_pass_30d").PriceUsdCents == 599
            && MetaConfig.Product("elarush_season_pass_30d").DurationDays == 30);
        check("Club Frost 3,49 $/mois", MetaConfig.Product("elarush_club_monthly").PriceUsdCents == 349);
        check("pack démarrage 1,99 $", MetaConfig.Product("elarush_starter_pack").PriceUsdCents == 199);
        check("pub récompensée +25 étoiles, limite 5/jour par défaut",
            MetaConfig.Placement("stars_25") != null
            && MetaConfig.Placement("stars_25").RewardStars == 25
            && MetaConfig.Placement("stars_25").DailyCap == 5);
        bool sledPricesOk = true;
        foreach (SledDefinition s in MetaConfig.Sleds)
            if (s.PriceUsdCents > 0 && (s.PriceUsdCents < 299 || s.PriceUsdCents > 699)) sledPricesOk = false;
        check("skins/traîneaux payants entre 2,99 $ et 6,99 $", sledPricesOk);
        bool allEarnable = true;
        foreach (SledDefinition s in MetaConfig.Sleds)
            if (s.StarPrice < 0) allEarnable = false;
        check("tous les traîneaux déblocables en jouant (étoiles)", allEarnable);

        // Onboarding : récompense garantie, skip inclus, une seule fois.
        var data = MetaLogic.Sanitize(new MetaData());
        check("onboarding proposé au premier lancement", MetaLogic.ShouldShowOnboarding(data));
        MetaReward reward = MetaLogic.CompleteOnboarding(data, skipped: true);
        check("skip = récompense garantie quand même", reward.Granted
            && reward.Stars == MetaConfig.OnboardingRewardStars && data.OnboardingSkipped);
        check("onboarding plus jamais proposé", !MetaLogic.ShouldShowOnboarding(data));
        check("rejeu onboarding sans double récompense",
            !MetaLogic.CompleteOnboarding(data, skipped: false).Granted);

        // Calendrier 7 jours : progression, anti-double, reset, cycle.
        data = MetaLogic.Sanitize(new MetaData());
        LoginState state = MetaLogic.LoginStateFor(data, day0);
        check("jour 1 réclamable au départ", state.ClaimableToday && state.NextDay == 1);
        reward = MetaLogic.ClaimLoginReward(data, day0);
        check("jour 1 crédité", reward.Granted && reward.Stars == MetaConfig.LoginRewardStars[0]);
        check("double réclamation même jour refusée",
            !MetaLogic.ClaimLoginReward(data, day0.AddHours(5)).Granted);
        reward = MetaLogic.ClaimLoginReward(data, day0.AddDays(1));
        check("jour 2 le lendemain (croissant)", reward.Granted
            && reward.Stars > MetaConfig.LoginRewardStars[0]);
        // Jour manqué -> retour jour 1.
        state = MetaLogic.LoginStateFor(data, day0.AddDays(4));
        check("jour manqué = retour jour 1", state.ClaimableToday && state.NextDay == 1 && state.StreakBroken);
        // Série complète jusqu'au jour 7 = traîneau.
        data = MetaLogic.Sanitize(new MetaData());
        MetaReward day7 = default(MetaReward);
        for (int d = 0; d < 7; d++)
            day7 = MetaLogic.ClaimLoginReward(data, day0.AddDays(d));
        check("jour 7 = traîneau Polaire offert", day7.Granted && day7.SledId == MetaConfig.Day7SledId
            && MetaLogic.OwnsSled(data, MetaConfig.Day7SledId));
        state = MetaLogic.LoginStateFor(data, day0.AddDays(7));
        check("après jour 7, cycle recommence au jour 1", state.NextDay == 1);
        for (int d = 7; d < 14; d++)
            day7 = MetaLogic.ClaimLoginReward(data, day0.AddDays(d));
        check("jour 7 bis = compensation étoiles (déjà possédé)", day7.Granted && day7.SledId == null
            && day7.Stars == MetaConfig.LoginRewardStars[6] + MetaConfig.Day7DuplicateStars);

        // Coffre quotidien : une fois/jour, déterministe.
        data = MetaLogic.Sanitize(new MetaData());
        MetaReward chest1 = MetaLogic.ClaimDailyChest(data, day0);
        check("coffre du jour crédité", chest1.Granted && chest1.Stars >= 15 && chest1.Stars <= 45);
        check("coffre déjà ouvert refusé", !MetaLogic.ClaimDailyChest(data, day0).Granted);
        var data2 = MetaLogic.Sanitize(new MetaData());
        MetaReward chest2 = MetaLogic.ClaimDailyChest(data2, day0);
        check("coffre déterministe pour une date", chest1.Stars == chest2.Stars && chest1.Gifts == chest2.Gifts);
        check("coffre de nouveau dispo le lendemain",
            MetaLogic.ChestAvailable(data, day0.AddDays(1)));

        // Événement hebdomadaire : déterministe, rotation, bonus unique.
        WeeklyEvent ev1 = MetaLogic.WeeklyEventFor(data, day0);
        WeeklyEvent ev2 = MetaLogic.WeeklyEventFor(data2, day0.AddDays(2));
        check("même événement toute la semaine", ev1.WeekKey == ev2.WeekKey
            && ev1.CircuitIndex == ev2.CircuitIndex && ev1.Theme.Id == ev2.Theme.Id);
        check("circuit hebdo dans 0..8", ev1.CircuitIndex >= 0 && ev1.CircuitIndex <= 8);
        WeeklyEvent evNext = MetaLogic.WeeklyEventFor(data, day0.AddDays(7));
        check("rotation la semaine suivante", evNext.WeekKey != ev1.WeekKey
            && evNext.CircuitIndex != ev1.CircuitIndex);
        check("clé semaine ISO", MetaLogic.WeekKey(new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc)) == "2026-W51");
        data = MetaLogic.Sanitize(new MetaData());
        check("bonus hebdo réclamé une fois",
            MetaLogic.ClaimWeeklyBonus(data, day0).Granted
            && !MetaLogic.ClaimWeeklyBonus(data, day0.AddDays(1)).Granted
            && MetaLogic.ClaimWeeklyBonus(data, day0.AddDays(7)).Granted);

        // Collection : achat étoiles, équipement, refus si solde insuffisant.
        data = MetaLogic.Sanitize(new MetaData());
        int balance = MetaConfig.Sled("sled_elf").StarPrice + 50; // 450 + 50 (grille 3.1)
        bool bought = MetaLogic.TryBuySledWithStars(data, "sled_elf",
            cost => { if (balance < cost) return false; balance -= cost; return true; });
        check("traîneau Lutin acheté en étoiles et équipé", bought && balance == 50
            && data.EquippedSledId == "sled_elf");
        check("rachat du même traîneau refusé",
            !MetaLogic.TryBuySledWithStars(data, "sled_elf", cost => true));
        check("solde insuffisant refusé sans débit",
            !MetaLogic.TryBuySledWithStars(data, "sled_golden",
                cost => { if (balance < cost) return false; balance -= cost; return true; })
            && balance == 50);
        check("équipement d'un traîneau non possédé refusé",
            !MetaLogic.EquipSled(data, "sled_neon"));

        // Achats SIMULÉS TEST.
        data = MetaLogic.Sanitize(new MetaData());
        reward = MetaLogic.SimulatePurchase(data, "elarush_starter_pack", day0, testGrantsAllowed: true);
        check("pack démarrage simulé (monnaies + traîneau)", reward.Granted
            && reward.Stars == MetaConfig.Product("elarush_starter_pack").GrantStars
            && reward.Stars >= 750 && MetaLogic.OwnsSled(data, "sled_elf"));
        check("pack démarrage une seule fois",
            !MetaLogic.SimulatePurchase(data, "elarush_starter_pack", day0, testGrantsAllowed: true).Granted);
        check("suppression pubs simulée",
            MetaLogic.SimulatePurchase(data, "elarush_remove_ads", day0, testGrantsAllowed: true).Granted
            && MetaLogic.AdsRemoved(data, day0));
        // FUSION 3.1 : MetaLogic refuse Club/Pass (boutique unique
        // UIManager + état unique PremiumAccess), aucun droit legacy créé.
        check("MetaHub ne vend plus le Pass (fusion)",
            !MetaLogic.SimulatePurchase(data, "elarush_season_pass_30d", day0, testGrantsAllowed: true).Granted
            && data.SeasonPassEndUtcTicks == 0);
        check("MetaHub ne vend plus le Club (fusion)",
            !MetaLogic.SimulatePurchase(data, "elarush_club_monthly", day0, testGrantsAllowed: true).Granted
            && !MetaLogic.SimulatePurchase(data, "elarush_club_yearly", day0, testGrantsAllowed: true).Granted
            && data.ClubEndUtcTicks == 0);
        check("produit inconnu refusé", !MetaLogic.SimulatePurchase(data, "nope", day0, testGrantsAllowed: true).Granted);
        check("journal des achats TEST", data.SimulatedPurchases.Count == 2);

        // Droits lus depuis la source unique PremiumAccess.
        DateTime clock = day0;
        var subs = new LocalSimulatedSubscriptionService(null, () => clock);
        PremiumAccess.Bind(subs);
        var fresh = MetaLogic.Sanitize(new MetaData());
        check("sans abonnement : ni Club ni Pass ni sans-pub",
            !MetaLogic.ClubActive(fresh, clock) && !MetaLogic.SeasonPassActive(fresh, clock)
            && !MetaLogic.AdsRemoved(fresh, clock));
        subs.Subscribe(SubscriptionPlanId.SeasonPass, withTrial: false);
        check("Pass actif via PremiumAccess, pas Club",
            MetaLogic.SeasonPassActive(fresh, clock) && !MetaLogic.ClubActive(fresh, clock)
            && PremiumAccess.Entitlements.AllCharactersUnlocked
            && !PremiumAccess.Entitlements.AllSkinsUnlocked);
        check("Pass ne supprime pas les pubs", !MetaLogic.AdsRemoved(fresh, clock));
        clock = day0.AddDays(31);
        check("Pass expiré après 30 jours", !MetaLogic.SeasonPassActive(fresh, clock));
        clock = day0;
        subs.Subscribe(SubscriptionPlanId.PremiumMonthly, withTrial: false);
        check("Club actif via PremiumAccess (tenues + sans-pub)",
            MetaLogic.ClubActive(fresh, clock) && !MetaLogic.SeasonPassActive(fresh, clock)
            && MetaLogic.AdsRemoved(fresh, clock)
            && PremiumAccess.Entitlements.AllSkinsUnlocked);
        // Migration legacy : fin conservée, pas de régression si couvert.
        var legacy = new LocalSimulatedSubscriptionService(null, () => day0);
        long legacyEnd = day0.AddDays(12).Ticks;
        check("migration legacy Club importée (fin conservée)",
            legacy.ImportLegacyTestEntitlement(SubscriptionPlanId.PremiumMonthly, legacyEnd).Ok
            && legacy.State.CurrentPeriodEndUtcTicks == legacyEnd
            && !legacy.State.AutoRenew && legacy.Entitlements.AllCharactersUnlocked);
        check("migration legacy refusée si déjà couvert",
            !legacy.ImportLegacyTestEntitlement(SubscriptionPlanId.SeasonPass,
                day0.AddDays(5).Ticks).Ok
            && legacy.State.Plan == SubscriptionPlanId.PremiumMonthly);
        check("migration legacy expirée refusée",
            !new LocalSimulatedSubscriptionService(null, () => day0)
                .ImportLegacyTestEntitlement(SubscriptionPlanId.SeasonPass,
                    day0.AddDays(-1).Ticks).Ok);
        PremiumAccess.Bind(null);

        // P0-2 : aucun grant TEST sans gate explicite (build store).
        check("grant TEST refusé sans gate dev/OWNER",
            !MetaLogic.SimulatePurchase(MetaLogic.Sanitize(new MetaData()),
                "elarush_starter_pack", day0, testGrantsAllowed: false).Granted);

        // P0-3 : pub récompensée = service unique RewardedAdService
        // (+25, limite OWNER). MetaLogic ne crédite plus rien et les
        // anciens placements +75/+100/+60 n'existent plus.
        data = MetaLogic.Sanitize(new MetaData());
        check("ancien placement bonus_chest supprimé",
            MetaConfig.Placement("bonus_chest") == null
            && MetaConfig.Placement("double_daily") == null
            && MetaConfig.Placement("collection_boost") == null
            && MetaConfig.RewardedPlacements.Length == 1
            && MetaConfig.Placement("stars_25").RewardStars == 25);
        check("MetaLogic ne crédite aucune pub (service unique)",
            !MetaLogic.CompleteRewardedSimulation(data, "stars_25", day0).Granted
            && !MetaLogic.CompleteRewardedSimulation(data, "bonus_chest", day0).Granted
            && !MetaLogic.RewardedAvailable(data, "stars_25", day0));

        // Analytics locale : journal, opt-out, aucune PII.
        var memory = new MemoryAnalyticsSink();
        var analytics = new MetaAnalytics();
        analytics.Configure(memory, () => day0);
        analytics.Track(MetaEvents.RunStart, "hero", "Niko", "circuit", "IceKingdom");
        analytics.OptOut = true;
        analytics.Track(MetaEvents.RunEnd, "score", "123");
        check("analytics journalise et respecte l'opt-out", memory.Events.Count == 1
            && memory.Events[0].Name == MetaEvents.RunStart);
        string json = memory.Events[0].ToJsonLine();
        check("événement JSON sans donnée personnelle", json.Contains("\"hero\":\"Niko\"")
            && !json.Contains("device") && !json.Contains("email"));
        string tmp = Path.Combine(Path.GetTempPath(), "frost-meta-analytics-test.jsonl");
        if (File.Exists(tmp)) File.Delete(tmp);
        var fileSink = new LocalFileAnalyticsSink(tmp, 200);
        for (int i = 0; i < 10; i++) fileSink.Send(memory.Events[0]);
        check("journal local borné (rotation)", File.Exists(tmp) && File.Exists(tmp + ".1"));
        File.Delete(tmp); File.Delete(tmp + ".1");

        // Sanitize : données corrompues corrigées sans crash.
        var corrupt = new MetaData { LoginStreakDay = 99, EquippedSledId = "inconnu" };
        corrupt.OwnedSleds.Add("sled_fantome");
        MetaLogic.Sanitize(corrupt);
        check("sanitize corrige un état corrompu", corrupt.LoginStreakDay == 0
            && corrupt.EquippedSledId == "sled_classic" && corrupt.OwnedSleds.Count == 0);

        // Résumé admin lisible.
        check("résumé admin généré", MetaConfig.AdminSummary(true).Contains("elarush_remove_ads"));
    }
}
