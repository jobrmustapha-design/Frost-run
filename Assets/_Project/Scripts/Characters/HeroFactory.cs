using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Héros cartoon procéduraux (grosse tête, silhouette lisible de dos).
    /// PRIORITÉ : Niko / Père Noël, modèle le plus soigné.
    /// Zia, Kai, Amira : silhouettes distinctes mais plus simples,
    /// points d'extension documentés « à développer » (voir DecorateZia/Kai/Amira).
    /// Hauteur corps ≈ 1,65 unité, origine au sol, face +Z (caméra derrière, -Z).
    /// Hiérarchie : Hips > Torso, Head, ArmL/R > ForearmL/R, LegL/R > ShinL/R, Scarf/Accessory.
    /// Skins (skinIndex 0..2, bouclé) :
    ///  Niko  : 0 rouge/bleu/or · 1 bleu nuit/cyan/argent · 2 vert sapin/rouge/or
    ///  Zia   : 0 violet/cyan/rose · 1 rose/cyan/violet · 2 cyan/violet/or
    ///  Kai   : 0 vert/brun/or · 1 kaki/orange/brun · 2 pétrole/sable/or
    ///  Amira : 0 orange/or/teal · 1 teal/or/orange · 2 corail/jaune/teal
    /// </summary>
    public static class HeroFactory
    {
        private struct Palette
        {
            public Color Primary, Secondary, Accent, Hair, Pants, Shoes, Skin;
        }

        private struct Rig
        {
            public Transform Root, Hips, Head, ArmL, ArmR, ForearmL, ForearmR, LegL, LegR, ShinL, ShinR;
        }

        public static GameObject Create(HeroId hero, int skinIndex)
        {
            int skin = ((skinIndex % 3) + 3) % 3;
            Palette pal = GetPalette(hero, skin);
            GameObject root = new GameObject("Hero_" + GameCatalog.Hero(hero).DisplayName);
            Rig rig = BuildBody(root.transform, hero, pal);

            switch (hero)
            {
                case HeroId.Niko: DecorateNiko(rig, pal); break;
                case HeroId.Zia: DecorateZia(rig, pal); break;
                case HeroId.Kai: DecorateKai(rig, pal); break;
                case HeroId.Amira: DecorateAmira(rig, pal); break;
            }

            root.AddComponent<HeroAnimator>();
            return root;
        }

        // ---------- palettes / skins ----------
        private static Palette GetPalette(HeroId hero, int skin)
        {
            switch (hero)
            {
                case HeroId.Zia:
                    if (skin == 1) return P(0xFF4FD8, 0x43C8FF, 0x7C3AED, 0xFF4FD8, 0x1B2340, 0xFFF8EC, 0xC68642);
                    if (skin == 2) return P(0x0EA5C6, 0x7C3AED, 0xFFC247, 0x43C8FF, 0x141B33, 0x1B2340, 0xC68642);
                    return P(0x7C3AED, 0x43C8FF, 0xFF4FD8, 0x8B5CF6, 0x1B2340, 0xFFF8EC, 0xC68642);
                case HeroId.Kai:
                    if (skin == 1) return P(0x8A8B4A, 0xF97316, 0x8B5E34, 0x3B2A1E, 0xC9B18C, 0x5C3D24, 0xA9714B);
                    if (skin == 2) return P(0x0F766E, 0xE7C98A, 0xFFC247, 0x241A12, 0x8B5E34, 0x3B2A1E, 0xA9714B);
                    return P(0x1F9D66, 0x8B5E34, 0xFFC247, 0x3B2A1E, 0xC9B18C, 0x5C3D24, 0xA9714B);
                case HeroId.Amira:
                    if (skin == 1) return P(0x14B8A6, 0xFFC247, 0xF97316, 0xF97316, 0x0F766E, 0xFFF8EC, 0x8D5524);
                    if (skin == 2) return P(0xFF4655, 0xFFD93D, 0x14B8A6, 0xFFD93D, 0xB91C3A, 0xFFF8EC, 0x8D5524);
                    return P(0xF97316, 0xFFC247, 0x14B8A6, 0xFB923C, 0xEA580C, 0xFFF8EC, 0x8D5524);
                default: // Niko
                    if (skin == 1) return P(0x1E3A8A, 0xD62839, 0xC0C8D8, 0xFFFFFF, 0x172554, 0x1F2937, 0xFFC9A3);
                    if (skin == 2) return P(0x166534, 0xD62839, 0xFFC247, 0xFFFFFF, 0x14532D, 0x3B2A1E, 0xFFC9A3);
                    return P(0xD62839, 0x2B6CB0, 0xFFC247, 0xFFFFFF, 0xB91C2E, 0x1F2937, 0xFFC9A3);
            }
        }

        private static Palette P(int primary, int secondary, int accent, int hair, int pants, int shoes, int skin)
        {
            return new Palette
            {
                Primary = PrimitiveBuilder.Hex(primary),
                Secondary = PrimitiveBuilder.Hex(secondary),
                Accent = PrimitiveBuilder.Hex(accent),
                Hair = PrimitiveBuilder.Hex(hair),
                Pants = PrimitiveBuilder.Hex(pants),
                Shoes = PrimitiveBuilder.Hex(shoes),
                Skin = PrimitiveBuilder.Hex(skin)
            };
        }

        // ---------- corps commun cartoon ----------
        private static Rig BuildBody(Transform root, HeroId hero, Palette pal)
        {
            Material skin = PrimitiveBuilder.Mat(pal.Skin);
            Material primary = PrimitiveBuilder.Mat(pal.Primary);
            Material pants = PrimitiveBuilder.Mat(pal.Pants);
            Material shoes = PrimitiveBuilder.Mat(pal.Shoes);
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            Material dark = PrimitiveBuilder.MatHex(0x1B2340);

            Rig rig = new Rig();
            rig.Root = root;
            rig.Hips = PrimitiveBuilder.Group(root, "Hips", new Vector3(0f, 0.78f, 0f));

            // Bassin + torse ventru cartoon.
            PrimitiveBuilder.Sphere(rig.Hips, "Pelvis", new Vector3(0f, 0.02f, 0f),
                new Vector3(0.52f, 0.36f, 0.44f), pants);
            PrimitiveBuilder.Sphere(rig.Hips, "Torso", new Vector3(0f, 0.27f, 0f),
                new Vector3(0.62f, 0.70f, 0.48f), primary);
            PrimitiveBuilder.Cylinder(rig.Hips, "Neck", new Vector3(0f, 0.54f, 0f), 0.11f, 0.18f, skin);

            // Tête (grosse, lisible).
            rig.Head = PrimitiveBuilder.Group(rig.Hips, "Head", new Vector3(0f, 0.56f, 0f));
            PrimitiveBuilder.Sphere(rig.Head, "Skull", new Vector3(0f, 0.05f, 0f), 0.54f, skin);
            PrimitiveBuilder.Sphere(rig.Head, "EarL", new Vector3(-0.27f, 0.02f, 0f), 0.13f, skin);
            PrimitiveBuilder.Sphere(rig.Head, "EarR", new Vector3(0.27f, 0.02f, 0f), 0.13f, skin);
            // Yeux expressifs + reflets.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.105f;
                PrimitiveBuilder.Sphere(rig.Head, "EyeWhite", new Vector3(x, 0.10f, 0.235f),
                    new Vector3(0.115f, 0.14f, 0.07f), white, Vector3.zero, false);
                PrimitiveBuilder.Sphere(rig.Head, "Pupil", new Vector3(x, 0.10f, 0.27f),
                    new Vector3(0.055f, 0.075f, 0.04f), dark, Vector3.zero, false);
                PrimitiveBuilder.Sphere(rig.Head, "Glint", new Vector3(x + 0.018f, 0.135f, 0.29f),
                    0.022f, MaterialLibrary.Get(Color.white, 0.6f), Vector3.zero, false);
                PrimitiveBuilder.Box(rig.Head, "Brow", new Vector3(x, 0.205f, 0.245f),
                    new Vector3(0.11f, 0.028f, 0.03f), PrimitiveBuilder.Mat(pal.Hair),
                    new Vector3(0f, 0f, side * -8f), false);
                PrimitiveBuilder.Sphere(rig.Head, "Cheek", new Vector3(side * 0.17f, -0.045f, 0.21f),
                    new Vector3(0.11f, 0.07f, 0.05f), PrimitiveBuilder.MatHex(0xFF9E9E), Vector3.zero, false);
            }
            PrimitiveBuilder.Sphere(rig.Head, "Nose", new Vector3(0f, 0.0f, 0.275f),
                hero == HeroId.Niko ? 0.11f : 0.075f,
                hero == HeroId.Niko ? PrimitiveBuilder.MatHex(0xF28B82) : skin, Vector3.zero, false);
            PrimitiveBuilder.Sphere(rig.Head, "Mouth", new Vector3(0f, -0.115f, 0.245f),
                new Vector3(0.13f, 0.055f, 0.04f), PrimitiveBuilder.MatHex(0x7C2D3E), Vector3.zero, false);

            // Bras : pivot épaule, avant-bras, main.
            rig.ArmL = BuildArm(rig.Hips, -1, primary, skin, pal, out rig.ForearmL);
            rig.ArmR = BuildArm(rig.Hips, 1, primary, skin, pal, out rig.ForearmR);
            // Jambes : pivot hanche, tibia, chaussure.
            rig.LegL = BuildLeg(rig.Hips, -1, pants, shoes, pal, hero, out rig.ShinL);
            rig.LegR = BuildLeg(rig.Hips, 1, pants, shoes, pal, hero, out rig.ShinR);
            return rig;
        }

        private static Transform BuildArm(Transform hips, int side, Material sleeve, Material skin,
            Palette pal, out Transform forearm)
        {
            string suffix = side < 0 ? "L" : "R";
            Transform arm = PrimitiveBuilder.Group(hips, "Arm" + suffix, new Vector3(side * 0.35f, 0.42f, 0f));
            PrimitiveBuilder.Sphere(arm, "Shoulder", Vector3.zero, 0.24f, sleeve);
            PrimitiveBuilder.Capsule(arm, "UpperArm", new Vector3(0f, -0.17f, 0f), 0.20f, 0.40f, sleeve);
            forearm = PrimitiveBuilder.Group(arm, "Forearm" + suffix, new Vector3(0f, -0.34f, 0f));
            PrimitiveBuilder.Capsule(forearm, "ForearmMesh", new Vector3(0f, -0.14f, 0f), 0.17f, 0.34f, sleeve);
            PrimitiveBuilder.Cylinder(forearm, "Cuff", new Vector3(0f, -0.27f, 0f), 0.105f, 0.09f,
                PrimitiveBuilder.Mat(pal.Accent));
            PrimitiveBuilder.Sphere(forearm, "Hand", new Vector3(0f, -0.36f, 0f), 0.17f, skin);
            return arm;
        }

        private static Transform BuildLeg(Transform hips, int side, Material pants, Material shoes,
            Palette pal, HeroId hero, out Transform shin)
        {
            string suffix = side < 0 ? "L" : "R";
            Transform leg = PrimitiveBuilder.Group(hips, "Leg" + suffix, new Vector3(side * 0.16f, -0.04f, 0f));
            PrimitiveBuilder.Capsule(leg, "Thigh", new Vector3(0f, -0.18f, 0f), 0.24f, 0.42f, pants);
            shin = PrimitiveBuilder.Group(leg, "Shin" + suffix, new Vector3(0f, -0.34f, 0f));
            Material shinMat = hero == HeroId.Niko ? shoes : pants;
            PrimitiveBuilder.Capsule(shin, "ShinMesh", new Vector3(0f, -0.16f, 0f), 0.20f, 0.38f, shinMat);
            if (hero == HeroId.Niko)
                PrimitiveBuilder.Cylinder(shin, "BootFur", new Vector3(0f, -0.05f, 0f), 0.13f, 0.09f,
                    PrimitiveBuilder.Mat(DesignSystem.SoftWhite));
            // Chaussure : semelle claire + bout relevé, lisible en course.
            PrimitiveBuilder.Box(shin, "Sole", new Vector3(0f, -0.36f, 0.06f),
                new Vector3(0.21f, 0.055f, 0.36f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite));
            PrimitiveBuilder.Box(shin, "Shoe", new Vector3(0f, -0.31f, 0.05f),
                new Vector3(0.20f, 0.12f, 0.33f), shoes);
            PrimitiveBuilder.Sphere(shin, "Toe", new Vector3(0f, -0.315f, 0.21f),
                new Vector3(0.20f, 0.13f, 0.14f), shoes);
            PrimitiveBuilder.Box(shin, "ShoeStripe", new Vector3(0f, -0.265f, 0.10f),
                new Vector3(0.21f, 0.035f, 0.10f), PrimitiveBuilder.Mat(pal.Accent), Vector3.zero, false);
            return leg;
        }

        // ---------- NIKO : modèle prioritaire, très soigné ----------
        private static void DecorateNiko(Rig rig, Palette pal)
        {
            Material primary = PrimitiveBuilder.Mat(pal.Primary);
            Material secondary = PrimitiveBuilder.Mat(pal.Secondary);
            Material fur = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            Material gold = MaterialLibrary.GetMetallic(pal.Accent, 0.25f);
            Material black = PrimitiveBuilder.MatHex(0x1F2937);
            Material brown = PrimitiveBuilder.MatHex(0x7C4A2D);

            // Manteau : jupe évasée, bordure fourrure devant, boutons or.
            PrimitiveBuilder.Cone(rig.Hips, "CoatSkirt", new Vector3(0f, -0.04f, 0f), 0.42f, 0.52f, primary);
            GameObject hem = PrimitiveBuilder.Torus(rig.Hips, "CoatHem", new Vector3(0f, -0.28f, 0f),
                0.40f, 0.055f, fur, new Vector3(90f, 0f, 0f));
            hem.transform.localScale = new Vector3(1f, 0.82f, 1f);
            PrimitiveBuilder.Box(rig.Hips, "FurTrimFront", new Vector3(0f, 0.24f, 0.235f),
                new Vector3(0.14f, 0.62f, 0.06f), fur, Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(rig.Hips, "GoldButton", new Vector3(0.13f, 0.42f - i * 0.18f, 0.225f),
                    0.055f, gold, Vector3.zero, false);
            }
            // Col fourrure + ceinture boucle or.
            GameObject collar = PrimitiveBuilder.Torus(rig.Hips, "FurCollar", new Vector3(0f, 0.52f, 0f),
                0.23f, 0.095f, fur, new Vector3(90f, 0f, 0f));
            collar.transform.localScale = new Vector3(1f, 0.85f, 1f);
            GameObject belt = PrimitiveBuilder.Cylinder(rig.Hips, "Belt", new Vector3(0f, 0.03f, 0f),
                0.335f, 0.15f, black);
            belt.transform.localScale = new Vector3(belt.transform.localScale.x, belt.transform.localScale.y,
                belt.transform.localScale.z * 0.80f);
            PrimitiveBuilder.Box(rig.Hips, "Buckle", new Vector3(0f, 0.03f, 0.275f),
                new Vector3(0.20f, 0.15f, 0.045f), gold, Vector3.zero, false);
            PrimitiveBuilder.Box(rig.Hips, "BuckleInner", new Vector3(0f, 0.03f, 0.30f),
                new Vector3(0.12f, 0.08f, 0.02f), black, Vector3.zero, false);

            // Barbe + moustache + sourcils blancs (face lisible).
            PrimitiveBuilder.Sphere(rig.Head, "Beard", new Vector3(0f, -0.20f, 0.10f),
                new Vector3(0.50f, 0.58f, 0.34f), fur);
            PrimitiveBuilder.Sphere(rig.Head, "BeardTip", new Vector3(0f, -0.44f, 0.07f),
                new Vector3(0.30f, 0.34f, 0.20f), fur);
            PrimitiveBuilder.Sphere(rig.Head, "MustacheL", new Vector3(-0.10f, -0.085f, 0.27f),
                new Vector3(0.20f, 0.09f, 0.09f), fur, new Vector3(0f, 0f, 18f), false);
            PrimitiveBuilder.Sphere(rig.Head, "MustacheR", new Vector3(0.10f, -0.085f, 0.27f),
                new Vector3(0.20f, 0.09f, 0.09f), fur, new Vector3(0f, 0f, -18f), false);
            PrimitiveBuilder.Sphere(rig.Head, "HairSideL", new Vector3(-0.25f, -0.02f, -0.05f),
                new Vector3(0.16f, 0.34f, 0.24f), fur);
            PrimitiveBuilder.Sphere(rig.Head, "HairSideR", new Vector3(0.25f, -0.02f, -0.05f),
                new Vector3(0.16f, 0.34f, 0.24f), fur);

            // Bonnet penché + bande fourrure + gros pompon.
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat", new Vector3(0f, 0.24f, -0.02f),
                new Vector3(-14f, 0f, 10f));
            PrimitiveBuilder.Cylinder(hat, "HatBand", new Vector3(0f, 0.02f, 0f), 0.285f, 0.15f, fur);
            PrimitiveBuilder.Cone(hat, "HatCone", new Vector3(0.03f, 0.34f, -0.03f), 0.27f, 0.58f, primary,
                new Vector3(-10f, 0f, 14f));
            PrimitiveBuilder.Sphere(hat, "Pompon", new Vector3(0.16f, 0.60f, -0.10f), 0.19f, fur);
            PrimitiveBuilder.Star(hat, "HatStar", new Vector3(0f, 0.03f, 0.29f), 0.13f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f));

            // Écharpe bleue flottante (animée : nœud "Scarf", pans dans le dos).
            PrimitiveBuilder.Torus(rig.Hips, "ScarfRing", new Vector3(0f, 0.47f, 0.02f),
                0.20f, 0.075f, secondary, new Vector3(90f, 0f, 0f));
            Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf", new Vector3(0.18f, 0.52f, -0.30f));
            PrimitiveBuilder.Box(scarf, "ScarfTailA", new Vector3(0f, -0.30f, -0.30f),
                new Vector3(0.17f, 0.52f, 0.05f), secondary, new Vector3(12f, 0f, 6f));
            PrimitiveBuilder.Box(scarf, "ScarfTailB", new Vector3(-0.30f, -0.24f, -0.28f),
                new Vector3(0.14f, 0.40f, 0.05f), secondary, new Vector3(8f, 0f, -9f));
            PrimitiveBuilder.Box(scarf, "ScarfStripe", new Vector3(0.01f, -0.50f, -0.36f),
                new Vector3(0.18f, 0.07f, 0.055f), fur, new Vector3(12f, 0f, 6f), false);

            // Hotte dans le dos (star de la vue caméra) : sac, cadeaux qui dépassent,
            // canne en sucre, grelots or, bretelles devant.
            Transform hotte = PrimitiveBuilder.Group(rig.Hips, "Hotte", new Vector3(0f, 0.30f, -0.36f));
            PrimitiveBuilder.Sphere(hotte, "Sack", Vector3.zero, new Vector3(0.62f, 0.72f, 0.46f),
                PrimitiveBuilder.MatHex(0x9A3412));
            PrimitiveBuilder.Torus(hotte, "SackOpening", new Vector3(0f, 0.34f, 0f),
                0.24f, 0.06f, brown, new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Box(hotte, "SackPatch", new Vector3(0f, -0.05f, -0.235f),
                new Vector3(0.30f, 0.30f, 0.03f), primary, new Vector3(0f, 0f, 45f), false);
            PrimitiveBuilder.Star(hotte, "SackStar", new Vector3(0f, -0.05f, -0.27f), 0.22f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f), new Vector3(0f, 180f, 0f));
            GiftMini(hotte, new Vector3(-0.15f, 0.46f, 0.02f), 0x2B6CB0, 0xFFC247, 0.24f, -12f);
            GiftMini(hotte, new Vector3(0.14f, 0.50f, -0.04f), 0x1F9D66, 0xFF4655, 0.20f, 14f);
            // Canne en sucre rayée qui dépasse.
            Transform cane = PrimitiveBuilder.Group(hotte, "CandyCane", new Vector3(0.26f, 0.42f, 0.06f),
                new Vector3(0f, 0f, -18f));
            for (int i = 0; i < 5; i++)
            {
                PrimitiveBuilder.Cylinder(cane, "CaneStripe", new Vector3(0f, i * 0.09f, 0f), 0.035f, 0.09f,
                    i % 2 == 0 ? fur : primary, Vector3.zero, false);
            }
            PrimitiveBuilder.Torus(cane, "CaneHook", new Vector3(-0.07f, 0.47f, 0f), 0.07f, 0.035f, primary);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(rig.Hips, "Strap", new Vector3(side * 0.19f, 0.36f, 0.225f),
                    new Vector3(0.10f, 0.44f, 0.04f), brown, new Vector3(0f, 0f, side * 14f), false);
                PrimitiveBuilder.Sphere(hotte, "Bell", new Vector3(side * 0.30f, 0.18f, -0.10f),
                    0.09f, gold, Vector3.zero, false);
            }
            // Moufles rouges par-dessus les mains.
            PrimitiveBuilder.Sphere(rig.ForearmL, "MittenL", new Vector3(0f, -0.36f, 0f), 0.20f, primary);
            PrimitiveBuilder.Sphere(rig.ForearmR, "MittenR", new Vector3(0f, -0.36f, 0f), 0.20f, primary);
        }

        private static void GiftMini(Transform parent, Vector3 pos, int boxHex, int ribbonHex, float size, float tilt)
        {
            Transform gift = PrimitiveBuilder.Group(parent, "GiftMini", pos, new Vector3(0f, 0f, tilt));
            PrimitiveBuilder.Box(gift, "Box", Vector3.zero, new Vector3(size, size, size),
                PrimitiveBuilder.MatHex(boxHex));
            PrimitiveBuilder.Box(gift, "RibbonA", Vector3.zero,
                new Vector3(size + 0.015f, size + 0.015f, size * 0.32f), PrimitiveBuilder.MatHex(ribbonHex), Vector3.zero, false);
            PrimitiveBuilder.Box(gift, "RibbonB", Vector3.zero,
                new Vector3(size * 0.32f, size + 0.015f, size + 0.015f), PrimitiveBuilder.MatHex(ribbonHex), Vector3.zero, false);
        }

        // ---------- ZIA (à développer : silhouette néon simple mais distincte) ----------
        private static void DecorateZia(Rig rig, Palette pal)
        {
            Material hair = PrimitiveBuilder.Mat(pal.Hair);
            Material cyanGlow = MaterialLibrary.Get(pal.Secondary, 1.4f);
            Material accentGlow = MaterialLibrary.Get(pal.Accent, 1.2f);
            Material dark = PrimitiveBuilder.MatHex(0x141B33);

            // Cheveux violets : masse arrière + frange + deux chignons.
            PrimitiveBuilder.Sphere(rig.Head, "HairBack", new Vector3(0f, 0.10f, -0.10f),
                new Vector3(0.58f, 0.62f, 0.50f), hair);
            PrimitiveBuilder.Box(rig.Head, "Fringe", new Vector3(0f, 0.27f, 0.20f),
                new Vector3(0.46f, 0.16f, 0.14f), hair, new Vector3(10f, 0f, 0f));
            PrimitiveBuilder.Sphere(rig.Head, "BunL", new Vector3(-0.24f, 0.34f, -0.05f), 0.22f, hair);
            PrimitiveBuilder.Sphere(rig.Head, "BunR", new Vector3(0.24f, 0.34f, -0.05f), 0.22f, hair);
            PrimitiveBuilder.Torus(rig.Head, "BunTieL", new Vector3(-0.24f, 0.28f, -0.05f), 0.09f, 0.03f,
                cyanGlow, new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Torus(rig.Head, "BunTieR", new Vector3(0.24f, 0.28f, -0.05f), 0.09f, 0.03f,
                cyanGlow, new Vector3(90f, 0f, 0f));
            // Casque audio cyan : arceau en segments + coques émissives.
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.Lerp(15f, 165f, i / 6f) * Mathf.Deg2Rad;
                PrimitiveBuilder.Box(rig.Head, "HeadphoneBand",
                    new Vector3(Mathf.Cos(a) * 0.31f, 0.05f + Mathf.Sin(a) * 0.31f, 0f),
                    new Vector3(0.09f, 0.05f, 0.10f), dark, new Vector3(0f, 0f, Mathf.Lerp(75f, -75f, i / 6f)), false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(rig.Head, "EarCup", new Vector3(side * 0.30f, 0.03f, 0f),
                    0.135f, 0.09f, dark, new Vector3(0f, 0f, 90f));
                PrimitiveBuilder.Torus(rig.Head, "EarCupGlow", new Vector3(side * 0.35f, 0.03f, 0f),
                    0.095f, 0.028f, cyanGlow, new Vector3(0f, 90f, 0f));
            }
            // Veste : zip cyan, top clair, bande lumineuse dos, mini sac néon.
            PrimitiveBuilder.Box(rig.Hips, "Zip", new Vector3(0f, 0.28f, 0.24f),
                new Vector3(0.05f, 0.56f, 0.04f), cyanGlow, Vector3.zero, false);
            PrimitiveBuilder.Box(rig.Hips, "BackGlowStripe", new Vector3(0f, 0.56f, -0.225f),
                new Vector3(0.09f, 0.26f, 0.03f), accentGlow, Vector3.zero, false);
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Accessory", new Vector3(0f, 0.27f, -0.34f));
            PrimitiveBuilder.Box(pack, "MiniPack", Vector3.zero, new Vector3(0.40f, 0.48f, 0.20f), dark);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, 0.02f, -0.12f), 0.24f,
                accentGlow, new Vector3(0f, 180f, 0f));
            // Bracelets lumineux aux avant-bras.
            PrimitiveBuilder.Torus(rig.ForearmL, "BraceletL", new Vector3(0f, -0.24f, 0f), 0.10f, 0.032f,
                cyanGlow, new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Torus(rig.ForearmR, "BraceletR", new Vector3(0f, -0.24f, 0f), 0.10f, 0.032f,
                accentGlow, new Vector3(90f, 0f, 0f));
        }

        // ---------- KAI (à développer : explorateur simple mais distinct) ----------
        private static void DecorateKai(Rig rig, Palette pal)
        {
            Material brown = PrimitiveBuilder.Mat(pal.Secondary);
            Material cream = PrimitiveBuilder.MatHex(0xFFF3D6);
            Material hair = PrimitiveBuilder.Mat(pal.Hair);

            PrimitiveBuilder.Sphere(rig.Head, "HairBack", new Vector3(0f, 0.12f, -0.09f),
                new Vector3(0.56f, 0.54f, 0.48f), hair);
            // Chapeau explorateur : large bord + dôme + bandeau.
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat", new Vector3(0f, 0.26f, 0f),
                new Vector3(6f, 0f, -5f));
            PrimitiveBuilder.Disc(hat, "HatBrim", Vector3.zero, 0.37f, 0.045f, PrimitiveBuilder.MatHex(0xC9A86A));
            PrimitiveBuilder.Sphere(hat, "HatDome", new Vector3(0f, 0.07f, 0f),
                new Vector3(0.44f, 0.34f, 0.44f), PrimitiveBuilder.MatHex(0xC9A86A));
            PrimitiveBuilder.Cylinder(hat, "HatBand", new Vector3(0f, 0.03f, 0f), 0.235f, 0.09f, brown);
            // Chemise crème sous veste ouverte + poches.
            PrimitiveBuilder.Box(rig.Hips, "Shirt", new Vector3(0f, 0.27f, 0.225f),
                new Vector3(0.30f, 0.58f, 0.07f), cream, Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(rig.Hips, "Pocket", new Vector3(side * 0.20f, 0.14f, 0.225f),
                    new Vector3(0.16f, 0.16f, 0.05f), brown, Vector3.zero, false);
            }
            PrimitiveBuilder.Cylinder(rig.Hips, "Belt", new Vector3(0f, 0.0f, 0f), 0.325f, 0.11f, brown);
            // Grappin à la ceinture : corde enroulée + crochet métal.
            Transform grapple = PrimitiveBuilder.Group(rig.Hips, "Grapple", new Vector3(0.34f, -0.02f, 0.08f));
            PrimitiveBuilder.Torus(grapple, "RopeCoil", Vector3.zero, 0.10f, 0.04f,
                PrimitiveBuilder.MatHex(0xD9B36A), new Vector3(0f, 90f, 0f));
            PrimitiveBuilder.Torus(grapple, "Hook", new Vector3(0.03f, -0.16f, 0f), 0.07f, 0.025f,
                MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xC0C8D8), 0.1f));
            // Sac à dos brun + tapis roulé + lanterne qui balance (Accessory).
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack", new Vector3(0f, 0.30f, -0.36f));
            PrimitiveBuilder.Sphere(pack, "PackBody", Vector3.zero, new Vector3(0.54f, 0.64f, 0.36f), brown);
            PrimitiveBuilder.Box(pack, "PackFlap", new Vector3(0f, 0.20f, -0.16f),
                new Vector3(0.44f, 0.24f, 0.08f), PrimitiveBuilder.Mat(pal.Primary));
            PrimitiveBuilder.Cylinder(pack, "Bedroll", new Vector3(0f, 0.40f, 0f), 0.13f, 0.56f,
                PrimitiveBuilder.MatHex(0x14B8A6), new Vector3(0f, 0f, 90f));
            Transform lantern = PrimitiveBuilder.Group(rig.Hips, "Accessory", new Vector3(-0.34f, 0.34f, -0.30f));
            PrimitiveBuilder.Cylinder(lantern, "LanternTop", new Vector3(0f, -0.10f, 0f), 0.07f, 0.05f, brown);
            PrimitiveBuilder.Cylinder(lantern, "LanternGlass", new Vector3(0f, -0.20f, 0f), 0.06f, 0.14f,
                MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFFD93D), 1.6f));
        }

        // ---------- AMIRA (à développer : championne simple mais distincte) ----------
        private static void DecorateAmira(Rig rig, Palette pal)
        {
            Material primary = PrimitiveBuilder.Mat(pal.Primary);
            Material secondary = PrimitiveBuilder.Mat(pal.Secondary);
            Material accent = PrimitiveBuilder.Mat(pal.Accent);

            // Foulard : coiffe + bandeau + pans flottants dans le dos (Scarf animé).
            PrimitiveBuilder.Sphere(rig.Head, "ScarfCap", new Vector3(0f, 0.13f, -0.07f),
                new Vector3(0.60f, 0.58f, 0.54f), PrimitiveBuilder.Mat(pal.Hair));
            PrimitiveBuilder.Cylinder(rig.Head, "ScarfBand", new Vector3(0f, 0.24f, 0.02f), 0.28f, 0.11f,
                secondary, new Vector3(8f, 0f, 0f));
            PrimitiveBuilder.Sphere(rig.Head, "ScarfKnot", new Vector3(0.26f, 0.16f, 0.05f), 0.15f, secondary);
            Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf", new Vector3(-0.08f, 0.50f, -0.28f));
            PrimitiveBuilder.Box(scarf, "ScarfTailA", new Vector3(0f, -0.26f, -0.20f),
                new Vector3(0.20f, 0.58f, 0.05f), primary, new Vector3(14f, 0f, 7f));
            PrimitiveBuilder.Box(scarf, "ScarfTailB", new Vector3(0.18f, -0.20f, -0.18f),
                new Vector3(0.16f, 0.46f, 0.05f), secondary, new Vector3(10f, 0f, -8f));
            // Lunettes de course sur le front.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(rig.Head, "GoggleFrame", new Vector3(side * 0.12f, 0.30f, 0.22f),
                    0.095f, 0.06f, accent, new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Disc(rig.Head, "GoggleLens", new Vector3(side * 0.12f, 0.30f, 0.26f),
                    0.075f, 0.02f, MaterialLibrary.Get(DesignSystem.ElectricCyan, 0.8f),
                    new Vector3(90f, 0f, 0f));
            }
            PrimitiveBuilder.Box(rig.Head, "GoggleStrap", new Vector3(0f, 0.31f, -0.05f),
                new Vector3(0.56f, 0.07f, 0.40f), accent, Vector3.zero, false);
            // Combinaison : bande poitrine, numéro, ceinture, sac slim étoile or.
            PrimitiveBuilder.Box(rig.Hips, "ChestStripe", new Vector3(0f, 0.40f, 0.235f),
                new Vector3(0.46f, 0.12f, 0.05f), secondary, Vector3.zero, false);
            TextMesh number = PrimitiveBuilder.Label(rig.Hips, "Number", new Vector3(0f, 0.20f, 0.265f), "7",
                DesignSystem.SoftWhite, 0.20f);
            PrimitiveBuilder.FitLabel(number, 0.22f, 0.24f);
            PrimitiveBuilder.Cylinder(rig.Hips, "Belt", new Vector3(0f, 0.02f, 0f), 0.33f, 0.11f, accent);
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack", new Vector3(0f, 0.32f, -0.34f));
            PrimitiveBuilder.Box(pack, "SlimPack", Vector3.zero, new Vector3(0.42f, 0.54f, 0.20f), accent);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, 0.04f, -0.12f), 0.26f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f), new Vector3(0f, 180f, 0f));
            PrimitiveBuilder.Cylinder(pack, "Bottle", new Vector3(0.26f, -0.05f, 0f), 0.06f, 0.24f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 0.4f));
        }
    }
}
