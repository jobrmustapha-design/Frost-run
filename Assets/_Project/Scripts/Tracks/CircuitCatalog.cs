using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Définition d'un circuit sélectionnable (V2.0) : identité, difficulté,
    /// récompenses, condition de déblocage, météo signature et couleurs
    /// d'illustration pour les cartes de sélection.
    /// </summary>
    public class CircuitDefinition
    {
        public TrackId Track;
        public string TaglineFr;
        public string TaglineEn;
        public string SignatureFr;   // décors / obstacles signatures
        public string SignatureEn;
        public string WeatherFr;
        public string WeatherEn;
        public string RecommendedFr; // personnages compatibles / recommandés
        public string RecommendedEn;
        public string Glyph;
        public int Difficulty;        // 1 (facile) .. 5 (extrême)
        public float RewardMultiplier;
        public int UnlockTotalStars;  // étoiles cumulées OU distance record
        public float UnlockBestDistance;
        /// <summary>Circuit VIP (Paris/NY) : abonnement Club/Lifetime
        /// actif requis, jamais déblocable par progression/étoiles.
        /// Droit lu en direct (PremiumAccess.IsClub) à chaque sélection
        /// et départ, jamais figé en sauvegarde : expiration du Club =
        /// reverrouillage immédiat, Lifetime = définitif. Le Season
        /// Pass seul ne suffit pas (même règle que tenues/sans-pub).</summary>
        public bool RequiresSubscription;
        public Color AccentColor;
        public Color SkyTopColor;     // illustration procédurale des cartes
        public Color SkyBottomColor;
        public Color GroundColor;

        public string NameFr { get { return GameCatalog.Track(Track).DisplayNameFr; } }
        public string NameEn { get { return GameCatalog.Track(Track).DisplayNameEn; } }
        public bool IsFree
        {
            get
            {
                return !RequiresSubscription
                    && UnlockTotalStars <= 0 && UnlockBestDistance <= 0f;
            }
        }
    }

    /// <summary>
    /// Catalogue des 11 circuits (9 progression + Paris/NY VIP
    /// ELARUSH) + règles de sélection/déblocage/météo.
    ///
    /// RÈGLE MÉTÉO ABSOLUE (Mustapha, V2.0, durcie V4) : la neige
    /// n'existe que sur le Royaume de glace (permanente) et le Village
    /// de Noël (occasionnelle) — précipitations ET décor. Tous les
    /// autres circuits ont leur propre météo (pluie, sable,
    /// brume/feuilles, cendres, brouillard/vent, soleil) et AUCUN
    /// flocon. V4 : même un forçage OWNER WeatherMode.Snow ou un
    /// override outil est sanitizé en météo signature du circuit
    /// (EnvironmentZones.SanitizeSnow), sans exception.
    ///
    /// Les surcharges OWNER (admin) sont lues via des délégués branchés au
    /// démarrage par EnvironmentDirector sur OwnerOverrides : ce fichier
    /// reste ainsi testable hors Unity (tools/logic-tests) sans dépendre
    /// du dashboard. Sans branchement, les valeurs catalogue s'appliquent.
    /// </summary>
    public static class CircuitCatalog
    {
        public const int CircuitCount = 11;

        // ---- Branchement OWNER (admin) : null = comportement catalogue ----
        public static Func<bool> OwnerTestMode;
        public static Func<TrackId, bool> OwnerForceUnlocked;
        public static Func<TrackId, bool> OwnerTrackEnabled;
        public static Func<TrackId, float> OwnerDifficultyMultiplier;
        public static Func<TrackId, float> OwnerRewardMultiplier;
        public static Func<TrackId, bool> OwnerWeatherEnabled;
        /// <summary>Mode météo OWNER : 0 Auto, 1 Clear, 2 Snow, 3 Rain, 4 Storm, 5 Fog
        /// (miroir de WeatherMode, sans dépendance au dashboard).</summary>
        public static Func<TrackId, int> OwnerWeatherMode;

        public static bool TestModeActive
        {
            get { return OwnerTestMode != null && OwnerTestMode(); }
        }

        // Ordre d'affichage = ordre de progression (du plus doux au plus
        // dur), puis les 2 circuits VIP en vitrine finale (rangée basse
        // de la grille, badge VIP doré).
        public static readonly TrackId[] DisplayOrder =
        {
            TrackId.IceKingdom, TrackId.ChristmasVillage, TrackId.EnchantedForest,
            TrackId.GoldenDesert, TrackId.Jungle, TrackId.NeonCity,
            TrackId.TropicalIsland, TrackId.FantasyMountains, TrackId.VolcanoKingdom,
            TrackId.Paris, TrackId.NewYork,
        };

        private static readonly CircuitDefinition[] Definitions =
        {
            // index = (int)TrackId
            new CircuitDefinition // 0 Royaume de glace
            {
                Track = TrackId.IceKingdom, Glyph = "❄", Difficulty = 2,
                RewardMultiplier = 1.0f, UnlockTotalStars = 0, UnlockBestDistance = 0f,
                TaglineFr = "Le palais de glace et ses aurores boréales",
                TaglineEn = "The ice palace under the northern lights",
                SignatureFr = "Palais de glace, tunnel de cristal, pont sur lac gelé",
                SignatureEn = "Ice palace, crystal tunnel, frozen lake bridge",
                WeatherFr = "Neige", WeatherEn = "Snow",
                RecommendedFr = "Niko · Santa", RecommendedEn = "Niko · Santa",
                AccentColor = DesignSystem.ElectricCyan,
                SkyTopColor = DesignSystem.Hex(0x0B1E4B), SkyBottomColor = DesignSystem.Hex(0x3D6FB8),
                GroundColor = DesignSystem.Hex(0xD7E8F8),
            },
            new CircuitDefinition // 1 Ville futuriste
            {
                Track = TrackId.NeonCity, Glyph = "◆", Difficulty = 4,
                RewardMultiplier = 1.4f, UnlockTotalStars = 280, UnlockBestDistance = 1800f,
                TaglineFr = "Gratte-ciel, néons et véhicules volants",
                TaglineEn = "Skyscrapers, neon signs and flying vehicles",
                SignatureFr = "Tours néon, passerelles lumineuses, trafic aérien",
                SignatureEn = "Neon towers, glowing walkways, air traffic",
                WeatherFr = "Pluie néons", WeatherEn = "Neon rain",
                RecommendedFr = "Zia", RecommendedEn = "Zia",
                AccentColor = DesignSystem.Hex(0xFF4FD8),
                SkyTopColor = DesignSystem.Hex(0x12082E), SkyBottomColor = DesignSystem.Hex(0x3B1D6E),
                GroundColor = DesignSystem.Hex(0x1B2340),
            },
            new CircuitDefinition // 2 Jungle tropicale
            {
                Track = TrackId.Jungle, Glyph = "❧", Difficulty = 3,
                RewardMultiplier = 1.25f, UnlockTotalStars = 180, UnlockBestDistance = 1300f,
                TaglineFr = "Cascades, ponts suspendus et ruines anciennes",
                TaglineEn = "Waterfalls, rope bridges and ancient ruins",
                SignatureFr = "Temples, cascades, ponts de lianes, trésors dorés",
                SignatureEn = "Temples, waterfalls, vine bridges, golden treasures",
                WeatherFr = "Pluie tropicale", WeatherEn = "Tropical rain",
                RecommendedFr = "Kai", RecommendedEn = "Kai",
                AccentColor = DesignSystem.SuccessGreen,
                SkyTopColor = DesignSystem.Hex(0x073B2A), SkyBottomColor = DesignSystem.Hex(0x1E7A46),
                GroundColor = DesignSystem.Hex(0x2F6B3A),
            },
            new CircuitDefinition // 3 Désert doré
            {
                Track = TrackId.GoldenDesert, Glyph = "☀", Difficulty = 3,
                RewardMultiplier = 1.2f, UnlockTotalStars = 100, UnlockBestDistance = 900f,
                TaglineFr = "Dunes, temples dorés et oasis secrètes",
                TaglineEn = "Dunes, golden temples and secret oases",
                SignatureFr = "Pyramides, arche de pierre, oasis, canyon",
                SignatureEn = "Pyramids, stone arch, oasis, canyon",
                WeatherFr = "Soleil · vent de sable", WeatherEn = "Sun · sand wind",
                RecommendedFr = "Amira", RecommendedEn = "Amira",
                AccentColor = DesignSystem.Hex(0xF97316),
                SkyTopColor = DesignSystem.Hex(0x3B1D5E), SkyBottomColor = DesignSystem.Hex(0xE07B39),
                GroundColor = DesignSystem.Hex(0xE7B958),
            },
            new CircuitDefinition // 4 Village de Noël
            {
                Track = TrackId.ChristmasVillage, Glyph = "★", Difficulty = 1,
                RewardMultiplier = 0.9f, UnlockTotalStars = 0, UnlockBestDistance = 0f,
                TaglineFr = "Marché de Noël, chalets et sapin géant",
                TaglineEn = "Christmas market, chalets and the giant tree",
                SignatureFr = "Stands du marché, chalets illuminés, gare, sapin géant",
                SignatureEn = "Market stalls, lit chalets, station, giant tree",
                WeatherFr = "Neige occasionnelle", WeatherEn = "Occasional snow",
                RecommendedFr = "Niko · Santa", RecommendedEn = "Niko · Santa",
                AccentColor = DesignSystem.PremiumGold,
                SkyTopColor = DesignSystem.Hex(0x16264F), SkyBottomColor = DesignSystem.Hex(0x4A6FA5),
                GroundColor = DesignSystem.Hex(0xE8F1FA),
            },
            new CircuitDefinition // 5 Forêt enchantée
            {
                Track = TrackId.EnchantedForest, Glyph = "✿", Difficulty = 2,
                RewardMultiplier = 1.1f, UnlockTotalStars = 40, UnlockBestDistance = 500f,
                TaglineFr = "Champignons lumineux et brume magique",
                TaglineEn = "Glowing mushrooms and magic mist",
                SignatureFr = "Champignons géants, lucioles, arches de racines",
                SignatureEn = "Giant mushrooms, fireflies, root arches",
                WeatherFr = "Brume · feuilles", WeatherEn = "Mist · falling leaves",
                RecommendedFr = "Kai · Niko", RecommendedEn = "Kai · Niko",
                AccentColor = DesignSystem.Hex(0x7CF2C8),
                SkyTopColor = DesignSystem.Hex(0x0A2E33), SkyBottomColor = DesignSystem.Hex(0x1C5A4A),
                GroundColor = DesignSystem.Hex(0x1E4D33),
            },
            new CircuitDefinition // 6 Île tropicale
            {
                Track = TrackId.TropicalIsland, Glyph = "☼", Difficulty = 3,
                RewardMultiplier = 1.3f, UnlockTotalStars = 400, UnlockBestDistance = 2400f,
                TaglineFr = "Plages, océan turquoise et port ensoleillé",
                TaglineEn = "Beaches, turquoise ocean and a sunny harbour",
                SignatureFr = "Palmiers, phare, bateaux, parasols, jetée du port",
                SignatureEn = "Palm trees, lighthouse, boats, umbrellas, pier",
                WeatherFr = "Soleil · averses tropicales", WeatherEn = "Sun · tropical showers",
                RecommendedFr = "Amira · Kai", RecommendedEn = "Amira · Kai",
                AccentColor = DesignSystem.Hex(0xFF7A59),
                SkyTopColor = DesignSystem.Hex(0x1B6FA8), SkyBottomColor = DesignSystem.Hex(0x9ADCF2),
                GroundColor = DesignSystem.Hex(0xF0D9A0),
            },
            new CircuitDefinition // 7 Royaume volcanique
            {
                Track = TrackId.VolcanoKingdom, Glyph = "♨", Difficulty = 5,
                RewardMultiplier = 1.6f, UnlockTotalStars = 750, UnlockBestDistance = 4200f,
                TaglineFr = "Rivières de lave, fumée et ponts dangereux",
                TaglineEn = "Lava rivers, smoke and dangerous bridges",
                SignatureFr = "Volcan, coulées de lave, ponts de basalte, braises",
                SignatureEn = "Volcano, lava flows, basalt bridges, embers",
                WeatherFr = "Cendres · fumée", WeatherEn = "Ash · smoke",
                RecommendedFr = "Amira · Zia", RecommendedEn = "Amira · Zia",
                AccentColor = DesignSystem.Hex(0xFF5A2A),
                SkyTopColor = DesignSystem.Hex(0x2B0F14), SkyBottomColor = DesignSystem.Hex(0x7A2A1E),
                GroundColor = DesignSystem.Hex(0x33262B),
            },
            new CircuitDefinition // 8 Montagnes fantastiques
            {
                Track = TrackId.FantasyMountains, Glyph = "▲", Difficulty = 4,
                RewardMultiplier = 1.5f, UnlockTotalStars = 550, UnlockBestDistance = 3200f,
                TaglineFr = "Sommets, vallées profondes et grottes de cristal",
                TaglineEn = "Peaks, deep valleys and crystal caves",
                SignatureFr = "Pics de cristal, cascades, grottes, rochers flottants",
                SignatureEn = "Crystal peaks, waterfalls, caves, floating rocks",
                WeatherFr = "Brouillard · vent", WeatherEn = "Fog · wind",
                RecommendedFr = "Kai · Zia", RecommendedEn = "Kai · Zia",
                AccentColor = DesignSystem.Hex(0x8FE3FF),
                SkyTopColor = DesignSystem.Hex(0x2A3E6E), SkyBottomColor = DesignSystem.Hex(0x8FB4D8),
                GroundColor = DesignSystem.Hex(0x6E7F5E),
            },
            new CircuitDefinition // 9 Paris VIP (ELAPHE)
            {
                Track = TrackId.Paris, Glyph = "♜", Difficulty = 4,
                RewardMultiplier = 1.7f, UnlockTotalStars = 0, UnlockBestDistance = 0f,
                RequiresSubscription = true,
                TaglineFr = "Tour Eiffel, Seine et avenues dorées au crépuscule",
                TaglineEn = "Eiffel Tower, the Seine and golden avenues at dusk",
                SignatureFr = "Tour Eiffel illuminée, ponts sur la Seine, toits de zinc, réverbères",
                SignatureEn = "Lit Eiffel Tower, Seine bridges, zinc roofs, street lamps",
                WeatherFr = "Crépuscule doré · pétales", WeatherEn = "Golden dusk · petals",
                RecommendedFr = "ELAPHE ★ VIP", RecommendedEn = "ELAPHE ★ VIP",
                AccentColor = DesignSystem.PremiumGold,
                SkyTopColor = DesignSystem.Hex(0x3A2A5E), SkyBottomColor = DesignSystem.Hex(0xE88A5A),
                GroundColor = DesignSystem.Hex(0x6E5A52),
            },
            new CircuitDefinition // 10 New York VIP (ARSALAN)
            {
                Track = TrackId.NewYork, Glyph = "♞", Difficulty = 5,
                RewardMultiplier = 1.8f, UnlockTotalStars = 0, UnlockBestDistance = 0f,
                RequiresSubscription = true,
                TaglineFr = "Gratte-ciel, taxis jaunes et pont suspendu",
                TaglineEn = "Skyscrapers, yellow cabs and the suspension bridge",
                SignatureFr = "Avenues, taxis jaunes, enseignes, pont suspendu, réservoirs d'eau",
                SignatureEn = "Avenues, yellow cabs, signs, suspension bridge, water towers",
                WeatherFr = "Jour bleuté · brise urbaine", WeatherEn = "Blue daylight · city breeze",
                RecommendedFr = "ARSALAN ★ VIP", RecommendedEn = "ARSALAN ★ VIP",
                AccentColor = DesignSystem.Hex(0xFFC61A),
                SkyTopColor = DesignSystem.Hex(0x2E6FB8), SkyBottomColor = DesignSystem.Hex(0xBFE0F2),
                GroundColor = DesignSystem.Hex(0x5A6470),
            },
        };

        public static CircuitDefinition Get(TrackId track)
        {
            int index = (int)track;
            if (index < 0 || index >= Definitions.Length) index = 0;
            return Definitions[index];
        }

        // ================= Déblocage / sélection =================

        /// <summary>Circuit VIP (Paris/NY) : Club/Lifetime actif requis.</summary>
        public static bool IsVip(TrackId track)
        {
            return Get(track).RequiresSubscription;
        }

        /// <summary>
        /// Droit VIP effectif maintenant : Club mensuel ou Lifetime
        /// actifs (PremiumAccess.IsClub, lu en direct via
        /// SubscriptionService, jamais mis en cache). Le Season Pass
        /// seul ne suffit pas, comme pour les tenues/sans-pub ; les
        /// héros MYTHIQUES, eux, restent ouverts aux 3 formules.
        /// </summary>
        public static bool HasVipAccess
        {
            get { return PremiumAccess.IsClub; }
        }

        /// <summary>Règle pure de progression : étoiles cumulées OU distance
        /// record. Les circuits VIP n'en relèvent jamais.</summary>
        public static bool IsUnlockedByProgression(CircuitDefinition def,
            int totalStars, float bestDistance)
        {
            if (def == null) return true;
            if (def.RequiresSubscription) return false;
            if (def.IsFree) return true;
            return totalStars >= def.UnlockTotalStars
                || bestDistance >= def.UnlockBestDistance;
        }

        /// <summary>Circuit désactivé par le OWNER (le mode TEST réactive tout).</summary>
        public static bool IsEnabled(TrackId track)
        {
            if (TestModeActive) return true;
            return OwnerTrackEnabled == null || OwnerTrackEnabled(track);
        }

        public static bool IsUnlocked(TrackId track)
        {
            if (!IsEnabled(track)) return false;
            if (TestModeActive) return true; // OWNER TEST : tout débloqué
            // VIP Paris/NY : Club/Lifetime actif uniquement, relu en
            // direct. Défense en profondeur (5.0.1) : placé AVANT le
            // force-unlock OWNER par circuit, AllTracksUnlocked (le
            // Pass ouvre les 9 circuits progression, pas les VIP) et
            // la sauvegarde figée (un 9/10 présent dans
            // UnlockedCircuits, ex. outil QA, ne doit jamais ouvrir
            // un VIP durablement). Seul le mode TEST OWNER global
            // (fermé en production) passe devant, pour les captures QA.
            if (IsVip(track)) return HasVipAccess;
            if (OwnerForceUnlocked != null && OwnerForceUnlocked(track)) return true;
            // Club Frost / Pass actif : circuits ouverts temporairement
            // (RefreshUnlocks ne les fige pas : expiration = retour progression).
            if (PremiumAccess.Entitlements.AllTracksUnlocked) return true;
            SaveData data = SaveManager.Data;
            if (data.UnlockedCircuits != null && data.UnlockedCircuits.Contains((int)track))
                return true;
            return IsUnlockedByProgression(Get(track), data.TotalStars, data.BestDistance);
        }

        /// <summary>
        /// Fige dans la sauvegarde les circuits nouvellement débloqués par
        /// la progression (ils ne se reverrouilleront jamais). Retourne la
        /// liste des nouveaux déblocages (pour toast / célébration UI).
        /// </summary>
        public static List<TrackId> RefreshUnlocks()
        {
            var newly = new List<TrackId>();
            SaveData data = SaveManager.Data;
            for (int i = 0; i < DisplayOrder.Length; i++)
            {
                TrackId track = DisplayOrder[i];
                // VIP : jamais figé en sauvegarde (droit d'abonnement relu
                // en direct, expiration Club = reverrouillage).
                if (IsVip(track)) continue;
                if (data.UnlockedCircuits.Contains((int)track)) continue;
                if (IsUnlockedByProgression(Get(track), data.TotalStars, data.BestDistance))
                {
                    data.UnlockedCircuits.Add((int)track);
                    newly.Add(track);
                }
            }
            if (newly.Count > 0) SaveManager.Save();
            return newly;
        }

        /// <summary>
        /// Circuit choisi par le joueur (persisté). Si le choix sauvegardé
        /// est devenu inaccessible (désactivé OWNER, progression réinitialisée),
        /// repli sûr sur le Royaume de glace sans écraser la préférence.
        /// </summary>
        public static TrackId SelectedTrack
        {
            get
            {
                TrackId saved = (TrackId)Mathf.Clamp(
                    SaveManager.Data.SelectedCircuit, 0, CircuitCount - 1);
                return IsUnlocked(saved) ? saved : TrackId.IceKingdom;
            }
        }

        /// <summary>Choisit un circuit (libre, avant partie). False si verrouillé.</summary>
        public static bool TrySelect(TrackId track)
        {
            if (!IsUnlocked(track)) return false;
            SaveManager.Data.SelectedCircuit = (int)track;
            SaveManager.Save();
            return true;
        }

        /// <summary>Enregistre une distance de course sur un circuit (record + déblocages).</summary>
        public static bool RecordDistance(TrackId track, float distance)
        {
            SaveData data = SaveManager.Data;
            int index = (int)track;
            bool improved = index >= 0 && index < data.CircuitBestDistances.Length
                && distance > data.CircuitBestDistances[index] + 1f;
            if (improved)
            {
                data.CircuitBestDistances[index] = distance;
                SaveManager.Save();
            }
            RefreshUnlocks();
            return improved;
        }

        public static float BestDistanceOn(TrackId track)
        {
            float[] best = SaveManager.Data.CircuitBestDistances;
            int index = (int)track;
            return best != null && index >= 0 && index < best.Length ? best[index] : 0f;
        }

        // ================= Difficulté / récompenses effectives =================

        /// <summary>Multiplicateur de vitesse/difficulté : catalogue x OWNER.</summary>
        public static float EffectiveDifficultyMultiplier(TrackId track)
        {
            float catalog = 0.92f + Get(track).Difficulty * 0.04f; // 0,96 .. 1,12
            float owner = OwnerDifficultyMultiplier != null
                ? Mathf.Clamp(OwnerDifficultyMultiplier(track), 0.5f, 2f) : 1f;
            return catalog * owner;
        }

        /// <summary>Multiplicateur de récompenses : catalogue x OWNER (global inclus côté admin).</summary>
        public static float EffectiveRewardMultiplier(TrackId track)
        {
            float owner = OwnerRewardMultiplier != null
                ? Mathf.Clamp(OwnerRewardMultiplier(track), 0f, 5f) : 1f;
            return Get(track).RewardMultiplier * owner;
        }

        // Report fractionnaire : un multiplicateur 1,4 crédite 1,1,2,1,2…
        // au lieu d'arrondir chaque collecte à 1 (aucune récompense perdue).
        private static float _rewardCarry;

        public static void ResetRewardCarry() { _rewardCarry = 0f; }

        public static int RollReward(int baseAmount, TrackId track)
        {
            if (baseAmount <= 0) return 0;
            float exact = baseAmount * EffectiveRewardMultiplier(track) + _rewardCarry;
            int granted = Mathf.FloorToInt(exact + 0.0001f);
            _rewardCarry = exact - granted;
            return granted;
        }

        // ================= Météo signature (règle absolue) =================

        /// <summary>Seuls ces deux circuits peuvent avoir de la neige,
        /// dans tous les modes (règle stricte V4, voir SanitizeSnow).</summary>
        public static bool SnowAllowed(TrackId track)
        {
            return track == TrackId.IceKingdom || track == TrackId.ChristmasVillage;
        }

        /// <summary>
        /// Distance de course représentative pour l'aperçu 3D fidèle
        /// (CircuitPreviewRig construit le VRAI segment à cette distance :
        /// zone/variante signature du circuit, météo stricte incluse).
        /// Glace : abords du château ; Village : marché ; autres :
        /// variante de segment la plus caractéristique (indice 2).
        /// </summary>
        public static float PreviewDistance(TrackId track)
        {
            switch (track)
            {
                case TrackId.IceKingdom: return 50f;       // CastleApproach, segment 2
                case TrackId.ChristmasVillage: return 50f; // Village/marché, segment 2 (neige occasionnelle active)
                case TrackId.EnchantedForest: return 10f;  // variante 0 : arche de racines
                case TrackId.TropicalIsland: return 10f;   // variante 0 : phare du port, grand soleil
                case TrackId.VolcanoKingdom: return 10f;   // variante 0 : pont dangereux
                case TrackId.FantasyMountains: return 10f; // variante 0 : grotte de cristal
                case TrackId.Paris: return 10f;            // variante 0 : Tour Eiffel + Seine
                case TrackId.NewYork: return 10f;          // variante 0 : pont suspendu + taxis
                default: return 50f;                       // néon/jungle/désert : variante 2
            }
        }

        /// <summary>Météo de base d'un circuit (mode Auto, sans surcharge OWNER).</summary>
        public static WeatherProfile BaseWeather(TrackId track)
        {
            switch (track)
            {
                case TrackId.ChristmasVillage: // neige occasionnelle (modulée par distance)
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Snow,
                        Intensity = 0.55f, AccentIntensity = 0.9f,
                    };
                case TrackId.EnchantedForest: // brume + feuilles
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Leaves,
                        Intensity = 0.8f, AccentIntensity = 1f,
                    };
                case TrackId.GoldenDesert: // soleil + vent de sable
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Sand,
                        Intensity = 0.85f, AccentIntensity = 0.35f,
                    };
                case TrackId.Jungle: // pluie tropicale
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Rain,
                        Intensity = 0.9f, AccentIntensity = 0.7f,
                    };
                case TrackId.NeonCity: // pluie sur les néons
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Rain,
                        Intensity = 0.75f, AccentIntensity = 0.8f,
                    };
                case TrackId.TropicalIsland: // soleil, averses occasionnelles
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Rain,
                        Intensity = 0.65f, AccentIntensity = 0.5f,
                    };
                case TrackId.VolcanoKingdom: // cendres + braises
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Ash,
                        Intensity = 0.9f, AccentIntensity = 0.8f,
                    };
                case TrackId.FantasyMountains: // brouillard + vent
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Mist,
                        Intensity = 0.85f, AccentIntensity = 0.45f,
                    };
                case TrackId.Paris: // crépuscule doré, pétales portés par la brise (jamais de neige)
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Pollen,
                        Intensity = 0.55f, AccentIntensity = 0.85f,
                    };
                case TrackId.NewYork: // jour bleuté dégagé, scintillements urbains (jamais de neige)
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.None,
                        Intensity = 0f, AccentIntensity = 0.65f,
                    };
                default: // Royaume de glace : neige permanente
                    return new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Snow,
                        Intensity = 1f, AccentIntensity = 1f,
                    };
            }
        }

        /// <summary>
        /// Facteur d'occasion 0..1 selon la distance : le Village n'a de la
        /// neige que par périodes, l'Île n'a d'averses que par périodes.
        /// Les autres circuits sont constants (facteur 1).
        /// </summary>
        public static float OccasionalFactor(TrackId track, float distance)
        {
            switch (track)
            {
                case TrackId.ChristmasVillage:
                {
                    // Période 260 m : neige ~55 % du temps, fondu doux.
                    float phase = Mathf.Repeat(distance, 260f) / 260f;
                    return SmoothWindow(phase, 0.55f);
                }
                case TrackId.TropicalIsland:
                {
                    // Période 340 m : averse ~30 % du temps, sinon grand soleil.
                    float phase = Mathf.Repeat(distance, 340f) / 340f;
                    return SmoothWindow(phase, 0.30f);
                }
                default:
                    return 1f;
            }
        }

        private static float SmoothWindow(float phase, float duty)
        {
            const float fade = 0.08f;
            if (phase < duty - fade) return 1f;
            if (phase > duty + fade) return 0f;
            float t = (phase - (duty - fade)) / (2f * fade);
            return 1f - t * t * (3f - 2f * t);
        }
    }
}
