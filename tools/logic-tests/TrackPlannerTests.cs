// Simulation de génération FROST RUN (TrackPlanner pur, sans Unity) :
// grand échantillon multi-seeds, validateur INDÉPENDANT du planificateur
// (recalcule exigences + voies atteignables depuis les obstacles émis),
// densité (route jamais vide), chevauchements, trains simultanés, variété.
using System;
using System.Collections.Generic;
using PereNoelDash;

public static class TrackPlannerTests
{
    private static float SpeedAt(float distance)
    {
        float t = 1f - (float)Math.Exp(-Math.Max(0f, distance) / 900f);
        return 11f + (25f - 11f) * t;
    }

    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("== Génération de piste FROST RUN (simulation) ==");
        int seeds = 32; // 32 x 60 km = 1 920 km simulés, >100 000 rangées (validation 3.0.0)
        float targetDistance = 60000f; // 60 km par seed
        long totalBeats = 0;
        long impossibleBeats = 0;
        long emptyBeats = 0;
        long overlapViolations = 0;
        long tripleTrainViolations = 0;
        double maxSpacing = 0;
        double obstaclesAfter500 = 0;
        double distanceAfter500 = 0;
        var kindCounts = new Dictionary<ObstacleKind, long>();
        // Passe premium 1.2.0 : compteurs + descripteurs consommés comme
        // le directeur d'événements (PowerUpManager) le fait en jeu.
        long incoming = 0, golden = 0, lateral = 0, mobile = 0;
        long sequences = 0, narrow = 0, bonuses = 0;
        var motionCounts = new Dictionary<ObstacleMotion, long>();
        var bonusCounts = new Dictionary<PlannedBonusKind, long>();
        long badDescriptors = 0;

