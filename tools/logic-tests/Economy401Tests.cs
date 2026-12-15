// Tests 4.0.1 (agent 4) : économie / missions / sauvegarde.
// - pièces SaveData + migration PlayerPrefs "pnd_coins" sans perte ;
// - échanges et achats atomiques (jamais débité sans octroi, jamais
//   crédité sans débit) ;
// - récompense exactement une fois, pièces de mission incluses ;
// - CONTINUER : NotifyRun en delta, une course comptée une fois ;
// - écriture coalescée des crédits + flush de fermeture ;
// - plafond anti-overflow des soldes.
using System;
using PereNoelDash;
using UnityEngine;

public static class Economy401Tests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("-- Économie/missions 4.0.1 --");
        var eco = EconomyManager.Instance;

        // ---- Pièces : migration PlayerPrefs -> SaveData, sans perte ----
        SaveManager.ResetAll();
        PlayerPrefs.SetInt("pnd_coins", 750);
        check("pièces migrées depuis PlayerPrefs", eco.Coins == 750);
        check("ancien solde PlayerPrefs remis à 0",
            PlayerPrefs.GetInt("pnd_coins", -1) == 0);
        check("migration non rejouée", eco.Coins == 750);
        eco.AddCoins(250, immediate: true);
        check("AddCoins", eco.Coins == 1000);
        check("SpendCoins insuffisant refusé sans changement",
            !eco.SpendCoins(1001) && eco.Coins == 1000);
        check("SpendCoins négatif refusé", !eco.SpendCoins(-5) && eco.Coins == 1000);
        check("SpendCoins ok", eco.SpendCoins(400) && eco.Coins == 600);
        SaveManager.Load();
        check("pièces persistées après rechargement", eco.Coins == 600);

        // ---- Échanges atomiques ----
        SaveManager.ResetAll();
        eco.AddGifts(50, immediate: true);
        check("échange 50 cadeaux -> 200 étoiles",
            eco.TryExchange(CurrencyKind.Gifts, 50, CurrencyKind.Stars, 200)
            && eco.Gifts == 0 && eco.Stars == 200);
        check("échange insuffisant : aucun crédit sans débit",
            !eco.TryExchange(CurrencyKind.Gifts, 50, CurrencyKind.Stars, 200)
            && eco.Gifts == 0 && eco.Stars == 200);
        check("échange étoiles -> pièces",
            eco.TryExchange(CurrencyKind.Stars, 125, CurrencyKind.Coins, 500)
            && eco.Stars == 75 && eco.Coins == 500);
        check("échange même monnaie refusé",
            !eco.TryExchange(CurrencyKind.Stars, 10, CurrencyKind.Stars, 10)
            && eco.Stars == 75);

        // ---- Achat atomique : rollback si l'octroi échoue ----
        bool grantCalled = false;
        check("achat octroi refusé = débit annulé",
            !eco.ExecutePurchase(75, 0, 0, () => { grantCalled = true; return false; })
            && grantCalled && eco.Stars == 75);
        grantCalled = false;
        check("achat insuffisant = octroi jamais appelé",
            !eco.ExecutePurchase(76, 0, 0, () => { grantCalled = true; return true; })
            && !grantCalled && eco.Stars == 75);
        check("achat atomique ok (étoiles + pièces)",
            eco.ExecutePurchase(75, 0, 500, () => true)
            && eco.Stars == 0 && eco.Coins == 0);

        // ---- Récompense exactement une fois (étoiles + pièces) ----
        check("crédit unique première fois",
            eco.TryCreditRewardOnce("test:reward:1", 100, 5, 0, 40)
            && eco.Stars == 100 && eco.Gifts == 5 && eco.Coins == 40);
        check("crédit unique rejoué refusé, soldes inchangés",
            !eco.TryCreditRewardOnce("test:reward:1", 100, 5, 0, 40)
            && eco.Stars == 100 && eco.Gifts == 5 && eco.Coins == 40);
        SaveManager.Load();
        check("registre anti-double persisté",
            !eco.TryCreditRewardOnce("test:reward:1", 100, 5, 0, 40)
            && eco.Stars == 100);

        // ---- Meta : RewardId stable, crash avant meta.json sans double ----
        var meta = MetaLogic.Sanitize(new MetaData());
        DateTime day = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);
        MetaReward chest = MetaLogic.ClaimDailyChest(meta, day);
        check("coffre : RewardId déterministe",
            chest.Granted && chest.RewardId == "meta:chest:2026-12-14");
        int starsBefore = eco.Stars;
        check("coffre crédité une fois via registre",
            eco.TryCreditRewardOnce(chest.RewardId, chest.Stars, chest.Gifts)
            && eco.Stars == starsBefore + chest.Stars);
        // Crash simulé : meta.json jamais écrit, coffre re-réclamé au
        // lancement suivant -> même RewardId -> crédit refusé.
        var metaAfterCrash = MetaLogic.Sanitize(new MetaData());
        MetaReward chestAgain = MetaLogic.ClaimDailyChest(metaAfterCrash, day);
        check("coffre après crash : pas de double crédit",
            chestAgain.Granted && chestAgain.RewardId == chest.RewardId
            && !eco.TryCreditRewardOnce(chestAgain.RewardId,
                chestAgain.Stars, chestAgain.Gifts)
            && eco.Stars == starsBefore + chest.Stars);

        // ---- Écriture coalescée + flush fermeture ----
        SaveManager.ResetAll();
        eco.AddStars(10); // crédit de course : différé, pas d'écriture flash
        check("crédit coalescé en attente", SaveManager.HasPendingSave);
        SaveManager.FlushPending();
        check("flush de fermeture écrit", !SaveManager.HasPendingSave);
        SaveManager.Load();
        check("crédit flushé persisté", eco.Stars == 10);

        // ---- Plafond anti-overflow ----
        eco.AddStars(int.MaxValue, immediate: true);
        check("solde plafonné, jamais négatif",
            eco.Stars == SaveManager.MaxBalance);

        // ---- CONTINUER : une course comptée une fois (delta) ----
        SaveManager.ResetAll();
        var missions = new MissionManager();
        missions.BeginRun();
        missions.NotifyRun(600f, 45, 10, 25, 5000);   // crash 1
        missions.NotifyRun(900f, 60, 15, 30, 7000);   // CONTINUER puis crash 2
        SaveData d = SaveManager.Data;
        check("continue : 1 seule course comptée", d.TotalRuns == 1);
        check("continue : distance totale = 900, pas 1500",
            Math.Abs(d.TotalDistance - 900f) < 0.01f);
        check("continue : cadeaux/étoiles/frôlements en delta",
            d.TotalGifts == 60 && d.TotalStars == 15 && d.TotalNearMisses == 30);
        check("continue : XP de course versé une fois (formule totale)",
            d.PlayerXp == MissionManager.RunXpFor(900f, 60));
        check("continue : +5 XP saison une seule fois", d.SeasonXp == 5);
        missions.BeginRun();
        missions.NotifyRun(300f, 10, 5, 2, 2000);     // nouvelle course
        check("nouvelle course comptée normalement",
            d.TotalRuns == 2 && Math.Abs(d.TotalDistance - 1200f) < 0.01f
            && d.TotalGifts == 70 && d.SeasonXp == 10);

        // ---- Claim mission : étoiles + pièces atomiques, une fois ----
        SaveManager.ResetAll();
        missions = new MissionManager();
        missions.BeginRun();
        missions.NotifyRun(1000f, 50, 60, 30, 9000);
        int coinsGranted;
        int starsGranted = missions.Claim("gifts_40", out coinsGranted);
        check("mission réclamée : étoiles annoncées = créditées",
            starsGranted == 90 && eco.Stars == 90);
        check("mission réclamée : pièces annoncées = créditées",
            coinsGranted == MissionManager.MissionCoinReward(90)
            && eco.Coins == coinsGranted);
        int coinsAgain;
        check("double claim mission refusé (étoiles et pièces)",
            missions.Claim("gifts_40", out coinsAgain) == 0
            && coinsAgain == 0 && eco.Stars == 90
            && eco.Coins == coinsGranted);
        SaveManager.Load();
        var missionsReloaded = new MissionManager();
        check("mission déjà réclamée après redémarrage",
            missionsReloaded.Claim("gifts_40") == 0 && eco.Stars == 90);
    }
}
