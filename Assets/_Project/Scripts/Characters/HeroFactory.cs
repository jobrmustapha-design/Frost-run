using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Héros cartoon procéduraux (grosse tête, silhouette lisible de dos).
    /// PRIORITÉ : Niko / Père Noël, modèle le plus soigné.
    /// Zia, Kai, Amira : silhouettes distinctes mais plus simples,
    /// points d'extension documentés « à développer » (voir DecorateZia/Kai/Amira).
    /// Hauteur corps ≈ 1,65 unité, origine au sol, face +Z (caméra derrière, -Z).
    /// Hiérarchie : Hips > Torso, Head (> Beard, Hat > Pompon), ArmL/R > ForearmL/R,
    /// LegL/R > ShinL/R, Scarf, Hotte/Accessory. Pièces maîtresses en meshes
    /// custom lissés (lathe/blob/tube/ruban/boîte arrondie), jamais en cubes bruts.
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

            // Ombre de contact douce au sol : HeroAnimator la plaque au sol
            // (elle rétrécit/s'éclaircit quand le héros saute).
            GameObject shadow = PrimitiveBuilder.SoftDisc(root.transform, "ContactShadow",
                new Vector3(0f, 0.02f, -0.02f), 0.54f, new Color(0.05f, 0.09f, 0.20f, 0.40f));
            shadow.transform.localScale = new Vector3(0.54f, 1f, 0.43f);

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
                    if (skin == 1) return P(0x1B3380, 0xC81E2B, 0xC0C8D8, 0xFFFFFF, 0x141F4D, 0x241A14, 0xFFC9A3);
                    if (skin == 2) return P(0x14532D, 0xC81E2B, 0xFFC247, 0xFFFFFF, 0x0F4023, 0x2A1D16, 0xFFC9A3);
                    return P(0xC81E2B, 0x1D5FA8, 0xFFC247, 0xFFFFFF, 0x8E1622, 0x241A14, 0xFFC9A3);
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

        // ---------- corps commun cartoon premium ----------
        // Proportions : grosse tête (~0,58), ventre rond en lathe, membres
        // courts et épais. Aucune pièce maîtresse en primitive brute :
        // lathe (torse), blob (crâne/épaules), tube (sourcils/sourire),
        // capsule orientée (membres), boîte arrondie (chaussures).
        private static Rig BuildBody(Transform root, HeroId hero, Palette pal)
        {
            Material skin = MaterialLibrary.GetSkin(pal.Skin);
            Material primary = MaterialLibrary.GetFabric(pal.Primary);
            Material pants = MaterialLibrary.GetFabric(pal.Pants);
            Material shoes = MaterialLibrary.GetLeather(pal.Shoes);
            Material white = MaterialLibrary.GetGlossy(DesignSystem.SoftWhite);
            Material dark = MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(0x1B2340));

            Rig rig = new Rig();
            rig.Root = root;
            rig.Hips = PrimitiveBuilder.Group(root, "Hips", new Vector3(0f, 0.78f, 0f));

            // Bassin rond + torse ventru en lathe (profil bas -> haut,
            // ventre maximal sous la ceinture, épaules resserrées).
            PrimitiveBuilder.Blob(rig.Hips, "Pelvis", new Vector3(0f, -0.06f, 0f),
                new Vector3(0.54f, 0.40f, 0.44f), pants, Vector3.zero, 0.25f, 0.10f);
            Vector2[] torsoProfile =
            {
                new Vector2(0.00f, -0.34f), new Vector2(0.20f, -0.33f),
                new Vector2(0.30f, -0.25f), new Vector2(0.345f, -0.08f),
                new Vector2(0.335f, 0.10f), new Vector2(0.295f, 0.28f),
                new Vector2(0.240f, 0.43f), new Vector2(0.165f, 0.53f),
                new Vector2(0.00f, 0.58f)
            };
            PrimitiveBuilder.Lathe(rig.Hips, "Torso", Vector3.zero, torsoProfile, primary,
                Vector3.zero, 28, true, new Vector3(1.06f, 1f, 0.80f));
            PrimitiveBuilder.CapsuleBetween(rig.Hips, "Neck",
                new Vector3(0f, 0.46f, 0f), new Vector3(0f, 0.62f, 0f), 0.20f, skin);

            // Tête : crâne blob (haut resserré), joues, oreilles à pavillon.
            rig.Head = PrimitiveBuilder.Group(rig.Hips, "Head", new Vector3(0f, 0.56f, 0f));
            PrimitiveBuilder.Blob(rig.Head, "Skull", new Vector3(0f, 0.06f, 0f),
                new Vector3(0.605f, 0.585f, 0.555f), skin, Vector3.zero, 0.18f, 0.05f);
            PrimitiveBuilder.Blob(rig.Head, "Jaw", new Vector3(0f, -0.13f, 0.07f),
                new Vector3(0.42f, 0.30f, 0.36f), skin, Vector3.zero, 0.10f, 0.30f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Head, side < 0 ? "EarL" : "EarR",
                    new Vector3(side * 0.295f, 0.03f, 0f),
                    new Vector3(0.11f, 0.17f, 0.15f), skin);
                PrimitiveBuilder.Blob(rig.Head, "EarInner",
                    new Vector3(side * 0.335f, 0.03f, 0.01f),
                    new Vector3(0.05f, 0.10f, 0.09f),
                    MaterialLibrary.GetSkin(PrimitiveBuilder.Hex(0xF2A49B)),
                    Vector3.zero, 0f, 0f, false);
            }

            // Visage expressif : grands yeux brillants (clignement animé),
            // sourcils en tube courbé, joues rosées, sourire en tube.
            Material browMat = hero == HeroId.Niko
                ? MaterialLibrary.GetFur(pal.Hair)
                : MaterialLibrary.GetFabric(pal.Hair);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.118f;
                PrimitiveBuilder.Blob(rig.Head, "EyeWhite", new Vector3(x, 0.11f, 0.24f),
                    new Vector3(0.14f, 0.178f, 0.082f), white, Vector3.zero, 0.05f, 0f, false);
                PrimitiveBuilder.Blob(rig.Head, "Pupil", new Vector3(x, 0.105f, 0.272f),
                    new Vector3(0.088f, 0.115f, 0.045f),
                    MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(0x4A2C17)),
                    Vector3.zero, 0f, 0f, false);
                PrimitiveBuilder.Blob(rig.Head, "Pupil", new Vector3(x, 0.105f, 0.288f),
                    new Vector3(0.052f, 0.075f, 0.04f), dark, Vector3.zero, 0f, 0f, false);
                PrimitiveBuilder.Sphere(rig.Head, "Glint", new Vector3(x + 0.022f, 0.148f, 0.31f),
                    0.028f, MaterialLibrary.Get(Color.white, 0.9f), Vector3.zero, false);
                PrimitiveBuilder.Sphere(rig.Head, "Glint", new Vector3(x - 0.017f, 0.078f, 0.31f),
                    0.015f, MaterialLibrary.Get(Color.white, 0.6f), Vector3.zero, false);
                // Sourcil : arc relevé côté extérieur (expression joyeuse).
                PrimitiveBuilder.Tube(rig.Head, side < 0 ? "BrowL" : "BrowR",
                    new[]
                    {
                        new Vector3(x - side * 0.065f, 0.215f, 0.245f),
                        new Vector3(x, 0.245f, 0.262f),
                        new Vector3(x + side * 0.070f, 0.228f, 0.238f)
                    },
                    hero == HeroId.Niko ? 0.030f : 0.020f,
                    hero == HeroId.Niko ? 0.022f : 0.015f, browMat, 8, false);
                PrimitiveBuilder.Blob(rig.Head, "Cheek", new Vector3(side * 0.192f, -0.05f, 0.21f),
                    new Vector3(0.14f, 0.09f, 0.06f),
                    MaterialLibrary.GetSkin(PrimitiveBuilder.Hex(0xFF9E9E)),
                    Vector3.zero, 0f, 0f, false);
            }
            PrimitiveBuilder.Blob(rig.Head, "Nose", new Vector3(0f, -0.005f, 0.28f),
                hero == HeroId.Niko ? new Vector3(0.13f, 0.115f, 0.11f) : new Vector3(0.085f, 0.08f, 0.08f),
                hero == HeroId.Niko
                    ? MaterialLibrary.GetSkin(PrimitiveBuilder.Hex(0xF28B82)) : skin,
                Vector3.zero, 0.1f, 0f, false);
            // Sourire ouvert : tube en arc + langue, masqué par la barbe chez Niko.
            PrimitiveBuilder.Tube(rig.Head, "Mouth",
                new[]
                {
                    new Vector3(-0.075f, -0.105f, 0.245f),
                    new Vector3(-0.035f, -0.145f, 0.262f),
                    new Vector3(0.035f, -0.145f, 0.262f),
                    new Vector3(0.075f, -0.105f, 0.245f)
                },
                0.016f, 0.016f,
                MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(0x7C2D3E)), 8, false);

            // Bras : pivot épaule, avant-bras, main. Jambes : hanche, tibia, botte.
            rig.ArmL = BuildArm(rig.Hips, -1, primary, skin, pal, hero, out rig.ForearmL);
            rig.ArmR = BuildArm(rig.Hips, 1, primary, skin, pal, hero, out rig.ForearmR);
            rig.LegL = BuildLeg(rig.Hips, -1, pants, shoes, pal, hero, out rig.ShinL);
            rig.LegR = BuildLeg(rig.Hips, 1, pants, shoes, pal, hero, out rig.ShinR);
            return rig;
        }

        private static Transform BuildArm(Transform hips, int side, Material sleeve, Material skin,
            Palette pal, HeroId hero, out Transform forearm)
        {
            string suffix = side < 0 ? "L" : "R";
            Transform arm = PrimitiveBuilder.Group(hips, "Arm" + suffix, new Vector3(side * 0.355f, 0.42f, 0f));
            // Épaulette ronde + bras court et épais, légèrement écarté au repos
            // par la rotation d'animation (Z), pas par la géométrie.
            PrimitiveBuilder.Blob(arm, "Shoulder", new Vector3(side * 0.02f, 0.01f, 0f),
                new Vector3(0.285f, 0.275f, 0.27f), sleeve, Vector3.zero, 0.15f, 0f);
            PrimitiveBuilder.CapsuleBetween(arm, "UpperArm",
                new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.30f, 0f), 0.228f, sleeve);
            forearm = PrimitiveBuilder.Group(arm, "Forearm" + suffix, new Vector3(0f, -0.32f, 0f));
            PrimitiveBuilder.CapsuleBetween(forearm, "ForearmMesh",
                new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.24f, 0f), 0.196f, sleeve);
            // Manchette évasée en lathe (fourrure chez Niko, accent sinon).
            Vector2[] cuffProfile =
            {
                new Vector2(0.085f, -0.20f), new Vector2(0.105f, -0.25f),
                new Vector2(0.125f, -0.31f), new Vector2(0.115f, -0.345f)
            };
            PrimitiveBuilder.Lathe(forearm, "Cuff", Vector3.zero, cuffProfile,
                hero == HeroId.Niko
                    ? MaterialLibrary.GetFur(DesignSystem.SoftWhite)
                    : MaterialLibrary.GetFabric(pal.Accent),
                Vector3.zero, 20);
            PrimitiveBuilder.Blob(forearm, "Hand", new Vector3(0f, -0.385f, 0.01f),
                new Vector3(0.175f, 0.19f, 0.175f), skin, Vector3.zero, 0.05f, 0.15f);
            return arm;
        }

        private static Transform BuildLeg(Transform hips, int side, Material pants, Material shoes,
            Palette pal, HeroId hero, out Transform shin)
        {
            string suffix = side < 0 ? "L" : "R";
            bool niko = hero == HeroId.Niko;
            Transform leg = PrimitiveBuilder.Group(hips, "Leg" + suffix, new Vector3(side * 0.16f, -0.04f, 0f));
            PrimitiveBuilder.CapsuleBetween(leg, "Thigh",
                new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.30f, 0f), 0.268f, pants);
            shin = PrimitiveBuilder.Group(leg, "Shin" + suffix, new Vector3(0f, -0.34f, 0f));
            if (niko)
            {
                // Tige de botte en lathe : cheville fine, haut évasé sous la fourrure.
                Vector2[] bootProfile =
                {
                    new Vector2(0.00f, -0.34f), new Vector2(0.095f, -0.33f),
                    new Vector2(0.105f, -0.20f), new Vector2(0.115f, -0.08f),
                    new Vector2(0.135f, -0.015f), new Vector2(0.130f, 0.03f)
                };
                PrimitiveBuilder.Lathe(shin, "BootShaft", Vector3.zero, bootProfile, shoes,
                    Vector3.zero, 20, true, new Vector3(1f, 1f, 1.08f));
                // Revers fourrure festonné, lisible de dos.
                PrimitiveBuilder.ScallopRing(shin, "BootFur", new Vector3(0f, 0.015f, 0f),
                    0.125f, 0.10f, 10, MaterialLibrary.GetFur(DesignSystem.SoftWhite), 1.08f);
            }
            else
            {
                PrimitiveBuilder.CapsuleBetween(shin, "ShinMesh",
                    new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.28f, 0f), 0.205f, pants);
            }
            // Chaussure/botte : semelle arrondie, dessus biseauté, bout relevé.
            PrimitiveBuilder.RoundedBox(shin, "Sole", new Vector3(0f, -0.365f, 0.06f),
                new Vector3(0.225f, 0.06f, 0.38f), 0.028f,
                niko ? MaterialLibrary.GetLeather(PrimitiveBuilder.Hex(0x17100C))
                     : MaterialLibrary.GetGlossy(DesignSystem.SoftWhite));
            if (niko)
                PrimitiveBuilder.RoundedBox(shin, "Heel", new Vector3(0f, -0.375f, -0.085f),
                    new Vector3(0.20f, 0.075f, 0.11f), 0.03f, shoes);
            PrimitiveBuilder.RoundedBox(shin, "Shoe", new Vector3(0f, -0.305f, 0.045f),
                new Vector3(0.21f, 0.135f, 0.345f), 0.055f, shoes);
            PrimitiveBuilder.Blob(shin, "Toe", new Vector3(0f, -0.30f, 0.205f),
                new Vector3(0.205f, 0.145f, 0.16f), shoes, Vector3.zero, 0.25f, 0.05f);
            if (!niko)
                PrimitiveBuilder.RoundedBox(shin, "ShoeStripe", new Vector3(0f, -0.255f, 0.10f),
                    new Vector3(0.215f, 0.04f, 0.11f), 0.018f,
                    MaterialLibrary.GetFabric(pal.Accent), Vector3.zero, false);
            else
            {
                PrimitiveBuilder.Torus(shin, "BootBuckle", new Vector3(side * 0.115f, -0.16f, 0.02f),
                    0.045f, 0.014f, MaterialLibrary.GetGold(pal.Accent, 0.4f),
                    new Vector3(0f, 90f, 0f), false);
                // Grelot doré légèrement émissif : point de bloom lisible de dos.
                PrimitiveBuilder.Sphere(shin, "BootBell", new Vector3(0f, -0.045f, -0.135f),
                    0.075f, MaterialLibrary.GetGold(pal.Accent, 0.65f), Vector3.zero, false);
            }
            return leg;
        }

        // ---------- NIKO : modèle prioritaire, cartoon premium ----------
        // Silhouette de dos (vue caméra) : bonnet courbé + pompon duveteux,
        // hotte affaissée pleine de cadeaux, écharpe ruban qui flotte,
        // jupe de manteau festonnée fourrure, bottes à revers.
        // Nœuds animés par HeroAnimator : Beard, Hat > Pompon, Scarf, Hotte.
        private static void DecorateNiko(Rig rig, Palette pal)
        {
            Material primary = MaterialLibrary.GetFabric(pal.Primary);
            Material secondary = MaterialLibrary.GetFabric(pal.Secondary);
            Material fur = MaterialLibrary.GetFur(DesignSystem.SoftWhite);
            Material furShade = MaterialLibrary.GetFur(PrimitiveBuilder.Hex(0xE4EBF6));
            Material gold = MaterialLibrary.GetGold(pal.Accent);
            Material leather = MaterialLibrary.GetLeather(PrimitiveBuilder.Hex(0x2A1D16));
            Material brown = MaterialLibrary.GetLeather(PrimitiveBuilder.Hex(0x7C4A2D));
            Material sackMat = MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0x9A3412));

            // --- Manteau : jupe évasée lathe + ourlet festonné fourrure ---
            Vector2[] skirtProfile =
            {
                new Vector2(0.30f, 0.06f), new Vector2(0.345f, -0.08f),
                new Vector2(0.415f, -0.22f), new Vector2(0.45f, -0.32f),
                new Vector2(0.435f, -0.36f)
            };
            PrimitiveBuilder.Lathe(rig.Hips, "CoatSkirt", Vector3.zero, skirtProfile, primary,
                Vector3.zero, 28, true, new Vector3(1f, 1f, 0.80f));
            // Liseré sombre sous l'ourlet : profondeur entre jupe et fourrure.
            GameObject hemShade = PrimitiveBuilder.Torus(rig.Hips, "CoatHemShade",
                new Vector3(0f, -0.315f, 0f), 0.44f, 0.030f,
                MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0x6E0F1B)),
                new Vector3(90f, 0f, 0f), false);
            hemShade.transform.localScale = new Vector3(1f, 0.80f, 1f);
            PrimitiveBuilder.ScallopRing(rig.Hips, "CoatHem", new Vector3(0f, -0.345f, 0f),
                0.435f, 0.108f, 18, fur, 0.80f);
            // Patte fourrure devant, suivant le ventre (tube courbe).
            PrimitiveBuilder.Tube(rig.Hips, "FurTrimFront",
                new[]
                {
                    new Vector3(0f, 0.50f, 0.185f), new Vector3(0f, 0.32f, 0.245f),
                    new Vector3(0f, 0.12f, 0.27f), new Vector3(0f, -0.10f, 0.265f),
                    new Vector3(0f, -0.30f, 0.235f)
                },
                0.052f, 0.058f, fur, 10, false);
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(rig.Hips, "GoldButton",
                    new Vector3(0.14f, 0.40f - i * 0.19f, 0.23f - i * 0.008f),
                    0.058f, MaterialLibrary.GetGold(pal.Accent, 0.45f), Vector3.zero, false);
            }
            // Col fourrure festonné sur un tore de base.
            GameObject collar = PrimitiveBuilder.Torus(rig.Hips, "FurCollar",
                new Vector3(0f, 0.50f, 0f), 0.225f, 0.085f, fur, new Vector3(90f, 0f, 0f));
            collar.transform.localScale = new Vector3(1f, 0.85f, 1f);
            PrimitiveBuilder.ScallopRing(rig.Hips, "FurCollarBeads", new Vector3(0f, 0.515f, 0f),
                0.235f, 0.115f, 14, fur, 0.85f);
            // Poches à rabat fourrure (lisibles de face, menu).
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "CoatPocket",
                    new Vector3(side * 0.235f, -0.17f, 0.275f),
                    new Vector3(0.19f, 0.16f, 0.055f), 0.035f,
                    MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0xA81624)),
                    new Vector3(-8f, side * -20f, 0f), false);
                PrimitiveBuilder.CapsuleBetween(rig.Hips, "CoatPocketTrim",
                    new Vector3(side * 0.155f, -0.095f, 0.295f),
                    new Vector3(side * 0.315f, -0.095f, 0.245f), 0.045f, fur, false);
            }

            // --- Ceinture cuir en lathe + boucle or arrondie ---
            Vector2[] beltProfile =
            {
                new Vector2(0.335f, -0.045f), new Vector2(0.360f, 0.0f),
                new Vector2(0.362f, 0.07f), new Vector2(0.340f, 0.115f)
            };
            PrimitiveBuilder.Lathe(rig.Hips, "Belt", Vector3.zero, beltProfile, leather,
                Vector3.zero, 28, true, new Vector3(1f, 1f, 0.79f));
            PrimitiveBuilder.RoundedBox(rig.Hips, "Buckle", new Vector3(0f, 0.035f, 0.282f),
                new Vector3(0.21f, 0.155f, 0.05f), 0.022f, gold, Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(rig.Hips, "BuckleInner", new Vector3(0f, 0.035f, 0.302f),
                new Vector3(0.125f, 0.082f, 0.025f), 0.012f, leather, Vector3.zero, false);
            PrimitiveBuilder.CapsuleBetween(rig.Hips, "BucklePin",
                new Vector3(-0.055f, 0.035f, 0.312f), new Vector3(0.01f, 0.035f, 0.312f),
                0.018f, gold, false);

            // --- Barbe lathe pointue à mèches (nœud Beard : follow-through) ---
            // Inclinée vers l'avant : la pointe repose SUR le ventre, pas dedans.
            Transform beard = PrimitiveBuilder.Group(rig.Head, "Beard",
                new Vector3(0f, -0.06f, 0.08f), new Vector3(-14f, 0f, 0f));
            Vector2[] beardProfile =
            {
                new Vector2(0.00f, -0.54f), new Vector2(0.075f, -0.47f),
                new Vector2(0.155f, -0.35f), new Vector2(0.215f, -0.18f),
                new Vector2(0.245f, -0.02f), new Vector2(0.24f, 0.10f),
                new Vector2(0.185f, 0.19f), new Vector2(0.00f, 0.23f)
            };
            PrimitiveBuilder.Lathe(beard, "BeardMain", Vector3.zero, beardProfile, fur,
                Vector3.zero, 26, true, new Vector3(1.18f, 1f, 0.82f));
            // Mèches goutte inversées, longueurs alternées, ombre bleutée.
            float[] strandX = { -0.20f, -0.10f, 0f, 0.10f, 0.20f };
            float[] strandLen = { 0.34f, 0.44f, 0.52f, 0.44f, 0.34f };
            for (int i = 0; i < strandX.Length; i++)
            {
                PrimitiveBuilder.Teardrop(beard, "BeardStrand" + i,
                    new Vector3(strandX[i], -0.10f - strandLen[i] * 0.32f, 0.115f - Mathf.Abs(strandX[i]) * 0.22f),
                    new Vector3(0.15f, strandLen[i], 0.13f),
                    i % 2 == 0 ? fur : furShade,
                    new Vector3(180f, 0f, strandX[i] * 55f));
            }
            // Sillon d'ombre central : la barbe se lit en deux masses.
            PrimitiveBuilder.Teardrop(beard, "BeardShade",
                new Vector3(0f, -0.30f, 0.135f), new Vector3(0.085f, 0.46f, 0.07f),
                furShade, new Vector3(180f, 0f, 0f), false);
            // Sourire blanc qui dépasse sous la moustache (face menu).
            PrimitiveBuilder.RoundedBox(beard, "SmileTeeth", new Vector3(0f, -0.085f, 0.225f),
                new Vector3(0.11f, 0.045f, 0.03f), 0.018f,
                MaterialLibrary.GetGlossy(DesignSystem.SoftWhite),
                new Vector3(12f, 0f, 0f), false);
            // Moustache en tubes courbés qui retombent.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.TubeFlat(beard, side < 0 ? "MustacheL" : "MustacheR",
                    new[]
                    {
                        new Vector3(side * 0.015f, -0.015f, 0.225f),
                        new Vector3(side * 0.11f, -0.005f, 0.245f),
                        new Vector3(side * 0.20f, -0.055f, 0.205f),
                        new Vector3(side * 0.245f, -0.13f, 0.15f)
                    },
                    0.048f, 0.020f, 0.72f, fur, 10, false);
                // Cheveux latéraux + masse arrière (dos de tête sous le bonnet).
                PrimitiveBuilder.Teardrop(rig.Head, side < 0 ? "HairSideL" : "HairSideR",
                    new Vector3(side * 0.26f, -0.10f, -0.06f),
                    new Vector3(0.17f, 0.42f, 0.22f), furShade,
                    new Vector3(180f, 0f, side * 7f));
            }
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, -0.04f, -0.20f),
                new Vector3(0.50f, 0.48f, 0.28f), furShade, Vector3.zero, 0.1f, 0.25f);

            // --- Bonnet courbé retombant (nœud Hat) + pompon duveteux ---
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.20f, -0.015f), new Vector3(-9f, 0f, 9f));
            Vector2[] hatBandProfile =
            {
                new Vector2(0.275f, -0.055f), new Vector2(0.305f, 0.0f),
                new Vector2(0.300f, 0.07f), new Vector2(0.270f, 0.105f)
            };
            PrimitiveBuilder.Lathe(hat, "HatBand", Vector3.zero, hatBandProfile, fur,
                Vector3.zero, 26, true, new Vector3(1f, 1f, 0.94f));
            PrimitiveBuilder.ScallopRing(hat, "HatBandBeads", new Vector3(0f, -0.035f, 0f),
                0.29f, 0.098f, 15, fur, 0.94f);
            // Pointe souple : tube effilé qui se courbe et retombe en arrière.
            PrimitiveBuilder.Tube(hat, "HatCone",
                new[]
                {
                    new Vector3(0f, 0.03f, 0f), new Vector3(0.015f, 0.24f, -0.02f),
                    new Vector3(0.09f, 0.42f, -0.08f), new Vector3(0.23f, 0.52f, -0.17f),
                    new Vector3(0.37f, 0.50f, -0.26f)
                },
                0.278f, 0.068f, primary, 16);
            PrimitiveBuilder.Star(hat, "HatStar", new Vector3(0f, 0.015f, 0.30f), 0.135f,
                MaterialLibrary.GetGold(DesignSystem.PremiumGold, 0.35f),
                Vector3.zero, false);
            // Étoile au dos du bandeau : signature lisible côté caméra.
            PrimitiveBuilder.Star(hat, "HatStarBack", new Vector3(0f, 0.015f, -0.30f), 0.125f,
                MaterialLibrary.GetGold(DesignSystem.PremiumGold, 0.5f),
                new Vector3(0f, 180f, 0f), false);
            PrimitiveBuilder.FluffyBall(hat, "Pompon", new Vector3(0.40f, 0.485f, -0.28f),
                0.265f, fur, 11);
            // Grelot émissif à la base du pompon.
            PrimitiveBuilder.Sphere(hat, "PomponBell", new Vector3(0.335f, 0.43f, -0.235f),
                0.07f, MaterialLibrary.GetGold(pal.Accent, 0.7f), Vector3.zero, false);

            // --- Écharpe : anneau + nœud + pans ruban courbés à franges ---
            GameObject scarfRing = PrimitiveBuilder.Torus(rig.Hips, "ScarfRing",
                new Vector3(0f, 0.475f, 0.015f), 0.205f, 0.078f, secondary,
                new Vector3(90f, 0f, 0f));
            scarfRing.transform.localScale = new Vector3(1f, 0.88f, 1f);
            PrimitiveBuilder.Blob(rig.Hips, "ScarfKnot", new Vector3(0.17f, 0.46f, 0.14f),
                new Vector3(0.17f, 0.15f, 0.15f), secondary, new Vector3(0f, 0f, -18f), 0.1f, 0.1f);
            PrimitiveBuilder.Sphere(rig.Hips, "ScarfBell", new Vector3(0.20f, 0.385f, 0.17f),
                0.075f, MaterialLibrary.GetGold(pal.Accent, 0.65f), Vector3.zero, false);
            Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf", new Vector3(0.15f, 0.50f, -0.22f));
            Vector3[] tailA =
            {
                new Vector3(0f, 0f, 0f), new Vector3(0.04f, -0.17f, -0.20f),
                new Vector3(-0.02f, -0.36f, -0.36f), new Vector3(0.05f, -0.55f, -0.44f)
            };
            Vector3[] tailB =
            {
                new Vector3(-0.24f, -0.02f, 0.01f), new Vector3(-0.30f, -0.16f, -0.16f),
                new Vector3(-0.24f, -0.32f, -0.30f), new Vector3(-0.30f, -0.45f, -0.38f)
            };
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailA", tailA, 0.19f, 0.046f, secondary);
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailB", tailB, 0.158f, 0.043f,
                MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0x1D4E79)));
            // Rayures crème + or près des extrémités (rubans légèrement plus
            // épais) : écharpe rayée lisible de dos comme de face.
            Material stripeCream = MaterialLibrary.GetFabric(DesignSystem.SoftWhite);
            Material stripeGold = MaterialLibrary.GetFabric(pal.Accent);
            PrimitiveBuilder.Ribbon(scarf, "ScarfStripeA",
                new[] { new Vector3(-0.005f, -0.40f, -0.39f), new Vector3(0.02f, -0.485f, -0.425f) },
                0.197f, 0.053f, stripeGold, false);
            PrimitiveBuilder.Ribbon(scarf, "ScarfStripeA2",
                new[] { new Vector3(0.02f, -0.485f, -0.425f), new Vector3(0.05f, -0.55f, -0.44f) },
                0.197f, 0.053f, stripeCream, false);
            PrimitiveBuilder.Ribbon(scarf, "ScarfStripeB",
                new[] { new Vector3(-0.25f, -0.325f, -0.315f), new Vector3(-0.28f, -0.395f, -0.355f) },
                0.165f, 0.050f, stripeCream, false);
            PrimitiveBuilder.Ribbon(scarf, "ScarfStripeB2",
                new[] { new Vector3(-0.28f, -0.395f, -0.355f), new Vector3(-0.30f, -0.45f, -0.38f) },
                0.165f, 0.050f, stripeGold, false);
            // Franges : capsules fines en éventail au bout de chaque pan.
            AddFringe(scarf, tailA[3], 0.19f, secondary);
            AddFringe(scarf, tailB[3], 0.158f, secondary);

            // --- Hotte affaissée (nœud Hotte) : star de la vue caméra ---
            Transform hotte = PrimitiveBuilder.Group(rig.Hips, "Hotte", new Vector3(0f, 0.27f, -0.37f));
            Vector2[] sackProfile =
            {
                new Vector2(0.00f, -0.44f), new Vector2(0.215f, -0.42f),
                new Vector2(0.325f, -0.28f), new Vector2(0.372f, -0.06f),
                new Vector2(0.355f, 0.15f), new Vector2(0.30f, 0.30f),
                new Vector2(0.255f, 0.385f)
            };
            PrimitiveBuilder.Lathe(hotte, "Sack", Vector3.zero, sackProfile, sackMat,
                Vector3.zero, 26, true, new Vector3(1f, 1f, 0.72f));
            // Renflements latéraux : sac plein, pas un ballon régulier.
            PrimitiveBuilder.Blob(hotte, "SackBulgeL", new Vector3(-0.255f, -0.16f, -0.08f),
                new Vector3(0.31f, 0.37f, 0.30f), sackMat, Vector3.zero, 0.1f, 0.2f);
            PrimitiveBuilder.Blob(hotte, "SackBulgeR", new Vector3(0.265f, 0.02f, -0.06f),
                new Vector3(0.29f, 0.33f, 0.28f), sackMat, Vector3.zero, 0.15f, 0.1f);
            // Coutures verticales du sac (tubes sombres plaqués sur le dos).
            Material seamMat = MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0x6E2408));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(hotte, "SackSeam",
                    new[]
                    {
                        new Vector3(side * 0.20f, 0.30f, -0.175f),
                        new Vector3(side * 0.27f, 0.05f, -0.195f),
                        new Vector3(side * 0.25f, -0.22f, -0.18f),
                        new Vector3(side * 0.16f, -0.38f, -0.125f)
                    },
                    0.014f, 0.014f, seamMat, 6, false);
            }
            // Intérieur sombre + bourrelet d'ouverture + corde nouée.
            PrimitiveBuilder.Disc(hotte, "SackInside", new Vector3(0f, 0.365f, 0f), 0.235f, 0.03f,
                MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0x4A1E0C)));
            GameObject rim = PrimitiveBuilder.Torus(hotte, "SackOpening", new Vector3(0f, 0.385f, 0f),
                0.245f, 0.055f, brown, new Vector3(90f, 0f, 0f));
            rim.transform.localScale = new Vector3(1f, 0.72f, 1f);
            GameObject rope = PrimitiveBuilder.Torus(hotte, "SackRope", new Vector3(0f, 0.30f, 0f),
                0.285f, 0.026f, MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0xD9B36A)),
                new Vector3(90f, 0f, 0f), false);
            rope.transform.localScale = new Vector3(1f, 0.74f, 1f);
            PrimitiveBuilder.Blob(hotte, "RopeKnot", new Vector3(0f, 0.30f, -0.225f),
                new Vector3(0.11f, 0.09f, 0.07f),
                MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0xD9B36A)),
                Vector3.zero, 0f, 0f, false);
            // Pièce cousue + étoile or au dos du sac.
            PrimitiveBuilder.RoundedBox(hotte, "SackPatch", new Vector3(0f, -0.06f, -0.245f),
                new Vector3(0.31f, 0.31f, 0.035f), 0.05f, primary, new Vector3(0f, 0f, 45f), false);
            PrimitiveBuilder.Star(hotte, "SackStar", new Vector3(0f, -0.06f, -0.295f), 0.24f,
                MaterialLibrary.GetGold(DesignSystem.PremiumGold, 0.55f),
                new Vector3(0f, 180f, 0f), false);
            // Couture dorée en pointillés autour de la pièce (fusionnée, 1 renderer).
            {
                const int stitches = 12;
                Vector3[] from = new Vector3[stitches];
                Vector3[] to = new Vector3[stitches];
                for (int i = 0; i < stitches; i++)
                {
                    float a = i / (float)stitches * Mathf.PI * 2f;
                    // Losange : rayon modulé par |cos|+|sin|.
                    float r = 0.19f / (Mathf.Abs(Mathf.Cos(a)) + Mathf.Abs(Mathf.Sin(a)));
                    Vector3 c = new Vector3(Mathf.Cos(a) * r, -0.06f + Mathf.Sin(a) * r, -0.272f);
                    Vector3 tangent = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                    from[i] = c - tangent * 0.022f;
                    to[i] = c + tangent * 0.022f;
                }
                PrimitiveBuilder.MergedCapsules(hotte, "SackStitches", from, to, 0.016f,
                    MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0xFFD93D)), false);
            }
            // Cadeaux qui dépassent, canne en sucre courbée, grelots.
            GiftMini(hotte, new Vector3(-0.16f, 0.49f, 0.02f), 0x1D5FA8, 0xFFC247, 0.26f, -13f);
            GiftMini(hotte, new Vector3(0.14f, 0.53f, -0.05f), 0x1F9D66, 0xFF4655, 0.22f, 15f);
            GiftMini(hotte, new Vector3(0.02f, 0.44f, 0.10f), 0x7C3AED, 0xFFF8EC, 0.17f, 6f);
            Transform cane = PrimitiveBuilder.Group(hotte, "CandyCane",
                new Vector3(0.27f, 0.38f, 0.05f), new Vector3(0f, 0f, -16f));
            PrimitiveBuilder.Tube(cane, "CaneBody",
                new[]
                {
                    new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.22f, 0f),
                    new Vector3(-0.01f, 0.42f, 0f), new Vector3(-0.08f, 0.54f, 0f),
                    new Vector3(-0.18f, 0.55f, 0f), new Vector3(-0.22f, 0.46f, 0f)
                },
                0.038f, 0.034f, MaterialLibrary.GetGlossy(DesignSystem.SoftWhite), 10, false);
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Torus(cane, "CaneStripe", new Vector3(0f, 0.02f + i * 0.11f, 0f),
                    0.039f, 0.015f, MaterialLibrary.GetGlossy(pal.Primary),
                    new Vector3(90f, 0f, 0f), false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                // Bretelle ruban : de la hotte, par-dessus l'épaule, au ventre.
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "StrapL" : "StrapR",
                    new[]
                    {
                        new Vector3(side * 0.20f, 0.52f, -0.30f),
                        new Vector3(side * 0.24f, 0.56f, -0.05f),
                        new Vector3(side * 0.22f, 0.42f, 0.20f),
                        new Vector3(side * 0.19f, 0.16f, 0.26f)
                    },
                    0.095f, 0.032f, brown, Vector3.right, false);
                PrimitiveBuilder.Sphere(hotte, "Bell", new Vector3(side * 0.335f, 0.16f, -0.12f),
                    0.10f, MaterialLibrary.GetGold(pal.Accent, 0.7f), Vector3.zero, false);
                PrimitiveBuilder.RoundedBox(hotte, "BellSlit",
                    new Vector3(side * 0.335f, 0.133f, -0.168f),
                    new Vector3(0.07f, 0.016f, 0.02f), 0.007f, leather, Vector3.zero, false);
            }

            // Grelot pendant au nœud de corde, face caméra.
            PrimitiveBuilder.Sphere(hotte, "RopeBell", new Vector3(0f, 0.205f, -0.245f),
                0.085f, MaterialLibrary.GetGold(pal.Accent, 0.75f), Vector3.zero, false);
            PrimitiveBuilder.CapsuleBetween(hotte, "RopeBellCord",
                new Vector3(0f, 0.29f, -0.225f), new Vector3(0f, 0.245f, -0.24f),
                0.018f, MaterialLibrary.GetFabric(PrimitiveBuilder.Hex(0xD9B36A)), false);

            // --- Moufles à pouce par-dessus les mains ---
            BuildMitten(rig.ForearmL, -1, primary, fur);
            BuildMitten(rig.ForearmR, 1, primary, fur);
        }

        private static void AddFringe(Transform parent, Vector3 end, float width, Material mat)
        {
            // Franges fusionnées : 1 renderer par pan au lieu de 5.
            const int strands = 6;
            Vector3[] from = new Vector3[strands];
            Vector3[] to = new Vector3[strands];
            for (int i = 0; i < strands; i++)
            {
                float f = i / (float)(strands - 1) - 0.5f;
                from[i] = end + new Vector3(f * width * 0.85f, 0f, 0f);
                to[i] = from[i] + new Vector3(f * 0.05f, -0.09f, -0.038f);
            }
            PrimitiveBuilder.MergedCapsules(parent, "ScarfFringe", from, to, 0.020f, mat, false);
        }

        private static void BuildMitten(Transform forearm, int side, Material primary, Material fur)
        {
            // Paume blob + pouce capsule orienté vers l'intérieur/avant.
            PrimitiveBuilder.Blob(forearm, side < 0 ? "MittenL" : "MittenR",
                new Vector3(0f, -0.395f, 0.015f),
                new Vector3(0.205f, 0.24f, 0.20f), primary, Vector3.zero, 0.12f, 0.22f);
            PrimitiveBuilder.CapsuleBetween(forearm, "MittenThumb",
                new Vector3(-side * 0.06f, -0.36f, 0.05f),
                new Vector3(-side * 0.135f, -0.44f, 0.085f), 0.085f, primary);
            PrimitiveBuilder.ScallopRing(forearm, "MittenFur", new Vector3(0f, -0.315f, 0.005f),
                0.105f, 0.08f, 9, fur, 1f, false);
        }

        private static void GiftMini(Transform parent, Vector3 pos, int boxHex, int ribbonHex, float size, float tilt)
        {
            Transform gift = PrimitiveBuilder.Group(parent, "GiftMini", pos, new Vector3(0f, tilt * 0.6f, tilt));
            PrimitiveBuilder.RoundedBox(gift, "Box", Vector3.zero,
                new Vector3(size, size, size), size * 0.14f,
                MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(boxHex)));
            PrimitiveBuilder.RoundedBox(gift, "RibbonA", Vector3.zero,
                new Vector3(size + 0.016f, size + 0.016f, size * 0.34f), size * 0.08f,
                MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(ribbonHex)), Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(gift, "RibbonB", Vector3.zero,
                new Vector3(size * 0.34f, size + 0.016f, size + 0.016f), size * 0.08f,
                MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(ribbonHex)), Vector3.zero, false);
            // Nœud papillon : deux boucles tore aplaties.
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject loop = PrimitiveBuilder.Torus(gift, "BowLoop",
                    new Vector3(side * size * 0.20f, size * 0.56f, 0f),
                    size * 0.16f, size * 0.055f,
                    MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(ribbonHex)),
                    new Vector3(20f, side * 35f, side * 30f), false);
                loop.transform.localScale = new Vector3(1f, 0.65f, 1f);
            }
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
            PrimitiveBuilder.RoundedBox(rig.Head, "Fringe", new Vector3(0f, 0.27f, 0.20f),
                new Vector3(0.46f, 0.16f, 0.14f), 0.06f, hair, new Vector3(10f, 0f, 0f));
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
            PrimitiveBuilder.RoundedBox(pack, "MiniPack", Vector3.zero, new Vector3(0.40f, 0.48f, 0.20f), 0.07f, dark);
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
            PrimitiveBuilder.Blob(pack, "PackBody", Vector3.zero, new Vector3(0.54f, 0.64f, 0.36f), brown, Vector3.zero, 0.22f, 0.12f);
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
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailA",
                new[] { new Vector3(0f, 0f, 0f), new Vector3(0.03f, -0.28f, -0.16f),
                        new Vector3(-0.02f, -0.52f, -0.30f) },
                0.20f, 0.045f, primary);
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailB",
                new[] { new Vector3(0.16f, -0.02f, 0.01f), new Vector3(0.20f, -0.24f, -0.13f),
                        new Vector3(0.15f, -0.42f, -0.25f) },
                0.16f, 0.042f, secondary);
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
            PrimitiveBuilder.RoundedBox(pack, "SlimPack", Vector3.zero, new Vector3(0.42f, 0.54f, 0.20f), 0.08f, accent);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, 0.04f, -0.12f), 0.26f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f), new Vector3(0f, 180f, 0f));
            PrimitiveBuilder.Cylinder(pack, "Bottle", new Vector3(0.26f, -0.05f, 0f), 0.06f, 0.24f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 0.4f));
        }
    }
}
