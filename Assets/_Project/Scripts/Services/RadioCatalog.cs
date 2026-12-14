using System;

namespace PereNoelDash
{
    /// <summary>Mode d'accès d'une station radio.</summary>
    public enum RadioAccess
    {
        Free = 0,
        ClubOrPurchase = 1,
        ClubOnly = 2,
        PurchaseOnly = 3
    }

    /// <summary>
    /// Station de la radio FROST RUN. Toutes les musiques sont originales
    /// et synthétisées par AudioManager : aucun fichier tiers, aucune
    /// licence externe à vérifier. Les prix sont des prix catalogue en
    /// centimes ; l'achat réel passera par les stores (simulation TEST
    /// étiquetée tant que le billing n'est pas branché).
    /// </summary>
    [Serializable]
    public class RadioStation
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string StyleFr;
        public string StyleEn;
        public string CircuitHintFr;
        public string CircuitHintEn;
        public string Glyph;
        public int CoverColorA;
        public int CoverColorB;
        public RadioAccess Access;
        public int PriceCents;
        public float Bpm;
        public float RootFrequency;
        public int Wave;      // 0 clochettes, 1 triangle, 2 scie douce, 3 carré doux
        public int Seed;
        public bool Minor;
    }

    /// <summary>Catalogue + règles d'accès pures (testables sans Unity).</summary>
    public static class RadioCatalog
    {
        public static readonly RadioStation[] Stations =
        {
            new RadioStation
            {
                Id = "frost-fm", NameFr = "Frost FM", NameEn = "Frost FM",
                StyleFr = "Pop hivernale lumineuse", StyleEn = "Bright winter pop",
                CircuitHintFr = "Glace · Village · Forêt", CircuitHintEn = "Ice · Village · Forest",
                Glyph = "❄", CoverColorA = 0x0E7490, CoverColorB = 0x43C8FF,
                Access = RadioAccess.Free, PriceCents = 0,
                Bpm = 118f, RootFrequency = 261.63f, Wave = 0, Seed = 11, Minor = false
            },
            new RadioStation
            {
                Id = "neon-drive", NameFr = "Neon Drive", NameEn = "Neon Drive",
                StyleFr = "Synthwave nocturne", StyleEn = "Night synthwave",
                CircuitHintFr = "Ville futuriste · Désert", CircuitHintEn = "Neon City · Desert",
                Glyph = "◆", CoverColorA = 0x4C1D95, CoverColorB = 0xFF4FD8,
                Access = RadioAccess.Free, PriceCents = 0,
                Bpm = 126f, RootFrequency = 220.00f, Wave = 2, Seed = 23, Minor = true
            },
            new RadioStation
            {
                Id = "tropical-breeze", NameFr = "Tropical Breeze", NameEn = "Tropical Breeze",
                StyleFr = "Marimba solaire", StyleEn = "Sunny marimba",
                CircuitHintFr = "Jungle · Île tropicale", CircuitHintEn = "Jungle · Tropical Island",
                Glyph = "☀", CoverColorA = 0x047857, CoverColorB = 0xF59E0B,
                Access = RadioAccess.Free, PriceCents = 0,
                Bpm = 112f, RootFrequency = 293.66f, Wave = 1, Seed = 37, Minor = false
            },
            new RadioStation
            {
                Id = "volcano-rock", NameFr = "Volcano Rock", NameEn = "Volcano Rock",
                StyleFr = "Rock volcanique", StyleEn = "Volcanic rock",
                CircuitHintFr = "Volcan · Montagnes", CircuitHintEn = "Volcano · Mountains",
                Glyph = "▲", CoverColorA = 0x7F1D1D, CoverColorB = 0xF97316,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 199,
                Bpm = 140f, RootFrequency = 196.00f, Wave = 2, Seed = 41, Minor = true
            },
            new RadioStation
            {
                Id = "aurora-lounge", NameFr = "Aurora Lounge", NameEn = "Aurora Lounge",
                StyleFr = "Chill aurores boréales", StyleEn = "Aurora chill",
                CircuitHintFr = "Montagnes fantastiques", CircuitHintEn = "Fantasy Mountains",
                Glyph = "✦", CoverColorA = 0x134E4A, CoverColorB = 0xA78BFA,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 199,
                Bpm = 92f, RootFrequency = 246.94f, Wave = 1, Seed = 53, Minor = true
            },
            new RadioStation
            {
                Id = "golden-groove", NameFr = "Golden Groove", NameEn = "Golden Groove",
                StyleFr = "Funk doré", StyleEn = "Golden funk",
                CircuitHintFr = "Désert doré · Village", CircuitHintEn = "Golden Desert · Village",
                Glyph = "★", CoverColorA = 0x92400E, CoverColorB = 0xFFC247,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 249,
                Bpm = 122f, RootFrequency = 233.08f, Wave = 3, Seed = 67, Minor = false
            },
        };

        public static RadioStation Get(string id)
        {
            if (!string.IsNullOrEmpty(id))
                for (int i = 0; i < Stations.Length; i++)
                    if (Stations[i].Id == id) return Stations[i];
            return Stations[0];
        }

        /// <summary>Aperçus d'une station verrouillée par session : 1 seul
        /// (12 s), jamais répétable en boucle pour écouter gratuitement
        /// une station premium. Le budget se réinitialise au redémarrage
        /// de l'app ; débloquer (Club/achat) reste la voie d'écoute.</summary>
        public const int MaxPreviewsPerStationPerSession = 1;

        public static bool PreviewAllowed(int previewsUsedThisSession)
        {
            return previewsUsedThisSession < MaxPreviewsPerStationPerSession;
        }

        public static bool IsUnlocked(RadioAccess access, bool owned, bool clubActive)
        {
            switch (access)
            {
                case RadioAccess.Free: return true;
                case RadioAccess.ClubOnly: return clubActive;
                case RadioAccess.PurchaseOnly: return owned;
                default: return owned || clubActive;
            }
        }

        public static string StationIdForTrack(TrackId track)
        {
            switch (track)
            {
                case TrackId.NeonCity:
                case TrackId.GoldenDesert: return "neon-drive";
                case TrackId.Jungle:
                case TrackId.TropicalIsland: return "tropical-breeze";
                case TrackId.VolcanoKingdom: return "volcano-rock";
                case TrackId.FantasyMountains: return "aurora-lounge";
                default: return "frost-fm";
            }
        }

        public static string PriceLabel(int priceCents, bool french)
        {
            if (priceCents <= 0) return french ? "Gratuit" : "Free";
            float price = priceCents / 100f;
            return french
                ? price.ToString("0.00").Replace('.', ',') + " €"
                : "$" + price.ToString("0.00");
        }
    }
}