        for (int seed = 1; seed <= seeds; seed++)
        {
            var planner = new TrackPlanner(seed * 7919);
            var buffer = new List<PlannedObstacle>(6);
            // Intervalles longs actifs (lane, front, back) pour le validateur.
            var longIntervals = new List<PlannedObstacle>();
            // Tous les intervalles récents par voie (chevauchements).
            var recent = new List<PlannedObstacle>();
            int[] prevReachable = { 0, 0, 0 }; // LaneRequirement.Free
            float prevBeatDistance = 0f;

            while (planner.NextBeatDistance < targetDistance)
            {
                float beatDistance = planner.NextBeatDistance;
                PlannedBeat beat = planner.GenerateNext(SpeedAt(beatDistance), buffer);
                totalBeats++;
                foreach (MotionDescriptor d in planner.PendingMotions)
                {
                    long mc; motionCounts.TryGetValue(d.Motion, out mc);
                    motionCounts[d.Motion] = mc + 1;
                    if (d.Lane < -1 || d.Lane > 1 || d.BeatDistance < beatDistance - 0.01f)
                        badDescriptors++;
                    if (d.Motion == ObstacleMotion.IncomingTrain &&
                        (d.Ratio <= 1f || d.Ratio > 1.45f || d.Speed <= 0f))
                        badDescriptors++;
                }
                planner.PendingMotions.Clear();
                foreach (BonusDescriptor b in planner.PendingBonuses)
                {
                    long bc; bonusCounts.TryGetValue(b.Kind, out bc);
                    bonusCounts[b.Kind] = bc + 1;
                    if (b.Lane < -1 || b.Lane > 1) badDescriptors++;
                }
                planner.PendingBonuses.Clear();
                if (beat.SpacingAfter > maxSpacing) maxSpacing = beat.SpacingAfter;

                // Nettoyer les intervalles terminés.
                longIntervals.RemoveAll(o => o.BackDistance <= beatDistance + 0.5f);
                recent.RemoveAll(o => o.BackDistance < beatDistance - 40f);

                // Exigences recalculées : trains/wagons couvrant la rangée
                // + obstacles courts émis à cette rangée (hors toit/rampe).
                int[] requirements = { 0, 0, 0 };
                int longLanes = 0;
                var covered = new bool[3];
                foreach (PlannedObstacle o in longIntervals)
                {
                    if (o.FrontDistance <= beatDistance + 0.5f && o.BackDistance > beatDistance + 0.5f)
                        covered[o.Lane + 1] = true;
                }
                foreach (PlannedObstacle o in buffer)
                {
                    long c;
                    kindCounts.TryGetValue(o.Kind, out c);
                    kindCounts[o.Kind] = c + 1;
                    if (o.IsLong)
                    {
                        longIntervals.Add(o);
                        covered[o.Lane + 1] = true;
                    }
                    if (!o.OnRoof && o.Kind != ObstacleKind.TrainRamp)
                    {
                        int req = (int)TrackPlanner.RequirementOf(o.Kind);
                        if (req > requirements[o.Lane + 1]) requirements[o.Lane + 1] = req;
                    }
                    // Chevauchement même voie (hors toit et rampe/train adjacents).
                    if (!o.OnRoof && o.Kind != ObstacleKind.TrainRamp)
                    {
                        foreach (PlannedObstacle other in recent)
                        {
                            if (other.Lane != o.Lane || other.OnRoof ||
                                other.Kind == ObstacleKind.TrainRamp) continue;
                            if (o.FrontDistance < other.BackDistance - 0.05f &&
                                other.FrontDistance < o.BackDistance - 0.05f)
                                overlapViolations++;
                        }
                        recent.Add(o);
                    }
                }
                for (int i = 0; i < 3; i++)
                {
                    if (covered[i])
                    {
                        requirements[i] = (int)LaneRequirement.Blocked;
                        longLanes++;
                    }
                }
                if (longLanes > 2) tripleTrainViolations++;

                // Rangée vide = aucun obstacle émis ET aucun train présent.
                if (buffer.Count == 0 && longLanes == 0) emptyBeats++;

                // Propagation indépendante des voies atteignables.
                float dt = (beatDistance - prevBeatDistance) / SpeedAt(beatDistance);
                int[] reachable = { -1, -1, -1 };
                bool any = false;
                for (int laneIdx = 0; laneIdx < 3; laneIdx++)
                {
                    if (requirements[laneIdx] == (int)LaneRequirement.Blocked) continue;
                    for (int prevIdx = 0; prevIdx < 3; prevIdx++)
                    {
                        if (prevReachable[prevIdx] < 0) continue;
                        if (TrackPlanner.TransitionFeasible(prevReachable[prevIdx],
                                requirements[laneIdx], Math.Abs(laneIdx - prevIdx), dt))
                        {
                            reachable[laneIdx] = requirements[laneIdx];
                            any = true;
                            break;
                        }
                    }
                }
                if (!any) impossibleBeats++;
                prevReachable = reachable;
                prevBeatDistance = beatDistance;

                if (beatDistance > 500f)
                {
                    obstaclesAfter500 += buffer.Count;
                    distanceAfter500 += beat.SpacingAfter;
                }
            }
            incoming += planner.IncomingTrainCount;
            golden += planner.GoldenTrainCount;
            lateral += planner.LateralSlideCount;
            mobile += planner.MobileObstacleCount;
            sequences += planner.SequenceCount;
            narrow += planner.NarrowPassageCount;
            bonuses += planner.BonusCount;
        }

        double densityPer100m = obstaclesAfter500 / Math.Max(1.0, distanceAfter500) * 100.0;
        Console.WriteLine("  beats=" + totalBeats + " impossibles=" + impossibleBeats +
            " vides=" + emptyBeats + " chevauchements=" + overlapViolations +
            " tripleTrain=" + tripleTrainViolations +
            " espacementMax=" + maxSpacing.ToString("0.0") + "m" +
            " densité=" + densityPer100m.ToString("0.0") + " obstacles/100m");
        foreach (KeyValuePair<ObstacleKind, long> kv in kindCounts)
            Console.WriteLine("    " + kv.Key + " : " + kv.Value);

