// Tests ELARUSH VIP (agent 6 QA) : héros MYTHIQUES Elaphe/Arsalan
// (abonnement uniquement, prix catalogue top, jamais achetables en
// monnaie de jeu) + circuits VIP Paris / New York (verrouillage
// abonnement, reverrouillage à l'expiration, aucune neige).
//
// Circuits VIP : découverte DÉFENSIVE par réflexion sur TrackId
// (nom contenant "Paris" / "NewYork"/"New_York"/"Manhattan"), car
// l'agent circuits branche Paris/New York en parallèle et le nom
// exact de l'enum n'est pas encore figé au moment de l'écriture.
// Si les deux circuits sont absents, le test ÉCHOUE explicitement
// ("circuits VIP présents") au lieu de passer en silence : c'est la
// porte QA de livraison, pas un skip. Dès qu'ils existent, tous les
// contrôles comportementaux ci-dessous s'appliquent tels quels.
//
// Règle produit (agent circuits, CircuitCatalog.IsVip/HasVipAccess) :
// VIP = Club mensuel ou Lifetime actif UNIQUEMENT. Le Season Pass
// seul ne suffit pas (comme tenues/sans-pub), alors que les héros
// MYTHIQUES sont ouverts aux 3 formules. Ni la progression
// (étoiles/distance), ni une clé de sauvegarde forgée ne doivent
// ouvrir Paris/New York ; l'expiration du Club les reverrouille,
// Lifetime les garde définitivement.
using System;
using System.Collections.Generic;
using PereNoelDash;

public static class VipHeroesTests
{
    private static DateTime _now;

    private static LocalSimulatedSubscriptionService BindFresh()
    {
        _now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var svc = new LocalSimulatedSubscriptionService(
            new SubscriptionState(), () => _now);
        PremiumAccess.Bind(svc);
        return svc;
    }

    private static ShopCard HeroCard(EconomyManager eco, string id)
    {
        foreach (ShopCard card in eco.BuildShopCards())
            if (card.Id == id) return card;
        return null;
    }

