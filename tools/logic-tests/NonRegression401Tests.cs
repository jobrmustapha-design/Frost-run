// Tests de non-régression 4.0.1 (agent QA, remarques Mustapha) :
//  - badges tutoriel : 3 obstacles d'enseignement (SAUTE/GLISSE/
//    ESQUIVE) sur les 3 premières rangées, puis aucun, reset course ;
//  - économie/missions : récompense créditée une seule fois, montant
//    annoncé (RewardStars/palier) = montant crédité, sauvegarde ;
//  - Continuer : anti double-débit au niveau tracker/offre, limite
//    pub 1/course, étoiles insuffisantes sans consommation ;
//  - boutique : exactement 3 offres vendables, libellés/prix,
//    Lifetime jamais mensuel/annuel/récurrent ;
//  - icônes héros : 5 héros du catalogue, ids aller-retour (le rendu
//    portrait 3D est couvert par le contrat Python + captures).
// Exécutables sans Unity : dotnet run --project tools/logic-tests
using System;
using System.Collections.Generic;
using PereNoelDash;

public static class NonRegression401Tests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("== Non-régression 4.0.1 : badges/économie/"
            + "missions/continuer/boutique/héros ==");
        TutorialBadgeTests(check);
        EconomyMissionTests(check);
        ContinueAntiDoubleDebitTests(check);
        ShopOfferTests(check);
        HeroIconCatalogTests(check);
    }

    // ================= Badges tutoriel =================

    // Simule le spawn d'une rangée comme TrackManager.SpawnBeat :
    // décision par obstacle, geste marqué dès le badge autorisé.
    private static int SpawnBeatBadges(ObstacleAction[] actions,
        int beatSpawnIndex, ref int taughtMask, List<ObstacleAction> shown)
    {
        int count = 0;
        foreach (ObstacleAction action in actions)
        {
            if (TutorialBadgeLogic.ShouldShowBadge(action, beatSpawnIndex,
                    taughtMask))
            {
                taughtMask = TutorialBadgeLogic.MarkTaught(taughtMask, action);
                shown.Add(action);
                count++;
            }
        }
        return count;
    }

    private static void TutorialBadgeTests(Action<string, bool> check)
    {
        // Rangées tutoriel réelles du TrackPlanner (beats 0,1,2) puis
        // wagon + suite de course : exactement 3 badges, un par geste,
        // les latéraux (caisses SAUTE, barrière SAUTE) sans badge.
        int mask = 0;
        var shown = new List<ObstacleAction>();
        SpawnBeatBadges(new[] { ObstacleAction.Jump }, 0, ref mask, shown);
        SpawnBeatBadges(new[] { ObstacleAction.Slide, ObstacleAction.Jump },
            1, ref mask, shown);
        SpawnBeatBadges(new[] { ObstacleAction.Dodge, ObstacleAction.Jump },
            2, ref mask, shown);
        check("badges tutoriel : 3 badges SAUTE/GLISSE/ESQUIVE, un par geste",
            shown.Count == 3
            && shown[0] == ObstacleAction.Jump
            && shown[1] == ObstacleAction.Slide
            && shown[2] == ObstacleAction.Dodge
            && TutorialBadgeLogic.IsComplete(mask));

        int later = 0;
        for (int beat = 3; beat < 200; beat++)
            later += SpawnBeatBadges(new[]
            {
                ObstacleAction.Jump, ObstacleAction.Slide,
                ObstacleAction.Dodge, ObstacleAction.Ramp
            }, beat, ref mask, shown);
        check("badges tutoriel : aucun badge après la 3e rangée (197 rangées)",
            later == 0 && shown.Count == 3);

        // Même geste répété dans les 3 premières rangées : un seul badge.
        int mask2 = 0;
        var shown2 = new List<ObstacleAction>();
        SpawnBeatBadges(new[] { ObstacleAction.Jump, ObstacleAction.Jump },
            0, ref mask2, shown2);
        SpawnBeatBadges(new[] { ObstacleAction.Jump }, 1, ref mask2, shown2);
        check("badges tutoriel : geste déjà enseigné jamais re-badgé",
            shown2.Count == 1 && !TutorialBadgeLogic.IsComplete(mask2));

        check("badges tutoriel : rampe et spawn hors course (-1) jamais badgés",
            !TutorialBadgeLogic.ShouldShowBadge(ObstacleAction.Ramp, 0, 0)
            && !TutorialBadgeLogic.ShouldShowBadge(ObstacleAction.Jump, -1, 0)
            && TutorialBadgeLogic.BitFor(ObstacleAction.Ramp) == 0);

        // Reset nouvelle course : masque remis à 0 (ClearRun) -> les
        // 3 badges reviennent, ni plus ni moins.
        mask = 0;
        shown.Clear();
        SpawnBeatBadges(new[] { ObstacleAction.Jump }, 0, ref mask, shown);
        SpawnBeatBadges(new[] { ObstacleAction.Slide }, 1, ref mask, shown);
        SpawnBeatBadges(new[] { ObstacleAction.Dodge }, 2, ref mask, shown);
        check("badges tutoriel : reset nouvelle course réarme les 3 badges",
            shown.Count == 3 && TutorialBadgeLogic.IsComplete(mask)
            && TutorialBadgeLogic.TutorialBeatCount == 3);
    }

    // ================= Économie / missions / sauvegarde =================

    private static void EconomyMissionTests(Action<string, bool> check)
    {
        SaveManager.ResetAll();
        EconomyManager eco = EconomyManager.Instance;
        MissionManager missions = MissionManager.Instance;

        // Crédit anti-double direct (registre ClaimedRewardIds).
        check("économie : crédit récompense une seule fois (même id)",
            eco.TryCreditRewardOnce("qa401:once", 120, 3, 40)
            && eco.Stars == 120 && eco.Gifts == 3 && eco.PlayerXp == 40
            && !eco.TryCreditRewardOnce("qa401:once", 120, 3, 40)
            && eco.Stars == 120 && eco.Gifts == 3 && eco.PlayerXp == 40
            && eco.RewardAlreadyClaimed("qa401:once"));
        check("économie : id vide refusé, id différent crédité",
            !eco.TryCreditRewardOnce("", 999, 0)
            && !eco.TryCreditRewardOnce(null, 999, 0)
            && eco.Stars == 120
            && eco.TryCreditRewardOnce("qa401:other", 30, 0)
            && eco.Stars == 150);
        check("économie : dépense insuffisante/négative sans débit",
            !eco.SpendStars(151) && !eco.SpendStars(-50)
            && eco.Stars == 150 && eco.SpendStars(150) && eco.Stars == 0);

        // Progression réelle puis claim : annoncé = retour = crédité.
        Mission daily = missions.GetMission("daily_run_400");
        daily.Progress = 0;
        daily.Claimed = false;
        missions.NotifyRun(450f, 0, 0, 0, 0);
        int starsBefore = eco.Stars;
        int xpBefore = eco.PlayerXp;
        int announced = daily.RewardStars;
        int returned = missions.Claim(daily.Id);
        check("missions : montant annoncé = retour = étoiles créditées (+XP)",
            daily.IsComplete && announced > 0 && returned == announced
            && eco.Stars == starsBefore + announced
            && eco.PlayerXp == xpBefore + daily.RewardXp);
        check("missions : double claim (double tap) ne re-crédite rien",
            missions.Claim(daily.Id) == 0
            && eco.Stars == starsBefore + announced);

        // Toutes les missions : libellés présents, récompense > 0,
        // claim unique au montant annoncé ; premium sans piste premium
        // refusée sans crédit (aucun service lié dans ce harness).
        bool labelsOk = missions.Missions.Count >= 20;
        bool claimOnceOk = true;
        bool premiumGateOk = true;
        foreach (Mission m in missions.Missions)
        {
            if (string.IsNullOrEmpty(m.TitleFr)
                || string.IsNullOrEmpty(m.TitleEn) || m.RewardStars <= 0
                || m.Target <= 0)
                labelsOk = false;
            if (m.Id == daily.Id) continue; // déjà réclamée ci-dessus
            m.Progress = m.Target;
            m.Claimed = false;
            int before = eco.Stars;
            int got = missions.Claim(m.Id);
            if (m.PremiumOnly && !PremiumAccess.HasSeasonPremiumTrack)
            {
                if (got != 0 || eco.Stars != before || m.Claimed)
                    premiumGateOk = false;
                continue;
            }
            if (got != m.RewardStars || eco.Stars != before + m.RewardStars)
                claimOnceOk = false;
            if (missions.Claim(m.Id) != 0
                || eco.Stars != before + m.RewardStars)
                claimOnceOk = false;
        }
        check("missions : catalogue complet, titres FR/EN, récompenses > 0",
            labelsOk);
        check("missions : chaque récompense créditée une fois, au montant annoncé",
            claimOnceOk);
        check("missions : premium sans piste premium refusée, aucun crédit",
            premiumGateOk);
        check("missions : claim inconnu/incomplet = 0 sans crédit",
            missions.Claim("qa401:inconnue") == 0);

        // Paliers de saison : annoncé (table) = crédité, une seule fois ;
        // piste premium fermée sans premium.
        SaveManager.Data.SeasonXp = MissionManager.SeasonTierXp[1];
        SaveManager.Save();
        int tierBefore = eco.Stars;
        int tierAnnounced = MissionManager.SeasonTierFreeStars[0];
        check("saison : palier gratuit annoncé = crédité, une seule fois",
            missions.ClaimSeasonTier(1, false) == tierAnnounced
            && eco.Stars == tierBefore + tierAnnounced
            && missions.ClaimSeasonTier(1, false) == 0
            && eco.Stars == tierBefore + tierAnnounced);
        check("saison : palier premium refusé sans piste premium, palier "
            + "non atteint/hors bornes refusé",
            missions.ClaimSeasonTier(1, true) == 0
            && missions.ClaimSeasonTier(10, false) == 0
            && missions.ClaimSeasonTier(0, false) == 0
            && missions.ClaimSeasonTier(99, false) == 0
            && eco.Stars == tierBefore + tierAnnounced);

        // Sauvegarde : solde + registre anti-double survivent au
        // rechargement (redémarrage), re-claim après reload = 0.
        int savedStars = eco.Stars;
        SaveManager.Save();
        SaveManager.Data.Stars = 999999; // corruption mémoire, pas disque
        SaveManager.Load();
        check("sauvegarde : solde et registre anti-double après rechargement",
            SaveManager.Data.Stars == savedStars
            && eco.RewardAlreadyClaimed("qa401:once")
            && !eco.TryCreditRewardOnce("qa401:once", 120, 0)
            && missions.Claim(daily.Id) == 0
            && eco.Stars == savedStars);
    }

    // ================= Continuer anti double-débit =================

    private static void ContinueAntiDoubleDebitTests(
        Action<string, bool> check)
    {
        // Le débit étoiles vit dans GameManager.ContinueWithMethod
        // (garde State + offre avant débit + remboursement, contrat
        // Python) ; ici le tracker/offre qui l'autorisent.
        var tracker = new RunContinueTracker();
        tracker.BeginRun();

        // Étoiles insuffisantes : offre non abordable, refus explicite,
        // aucune consommation (le joueur n'est pas débité pour rien).
        ContinueOffer poor = tracker.Offer(false, 10, true);
        check("continuer : étoiles insuffisantes, coût annoncé 25, rien consommé",
            poor.StarCost == 25 && !poor.StarsAffordable
            && ContinuePolicy.RefusalFor(ContinueMethod.Stars,
                tracker.ContinuesUsed, tracker.AdContinuesUsed,
                tracker.PremiumFreeUsed, false, 10, true)
                == ContinueRefusal.InsufficientStars
            && tracker.ContinuesUsed == 0);

        // Coût annoncé par continuation = grille débitée 25/50/75/100.
        bool costsOk = true;
        for (int used = 0; used < 4; used++)
            if (ContinuePolicy.Evaluate(used, 0, 0, true, 10000, true)
                    .StarCost != 25 * (used + 1))
                costsOk = false;
        check("continuer : coût annoncé 25/50/75/100 selon continuations utilisées",
            costsOk);

        // Pub : une seule par course, le 2e essai ne consomme rien.
        check("continuer : pub 1/course, 2e pub refusée sans consommation",
            tracker.TryUse(ContinueMethod.RewardedAd, false, true)
            && tracker.ContinuesUsed == 1 && tracker.AdContinuesUsed == 1
            && !tracker.TryUse(ContinueMethod.RewardedAd, false, true)
            && tracker.ContinuesUsed == 1 && tracker.AdContinuesUsed == 1
            && !tracker.Offer(false, 10000, true).AdOptionAvailable);

        // Limite gratuite 3 : au-delà, refus sans consommation
        // (pas de débit possible derrière un TryUse refusé).
        check("continuer : limite 3/course, refus au-delà sans consommation",
            tracker.TryUse(ContinueMethod.Stars, false, true)
            && tracker.TryUse(ContinueMethod.Stars, false, true)
            && tracker.ContinuesUsed == 3
            && !tracker.TryUse(ContinueMethod.Stars, false, true)
            && !tracker.TryUse(ContinueMethod.RewardedAd, false, true)
            && tracker.ContinuesUsed == 3
            && tracker.Offer(false, 10000, true).Refusal
                == ContinueRefusal.RunLimitReached);

        // Nouvelle course : compteurs (pub incluse) réarmés.
        tracker.BeginRun();
        check("continuer : nouvelle course réarme limite et pub",
            tracker.ContinuesUsed == 0 && tracker.AdContinuesUsed == 0
            && tracker.Offer(false, 100, true).AdOptionAvailable
            && tracker.Offer(false, 100, true).RemainingContinues == 3);
    }

    // ================= Boutique : 3 offres =================

    private static SubscriptionPlan OfferById(SubscriptionPlanId id)
    {
        foreach (SubscriptionPlan p in SubscriptionCatalog.Offers)
            if (p.Id == id) return p;
        return null;
    }

    private static bool ContainsAny(string text, params string[] needles)
    {
        if (string.IsNullOrEmpty(text)) return false;
        string lower = text.ToLowerInvariant();
        foreach (string n in needles)
            if (lower.Contains(n)) return true;
        return false;
    }

    private static void ShopOfferTests(Action<string, bool> check)
    {
        SubscriptionPlan[] offers = SubscriptionCatalog.Offers;
        check("boutique : exactement 3 offres vendables (Club/Season/Lifetime)",
            offers.Length == 3
            && offers[0].Id == SubscriptionPlanId.PremiumMonthly
            && offers[1].Id == SubscriptionPlanId.SeasonPass
            && offers[2].Id == SubscriptionPlanId.PremiumLifetime
            && OfferById(SubscriptionPlanId.PremiumYearly) == null
            && OfferById(SubscriptionPlanId.PremiumLifetimeTest) == null);

        SubscriptionPlan club = OfferById(SubscriptionPlanId.PremiumMonthly);
        SubscriptionPlan pass = OfferById(SubscriptionPlanId.SeasonPass);
        SubscriptionPlan life = OfferById(SubscriptionPlanId.PremiumLifetime);
        check("boutique : Frost Club 3,49 €/mois récurrent, libellés FR/EN",
            club != null && club.Sellable && club.Recurring
            && club.PeriodDays == 30 && club.PriceEurCents == 349
            && club.PriceLabelFr == "3,49 €/mois"
            && club.PriceLabelEn == "€3.49/month"
            && club.DisplayNameFr == "Club ELARUSH");
        check("boutique : Season Pass 5,99 €/30 jours non récurrent",
            pass != null && pass.Sellable && !pass.Recurring
            && pass.PeriodDays == 30 && pass.PriceEurCents == 599
            && pass.PriceLabelFr == "5,99 € / 30 jours"
            && pass.PriceLabelEn == "€5.99 / 30 days");
        check("boutique : Lifetime 19,99 € une seule fois, sans période",
            life != null && life.Sellable && !life.Recurring
            && life.PeriodDays == 0 && life.PriceEurCents == 1999
            && life.Kind == SubscriptionOfferKind.LifetimeOneTime
            && life.PriceLabelFr == "19,99 € une seule fois"
            && life.PriceLabelEn == "€19.99 one time");
        // Le défaut visé : Lifetime présenté comme mensuel/annuel.
        check("boutique : Lifetime jamais libellé mensuel/annuel/récurrent",
            life != null
            && !ContainsAny(life.PriceLabelFr, "/mois", "mensuel", "/an",
                "annuel", "renouvel")
            && !ContainsAny(life.PriceLabelEn, "/month", "monthly", "/year",
                "yearly", "renew")
            && !ContainsAny(life.DurationLabelFr, "mois", "an,")
            && !ContainsAny(life.TypeLabelFr, "abonnement")
            && !ContainsAny(life.TypeLabelEn, "subscription"));

        // Comparateur : prix affichés = prix catalogue (annoncé = vendu).
        SubscriptionComparatorRow priceRow = null;
        foreach (SubscriptionComparatorRow row in SubscriptionCatalog.Comparator)
            if (row.LabelFr == "Prix") priceRow = row;
        check("boutique : comparateur prix = catalogue des 3 offres",
            priceRow != null
            && priceRow.ClubFr == club.PriceLabelFr
            && priceRow.PassFr == pass.PriceLabelFr
            && priceRow.LifetimeFr == life.PriceLabelFr
            && priceRow.ClubEn == club.PriceLabelEn
            && priceRow.PassEn == pass.PriceLabelEn
            && priceRow.LifetimeEn == life.PriceLabelEn);

        bool idsOk = true;
        var seen = new HashSet<string>();
        foreach (SubscriptionPlan p in offers)
        {
            if (string.IsNullOrEmpty(p.ProductId) || !seen.Add(p.ProductId)
                || string.IsNullOrEmpty(p.DisplayNameFr)
                || string.IsNullOrEmpty(p.DisplayNameEn)
                || string.IsNullOrEmpty(p.PriceLabelFr)
                || string.IsNullOrEmpty(p.PriceLabelEn))
                idsOk = false;
        }
        check("boutique : product ids uniques, noms/prix FR/EN présents", idsOk);
    }

    // ================= Icônes héros (catalogue) =================

    private static void HeroIconCatalogTests(Action<string, bool> check)
    {
        // Le portrait/icône est rendu depuis le modèle 3D par
        // HeroPortraitProvider (Unity) ; ici la source de vérité des
        // 7 héros que l'UI doit pouvoir illustrer, ids aller-retour.
        CharacterId[] order = CharacterCatalog.DisplayOrder;
        bool ok = order.Length == 7;
        var seen = new HashSet<CharacterId>();
        foreach (CharacterId id in order)
        {
            CharacterDefinition def = CharacterCatalog.Get(id);
            CharacterId roundTrip;
            if (!seen.Add(id) || def == null
                || string.IsNullOrEmpty(def.DisplayName)
                || !CharacterCatalog.TryParseId(
                    CharacterCatalog.IdString(id), out roundTrip)
                || roundTrip != id)
                ok = false;
        }
        check("héros : 7 héros distincts, noms présents, ids aller-retour", ok);
    }
}
