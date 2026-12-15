using System;
using System.Collections.Generic;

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
    /// Ambiances de la bibliothèque radio V4 (une station par ambiance,
    /// 11 au total) : synthwave, electronic, EDM, tropical, chill, rock,
    /// funk, ambient, hiver, futuriste, épique.
    /// </summary>
    public enum RadioAmbiance
    {
        Hiver = 0,
        Synthwave = 1,
        Tropical = 2,
        Rock = 3,
        Chill = 4,
        Funk = 5,
        Electronic = 6,
        Edm = 7,
        Ambient = 8,
        Futuriste = 9,
        Epique = 10
    }

    /// <summary>
    /// Station de la radio FROST RUN. MÉTADONNÉES / DROITS : toutes les
    /// musiques sont ORIGINALES et synthétisées par AudioManager
    /// (CreateStationClip : accords, basse, batterie et mélodie générés
    /// par code depuis Bpm/RootFrequency/Wave/Seed/Minor). Aucun fichier
    /// tiers, aucun échantillon, aucune mélodie sous droits : rien à
    /// licencier, utilisation commerciale libre. Ne JAMAIS ajouter une
    /// station pointant vers un morceau externe sans licence écrite
    /// documentée ici + docs/LICENSES.md. La boucle historique
    /// music.mp3 (hors radio) est notre synthèse sur Jingle Bells
    /// (domaine public, 1857) : voir docs/LICENSES.md.
    /// Les prix sont des prix catalogue en centimes ; l'achat réel
    /// passera par les stores (simulation TEST étiquetée, builds dev
    /// uniquement, tant que le billing n'est pas branché).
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
        public RadioAmbiance Ambiance;
        /// <summary>Provenance/droits affichables (fiche station).</summary>
        public string RightsFr;
        public string RightsEn;
        public float Bpm;
        public float RootFrequency;
        public int Wave;      // 0 clochettes, 1 triangle, 2 scie douce, 3 carré doux
        public int Seed;
        public bool Minor;
    }

    /// <summary>Catalogue + règles d'accès pures (testables sans Unity).</summary>
    public static class RadioCatalog
    {
        private const string RightsFrText =
            "Composition originale FROST RUN, synthétisée par code — aucun échantillon tiers";
        private const string RightsEnText =
            "Original FROST RUN composition, code-synthesized — no third-party samples";

        public static readonly RadioStation[] Stations =
        {
            new RadioStation
            {
                Id = "frost-fm", NameFr = "ELARUSH FM", NameEn = "ELARUSH FM",
                StyleFr = "Pop hivernale lumineuse", StyleEn = "Bright winter pop",
                CircuitHintFr = "Glace · Village · Forêt", CircuitHintEn = "Ice · Village · Forest",
                Glyph = "❄", CoverColorA = 0x0E7490, CoverColorB = 0x43C8FF,
                Access = RadioAccess.Free, PriceCents = 0,
                Ambiance = RadioAmbiance.Hiver,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 118f, RootFrequency = 261.63f, Wave = 0, Seed = 11, Minor = false
            },
            new RadioStation
            {
                Id = "neon-drive", NameFr = "Neon Drive", NameEn = "Neon Drive",
                StyleFr = "Synthwave nocturne", StyleEn = "Night synthwave",
                CircuitHintFr = "Ville futuriste", CircuitHintEn = "Neon City",
                Glyph = "◆", CoverColorA = 0x4C1D95, CoverColorB = 0xFF4FD8,
                Access = RadioAccess.Free, PriceCents = 0,
                Ambiance = RadioAmbiance.Synthwave,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 126f, RootFrequency = 220.00f, Wave = 2, Seed = 23, Minor = true
            },
            new RadioStation
            {
                Id = "tropical-breeze", NameFr = "Tropical Breeze", NameEn = "Tropical Breeze",
                StyleFr = "Marimba solaire", StyleEn = "Sunny marimba",
                CircuitHintFr = "Jungle · Île tropicale", CircuitHintEn = "Jungle · Tropical Island",
                Glyph = "☀", CoverColorA = 0x047857, CoverColorB = 0xF59E0B,
                Access = RadioAccess.Free, PriceCents = 0,
                Ambiance = RadioAmbiance.Tropical,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 112f, RootFrequency = 293.66f, Wave = 1, Seed = 37, Minor = false
            },
            new RadioStation
            {
                Id = "volcano-rock", NameFr = "Volcano Rock", NameEn = "Volcano Rock",
                StyleFr = "Rock volcanique", StyleEn = "Volcanic rock",
                CircuitHintFr = "Volcan", CircuitHintEn = "Volcano",
                Glyph = "▲", CoverColorA = 0x7F1D1D, CoverColorB = 0xF97316,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 199,
                Ambiance = RadioAmbiance.Rock,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 140f, RootFrequency = 196.00f, Wave = 2, Seed = 41, Minor = true
            },
            new RadioStation
            {
                Id = "aurora-lounge", NameFr = "Aurora Lounge", NameEn = "Aurora Lounge",
                StyleFr = "Chill aurores boréales", StyleEn = "Aurora chill",
                CircuitHintFr = "Montagnes fantastiques", CircuitHintEn = "Fantasy Mountains",
                Glyph = "✦", CoverColorA = 0x134E4A, CoverColorB = 0xA78BFA,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 199,
                Ambiance = RadioAmbiance.Chill,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 92f, RootFrequency = 246.94f, Wave = 1, Seed = 53, Minor = true
            },
            new RadioStation
            {
                Id = "golden-groove", NameFr = "Golden Groove", NameEn = "Golden Groove",
                StyleFr = "Funk doré", StyleEn = "Golden funk",
                CircuitHintFr = "Désert doré · Village", CircuitHintEn = "Golden Desert · Village",
                Glyph = "★", CoverColorA = 0x92400E, CoverColorB = 0xFFC247,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 249,
                Ambiance = RadioAmbiance.Funk,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 122f, RootFrequency = 233.08f, Wave = 3, Seed = 67, Minor = false
            },
            // ---- V4 : 5 ambiances ajoutées (electronic/EDM/ambient/
            // futuriste/épique), mêmes règles de droits (synthèse maison).
            new RadioStation
            {
                Id = "pulse-circuit", NameFr = "Pulse Circuit", NameEn = "Pulse Circuit",
                StyleFr = "Électronique pulsée", StyleEn = "Pulsing electronic",
                CircuitHintFr = "Ville futuriste · Glace", CircuitHintEn = "Neon City · Ice",
                Glyph = "◎", CoverColorA = 0x155E75, CoverColorB = 0x22D3EE,
                Access = RadioAccess.Free, PriceCents = 0,
                Ambiance = RadioAmbiance.Electronic,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 128f, RootFrequency = 174.61f, Wave = 3, Seed = 71, Minor = true
            },
            new RadioStation
            {
                Id = "bass-drop", NameFr = "Bass Drop", NameEn = "Bass Drop",
                StyleFr = "EDM festival", StyleEn = "Festival EDM",
                CircuitHintFr = "Volcan · Ville", CircuitHintEn = "Volcano · City",
                Glyph = "▼", CoverColorA = 0x701A3A, CoverColorB = 0xFB7185,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 249,
                Ambiance = RadioAmbiance.Edm,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 150f, RootFrequency = 164.81f, Wave = 2, Seed = 83, Minor = true
            },
            new RadioStation
            {
                Id = "deep-space", NameFr = "Deep Space", NameEn = "Deep Space",
                StyleFr = "Ambient cosmique", StyleEn = "Cosmic ambient",
                CircuitHintFr = "Montagnes · Forêt", CircuitHintEn = "Mountains · Forest",
                Glyph = "☾", CoverColorA = 0x1E293B, CoverColorB = 0x818CF8,
                Access = RadioAccess.Free, PriceCents = 0,
                Ambiance = RadioAmbiance.Ambient,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 78f, RootFrequency = 220.00f, Wave = 1, Seed = 89, Minor = true
            },
            new RadioStation
            {
                Id = "starforge", NameFr = "Starforge", NameEn = "Starforge",
                StyleFr = "Futuriste orbital", StyleEn = "Orbital futuristic",
                CircuitHintFr = "Ville futuriste", CircuitHintEn = "Neon City",
                Glyph = "⬢", CoverColorA = 0x312E81, CoverColorB = 0x38BDF8,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 249,
                Ambiance = RadioAmbiance.Futuriste,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 132f, RootFrequency = 207.65f, Wave = 3, Seed = 97, Minor = true
            },
            new RadioStation
            {
                Id = "epic-summit", NameFr = "Epic Summit", NameEn = "Epic Summit",
                StyleFr = "Épique orchestral synthétisé", StyleEn = "Synthesized epic orchestral",
                CircuitHintFr = "Montagnes · Volcan", CircuitHintEn = "Mountains · Volcano",
                Glyph = "♜", CoverColorA = 0x3B0764, CoverColorB = 0xFACC15,
                Access = RadioAccess.ClubOrPurchase, PriceCents = 299,
                Ambiance = RadioAmbiance.Epique,
                RightsFr = RightsFrText, RightsEn = RightsEnText,
                Bpm = 104f, RootFrequency = 196.00f, Wave = 0, Seed = 103, Minor = true
            },
        };

        public static RadioStation Get(string id)
        {
            if (!string.IsNullOrEmpty(id))
                for (int i = 0; i < Stations.Length; i++)
                    if (Stations[i].Id == id) return Stations[i];
            return Stations[0];
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < Stations.Length; i++)
                if (Stations[i].Id == id) return i;
            return 0;
        }

        public static string AmbianceLabel(RadioAmbiance ambiance, bool french)
        {
            switch (ambiance)
            {
                case RadioAmbiance.Hiver: return french ? "Hiver" : "Winter";
                case RadioAmbiance.Synthwave: return "Synthwave";
                case RadioAmbiance.Tropical: return "Tropical";
                case RadioAmbiance.Rock: return "Rock";
                case RadioAmbiance.Chill: return "Chill";
                case RadioAmbiance.Funk: return "Funk";
                case RadioAmbiance.Electronic:
                    return french ? "Électronique" : "Electronic";
                case RadioAmbiance.Edm: return "EDM";
                case RadioAmbiance.Ambient: return "Ambient";
                case RadioAmbiance.Futuriste:
                    return french ? "Futuriste" : "Futuristic";
                default: return french ? "Épique" : "Epic";
            }
        }

        /// <summary>Stations d'une ambiance (filtre bibliothèque).</summary>
        public static List<RadioStation> ByAmbiance(RadioAmbiance ambiance)
        {
            List<RadioStation> list = new List<RadioStation>();
            for (int i = 0; i < Stations.Length; i++)
                if (Stations[i].Ambiance == ambiance) list.Add(Stations[i]);
            return list;
        }

        /// <summary>
        /// Précédent/suivant du lecteur : prochain index (bouclage) dont
        /// la station est lisible selon le prédicat (débloquée+activée).
        /// Retourne l'index courant si aucune autre station lisible.
        /// </summary>
        public static int StepIndex(int current, int direction,
            Func<RadioStation, bool> playable)
        {
            if (Stations.Length == 0 || direction == 0) return current;
            int step = direction > 0 ? 1 : -1;
            for (int n = 1; n <= Stations.Length; n++)
            {
                int i = ((current + step * n) % Stations.Length
                    + Stations.Length) % Stations.Length;
                if (playable == null || playable(Stations[i])) return i;
            }
            return current;
        }

        /// <summary>Historique d'écoute : plus récent en tête, sans
        /// doublon, borné (défaut 10). Pur, testable sans Unity.</summary>
        public static List<string> PushHistory(List<string> history,
            string stationId, int max = 10)
        {
            List<string> list = history != null
                ? new List<string>(history) : new List<string>();
            if (string.IsNullOrEmpty(stationId)) return list;
            list.Remove(stationId);
            list.Insert(0, stationId);
            while (list.Count > Math.Max(1, max))
                list.RemoveAt(list.Count - 1);
            return list;
        }

        /// <summary>Favoris : bascule présence, retourne le nouvel état.</summary>
        public static bool ToggleFavorite(List<string> favorites,
            string stationId)
        {
            if (favorites == null || string.IsNullOrEmpty(stationId))
                return false;
            if (favorites.Contains(stationId))
            {
                favorites.Remove(stationId);
                return false;
            }
            favorites.Add(stationId);
            return true;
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

        /// <summary>
        /// Station automatique par circuit (V4, mapping Mustapha) :
        /// Glace=Frost FM, Ville=Neon Drive, Jungle=Tropical Breeze,
        /// Volcan=Volcano Rock, Montagnes=Aurora Lounge,
        /// Désert=Golden Groove. Village/Forêt=Frost FM,
        /// Île tropicale=Tropical Breeze.
        /// </summary>
        public static string StationIdForTrack(TrackId track)
        {
            switch (track)
            {
                case TrackId.NeonCity: return "neon-drive";
                case TrackId.Jungle:
                case TrackId.TropicalIsland: return "tropical-breeze";
                case TrackId.VolcanoKingdom: return "volcano-rock";
                case TrackId.FantasyMountains: return "aurora-lounge";
                case TrackId.GoldenDesert: return "golden-groove";
                default: return "frost-fm"; // Glace, Village, Forêt
            }
        }

        public static string PriceLabel(int priceCents, bool french)
        {
            if (priceCents <= 0) return french ? "Gratuit" : "Free";
            float price = priceCents / 100f;
            // Devise unique du catalogue : EUR (comme la boutique,
            // EconomyManager). Le store localisera le prix réel au
            // branchement billing ; ne jamais afficher $ ici et € là
            // pour la même station (audit 5.0.1).
            return french
                ? price.ToString("0.00").Replace('.', ',') + " €"
                : "€" + price.ToString("0.00");
        }
    }
}
