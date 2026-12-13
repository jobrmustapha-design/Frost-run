using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Collectibles brillants et lisibles : cadeau, étoile dorée, cadeau doré,
    /// power-up (sphère émissive + lettre). Halo léger, rotation/flottement via CollectibleView.
    /// Racine à placer par le gameplay (hauteur conseillée ≈ 0,9).
    /// </summary>
    public static class CollectibleFactory
    {
        public static GameObject Create(CollectibleType type, PowerUpType powerUp)
        {
            GameObject root = new GameObject("Collectible_" + type +
                (type == CollectibleType.PowerUp ? "_" + powerUp : ""));
            Transform visual = PrimitiveBuilder.Group(root.transform, "Visual", Vector3.zero);

            Color haloColor;
            switch (type)
            {
                case CollectibleType.Star:
                    BuildStar(visual);
                    haloColor = DesignSystem.PremiumGold;
                    break;
                case CollectibleType.GoldenGift:
                    BuildGift(visual, DesignSystem.PremiumGold, DesignSystem.CoralRed, 0.54f, true);
                    haloColor = DesignSystem.PremiumGold;
                    break;
                case CollectibleType.PowerUp:
                    haloColor = BuildPowerUp(visual, powerUp);
                    break;
                default:
                    BuildGift(visual, PrimitiveBuilder.Hex(0xD62839), DesignSystem.PremiumGold, 0.46f, false);
                    haloColor = PrimitiveBuilder.Hex(0xFF8FA3);
                    break;
            }

            // Halo : anneau + voile transparent, enfant de la racine (reste face caméra).
            Transform halo = PrimitiveBuilder.Group(root.transform, "Halo", Vector3.zero);
            PrimitiveBuilder.Torus(halo, "HaloRing", Vector3.zero, 0.44f, 0.032f,
                MaterialLibrary.GetTransparent(new Color(haloColor.r, haloColor.g, haloColor.b, 0.85f), 1.2f));
            PrimitiveBuilder.Disc(halo, "HaloVeil", new Vector3(0f, 0f, 0.05f), 0.42f, 0.015f,
                MaterialLibrary.GetTransparent(new Color(haloColor.r, haloColor.g, haloColor.b, 0.16f), 0.8f),
                new Vector3(90f, 0f, 0f));

            CollectibleView view = root.AddComponent<CollectibleView>();
            view.Type = type;
            view.PowerUp = type == CollectibleType.PowerUp ? powerUp : PowerUpType.None;
            view.Visual = visual;
            view.Halo = halo;
            return root;
        }

        private static void BuildGift(Transform visual, Color boxColor, Color ribbonColor, float size, bool golden)
        {
            Material box = golden
                ? MaterialLibrary.GetMetallic(boxColor, 0.55f)
                : PrimitiveBuilder.Mat(boxColor);
            Material ribbon = golden
                ? PrimitiveBuilder.Mat(ribbonColor)
                : MaterialLibrary.GetMetallic(ribbonColor, 0.35f);

            PrimitiveBuilder.Box(visual, "GiftBox", new Vector3(0f, -0.04f, 0f),
                new Vector3(size, size * 0.92f, size), box);
            PrimitiveBuilder.Box(visual, "GiftLid", new Vector3(0f, size * 0.46f, 0f),
                new Vector3(size * 1.10f, size * 0.20f, size * 1.10f), box);
            PrimitiveBuilder.Box(visual, "RibbonA", new Vector3(0f, 0f, 0f),
                new Vector3(size * 1.12f, size * 1.04f, size * 0.30f), ribbon, Vector3.zero, false);
            PrimitiveBuilder.Box(visual, "RibbonB", new Vector3(0f, 0f, 0f),
                new Vector3(size * 0.30f, size * 1.04f, size * 1.12f), ribbon, Vector3.zero, false);
            // Nœud papillon sur le couvercle.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(visual, "Bow", new Vector3(side * size * 0.18f, size * 0.62f, 0f),
                    size * 0.16f, size * 0.055f, ribbon, new Vector3(0f, side * 35f, side * 25f));
            }
            PrimitiveBuilder.Sphere(visual, "BowKnot", new Vector3(0f, size * 0.60f, 0f),
                size * 0.20f, ribbon, Vector3.zero, false);
            // Pans du nœud, liseré du couvercle, étiquette et pois brillants (lisible de loin).
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Box(visual, "BowTail",
                    new Vector3(side * size * 0.30f, size * 0.44f, -size * 0.18f),
                    new Vector3(size * 0.20f, size * 0.42f, size * 0.05f), ribbon,
                    new Vector3(0f, 0f, side * 24f), false);
            PrimitiveBuilder.Box(visual, "LidTrim", new Vector3(0f, size * 0.36f, 0f),
                new Vector3(size * 1.13f, size * 0.07f, size * 1.13f), ribbon, Vector3.zero, false);
            PrimitiveBuilder.Disc(visual, "GiftTag", new Vector3(size * 0.30f, size * 0.10f, -size * 0.53f),
                size * 0.17f, size * 0.04f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Star(visual, "TagStar", new Vector3(size * 0.30f, size * 0.10f, -size * 0.57f),
                size * 0.20f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f));
            Material dot = MaterialLibrary.Get(DesignSystem.SoftWhite, 0.55f);
            for (int i = 0; i < 4; i++)
                PrimitiveBuilder.Sphere(visual, "GiftDot",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * size * 0.32f,
                        (i < 2 ? 0.16f : -0.30f) * size, -size * 0.51f),
                    new Vector3(size * 0.13f, size * 0.13f, size * 0.05f), dot, Vector3.zero, false);
            if (golden)
            {
                // Étincelles autour du cadeau doré.
                Material sparkle = MaterialLibrary.GetMetallic(DesignSystem.SoftWhite, 1.2f);
                Vector3[] spots =
                {
                    new Vector3(0.42f, 0.30f, 0f), new Vector3(-0.44f, 0.12f, 0.10f),
                    new Vector3(0.30f, -0.38f, -0.08f), new Vector3(-0.32f, -0.34f, 0f)
                };
                for (int i = 0; i < spots.Length; i++)
                    PrimitiveBuilder.Star(visual, "Sparkle", spots[i], 0.16f, sparkle);
            }
        }

        private static void BuildStar(Transform visual)
        {
            // Pièce dorée derrière l'étoile : silhouette ronde brillante, lisible de loin.
            PrimitiveBuilder.Disc(visual, "CoinBack", new Vector3(0f, 0f, 0.07f), 0.40f, 0.07f,
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xE8A020), 0.65f),
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Torus(visual, "CoinRim", new Vector3(0f, 0f, 0.03f), 0.40f, 0.045f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.95f));
            PrimitiveBuilder.Star(visual, "StarMain", Vector3.zero, 0.68f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.95f));
            PrimitiveBuilder.Star(visual, "StarInner", new Vector3(0f, 0f, -0.075f), 0.44f,
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xFFE3A3), 1.2f));
            PrimitiveBuilder.Sphere(visual, "StarCore", new Vector3(0f, 0f, -0.10f), 0.13f,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 1.4f), Vector3.zero, false);
            // Gemmes aux pointes + étincelles satellites.
            Color[] gems = { DesignSystem.CoralRed, DesignSystem.ElectricCyan, DesignSystem.SuccessGreen };
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                PrimitiveBuilder.Sphere(visual, "StarGem",
                    new Vector3(Mathf.Cos(a) * 0.30f, Mathf.Sin(a) * 0.30f, -0.09f), 0.085f,
                    MaterialLibrary.Get(gems[i], 1.1f), Vector3.zero, false);
            }
            PrimitiveBuilder.Star(visual, "StarSparkle", new Vector3(0.46f, 0.34f, -0.05f), 0.18f,
                MaterialLibrary.GetMetallic(DesignSystem.SoftWhite, 1.3f));
            PrimitiveBuilder.Star(visual, "StarSparkle2", new Vector3(-0.44f, -0.30f, -0.05f), 0.14f,
                MaterialLibrary.GetMetallic(DesignSystem.SoftWhite, 1.3f));
        }

        private static Color BuildPowerUp(Transform visual, PowerUpType powerUp)
        {
            Color color;
            string letter;
            switch (powerUp)
            {
                case PowerUpType.Boots: color = DesignSystem.SuccessGreen; letter = "B"; break;
                case PowerUpType.ScoreX2: color = DesignSystem.PremiumGold; letter = "x2"; break;
                case PowerUpType.Shield: color = DesignSystem.ElectricCyan; letter = "S"; break;
                case PowerUpType.Magnet: color = PrimitiveBuilder.Hex(0xFF4FD8); letter = "M"; break;
                default: color = DesignSystem.MutedBlue; letter = "?"; break;
            }

            PrimitiveBuilder.Sphere(visual, "Orb", Vector3.zero, 0.60f,
                MaterialLibrary.Get(color, 1.15f));
            PrimitiveBuilder.Sphere(visual, "OrbCore", new Vector3(0f, 0.08f, -0.20f), 0.26f,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 1.2f), Vector3.zero, false);
            // Anneau orbital incliné.
            PrimitiveBuilder.Torus(visual, "OrbitRing", Vector3.zero, 0.46f, 0.035f,
                MaterialLibrary.Get(color, 1.6f), new Vector3(72f, 0f, 18f));
            PrimitiveBuilder.Sphere(visual, "OrbitMoon", new Vector3(0.44f, 0.16f, 0f), 0.11f,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 1.4f), Vector3.zero, false);
            // Second anneau croisé + lune opposée + couronne étoile (silhouette premium).
            PrimitiveBuilder.Torus(visual, "OrbitRing2", Vector3.zero, 0.46f, 0.028f,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 1.1f), new Vector3(18f, 0f, -64f));
            PrimitiveBuilder.Sphere(visual, "OrbitMoon2", new Vector3(-0.42f, -0.18f, 0.08f), 0.09f,
                MaterialLibrary.Get(color, 1.7f), Vector3.zero, false);
            PrimitiveBuilder.Star(visual, "OrbCrown", new Vector3(0f, 0.44f, 0f), 0.22f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
            // Lettre des deux côtés (lisible pendant la rotation).
            TextMesh front = PrimitiveBuilder.Label(visual, "LetterFront", new Vector3(0f, 0f, -0.33f), letter,
                DesignSystem.SoftWhite, 0.34f);
            PrimitiveBuilder.FitLabel(front, 0.46f, 0.42f);
            TextMesh back = PrimitiveBuilder.Label(visual, "LetterBack", new Vector3(0f, 0f, 0.33f), letter,
                DesignSystem.SoftWhite, 0.34f, new Vector3(0f, 180f, 0f));
            PrimitiveBuilder.FitLabel(back, 0.46f, 0.42f);
            return color;
        }
    }
}
