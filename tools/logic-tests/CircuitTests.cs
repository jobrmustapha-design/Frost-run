using System;
using PereNoelDash;

// Tests V2.0 circuits + météo : règle neige absolue, déblocage par
// progression, sélection persistée, toggles OWNER (délégués), occasionnel,
// récompenses fractionnaires, cycles de zones internes.
public static class CircuitTests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("== Circuits / météo V2.0 ==");

        // 11 circuits (9 progression + Paris/NY VIP), alignés sur l'enum.
        check("11 circuits au catalogue", GameCatalog.Tracks.Length == 11);
        bool aligned = true;
        for (int i = 0; i < 11; i++)
            if (GameCatalog.Tracks[i].Id != (TrackId)i) aligned = false;
        check("définitions alignées sur TrackId", aligned);
        check("ordre d'affichage = 11 circuits distincts",
            CircuitCatalog.DisplayOrder.Length == 11
            && CircuitCatalog.DisplayOrder[9] == TrackId.Paris
            && CircuitCatalog.DisplayOrder[10] == TrackId.NewYork);

        // RÈGLE ABSOLUE : neige uniquement glace + village en Auto.
        foreach (TrackId track in Enum.GetValues(typeof(TrackId)))
        {
            WeatherProfile weather = EnvironmentZones.GetTrackWeather(track);
            bool snowExpected = track == TrackId.IceKingdom
                || track == TrackId.ChristmasVillage;
            check("météo " + track + " neige=" + snowExpected,
                weather.HasSnow == snowExpected);
        }
        check("désert = sable", EnvironmentZones.GetTrackWeather(TrackId.GoldenDesert)
            .Precipitation == PrecipitationType.Sand);
        check("jungle = pluie", EnvironmentZones.GetTrackWeather(TrackId.Jungle)
            .Precipitation == PrecipitationType.Rain);
        check("ville = pluie", EnvironmentZones.GetTrackWeather(TrackId.NeonCity)
            .Precipitation == PrecipitationType.Rain);
        check("forêt = feuilles", EnvironmentZones.GetTrackWeather(TrackId.EnchantedForest)
            .Precipitation == PrecipitationType.Leaves);
        check("volcan = cendres", EnvironmentZones.GetTrackWeather(TrackId.VolcanoKingdom)
            .Precipitation == PrecipitationType.Ash);
        check("montagnes = brouillard", EnvironmentZones.GetTrackWeather(TrackId.FantasyMountains)
            .Precipitation == PrecipitationType.Mist);
        check("île = pluie (averses)", EnvironmentZones.GetTrackWeather(TrackId.TropicalIsland)
            .Precipitation == PrecipitationType.Rain);
        check("Paris = pétales dorés, jamais de neige",
            EnvironmentZones.GetTrackWeather(TrackId.Paris).Precipitation
                == PrecipitationType.Pollen
            && !CircuitCatalog.SnowAllowed(TrackId.Paris));
        check("New York = jour dégagé, jamais de neige",
            EnvironmentZones.GetTrackWeather(TrackId.NewYork).Precipitation
                == PrecipitationType.None
            && !CircuitCatalog.SnowAllowed(TrackId.NewYork));

        // Occasionnel : village et île ont des périodes sans précipitation.
        bool villageDry = false, villageSnowy = false;
        bool islandDry = false, islandRainy = false;
        for (float d = 0f; d < 1200f; d += 10f)
        {
            float village = EnvironmentZones.GetTrackWeatherAt(
                TrackId.ChristmasVillage, d).Intensity;
            if (village < 0.05f) villageDry = true;
            if (village > 0.3f) villageSnowy = true;
            float island = EnvironmentZones.GetTrackWeatherAt(
                TrackId.TropicalIsland, d).Intensity;
            if (island < 0.05f) islandDry = true;
            if (island > 0.3f) islandRainy = true;
        }
        check("village : neige occasionnelle (périodes sèches et neigeuses)",
            villageDry && villageSnowy);
        check("île : averses occasionnelles (périodes sèches et pluvieuses)",
            islandDry && islandRainy);
        check("glace : neige permanente à toute distance",
            EnvironmentZones.GetTrackWeatherAt(TrackId.IceKingdom, 1234f).Intensity > 0.9f);

        // Toggles OWNER via délégués.
        CircuitCatalog.OwnerWeatherEnabled = track => track != TrackId.Jungle;
        check("OWNER météo désactivée jungle = aucune précipitation",
            EnvironmentZones.GetTrackWeather(TrackId.Jungle).Precipitation
                == PrecipitationType.None);
        CircuitCatalog.OwnerWeatherEnabled = null;
        CircuitCatalog.OwnerWeatherMode = track => track == TrackId.GoldenDesert ? 1 : 0;
        check("OWNER mode Clear désert = dégagé",
            EnvironmentZones.GetTrackWeather(TrackId.GoldenDesert).Precipitation
                == PrecipitationType.None);
        CircuitCatalog.OwnerWeatherMode = null;

        // Déblocage par progression (étoiles OU distance).
        CircuitDefinition forest = CircuitCatalog.Get(TrackId.EnchantedForest);
        check("forêt verrouillée à 0", !CircuitCatalog.IsUnlockedByProgression(forest, 0, 0f));
        check("forêt débloquée par étoiles",
            CircuitCatalog.IsUnlockedByProgression(forest, forest.UnlockTotalStars, 0f));
        check("forêt débloquée par distance",
            CircuitCatalog.IsUnlockedByProgression(forest, 0, forest.UnlockBestDistance));
        check("glace et village gratuits",
            CircuitCatalog.Get(TrackId.IceKingdom).IsFree
            && CircuitCatalog.Get(TrackId.ChristmasVillage).IsFree);

        // Sélection persistée + repli si verrouillé.
        SaveManager.ResetAll();
        check("circuit par défaut = glace",
            CircuitCatalog.SelectedTrack == TrackId.IceKingdom);
        check("sélection village libre", CircuitCatalog.TrySelect(TrackId.ChristmasVillage));
        SaveManager.Load();
        check("sélection persistée après rechargement",
            CircuitCatalog.SelectedTrack == TrackId.ChristmasVillage);
        check("sélection volcan verrouillé refusée",
            !CircuitCatalog.TrySelect(TrackId.VolcanoKingdom));
        check("repli glace si sélection devenue inaccessible", RepliSelection());

        // Mode TEST OWNER : tout débloqué.
        CircuitCatalog.OwnerTestMode = () => true;
        bool allUnlocked = true;
        foreach (TrackId track in Enum.GetValues(typeof(TrackId)))
            if (!CircuitCatalog.IsUnlocked(track)) allUnlocked = false;
        check("mode TEST : 11 circuits débloqués", allUnlocked);
        CircuitCatalog.OwnerTestMode = null;

        // Circuit désactivé OWNER.
        CircuitCatalog.OwnerTrackEnabled = track => track != TrackId.IceKingdom;
        check("circuit désactivé OWNER inaccessible",
            !CircuitCatalog.IsUnlocked(TrackId.IceKingdom));
        CircuitCatalog.OwnerTrackEnabled = null;

        // Record par circuit + déblocage figé.
        SaveManager.ResetAll();
        CircuitCatalog.RecordDistance(TrackId.IceKingdom, 600f);
        check("record circuit enregistré",
            CircuitCatalog.BestDistanceOn(TrackId.IceKingdom) >= 600f);
        SaveManager.Data.BestDistance = 600f;
        CircuitCatalog.RefreshUnlocks();
        check("déblocage figé dans la sauvegarde",
            SaveManager.Data.UnlockedCircuits.Contains((int)TrackId.EnchantedForest));

        // Récompenses fractionnaires sans perte (x1,6 volcan : 5 collectes -> 8).
        CircuitCatalog.ResetRewardCarry();
        int total = 0;
        for (int i = 0; i < 5; i++) total += CircuitCatalog.RollReward(1, TrackId.VolcanoKingdom);
        check("récompenses x1,6 : 5 collectes = 8", total == 8);
        CircuitCatalog.ResetRewardCarry();
        total = 0;
        for (int i = 0; i < 10; i++) total += CircuitCatalog.RollReward(1, TrackId.ChristmasVillage);
        check("récompenses x0,9 : 10 collectes = 9", total == 9);

        // Difficulté croissante avec le niveau du circuit.
        check("difficulté volcan > village",
            CircuitCatalog.EffectiveDifficultyMultiplier(TrackId.VolcanoKingdom)
            > CircuitCatalog.EffectiveDifficultyMultiplier(TrackId.ChristmasVillage));

        // Zones internes : cycles glace/village sans zones étrangères.
        bool iceZonesClean = true, villageZonesClean = true;
        for (float d = 0f; d < 2000f; d += 37f)
        {
            EnvironmentZone iceZone = EnvironmentZones.GetZoneForDistance(d, TrackId.IceKingdom);
            if (iceZone == EnvironmentZone.Village
                || iceZone == EnvironmentZone.NeonDistrict
                || iceZone == EnvironmentZone.JungleRuins
                || iceZone == EnvironmentZone.CandyDesert)
                iceZonesClean = false;
            EnvironmentZone villageZone = EnvironmentZones.GetZoneForDistance(
                d, TrackId.ChristmasVillage);
            if (villageZone != EnvironmentZone.Village
                && villageZone != EnvironmentZone.Station
                && villageZone != EnvironmentZone.PineForest)
                villageZonesClean = false;
        }
        check("cycle glace sans village/néon/jungle/désert", iceZonesClean);
        check("cycle village = village/gare/forêt", villageZonesClean);
        check("météo zone tunnel atténuée",
            EnvironmentZones.GetZoneWeather(TrackId.IceKingdom, EnvironmentZone.IceTunnel)
                .Intensity < 0.5f);

        // ---- Circuits VIP Paris/NY : Club/Lifetime uniquement ----
        SaveManager.ResetAll();
        PremiumAccess.Bind(null);
        check("Paris/NY sont VIP", CircuitCatalog.IsVip(TrackId.Paris)
            && CircuitCatalog.IsVip(TrackId.NewYork)
            && !CircuitCatalog.IsVip(TrackId.VolcanoKingdom));
        check("VIP verrouillés sans abonnement",
            !CircuitCatalog.IsUnlocked(TrackId.Paris)
            && !CircuitCatalog.IsUnlocked(TrackId.NewYork));
        check("VIP jamais déblocables par progression",
            !CircuitCatalog.IsUnlockedByProgression(
                CircuitCatalog.Get(TrackId.Paris), 999999, 999999f)
            && !CircuitCatalog.IsUnlockedByProgression(
                CircuitCatalog.Get(TrackId.NewYork), 999999, 999999f));
        check("sélection VIP refusée sans abonnement",
            !CircuitCatalog.TrySelect(TrackId.Paris));
        // Un 9/10 figé en sauvegarde (outil QA) n'ouvre pas un VIP.
        SaveManager.Data.UnlockedCircuits.Add((int)TrackId.Paris);
        check("VIP non ouvert par la sauvegarde figée",
            !CircuitCatalog.IsUnlocked(TrackId.Paris));
        SaveManager.Data.UnlockedCircuits.Remove((int)TrackId.Paris);
        // Season Pass : ouvre la progression, PAS les VIP.
        DateTime vipClock = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var passSvc = new LocalSimulatedSubscriptionService(null, () => vipClock);
        PremiumAccess.Bind(passSvc);
        passSvc.Subscribe(SubscriptionPlanId.SeasonPass, withTrial: false);
        check("Pass : circuits progression ouverts, VIP toujours verrouillés",
            CircuitCatalog.IsUnlocked(TrackId.VolcanoKingdom)
            && !CircuitCatalog.IsUnlocked(TrackId.Paris)
            && !CircuitCatalog.IsUnlocked(TrackId.NewYork));
        // Club mensuel : VIP ouverts, sélection + record persistés.
        var clubSvc = new LocalSimulatedSubscriptionService(null, () => vipClock);
        PremiumAccess.Bind(clubSvc);
        clubSvc.Subscribe(SubscriptionPlanId.PremiumMonthly, withTrial: false);
        check("Club : Paris/NY débloqués", CircuitCatalog.IsUnlocked(TrackId.Paris)
            && CircuitCatalog.IsUnlocked(TrackId.NewYork));
        check("Club : sélection Paris persistée",
            CircuitCatalog.TrySelect(TrackId.Paris)
            && CircuitCatalog.SelectedTrack == TrackId.Paris);
        CircuitCatalog.RecordDistance(TrackId.Paris, 1500f);
        check("record Paris enregistré (tableau 11)",
            CircuitCatalog.BestDistanceOn(TrackId.Paris) >= 1500f);
        CircuitCatalog.RefreshUnlocks();
        check("VIP jamais figé par RefreshUnlocks",
            !SaveManager.Data.UnlockedCircuits.Contains((int)TrackId.Paris)
            && !SaveManager.Data.UnlockedCircuits.Contains((int)TrackId.NewYork));
        // Expiration Club (service sans droit) : reverrouillage + repli.
        PremiumAccess.Bind(new LocalSimulatedSubscriptionService(null, () => vipClock));
        check("Club expiré : VIP reverrouillés, sélection en repli glace",
            !CircuitCatalog.IsUnlocked(TrackId.Paris)
            && CircuitCatalog.SelectedTrack == TrackId.IceKingdom);
        // Lifetime : définitif.
        var lifeSvc = new LocalSimulatedSubscriptionService(null, () => vipClock);
        PremiumAccess.Bind(lifeSvc);
        lifeSvc.Subscribe(SubscriptionPlanId.PremiumLifetime, withTrial: false);
        check("Lifetime : Paris/NY débloqués définitivement",
            CircuitCatalog.IsUnlocked(TrackId.Paris)
            && CircuitCatalog.IsUnlocked(TrackId.NewYork)
            && CircuitCatalog.TrySelect(TrackId.NewYork));
        PremiumAccess.Bind(null);
        SaveManager.ResetAll();

        SaveManager.ResetAll();
    }

    private static bool RepliSelection()
    {
        SaveManager.Data.SelectedCircuit = (int)TrackId.VolcanoKingdom;
        SaveManager.Save();
        bool fallback = CircuitCatalog.SelectedTrack == TrackId.IceKingdom;
        SaveManager.Data.SelectedCircuit = (int)TrackId.ChristmasVillage;
        SaveManager.Save();
        return fallback;
    }
}
