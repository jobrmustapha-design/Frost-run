// Tests logiques exécutables SANS Unity (dotnet) : score, économie,
// missions, sauvegarde, catalogue. Ils valident la logique pure des
// services, pas le rendu ni le comportement dans l'éditeur.
using System;
using PereNoelDash;

public static class Program
{
    private static int _passed, _failed;
    private static void Check(string name, bool condition)
    {
        if (condition) { _passed++; Console.WriteLine("  OK   " + name); }
        else { _failed++; Console.WriteLine("  ÉCHEC " + name); }
    }

    public static int Main()
    {
        Console.WriteLine("== Tests logiques Père Noël Dash ==");

        // Catalogue : 4 héros, 4 circuits, Niko prioritaire sur la glace.
        Check("4 héros", GameCatalog.Heroes.Length == 4);
        Check("11 circuits", GameCatalog.Tracks.Length == 11);
        Check("Niko -> Royaume de glace", GameCatalog.Hero(HeroId.Niko).Track == TrackId.IceKingdom);
        Check("Niko -> bouclier", GameCatalog.Hero(HeroId.Niko).Ability == AbilityType.IceShield);

        // Score / combo.
        var score = ScoreManager.Instance;
        score.Reset();
        score.AddGift(); score.AddStar();
        Check("cadeau 50 + étoile 25 = 75", score.Score == 75);
        score.AddNearMiss(); score.AddNearMiss();
        Check("combo monte après 2 frôlements", score.Multiplier >= 2);
        int before = score.Score;
        score.SetScoreX2(true); score.AddGift();
        Check("x2 double le cadeau", score.Score - before == 50 * score.EffectiveMultiplier);
        score.ResetCombo();
        Check("combo réinitialisé", score.Combo == 0 && score.Multiplier == 1);

        // Sauvegarde + économie (fichier dans le dossier courant du test).
        SaveManager.ResetAll();
        var eco = EconomyManager.Instance;
        eco.AddStars(500);
        Check("solde étoiles", eco.Stars == 500);
        Check("dépense refusée si insuffisant", !eco.SpendStars(1000) && eco.Stars == 500);
        Check("achat skin 1 (400, grille 3.1)", eco.TryBuySkin(HeroId.Niko, 1) && eco.Stars == 100);
        Check("skin possédé et équipé", eco.IsSkinOwned(HeroId.Niko, 1) && eco.EquippedSkin(HeroId.Niko) == 1);
        SaveManager.Save();
        SaveManager.Load();
        Check("persistance après rechargement", SaveManager.Data.Stars == 100);

        // Missions : progression + réclamation unique.
        var missions = MissionManager.Instance;
        missions.NotifyRun(600f, 45, 10, 25, 5000);
        Check("missions présentes", missions.Missions.Count >= 10);
        int claimable = missions.ClaimableCount;
        Check("au moins une mission réclamable", claimable > 0);
        string firstClaimable = null;
        foreach (var m in missions.Missions) if (m.IsComplete && !m.Claimed) { firstClaimable = m.Id; break; }
        int starsBefore = eco.Stars;
        int reward = firstClaimable != null ? missions.Claim(firstClaimable) : 0;
        Check("récompense créditée une fois", reward > 0 && eco.Stars == starsBefore + reward);
        Check("double réclamation refusée", firstClaimable == null || missions.Claim(firstClaimable) == 0);

        TrackPlannerTests.Run(Check);
        GameplayV4Tests.Run(Check);
        CollisionTests.Run(Check);
        OwnerAdminTests.Run(Check);
        OwnerGateTests.Run(Check);

        CircuitTests.Run(Check);
        FrameRatePolicyTests.Run(Check);
        MetaTests.Run(Check);
        RadioTests.Run(Check);
        NonRegression401Tests.Run(Check);
        Economy401Tests.Run(Check);
        ElapheArsalanTests.Run(Check); // ajout minimal Agent 4
        VipHeroesTests.Run(Check);
        EntitlementIntegrityTests.Run(Check);
        SecurityGate501Tests.Run(Check);
        DevPurchaseTestTests.Run(Check);
        HeroIconMappingTests.Run(Check); // ajout P1 icônes agent 3/6
        SuperPowerTests.Run(Check); // corrective super-pouvoirs 15s/countdown
        Console.WriteLine("----------------------------------------");
        Console.WriteLine("RÉSULTAT : " + _passed + " OK, " + _failed + " échec(s).");
        return _failed == 0 ? 0 : 1;
    }
}
