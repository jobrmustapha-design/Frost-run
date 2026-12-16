using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Segments de piste procéduraux de 20 unités (Z de -10 à +10, origine au centre).
    /// 3 voies, largeur de voie 2,2 (x = -2,2 / 0 / +2,2). Aucun collider.
    /// PRIORITÉ : Royaume de glace premium — piste en glace texturée
    /// procédurale (voies polies, traces de glisse, gloss/normales), profondeur
    /// en couches (forêt silhouette fusionnée, montagnes), chalets/lampadaires/
    /// arches très émissifs pour le bloom, neige dense + lucioles dorées.
    /// Budget : ~390-410 renderers/segment glace (contre ~650-720 avant),
    /// matériaux et textures cachés partagés, aucune allocation par frame.
    /// Néon / Jungle / Désert : silhouettes propres, à développer ensuite.
    /// Variantes 0..3 déterministes (même variante = même segment, recyclage propre).
    /// Ciel / fog / soleil : gérés par le bootstrap via GameCatalog.
    /// </summary>
    public static partial class TrackEnvironmentFactory
    {
        public const float SegmentLength = 20f;
        public const float LaneWidth = 2.2f;

        public static float LaneX(int lane) { return Mathf.Clamp(lane, -1, 1) * LaneWidth; }

        // Animateur du segment en cours de construction (construction
        // mono-thread uniquement ; remis à null après scellage).
        private static EnvironmentAnimator _currentAnimator;

        /// <summary>Enregistre un objet animé du segment en construction.</summary>
        private static void RegisterAnim(Transform target, EnvironmentAnimMode mode,
            float phase = 0f, float amplitude = 1f, float speed = 1f)
        {
            if (_currentAnimator != null)
                _currentAnimator.Register(target, mode, phase, amplitude, speed);
        }

        /// <summary>
        /// API historique (SegmentSpawner actuel, variantes 0..3) : sur le
        /// Royaume de glace, chaque variante devient une zone différente
        /// (village / forêt / gare / château) — l'alternance existe donc
        /// même sans le directeur de zones.
        /// </summary>
        public static GameObject CreateSegment(TrackId track, int variant)
        {
            variant = ((variant % 4) + 4) % 4;
            if (track == TrackId.IceKingdom)
            {
                EnvironmentZone[] legacy =
                {
                    EnvironmentZone.CastleApproach, EnvironmentZone.IceTunnel,
                    EnvironmentZone.FrozenLakeBridge, EnvironmentZone.PineForest,
                };
                return CreateZoneSegment(track, legacy[variant], variant + 1);
            }
            if (track == TrackId.ChristmasVillage)
            {
                EnvironmentZone[] legacy =
                {
                    EnvironmentZone.Village, EnvironmentZone.Station,
                    EnvironmentZone.PineForest, EnvironmentZone.Village,
                };
                return CreateZoneSegment(track, legacy[variant], variant + 1);
            }
            GameObject root = new GameObject("Segment_" + track + "_" + variant);
            Transform t = root.transform;
            System.Random rng = new System.Random(1234 + (int)track * 977 + variant * 131);
            _currentAnimator = root.AddComponent<EnvironmentAnimator>();
            BuildGroundAndTrack(t, track, EnvironmentZone.Village);
            switch (track)
            {
                case TrackId.NeonCity: BuildNeonProps(t, variant, rng); break;
                case TrackId.Jungle: BuildJungleProps(t, variant, rng); break;
                case TrackId.GoldenDesert: BuildDesertProps(t, variant, rng); break;
                case TrackId.EnchantedForest: BuildEnchantedForestProps(t, variant, rng); break;
                case TrackId.TropicalIsland: BuildTropicalIslandProps(t, variant, rng); break;
                case TrackId.VolcanoKingdom: BuildVolcanoProps(t, variant, rng); break;
                case TrackId.FantasyMountains: BuildFantasyMountainProps(t, variant, rng); break;
                case TrackId.Paris: BuildParisProps(t, variant, rng); break;
                case TrackId.NewYork: BuildNewYorkProps(t, variant, rng); break;
            }
            if (track != TrackId.Paris && track != TrackId.NewYork)
                BuildCircuitBackdrop(t, track, variant);
            BuildAmbientParticles(t, track, EnvironmentZone.Village, variant);
            LogMergeStats(root.name,
                EnvironmentMeshMerger.MergeStaticDecor(root, MergeOptions.Decor));
            _currentAnimator.Seal();
            _currentAnimator = null;
            return root;
        }

        /// <summary>
        /// API ZONES (cible) : construit le décor complet d'un segment de
        /// la zone donnée. segmentIndexInZone 0..4 (0 = entrée de zone :
        /// portail + transition douce depuis la zone précédente).
        /// Déterministe : même (zone, index) = même segment (pool propre).
        /// </summary>
        public static GameObject CreateZoneSegment(TrackId track,
            EnvironmentZone zone, int segmentIndexInZone)
        {
            int index = Mathf.Clamp(segmentIndexInZone, 0, EnvironmentZones.SegmentsPerZone - 1);
            if (!EnvironmentZones.HasInternalZones(track))
                return CreateSegment(track, index % 4);
            GameObject root = new GameObject("Segment_" + zone + "_" + index);
            Transform t = root.transform;
            System.Random rng = new System.Random(7001 + (int)zone * 1313 + index * 197);
            _currentAnimator = root.AddComponent<EnvironmentAnimator>();
            BuildGroundAndTrack(t, track, zone);
            BuildZone(t, track, zone, index, rng);
            BuildAmbientParticles(t, track, zone, index);
            LogMergeStats(root.name,
                EnvironmentMeshMerger.MergeStaticDecor(root, MergeOptions.Decor));
            _currentAnimator.Seal();
            _currentAnimator = null;
            return root;
        }

        /// <summary>
        /// Construit directement le segment correspondant à une distance
        /// de course (centre du segment) : raccourci pour un spawner qui
        /// connaît la distance mais pas encore les zones.
        /// </summary>
        public static GameObject CreateSegmentAtDistance(TrackId track, float distanceAtSegmentCenter)
        {
            return CreateZoneSegment(track,
                EnvironmentZones.GetZoneForDistance(distanceAtSegmentCenter, track),
                EnvironmentZones.GetSegmentIndexInZone(distanceAtSegmentCenter));
        }

        /// <summary>Matière de sol par circuit (3.1).</summary>
        private static Material GroundSurface(TrackId track, Color color)
        {
            switch (track)
            {
                case TrackId.NeonCity:
                    return MaterialLibrary.GetStone(color, 0f, 0.78f);
                case TrackId.Jungle:
                case TrackId.EnchantedForest:
                case TrackId.FantasyMountains:
                    return MaterialLibrary.GetGrass(color);
                case TrackId.GoldenDesert:
                case TrackId.TropicalIsland:
                    return MaterialLibrary.GetSand(color);
                case TrackId.VolcanoKingdom:
                case TrackId.Paris:   // pavés / trottoirs pierre
                case TrackId.NewYork: // trottoirs béton
                    return MaterialLibrary.GetStone(color);
                default:
                    return PrimitiveBuilder.Mat(color);
            }
        }

        /// <summary>Matière de piste par circuit (3.1) : rue néon
        /// mouillée quasi miroir, chemin de terre, dalles de pierre,
        /// sable tassé, basalte.</summary>
        private static Material TrackBedSurface(TrackId track, Color color)
        {
            switch (track)
            {
                case TrackId.NeonCity:
                    return MaterialLibrary.GetStone(color, 0f, 0.90f);
                case TrackId.Jungle:
                    return MaterialLibrary.GetSand(color, 0f, 0.34f);
                case TrackId.EnchantedForest:
                case TrackId.FantasyMountains:
                case TrackId.VolcanoKingdom:
                    return MaterialLibrary.GetStone(color, 0f, 0.42f);
                case TrackId.Paris:   // pavés polis par le crépuscule
                    return MaterialLibrary.GetStone(color, 0f, 0.62f);
                case TrackId.NewYork: // asphalte d'avenue
                    return MaterialLibrary.GetStone(color, 0f, 0.48f);
                case TrackId.GoldenDesert:
                case TrackId.TropicalIsland:
                    return MaterialLibrary.GetSand(color, 0f, 0.38f);
                default:
                    return PrimitiveBuilder.Mat(color);
            }
        }

        // ---------- sol + piste 3 voies (commun, reskiné) ----------
        // Glace premium : texture procédurale cachée (albédo + gloss + normales),
        // tuile de 5 unités le long de Z (répétée 4x par segment), voies polies
        // sombres, traces de glisse, givre entre voies, neige aux bords,
        // tirets dorés incrustés, fissures et étincelles. Remplace ~25 micro-meshes.
        private static void BuildGroundAndTrack(Transform t, TrackId track, EnvironmentZone zone)
        {
            TrackDefinition def = GameCatalog.Track(track);
            // Village de Noël : même sol neige/glace que le Royaume de glace
            // (rue gelée du marché), lignes dorées pour le distinguer.
            bool ice = track == TrackId.IceKingdom || track == TrackId.ChristmasVillage;
            bool village = track == TrackId.ChristmasVillage;
            // P1 LISIBILITÉ (retour gameplay : route/côtés/obstacles
            // mêmes couleurs). Palette de lecture par circuit, locale à
            // la piste (GameCatalog inchangé) : chaussée éclaircie et
            // saturée, sol/bas-côtés assombris, séparations de voies
            // larges et émissives, bordure d'edge saturée, blocs de
            // bordure alternés clair/saturé. Sur les chaussées très
            // claires (désert/île) les marquages passent en foncé.
            Color bedColor;
            Color groundColor;
            Color laneColor;
            Color edgeColor;
            Color curbColor;
            Color curbAltColor;
            switch (track)
            {
                case TrackId.NeonCity:
                    groundColor = PrimitiveBuilder.Hex(0x0E1428);
                    bedColor = PrimitiveBuilder.Hex(0x33427A);
                    laneColor = PrimitiveBuilder.Hex(0x8FF6FF);
                    edgeColor = PrimitiveBuilder.Hex(0xFF4FD8);
                    curbColor = PrimitiveBuilder.Hex(0xE8F2FF);
                    curbAltColor = PrimitiveBuilder.Hex(0xD81B7A); break;
                case TrackId.Jungle:
                    groundColor = PrimitiveBuilder.Hex(0x1B4426);
                    bedColor = PrimitiveBuilder.Hex(0xC79E5F);
                    laneColor = PrimitiveBuilder.Hex(0xFFF6D8);
                    edgeColor = PrimitiveBuilder.Hex(0xC93A12);
                    curbColor = PrimitiveBuilder.Hex(0xF2E8D8);
                    curbAltColor = PrimitiveBuilder.Hex(0x14532D); break;
                case TrackId.GoldenDesert:
                    groundColor = PrimitiveBuilder.Hex(0xB97E33);
                    bedColor = PrimitiveBuilder.Hex(0xF2D38A);
                    laneColor = PrimitiveBuilder.Hex(0x7A3E0E);
                    edgeColor = PrimitiveBuilder.Hex(0x0B6E7E);
                    curbColor = PrimitiveBuilder.Hex(0xFFF3D6);
                    curbAltColor = PrimitiveBuilder.Hex(0xB91C2E); break;
                case TrackId.EnchantedForest:
                    groundColor = PrimitiveBuilder.Hex(0x112E20);
                    bedColor = PrimitiveBuilder.Hex(0x64845A);
                    laneColor = PrimitiveBuilder.Hex(0xD8FFE8);
                    edgeColor = PrimitiveBuilder.Hex(0xC39BFF);
                    curbColor = PrimitiveBuilder.Hex(0xF1E9FF);
                    curbAltColor = PrimitiveBuilder.Hex(0x1E3A2A); break;
                case TrackId.TropicalIsland:
                    groundColor = PrimitiveBuilder.Hex(0xBE9A52);
                    bedColor = PrimitiveBuilder.Hex(0xF7E3AC);
                    laneColor = PrimitiveBuilder.Hex(0x0B5E6E);
                    edgeColor = PrimitiveBuilder.Hex(0xFF4A2E);
                    curbColor = PrimitiveBuilder.Hex(0xFFF7E0);
                    curbAltColor = PrimitiveBuilder.Hex(0x0B6E7E); break;
                case TrackId.VolcanoKingdom:
                    groundColor = PrimitiveBuilder.Hex(0x1E1418);
                    bedColor = PrimitiveBuilder.Hex(0x75525C);
                    laneColor = PrimitiveBuilder.Hex(0xFFD166);
                    edgeColor = PrimitiveBuilder.Hex(0xFF5A2A);
                    curbColor = PrimitiveBuilder.Hex(0xF2E8D8);
                    curbAltColor = PrimitiveBuilder.Hex(0x8A1E0E); break;
                case TrackId.FantasyMountains:
                    groundColor = PrimitiveBuilder.Hex(0x42503C);
                    bedColor = PrimitiveBuilder.Hex(0x8296AC);
                    laneColor = PrimitiveBuilder.Hex(0xFFF3C4);
                    edgeColor = PrimitiveBuilder.Hex(0xE85D04);
                    curbColor = PrimitiveBuilder.Hex(0xF1F5F9);
                    curbAltColor = PrimitiveBuilder.Hex(0x2E3E52); break;
                case TrackId.Paris:
                    groundColor = PrimitiveBuilder.Hex(0x453A34);
                    bedColor = PrimitiveBuilder.Hex(0xAE9276);
                    laneColor = PrimitiveBuilder.Hex(0xFFF0C4);
                    edgeColor = PrimitiveBuilder.Hex(0xC62839);
                    curbColor = PrimitiveBuilder.Hex(0xF5EEDD);
                    curbAltColor = PrimitiveBuilder.Hex(0xA8323E); break;
                case TrackId.NewYork:
                    groundColor = PrimitiveBuilder.Hex(0x323B46);
                    bedColor = PrimitiveBuilder.Hex(0x707C8E);
                    laneColor = PrimitiveBuilder.Hex(0xFFFFFF);
                    edgeColor = PrimitiveBuilder.Hex(0xFFC61A);
                    curbColor = PrimitiveBuilder.Hex(0xFFC61A);
                    curbAltColor = PrimitiveBuilder.Hex(0x1E293B); break;
                default: // glace + village (texture glace, cf. plus bas)
                    groundColor = def.GroundColor;
                    bedColor = PrimitiveBuilder.Hex(0x8FC9F0);
                    laneColor = village ? DesignSystem.PremiumGold
                        : PrimitiveBuilder.Hex(0xBDEFFF);
                    edgeColor = DesignSystem.CoralRed;
                    curbColor = DesignSystem.SoftWhite;
                    curbAltColor = PrimitiveBuilder.Hex(0xC93A47); break;
            }
            // Sol large + piste surélevée dont le dessus est exactement y = 0.
            // Glace : neige texturée (étincelles, ombres bleues) au sol et bas-côtés.
            // Reskin par zone (touches des 4 univers) : la piste 3 voies
            // reste identique et lisible, seuls sol/bas-côtés/lignes changent.
            bool neonZone = track == TrackId.IceKingdom && zone == EnvironmentZone.NeonDistrict;
            bool jungleZone = track == TrackId.IceKingdom && zone == EnvironmentZone.JungleRuins;
            bool desertZone = track == TrackId.IceKingdom && zone == EnvironmentZone.CandyDesert;
            bool lakeZone = track == TrackId.IceKingdom && zone == EnvironmentZone.FrozenLakeBridge;
            // 3.1 : chaque circuit a une vraie matière de sol/piste
            // (herbe, sable, pierre mouillée...) au lieu d'un aplat
            // micro-grainé — c'est la plus grande surface de l'écran.
            Material groundMat = !ice ? GroundSurface(track, groundColor)
                : neonZone ? MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x141B33), 0.55f)
                : jungleZone ? PrimitiveBuilder.MatHex(0x1E5B34)
                : desertZone ? PrimitiveBuilder.MatHex(0xE3AC55)
                : lakeZone ? MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x5FA8D8), 0.10f)
                : SnowGroundMaterial(false);
            PrimitiveBuilder.Box(t, "Ground", new Vector3(0f, -0.37f, 0f),
                new Vector3(34f, 0.50f, SegmentLength), groundMat, Vector3.zero, false);
            Color apronColor = groundColor * 0.88f;
            apronColor.a = 1f;
            Material apronMat = !ice ? GroundSurface(track, apronColor)
                : neonZone ? MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x1E2748), 0.70f)
                : jungleZone ? PrimitiveBuilder.MatHex(0x2F7A3E)
                : desertZone ? PrimitiveBuilder.MatHex(0xEFBE6B)
                : lakeZone ? MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x7FC2E8), 0.12f)
                : SnowGroundMaterial(true);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "Apron", new Vector3(side * 8.0f, -0.12f, 0f),
                    new Vector3(8.2f, 0.24f, SegmentLength), apronMat, Vector3.zero, false);
            }
            PrimitiveBuilder.Box(t, "TrackBed", new Vector3(0f, -0.12f, 0f),
                new Vector3(7.70f, 0.24f, SegmentLength),
                !ice ? TrackBedSurface(track, bedColor)
                : neonZone ? MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x10162E), 0.94f, 0f, 0.04f)
                : jungleZone ? MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x9A6B3F))
                : desertZone ? MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xF2C063), 0.42f)
                : IceTrackMaterial(), Vector3.zero, false);

            // Lignes de séparation de voies + bordures lumineuses (lisibles, pas criardes).
            Material laneLine = !ice ? MaterialLibrary.Get(laneColor, 1.15f)
                : village ? MaterialLibrary.Get(DesignSystem.PremiumGold, 1.0f)
                : neonZone ? MaterialLibrary.GetPulsing(DesignSystem.ElectricCyan, 0.1f, 1.5f, 2.6f, 0.30f)
                : jungleZone ? MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFE9A8), 0.9f)
                : desertZone ? MaterialLibrary.Get(PrimitiveBuilder.Hex(0x14532D), 0.55f)
                : MaterialLibrary.Get(PrimitiveBuilder.Hex(0xD6F4FF), 1.05f);
            Material edgeLine = !ice ? MaterialLibrary.Get(edgeColor, 1.15f)
                : neonZone ? MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFF4FD8), 0.6f, 1.7f, 2.6f, 0.30f)
                : jungleZone ? MaterialLibrary.Get(DesignSystem.PremiumGold, 1.0f)
                : desertZone ? MaterialLibrary.Get(DesignSystem.CoralRed, 0.95f)
                : MaterialLibrary.Get(DesignSystem.CoralRed, 1.25f);
            // Caniveau sombre entre edge et bordure : détache la
            // chaussée claire des bas-côtés sur tous les circuits.
            Material gutter = MaterialLibrary.GetSurface(
                Color.Lerp(groundColor, Color.black, 0.45f), 0.30f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "LaneLine", new Vector3(side * 1.1f, 0.016f, 0f),
                    new Vector3(0.27f, 0.040f, SegmentLength), laneLine, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "EdgeLine", new Vector3(side * 3.42f, 0.018f, 0f),
                    new Vector3(0.34f, 0.044f, SegmentLength), edgeLine, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "Gutter", new Vector3(side * 3.68f, 0.010f, 0f),
                    new Vector3(0.20f, 0.028f, SegmentLength), gutter, Vector3.zero, false);
            }
            if (!ice)
            {
                // Tirets centraux par voie (sensation de vitesse) — sur glace ils
                // sont incrustés dans la texture, aucun mesh supplémentaire.
                Material dash = MaterialLibrary.Get(laneColor, 0.95f);
                Material seam = MaterialLibrary.GetSurface(
                    Color.Lerp(bedColor, Color.black, 0.38f), 0.28f);
                // Teintes de voie alternées : chaque voie se lit comme
                // un couloir (centre plus clair, côtés plus soutenus).
                Material laneTintCenter = MaterialLibrary.GetSurface(
                    Color.Lerp(bedColor, Color.white, 0.13f), 0.45f);
                Material laneTintSide = MaterialLibrary.GetSurface(
                    Color.Lerp(bedColor, Color.black, 0.10f), 0.45f);
                for (int lane = -1; lane <= 1; lane++)
                    PrimitiveBuilder.Box(t, "LaneTint",
                        new Vector3(lane * LaneWidth, 0.004f, 0f),
                        new Vector3(1.94f, 0.012f, SegmentLength),
                        lane == 0 ? laneTintCenter : laneTintSide,
                        Vector3.zero, false);
                // Revêtement crédible : joints transversaux, plaques de
                // matière légèrement surélevées et marquages épais.
                for (int i = 0; i < 4; i++)
                {
                    float z = -7.5f + i * 5f;
                    PrimitiveBuilder.Box(t, "TrackSeam", new Vector3(0f, 0.008f, z + 2.5f),
                        new Vector3(7.55f, 0.018f, 0.10f), seam, Vector3.zero, false);
                    // (Plaques claires supprimées P1 : elles se
                    // confondaient avec obstacles/collectibles.)
                }
                for (int lane = -1; lane <= 1; lane++)
                    for (int i = 0; i < 4; i++)
                        PrimitiveBuilder.RoundedBox(t, "Dash",
                            new Vector3(lane * LaneWidth, 0.026f, -7.5f + i * 5f),
                            new Vector3(0.32f, 0.052f, 1.50f), 0.018f, dash,
                            Vector3.zero, false);
                // Bandes d'incrustation des bas-côtés + reflets de lumière
                // teintés par circuit : le sol n'est plus un aplat terne.
                bool vipTrack = track == TrackId.Paris || track == TrackId.NewYork;
                Material inlay = MaterialLibrary.GetSurface(
                    Color.Lerp(groundColor, edgeColor, 0.22f), 0.55f);
                for (int side = -1; side <= 1 && !vipTrack; side += 2)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float z = -5f + i * 10f;
                        PrimitiveBuilder.Box(t, "ApronInlay",
                            new Vector3(side * 6.1f, 0.012f, z),
                            new Vector3(2.6f, 0.024f, 0.34f), inlay,
                            Vector3.zero, false);
                        GameObject sheen = PrimitiveBuilder.Disc(t, "GroundSheen",
                            new Vector3(side * 5.6f, 0.016f, z + 2.6f), 1.65f, 0.012f,
                            MaterialLibrary.GetTransparent(new Color(
                                edgeColor.r, edgeColor.g,
                                edgeColor.b, 0.06f), 0.55f));
                        MeshRenderer sheenRenderer = sheen.GetComponent<MeshRenderer>();
                        if (sheenRenderer != null) sheenRenderer.sortingOrder = 1;
                    }
                }
                // Bordures volumétriques segmentées + accotement + réflecteurs,
                // comme sur la glace : plus de long aplat latéral.
                Material curbAccent = MaterialLibrary.Get(curbAltColor, 0.55f);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(t, "Shoulder",
                        new Vector3(side * 4.42f, 0.015f, 0f),
                        new Vector3(0.62f, 0.13f, SegmentLength), apronMat,
                        Vector3.zero, false);
                    for (int i = 0; i < 4; i++)
                    {
                        float z = -7.5f + i * 5f;
                        PrimitiveBuilder.RoundedBox(t, "CurbBlock",
                            new Vector3(side * 3.98f, 0.14f, z),
                            new Vector3(0.60f, 0.48f, 4.88f), 0.13f,
                            i % 2 == 0 ? MaterialLibrary.Get(curbColor, 0.35f) : curbAccent,
                            Vector3.zero, false);
                        SmallSphere(t, "CurbReflector",
                            new Vector3(side * 3.98f, 0.44f, z),
                            new Vector3(0.36f, 0.16f, 0.52f),
                            MaterialLibrary.Get(edgeColor, 1.5f),
                            Vector3.zero, false);
                    }
                }
                return;
            }

            if (neonZone || jungleZone || desertZone)
            {
                // Tirets lumineux par voie : sensation de vitesse (fusionnés).
                Material dashMat = neonZone
                    ? MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.15f)
                    : MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFF3C4), 0.65f);
                for (int lane = -1; lane <= 1; lane++)
                    for (int i = 0; i < 5; i++)
                        PrimitiveBuilder.Box(t, "SpeedDash",
                            new Vector3(lane * LaneWidth, 0.012f, -8f + i * 4f),
                            new Vector3(0.20f, 0.02f, 1.25f), dashMat, Vector3.zero, false);
            }

            // ---- Bordures sculptées : blocs arrondis rouge/blanc alternés,
            //      chapeau de neige continu (congère), bornes dorées. ----
            Material curbWhite = neonZone ? PrimitiveBuilder.MatHex(0x232B4D)
                : jungleZone ? MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x7A4E2A))
                : PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            Material curbRed = neonZone ? MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 0.9f)
                : jungleZone ? PrimitiveBuilder.MatHex(0x2F9E44)
                : desertZone ? MaterialLibrary.GetCandyStripe()
                : MaterialLibrary.Get(PrimitiveBuilder.Hex(0xD62839), 0.45f);
            Material driftSnow = neonZone ? PrimitiveBuilder.MatHex(0x1A2242)
                : jungleZone ? PrimitiveBuilder.MatHex(0x256B36)
                : desertZone ? PrimitiveBuilder.MatHex(0xF0BE68)
                : SnowGroundMaterial(true);
            Material goldBall = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.85f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    PrimitiveBuilder.RoundedBox(t, "CurbBlock",
                        new Vector3(side * 3.98f, 0.13f, -7.5f + i * 5f),
                        new Vector3(0.58f, 0.46f, 4.90f), 0.13f,
                        i % 2 == 0 ? curbWhite : curbRed, Vector3.zero, false);
                }
                for (int i = 0; i < 2; i++)
                {
                    // Congère longue aux extrémités rondes, ombre bleutée dessous.
                    PrimitiveBuilder.Sphere(t, "CurbDrift",
                        new Vector3(side * 4.50f, 0.02f, -5f + i * 10f),
                        new Vector3(0.85f, 0.38f, 9.4f), driftSnow, Vector3.zero, false);
                    // P1 : chapeau de neige réduit (il masquait
                    // l'alternance rouge/blanc des bordures).
                    PrimitiveBuilder.Sphere(t, "CurbSnowCap",
                        new Vector3(side * 4.12f, 0.30f, -5f + i * 10f),
                        new Vector3(0.34f, 0.14f, 9.2f), curbWhite, Vector3.zero, false);
                }
                for (int i = 0; i < 2; i++)
                {
                    float z = -7.5f + i * 10f;
                    PrimitiveBuilder.Cylinder(t, "CandyBollard", new Vector3(side * 4.18f, 0.28f, z),
                        0.10f, 0.56f, curbRed, Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "BollardTop", new Vector3(side * 4.18f, 0.64f, z),
                        0.20f, goldBall, Vector3.zero, false);
                }
                // Flaques de lumière chaude sous les lampadaires (faux halo au sol,
                // reflet doré sur la glace au premier plan).
                for (int i = 0; i < 2; i++)
                {
                    GameObject pool = PrimitiveBuilder.Disc(t, "LampPool",
                        new Vector3(side * 3.55f, 0.018f, -5f + i * 10f), 1.55f, 0.012f,
                        MaterialLibrary.GetTransparent(
                            neonZone ? new Color(0.35f, 0.75f, 1f, 0.18f)
                            : jungleZone ? new Color(0.55f, 1f, 0.55f, 0.13f)
                            : desertZone ? new Color(1f, 0.62f, 0.30f, 0.18f)
                            : new Color(1f, 0.72f, 0.38f, 0.16f), 0.55f));
                    MeshRenderer mr = pool.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 1;
                }
            }
        }

        // =====================================================================
        // TEXTURES PROCÉDURALES CACHÉES (générées une fois, partagées)
        // =====================================================================
        private static Material _iceTrackMat;
        private static Material _snowGroundMat;
        private static Material _snowApronMat;

        private static Shader LitShaderCached()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            return shader;
        }

        private static void SetMap(Material mat, string urpName, string legacyName,
            Texture2D tex, Vector2 scale)
        {
            if (tex == null) return;
            if (mat.HasProperty(urpName))
            {
                mat.SetTexture(urpName, tex);
                mat.SetTextureScale(urpName, scale);
            }
            if (legacyName != null && mat.HasProperty(legacyName))
            {
                mat.SetTexture(legacyName, tex);
                mat.SetTextureScale(legacyName, scale);
            }
        }

        private static Material IceTrackMaterial()
        {
            if (_iceTrackMat != null) return _iceTrackMat;
            Texture2D albedo, gloss, normal;
            BuildIceTextures(out albedo, out gloss, out normal);
            Material mat = new Material(LitShaderCached())
            {
                name = "PND_IceTrack",
                hideFlags = HideFlags.DontSave
            };
            // UV boîtes « densité monde » 3.1 : le dessus du TrackBed
            // (7,7 x 20 m) porte des UV (3,85 x 10) ; l'échelle compense
            // pour retrouver la tuile de 5 u le long du segment.
            Vector2 scale = new Vector2(0.26f, 0.40f);
            SetMap(mat, "_BaseMap", "_MainTex", albedo, scale);
            SetMap(mat, "_MetallicGlossMap", "_MetallicGlossMap", gloss, scale);
            SetMap(mat, "_BumpMap", "_BumpMap", normal, scale);
            // Parallaxe : l'albédo sert de hauteur (voies polies sombres
            // = creux de glisse, givre clair = relief).
            SetMap(mat, "_ParallaxMap", null, albedo, scale);
            if (mat.HasProperty("_Parallax")) mat.SetFloat("_Parallax", 0.02f);
            mat.EnableKeyword("_PARALLAXMAP");
            MaterialLibrary.ApplyDetail(mat, 6f, 0.38f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            // La gloss map porte la rugosité par zone (voies miroir, givre mat).
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 1f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.96f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.96f);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.55f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
            mat.EnableKeyword("_METALLICGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            _iceTrackMat = mat;
            return mat;
        }

        private static Material SnowGroundMaterial(bool apron)
        {
            if (apron && _snowApronMat != null) return _snowApronMat;
            if (!apron && _snowGroundMat != null) return _snowGroundMat;
            Material mat = new Material(LitShaderCached())
            {
                name = apron ? "PND_SnowApron" : "PND_SnowGround",
                hideFlags = HideFlags.DontSave
            };
            // Compensation UV densité monde 3.1 (cf. piste de glace).
            Vector2 scale = apron ? new Vector2(0.49f, 0.50f)
                                  : new Vector2(0.47f, 0.50f);
            SetMap(mat, "_BaseMap", "_MainTex", SnowTexture(), scale);
            MaterialLibrary.ApplyDetail(mat, 5f, 0.42f);
            // P1 : neige teintée bleu-gris (pas tout blanc, la piste
            // bleue et les bordures rouge/blanc ressortent).
            Color snowTint = apron ? PrimitiveBuilder.Hex(0xC4D6EE)
                                   : PrimitiveBuilder.Hex(0xD8E6F6);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", snowTint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", snowTint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.52f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.52f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
            if (apron) _snowApronMat = mat; else _snowGroundMat = mat;
            return mat;
        }

        private static Texture2D _snowTex;
        private static Texture2D SnowTexture()
        {
            if (_snowTex != null) return _snowTex;
            const int size = 256;
            Color32[] pixels = new Color32[size * size];
            Color bright = PrimitiveBuilder.Hex(0xFFFFFF);
            Color shadow = PrimitiveBuilder.Hex(0x8FB4E2);
            Color mid = PrimitiveBuilder.Hex(0xC9DFF6);
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float blotch = Fbm(u, v, 3, 3, 4);
                    float grain = Fbm(u, v, 24, 24, 3);
                    Color c = Color.Lerp(shadow, mid, Mathf.Clamp01(blotch * 1.5f));
                    c = Color.Lerp(c, bright, Mathf.Clamp01((grain - 0.45f) * 1.6f));
                    if (Hash01(x, y) > 0.9945f) c = Color.white; // étincelle de neige
                    pixels[y * size + x] = c;
                }
            }
            _snowTex = MakeTexture(size, pixels, false);
            return _snowTex;
        }

        private static void BuildIceTextures(out Texture2D albedoTex,
            out Texture2D glossTex, out Texture2D normalTex)
        {
            const int size = 512;
            Color[] pixels = new Color[size * size];
            Color32[] gloss = new Color32[size * size];
            Color polished = PrimitiveBuilder.Hex(0x3E8FD0); // voie glissée (P1 éclaircie)
            Color polishedCore = PrimitiveBuilder.Hex(0x2A72B4);
            Color frost = PrimitiveBuilder.Hex(0xD8F0FE);    // givre entre voies
            Color snowEdge = PrimitiveBuilder.Hex(0xEFF7FF);
            Color dashGold = PrimitiveBuilder.Hex(0xFFE9A8);
            float[] laneCenters = { -LaneWidth, 0f, LaneWidth };

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float worldX = (u - 0.5f) * 7.70f;
                    float laneDist = 10f;
                    for (int l = 0; l < 3; l++)
                        laneDist = Mathf.Min(laneDist, Mathf.Abs(worldX - laneCenters[l]));

                    float polish = 1f - Mathf.SmoothStep(0.52f, 1.08f, laneDist);
                    float blotch = Fbm(u, v, 3, 3, 4);
                    float grain = Fbm(u, v, 28, 28, 3);
                    Color c = Color.Lerp(frost, polished, polish * 0.88f);
                    c = Color.Lerp(c, polishedCore,
                        (1f - Mathf.SmoothStep(0f, 0.42f, laneDist)) * 0.55f);
                    float shade = 0.92f + blotch * 0.14f + (grain - 0.5f) * 0.10f;
                    c.r *= shade; c.g *= shade; c.b *= shade;

                    // Traces de glisse : deux sillons sombres par voie.
                    float grooveDist = 10f;
                    for (int l = 0; l < 3; l++)
                    {
                        grooveDist = Mathf.Min(grooveDist,
                            Mathf.Abs(worldX - (laneCenters[l] - 0.34f)));
                        grooveDist = Mathf.Min(grooveDist,
                            Mathf.Abs(worldX - (laneCenters[l] + 0.34f)));
                    }
                    float groove = Mathf.Exp(-(grooveDist / 0.040f) * (grooveDist / 0.040f));
                    float grooveFade = 0.65f + 0.35f * Mathf.Sin(v * Mathf.PI * 4f + laneDist * 3f);
                    c = Color.Lerp(c, polishedCore * 0.72f, groove * 0.45f * grooveFade);

                    // Liseré de givre sur les séparations de voies.
                    float sepDist = Mathf.Abs(Mathf.Abs(worldX) - 1.1f);
                    float sep = Mathf.Exp(-(sepDist / 0.05f) * (sepDist / 0.05f));
                    c = Color.Lerp(c, Color.white, sep * 0.35f);

                    // Neige soufflée sur les bords, en plaques irrégulières.
                    float edge = Mathf.SmoothStep(2.95f, 3.80f, Mathf.Abs(worldX));
                    float patch = edge > 0.001f
                        ? Mathf.Clamp01((Fbm(u, v, 5, 5, 3) - 0.32f) * 2.2f) : 0f;
                    c = Color.Lerp(c, snowEdge, edge * (0.35f + 0.65f * patch));

                    // Joint transversal givré (rythme + vitesse au premier plan).
                    float seamDist = Mathf.Min(v, 1f - v);
                    float seam = Mathf.Exp(-(seamDist / 0.010f) * (seamDist / 0.010f));
                    c = Color.Lerp(c, Color.white, seam * 0.22f);
                    float band = 0.985f + 0.015f * Mathf.Sin(v * Mathf.PI * 4f);
                    c.r *= band; c.g *= band; c.b *= band;

                    // Tiret doré incrusté au centre de chaque voie (1 par tuile).
                    float dv = Mathf.Abs(v - 0.5f);
                    if (laneDist < 0.26f && dv < 0.15f)
                    {
                        float dashA = (1f - Mathf.SmoothStep(0.15f, 0.20f, laneDist))
                                    * (1f - Mathf.SmoothStep(0.10f, 0.135f, dv));
                        c = Color.Lerp(c, dashGold, dashA * 0.92f);
                    }

                    // Étincelles cristallines éparses.
                    float sparkle = Hash01(x * 3 + 17, y * 5 + 31);
                    if (sparkle > 0.9972f) c = Color.Lerp(c, Color.white, 0.85f);
                    c.a = 1f;
                    pixels[y * size + x] = c;

                    // Gloss : voies quasi miroir, givre satiné, neige mate.
                    float smooth = Mathf.Lerp(0.48f, 0.97f, polish);
                    smooth -= edge * 0.22f + (grain - 0.5f) * 0.12f + groove * 0.10f;
                    gloss[y * size + x] = new Color32(20, 0, 0,
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(smooth) * 255f));
                }
            }

            // Fissures fines claires, surtout dans les zones polies (wrap en V).
            System.Random rng = new System.Random(20261213);
            for (int i = 0; i < 30; i++)
            {
                float px = (float)rng.NextDouble() * size;
                float py = (float)rng.NextDouble() * size;
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                int steps = 18 + rng.Next(46);
                for (int s = 0; s < steps; s++)
                {
                    angle += ((float)rng.NextDouble() - 0.5f) * 0.55f;
                    px += Mathf.Cos(angle) * 1.6f;
                    py += Mathf.Sin(angle) * 1.6f;
                    int ix = Mathf.Clamp(Mathf.RoundToInt(px), 0, size - 1);
                    int iy = ((Mathf.RoundToInt(py) % size) + size) % size;
                    int idx = iy * size + ix;
                    pixels[idx] = Color.Lerp(pixels[idx], Color.white, 0.38f);
                }
            }

            Color32[] albedo = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) albedo[i] = pixels[i];
            albedoTex = MakeTexture(size, albedo, false);
            glossTex = MakeTexture(size, gloss, true);
            normalTex = BuildIceNormalTexture(256);
        }

        private static Texture2D BuildIceNormalTexture(int size)
        {
            Color32[] pixels = new Color32[size * size];
            float step = 1f / size;
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float hx = IceHeight(u + step, v) - IceHeight(u - step, v);
                    float hy = IceHeight(u, v + step) - IceHeight(u, v - step);
                    Vector3 n = new Vector3(-hx * 2.4f, -hy * 2.4f, 1f).normalized;
                    pixels[y * size + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 255);
                }
            }
            return MakeTexture(size, pixels, true);
        }

        private static float IceHeight(float u, float v)
        {
            return Fbm(u, v, 10, 10, 4) * 0.65f + Fbm(u, v, 40, 40, 2) * 0.35f;
        }

        private static Texture2D MakeTexture(int size, Color32[] pixels, bool linear)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, linear)
            {
                name = linear ? "PND_ProcLinear" : "PND_ProcAlbedo",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        // Bruit de valeur périodique (tuilable en U et V), déterministe.
        private static float Hash01(int ix, int iy)
        {
            unchecked
            {
                int h = ix * 374761393 + iy * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        private static float ValueNoise(float u, float v, int periodX, int periodY)
        {
            float fx = u * periodX;
            float fy = v * periodY;
            int ix = Mathf.FloorToInt(fx);
            int iy = Mathf.FloorToInt(fy);
            float tx = fx - ix;
            float ty = fy - iy;
            float sx = tx * tx * (3f - 2f * tx);
            float sy = ty * ty * (3f - 2f * ty);
            int x0 = ((ix % periodX) + periodX) % periodX;
            int x1 = (x0 + 1) % periodX;
            int y0 = ((iy % periodY) + periodY) % periodY;
            int y1 = (y0 + 1) % periodY;
            float a = Hash01(x0, y0);
            float b = Hash01(x1, y0);
            float c = Hash01(x0, y1);
            float d = Hash01(x1, y1);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float Fbm(float u, float v, int periodX, int periodY, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(u, v, periodX, periodY) * amp;
                norm += amp;
                periodX *= 2;
                periodY *= 2;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        // Château de glace premium 5.0 : socle rocheux facetté, donjon à
        // créneaux, tours fuselées en 3 tronçons (plus de cylindres plats),
        // toits coniques étagés enneigés, contreforts, fenêtres à cadre et
        // meneau, portail en ogive, bannières, cristaux et halo chaud.
        // Arrière-plan Far_ fusionné : ~55 pièces, quelques buckets.
        private static void IceCastle(Transform parent, float x, float z)
        {
            Transform castle = PrimitiveBuilder.Group(parent, "IceCastle", new Vector3(x, 0f, z));
            Material ice = MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x7FD4F2), 0.35f);
            Material iceDark = MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x3E8FC4), 0.22f);
            Material iceDeep = MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x2A6FA8), 0.16f);
            Material roof = MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0xBDEFFF), 0.45f);
            Material snow = MaterialLibrary.GetSnow(DesignSystem.SoftWhite);
            Material rock = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x5B7FA6));
            Material window = MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFC247), 1.9f);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.9f);
            // Socle : rochers facettés + congère, pas un cône lisse.
            Rock3D(castle, new Vector3(0f, -0.25f, 0.4f),
                new Vector3(6.6f, 2.3f, 5.2f), rock, snow, 1.3f);
            Rock3D(castle, new Vector3(-2.9f, -0.35f, -0.6f),
                new Vector3(3.4f, 1.7f, 3.0f), iceDeep, snow, 2.6f);
            Rock3D(castle, new Vector3(3.0f, -0.35f, 0.9f),
                new Vector3(3.2f, 1.6f, 2.9f), rock, snow, 4.1f);
            // Donjon central + contreforts + créneaux + toit en pavillon.
            PrimitiveBuilder.RoundedBox(castle, "CastleKeep", new Vector3(0f, 3.55f, 0.25f),
                new Vector3(3.35f, 3.55f, 2.75f), 0.16f, iceDark, Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                PrimitiveBuilder.Box(castle, "KeepButtress",
                    new Vector3(sx * 1.62f, 2.35f, -0.95f),
                    new Vector3(0.55f, 3.1f, 0.75f), iceDeep,
                    new Vector3(0f, 0f, sx * 7f), false);
                PrimitiveBuilder.Cone(castle, "KeepSpire",
                    new Vector3(sx * 1.62f, 4.45f, -0.95f), 0.42f, 1.25f, roof,
                    Vector3.zero, false);
                SmallSphere(castle, "KeepSpireOrb",
                    new Vector3(sx * 1.62f, 5.22f, -0.95f), 0.20f, gold,
                    Vector3.zero, false);
            }
            for (int i = 0; i < 5; i++)
                PrimitiveBuilder.Box(castle, "KeepCrenel",
                    new Vector3(-1.35f + i * 0.68f, 5.52f, -0.98f),
                    new Vector3(0.42f, 0.42f, 0.34f), ice, Vector3.zero, false);
            PrimitiveBuilder.Pyramid(castle, "KeepRoof", new Vector3(0f, 5.95f, 0.25f),
                new Vector3(3.15f, 1.55f, 2.6f), roof, Vector3.zero, false);
            PrimitiveBuilder.Sphere(castle, "KeepRoofSnow", new Vector3(0f, 6.55f, 0.25f),
                new Vector3(1.5f, 0.42f, 1.25f), snow, Vector3.zero, false);
            // Fenêtres du donjon : cadre doré, vitre chaude, meneau.
            for (int i = 0; i < 3; i++)
            {
                float wx = -0.95f + i * 0.95f;
                PrimitiveBuilder.Box(castle, "KeepWindowFrame",
                    new Vector3(wx, 4.25f, -1.16f), new Vector3(0.52f, 0.92f, 0.10f),
                    gold, Vector3.zero, false);
                PrimitiveBuilder.Box(castle, "KeepWindow",
                    new Vector3(wx, 4.25f, -1.22f), new Vector3(0.40f, 0.80f, 0.06f),
                    window, Vector3.zero, false);
                PrimitiveBuilder.Box(castle, "KeepWindowBar",
                    new Vector3(wx, 4.25f, -1.26f), new Vector3(0.07f, 0.80f, 0.04f),
                    iceDeep, Vector3.zero, false);
            }
            // Portail en ogive lumineux + marches de glace.
            PrimitiveBuilder.Torus(castle, "GateArch", new Vector3(0f, 2.85f, -1.18f),
                0.62f, 0.13f, gold, Vector3.zero, false);
            PrimitiveBuilder.Box(castle, "CastleGate", new Vector3(0f, 2.45f, -1.16f),
                new Vector3(1.02f, 1.75f, 0.10f), window, Vector3.zero, false);
            for (int i = 0; i < 3; i++)
                PrimitiveBuilder.Box(castle, "GateStep",
                    new Vector3(0f, 1.42f - i * 0.34f, -1.45f - i * 0.42f),
                    new Vector3(1.7f + i * 0.35f, 0.30f, 0.62f),
                    i % 2 == 0 ? ice : snow, Vector3.zero, false);
            // Trois tours fuselées : tronçons décroissants, corniches,
            // toits étagés, bannières et fenêtres chaudes.
            float[] towerX = { -2.25f, 0f, 2.25f };
            float[] towerH = { 5.4f, 7.8f, 6.1f };
            for (int i = 0; i < 3; i++)
            {
                float tx = towerX[i], th = towerH[i];
                float tz = i == 1 ? 0.85f : -0.15f;
                PrimitiveBuilder.Cylinder(castle, "TowerBase",
                    new Vector3(tx, 1.55f + th * 0.20f, tz), 1.02f, th * 0.42f,
                    iceDark, Vector3.zero, false);
                PrimitiveBuilder.Torus(castle, "TowerCornice",
                    new Vector3(tx, 1.55f + th * 0.41f, tz), 0.98f, 0.11f, snow,
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Cylinder(castle, "TowerMid",
                    new Vector3(tx, 1.55f + th * 0.60f, tz), 0.82f, th * 0.40f,
                    ice, Vector3.zero, false);
                PrimitiveBuilder.Torus(castle, "TowerCorniceTop",
                    new Vector3(tx, 1.55f + th * 0.80f, tz), 0.80f, 0.10f, gold,
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Cylinder(castle, "TowerTop",
                    new Vector3(tx, 1.55f + th * 0.92f, tz), 0.64f, th * 0.26f,
                    ice, Vector3.zero, false);
                PrimitiveBuilder.Cone(castle, "CastleRoof",
                    new Vector3(tx, th + 2.55f, tz), 1.02f, 1.95f, roof,
                    Vector3.zero, false);
                PrimitiveBuilder.Cone(castle, "CastleRoofSnow",
                    new Vector3(tx, th + 3.05f, tz), 0.62f, 1.05f, snow,
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(castle, "CastleOrb",
                    new Vector3(tx, th + 3.78f, tz), 0.34f, gold, Vector3.zero, false);
                PrimitiveBuilder.Star(castle, "TowerStar",
                    new Vector3(tx, th + 4.28f, tz), 0.42f, gold, Vector3.zero, false);
                for (int w = 0; w < 3; w++)
                {
                    float wy = 2.9f + w * (th * 0.24f);
                    PrimitiveBuilder.Box(castle, "TowerWindowFrame",
                        new Vector3(tx, wy, tz - 0.88f + w * 0.09f),
                        new Vector3(0.46f, 0.72f, 0.10f), gold, Vector3.zero, false);
                    PrimitiveBuilder.Box(castle, "TowerWindow",
                        new Vector3(tx, wy, tz - 0.94f + w * 0.09f),
                        new Vector3(0.34f, 0.60f, 0.06f), window, Vector3.zero, false);
                }
                if (i != 1)
                    Flag3D(castle, new Vector3(tx, th + 1.55f, tz - 0.55f),
                        i == 0 ? -1 : 1, 0.85f, 0.52f,
                        MaterialLibrary.GetBanner(),
                        PrimitiveBuilder.MatHex(0x8F1224));
            }
            // Cristaux au pied + halo chaud de façade.
            IceCrystals(castle, new Vector3(-3.4f, 0.35f, -1.7f),
                new System.Random(41));
            IceCrystals(castle, new Vector3(3.5f, 0.35f, -1.4f),
                new System.Random(97));
            GameObject glow = SmallSphere(castle, "CastleGlow",
                new Vector3(0f, 3.4f, -1.9f), new Vector3(6.4f, 4.6f, 1.1f),
                MaterialLibrary.GetTransparent(new Color(1f, 0.72f, 0.38f, 0.10f), 0.8f),
                Vector3.zero, false);
            MeshRenderer glowRenderer = glow.GetComponent<MeshRenderer>();
            if (glowRenderer != null) glowRenderer.sortingOrder = 2;
        }

        // Forêt lointaine en silhouette bleu nuit : ~16 cônes fusionnés en
        // 2 meshes (rang proche sombre, rang lointain voilé par le fog).
        // Motif périodique de 20 u : raccord invisible entre segments.
        private static void SilhouetteForest(Transform parent, int variant)
        {
            BuildSilhouetteRow(parent, "ForestNear", 11.9f, 0x1B3A63, 3.6f, 5.2f, variant);
            BuildSilhouetteRow(parent, "ForestFar", 15.3f, 0x2A4E7E, 5.0f, 7.4f, variant + 2);
        }

        private static void BuildSilhouetteRow(Transform parent, string name, float absX,
            int colorHex, float minH, float maxH, int seed)
        {
            System.Collections.Generic.List<Vector3> verts =
                new System.Collections.Generic.List<Vector3>();
            System.Collections.Generic.List<int> tris =
                new System.Collections.Generic.List<int>();
            System.Random rng = new System.Random(777 + seed * 31 + (int)absX);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -8f + i * 4f + (side > 0 ? 2f : 0f);
                    if (z >= 10f) z -= SegmentLength;
                    float h = minH + (float)rng.NextDouble() * (maxH - minH);
                    float r = h * (0.30f + (float)rng.NextDouble() * 0.07f);
                    float x = side * (absX + ((float)rng.NextDouble() - 0.5f) * 0.9f);
                    // Trois cônes empilés décalés (3.1) = silhouette de
                    // sapin étagée lisible de loin, pas un triangle.
                    AppendCone(verts, tris, new Vector3(x, -0.35f, z), r, h * 0.58f, 9);
                    AppendCone(verts, tris, new Vector3(x + r * 0.08f, h * 0.30f, z),
                        r * 0.74f, h * 0.52f, 9);
                    AppendCone(verts, tris, new Vector3(x - r * 0.05f, h * 0.58f, z),
                        r * 0.46f, h * 0.46f, 9);
                }
            }
            Mesh mesh = new Mesh { name = "PND_" + name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(verts);
            // UV planaires XZ + tangentes (P0-4) : le matériau Lit a
            // besoin d'UV/tangentes valides pour son detail/normal.
            var coneUvs = new System.Collections.Generic.List<Vector2>(verts.Count);
            for (int vi = 0; vi < verts.Count; vi++)
                coneUvs.Add(new Vector2(verts[vi].x * 0.25f, verts[vi].z * 0.25f));
            mesh.SetUVs(0, coneUvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            if (verts.Count > 0) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            // Légère émission : la silhouette reste lisible contre le ciel nuit
            // même si le fog de l'autre chantier est dense.
            renderer.sharedMaterial = MaterialLibrary.Get(PrimitiveBuilder.Hex(colorHex), 0.10f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void AppendCone(System.Collections.Generic.List<Vector3> verts,
            System.Collections.Generic.List<int> tris, Vector3 baseCenter,
            float radius, float height, int segments)
        {
            int apex = verts.Count;
            verts.Add(baseCenter + new Vector3(0f, height, 0f));
            int ring = verts.Count;
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                verts.Add(baseCenter + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < segments; i++)
            {
                tris.Add(apex);
                tris.Add(ring + (i + 1) % segments);
                tris.Add(ring + i);
            }
        }

        // Détails de premier plan tombés dans la neige près des bordures :
        // boules égarées, mini-cadeau, étoiles scintillantes. Peu de pièces,
        // grandes et brillantes pour accrocher l'œil en bas du cadre.
        private static void FallenDetails(Transform t, int variant, System.Random rng)
        {
            Color[] baubles =
            {
                DesignSystem.CoralRed, DesignSystem.PremiumGold,
                DesignSystem.ElectricCyan, PrimitiveBuilder.Hex(0xFF4FD8)
            };
            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float z = -8.5f + i * 5.3f + variant * 1.1f;
                if (z > 9.5f) z -= SegmentLength;
                SmallSphere(t, "FallenBauble",
                    new Vector3(side * 4.62f, 0.10f, z), 0.26f,
                    MaterialLibrary.GetMetallic(baubles[i % 4], 0.85f), Vector3.zero, false);
            }
            int giftSide = variant % 2 == 0 ? 1 : -1;
            GiftBox(t, new Vector3(giftSide * 4.75f, 0.20f, variant % 2 == 0 ? -6.2f : 6.4f),
                0.46f, PrimitiveBuilder.Hex(0x0E7490), DesignSystem.PremiumGold, 24f);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                PrimitiveBuilder.Star(t, "SnowSparkle",
                    new Vector3(side * 4.55f, 0.22f, i == 0 ? 4.6f : -3.8f), 0.30f,
                    MaterialLibrary.Get(DesignSystem.PremiumGold, 1.5f),
                    new Vector3(-18f, side * 20f, 0f), false);
            }
        }

        // Sapin : 3 étages massifs + jupe de branches + neige. Décoré = boules
        // grosses, guirlande spirale lumineuse, étoile à halo (bloom).
        // Non décoré lointain = silhouette simple bon marché.
        private static void PineTree(Transform parent, Vector3 pos, float scale, bool decorated, System.Random rng)
        {
            Transform tree = PrimitiveBuilder.Group(parent, "PineTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            tree.localScale = Vector3.one * scale;
            int tone = rng.Next(3);
            Material pine = MaterialLibrary.GetFoliage(
                PrimitiveBuilder.Hex(tone == 0 ? 0x166534 : tone == 1 ? 0x15803D : 0x0F766E));
            Material pineDark = MaterialLibrary.GetFoliage(
                PrimitiveBuilder.Hex(tone == 0 ? 0x114A2A : tone == 1 ? 0x14532D : 0x0C4F49));
            Material snow = MaterialLibrary.GetSnow(DesignSystem.SoftWhite);
            Material bark = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x5C3D24));
            PrimitiveBuilder.Cylinder(tree, "Trunk", new Vector3(0f, 0.42f, 0f), 0.19f, 0.86f,
                bark, new Vector3(0f, 0f, tone - 1f));
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + tone * 0.35f;
                PrimitiveBuilder.CapsuleBetween(tree, "PineRoot",
                    new Vector3(Mathf.Cos(a) * 0.10f, 0.20f, Mathf.Sin(a) * 0.10f),
                    new Vector3(Mathf.Cos(a) * 0.58f, 0.03f, Mathf.Sin(a) * 0.58f),
                    0.16f, bark, false);
            }
            for (int i = 0; i < 2; i++)
                PrimitiveBuilder.Torus(tree, "BarkRing", new Vector3(0f, 0.28f + i * 0.28f, 0f),
                    0.19f, 0.035f, PrimitiveBuilder.MatHex(0x3E2817),
                    new Vector3(90f, 0f, 0f), false);
            // Cœurs coniques décalés : ils donnent la masse, les grappes de
            // branches ci-dessous cassent la silhouette régulière « 1D ».
            PrimitiveBuilder.Cone(tree, "Tier1", new Vector3(0f, 1.22f, 0f), 1.16f, 1.85f,
                pineDark, new Vector3(0f, tone * 23f, 1.5f));
            PrimitiveBuilder.Cone(tree, "Tier2", new Vector3(0.06f, 2.12f, -0.03f), 0.88f, 1.60f,
                pine, new Vector3(1f, tone * 37f, -2f));
            PrimitiveBuilder.Cone(tree, "Tier3", new Vector3(-0.04f, 2.95f, 0.03f), 0.57f, 1.35f,
                pineDark, new Vector3(-1f, tone * 51f, 2f));
            float[] tierY = { 0.78f, 1.62f, 2.42f };
            float[] tierR = { 1.02f, 0.80f, 0.54f };
            int branchesPerTier = decorated || scale <= 1.4f ? 6 : 4;
            for (int tier = 0; tier < 3; tier++)
            {
                for (int i = 0; i < branchesPerTier; i++)
                {
                    float a = i / (float)branchesPerTier * Mathf.PI * 2f
                        + tier * 0.52f + tone * 0.31f;
                    float droop = -10f - (i % 3) * 5f;
                    Vector3 branchPos = new Vector3(
                        Mathf.Cos(a) * tierR[tier] * 0.72f,
                        tierY[tier] + ((i % 2) - 0.5f) * 0.10f,
                        Mathf.Sin(a) * tierR[tier] * 0.72f);
                    SmallSphere(tree, "PineBranch", branchPos,
                        new Vector3(tierR[tier] * 0.92f, 0.36f - tier * 0.045f,
                            0.54f - tier * 0.06f),
                        (i + tier) % 2 == 0 ? pine : pineDark,
                        new Vector3(Mathf.Sin(a) * droop, -a * Mathf.Rad2Deg,
                            -Mathf.Cos(a) * droop), true);
                    if ((i + tier) % 2 == 0)
                        SmallSphere(tree, "BranchSnow",
                            branchPos + new Vector3(Mathf.Cos(a) * 0.16f, 0.17f,
                                Mathf.Sin(a) * 0.16f),
                            new Vector3(tierR[tier] * 0.58f, 0.13f, 0.34f), snow,
                            new Vector3(0f, -a * Mathf.Rad2Deg, 0f), false);
                }
            }
            // Neige épaisse sur l'étage médian + cime + base.
            PrimitiveBuilder.Cone(tree, "SnowTier", new Vector3(0.05f, 2.52f, 0f), 0.58f, 0.62f, snow,
                Vector3.zero, false);
            PrimitiveBuilder.Cone(tree, "SnowTop", new Vector3(-0.03f, 3.42f, 0.02f), 0.34f, 0.66f, snow,
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(tree, "SnowBase", new Vector3(0f, 0.04f, 0f),
                new Vector3(1.7f, 0.32f, 1.7f), snow, Vector3.zero, false);
            if (!decorated && scale > 1.4f) return; // lointain : volume simplifié, sans déco

            Color[] baubles =
            {
                DesignSystem.CoralRed, DesignSystem.PremiumGold,
                DesignSystem.ElectricCyan, PrimitiveBuilder.Hex(0xFF4FD8)
            };
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.6f;
                float y = 0.95f + (i % 3) * 0.78f;
                float radius = 1.05f - (i % 3) * 0.27f;
                SmallSphere(tree, "Bauble",
                    new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius), 0.19f,
                    MaterialLibrary.GetMetallic(baubles[i % 4], 1.0f), Vector3.zero, false);
            }
            if (!decorated) return; // semi-décoré : boules seulement

            // Guirlande lumineuse en spirale, ampoules plus grosses (bloom).
            for (int i = 0; i < 8; i++)
            {
                float f = i / 7f;
                float angle = f * Mathf.PI * 4.2f + 0.6f;
                float radius = Mathf.Lerp(1.12f, 0.36f, f);
                SmallSphere(tree, "GarlandBulb",
                    new Vector3(Mathf.Cos(angle) * radius, 0.78f + f * 2.55f, Mathf.Sin(angle) * radius),
                    0.13f, MaterialLibrary.GetPulsing(baubles[i % 4], i * 0.13f, 2.15f), Vector3.zero, false);
            }
            PrimitiveBuilder.Star(tree, "TreeStar", new Vector3(0f, 3.88f, 0f), 0.54f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.5f));
            SmallSphere(tree, "StarHalo", new Vector3(0f, 3.88f, 0f), 1.0f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.85f, 0.45f, 0.15f), 1.0f),
                Vector3.zero, false);
        }

        // Chalet chaleureux : fenêtres très émissives (bloom), halo chaud en
        // façade, fumée douce, guirlande sous le toit. Micro-détails fusionnés
        // en pièces larges (plus de pierres/bûches/berries unitaires).
        private static void Chalet(Transform parent, Vector3 pos, int side, float scale)
        {
            // Façade locale -Z, tournée vers la piste.
            Transform chalet = PrimitiveBuilder.Group(parent, "Chalet", pos, new Vector3(0f, side * 90f, 0f));
            chalet.localScale = Vector3.one * scale;
            Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34));
            Material woodDark = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x5F3B1E));
            Material snow = MaterialLibrary.GetSnow(DesignSystem.SoftWhite);
            Material warmWindow = MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFBE62), 0.2f, 2.25f, 0.9f, 0.16f);

            PrimitiveBuilder.Box(chalet, "Foundation", new Vector3(0f, 0.16f, 0f),
                new Vector3(3.35f, 0.34f, 2.85f), MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x8A8FA3)));
            PrimitiveBuilder.Box(chalet, "Walls", new Vector3(0f, 1.05f, 0f),
                new Vector3(3.1f, 2.1f, 2.6f), wood);
            // Poutres de façade larges (rythme rondins sans micro-pièces).
            for (int i = 0; i < 2; i++)
                PrimitiveBuilder.Box(chalet, "Beam", new Vector3(0f, 0.52f + i * 1.05f, -1.32f),
                    new Vector3(3.16f, 0.15f, 0.07f), woodDark, Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
                PrimitiveBuilder.Cylinder(chalet, "CornerLog", new Vector3(sx * 1.55f, 1.15f, -1.30f),
                    0.14f, 2.05f, woodDark);
            // Pignon + fenêtre ronde chaude.
            PrimitiveBuilder.Pyramid(chalet, "Gable", new Vector3(0f, 2.42f, -1.18f),
                new Vector3(2.55f, 0.95f, 0.28f), wood, new Vector3(0f, 45f, 0f));
            PrimitiveBuilder.Sphere(chalet, "GableWindow", new Vector3(0f, 2.42f, -1.42f), 0.34f,
                warmWindow, Vector3.zero, false);
            PrimitiveBuilder.Torus(chalet, "GableWindowRing", new Vector3(0f, 2.42f, -1.44f), 0.19f, 0.045f,
                woodDark);
            // Toit à deux pans + neige épaisse + faîte.
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(chalet, "RoofPanel", new Vector3(s * 0.92f, 2.62f, 0f),
                    new Vector3(2.25f, 0.16f, 3.15f), MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(0x7C2D3E), 0.05f),
                    new Vector3(0f, 0f, s * -38f));
                PrimitiveBuilder.Box(chalet, "RoofSnow", new Vector3(s * 0.95f, 2.75f, 0f),
                    new Vector3(2.32f, 0.16f, 3.22f), snow, new Vector3(0f, 0f, s * -38f), false);
            }
            PrimitiveBuilder.Cylinder(chalet, "RoofRidge", new Vector3(0f, 3.30f, 0f), 0.17f, 3.2f, snow,
                new Vector3(90f, 0f, 0f), false);
            // Porte, couronne, lanterne très chaude, marches enneigées.
            PrimitiveBuilder.Box(chalet, "Step", new Vector3(0f, 0.10f, -1.62f),
                new Vector3(1.10f, 0.20f, 0.58f), PrimitiveBuilder.MatHex(0x8A8FA3));
            PrimitiveBuilder.Box(chalet, "Door", new Vector3(0f, 0.92f, -1.33f),
                new Vector3(0.74f, 1.58f, 0.08f), PrimitiveBuilder.MatHex(0x9A3412));
            PrimitiveBuilder.Torus(chalet, "DoorArch", new Vector3(0f, 1.68f, -1.36f), 0.42f, 0.065f,
                woodDark);
            PrimitiveBuilder.Box(chalet, "DoorLantern", new Vector3(0.60f, 1.62f, -1.50f),
                new Vector3(0.19f, 0.28f, 0.19f),
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD9A0), 2.45f), Vector3.zero, false);
            PrimitiveBuilder.Cone(chalet, "DoorLanternCap", new Vector3(0.60f, 1.85f, -1.50f),
                0.19f, 0.18f, woodDark, Vector3.zero, false);
            PrimitiveBuilder.Torus(chalet, "Wreath", new Vector3(0f, 1.30f, -1.41f), 0.26f, 0.085f,
                PrimitiveBuilder.MatHex(0x166534));
            PrimitiveBuilder.Sphere(chalet, "WreathBow", new Vector3(0f, 1.04f, -1.43f), 0.15f,
                PrimitiveBuilder.MatHex(0xD62839), Vector3.zero, false);
            // Fenêtres chaudes à croisillons + jardinière sapin.
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(chalet, "Window", new Vector3(s * 1.0f, 1.30f, -1.33f),
                    new Vector3(0.72f, 0.82f, 0.06f), warmWindow, Vector3.zero, false);
                PrimitiveBuilder.Box(chalet, "WindowBarV", new Vector3(s * 1.0f, 1.30f, -1.37f),
                    new Vector3(0.07f, 0.82f, 0.03f), woodDark, Vector3.zero, false);
                PrimitiveBuilder.Box(chalet, "WindowBarH", new Vector3(s * 1.0f, 1.30f, -1.37f),
                    new Vector3(0.72f, 0.07f, 0.03f), woodDark, Vector3.zero, false);
                PrimitiveBuilder.Box(chalet, "WindowSnow", new Vector3(s * 1.0f, 1.76f, -1.35f),
                    new Vector3(0.86f, 0.14f, 0.16f), snow, Vector3.zero, false);
                PrimitiveBuilder.Box(chalet, "FlowerBox", new Vector3(s * 1.0f, 0.82f, -1.46f),
                    new Vector3(0.88f, 0.24f, 0.24f), PrimitiveBuilder.MatHex(0x166534),
                    Vector3.zero, false);
            }
            // Halo chaud de façade (le bloom fera le reste).
            GameObject glow = PrimitiveBuilder.Sphere(chalet, "FacadeGlow",
                new Vector3(0f, 1.35f, -1.62f), new Vector3(3.1f, 1.9f, 0.55f),
                MaterialLibrary.GetTransparent(new Color(1f, 0.70f, 0.36f, 0.13f), 0.85f),
                Vector3.zero, false);
            MeshRenderer glowRenderer = glow.GetComponent<MeshRenderer>();
            if (glowRenderer != null) glowRenderer.sortingOrder = 2;
            // Glaçons larges sous l'avant-toit.
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Cone(chalet, "EaveIcicle",
                    new Vector3(-1.28f + i * 0.85f, 1.98f, -1.60f),
                    0.065f, 0.42f + (i % 2) * 0.16f,
                    MaterialLibrary.GetIceTransparent(new Color(0.78f, 0.93f, 1f, 0.82f), 0.35f),
                    new Vector3(0f, 0f, 180f), false);
            }
            // Tas de bois : deux grosses bûches croisées sur le côté.
            PrimitiveBuilder.Cylinder(chalet, "FirewoodA", new Vector3(1.95f, 0.20f, -0.35f),
                0.19f, 0.95f, PrimitiveBuilder.MatHex(0x7A4E2A), new Vector3(0f, 0f, 90f));
            PrimitiveBuilder.Cylinder(chalet, "FirewoodB", new Vector3(1.95f, 0.52f, -0.35f),
                0.17f, 0.85f, PrimitiveBuilder.MatHex(0x8B5E34), new Vector3(0f, 0f, 90f));
            // Cheminée + fumée douce et large.
            PrimitiveBuilder.Box(chalet, "Chimney", new Vector3(0.95f, 3.15f, 0.55f),
                new Vector3(0.44f, 0.98f, 0.44f), PrimitiveBuilder.MatHex(0x9C6644));
            PrimitiveBuilder.Box(chalet, "ChimneyCap", new Vector3(0.95f, 3.68f, 0.55f),
                new Vector3(0.58f, 0.13f, 0.58f), snow, Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(chalet, "Smoke",
                    new Vector3(0.95f + i * 0.30f, 4.02f + i * 0.48f, 0.55f - i * 0.07f),
                    0.46f + i * 0.26f,
                    MaterialLibrary.GetTransparent(new Color(0.95f, 0.97f, 1f, 0.40f - i * 0.10f)),
                    Vector3.zero, false);
            }
            // Guirlande lumineuse sous le toit, ampoules grosses.
            Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan, DesignSystem.SuccessGreen };
            for (int i = 0; i < 5; i++)
            {
                float x = -1.30f + i * 0.65f;
                float y = 2.04f - Mathf.Abs(i - 2) * 0.07f;
                SmallSphere(chalet, "StringBulb", new Vector3(x, y, -1.52f), 0.14f,
                    MaterialLibrary.GetPulsing(bulbs[i % 4], i * 0.17f, 2.2f), Vector3.zero, false);
            }
            PrimitiveBuilder.Sphere(chalet, "SnowBase", new Vector3(0f, 0.02f, -0.9f),
                new Vector3(3.6f, 0.38f, 1.7f), snow, Vector3.zero, false);
        }

        // Lampadaire : lanterne très chaude à grand halo, couronne, bras courbé.
        private static void LampPost(Transform parent, Vector3 pos, int side)
        {
            Transform lamp = PrimitiveBuilder.Group(parent, "LampPost", pos);
            Material iron = PrimitiveBuilder.MatHex(0x192B54);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.55f);
            PrimitiveBuilder.Cylinder(lamp, "Base", new Vector3(0f, 0.22f, 0f), 0.22f, 0.44f, iron);
            PrimitiveBuilder.Torus(lamp, "BaseRing", new Vector3(0f, 0.52f, 0f), 0.13f, 0.04f,
                gold, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Cylinder(lamp, "Pole", new Vector3(0f, 1.72f, 0f), 0.07f, 3.1f, iron);
            PrimitiveBuilder.Torus(lamp, "LampWreath", new Vector3(-side * 0.15f, 2.08f, 0f),
                0.27f, 0.09f, PrimitiveBuilder.MatHex(0x166534), new Vector3(0f, 90f, 0f));
            PrimitiveBuilder.Sphere(lamp, "WreathBow", new Vector3(-side * 0.24f, 1.80f, 0f), 0.14f,
                PrimitiveBuilder.MatHex(0xD62839), Vector3.zero, false);
            float armX = -side * 0.55f;
            PrimitiveBuilder.Cylinder(lamp, "ArmA", new Vector3(-side * 0.15f, 3.28f, 0f), 0.055f, 0.46f, iron,
                new Vector3(0f, 0f, side * 62f));
            PrimitiveBuilder.Cylinder(lamp, "ArmB", new Vector3(-side * 0.40f, 3.50f, 0f), 0.05f, 0.42f, iron,
                new Vector3(0f, 0f, side * 88f));
            // Lanterne chaude + chapeau neige + grand halo (bloom).
            PrimitiveBuilder.Box(lamp, "LanternGlass", new Vector3(armX, 3.05f, 0f),
                new Vector3(0.38f, 0.50f, 0.38f),
                MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFD9A0), 0.45f, 2.35f, 1.3f, 0.14f),
                Vector3.zero, false);
            PrimitiveBuilder.Cone(lamp, "LanternCap", new Vector3(armX, 3.46f, 0f), 0.40f, 0.40f, iron);
            PrimitiveBuilder.Cone(lamp, "LanternSnow", new Vector3(armX, 3.60f, 0f), 0.30f, 0.27f,
                PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
            GameObject halo = PrimitiveBuilder.Sphere(lamp, "LampHalo",
                new Vector3(armX, 3.05f, 0f), 1.35f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.80f, 0.50f, 0.17f), 1.0f),
                Vector3.zero, false);
            MeshRenderer haloRenderer = halo.GetComponent<MeshRenderer>();
            if (haloRenderer != null) haloRenderer.sortingOrder = 2;
            PrimitiveBuilder.Sphere(lamp, "Finial", new Vector3(0f, 3.32f, 0f), 0.15f,
                gold, Vector3.zero, false);
            PrimitiveBuilder.Sphere(lamp, "SnowBase", new Vector3(0f, 0.03f, 0f),
                new Vector3(0.75f, 0.26f, 0.75f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            // Bannière rouge à flocon (référence FROST RUN), pivot en haut,
            // balancement doux. Face caméra (-Z), côté extérieur du mât.
            float bannerX = side * 0.52f;
            PrimitiveBuilder.Cylinder(lamp, "BannerBar", new Vector3(bannerX, 3.18f, 0f),
                0.035f, 0.78f, gold, new Vector3(0f, 0f, 90f), false);
            Transform bannerPivot = PrimitiveBuilder.Group(lamp, "Anim_Banner",
                new Vector3(bannerX, 3.16f, 0f));
            BannerCloth3D(bannerPivot, new Vector3(0f, -0.56f, 0f), 0.62f, 1.08f,
                MaterialLibrary.GetBanner(), PrimitiveBuilder.MatHex(0x8F1224));
            PrimitiveBuilder.Cone(bannerPivot, "BannerTip", new Vector3(0f, -1.18f, 0f),
                0.20f, 0.22f, PrimitiveBuilder.MatHex(0xA41324),
                new Vector3(0f, 0f, 180f), false);
            SmallSphere(bannerPivot, "BannerOrb", new Vector3(0f, -1.34f, 0f), 0.13f,
                gold, Vector3.zero, false);
            RegisterAnim(bannerPivot, EnvironmentAnimMode.SwayZ,
                side > 0 ? 1.7f : 0.3f, 1f, 0.9f);
        }

        // Arche spectaculaire : poteaux sucre d'orge, poutre sapin, ampoules
        // grosses très émissives, feston en chaînette, étoile centrale à halo.
        private static void GarlandArch(Transform parent, float z)
        {
            Transform arch = PrimitiveBuilder.Group(parent, "GarlandArch", new Vector3(0f, 0f, z));
            // Emprise verticale réduite (1.3.0) : l'arche ne recouvre
            // plus le HUD haut quand elle passe près de la caméra.
            arch.localScale = new Vector3(1f, 0.92f, 1f);
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            Material red = PrimitiveBuilder.MatHex(0xD62839);
            Material pine = PrimitiveBuilder.MatHex(0x1E7A46); // éclairci : touffes noires plein cadre au passage caméra
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(arch, "CandyPole", new Vector3(side * 4.35f, 2.10f, 0f),
                    0.19f, 4.20f, white);
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Torus(arch, "CandyRing",
                        new Vector3(side * 4.35f, 0.85f + i * 1.25f, 0f),
                        0.20f, 0.07f, red, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(arch, "PoleSnow", new Vector3(side * 4.35f, 0.05f, 0f),
                    new Vector3(0.95f, 0.36f, 0.95f), white, Vector3.zero, false);
                PrimitiveBuilder.Star(arch, "PoleStar", new Vector3(side * 4.35f, 4.45f, 0f), 0.46f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.3f));
            }
            PrimitiveBuilder.Cylinder(arch, "ArchBeam", new Vector3(0f, 4.28f, 0f), 0.17f, 8.90f, pine,
                new Vector3(0f, 0f, 90f));
            Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan, PrimitiveBuilder.Hex(0xFF4FD8) };
            for (int i = 0; i < 7; i++)
            {
                float x = -3.9f + i * 1.30f;
                PrimitiveBuilder.Sphere(arch, "GarlandTuft", new Vector3(x, 4.28f, 0f), 0.48f, pine,
                    Vector3.zero, false);
                SmallSphere(arch, "GarlandBulb", new Vector3(x, 3.96f, -0.20f), 0.17f,
                    MaterialLibrary.GetPulsing(bulbs[i % 4], i * 0.15f, 2.3f), Vector3.zero, false);
                if (i % 2 == 1)
                    PrimitiveBuilder.Sphere(arch, "HangingBauble", new Vector3(x, 3.58f, 0f), 0.21f,
                        MaterialLibrary.GetMetallic(bulbs[(i + 1) % 4], 1.1f), Vector3.zero, false);
            }
            PrimitiveBuilder.Star(arch, "ArchStar", new Vector3(0f, 4.85f, 0f), 0.84f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.7f));
            GameObject archHalo = PrimitiveBuilder.Sphere(arch, "ArchStarHalo",
                new Vector3(0f, 4.85f, 0f), 1.45f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.85f, 0.45f, 0.15f), 1.0f),
                Vector3.zero, false);
            MeshRenderer archHaloRenderer = archHalo.GetComponent<MeshRenderer>();
            if (archHaloRenderer != null) archHaloRenderer.sortingOrder = 2;
            PrimitiveBuilder.Torus(arch, "ArchWreath", new Vector3(0f, 4.28f, -0.34f), 0.38f, 0.13f, pine);
            PrimitiveBuilder.Sphere(arch, "ArchWreathBow", new Vector3(0f, 3.88f, -0.38f), 0.19f,
                red, Vector3.zero, false);
            // Feston lumineux en chaînette + glaçons.
            for (int i = 0; i < 7; i++)
            {
                float f = i / 6f;
                float x = Mathf.Lerp(-4.0f, 4.0f, f);
                float sag = Mathf.Sin(f * Mathf.PI) * 0.48f;
                SmallSphere(arch, "SwagBulb", new Vector3(x, 4.08f - sag, -0.34f), 0.16f,
                    MaterialLibrary.GetPulsing(bulbs[i % 4], 0.5f + i * 0.15f, 2.35f), Vector3.zero, false);
                if (i % 2 == 0)
                    PrimitiveBuilder.Cone(arch, "ArchIcicle", new Vector3(x + 0.22f, 3.88f - sag, 0.12f),
                        0.055f, 0.38f,
                        MaterialLibrary.GetIceTransparent(new Color(0.80f, 0.94f, 1f, 0.85f), 0.4f),
                        new Vector3(0f, 0f, 180f), false);
            }
        }

        // Montagne lointaine sculptée 5.0 : crêtes multiples, stries de
        // neige, éboulis et sapins de pente en grappes.
        private static void Mountain(Transform parent, Vector3 pos, float scale)
        {
            Transform m = PrimitiveBuilder.Group(parent, "Mountain", pos);
            m.localScale = Vector3.one * scale;
            Material rock = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x46689B));
            Material rockDark = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x33517D));
            Material snow = MaterialLibrary.GetSnow(PrimitiveBuilder.Hex(0xEAF3FF));
            PrimitiveBuilder.Cone(m, "PeakMain", new Vector3(0f, 2.6f, 0f), 3.2f, 5.2f, rock);
            PrimitiveBuilder.Cone(m, "PeakSide", new Vector3(2.1f, 1.8f, 0.6f), 2.1f, 3.6f, rockDark);
            PrimitiveBuilder.Cone(m, "PeakBack", new Vector3(-2.0f, 1.55f, 0.9f), 1.8f, 3.1f, rockDark);
            PrimitiveBuilder.Cone(m, "PeakRidge", new Vector3(0.9f, 2.15f, -0.7f), 1.55f, 4.3f, rock,
                new Vector3(0f, 0f, -9f), false);
            PrimitiveBuilder.Cone(m, "PeakSnow", new Vector3(0f, 4.55f, 0f), 1.12f, 1.65f, snow,
                Vector3.zero, false);
            PrimitiveBuilder.Cone(m, "PeakSideSnow", new Vector3(2.1f, 3.12f, 0.6f), 0.72f, 1.12f, snow,
                Vector3.zero, false);
            // Stries de neige coulées sur la face avant.
            for (int i = 0; i < 3; i++)
                SmallSphere(m, "SnowStreak",
                    new Vector3(-0.85f + i * 0.85f, 3.15f - i * 0.35f, -1.55f + i * 0.28f),
                    new Vector3(0.42f, 1.85f, 0.30f), snow,
                    new Vector3(16f, 0f, -8f + i * 8f), false);
            PrimitiveBuilder.Sphere(m, "MountainBase", new Vector3(0.4f, 0.02f, 0f),
                new Vector3(6.8f, 0.60f, 4.8f), snow, Vector3.zero, false);
            Rock3D(m, new Vector3(-2.6f, -0.05f, -1.5f),
                new Vector3(1.7f, 1.1f, 1.4f), rockDark, snow, 0.7f);
            Rock3D(m, new Vector3(3.1f, -0.05f, -1.1f),
                new Vector3(1.45f, 0.95f, 1.2f), rock, snow, 2.2f);
            for (int i = 0; i < 4; i++)
                PrimitiveBuilder.Cone(m, "SlopePine",
                    new Vector3(-1.9f + i * 1.25f, 0.62f + (i % 2) * 0.42f, -2.05f + (i % 3) * 0.3f),
                    0.50f, 1.45f, MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x173F2E)),
                    Vector3.zero, false);
        }

        // Barrière sucre d'orge le long de la piste, guirlande lumineuse dessus.
        private static void CandyFence(Transform parent, float x, float zCenter)
        {
            Transform fence = PrimitiveBuilder.Group(parent, "CandyFence", new Vector3(x, 0f, zCenter));
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            Material red = PrimitiveBuilder.MatHex(0xD62839);
            Material pine = PrimitiveBuilder.MatHex(0x14532D);
            for (int i = 0; i < 3; i++)
            {
                float z = -1.65f + i * 1.65f;
                PrimitiveBuilder.Cylinder(fence, "FencePost", new Vector3(0f, 0.44f, z), 0.085f, 0.88f, white);
                PrimitiveBuilder.Sphere(fence, "FenceBall", new Vector3(0f, 0.97f, z), 0.20f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f), Vector3.zero, false);
            }
            PrimitiveBuilder.Cylinder(fence, "FenceRailTop", new Vector3(0f, 0.74f, 0f), 0.055f, 3.60f, red,
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Cylinder(fence, "FenceRailLow", new Vector3(0f, 0.34f, 0f), 0.045f, 3.60f, white,
                new Vector3(90f, 0f, 0f), false);
            Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan };
            for (int i = 0; i < 2; i++)
            {
                float z = -0.85f + i * 1.70f;
                PrimitiveBuilder.Sphere(fence, "FenceGarland", new Vector3(0f, 0.84f, z),
                    new Vector3(0.34f, 0.26f, 1.15f), pine, Vector3.zero, false);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = -1.35f + i * 1.35f;
                SmallSphere(fence, "FenceBulb",
                    new Vector3(-Mathf.Sign(x) * 0.16f, 0.74f, z), 0.12f,
                    MaterialLibrary.GetPulsing(bulbs[i % 3], i * 0.21f, 2.1f), Vector3.zero, false);
            }
            PrimitiveBuilder.Sphere(fence, "FenceSnow", new Vector3(0f, 0.03f, 0f),
                new Vector3(0.60f, 0.22f, 3.9f), white, Vector3.zero, false);
        }

        // Tas de cadeaux décoratif : deux gros cadeaux + boule + étoile.
        private static void GiftPile(Transform parent, Vector3 pos, float scale, System.Random rng)
        {
            Transform pile = PrimitiveBuilder.Group(parent, "GiftPile", pos,
                new Vector3(0f, (float)rng.NextDouble() * 50f - 25f, 0f));
            pile.localScale = Vector3.one * scale;
            PrimitiveBuilder.Sphere(pile, "PileSnow", new Vector3(0f, 0.02f, 0f),
                new Vector3(1.40f, 0.26f, 1.15f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            GiftBox(pile, new Vector3(-0.28f, 0.34f, 0f), 0.66f,
                PrimitiveBuilder.Hex(0xD62839), DesignSystem.PremiumGold, 12f);
            GiftBox(pile, new Vector3(0.38f, 0.28f, 0.16f), 0.54f,
                PrimitiveBuilder.Hex(0x0E7490), DesignSystem.SoftWhite, -18f);
            PrimitiveBuilder.Sphere(pile, "PileBauble", new Vector3(0.05f, 0.82f, -0.05f), 0.30f,
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xFF4FD8), 1.0f),
                Vector3.zero, false);
            PrimitiveBuilder.Star(pile, "PileStar", new Vector3(0.05f, 1.18f, -0.05f), 0.32f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.3f));
        }

        // Cadeau simplifié mais lisible : boîte arrondie, couvercle, ruban croisé
        // en une bande + nœud sphère (4 pièces au lieu de 6).
        private static void GiftBox(Transform parent, Vector3 pos, float size,
            Color boxColor, Color ribbonColor, float yaw)
        {
            Transform gift = PrimitiveBuilder.Group(parent, "GiftBox", pos, new Vector3(0f, yaw, 0f));
            Material box = MaterialLibrary.GetGlossy(boxColor);
            Material ribbon = MaterialLibrary.GetMetallic(ribbonColor, 0.45f);
            PrimitiveBuilder.RoundedBox(gift, "Box", Vector3.zero,
                new Vector3(size, size * 0.86f, size), size * 0.10f, box);
            PrimitiveBuilder.RoundedBox(gift, "Lid", new Vector3(0f, size * 0.47f, 0f),
                new Vector3(size * 1.12f, size * 0.20f, size * 1.12f), size * 0.08f, box,
                Vector3.zero, false);
            PrimitiveBuilder.Box(gift, "Ribbon", Vector3.zero,
                new Vector3(size * 1.15f, size * 1.0f, size * 0.30f), ribbon, Vector3.zero, false);
            PrimitiveBuilder.Sphere(gift, "BowKnot", new Vector3(0f, size * 0.62f, 0f),
                new Vector3(size * 0.42f, size * 0.26f, size * 0.42f), ribbon, Vector3.zero, false);
        }

        private static void MiniSnowman(Transform parent, Vector3 pos, float scale)
        {
            Transform snowman = PrimitiveBuilder.Group(parent, "MiniSnowman", pos,
                new Vector3(0f, pos.x < 0f ? 55f : -55f, 0f));
            snowman.localScale = Vector3.one * scale;
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            PrimitiveBuilder.Sphere(snowman, "Base", new Vector3(0f, 0.42f, 0f),
                new Vector3(1.0f, 0.86f, 0.86f), white);
            PrimitiveBuilder.Sphere(snowman, "Head", new Vector3(0f, 1.12f, 0f), 0.66f, white);
            PrimitiveBuilder.Cone(snowman, "Carrot", new Vector3(0f, 1.08f, -0.42f), 0.08f, 0.42f,
                PrimitiveBuilder.MatHex(0xF97316), new Vector3(-90f, 0f, 0f), false);
            PrimitiveBuilder.Torus(snowman, "Scarf", new Vector3(0f, 0.85f, 0f), 0.30f, 0.095f,
                PrimitiveBuilder.MatHex(0x2B6CB0), new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Box(snowman, "ScarfTail", new Vector3(0.26f, 0.58f, -0.32f),
                new Vector3(0.16f, 0.44f, 0.06f), PrimitiveBuilder.MatHex(0x2B6CB0),
                new Vector3(0f, 0f, -10f), false);
            PrimitiveBuilder.Cylinder(snowman, "Hat", new Vector3(0f, 1.54f, 0f), 0.22f, 0.36f,
                PrimitiveBuilder.MatHex(0xD62839));
            PrimitiveBuilder.Disc(snowman, "HatBrim", new Vector3(0f, 1.40f, 0f), 0.30f, 0.05f,
                white, new Vector3(6f, 0f, -6f));
            PrimitiveBuilder.Sphere(snowman, "Pompon", new Vector3(0f, 1.76f, 0f), 0.18f, white,
                Vector3.zero, false);
            Material coal = PrimitiveBuilder.MatHex(0x1F2937);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Sphere(snowman, "Eye", new Vector3(side * 0.12f, 1.21f, -0.29f),
                    0.07f, coal, Vector3.zero, false);
                PrimitiveBuilder.Sphere(snowman, "Cheek", new Vector3(side * 0.22f, 1.02f, -0.26f),
                    new Vector3(0.15f, 0.10f, 0.06f),
                    MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF9FB2), 0.4f), Vector3.zero, false);
                PrimitiveBuilder.Cylinder(snowman, "StickArm", new Vector3(side * 0.56f, 0.76f, 0f),
                    0.038f, 0.64f, PrimitiveBuilder.MatHex(0x5C3D24),
                    new Vector3(0f, 0f, side * 58f), false);
            }
            PrimitiveBuilder.Sphere(snowman, "Button", new Vector3(0f, 0.52f, -0.43f),
                0.08f, coal, Vector3.zero, false);
            PrimitiveBuilder.Sphere(snowman, "SnowBase", new Vector3(0f, 0.02f, 0f),
                new Vector3(1.25f, 0.26f, 1.05f), white, Vector3.zero, false);
        }

        // Cristaux de glace : 4 grands éclats translucides émissifs + scintillement.
        private static void IceCrystals(Transform parent, Vector3 pos, System.Random rng)
        {
            Transform group = PrimitiveBuilder.Group(parent, "IceCrystals", pos);
            Material ice = MaterialLibrary.GetIceTransparent(new Color(0.58f, 0.86f, 1f, 0.82f), 0.55f);
            PrimitiveBuilder.Sphere(group, "CrystalBase", new Vector3(0f, 0.02f, 0f),
                new Vector3(1.40f, 0.34f, 1.05f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float h = 0.75f + (float)rng.NextDouble() * 1.15f;
                Vector3 p = new Vector3((i - 1.5f) * 0.30f, h * 0.5f,
                    (float)rng.NextDouble() * 0.36f - 0.18f);
                Vector3 tilt = new Vector3((float)rng.NextDouble() * 16f - 8f, 0f,
                    (float)rng.NextDouble() * 28f - 14f);
                PrimitiveBuilder.Cone(group, "Crystal", p, 0.22f, h, ice, tilt, false);
            }
            PrimitiveBuilder.Star(group, "CrystalSparkle", new Vector3(0.18f, 1.65f, -0.18f), 0.28f,
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xCDEFFF), 1.8f));
        }

        private static void NorthPoleSign(Transform parent, Vector3 pos)
        {
            Transform sign = PrimitiveBuilder.Group(parent, "NorthPoleSign", pos, new Vector3(0f, -18f, 0f));
            PrimitiveBuilder.Cylinder(sign, "Post", new Vector3(0f, 1.0f, 0f), 0.09f, 2.0f,
                PrimitiveBuilder.MatHex(0x5C3D24));
            PrimitiveBuilder.Torus(sign, "PostRing", new Vector3(0f, 0.55f, 0f), 0.10f, 0.04f,
                PrimitiveBuilder.MatHex(0xD62839), new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Box(sign, "Board", new Vector3(0f, 1.88f, 0f),
                new Vector3(1.95f, 0.66f, 0.10f), PrimitiveBuilder.MatHex(0x9A3412));
            PrimitiveBuilder.Box(sign, "BoardSnow", new Vector3(0f, 2.25f, 0f),
                new Vector3(2.02f, 0.13f, 0.17f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            PrimitiveBuilder.Label(sign, "SignText", new Vector3(0f, 1.88f, -0.08f), "PÔLE NORD",
                DesignSystem.SoftWhite, 0.36f);
            PrimitiveBuilder.Star(sign, "SignStar", new Vector3(0f, 2.56f, 0f), 0.40f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.3f));
            PrimitiveBuilder.Box(sign, "ArrowBoard", new Vector3(0.28f, 1.18f, 0f),
                new Vector3(1.50f, 0.44f, 0.09f), PrimitiveBuilder.MatHex(0x0E7490),
                new Vector3(0f, 0f, -4f));
            PrimitiveBuilder.Cone(sign, "ArrowTip", new Vector3(1.16f, 1.13f, 0f), 0.26f, 0.44f,
                PrimitiveBuilder.MatHex(0x0E7490), new Vector3(0f, 0f, -90f), false);
            PrimitiveBuilder.Label(sign, "ArrowText", new Vector3(0.22f, 1.19f, -0.08f), "ATELIER",
                DesignSystem.SoftWhite, 0.28f);
            PrimitiveBuilder.Box(sign, "SignLantern", new Vector3(-0.76f, 1.52f, -0.12f),
                new Vector3(0.23f, 0.32f, 0.23f),
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD9A0), 2.45f), Vector3.zero, false);
            PrimitiveBuilder.Cone(sign, "SignLanternCap", new Vector3(-0.76f, 1.78f, -0.12f),
                0.23f, 0.22f, PrimitiveBuilder.MatHex(0x9A3412), Vector3.zero, false);
            PrimitiveBuilder.Sphere(sign, "SignSnow", new Vector3(0f, 0.03f, 0f),
                new Vector3(1.05f, 0.32f, 0.88f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
        }

        // =====================================================================
        // MÉTROPOLE NÉON — à développer (silhouettes + enseignes émissives)
        // =====================================================================
        private static void BuildNeonProps(Transform t, int variant, System.Random rng)
        {
            string[] signs = { "NEON", "HOTEL", "BAR", "CLUB", "RAMEN", "24H" };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -7f + i * 7f + (float)rng.NextDouble() * 1.5f;
                    float height = 5.5f + (float)rng.NextDouble() * 5.5f;
                    NeonBuilding(t, new Vector3(side * 8.2f, 0f, z), side, height, rng);
                }
                NeonBuilding(t, new Vector3(side * 11.5f, 0f, variant % 2 == 0 ? -3f : 4f), side,
                    9f + variant, rng);
                // Enseigne lumineuse près de la piste.
                Transform sign = PrimitiveBuilder.Group(t, "NeonSign",
                    new Vector3(side * 4.9f, 0f, variant % 2 == 0 ? 0f : -6f),
                    new Vector3(0f, side * 90f, 0f));
                Color signColor = side < 0 ? PrimitiveBuilder.Hex(0xFF4FD8) : DesignSystem.ElectricCyan;
                PrimitiveBuilder.Cylinder(sign, "SignPost", new Vector3(0f, 1.4f, 0f), 0.07f, 2.8f,
                    PrimitiveBuilder.MatHex(0x1B2340));
                PrimitiveBuilder.Box(sign, "SignBoard", new Vector3(0f, 3.15f, 0f),
                    new Vector3(1.9f, 0.72f, 0.10f), PrimitiveBuilder.MatHex(0x12082E));
                PrimitiveBuilder.Box(sign, "SignGlow", new Vector3(0f, 3.15f, -0.06f),
                    new Vector3(1.96f, 0.78f, 0.03f), MaterialLibrary.Get(signColor, 1.1f),
                    Vector3.zero, false);
                PrimitiveBuilder.Label(sign, "SignText", new Vector3(0f, 3.15f, -0.10f),
                    signs[(variant * 2 + (side < 0 ? 0 : 1)) % signs.Length], signColor, 0.42f);
                // Lampadaires cyan.
                for (int i = 0; i < 2; i++)
                {
                    Transform lamp = PrimitiveBuilder.Group(t, "NeonLamp",
                        new Vector3(side * 4.45f, 0f, -5f + i * 10f));
                    PrimitiveBuilder.Cylinder(lamp, "Pole", new Vector3(0f, 1.7f, 0f), 0.06f, 3.4f,
                        PrimitiveBuilder.MatHex(0x1B2340));
                    PrimitiveBuilder.Box(lamp, "LampHead", new Vector3(-side * 0.35f, 3.42f, 0f),
                        new Vector3(0.85f, 0.10f, 0.22f), MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.9f),
                        Vector3.zero, false);
                }
            }
            if (variant == 1 || variant == 3)
            {
                // Passerelle néon au-dessus de la piste.
                Transform bridge = PrimitiveBuilder.Group(t, "NeonBridge", new Vector3(0f, 0f, 1f));
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(bridge, "BridgePillar", new Vector3(side * 4.4f, 2.2f, 0f),
                        new Vector3(0.45f, 4.4f, 0.45f), PrimitiveBuilder.MatHex(0x1B2340));
                    PrimitiveBuilder.Box(bridge, "PillarGlow", new Vector3(side * 4.4f, 2.2f, -0.24f),
                        new Vector3(0.12f, 4.2f, 0.04f),
                        MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 1.7f), Vector3.zero, false);
                }
                PrimitiveBuilder.Box(bridge, "BridgeDeck", new Vector3(0f, 4.55f, 0f),
                    new Vector3(9.4f, 0.35f, 1.5f), PrimitiveBuilder.MatHex(0x232B4D));
                PrimitiveBuilder.Box(bridge, "BridgeGlow", new Vector3(0f, 4.32f, -0.55f),
                    new Vector3(9.4f, 0.09f, 0.06f), MaterialLibrary.Get(DesignSystem.ElectricCyan, 2f),
                    Vector3.zero, false);
                PrimitiveBuilder.Label(bridge, "BridgeText", new Vector3(0f, 4.58f, -0.80f), "NEON CITY",
                    DesignSystem.ElectricCyan, 0.34f);
            }
            // Flaques miroir néon sur les bas-côtés (pluie urbaine).
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    GameObject puddle = PrimitiveBuilder.Disc(t, "NeonPuddle",
                        new Vector3(side * 5.35f, 0.02f, -6.5f + i * 6.5f),
                        1.25f, 0.015f,
                        MaterialLibrary.GetTransparent(i % 2 == 0
                            ? new Color(0.30f, 0.80f, 1f, 0.28f)
                            : new Color(1f, 0.35f, 0.85f, 0.24f), 0.85f));
                    MeshRenderer puddleRenderer = puddle.GetComponent<MeshRenderer>();
                    if (puddleRenderer != null) puddleRenderer.sortingOrder = 1;
                }
            // Trafic aérien signature de la ville futuriste.
            BuildFlyingVehicles(t, variant, rng);
        }

        // Tour néon 5.0 : retraits étagés, grille de fenêtres lit/dark,
        // arêtes néon verticales, toit technique, auvent d'entrée lumineux.
        private static void NeonBuilding(Transform parent, Vector3 pos, int side, float height, System.Random rng)
        {
            Transform building = PrimitiveBuilder.Group(parent, "NeonBuilding", pos,
                new Vector3(0f, side * 90f, 0f));
            Color[] bodies = { PrimitiveBuilder.Hex(0x1B2340), PrimitiveBuilder.Hex(0x241547), PrimitiveBuilder.Hex(0x141B33) };
            Color bodyColor = bodies[rng.Next(3)];
            Material body = MaterialLibrary.GetSurface(bodyColor, 0.72f, 0.15f);
            Material bodyDark = MaterialLibrary.GetSurface(
                Color.Lerp(bodyColor, Color.black, 0.35f), 0.6f, 0.1f);
            Color edgeColor = side < 0 ? PrimitiveBuilder.Hex(0xFF4FD8)
                                       : DesignSystem.ElectricCyan;
            Material edge = MaterialLibrary.GetPulsing(edgeColor, pos.z * 0.07f, 1.8f, 2.0f, 0.35f);
            float h1 = height * 0.62f, h2 = height * 0.38f;
            PrimitiveBuilder.RoundedBox(building, "TowerLow", new Vector3(0f, h1 * 0.5f, 0f),
                new Vector3(3.5f, h1, 3.1f), 0.10f, body, Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(building, "TowerHigh",
                new Vector3(0.28f, h1 + h2 * 0.5f, 0.22f),
                new Vector3(2.65f, h2, 2.45f), 0.09f, bodyDark, Vector3.zero, false);
            PrimitiveBuilder.Box(building, "RoofSlab", new Vector3(0f, h1 + 0.07f, 0f),
                new Vector3(3.7f, 0.16f, 3.3f), bodyDark, Vector3.zero, false);
            PrimitiveBuilder.Box(building, "RoofParapet",
                new Vector3(0.28f, height + 0.10f, 0.22f),
                new Vector3(2.85f, 0.22f, 2.65f), body, Vector3.zero, false);
            // Arêtes néon verticales (signature, lisible de loin).
            for (int sx = -1; sx <= 1; sx += 2)
            {
                PrimitiveBuilder.Box(building, "NeonEdge",
                    new Vector3(sx * 1.74f, h1 * 0.5f, -1.52f),
                    new Vector3(0.09f, h1, 0.09f), edge, Vector3.zero, false);
                PrimitiveBuilder.Box(building, "NeonEdgeTop",
                    new Vector3(0.28f + sx * 1.30f, h1 + h2 * 0.5f, -0.98f),
                    new Vector3(0.08f, h2, 0.08f), edge, Vector3.zero, false);
            }
            // Grille de fenêtres : vitres chaudes/froides/éteintes.
            Color[] windows = { DesignSystem.ElectricCyan, PrimitiveBuilder.Hex(0xFFD9A0), PrimitiveBuilder.Hex(0xFF4FD8) };
            int rows = Mathf.Max(3, Mathf.RoundToInt(height / 1.25f));
            for (int i = 0; i < rows; i++)
            {
                float y = 1.05f + i * 1.22f;
                if (y > height - 0.55f) break;
                bool upper = y > h1;
                float faceZ = upper ? -1.02f : -1.57f;
                float x0 = upper ? -0.55f : -1.05f;
                for (int c = 0; c < 3; c++)
                {
                    int roll = rng.Next(5);
                    Material win = roll == 0
                        ? MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x0C1226), 0.9f)
                        : MaterialLibrary.Get(windows[rng.Next(3)], roll == 1 ? 0.75f : 1.35f);
                    PrimitiveBuilder.Box(building, "Window",
                        new Vector3(x0 + c * 0.92f + (upper ? 0.28f : 0f), y, faceZ),
                        new Vector3(0.66f, 0.78f, 0.05f), win, Vector3.zero, false);
                }
            }
            // Entrée : auvent néon + porte vitrée + halo au sol.
            PrimitiveBuilder.Box(building, "EntranceGlow", new Vector3(0f, 0.85f, -1.58f),
                new Vector3(1.25f, 1.65f, 0.06f),
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFE3B3), 1.5f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(building, "Canopy", new Vector3(0f, 1.82f, -1.85f),
                new Vector3(1.9f, 0.12f, 0.75f), bodyDark, Vector3.zero, false);
            PrimitiveBuilder.Box(building, "CanopyEdge", new Vector3(0f, 1.76f, -2.22f),
                new Vector3(1.9f, 0.09f, 0.06f), edge, Vector3.zero, false);
            // Toit technique : caisson, réservoir, antenne clignotante.
            PrimitiveBuilder.Box(building, "RoofUnit", new Vector3(-0.55f, height + 0.42f, 0.55f),
                new Vector3(1.05f, 0.62f, 0.9f), bodyDark, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(building, "RoofTank", new Vector3(1.0f, height + 0.62f, 0.65f),
                0.42f, 1.05f, body, Vector3.zero, false);
            PrimitiveBuilder.Cone(building, "RoofTankCap", new Vector3(1.0f, height + 1.32f, 0.65f),
                0.50f, 0.42f, bodyDark, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(building, "Antenna", new Vector3(0.28f, height + 0.85f, -0.35f),
                0.035f, 1.5f, bodyDark, Vector3.zero, false);
            PrimitiveBuilder.Sphere(building, "AntennaLight",
                new Vector3(0.28f, height + 1.68f, -0.35f), 0.15f,
                MaterialLibrary.GetPulsing(DesignSystem.CoralRed, pos.z * 0.1f, 2.2f, 3.2f, 0.6f),
                Vector3.zero, false);
        }

        // =====================================================================
        // JUNGLE MYSTÉRIEUSE — à développer (arbres, temple, cascade, lianes)
        // =====================================================================
        private static void BuildJungleProps(Transform t, int variant, System.Random rng)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                JungleTree(t, new Vector3(side * 5.8f, 0f, -7f), 1.0f, rng);
                JungleTree(t, new Vector3(side * 6.4f, 0f, 3f), 1.25f, rng);
                JungleTree(t, new Vector3(side * 9.0f, 0f, -1.5f), 1.6f, rng);
                JungleTree(t, new Vector3(side * 8.6f, 0f, 8f), 1.4f, rng);
                // Buissons + fleurs lumineuses près de la piste.
                for (int i = 0; i < 4; i++)
                {
                    float z = -8f + i * 5f + (float)rng.NextDouble() * 2f;
                    PrimitiveBuilder.Sphere(t, "Bush", new Vector3(side * 4.8f, 0.28f, z),
                        new Vector3(1.0f, 0.62f, 0.85f), PrimitiveBuilder.MatHex(0x2F6B3A), Vector3.zero, false);
                    Flower3D(t, new Vector3(side * 4.55f, 0.03f, z - 0.2f), 0.80f,
                        MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 1.2f),
                        MaterialLibrary.Get(DesignSystem.PremiumGold, 1.2f), i * 0.8f + side);
                }
                // Torches dorées.
                Transform torch = PrimitiveBuilder.Group(t, "Torch", new Vector3(side * 4.45f, 0f, 0f));
                PrimitiveBuilder.Cylinder(torch, "TorchPost", new Vector3(0f, 0.9f, 0f), 0.07f, 1.8f,
                    PrimitiveBuilder.MatHex(0x6B4423));
                PrimitiveBuilder.Cone(torch, "Flame", new Vector3(0f, 2.05f, 0f), 0.20f, 0.55f,
                    MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF9F1C), 2.0f), Vector3.zero, false);
                PrimitiveBuilder.Sphere(torch, "FlameHalo", new Vector3(0f, 2.05f, 0f), 0.85f,
                    MaterialLibrary.GetTransparent(new Color(1f, 0.65f, 0.25f, 0.14f), 0.9f),
                    Vector3.zero, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                FernCluster(t, new Vector3(side * 4.85f, 0f, -3.4f), 1.05f, side * 0.7f);
                FernCluster(t, new Vector3(side * 5.15f, 0f, 6.2f), 0.9f, side * 1.9f);
                GameObject puddle = PrimitiveBuilder.Disc(t, "JunglePuddle",
                    new Vector3(side * 5.5f, 0.018f, 0.8f), 1.05f, 0.015f,
                    MaterialLibrary.GetTransparent(
                        new Color(0.45f, 0.85f, 0.90f, 0.30f), 0.6f));
                MeshRenderer puddleRenderer = puddle.GetComponent<MeshRenderer>();
                if (puddleRenderer != null) puddleRenderer.sortingOrder = 1;
            }
            switch (variant)
            {
                case 0:
                    JungleTemple(t, new Vector3(-8.2f, 0f, 0f), -1);
                    break;
                case 1:
                    // Arche de lianes.
                    Transform arch = PrimitiveBuilder.Group(t, "VineArch", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Cylinder(arch, "ArchTrunk", new Vector3(side * 4.35f, 2.0f, 0f),
                            0.22f, 4.0f, PrimitiveBuilder.MatHex(0x6B4423));
                    }
                    PrimitiveBuilder.Cylinder(arch, "ArchVine", new Vector3(0f, 4.05f, 0f), 0.20f, 8.9f,
                        PrimitiveBuilder.MatHex(0x2F6B3A), new Vector3(0f, 0f, 90f));
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -3.6f + i * 0.9f;
                        PrimitiveBuilder.Sphere(arch, "ArchLeaf", new Vector3(x, 4.05f, 0f), 0.55f,
                            PrimitiveBuilder.MatHex(i % 2 == 0 ? 0x2F9E44 : 0x37D995), Vector3.zero, false);
                        PrimitiveBuilder.Cylinder(arch, "HangingVine", new Vector3(x, 3.55f, -0.1f),
                            0.035f, 0.75f, PrimitiveBuilder.MatHex(0x2F6B3A), Vector3.zero, false);
                    }
                    break;
                case 2:
                    JungleWaterfall(t, new Vector3(8.4f, 0f, -2f), 1);
                    JungleTemple(t, new Vector3(-8.6f, 0f, 5f), -1);
                    break;
                default:
                    JungleTemple(t, new Vector3(8.2f, 0f, 2f), 1);
                    JungleWaterfall(t, new Vector3(-8.4f, 0f, -5f), -1);
                    BuildJungleSuspensionBridge(t);
                    break;
            }
        }

        private static void JungleTree(Transform parent, Vector3 pos, float scale, System.Random rng)
        {
            Transform tree = PrimitiveBuilder.Group(parent, "JungleTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            tree.localScale = Vector3.one * scale;
            Material bark = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423));
            PrimitiveBuilder.CapsuleBetween(tree, "TrunkLow",
                new Vector3(0f, 0f, 0f), new Vector3(0.10f, 1.15f, 0.04f), 0.50f, bark, true);
            PrimitiveBuilder.CapsuleBetween(tree, "TrunkHigh",
                new Vector3(0.10f, 1.05f, 0.04f), new Vector3(-0.08f, 2.25f, -0.03f), 0.38f, bark, true);
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + 0.4f;
                PrimitiveBuilder.CapsuleBetween(tree, "JungleRoot",
                    new Vector3(Mathf.Cos(a) * 0.14f, 0.34f, Mathf.Sin(a) * 0.14f),
                    new Vector3(Mathf.Cos(a) * 0.72f, 0.02f, Mathf.Sin(a) * 0.72f),
                    0.20f, bark, false);
                PrimitiveBuilder.CapsuleBetween(tree, "JungleBranch",
                    new Vector3(-0.02f, 2.02f, 0f),
                    new Vector3(Mathf.Cos(a) * 0.92f, 2.72f + (i % 2) * 0.28f,
                        Mathf.Sin(a) * 0.92f), 0.20f, bark, false);
            }
            Material leaf = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F9E44));
            Material leafDark = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x1E7A46));
            Material leafLight = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x37D995));
            PrimitiveBuilder.Sphere(tree, "Canopy", new Vector3(0f, 2.95f, 0f),
                new Vector3(2.45f, 1.65f, 2.45f), leafDark);
            PrimitiveBuilder.Sphere(tree, "CanopyTop", new Vector3(0.35f, 3.72f, 0.2f),
                new Vector3(1.65f, 1.20f, 1.65f), leaf);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f + 0.35f;
                float r = i % 2 == 0 ? 1.02f : 0.78f;
                SmallSphere(tree, "CanopyCluster",
                    new Vector3(Mathf.Cos(a) * r, 2.72f + (i % 3) * 0.34f,
                        Mathf.Sin(a) * r),
                    new Vector3(1.05f, 0.72f, 1.05f),
                    i % 3 == 0 ? leafLight : i % 2 == 0 ? leaf : leafDark,
                    new Vector3(0f, -a * Mathf.Rad2Deg, (i % 2 == 0 ? -8f : 8f)), true);
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = i / 4f * Mathf.PI * 2f + 0.25f;
                Vector3 top = new Vector3(Mathf.Cos(angle) * 0.98f, 2.48f,
                    Mathf.Sin(angle) * 0.98f);
                PrimitiveBuilder.CapsuleBetween(tree, "Vine", top,
                    top + new Vector3(Mathf.Cos(angle) * 0.10f, -1.18f,
                        Mathf.Sin(angle) * 0.10f), 0.07f,
                    PrimitiveBuilder.MatHex(0x2F6B3A), false);
                SmallSphere(tree, "VineLeaf", top + new Vector3(0f, -0.72f, 0f),
                    new Vector3(0.42f, 0.16f, 0.26f), leafLight,
                    new Vector3(0f, -angle * Mathf.Rad2Deg, -18f), false);
                SmallSphere(tree, "JungleFruit", top + new Vector3(0f, -1.22f, 0f),
                    0.17f, MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFFD166),
                        i * 0.23f, 1.65f), Vector3.zero, false);
            }
        }

        private static void JungleTemple(Transform parent, Vector3 pos, int side)
        {
            Transform temple = PrimitiveBuilder.Group(parent, "Temple", pos, new Vector3(0f, side * 90f, 0f));
            Material stone = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x9A8B6F));
            Material stoneDark = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x77694F));
            for (int i = 0; i < 3; i++)
            {
                float size = 4.6f - i * 1.05f;
                PrimitiveBuilder.Box(temple, "TempleStep", new Vector3(0f, 0.45f + i * 0.9f, 0f),
                    new Vector3(size, 0.9f, size * 0.82f), i % 2 == 0 ? stone : stoneDark);
            }
            PrimitiveBuilder.Box(temple, "TempleTop", new Vector3(0f, 3.25f, 0f),
                new Vector3(1.7f, 1.15f, 1.5f), stone);
            PrimitiveBuilder.Box(temple, "TempleDoor", new Vector3(0f, 3.15f, -0.78f),
                new Vector3(0.72f, 0.95f, 0.06f), MaterialLibrary.Get(DesignSystem.PremiumGold, 1.3f),
                Vector3.zero, false);
            PrimitiveBuilder.Star(temple, "TempleStar", new Vector3(0f, 4.25f, 0f), 0.55f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Sphere(temple, "TempleMoss", new Vector3(s * 1.7f, 1.35f, -1.2f),
                    new Vector3(1.1f, 0.45f, 0.7f),
                    MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F9E44)), Vector3.zero, false);
                // Colonnes sculptées + lianes + torche du parvis.
                PrimitiveBuilder.Cylinder(temple, "TempleColumn",
                    new Vector3(s * 1.55f, 1.55f, -1.85f), 0.26f, 3.1f, stone);
                PrimitiveBuilder.Box(temple, "ColumnCapital",
                    new Vector3(s * 1.55f, 3.22f, -1.85f),
                    new Vector3(0.72f, 0.28f, 0.72f), stoneDark, Vector3.zero, false);
                PrimitiveBuilder.CapsuleBetween(temple, "TempleVine",
                    new Vector3(s * 1.55f, 3.1f, -2.05f),
                    new Vector3(s * 1.30f, 1.15f, -2.02f), 0.07f,
                    MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F7A3E)), false);
                PrimitiveBuilder.Cylinder(temple, "TempleTorch",
                    new Vector3(s * 2.35f, 0.75f, -2.15f), 0.07f, 1.5f,
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)),
                    Vector3.zero, false);
                PrimitiveBuilder.Cone(temple, "TempleFlame",
                    new Vector3(s * 2.35f, 1.72f, -2.15f), 0.19f, 0.52f,
                    MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFF9F1C), s, 2.2f, 4.5f, 0.4f),
                    Vector3.zero, false);
                Rock3D(temple, new Vector3(s * 2.5f, 0f, -0.9f),
                    new Vector3(1.05f, 0.8f, 0.9f), stoneDark,
                    MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F9E44)), s * 1.4f);
            }
        }

        private static void JungleWaterfall(Transform parent, Vector3 pos, int side)
        {
            Transform fall = PrimitiveBuilder.Group(parent, "Waterfall", pos, new Vector3(0f, side * 90f, 0f));
            PrimitiveBuilder.Box(fall, "Cliff", new Vector3(0f, 2.2f, 0.7f),
                new Vector3(3.6f, 4.4f, 1.6f), PrimitiveBuilder.MatHex(0x77694F));
            PrimitiveBuilder.Box(fall, "CliffTop", new Vector3(0f, 4.55f, 0.55f),
                new Vector3(3.9f, 0.45f, 2.0f),
                MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F9E44)));
            Rock3D(fall, new Vector3(-1.85f, 0f, -0.2f),
                new Vector3(1.7f, 2.5f, 1.6f),
                MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x77694F)),
                MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F9E44)), 0.9f);
            Rock3D(fall, new Vector3(1.9f, 0f, 0.1f),
                new Vector3(1.55f, 2.1f, 1.5f),
                MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x8A7A5C)),
                MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x37D995)), 2.4f);
            PrimitiveBuilder.Box(fall, "FallSheet", new Vector3(0f, 2.1f, -0.25f),
                new Vector3(1.55f, 4.2f, 0.18f),
                MaterialLibrary.GetTransparent(new Color(0.45f, 0.85f, 1f, 0.62f), 0.55f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(fall, "FallSheetInner", new Vector3(0.28f, 2.0f, -0.38f),
                new Vector3(0.72f, 4.0f, 0.10f),
                MaterialLibrary.GetTransparent(new Color(0.82f, 0.96f, 1f, 0.55f), 0.7f),
                Vector3.zero, false);
            PrimitiveBuilder.Disc(fall, "FallPool", new Vector3(0f, 0.04f, -1.35f), 1.55f, 0.06f,
                MaterialLibrary.GetTransparent(new Color(0.30f, 0.80f, 0.95f, 0.80f), 0.4f));
            for (int i = 0; i < 5; i++)
            {
                PrimitiveBuilder.Sphere(fall, "Foam", new Vector3(-0.7f + i * 0.35f, 0.16f, -0.55f),
                    0.34f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
            }
        }

        // =====================================================================
        // DÉSERT DORÉ — à développer (dunes, pyramides, oasis, canyons)
        // =====================================================================
        private static void BuildDesertProps(Transform t, int variant, System.Random rng)
        {
            Material sand = PrimitiveBuilder.MatHex(0xE7B958);
            Material sandDark = PrimitiveBuilder.MatHex(0xD9A44A);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -7.5f + i * 7f + (float)rng.NextDouble() * 2f;
                    PrimitiveBuilder.Sphere(t, "Dune", new Vector3(side * (7.5f + i * 1.6f), -0.55f, z),
                        new Vector3(5.5f, 1.9f, 4.2f), i % 2 == 0 ? sand : sandDark, Vector3.zero, false);
                }
                PalmTree(t, new Vector3(side * 5.3f, 0f, variant % 2 == 0 ? -4f : 5f), 1.0f, rng);
                // Lanternes dorées le long de la piste.
                Transform lantern = PrimitiveBuilder.Group(t, "DesertLantern",
                    new Vector3(side * 4.45f, 0f, variant % 2 == 0 ? 4f : -4f));
                PrimitiveBuilder.Cylinder(lantern, "Post", new Vector3(0f, 1.1f, 0f), 0.06f, 2.2f,
                    PrimitiveBuilder.MatHex(0x8B5E34));
                PrimitiveBuilder.Box(lantern, "LanternGlass", new Vector3(0f, 2.42f, 0f),
                    new Vector3(0.30f, 0.40f, 0.30f), MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD9A0), 1.9f),
                    Vector3.zero, false);
                PrimitiveBuilder.Pyramid(lantern, "LanternCap", new Vector3(0f, 2.78f, 0f),
                    new Vector3(0.52f, 0.34f, 0.52f),
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Cactus(t, new Vector3(side * 5.15f, 0f, variant % 2 == 0 ? 6.8f : -6.8f),
                    1.0f, side);
                Rock3D(t, new Vector3(side * 4.95f, 0f, variant % 2 == 0 ? -1.8f : 2.2f),
                    new Vector3(1.15f, 0.85f, 1.0f),
                    MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xC98F3D)),
                    MaterialLibrary.GetSand(PrimitiveBuilder.Hex(0xF0BE68)), side * 1.2f);
                GrassTuft(t, new Vector3(side * 4.75f, 0f, 3.6f), 0.85f,
                    PrimitiveBuilder.Hex(0xC9A84A), side * 0.9f);
            }
            switch (variant)
            {
                case 0:
                    PyramidProp(t, new Vector3(-10.5f, 0f, -2f), 5.2f);
                    BuildDesertTemple(t, new Vector3(9.2f, 0f, 3f), 1);
                    break;
                case 1:
                    // Arche de pierre dorée.
                    Transform arch = PrimitiveBuilder.Group(t, "StoneArch", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Box(arch, "ArchPillar", new Vector3(side * 4.4f, 2.1f, 0f),
                            new Vector3(0.65f, 4.2f, 0.65f), PrimitiveBuilder.MatHex(0xC9A86A));
                        PrimitiveBuilder.Pyramid(arch, "ArchCap", new Vector3(side * 4.4f, 4.55f, 0f),
                            new Vector3(0.95f, 0.7f, 0.95f),
                            MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f));
                    }
                    PrimitiveBuilder.Box(arch, "ArchLintel", new Vector3(0f, 4.35f, 0f),
                        new Vector3(9.6f, 0.62f, 0.72f), PrimitiveBuilder.MatHex(0xC9A86A));
                    PrimitiveBuilder.Star(arch, "ArchStar", new Vector3(0f, 4.35f, -0.42f), 0.55f,
                        MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x14B8A6), 0.7f));
                    break;
                case 2:
                    // Oasis : bassin turquoise + palmiers.
                    PrimitiveBuilder.Disc(t, "OasisPool", new Vector3(-6.6f, 0.03f, 1f), 2.1f, 0.06f,
                        MaterialLibrary.GetTransparent(new Color(0.08f, 0.72f, 0.65f, 0.88f), 0.45f));
                    PalmTree(t, new Vector3(-5.2f, 0f, -0.6f), 1.15f, rng);
                    PalmTree(t, new Vector3(-8.0f, 0f, 2.6f), 0.95f, rng);
                    BuildDesertTemple(t, new Vector3(9.2f, 0f, -2f), 1);
                    break;
                default:
                    // Canyon : parois stratifiées des deux côtés.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Color[] strata =
                        {
                            PrimitiveBuilder.Hex(0xB45309), PrimitiveBuilder.Hex(0xD97706),
                            PrimitiveBuilder.Hex(0xC98F3D), PrimitiveBuilder.Hex(0x9A3412)
                        };
                        for (int i = 0; i < 4; i++)
                        {
                            PrimitiveBuilder.Box(t, "CanyonWall",
                                new Vector3(side * (8.6f + i * 0.55f), 0.9f + i * 1.55f, 0f),
                                new Vector3(3.2f - i * 0.35f, 1.7f, 19f),
                                PrimitiveBuilder.Mat(strata[i]), Vector3.zero, false);
                        }
                    }
                    break;
            }
        }

        private static void PyramidProp(Transform parent, Vector3 pos, float size)
        {
            Transform pyramid = PrimitiveBuilder.Group(parent, "Pyramid", pos, new Vector3(0f, 45f, 0f));
            Material pyramidStone = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xD9A44A));
            Material pyramidDark = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xB8842F));
            for (int i = 0; i < 3; i++)
            {
                float f = 1f - i * 0.27f;
                PrimitiveBuilder.Pyramid(pyramid, "PyramidTier",
                    new Vector3(0f, size * (0.20f + i * 0.185f), 0f),
                    new Vector3(size * f, size * 0.42f, size * f),
                    i % 2 == 0 ? pyramidStone : pyramidDark, Vector3.zero, false);
            }
            PrimitiveBuilder.Pyramid(pyramid, "PyramidCap", new Vector3(0f, size * 0.70f, 0f),
                new Vector3(size * 0.22f, size * 0.17f, size * 0.22f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f));
            for (int sx = -1; sx <= 1; sx += 2)
                PrimitiveBuilder.Cylinder(pyramid, "PyramidColumn",
                    new Vector3(sx * size * 0.14f, size * 0.16f, -size * 0.46f),
                    size * 0.035f, size * 0.32f, pyramidDark, Vector3.zero, false);
            PrimitiveBuilder.Box(pyramid, "PyramidLintel",
                new Vector3(0f, size * 0.34f, -size * 0.46f),
                new Vector3(size * 0.42f, size * 0.07f, size * 0.10f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(pyramid, "PyramidDoor", new Vector3(0f, size * 0.14f, -size * 0.40f),
                new Vector3(size * 0.16f, size * 0.28f, 0.08f),
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0x14B8A6), 0.9f), Vector3.zero, false);
        }

        private static void PalmTree(Transform parent, Vector3 pos, float scale, System.Random rng)
        {
            Transform palm = PrimitiveBuilder.Group(parent, "PalmTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            palm.localScale = Vector3.one * scale;
            Material trunk = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34));
            Material trunkDark = PrimitiveBuilder.MatHex(0x6B4423);
            // Tronc courbé en segments + anneaux d'écorce.
            Vector3 point = Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Cylinder(palm, "TrunkSegment", point + new Vector3(i * 0.10f, 0.45f, 0f),
                    0.16f - i * 0.018f, 0.98f, trunk, new Vector3(0f, 0f, -11f));
                PrimitiveBuilder.Torus(palm, "PalmRing",
                    point + new Vector3(i * 0.10f + 0.08f, 0.78f, 0f),
                    0.16f - i * 0.018f, 0.032f, trunkDark,
                    new Vector3(90f, 0f, -11f), false);
                point += new Vector3(0.20f, 0.88f, 0f);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                PrimitiveBuilder.CapsuleBetween(palm, "PalmRoot",
                    new Vector3(0f, 0.22f, 0f),
                    new Vector3(Mathf.Cos(a) * 0.48f, 0.02f, Mathf.Sin(a) * 0.48f),
                    0.15f, trunkDark, false);
            }
            Vector3 crown = point + new Vector3(0.05f, 0.25f, 0f);
            Material leaf = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x1F9D66));
            Material leafLight = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2FBE7A));
            SmallSphere(palm, "PalmCrownHeart", crown, new Vector3(0.52f, 0.42f, 0.52f),
                trunkDark, Vector3.zero, true);
            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                // Deux volumes épais par fronde : base relevée puis pointe
                // tombante, au lieu d'une ellipse plate unique.
                SmallSphere(palm, "FrondBase", crown + dir * 0.62f + Vector3.up * 0.30f,
                    new Vector3(1.28f, 0.24f, 0.46f), i % 2 == 0 ? leaf : leafLight,
                    new Vector3(Mathf.Sin(angle) * 24f, -angle * Mathf.Rad2Deg,
                        -Mathf.Cos(angle) * 24f), true);
                SmallSphere(palm, "FrondTip", crown + dir * 1.42f + Vector3.up * 0.08f,
                    new Vector3(1.05f, 0.19f, 0.36f), i % 2 == 0 ? leafLight : leaf,
                    new Vector3(Mathf.Sin(angle) * -18f, -angle * Mathf.Rad2Deg,
                        Mathf.Cos(angle) * 18f), false);
                PrimitiveBuilder.CapsuleBetween(palm, "FrondStem",
                    crown + dir * 0.12f + Vector3.up * 0.10f,
                    crown + dir * 1.05f + Vector3.up * 0.30f, 0.07f, leaf, false);
            }
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(palm, "Coconut",
                    crown + new Vector3((i - 1) * 0.20f, -0.18f, 0.10f), 0.20f, trunk, Vector3.zero, false);
            }
        }


        // ---------- fond de ciel par circuit (5.0, non-VIP) ----------
        // Le ciel/brouillard global reste piloté par le bootstrap ; ici on
        // ajoute la profondeur visible dans le segment : astre signature
        // (1 variante sur 4, pas de répétition en ligne), nuages en grappes
        // animés, bancs de brume latéraux teintés par circuit. Far_ = culé
        // au loin, aucune lumière temps réel, matériaux cachés partagés.
        private static void BuildCircuitBackdrop(Transform t, TrackId track, int variant)
        {
            TrackDefinition def = GameCatalog.Track(track);
            Transform far = PrimitiveBuilder.Group(t, "Far_SkyBackdrop", Vector3.zero);
            Color mistColor;
            float mistAlpha;
            switch (track)
            {
                case TrackId.NeonCity:
                    mistColor = new Color(0.55f, 0.30f, 0.95f); mistAlpha = 0.13f; break;
                case TrackId.Jungle:
                case TrackId.EnchantedForest:
                    mistColor = new Color(0.55f, 0.95f, 0.75f); mistAlpha = 0.14f; break;
                case TrackId.GoldenDesert:
                    mistColor = new Color(1f, 0.72f, 0.38f); mistAlpha = 0.12f; break;
                case TrackId.TropicalIsland:
                    mistColor = new Color(0.85f, 0.97f, 1f); mistAlpha = 0.10f; break;
                case TrackId.VolcanoKingdom:
                    mistColor = new Color(0.85f, 0.42f, 0.28f); mistAlpha = 0.15f; break;
                case TrackId.FantasyMountains:
                    mistColor = new Color(0.78f, 0.88f, 1f); mistAlpha = 0.17f; break;
                default: // glace / village : brume bleue de neige
                    mistColor = new Color(0.80f, 0.90f, 1f); mistAlpha = 0.14f; break;
            }
            // Bancs de brume bas latéraux (jamais sur la piste : lisibilité).
            for (int side = -1; side <= 1; side += 2)
            {
                FogBank(far, new Vector3(side * 10.5f, 0.85f,
                        variant % 2 == 0 ? -4.5f : 4.5f),
                    new Vector3(7.5f, 1.5f, 4.2f), mistColor, mistAlpha);
                FogBank(far, new Vector3(side * 13.5f, 2.1f,
                        variant % 2 == 0 ? 5.5f : -5.5f),
                    new Vector3(9f, 2.2f, 5f), mistColor, mistAlpha * 0.75f);
            }
            // Nuages en grappes (jour) / voiles teintés (nuit), animés doux.
            bool day = def.DayFactor > 0.35f;
            Material cloudMat = day
                ? PrimitiveBuilder.Mat(DesignSystem.SoftWhite)
                : MaterialLibrary.GetTransparent(new Color(
                    mistColor.r, mistColor.g, mistColor.b, 0.20f), 0.35f);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                Transform cloud = PrimitiveBuilder.Group(far, "Anim_SkyCloud",
                    new Vector3(side * (11.5f + variant * 0.8f),
                        10.5f + i * 1.6f + variant * 0.35f,
                        (variant % 2 == 0 ? 6f : -2f) + i * 5f));
                SmallSphere(cloud, "CloudMain", Vector3.zero,
                    new Vector3(5.2f, 1.55f, 2.5f), cloudMat, Vector3.zero, false);
                SmallSphere(cloud, "CloudTop", new Vector3(0.9f, 0.62f, 0.2f),
                    new Vector3(3.3f, 1.35f, 2.1f), cloudMat, Vector3.zero, false);
                SmallSphere(cloud, "CloudSide", new Vector3(-1.9f, 0.28f, -0.3f),
                    new Vector3(2.7f, 1.05f, 1.9f), cloudMat, Vector3.zero, false);
                RegisterAnim(cloud, EnvironmentAnimMode.BobY,
                    variant * 1.3f + i * 2.1f, 0.5f, 0.32f);
            }
            // Astre signature : uniquement variante 0 (landmark périodique).
            if (variant != 0) return;
            bool sun = track == TrackId.GoldenDesert ||
                       track == TrackId.TropicalIsland ||
                       track == TrackId.FantasyMountains;
            Vector3 astroPos = sun ? new Vector3(12.5f, 13.5f, 13f)
                                   : new Vector3(-12.5f, 12.5f, 13f);
            Color astroColor = track == TrackId.VolcanoKingdom
                ? PrimitiveBuilder.Hex(0xFF7A4A)
                : track == TrackId.NeonCity ? PrimitiveBuilder.Hex(0xFF9FE8)
                : sun ? PrimitiveBuilder.Hex(0xFFE9A8)
                      : PrimitiveBuilder.Hex(0xEAF4FF);
            SmallSphere(far, sun ? "SkySun" : "SkyMoon", astroPos,
                new Vector3(3.4f, 3.4f, 0.9f),
                MaterialLibrary.Get(astroColor, sun ? 1.7f : 1.25f),
                Vector3.zero, false);
            GameObject halo = SmallSphere(far, "SkyAstroHalo", astroPos,
                new Vector3(6.2f, 6.2f, 1.2f),
                MaterialLibrary.GetTransparent(new Color(
                    astroColor.r, astroColor.g, astroColor.b, 0.16f), 0.9f),
                Vector3.zero, false);
            MeshRenderer haloRenderer = halo.GetComponent<MeshRenderer>();
            if (haloRenderer != null) haloRenderer.sortingOrder = 1;
            if (!sun)
            {
                // Croissant : disque d'ombre décalé + anneau néon en ville.
                SmallSphere(far, "MoonShadow", astroPos + new Vector3(0.85f, 0.45f, -0.35f),
                    new Vector3(2.9f, 2.9f, 0.8f),
                    MaterialLibrary.GetTransparent(new Color(
                        def.SkyColor.r, def.SkyColor.g, def.SkyColor.b, 0.88f), 0f),
                    Vector3.zero, false);
                if (track == TrackId.NeonCity)
                    PrimitiveBuilder.Torus(far, "MoonHoloRing", astroPos,
                        2.55f, 0.07f,
                        MaterialLibrary.GetPulsing(DesignSystem.ElectricCyan, 0.4f, 1.9f),
                        new Vector3(72f, 0f, 18f), false);
            }
        }

        private static void LogMergeStats(string name, MergeStats stats)
        {
            Debug.Log("[Perf] segment " + name + " renderers " +
                      stats.RenderersBefore + " -> " + stats.RenderersAfter +
                      " buckets=" + stats.Buckets +
                      " piecesFusionnees=" + stats.PiecesMerged +
                      " tris=" + stats.Triangles +
                      " palette=" + EnvironmentMeshMerger.PaletteMaterialCount);
        }

        // ---------- particules ambiantes (budget mobile, météo pilotable) ----------
        // Le profil météo (EnvironmentZones) décide des précipitations :
        // neige UNIQUEMENT sur les circuits/zones neige (V2.0), jamais
        // d'effet global figé. Budgets 1.3.0 réduits (débits/max), bruit
        // CPU réservé aux couches proches, culling d'émission par
        // distance + qualité adaptative via DecorCulling. Systèmes
        // préchauffés, recyclés avec le segment, zéro allocation/frame.
        private static void BuildAmbientParticles(Transform parent, TrackId track,
            EnvironmentZone zone, int variantOrIndex)
        {
            WeatherProfile weather = EnvironmentZones.HasInternalZones(track)
                ? EnvironmentZones.GetZoneWeather(track, zone)
                : EnvironmentZones.GetTrackWeather(track);
            // MÉTÉO STRICTE 5.0 : neige UNIQUEMENT Royaume de glace /
            // Village de Noël, même si un profil amont la demandait.
            if (weather.Precipitation == PrecipitationType.Snow &&
                track != TrackId.IceKingdom && track != TrackId.ChristmasVillage)
                weather.Precipitation = PrecipitationType.None;
            float k = Mathf.Clamp01(weather.Intensity);
            float accent = Mathf.Clamp(weather.AccentIntensity, 0f, 1.5f);

            // Occasionnel intégré aux segments (en plus de la modulation
            // globale par distance du directeur) : averses de l'île sur
            // 1 variante sur 4, neige du village allégée 1 segment sur 2.
            if (track == TrackId.TropicalIsland &&
                weather.Precipitation == PrecipitationType.Rain)
                k *= variantOrIndex == 2 ? 1f : variantOrIndex == 3 ? 0.25f : 0f;
            if (track == TrackId.ChristmasVillage &&
                weather.Precipitation == PrecipitationType.Snow)
                k *= variantOrIndex % 2 == 0 ? 1f : 0.30f;

            switch (weather.Precipitation)
            {
                case PrecipitationType.Sparks: // accent néon (forçage/legacy)
                    AddParticles(parent, "AmbientSparks",
                        new Color(0.45f, 0.85f, 1f, 0.90f), new Vector3(0f, 0.9f, 0f),
                        16f * k, 0.04f, 0.10f, 4.5f, 64, 0.25f,
                        new Vector3(0f, 3.4f, 0f), new Vector3(17f, 6.8f, SegmentLength));
                    break;
                case PrecipitationType.Pollen:
                    AddParticles(parent, "AmbientPollen",
                        new Color(1f, 0.88f, 0.45f, 0.85f), new Vector3(0.18f, -0.22f, 0f),
                        13f * k, 0.045f, 0.11f, 6f, 64, 0.35f,
                        new Vector3(0f, 3.4f, 0f), new Vector3(17f, 6.8f, SegmentLength));
                    break;
                case PrecipitationType.Sand: // désert : poussière portée par le vent
                    AddParticles(parent, "AmbientSandWind",
                        new Color(1f, 0.70f, 0.30f, 0.55f), new Vector3(3.4f, 0.10f, 0f),
                        26f * k, 0.035f, 0.085f, 4f, 80, 0.20f,
                        new Vector3(0f, 3.2f, 0f), new Vector3(17f, 6.4f, SegmentLength));
                    break;
                case PrecipitationType.Leaves: // forêt : feuilles + brume basse
                    AddParticles(parent, "AmbientLeaves",
                        new Color(0.45f, 0.95f, 0.55f, 0.85f), new Vector3(0.55f, -0.65f, 0f),
                        15f * k, 0.09f, 0.20f, 6.5f, 80, 0.70f,
                        new Vector3(0f, 3.8f, 0f), new Vector3(16f, 7.6f, SegmentLength));
                    AddParticles(parent, "AmbientMist",
                        new Color(0.75f, 0.95f, 0.90f, 0.10f), new Vector3(0.35f, 0.02f, 0f),
                        5f * k, 1.0f, 1.9f, 6f, 30, 0.15f,
                        new Vector3(0f, 1.1f, 0f), new Vector3(18f, 2.2f, SegmentLength));
                    break;
                case PrecipitationType.Ash: // volcan : cendres + braises montantes
                    AddParticles(parent, "AmbientAsh",
                        new Color(0.62f, 0.58f, 0.60f, 0.75f), new Vector3(0.7f, -0.55f, 0f),
                        20f * k, 0.05f, 0.13f, 6f, 90, 0.45f,
                        new Vector3(0f, 4.0f, 0f), new Vector3(17f, 8f, SegmentLength));
                    AddParticles(parent, "AmbientEmbers",
                        new Color(1f, 0.48f, 0.16f, 0.95f), new Vector3(0.25f, 1.15f, 0f),
                        11f * k, 0.04f, 0.10f, 4f, 56, 0.55f,
                        new Vector3(0f, 1.6f, 0f), new Vector3(15f, 3.2f, SegmentLength));
                    break;
                case PrecipitationType.Mist: // montagnes : brouillard + vent
                    AddParticles(parent, "AmbientFog",
                        new Color(0.85f, 0.92f, 1f, 0.09f), new Vector3(1.5f, 0.03f, 0f),
                        5f * k, 0.9f, 1.7f, 5f, 30, 0.10f,
                        new Vector3(0f, 1.3f, 0f), new Vector3(19f, 2.6f, SegmentLength));
                    AddParticles(parent, "AmbientWindStreaks",
                        new Color(0.90f, 0.97f, 1f, 0.55f), new Vector3(3.2f, -0.15f, 0f),
                        13f * k, 0.05f, 0.11f, 3.5f, 56, 0.20f,
                        new Vector3(0f, 2.8f, 0f), new Vector3(17f, 5.6f, SegmentLength));
                    break;
                case PrecipitationType.Rain:
                    // Pluie lisible : jungle dense, ville néons, île averses.
                    AddParticles(parent, "AmbientRain",
                        track == TrackId.NeonCity
                            ? new Color(0.55f, 0.85f, 1f, 0.65f)
                            : new Color(0.65f, 0.85f, 1f, 0.60f),
                        new Vector3(0.7f, -8.5f, 0f),
                        110f * k, 0.030f, 0.055f, 1.15f, 170, 0f,
                        new Vector3(0f, 4.6f, 0f), new Vector3(18f, 9.2f, SegmentLength),
                        stretched: true);
                    // Éclaboussures au sol.
                    AddParticles(parent, "RainSplashes",
                        new Color(0.80f, 0.92f, 1f, 0.70f), new Vector3(0f, 0.55f, 0f),
                        26f * k, 0.05f, 0.11f, 0.45f, 60, 0f,
                        new Vector3(0f, 0.12f, 0f), new Vector3(13f, 0.24f, SegmentLength));
                    break;
                case PrecipitationType.Snow:
                {
                    bool tunnel = zone == EnvironmentZone.IceTunnel &&
                                  track == TrackId.IceKingdom;
                    // 1) Voile fin lointain (profondeur, sans bruit CPU)
                    AddParticles(parent, "SnowfallFine",
                        new Color(0.92f, 0.96f, 1f, 0.82f), new Vector3(0.30f, -0.80f, 0f),
                        14f * k, 0.035f, 0.08f, 7f, 90, 0f,
                        new Vector3(0f, 4.2f, 0f), new Vector3(20f, 8.4f, SegmentLength));
                    // 2) Flocons moyens près de la piste (lisibles, vitesse)
                    AddParticles(parent, "Snowfall",
                        new Color(1f, 1f, 1f, 0.97f), new Vector3(0.45f, -1.10f, 0f),
                        18f * k, 0.09f, 0.21f, 6f, 110, 0.50f,
                        new Vector3(0f, 3.8f, 0f), new Vector3(16f, 7.6f, SegmentLength));
                    // 3) Gros flocons de premier plan (parallaxe, rares)
                    AddParticles(parent, "SnowfallBig",
                        new Color(1f, 1f, 1f, 0.92f), new Vector3(0.55f, -1.35f, 0f),
                        4.5f * k, 0.22f, 0.38f, 5f, 24, 0f,
                        new Vector3(0f, 3.2f, 0f), new Vector3(11f, 6.4f, SegmentLength));
                    if (accent > 0.05f)
                        AddParticles(parent, "GoldenSparkles",
                            tunnel ? new Color(0.45f, 0.90f, 1f, 0.94f)
                                   : new Color(1f, 0.78f, 0.35f, 0.92f),
                            new Vector3(0.12f, 0.28f, 0f),
                            7f * accent, 0.035f, 0.09f, 5.5f, 45, 0.65f,
                            new Vector3(0f, 2.1f, 0f), new Vector3(13f, 4.2f, SegmentLength));
                    break;
                }
                default: // aucune précipitation : accent seul si demandé
                    if (accent > 0.05f)
                        AddParticles(parent, "AccentSparkles",
                            new Color(1f, 0.85f, 0.55f, 0.85f), new Vector3(0.10f, 0.30f, 0f),
                            7f * accent, 0.035f, 0.085f, 5.5f, 40, 0.6f,
                            new Vector3(0f, 2.1f, 0f), new Vector3(13f, 4.2f, SegmentLength));
                    break;
            }

            // Accent signature par circuit (lucioles, étincelles néon…),
            // sauf neige qui a déjà ses étincelles dorées ci-dessus.
            if (accent > 0.05f && weather.Precipitation != PrecipitationType.Snow)
            {
                Color accentColor;
                string accentName;
                switch (track)
                {
                    case TrackId.NeonCity:
                        accentColor = new Color(1f, 0.45f, 0.85f, 0.85f);
                        accentName = "AccentNeonSparks"; break;
                    case TrackId.Jungle:
                    case TrackId.EnchantedForest:
                        accentColor = new Color(0.55f, 1f, 0.60f, 0.92f);
                        accentName = "AccentFireflies"; break;
                    case TrackId.TropicalIsland:
                        accentColor = new Color(1f, 0.90f, 0.55f, 0.85f);
                        accentName = "AccentSunSparkles"; break;
                    case TrackId.Paris: // poussière dorée du crépuscule
                        accentColor = new Color(1f, 0.72f, 0.42f, 0.90f);
                        accentName = "AccentParisGold"; break;
                    case TrackId.NewYork: // scintillements bleutés du jour
                        accentColor = new Color(0.72f, 0.88f, 1f, 0.85f);
                        accentName = "AccentNyDaylight"; break;
                    default:
                        accentColor = new Color(1f, 0.78f, 0.35f, 0.88f);
                        accentName = "AccentSparkles"; break;
                }
                AddParticles(parent, accentName, accentColor,
                    new Vector3(0.08f, 0.24f, 0f),
                    7f * accent, 0.035f, 0.09f, 5.5f, 44, 0.6f,
                    new Vector3(0f, 2.1f, 0f), new Vector3(13f, 4.2f, SegmentLength));
            }
        }

        private static void AddParticles(Transform parent, string name, Color color,
            Vector3 velocity, float rate, float sizeMin, float sizeMax, float lifetime,
            int maxParticles, float noiseStrength, Vector3 shapePos, Vector3 shapeScale,
            bool stretched = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.maxParticles = maxParticles;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = 0f;
            // Hors écran / segment masqué : simulation en pause, pas de
            // rattrapage coûteux au retour (pooling).
            main.cullingMode = ParticleSystemCullingMode.Pause;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = shapePos;
            shape.scale = shapeScale;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(velocity.x - 0.28f, velocity.x + 0.28f);
            vel.y = new ParticleSystem.MinMaxCurve(velocity.y - 0.16f, velocity.y + 0.16f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);

            // Tourbillon doux : les flocons/lucioles dérivent sans script.
            // Bruit = coût CPU par particule : réservé aux couches proches.
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = noiseStrength > 0.01f;
            noise.strength = noiseStrength;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.30f;
            noise.damping = true;

            ParticleSystem.ColorOverLifetimeModule colorModule = ps.colorOverLifetime;
            colorModule.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(1f, 0.85f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorModule.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialLibrary.GetParticle();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (stretched)
                {
                    // Pluie : traînées verticales, jamais des points ronds.
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.lengthScale = 2.4f;
                    renderer.velocityScale = 0.055f;
                }
            }
        }
    }
}
