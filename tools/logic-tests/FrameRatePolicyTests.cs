// Tests logiques haut rafraîchissement (60/90/120 Hz) : politique
// pure FrameRatePolicy, sans Unity. Couvre détection écran, clamp du
// choix joueur, seuils relatifs au budget, batterie et régulateur
// Auto (baisse après épuisement qualité, remontée sur marge prouvée,
// anti-oscillation thermique).
using System;
using PereNoelDash;

public static class FrameRatePolicyTests
{
    public static void Run(Action<string, bool> check)
    {
        // --- Détection écran ---
        check("écran 60 Hz -> cible max 60",
            FrameRatePolicy.MaxSupportedTarget(60.0) == 60);
        check("écran 90 Hz -> cible max 90",
            FrameRatePolicy.MaxSupportedTarget(90.0) == 90);
        check("écran 119,88 Hz -> cible max 120",
            FrameRatePolicy.MaxSupportedTarget(119.88) == 120);
        check("écran 144 Hz -> plafonné à 120 (choix produit)",
            FrameRatePolicy.MaxSupportedTarget(144.0) == 120);
        check("écran 75 Hz -> 60 (pas de cadence intermédiaire)",
            FrameRatePolicy.MaxSupportedTarget(75.0) == 60);
        check("écran inconnu (0) -> 60",
            FrameRatePolicy.MaxSupportedTarget(0.0) == 60);

        // --- Clamp du choix joueur ---
        check("choix 120 sur écran 90 -> 90",
            FrameRatePolicy.ClampToDisplay(120, 90.0) == 90);
        check("choix 120 sur écran 60 -> 60",
            FrameRatePolicy.ClampToDisplay(120, 60.0) == 60);
        check("choix 90 sur écran 120 -> 90 (choix respecté)",
            FrameRatePolicy.ClampToDisplay(90, 120.0) == 90);
        check("choix 60 sur écran 120 -> 60 (économie batterie)",
            FrameRatePolicy.ClampToDisplay(60, 120.0) == 60);
        check("choix invalide -> 60",
            FrameRatePolicy.ClampToDisplay(0, 120.0) == 60);

        // --- Paliers ---
        check("120 -> palier inférieur 90",
            FrameRatePolicy.NextLower(120) == 90);
        check("90 -> palier inférieur 60",
            FrameRatePolicy.NextLower(90) == 60);
        check("60 -> reste 60", FrameRatePolicy.NextLower(60) == 60);
        check("60 -> supérieur 90 sur écran 120",
            FrameRatePolicy.NextHigher(60, 120.0) == 90);
        check("90 -> supérieur 120 sur écran 120",
            FrameRatePolicy.NextHigher(90, 120.0) == 120);
        check("90 -> aucun supérieur sur écran 90",
            FrameRatePolicy.NextHigher(90, 90.0) == 0);

        // --- Seuils relatifs au budget ---
        check("budget 120 Hz = 8,33 ms",
            Math.Abs(FrameRatePolicy.BudgetMs(120) - 8.333) < 0.01);
        check("seuil lent 60 Hz = 19,0 ms (historique)",
            Math.Abs(FrameRatePolicy.SlowThresholdMs(60) - 19.0) < 0.05);
        check("seuil lent 90 Hz = 12,7 ms",
            Math.Abs(FrameRatePolicy.SlowThresholdMs(90) - 12.67) < 0.05);
        check("seuil lent 120 Hz = 9,5 ms",
            Math.Abs(FrameRatePolicy.SlowThresholdMs(120) - 9.5) < 0.05);
        check("marge remontée 120 Hz = 6,5 ms de travail",
            Math.Abs(FrameRatePolicy.HeadroomThresholdMs(120) - 6.5) < 0.05);

        // --- Batterie ---
        check("batterie 15 % non branchée -> Auto plafonné",
            FrameRatePolicy.BatteryCapsAuto(0.15f, false));
        check("batterie 15 % en charge -> pas de plafond",
            !FrameRatePolicy.BatteryCapsAuto(0.15f, true));
        check("batterie 50 % -> pas de plafond",
            !FrameRatePolicy.BatteryCapsAuto(0.50f, false));
        check("batterie inconnue (-1) -> pas de plafond",
            !FrameRatePolicy.BatteryCapsAuto(-1f, false));

        // --- Cible Auto initiale ---
        check("Auto écran 120 sans historique -> 120",
            FrameRatePolicy.InitialAutoTarget(120.0, 0, false) == 120);
        check("Auto écran 120, session précédente tombée à 90 -> 90",
            FrameRatePolicy.InitialAutoTarget(120.0, 90, false) == 90);
        check("Auto écran 90, historique 120 -> 90",
            FrameRatePolicy.InitialAutoTarget(90.0, 120, false) == 90);
        check("Auto batterie faible -> 60",
            FrameRatePolicy.InitialAutoTarget(120.0, 0, true) == 60);

        // --- Régulateur : baisse seulement qualité épuisée ---
        var gov = new FrameRatePolicy.Governor();
        var action = FrameRatePolicy.GovernorAction.None;
        // 120 Hz, frame moyen 11 ms (> budget 8,33) mais palier
        // qualité 1/3 : la qualité absorbe, pas de baisse de cadence.
        for (int i = 0; i < 100; i++)
            action = gov.Tick(0.1f, 11.0, -1, 120, 120.0, 1, 3, false);
        check("Auto lent mais qualité non épuisée -> pas de baisse",
            action == FrameRatePolicy.GovernorAction.None);

        // Palier maximal et toujours lent : baisse après ~4 s.
        bool dropped = false;
        for (int i = 0; i < 100 && !dropped; i++)
            dropped = gov.Tick(0.1f, 11.0, -1, 120, 120.0, 3, 3, false)
                == FrameRatePolicy.GovernorAction.DropRate;
        check("Auto lent au palier max -> baisse de cadence", dropped);
        check("baisse comptée (signal thermique)",
            gov.DropsThisSession == 1);

        // Cadence tenue sans mesure de travail : jamais de remontée
        // (le frame time sous cap ne prouve aucune marge).
        var gov2 = new FrameRatePolicy.Governor();
        bool raised = false;
        for (int i = 0; i < 600; i++)
            raised |= gov2.Tick(0.1f, 16.7, -1, 60, 120.0, 0, 3, false)
                == FrameRatePolicy.GovernorAction.RaiseRate;
        check("pas de remontée sans preuve de marge", !raised);

        // Travail 5 ms à 60 Hz : marge prouvée pour 90 (budget
        // 11,1 ms, seuil 8,0) -> remontée après 20 s.
        var gov3 = new FrameRatePolicy.Governor();
        raised = false;
        for (int i = 0; i < 300 && !raised; i++)
            raised = gov3.Tick(0.1f, 16.7, 5.0, 60, 120.0, 0, 3, false)
                == FrameRatePolicy.GovernorAction.RaiseRate;
        check("marge prouvée durable -> remontée 60 -> 90", raised);

        // Travail 10 ms à 60 Hz : trop juste pour 90 -> pas de remontée.
        var gov4 = new FrameRatePolicy.Governor();
        raised = false;
        for (int i = 0; i < 600; i++)
            raised |= gov4.Tick(0.1f, 16.7, 10.0, 60, 120.0, 0, 3, false)
                == FrameRatePolicy.GovernorAction.RaiseRate;
        check("marge insuffisante -> pas de remontée", !raised);

        // Batterie faible : baisse immédiate vers 60, sans compter
        // comme baisse « perf » (pas de pénalité thermique).
        var gov5 = new FrameRatePolicy.Governor();
        action = gov5.Tick(0.1f, 8.3, 5.0, 120, 120.0, 0, 3, true);
        check("batterie faible -> baisse immédiate",
            action == FrameRatePolicy.GovernorAction.DropRate);
        check("baisse batterie non comptée comme thermique",
            gov5.DropsThisSession == 0);

        // Deux baisses perf dans la session : plus de remontée
        // (thermique probable), même avec marge apparente.
        var gov6 = new FrameRatePolicy.Governor();
        for (int drop = 0; drop < 2; drop++)
        {
            for (int i = 0; i < 400; i++)
                if (gov6.Tick(0.1f, 11.0, -1, 120, 120.0, 3, 3, false)
                    == FrameRatePolicy.GovernorAction.DropRate)
                    break;
            // Laisser passer le cooldown de 30 s entre baisses.
            for (int i = 0; i < 400; i++)
                gov6.Tick(0.1f, 11.1, -1, 90, 120.0, 3, 3, false);
        }
        raised = false;
        for (int i = 0; i < 900; i++)
            raised |= gov6.Tick(0.1f, 16.7, 4.0, 60, 120.0, 0, 3, false)
                == FrameRatePolicy.GovernorAction.RaiseRate;
        check("2 baisses perf -> remontée interdite (thermique)",
            gov6.DropsThisSession >= 2 && !raised);
    }
}
