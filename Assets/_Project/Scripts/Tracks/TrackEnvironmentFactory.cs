using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Segments de piste procéduraux de 20 unités (Z de -10 à +10, origine au centre).
    /// 3 voies, largeur de voie 2,2 (x = -2,2 / 0 / +2,2). Aucun collider.
    /// PRIORITÉ : Royaume de glace riche et varié (sapins décorés, chalets aux
    /// fenêtres chaudes, lampadaires, arches de guirlandes, neige).
    /// Néon / Jungle / Désert : silhouettes propres, à développer ensuite.
    /// Variantes 0..3 déterministes (même variante = même segment, recyclage propre).
    /// Ciel / fog / soleil : gérés par le bootstrap via GameCatalog.
    /// </summary>
    public static class TrackEnvironmentFactory
    {
        public const float SegmentLength = 20f;
        public const float LaneWidth = 2.2f;

        public static float LaneX(int lane) { return Mathf.Clamp(lane, -1, 1) * LaneWidth; }

        public static GameObject CreateSegment(TrackId track, int variant)
        {
            variant = ((variant % 4) + 4) % 4;
            GameObject root = new GameObject("Segment_" + track + "_" + variant);
            Transform t = root.transform;
            System.Random rng = new System.Random(1234 + (int)track * 977 + variant * 131);

            BuildGroundAndTrack(t, track);
            switch (track)
            {
                case TrackId.IceKingdom: BuildIceProps(t, variant, rng); break;
                case TrackId.NeonCity: BuildNeonProps(t, variant, rng); break;
                case TrackId.Jungle: BuildJungleProps(t, variant, rng); break;
                case TrackId.GoldenDesert: BuildDesertProps(t, variant, rng); break;
            }
            BuildAmbientParticles(t, track);
            return root;
        }

        // ---------- sol + piste 3 voies (commun, reskiné) ----------
        private static void BuildGroundAndTrack(Transform t, TrackId track)
        {
            TrackDefinition def = GameCatalog.Track(track);
            Color bedColor;
            Color curbColor;
            switch (track)
            {
                case TrackId.NeonCity: bedColor = PrimitiveBuilder.Hex(0x20284A); curbColor = PrimitiveBuilder.Hex(0x2A1454); break;
                case TrackId.Jungle: bedColor = PrimitiveBuilder.Hex(0x9A7B4F); curbColor = PrimitiveBuilder.Hex(0x2F6B3A); break;
                case TrackId.GoldenDesert: bedColor = PrimitiveBuilder.Hex(0xD9A44A); curbColor = PrimitiveBuilder.Hex(0xB45309); break;
                default: bedColor = PrimitiveBuilder.Hex(0xCDEFFF); curbColor = DesignSystem.SoftWhite; break;
            }

            // Sol large + piste surélevée dont le dessus est exactement y = 0.
            PrimitiveBuilder.Box(t, "Ground", new Vector3(0f, -0.37f, 0f),
                new Vector3(34f, 0.50f, SegmentLength), PrimitiveBuilder.Mat(def.GroundColor),
                Vector3.zero, false);
            // Bas-côtés au niveau de la piste : les props reposent à y = 0.
            Color apronColor = def.GroundColor * 0.94f;
            apronColor.a = 1f;
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "Apron", new Vector3(side * 8.0f, -0.12f, 0f),
                    new Vector3(8.2f, 0.24f, SegmentLength), PrimitiveBuilder.Mat(apronColor),
                    Vector3.zero, false);
            }
            PrimitiveBuilder.Box(t, "TrackBed", new Vector3(0f, -0.12f, 0f),
                new Vector3(7.70f, 0.24f, SegmentLength), PrimitiveBuilder.Mat(bedColor),
                Vector3.zero, false);

            // Lignes de séparation de voies + bordures lumineuses.
            Material laneLine = MaterialLibrary.Get(def.LaneColor, track == TrackId.IceKingdom ? 0.25f : 0.85f);
            Material edgeLine = MaterialLibrary.Get(def.AccentColor, 0.8f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "LaneLine", new Vector3(side * 1.1f, 0.012f, 0f),
                    new Vector3(0.10f, 0.025f, SegmentLength), laneLine, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "EdgeLine", new Vector3(side * 3.45f, 0.014f, 0f),
                    new Vector3(0.16f, 0.028f, SegmentLength), edgeLine, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "Curb", new Vector3(side * 3.95f, 0.08f, 0f),
                    new Vector3(0.48f, 0.32f, SegmentLength), PrimitiveBuilder.Mat(curbColor),
                    Vector3.zero, false);
            }
            // Tirets centraux par voie (sensation de vitesse).
            Material dash = PrimitiveBuilder.Mat(track == TrackId.IceKingdom
                ? DesignSystem.SoftWhite : def.LaneColor);
            for (int lane = -1; lane <= 1; lane++)
            {
                for (int i = 0; i < 8; i++)
                {
                    PrimitiveBuilder.Box(t, "Dash", new Vector3(lane * LaneWidth, 0.010f, -8.75f + i * 2.5f),
                        new Vector3(0.15f, 0.02f, 0.95f), dash, Vector3.zero, false);
                }
            }
            if (track == TrackId.IceKingdom)
            {
                // Bordures rayées rouge/blanc type piste de Noël.
                Material red = PrimitiveBuilder.MatHex(0xD62839);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        if (i % 2 == 0) continue;
                        PrimitiveBuilder.Box(t, "CurbStripe", new Vector3(side * 3.95f, 0.25f, -8.75f + i * 2.5f),
                            new Vector3(0.50f, 0.06f, 1.25f), red, Vector3.zero, false);
                    }
                }
            }
        }

        // =====================================================================
        // ROYAUME DE GLACE — circuit prioritaire, le plus riche
        // =====================================================================
        private static void BuildIceProps(Transform t, int variant, System.Random rng)
        {
            // Sapins proches décorés + sapins lointains simples (profondeur).
            float[] nearZ = { -7.5f, 2.5f };
            float[] farZ = { -2.5f, 7.5f };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < nearZ.Length; i++)
                {
                    float scale = 0.95f + (float)rng.NextDouble() * 0.35f;
                    PineTree(t, new Vector3(side * 5.6f, 0f, nearZ[i] + side * 0.4f), scale, true, rng);
                }
                for (int i = 0; i < farZ.Length; i++)
                {
                    float scale = 1.35f + (float)rng.NextDouble() * 0.5f;
                    PineTree(t, new Vector3(side * 8.6f, 0f, farZ[i]), scale, false, rng);
                }
                // Lampadaires chauds le long de la piste.
                LampPost(t, new Vector3(side * 4.45f, 0f, -5f));
                LampPost(t, new Vector3(side * 4.45f, 0f, 5f));
                // Monticules de neige + cristaux de glace.
                for (int i = 0; i < 4; i++)
                {
                    float z = -8.5f + i * 5.2f + (float)rng.NextDouble() * 1.6f;
                    float x = side * (4.8f + (float)rng.NextDouble() * 2.6f);
                    PrimitiveBuilder.Sphere(t, "SnowMound", new Vector3(x, -0.05f, z),
                        new Vector3(1.1f + (float)rng.NextDouble(), 0.42f, 0.9f),
                        PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
                }
                IceCrystals(t, new Vector3(side * 4.9f, 0f, variant % 2 == 0 ? -0.5f : 8.6f), rng);
            }

            switch (variant)
            {
                case 0: // Village : deux chalets face à face
                    Chalet(t, new Vector3(-7.6f, 0f, -4.5f), -1, 1.0f);
                    Chalet(t, new Vector3(7.6f, 0f, 4.5f), 1, 0.92f);
                    break;
                case 1: // Arche de guirlandes au centre + bonhomme décoratif
                    GarlandArch(t, 0f);
                    MiniSnowman(t, new Vector3(-5.0f, 0f, 6.8f), 0.8f);
                    Chalet(t, new Vector3(7.8f, 0f, -5.5f), 1, 0.85f);
                    break;
                case 2: // Grand sapin de Noël + chalet + lac gelé
                    PineTree(t, new Vector3(-6.4f, 0f, 0.5f), 1.9f, true, rng);
                    Chalet(t, new Vector3(7.6f, 0f, -1.5f), 1, 1.05f);
                    PrimitiveBuilder.Disc(t, "FrozenPond", new Vector3(6.2f, 0.015f, 6.5f), 1.7f, 0.03f,
                        MaterialLibrary.GetTransparent(new Color(0.62f, 0.86f, 1f, 0.85f), 0.25f));
                    MiniSnowman(t, new Vector3(5.1f, 0f, 5.2f), 0.65f);
                    break;
                default: // Arche + chalet + panneau Pôle Nord
                    GarlandArch(t, -2f);
                    Chalet(t, new Vector3(-7.7f, 0f, 5.0f), -1, 0.95f);
                    NorthPoleSign(t, new Vector3(5.2f, 0f, 3.5f));
                    break;
            }
        }

        private static void PineTree(Transform parent, Vector3 pos, float scale, bool decorated, System.Random rng)
        {
            Transform tree = PrimitiveBuilder.Group(parent, "PineTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            tree.localScale = Vector3.one * scale;
            Material pine = PrimitiveBuilder.MatHex(0x166534);
            Material pineDark = PrimitiveBuilder.MatHex(0x14532D);
            Material snow = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            PrimitiveBuilder.Cylinder(tree, "Trunk", new Vector3(0f, 0.35f, 0f), 0.16f, 0.70f,
                PrimitiveBuilder.MatHex(0x5C3D24));
            PrimitiveBuilder.Cone(tree, "Tier1", new Vector3(0f, 1.15f, 0f), 1.05f, 1.50f, pineDark);
            PrimitiveBuilder.Cone(tree, "Tier2", new Vector3(0f, 1.95f, 0f), 0.80f, 1.30f, pine);
            PrimitiveBuilder.Cone(tree, "Tier3", new Vector3(0f, 2.65f, 0f), 0.54f, 1.10f, pine);
            // Neige sur les étages + cime.
            PrimitiveBuilder.Cone(tree, "SnowTier2", new Vector3(0f, 2.18f, 0f), 0.62f, 0.55f, snow,
                Vector3.zero, false);
            PrimitiveBuilder.Cone(tree, "SnowTop", new Vector3(0f, 3.05f, 0f), 0.30f, 0.55f, snow,
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(tree, "SnowBase", new Vector3(0f, 0.04f, 0f),
                new Vector3(1.5f, 0.28f, 1.5f), snow, Vector3.zero, false);
            if (!decorated) return;
            // Boules colorées émissives + guirlande lumineuse + étoile.
            Color[] baubles =
            {
                DesignSystem.CoralRed, DesignSystem.PremiumGold,
                DesignSystem.ElectricCyan, PrimitiveBuilder.Hex(0xFF4FD8)
            };
            for (int i = 0; i < 10; i++)
            {
                float angle = i / 10f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
                float y = 0.85f + (i % 3) * 0.62f;
                float radius = 0.92f - (i % 3) * 0.24f;
                PrimitiveBuilder.Sphere(tree, "Bauble",
                    new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius), 0.13f,
                    MaterialLibrary.GetMetallic(baubles[i % 4], 0.9f), Vector3.zero, false);
            }
            PrimitiveBuilder.Star(tree, "TreeStar", new Vector3(0f, 3.42f, 0f), 0.42f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
        }

        private static void Chalet(Transform parent, Vector3 pos, int side, float scale)
        {
            // Façade locale -Z, tournée vers la piste.
            Transform chalet = PrimitiveBuilder.Group(parent, "Chalet", pos, new Vector3(0f, side * 90f, 0f));
            chalet.localScale = Vector3.one * scale;
            Material wood = PrimitiveBuilder.MatHex(0x8B5E34);
            Material woodDark = PrimitiveBuilder.MatHex(0x6B4423);
            Material snow = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            Material warmWindow = MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFC978), 1.7f);

            PrimitiveBuilder.Box(chalet, "Walls", new Vector3(0f, 1.05f, 0f),
                new Vector3(3.1f, 2.1f, 2.6f), wood);
            // Poutres horizontales.
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Box(chalet, "Beam", new Vector3(0f, 0.45f + i * 0.62f, -1.32f),
                    new Vector3(3.16f, 0.12f, 0.06f), woodDark, Vector3.zero, false);
            }
            // Toit à deux pans + neige épaisse + faîte.
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(chalet, "RoofPanel", new Vector3(s * 0.92f, 2.62f, 0f),
                    new Vector3(2.25f, 0.16f, 3.15f), PrimitiveBuilder.MatHex(0x7C2D3E),
                    new Vector3(0f, 0f, s * -38f));
                PrimitiveBuilder.Box(chalet, "RoofSnow", new Vector3(s * 0.95f, 2.74f, 0f),
                    new Vector3(2.30f, 0.14f, 3.20f), snow, new Vector3(0f, 0f, s * -38f), false);
            }
            PrimitiveBuilder.Cylinder(chalet, "RoofRidge", new Vector3(0f, 3.28f, 0f), 0.16f, 3.2f, snow,
                new Vector3(90f, 0f, 0f), false);
            // Porte + couronne + fenêtres chaudes à croisillons.
            PrimitiveBuilder.Box(chalet, "Door", new Vector3(0f, 0.78f, -1.33f),
                new Vector3(0.72f, 1.56f, 0.08f), PrimitiveBuilder.MatHex(0x9A3412));
            PrimitiveBuilder.Torus(chalet, "Wreath", new Vector3(0f, 1.18f, -1.40f), 0.24f, 0.075f,
                PrimitiveBuilder.MatHex(0x166534));
            PrimitiveBuilder.Sphere(chalet, "WreathBow", new Vector3(0f, 0.95f, -1.42f), 0.12f,
                PrimitiveBuilder.MatHex(0xD62839), Vector3.zero, false);
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(chalet, "Window", new Vector3(s * 1.0f, 1.30f, -1.33f),
                    new Vector3(0.68f, 0.78f, 0.06f), warmWindow, Vector3.zero, false);
                PrimitiveBuilder.Box(chalet, "WindowBarV", new Vector3(s * 1.0f, 1.30f, -1.37f),
                    new Vector3(0.06f, 0.78f, 0.03f), woodDark, Vector3.zero, false);
                PrimitiveBuilder.Box(chalet, "WindowBarH", new Vector3(s * 1.0f, 1.30f, -1.37f),
                    new Vector3(0.68f, 0.06f, 0.03f), woodDark, Vector3.zero, false);
                PrimitiveBuilder.Box(chalet, "WindowSnow", new Vector3(s * 1.0f, 1.74f, -1.34f),
                    new Vector3(0.80f, 0.12f, 0.14f), snow, Vector3.zero, false);
            }
            // Cheminée + fumée douce.
            PrimitiveBuilder.Box(chalet, "Chimney", new Vector3(0.95f, 3.15f, 0.55f),
                new Vector3(0.42f, 0.95f, 0.42f), PrimitiveBuilder.MatHex(0x9C6644));
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(chalet, "Smoke", new Vector3(0.95f + i * 0.16f, 3.85f + i * 0.34f, 0.55f),
                    0.34f + i * 0.14f,
                    MaterialLibrary.GetTransparent(new Color(1f, 1f, 1f, 0.42f - i * 0.10f)),
                    Vector3.zero, false);
            }
            // Guirlande lumineuse sous le toit.
            Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan, DesignSystem.SuccessGreen };
            for (int i = 0; i < 9; i++)
            {
                float x = -1.45f + i * 0.36f;
                float y = 2.02f - Mathf.Abs(i - 4) * 0.045f;
                PrimitiveBuilder.Sphere(chalet, "StringBulb", new Vector3(x, y, -1.48f), 0.09f,
                    MaterialLibrary.Get(bulbs[i % 4], 1.7f), Vector3.zero, false);
            }
            PrimitiveBuilder.Sphere(chalet, "SnowBase", new Vector3(0f, 0.02f, -0.9f),
                new Vector3(3.4f, 0.35f, 1.6f), snow, Vector3.zero, false);
        }

        private static void LampPost(Transform parent, Vector3 pos)
        {
            Transform lamp = PrimitiveBuilder.Group(parent, "LampPost", pos);
            Material iron = PrimitiveBuilder.MatHex(0x192B54);
            PrimitiveBuilder.Cylinder(lamp, "Base", new Vector3(0f, 0.18f, 0f), 0.20f, 0.36f, iron);
            PrimitiveBuilder.Cylinder(lamp, "Pole", new Vector3(0f, 1.65f, 0f), 0.065f, 3.0f, iron);
            PrimitiveBuilder.Torus(lamp, "PoleRing", new Vector3(0f, 2.45f, 0f), 0.10f, 0.035f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.4f), new Vector3(90f, 0f, 0f));
            // Lanterne chaude + chapeau neige + halo.
            PrimitiveBuilder.Box(lamp, "LanternGlass", new Vector3(0f, 3.28f, 0f),
                new Vector3(0.34f, 0.44f, 0.34f), MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD9A0), 2.0f),
                Vector3.zero, false);
            PrimitiveBuilder.Cone(lamp, "LanternCap", new Vector3(0f, 3.66f, 0f), 0.34f, 0.34f, iron);
            PrimitiveBuilder.Cone(lamp, "LanternSnow", new Vector3(0f, 3.76f, 0f), 0.26f, 0.24f,
                PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
            PrimitiveBuilder.Sphere(lamp, "LampHalo", new Vector3(0f, 3.28f, 0f), 0.95f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.82f, 0.55f, 0.14f), 0.9f),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(lamp, "SnowBase", new Vector3(0f, 0.03f, 0f),
                new Vector3(0.65f, 0.22f, 0.65f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
        }

        private static void GarlandArch(Transform parent, float z)
        {
            Transform arch = PrimitiveBuilder.Group(parent, "GarlandArch", new Vector3(0f, 0f, z));
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            Material red = PrimitiveBuilder.MatHex(0xD62839);
            Material pine = PrimitiveBuilder.MatHex(0x166534);
            for (int side = -1; side <= 1; side += 2)
            {
                // Poteau sucre d'orge.
                PrimitiveBuilder.Cylinder(arch, "CandyPole", new Vector3(side * 4.35f, 2.05f, 0f),
                    0.17f, 4.10f, white);
                for (int i = 0; i < 5; i++)
                {
                    PrimitiveBuilder.Torus(arch, "CandyRing", new Vector3(side * 4.35f, 0.55f + i * 0.78f, 0f),
                        0.18f, 0.055f, red, new Vector3(90f, 0f, 0f), false);
                }
                PrimitiveBuilder.Sphere(arch, "PoleSnow", new Vector3(side * 4.35f, 0.05f, 0f),
                    new Vector3(0.85f, 0.32f, 0.85f), white, Vector3.zero, false);
                PrimitiveBuilder.Star(arch, "PoleStar", new Vector3(side * 4.35f, 4.32f, 0f), 0.40f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.0f));
            }
            // Poutre guirlande : touffes de sapin + ampoules + étoile centrale.
            PrimitiveBuilder.Cylinder(arch, "ArchBeam", new Vector3(0f, 4.18f, 0f), 0.15f, 8.90f, pine,
                new Vector3(0f, 0f, 90f));
            Color[] bulbs = { DesignSystem.CoralRed, DesignSystem.PremiumGold, DesignSystem.ElectricCyan, PrimitiveBuilder.Hex(0xFF4FD8) };
            for (int i = 0; i < 13; i++)
            {
                float x = -4.2f + i * 0.70f;
                PrimitiveBuilder.Sphere(arch, "GarlandTuft", new Vector3(x, 4.18f, 0f), 0.44f, pine,
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(arch, "GarlandBulb", new Vector3(x, 3.94f, -0.16f), 0.12f,
                    MaterialLibrary.Get(bulbs[i % 4], 1.9f), Vector3.zero, false);
                if (i % 3 == 1)
                {
                    PrimitiveBuilder.Sphere(arch, "HangingBauble", new Vector3(x, 3.62f, 0f), 0.16f,
                        MaterialLibrary.GetMetallic(bulbs[(i + 1) % 4], 0.9f), Vector3.zero, false);
                }
            }
            PrimitiveBuilder.Star(arch, "ArchStar", new Vector3(0f, 4.62f, 0f), 0.72f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.3f));
        }

        private static void MiniSnowman(Transform parent, Vector3 pos, float scale)
        {
            Transform snowman = PrimitiveBuilder.Group(parent, "MiniSnowman", pos,
                new Vector3(0f, pos.x < 0f ? 55f : -55f, 0f));
            snowman.localScale = Vector3.one * scale;
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            PrimitiveBuilder.Sphere(snowman, "Base", new Vector3(0f, 0.40f, 0f),
                new Vector3(0.95f, 0.82f, 0.82f), white);
            PrimitiveBuilder.Sphere(snowman, "Head", new Vector3(0f, 1.08f, 0f), 0.62f, white);
            PrimitiveBuilder.Cone(snowman, "Carrot", new Vector3(0f, 1.04f, -0.40f), 0.07f, 0.38f,
                PrimitiveBuilder.MatHex(0xF97316), new Vector3(-90f, 0f, 0f), false);
            PrimitiveBuilder.Torus(snowman, "Scarf", new Vector3(0f, 0.82f, 0f), 0.28f, 0.085f,
                PrimitiveBuilder.MatHex(0x2B6CB0), new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Cylinder(snowman, "Hat", new Vector3(0f, 1.48f, 0f), 0.20f, 0.32f,
                PrimitiveBuilder.MatHex(0xD62839));
            PrimitiveBuilder.Sphere(snowman, "Pompon", new Vector3(0f, 1.68f, 0f), 0.16f, white,
                Vector3.zero, false);
        }

        private static void IceCrystals(Transform parent, Vector3 pos, System.Random rng)
        {
            Transform group = PrimitiveBuilder.Group(parent, "IceCrystals", pos);
            Material ice = MaterialLibrary.GetTransparent(new Color(0.62f, 0.88f, 1f, 0.80f), 0.45f);
            for (int i = 0; i < 4; i++)
            {
                float h = 0.55f + (float)rng.NextDouble() * 0.85f;
                PrimitiveBuilder.Cone(group, "Crystal",
                    new Vector3((i - 1.5f) * 0.26f, h * 0.5f, (float)rng.NextDouble() * 0.3f - 0.15f),
                    0.17f, h, ice, new Vector3((float)rng.NextDouble() * 16f - 8f, 0f,
                        (float)rng.NextDouble() * 24f - 12f), false);
            }
        }

        private static void NorthPoleSign(Transform parent, Vector3 pos)
        {
            Transform sign = PrimitiveBuilder.Group(parent, "NorthPoleSign", pos, new Vector3(0f, -18f, 0f));
            PrimitiveBuilder.Cylinder(sign, "Post", new Vector3(0f, 1.0f, 0f), 0.08f, 2.0f,
                PrimitiveBuilder.MatHex(0x5C3D24));
            PrimitiveBuilder.Box(sign, "Board", new Vector3(0f, 1.85f, 0f),
                new Vector3(1.85f, 0.62f, 0.10f), PrimitiveBuilder.MatHex(0x9A3412));
            PrimitiveBuilder.Box(sign, "BoardSnow", new Vector3(0f, 2.20f, 0f),
                new Vector3(1.92f, 0.12f, 0.16f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            PrimitiveBuilder.Label(sign, "SignText", new Vector3(0f, 1.85f, -0.08f), "PÔLE NORD",
                DesignSystem.SoftWhite, 0.34f);
            PrimitiveBuilder.Star(sign, "SignStar", new Vector3(0f, 2.48f, 0f), 0.34f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.0f));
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
        }

        private static void NeonBuilding(Transform parent, Vector3 pos, int side, float height, System.Random rng)
        {
            Transform building = PrimitiveBuilder.Group(parent, "NeonBuilding", pos,
                new Vector3(0f, side * 90f, 0f));
            Color[] bodies = { PrimitiveBuilder.Hex(0x1B2340), PrimitiveBuilder.Hex(0x241547), PrimitiveBuilder.Hex(0x141B33) };
            PrimitiveBuilder.Box(building, "Tower", new Vector3(0f, height * 0.5f, 0f),
                new Vector3(3.4f, height, 3.0f), PrimitiveBuilder.Mat(bodies[rng.Next(3)]));
            // Bandes de fenêtres émissives (peu de meshes, effet garanti).
            Color[] windows = { DesignSystem.ElectricCyan, PrimitiveBuilder.Hex(0xFFD9A0), PrimitiveBuilder.Hex(0xFF4FD8) };
            int rows = Mathf.Max(3, Mathf.RoundToInt(height / 1.4f));
            for (int i = 0; i < rows; i++)
            {
                float y = 1.0f + i * 1.35f;
                if (y > height - 0.6f) break;
                PrimitiveBuilder.Box(building, "WindowStrip", new Vector3(0f, y, -1.52f),
                    new Vector3(2.7f, 0.42f, 0.04f),
                    MaterialLibrary.Get(windows[rng.Next(3)], 1.25f), Vector3.zero, false);
            }
            PrimitiveBuilder.Cylinder(building, "Antenna", new Vector3(0.8f, height + 0.55f, 0f),
                0.035f, 1.1f, PrimitiveBuilder.MatHex(0x1B2340), Vector3.zero, false);
            PrimitiveBuilder.Sphere(building, "AntennaLight", new Vector3(0.8f, height + 1.15f, 0f), 0.14f,
                MaterialLibrary.Get(DesignSystem.CoralRed, 2f), Vector3.zero, false);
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
                    PrimitiveBuilder.Sphere(t, "GlowFlower", new Vector3(side * 4.55f, 0.55f, z - 0.2f), 0.16f,
                        MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 1.2f), Vector3.zero, false);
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
                    break;
            }
        }

        private static void JungleTree(Transform parent, Vector3 pos, float scale, System.Random rng)
        {
            Transform tree = PrimitiveBuilder.Group(parent, "JungleTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            tree.localScale = Vector3.one * scale;
            PrimitiveBuilder.Cylinder(tree, "Trunk", new Vector3(0f, 1.1f, 0f), 0.24f, 2.2f,
                PrimitiveBuilder.MatHex(0x6B4423), new Vector3(0f, 0f, 4f));
            Material leaf = PrimitiveBuilder.MatHex(0x2F9E44);
            Material leafDark = PrimitiveBuilder.MatHex(0x1E7A46);
            PrimitiveBuilder.Sphere(tree, "Canopy", new Vector3(0f, 2.9f, 0f),
                new Vector3(2.5f, 1.7f, 2.5f), leafDark);
            PrimitiveBuilder.Sphere(tree, "CanopyTop", new Vector3(0.35f, 3.7f, 0.2f),
                new Vector3(1.7f, 1.25f, 1.7f), leaf);
            PrimitiveBuilder.Sphere(tree, "CanopySide", new Vector3(-0.9f, 2.45f, -0.4f),
                new Vector3(1.3f, 1.0f, 1.3f), leaf, Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float angle = i / 4f * Mathf.PI * 2f;
                PrimitiveBuilder.Cylinder(tree, "Vine",
                    new Vector3(Mathf.Cos(angle) * 0.95f, 1.75f, Mathf.Sin(angle) * 0.95f),
                    0.035f, 1.3f, PrimitiveBuilder.MatHex(0x2F6B3A), Vector3.zero, false);
            }
        }

        private static void JungleTemple(Transform parent, Vector3 pos, int side)
        {
            Transform temple = PrimitiveBuilder.Group(parent, "Temple", pos, new Vector3(0f, side * 90f, 0f));
            Material stone = PrimitiveBuilder.MatHex(0x9A8B6F);
            Material stoneDark = PrimitiveBuilder.MatHex(0x77694F);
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
                    new Vector3(1.1f, 0.45f, 0.7f), PrimitiveBuilder.MatHex(0x2F9E44), Vector3.zero, false);
            }
        }

        private static void JungleWaterfall(Transform parent, Vector3 pos, int side)
        {
            Transform fall = PrimitiveBuilder.Group(parent, "Waterfall", pos, new Vector3(0f, side * 90f, 0f));
            PrimitiveBuilder.Box(fall, "Cliff", new Vector3(0f, 2.2f, 0.7f),
                new Vector3(3.6f, 4.4f, 1.6f), PrimitiveBuilder.MatHex(0x77694F));
            PrimitiveBuilder.Box(fall, "CliffTop", new Vector3(0f, 4.55f, 0.55f),
                new Vector3(3.9f, 0.45f, 2.0f), PrimitiveBuilder.MatHex(0x2F9E44));
            PrimitiveBuilder.Box(fall, "FallSheet", new Vector3(0f, 2.1f, -0.25f),
                new Vector3(1.55f, 4.2f, 0.18f),
                MaterialLibrary.GetTransparent(new Color(0.45f, 0.85f, 1f, 0.62f), 0.55f),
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
            switch (variant)
            {
                case 0:
                    PyramidProp(t, new Vector3(-10.5f, 0f, -2f), 5.2f);
                    PyramidProp(t, new Vector3(11f, 0f, 5f), 3.8f);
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
                    PyramidProp(t, new Vector3(10.5f, 0f, -3f), 4.4f);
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
            PrimitiveBuilder.Pyramid(pyramid, "PyramidBody", new Vector3(0f, size * 0.36f, 0f),
                new Vector3(size, size * 0.72f, size), PrimitiveBuilder.MatHex(0xD9A44A));
            PrimitiveBuilder.Pyramid(pyramid, "PyramidCap", new Vector3(0f, size * 0.70f, 0f),
                new Vector3(size * 0.22f, size * 0.17f, size * 0.22f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f));
            PrimitiveBuilder.Box(pyramid, "PyramidDoor", new Vector3(0f, size * 0.14f, -size * 0.40f),
                new Vector3(size * 0.16f, size * 0.28f, 0.08f),
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0x14B8A6), 0.9f), Vector3.zero, false);
        }

        private static void PalmTree(Transform parent, Vector3 pos, float scale, System.Random rng)
        {
            Transform palm = PrimitiveBuilder.Group(parent, "PalmTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            palm.localScale = Vector3.one * scale;
            Material trunk = PrimitiveBuilder.MatHex(0x8B5E34);
            // Tronc courbé en segments.
            Vector3 point = Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Cylinder(palm, "TrunkSegment", point + new Vector3(i * 0.10f, 0.45f, 0f),
                    0.15f - i * 0.018f, 0.95f, trunk, new Vector3(0f, 0f, -11f));
                point += new Vector3(0.20f, 0.88f, 0f);
            }
            Vector3 crown = point + new Vector3(0.05f, 0.25f, 0f);
            Material leaf = PrimitiveBuilder.MatHex(0x1F9D66);
            for (int i = 0; i < 7; i++)
            {
                float angle = i / 7f * Mathf.PI * 2f;
                PrimitiveBuilder.Sphere(palm, "Frond",
                    crown + new Vector3(Mathf.Cos(angle) * 0.95f, 0.22f, Mathf.Sin(angle) * 0.95f),
                    new Vector3(1.9f, 0.14f, 0.42f), leaf,
                    new Vector3(0f, -angle * Mathf.Rad2Deg, -16f), false);
            }
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(palm, "Coconut",
                    crown + new Vector3((i - 1) * 0.20f, -0.18f, 0.10f), 0.20f, trunk, Vector3.zero, false);
            }
        }

        // ---------- particules ambiantes légères (mobile friendly) ----------
        private static void BuildAmbientParticles(Transform parent, TrackId track)
        {
            GameObject go = new GameObject("AmbientParticles");
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            Color color;
            Vector3 velocity;
            float rate, sizeMin, sizeMax, lifetime;
            int maxParticles;
            switch (track)
            {
                case TrackId.NeonCity: // étincelles montantes
                    color = new Color(0.45f, 0.85f, 1f, 0.85f);
                    velocity = new Vector3(0f, 0.85f, 0f);
                    rate = 10f; sizeMin = 0.035f; sizeMax = 0.09f; lifetime = 4.5f; maxParticles = 55;
                    break;
                case TrackId.Jungle: // pollen doré flottant
                    color = new Color(1f, 0.88f, 0.45f, 0.80f);
                    velocity = new Vector3(0.18f, -0.22f, 0f);
                    rate = 8f; sizeMin = 0.04f; sizeMax = 0.10f; lifetime = 6f; maxParticles = 50;
                    break;
                case TrackId.GoldenDesert: // poussière de sable
                    color = new Color(1f, 0.82f, 0.50f, 0.55f);
                    velocity = new Vector3(1.15f, 0.10f, 0f);
                    rate = 12f; sizeMin = 0.05f; sizeMax = 0.13f; lifetime = 5f; maxParticles = 60;
                    break;
                default: // neige douce
                    color = new Color(1f, 1f, 1f, 0.92f);
                    velocity = new Vector3(0.35f, -0.85f, 0f);
                    rate = 16f; sizeMin = 0.05f; sizeMax = 0.14f; lifetime = 7f; maxParticles = 75;
                    break;
            }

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

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, 3.6f, 0f);
            shape.scale = new Vector3(17f, 7.2f, SegmentLength);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(velocity.x - 0.25f, velocity.x + 0.25f);
            vel.y = new ParticleSystem.MinMaxCurve(velocity.y - 0.15f, velocity.y + 0.15f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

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
                    new GradientAlphaKey(1f, 0.18f),
                    new GradientAlphaKey(1f, 0.82f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorModule.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialLibrary.GetParticle();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }
}
