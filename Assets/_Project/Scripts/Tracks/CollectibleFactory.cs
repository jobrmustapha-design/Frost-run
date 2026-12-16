using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Collectibles FROST RUN, tailles raisonnables (correction 1.0.1 : les
    /// cadeaux géants et anneaux roses qui masquaient Niko ont disparu).
    ///  - Star = pièce étoile dorée (référence Mustapha), Ø ≈ 0,62
    ///  - Gift = petit cadeau rouge, ≈ 0,38 ; GoldenGift ≈ 0,46 + halo discret
    ///  - PowerUp = modèle 3D distinct par type (aimant, bouclier, botte,
    ///    fusée, x2, cadeau mystère, cloche d'invincibilité) + halo léger
    /// Racine à placer par le gameplay (hauteur conseillée ≈ 0,85 au sol).
    /// </summary>
    public static class CollectibleFactory
    {
        /// <summary>API historique (compatibilité).</summary>
        public static GameObject Create(CollectibleType type, PowerUpType powerUp)
        {
            if (type == CollectibleType.PowerUp)
                return CreateFrostPowerUp(PowerUpManager.FromLegacy(powerUp));
            return CreateCollectible(type);
        }

        public static GameObject CreateCollectible(CollectibleType type)
        {
            GameObject root = new GameObject("Collectible_" + type);
            Transform visual = PrimitiveBuilder.Group(root.transform, "Visual", Vector3.zero);
            Transform halo = null;

            switch (type)
            {
                case CollectibleType.Star:
                    BuildStarCoin(visual);
                    // P1 : halo doré aussi sur l'étoile (lecture tôt,
                    // y compris sur chaussées claires désert/île/Paris).
                    halo = BuildHalo(root.transform, DesignSystem.PremiumGold, 0.46f);
                    break;
                case CollectibleType.GoldenGift:
                    BuildGift(visual, DesignSystem.PremiumGold, DesignSystem.CoralRed, 0.52f, true);
                    halo = BuildHalo(root.transform, DesignSystem.PremiumGold, 0.44f);
                    break;
                default: // Gift
                    BuildGift(visual, PrimitiveBuilder.Hex(0xD62839), DesignSystem.PremiumGold, 0.44f, false);
                    halo = BuildHalo(root.transform, DesignSystem.CoralRed, 0.40f);
                    break;
            }

            CollectibleView view = root.AddComponent<CollectibleView>();
            view.Type = type;
            view.PowerUp = PowerUpType.None;
            view.FrostPowerUp = FrostPowerUpType.None;
            view.Visual = visual;
            view.Halo = halo;
            MergeVisual(visual);
            return root;
        }

        /// <summary>Power-up FROST RUN avec modèle distinct par type.
        /// TOUS les types du catalogue sont couverts, avion compris :
        /// les 9 types historiques sont construits ici, les 9 types V4
        /// (trottinette, skate, moto, véhicule volant, jetpack, double
        /// saut, ralenti, résurrection, turbo) via le modèle dédié de
        /// VehicleVisuals. Avant ce correctif, les types V4 retombaient
        /// sur une pièce étoile trompeuse et seul un patch de
        /// TrackManager (hors périmètre) remplaçait le visuel après
        /// coup : tout autre appelant voyait une étoile pour un
        /// véhicule/pouvoir. Le repli étoile ne sert plus qu'à
        /// None/valeur inconnue, jamais à un type du catalogue.</summary>
        public static GameObject CreateFrostPowerUp(FrostPowerUpType type)
        {
            GameObject root = new GameObject("PowerUp_" + type);
            Color color = PowerUpManager.IconColor(type);
            Transform visual;
            bool mergeVisual = true;

            if (VehicleVisuals.HasPickupVisual(type))
            {
                // Groupe "V4PickupVisual" : même modèle que le patch
                // historique de TrackManager, qui devient un no-op
                // (il ne reconstruit que si ce groupe est absent).
                // Pas de MergeVisual : géométrie identique à celle
                // affichée jusqu'ici en course, aucun risque visuel.
                visual = VehicleVisuals.BuildPickupVisual(root.transform, type);
                mergeVisual = false;
            }
            else
            {
                visual = PrimitiveBuilder.Group(root.transform, "Visual", Vector3.zero);
                switch (type)
                {
                    case FrostPowerUpType.Magnet: BuildMagnet(visual); break;
                    case FrostPowerUpType.IceShield: BuildIceShield(visual); break;
                    case FrostPowerUpType.SuperJump: BuildSuperBoot(visual); break;
                    case FrostPowerUpType.ChristmasRocket: BuildRocket(visual); break;
                    case FrostPowerUpType.ScoreX2: BuildScoreX2(visual); break;
                    case FrostPowerUpType.MysteryGift: BuildMysteryGift(visual); break;
                    case FrostPowerUpType.Invincibility: BuildInvincibilityBell(visual); break;
                    case FrostPowerUpType.Hoverboard: BuildHoverboardGift(visual); break;
                    case FrostPowerUpType.JetpackPlane: BuildJetpackPlaneGift(visual); break;
                    default: BuildStarCoin(visual); break; // None / inconnu uniquement
                }
            }

            Transform halo = BuildHalo(root.transform, color, 0.44f);
            CollectibleView view = root.AddComponent<CollectibleView>();
            view.Type = CollectibleType.PowerUp;
            view.PowerUp = PowerUpManager.ToLegacy(type);
            view.FrostPowerUp = type;
            view.Visual = visual;
            view.Halo = halo;
            if (mergeVisual) MergeVisual(visual);
            return root;
        }

        // ================= Collectibles premium (directeur d'événements) =================
        // Spawnés/poolés par PowerUpManager (bonus planifiés + événements),
        // pas par TrackManager. Racine à placer par le directeur.

        /// <summary>Anneau boost Ø ~1,9, face au joueur, centre à placer y≈1,15.</summary>
        public static GameObject CreateBoostRing()
        {
            GameObject root = new GameObject("BoostRing");
            Transform visual = PrimitiveBuilder.Group(root.transform, "Visual", Vector3.zero);
            PrimitiveBuilder.Torus(visual, "RingOuter", Vector3.zero, 0.95f, 0.09f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.9f));
            PrimitiveBuilder.Torus(visual, "RingInner", new Vector3(0f, 0f, 0.05f),
                0.78f, 0.045f, MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFD95E), 0.45f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                PrimitiveBuilder.Star(visual, "RingStar",
                    new Vector3(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, -0.06f), 0.26f,
                    MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFE066), 0.50f));
            }
            // Chevrons de vitesse au sol de l'anneau : « passe ici, accélère ».
            for (int i = 0; i < 2; i++)
            {
                PrimitiveBuilder.Box(visual, "RingChevron",
                    new Vector3(-0.22f, -1.02f, 0.35f + i * 0.55f),
                    new Vector3(0.55f, 0.05f, 0.20f),
                    MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.6f),
                    new Vector3(0f, 32f, 0f), false);
                PrimitiveBuilder.Box(visual, "RingChevron",
                    new Vector3(0.22f, -1.02f, 0.35f + i * 0.55f),
                    new Vector3(0.55f, 0.05f, 0.20f),
                    MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.6f),
                    new Vector3(0f, -32f, 0f), false);
            }
            Transform halo = BuildHalo(root.transform, DesignSystem.ElectricCyan, 1.02f);
            CollectibleView view = root.AddComponent<CollectibleView>();
            view.Type = CollectibleType.Star;
            view.SpinMode = CollectibleSpinMode.Ring;
            view.Visual = visual;
            view.Halo = halo;
            MergeVisual(visual);
            return root;
        }

        /// <summary>Étoile filante à intercepter : étoile dorée + traînée.</summary>
        public static GameObject CreateShootingStar()
        {
            GameObject root = new GameObject("ShootingStar");
            Transform visual = PrimitiveBuilder.Group(root.transform, "Visual", Vector3.zero);
            PrimitiveBuilder.Star(visual, "StarMain", Vector3.zero, 0.78f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.3f));
            PrimitiveBuilder.Star(visual, "StarCore", new Vector3(0f, 0f, -0.06f), 0.46f,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 1.8f));
            // Traînée conique vers l'arrière-haut (+Z/+Y), dégradé d'étoiles.
            for (int i = 0; i < 4; i++)
            {
                float k = i + 1f;
                PrimitiveBuilder.Cone(visual, "TrailCone",
                    new Vector3(0f, 0.22f * k, 0.45f * k), 0.20f - i * 0.035f, 0.85f,
                    MaterialLibrary.GetTransparent(
                        new Color(1f, 0.82f, 0.35f, 0.55f - i * 0.11f), 1.4f),
                    new Vector3(115f, 0f, 0f), false);
                PrimitiveBuilder.Star(visual, "TrailStar",
                    new Vector3((i % 2 == 0 ? 0.22f : -0.22f), 0.30f * k, 0.55f * k),
                    0.20f - i * 0.03f,
                    MaterialLibrary.Get(DesignSystem.PremiumGold, 1.6f));
            }
            Transform halo = BuildHalo(root.transform, DesignSystem.PremiumGold, 0.55f);
            CollectibleView view = root.AddComponent<CollectibleView>();
            view.Type = CollectibleType.GoldenGift;
            view.SpinMode = CollectibleSpinMode.Streak;
            view.Visual = visual;
            view.Halo = halo;
            MergeVisual(visual);
            return root;
        }

        /// <summary>Cadeau doré RARE : plus grand, couronné, halo marqué.</summary>
        public static GameObject CreateRareGoldenGift()
        {
            GameObject root = new GameObject("RareGoldenGift");
            Transform visual = PrimitiveBuilder.Group(root.transform, "Visual", Vector3.zero);
            Transform scaled = PrimitiveBuilder.Group(visual, "Scaled", Vector3.zero);
            scaled.localScale = new Vector3(1.45f, 1.45f, 1.45f);
            BuildGift(scaled, DesignSystem.PremiumGold, DesignSystem.CoralRed, 0.46f, true);
            PrimitiveBuilder.Star(scaled, "CrownStar", new Vector3(0f, 0.52f, -0.05f), 0.34f,
                MaterialLibrary.GetMetallic(DesignSystem.SoftWhite, 1.3f));
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Torus(scaled, "CrownRing",
                    new Vector3(side * 0.30f, 0.38f, 0f), 0.13f, 0.035f,
                    MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFD95E), 0.45f),
                    new Vector3(20f, side * 30f, 0f), false);
            Transform halo = BuildHalo(root.transform, DesignSystem.PremiumGold, 0.62f);
            CollectibleView view = root.AddComponent<CollectibleView>();
            view.Type = CollectibleType.GoldenGift;
            view.Visual = visual;
            view.Halo = halo;
            MergeVisual(visual);
            return root;
        }

        /// <summary>Cadeau parachute de la pluie de cadeaux (événement).</summary>
        public static GameObject CreateParachuteGift(bool golden)
        {
            GameObject root = new GameObject(golden ? "ParachuteGoldenGift" : "ParachuteGift");
            Transform visual = PrimitiveBuilder.Group(root.transform, "Visual", Vector3.zero);
            BuildGift(visual,
                golden ? DesignSystem.PremiumGold : PrimitiveBuilder.Hex(0xD62839),
                golden ? DesignSystem.CoralRed : DesignSystem.PremiumGold,
                golden ? 0.46f : 0.40f, golden);
            // Voile de parachute + suspentes.
            PrimitiveBuilder.Sphere(visual, "Canopy", new Vector3(0f, 0.72f, 0f),
                new Vector3(1.05f, 0.42f, 1.05f),
                PrimitiveBuilder.MatHex(golden ? 0xFFC247 : 0x43C8FF));
            PrimitiveBuilder.Sphere(visual, "CanopyStripe", new Vector3(0f, 0.78f, 0f),
                new Vector3(0.55f, 0.30f, 1.08f),
                PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                PrimitiveBuilder.Cylinder(visual, "ShroudLine",
                    new Vector3(Mathf.Cos(a) * 0.30f, 0.38f, Mathf.Sin(a) * 0.30f),
                    0.012f, 0.62f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    new Vector3(Mathf.Sin(a) * 24f, 0f, -Mathf.Cos(a) * 24f), false);
            }
            Transform halo = golden ? BuildHalo(root.transform, DesignSystem.PremiumGold, 0.50f) : null;
            CollectibleView view = root.AddComponent<CollectibleView>();
            view.Type = golden ? CollectibleType.GoldenGift : CollectibleType.Gift;
            view.Visual = visual;
            view.Halo = halo;
            MergeVisual(visual);
            return root;
        }

        /// <summary>Halo discret : anneau fin + voile très léger (jamais énorme).</summary>

        private static Transform BuildHalo(Transform parent, Color color, float radius)
        {
            Transform halo = PrimitiveBuilder.Group(parent, "Halo", Vector3.zero);
            PrimitiveBuilder.Torus(halo, "HaloRing", Vector3.zero, radius, 0.034f,
                MaterialLibrary.GetTransparent(new Color(color.r, color.g, color.b, 0.90f), 1.6f));
            PrimitiveBuilder.Disc(halo, "HaloVeil", new Vector3(0f, 0f, 0.04f), radius * 0.92f, 0.012f,
                MaterialLibrary.GetTransparent(new Color(color.r, color.g, color.b, 0.16f), 0.9f),
                new Vector3(90f, 0f, 0f));
            return halo;
        }

        // ---------- Pièce étoile dorée ----------
        private static void BuildStarCoin(Transform visual)
        {
            // Or V3 : jaune-or saturé, métal poli, émission subtile —
            // reflets francs en rotation, jamais orange terne.
            // P1 : fond bleu nuit derrière la pièce (contour sombre
            // sur neige/sable clair), pièce agrandie, émission relevée.
            PrimitiveBuilder.Disc(visual, "CoinOutline", new Vector3(0f, 0f, 0.055f), 0.385f, 0.04f,
                PrimitiveBuilder.MatHex(0x101A38),
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Disc(visual, "CoinBack", new Vector3(0f, 0f, 0.03f), 0.345f, 0.06f,
                MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFB92E), 0.65f),
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Torus(visual, "CoinRim", new Vector3(0f, 0f, 0.01f), 0.345f, 0.042f,
                MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFD95E), 0.80f));
            PrimitiveBuilder.Star(visual, "StarMain", new Vector3(0f, 0f, -0.03f), 0.56f,
                MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFC93C), 0.90f));
            PrimitiveBuilder.Star(visual, "StarInner", new Vector3(0f, 0f, -0.065f), 0.36f,
                MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFE98A), 1.05f));
            PrimitiveBuilder.Sphere(visual, "StarCore", new Vector3(0f, 0f, -0.08f), 0.11f,
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFF7D6), 1.9f), Vector3.zero, false);
            // Éclats d'étoile aux coins : l'œil accroche la pièce de loin.
            Material glint = MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFF3B0), 2.2f);
            PrimitiveBuilder.Star(visual, "CoinGlintA", new Vector3(0.30f, 0.26f, -0.04f), 0.13f, glint);
            PrimitiveBuilder.Star(visual, "CoinGlintB", new Vector3(-0.31f, -0.22f, -0.04f), 0.10f, glint);
        }

        // ---------- Petit cadeau ----------
        private static void BuildGift(Transform visual, Color boxColor, Color ribbonColor,
            float size, bool golden)
        {
            Material box = golden
                ? MaterialLibrary.GetMetallic(boxColor, 0.85f)
                : MaterialLibrary.Get(boxColor, 0.38f);
            Material ribbon = golden
                ? MaterialLibrary.Get(ribbonColor, 0.45f)
                : MaterialLibrary.GetMetallic(ribbonColor, 0.75f);

            PrimitiveBuilder.RoundedBox(visual, "GiftBox", new Vector3(0f, -0.03f, 0f),
                new Vector3(size, size * 0.90f, size), size * 0.16f, box);
            PrimitiveBuilder.Box(visual, "GiftLid", new Vector3(0f, size * 0.44f, 0f),
                new Vector3(size * 1.10f, size * 0.20f, size * 1.10f), box);
            PrimitiveBuilder.Box(visual, "RibbonA", new Vector3(0f, 0f, 0f),
                new Vector3(size * 1.12f, size * 1.02f, size * 0.28f), ribbon, Vector3.zero, false);
            PrimitiveBuilder.Box(visual, "RibbonB", new Vector3(0f, 0f, 0f),
                new Vector3(size * 0.28f, size * 1.02f, size * 1.12f), ribbon, Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Torus(visual, "Bow",
                    new Vector3(side * size * 0.17f, size * 0.60f, 0f),
                    size * 0.15f, size * 0.05f, ribbon, new Vector3(0f, side * 35f, side * 25f));
            PrimitiveBuilder.Sphere(visual, "BowKnot", new Vector3(0f, size * 0.58f, 0f),
                size * 0.18f, ribbon, Vector3.zero, false);
            if (golden)
            {
                Material sparkle = MaterialLibrary.GetMetallic(DesignSystem.SoftWhite, 1.2f);
                PrimitiveBuilder.Star(visual, "SparkleA", new Vector3(0.34f, 0.24f, 0f), 0.13f, sparkle);
                PrimitiveBuilder.Star(visual, "SparkleB", new Vector3(-0.35f, -0.20f, 0.05f), 0.11f, sparkle);
            }
        }

        // ---------- Modèles power-ups ----------

        private static void BuildMagnet(Transform visual)
        {
            Material red = PrimitiveBuilder.MatHex(0xD62839);
            Material silver = MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xC0C8D8), 0.5f);
            // Fer à cheval : arc de sphères + deux branches à embouts argentés.
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI * i / 6f;
                PrimitiveBuilder.Sphere(visual, "MagnetArc",
                    new Vector3(Mathf.Cos(a) * 0.26f, 0.08f + Mathf.Sin(a) * 0.26f, 0f),
                    0.23f, red, Vector3.zero, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(visual, "MagnetLeg",
                    new Vector3(side * 0.26f, -0.12f, 0f), 0.11f, 0.34f, red);
                PrimitiveBuilder.Cylinder(visual, "MagnetTip",
                    new Vector3(side * 0.26f, -0.34f, 0f), 0.115f, 0.14f, silver);
            }
            PrimitiveBuilder.Star(visual, "MagnetSpark", new Vector3(0f, 0.42f, -0.05f), 0.18f,
                MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFE066), 0.50f));
        }

        private static void BuildIceShield(Transform visual)
        {
            Material ice = MaterialLibrary.GetIceTransparent(new Color(0.62f, 0.88f, 1f, 0.80f), 0.45f);
            PrimitiveBuilder.Sphere(visual, "ShieldBubble", Vector3.zero,
                new Vector3(0.72f, 0.80f, 0.72f), ice, Vector3.zero, false);
            PrimitiveBuilder.Torus(visual, "ShieldRing", Vector3.zero, 0.38f, 0.035f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.5f),
                new Vector3(72f, 0f, 18f), false);
            PrimitiveBuilder.Star(visual, "ShieldStar", new Vector3(0f, 0.02f, -0.34f), 0.34f,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 1.3f));
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                PrimitiveBuilder.Cone(visual, "ShieldShard",
                    new Vector3(Mathf.Cos(a) * 0.34f, 0.38f, Mathf.Sin(a) * 0.20f),
                    0.06f, 0.22f, PrimitiveBuilder.MatHex(0x9FD8FF), Vector3.zero, false);
            }
        }

        private static void BuildSuperBoot(Transform visual)
        {
            Material green = PrimitiveBuilder.MatHex(0x1F9D66);
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            // Botte de lutin à ressort doré.
            PrimitiveBuilder.RoundedBox(visual, "BootShaft", new Vector3(-0.08f, 0.16f, 0f),
                new Vector3(0.34f, 0.52f, 0.36f), 0.08f, green);
            PrimitiveBuilder.RoundedBox(visual, "BootFoot", new Vector3(0.08f, -0.16f, 0f),
                new Vector3(0.62f, 0.26f, 0.36f), 0.09f, green);
            PrimitiveBuilder.Cone(visual, "BootToe", new Vector3(0.42f, -0.08f, 0f), 0.13f, 0.30f,
                green, new Vector3(0f, 0f, -72f), false);
            PrimitiveBuilder.Sphere(visual, "BootBell", new Vector3(0.50f, 0.02f, 0f), 0.13f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.9f), Vector3.zero, false);
            PrimitiveBuilder.Torus(visual, "BootCuff", new Vector3(-0.08f, 0.44f, 0f), 0.20f, 0.07f,
                white, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Box(visual, "BootSole", new Vector3(0.06f, -0.32f, 0f),
                new Vector3(0.64f, 0.09f, 0.38f), PrimitiveBuilder.MatHex(0x5C3D24),
                Vector3.zero, false);
            for (int i = 0; i < 3; i++)
                PrimitiveBuilder.Torus(visual, "SpringCoil", new Vector3(-0.08f, -0.42f - i * 0.09f, 0f),
                    0.15f, 0.032f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f),
                    new Vector3(90f, 0f, 0f), false);
        }

        private static void BuildRocket(Transform visual)
        {
            Material red = PrimitiveBuilder.MatHex(0xD62839);
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            // Fusée de Noël inclinée vers l'avant (-Z = sens de course).
            Transform rocket = PrimitiveBuilder.Group(visual, "Rocket", Vector3.zero,
                new Vector3(-58f, 0f, 0f));
            PrimitiveBuilder.Cylinder(rocket, "RocketBody", new Vector3(0f, 0.05f, 0f),
                0.19f, 0.62f, white);
            PrimitiveBuilder.Cone(rocket, "RocketNose", new Vector3(0f, 0.52f, 0f), 0.19f, 0.34f, red);
            PrimitiveBuilder.Torus(rocket, "RocketBand", new Vector3(0f, -0.12f, 0f), 0.20f, 0.045f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f),
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Sphere(rocket, "RocketWindow", new Vector3(0f, 0.16f, -0.17f), 0.13f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.4f), Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                PrimitiveBuilder.Box(rocket, "RocketFin",
                    new Vector3(Mathf.Cos(a) * 0.24f, -0.28f, Mathf.Sin(a) * 0.24f),
                    new Vector3(0.05f, 0.34f, 0.22f), red,
                    new Vector3(0f, -a * Mathf.Rad2Deg, 0f), false);
            }
            PrimitiveBuilder.Cone(rocket, "RocketFlame", new Vector3(0f, -0.48f, 0f), 0.15f, 0.42f,
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xF97316), 2.0f),
                new Vector3(0f, 0f, 180f), false);
            PrimitiveBuilder.Cone(rocket, "RocketFlameCore", new Vector3(0f, -0.42f, 0f), 0.08f, 0.28f,
                MaterialLibrary.Get(DesignSystem.PremiumGold, 2.2f),
                new Vector3(0f, 0f, 180f), false);
            PrimitiveBuilder.Star(visual, "RocketStar", new Vector3(0.34f, 0.34f, -0.05f), 0.18f,
                MaterialLibrary.GetGold(PrimitiveBuilder.Hex(0xFFE066), 0.50f));
        }

        private static void BuildScoreX2(Transform visual)
        {
            BuildStarCoin(visual);
            TextMesh front = PrimitiveBuilder.Label(visual, "X2Front",
                new Vector3(0f, 0f, -0.16f), "x2", DesignSystem.MidnightNavy, 0.30f);
            PrimitiveBuilder.FitLabel(front, 0.44f, 0.36f);
            TextMesh back = PrimitiveBuilder.Label(visual, "X2Back",
                new Vector3(0f, 0f, 0.16f), "x2", DesignSystem.MidnightNavy, 0.30f,
                new Vector3(0f, 180f, 0f));
            PrimitiveBuilder.FitLabel(back, 0.44f, 0.36f);
        }

        private static void BuildMysteryGift(Transform visual)
        {
            BuildGift(visual, PrimitiveBuilder.Hex(0x7C3AED), DesignSystem.PremiumGold, 0.50f, false);
            TextMesh front = PrimitiveBuilder.Label(visual, "MysteryFront",
                new Vector3(0f, -0.02f, -0.30f), "?", DesignSystem.SoftWhite, 0.36f);
            PrimitiveBuilder.FitLabel(front, 0.34f, 0.40f);
            TextMesh back = PrimitiveBuilder.Label(visual, "MysteryBack",
                new Vector3(0f, -0.02f, 0.30f), "?", DesignSystem.SoftWhite, 0.36f,
                new Vector3(0f, 180f, 0f));
            PrimitiveBuilder.FitLabel(back, 0.34f, 0.40f);
            PrimitiveBuilder.Star(visual, "MysterySpark", new Vector3(0.36f, 0.34f, 0f), 0.16f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.2f));
        }

        private static void BuildInvincibilityBell(Transform visual)
        {
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.9f);
            // Cloche dorée de Noël rayonnante.
            PrimitiveBuilder.Sphere(visual, "BellDome", new Vector3(0f, 0.10f, 0f),
                new Vector3(0.56f, 0.62f, 0.56f), gold);
            PrimitiveBuilder.Torus(visual, "BellSkirt", new Vector3(0f, -0.20f, 0f), 0.30f, 0.07f,
                gold, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Sphere(visual, "BellClapper", new Vector3(0f, -0.34f, 0f), 0.14f,
                PrimitiveBuilder.MatHex(0xD62839), Vector3.zero, false);
            PrimitiveBuilder.Torus(visual, "BellLoop", new Vector3(0f, 0.48f, 0f), 0.11f, 0.035f,
                gold, Vector3.zero, false);
            PrimitiveBuilder.Box(visual, "BellBow", new Vector3(0f, 0.40f, -0.10f),
                new Vector3(0.34f, 0.12f, 0.08f), PrimitiveBuilder.MatHex(0xD62839),
                Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                PrimitiveBuilder.Star(visual, "BellSpark",
                    new Vector3(Mathf.Cos(a) * 0.44f, Mathf.Sin(a) * 0.40f, -0.05f), 0.15f,
                    MaterialLibrary.Get(DesignSystem.SoftWhite, 1.5f));
            }
        }

        private static void BuildHoverboardGift(Transform visual)
        {
            BuildGift(visual, PrimitiveBuilder.Hex(0x0E7490), DesignSystem.PremiumGold, 0.46f, false);
            Transform board = PrimitiveBuilder.Group(visual, "MiniHoverboard",
                new Vector3(0f, 0.43f, 0f), new Vector3(-10f, -24f, 7f));
            PrimitiveBuilder.RoundedBox(board, "Deck", Vector3.zero,
                new Vector3(0.42f, 0.09f, 0.98f), 0.04f,
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x123B8F), 0.65f));
            PrimitiveBuilder.Box(board, "DeckStripe", new Vector3(0f, 0.055f, 0f),
                new Vector3(0.16f, 0.025f, 0.86f),
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.8f), Vector3.zero, false);
            PrimitiveBuilder.Cone(board, "Nose", new Vector3(0f, 0.03f, 0.58f), 0.20f, 0.34f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f),
                new Vector3(90f, 0f, 0f), false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(board, "HoverPad",
                    new Vector3(side * 0.17f, -0.10f, 0.28f), 0.11f, 0.035f,
                    MaterialLibrary.Get(DesignSystem.ElectricCyan, 2.0f),
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(board, "HoverPad",
                    new Vector3(side * 0.17f, -0.10f, -0.30f), 0.11f, 0.035f,
                    MaterialLibrary.Get(DesignSystem.Hex(0xFF4FD8), 1.8f),
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Cone(board, "Trail",
                    new Vector3(side * 0.14f, -0.02f, -0.72f), 0.07f, 0.48f,
                    MaterialLibrary.GetTransparent(new Color(0.25f, 0.85f, 1f, 0.55f), 1.5f),
                    new Vector3(-90f, 0f, 0f), false);
            }
            PrimitiveBuilder.Star(visual, "HoverStar", new Vector3(0.38f, 0.48f, -0.08f), 0.20f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.3f));
        }

        private static void BuildJetpackPlaneGift(Transform visual)
        {
            BuildGift(visual, PrimitiveBuilder.Hex(0x9D174D), DesignSystem.PremiumGold, 0.46f, false);
            Transform plane = PrimitiveBuilder.Group(visual, "MiniJetpackPlane",
                new Vector3(0f, 0.48f, 0f), new Vector3(-8f, -28f, 8f));
            PrimitiveBuilder.Cylinder(plane, "Fuselage", Vector3.zero, 0.16f, 0.92f,
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xE11D48), 0.55f),
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Sphere(plane, "Cockpit", new Vector3(0f, 0.14f, 0.08f),
                new Vector3(0.30f, 0.24f, 0.42f),
                MaterialLibrary.GetIceTransparent(new Color(0.55f, 0.90f, 1f, 0.82f), 0.7f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(plane, "Wing", new Vector3(0f, -0.02f, 0.02f),
                new Vector3(1.08f, 0.055f, 0.34f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.65f));
            PrimitiveBuilder.Box(plane, "TailWing", new Vector3(0f, 0.05f, -0.48f),
                new Vector3(0.58f, 0.045f, 0.20f),
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x2563EB), 0.6f));
            PrimitiveBuilder.Box(plane, "TailFin", new Vector3(0f, 0.20f, -0.48f),
                new Vector3(0.045f, 0.34f, 0.22f),
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x2563EB), 0.6f));
            PrimitiveBuilder.Torus(plane, "PropRing", new Vector3(0f, 0f, 0.52f), 0.24f, 0.035f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.7f), Vector3.zero, false);
            PrimitiveBuilder.Box(plane, "PropBlade", new Vector3(0f, 0f, 0.54f),
                new Vector3(0.07f, 0.48f, 0.035f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                new Vector3(0f, 0f, 28f), false);
            PrimitiveBuilder.Box(plane, "PropBlade", new Vector3(0f, 0f, 0.54f),
                new Vector3(0.48f, 0.07f, 0.035f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                new Vector3(0f, 0f, 28f), false);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Cone(plane, "JetFlame",
                    new Vector3(side * 0.14f, -0.03f, -0.72f), 0.075f, 0.42f,
                    MaterialLibrary.GetTransparent(new Color(1f, 0.55f, 0.15f, 0.72f), 1.8f),
                    new Vector3(-90f, 0f, 0f), false);
            PrimitiveBuilder.Star(visual, "JetStar", new Vector3(-0.40f, 0.52f, -0.08f), 0.20f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.3f));
        }

        /// <summary>Fusion statique du visuel (1.3.0) : les pièces du
        /// groupe Visual tournent/flottent ensemble, elles sont donc
        /// combinées par matériau quantifié sur la palette partagée
        /// (les dorés voisins retombent sur 2-3 buckets). Le halo reste
        /// séparé (pulse d'échelle propre).</summary>
        private static void MergeVisual(Transform visual)
        {
            if (visual == null) return;
            MergeOptions options = MergeOptions.Decor;
            // Pas de tier détail : culling item global, le split
            // ajoutait un bucket par matériau mixte (audit 5.0.1).
            options.SplitDetailTier = false;
            EnvironmentMeshMerger.MergeStaticDecor(visual.gameObject,
                options);
        }
    }
}
