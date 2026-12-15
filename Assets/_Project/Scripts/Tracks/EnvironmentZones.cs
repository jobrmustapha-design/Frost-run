using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Zones internes des circuits neige (variété DANS un circuit, jamais
    /// d'alternance forcée entre circuits — V2.0) :
    ///  - Royaume de glace : château → tunnel → lac gelé → forêt de sapins.
    ///  - Village de Noël : village/marché → gare → forêt de sapins.
    /// Les zones NeonDistrict/JungleRuins/CandyDesert sont conservées pour
    /// compatibilité des builders mais ne font plus partie d'aucun cycle :
    /// la ville, la jungle et le désert sont désormais des circuits à part
    /// entière (voir CircuitCatalog).
    /// </summary>
    public enum EnvironmentZone
    {
        Village = 0,          // maisons illuminées, marché, sapin géant
        PineForest = 1,       // forêt de sapins décorés, cerf, étang gelé
        Station = 2,          // gare de Noël : quais, horloge, wagons
        FrozenLakeBridge = 3, // pont sur lac gelé, icebergs, château lointain
        IceTunnel = 4,        // tunnel de glace et guirlandes
        CastleApproach = 5,   // abords du château de glace, bannières, piliers
        NeonDistrict = 6,     // touche Métropole néon (Zia) : enseignes, tours
        JungleRuins = 7,      // touche Jungle mystérieuse (Kai) : temple, lianes
        CandyDesert = 8,      // touche Désert doré/candy (Amira) : dunes, pyramides
    }

    /// <summary>Type de précipitations d'un profil météo. La neige est
    /// réservée aux circuits/zones neige (décision V2.0) : aucun effet
    /// neige global et permanent.</summary>
    public enum PrecipitationType
    {
        None = 0,
        Snow = 1,     // glace + village uniquement (règle absolue V2.0)
        Rain = 2,     // jungle, ville futuriste, île (averses)
        Sand = 3,     // désert : vent de sable
        Sparks = 4,   // étincelles néon (accent)
        Pollen = 5,   // pollen/lucioles (accent)
        Leaves = 6,   // forêt enchantée : feuilles + brume
        Ash = 7,      // volcan : cendres + braises
        Mist = 8,     // montagnes : brouillard + vent
    }

    /// <summary>
    /// Profil météo pilotable d'une zone ou d'un circuit : consommé par
    /// les particules ambiantes des segments (TrackEnvironmentFactory),
    /// la neige ambiante globale (GameBootstrap) et l'overlay tempête
    /// (EnvironmentDirector). L'équipe circuits/météo V2.0 peut forcer
    /// un profil via EnvironmentZones.SetWeatherOverride sans toucher
    /// aux factories.
    /// </summary>
    public struct WeatherProfile
    {
        public PrecipitationType Precipitation;
        /// <summary>Intensité des précipitations 0..1 (échelle les débits).</summary>
        public float Intensity;
        /// <summary>Particules d'accent (lucioles, étincelles) 0..1.</summary>
        public float AccentIntensity;

        public bool HasSnow
        {
            get { return Precipitation == PrecipitationType.Snow && Intensity > 0.01f; }
        }
    }

    /// <summary>Palette d'ambiance d'une zone (fondu progressif entre zones).</summary>
    public struct EnvironmentZonePalette
    {
        public Color FogColor;
        public Color AmbientSkyColor;
        public Color AmbientEquatorColor;
        public Color AmbientGroundColor;
        public Color AccentColor;
        public float FogStartDistance;
        public float FogEndDistance;
    }

    /// <summary>
    /// Planificateur de zones : API pure (aucune allocation, aucun état)
    /// consommée par EnvironmentDirector (automatique) ou par un
    /// SegmentSpawner intégré manuellement.
    ///
    /// Modèle : une zone = 5 segments de 20 u = 100 m de course.
    /// Le segment d'indice 0 d'une zone est le segment d'entrée (portail
    /// thématique + mélange progressif des décors latéraux), les indices
    /// 1..4 déclinent la zone. La transition d'ambiance (fog/ambient)
    /// est fondue sur TransitionLength mètres centrés sur la frontière.
    ///
    /// INTÉGRATION MANUELLE (si le parent préfère piloter depuis
    /// SegmentSpawner plutôt que le directeur automatique) :
    ///   EnvironmentZones.ManualIntegration = true; // désactive le directeur
    ///   // au recyclage d'un slot, distanceCentre = distanceJoueur + slot.CenterZ
    ///   EnvironmentZone zone = EnvironmentZones.GetZoneForDistance(distanceCentre);
    ///   int index = EnvironmentZones.GetSegmentIndexInZone(distanceCentre);
    ///   GameObject decor = TrackEnvironmentFactory.CreateZoneSegment(
    ///       TrackId.IceKingdom, zone, index);
    ///   // chaque frame : fondu d'ambiance
    ///   EnvironmentZones.ApplyAmbienceForDistance(distanceJoueur);
    /// La clé de pool recommandée est (int)zone * 8 + index.
    /// </summary>
    public static class EnvironmentZones
    {
        public const int ZoneCount = 9; // zones déclarées (compatibilité)
        public const int SegmentsPerZone = 5;
        public const float SegmentLength = 20f;
        public const float ZoneLength = SegmentsPerZone * SegmentLength; // 100 m
        /// <summary>Longueur (m) du fondu d'ambiance centré sur une frontière.</summary>
        public const float TransitionLength = 38f;

        // Cycles internes des circuits à zones (variété dans le circuit).
        private static readonly EnvironmentZone[] IceCycle =
        {
            EnvironmentZone.CastleApproach, EnvironmentZone.IceTunnel,
            EnvironmentZone.FrozenLakeBridge, EnvironmentZone.PineForest,
        };
        private static readonly EnvironmentZone[] VillageCycle =
        {
            EnvironmentZone.Village, EnvironmentZone.Station,
            EnvironmentZone.PineForest,
        };

        /// <summary>
        /// Mettre à true AVANT le premier segment si SegmentSpawner pilote
        /// lui-même les zones : le EnvironmentDirector automatique se
        /// désactive alors complètement (aucun double pilotage).
        /// </summary>
        public static bool ManualIntegration;

        /// <summary>Ce circuit utilise-t-il des zones internes alternées ?
        /// (glace et village ; les 7 autres ont leurs variantes de segments).</summary>
        public static bool HasInternalZones(TrackId track)
        {
            return track == TrackId.IceKingdom || track == TrackId.ChristmasVillage;
        }

        private static EnvironmentZone[] CycleFor(TrackId track)
        {
            return track == TrackId.ChristmasVillage ? VillageCycle : IceCycle;
        }

        public static float CycleLengthFor(TrackId track)
        {
            return CycleFor(track).Length * ZoneLength;
        }

        /// <summary>Zone correspondant à une distance de course (mètres).</summary>
        public static EnvironmentZone GetZoneForDistance(float distance, TrackId track)
        {
            EnvironmentZone[] cycle = CycleFor(track);
            float pos = Mod(distance, cycle.Length * ZoneLength);
            int zone = Mathf.Clamp(Mathf.FloorToInt(pos / ZoneLength), 0, cycle.Length - 1);
            return cycle[zone];
        }

        /// <summary>Compatibilité : cycle du Royaume de glace.</summary>
        public static EnvironmentZone GetZoneForDistance(float distance)
        {
            return GetZoneForDistance(distance, TrackId.IceKingdom);
        }

        /// <summary>Zone précédente dans le cycle du circuit (transitions).</summary>
        public static EnvironmentZone GetPreviousZone(TrackId track, EnvironmentZone zone)
        {
            EnvironmentZone[] cycle = CycleFor(track);
            for (int i = 0; i < cycle.Length; i++)
                if (cycle[i] == zone)
                    return cycle[(i + cycle.Length - 1) % cycle.Length];
            return zone;
        }

        /// <summary>Compatibilité : précédente dans le cycle glace.</summary>
        public static EnvironmentZone GetPreviousZone(EnvironmentZone zone)
        {
            return GetPreviousZone(TrackId.IceKingdom, zone);
        }

        /// <summary>Zone suivante dans le cycle du circuit.</summary>
        public static EnvironmentZone GetNextZone(TrackId track, EnvironmentZone zone)
        {
            EnvironmentZone[] cycle = CycleFor(track);
            for (int i = 0; i < cycle.Length; i++)
                if (cycle[i] == zone)
                    return cycle[(i + 1) % cycle.Length];
            return zone;
        }

        /// <summary>
        /// Indice (0..SegmentsPerZone-1) du segment dont le CENTRE est à
        /// cette distance, à l'intérieur de sa zone. 0 = segment d'entrée.
        /// </summary>
        public static int GetSegmentIndexInZone(float distance)
        {
            float inZone = Mod(distance, ZoneLength);
            int index = Mathf.FloorToInt(inZone / SegmentLength);
            return Mathf.Clamp(index, 0, SegmentsPerZone - 1);
        }

        /// <summary>Clé de pool stable pour un décor de zone (circuit inclus :
        /// le même décor de forêt n'a pas la même météo/sol selon le circuit).</summary>
        public static int PoolKey(TrackId track, EnvironmentZone zone, int segmentIndexInZone)
        {
            return ((int)track * 16 + (int)zone) * 8
                + Mathf.Clamp(segmentIndexInZone, 0, SegmentsPerZone - 1);
        }

        /// <summary>Compatibilité : clé du Royaume de glace.</summary>
        public static int PoolKey(EnvironmentZone zone, int segmentIndexInZone)
        {
            return PoolKey(TrackId.IceKingdom, zone, segmentIndexInZone);
        }

        /// <summary>
        /// Fondu d'ambiance à une distance donnée : hors transition,
        /// from == to == zone courante et t = 0. Dans la fenêtre de
        /// TransitionLength centrée sur la frontière, t va de 0 à 1
        /// (smoothstep) entre la zone sortante et la zone entrante.
        /// </summary>
        public static void GetBlendForDistance(float distance, TrackId track,
            out EnvironmentZone from, out EnvironmentZone to, out float t)
        {
            EnvironmentZone[] cycle = CycleFor(track);
            float pos = Mod(distance, cycle.Length * ZoneLength);
            int zoneIndex = Mathf.Clamp(Mathf.FloorToInt(pos / ZoneLength), 0, cycle.Length - 1);
            float inZone = pos - zoneIndex * ZoneLength;
            float half = TransitionLength * 0.5f;
            if (inZone < half)
            {
                from = cycle[(zoneIndex + cycle.Length - 1) % cycle.Length];
                to = cycle[zoneIndex];
                float raw = (inZone + half) / TransitionLength;
                t = raw * raw * (3f - 2f * raw);
            }
            else if (inZone > ZoneLength - half)
            {
                from = cycle[zoneIndex];
                to = cycle[(zoneIndex + 1) % cycle.Length];
                float raw = (inZone - (ZoneLength - half)) / TransitionLength;
                t = raw * raw * (3f - 2f * raw);
            }
            else
            {
                from = to = cycle[zoneIndex];
                t = 0f;
            }
        }

        /// <summary>Compatibilité : cycle du Royaume de glace.</summary>
        public static void GetBlendForDistance(float distance,
            out EnvironmentZone from, out EnvironmentZone to, out float t)
        {
            GetBlendForDistance(distance, TrackId.IceKingdom, out from, out to, out t);
        }

        /// <summary>Palette d'ambiance d'une zone (valeurs constantes, sans allocation).</summary>
        public static EnvironmentZonePalette GetPalette(EnvironmentZone zone)
        {
            switch (zone)
            {
                case EnvironmentZone.PineForest:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x14304F),
                        AmbientSkyColor = new Color(0.24f, 0.40f, 0.66f),
                        AmbientEquatorColor = new Color(0.20f, 0.34f, 0.52f),
                        AmbientGroundColor = new Color(0.10f, 0.16f, 0.26f),
                        AccentColor = DesignSystem.SuccessGreen,
                        FogStartDistance = 24f, FogEndDistance = 88f,
                    };
                case EnvironmentZone.Station:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x27355C),
                        AmbientSkyColor = new Color(0.32f, 0.42f, 0.72f),
                        AmbientEquatorColor = new Color(0.38f, 0.36f, 0.50f),
                        AmbientGroundColor = new Color(0.16f, 0.15f, 0.24f),
                        AccentColor = DesignSystem.PremiumGold,
                        FogStartDistance = 26f, FogEndDistance = 92f,
                    };
                case EnvironmentZone.FrozenLakeBridge:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x2C5583),
                        AmbientSkyColor = new Color(0.38f, 0.55f, 0.88f),
                        AmbientEquatorColor = new Color(0.34f, 0.50f, 0.72f),
                        AmbientGroundColor = new Color(0.16f, 0.24f, 0.38f),
                        AccentColor = DesignSystem.ElectricCyan,
                        FogStartDistance = 30f, FogEndDistance = 105f,
                    };
                case EnvironmentZone.IceTunnel:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x163A63),
                        AmbientSkyColor = new Color(0.26f, 0.46f, 0.78f),
                        AmbientEquatorColor = new Color(0.22f, 0.40f, 0.62f),
                        AmbientGroundColor = new Color(0.10f, 0.18f, 0.32f),
                        AccentColor = DesignSystem.ElectricCyan,
                        FogStartDistance = 20f, FogEndDistance = 78f,
                    };
                case EnvironmentZone.CastleApproach:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x23477C),
                        AmbientSkyColor = new Color(0.34f, 0.50f, 0.86f),
                        AmbientEquatorColor = new Color(0.30f, 0.42f, 0.66f),
                        AmbientGroundColor = new Color(0.14f, 0.20f, 0.34f),
                        AccentColor = DesignSystem.CoralRed,
                        FogStartDistance = 28f, FogEndDistance = 100f,
                    };
                case EnvironmentZone.NeonDistrict:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x1D1040),
                        AmbientSkyColor = new Color(0.30f, 0.30f, 0.66f),
                        AmbientEquatorColor = new Color(0.36f, 0.24f, 0.52f),
                        AmbientGroundColor = new Color(0.12f, 0.10f, 0.24f),
                        AccentColor = DesignSystem.Hex(0xFF4FD8),
                        FogStartDistance = 24f, FogEndDistance = 90f,
                    };
                case EnvironmentZone.JungleRuins:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x0E3D2C),
                        AmbientSkyColor = new Color(0.28f, 0.48f, 0.52f),
                        AmbientEquatorColor = new Color(0.24f, 0.42f, 0.36f),
                        AmbientGroundColor = new Color(0.10f, 0.18f, 0.14f),
                        AccentColor = DesignSystem.SuccessGreen,
                        FogStartDistance = 22f, FogEndDistance = 84f,
                    };
                case EnvironmentZone.CandyDesert:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x4A2A52),
                        AmbientSkyColor = new Color(0.52f, 0.42f, 0.66f),
                        AmbientEquatorColor = new Color(0.54f, 0.38f, 0.42f),
                        AmbientGroundColor = new Color(0.28f, 0.18f, 0.16f),
                        AccentColor = DesignSystem.Hex(0xF97316),
                        FogStartDistance = 28f, FogEndDistance = 102f,
                    };
                default: // Village : nuit chaude, lueur des fenêtres
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x1E3A66),
                        AmbientSkyColor = new Color(0.30f, 0.44f, 0.80f),
                        AmbientEquatorColor = new Color(0.32f, 0.38f, 0.56f),
                        AmbientGroundColor = new Color(0.14f, 0.17f, 0.28f),
                        AccentColor = DesignSystem.PremiumGold,
                        FogStartDistance = 26f, FogEndDistance = 92f,
                    };
            }
        }

        /// <summary>Palette d'ambiance d'un circuit sans zones internes
        /// (fog + ambient propres : ciel/couleurs signature du circuit).</summary>
        public static EnvironmentZonePalette GetCircuitPalette(TrackId track)
        {
            switch (track)
            {
                case TrackId.EnchantedForest:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x143D38),
                        AmbientSkyColor = new Color(0.30f, 0.55f, 0.52f),
                        AmbientEquatorColor = new Color(0.24f, 0.46f, 0.38f),
                        AmbientGroundColor = new Color(0.10f, 0.20f, 0.14f),
                        AccentColor = DesignSystem.Hex(0x7CF2C8),
                        FogStartDistance = 18f, FogEndDistance = 76f, // brume proche
                    };
                case TrackId.GoldenDesert:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x8A4A3A),
                        AmbientSkyColor = new Color(0.62f, 0.48f, 0.62f),
                        AmbientEquatorColor = new Color(0.66f, 0.46f, 0.36f),
                        AmbientGroundColor = new Color(0.38f, 0.24f, 0.14f),
                        AccentColor = DesignSystem.Hex(0xF97316),
                        FogStartDistance = 30f, FogEndDistance = 110f,
                    };
                case TrackId.Jungle:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x0E3D2C),
                        AmbientSkyColor = new Color(0.32f, 0.54f, 0.52f),
                        AmbientEquatorColor = new Color(0.26f, 0.46f, 0.34f),
                        AmbientGroundColor = new Color(0.10f, 0.20f, 0.14f),
                        AccentColor = DesignSystem.SuccessGreen,
                        FogStartDistance = 22f, FogEndDistance = 86f,
                    };
                case TrackId.NeonCity:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x1D1040),
                        AmbientSkyColor = new Color(0.34f, 0.34f, 0.72f),
                        AmbientEquatorColor = new Color(0.40f, 0.26f, 0.56f),
                        AmbientGroundColor = new Color(0.12f, 0.10f, 0.26f),
                        AccentColor = DesignSystem.Hex(0xFF4FD8),
                        FogStartDistance = 24f, FogEndDistance = 94f,
                    };
                case TrackId.TropicalIsland:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x6FB8D8),
                        AmbientSkyColor = new Color(0.55f, 0.72f, 0.92f),
                        AmbientEquatorColor = new Color(0.52f, 0.68f, 0.72f),
                        AmbientGroundColor = new Color(0.36f, 0.34f, 0.24f),
                        AccentColor = DesignSystem.Hex(0xFF7A59),
                        FogStartDistance = 34f, FogEndDistance = 118f, // grand soleil, loin visible
                    };
                case TrackId.VolcanoKingdom:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x38181C),
                        AmbientSkyColor = new Color(0.46f, 0.30f, 0.34f),
                        AmbientEquatorColor = new Color(0.48f, 0.26f, 0.20f),
                        AmbientGroundColor = new Color(0.20f, 0.10f, 0.10f),
                        AccentColor = DesignSystem.Hex(0xFF5A2A),
                        FogStartDistance = 20f, FogEndDistance = 84f,
                    };
                case TrackId.FantasyMountains:
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x42557E),
                        AmbientSkyColor = new Color(0.46f, 0.58f, 0.88f),
                        AmbientEquatorColor = new Color(0.40f, 0.50f, 0.68f),
                        AmbientGroundColor = new Color(0.20f, 0.24f, 0.30f),
                        AccentColor = DesignSystem.Hex(0x8FE3FF),
                        FogStartDistance = 26f, FogEndDistance = 102f, // brouillard d'altitude
                    };
                case TrackId.Paris: // crépuscule doré : brume rosée, ambiant chaud
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x8A5A6E),
                        AmbientSkyColor = new Color(0.62f, 0.46f, 0.62f),
                        AmbientEquatorColor = new Color(0.66f, 0.46f, 0.38f),
                        AmbientGroundColor = new Color(0.30f, 0.20f, 0.18f),
                        AccentColor = DesignSystem.PremiumGold,
                        FogStartDistance = 30f, FogEndDistance = 112f, // Tour lisible au loin
                    };
                case TrackId.NewYork: // jour bleuté : air clair, ambiant froid lumineux
                    return new EnvironmentZonePalette
                    {
                        FogColor = DesignSystem.Hex(0x8FB8D8),
                        AmbientSkyColor = new Color(0.56f, 0.70f, 0.94f),
                        AmbientEquatorColor = new Color(0.52f, 0.62f, 0.78f),
                        AmbientGroundColor = new Color(0.28f, 0.30f, 0.36f),
                        AccentColor = DesignSystem.Hex(0xFFC61A),
                        FogStartDistance = 34f, FogEndDistance = 120f, // canyon d'avenue dégagé
                    };
                default: // circuits à zones : palette de la zone d'entrée
                    return GetPalette(track == TrackId.ChristmasVillage
                        ? EnvironmentZone.Village : EnvironmentZone.CastleApproach);
            }
        }

        private static void ApplyPalette(EnvironmentZonePalette palette)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = palette.FogColor;
            RenderSettings.fogStartDistance = palette.FogStartDistance;
            RenderSettings.fogEndDistance = palette.FogEndDistance;
            RenderSettings.ambientSkyColor = palette.AmbientSkyColor;
            RenderSettings.ambientEquatorColor = palette.AmbientEquatorColor;
            RenderSettings.ambientGroundColor = palette.AmbientGroundColor;
        }

        /// <summary>
        /// Applique l'ambiance (fog + ambient) du circuit à la distance du
        /// joueur : fondu entre zones internes (glace/village) ou palette
        /// signature du circuit. Chaque frame, aucune allocation.
        /// </summary>
        public static void ApplyAmbienceForDistance(float distance, TrackId track)
        {
            if (!HasInternalZones(track))
            {
                ApplyPalette(GetCircuitPalette(track));
                return;
            }
            EnvironmentZone from, to;
            float t;
            GetBlendForDistance(distance, track, out from, out to, out t);
            EnvironmentZonePalette a = GetPalette(from);
            EnvironmentZonePalette b = GetPalette(to);
            ApplyPalette(new EnvironmentZonePalette
            {
                FogColor = Color.Lerp(a.FogColor, b.FogColor, t),
                AmbientSkyColor = Color.Lerp(a.AmbientSkyColor, b.AmbientSkyColor, t),
                AmbientEquatorColor = Color.Lerp(a.AmbientEquatorColor, b.AmbientEquatorColor, t),
                AmbientGroundColor = Color.Lerp(a.AmbientGroundColor, b.AmbientGroundColor, t),
                AccentColor = Color.Lerp(a.AccentColor, b.AccentColor, t),
                FogStartDistance = Mathf.Lerp(a.FogStartDistance, b.FogStartDistance, t),
                FogEndDistance = Mathf.Lerp(a.FogEndDistance, b.FogEndDistance, t),
            });
        }

        /// <summary>Compatibilité : ambiance du Royaume de glace.</summary>
        public static void ApplyAmbienceForDistance(float distance)
        {
            ApplyAmbienceForDistance(distance, TrackId.IceKingdom);
        }

        // ---------- météo pilotable (V2.0) ----------
        private static WeatherProfile? _weatherOverride;
        private static TrackId? _weatherOverrideTrack;

        /// <summary>Force la météo d'un circuit (outils/tests).
        /// Passer null pour revenir aux profils par défaut. V4 : même
        /// l'override est sanitizé par la règle neige stricte — aucun
        /// outil ne peut mettre de neige hors glace/village.</summary>
        public static void SetWeatherOverride(TrackId track, WeatherProfile? profile)
        {
            _weatherOverride = profile.HasValue
                ? SanitizeSnow(track, profile.Value) : profile;
            _weatherOverrideTrack = profile.HasValue ? track : (TrackId?)null;
        }

        /// <summary>
        /// RÈGLE NEIGE STRICTE V4 (Mustapha) : la neige n'existe QUE sur
        /// le Royaume de glace et le Village de Noël. Tout profil Snow
        /// demandé pour un autre circuit — mode OWNER, override outil,
        /// zone interne — est remplacé par la météo signature du circuit
        /// (pluie, sable, cendres...), jamais par de la neige. Point de
        /// passage unique : GetTrackWeather/GetZoneWeather/override.
        /// </summary>
        public static WeatherProfile SanitizeSnow(TrackId track, WeatherProfile profile)
        {
            if (profile.Precipitation == PrecipitationType.Snow
                && !CircuitCatalog.SnowAllowed(track))
            {
                WeatherProfile signature = CircuitCatalog.BaseWeather(track);
                profile.Precipitation = signature.Precipitation;
                profile.Intensity = Mathf.Max(profile.Intensity, signature.Intensity);
            }
            return profile;
        }

        /// <summary>
        /// Météo effective d'un circuit : profil signature (CircuitCatalog)
        /// modulé par les toggles OWNER (WeatherEnabled / WeatherMode lus
        /// via les délégués CircuitCatalog branchés sur OwnerOverrides).
        /// RÈGLE ABSOLUE V4 : la neige n'existe que sur glace et village,
        /// SANS exception — un mode Snow OWNER sur un autre circuit est
        /// sanitizé en météo signature du circuit (SanitizeSnow).
        /// </summary>
        public static WeatherProfile GetTrackWeather(TrackId track)
        {
            if (_weatherOverride.HasValue &&
                _weatherOverrideTrack.HasValue &&
                _weatherOverrideTrack.Value == track)
                return _weatherOverride.Value;

            WeatherProfile profile = CircuitCatalog.BaseWeather(track);

            bool enabled = CircuitCatalog.OwnerWeatherEnabled == null
                || CircuitCatalog.OwnerWeatherEnabled(track);
            if (!enabled)
            {
                profile.Precipitation = PrecipitationType.None;
                profile.Intensity = 0f;
                profile.AccentIntensity = 0f;
                return profile;
            }

            int mode = CircuitCatalog.OwnerWeatherMode != null
                ? CircuitCatalog.OwnerWeatherMode(track) : 0;
            switch (mode)
            {
                case 1: // Clear : ciel dégagé, accent seul
                    profile.Precipitation = PrecipitationType.None;
                    profile.Intensity = 0f;
                    break;
                case 2: // Snow demandé : honoré sur glace/village,
                    // sanitizé en signature ailleurs (règle stricte V4).
                    profile.Precipitation = PrecipitationType.Snow;
                    profile.Intensity = Mathf.Max(profile.Intensity, 0.8f);
                    break;
                case 3: // Rain
                    profile.Precipitation = PrecipitationType.Rain;
                    profile.Intensity = Mathf.Max(profile.Intensity, 0.75f);
                    break;
                case 4: // Storm : précipitations signature renforcées
                    if (profile.Precipitation == PrecipitationType.None)
                        profile.Precipitation = PrecipitationType.Rain;
                    profile.Intensity = 1.25f;
                    break;
                case 5: // Fog
                    profile.Precipitation = PrecipitationType.Mist;
                    profile.Intensity = Mathf.Max(profile.Intensity, 0.9f);
                    break;
                // 0 Auto : profil signature inchangé
            }
            return SanitizeSnow(track, profile);
        }

        /// <summary>
        /// Météo effective à une distance donnée : applique le facteur
        /// d'occasion (neige du village / averses de l'île par périodes).
        /// </summary>
        public static WeatherProfile GetTrackWeatherAt(TrackId track, float distance)
        {
            WeatherProfile profile = GetTrackWeather(track);
            float factor = CircuitCatalog.OccasionalFactor(track, distance);
            // Un forçage OWNER explicite n'est pas modulé par l'occasion.
            int mode = CircuitCatalog.OwnerWeatherMode != null
                ? CircuitCatalog.OwnerWeatherMode(track) : 0;
            if (mode == 0) profile.Intensity *= factor;
            return profile;
        }

        /// <summary>
        /// Météo d'une zone interne. Glace : neige (atténuée dans le tunnel).
        /// Village : neige occasionnelle légère. Les anciennes zones
        /// néon/jungle/désert gardent leur météo sans neige.
        /// </summary>
        public static WeatherProfile GetZoneWeather(TrackId track, EnvironmentZone zone)
        {
            WeatherProfile circuit = GetTrackWeather(track);
            // Toggles OWNER / forçage : la zone suit le circuit.
            int mode = CircuitCatalog.OwnerWeatherMode != null
                ? CircuitCatalog.OwnerWeatherMode(track) : 0;
            bool enabled = CircuitCatalog.OwnerWeatherEnabled == null
                || CircuitCatalog.OwnerWeatherEnabled(track);
            if (!enabled || mode != 0) return circuit;
            if (_weatherOverride.HasValue &&
                _weatherOverrideTrack.HasValue &&
                _weatherOverrideTrack.Value == track)
                return circuit;

            switch (zone)
            {
                case EnvironmentZone.NeonDistrict:
                    return SanitizeSnow(track, new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Rain,
                        Intensity = 0.8f, AccentIntensity = 0.9f,
                    });
                case EnvironmentZone.JungleRuins:
                    return SanitizeSnow(track, new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Rain,
                        Intensity = 0.9f, AccentIntensity = 0.8f,
                    });
                case EnvironmentZone.CandyDesert:
                    return SanitizeSnow(track, new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Sand,
                        Intensity = 1f, AccentIntensity = 0.5f,
                    });
                case EnvironmentZone.IceTunnel:
                    // Neige de tunnel uniquement si le circuit l'autorise
                    // (glace) : sanitizé sinon, règle stricte V4.
                    return SanitizeSnow(track, new WeatherProfile
                    {
                        Precipitation = PrecipitationType.Snow,
                        Intensity = 0.35f, AccentIntensity = 1.2f,
                    });
                default:
                    // Zones neige : profil du circuit (village = occasionnel
                    // léger, glace = permanent plein).
                    return circuit;
            }
        }

        /// <summary>Compatibilité : zone du Royaume de glace.</summary>
        public static WeatherProfile GetZoneWeather(EnvironmentZone zone)
        {
            return GetZoneWeather(TrackId.IceKingdom, zone);
        }

        private static float Mod(float value, float modulus)
        {
            float r = value % modulus;
            return r < 0f ? r + modulus : r;
        }
    }
}
