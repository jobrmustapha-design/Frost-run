// Tests V4 agent gameplay : paliers de difficulté (monotonie, plancher,
// vitesse plafonnée), génération franchissable par palier y compris à
// vitesse boostée x1,25 (validateur indépendant), politique Continuer
// (limites, coûts, pub, Premium, aucun achat automatique), catalogue
// véhicules/pouvoirs (couverture, équilibre gratuit, ids historiques).
using System;
using System.Collections.Generic;
using PereNoelDash;

public static class GameplayV4Tests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("== V4 gameplay : difficulté / continuer / catalogue ==");
        DifficultyTests(check);
        PlannerBandTests(check);
        ContinueTests(check);
        CatalogTests(check);
        PreservationTests(check);
    }

    // ================= Paliers =================

    private static void DifficultyTests(Action<string, bool> check)
    {
        check("7 paliers de difficulté", DifficultyDirector.TierCount == 7);
        bool startsIncreasing = true;
        bool intervalDecreasing = true;
        bool chancesIncreasing = true;
        for (int i = 1; i < DifficultyDirector.TierCount; i++)
        {
            DifficultyTier prev = DifficultyDirector.Tier(i - 1);
            DifficultyTier tier = DifficultyDirector.Tier(i);
            if (tier.StartDistance <= prev.StartDistance)
                startsIncreasing = false;
            if (tier.BeatIntervalSeconds > prev.BeatIntervalSeconds)
                intervalDecreasing = false;
            if (tier.TrainChance < prev.TrainChance ||
                tier.TripleChance < prev.TripleChance ||
                tier.BlockedChance < prev.BlockedChance ||
                tier.MobileScale < prev.MobileScale)
                chancesIncreasing = false;
        }
        check("paliers : distances croissantes", startsIncreasing);
        check("paliers : intervalle décroissant (pression croissante)",
            intervalDecreasing);
        check("paliers : fréquences train/triple/esquive/mobiles croissantes",
            chancesIncreasing);
        check("palier 0 = Découverte dès 0 m",
            DifficultyDirector.TierAt(0f).Index == 0 &&
            DifficultyDirector.TierAt(249f).Index == 0 &&
            DifficultyDirector.TierAt(250f).Index == 1 &&
            DifficultyDirector.TierAt(10000f).Index == 6 &&
            DifficultyDirector.TierAt(100000f).Index == 6);

        // Monotonie fine des paramètres interpolés + plancher de justice.
        bool monotone = true;
        bool floorOk = true;
        DifficultyParams prevP = DifficultyDirector.ParamsAt(0f);
        for (float d = 50f; d <= 30000f; d += 50f)
        {
            DifficultyParams p = DifficultyDirector.ParamsAt(d);
            if (p.BeatIntervalSeconds > prevP.BeatIntervalSeconds + 0.0001f ||
                p.TrainChance < prevP.TrainChance - 0.0001f ||
                p.MobileScale < prevP.MobileScale - 0.0001f)
                monotone = false;
            if (p.BeatIntervalSeconds <
                DifficultyDirector.MinBeatIntervalSeconds - 0.0001f)
                floorOk = false;
            prevP = p;
        }
        check("paramètres interpolés monotones (aucun retour en arrière)",
            monotone);
        check("intervalle >= plancher 0,60 s partout", floorOk);
        check("intervalle départ 0,95 s / plafond 0,60 s",
            Math.Abs(DifficultyDirector.BeatIntervalSeconds(0f) - 0.95f) < 0.001f &&
            Math.Abs(DifficultyDirector.BeatIntervalSeconds(50000f) - 0.60f) < 0.001f);
        // Paramètres constants après le dernier palier (saturation).
        DifficultyParams late1 = DifficultyDirector.ParamsAt(10000f);
        DifficultyParams late2 = DifficultyDirector.ParamsAt(80000f);
        check("difficulté saturée après 10 000 m (constante)",
            late1.BeatIntervalSeconds == late2.BeatIntervalSeconds &&
            late1.TrainChance == late2.TrainChance &&
            late1.MobileScale == late2.MobileScale);

        // Vitesse : monotone, plafonnée, valeurs de référence documentées.
        bool speedMonotone = true;
        float prevSpeed = 0f;
        for (float d = 0f; d <= 20000f; d += 100f)
        {
            float speed = DifficultyDirector.ReferenceSpeedAt(d);
            if (speed < prevSpeed - 0.001f || speed > 25f) speedMonotone = false;
            prevSpeed = speed;
        }
        check("vitesse de référence monotone et plafonnée à 25 m/s",
            speedMonotone);
        check("vitesse départ 11 m/s, ~22,4 m/s à 1 500 m",
            Math.Abs(DifficultyDirector.ReferenceSpeedAt(0f) - 11f) < 0.01f &&
            Math.Abs(DifficultyDirector.ReferenceSpeedAt(1500f) - 22.4f) < 0.15f);
        check("vitesse circuit rapide plafonnée (28,5 x 1,12)",
            DifficultyDirector.SpeedAt(100000f, 12.5f, 28.5f, 1.12f) <=
                28.5f * 1.12f + 0.01f);

        // Déblocages ordonnés et dans les bons paliers.
        check("déblocages ordonnés wagon<train<mobile<séquence<étroit<arrivant",
            DifficultyDirector.WagonUnlockDistance <
                DifficultyDirector.TrainUnlockDistance &&
            DifficultyDirector.TrainUnlockDistance <
                DifficultyDirector.LateralSlideUnlockDistance &&
            DifficultyDirector.SnowballUnlockDistance <
                DifficultyDirector.SequenceUnlockDistance &&
            DifficultyDirector.SequenceUnlockDistance <
                DifficultyDirector.NarrowUnlockDistance &&
            DifficultyDirector.NarrowUnlockDistance <
                DifficultyDirector.IncomingUnlockDistance);
    }

    // ================= Génération par palier =================

    private static void PlannerBandTests(Action<string, bool> check)
    {
        // Simulation multi-seeds au circuit le plus rapide (12,5 -> 28,5
        // m/s, multiplicateur 1,12) : le cas le plus dur pour la justice.
        // Validateur INDÉPENDANT : exigences recalculées depuis les
        // obstacles émis, propagation des voies atteignables à la vitesse
        // de progression ET à vitesse boostée x1,25 (boost de zone).
        int seeds = 10;
        float target = 30000f;
        int bands = DifficultyDirector.TierCount;
        long[] bandBeats = new long[bands];
        long[] bandImpossible = new long[bands];
        long[] bandBoostImpossible = new long[bands];
        long[] bandEmpty = new long[bands];
        double[] bandObstacles = new double[bands];
        double[] bandDistance = new double[bands];
        double[] bandTime = new double[bands];
        double[] bandMobiles = new double[bands];
        double minDt = double.MaxValue;
        long fallbacks = 0;
        long refills = 0;
        long totalBeats = 0;

        for (int seed = 1; seed <= seeds; seed++)
        {
            var planner = new TrackPlanner(seed * 104729);
            var buffer = new List<PlannedObstacle>(6);
            var longIntervals = new List<PlannedObstacle>();
            int[] prevReachable = { 0, 0, 0 };
            int[] prevBoostReachable = { 0, 0, 0 };
            float prevBeatDistance = 0f;

            while (planner.NextBeatDistance < target)
            {
                float beatDistance = planner.NextBeatDistance;
                float speed = DifficultyDirector.SpeedAt(
                    beatDistance, 12.5f, 28.5f, 1.12f);
                PlannedBeat beat = planner.GenerateNext(speed, buffer);
                totalBeats++;
                int band = beat.TierIndex;
                if (band < 0) band = 0;
                if (band >= bands) band = bands - 1;
                bandBeats[band]++;
                bandObstacles[band] += buffer.Count;
                bandDistance[band] += beat.SpacingAfter;
                bandTime[band] += beat.SpacingAfter / speed;
                foreach (MotionDescriptor motion in planner.PendingMotions)
                    if (motion.Motion != ObstacleMotion.IncomingTrain)
                        bandMobiles[band] += 1;
                planner.PendingMotions.Clear();
                planner.PendingBonuses.Clear();

                double dt = beat.SpacingAfter / speed;
                if (beatDistance > 60f && dt < minDt) minDt = dt;

                longIntervals.RemoveAll(
                    o => o.BackDistance <= beatDistance + 0.5f);
                int[] requirements = { 0, 0, 0 };
                var covered = new bool[3];
                foreach (PlannedObstacle o in longIntervals)
                    if (o.FrontDistance <= beatDistance + 0.5f &&
                        o.BackDistance > beatDistance + 0.5f)
                        covered[o.Lane + 1] = true;
                foreach (PlannedObstacle o in buffer)
                {
                    if (o.IsLong)
                    {
                        longIntervals.Add(o);
                        covered[o.Lane + 1] = true;
                    }
                    if (!o.OnRoof && o.Kind != ObstacleKind.TrainRamp)
                    {
                        int req = (int)TrackPlanner.RequirementOf(o.Kind);
                        if (req > requirements[o.Lane + 1])
                            requirements[o.Lane + 1] = req;
                    }
                }
                int longLanes = 0;
                for (int i = 0; i < 3; i++)
                    if (covered[i])
                    {
                        requirements[i] = (int)LaneRequirement.Blocked;
                        longLanes++;
                    }
                if (buffer.Count == 0 && longLanes == 0) bandEmpty[band]++;

                float beatDt = (beatDistance - prevBeatDistance) / speed;
                int[] reachable = Propagate(requirements, prevReachable, beatDt);
                int[] boostReachable = Propagate(requirements,
                    prevBoostReachable,
                    beatDt / DifficultyDirector.FairnessSpeedFactor);
                if (!AnyReachable(reachable)) bandImpossible[band]++;
                if (!AnyReachable(boostReachable))
                    bandBoostImpossible[band]++;
                // Si le chemin boosté se perd (repli garanti), on repart
                // du chemin progression pour ne pas cascader les échecs.
                prevReachable = reachable;
                prevBoostReachable = AnyReachable(boostReachable)
                    ? boostReachable : reachable;
                prevBeatDistance = beatDistance;
            }
            fallbacks += planner.FallbackBeatCount;
            refills += planner.RefillBeatCount;
        }

        long impossible = 0, boostImpossible = 0, empty = 0;
        for (int i = 0; i < bands; i++)
        {
            impossible += bandImpossible[i];
            boostImpossible += bandBoostImpossible[i];
            empty += bandEmpty[i];
            double density = bandDistance[i] > 0
                ? bandObstacles[i] / bandDistance[i] * 100.0 : 0;
            double perSecond = bandTime[i] > 0
                ? bandObstacles[i] / bandTime[i] : 0;
            double mobileShare = bandObstacles[i] > 0
                ? bandMobiles[i] / bandObstacles[i] : 0;
            Console.WriteLine("  palier " + i + " " +
                DifficultyDirector.Tier(i).NameFr +
                " : beats=" + bandBeats[i] +
                " impossibles=" + bandImpossible[i] +
                " boostImpossibles=" + bandBoostImpossible[i] +
                " vides=" + bandEmpty[i] +
                " densité=" + density.ToString("0.0") + "/100m" +
                " (" + perSecond.ToString("0.00") + "/s)" +
                " mobiles=" + (mobileShare * 100).ToString("0") + "%");
        }
        Console.WriteLine("  total beats=" + totalBeats +
            " replis=" + fallbacks + " remplissages=" + refills +
            " dtMin=" + minDt.ToString("0.000") + "s");

        check("génération : 0 rangée impossible par palier (circuit rapide)",
            impossible == 0);
        check("génération : route jamais vide par palier", empty == 0);
        check("génération : espacement temporel >= 0,60 s (2 voies possibles)",
            minDt >= 0.595);
        // À vitesse boostée x1,25, seules les rangées de repli garanti
        // et les rangées re-remplies (obstacle unique, route jamais
        // vide) peuvent exiger la vitesse de progression ; rarissimes.
        check("génération boostée x1,25 : impossibles <= replis+remplissages (" +
                boostImpossible + " <= " + (fallbacks + refills) + ")",
            boostImpossible <= fallbacks + refills);
        check("remplissages rarissimes (< 1 % des rangées)",
            refills < totalBeats * 0.01);
        check("replis garantis rarissimes (< 0,5 % des rangées)",
            fallbacks < totalBeats * 0.005);

        // Densité TEMPORELLE (obstacles/seconde) : sur circuit rapide
        // l'espacement en mètres grandit avec la vitesse pour garder
        // l'intervalle de justice, la densité /100 m y est donc plus
        // basse à pression égale — c'est le rythme qui compte.
        double densityEarly = bandObstacles[1] / Math.Max(1.0, bandTime[1]);
        double densityLate = bandObstacles[6] / Math.Max(1.0, bandTime[6]);
        check("densité temporelle croissante palier 1 -> palier 6 (" +
                densityEarly.ToString("0.00") + " -> " +
                densityLate.ToString("0.00") + " obstacles/s)",
            densityLate > densityEarly);
        double mobileEarly = bandMobiles[1] / Math.Max(1.0, bandObstacles[1]);
        double mobileLate = bandMobiles[6] / Math.Max(1.0, bandObstacles[6]);
        check("part d'obstacles mobiles croissante palier 1 -> 6",
            mobileLate > mobileEarly);
    }

    private static int[] Propagate(int[] requirements, int[] prevReachable,
        float dt)
    {
        int[] reachable = { -1, -1, -1 };
        for (int laneIdx = 0; laneIdx < 3; laneIdx++)
        {
            if (requirements[laneIdx] == (int)LaneRequirement.Blocked)
                continue;
            for (int prevIdx = 0; prevIdx < 3; prevIdx++)
            {
                if (prevReachable[prevIdx] < 0) continue;
                if (TrackPlanner.TransitionFeasible(prevReachable[prevIdx],
                        requirements[laneIdx],
                        Math.Abs(laneIdx - prevIdx), dt))
                {
                    reachable[laneIdx] = requirements[laneIdx];
                    break;
                }
            }
        }
        return reachable;
    }

    private static bool AnyReachable(int[] reachable)
    {
        return reachable[0] >= 0 || reachable[1] >= 0 || reachable[2] >= 0;
    }

    // ================= Continuer =================

    private static void ContinueTests(Action<string, bool> check)
    {
        check("coûts étoiles 25/50/75/100 (grille historique)",
            ContinuePolicy.StarCostFor(0) == 25 &&
            ContinuePolicy.StarCostFor(1) == 50 &&
            ContinuePolicy.StarCostFor(2) == 75 &&
            ContinuePolicy.StarCostFor(3) == 100);
        check("limite 3/course, 4 Premium",
            ContinuePolicy.MaxContinues(false) == 3 &&
            ContinuePolicy.MaxContinues(true) == 4);

        var tracker = new RunContinueTracker();
        tracker.BeginRun();
        ContinueOffer offer = tracker.Offer(false, 100, true);
        check("offre initiale : 25 étoiles, pub dispo, pas de Premium",
            offer.CanContinue && offer.StarCost == 25 &&
            offer.StarsAffordable && offer.AdOptionAvailable &&
            !offer.PremiumFreeAvailable && offer.RemainingContinues == 3);
        // Évaluer ne consomme rien (aucun achat automatique).
        tracker.Offer(false, 100, true);
        check("évaluer l'offre ne consomme rien",
            tracker.ContinuesUsed == 0 && tracker.AdContinuesUsed == 0);

        check("continuation étoiles enregistrée après confirmation",
            tracker.TryUse(ContinueMethod.Stars, false, true) &&
            tracker.ContinuesUsed == 1);
        check("pub récompensée : 1 par course",
            tracker.TryUse(ContinueMethod.RewardedAd, false, true) &&
            !tracker.TryUse(ContinueMethod.RewardedAd, false, true));
        check("3e continuation ok, 4e refusée (limite gratuite)",
            tracker.TryUse(ContinueMethod.Stars, false, true) &&
            !tracker.TryUse(ContinueMethod.Stars, false, true) &&
            tracker.Offer(false, 10000, true).Refusal ==
                ContinueRefusal.RunLimitReached);

        var premium = new RunContinueTracker();
        premium.BeginRun();
        ContinueOffer premiumOffer = premium.Offer(true, 0, false);
        check("Premium : offerte dispo même sans étoiles ni pub",
            premiumOffer.CanContinue && premiumOffer.PremiumFreeAvailable &&
            premiumOffer.MaxContinues == 4);
        check("Premium : offerte consommée une seule fois",
            premium.TryUse(ContinueMethod.PremiumFree, true, false) &&
            !premium.TryUse(ContinueMethod.PremiumFree, true, false));
        check("Premium : limite relevée à 4",
            premium.TryUse(ContinueMethod.Stars, true, false) &&
            premium.TryUse(ContinueMethod.Stars, true, false) &&
            premium.TryUse(ContinueMethod.Stars, true, false) &&
            !premium.TryUse(ContinueMethod.Stars, true, false));
        check("non-Premium : offerte refusée avec raison",
            ContinuePolicy.RefusalFor(ContinueMethod.PremiumFree,
                0, 0, 0, false, 0, false) == ContinueRefusal.NotPremium);
        check("étoiles insuffisantes : raison explicite, pub reste proposée",
            ContinuePolicy.RefusalFor(ContinueMethod.Stars,
                0, 0, 0, false, 10, true) ==
                ContinueRefusal.InsufficientStars &&
            ContinuePolicy.Evaluate(0, 0, 0, false, 10, true)
                .AdOptionAvailable);
        check("pub indisponible : raison explicite",
            ContinuePolicy.RefusalFor(ContinueMethod.RewardedAd,
                0, 0, 0, false, 0, false) ==
                ContinueRefusal.AdUnavailable);

        tracker.BeginRun();
        check("nouvelle course : compteurs remis à zéro",
            tracker.ContinuesUsed == 0 && tracker.AdContinuesUsed == 0);

        // Voie de reprise : voie capturée préférée, sinon plus proche sûre.
        check("reprise : voie capturée conservée si sûre",
            ContinueResume.PickResumeLane(-1, true, true, true) == -1 &&
            ContinueResume.PickResumeLane(1, true, true, true) == 1);
        check("reprise : voie bloquée -> centre, sinon côté libre",
            ContinueResume.PickResumeLane(-1, false, true, true) == 0 &&
            ContinueResume.PickResumeLane(1, true, false, false) == -1 &&
            ContinueResume.PickResumeLane(-1, false, false, true) == 1);

        RunSnapshot snap;
        snap.Valid = true;
        snap.TrackId = 2; snap.HeroId = 0; snap.Lane = 1;
        snap.Distance = 1234f; snap.ProgressionSpeed = 20f;
        snap.Score = 5000; snap.RunGifts = 12; snap.RunStars = 30;
        snap.RunNearMisses = 4; snap.ComboMultiplier = 3;
        snap.AbilityCharge = 0.6f; snap.ResurrectionCharges = 1;
        snap.GroundVehicleType = 12; snap.FlightVehicleType = 0;
        snap.VehicleCharges = 2; snap.ShieldAbilityRemaining = 0f;
        snap.SprintRemaining = 0f; snap.PowerUpRemaining = new float[19];
        check("reprise validée : même circuit/distance/score",
            ContinueResume.ValidateResume(snap, 2, 1234f, 5000));
        check("reprise refusée si circuit ou distance réinitialisés",
            !ContinueResume.ValidateResume(snap, 3, 1234f, 5000) &&
            !ContinueResume.ValidateResume(snap, 2, 0f, 0));
    }

    // ================= Catalogue =================

    private static void CatalogTests(Action<string, bool> check)
    {
        int vehicles = 0;
        var ids = new HashSet<string>();
        var frostTypes = new HashSet<int>();
        PowerEffect covered = PowerEffect.None;
        bool allWired = true;
        bool allFree = true;
        bool balanceOk = true;
        foreach (PowerCatalogEntry entry in PowerCatalog.All)
        {
            if (entry.IsVehicle) vehicles++;
            if (!ids.Add(entry.Id)) balanceOk = false;
            if (!frostTypes.Add(entry.FrostType)) balanceOk = false;
            covered |= entry.Effects;
            if (!entry.EffectWired) allWired = false;
            if (entry.SpawnWeight <= 0) allFree = false;
            if (string.IsNullOrEmpty(entry.NameFr) ||
                string.IsNullOrEmpty(entry.NameEn) ||
                string.IsNullOrEmpty(entry.DescFr) ||
                string.IsNullOrEmpty(entry.DescEn))
                balanceOk = false;
            // Durées croissantes mais plafonnées (+75 % max).
            float d0 = PowerCatalog.DurationAt(entry, 0);
            float d5 = PowerCatalog.DurationAt(entry, 5);
            if (entry.BaseDuration > 0 &&
                (d5 <= d0 || d5 > d0 * 1.751f))
                balanceOk = false;
            // Prix croissants, 0 au niveau max.
            int prevCost = 0;
            for (int lvl = 0; lvl < PowerCatalog.MaxLevel; lvl++)
            {
                int cost = PowerCatalog.CostToNext(entry, lvl);
                if (cost <= prevCost) balanceOk = false;
                prevCost = cost;
            }
            if (PowerCatalog.CostToNext(entry, 5) != 0) balanceOk = false;
            if (PowerCatalog.UsesAt(entry, 5) < PowerCatalog.UsesAt(entry, 0))
                balanceOk = false;
        }
        check("catalogue : 7 véhicules (trottinette/hoverboard/skate/moto/" +
                "volant/mini-avion/jetpack)", vehicles == 7);
        check("catalogue : " + PowerCatalog.Count +
                " entrées, ids et types uniques, textes FR/EN", balanceOk);
        check("catalogue : tous les effets branchés (rien de décoratif)",
            allWired);
        check("catalogue : tout est obtenable gratuitement en course",
            allFree);
        PowerEffect required =
            PowerEffect.Acceleration | PowerEffect.Turbo |
            PowerEffect.Shield | PowerEffect.Magnet |
            PowerEffect.DoubleJump | PowerEffect.Flight |
            PowerEffect.SlowTime | PowerEffect.Resurrection |
            PowerEffect.Protection | PowerEffect.Multiplier;
        check("catalogue : couverture pouvoirs du cahier des charges",
            (covered & required) == required);

        // Ids historiques boutique conservés (niveaux déjà achetés valides).
        PowerCatalogEntry legacy;
        check("ids historiques magnet/shield/boots/score_x2 conservés",
            PowerCatalog.TryGet("magnet", out legacy) &&
            PowerCatalog.TryGet("shield", out legacy) &&
            PowerCatalog.TryGet("boots", out legacy) &&
            PowerCatalog.TryGet("score_x2", out legacy));
        check("prix historique niveau 0->1 = 300 étoiles (x1)",
            PowerCatalog.CostToNext(PowerCatalog.Get("magnet"), 0) == 300 &&
            PowerCatalog.CostToNext(PowerCatalog.Get("magnet"), 4) == 2500);
        check("durée magnet 9 s -> 15,75 s au niveau 5 (+75 %)",
            Math.Abs(PowerCatalog.DurationAt(
                PowerCatalog.Get("magnet"), 0) - 9f) < 0.01f &&
            Math.Abs(PowerCatalog.DurationAt(
                PowerCatalog.Get("magnet"), 5) - 15.75f) < 0.01f);
        check("moto : 1 charge, 2 dès le niveau 3",
            PowerCatalog.UsesAt(PowerCatalog.Get("moto"), 0) == 1 &&
            PowerCatalog.UsesAt(PowerCatalog.Get("moto"), 2) == 1 &&
            PowerCatalog.UsesAt(PowerCatalog.Get("moto"), 3) == 2);
        check("résurrection : charges 1 / 2 (niv.3) / 3 (niv.5)",
            PowerCatalog.UsesAt(PowerCatalog.Get("resurrection"), 0) == 1 &&
            PowerCatalog.UsesAt(PowerCatalog.Get("resurrection"), 3) == 2 &&
            PowerCatalog.UsesAt(PowerCatalog.Get("resurrection"), 5) == 3);
        // Correspondance FrostType <-> FrostPowerUpType (valeurs figées).
        check("correspondance types Frost (scooter=10 ... turbo=18)",
            PowerCatalog.Get("scooter").FrostType == 10 &&
            PowerCatalog.Get("skate").FrostType == 11 &&
            PowerCatalog.Get("moto").FrostType == 12 &&
            PowerCatalog.Get("flying_vehicle").FrostType == 13 &&
            PowerCatalog.Get("jetpack").FrostType == 14 &&
            PowerCatalog.Get("double_jump").FrostType == 15 &&
            PowerCatalog.Get("slow_time").FrostType == 16 &&
            PowerCatalog.Get("resurrection").FrostType == 17 &&
            PowerCatalog.Get("turbo").FrostType == 18 &&
            PowerCatalog.Get("hoverboard").FrostType == 8 &&
            PowerCatalog.Get("mini_plane").FrostType == 9);
    }

    // ================= Préservation des règles =================

    private static void PreservationTests(Action<string, bool> check)
    {
        // Train de face : capture sauf protection véhicule/bouclier avec
        // voie d'éjection ; jamais traversé, jamais détruit.
        CollisionPlayerState bare = new CollisionPlayerState();
        bare.SafeLaneAvailable = true;
        check("train de face sans protection = capture",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, bare).Verdict ==
                CollisionVerdict.FatalCapture);
        CollisionPlayerState vehicle = bare;
        vehicle.Hoverboard = true; // protection véhicule (hoverboard/V4)
        CollisionDecision absorbed = CollisionLogic.Decide(
            ObstacleKind.ChristmasTrain, ContactKind.Front, vehicle);
        check("train de face + véhicule = absorbé + éjection (pas traversé)",
            absorbed.Verdict == CollisionVerdict.HoverAbsorbed &&
            absorbed.NeedsEject && absorbed.CountsAsError);
        CollisionPlayerState trapped = vehicle;
        trapped.SafeLaneAvailable = false;
        check("train de face + véhicule sans voie sûre = capture",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, trapped).Verdict ==
                CollisionVerdict.FatalCapture);
        CollisionPlayerState sprinting = bare;
        sprinting.Sprinting = true;
        sprinting.Invincible = true;
        check("sprint/invincibilité ne traversent jamais un train",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, sprinting).Verdict ==
                CollisionVerdict.FatalCapture);

        // Règle une erreur : 1re = Givre proche, 2e fenêtre = capture,
        // course propre complète = pardon.
        var chase = new ChaseRule();
        chase.BeginRun();
        bool firstCaptures = chase.RegisterError();
        check("1re erreur : Givre proche, pas de capture",
            !firstCaptures && chase.ErrorWindowActive &&
            chase.TargetGap < ChaseRule.SafeGap);
        bool secondCaptures = chase.RegisterError();
        check("2e erreur pendant la fenêtre = capture", secondCaptures);

        var chase2 = new ChaseRule();
        chase2.BeginRun();
        chase2.RegisterError();
        bool forgiven = false;
        for (float t = 0f; t < ChaseRule.RecoverySeconds + 0.1f; t += 0.1f)
            if (chase2.Tick(0.1f)) forgiven = true;
        check("course propre complète : erreur pardonnée, Givre distancé",
            forgiven && !chase2.ErrorWindowActive);
    }
}