        check("aucune rangée impossible (" + totalBeats + " rangées, " + seeds + " seeds)",
            impossibleBeats == 0);
        check("route jamais vide (0 rangée sans obstacle ni train)", emptyBeats == 0);
        check("aucun chevauchement d'obstacles même voie", overlapViolations == 0);
        check("jamais 3 voies bloquées par des trains", tripleTrainViolations == 0);
        check("espacement max <= 17 m (pas de trou)", maxSpacing <= 17.0);
        check("densité >= 14 obstacles/100 m après 500 m", densityPer100m >= 14.0);
        check("trains de Noël présents", CountOf(kindCounts, ObstacleKind.ChristmasTrain) > 100);
        check("wagons présents", CountOf(kindCounts, ObstacleKind.Wagon) > 100);
        check("boules roulantes présentes", CountOf(kindCounts, ObstacleKind.GiantSnowball) > 50);
        check("variété SAUTE (barrière/caisses/sapin/glace)",
            CountOf(kindCounts, ObstacleKind.JumpBarrier) > 100 &&
            CountOf(kindCounts, ObstacleKind.GiftCrates) > 100 &&
            CountOf(kindCounts, ObstacleKind.FallenPine) > 100 &&
            CountOf(kindCounts, ObstacleKind.IceBlocks) > 100);
        check("arches GLISSE + bonhommes ESQUIVE présents",
            CountOf(kindCounts, ObstacleKind.SlideArch) > 100 &&
            CountOf(kindCounts, ObstacleKind.Snowman) > 100);
        check("rampes de toit présentes", CountOf(kindCounts, ObstacleKind.TrainRamp) > 50);

        // ---- Passe premium 1.2.0 ----
        Console.WriteLine("  premium: trainsArrivants=" + incoming + " dorés=" + golden +
            " glissementsLatéraux=" + lateral + " mobiles=" + mobile +
            " séquences=" + sequences + " passagesÉtroits=" + narrow +
            " bonus=" + bonuses + " descripteursInvalides=" + badDescriptors);
        foreach (KeyValuePair<ObstacleMotion, long> kv in motionCounts)
            Console.WriteLine("    mouvement " + kv.Key + " : " + kv.Value);
        foreach (KeyValuePair<PlannedBonusKind, long> kv in bonusCounts)
            Console.WriteLine("    bonus " + kv.Key + " : " + kv.Value);
        check("trains arrivants présents (>100)", incoming > 100);
        check("trains dorés présents (>10)", golden > 10);
        check("obstacles mobiles télégraphiés présents (>100)", mobile > 100);
        check("séquences sauts/glissades présentes (>20)", sequences > 20);
        check("passages étroits présents (>20)", narrow > 20);
        check("bonus rares/anneaux présents (>50)", bonuses > 50);
        check("descripteurs premium valides (voie/ratio/vitesse)", badDescriptors == 0);

        // Demande explicite de train doré (événement GoldenTrain) :
        // honorée en distance bornée, de façon déterministe.
        var goldenPlanner = new TrackPlanner(424242);
        var goldenBuffer = new List<PlannedObstacle>(6);
        while (goldenPlanner.NextBeatDistance < 600f)
        {
            goldenPlanner.GenerateNext(SpeedAt(goldenPlanner.NextBeatDistance), goldenBuffer);
            goldenPlanner.PendingMotions.Clear();
            goldenPlanner.PendingBonuses.Clear();
        }
        goldenPlanner.RequestGoldenTrain();
        float requestAt = goldenPlanner.NextBeatDistance;
        int goldenBefore = goldenPlanner.GoldenTrainCount;
        while (goldenPlanner.NextBeatDistance < requestAt + 4000f &&
               goldenPlanner.GoldenTrainCount == goldenBefore)
        {
            goldenPlanner.GenerateNext(SpeedAt(goldenPlanner.NextBeatDistance), goldenBuffer);
            goldenPlanner.PendingMotions.Clear();
            goldenPlanner.PendingBonuses.Clear();
        }
        check("train doré demandé honoré sous 4 km",
            goldenPlanner.GoldenTrainCount > goldenBefore);
    }

    private static long CountOf(Dictionary<ObstacleKind, long> counts, ObstacleKind kind)
    {
        long value;
        return counts.TryGetValue(kind, out value) ? value : 0;
    }
}
