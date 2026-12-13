using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Zones du monde de Noël (circuit Royaume de glace) qui alternent au
    /// fil de la course. Ordre fixe et lisible, pensé comme un voyage :
    /// village → forêt → gare → pont sur lac gelé → tunnel de glace →
    /// abords du château → retour au village, etc.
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
        public const int ZoneCount = 9; // 6 zones glace/Noël + 3 touches des autres univers
        public const int SegmentsPerZone = 5;
        public const float SegmentLength = 20f;
        public const float ZoneLength = SegmentsPerZone * SegmentLength; // 100 m
        public const float CycleLength = ZoneCount * ZoneLength;          // 900 m (glace dominante : 600/900)
        /// <summary>Longueur (m) du fondu d'ambiance centré sur une frontière.</summary>
        public const float TransitionLength = 38f;

        /// <summary>
        /// Mettre à true AVANT le premier segment si SegmentSpawner pilote
        /// lui-même les zones : le EnvironmentDirector automatique se
        /// désactive alors complètement (aucun double pilotage).
        /// </summary>
        public static bool ManualIntegration;

        /// <summary>Zone correspondant à une distance de course (mètres).</summary>
        public static EnvironmentZone GetZoneForDistance(float distance)
        {
            float cycle = Mod(distance, CycleLength);
            int zone = Mathf.Clamp(Mathf.FloorToInt(cycle / ZoneLength), 0, ZoneCount - 1);
            return (EnvironmentZone)zone;
        }

        /// <summary>Zone précédente dans le cycle (pour les transitions).</summary>
        public static EnvironmentZone GetPreviousZone(EnvironmentZone zone)
        {
            return (EnvironmentZone)(((int)zone + ZoneCount - 1) % ZoneCount);
        }

        /// <summary>Zone suivante dans le cycle.</summary>
        public static EnvironmentZone GetNextZone(EnvironmentZone zone)
        {
            return (EnvironmentZone)(((int)zone + 1) % ZoneCount);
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

        /// <summary>Clé de pool stable pour un décor de zone.</summary>
        public static int PoolKey(EnvironmentZone zone, int segmentIndexInZone)
        {
            return (int)zone * 8 + Mathf.Clamp(segmentIndexInZone, 0, SegmentsPerZone - 1);
        }

        /// <summary>
        /// Fondu d'ambiance à une distance donnée : hors transition,
        /// from == to == zone courante et t = 0. Dans la fenêtre de
        /// TransitionLength centrée sur la frontière, t va de 0 à 1
        /// (smoothstep) entre la zone sortante et la zone entrante.
        /// </summary>
        public static void GetBlendForDistance(float distance,
            out EnvironmentZone from, out EnvironmentZone to, out float t)
        {
            float cycle = Mod(distance, CycleLength);
            int zoneIndex = Mathf.Clamp(Mathf.FloorToInt(cycle / ZoneLength), 0, ZoneCount - 1);
            float inZone = cycle - zoneIndex * ZoneLength;
            float half = TransitionLength * 0.5f;
            if (inZone < half)
            {
                // Juste après une frontière : on finit de fondre depuis la zone précédente.
                from = (EnvironmentZone)((zoneIndex + ZoneCount - 1) % ZoneCount);
                to = (EnvironmentZone)zoneIndex;
                float raw = (inZone + half) / TransitionLength;
                t = raw * raw * (3f - 2f * raw);
            }
            else if (inZone > ZoneLength - half)
            {
                // Juste avant la frontière suivante : on commence le fondu.
                from = (EnvironmentZone)zoneIndex;
                to = (EnvironmentZone)((zoneIndex + 1) % ZoneCount);
                float raw = (inZone - (ZoneLength - half)) / TransitionLength;
                t = raw * raw * (3f - 2f * raw);
            }
            else
            {
                from = to = (EnvironmentZone)zoneIndex;
                t = 0f;
            }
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

        /// <summary>
        /// Applique le fondu d'ambiance (fog + ambient) pour la distance du
        /// joueur. À appeler chaque frame par le pilote (directeur ou
        /// spawner intégré). Aucune allocation.
        /// </summary>
        public static void ApplyAmbienceForDistance(float distance)
        {
            EnvironmentZone from, to;
            float t;
            GetBlendForDistance(distance, out from, out to, out t);
            EnvironmentZonePalette a = GetPalette(from);
            EnvironmentZonePalette b = GetPalette(to);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(a.FogColor, b.FogColor, t);
            RenderSettings.fogStartDistance = Mathf.Lerp(a.FogStartDistance, b.FogStartDistance, t);
            RenderSettings.fogEndDistance = Mathf.Lerp(a.FogEndDistance, b.FogEndDistance, t);
            RenderSettings.ambientSkyColor = Color.Lerp(a.AmbientSkyColor, b.AmbientSkyColor, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.AmbientEquatorColor, b.AmbientEquatorColor, t);
            RenderSettings.ambientGroundColor = Color.Lerp(a.AmbientGroundColor, b.AmbientGroundColor, t);
        }

        private static float Mod(float value, float modulus)
        {
            float r = value % modulus;
            return r < 0f ? r + modulus : r;
        }
    }
}