    private static TrackId? FindTrack(params string[] needles)
    {
        foreach (TrackId track in Enum.GetValues(typeof(TrackId)))
        {
            string name = track.ToString();
            foreach (string needle in needles)
                if (name.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    return track;
        }
        return null;
    }

    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("-- ELARUSH VIP : héros mythiques + circuits Paris/New York --");
        var eco = EconomyManager.Instance;
        CharacterDefinition elaphe = CharacterCatalog.Get(CharacterId.Elaphe);
        CharacterDefinition arsalan = CharacterCatalog.Get(CharacterId.Arsalan);
        CharacterDefinition santa = CharacterCatalog.Get(CharacterId.Santa);

        // ---------- Catalogue : identité, ordre, rareté ----------
        check("VIP 7 héros au catalogue", CharacterCatalog.Count == 7
            && CharacterCatalog.All.Length == 7);
        check("VIP vedettes sélection : Elaphe puis Arsalan",
            CharacterCatalog.DisplayOrder[0] == CharacterId.Elaphe
            && CharacterCatalog.DisplayOrder[1] == CharacterId.Arsalan);
        check("VIP Elaphe/Arsalan rareté MYTHIQUE",
            elaphe.Rarity == HeroRarity.Mythic
            && arsalan.Rarity == HeroRarity.Mythic
            && elaphe.RarityFr.Contains("MYTHIQUE")
            && arsalan.RarityEn.Contains("MYTHIC"));
        bool onlyMythicsNeedSub = true;
        foreach (CharacterId id in CharacterCatalog.DisplayOrder)
        {
            bool expected = id == CharacterId.Elaphe || id == CharacterId.Arsalan;
            if (CharacterCatalog.RequiresSubscription(id) != expected)
                onlyMythicsNeedSub = false;
        }
        check("VIP seuls Elaphe/Arsalan exigent un abonnement", onlyMythicsNeedSub);
        check("VIP mythiques jamais gratuits",
            !elaphe.IsFree && !arsalan.IsFree);
        check("VIP ids texte stables elaphe/arsalan",
            CharacterCatalog.IdString(CharacterId.Elaphe) == "elaphe"
            && CharacterCatalog.IdString(CharacterId.Arsalan) == "arsalan");

        // ---------- Prix top : devant Santa et tout le catalogue ----------
        check("VIP prix Elaphe top catalogue (12500 étoiles / 3125 cadeaux)",
            elaphe.UnlockCostStars == 12500 && elaphe.UnlockCostGifts == 3125);
        check("VIP prix Arsalan 2e du catalogue (10000 / 2500)",
            arsalan.UnlockCostStars == 10000 && arsalan.UnlockCostGifts == 2500);
        bool pricesTop = elaphe.UnlockCostStars > arsalan.UnlockCostStars
            && arsalan.UnlockCostStars > santa.UnlockCostStars
            && elaphe.UnlockCostGifts > arsalan.UnlockCostGifts
            && arsalan.UnlockCostGifts > santa.UnlockCostGifts;
        foreach (CharacterId id in CharacterCatalog.DisplayOrder)
        {
            if (id == CharacterId.Elaphe || id == CharacterId.Arsalan) continue;
            CharacterDefinition def = CharacterCatalog.Get(id);
            if (def.UnlockCostStars >= arsalan.UnlockCostStars
                || def.UnlockCostGifts >= arsalan.UnlockCostGifts)
                pricesTop = false;
        }
        check("VIP prix mythiques strictement au-dessus de tous les autres héros",
            pricesTop);
        // Une surcharge OWNER ne doit ni baisser le prix mythique ni le
        // rendre achetable (valeur catalogue fixe, voir UnlockCost).
        CharacterCatalog.OwnerUnlockPriceOverride =
            (id, currency) => 1;
        check("VIP surcharge OWNER sans effet sur les prix mythiques",
            elaphe.UnlockCost(UnlockCurrency.Stars) == 12500
            && arsalan.UnlockCost(UnlockCurrency.Gifts) == 2500);
        CharacterCatalog.OwnerUnlockPriceOverride = null;

        // ---------- Pouvoirs / stats au niveau top ----------
        check("VIP Elaphe dash + aimant simultané (modificateurs)",
            elaphe.Power == CharacterPower.StarDash
            && elaphe.Modifiers.SprintInvincible
            && elaphe.Modifiers.MagnetRadius > 0f
            && elaphe.Modifiers.MagnetDuration > 0f);
        check("VIP Arsalan bouclier 2 charges + double saut",
            arsalan.Power == CharacterPower.CometShield
            && arsalan.Modifiers.ShieldCharges == 2
            && arsalan.Modifiers.ExtraJumps >= 1);
        bool statsTop = true;
        foreach (CharacterId id in CharacterCatalog.DisplayOrder)
        {
            if (id == CharacterId.Elaphe) continue;
            CharacterDefinition def = CharacterCatalog.Get(id);
            if (def.SpeedStat > elaphe.SpeedStat
                || def.PowerStat > elaphe.PowerStat)
                statsTop = false;
        }
        check("VIP Elaphe vitesse/pouvoir au sommet des jauges", statsTop);

        // ---------- Droits : aucun abonnement = verrouillé ----------
        SaveManager.ResetAll();
        PremiumAccess.Bind(null);
        check("VIP sans service : aucun droit mythique",
            !PremiumAccess.HasMythicHeroes
            && !PremiumAccess.Entitlements.AllTracksUnlocked);
        var svc = BindFresh();
        check("VIP sans abonnement : mythiques verrouillés",
            !PremiumAccess.HasMythicHeroes && !PremiumAccess.IsPremium);

        // Clés de sauvegarde forgées : jamais un droit mythique.
        SaveManager.Data.OwnedSkins.Add("frost:unlock:" + (int)CharacterId.Elaphe);
        SaveManager.Data.OwnedSkins.Add("frost:unlock:" + (int)CharacterId.Arsalan);
        eco.AddStars(100000, immediate: true);
        eco.AddGifts(100000, immediate: true);
        ShopCard elapheCard = HeroCard(eco, "hero_elaphe");
        ShopCard arsalanCard = HeroCard(eco, "hero_arsalan");
        check("VIP cartes boutique mythiques présentes",
            elapheCard != null && arsalanCard != null);
        check("VIP sans abonnement : cartes verrouillées, non abordables, raison abonnement",
            elapheCard != null && arsalanCard != null
            && elapheCard.Status == ShopCardStatus.Locked
            && arsalanCard.Status == ShopCardStatus.Locked
            && !elapheCard.Affordable && !arsalanCard.Affordable
            && elapheCard.LockReasonFr != null
            && elapheCard.LockReasonFr.Contains("abonnement")
            && arsalanCard.LockReasonEn != null
            && arsalanCard.LockReasonEn.Contains("subscription"));
        check("VIP prix boutique = prix catalogue top",
            elapheCard != null && arsalanCard != null
            && elapheCard.PriceStars == 12500 && elapheCard.PriceGifts == 3125
            && arsalanCard.PriceStars == 10000 && arsalanCard.PriceGifts == 2500);

        // Tenues mythiques : prix top, achat refusé sans droit, aucun débit.
        check("VIP tenues mythiques prix top (800/2000 > Santa 600/1500 > standard)",
            EconomyManager.GetSkinPrice("elaphe", 1) == 800
            && EconomyManager.GetSkinPrice("arsalan", 2) == 2000
            && EconomyManager.GetSkinPrice("elaphe", 2)
                > EconomyManager.GetSkinPrice("santa", 2)
            && EconomyManager.GetSkinPrice("santa", 2)
                > EconomyManager.GetSkinPrice("niko", 2));
        int starsBefore = eco.Stars;
        check("VIP tenue mythique refusée sans abonnement, aucun débit",
            !eco.TryBuySkin(CharacterId.Elaphe, 1)
            && !eco.TryBuySkin(CharacterId.Arsalan, 2)
            && eco.Stars == starsBefore);

        // ---------- Club : débloque, expiration reverrouille ----------
        svc.Subscribe(SubscriptionPlanId.PremiumMonthly, withTrial: false);
        check("VIP Frost Club actif : mythiques + circuits + tenues débloqués",
            PremiumAccess.HasMythicHeroes
            && PremiumAccess.Entitlements.AllTracksUnlocked
            && PremiumAccess.Entitlements.AllSkinsUnlocked
            && PremiumAccess.IsClub);
        elapheCard = HeroCard(eco, "hero_elaphe");
        check("VIP Club actif : carte Elaphe possédée",
            elapheCard != null && elapheCard.Status == ShopCardStatus.Owned);
        check("VIP Club actif : tenue mythique incluse sans débit",
            eco.IsSkinOwned(CharacterId.Elaphe, 2)
            && !eco.TryBuySkin(CharacterId.Elaphe, 2)
            && eco.Stars == starsBefore);
        svc.Cancel();
        check("VIP Club annulé : droits jusqu'à fin de période",
            PremiumAccess.HasMythicHeroes);
        _now = _now.AddDays(31);
        svc.Refresh();
        check("VIP Club expiré : mythiques reverrouillés immédiatement",
            !PremiumAccess.HasMythicHeroes && !PremiumAccess.IsPremium);
        elapheCard = HeroCard(eco, "hero_elaphe");
        check("VIP Club expiré : carte Elaphe reverrouillée malgré clé forgée",
            elapheCard != null && elapheCard.Status == ShopCardStatus.Locked);

        // ---------- Season Pass : mythiques NON (Club/Lifetime seuls) ----------
        svc = BindFresh();
        svc.Subscribe(SubscriptionPlanId.SeasonPass, withTrial: false);
        check("VIP Season Pass actif : classiques + circuits, mythiques verrouillés",
            !PremiumAccess.HasMythicHeroes
            && PremiumAccess.Entitlements.AllTracksUnlocked
            && !PremiumAccess.Entitlements.AllSkinsUnlocked
            && PremiumAccess.IsPass);
        starsBefore = eco.Stars;
        check("VIP Pass actif : tenue mythique refusée, aucun débit",
            !eco.TryBuySkin(CharacterId.Elaphe, 1)
            && eco.Stars == starsBefore
            && HeroCard(eco, "hero_elaphe").Status == ShopCardStatus.Locked);
        _now = _now.AddDays(31);
        svc.Refresh();
        check("VIP Pass expiré (30 j) : toujours aucun droit mythique",
            !PremiumAccess.HasMythicHeroes && !PremiumAccess.IsPremium);

        // ---------- Lifetime : définitif, jamais expiré ----------
        svc = BindFresh();
        svc.Subscribe(SubscriptionPlanId.PremiumLifetime, withTrial: false);
        check("VIP Lifetime actif : mythiques débloqués définitivement",
            PremiumAccess.HasMythicHeroes && PremiumAccess.IsLifetime);
        check("VIP Lifetime : expiration refusée",
            !svc.SimulateExpiration().Ok && PremiumAccess.HasMythicHeroes);
        _now = _now.AddYears(10);
        svc.Refresh();
        check("VIP Lifetime : droits intacts après 10 ans simulés",
            PremiumAccess.HasMythicHeroes
            && PremiumAccess.Entitlements.AllTracksUnlocked);
        svc.SimulateRefund();
        check("VIP remboursement : droits retirés immédiatement",
            !PremiumAccess.HasMythicHeroes);

        // ---------- Circuits VIP Paris / New York ----------
        TrackId? paris = FindTrack("Paris");
        TrackId? newYork = FindTrack("NewYork", "New_York", "Manhattan");
        check("VIP circuits Paris et New York présents dans TrackId"
            + " (échec attendu tant que l'agent circuits ne les a pas branchés)",
            paris.HasValue && newYork.HasValue && paris.Value != newYork.Value);
        if (paris.HasValue && newYork.HasValue)
            RunVipCircuitChecks(check, paris.Value, newYork.Value);

        // ---------- Nettoyage d'état partagé ----------
        PremiumAccess.Bind(null);
        CircuitCatalog.OwnerTestMode = null;
        CircuitCatalog.OwnerTrackEnabled = null;
        CharacterCatalog.OwnerUnlockPriceOverride = null;
        SaveManager.ResetAll();
    }

