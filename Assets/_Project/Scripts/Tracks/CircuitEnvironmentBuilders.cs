using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Décors signatures des circuits V2.0 (forêt enchantée, île tropicale,
    /// royaume volcanique, montagnes fantastiques) + signatures ajoutées aux
    /// circuits existants (véhicules volants de la ville futuriste, pont
    /// suspendu de la jungle, temple du désert). Même contrat que les autres
    /// builders : segment 20 u, origine centre, sol y=0, voies x=-2,2/0/+2,2,
    /// décors latéraux hors piste (|x| >= 4,3), fusion statique ensuite,
    /// groupes animés préfixés Anim_, arrière-plan préfixé Far_ (culling).
    /// </summary>
    public static partial class TrackEnvironmentFactory
    {
        // =====================================================================
        // FORÊT ENCHANTÉE — champignons lumineux, brume, arbres géants
        // =====================================================================
        private static void BuildEnchantedForestProps(Transform t, int variant, System.Random rng)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                GiantTree(t, new Vector3(side * 7.6f, 0f, -6.5f), 1.25f, rng);
                GiantTree(t, new Vector3(side * 8.8f, 0f, 4.5f), 1.55f, rng);
                GiantTree(t, new Vector3(side * 6.2f, 0f, 8.5f), 0.95f, rng);
                // Champignons lumineux le long de la piste (guide visuel).
                for (int i = 0; i < 3; i++)
                {
                    float z = -7.5f + i * 7f + (float)rng.NextDouble() * 1.6f;
                    GlowMushroom(t, new Vector3(side * 4.75f, 0f, z),
                        0.75f + (float)rng.NextDouble() * 0.55f,
                        i % 3 == 0 ? 0xB388FF : i % 3 == 1 ? 0x4FE3C1 : 0xFF8FD8);
                }
                // Cristaux magiques + buissons sombres.
                for (int i = 0; i < 3; i++)
                {
                    float z = -5f + i * 6f;
                    PrimitiveBuilder.Cone(t, "MagicCrystal",
                        new Vector3(side * 5.5f, 0.55f, z), 0.30f, 1.15f,
                        MaterialLibrary.GetTransparent(new Color(0.55f, 0.95f, 0.85f, 0.75f), 0.9f),
                        new Vector3(0f, 0f, side * -10f), false);
                    PrimitiveBuilder.Sphere(t, "DarkBush",
                        new Vector3(side * 4.9f, 0.30f, z + 2.6f),
                        new Vector3(1.15f, 0.70f, 0.95f),
                        PrimitiveBuilder.MatHex(0x1E4D33), Vector3.zero, false);
                }
                // Lanternes lucioles suspendues.
                Transform lantern = PrimitiveBuilder.Group(t, "Anim_FireflyLantern",
                    new Vector3(side * 4.45f, 2.55f, variant % 2 == 0 ? -1f : 5f));
                PrimitiveBuilder.Cylinder(lantern, "LanternString", new Vector3(0f, 0.55f, 0f),
                    0.025f, 1.1f, PrimitiveBuilder.MatHex(0x2A3D2E), Vector3.zero, false);
                PrimitiveBuilder.Sphere(lantern, "LanternOrb", Vector3.zero, 0.42f,
                    MaterialLibrary.GetPulsing(DesignSystem.Hex(0xB6FF8A), side, 1.9f, 1.7f, 0.35f),
                    Vector3.zero, false);
                RegisterAnim(lantern, EnvironmentAnimMode.SwayX, side * 1.3f, 0.9f, 0.8f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                FernCluster(t, new Vector3(side * 4.80f, 0f, -2.2f), 1.05f, side * 0.6f);
                BushCluster(t, new Vector3(side * 5.7f, 0f, 6.4f), 1.1f,
                    0x14402A, 0x2F9E6B, side * 1.1f);
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Disc(t, "GlowPathStone",
                        new Vector3(side * 4.55f, 0.025f, -6f + i * 6f),
                        0.42f, 0.05f,
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0x7CF2C8),
                            i * 0.3f + side, 1.15f, 1.6f, 0.35f));
                FogBank(t, new Vector3(side * 8.5f, 0.8f, variant % 2 == 0 ? 3f : -3f),
                    new Vector3(6f, 1.4f, 3.6f),
                    new Color(0.55f, 0.95f, 0.80f), 0.15f);
            }
            // Arrière-plan : canopée lointaine + lune.
            Transform far = PrimitiveBuilder.Group(t, "Far_Background", Vector3.zero);
            GiantTree(far, new Vector3(-14.5f, 0f, -2f), 2.6f, rng);
            GiantTree(far, new Vector3(14.5f, 0f, 5f), 2.9f, rng);
            PrimitiveBuilder.Sphere(far, "Moon", new Vector3(-9f, 13f, 14f), 3.2f,
                MaterialLibrary.Get(DesignSystem.Hex(0xE8FFF2), 1.1f), Vector3.zero, false);

            switch (variant)
            {
                case 0: // Arche de racines au-dessus de la piste
                {
                    Transform arch = PrimitiveBuilder.Group(t, "RootArch", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Cylinder(arch, "RootPost",
                            new Vector3(side * 4.5f, 2.1f, 0f), 0.34f, 4.2f,
                            MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x4A3524)),
                            new Vector3(0f, 0f, side * 7f));
                        GlowMushroom(arch, new Vector3(side * 4.9f, 0f, 0.9f), 0.8f, 0x4FE3C1);
                    }
                    PrimitiveBuilder.Cylinder(arch, "RootBeam", new Vector3(0f, 4.35f, 0f),
                        0.30f, 9.6f, MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x4A3524)),
                        new Vector3(0f, 0f, 90f));
                    for (int i = 0; i < 7; i++)
                    {
                        float x = -3.6f + i * 1.2f;
                        PrimitiveBuilder.Sphere(arch, "ArchLeaf", new Vector3(x, 4.55f, 0f),
                            0.72f, PrimitiveBuilder.MatHex(i % 2 == 0 ? 0x2F9E6B : 0x37D995),
                            Vector3.zero, false);
                        PrimitiveBuilder.Sphere(arch, "ArchGlow", new Vector3(x, 3.95f, -0.25f),
                            0.17f, MaterialLibrary.GetPulsing(
                                DesignSystem.Hex(0xB6FF8A), i * 0.22f, 2f),
                            Vector3.zero, false);
                    }
                    break;
                }
                case 1: // Champignon géant + maisonnette
                    GlowMushroom(t, new Vector3(-8.4f, 0f, 1f), 3.1f, 0xB388FF);
                    FairyHouse(t, new Vector3(7.8f, 0f, -2f), 1);
                    break;
                case 2: // Étang magique + nénuphars lumineux
                    PrimitiveBuilder.Disc(t, "MagicPond", new Vector3(-7.2f, 0.04f, 0f), 2.6f, 0.07f,
                        MaterialLibrary.GetTransparent(new Color(0.20f, 0.85f, 0.80f, 0.85f), 0.7f));
                    for (int i = 0; i < 5; i++)
                        PrimitiveBuilder.Disc(t, "LilyPad",
                            new Vector3(-7.2f + (i % 3 - 1) * 1.1f, 0.10f, (i / 3 - 0.5f) * 1.8f),
                            0.42f, 0.05f, PrimitiveBuilder.MatHex(0x2F9E6B));
                    GlowMushroom(t, new Vector3(8.2f, 0f, 2f), 2.4f, 0xFF8FD8);
                    break;
                default: // Cercle de champignons + pierre runique
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i / 6f * Mathf.PI * 2f;
                        GlowMushroom(t, new Vector3(7.6f + Mathf.Cos(angle) * 1.7f, 0f,
                            Mathf.Sin(angle) * 1.7f), 0.85f, 0x4FE3C1);
                    }
                    PrimitiveBuilder.Box(t, "RuneStone", new Vector3(-7.4f, 1.15f, 0f),
                        new Vector3(1.1f, 2.3f, 0.55f), PrimitiveBuilder.MatHex(0x5A6B62),
                        new Vector3(0f, 18f, 4f));
                    PrimitiveBuilder.Star(t, "RuneStar", new Vector3(-7.15f, 1.45f, -0.32f), 0.55f,
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0x7CF2C8), 0.4f, 1.8f),
                        new Vector3(0f, 18f, 0f), false);
                    break;
            }
        }

        private static void GiantTree(Transform parent, Vector3 pos, float scale, System.Random rng)
        {
            Transform tree = PrimitiveBuilder.Group(parent, "GiantTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            tree.localScale = Vector3.one * scale;
            Material bark = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x4A3524));
            PrimitiveBuilder.Cylinder(tree, "Trunk", new Vector3(0f, 2.2f, 0f), 0.55f, 4.4f, bark,
                new Vector3(0f, 0f, 3f));
            for (int i = 0; i < 3; i++)
            {
                float angle = i / 3f * Mathf.PI * 2f;
                PrimitiveBuilder.Cylinder(tree, "Root",
                    new Vector3(Mathf.Cos(angle) * 0.75f, 0.28f, Mathf.Sin(angle) * 0.75f),
                    0.20f, 1.5f, bark, new Vector3(Mathf.Sin(angle) * 62f, 0f, -Mathf.Cos(angle) * 62f),
                    false);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + 0.35f;
                PrimitiveBuilder.CapsuleBetween(tree, "GiantBranch",
                    new Vector3(0f, 3.85f, 0f),
                    new Vector3(Mathf.Cos(a) * 1.65f, 5.05f + (i % 2) * 0.55f,
                        Mathf.Sin(a) * 1.65f), 0.34f, bark, false);
            }
            Material leaf = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x1E7A4A));
            Material leafLight = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F9E6B));
            Material leafBright = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x37D995));
            PrimitiveBuilder.Sphere(tree, "Canopy", new Vector3(0f, 5.4f, 0f),
                new Vector3(4.25f, 2.65f, 4.25f), leaf);
            PrimitiveBuilder.Sphere(tree, "CanopyTop", new Vector3(0.7f, 6.6f, 0.3f),
                new Vector3(2.9f, 2.0f, 2.9f), leafLight);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.22f;
                float r = i % 2 == 0 ? 1.82f : 1.42f;
                SmallSphere(tree, "GiantCanopyCluster",
                    new Vector3(Mathf.Cos(a) * r, 5.05f + (i % 3) * 0.58f,
                        Mathf.Sin(a) * r),
                    new Vector3(1.85f, 1.22f, 1.85f),
                    i % 3 == 0 ? leafBright : i % 2 == 0 ? leafLight : leaf,
                    new Vector3(0f, -a * Mathf.Rad2Deg, i % 2 == 0 ? -7f : 7f), true);
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = i / 4f * Mathf.PI * 2f + 0.4f;
                PrimitiveBuilder.Sphere(tree, "GlowFruit",
                    new Vector3(Mathf.Cos(angle) * 1.8f, 4.6f, Mathf.Sin(angle) * 1.8f), 0.26f,
                    MaterialLibrary.GetPulsing(DesignSystem.Hex(0xB6FF8A), i * 0.3f, 1.8f),
                    Vector3.zero, false);
            }
        }

        private static void GlowMushroom(Transform parent, Vector3 pos, float scale, int capHex)
        {
            Transform mushroom = PrimitiveBuilder.Group(parent, "GlowMushroom", pos);
            mushroom.localScale = Vector3.one * scale;
            PrimitiveBuilder.Cylinder(mushroom, "Stem", new Vector3(0f, 0.45f, 0f), 0.26f, 0.9f,
                PrimitiveBuilder.MatHex(0xF2E8D8));
            PrimitiveBuilder.Sphere(mushroom, "Cap", new Vector3(0f, 0.98f, 0f),
                new Vector3(1.55f, 0.72f, 1.55f),
                MaterialLibrary.GetPulsing(DesignSystem.Hex(capHex), pos.z * 0.11f, 1.55f, 1.5f, 0.30f));
            for (int i = 0; i < 4; i++)
            {
                float angle = i / 4f * Mathf.PI * 2f + 0.5f;
                PrimitiveBuilder.Sphere(mushroom, "CapSpot",
                    new Vector3(Mathf.Cos(angle) * 0.48f, 1.22f, Mathf.Sin(angle) * 0.48f), 0.20f,
                    MaterialLibrary.Get(DesignSystem.SoftWhite, 1.1f), Vector3.zero, false);
            }
            PrimitiveBuilder.Torus(mushroom, "CapGills", new Vector3(0f, 0.82f, 0f),
                0.62f, 0.10f, PrimitiveBuilder.MatHex(0xFFF3D6),
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Torus(mushroom, "StemRing", new Vector3(0f, 0.52f, 0f),
                0.29f, 0.06f, PrimitiveBuilder.MatHex(0xD9C8A8),
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Disc(mushroom, "GlowPool", new Vector3(0f, 0.03f, 0f), 1.05f, 0.03f,
                MaterialLibrary.GetTransparent(
                    new Color(0.45f, 1f, 0.80f, 0.20f), 0.7f));
        }

        private static void FairyHouse(Transform parent, Vector3 pos, int side)
        {
            Transform house = PrimitiveBuilder.Group(parent, "FairyHouse", pos,
                new Vector3(0f, side * 90f, 0f));
            PrimitiveBuilder.Cylinder(house, "HouseTrunk", new Vector3(0f, 1.1f, 0f), 1.05f, 2.2f,
                MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)));
            PrimitiveBuilder.Cone(house, "HouseRoof", new Vector3(0f, 2.95f, 0f), 1.65f, 1.5f,
                PrimitiveBuilder.MatHex(0x2F9E6B));
            PrimitiveBuilder.Box(house, "HouseDoor", new Vector3(0f, 0.75f, -1.02f),
                new Vector3(0.62f, 1.35f, 0.08f), PrimitiveBuilder.MatHex(0x4A3524),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(house, "HouseWindow", new Vector3(0.55f, 1.55f, -0.92f), 0.42f,
                MaterialLibrary.Get(DesignSystem.Hex(0xFFE9A8), 1.8f), Vector3.zero, false);
            PrimitiveBuilder.Torus(house, "DoorFrame", new Vector3(0f, 0.82f, -1.04f),
                0.38f, 0.06f, MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x4A3524)),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(house, "WindowGlow", new Vector3(0.55f, 1.55f, -1.02f),
                0.62f, MaterialLibrary.GetTransparent(
                    new Color(1f, 0.85f, 0.45f, 0.16f), 0.9f), Vector3.zero, false);
            FernCluster(house, new Vector3(-1.15f, 0f, -0.85f), 0.85f, 0.4f);
            PrimitiveBuilder.Star(house, "HouseStar", new Vector3(0f, 3.95f, 0f), 0.5f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1f));
        }

        // =====================================================================
        // ÎLE TROPICALE — plages, océan, palmiers, port
        // =====================================================================
        private static void BuildTropicalIslandProps(Transform t, int variant, System.Random rng)
        {
            // Océan des deux côtés de la piste (plage au centre).
            Material ocean = MaterialLibrary.GetTransparent(
                new Color(0.08f, 0.62f, 0.85f, 0.92f), 0.35f);
            Material foam = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "Ocean", new Vector3(side * 13.5f, -0.16f, 0f),
                    new Vector3(15f, 0.22f, SegmentLength), ocean, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "FoamEdge", new Vector3(side * 6.15f, -0.02f, 0f),
                    new Vector3(0.55f, 0.10f, SegmentLength), foam, Vector3.zero, false);
                PalmTree(t, new Vector3(side * 5.4f, 0f, -6f), 1.05f, rng);
                PalmTree(t, new Vector3(side * 5.8f, 0f, 4.5f), 0.9f, rng);
                // Parasol + serviette de plage.
                Transform umbrella = PrimitiveBuilder.Group(t, "BeachUmbrella",
                    new Vector3(side * 5.1f, 0f, variant % 2 == 0 ? 0.5f : -2.5f));
                PrimitiveBuilder.Cylinder(umbrella, "UmbrellaPole", new Vector3(0f, 0.95f, 0f),
                    0.045f, 1.9f, PrimitiveBuilder.MatHex(0xF2E8D8),
                    new Vector3(0f, 0f, side * 9f), false);
                PrimitiveBuilder.Cone(umbrella, "UmbrellaTop", new Vector3(side * 0.30f, 2.0f, 0f),
                    1.25f, 0.55f, PrimitiveBuilder.MatHex(side < 0 ? 0xFF7A59 : 0x14B8A6));
                PrimitiveBuilder.Box(umbrella, "BeachTowel", new Vector3(0f, 0.04f, 0.9f),
                    new Vector3(1.1f, 0.06f, 1.9f),
                    PrimitiveBuilder.MatHex(side < 0 ? 0xFFD166 : 0x4FC3F7),
                    new Vector3(0f, side * 14f, 0f), false);
                // Coquillages / étoiles de mer près de la piste.
                PrimitiveBuilder.Star(t, "Starfish", new Vector3(side * 4.55f, 0.10f, -3f),
                    0.42f, PrimitiveBuilder.MatHex(0xFF9F6B), new Vector3(-90f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(t, "Shell", new Vector3(side * 4.6f, 0.09f, 6.5f),
                    new Vector3(0.34f, 0.18f, 0.30f), PrimitiveBuilder.MatHex(0xFFD9E8),
                    Vector3.zero, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                // Crêtes de vagues + festons d'écume sur l'océan.
                for (int i = 0; i < 4; i++)
                {
                    float wz = -7.5f + i * 5f + (variant % 2) * 1.2f;
                    SmallSphere(t, "WaveCrest",
                        new Vector3(side * (8.6f + (i % 2) * 2.4f), 0.02f, wz),
                        new Vector3(2.6f, 0.34f, 0.62f),
                        MaterialLibrary.GetTransparent(
                            new Color(0.75f, 0.96f, 1f, 0.55f), 0.5f),
                        new Vector3(0f, side * 8f, 0f), false);
                    SmallSphere(t, "FoamScallop",
                        new Vector3(side * 6.35f, 0.03f, wz + 1.6f),
                        new Vector3(0.85f, 0.16f, 1.35f), foam,
                        Vector3.zero, false);
                }
                GrassTuft(t, new Vector3(side * 4.85f, 0f, -0.8f), 0.9f,
                    PrimitiveBuilder.Hex(0x7FB069), side * 0.7f);
                GrassTuft(t, new Vector3(side * 5.05f, 0f, 7.6f), 0.8f,
                    PrimitiveBuilder.Hex(0x4E9E5A), side * 1.8f);
            }
            // Soleil + nuages d'arrière-plan.
            Transform far = PrimitiveBuilder.Group(t, "Far_Background", Vector3.zero);
            PrimitiveBuilder.Sphere(far, "Sun", new Vector3(10f, 13.5f, 15f), 3.6f,
                MaterialLibrary.Get(DesignSystem.Hex(0xFFE9A8), 1.6f), Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                Transform cloud = PrimitiveBuilder.Group(far, "Anim_Cloud",
                    new Vector3(-11f + i * 10f, 11.5f + i * 0.8f, 13f));
                PrimitiveBuilder.Sphere(cloud, "CloudPuff", Vector3.zero,
                    new Vector3(4.6f, 1.5f, 2.2f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(cloud, "CloudPuffTop", new Vector3(0.8f, 0.55f, 0f),
                    new Vector3(2.8f, 1.3f, 1.9f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                RegisterAnim(cloud, EnvironmentAnimMode.BobY, i * 1.7f, 0.55f, 0.35f);
            }

            switch (variant)
            {
                case 0: // Phare du port
                    Lighthouse(t, new Vector3(-8.6f, 0f, 1f));
                    HarborCrates(t, new Vector3(6.4f, 0f, -2f), rng);
                    break;
                case 1: // Bateau à voile sur l'océan
                    SailBoat(t, new Vector3(10.5f, 0f, 0f), -1);
                    SailBoat(t, new Vector3(-11.5f, 0f, 6f), 1);
                    break;
                case 2: // Jetée du port + tonneaux
                    Pier(t, 1);
                    HarborCrates(t, new Vector3(-6.4f, 0f, 2f), rng);
                    break;
                default: // Cabane de plage + surf
                    BeachHut(t, new Vector3(7.6f, 0f, 0f), 1);
                    Lighthouse(t, new Vector3(-10.5f, 0f, 6f));
                    break;
            }
        }

        private static void Lighthouse(Transform parent, Vector3 pos)
        {
            Transform light = PrimitiveBuilder.Group(parent, "Lighthouse", pos);
            PrimitiveBuilder.Cylinder(light, "TowerBase", new Vector3(0f, 1.5f, 0f), 1.05f, 3f,
                PrimitiveBuilder.Mat(DesignSystem.SoftWhite));
            PrimitiveBuilder.Cylinder(light, "TowerStripe", new Vector3(0f, 2.6f, 0f), 0.94f, 1.15f,
                PrimitiveBuilder.MatHex(0xE63946));
            PrimitiveBuilder.Cylinder(light, "TowerTop", new Vector3(0f, 4.15f, 0f), 0.82f, 2f,
                PrimitiveBuilder.Mat(DesignSystem.SoftWhite));
            PrimitiveBuilder.Cylinder(light, "LampRoom", new Vector3(0f, 5.55f, 0f), 0.62f, 0.85f,
                MaterialLibrary.Get(DesignSystem.Hex(0xFFE9A8), 2f), Vector3.zero, false);
            PrimitiveBuilder.Torus(light, "GalleryRail", new Vector3(0f, 5.18f, 0f),
                0.78f, 0.045f, PrimitiveBuilder.MatHex(0x232B4D),
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Cylinder(light, "GalleryDeck", new Vector3(0f, 5.02f, 0f),
                0.82f, 0.12f, PrimitiveBuilder.MatHex(0x232B4D), Vector3.zero, false);
            PrimitiveBuilder.Box(light, "LighthouseDoor", new Vector3(0f, 0.75f, -1.02f),
                new Vector3(0.55f, 1.45f, 0.08f), PrimitiveBuilder.MatHex(0x7C2D3E),
                Vector3.zero, false);
            for (int i = 0; i < 2; i++)
                PrimitiveBuilder.Box(light, "LighthouseWindow",
                    new Vector3(0f, 2.15f + i * 1.85f, -0.92f + i * 0.10f),
                    new Vector3(0.36f, 0.52f, 0.07f),
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFE9A8), 1.6f),
                    Vector3.zero, false);
            Rock3D(light, new Vector3(1.25f, -0.1f, -0.5f),
                new Vector3(1.5f, 0.95f, 1.3f),
                MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x8A8FA3)),
                MaterialLibrary.GetSand(PrimitiveBuilder.Hex(0xF0D9A0)), 1.1f);
            PrimitiveBuilder.Cone(light, "LampRoof", new Vector3(0f, 6.45f, 0f), 0.95f, 0.95f,
                PrimitiveBuilder.MatHex(0xE63946));
            Transform beam = PrimitiveBuilder.Group(light, "Anim_LightBeam",
                new Vector3(0f, 5.55f, 0f));
            PrimitiveBuilder.Cone(beam, "Beam", new Vector3(3.4f, 0f, 0f), 1.15f, 6.8f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.92f, 0.60f, 0.20f), 1.2f),
                new Vector3(0f, 0f, 90f), false);
            RegisterAnim(beam, EnvironmentAnimMode.SpinY, 0f, 0.55f, 0.7f);
        }

        private static void SailBoat(Transform parent, Vector3 pos, int side)
        {
            Transform boat = PrimitiveBuilder.Group(parent, "Anim_SailBoat", pos,
                new Vector3(0f, side * 24f, 0f));
            PrimitiveBuilder.Box(boat, "Hull", new Vector3(0f, 0.35f, 0f),
                new Vector3(1.5f, 0.7f, 4.2f), PrimitiveBuilder.MatHex(0xE63946));
            PrimitiveBuilder.Wedge(boat, "Bow", new Vector3(0f, 0.35f, 2.7f),
                new Vector3(1.5f, 0.7f, 1.4f), PrimitiveBuilder.MatHex(0xE63946));
            PrimitiveBuilder.Cylinder(boat, "Mast", new Vector3(0f, 2.6f, 0.2f), 0.07f, 4.4f,
                MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34)), Vector3.zero, false);
            PrimitiveBuilder.Wedge(boat, "Sail", new Vector3(0.45f, 2.9f, -0.55f),
                new Vector3(0.08f, 3.4f, 2.4f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            PrimitiveBuilder.Box(boat, "SailStripe", new Vector3(0.50f, 2.0f, -0.55f),
                new Vector3(0.05f, 0.5f, 2.0f), PrimitiveBuilder.MatHex(0x14B8A6),
                Vector3.zero, false);
            PrimitiveBuilder.Box(boat, "HullStripe", new Vector3(-0.77f, 0.52f, 0f),
                new Vector3(0.05f, 0.18f, 4.0f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f),
                Vector3.zero, false);
            Flag3D(boat, new Vector3(0f, 4.72f, 0.2f), side, 0.85f, 0.42f,
                PrimitiveBuilder.MatHex(0xFF7A59),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f));
            RegisterAnim(boat, EnvironmentAnimMode.BobY, pos.z, 1.5f, 0.55f);
        }

        private static void Pier(Transform parent, int side)
        {
            Transform pier = PrimitiveBuilder.Group(parent, "Pier",
                new Vector3(side * 8.6f, 0f, 0f));
            Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x9A6B3F));
            PrimitiveBuilder.Box(pier, "PierDeck", new Vector3(0f, 0.55f, 0f),
                new Vector3(5.6f, 0.22f, 2.4f), wood);
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                    PrimitiveBuilder.Cylinder(pier, "PierPost",
                        new Vector3(-2.4f + i * 1.6f, 0.05f, s * 1.0f), 0.13f, 1.15f, wood,
                        Vector3.zero, false);
            for (int i = 0; i < 3; i++)
                PrimitiveBuilder.Cylinder(pier, "Barrel",
                    new Vector3(-1.8f + i * 0.85f, 1.12f, 0.65f), 0.34f, 0.92f,
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0xB07A45)));
            PrimitiveBuilder.Torus(pier, "LifeRing", new Vector3(2.2f, 1.35f, -1.05f),
                0.42f, 0.14f, PrimitiveBuilder.MatHex(0xFF7A59));
        }

        private static void HarborCrates(Transform parent, Vector3 pos, System.Random rng)
        {
            Transform crates = PrimitiveBuilder.Group(parent, "HarborCrates", pos);
            int[] colors = { 0x14B8A6, 0xFFD166, 0x4FC3F7 };
            for (int i = 0; i < 3; i++)
                PrimitiveBuilder.Box(crates, "Crate",
                    new Vector3((i % 2) * 1.05f - 0.5f, 0.5f + (i / 2) * 1.0f, (float)rng.NextDouble() * 0.4f),
                    new Vector3(0.98f, 0.98f, 0.98f),
                    PrimitiveBuilder.MatHex(colors[i]), new Vector3(0f, i * 13f, 0f));
            PrimitiveBuilder.Cylinder(crates, "RopeCoil", new Vector3(1.35f, 0.16f, 0.7f),
                0.45f, 0.30f, PrimitiveBuilder.MatHex(0xD9B36A), Vector3.zero, false);
        }

        private static void BeachHut(Transform parent, Vector3 pos, int side)
        {
            Transform hut = PrimitiveBuilder.Group(parent, "BeachHut", pos,
                new Vector3(0f, side * 90f, 0f));
            PrimitiveBuilder.Box(hut, "HutBody", new Vector3(0f, 1.15f, 0f),
                new Vector3(2.8f, 2.3f, 2.4f), PrimitiveBuilder.MatHex(0xFFF3D6));
            PrimitiveBuilder.Pyramid(hut, "HutRoof", new Vector3(0f, 3.05f, 0f),
                new Vector3(3.6f, 1.6f, 3.2f), PrimitiveBuilder.MatHex(0xC98F3D));
            PrimitiveBuilder.Box(hut, "HutCounter", new Vector3(0f, 1.05f, -1.45f),
                new Vector3(2.5f, 0.18f, 0.7f),
                MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x9A6B3F)));
            PrimitiveBuilder.Box(hut, "HutWindow", new Vector3(0f, 1.75f, -1.22f),
                new Vector3(1.9f, 1.0f, 0.07f),
                MaterialLibrary.Get(DesignSystem.Hex(0xFFE9A8), 1.2f), Vector3.zero, false);
            PrimitiveBuilder.Box(hut, "HutSign", new Vector3(0f, 2.62f, -1.28f),
                new Vector3(1.9f, 0.42f, 0.08f), PrimitiveBuilder.MatHex(0x14B8A6),
                Vector3.zero, false);
            PrimitiveBuilder.Label(hut, "HutSignText", new Vector3(0f, 2.62f, -1.35f),
                "BEACH", DesignSystem.SoftWhite, 0.30f);
            StringLights(hut, new Vector3(-1.35f, 2.32f, -1.30f),
                new Vector3(1.35f, 2.32f, -1.30f), 7, 0.20f, 0.3f);
            // Planches de surf appuyées.
            for (int i = 0; i < 2; i++)
                PrimitiveBuilder.Capsule(hut, "Surfboard",
                    new Vector3(-1.75f + i * 0.55f, 1.05f, -0.9f), 0.52f, 2.3f,
                    PrimitiveBuilder.MatHex(i == 0 ? 0xFF7A59 : 0x14B8A6),
                    new Vector3(-12f, 0f, 6f), false);
        }

        // =====================================================================
        // ROYAUME VOLCANIQUE — lave, fumée, ponts dangereux
        // =====================================================================
        private static void BuildVolcanoProps(Transform t, int variant, System.Random rng)
        {
            Material basalt = PrimitiveBuilder.MatHex(0x3A2E35);
            Material basaltDark = PrimitiveBuilder.MatHex(0x241A20);
            Material lava = MaterialLibrary.Get(DesignSystem.Hex(0xFF5A1E), 1.9f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Rivière de lave latérale (émissive, bordure de basalte).
                PrimitiveBuilder.Box(t, "LavaRiver", new Vector3(side * 8.6f, -0.10f, 0f),
                    new Vector3(6.4f, 0.20f, SegmentLength), lava, Vector3.zero, false);
                PrimitiveBuilder.Box(t, "LavaCrust", new Vector3(side * 6.05f, 0.02f, 0f),
                    new Vector3(0.85f, 0.26f, SegmentLength), basaltDark, Vector3.zero, false);
                for (int i = 0; i < 3; i++)
                {
                    float z = -7f + i * 7f + (float)rng.NextDouble() * 1.5f;
                    // Rocher de basalte + fissure de lave.
                    Rock3D(t, new Vector3(side * 5.3f, 0f, z),
                        new Vector3(1.55f, 1.22f, 1.35f),
                        i % 2 == 0 ? basalt : basaltDark,
                        MaterialLibrary.Get(DesignSystem.Hex(0xFF7A2A), 0.85f),
                        z * 0.37f + side);
                    PrimitiveBuilder.Box(t, "LavaCrack",
                        new Vector3(side * 5.05f, 0.55f, z - 0.55f),
                        new Vector3(0.10f, 0.75f, 0.06f), lava,
                        new Vector3(0f, 0f, side * 24f), false);
                    // Fumerolle : colonne de fumée translucide.
                    Transform smoke = PrimitiveBuilder.Group(t, "Anim_SmokeVent",
                        new Vector3(side * 6.6f, 0f, z + 3.2f));
                    PrimitiveBuilder.Cone(smoke, "VentCone", new Vector3(0f, 0.5f, 0f),
                        0.85f, 1.05f, basaltDark);
                    PrimitiveBuilder.Sphere(smoke, "SmokePuff", new Vector3(0f, 1.9f, 0f),
                        new Vector3(1.25f, 1.7f, 1.25f),
                        MaterialLibrary.GetTransparent(new Color(0.55f, 0.52f, 0.55f, 0.34f), 0.15f),
                        Vector3.zero, false);
                    PrimitiveBuilder.Sphere(smoke, "SmokePuffTop", new Vector3(0.35f, 3.15f, 0f),
                        new Vector3(1.7f, 1.45f, 1.7f),
                        MaterialLibrary.GetTransparent(new Color(0.48f, 0.45f, 0.50f, 0.26f), 0.12f),
                        Vector3.zero, false);
                    RegisterAnim(smoke, EnvironmentAnimMode.BobY, z, 0.8f, 0.5f);
                }
                // Torches de lave près de la piste.
                Transform torch = PrimitiveBuilder.Group(t, "LavaTorch",
                    new Vector3(side * 4.45f, 0f, variant % 2 == 0 ? -3f : 4f));
                PrimitiveBuilder.Cylinder(torch, "TorchPost", new Vector3(0f, 0.95f, 0f),
                    0.08f, 1.9f, basaltDark);
                PrimitiveBuilder.Cone(torch, "TorchFlame", new Vector3(0f, 2.2f, 0f),
                    0.30f, 0.85f, MaterialLibrary.GetPulsing(
                        DesignSystem.Hex(0xFF7A2A), side, 2.1f, 2.2f, 0.4f), Vector3.zero, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float cz = -7.5f + i * 5f + (variant % 2) * 1.3f;
                    PrimitiveBuilder.RoundedBox(t, "LavaCrustPlate",
                        new Vector3(side * (7.6f + (i % 2) * 2.1f), 0.06f, cz),
                        new Vector3(1.7f, 0.16f, 2.3f), 0.07f,
                        i % 2 == 0 ? basalt : basaltDark,
                        new Vector3(0f, i * 23f, 0f), false);
                    GameObject pool = PrimitiveBuilder.Disc(t, "LavaGlowPool",
                        new Vector3(side * 5.15f, 0.02f, cz + 2.2f), 1.05f, 0.015f,
                        MaterialLibrary.GetTransparent(
                            new Color(1f, 0.42f, 0.14f, 0.20f), 0.8f));
                    MeshRenderer poolRenderer = pool.GetComponent<MeshRenderer>();
                    if (poolRenderer != null) poolRenderer.sortingOrder = 1;
                }
                // Orgues basaltiques : colonnes prismatiques groupées.
                for (int i = 0; i < 3; i++)
                    PrimitiveBuilder.Cylinder(t, "BasaltColumn",
                        new Vector3(side * (6.15f + i * 0.42f),
                            0.75f + i * 0.34f, variant % 2 == 0 ? 7.8f : -7.8f),
                        0.24f, 1.5f + i * 0.68f, basaltDark,
                        new Vector3(0f, i * 30f, side * 3f), false);
            }
            // Volcan d'arrière-plan + coulée.
            Transform far = PrimitiveBuilder.Group(t, "Far_Background", Vector3.zero);
            Transform volcano = PrimitiveBuilder.Group(far, "Volcano",
                new Vector3(variant % 2 == 0 ? -15f : 15f, 0f, 9f));
            PrimitiveBuilder.Cone(volcano, "VolcanoCone", new Vector3(0f, 5.2f, 0f),
                7.5f, 10.4f, basalt);
            PrimitiveBuilder.Cylinder(volcano, "Crater", new Vector3(0f, 10.35f, 0f),
                1.9f, 0.5f, lava, Vector3.zero, false);
            PrimitiveBuilder.Box(volcano, "LavaFlow", new Vector3(2.6f, 5.4f, -3.4f),
                new Vector3(1.15f, 9.2f, 0.35f), lava, new Vector3(18f, 0f, -16f), false);
            PrimitiveBuilder.Sphere(volcano, "VolcanoSmoke", new Vector3(0.8f, 12.6f, 0f),
                new Vector3(4.6f, 3.0f, 4.6f),
                MaterialLibrary.GetTransparent(new Color(0.45f, 0.42f, 0.48f, 0.32f), 0.1f),
                Vector3.zero, false);

            switch (variant)
            {
                case 0: // Pont dangereux au-dessus de la piste (planches + cordes)
                {
                    Transform bridge = PrimitiveBuilder.Group(t, "DangerBridge", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Box(bridge, "BridgePillar",
                            new Vector3(side * 4.6f, 2.3f, 0f), new Vector3(0.7f, 4.6f, 0.7f),
                            basaltDark);
                        PrimitiveBuilder.Cylinder(bridge, "BridgeRope",
                            new Vector3(side * 2.3f, 4.95f, 0f), 0.045f, 9.4f,
                            PrimitiveBuilder.MatHex(0x8B6B4A), new Vector3(0f, 0f, 90f), false);
                    }
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -4f + i * 1f;
                        float sag = 4.45f - (1f - Mathf.Abs(i - 4) / 4f) * 0.45f;
                        PrimitiveBuilder.Box(bridge, "BridgePlank",
                            new Vector3(x, sag, 0f), new Vector3(0.88f, 0.12f, 1.5f),
                            MaterialLibrary.GetWood(PrimitiveBuilder.Hex(
                                i == 4 ? 0x5A3A28 : 0x9A6B3F)),
                            new Vector3(0f, 0f, (i - 4) * 2.2f), false);
                    }
                    PrimitiveBuilder.Label(bridge, "BridgeSign", new Vector3(0f, 5.75f, -0.4f),
                        "⚠ LAVE", DesignSystem.Hex(0xFFB347), 0.42f);
                    break;
                }
                case 1: // Arche d'obsidienne
                {
                    Transform arch = PrimitiveBuilder.Group(t, "ObsidianArch", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Cone(arch, "ObsidianSpike",
                            new Vector3(side * 4.55f, 2.4f, 0f), 0.85f, 4.8f,
                            MaterialLibrary.GetGlossy(DesignSystem.Hex(0x1A1226), 0.35f),
                            new Vector3(0f, 0f, side * -6f));
                        PrimitiveBuilder.Sphere(arch, "ArchEmber",
                            new Vector3(side * 4.55f, 4.95f, -0.3f), 0.34f,
                            MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF7A2A), side, 2.2f),
                            Vector3.zero, false);
                    }
                    PrimitiveBuilder.Box(arch, "ArchLintel", new Vector3(0f, 4.75f, 0f),
                        new Vector3(9.8f, 0.55f, 0.8f), basaltDark);
                    PrimitiveBuilder.Box(arch, "ArchLavaLine", new Vector3(0f, 4.42f, -0.2f),
                        new Vector3(9.8f, 0.12f, 0.10f), lava, Vector3.zero, false);
                    break;
                }
                case 2: // Geyser de lave latéral
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Transform geyser = PrimitiveBuilder.Group(t, "Anim_LavaGeyser",
                            new Vector3(side * 7.4f, 0f, side < 0 ? -2f : 3f));
                        PrimitiveBuilder.Cone(geyser, "GeyserCone", new Vector3(0f, 0.65f, 0f),
                            1.25f, 1.35f, basalt);
                        PrimitiveBuilder.Cylinder(geyser, "GeyserJet", new Vector3(0f, 2.5f, 0f),
                            0.42f, 3.4f, lava, Vector3.zero, false);
                        PrimitiveBuilder.Sphere(geyser, "GeyserTop", new Vector3(0f, 4.35f, 0f),
                            1.05f, lava, Vector3.zero, false);
                        RegisterAnim(geyser, EnvironmentAnimMode.PulseScale, side * 2f, 0.8f, 0.9f);
                    }
                    break;
                default: // Statues de gardien de lave
                    LavaGuardian(t, new Vector3(-6.8f, 0f, 0f), -1);
                    LavaGuardian(t, new Vector3(6.8f, 0f, 0f), 1);
                    break;
            }
        }

        private static void LavaGuardian(Transform parent, Vector3 pos, int side)
        {
            Transform guardian = PrimitiveBuilder.Group(parent, "LavaGuardian", pos,
                new Vector3(0f, side * 90f, 0f));
            Material basalt = PrimitiveBuilder.MatHex(0x33262B);
            Material lava = MaterialLibrary.Get(DesignSystem.Hex(0xFF5A1E), 1.8f);
            PrimitiveBuilder.Box(guardian, "GuardianBase", new Vector3(0f, 0.35f, 0f),
                new Vector3(1.7f, 0.7f, 1.7f), basalt);
            PrimitiveBuilder.Box(guardian, "GuardianBody", new Vector3(0f, 1.75f, 0f),
                new Vector3(1.25f, 2.1f, 1.0f), basalt);
            PrimitiveBuilder.Box(guardian, "GuardianCore", new Vector3(0f, 1.85f, -0.53f),
                new Vector3(0.55f, 0.85f, 0.07f), lava, Vector3.zero, false);
            PrimitiveBuilder.Box(guardian, "GuardianHead", new Vector3(0f, 3.25f, 0f),
                new Vector3(0.95f, 0.9f, 0.9f), basalt);
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Sphere(guardian, "GuardianEye",
                    new Vector3(s * 0.24f, 3.35f, -0.47f), 0.17f, lava, Vector3.zero, false);
                PrimitiveBuilder.Cone(guardian, "GuardianHorn",
                    new Vector3(s * 0.55f, 3.95f, 0f), 0.16f, 0.75f, basalt,
                    new Vector3(0f, 0f, s * -22f), false);
                PrimitiveBuilder.Box(guardian, "GuardianCrack",
                    new Vector3(s * 0.38f, 2.15f, -0.52f),
                    new Vector3(0.08f, 1.15f, 0.05f), lava,
                    new Vector3(0f, 0f, s * 18f), false);
                PrimitiveBuilder.Box(guardian, "GuardianArm",
                    new Vector3(s * 0.85f, 1.85f, 0f), new Vector3(0.42f, 1.7f, 0.5f), basalt,
                    new Vector3(0f, 0f, s * 8f));
            }
        }

        // =====================================================================
        // MONTAGNES FANTASTIQUES — sommets, vallées, grottes
        // =====================================================================
        private static void BuildFantasyMountainProps(Transform t, int variant, System.Random rng)
        {
            Material rock = PrimitiveBuilder.MatHex(0x6E7A8A);
            Material rockDark = PrimitiveBuilder.MatHex(0x4E5A6E);
            Material pine = PrimitiveBuilder.MatHex(0x2E6B4A);
            for (int side = -1; side <= 1; side += 2)
            {
                // Flanc de montagne proche + pins d'altitude.
                PrimitiveBuilder.Cone(t, "MountainFlank",
                    new Vector3(side * 10.5f, 2.6f, -4f), 4.6f, 5.6f, rockDark);
                // V4 météo stricte : pas de neige hors glace/village —
                // sommet en roche cristalline pâle, pas un chapeau neigeux.
                PrimitiveBuilder.Cone(t, "MountainFlankCrystal",
                    new Vector3(side * 10.5f, 5.05f, -4f), 1.75f, 2.1f,
                    MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x9FD8E8), 0.35f),
                    Vector3.zero, false);
                for (int i = 0; i < 3; i++)
                {
                    float z = -7.5f + i * 7f;
                    AltitudePine(t, new Vector3(side * 5.6f, 0f, z),
                        0.95f + (float)rng.NextDouble() * 0.4f, pine);
                    Rock3D(t, new Vector3(side * 4.85f, 0f, z + 3.4f),
                        new Vector3(1.12f, 0.86f, 0.98f),
                        i % 2 == 0 ? rock : rockDark,
                        PrimitiveBuilder.MatHex(0x4E9E5A), // mousse, pas neige
                        z * 0.29f + side * 1.7f);
                }
                // Drapeaux de prière / bannières de sommet.
                Transform flags = PrimitiveBuilder.Group(t, "Anim_SummitFlags",
                    new Vector3(side * 4.5f, 0f, variant % 2 == 0 ? 1f : -5f));
                PrimitiveBuilder.Cylinder(flags, "FlagPole", new Vector3(0f, 1.7f, 0f),
                    0.05f, 3.4f, MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)),
                    Vector3.zero, false);
                int[] flagColors = { 0x4FC3F7, 0xFFD166, 0xFF7A59, 0x7CF2C8 };
                for (int i = 0; i < 4; i++)
                    Flag3D(flags, new Vector3(0f, 3.15f - i * 0.42f, 0f), side,
                        0.72f, 0.34f, PrimitiveBuilder.MatHex(flagColors[i]),
                        MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.45f));
                RegisterAnim(flags, EnvironmentAnimMode.SwayZ, side * 1.1f, 1.15f, 1.15f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                FogBank(t, new Vector3(side * 8.8f, 1.0f, variant % 2 == 0 ? -3f : 3.5f),
                    new Vector3(6.8f, 1.6f, 4f),
                    new Color(0.78f, 0.88f, 1f), 0.17f);
                GrassTuft(t, new Vector3(side * 4.80f, 0f, -0.6f), 0.9f,
                    PrimitiveBuilder.Hex(0x7FB069), side * 0.8f);
                FernCluster(t, new Vector3(side * 5.15f, 0f, 5.4f), 0.85f, side * 1.6f);
            }
            // Sommets lointains + rochers flottants fantastiques.
            Transform far = PrimitiveBuilder.Group(t, "Far_Background", Vector3.zero);
            // Sommets latéraux uniquement : un pic central boucherait la
            // vue de la piste (mur de brouillard).
            float[] peakX = { -17f, -11f, 11f, 17f };
            for (int i = 0; i < peakX.Length; i++)
            {
                float h = 10f + (i % 2) * 3.5f;
                PrimitiveBuilder.Cone(far, "FarPeak", new Vector3(peakX[i], h * 0.5f, 11f),
                    5.6f, h, rockDark);
                PrimitiveBuilder.Cone(far, "FarPeakCrystal", new Vector3(peakX[i], h - 1.5f, 11f),
                    1.85f, 3.1f,
                    MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x9FD8E8), 0.30f),
                    Vector3.zero, false);
            }
            for (int i = 0; i < 2; i++)
            {
                Transform floating = PrimitiveBuilder.Group(far, "Anim_FloatingRock",
                    new Vector3(i == 0 ? -9.5f : 9.5f, 7.6f + i * 1.2f, 6f));
                PrimitiveBuilder.Cone(floating, "FloatingIsland", Vector3.zero,
                    1.9f, 2.6f, rock, new Vector3(180f, 0f, 0f));
                PrimitiveBuilder.Disc(floating, "FloatingGrass", new Vector3(0f, 1.32f, 0f),
                    1.85f, 0.22f, PrimitiveBuilder.MatHex(0x4E9E5A));
                PrimitiveBuilder.Cone(floating, "FloatingPine", new Vector3(0.4f, 2.2f, 0f),
                    0.55f, 1.6f, pine, Vector3.zero, false);
                PrimitiveBuilder.Sphere(floating, "FloatingCrystal", new Vector3(-0.7f, 1.75f, 0.3f),
                    0.42f, MaterialLibrary.GetPulsing(DesignSystem.Hex(0x8FE3FF), i, 1.7f),
                    Vector3.zero, false);
                RegisterAnim(floating, EnvironmentAnimMode.BobY, i * 2.3f, 1.6f, 0.45f);
            }

            switch (variant)
            {
                case 0: // Grotte de cristal (arche rocheuse)
                {
                    Transform cave = PrimitiveBuilder.Group(t, "CrystalCave", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Box(cave, "CavePillar",
                            new Vector3(side * 4.7f, 2.4f, 0f), new Vector3(1.3f, 4.8f, 1.6f),
                            rockDark, new Vector3(0f, side * 8f, side * 4f));
                        PrimitiveBuilder.Cone(cave, "CaveCrystal",
                            new Vector3(side * 4.35f, 1.15f, -0.75f), 0.34f, 2.3f,
                            MaterialLibrary.GetTransparent(
                                new Color(0.55f, 0.90f, 1f, 0.80f), 1f),
                            new Vector3(0f, 0f, side * -12f), false);
                    }
                    PrimitiveBuilder.Box(cave, "CaveRoof", new Vector3(0f, 5.05f, 0f),
                        new Vector3(10.8f, 1.15f, 1.9f), rockDark);
                    for (int i = 0; i < 5; i++)
                        PrimitiveBuilder.Cone(cave, "Stalactite",
                            new Vector3(-3.4f + i * 1.7f, 4.15f, -0.3f), 0.24f, 0.95f,
                            rock, new Vector3(0f, 0f, 180f), false);
                    PrimitiveBuilder.Label(cave, "CaveSign", new Vector3(0f, 5.95f, -0.55f),
                        "GROTTE DE CRISTAL", DesignSystem.Hex(0x8FE3FF), 0.40f);
                    break;
                }
                case 1: // Cascade de vallée
                    MountainWaterfall(t, new Vector3(-8.8f, 0f, 0f), -1);
                    AltitudePine(t, new Vector3(7.4f, 0f, 2f), 1.5f, pine);
                    break;
                case 2: // Pont de pierre sur la vallée (arche)
                {
                    Transform bridge = PrimitiveBuilder.Group(t, "StoneBridge", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                        PrimitiveBuilder.Box(bridge, "BridgeTower",
                            new Vector3(side * 4.8f, 2.5f, 0f), new Vector3(1.1f, 5f, 1.4f), rock);
                    PrimitiveBuilder.Box(bridge, "BridgeDeck", new Vector3(0f, 5.25f, 0f),
                        new Vector3(10.8f, 0.65f, 1.7f), rock);
                    for (int i = 0; i < 7; i++)
                        PrimitiveBuilder.Box(bridge, "BridgeRailPost",
                            new Vector3(-4.2f + i * 1.4f, 5.95f, -0.72f),
                            new Vector3(0.16f, 0.85f, 0.16f), rockDark, Vector3.zero, false);
                    PrimitiveBuilder.Box(bridge, "BridgeRail", new Vector3(0f, 6.38f, -0.72f),
                        new Vector3(9.2f, 0.14f, 0.14f), rockDark, Vector3.zero, false);
                    break;
                }
                default: // Refuge d'altitude + télécabine
                    MountainRefuge(t, new Vector3(7.8f, 0f, -1f), 1);
                    Gondola(t, variant);
                    break;
            }
        }

        private static void AltitudePine(Transform parent, Vector3 pos, float scale, Material pine)
        {
            Transform tree = PrimitiveBuilder.Group(parent, "AltitudePine", pos,
                new Vector3(0f, pos.z * 23f + pos.x * 11f, 0f));
            tree.localScale = Vector3.one * scale;
            Material bark = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x5C3D24));
            Material pineDark = PrimitiveBuilder.MatHex(0x1E4D34);
            // V4 : mousse claire d'altitude, aucune neige (circuit non enneigé).
            Material moss = PrimitiveBuilder.MatHex(0x7FB069);
            PrimitiveBuilder.Cylinder(tree, "PineTrunk", new Vector3(0f, 0.72f, 0f), 0.18f, 1.45f,
                bark, new Vector3(0f, 0f, 2f));
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + 0.4f;
                PrimitiveBuilder.CapsuleBetween(tree, "AltitudeRoot",
                    new Vector3(Mathf.Cos(a) * 0.10f, 0.28f, Mathf.Sin(a) * 0.10f),
                    new Vector3(Mathf.Cos(a) * 0.62f, 0.02f, Mathf.Sin(a) * 0.62f),
                    0.17f, bark, false);
            }
            PrimitiveBuilder.Cone(tree, "PineTier1", new Vector3(0f, 1.9f, 0f), 1.08f, 1.9f,
                pineDark, new Vector3(0f, 18f, 1.5f));
            PrimitiveBuilder.Cone(tree, "PineTier2", new Vector3(0.05f, 2.95f, -0.03f), 0.80f, 1.6f,
                pine, new Vector3(1f, 43f, -2f));
            PrimitiveBuilder.Cone(tree, "PineTier3", new Vector3(-0.04f, 3.9f, 0.03f), 0.49f, 1.25f,
                pineDark, new Vector3(-1f, 71f, 2f));
            float[] tierY = { 1.42f, 2.42f, 3.34f };
            float[] tierR = { 0.98f, 0.76f, 0.50f };
            for (int tier = 0; tier < 3; tier++)
            {
                int count = 6 - tier;
                for (int i = 0; i < count; i++)
                {
                    float a = i / (float)count * Mathf.PI * 2f + tier * 0.55f;
                    Vector3 branchPos = new Vector3(
                        Mathf.Cos(a) * tierR[tier] * 0.72f,
                        tierY[tier] + ((i % 2) - 0.5f) * 0.10f,
                        Mathf.Sin(a) * tierR[tier] * 0.72f);
                    SmallSphere(tree, "AltitudeBranch", branchPos,
                        new Vector3(tierR[tier] * 0.92f, 0.36f - tier * 0.04f,
                            0.54f - tier * 0.05f),
                        (i + tier) % 2 == 0 ? pine : pineDark,
                        new Vector3(Mathf.Sin(a) * -13f, -a * Mathf.Rad2Deg,
                            Mathf.Cos(a) * 13f), true);
                    if ((i + tier) % 2 == 0)
                        SmallSphere(tree, "AltitudeBranchMoss",
                            branchPos + new Vector3(Mathf.Cos(a) * 0.15f, 0.18f,
                                Mathf.Sin(a) * 0.15f),
                            new Vector3(tierR[tier] * 0.56f, 0.13f, 0.34f), moss,
                            new Vector3(0f, -a * Mathf.Rad2Deg, 0f), false);
                }
            }
            PrimitiveBuilder.Cone(tree, "PineCrown", new Vector3(0f, 4.32f, 0f), 0.30f, 0.62f,
                pine, Vector3.zero, false);
            SmallSphere(tree, "AltitudeMossBase", new Vector3(0f, 0.04f, 0f),
                new Vector3(1.65f, 0.30f, 1.65f), moss, Vector3.zero, false);
        }

        private static void MountainWaterfall(Transform parent, Vector3 pos, int side)
        {
            Transform fall = PrimitiveBuilder.Group(parent, "MountainWaterfall", pos,
                new Vector3(0f, side * 90f, 0f));
            PrimitiveBuilder.Box(fall, "Cliff", new Vector3(0f, 2.9f, 0.8f),
                new Vector3(4.2f, 5.8f, 1.8f), PrimitiveBuilder.MatHex(0x4E5A6E));
            PrimitiveBuilder.Box(fall, "FallSheet", new Vector3(0f, 2.7f, -0.25f),
                new Vector3(1.8f, 5.4f, 0.18f),
                MaterialLibrary.GetTransparent(new Color(0.55f, 0.88f, 1f, 0.65f), 0.55f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(fall, "FallSheetInner", new Vector3(0.30f, 2.55f, -0.40f),
                new Vector3(0.80f, 5.1f, 0.10f),
                MaterialLibrary.GetTransparent(new Color(0.85f, 0.97f, 1f, 0.55f), 0.7f),
                Vector3.zero, false);
            Rock3D(fall, new Vector3(-2.15f, 0f, -0.4f),
                new Vector3(1.8f, 2.4f, 1.7f),
                MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0x4E5A6E)),
                PrimitiveBuilder.MatHex(0x4E9E5A), 1.7f);
            PrimitiveBuilder.Disc(fall, "FallPool", new Vector3(0f, 0.05f, -1.6f), 1.9f, 0.07f,
                MaterialLibrary.GetTransparent(new Color(0.30f, 0.75f, 0.95f, 0.85f), 0.45f));
            for (int i = 0; i < 5; i++)
                PrimitiveBuilder.Sphere(fall, "Foam", new Vector3(-0.85f + i * 0.42f, 0.18f, -0.65f),
                    0.40f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
        }

        private static void MountainRefuge(Transform parent, Vector3 pos, int side)
        {
            Transform refuge = PrimitiveBuilder.Group(parent, "MountainRefuge", pos,
                new Vector3(0f, side * 90f, 0f));
            PrimitiveBuilder.Box(refuge, "RefugeBody", new Vector3(0f, 1.25f, 0f),
                new Vector3(3.2f, 2.5f, 2.6f),
                MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34)));
            PrimitiveBuilder.Pyramid(refuge, "RefugeRoof", new Vector3(0f, 3.25f, 0f),
                new Vector3(4.0f, 1.7f, 3.4f), PrimitiveBuilder.MatHex(0x7C2D3E));
            PrimitiveBuilder.Box(refuge, "RefugeMossRoof", new Vector3(0f, 3.85f, 0f),
                new Vector3(2.2f, 0.28f, 1.9f), PrimitiveBuilder.MatHex(0x4E9E5A),
                Vector3.zero, false);
            PrimitiveBuilder.Box(refuge, "RefugeWindow", new Vector3(0.8f, 1.55f, -1.32f),
                new Vector3(0.85f, 0.85f, 0.07f),
                MaterialLibrary.Get(DesignSystem.Hex(0xFFE9A8), 1.7f), Vector3.zero, false);
            PrimitiveBuilder.Box(refuge, "RefugeDoor", new Vector3(-0.8f, 0.95f, -1.32f),
                new Vector3(0.8f, 1.9f, 0.07f), PrimitiveBuilder.MatHex(0x4A3524),
                Vector3.zero, false);
            PrimitiveBuilder.Box(refuge, "RefugeBalcony", new Vector3(0f, 1.02f, -1.62f),
                new Vector3(2.7f, 0.14f, 0.62f),
                MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)),
                Vector3.zero, false);
            for (int i = 0; i < 5; i++)
                PrimitiveBuilder.Box(refuge, "BalconyPost",
                    new Vector3(-1.2f + i * 0.6f, 1.38f, -1.88f),
                    new Vector3(0.09f, 0.62f, 0.09f),
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x4A3524)),
                    Vector3.zero, false);
            PrimitiveBuilder.Box(refuge, "RefugeSign", new Vector3(0f, 2.42f, -1.36f),
                new Vector3(1.7f, 0.40f, 0.08f), PrimitiveBuilder.MatHex(0x7C2D3E),
                Vector3.zero, false);
            PrimitiveBuilder.Label(refuge, "RefugeSignText", new Vector3(0f, 2.42f, -1.43f),
                "REFUGE", DesignSystem.SoftWhite, 0.27f);
            PrimitiveBuilder.Cylinder(refuge, "RefugeChimney", new Vector3(1.1f, 3.9f, 0.5f),
                0.22f, 1.1f, PrimitiveBuilder.MatHex(0x6E7A8A), Vector3.zero, false);
        }

        private static void Gondola(Transform parent, int variant)
        {
            // Câble + cabine qui traverse au-dessus de la piste.
            PrimitiveBuilder.Cylinder(parent, "GondolaCable", new Vector3(0f, 8.6f, -2f),
                0.035f, 26f, PrimitiveBuilder.MatHex(0x2A3444),
                new Vector3(0f, 0f, 90f), false);
            Transform cabin = PrimitiveBuilder.Group(parent, "Anim_Gondola",
                new Vector3(variant % 2 == 0 ? -6.5f : 6.5f, 7.15f, -2f));
            PrimitiveBuilder.Cylinder(cabin, "GondolaArm", new Vector3(0f, 0.95f, 0f),
                0.06f, 1.1f, PrimitiveBuilder.MatHex(0x2A3444), Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(cabin, "GondolaCabin", new Vector3(0f, 0f, 0f),
                new Vector3(1.7f, 1.55f, 1.7f), 0.22f, PrimitiveBuilder.MatHex(0xE63946));
            PrimitiveBuilder.Box(cabin, "GondolaWindow", new Vector3(0f, 0.28f, -0.87f),
                new Vector3(1.35f, 0.72f, 0.06f),
                MaterialLibrary.Get(DesignSystem.Hex(0xBFE9FF), 0.9f), Vector3.zero, false);
            RegisterAnim(cabin, EnvironmentAnimMode.SwayZ, 0.6f, 0.55f, 0.6f);
        }

        // =====================================================================
        // Signatures ajoutées aux circuits existants
        // =====================================================================

        /// <summary>Ville futuriste : véhicules volants entre les tours.</summary>
        private static void BuildFlyingVehicles(Transform t, int variant, System.Random rng)
        {
            for (int i = 0; i < 3; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                Transform vehicle = PrimitiveBuilder.Group(t, "Anim_FlyingVehicle",
                    new Vector3(side * (6.2f + i * 1.3f), 6.4f + i * 1.35f,
                        -7f + i * 6.5f + variant));
                Color body = i == 0 ? DesignSystem.Hex(0xFF4FD8)
                    : i == 1 ? DesignSystem.ElectricCyan : DesignSystem.PremiumGold;
                PrimitiveBuilder.Capsule(vehicle, "VehicleBody", Vector3.zero, 0.85f, 2.6f,
                    MaterialLibrary.GetGlossy(DesignSystem.Hex(0x232B4D), 0.4f),
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(vehicle, "VehicleCanopy", new Vector3(0f, 0.30f, 0.35f),
                    new Vector3(0.72f, 0.5f, 1.1f),
                    MaterialLibrary.GetTransparent(new Color(0.55f, 0.90f, 1f, 0.75f), 0.8f),
                    Vector3.zero, false);
                PrimitiveBuilder.Torus(vehicle, "VehicleRing", new Vector3(0f, 0f, -0.95f),
                    0.52f, 0.09f, MaterialLibrary.GetPulsing(body, i * 0.4f, 2f),
                    Vector3.zero, false);
                PrimitiveBuilder.Box(vehicle, "VehicleTrail", new Vector3(0f, -0.05f, -2.1f),
                    new Vector3(0.30f, 0.10f, 2.2f),
                    MaterialLibrary.GetTransparent(
                        new Color(body.r, body.g, body.b, 0.35f), 1f),
                    Vector3.zero, false);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    PrimitiveBuilder.Wedge(vehicle, "VehicleFin",
                        new Vector3(sx * 0.62f, 0.12f, -0.85f),
                        new Vector3(0.85f, 0.09f, 0.75f),
                        MaterialLibrary.GetGlossy(body, 0.35f),
                        new Vector3(0f, sx * 18f, sx * 10f), false);
                    SmallSphere(vehicle, "VehicleLight",
                        new Vector3(sx * 0.98f, 0.16f, -1.05f), 0.13f,
                        MaterialLibrary.GetPulsing(body, i * 0.4f + sx, 2.1f),
                        Vector3.zero, false);
                }
                RegisterAnim(vehicle, EnvironmentAnimMode.BobY, i * 2.1f, 1.15f, 0.85f);
            }
        }

        /// <summary>Jungle : pont suspendu au-dessus de la piste.</summary>
        private static void BuildJungleSuspensionBridge(Transform t)
        {
            Transform bridge = PrimitiveBuilder.Group(t, "SuspensionBridge", new Vector3(0f, 0f, 0f));
            Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34));
            Material rope = PrimitiveBuilder.MatHex(0x6B8E4E);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(bridge, "BridgeTrunk",
                    new Vector3(side * 4.7f, 2.6f, 0f), 0.34f, 5.2f,
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)),
                    new Vector3(0f, 0f, side * 5f));
                PrimitiveBuilder.Sphere(bridge, "BridgeCanopy",
                    new Vector3(side * 4.9f, 5.7f, 0f), new Vector3(2.2f, 1.5f, 2.2f),
                    PrimitiveBuilder.MatHex(0x2F9E44), Vector3.zero, false);
                for (int s = -1; s <= 1; s += 2)
                    PrimitiveBuilder.Cylinder(bridge, "BridgeRope",
                        new Vector3(0f, 5.15f, s * 0.75f), 0.045f, 9.8f, rope,
                        new Vector3(0f, 0f, 90f), false);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = -4f + i * 1f;
                float sag = 4.55f - (1f - Mathf.Abs(i - 4) / 4f) * 0.55f;
                PrimitiveBuilder.Box(bridge, "BridgePlank", new Vector3(x, sag, 0f),
                    new Vector3(0.9f, 0.12f, 1.7f), wood,
                    new Vector3(0f, 0f, (i - 4) * 2.6f), false);
                PrimitiveBuilder.Cylinder(bridge, "BridgeHanger",
                    new Vector3(x, sag + 0.42f, -0.75f), 0.03f, 0.85f, rope,
                    Vector3.zero, false);
                PrimitiveBuilder.Cylinder(bridge, "BridgeHanger",
                    new Vector3(x, sag + 0.42f, 0.75f), 0.03f, 0.85f, rope,
                    Vector3.zero, false);
                if (i % 2 == 0)
                {
                    SmallSphere(bridge, "BridgeLeaf",
                        new Vector3(x, sag + 0.78f, -0.78f),
                        new Vector3(0.55f, 0.34f, 0.42f),
                        MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x37D995)),
                        Vector3.zero, false);
                    SmallSphere(bridge, "BridgeFlower",
                        new Vector3(x + 0.28f, sag + 0.62f, -0.86f), 0.15f,
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF4FD8),
                            i * 0.2f, 1.7f), Vector3.zero, false);
                }
            }
        }

        /// <summary>Désert : temple doré à colonnes.</summary>
        private static void BuildDesertTemple(Transform t, Vector3 pos, int side)
        {
            Transform temple = PrimitiveBuilder.Group(t, "DesertTemple", pos,
                new Vector3(0f, side * 90f, 0f));
            Material stone = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xC9A86A));
            Material stoneDark = MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xA8843F));
            PrimitiveBuilder.Box(temple, "TempleBase", new Vector3(0f, 0.4f, 0f),
                new Vector3(5.2f, 0.8f, 4.2f), stoneDark);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.95f + i * 1.3f;
                PrimitiveBuilder.Cylinder(temple, "TempleColumn",
                    new Vector3(x, 2.35f, -1.55f), 0.34f, 3.1f, stone);
                PrimitiveBuilder.Box(temple, "ColumnCapital",
                    new Vector3(x, 4.05f, -1.55f), new Vector3(0.9f, 0.32f, 0.9f),
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.55f),
                    Vector3.zero, false);
            }
            for (int i = 0; i < 3; i++)
                PrimitiveBuilder.Box(temple, "TempleStep",
                    new Vector3(0f, 0.14f + i * 0.24f, -2.55f + i * 0.38f),
                    new Vector3(3.4f - i * 0.5f, 0.26f, 0.72f),
                    i % 2 == 0 ? stoneDark : stone, Vector3.zero, false);
            for (int i = 0; i < 4; i++)
                PrimitiveBuilder.Torus(temple, "ColumnRing",
                    new Vector3(-1.95f + i * 1.3f, 3.55f, -1.55f), 0.36f, 0.06f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.55f),
                    new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Box(temple, "TempleRoof", new Vector3(0f, 4.55f, 0f),
                new Vector3(5.6f, 0.65f, 4.5f), stone);
            PrimitiveBuilder.Pyramid(temple, "TemplePyramidTop", new Vector3(0f, 5.45f, 0f),
                new Vector3(2.6f, 1.2f, 2.6f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f));
            PrimitiveBuilder.Box(temple, "TempleDoor", new Vector3(0f, 1.95f, -1.15f),
                new Vector3(1.15f, 2.3f, 0.12f),
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0x14B8A6), 1.1f),
                Vector3.zero, false);
            PrimitiveBuilder.Star(temple, "TempleStar", new Vector3(0f, 4.55f, -2.32f), 0.7f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Cylinder(temple, "TempleTorch",
                    new Vector3(s * 2.9f, 1.0f, -1.9f), 0.09f, 2f,
                    PrimitiveBuilder.MatHex(0x8B5E34), Vector3.zero, false);
                PrimitiveBuilder.Cone(temple, "TempleFlame",
                    new Vector3(s * 2.9f, 2.35f, -1.9f), 0.26f, 0.7f,
                    MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF9F1C), s, 2f),
                    Vector3.zero, false);
            }
        }
    }
}
