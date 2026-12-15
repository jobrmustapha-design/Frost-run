using System;
using PereNoelDash;

public static class RadioTests
{
    public static void Run(Action<string, bool> check)
    {
        check("radio 11 stations", RadioCatalog.Stations.Length == 11);
        int free = 0;
        bool idsUnique = true;
        bool pricesValid = true;
        for (int i = 0; i < RadioCatalog.Stations.Length; i++)
        {
            RadioStation s = RadioCatalog.Stations[i];
            if (s.Access == RadioAccess.Free) free++;
            if (s.PriceCents < 0 || (s.Access == RadioAccess.Free && s.PriceCents != 0))
                pricesValid = false;
            for (int j = i + 1; j < RadioCatalog.Stations.Length; j++)
                if (s.Id == RadioCatalog.Stations[j].Id) idsUnique = false;
        }
        check("radio 5 stations gratuites", free == 5);
        check("radio ids uniques", idsUnique);
        check("radio prix catalogue valides", pricesValid);
        check("radio fallback station inconnue", RadioCatalog.Get("inconnue").Id == "frost-fm");
        check("radio free toujours débloquée",
            RadioCatalog.IsUnlocked(RadioAccess.Free, false, false));
        check("radio club ou achat verrouillée sans droit",
            !RadioCatalog.IsUnlocked(RadioAccess.ClubOrPurchase, false, false));
        check("radio club débloque club ou achat",
            RadioCatalog.IsUnlocked(RadioAccess.ClubOrPurchase, false, true));
        check("radio achat débloque club ou achat",
            RadioCatalog.IsUnlocked(RadioAccess.ClubOrPurchase, true, false));
        check("radio club only refuse achat seul",
            !RadioCatalog.IsUnlocked(RadioAccess.ClubOnly, true, false)
            && RadioCatalog.IsUnlocked(RadioAccess.ClubOnly, false, true));
        check("radio purchase only refuse club seul",
            !RadioCatalog.IsUnlocked(RadioAccess.PurchaseOnly, false, true)
            && RadioCatalog.IsUnlocked(RadioAccess.PurchaseOnly, true, false));
        check("radio mapping néon", RadioCatalog.StationIdForTrack(TrackId.NeonCity) == "neon-drive");
        check("radio mapping jungle", RadioCatalog.StationIdForTrack(TrackId.Jungle) == "tropical-breeze");
        check("radio mapping volcan", RadioCatalog.StationIdForTrack(TrackId.VolcanoKingdom) == "volcano-rock");
        check("radio mapping montagnes", RadioCatalog.StationIdForTrack(TrackId.FantasyMountains) == "aurora-lounge");
        check("radio mapping glace", RadioCatalog.StationIdForTrack(TrackId.IceKingdom) == "frost-fm");
        check("radio prix FR", RadioCatalog.PriceLabel(199, true) == "1,99 \u20ac");
        check("radio prix EN", RadioCatalog.PriceLabel(249, false) == "€2.49");
        check("radio aperçu premium 1 par session",
            RadioCatalog.PreviewAllowed(0)
            && !RadioCatalog.PreviewAllowed(1)
            && !RadioCatalog.PreviewAllowed(5));
        check("radio mapping désert", RadioCatalog.StationIdForTrack(TrackId.GoldenDesert) == "golden-groove");
        // Précédent/suivant : saute les verrouillées, boucle.
        System.Func<RadioStation, bool> playable =
            s => s.Id == "frost-fm" || s.Id == "neon-drive";
        check("radio suivant saute verrouillées + boucle",
            RadioCatalog.StepIndex(0, 1, playable) == 1
            && RadioCatalog.StepIndex(1, 1, playable) == 0
            && RadioCatalog.StepIndex(0, -1, playable) == 1);
        var hist = RadioCatalog.PushHistory(new System.Collections.Generic.List<string>(), "frost-fm");
        hist = RadioCatalog.PushHistory(hist, "neon-drive");
        hist = RadioCatalog.PushHistory(hist, "frost-fm");
        check("radio historique dédupliqué, plus récent d'abord",
            hist.Count == 2 && hist[0] == "frost-fm");
        var favs = new System.Collections.Generic.List<string>();
        check("radio favori on/off",
            RadioCatalog.ToggleFavorite(favs, "frost-fm") && favs.Contains("frost-fm")
            && !RadioCatalog.ToggleFavorite(favs, "frost-fm") && favs.Count == 0);
        check("radio prix gratuit FR/EN",
            RadioCatalog.PriceLabel(0, true) == "Gratuit"
            && RadioCatalog.PriceLabel(0, false) == "Free");
    }
}