    private static void RunVipCircuitChecks(
        Action<string, bool> check, TrackId paris, TrackId newYork)
    {
        TrackId[] vip = { paris, newYork };
        string[] labels = { "Paris", "New York" };

        check("VIP CircuitCount couvre Paris/New York (>= 11)",
            CircuitCatalog.CircuitCount >= 11
            && CircuitCatalog.CircuitCount
                == Enum.GetValues(typeof(TrackId)).Length);
        check("VIP GameCatalog.Tracks couvre Paris/New York",
            GameCatalog.Tracks.Length >= 11
            && GameCatalog.Track(paris).Id == paris
            && GameCatalog.Track(newYork).Id == newYork);

        for (int i = 0; i < vip.Length; i++)
        {
            TrackId track = vip[i];
            string label = labels[i];
            CircuitDefinition def = CircuitCatalog.Get(track);
            check("VIP " + label + " définition alignée + nom explicite",
                def != null && def.Track == track
                && (def.NameFr.Contains(label) || def.NameEn.Contains(label)));
            bool inDisplayOrder = false;
            foreach (TrackId shown in CircuitCatalog.DisplayOrder)
                if (shown == track) inDisplayOrder = true;
            check("VIP " + label + " présent dans l'ordre d'affichage sélection",
                inDisplayOrder);
            check("VIP " + label + " jamais gratuit (IsFree faux)",
                def != null && !def.IsFree);
            check("VIP " + label + " aucune neige (règle absolue)",
                !CircuitCatalog.SnowAllowed(track)
                && !CircuitCatalog.BaseWeather(track).HasSnow
                && !EnvironmentZones.GetTrackWeather(track).HasSnow);
        }

        // Sans abonnement : progression max + clés forgées ne suffisent pas.
        SaveManager.ResetAll();
        PremiumAccess.Bind(null);
        SaveData data = SaveManager.Data;
        data.TotalStars = 1000000;
        data.BestDistance = 1000000f;
        foreach (TrackId track in vip)
            if (!data.UnlockedCircuits.Contains((int)track))
                data.UnlockedCircuits.Add((int)track);
        CircuitCatalog.RefreshUnlocks();
        for (int i = 0; i < vip.Length; i++)
        {
            check("VIP " + labels[i] + " verrouillé sans abonnement"
                + " (progression max + clé forgée insuffisantes)",
                !CircuitCatalog.IsUnlocked(vip[i])
                && !CircuitCatalog.TrySelect(vip[i]));
        }
        check("VIP sélection sauvegardée VIP sans droit : repli sûr glace",
            RepliVip(paris));

        // Récompenses top : Paris 1,7 / New York 1,8, devant le volcan.
        bool rewardsTop = CircuitCatalog.Get(newYork).RewardMultiplier
                > CircuitCatalog.Get(paris).RewardMultiplier;
        foreach (TrackId track in Enum.GetValues(typeof(TrackId)))
        {
            if (track == paris || track == newYork) continue;
            if (CircuitCatalog.Get(track).RewardMultiplier
                >= CircuitCatalog.Get(paris).RewardMultiplier)
                rewardsTop = false;
        }
        check("VIP multiplicateurs récompense top (NY > Paris > 9 circuits)",
            rewardsTop);

        // Club et Lifetime ouvrent les VIP ; le Season Pass seul non.
        SubscriptionPlanId[] vipPlans =
        {
            SubscriptionPlanId.PremiumMonthly,
            SubscriptionPlanId.PremiumLifetime,
        };
        foreach (SubscriptionPlanId plan in vipPlans)
        {
            var svc = BindFresh();
            svc.Subscribe(plan, withTrial: false);
            bool open = true;
            foreach (TrackId track in vip)
                if (!CircuitCatalog.IsUnlocked(track)) open = false;
            check("VIP circuits Paris/New York ouverts avec " + plan, open);
        }
        var passOnly = BindFresh();
        passOnly.Subscribe(SubscriptionPlanId.SeasonPass, withTrial: false);
        check("VIP Season Pass seul : Paris/New York ET mythiques verrouillés",
            !CircuitCatalog.IsUnlocked(paris)
            && !CircuitCatalog.IsUnlocked(newYork)
            && !PremiumAccess.HasMythicHeroes);

        // Sélection + persistance + record sous Club actif, puis
        // reverrouillage complet à l'expiration du Club.
        var pass = BindFresh();
        pass.Subscribe(SubscriptionPlanId.PremiumMonthly, withTrial: false);
        check("VIP sélection Paris sous Club actif",
            CircuitCatalog.TrySelect(paris)
            && CircuitCatalog.SelectedTrack == paris);
        SaveManager.Load();
        check("VIP sélection Paris persistée après rechargement (sanitize)",
            CircuitCatalog.SelectedTrack == paris
            && SaveManager.Data.SelectedCircuit == (int)paris);
        CircuitCatalog.RecordDistance(paris, 1234f);
        check("VIP record Paris enregistré (tableau circuits dimensionné)",
            CircuitCatalog.BestDistanceOn(paris) >= 1234f);
        check("VIP sélection New York sous Club actif",
            CircuitCatalog.TrySelect(newYork)
            && CircuitCatalog.SelectedTrack == newYork);
        pass.Cancel();
        _now = _now.AddDays(31);
        pass.Refresh();
        check("VIP Club expiré : Paris/New York reverrouillés",
            !CircuitCatalog.IsUnlocked(paris)
            && !CircuitCatalog.IsUnlocked(newYork)
            && !CircuitCatalog.TrySelect(paris));
        check("VIP Club expiré : sélection New York repliée sur glace",
            CircuitCatalog.SelectedTrack == TrackId.IceKingdom);

        // OWNER : mode TEST ouvre, désactivation OWNER ferme même premium.
        CircuitCatalog.OwnerTestMode = () => true;
        check("VIP mode TEST OWNER : Paris/New York débloqués",
            CircuitCatalog.IsUnlocked(paris)
            && CircuitCatalog.IsUnlocked(newYork));
        CircuitCatalog.OwnerTestMode = null;
        var club = BindFresh();
        club.Subscribe(SubscriptionPlanId.PremiumMonthly, withTrial: false);
        CircuitCatalog.OwnerTrackEnabled = track => track != paris;
        check("VIP circuit désactivé OWNER inaccessible même avec Club",
            !CircuitCatalog.IsUnlocked(paris)
            && CircuitCatalog.IsUnlocked(newYork));
        CircuitCatalog.OwnerTrackEnabled = null;
    }

    private static bool RepliVip(TrackId vipTrack)
    {
        SaveManager.Data.SelectedCircuit = (int)vipTrack;
        return CircuitCatalog.SelectedTrack == TrackId.IceKingdom;
    }
}
