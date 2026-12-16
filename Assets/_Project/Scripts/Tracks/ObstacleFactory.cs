using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Obstacles procéduraux reskinés par circuit + badge de lisibilité obligatoire.
    /// PRIORITÉ : Royaume de glace (barrière givrée, branche, bonhomme de neige, traîneau-rampe).
    /// Autres circuits : silhouettes distinctes plus simples, à développer.
    /// Racine posée sur la voie (x = lane * 2,2), gameplay libre de régler z.
    /// Face joueur = -Z. Aucun collider (collision logique).
    /// </summary>
    public static class ObstacleFactory
    {
        public const float LaneWidth = 2.2f;

        /// <summary>API historique : un obstacle par action (compatibilité).</summary>
        public static GameObject Create(TrackId track, ObstacleAction action, int lane)
        {
            ObstacleKind kind;
            switch (action)
            {
                case ObstacleAction.Jump: kind = ObstacleKind.JumpBarrier; break;
                case ObstacleAction.Slide: kind = ObstacleKind.SlideArch; break;
                case ObstacleAction.Dodge: kind = ObstacleKind.Snowman; break;
                default: kind = ObstacleKind.TrainRamp; break;
            }
            return CreateKind(track, kind, lane, TrackPlanner.DefaultLength(kind), 0, false);
        }

        /// <summary>
        /// Crée un obstacle FROST RUN par type. Origine au sol, centrée sur la
        /// voie, face joueur = -Z. Pour train/wagon, l'origine est le CENTRE
        /// du corps (longueur length en Z, front vers -Z, toit à TopY).
        /// Aucun collider (collision logique TrackManager).
        /// </summary>
        public static GameObject CreateKind(TrackId track, ObstacleKind kind, int lane,
            float length, int variant, bool hasRamp)
        {
            lane = Mathf.Clamp(lane, -1, 1);
            ObstacleAction action = TrackPlanner.ActionOf(kind);
            GameObject root = new GameObject("Obstacle_" + kind);
            root.transform.position = new Vector3(lane * LaneWidth, 0f, 0f);
            Transform t = root.transform;

            // Ombre au sol douce, proportionnée à l'emprise.
            float shadowRadius = kind == ObstacleKind.TrainRamp ? 1.0f : 1.20f;
            GameObject shadow = PrimitiveBuilder.Disc(t, "GroundShadow", new Vector3(0f, 0.02f, 0f),
                shadowRadius, 0.02f,
                MaterialLibrary.GetTransparent(new Color(0.02f, 0.04f, 0.10f, 0.44f)));
            float shadowZ = kind == ObstacleKind.TrainRamp ? 1.7f
                : (kind == ObstacleKind.Wagon || kind == ObstacleKind.ChristmasTrain)
                    ? length * 0.48f : 0.62f;
            shadow.transform.localScale = new Vector3(shadow.transform.localScale.x,
                shadow.transform.localScale.y, shadow.transform.localScale.z * shadowZ);

            ObstacleView view = root.AddComponent<ObstacleView>();
            view.Lane = lane;
            view.Action = action;
            view.Kind = kind;
            view.Length = length;
            view.HasRamp = hasRamp;

            switch (kind)
            {
                case ObstacleKind.GiftCrates: BuildGiftCrates(t, track, variant); break;
                case ObstacleKind.FallenPine: BuildFallenPine(t, track); break;
                case ObstacleKind.IceBlocks: BuildIceBlocks(t, track, variant); break;
                case ObstacleKind.GiantSnowball: BuildGiantSnowball(t, track, view); break;
                case ObstacleKind.IceWall: BuildIceWall(t, track); break;
                case ObstacleKind.Wagon: BuildWagon(t, length, variant, false); view.TopY = WagonRoofY; break;
                case ObstacleKind.ChristmasTrain: BuildTrain(t, length, variant); view.TopY = TrackPlanner.TrainRoofHeight; break;
                case ObstacleKind.JumpBarrier: BuildJump(t, track); break;
                case ObstacleKind.SlideArch: BuildSlide(t, track); break;
                case ObstacleKind.Snowman: BuildDodge(t, track); break;
                default: BuildTrainRamp(t); break;
            }

            // P1 LISIBILITÉ : empreinte danger au sol (bandeau
            // rouge/blanc face joueur + cadre sombre) sur tout
            // obstacle, quel que soit le reskin du circuit : la voie
            // bloquée se lit dès l'entrée dans le brouillard.
            BuildDangerFootprint(t, kind, action, length);

            // Kits premium (inactifs par défaut, activés par ObstacleView
            // quand le planificateur assigne le mouvement correspondant).
            if (kind == ObstacleKind.ChristmasTrain) BuildIncomingTrainKit(t, length, view);
            if (kind == ObstacleKind.Snowman) BuildSlideTrailKit(t, track, view);

            view.CauseFr = "Collision avec : " + NameFr(track, kind) + " !";
            view.CauseEn = "You crashed into the " + NameEn(track, kind) + "!";
            BuildBadge(t, action, kind, length, view);

            // Fusion statique 1.3.0 : le corps de l'obstacle est combiné
            // par matériau quantifié sur la palette partagée (le badge,
            // couleurs d'action exactes, est fusionné à part sans
            // quantification). Les groupes pilotés (badge billboard,
            // kits train arrivant/doré, traînée, boule roulante) sont
            // fusionnés séparément dans leur propre scope pour garder
            // leurs animations/activations.
            MergeOptions bodyOptions = MergeOptions.Decor;
            // Pas de tier détail : le culling item est global, le split
            // n'ajoutait qu'un draw call par matériau mixte (audit 5.0.1).
            bodyOptions.SplitDetailTier = false;
            bodyOptions.ExcludedGroups = new[]
            {
                "Badge", "WarningBeacon", "GoldenTrim",
                "SlideTrail", "RollingBall",
            };
            EnvironmentMeshMerger.MergeStaticDecor(root, bodyOptions);
            if (view.Badge != null)
                EnvironmentMeshMerger.MergeStaticDecor(view.Badge.gameObject,
                    MergeOptions.Gameplay(null));
            if (view.WarningVisual != null)
                EnvironmentMeshMerger.MergeStaticDecor(
                    view.WarningVisual.gameObject, MergeOptions.Gameplay(null));
            if (view.GoldenVisual != null)
                EnvironmentMeshMerger.MergeStaticDecor(
                    view.GoldenVisual.gameObject, MergeOptions.Gameplay(null));
            if (view.SlideTrailVisual != null)
                EnvironmentMeshMerger.MergeStaticDecor(
                    view.SlideTrailVisual.gameObject, MergeOptions.Gameplay(null));
            if (view.RollingVisual != null)
                EnvironmentMeshMerger.MergeStaticDecor(
                    view.RollingVisual.gameObject, MergeOptions.Gameplay(null));
            // Badge masqué par défaut (4.0.1) : seul TrackManager le
            // rallume au spawn pour un des 3 obstacles tutoriel de
            // début de course. Hors début, aucun texte sur l'obstacle.
            view.SetBadgeVisible(false);
            return root;
        }

        public const float WagonRoofY = 2.35f;

        // ---------- Empreinte danger P1 (lisibilité précoce) ----------
        // Bandeau rayé rouge/blanc (identité Noël ELARUSH) posé au sol
        // devant l'obstacle, pleine largeur de voie, + liserés sombres
        // latéraux. Rampe = opportunité : bandeau doré/vert.
        private static void BuildDangerFootprint(Transform t, ObstacleKind kind,
            ObstacleAction action, float length)
        {
            bool longBlock = kind == ObstacleKind.Wagon
                || kind == ObstacleKind.ChristmasTrain;
            float frontZ = longBlock ? -length * 0.5f - 0.28f
                : kind == ObstacleKind.TrainRamp ? -1.78f : -0.72f;
            bool ramp = kind == ObstacleKind.TrainRamp;
            Material stripeA = MaterialLibrary.Get(
                ramp ? DesignSystem.SuccessGreen : DesignSystem.CoralRed, 1.35f);
            Material stripeB = MaterialLibrary.Get(
                ramp ? DesignSystem.PremiumGold : DesignSystem.SoftWhite, 0.85f);
            Material outline = PrimitiveBuilder.MatHex(0x101A38);
            // Cadre sombre sous le bandeau (contour sur chaussée claire).
            PrimitiveBuilder.Box(t, "DangerOutline",
                new Vector3(0f, 0.018f, frontZ),
                new Vector3(2.10f, 0.036f, 0.40f), outline,
                Vector3.zero, false);
            for (int i = 0; i < 5; i++)
                PrimitiveBuilder.Box(t, "DangerStripe",
                    new Vector3(-0.80f + i * 0.40f, 0.042f, frontZ),
                    new Vector3(0.40f, 0.05f, 0.30f),
                    i % 2 == 0 ? stripeA : stripeB,
                    new Vector3(0f, 24f, 0f), false);
            if (!longBlock && !ramp)
            {
                // Liserés latéraux sombres : emprise de la voie bloquée.
                for (int side = -1; side <= 1; side += 2)
                    PrimitiveBuilder.Box(t, "DangerSide",
                        new Vector3(side * 1.02f, 0.020f, -0.05f),
                        new Vector3(0.09f, 0.04f, 1.30f), outline,
                        Vector3.zero, false);
            }
            // Puce d'action sans texte au-dessus du bandeau : losange
            // émissif couleur d'action (vert saut, orange glisse,
            // rouge esquive), visible de loin, aucun texte hors tuto.
            Color chipColor = action == ObstacleAction.Jump
                ? DesignSystem.SuccessGreen
                : action == ObstacleAction.Slide
                    ? PrimitiveBuilder.Hex(0xF97316)
                    : action == ObstacleAction.Dodge
                        ? DesignSystem.CoralRed : DesignSystem.PremiumGold;
            if (!longBlock)
                PrimitiveBuilder.Box(t, "ActionChip",
                    new Vector3(0f, 0.30f, frontZ - 0.05f),
                    new Vector3(0.30f, 0.30f, 0.06f),
                    MaterialLibrary.Get(chipColor, 1.7f),
                    new Vector3(0f, 0f, 45f), false);
        }

        // ---------- Kit train ARRIVANT : gyrophare, faisceau, garniture dorée ----------
        // Construit une fois par train poolé, groupes inactifs tant que le
        // planificateur n'a pas assigné IncomingTrain / Golden.
        private static void BuildIncomingTrainKit(Transform t, float length, ObstacleView view)
        {
            float frontZ = -length * 0.5f;

            Transform warning = PrimitiveBuilder.Group(t, "WarningBeacon",
                new Vector3(0f, 0f, frontZ));
            Material beaconRed = MaterialLibrary.Get(DesignSystem.CoralRed, 2.4f);
            Material beaconGold = MaterialLibrary.Get(DesignSystem.PremiumGold, 2.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Sphere(warning, "BeaconLight",
                    new Vector3(side * 0.84f, 2.86f, -0.14f), 0.44f, beaconRed,
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(warning, "BeaconCore",
                    new Vector3(side * 0.84f, 2.86f, -0.30f), 0.24f, beaconGold,
                    Vector3.zero, false);
                PrimitiveBuilder.Cylinder(warning, "BeaconPost",
                    new Vector3(side * 0.82f, 2.58f, -0.05f), 0.045f, 0.22f,
                    PrimitiveBuilder.MatHex(0x1F2937), Vector3.zero, false);
            }
            // Faisceau de phare vers le joueur (-Z), voile transparent.
            // 1.3.0 : plus large/long et phare central émissif, le train
            // arrivant doit s'imposer dès l'entrée dans le brouillard.
            PrimitiveBuilder.Cone(warning, "HeadlightBeam",
                new Vector3(0f, 1.55f, -3.4f), 1.55f, 6.2f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.88f, 0.62f, 0.22f), 1.5f),
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Sphere(warning, "HeadlightCore",
                new Vector3(0f, 1.55f, -0.30f), 0.52f,
                MaterialLibrary.Get(new Color(1f, 0.90f, 0.66f), 2.6f),
                Vector3.zero, false);
            PrimitiveBuilder.Torus(warning, "HeadlightRing",
                new Vector3(0f, 1.55f, -0.34f), 0.34f, 0.07f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.4f),
                Vector3.zero, false);
            // Marque d'avertissement sans texte (aucun texte sur les
            // obstacles hors tutoriel) : losange rouge émissif, le
            // gyrophare + phare + klaxon portent l'alerte.
            PrimitiveBuilder.Box(warning, "WarningMark",
                new Vector3(0f, 3.42f, -0.20f),
                new Vector3(0.42f, 0.42f, 0.06f),
                MaterialLibrary.Get(DesignSystem.CoralRed, 2.0f),
                new Vector3(0f, 0f, 45f), false);
            warning.gameObject.SetActive(false);
            view.WarningVisual = warning;

            Transform golden = PrimitiveBuilder.Group(t, "GoldenTrim", Vector3.zero);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.0f);
            Material goldGlow = MaterialLibrary.Get(DesignSystem.PremiumGold, 1.9f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(golden, "GoldenStripe",
                    new Vector3(side * 1.01f, 2.18f, 0f),
                    new Vector3(0.05f, 0.22f, length * 0.97f), gold, Vector3.zero, false);
                int bulbs = Mathf.Max(3, Mathf.RoundToInt(length / 2.0f));
                for (int i = 0; i < bulbs; i++)
                {
                    float z = -length * 0.5f + length * (i + 0.5f) / bulbs;
                    PrimitiveBuilder.Sphere(golden, "GoldenBulb",
                        new Vector3(side * 0.92f, TrackPlanner.TrainRoofHeight + 0.14f, z),
                        0.15f, goldGlow, Vector3.zero, false);
                }
            }
            PrimitiveBuilder.Star(golden, "GoldenCrownStar",
                new Vector3(0f, 3.05f, frontZ - 0.18f), 0.72f, gold);
            PrimitiveBuilder.Torus(golden, "GoldenFrontRing",
                new Vector3(0f, 1.78f, frontZ - 0.24f), 0.48f, 0.07f, gold,
                Vector3.zero, false);
            golden.gameObject.SetActive(false);
            view.GoldenVisual = golden;
        }

        // ---------- Traînée de neige du bonhomme qui glisse latéralement ----------
        private static void BuildSlideTrailKit(Transform t, TrackId track, ObstacleView view)
        {
            Transform trail = PrimitiveBuilder.Group(t, "SlideTrail",
                new Vector3(0.75f, 0.10f, 0.15f));
            ObstaclePalette palette = PaletteFor(track);
            Material white = palette.Cap;
            Material ice = MaterialLibrary.Get(palette.Accent, 0.8f);
            for (int i = 0; i < 5; i++)
            {
                PrimitiveBuilder.Sphere(trail, "SnowSpray",
                    new Vector3(i * 0.22f, 0.05f + i * 0.07f, (i % 2) * 0.18f - 0.09f),
                    new Vector3(0.42f - i * 0.05f, 0.20f, 0.34f), white,
                    Vector3.zero, false);
                PrimitiveBuilder.Star(trail, "IceSpark",
                    new Vector3(i * 0.24f, 0.28f + i * 0.05f, -0.12f), 0.14f, ice);
            }
            trail.gameObject.SetActive(false);
            view.SlideTrailVisual = trail;
        }

        // ---------- badge tutoriel (début de course uniquement) ----------
        // Construit masqué ; TrackManager pose le libellé localisé et
        // ne l'affiche que sur les 3 obstacles d'enseignement.
        private static void BuildBadge(Transform parent, ObstacleAction action, ObstacleKind kind, float length, ObstacleView view)
        {
            string text;
            Color color;
            float y;
            switch (action)
            {
                case ObstacleAction.Jump:
                    text = "↑ SAUTE"; color = DesignSystem.SuccessGreen; y = 1.46f; break;
                case ObstacleAction.Slide:
                    text = "↓ GLISSE"; color = PrimitiveBuilder.Hex(0xF97316); y = 2.12f; break;
                case ObstacleAction.Dodge:
                    text = "←→ GLISSE"; color = DesignSystem.CoralRed; y = 2.34f; break;
                default:
                    text = "RAMPE !"; color = DesignSystem.PremiumGold; y = 2.00f; break;
            }

            float badgeZ = 0f;
            if (kind == ObstacleKind.ChristmasTrain) { y = 3.28f; badgeZ = -length * 0.5f + 0.6f; }
            else if (kind == ObstacleKind.Wagon) { y = 3.00f; badgeZ = -length * 0.5f + 0.6f; }
            else if (kind == ObstacleKind.GiantSnowball) { y = 2.42f; }
            Transform badge = PrimitiveBuilder.Group(parent, "Badge", new Vector3(0f, y, badgeZ));
            // Échelle de base réduite (1.3.0) : panneau lisible mais qui
            // ne recouvre plus le HUD haut ; ObstacleView applique son
            // pulse/échelle distance par-dessus cette base.
            badge.localScale = Vector3.one * 0.84f;
            // Cadre couleur action (émissif léger) + panneau bleu nuit + texte Baloo2.
            PrimitiveBuilder.Box(badge, "BadgeBorder", new Vector3(0f, 0f, 0.02f),
                new Vector3(1.78f, 0.56f, 0.05f), MaterialLibrary.Get(color, 0.45f), Vector3.zero, false);
            PrimitiveBuilder.Box(badge, "BadgePanel", new Vector3(0f, 0f, -0.015f),
                new Vector3(1.66f, 0.45f, 0.06f), PrimitiveBuilder.Mat(DesignSystem.MidnightNavy),
                Vector3.zero, false);
            TextMesh label = PrimitiveBuilder.Label(badge, "BadgeLabel", new Vector3(0f, 0.01f, -0.07f),
                text, color, 0.33f);
            // Petite pointe vers l'obstacle.
            PrimitiveBuilder.Cone(badge, "BadgePointer", new Vector3(0f, -0.42f, 0f),
                0.13f, 0.24f, MaterialLibrary.Get(color, 0.45f), new Vector3(0f, 0f, 180f), false);

            view.Badge = badge;
            view.BadgeLabel = label;
            view.FitBadgeLabel();
        }

        // ---------- noms / causes (par circuit) ----------
        private static string NameFr(TrackId track, ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.JumpBarrier:
                    switch (track)
                    {
                        case TrackId.ChristmasVillage: return "caisses du marché";
                        case TrackId.EnchantedForest: return "champignons lumineux";
                        case TrackId.TropicalIsland: return "planches de surf";
                        case TrackId.VolcanoKingdom: return "rochers de lave";
                        case TrackId.FantasyMountains: return "rochers d'altitude";
                        case TrackId.NeonCity: return "barrière laser";
                        case TrackId.Jungle: return "tronc moussu";
                        case TrackId.GoldenDesert: return "rocher du désert";
                        case TrackId.Paris: return "barrière de chantier parisienne";
                        case TrackId.NewYork: return "barrière de travaux";
                        default: return "barrière givrée";
                    }
                case ObstacleKind.GiftCrates: return "caisses de cadeaux";
                case ObstacleKind.FallenPine:
                    return track == TrackId.TropicalIsland ? "palmier tombé"
                        : track == TrackId.NeonCity ? "poutre tombée"
                        : track == TrackId.VolcanoKingdom ? "pilier de basalte"
                        : track == TrackId.Paris ? "platane tombé"
                        : track == TrackId.NewYork ? "poteau tombé"
                        : "sapin tombé";
                case ObstacleKind.IceBlocks:
                    switch (track)
                    {
                        case TrackId.VolcanoKingdom: return "blocs de basalte";
                        case TrackId.GoldenDesert: return "blocs de grès";
                        case TrackId.Jungle: return "blocs de temple";
                        case TrackId.EnchantedForest: return "blocs moussus";
                        case TrackId.TropicalIsland: return "caisses du port";
                        case TrackId.NeonCity: return "blocs holographiques";
                        case TrackId.FantasyMountains: return "blocs de cristal";
                        case TrackId.Paris: return "blocs de pierre taillée";
                        case TrackId.NewYork: return "blocs de béton";
                        default: return "blocs de glace";
                    }
                case ObstacleKind.SlideArch:
                    switch (track)
                    {
                        case TrackId.ChristmasVillage: return "auvent du marché";
                        case TrackId.EnchantedForest: return "arche de racines";
                        case TrackId.TropicalIsland: return "arche de palmiers";
                        case TrackId.VolcanoKingdom: return "arche de basalte";
                        case TrackId.FantasyMountains: return "arche rocheuse";
                        case TrackId.NeonCity: return "enseigne néon";
                        case TrackId.Jungle: return "arche de lianes";
                        case TrackId.GoldenDesert: return "arche de pierre";
                        case TrackId.Paris: return "auvent de café";
                        case TrackId.NewYork: return "panneau d'avenue";
                        default: return "branche givrée";
                    }
                case ObstacleKind.Snowman:
                    switch (track)
                    {
                        case TrackId.ChristmasVillage: return "stand de marché";
                        case TrackId.EnchantedForest: return "champignon géant";
                        case TrackId.TropicalIsland: return "parasol géant";
                        case TrackId.VolcanoKingdom: return "gardien de lave";
                        case TrackId.FantasyMountains: return "rocher et pin";
                        case TrackId.NeonCity: return "drone de sécurité";
                        case TrackId.Jungle: return "plante carnivore";
                        case TrackId.GoldenDesert: return "chariot de marché";
                        case TrackId.Paris: return "kiosque parisien";
                        case TrackId.NewYork: return "taxi jaune";
                        default: return "bonhomme de neige";
                    }
                case ObstacleKind.GiantSnowball:
                    switch (track)
                    {
                        case TrackId.VolcanoKingdom: return "boule de lave";
                        case TrackId.TropicalIsland: return "ballon de plage géant";
                        case TrackId.GoldenDesert: return "boule de sable";
                        case TrackId.NeonCity: return "sphère holographique";
                        case TrackId.Jungle: return "boule de lianes";
                        case TrackId.EnchantedForest: return "boule de mousse";
                        case TrackId.FantasyMountains: return "boule de roche";
                        case TrackId.Paris: return "boule de pierre roulante";
                        case TrackId.NewYork: return "boule de béton roulante";
                        default: return "boule de neige géante";
                    }
                case ObstacleKind.IceWall:
                    switch (track)
                    {
                        case TrackId.VolcanoKingdom: return "mur de basalte";
                        case TrackId.GoldenDesert: return "mur de grès";
                        case TrackId.Jungle: return "mur du temple";
                        case TrackId.EnchantedForest: return "mur de racines";
                        case TrackId.TropicalIsland: return "palissade du port";
                        case TrackId.NeonCity: return "mur holographique";
                        case TrackId.FantasyMountains: return "mur de cristal";
                        case TrackId.Paris: return "mur de pierre parisien";
                        case TrackId.NewYork: return "mur de béton";
                        default: return "mur de glace";
                    }
                case ObstacleKind.Wagon: return "wagon de Noël";
                case ObstacleKind.ChristmasTrain: return "train de Noël";
                default: return "rampe";
            }
        }

        private static string NameEn(TrackId track, ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.JumpBarrier: return "barrier";
                case ObstacleKind.GiftCrates: return "gift crates";
                case ObstacleKind.FallenPine: return "fallen tree";
                case ObstacleKind.IceBlocks: return "blocks";
                case ObstacleKind.SlideArch: return "arch";
                case ObstacleKind.Snowman:
                    switch (track)
                    {
                        case TrackId.ChristmasVillage: return "market stall";
                        case TrackId.EnchantedForest: return "giant mushroom";
                        case TrackId.TropicalIsland: return "giant umbrella";
                        case TrackId.VolcanoKingdom: return "lava guardian";
                        case TrackId.FantasyMountains: return "boulder";
                        case TrackId.NeonCity: return "security drone";
                        case TrackId.Jungle: return "carnivorous plant";
                        case TrackId.GoldenDesert: return "market cart";
                        case TrackId.Paris: return "Paris kiosk";
                        case TrackId.NewYork: return "yellow cab";
                        default: return "snowman";
                    }
                case ObstacleKind.GiantSnowball: return "giant ball";
                case ObstacleKind.IceWall: return "wall";
                case ObstacleKind.Wagon: return "Christmas wagon";
                case ObstacleKind.ChristmasTrain: return "Christmas train";
                default: return "ramp";
            }
        }

        // ---------- SAUTE (hauteur ≈ 0,95) ----------
        private static void BuildJump(Transform t, TrackId track)
        {
            if (track == TrackId.IceKingdom)
            {
                Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
                Material red = PrimitiveBuilder.MatHex(0xD62839);
                Material ice = PrimitiveBuilder.MatHex(0x9FD8FF);
                // Barrière rayée rouge/blanc, neige sur le dessus, glaçons dessous.
                PrimitiveBuilder.Box(t, "Barrier", new Vector3(0f, 0.56f, 0f),
                    new Vector3(1.92f, 0.60f, 0.26f), white);
                for (int i = 0; i < 5; i++)
                {
                    PrimitiveBuilder.Box(t, "Stripe", new Vector3(-0.76f + i * 0.38f, 0.56f, -0.14f),
                        new Vector3(0.20f, 0.72f, 0.03f), red, new Vector3(0f, 0f, 32f), false);
                }
                PrimitiveBuilder.Sphere(t, "SnowTop", new Vector3(0f, 0.88f, 0f),
                    new Vector3(1.98f, 0.22f, 0.36f), white);
                for (int i = 0; i < 6; i++)
                {
                    PrimitiveBuilder.Cone(t, "Icicle", new Vector3(-0.80f + i * 0.32f, 0.16f, -0.05f),
                        0.055f, 0.24f, MaterialLibrary.GetTransparent(new Color(0.75f, 0.92f, 1f, 0.75f)),
                        new Vector3(0f, 0f, 180f), false);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "Post", new Vector3(side * 0.92f, 0.45f, 0f),
                        0.09f, 0.90f, ice);
                    PrimitiveBuilder.Sphere(t, "PostSnow", new Vector3(side * 0.92f, 0.93f, 0f), 0.22f, white);
                    PrimitiveBuilder.Sphere(t, "WarningLight", new Vector3(side * 0.92f, 0.93f, -0.10f),
                        0.11f, MaterialLibrary.Get(DesignSystem.CoralRed, 1.6f), Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "SnowMound", new Vector3(side * 0.85f, 0.05f, 0.18f),
                        new Vector3(0.55f, 0.20f, 0.45f), white);
                    // Pieds en coin + embout doré du poteau.
                    PrimitiveBuilder.Wedge(t, "PostFoot", new Vector3(side * 0.92f, 0.07f, -0.10f),
                        new Vector3(0.30f, 0.14f, 0.62f), PrimitiveBuilder.MatHex(0x8B5E34),
                        new Vector3(0f, 180f, 0f));
                    PrimitiveBuilder.Torus(t, "PostRing", new Vector3(side * 0.92f, 0.72f, 0f),
                        0.10f, 0.032f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f),
                        new Vector3(90f, 0f, 0f), false);
                }
                // Planches de bois : rainures + guirlande lumineuse sur le dessus.
                Material groove = PrimitiveBuilder.MatHex(0xC9D6E8);
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Box(t, "PlankGroove", new Vector3(0f, 0.38f + i * 0.18f, -0.145f),
                        new Vector3(1.86f, 0.035f, 0.02f), groove, Vector3.zero, false);
                Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan };
                for (int i = 0; i < 7; i++)
                    PrimitiveBuilder.Sphere(t, "BarrierBulb",
                        new Vector3(-0.78f + i * 0.26f, 0.97f, -0.10f), 0.085f,
                        MaterialLibrary.Get(bulbs[i % 3], 1.8f), Vector3.zero, false);
                // Mini-sapins givrés aux extrémités (silhouette cartoon).
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cone(t, "SidePine", new Vector3(side * 1.02f, 0.42f, 0.22f),
                        0.30f, 0.85f, PrimitiveBuilder.MatHex(0x166534));
                    PrimitiveBuilder.Cone(t, "SidePineSnow", new Vector3(side * 1.02f, 0.72f, 0.22f),
                        0.17f, 0.42f, white, Vector3.zero, false);
                }
            }
            else if (track == TrackId.NeonCity)
            {
                Material dark = PrimitiveBuilder.MatHex(0x1B2340);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(t, "Post", new Vector3(side * 0.90f, 0.48f, 0f),
                        new Vector3(0.16f, 0.96f, 0.22f), dark);
                    PrimitiveBuilder.Box(t, "PostGlow", new Vector3(side * 0.90f, 0.48f, -0.12f),
                        new Vector3(0.06f, 0.80f, 0.03f), MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.5f),
                        Vector3.zero, false);
                }
                PrimitiveBuilder.Box(t, "TopBar", new Vector3(0f, 0.92f, 0f),
                    new Vector3(1.96f, 0.12f, 0.20f), dark);
                Color[] lasers = { PrimitiveBuilder.Hex(0xFF4FD8), DesignSystem.CoralRed, PrimitiveBuilder.Hex(0xFF4FD8) };
                for (int i = 0; i < 3; i++)
                {
                    PrimitiveBuilder.Cylinder(t, "Laser", new Vector3(0f, 0.28f + i * 0.26f, 0f),
                        0.038f, 1.80f, MaterialLibrary.Get(lasers[i], 2.0f), new Vector3(0f, 0f, 90f), false);
                }
            }
            else if (track == TrackId.Jungle)
            {
                Material bark = PrimitiveBuilder.MatHex(0x6B4423);
                PrimitiveBuilder.Cylinder(t, "Log", new Vector3(0f, 0.38f, 0f), 0.37f, 1.92f, bark,
                    new Vector3(0f, 0f, 90f));
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Disc(t, "LogEnd", new Vector3(side * 0.97f, 0.38f, 0f), 0.30f, 0.04f,
                        PrimitiveBuilder.MatHex(0xD9B36A), new Vector3(0f, 0f, 90f));
                }
                for (int i = 0; i < 5; i++)
                {
                    PrimitiveBuilder.Sphere(t, "Moss", new Vector3(-0.7f + i * 0.35f, 0.72f, 0.05f),
                        new Vector3(0.34f, 0.16f, 0.30f), PrimitiveBuilder.MatHex(0x2F9E44), Vector3.zero, false);
                }
                PrimitiveBuilder.Cone(t, "MushroomCap", new Vector3(0.55f, 0.82f, -0.18f), 0.13f, 0.12f,
                    PrimitiveBuilder.MatHex(0xFF4655), Vector3.zero, false);
                PrimitiveBuilder.Cylinder(t, "MushroomStem", new Vector3(0.55f, 0.72f, -0.18f), 0.045f, 0.12f,
                    PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
            }
            else if (track == TrackId.ChristmasVillage)
            {
                // Barrière du marché : caisses + tonneaux + guirlande.
                Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x9A6B3F));
                PrimitiveBuilder.Box(t, "MarketCrateL", new Vector3(-0.55f, 0.36f, 0f),
                    new Vector3(0.85f, 0.72f, 0.80f), wood, new Vector3(0f, 7f, 0f));
                PrimitiveBuilder.Cylinder(t, "MarketBarrel", new Vector3(0.52f, 0.42f, 0f),
                    0.40f, 0.84f, MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0xB07A45)));
                PrimitiveBuilder.Torus(t, "BarrelRing", new Vector3(0.52f, 0.62f, 0f),
                    0.41f, 0.035f, PrimitiveBuilder.MatHex(0x5C3D24), new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Box(t, "GiftOnCrate", new Vector3(-0.50f, 0.92f, -0.05f),
                    new Vector3(0.52f, 0.40f, 0.52f), PrimitiveBuilder.MatHex(0xD62839),
                    new Vector3(0f, -12f, 0f));
                PrimitiveBuilder.Sphere(t, "SnowCap", new Vector3(0.52f, 0.88f, 0f),
                    new Vector3(0.78f, 0.16f, 0.78f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan };
                for (int i = 0; i < 6; i++)
                    PrimitiveBuilder.Sphere(t, "GarlandBulb",
                        new Vector3(-0.80f + i * 0.32f, 0.78f - Mathf.Sin(i / 5f * Mathf.PI) * 0.14f, -0.44f),
                        0.085f, MaterialLibrary.Get(bulbs[i % 3], 1.8f), Vector3.zero, false);
            }
            else if (track == TrackId.EnchantedForest)
            {
                // Champignons lumineux à enjamber.
                for (int i = 0; i < 3; i++)
                {
                    float x = -0.62f + i * 0.62f;
                    float h = i == 1 ? 0.95f : 0.72f;
                    PrimitiveBuilder.Cylinder(t, "MushStem", new Vector3(x, h * 0.38f, 0f),
                        0.20f, h * 0.76f, PrimitiveBuilder.MatHex(0xF2E8D8));
                    PrimitiveBuilder.Sphere(t, "MushCap", new Vector3(x, h, 0f),
                        new Vector3(0.95f, 0.42f, 0.95f),
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(
                            i == 0 ? 0xB388FF : i == 1 ? 0x4FE3C1 : 0xFF8FD8), i * 0.3f, 1.6f, 1.5f, 0.3f));
                    PrimitiveBuilder.Sphere(t, "MushSpot", new Vector3(x + 0.18f, h + 0.16f, -0.22f),
                        0.13f, MaterialLibrary.Get(DesignSystem.SoftWhite, 1f), Vector3.zero, false);
                }
                PrimitiveBuilder.Sphere(t, "MossBase", new Vector3(0f, 0.05f, 0.18f),
                    new Vector3(1.9f, 0.20f, 0.8f), PrimitiveBuilder.MatHex(0x1E4D33),
                    Vector3.zero, false);
            }
            else if (track == TrackId.TropicalIsland)
            {
                // Planches de surf + caisse du port.
                for (int i = 0; i < 2; i++)
                    PrimitiveBuilder.Capsule(t, "Surfboard",
                        new Vector3(-0.55f + i * 0.55f, 0.52f, -0.05f), 0.50f, 1.55f,
                        PrimitiveBuilder.MatHex(i == 0 ? 0xFF7A59 : 0x14B8A6),
                        new Vector3(0f, 0f, 90f - (i == 0 ? 7f : -7f)));
                PrimitiveBuilder.Box(t, "PortCrate", new Vector3(0.62f, 0.34f, 0.05f),
                    new Vector3(0.68f, 0.68f, 0.68f), PrimitiveBuilder.MatHex(0xFFD166),
                    new Vector3(0f, 10f, 0f));
                PrimitiveBuilder.Star(t, "Starfish", new Vector3(0.62f, 0.74f, -0.28f), 0.34f,
                    PrimitiveBuilder.MatHex(0xFF9F6B), Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "SandMound", new Vector3(-0.2f, 0.04f, 0.30f),
                    new Vector3(1.7f, 0.18f, 0.7f), PrimitiveBuilder.MatHex(0xF0D9A0),
                    Vector3.zero, false);
            }
            else if (track == TrackId.VolcanoKingdom)
            {
                // Rochers de lave fumants.
                Material basalt = PrimitiveBuilder.MatHex(0x33262B);
                Material lava = MaterialLibrary.Get(DesignSystem.Hex(0xFF5A1E), 1.9f);
                PrimitiveBuilder.Sphere(t, "LavaRockMain", new Vector3(-0.30f, 0.44f, 0f),
                    new Vector3(1.30f, 0.95f, 0.85f), basalt);
                PrimitiveBuilder.Sphere(t, "LavaRockSide", new Vector3(0.55f, 0.34f, 0.08f),
                    new Vector3(0.88f, 0.72f, 0.72f), PrimitiveBuilder.MatHex(0x453038));
                PrimitiveBuilder.Box(t, "LavaCrackA", new Vector3(-0.35f, 0.58f, -0.42f),
                    new Vector3(0.55f, 0.09f, 0.05f), lava, new Vector3(0f, 0f, 24f), false);
                PrimitiveBuilder.Box(t, "LavaCrackB", new Vector3(0.45f, 0.42f, -0.38f),
                    new Vector3(0.42f, 0.08f, 0.05f), lava, new Vector3(0f, 0f, -30f), false);
                PrimitiveBuilder.Cone(t, "EmberSpike", new Vector3(0.05f, 0.92f, -0.05f),
                    0.20f, 0.55f, lava, Vector3.zero, false);
            }
            else if (track == TrackId.FantasyMountains)
            {
                // Rochers d'altitude + cristal.
                Material rock = PrimitiveBuilder.MatHex(0x35465E);
                PrimitiveBuilder.Sphere(t, "RockMain", new Vector3(-0.32f, 0.42f, 0f),
                    new Vector3(1.25f, 0.92f, 0.85f), rock);
                PrimitiveBuilder.Sphere(t, "RockSide", new Vector3(0.55f, 0.32f, 0.06f),
                    new Vector3(0.85f, 0.68f, 0.70f), PrimitiveBuilder.MatHex(0x55647A));
                PrimitiveBuilder.Cone(t, "RockCrystal", new Vector3(0.08f, 0.88f, -0.10f),
                    0.20f, 0.62f,
                    MaterialLibrary.GetTransparent(new Color(0.55f, 0.90f, 1f, 0.85f), 1f),
                    new Vector3(0f, 0f, -10f), false);
                PrimitiveBuilder.Sphere(t, "RockSnow", new Vector3(-0.32f, 0.88f, 0f),
                    new Vector3(0.85f, 0.16f, 0.60f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
            }
            else if (track == TrackId.Paris)
            {
                // Barrière de chantier parisienne : lisses rayées rouge/blanc,
                // pieds lestés, lanterne dorée (aucun texte sur obstacle).
                Material red = PrimitiveBuilder.MatHex(0xC93A47);
                Material cream = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(t, "BarrierFoot",
                        new Vector3(side * 0.88f, 0.09f, 0f),
                        new Vector3(0.34f, 0.18f, 0.62f),
                        MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x9A8B76)));
                    PrimitiveBuilder.Cylinder(t, "BarrierPost",
                        new Vector3(side * 0.88f, 0.52f, 0f), 0.055f, 0.95f,
                        PrimitiveBuilder.MatHex(0x2E3A3A), Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "BarrierLamp",
                        new Vector3(side * 0.88f, 1.06f, -0.08f), 0.15f,
                        MaterialLibrary.Get(DesignSystem.Hex(0xFFD98A), 1.9f),
                        Vector3.zero, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    PrimitiveBuilder.Box(t, "BarrierStripe",
                        new Vector3(-0.80f + i * 0.32f, 0.68f, -0.05f),
                        new Vector3(0.30f, 0.34f, 0.07f),
                        i % 2 == 0 ? red : cream, new Vector3(0f, 0f, 18f), false);
                }
                PrimitiveBuilder.Box(t, "BarrierRailLow", new Vector3(0f, 0.34f, 0f),
                    new Vector3(1.86f, 0.10f, 0.06f),
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0xA8763E)),
                    Vector3.zero, false);
            }
            else if (track == TrackId.NewYork)
            {
                // Barrière de travaux d'avenue : panneaux orange rayés,
                // cônes de chantier génériques aux extrémités.
                Material orange = PrimitiveBuilder.MatHex(0xE86A2A);
                Material cream = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
                PrimitiveBuilder.Box(t, "WorkBarrier", new Vector3(0f, 0.58f, 0f),
                    new Vector3(1.92f, 0.62f, 0.16f), orange);
                for (int i = 0; i < 5; i++)
                {
                    PrimitiveBuilder.Box(t, "WorkStripe",
                        new Vector3(-0.76f + i * 0.38f, 0.58f, -0.10f),
                        new Vector3(0.20f, 0.72f, 0.04f), cream,
                        new Vector3(0f, 0f, 32f), false);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cone(t, "WorkCone",
                        new Vector3(side * 0.92f, 0.34f, -0.28f), 0.24f, 0.68f,
                        orange, Vector3.zero, false);
                    PrimitiveBuilder.Cylinder(t, "WorkConeBand",
                        new Vector3(side * 0.92f, 0.38f, -0.28f), 0.155f, 0.14f,
                        cream, Vector3.zero, false);
                    PrimitiveBuilder.Box(t, "WorkConeBase",
                        new Vector3(side * 0.92f, 0.04f, -0.28f),
                        new Vector3(0.52f, 0.08f, 0.52f), orange, Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "WorkBeacon",
                        new Vector3(side * 0.72f, 0.98f, -0.06f), 0.13f,
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF9F1C),
                            side, 2.0f), Vector3.zero, false);
                }
            }
            else // Désert : rocher
            {
                Material rock = PrimitiveBuilder.MatHex(0x7A4A26);
                PrimitiveBuilder.Sphere(t, "RockMain", new Vector3(-0.25f, 0.42f, 0f),
                    new Vector3(1.25f, 0.92f, 0.80f), rock);
                PrimitiveBuilder.Sphere(t, "RockSide", new Vector3(0.55f, 0.32f, 0.08f),
                    new Vector3(0.85f, 0.68f, 0.70f), PrimitiveBuilder.MatHex(0x5E3A1E));
                PrimitiveBuilder.Pyramid(t, "RockPeak", new Vector3(0.05f, 0.82f, -0.05f),
                    new Vector3(0.70f, 0.55f, 0.60f), rock, new Vector3(0f, 25f, 0f));
                PrimitiveBuilder.Sphere(t, "SandTop", new Vector3(-0.25f, 0.86f, 0f),
                    new Vector3(0.90f, 0.18f, 0.55f), PrimitiveBuilder.MatHex(0xE7B958), Vector3.zero, false);
            }
        }

        // ---------- GLISSE (bas du panneau ≈ 1,05, on passe dessous) ----------
        private static void BuildSlide(Transform t, TrackId track)
        {
            if (track == TrackId.IceKingdom)
            {
                Material bark = PrimitiveBuilder.MatHex(0x5C3D24);
                Material pine = PrimitiveBuilder.MatHex(0x166534);
                Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "TrunkPost", new Vector3(side * 1.0f, 0.75f, 0f),
                        0.11f, 1.50f, bark);
                    PrimitiveBuilder.Cone(t, "PineTop", new Vector3(side * 1.0f, 1.78f, 0f), 0.34f, 0.62f, pine);
                    PrimitiveBuilder.Sphere(t, "SnowMound", new Vector3(side * 1.0f, 0.05f, 0.12f),
                        new Vector3(0.50f, 0.18f, 0.42f), white);
                }
                PrimitiveBuilder.Cylinder(t, "Branch", new Vector3(0f, 1.42f, 0f), 0.15f, 2.15f, bark,
                    new Vector3(0f, 0f, 90f));
                // Touffes de sapin + neige + boules de Noël + glaçons : bas ≈ 1,05.
                Color[] baubles = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan };
                for (int i = 0; i < 7; i++)
                {
                    float x = -0.90f + i * 0.30f;
                    PrimitiveBuilder.Sphere(t, "PineTuft", new Vector3(x, 1.34f, -0.06f),
                        new Vector3(0.38f, 0.34f, 0.34f), pine);
                    PrimitiveBuilder.Sphere(t, "SnowTuft", new Vector3(x, 1.52f, -0.04f),
                        new Vector3(0.34f, 0.16f, 0.30f), white, Vector3.zero, false);
                    if (i % 2 == 0)
                    {
                        PrimitiveBuilder.Sphere(t, "Bauble", new Vector3(x, 1.13f, -0.16f), 0.11f,
                            MaterialLibrary.GetMetallic(baubles[(i / 2) % 3], 0.8f), Vector3.zero, false);
                    }
                    PrimitiveBuilder.Cone(t, "Icicle", new Vector3(x + 0.12f, 1.10f, 0.08f),
                        0.04f, 0.20f, MaterialLibrary.GetTransparent(new Color(0.75f, 0.92f, 1f, 0.75f)),
                        new Vector3(0f, 0f, 180f), false);
                }
                // Branche secondaire inclinée + pommes de pin + étoile pendante centrale.
                PrimitiveBuilder.Cylinder(t, "BranchDiag", new Vector3(-0.35f, 1.62f, 0.10f),
                    0.09f, 1.55f, bark, new Vector3(0f, 0f, 78f), false);
                for (int i = 0; i < 4; i++)
                {
                    float x = -0.72f + i * 0.48f;
                    PrimitiveBuilder.Cone(t, "PineCone", new Vector3(x, 1.16f, -0.18f),
                        0.075f, 0.20f, PrimitiveBuilder.MatHex(0x7A4E2A),
                        new Vector3(0f, 0f, 180f), false);
                    PrimitiveBuilder.Sphere(t, "SlideBulb", new Vector3(x + 0.20f, 1.58f, -0.16f),
                        0.075f, MaterialLibrary.Get(baubles[i % 3], 1.9f), Vector3.zero, false);
                }
                PrimitiveBuilder.Cylinder(t, "StarString", new Vector3(0f, 1.42f, -0.20f),
                    0.018f, 0.22f, bark, Vector3.zero, false);
                PrimitiveBuilder.Star(t, "HangingStar", new Vector3(0f, 1.24f, -0.20f), 0.30f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
                // Racines + chapeaux de neige des troncs latéraux.
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Sphere(t, "TrunkSnowCap", new Vector3(side * 1.0f, 2.02f, 0f),
                        new Vector3(0.42f, 0.18f, 0.42f), white, Vector3.zero, false);
                    PrimitiveBuilder.Cylinder(t, "Root", new Vector3(side * 1.06f, 0.08f, -0.16f),
                        0.055f, 0.42f, bark, new Vector3(62f, 0f, side * 24f), false);
                    PrimitiveBuilder.Torus(t, "TrunkGarland", new Vector3(side * 1.0f, 0.95f, 0f),
                        0.14f, 0.045f, PrimitiveBuilder.MatHex(0xD62839),
                        new Vector3(90f, 0f, 0f), false);
                }
            }
            else if (track == TrackId.NeonCity)
            {
                Material dark = PrimitiveBuilder.MatHex(0x141B33);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(t, "Post", new Vector3(side * 1.0f, 0.80f, 0f),
                        new Vector3(0.14f, 1.60f, 0.16f), dark);
                }
                PrimitiveBuilder.Box(t, "SignPanel", new Vector3(0f, 1.40f, 0f),
                    new Vector3(2.05f, 0.66f, 0.14f), dark);
                PrimitiveBuilder.Box(t, "SignBorderTop", new Vector3(0f, 1.71f, -0.08f),
                    new Vector3(2.05f, 0.06f, 0.03f), MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 1.8f),
                    Vector3.zero, false);
                PrimitiveBuilder.Box(t, "SignBorderBottom", new Vector3(0f, 1.09f, -0.08f),
                    new Vector3(2.05f, 0.06f, 0.03f), MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.8f),
                    Vector3.zero, false);
                // Enseigne néon sans texte (directive : aucun texte
                // sur les obstacles hors tutoriel de début) : tubes
                // lumineux cyan/magenta à la place du mot « NEON »,
                // panneau et bordures conservés.
                for (int i = 0; i < 3; i++)
                {
                    PrimitiveBuilder.Box(t, "SignTube",
                        new Vector3(0f, 1.56f - i * 0.16f, -0.09f),
                        new Vector3(1.55f - i * 0.28f, 0.055f, 0.03f),
                        MaterialLibrary.Get(i % 2 == 0
                            ? DesignSystem.ElectricCyan
                            : PrimitiveBuilder.Hex(0xFF4FD8), 1.9f),
                        Vector3.zero, false);
                }
            }
            else if (track == TrackId.Jungle)
            {
                Material vine = PrimitiveBuilder.MatHex(0x2F6B3A);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "TrunkPost", new Vector3(side * 1.0f, 0.80f, 0f),
                        0.13f, 1.60f, PrimitiveBuilder.MatHex(0x6B4423));
                }
                PrimitiveBuilder.Cylinder(t, "VineBar", new Vector3(0f, 1.44f, 0f), 0.13f, 2.15f, vine,
                    new Vector3(0f, 0f, 90f));
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.85f + i * 0.34f;
                    PrimitiveBuilder.Cylinder(t, "HangingVine", new Vector3(x, 1.22f, -0.05f),
                        0.035f, 0.42f, vine, Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "Leaf", new Vector3(x, 1.05f, -0.08f),
                        new Vector3(0.20f, 0.26f, 0.08f), PrimitiveBuilder.MatHex(0x37D995),
                        new Vector3(0f, 0f, i % 2 == 0 ? 20f : -20f), false);
                    if (i % 2 == 1)
                        PrimitiveBuilder.Sphere(t, "Flower", new Vector3(x + 0.08f, 1.30f, -0.14f), 0.10f,
                            MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 0.5f), Vector3.zero, false);
                }
            }
            else if (track == TrackId.ChristmasVillage)
            {
                // Auvent de stand de marché suspendu.
                Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x9A6B3F));
                for (int side = -1; side <= 1; side += 2)
                    PrimitiveBuilder.Cylinder(t, "StallPost", new Vector3(side * 1.0f, 0.80f, 0f),
                        0.09f, 1.60f, wood);
                for (int i = 0; i < 6; i++)
                    PrimitiveBuilder.Box(t, "AwningStripe",
                        new Vector3(-0.92f + i * 0.37f, 1.48f, 0f),
                        new Vector3(0.37f, 0.42f, 0.85f),
                        PrimitiveBuilder.MatHex(i % 2 == 0 ? 0xD62839 : 0xFFF8EC),
                        new Vector3(10f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(t, "AwningSnow", new Vector3(0f, 1.74f, 0.05f),
                    new Vector3(2.25f, 0.18f, 0.85f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                Color[] bulbs = { DesignSystem.PremiumGold, DesignSystem.CoralRed, DesignSystem.ElectricCyan };
                for (int i = 0; i < 6; i++)
                    PrimitiveBuilder.Sphere(t, "AwningBulb",
                        new Vector3(-0.85f + i * 0.34f, 1.20f, -0.42f), 0.08f,
                        MaterialLibrary.Get(bulbs[i % 3], 1.9f), Vector3.zero, false);
                PrimitiveBuilder.Star(t, "AwningStar", new Vector3(0f, 1.30f, -0.48f), 0.32f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
            }
            else if (track == TrackId.EnchantedForest)
            {
                // Arche de racines + champignons pendants.
                Material bark = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x4A3524));
                for (int side = -1; side <= 1; side += 2)
                    PrimitiveBuilder.Cylinder(t, "RootPost", new Vector3(side * 1.0f, 0.80f, 0f),
                        0.16f, 1.60f, bark, new Vector3(0f, 0f, side * 6f));
                PrimitiveBuilder.Cylinder(t, "RootBeam", new Vector3(0f, 1.48f, 0f),
                    0.17f, 2.25f, bark, new Vector3(0f, 0f, 90f));
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.80f + i * 0.40f;
                    PrimitiveBuilder.Sphere(t, "RootLeaf", new Vector3(x, 1.62f, 0f),
                        0.42f, PrimitiveBuilder.MatHex(i % 2 == 0 ? 0x2F9E6B : 0x37D995),
                        Vector3.zero, false);
                    PrimitiveBuilder.Cylinder(t, "GlowStem", new Vector3(x, 1.28f, -0.15f),
                        0.035f, 0.22f, PrimitiveBuilder.MatHex(0xF2E8D8), Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "GlowCap", new Vector3(x, 1.16f, -0.15f),
                        new Vector3(0.30f, 0.18f, 0.30f),
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0x4FE3C1), i * 0.25f, 1.7f),
                        Vector3.zero, false);
                }
            }
            else if (track == TrackId.TropicalIsland)
            {
                // Arche de palmiers penchés.
                Material trunk = PrimitiveBuilder.MatHex(0x8B5E34);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "PalmPost", new Vector3(side * 1.02f, 0.85f, 0f),
                        0.13f, 1.75f, trunk, new Vector3(0f, 0f, side * 14f));
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = i / 4f * Mathf.PI * 2f;
                        PrimitiveBuilder.Sphere(t, "PalmFrond",
                            new Vector3(side * 0.72f + Mathf.Cos(angle) * 0.55f, 1.78f,
                                Mathf.Sin(angle) * 0.55f),
                            new Vector3(1.15f, 0.13f, 0.34f), PrimitiveBuilder.MatHex(0x1F9D66),
                            new Vector3(0f, -angle * Mathf.Rad2Deg, -14f), false);
                    }
                }
                PrimitiveBuilder.Cylinder(t, "PalmBeam", new Vector3(0f, 1.52f, 0f),
                    0.10f, 2.0f, trunk, new Vector3(0f, 0f, 90f));
                for (int i = 0; i < 4; i++)
                    PrimitiveBuilder.Sphere(t, "Coconut",
                        new Vector3(-0.60f + i * 0.40f, 1.30f, -0.12f), 0.17f,
                        PrimitiveBuilder.MatHex(0x6B4423), Vector3.zero, false);
            }
            else if (track == TrackId.VolcanoKingdom)
            {
                // Arche de basalte + stalactites de lave.
                Material basalt = PrimitiveBuilder.MatHex(0x33262B);
                Material lava = MaterialLibrary.Get(DesignSystem.Hex(0xFF5A1E), 1.9f);
                for (int side = -1; side <= 1; side += 2)
                    PrimitiveBuilder.Cone(t, "BasaltPost", new Vector3(side * 1.0f, 0.85f, 0f),
                        0.34f, 1.75f, basalt, new Vector3(0f, 0f, side * -5f));
                PrimitiveBuilder.Box(t, "BasaltLintel", new Vector3(0f, 1.52f, 0f),
                    new Vector3(2.35f, 0.45f, 0.55f), basalt);
                PrimitiveBuilder.Box(t, "LintelLava", new Vector3(0f, 1.27f, -0.20f),
                    new Vector3(2.35f, 0.09f, 0.08f), lava, Vector3.zero, false);
                for (int i = 0; i < 4; i++)
                    PrimitiveBuilder.Cone(t, "LavaDrip",
                        new Vector3(-0.72f + i * 0.48f, 1.12f, -0.10f), 0.09f, 0.34f, lava,
                        new Vector3(0f, 0f, 180f), false);
            }
            else if (track == TrackId.FantasyMountains)
            {
                // Arche rocheuse + stalactites de cristal.
                Material rock = PrimitiveBuilder.MatHex(0x55647A);
                for (int side = -1; side <= 1; side += 2)
                    PrimitiveBuilder.Box(t, "RockPost", new Vector3(side * 1.0f, 0.80f, 0f),
                        new Vector3(0.42f, 1.60f, 0.55f), rock, new Vector3(0f, side * 9f, 0f));
                PrimitiveBuilder.Box(t, "RockLintel", new Vector3(0f, 1.55f, 0f),
                    new Vector3(2.45f, 0.50f, 0.65f), rock);
                PrimitiveBuilder.Sphere(t, "LintelSnow", new Vector3(0f, 1.85f, 0f),
                    new Vector3(2.45f, 0.20f, 0.65f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                for (int i = 0; i < 4; i++)
                    PrimitiveBuilder.Cone(t, "CrystalStalactite",
                        new Vector3(-0.72f + i * 0.48f, 1.14f, -0.12f), 0.10f, 0.40f,
                        MaterialLibrary.GetTransparent(new Color(0.55f, 0.90f, 1f, 0.85f), 1f),
                        new Vector3(0f, 0f, 180f), false);
            }
            else if (track == TrackId.Paris)
            {
                // Auvent de café bas : on glisse dessous (bas ≈ 1,08).
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "CafePost",
                        new Vector3(side * 1.0f, 0.80f, 0f), 0.06f, 1.60f,
                        PrimitiveBuilder.MatHex(0x2E3A3A));
                    PrimitiveBuilder.Sphere(t, "CafePostBall",
                        new Vector3(side * 1.0f, 1.66f, 0f), 0.13f,
                        MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f),
                        Vector3.zero, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    PrimitiveBuilder.Box(t, "AwningStripe",
                        new Vector3(-0.86f + i * 0.345f, 1.42f, 0f),
                        new Vector3(0.345f, 0.62f, 0.55f),
                        PrimitiveBuilder.MatHex(i % 2 == 0 ? 0xA8323E : 0xFFF3DC),
                        new Vector3(16f, 0f, 0f), false);
                }
                PrimitiveBuilder.Box(t, "AwningValance", new Vector3(0f, 1.13f, -0.30f),
                    new Vector3(2.08f, 0.16f, 0.05f),
                    PrimitiveBuilder.MatHex(0xA8323E), Vector3.zero, false);
                for (int i = 0; i < 7; i++)
                    PrimitiveBuilder.Sphere(t, "AwningBulb",
                        new Vector3(-0.90f + i * 0.30f, 1.04f, -0.32f), 0.085f,
                        MaterialLibrary.Get(DesignSystem.Hex(0xFFD98A), 1.8f),
                        Vector3.zero, false);
            }
            else if (track == TrackId.NewYork)
            {
                // Panneau d'avenue générique bas : caisson jaune/noir sans texte.
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(t, "SignPost",
                        new Vector3(side * 1.0f, 0.80f, 0f),
                        new Vector3(0.14f, 1.60f, 0.16f),
                        PrimitiveBuilder.MatHex(0x2B3442));
                }
                PrimitiveBuilder.RoundedBox(t, "AvenueSign", new Vector3(0f, 1.42f, 0f),
                    new Vector3(2.08f, 0.66f, 0.18f), 0.06f,
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFC61A), 0.55f));
                for (int i = 0; i < 4; i++)
                {
                    PrimitiveBuilder.Box(t, "SignChecker",
                        new Vector3(-0.78f + i * 0.52f, 1.42f, -0.11f),
                        new Vector3(0.40f, 0.40f, 0.04f),
                        i % 2 == 0 ? PrimitiveBuilder.MatHex(0x1E1E24)
                                   : PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                        new Vector3(0f, 0f, 45f), false);
                }
                PrimitiveBuilder.Box(t, "SignBorder", new Vector3(0f, 1.10f, -0.10f),
                    new Vector3(2.08f, 0.07f, 0.04f),
                    PrimitiveBuilder.MatHex(0x1E1E24), Vector3.zero, false);
            }
            else // Désert : arche de pierre
            {
                Material stone = PrimitiveBuilder.MatHex(0xC9A86A);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(t, "Pillar", new Vector3(side * 0.95f, 0.72f, 0f),
                        new Vector3(0.34f, 1.44f, 0.42f), stone);
                    PrimitiveBuilder.Box(t, "PillarGlyph", new Vector3(side * 0.95f, 0.95f, -0.22f),
                        new Vector3(0.16f, 0.30f, 0.03f),
                        MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f), Vector3.zero, false);
                }
                PrimitiveBuilder.Box(t, "Lintel", new Vector3(0f, 1.42f, 0f),
                    new Vector3(2.25f, 0.52f, 0.46f), stone);
                PrimitiveBuilder.Box(t, "SandTop", new Vector3(0f, 1.71f, 0f),
                    new Vector3(2.30f, 0.10f, 0.50f), PrimitiveBuilder.MatHex(0xE7B958), Vector3.zero, false);
                PrimitiveBuilder.Star(t, "ArchStar", new Vector3(0f, 1.42f, -0.26f), 0.34f,
                    MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x14B8A6), 0.5f));
            }
        }

        // ---------- ESQUIVE (bloque toute la voie, hauteur ≈ 1,9) ----------
        private static void BuildDodge(Transform t, TrackId track)
        {
            if (track == TrackId.IceKingdom)
            {
                Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
                Material black = PrimitiveBuilder.MatHex(0x1F2937);
                Material red = PrimitiveBuilder.MatHex(0xD62839);
                // Bonhomme de neige grognon : 3 boules, carotte, écharpe, chapeau, bras-branches.
                PrimitiveBuilder.Sphere(t, "SnowBase", new Vector3(0f, 0.42f, 0f),
                    new Vector3(1.15f, 0.95f, 0.95f), white);
                PrimitiveBuilder.Sphere(t, "SnowBelly", new Vector3(0f, 1.02f, 0f),
                    new Vector3(0.88f, 0.78f, 0.78f), white);
                PrimitiveBuilder.Sphere(t, "SnowHead", new Vector3(0f, 1.56f, 0f), 0.62f, white);
                PrimitiveBuilder.Cone(t, "Carrot", new Vector3(0f, 1.52f, -0.42f), 0.075f, 0.42f,
                    PrimitiveBuilder.MatHex(0xF97316), new Vector3(-90f, 0f, 0f), false);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Sphere(t, "CoalEye", new Vector3(side * 0.12f, 1.66f, -0.28f),
                        0.065f, black, Vector3.zero, false);
                    PrimitiveBuilder.Box(t, "AngryBrow", new Vector3(side * 0.13f, 1.76f, -0.27f),
                        new Vector3(0.16f, 0.04f, 0.04f), black, new Vector3(0f, 0f, side * -28f), false);
                    PrimitiveBuilder.Cylinder(t, "StickArm", new Vector3(side * 0.62f, 1.18f, 0f),
                        0.04f, 0.72f, PrimitiveBuilder.MatHex(0x5C3D24),
                        new Vector3(0f, 0f, side * 55f), false);
                    PrimitiveBuilder.Cylinder(t, "StickFinger", new Vector3(side * 0.92f, 1.42f, 0f),
                        0.025f, 0.30f, PrimitiveBuilder.MatHex(0x5C3D24),
                        new Vector3(0f, 0f, side * 15f), false);
                }
                for (int i = 0; i < 3; i++)
                {
                    PrimitiveBuilder.Sphere(t, "CoalButton", new Vector3(0f, 1.18f - i * 0.22f, -0.40f + i * 0.03f),
                        0.07f, black, Vector3.zero, false);
                }
                PrimitiveBuilder.Torus(t, "Scarf", new Vector3(0f, 1.30f, 0f), 0.30f, 0.09f, red,
                    new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Box(t, "ScarfTail", new Vector3(0.28f, 1.02f, -0.30f),
                    new Vector3(0.16f, 0.46f, 0.05f), red, new Vector3(0f, 0f, -10f), false);
                PrimitiveBuilder.Cylinder(t, "HatTop", new Vector3(0.05f, 1.98f, 0f), 0.21f, 0.34f, black,
                    new Vector3(0f, 0f, -8f));
                PrimitiveBuilder.Disc(t, "HatBrim", new Vector3(0.03f, 1.83f, 0f), 0.34f, 0.045f, black,
                    new Vector3(0f, 0f, -8f));
                PrimitiveBuilder.Cylinder(t, "HatBand", new Vector3(0.04f, 1.88f, 0f), 0.22f, 0.08f, red,
                    new Vector3(0f, 0f, -8f));
                // Finitions cartoon : joues, sourire grognon, houx, franges d'écharpe.
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Sphere(t, "Cheek", new Vector3(side * 0.21f, 1.46f, -0.26f),
                        new Vector3(0.14f, 0.10f, 0.05f),
                        MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF9FB2), 0.4f), Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "EyeGlint", new Vector3(side * 0.10f, 1.685f, -0.335f),
                        0.022f, MaterialLibrary.Get(DesignSystem.SoftWhite, 1.2f), Vector3.zero, false);
                    PrimitiveBuilder.Cylinder(t, "StickFinger2", new Vector3(side * 0.98f, 1.34f, 0f),
                        0.022f, 0.26f, PrimitiveBuilder.MatHex(0x5C3D24),
                        new Vector3(0f, 0f, side * 52f), false);
                }
                for (int i = 0; i < 4; i++)
                    PrimitiveBuilder.Sphere(t, "GrumpyMouth",
                        new Vector3(-0.12f + i * 0.08f, 1.36f + Mathf.Abs(i - 1.5f) * 0.035f, -0.305f),
                        0.035f, black, Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "HollyLeaf", new Vector3(0.24f, 1.92f, -0.16f),
                    new Vector3(0.16f, 0.08f, 0.05f), PrimitiveBuilder.MatHex(0x166534),
                    new Vector3(0f, 0f, 28f), false);
                PrimitiveBuilder.Sphere(t, "HollyBerry", new Vector3(0.27f, 1.97f, -0.19f), 0.07f,
                    MaterialLibrary.Get(DesignSystem.CoralRed, 0.7f), Vector3.zero, false);
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Box(t, "ScarfStripe", new Vector3(0.28f, 1.16f - i * 0.14f, -0.335f),
                        new Vector3(0.17f, 0.045f, 0.02f), white, new Vector3(0f, 0f, -10f), false);
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Cylinder(t, "ScarfFringe",
                        new Vector3(0.22f + i * 0.06f, 0.74f, -0.30f), 0.014f, 0.10f, red,
                        Vector3.zero, false);
                // Tas de cadeaux haut au pied + lanterne : bloque visuellement toute la voie.
                PrimitiveBuilder.Box(t, "GiftBase", new Vector3(-0.62f, 0.24f, -0.28f),
                    new Vector3(0.52f, 0.46f, 0.52f), PrimitiveBuilder.MatHex(0x0E7490),
                    new Vector3(0f, 14f, 0f));
                PrimitiveBuilder.Box(t, "GiftBaseRibbon", new Vector3(-0.62f, 0.24f, -0.28f),
                    new Vector3(0.56f, 0.50f, 0.15f),
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.4f),
                    new Vector3(0f, 14f, 0f), false);
                PrimitiveBuilder.Box(t, "GiftTop", new Vector3(-0.58f, 0.63f, -0.30f),
                    new Vector3(0.38f, 0.34f, 0.38f), red, new Vector3(0f, -10f, 0f));
                PrimitiveBuilder.Torus(t, "GiftBow", new Vector3(-0.58f, 0.86f, -0.30f),
                    0.10f, 0.035f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f),
                    new Vector3(16f, 24f, 0f), false);
                PrimitiveBuilder.Box(t, "SnowLantern", new Vector3(0.68f, 0.22f, -0.30f),
                    new Vector3(0.24f, 0.34f, 0.24f),
                    MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD9A0), 1.9f), Vector3.zero, false);
                PrimitiveBuilder.Cone(t, "SnowLanternCap", new Vector3(0.68f, 0.48f, -0.30f),
                    0.24f, 0.22f, PrimitiveBuilder.MatHex(0x9A3412), Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "SnowmanBase", new Vector3(0f, 0.03f, 0f),
                    new Vector3(1.45f, 0.26f, 1.20f), white, Vector3.zero, false);
            }
            else if (track == TrackId.NeonCity)
            {
                Material dark = PrimitiveBuilder.MatHex(0x1B2340);
                PrimitiveBuilder.Sphere(t, "DroneBody", new Vector3(0f, 1.15f, 0f),
                    new Vector3(1.05f, 0.95f, 0.85f), dark);
                PrimitiveBuilder.Sphere(t, "DroneEye", new Vector3(0f, 1.22f, -0.42f), 0.30f,
                    MaterialLibrary.Get(DesignSystem.CoralRed, 2.2f), Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "DronePupil", new Vector3(0f, 1.22f, -0.54f), 0.13f,
                    PrimitiveBuilder.MatHex(0x1B2340), Vector3.zero, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(t, "RotorArm", new Vector3(side * 0.62f, 1.62f, 0f),
                        new Vector3(0.45f, 0.08f, 0.12f), dark);
                    PrimitiveBuilder.Disc(t, "Rotor", new Vector3(side * 0.85f, 1.72f, 0f), 0.30f, 0.03f,
                        MaterialLibrary.GetTransparent(new Color(0.43f, 0.78f, 1f, 0.45f)));
                    PrimitiveBuilder.Box(t, "SideGlow", new Vector3(side * 0.50f, 0.95f, -0.28f),
                        new Vector3(0.06f, 0.40f, 0.05f),
                        MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 1.6f), Vector3.zero, false);
                }
                PrimitiveBuilder.Cylinder(t, "Antenna", new Vector3(0f, 1.78f, 0f), 0.025f, 0.34f, dark,
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "AntennaLight", new Vector3(0f, 1.98f, 0f), 0.09f,
                    MaterialLibrary.Get(DesignSystem.CoralRed, 2f), Vector3.zero, false);
                PrimitiveBuilder.Disc(t, "HoverGlow", new Vector3(0f, 0.35f, 0f), 0.55f, 0.05f,
                    MaterialLibrary.GetTransparent(new Color(0.26f, 0.78f, 1f, 0.5f), 1f));
                PrimitiveBuilder.Box(t, "DroneBase", new Vector3(0f, 0.55f, 0f),
                    new Vector3(0.70f, 0.28f, 0.60f), dark);
            }
            else if (track == TrackId.Jungle)
            {
                Material green = PrimitiveBuilder.MatHex(0x2F9E44);
                PrimitiveBuilder.Cylinder(t, "Stem", new Vector3(0f, 0.55f, 0f), 0.17f, 1.10f,
                    PrimitiveBuilder.MatHex(0x2F6B3A));
                for (int i = 0; i < 5; i++)
                {
                    float a = i / 5f * Mathf.PI * 2f;
                    PrimitiveBuilder.Sphere(t, "BaseLeaf",
                        new Vector3(Mathf.Cos(a) * 0.45f, 0.10f, Mathf.Sin(a) * 0.45f),
                        new Vector3(0.55f, 0.14f, 0.28f), green, new Vector3(0f, -a * Mathf.Rad2Deg, 0f), false);
                }
                PrimitiveBuilder.Sphere(t, "PlantHead", new Vector3(0f, 1.38f, 0f),
                    new Vector3(1.05f, 0.95f, 0.90f), green);
                PrimitiveBuilder.Sphere(t, "Mouth", new Vector3(0f, 1.30f, -0.40f),
                    new Vector3(0.68f, 0.48f, 0.22f), PrimitiveBuilder.MatHex(0x7C2D3E), Vector3.zero, false);
                PrimitiveBuilder.Torus(t, "Lips", new Vector3(0f, 1.30f, -0.47f), 0.30f, 0.07f,
                    PrimitiveBuilder.MatHex(0xFF4655));
                for (int i = 0; i < 5; i++)
                {
                    PrimitiveBuilder.Cone(t, "ToothTop", new Vector3(-0.24f + i * 0.12f, 1.47f, -0.50f),
                        0.04f, 0.16f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                        new Vector3(0f, 0f, 180f), false);
                    PrimitiveBuilder.Cone(t, "ToothBottom", new Vector3(-0.18f + i * 0.12f, 1.13f, -0.50f),
                        0.04f, 0.14f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Sphere(t, "PlantEye", new Vector3(side * 0.24f, 1.78f, -0.30f), 0.15f,
                        PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
                    PrimitiveBuilder.Sphere(t, "PlantPupil", new Vector3(side * 0.24f, 1.78f, -0.42f), 0.07f,
                        PrimitiveBuilder.MatHex(0x1B2340), Vector3.zero, false);
                }
            }
            else if (track == TrackId.ChristmasVillage)
            {
                // Stand de marché complet (bloque la voie).
                Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x9A6B3F));
                PrimitiveBuilder.Box(t, "StallBody", new Vector3(0f, 0.70f, 0f),
                    new Vector3(1.70f, 1.05f, 0.95f), wood);
                for (int side = -1; side <= 1; side += 2)
                    PrimitiveBuilder.Cylinder(t, "StallPost", new Vector3(side * 0.82f, 1.45f, -0.42f),
                        0.06f, 1.15f, wood, Vector3.zero, false);
                for (int i = 0; i < 5; i++)
                    PrimitiveBuilder.Box(t, "StallAwning",
                        new Vector3(-0.76f + i * 0.38f, 2.08f, 0f),
                        new Vector3(0.38f, 0.08f, 1.25f),
                        PrimitiveBuilder.MatHex(i % 2 == 0 ? 0xD62839 : 0xFFF8EC),
                        new Vector3(12f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(t, "StallSnow", new Vector3(0f, 2.22f, 0.08f),
                    new Vector3(1.95f, 0.20f, 1.15f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                int[] giftColors = { 0xD62839, 0x0E7490, 0x166534 };
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Box(t, "StallGift",
                        new Vector3(-0.50f + i * 0.50f, 1.38f, -0.28f),
                        new Vector3(0.40f, 0.34f, 0.40f),
                        PrimitiveBuilder.MatHex(giftColors[i]), new Vector3(0f, i * 15f, 0f));
                // Enseigne de stand sans texte (aucun texte sur les
                // obstacles hors tutoriel) : étoile dorée conservée
                // comme repère visuel du marché.
                PrimitiveBuilder.Star(t, "StallSign", new Vector3(0f, 1.82f, -0.52f),
                    0.34f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
            }
            else if (track == TrackId.EnchantedForest)
            {
                // Champignon géant lumineux.
                PrimitiveBuilder.Cylinder(t, "GiantStem", new Vector3(0f, 0.70f, 0f),
                    0.42f, 1.40f, PrimitiveBuilder.MatHex(0xF2E8D8));
                PrimitiveBuilder.Sphere(t, "GiantCap", new Vector3(0f, 1.62f, 0f),
                    new Vector3(1.95f, 0.85f, 1.80f),
                    MaterialLibrary.GetPulsing(DesignSystem.Hex(0xB388FF), 0.3f, 1.6f, 1.5f, 0.3f));
                for (int i = 0; i < 5; i++)
                {
                    float angle = i / 5f * Mathf.PI * 2f;
                    PrimitiveBuilder.Sphere(t, "GiantSpot",
                        new Vector3(Mathf.Cos(angle) * 0.62f, 1.92f, Mathf.Sin(angle) * 0.55f),
                        0.24f, MaterialLibrary.Get(DesignSystem.SoftWhite, 1.1f),
                        Vector3.zero, false);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Sphere(t, "GiantEye", new Vector3(side * 0.20f, 0.95f, -0.40f),
                        0.13f, PrimitiveBuilder.MatHex(0x1B2340), Vector3.zero, false);
                    PrimitiveBuilder.Cylinder(t, "GiantArm", new Vector3(side * 0.62f, 0.85f, 0f),
                        0.09f, 0.75f, PrimitiveBuilder.MatHex(0xF2E8D8),
                        new Vector3(0f, 0f, side * 58f), false);
                }
                PrimitiveBuilder.Disc(t, "GiantGlowPool", new Vector3(0f, 0.03f, 0f), 1.15f, 0.03f,
                    MaterialLibrary.GetTransparent(new Color(0.65f, 0.55f, 1f, 0.25f), 0.8f));
            }
            else if (track == TrackId.TropicalIsland)
            {
                // Parasol géant + tonneaux du port.
                PrimitiveBuilder.Cylinder(t, "UmbrellaPole", new Vector3(0f, 1.0f, 0f),
                    0.07f, 2.0f, PrimitiveBuilder.MatHex(0xF2E8D8), new Vector3(0f, 0f, 6f));
                PrimitiveBuilder.Cone(t, "UmbrellaTop", new Vector3(-0.22f, 2.12f, 0f),
                    1.30f, 0.62f, PrimitiveBuilder.MatHex(0xFF7A59));
                PrimitiveBuilder.Cone(t, "UmbrellaStripe", new Vector3(-0.22f, 2.20f, 0f),
                    0.85f, 0.45f, PrimitiveBuilder.MatHex(0xFFF3D6), Vector3.zero, false);
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Cylinder(t, "PortBarrel",
                        new Vector3(-0.62f + i * 0.62f, 0.46f, -0.18f), 0.34f, 0.92f,
                        MaterialLibrary.GetWood(PrimitiveBuilder.Hex(
                            i == 1 ? 0xB07A45 : 0x9A6B3F)));
                PrimitiveBuilder.Torus(t, "LifeRing", new Vector3(0.55f, 1.30f, -0.42f),
                    0.36f, 0.12f, PrimitiveBuilder.MatHex(0xFF7A59));
                PrimitiveBuilder.Sphere(t, "SandBase", new Vector3(0f, 0.04f, 0.25f),
                    new Vector3(1.9f, 0.20f, 1.1f), PrimitiveBuilder.MatHex(0xF0D9A0),
                    Vector3.zero, false);
            }
            else if (track == TrackId.VolcanoKingdom)
            {
                // Gardien de lave (mini).
                Material basalt = PrimitiveBuilder.MatHex(0x33262B);
                Material lava = MaterialLibrary.Get(DesignSystem.Hex(0xFF5A1E), 1.9f);
                PrimitiveBuilder.Box(t, "GuardianBody", new Vector3(0f, 0.95f, 0f),
                    new Vector3(1.25f, 1.55f, 0.95f), basalt);
                PrimitiveBuilder.Box(t, "GuardianCore", new Vector3(0f, 1.05f, -0.50f),
                    new Vector3(0.52f, 0.78f, 0.07f), lava, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "GuardianHead", new Vector3(0f, 2.05f, 0f),
                    new Vector3(0.92f, 0.82f, 0.85f), basalt);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Sphere(t, "GuardianEye",
                        new Vector3(side * 0.23f, 2.12f, -0.45f), 0.16f, lava, Vector3.zero, false);
                    PrimitiveBuilder.Cone(t, "GuardianHorn",
                        new Vector3(side * 0.52f, 2.68f, 0f), 0.15f, 0.68f, basalt,
                        new Vector3(0f, 0f, side * -24f), false);
                    PrimitiveBuilder.Box(t, "GuardianArm",
                        new Vector3(side * 0.82f, 1.05f, 0f), new Vector3(0.40f, 1.45f, 0.48f),
                        basalt, new Vector3(0f, 0f, side * 9f));
                    PrimitiveBuilder.Box(t, "GuardianFist",
                        new Vector3(side * 0.95f, 0.28f, -0.10f), new Vector3(0.52f, 0.5f, 0.55f),
                        PrimitiveBuilder.MatHex(0x453038));
                }
            }
            else if (track == TrackId.FantasyMountains)
            {
                // Rocher + pin d'altitude.
                Material rock = PrimitiveBuilder.MatHex(0x6E7A8A);
                PrimitiveBuilder.Sphere(t, "Boulder", new Vector3(-0.25f, 0.72f, 0f),
                    new Vector3(1.45f, 1.45f, 1.25f), rock);
                PrimitiveBuilder.Sphere(t, "BoulderSnow", new Vector3(-0.25f, 1.42f, 0f),
                    new Vector3(1.05f, 0.30f, 0.90f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                PrimitiveBuilder.Cylinder(t, "PineTrunk", new Vector3(0.68f, 0.65f, 0.10f),
                    0.14f, 1.30f, MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x5C3D24)),
                    new Vector3(0f, 0f, -7f));
                PrimitiveBuilder.Cone(t, "PineTier1", new Vector3(0.76f, 1.65f, 0.10f),
                    0.72f, 1.35f, PrimitiveBuilder.MatHex(0x2E6B4A));
                PrimitiveBuilder.Cone(t, "PineTier2", new Vector3(0.82f, 2.35f, 0.10f),
                    0.48f, 1.05f, PrimitiveBuilder.MatHex(0x2E6B4A));
                PrimitiveBuilder.Cone(t, "PineCrystal", new Vector3(-0.75f, 0.55f, -0.35f),
                    0.20f, 1.05f,
                    MaterialLibrary.GetTransparent(new Color(0.55f, 0.90f, 1f, 0.85f), 1f),
                    new Vector3(0f, 0f, 14f), false);
            }
            else if (track == TrackId.Paris)
            {
                // Kiosque parisien plein voie : colonne verte, dôme, affiches.
                Material green = MaterialLibrary.GetSurface(
                    PrimitiveBuilder.Hex(0x1E5B4A), 0.5f, 0.2f);
                PrimitiveBuilder.Cylinder(t, "KioskBody", new Vector3(0f, 1.05f, 0f),
                    0.78f, 2.1f, green);
                PrimitiveBuilder.Cylinder(t, "KioskBase", new Vector3(0f, 0.14f, 0f),
                    0.92f, 0.28f, PrimitiveBuilder.MatHex(0x2B2B33), Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "KioskDome", new Vector3(0f, 2.28f, 0f),
                    new Vector3(1.80f, 1.10f, 1.80f), green, Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "KioskFinial", new Vector3(0f, 3.02f, 0f),
                    0.24f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f),
                    Vector3.zero, false);
                int[] posterColors = { 0xFF8A5A, 0x43C8FF, 0xFFD166 };
                for (int i = 0; i < 3; i++)
                {
                    float a = -0.7f + i * 0.7f;
                    PrimitiveBuilder.Box(t, "KioskPoster",
                        new Vector3(Mathf.Sin(a) * 0.80f, 1.12f, -Mathf.Cos(a) * 0.80f),
                        new Vector3(0.72f, 1.35f, 0.05f),
                        MaterialLibrary.Get(DesignSystem.Hex(posterColors[i]), 0.55f),
                        new Vector3(0f, a * Mathf.Rad2Deg, 0f), false);
                }
            }
            else if (track == TrackId.NewYork)
            {
                // Taxi jaune plein voie (face joueur) : carrosserie, damier,
                // enseigne de toit sans texte, phares allumés.
                Material yellow = MaterialLibrary.GetSurface(
                    PrimitiveBuilder.Hex(0xFFC61A), 0.72f, 0.05f, 0.06f);
                Material glass = MaterialLibrary.GetSurface(
                    PrimitiveBuilder.Hex(0x2E4A66), 0.92f, 0.1f, 0.10f);
                Material black = PrimitiveBuilder.MatHex(0x1E1E24);
                PrimitiveBuilder.RoundedBox(t, "CabBody", new Vector3(0f, 0.62f, 0.35f),
                    new Vector3(1.86f, 0.78f, 2.6f), 0.18f, yellow);
                PrimitiveBuilder.RoundedBox(t, "CabCabin", new Vector3(0f, 1.32f, 0.55f),
                    new Vector3(1.62f, 0.68f, 1.7f), 0.15f, glass);
                PrimitiveBuilder.RoundedBox(t, "CabRoof", new Vector3(0f, 1.70f, 0.55f),
                    new Vector3(1.66f, 0.14f, 1.66f), 0.05f, yellow, Vector3.zero, false);
                PrimitiveBuilder.RoundedBox(t, "CabSign", new Vector3(0f, 1.94f, 0.55f),
                    new Vector3(0.82f, 0.34f, 0.34f), 0.06f,
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFF3C4), 1.2f),
                    Vector3.zero, false);
                for (int i = 0; i < 6; i++)
                {
                    PrimitiveBuilder.Box(t, "CabChecker",
                        new Vector3(-0.78f + i * 0.31f, 0.52f, -0.97f),
                        new Vector3(0.29f, 0.20f, 0.04f),
                        i % 2 == 0 ? black
                                   : PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                        Vector3.zero, false);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Sphere(t, "CabHeadlight",
                        new Vector3(side * 0.62f, 0.78f, -0.98f),
                        new Vector3(0.38f, 0.26f, 0.10f),
                        MaterialLibrary.Get(DesignSystem.Hex(0xFFF6D8), 1.8f),
                        Vector3.zero, false);
                    PrimitiveBuilder.Cylinder(t, "CabWheel",
                        new Vector3(side * 0.86f, 0.36f, -0.55f), 0.36f, 0.26f,
                        black, new Vector3(0f, 0f, 90f), false);
                    PrimitiveBuilder.Cylinder(t, "CabWheelBack",
                        new Vector3(side * 0.86f, 0.36f, 1.25f), 0.36f, 0.26f,
                        black, new Vector3(0f, 0f, 90f), false);
                }
                PrimitiveBuilder.Box(t, "CabGrille", new Vector3(0f, 0.62f, -0.99f),
                    new Vector3(0.76f, 0.30f, 0.06f), black, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "CabBumper", new Vector3(0f, 0.30f, -1.0f),
                    new Vector3(1.92f, 0.22f, 0.16f), black, Vector3.zero, false);
            }
            else // Désert : chariot de marché
            {
                Material wood = PrimitiveBuilder.MatHex(0x8B5E34);
                PrimitiveBuilder.Box(t, "CartBody", new Vector3(0f, 0.72f, 0f),
                    new Vector3(1.55f, 0.72f, 0.95f), wood);
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "Wheel", new Vector3(side * 0.82f, 0.42f, 0f),
                        0.42f, 0.10f, PrimitiveBuilder.MatHex(0x5C3D24), new Vector3(0f, 0f, 90f));
                    PrimitiveBuilder.Cylinder(t, "CanopyPost", new Vector3(side * 0.72f, 1.35f, -0.38f),
                        0.04f, 0.80f, wood, Vector3.zero, false);
                    PrimitiveBuilder.Cylinder(t, "CanopyPostBack", new Vector3(side * 0.72f, 1.35f, 0.38f),
                        0.04f, 0.80f, wood, Vector3.zero, false);
                }
                for (int i = 0; i < 5; i++)
                {
                    PrimitiveBuilder.Box(t, "CanopyStripe", new Vector3(-0.72f + i * 0.36f, 1.80f, 0f),
                        new Vector3(0.36f, 0.06f, 1.15f),
                        PrimitiveBuilder.MatHex(i % 2 == 0 ? 0xF97316 : 0xFFF8EC),
                        new Vector3(8f, 0f, 0f), false);
                }
                PrimitiveBuilder.Sphere(t, "JarA", new Vector3(-0.40f, 1.22f, -0.15f),
                    new Vector3(0.36f, 0.44f, 0.36f), PrimitiveBuilder.MatHex(0x14B8A6));
                PrimitiveBuilder.Sphere(t, "JarB", new Vector3(0.05f, 1.18f, 0.10f),
                    new Vector3(0.32f, 0.38f, 0.32f), PrimitiveBuilder.MatHex(0xFFC247));
                PrimitiveBuilder.Box(t, "Crate", new Vector3(0.48f, 1.20f, -0.10f),
                    new Vector3(0.40f, 0.34f, 0.40f), PrimitiveBuilder.MatHex(0xC9A86A));
            }
        }

        // ---------- RAMPE (coin montant vers +Z, longueur 3, hauteur 1,05) ----------
        private static void BuildRamp(Transform t, TrackId track)
        {
            Material surface, trim, side;
            float trimEmission = 0f;
            switch (track)
            {
                case TrackId.NeonCity:
                    surface = PrimitiveBuilder.MatHex(0x1B2340);
                    trim = MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.8f);
                    side = PrimitiveBuilder.MatHex(0x2A1454);
                    break;
                case TrackId.Jungle:
                    surface = PrimitiveBuilder.MatHex(0x6B4423);
                    trim = PrimitiveBuilder.MatHex(0x37D995);
                    side = PrimitiveBuilder.MatHex(0x2F6B3A);
                    break;
                case TrackId.GoldenDesert:
                    surface = PrimitiveBuilder.MatHex(0xE7B958);
                    trim = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.4f);
                    side = PrimitiveBuilder.MatHex(0xC98F3D);
                    break;
                case TrackId.Paris: // rampe de quai pierre + doré
                    surface = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xC4B096));
                    trim = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f);
                    side = PrimitiveBuilder.MatHex(0x5A6B7E);
                    break;
                case TrackId.NewYork: // rampe d'avenue asphalte + jaune
                    surface = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x4A5462));
                    trim = PrimitiveBuilder.MatHex(0xFFC61A);
                    side = PrimitiveBuilder.MatHex(0x2B3442);
                    break;
                default: // glace : traîneau-rampe
                    surface = PrimitiveBuilder.MatHex(0xBFE9FF);
                    trim = MaterialLibrary.Get(DesignSystem.CoralRed, 0.35f);
                    side = PrimitiveBuilder.MatHex(0x9A3412);
                    break;
            }

            PrimitiveBuilder.Wedge(t, "RampWedge", new Vector3(0f, 0.525f, 0f),
                new Vector3(1.90f, 1.05f, 3.00f), surface);
            // Chevrons dorés/couleur sur la pente : « monte ici ».
            float slopeAngle = Mathf.Atan2(1.05f, 3.00f) * Mathf.Rad2Deg;
            for (int i = 0; i < 3; i++)
            {
                float z = -0.95f + i * 0.85f;
                float y = (z + 1.5f) / 3f * 1.05f + 0.035f;
                PrimitiveBuilder.Box(t, "Chevron", new Vector3(0f, y, z),
                    new Vector3(1.15f, 0.045f, 0.30f),
                    track == TrackId.IceKingdom
                        ? MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f) : trim,
                    new Vector3(-slopeAngle, 0f, 0f), false);
            }
            // Rails latéraux inclinés + montants.
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(t, "SideRail", new Vector3(s * 0.98f, 0.72f, 0f),
                    new Vector3(0.10f, 0.12f, 3.15f), side, new Vector3(-slopeAngle, 0f, 0f));
                PrimitiveBuilder.Box(t, "RailPostBack", new Vector3(s * 0.98f, 0.55f, 1.35f),
                    new Vector3(0.10f, 1.10f, 0.10f), side);
                PrimitiveBuilder.Sphere(t, "RailKnob", new Vector3(s * 0.98f, 1.28f, 1.42f), 0.15f,
                    trimEmission > 0f ? trim : MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f),
                    Vector3.zero, false);
            }
            if (track == TrackId.IceKingdom)
            {
                // Patins de traîneau + neige + guirlande au sommet.
                Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
                for (int s = -1; s <= 1; s += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "Runner", new Vector3(s * 0.80f, 0.07f, 0f),
                        0.05f, 3.30f, MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xC0C8D8), 0.2f),
                        new Vector3(90f, 0f, 0f));
                    PrimitiveBuilder.Sphere(t, "SnowSide", new Vector3(s * 1.02f, 0.10f, -0.9f),
                        new Vector3(0.45f, 0.24f, 0.80f), white);
                }
                PrimitiveBuilder.Box(t, "SnowLip", new Vector3(0f, 1.08f, 1.48f),
                    new Vector3(1.95f, 0.12f, 0.18f), white, Vector3.zero, false);
                Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan };
                for (int i = 0; i < 7; i++)
                {
                    PrimitiveBuilder.Sphere(t, "GarlandBulb", new Vector3(-0.84f + i * 0.28f, 1.16f, 1.50f),
                        0.09f, MaterialLibrary.Get(bulbs[i % 3], 1.5f), Vector3.zero, false);
                }
                // Lattes de bois du traîneau sur la pente (entre les chevrons dorés).
                Material slat = PrimitiveBuilder.MatHex(0xA1622D);
                for (int i = 0; i < 5; i++)
                {
                    float z = -1.28f + i * 0.64f;
                    float y = (z + 1.5f) / 3f * 1.05f + 0.022f;
                    PrimitiveBuilder.Box(t, "SleighSlat", new Vector3(0f, y, z),
                        new Vector3(1.78f, 0.035f, 0.16f), slat, new Vector3(-slopeAngle, 0f, 0f), false);
                }
                // Panneaux latéraux rouges à liseré doré + patins recourbés à l'avant.
                for (int s = -1; s <= 1; s += 2)
                {
                    PrimitiveBuilder.Box(t, "SleighPanel", new Vector3(s * 0.97f, 0.42f, 0.55f),
                        new Vector3(0.07f, 0.62f, 1.85f), PrimitiveBuilder.MatHex(0xB91C2E),
                        new Vector3(-slopeAngle, 0f, 0f));
                    PrimitiveBuilder.Box(t, "SleighPanelTrim", new Vector3(s * 1.01f, 0.62f, 0.55f),
                        new Vector3(0.03f, 0.07f, 1.85f),
                        MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f),
                        new Vector3(-slopeAngle, 0f, 0f), false);
                    PrimitiveBuilder.Torus(t, "RunnerCurl", new Vector3(s * 0.80f, 0.24f, -1.62f),
                        0.19f, 0.045f, MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xC0C8D8), 0.25f),
                        new Vector3(0f, 90f, 0f), false);
                    PrimitiveBuilder.Sphere(t, "SleighBell", new Vector3(s * 1.02f, 0.88f, 1.30f),
                        0.11f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f),
                        Vector3.zero, false);
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -0.85f + i * 0.85f;
                        float y = (z + 1.5f) / 3f * 1.05f + 0.30f;
                        PrimitiveBuilder.Sphere(t, "RailBulb", new Vector3(s * 1.04f, y, z), 0.075f,
                            MaterialLibrary.Get(bulbs[i % 3], 1.7f), Vector3.zero, false);
                    }
                }
                // Montants d'angle au sommet (trajectoire libre) + étoile centrale haute.
                for (int s = -1; s <= 1; s += 2)
                    PrimitiveBuilder.Cylinder(t, "SleighBackPost", new Vector3(s * 0.88f, 1.22f, 1.50f),
                        0.05f, 0.52f, PrimitiveBuilder.MatHex(0x8B5E34), Vector3.zero, false);
                PrimitiveBuilder.Star(t, "SleighStar", new Vector3(0f, 1.62f, 1.52f), 0.32f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
            }
        }

        // ---------- palette d'obstacle par circuit (reskins V2.0) ----------
        private struct ObstaclePalette
        {
            public Material Block;      // blocs / mur
            public Material BlockSolid; // pics / dessus
            public Material Cap;        // chapeau (neige, sable, mousse…)
            public Color Accent;
            public bool Snowy;
        }

        private static ObstaclePalette PaletteFor(TrackId track)
        {
            switch (track)
            {
                case TrackId.VolcanoKingdom:
                    return new ObstaclePalette
                    {
                        Block = PrimitiveBuilder.MatHex(0x453038),
                        BlockSolid = MaterialLibrary.Get(DesignSystem.Hex(0xFF5A1E), 1.6f),
                        Cap = PrimitiveBuilder.MatHex(0x33262B),
                        Accent = DesignSystem.Hex(0xFF7A2A), Snowy = false,
                    };
                case TrackId.GoldenDesert:
                    return new ObstaclePalette
                    {
                        Block = PrimitiveBuilder.MatHex(0x8A5A24),
                        BlockSolid = PrimitiveBuilder.MatHex(0x6E4416),
                        Cap = PrimitiveBuilder.MatHex(0xB45309),
                        Accent = DesignSystem.Hex(0x14B8A6), Snowy = false,
                    };
                case TrackId.Jungle:
                    return new ObstaclePalette
                    {
                        Block = PrimitiveBuilder.MatHex(0x5E4A30),
                        BlockSolid = PrimitiveBuilder.MatHex(0x453520),
                        Cap = PrimitiveBuilder.MatHex(0x2F9E44),
                        Accent = DesignSystem.PremiumGold, Snowy = false,
                    };
                case TrackId.EnchantedForest:
                    return new ObstaclePalette
                    {
                        Block = PrimitiveBuilder.MatHex(0x24402E),
                        BlockSolid = MaterialLibrary.Get(DesignSystem.Hex(0x4FE3C1), 1.2f),
                        Cap = PrimitiveBuilder.MatHex(0x2F9E6B),
                        Accent = DesignSystem.Hex(0x7CF2C8), Snowy = false,
                    };
                case TrackId.TropicalIsland:
                    return new ObstaclePalette
                    {
                        Block = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x7A4A22)),
                        BlockSolid = PrimitiveBuilder.MatHex(0xFF7A59),
                        Cap = PrimitiveBuilder.MatHex(0x147A4A),
                        Accent = DesignSystem.Hex(0x14B8A6), Snowy = false,
                    };
                case TrackId.NeonCity:
                    return new ObstaclePalette
                    {
                        Block = MaterialLibrary.GetTransparent(new Color(0.30f, 0.75f, 1f, 0.55f), 1.1f),
                        BlockSolid = MaterialLibrary.Get(DesignSystem.Hex(0xFF4FD8), 1.6f),
                        Cap = MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.2f),
                        Accent = DesignSystem.Hex(0xFF4FD8), Snowy = false,
                    };
                case TrackId.Paris: // pierre taillée, zinc, doré (jamais neigeux)
                    return new ObstaclePalette
                    {
                        Block = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xD8C49C)),
                        BlockSolid = MaterialLibrary.GetSurface(
                            PrimitiveBuilder.Hex(0x5A6B7E), 0.55f, 0.25f),
                        Cap = PrimitiveBuilder.MatHex(0xA8323E),
                        Accent = DesignSystem.PremiumGold, Snowy = false,
                    };
                case TrackId.NewYork: // béton d'avenue, jaune taxi
                    return new ObstaclePalette
                    {
                        Block = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x3E4A5C)),
                        BlockSolid = PrimitiveBuilder.MatHex(0xFFC61A),
                        Cap = PrimitiveBuilder.MatHex(0xFFC61A),
                        Accent = DesignSystem.Hex(0xFFC61A), Snowy = false,
                    };
                case TrackId.FantasyMountains:
                    return new ObstaclePalette
                    {
                        Block = PrimitiveBuilder.MatHex(0x35465E),
                        BlockSolid = MaterialLibrary.GetTransparent(new Color(0.55f, 0.90f, 1f, 0.85f), 1f),
                        Cap = PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                        Accent = DesignSystem.Hex(0x8FE3FF), Snowy = false,
                    };
                default: // glace + village : neige
                    return new ObstaclePalette
                    {
                        Block = MaterialLibrary.GetIceTransparent(new Color(0.62f, 0.86f, 1f, 0.82f), 0.25f),
                        BlockSolid = MaterialLibrary.Get(PrimitiveBuilder.Hex(0xBDEFFF), 0.55f),
                        Cap = PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                        Accent = DesignSystem.ElectricCyan, Snowy = true,
                    };
            }
        }

        // ================= Nouveaux obstacles FROST RUN =================

        // ---------- Caisses de cadeaux basses (SAUTE, hauteur ≈ 0,95) ----------
        private static void BuildGiftCrates(Transform t, TrackId track, int variant)
        {
            int[] colors = { 0xD62839, 0x0E7490, 0x166534 };
            Material wood = PrimitiveBuilder.MatHex(0x8B5E34);
            // Deux caisses au sol + une cadeau dessus, décalées selon variante.
            float shift = (variant - 1) * 0.22f;
            PrimitiveBuilder.Box(t, "CrateL", new Vector3(-0.48f + shift, 0.30f, 0f),
                new Vector3(0.88f, 0.60f, 0.80f), wood, new Vector3(0f, 6f, 0f));
            PrimitiveBuilder.Box(t, "CrateR", new Vector3(0.50f + shift, 0.30f, 0.05f),
                new Vector3(0.84f, 0.60f, 0.78f), PrimitiveBuilder.MatHex(colors[variant % 3]),
                new Vector3(0f, -8f, 0f));
            PrimitiveBuilder.Box(t, "CrateRibbon", new Vector3(0.50f + shift, 0.31f, 0.05f),
                new Vector3(0.88f, 0.62f, 0.20f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.4f),
                new Vector3(0f, -8f, 0f), false);
            PrimitiveBuilder.Box(t, "GiftTop", new Vector3(shift, 0.78f, -0.05f),
                new Vector3(0.56f, 0.38f, 0.56f), PrimitiveBuilder.MatHex(colors[(variant + 1) % 3]),
                new Vector3(0f, 14f, 0f));
            PrimitiveBuilder.Box(t, "GiftTopRibbon", new Vector3(shift, 0.79f, -0.05f),
                new Vector3(0.60f, 0.40f, 0.16f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                new Vector3(0f, 14f, 0f), false);
            PrimitiveBuilder.Sphere(t, "CrateCap", new Vector3(-0.48f + shift, 0.63f, 0f),
                new Vector3(0.80f, 0.14f, 0.72f), PaletteFor(track).Cap,
                Vector3.zero, false);
            PrimitiveBuilder.Star(t, "CrateStar", new Vector3(shift, 0.78f, -0.36f), 0.26f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f));
        }

        // ---------- Sapin tombé (SAUTE) ----------
        private static void BuildFallenPine(Transform t, TrackId track)
        {
            Material bark = PrimitiveBuilder.MatHex(0x5C3D24);
            Material pine = PrimitiveBuilder.MatHex(
                track == TrackId.TropicalIsland ? 0x1F9D66
                : track == TrackId.VolcanoKingdom ? 0x33262B
                : track == TrackId.NeonCity ? 0x232B4D : 0x166534);
            Material white = PaletteFor(track).Cap;
            // Tronc couché en travers de la voie.
            PrimitiveBuilder.Cylinder(t, "Trunk", new Vector3(0f, 0.34f, 0.10f), 0.17f, 2.05f,
                bark, new Vector3(0f, 0f, 90f));
            PrimitiveBuilder.Disc(t, "TrunkCut", new Vector3(-1.04f, 0.34f, 0.10f), 0.15f, 0.05f,
                PrimitiveBuilder.MatHex(0xD9B36A), new Vector3(0f, 0f, 90f));
            // Étages de branches pointant vers le joueur (-Z) et le haut.
            Color[] baubles = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan };
            for (int i = 0; i < 5; i++)
            {
                float x = -0.80f + i * 0.40f;
                float size = 0.62f - Mathf.Abs(i - 2) * 0.09f;
                PrimitiveBuilder.Cone(t, "BranchCone", new Vector3(x, 0.52f, -0.12f),
                    size * 0.55f, size, pine, new Vector3(-38f, 0f, 0f));
                PrimitiveBuilder.Sphere(t, "BranchSnow", new Vector3(x, 0.72f, -0.20f),
                    new Vector3(size * 0.7f, 0.16f, size * 0.55f), white, Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "Bauble", new Vector3(x + 0.10f, 0.42f, -0.38f), 0.10f,
                    MaterialLibrary.GetMetallic(baubles[i % 3], 0.8f), Vector3.zero, false);
            }
            PrimitiveBuilder.Star(t, "PineStar", new Vector3(0.92f, 0.62f, -0.10f), 0.30f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.0f));
            PrimitiveBuilder.Sphere(t, "SnowMound", new Vector3(-0.85f, 0.06f, 0.30f),
                new Vector3(0.60f, 0.22f, 0.50f), white, Vector3.zero, false);
        }

        // ---------- Blocs de glace (SAUTE) ----------
        private static void BuildIceBlocks(Transform t, TrackId track, int variant)
        {
            ObstaclePalette palette = PaletteFor(track);
            Material ice = palette.Block;
            Material iceSolid = palette.BlockSolid;
            float shift = (variant - 1) * 0.18f;
            PrimitiveBuilder.RoundedBox(t, "IceBlockL", new Vector3(-0.50f + shift, 0.34f, 0f),
                new Vector3(0.92f, 0.68f, 0.82f), 0.10f, ice, new Vector3(0f, 7f, 0f));
            PrimitiveBuilder.RoundedBox(t, "IceBlockR", new Vector3(0.52f + shift, 0.30f, 0.06f),
                new Vector3(0.86f, 0.60f, 0.78f), 0.10f, ice, new Vector3(0f, -10f, 0f));
            PrimitiveBuilder.RoundedBox(t, "IceBlockTop", new Vector3(shift, 0.82f, -0.04f),
                new Vector3(0.62f, 0.42f, 0.62f), 0.09f, iceSolid, new Vector3(0f, 18f, 0f));
            PrimitiveBuilder.Sphere(t, "BlockCap", new Vector3(shift, 1.05f, -0.04f),
                new Vector3(0.58f, 0.14f, 0.54f), palette.Cap,
                Vector3.zero, false);
            for (int i = 0; i < 4; i++)
                PrimitiveBuilder.Cone(t, "IceSpike",
                    new Vector3(-0.78f + i * 0.52f, 0.20f, -0.42f), 0.09f, 0.40f, iceSolid,
                    new Vector3(-24f, 0f, 0f), false);
            PrimitiveBuilder.Star(t, "BlockStar", new Vector3(shift, 0.82f, -0.38f), 0.24f,
                MaterialLibrary.Get(palette.Accent, 1.4f));
        }

        // ---------- Boule de neige géante roulante (ESQUIVE) ----------
        private static void BuildGiantSnowball(Transform t, TrackId track, ObstacleView view)
        {
            Transform ball = PrimitiveBuilder.Group(t, "RollingBall", new Vector3(0f, 0.95f, 0f));
            view.RollingVisual = ball;
            ObstaclePalette palette = PaletteFor(track);
            Material white = palette.Snowy
                ? PrimitiveBuilder.Mat(DesignSystem.SoftWhite)
                : track == TrackId.TropicalIsland ? PrimitiveBuilder.MatHex(0xFF7A59)
                : track == TrackId.GoldenDesert ? PrimitiveBuilder.MatHex(0xE7B958)
                : track == TrackId.Jungle || track == TrackId.EnchantedForest
                    ? PrimitiveBuilder.MatHex(0x2F9E44)
                : palette.Block;
            PrimitiveBuilder.Sphere(ball, "BallCore", Vector3.zero, 1.90f, white);
            // Bosses + écharpe + carotte plantée : elle roule, tout tourne.
            PrimitiveBuilder.Sphere(ball, "BallLumpA", new Vector3(0.55f, 0.55f, -0.55f), 0.62f, white);
            PrimitiveBuilder.Sphere(ball, "BallLumpB", new Vector3(-0.62f, -0.35f, -0.50f), 0.55f, white);
            PrimitiveBuilder.Torus(ball, "BallScarf", new Vector3(0f, 0.15f, 0f), 0.92f, 0.13f,
                palette.Snowy ? PrimitiveBuilder.MatHex(0xD62839)
                              : MaterialLibrary.Get(palette.Accent, 1.2f),
                new Vector3(78f, 0f, 18f));
            if (palette.Snowy)
                PrimitiveBuilder.Cone(ball, "BallCarrot", new Vector3(0.25f, 0.55f, -0.95f), 0.11f, 0.55f,
                    PrimitiveBuilder.MatHex(0xF97316), new Vector3(-90f, 0f, 0f), false);
            else
                PrimitiveBuilder.Cone(ball, "BallSpike", new Vector3(0.25f, 0.55f, -0.95f), 0.16f, 0.55f,
                    palette.BlockSolid, new Vector3(-90f, 0f, 0f), false);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Sphere(ball, "CoalEye", new Vector3(side * 0.30f, 0.62f, -0.82f),
                    0.10f, PrimitiveBuilder.MatHex(0x1F2937), Vector3.zero, false);
            PrimitiveBuilder.Star(ball, "BallStar", new Vector3(-0.45f, 0.78f, -0.62f), 0.30f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.9f));
            // Traînée au sol (neige, sable, mousse… selon circuit).
            PrimitiveBuilder.Sphere(t, "BallTrail", new Vector3(0f, 0.05f, 0.85f),
                new Vector3(1.30f, 0.18f, 1.10f), palette.Cap, Vector3.zero, false);
        }

        // ---------- Mur de glace plein (ESQUIVE) ----------
        private static void BuildIceWall(Transform t, TrackId track)
        {
            ObstaclePalette palette = PaletteFor(track);
            Material ice = palette.Block;
            Material iceSolid = palette.BlockSolid;
            Material white = palette.Cap;
            PrimitiveBuilder.RoundedBox(t, "WallMain", new Vector3(0f, 1.02f, 0f),
                new Vector3(1.98f, 2.04f, 0.62f), 0.12f, ice);
            PrimitiveBuilder.Box(t, "WallSnowTop", new Vector3(0f, 2.10f, 0f),
                new Vector3(2.04f, 0.18f, 0.70f), white, Vector3.zero, false);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.80f + i * 0.40f;
                PrimitiveBuilder.Cone(t, "WallSpike", new Vector3(x, 2.34f, 0f),
                    0.11f, 0.42f, iceSolid, Vector3.zero, false);
                PrimitiveBuilder.Cone(t, "WallIcicle", new Vector3(x + 0.18f, 1.78f, -0.34f),
                    0.05f, 0.34f, iceSolid, new Vector3(0f, 0f, 180f), false);
            }
            // Étoile gravée lumineuse au centre (face joueur).
            PrimitiveBuilder.Star(t, "WallStar", new Vector3(0f, 1.25f, -0.36f), 0.62f,
                MaterialLibrary.Get(palette.Accent, 1.5f));
            PrimitiveBuilder.Torus(t, "WallRing", new Vector3(0f, 1.25f, -0.34f), 0.46f, 0.045f,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 0.9f), Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Sphere(t, "WallMound", new Vector3(side * 0.85f, 0.07f, -0.30f),
                    new Vector3(0.62f, 0.26f, 0.52f), white, Vector3.zero, false);
        }

        // ---------- Wagon / train de Noël (ESQUIVE long, toit courable) ----------
        // Référence Mustapha : train rouge, fenêtres chaudes, guirlandes.
        private static void BuildWagon(Transform t, float length, int variant, bool partOfTrain)
        {
            BuildRailCar(t, 0f, length, variant, WagonRoofY, false);
            if (!partOfTrain)
            {
                // Chargement de cadeaux visible sur les bords du toit.
                int[] colors = { 0xD62839, 0x0E7490, 0x166534 };
                for (int i = 0; i < 3; i++)
                {
                    float z = -length * 0.32f + i * length * 0.32f;
                    float x = i % 2 == 0 ? -0.62f : 0.62f;
                    PrimitiveBuilder.Box(t, "RoofGift", new Vector3(x, WagonRoofY + 0.20f, z),
                        new Vector3(0.46f, 0.40f, 0.46f),
                        PrimitiveBuilder.MatHex(colors[(variant + i) % 3]),
                        new Vector3(0f, i * 17f, 0f));
                }
                PrimitiveBuilder.Star(t, "WagonStar", new Vector3(0f, 1.55f, -length * 0.5f - 0.06f),
                    0.44f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.0f));
            }
        }

        private static void BuildTrain(Transform t, float length, int variant)
        {
            float front = -length * 0.5f;
            float locoLength = Mathf.Min(5.2f, length * 0.34f);
            BuildLocomotive(t, front + locoLength * 0.5f, locoLength);
            float remaining = length - locoLength;
            int wagons = Mathf.Max(1, Mathf.RoundToInt(remaining / 5.6f));
            float wagonLength = remaining / wagons;
            for (int i = 0; i < wagons; i++)
            {
                float centerZ = front + locoLength + wagonLength * (i + 0.5f);
                BuildRailCar(t, centerZ, wagonLength - 0.22f, variant + i,
                    TrackPlanner.TrainRoofHeight, true);
            }
        }

        private static void BuildLocomotive(Transform t, float centerZ, float length)
        {
            Material red = PrimitiveBuilder.MatHex(0xB91C2E);
            Material darkRed = PrimitiveBuilder.MatHex(0x7F1D2D);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f);
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            float roofY = TrackPlanner.TrainRoofHeight;
            // Corps + cabine + toit enneigé (toit courable à roofY).
            PrimitiveBuilder.RoundedBox(t, "LocoBody", new Vector3(0f, 1.42f, centerZ),
                new Vector3(1.95f, 1.86f, length), 0.14f, red);
            PrimitiveBuilder.Box(t, "LocoStripe", new Vector3(0f, 0.78f, centerZ),
                new Vector3(1.99f, 0.20f, length * 0.98f), gold, Vector3.zero, false);
            PrimitiveBuilder.Box(t, "LocoRoof", new Vector3(0f, roofY - 0.07f, centerZ),
                new Vector3(2.02f, 0.14f, length * 0.99f), darkRed);
            PrimitiveBuilder.Box(t, "LocoSnow", new Vector3(0f, roofY + 0.015f, centerZ),
                new Vector3(1.70f, 0.05f, length * 0.92f), white, Vector3.zero, false);
            float frontZ = centerZ - length * 0.5f;
            // Face avant : phare, couronne de houx, étoile, chasse-neige.
            PrimitiveBuilder.Sphere(t, "Headlight", new Vector3(0f, 1.78f, frontZ - 0.10f), 0.42f,
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD9A0), 2.2f), Vector3.zero, false);
            PrimitiveBuilder.Torus(t, "HeadlightRing", new Vector3(0f, 1.78f, frontZ - 0.16f),
                0.30f, 0.06f, gold, Vector3.zero, false);
            PrimitiveBuilder.Torus(t, "Wreath", new Vector3(0f, 1.05f, frontZ - 0.08f),
                0.34f, 0.11f, PrimitiveBuilder.MatHex(0x166534), Vector3.zero, false);
            PrimitiveBuilder.Sphere(t, "WreathBow", new Vector3(0f, 0.70f, frontZ - 0.14f), 0.16f,
                PrimitiveBuilder.MatHex(0xD62839), Vector3.zero, false);
            PrimitiveBuilder.Star(t, "LocoStar", new Vector3(0f, 2.28f, frontZ - 0.08f), 0.40f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
            PrimitiveBuilder.Wedge(t, "SnowPlow", new Vector3(0f, 0.34f, frontZ - 0.28f),
                new Vector3(1.90f, 0.68f, 0.70f), darkRed, new Vector3(0f, 180f, 0f));
            // Cheminée + dôme doré sur l'avant du toit (hors trajectoire centrale arrière).
            PrimitiveBuilder.Cylinder(t, "Chimney", new Vector3(0f, roofY + 0.30f, frontZ + 0.85f),
                0.20f, 0.62f, PrimitiveBuilder.MatHex(0x1F2937));
            PrimitiveBuilder.Sphere(t, "ChimneySnow", new Vector3(0f, roofY + 0.62f, frontZ + 0.85f),
                new Vector3(0.48f, 0.18f, 0.48f), white, Vector3.zero, false);
            PrimitiveBuilder.Sphere(t, "SteamDome", new Vector3(0f, roofY + 0.10f, frontZ + 1.85f),
                new Vector3(0.52f, 0.34f, 0.52f), gold, Vector3.zero, false);
            // Fenêtres cabine chaudes + guirlande latérale + roues.
            BuildCarWindows(t, centerZ, length, 1.78f);
            BuildGarland(t, centerZ, length, roofY - 0.22f);
            BuildWheels(t, centerZ, length);
        }

        private static void BuildRailCar(Transform t, float centerZ, float length,
            int variant, float roofY, bool partOfTrain)
        {
            int[] bodyColors = { 0xB91C2E, 0x0E7490, 0x166534 };
            Material body = PrimitiveBuilder.MatHex(bodyColors[Mathf.Abs(variant) % 3]);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.55f);
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            float bodyHeight = roofY - 0.55f;
            PrimitiveBuilder.RoundedBox(t, "CarBody", new Vector3(0f, 0.50f + bodyHeight * 0.5f, centerZ),
                new Vector3(1.95f, bodyHeight, length), 0.13f, body);
            PrimitiveBuilder.Box(t, "CarStripe", new Vector3(0f, 0.78f, centerZ),
                new Vector3(1.99f, 0.18f, length * 0.98f), gold, Vector3.zero, false);
            PrimitiveBuilder.Box(t, "CarRoof", new Vector3(0f, roofY - 0.07f, centerZ),
                new Vector3(2.02f, 0.14f, length * 0.99f), PrimitiveBuilder.MatHex(0x374151));
            // Neige sur les bords du toit seulement : centre libre pour courir.
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Box(t, "RoofSnowEdge",
                    new Vector3(side * 0.78f, roofY + 0.02f, centerZ),
                    new Vector3(0.42f, 0.06f, length * 0.94f), white, Vector3.zero, false);
            BuildCarWindows(t, centerZ, length, roofY - 0.62f);
            BuildGarland(t, centerZ, length, roofY - 0.24f);
            BuildWheels(t, centerZ, length);
            if (!partOfTrain)
            {
                // Face avant du wagon seul : porte + couronne.
                float frontZ = centerZ - length * 0.5f;
                PrimitiveBuilder.Box(t, "WagonDoor", new Vector3(0f, 1.30f, frontZ - 0.04f),
                    new Vector3(0.92f, 1.55f, 0.08f), PrimitiveBuilder.MatHex(0x7F1D2D),
                    Vector3.zero, false);
                PrimitiveBuilder.Torus(t, "WagonWreath", new Vector3(0f, 1.72f, frontZ - 0.12f),
                    0.26f, 0.09f, PrimitiveBuilder.MatHex(0x166534), Vector3.zero, false);
            }
        }

        private static void BuildCarWindows(Transform t, float centerZ, float length, float y)
        {
            Material warm = MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD9A0), 1.7f);
            Material frame = PrimitiveBuilder.MatHex(0xFFF8EC);
            int count = Mathf.Max(2, Mathf.RoundToInt(length / 1.55f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < count; i++)
                {
                    float z = centerZ - length * 0.5f + length * (i + 0.5f) / count;
                    PrimitiveBuilder.Box(t, "WindowFrame", new Vector3(side * 0.985f, y, z),
                        new Vector3(0.04f, 0.62f, 0.82f), frame, Vector3.zero, false);
                    PrimitiveBuilder.Box(t, "WindowGlow", new Vector3(side * 1.005f, y, z),
                        new Vector3(0.04f, 0.50f, 0.68f), warm, Vector3.zero, false);
                }
            }
        }

        private static void BuildGarland(Transform t, float centerZ, float length, float y)
        {
            Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan, DesignSystem.SuccessGreen };
            int count = Mathf.Max(3, Mathf.RoundToInt(length / 1.15f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < count; i++)
                {
                    float z = centerZ - length * 0.5f + length * (i + 0.5f) / count;
                    float sag = Mathf.Sin(i * 1.7f) * 0.05f;
                    PrimitiveBuilder.Sphere(t, "GarlandBulb",
                        new Vector3(side * 1.02f, y + sag, z), 0.10f,
                        MaterialLibrary.Get(bulbs[i % bulbs.Length], 1.8f), Vector3.zero, false);
                }
            }
        }

        private static void BuildWheels(Transform t, float centerZ, float length)
        {
            Material dark = PrimitiveBuilder.MatHex(0x1F2937);
            Material hub = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.4f);
            int pairs = length > 6.5f ? 3 : 2;
            for (int i = 0; i < pairs; i++)
            {
                float z = centerZ - length * 0.5f + length * (i + 0.5f) / pairs;
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Cylinder(t, "Wheel", new Vector3(side * 0.88f, 0.34f, z),
                        0.34f, 0.16f, dark, new Vector3(0f, 0f, 90f));
                    PrimitiveBuilder.Cylinder(t, "WheelHub", new Vector3(side * 0.97f, 0.34f, z),
                        0.13f, 0.05f, hub, new Vector3(0f, 0f, 90f), false);
                }
            }
            PrimitiveBuilder.Box(t, "Undercarriage", new Vector3(0f, 0.42f, centerZ),
                new Vector3(1.55f, 0.30f, length * 0.92f), dark);
        }

        // ---------- Rampe d'accès au toit du train (hauteur = toit) ----------
        private static void BuildTrainRamp(Transform t)
        {
            float roofY = TrackPlanner.TrainRoofHeight;
            float length = TrackPlanner.DefaultLength(ObstacleKind.TrainRamp);
            Material surface = PrimitiveBuilder.MatHex(0xBFE9FF);
            Material red = PrimitiveBuilder.MatHex(0xB91C2E);
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            PrimitiveBuilder.Wedge(t, "TrainRampWedge", new Vector3(0f, roofY * 0.5f, 0f),
                new Vector3(1.85f, roofY, length), surface);
            float slopeAngle = Mathf.Atan2(roofY, length) * Mathf.Rad2Deg;
            for (int i = 0; i < 4; i++)
            {
                float z = -length * 0.38f + i * length * 0.25f;
                float y = (z + length * 0.5f) / length * roofY + 0.04f;
                PrimitiveBuilder.Box(t, "RampChevron", new Vector3(0f, y, z),
                    new Vector3(1.10f, 0.05f, 0.34f),
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f),
                    new Vector3(-slopeAngle, 0f, 0f), false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "RampSide", new Vector3(side * 0.96f, roofY * 0.42f, 0.25f),
                    new Vector3(0.09f, roofY * 0.72f, length * 0.82f), red,
                    new Vector3(-slopeAngle * 0.55f, 0f, 0f));
                PrimitiveBuilder.Cylinder(t, "RampPost", new Vector3(side * 0.96f, roofY * 0.5f, length * 0.44f),
                    0.06f, roofY, PrimitiveBuilder.MatHex(0x8B5E34));
                PrimitiveBuilder.Sphere(t, "RampBell", new Vector3(side * 0.96f, roofY + 0.10f, length * 0.44f),
                    0.13f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f),
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(t, "RampSnow", new Vector3(side * 1.02f, 0.08f, -length * 0.38f),
                    new Vector3(0.44f, 0.22f, 0.70f), white, Vector3.zero, false);
            }
            PrimitiveBuilder.Box(t, "RampLip", new Vector3(0f, roofY + 0.03f, length * 0.48f),
                new Vector3(1.90f, 0.10f, 0.22f), white, Vector3.zero, false);
            PrimitiveBuilder.Star(t, "RampStar", new Vector3(0f, roofY + 0.42f, length * 0.46f), 0.34f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
        }

    }
}
