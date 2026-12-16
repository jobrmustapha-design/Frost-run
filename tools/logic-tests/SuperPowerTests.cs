using System;
using PereNoelDash;

// Corrective super-pouvoirs : tous les véhicules (avion compris) durent
// 15 s de base avec countdown 15..0, tous les pouvoirs temporisés ont
// une durée réelle > 0 et un effet branché.
public static class SuperPowerTests
{
    public static void Run(Action<string, bool> check)
    {
        int vehicles = 0;
        foreach (var e in PowerCatalog.All)
        {
            check("pouvoir effet branché " + e.Id, e.EffectWired);
            if (e.IsVehicle)
            {
                vehicles++;
                check("véhicule 15s " + e.Id, Math.Abs(PowerCatalog.DurationAt(e, 0) - 15f) < 0.001f);
                check("véhicule countdown 15 " + e.Id, PowerCatalog.CountdownSeconds(PowerCatalog.DurationAt(e, 0)) == 15);
            }
            else if (e.Id != "resurrection")
            {
                check("pouvoir durée > 0 " + e.Id, PowerCatalog.DurationAt(e, 0) > 0f);
            }
        }
        check("7 véhicules dont avion", vehicles == 7);
        // Countdown complet 15..1 puis 0 exact, jamais négatif.
        float r = 15f; bool monotone = true; int prev = 16;
        for (int i = 0; i < 200 && r > 0f; i++)
        {
            int c = PowerCatalog.CountdownSeconds(r);
            if (c > prev || c < 0) monotone = false;
            prev = c;
            r = PowerCatalog.TickRemaining(r, 0.1f);
        }
        check("countdown 15..0 monotone", monotone && r == 0f && PowerCatalog.CountdownSeconds(0f) == 0);
        check("countdown NaN sûr", PowerCatalog.CountdownSeconds(float.NaN) == 0);
        check("refresh jamais en baisse", PowerCatalog.RefreshedRemaining(12f, 15f) == 15f
            && PowerCatalog.RefreshedRemaining(15f, 3f) == 15f);
    }
}
