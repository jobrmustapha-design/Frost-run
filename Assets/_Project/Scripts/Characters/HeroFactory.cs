using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Les 5 personnages jouables de FROST RUN, 100 % procéduraux
    /// (meshes lissés lathe/blob/tube/ruban de PrimitiveBuilder, aucun asset
    /// externe, aucune primitive brute pour les pièces maîtresses).
    ///
    /// Direction artistique (références Mustapha) : chibi adorable niveau
    /// Subway Surfers — grosse tête ronde, grands yeux brillants ENFONCÉS
    /// (jamais globuleux : c'est ce qui rendait l'ancien Père Noël effrayant),
    /// joues rosées, petit nez, sourire doux, silhouette lisible de dos
    /// (capuche/écharpe, hotte, couettes, sac à dos, queue de cheval).
    ///   Niko  : enfant, parka turquoise fourrure blanche, écharpe rouge à
    ///           flocon, lunettes orange sur la capuche, bottes rouges.
    ///   Santa : Père Noël mignon refait — barbe nuage ronde (pas pointue),
    ///           joues roses visibles, sourire sous la moustache, bonnet
    ///           retombant, hotte pleine de cadeaux. Ne doit PAS faire peur.
    ///   Zia   : rebelle néon, couettes lilas, casquette à l'envers,
    ///           lunettes cyan, casque autour du cou, mini sac étoile néon.
    ///   Kai   : explorateur safari beige/vert/orange, jumelles au cou,
    ///           grappin à la ceinture, gros sac + lanterne.
    ///   Amira : championne rousse, lunettes sur la tête, combinaison
    ///           orange/turquoise/doré, bottes lacées, queue de cheval.
    ///
    /// Convention : origine au sol, face +Z (caméra derrière), hauteur
    /// ~1,70 unité. Hiérarchie animée par HeroAnimator :
    /// Hips &gt; Head, ArmL/R &gt; ForearmL/R, LegL/R &gt; ShinL/R, plus les
    /// nœuds follow-through optionnels Scarf / Beard / Hat (&gt; Pompon) /
    /// HairTail / Hotte / Backpack / Accessory.
    /// Skins 0..2 par personnage (bouclés, tout index accepté).
    /// </summary>
    public static class HeroFactory
    {
        private struct Palette
        {
            public Color Primary, Secondary, Accent, Hair, Pants, Shoes, Skin, Shirt, Iris;
        }

        private enum LegStyle { BootFur, Sneaker, LacedBoot, ShortsBoot }
        private enum MouthStyle { OpenSmile, Grin, Smirk, Determined, Jolly }

        private struct BodySpec
        {
            public Color Torso;
            public float TorsoScaleX, TorsoScaleZ;
            public Vector3 HeadSize;
            public float ShoulderX, ArmThick, LegThick;
            public Color Cuff;
            public bool CuffFur;
            public Color Hand;
            public bool Mitten;
            public LegStyle Legs;
            public Color Sole;
        }

        private struct FaceSpec
        {
            public float EyeX, EyeW, EyeH;
            public Color Brow;
            public float BrowThick, BrowTilt;
            public bool Lashes;
            public Color Cheek;
            public float CheekSize;
            public Vector3 NoseSize;
            public Color Nose;
            public MouthStyle Mouth;
            public bool Freckles;
        }

        private struct Rig
        {
            public Transform Root, Hips, Head, ArmL, ArmR, ForearmL, ForearmR, LegL, LegR, ShinL, ShinR;
        }

        // ---------- API publique ----------

        /// <summary>Crée le modèle d'un des 5 personnages (skin 0..2, bouclé).</summary>
        public static GameObject Create(CharacterId character, int skinIndex)
        {
            int skin = ((skinIndex % 3) + 3) % 3;
            Palette pal = GetPalette(character, skin);
            BodySpec body;
            FaceSpec face;
            GetStyle(character, pal, out body, out face);

            GameObject root = new GameObject("Hero_" + CharacterCatalog.Get(character).DisplayName);
            Rig rig = BuildBody(root.transform, character, pal, body, face);

            switch (character)
            {
                case CharacterId.Santa: DecorateSanta(rig, pal); break;
                case CharacterId.Zia: DecorateZia(rig, pal); break;
                case CharacterId.Kai: DecorateKai(rig, pal); break;
                case CharacterId.Amira: DecorateAmira(rig, pal); break;
                default: DecorateNiko(rig, pal); break;
            }

            // Ombre de contact douce au sol : HeroAnimator la plaque au sol
            // (elle rétrécit/s'éclaircit quand le héros saute).
            GameObject shadow = PrimitiveBuilder.SoftDisc(root.transform, "ContactShadow",
                new Vector3(0f, 0.02f, -0.02f), 0.54f, new Color(0.05f, 0.09f, 0.20f, 0.40f));
            shadow.transform.localScale = new Vector3(0.54f, 1f, 0.43f);

            HeroAnimator animator = root.AddComponent<HeroAnimator>();
            animator.SetCharacter(character);
            return root;
        }

        /// <summary>
        /// Compatibilité legacy (GameManager/CharacterManager historiques).
        /// ATTENTION changement voulu par la refonte : HeroId.Niko crée
        /// désormais l'ENFANT Niko (parka turquoise), plus le Père Noël.
        /// Santa s'obtient via Create(CharacterId.Santa, skin).
        /// </summary>
        public static GameObject Create(HeroId hero, int skinIndex)
        {
            return Create(CharacterCatalog.FromLegacyHero(hero), skinIndex);
        }

        // ---------- raccourcis matériaux ----------
        private static Material Fabric(Color c) { return MaterialLibrary.GetFabric(c); }
        private static Material Knit(Color c) { return MaterialLibrary.GetKnit(c); }
        private static Material HairM(Color c) { return MaterialLibrary.GetHair(c); }
        private static Material Quilted(Color c) { return MaterialLibrary.GetQuilted(c); }
        private static Material Fur(Color c) { return MaterialLibrary.GetFur(c); }
        private static Material SkinM(Color c) { return MaterialLibrary.GetSkin(c); }
        private static Material Leather(Color c) { return MaterialLibrary.GetLeather(c); }
        private static Material Glossy(Color c) { return MaterialLibrary.GetGlossy(c); }
        private static Material Gold(Color c, float e = 0.25f) { return MaterialLibrary.GetGold(c, e); }
        private static Material Glow(Color c, float e) { return MaterialLibrary.Get(c, e); }
        private static Color Hex(int rgb) { return DesignSystem.Hex(rgb); }
        private static readonly Color Cream = DesignSystem.SoftWhite;

        // ---------- palettes / skins ----------
        private static Palette GetPalette(CharacterId id, int skin)
        {
            switch (id)
            {
                case CharacterId.Santa:
                    // 0 rouge classique · 1 bordeaux/or · 2 vert sapin
                    if (skin == 1) return P(0x8E1622, 0xFFF3D6, 0xFFC247, 0xFFFFFF, 0x6E0F1B, 0x2A1D16, 0xFFC9A3, 0x8E1622, 0x3B5BDB);
                    if (skin == 2) return P(0x14532D, 0xFFF8EC, 0xFFC247, 0xFFFFFF, 0x0F4023, 0x2A1D16, 0xFFC9A3, 0x14532D, 0x3B5BDB);
                    return P(0xC81E2B, 0xFFF8EC, 0xFFC247, 0xFFFFFF, 0x8E1622, 0x241A14, 0xFFC9A3, 0xC81E2B, 0x3B5BDB);
                case CharacterId.Zia:
                    // 0 violet/cyan/magenta, cheveux lilas · 1 magenta · 2 cyan
                    if (skin == 1) return P(0xD6336C, 0x43C8FF, 0x7C3AED, 0xC4B5FD, 0x1B2340, 0xFFF8EC, 0xC68642, 0xE8EAF2, 0x7C3AED);
                    if (skin == 2) return P(0x0EA5C6, 0xFF4FD8, 0xFFC247, 0xA5B4FC, 0x141B33, 0x1B2340, 0xC68642, 0xE8EAF2, 0x7C3AED);
                    return P(0x7C3AED, 0x43C8FF, 0xFF4FD8, 0xB79CED, 0x232946, 0xFFF8EC, 0xC68642, 0xE8EAF2, 0x6D28D9);
                case CharacterId.Kai:
                    // 0 safari beige/vert/orange · 1 kaki/orange · 2 pétrole/sable
                    if (skin == 1) return P(0x8A8B4A, 0xF97316, 0x8B5E34, 0x3B2A1E, 0xC9B18C, 0x5C3D24, 0xA9714B, 0xEDE0C8, 0x2F6B3A);
                    if (skin == 2) return P(0x0F766E, 0xE7C98A, 0xFFC247, 0x241A12, 0x8B5E34, 0x3B2A1E, 0xA9714B, 0xEDE0C8, 0x2F6B3A);
                    return P(0x1F9D66, 0xF97316, 0x8B5E34, 0x4A3220, 0xB99B6B, 0x5C3D24, 0xA9714B, 0xE8DCC0, 0x2F6B3A);
                case CharacterId.Amira:
                    // 0 orange/turquoise/or, rousse · 1 turquoise/orange · 2 corail/jaune
                    if (skin == 1) return P(0x14B8A6, 0xF97316, 0xFFC247, 0xD95D26, 0x0F766E, 0x4A3220, 0x8D5524, 0xFFF3D6, 0x1F9D66);
                    if (skin == 2) return P(0xFF4655, 0xFFD93D, 0x14B8A6, 0xB84A1B, 0xB91C3A, 0x4A3220, 0x8D5524, 0xFFF3D6, 0x1F9D66);
                    return P(0xF97316, 0x14B8A6, 0xFFC247, 0xE86A17, 0x0E7C86, 0x4A3220, 0x8D5524, 0xFFF3D6, 0x1F9D66);
                default: // Niko : parka turquoise, écharpe rouge signature, bottes rouges
                    if (skin == 1) return P(0x1D5FA8, 0xD62839, 0x43C8FF, 0x4A3220, 0x334155, 0xC81E2B, 0xFFC9A3, 0x12A5B4, 0x5C3A21);
                    if (skin == 2) return P(0x1F7A5C, 0xD62839, 0xFFC247, 0x4A3220, 0x3F3A2E, 0x8E1622, 0xFFC9A3, 0x12A5B4, 0x5C3A21);
                    return P(0x12A5B4, 0xD62839, 0xF97316, 0x4A3220, 0x475569, 0xC81E2B, 0xFFC9A3, 0x0E8C9B, 0x5C3A21);
            }
        }

        private static Palette P(int primary, int secondary, int accent, int hair, int pants,
            int shoes, int skin, int shirt, int iris)
        {
            return new Palette
            {
                Primary = Hex(primary), Secondary = Hex(secondary), Accent = Hex(accent),
                Hair = Hex(hair), Pants = Hex(pants), Shoes = Hex(shoes),
                Skin = Hex(skin), Shirt = Hex(shirt), Iris = Hex(iris)
            };
        }

        // ---------- proportions + visage par personnage ----------
        private static void GetStyle(CharacterId id, Palette pal, out BodySpec body, out FaceSpec face)
        {
            // Base chibi : grosse tête, torse court et rond, membres épais.
            body = new BodySpec
            {
                Torso = pal.Primary, TorsoScaleX = 1.04f, TorsoScaleZ = 0.80f,
                HeadSize = new Vector3(0.64f, 0.60f, 0.56f),
                ShoulderX = 0.355f, ArmThick = 0.225f, LegThick = 0.26f,
                Cuff = pal.Accent, CuffFur = false, Hand = pal.Skin, Mitten = false,
                Legs = LegStyle.Sneaker, Sole = Cream
            };
            face = new FaceSpec
            {
                EyeX = 0.122f, EyeW = 0.145f, EyeH = 0.185f,
                Brow = pal.Hair, BrowThick = 0.020f, BrowTilt = 0f, Lashes = false,
                Cheek = Hex(0xFF9E9E), CheekSize = 1f,
                NoseSize = new Vector3(0.085f, 0.078f, 0.078f), Nose = pal.Skin,
                Mouth = MouthStyle.OpenSmile, Freckles = false
            };

            switch (id)
            {
                case CharacterId.Santa:
                    // Rond et doux : ventre large, tête un peu plus petite que
                    // le ventre, joues très roses, nez rond, sourcils blancs.
                    body.TorsoScaleX = 1.20f; body.TorsoScaleZ = 0.92f;
                    body.HeadSize = new Vector3(0.62f, 0.58f, 0.55f);
                    body.ShoulderX = 0.40f; body.ArmThick = 0.25f; body.LegThick = 0.29f;
                    body.Cuff = Cream; body.CuffFur = true;
                    body.Hand = Hex(0x14532D); body.Mitten = true; // gants verts
                    body.Legs = LegStyle.BootFur; body.Sole = Hex(0x17100C);
                    face.EyeX = 0.115f; face.EyeW = 0.135f; face.EyeH = 0.165f;
                    face.Brow = Cream; face.BrowThick = 0.034f;
                    face.Cheek = Hex(0xFF8FA3); face.CheekSize = 1.35f;
                    face.NoseSize = new Vector3(0.115f, 0.105f, 0.10f);
                    face.Nose = Hex(0xF28B82);
                    face.Mouth = MouthStyle.Jolly;
                    break;
                case CharacterId.Zia:
                    body.Torso = pal.Primary; body.TorsoScaleX = 0.98f;
                    body.ArmThick = 0.20f; body.LegThick = 0.23f;
                    body.Cuff = pal.Secondary;
                    body.Legs = LegStyle.Sneaker;
                    face.BrowTilt = 0.35f; face.Lashes = true;
                    face.CheekSize = 0.8f; face.Mouth = MouthStyle.Smirk;
                    break;
                case CharacterId.Kai:
                    body.Torso = pal.Shirt; // chemise safari beige, gilet par-dessus
                    body.ArmThick = 0.21f; body.LegThick = 0.24f;
                    body.Cuff = pal.Primary;
                    body.Legs = LegStyle.ShortsBoot; body.Sole = Hex(0x2A1D16);
                    face.CheekSize = 0.7f; face.Mouth = MouthStyle.Grin;
                    face.Freckles = true;
                    break;
                case CharacterId.Amira:
                    body.TorsoScaleX = 1.00f;
                    body.ArmThick = 0.215f; body.LegThick = 0.25f;
                    body.Cuff = pal.Accent;
                    body.Legs = LegStyle.LacedBoot; body.Sole = Hex(0x2A1D16);
                    face.BrowTilt = 0.55f; face.Lashes = true;
                    face.Cheek = Hex(0xFF8F6B); face.CheekSize = 0.9f;
                    face.Mouth = MouthStyle.Determined;
                    break;
                default: // Niko, enfant : tête la plus grosse, joues pleines.
                    body.HeadSize = new Vector3(0.66f, 0.62f, 0.57f);
                    body.Cuff = Cream; body.CuffFur = true;
                    body.Hand = Hex(0x5C3D24); body.Mitten = true; // moufles marron
                    body.Legs = LegStyle.BootFur; body.Sole = Hex(0x2B2B33);
                    face.EyeX = 0.126f; face.EyeW = 0.155f; face.EyeH = 0.20f;
                    face.BrowThick = 0.024f;
                    face.CheekSize = 1.25f; face.Freckles = true;
                    break;
            }
        }

        // ---------- corps commun chibi ----------
        // Pivots identiques pour les 5 (hanches 0,78, tête +0,56) : un seul
        // HeroAnimator, des démarches différentes via CharacterAnimProfile.
        private static Rig BuildBody(Transform root, CharacterId id, Palette pal, BodySpec body, FaceSpec face)
        {
            Material skin = SkinM(pal.Skin);
            // Fini textile signature : parka matelassée (Niko), veste néon
            // satinée (Zia), combinaison racing (Amira), tissu sinon.
            Material torso = id == CharacterId.Niko ? Quilted(body.Torso)
                : id == CharacterId.Zia || id == CharacterId.Amira
                    ? MaterialLibrary.GetSurface(body.Torso, 0.42f)
                    : Fabric(body.Torso);
            Material sleeve = id == CharacterId.Niko ? Quilted(pal.Primary) : Fabric(pal.Primary);
            Material pants = Fabric(pal.Pants);

            Rig rig = new Rig();
            rig.Root = root;
            rig.Hips = PrimitiveBuilder.Group(root, "Hips", new Vector3(0f, 0.78f, 0f));

            // Bassin rond + torse en lathe (ventre bas, épaules resserrées).
            PrimitiveBuilder.Blob(rig.Hips, "Pelvis", new Vector3(0f, -0.06f, 0f),
                new Vector3(0.54f * body.TorsoScaleX, 0.40f, 0.44f), pants,
                Vector3.zero, 0.25f, 0.10f);
            Vector2[] torsoProfile =
            {
                new Vector2(0.00f, -0.34f), new Vector2(0.20f, -0.33f),
                new Vector2(0.30f, -0.25f), new Vector2(0.345f, -0.08f),
                new Vector2(0.335f, 0.10f), new Vector2(0.295f, 0.28f),
                new Vector2(0.240f, 0.43f), new Vector2(0.165f, 0.53f),
                new Vector2(0.00f, 0.58f)
            };
            PrimitiveBuilder.Lathe(rig.Hips, "Torso", Vector3.zero, torsoProfile, torso,
                Vector3.zero, 28, true, new Vector3(body.TorsoScaleX, 1f, body.TorsoScaleZ));
            PrimitiveBuilder.CapsuleBetween(rig.Hips, "Neck",
                new Vector3(0f, 0.46f, 0f), new Vector3(0f, 0.62f, 0f), 0.20f, skin);

            // Tête : crâne blob joufflu, mâchoire douce, oreilles à pavillon.
            rig.Head = PrimitiveBuilder.Group(rig.Hips, "Head", new Vector3(0f, 0.56f, 0f));
            PrimitiveBuilder.Blob(rig.Head, "Skull", new Vector3(0f, 0.06f, 0f),
                body.HeadSize, skin, Vector3.zero, 0.16f, 0.04f);
            PrimitiveBuilder.Blob(rig.Head, "Jaw", new Vector3(0f, -0.12f, 0.07f),
                new Vector3(body.HeadSize.x * 0.68f, 0.30f, 0.36f), skin,
                Vector3.zero, 0.08f, 0.30f);
            float earX = body.HeadSize.x * 0.485f;
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Blob(rig.Head, side < 0 ? "EarL" : "EarR",
                    new Vector3(side * earX, 0.02f, 0f),
                    new Vector3(0.11f, 0.17f, 0.15f), skin);
                PrimitiveBuilder.Blob(rig.Head, "EarInner",
                    new Vector3(side * (earX + 0.04f), 0.02f, 0.01f),
                    new Vector3(0.05f, 0.10f, 0.09f), SkinM(Hex(0xF2A49B)),
                    Vector3.zero, 0f, 0f, false);
            }

            BuildFace(rig.Head, pal, face);

            rig.ArmL = BuildArm(rig.Hips, -1, sleeve, pal, body, out rig.ForearmL);
            rig.ArmR = BuildArm(rig.Hips, 1, sleeve, pal, body, out rig.ForearmR);
            rig.LegL = BuildLeg(rig.Hips, -1, pants, pal, body, out rig.ShinL);
            rig.LegR = BuildLeg(rig.Hips, 1, pants, pal, body, out rig.ShinR);
            return rig;
        }

        /// <summary>
        /// Visage expressif doux : grands yeux à iris coloré + pupille +
        /// double reflet, paupière supérieure, sourcils en arc (animés par
        /// HeroAnimator : peur/joie), joues rosées, petit nez, bouche selon
        /// personnalité. Yeux enfoncés dans le crâne, jamais globuleux.
        /// </summary>
        private static void BuildFace(Transform head, Palette pal, FaceSpec face)
        {
            Material white = Glossy(Cream);
            Material iris = Glossy(pal.Iris);
            Material pupil = Glossy(Hex(0x1B1410));
            Material glint = Glow(Color.white, 0.9f);
            Material browMat = face.Brow == Cream ? Fur(face.Brow) : Fabric(face.Brow);
            Material skin = SkinM(pal.Skin);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * face.EyeX;
                // Sclère ovale, iris large, pupille, 2 reflets décalés.
                PrimitiveBuilder.Blob(head, "EyeWhite", new Vector3(x, 0.10f, 0.232f),
                    new Vector3(face.EyeW, face.EyeH, 0.075f), white,
                    Vector3.zero, 0.05f, 0f, false);
                // Anneau limbique sombre derrière l'iris : profondeur
                // « œil de film d'animation », jamais un disque plat.
                PrimitiveBuilder.Blob(head, "Pupil", new Vector3(x, 0.095f, 0.256f),
                    new Vector3(face.EyeW * 0.70f, face.EyeH * 0.70f, 0.038f),
                    Glossy(Darken(pal.Iris, 0.42f)), Vector3.zero, 0f, 0f, false);
                PrimitiveBuilder.Blob(head, "Pupil", new Vector3(x, 0.095f, 0.262f),
                    new Vector3(face.EyeW * 0.62f, face.EyeH * 0.62f, 0.04f), iris,
                    Vector3.zero, 0f, 0f, false);
                PrimitiveBuilder.Blob(head, "Pupil", new Vector3(x, 0.095f, 0.278f),
                    new Vector3(face.EyeW * 0.36f, face.EyeH * 0.42f, 0.035f), pupil,
                    Vector3.zero, 0f, 0f, false);
                PrimitiveBuilder.Sphere(head, "Glint", new Vector3(x + 0.024f, 0.14f, 0.298f),
                    0.030f, glint, Vector3.zero, false);
                PrimitiveBuilder.Sphere(head, "Glint", new Vector3(x - 0.018f, 0.068f, 0.298f),
                    0.016f, Glow(Color.white, 0.55f), Vector3.zero, false);
                // Paupière supérieure douce : arc peau qui coiffe l'œil.
                PrimitiveBuilder.Tube(head, "Eyelid",
                    new[]
                    {
                        new Vector3(x - face.EyeW * 0.52f, 0.165f, 0.238f),
                        new Vector3(x, 0.205f, 0.252f),
                        new Vector3(x + face.EyeW * 0.52f, 0.165f, 0.238f)
                    },
                    0.020f, 0.020f, skin, 8, false);
                // Paupière inférieure : fin arc peau sous l'œil, regard doux.
                PrimitiveBuilder.Tube(head, "LowerLid",
                    new[]
                    {
                        new Vector3(x - face.EyeW * 0.44f, 0.038f, 0.232f),
                        new Vector3(x, 0.016f, 0.244f),
                        new Vector3(x + face.EyeW * 0.44f, 0.038f, 0.232f)
                    },
                    0.013f, 0.013f, skin, 8, false);
                if (face.Lashes)
                {
                    // Cils : 3 petites capsules au coin extérieur supérieur.
                    Vector3[] from = new Vector3[3];
                    Vector3[] to = new Vector3[3];
                    for (int i = 0; i < 3; i++)
                    {
                        float f = i / 2f;
                        from[i] = new Vector3(x + side * face.EyeW * (0.28f + f * 0.24f),
                            0.175f - f * 0.035f, 0.252f);
                        to[i] = from[i] + new Vector3(side * 0.035f, 0.030f - f * 0.012f, 0.012f);
                    }
                    PrimitiveBuilder.MergedCapsules(head, "Lashes", from, to, 0.013f,
                        Fabric(Hex(0x2B2118)), false);
                }
                // Sourcil en arc ; BrowTilt > 0 = déterminé (intérieur abaissé).
                float innerY = 0.238f - face.BrowTilt * 0.030f;
                float outerY = 0.232f + face.BrowTilt * 0.012f;
                PrimitiveBuilder.Tube(head, side < 0 ? "BrowL" : "BrowR",
                    new[]
                    {
                        new Vector3(x - side * 0.068f, innerY, 0.242f),
                        new Vector3(x, 0.262f - face.BrowTilt * 0.010f, 0.258f),
                        new Vector3(x + side * 0.072f, outerY, 0.234f)
                    },
                    face.BrowThick, face.BrowThick * 0.72f, browMat, 8, false);
                // Joue rosée bien visible, signature « adorable ».
                PrimitiveBuilder.Blob(head, "Cheek",
                    new Vector3(side * 0.198f, -0.055f, 0.198f),
                    new Vector3(0.145f * face.CheekSize, 0.092f * face.CheekSize, 0.055f),
                    SkinM(face.Cheek), Vector3.zero, 0f, 0f, false);
                // Reflet humide sur la pommette (fusionné avec son jumeau
                // via MergedBlobs côté appelant serait impossible ici :
                // 1 petite sphère brillante suffit, partagée en matériau).
                PrimitiveBuilder.Sphere(head, "CheekShine",
                    new Vector3(side * 0.175f, -0.028f, 0.232f),
                    0.030f * face.CheekSize, Glow(Color.white, 0.35f),
                    Vector3.zero, false);
                if (face.Freckles)
                {
                    // Rousseur en arc sur le nez et les pommettes, fusionnée.
                    Vector3[] spots = new Vector3[5];
                    Vector3[] spotSizes = new Vector3[5];
                    for (int i = 0; i < 5; i++)
                    {
                        spots[i] = new Vector3(
                            side * (0.045f + i * 0.038f),
                            -0.022f - Mathf.Sin(i / 4f * Mathf.PI) * 0.020f,
                            0.262f - i * 0.013f);
                        float d = 0.016f - i * 0.0015f;
                        spotSizes[i] = new Vector3(d, d * 0.8f, d * 0.5f);
                    }
                    PrimitiveBuilder.MergedBlobs(head, "Freckles", spots, spotSizes,
                        SkinM(Hex(0xB8734A)));
                }
            }

            PrimitiveBuilder.Blob(head, "Nose", new Vector3(0f, -0.008f, 0.272f),
                face.NoseSize, SkinM(face.Nose), Vector3.zero, 0.1f, 0f, false);
            PrimitiveBuilder.Sphere(head, "NoseShine", new Vector3(-0.020f, 0.012f, 0.308f),
                0.026f, Glow(Color.white, 0.30f), Vector3.zero, false);

            // Bouche dans un groupe "Mouth" : HeroAnimator la scale selon
            // l'émotion et bascule sur MouthFear (O de peur) / MouthJoy
            // (grand rire) via SetExpression ou automatiquement par état.
            Transform mouth = PrimitiveBuilder.Group(head, "Mouth", new Vector3(0f, -0.125f, 0.252f));
            Material lip = Glossy(Hex(0x8A3B4A));
            switch (face.Mouth)
            {
                case MouthStyle.Smirk:
                    PrimitiveBuilder.Tube(mouth, "MouthLine",
                        new[]
                        {
                            new Vector3(-0.062f, -0.012f, 0f), new Vector3(-0.01f, -0.030f, 0.014f),
                            new Vector3(0.055f, -0.008f, 0.008f), new Vector3(0.082f, 0.016f, -0.006f)
                        },
                        0.015f, 0.013f, lip, 8, false);
                    break;
                case MouthStyle.Grin:
                    PrimitiveBuilder.Tube(mouth, "MouthLine",
                        new[]
                        {
                            new Vector3(-0.070f, 0.004f, -0.004f), new Vector3(-0.03f, -0.032f, 0.012f),
                            new Vector3(0.03f, -0.032f, 0.012f), new Vector3(0.070f, 0.004f, -0.004f)
                        },
                        0.015f, 0.015f, lip, 8, false);
                    PrimitiveBuilder.RoundedBox(mouth, "Teeth", new Vector3(0f, -0.012f, 0.006f),
                        new Vector3(0.085f, 0.034f, 0.018f), 0.012f, Glossy(Color.white),
                        Vector3.zero, false);
                    break;
                case MouthStyle.Determined:
                    PrimitiveBuilder.Tube(mouth, "MouthLine",
                        new[]
                        {
                            new Vector3(-0.066f, -0.002f, -0.002f), new Vector3(-0.025f, -0.028f, 0.012f),
                            new Vector3(0.028f, -0.026f, 0.012f), new Vector3(0.068f, 0.006f, -0.002f)
                        },
                        0.016f, 0.016f, lip, 8, false);
                    break;
                case MouthStyle.Jolly:
                    // Petit sourire ouvert sous la moustache, langue rose.
                    PrimitiveBuilder.Blob(mouth, "MouthOpen", new Vector3(0f, -0.018f, 0.002f),
                        new Vector3(0.105f, 0.075f, 0.04f), Glossy(Hex(0x7C2D3E)),
                        Vector3.zero, 0f, 0.2f, false);
                    PrimitiveBuilder.Blob(mouth, "Tongue", new Vector3(0f, -0.040f, 0.016f),
                        new Vector3(0.062f, 0.034f, 0.03f), SkinM(Hex(0xFF8FA3)),
                        Vector3.zero, 0f, 0f, false);
                    break;
                default: // OpenSmile : grand sourire d'enfant, dents + langue.
                    PrimitiveBuilder.Blob(mouth, "MouthOpen", new Vector3(0f, -0.020f, 0.0f),
                        new Vector3(0.135f, 0.10f, 0.045f), Glossy(Hex(0x7C2D3E)),
                        Vector3.zero, 0f, 0.15f, false);
                    PrimitiveBuilder.RoundedBox(mouth, "Teeth", new Vector3(0f, 0.012f, 0.016f),
                        new Vector3(0.105f, 0.038f, 0.02f), 0.014f, Glossy(Color.white),
                        Vector3.zero, false);
                    PrimitiveBuilder.Blob(mouth, "Tongue", new Vector3(0f, -0.048f, 0.018f),
                        new Vector3(0.078f, 0.040f, 0.032f), SkinM(Hex(0xFF8FA3)),
                        Vector3.zero, 0f, 0f, false);
                    break;
            }

            // Bouche « O » de peur/surprise (masquée par défaut).
            Transform mouthFear = PrimitiveBuilder.Group(mouth, "MouthFear",
                new Vector3(0f, -0.022f, 0.014f));
            PrimitiveBuilder.Blob(mouthFear, "MouthO", Vector3.zero,
                new Vector3(0.072f, 0.092f, 0.040f), Glossy(Hex(0x7C2D3E)),
                Vector3.zero, 0f, 0f, false);
            PrimitiveBuilder.Blob(mouthFear, "Tongue", new Vector3(0f, -0.026f, 0.014f),
                new Vector3(0.042f, 0.030f, 0.026f), SkinM(Hex(0xFF8FA3)),
                Vector3.zero, 0f, 0f, false);
            PrimitiveBuilder.Torus(mouthFear, "LipRing", new Vector3(0f, 0f, 0.016f),
                0.040f, 0.013f, lip, Vector3.zero, false);
            mouthFear.gameObject.SetActive(false);

            // Grand rire de joie/victoire (masqué par défaut).
            Transform mouthJoy = PrimitiveBuilder.Group(mouth, "MouthJoy",
                new Vector3(0f, -0.026f, 0.012f));
            PrimitiveBuilder.Blob(mouthJoy, "MouthOpen", Vector3.zero,
                new Vector3(0.165f, 0.125f, 0.048f), Glossy(Hex(0x7C2D3E)),
                Vector3.zero, 0f, 0.12f, false);
            PrimitiveBuilder.RoundedBox(mouthJoy, "Teeth", new Vector3(0f, 0.030f, 0.018f),
                new Vector3(0.130f, 0.042f, 0.020f), 0.015f, Glossy(Color.white),
                Vector3.zero, false);
            PrimitiveBuilder.Blob(mouthJoy, "Tongue", new Vector3(0f, -0.042f, 0.020f),
                new Vector3(0.096f, 0.046f, 0.034f), SkinM(Hex(0xFF8FA3)),
                Vector3.zero, 0f, 0f, false);
            mouthJoy.gameObject.SetActive(false);
        }

        /// <summary>Assombrit une couleur (anneau limbique, ombres de mèches).</summary>
        private static Color Darken(Color c, float factor)
        {
            return new Color(c.r * factor, c.g * factor, c.b * factor, c.a);
        }

        /// <summary>Éclaircit une couleur vers le blanc (reflets de cheveux).</summary>
        private static Color Lighten(Color c, float amount)
        {
            return Color.Lerp(c, Color.white, Mathf.Clamp01(amount));
        }

        private static Transform BuildArm(Transform hips, int side, Material sleeve,
            Palette pal, BodySpec body, out Transform forearm)
        {
            string suffix = side < 0 ? "L" : "R";
            Transform arm = PrimitiveBuilder.Group(hips, "Arm" + suffix,
                new Vector3(side * body.ShoulderX, 0.42f, 0f));
            PrimitiveBuilder.Blob(arm, "Shoulder", new Vector3(side * 0.02f, 0.01f, 0f),
                new Vector3(0.285f, 0.275f, 0.27f), sleeve, Vector3.zero, 0.15f, 0f);
            PrimitiveBuilder.CapsuleBetween(arm, "UpperArm",
                new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.30f, 0f), body.ArmThick, sleeve);
            forearm = PrimitiveBuilder.Group(arm, "Forearm" + suffix, new Vector3(0f, -0.32f, 0f));
            PrimitiveBuilder.CapsuleBetween(forearm, "ForearmMesh",
                new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.24f, 0f),
                body.ArmThick * 0.87f, sleeve);
            // Manchette évasée en lathe (fourrure Niko/Santa, accent sinon).
            Vector2[] cuffProfile =
            {
                new Vector2(0.082f, -0.20f), new Vector2(0.104f, -0.25f),
                new Vector2(0.124f, -0.31f), new Vector2(0.114f, -0.345f)
            };
            PrimitiveBuilder.Lathe(forearm, "Cuff", Vector3.zero, cuffProfile,
                body.CuffFur ? Fur(body.Cuff) : Fabric(body.Cuff),
                Vector3.zero, 20);
            if (body.Mitten)
            {
                BuildMitten(forearm, side, Leather(body.Hand),
                    body.CuffFur ? Fur(Cream) : Fabric(body.Cuff));
            }
            else
            {
                // Main ronde + pouce discret.
                PrimitiveBuilder.Blob(forearm, "Hand", new Vector3(0f, -0.385f, 0.01f),
                    new Vector3(0.165f, 0.185f, 0.165f), SkinM(body.Hand),
                    Vector3.zero, 0.05f, 0.15f);
                PrimitiveBuilder.CapsuleBetween(forearm, "Thumb",
                    new Vector3(-side * 0.055f, -0.355f, 0.045f),
                    new Vector3(-side * 0.115f, -0.425f, 0.075f), 0.070f, SkinM(body.Hand));
                // Sillons de doigts fusionnés : la main se lit comme une
                // vraie petite main cartoon, pas une boule.
                Vector3[] grooveFrom = new Vector3[3];
                Vector3[] grooveTo = new Vector3[3];
                for (int i = 0; i < 3; i++)
                {
                    float gx = (i - 1) * 0.048f;
                    grooveFrom[i] = new Vector3(gx, -0.415f, 0.082f);
                    grooveTo[i] = new Vector3(gx, -0.468f, 0.058f);
                }
                PrimitiveBuilder.MergedCapsules(forearm, "FingerGrooves",
                    grooveFrom, grooveTo, 0.016f, SkinM(Darken(body.Hand, 0.78f)), false);
            }
            return arm;
        }

        private static Transform BuildLeg(Transform hips, int side, Material pants,
            Palette pal, BodySpec body, out Transform shin)
        {
            string suffix = side < 0 ? "L" : "R";
            Material shoes = Leather(pal.Shoes);
            Transform leg = PrimitiveBuilder.Group(hips, "Leg" + suffix,
                new Vector3(side * 0.16f, -0.04f, 0f));
            PrimitiveBuilder.CapsuleBetween(leg, "Thigh",
                new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.30f, 0f), body.LegThick, pants);
            shin = PrimitiveBuilder.Group(leg, "Shin" + suffix, new Vector3(0f, -0.34f, 0f));

            switch (body.Legs)
            {
                case LegStyle.BootFur:
                {
                    // Tige de botte en lathe + revers fourrure festonné.
                    Vector2[] bootProfile =
                    {
                        new Vector2(0.00f, -0.34f), new Vector2(0.095f, -0.33f),
                        new Vector2(0.105f, -0.20f), new Vector2(0.115f, -0.08f),
                        new Vector2(0.135f, -0.015f), new Vector2(0.130f, 0.03f)
                    };
                    PrimitiveBuilder.Lathe(shin, "BootShaft", Vector3.zero, bootProfile, shoes,
                        Vector3.zero, 20, true, new Vector3(1f, 1f, 1.08f));
                    PrimitiveBuilder.ScallopRing(shin, "BootFur", new Vector3(0f, 0.015f, 0f),
                        0.125f, 0.10f, 10, Fur(Cream), 1.08f);
                    // Boucle dorée latérale.
                    PrimitiveBuilder.Torus(shin, "BootBuckle",
                        new Vector3(side * 0.118f, -0.16f, 0.02f), 0.042f, 0.013f,
                        Gold(pal.Accent, 0.4f), new Vector3(0f, 90f, 0f), false);
                    break;
                }
                case LegStyle.LacedBoot:
                {
                    Vector2[] bootProfile =
                    {
                        new Vector2(0.00f, -0.34f), new Vector2(0.092f, -0.33f),
                        new Vector2(0.102f, -0.18f), new Vector2(0.112f, -0.04f),
                        new Vector2(0.118f, 0.02f)
                    };
                    PrimitiveBuilder.Lathe(shin, "BootShaft", Vector3.zero, bootProfile, shoes,
                        Vector3.zero, 20, true, new Vector3(1f, 1f, 1.08f));
                    AddLaces(shin, Fabric(pal.Accent), -0.04f, -0.26f, 0.115f);
                    PrimitiveBuilder.Torus(shin, "BootTopBand", new Vector3(0f, 0.005f, 0f),
                        0.112f, 0.024f, Fabric(pal.Secondary), new Vector3(90f, 0f, 0f), false);
                    break;
                }
                case LegStyle.ShortsBoot:
                {
                    // Short : cuisse pantalon, tibia peau, botte safari lacée.
                    PrimitiveBuilder.CapsuleBetween(shin, "ShinMesh",
                        new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.16f, 0f),
                        body.LegThick * 0.72f, SkinM(pal.Skin));
                    Vector2[] bootProfile =
                    {
                        new Vector2(0.00f, -0.34f), new Vector2(0.095f, -0.33f),
                        new Vector2(0.105f, -0.22f), new Vector2(0.115f, -0.13f),
                        new Vector2(0.118f, -0.09f)
                    };
                    PrimitiveBuilder.Lathe(shin, "BootShaft", Vector3.zero, bootProfile, shoes,
                        Vector3.zero, 20, true, new Vector3(1f, 1f, 1.08f));
                    AddLaces(shin, Fabric(Hex(0xD9B36A)), -0.12f, -0.27f, 0.112f);
                    break;
                }
                default: // Sneaker
                    PrimitiveBuilder.CapsuleBetween(shin, "ShinMesh",
                        new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.28f, 0f),
                        body.LegThick * 0.78f, pants);
                    break;
            }

            // Chaussure/botte commune : semelle arrondie, dessus, bout relevé.
            bool boot = body.Legs != LegStyle.Sneaker;
            PrimitiveBuilder.RoundedBox(shin, "Sole", new Vector3(0f, -0.365f, 0.06f),
                new Vector3(0.225f, 0.06f, 0.38f), 0.028f, Leather(body.Sole));
            if (boot)
                PrimitiveBuilder.RoundedBox(shin, "Heel", new Vector3(0f, -0.375f, -0.085f),
                    new Vector3(0.20f, 0.075f, 0.11f), 0.03f, shoes);
            PrimitiveBuilder.RoundedBox(shin, "Shoe", new Vector3(0f, -0.305f, 0.045f),
                new Vector3(0.21f, 0.135f, 0.345f), 0.055f, shoes);
            PrimitiveBuilder.Blob(shin, "Toe", new Vector3(0f, -0.30f, 0.205f),
                new Vector3(0.205f, 0.145f, 0.16f), shoes, Vector3.zero, 0.25f, 0.05f);
            // Crampons de semelle fusionnés (visibles en glissade/saut,
            // signature « chaussure de jeu commercial » de dos).
            Vector3[] treadCenters = new Vector3[5];
            Vector3[] treadSizes = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                treadCenters[i] = new Vector3(0f, -0.398f, -0.085f + i * 0.072f);
                treadSizes[i] = new Vector3(0.195f, 0.030f, 0.048f);
            }
            PrimitiveBuilder.MergedBlobs(shin, "SoleTread", treadCenters, treadSizes,
                Leather(Darken(body.Sole, 0.72f)));
            // Couture du bout de chaussure.
            PrimitiveBuilder.StitchLine(shin, "ToeStitch",
                new Vector3(-0.085f, -0.262f, 0.185f), new Vector3(0.085f, -0.262f, 0.185f),
                Fabric(Cream), 5, 0.014f);
            if (!boot)
            {
                PrimitiveBuilder.RoundedBox(shin, "ShoeStripe", new Vector3(0f, -0.255f, 0.10f),
                    new Vector3(0.215f, 0.04f, 0.11f), 0.018f, Fabric(pal.Accent),
                    Vector3.zero, false);
                AddLaces(shin, Fabric(Cream), -0.20f, -0.29f, 0.16f);
            }
            return leg;
        }

        /// <summary>Lacets croisés fusionnés (1 renderer) sur le devant d'une botte.</summary>
        private static void AddLaces(Transform shin, Material mat, float topY, float bottomY, float z)
        {
            const int rows = 4;
            Vector3[] from = new Vector3[rows * 2];
            Vector3[] to = new Vector3[rows * 2];
            for (int i = 0; i < rows; i++)
            {
                float y0 = Mathf.Lerp(topY, bottomY, i / (float)rows);
                float y1 = Mathf.Lerp(topY, bottomY, (i + 1) / (float)rows);
                from[i * 2] = new Vector3(-0.055f, y0, z);
                to[i * 2] = new Vector3(0.055f, y1, z + 0.012f);
                from[i * 2 + 1] = new Vector3(0.055f, y0, z);
                to[i * 2 + 1] = new Vector3(-0.055f, y1, z + 0.012f);
            }
            PrimitiveBuilder.MergedCapsules(shin, "Laces", from, to, 0.020f, mat, false);
        }

        private static void BuildMitten(Transform forearm, int side, Material main, Material cuff)
        {
            PrimitiveBuilder.Blob(forearm, side < 0 ? "MittenL" : "MittenR",
                new Vector3(0f, -0.395f, 0.015f),
                new Vector3(0.205f, 0.24f, 0.20f), main, Vector3.zero, 0.12f, 0.22f);
            PrimitiveBuilder.CapsuleBetween(forearm, "MittenThumb",
                new Vector3(-side * 0.06f, -0.36f, 0.05f),
                new Vector3(-side * 0.135f, -0.44f, 0.085f), 0.085f, main);
            PrimitiveBuilder.ScallopRing(forearm, "MittenFur", new Vector3(0f, -0.315f, 0.005f),
                0.105f, 0.08f, 9, cuff, 1f, false);
        }

        /// <summary>Ceinture lathe + boucle dorée arrondie.</summary>
        private static void AddBelt(Transform hips, Color beltColor, Color buckleColor, float scaleX)
        {
            Vector2[] beltProfile =
            {
                new Vector2(0.335f, -0.045f), new Vector2(0.360f, 0.0f),
                new Vector2(0.362f, 0.07f), new Vector2(0.340f, 0.115f)
            };
            PrimitiveBuilder.Lathe(hips, "Belt", Vector3.zero, beltProfile, Leather(beltColor),
                Vector3.zero, 28, true, new Vector3(scaleX, 1f, 0.79f));
            float z = 0.282f * (0.79f / 0.80f);
            PrimitiveBuilder.RoundedBox(hips, "Buckle", new Vector3(0f, 0.035f, z),
                new Vector3(0.20f, 0.145f, 0.05f), 0.022f, Gold(buckleColor), Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(hips, "BuckleInner", new Vector3(0f, 0.035f, z + 0.02f),
                new Vector3(0.118f, 0.078f, 0.025f), 0.012f, Leather(beltColor),
                Vector3.zero, false);
            // Clous dorés fusionnés tout autour (lisibles de dos, caméra),
            // en évitant la boucle devant.
            Vector3[] studCenters = new Vector3[9];
            Vector3[] studSizes = new Vector3[9];
            int studIndex = 0;
            for (int i = 0; i < 10 && studIndex < 9; i++)
            {
                float angle = i / 10f * Mathf.PI * 2f;
                float sx = Mathf.Sin(angle) * 0.362f * scaleX;
                float sz = Mathf.Cos(angle) * 0.362f * 0.79f;
                if (sz > 0.20f && Mathf.Abs(sx) < 0.14f) continue; // boucle
                studCenters[studIndex] = new Vector3(sx, 0.035f, sz);
                studSizes[studIndex] = new Vector3(0.038f, 0.038f, 0.038f);
                studIndex++;
            }
            for (int i = studIndex; i < studCenters.Length; i++)
            {
                studCenters[i] = new Vector3(0f, 0.035f, -0.286f);
                studSizes[i] = new Vector3(0.038f, 0.038f, 0.038f);
            }
            PrimitiveBuilder.MergedBlobs(hips, "BeltStuds", studCenters, studSizes,
                Gold(buckleColor, 0.45f));
        }

        /// <summary>Jupe de manteau évasée + ourlet fourrure festonné.</summary>
        private static void AddCoatSkirt(Transform hips, Material coat, float scaleX)
        {
            Vector2[] skirtProfile =
            {
                new Vector2(0.30f, 0.06f), new Vector2(0.345f, -0.08f),
                new Vector2(0.415f, -0.22f), new Vector2(0.45f, -0.32f),
                new Vector2(0.435f, -0.36f)
            };
            PrimitiveBuilder.Lathe(hips, "CoatSkirt", Vector3.zero, skirtProfile, coat,
                Vector3.zero, 28, true, new Vector3(scaleX, 1f, 0.80f));
            PrimitiveBuilder.ScallopRing(hips, "CoatHem", new Vector3(0f, -0.345f, 0f),
                0.435f * scaleX, 0.108f, 18, Fur(Cream), 0.80f / scaleX);
        }

        /// <summary>Patte fourrure devant, suivant le ventre.</summary>
        private static void AddFurFrontTrim(Transform hips, float zScale)
        {
            PrimitiveBuilder.Tube(hips, "FurTrimFront",
                new[]
                {
                    new Vector3(0f, 0.50f, 0.185f * zScale), new Vector3(0f, 0.32f, 0.245f * zScale),
                    new Vector3(0f, 0.12f, 0.27f * zScale), new Vector3(0f, -0.10f, 0.265f * zScale),
                    new Vector3(0f, -0.30f, 0.235f * zScale)
                },
                0.052f, 0.058f, Fur(Cream), 10, false);
        }

        /// <summary>Mini cadeau avec rubans et nœud papillon.</summary>
        private static void GiftMini(Transform parent, Vector3 pos, int boxHex, int ribbonHex,
            float size, float tilt)
        {
            Transform gift = PrimitiveBuilder.Group(parent, "GiftMini", pos,
                new Vector3(0f, tilt * 0.6f, tilt));
            PrimitiveBuilder.RoundedBox(gift, "Box", Vector3.zero,
                new Vector3(size, size, size), size * 0.14f, Glossy(Hex(boxHex)));
            PrimitiveBuilder.RoundedBox(gift, "RibbonA", Vector3.zero,
                new Vector3(size + 0.016f, size + 0.016f, size * 0.34f), size * 0.08f,
                Glossy(Hex(ribbonHex)), Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(gift, "RibbonB", Vector3.zero,
                new Vector3(size * 0.34f, size + 0.016f, size + 0.016f), size * 0.08f,
                Glossy(Hex(ribbonHex)), Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject loop = PrimitiveBuilder.Torus(gift, "BowLoop",
                    new Vector3(side * size * 0.20f, size * 0.56f, 0f),
                    size * 0.16f, size * 0.055f, Glossy(Hex(ribbonHex)),
                    new Vector3(20f, side * 35f, side * 30f), false);
                loop.transform.localScale = new Vector3(1f, 0.65f, 1f);
            }
        }

        /// <summary>Franges d'écharpe fusionnées en éventail.</summary>
        private static void AddFringe(Transform parent, Vector3 end, float width, Material mat)
        {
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

        /// <summary>Lunettes rondes sur le front (Niko orange, Zia cyan, Amira vertes).</summary>
        private static void AddForeheadGoggles(Transform head, Color frame, Color lens,
            float y, float z, float tiltX)
        {
            Transform goggles = PrimitiveBuilder.Group(head, "Goggles",
                new Vector3(0f, y, z), new Vector3(tiltX, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(goggles, "GoggleFrame",
                    new Vector3(side * 0.125f, 0f, 0f), 0.098f, 0.032f,
                    Glossy(frame), Vector3.zero, false);
                PrimitiveBuilder.Disc(goggles, "GoggleLens",
                    new Vector3(side * 0.125f, 0f, 0.012f), 0.082f, 0.018f,
                    MaterialLibrary.GetIceTransparent(new Color(lens.r, lens.g, lens.b, 0.55f), 0.35f),
                    new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Sphere(goggles, "GoggleGlint",
                    new Vector3(side * 0.125f + 0.03f, 0.035f, 0.03f), 0.024f,
                    Glow(Color.white, 0.7f), Vector3.zero, false);
            }
            PrimitiveBuilder.CapsuleBetween(goggles, "GoggleBridge",
                new Vector3(-0.035f, 0.01f, 0f), new Vector3(0.035f, 0.01f, 0f),
                0.032f, Glossy(frame), false);
            // Sangle qui passe derrière la tête.
            PrimitiveBuilder.Tube(head, "GoggleStrap",
                new[]
                {
                    new Vector3(-0.225f, y + 0.01f, z - 0.03f),
                    new Vector3(-0.32f, y + 0.03f, -0.05f),
                    new Vector3(0f, y + 0.05f, -0.30f),
                    new Vector3(0.32f, y + 0.03f, -0.05f),
                    new Vector3(0.225f, y + 0.01f, z - 0.03f)
                },
                0.030f, 0.030f, Fabric(Hex(0x2B2118)), 8, false);
        }

        // ---------- NIKO : enfant téméraire, parka turquoise ----------
        // Silhouette de dos : capuche turquoise à bord fourrure, écharpe
        // rouge à flocon qui flotte, jupe de parka festonnée, bottes rouges.
        private static void DecorateNiko(Rig rig, Palette pal)
        {
            Material parka = Quilted(pal.Primary);
            Material scarfMat = Knit(pal.Secondary);
            Material fur = Fur(Cream);
            Material brown = Leather(Hex(0x7C4A2D));

            // --- Parka : jupe, patte fourrure, fermetures orange, poches ---
            AddCoatSkirt(rig.Hips, parka, 1.04f);
            AddFurFrontTrim(rig.Hips, 1f);
            for (int i = 0; i < 3; i++)
            {
                // Brandebourgs orange (fiche veste orange) sur la patte.
                PrimitiveBuilder.CapsuleBetween(rig.Hips, "Toggle",
                    new Vector3(-0.085f, 0.38f - i * 0.20f, 0.262f - i * 0.006f),
                    new Vector3(0.085f, 0.38f - i * 0.20f, 0.262f - i * 0.006f),
                    0.034f, Fabric(pal.Accent), false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "ParkaPocket",
                    new Vector3(side * 0.24f, -0.16f, 0.27f),
                    new Vector3(0.19f, 0.17f, 0.055f), 0.035f,
                    Fabric(pal.Accent), new Vector3(-8f, side * -20f, 0f), false);
                PrimitiveBuilder.CapsuleBetween(rig.Hips, "ParkaPocketTrim",
                    new Vector3(side * 0.16f, -0.082f, 0.29f),
                    new Vector3(side * 0.32f, -0.082f, 0.24f), 0.045f, fur, false);
            }
            AddBelt(rig.Hips, Hex(0x5C3D24), pal.Accent, 1.04f);

            // Bandoulière + sacoche marron (référence image), lisible de dos.
            PrimitiveBuilder.Ribbon(rig.Hips, "SatchelStrap",
                new[]
                {
                    new Vector3(-0.20f, 0.52f, -0.24f), new Vector3(-0.26f, 0.40f, 0.05f),
                    new Vector3(-0.05f, 0.22f, 0.28f), new Vector3(0.22f, 0.02f, 0.24f)
                },
                0.075f, 0.028f, brown, Vector3.right, false);
            PrimitiveBuilder.Ribbon(rig.Hips, "SatchelStrapBack",
                new[]
                {
                    new Vector3(0.24f, -0.02f, -0.20f), new Vector3(0.02f, 0.22f, -0.30f),
                    new Vector3(-0.20f, 0.52f, -0.24f)
                },
                0.075f, 0.028f, brown, Vector3.right, false);
            Transform satchel = PrimitiveBuilder.Group(rig.Hips, "Accessory",
                new Vector3(0.36f, -0.10f, -0.10f), new Vector3(0f, -18f, 6f));
            PrimitiveBuilder.RoundedBox(satchel, "Satchel", Vector3.zero,
                new Vector3(0.26f, 0.30f, 0.13f), 0.05f, brown);
            PrimitiveBuilder.RoundedBox(satchel, "SatchelFlap", new Vector3(0f, 0.09f, -0.055f),
                new Vector3(0.27f, 0.15f, 0.04f), 0.03f, Leather(Hex(0x5C3D24)),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(satchel, "SatchelClasp", new Vector3(0f, 0.02f, -0.085f),
                0.055f, Gold(pal.Accent, 0.5f), Vector3.zero, false);

            // --- Capuche (nœud Hat : rebondit) + bord fourrure festonné ---
            Transform hood = PrimitiveBuilder.Group(rig.Head, "Hat", new Vector3(0f, 0.04f, -0.05f));
            PrimitiveBuilder.Blob(hood, "HoodShell", new Vector3(0f, 0.06f, -0.10f),
                new Vector3(0.80f, 0.82f, 0.74f), parka, Vector3.zero, 0.10f, 0.05f);
            // Anneau fourrure autour du visage : tore + festons fusionnés.
            GameObject hoodTrim = PrimitiveBuilder.Torus(hood, "HoodTrim",
                new Vector3(0f, 0.05f, 0.17f), 0.335f, 0.085f, fur);
            hoodTrim.transform.localScale = new Vector3(1f, 1.10f, 1f);
            Transform trimBeads = PrimitiveBuilder.Group(hood, "HoodTrimBeads",
                new Vector3(0f, 0.05f, 0.20f), new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.ScallopRing(trimBeads, "HoodBeads", Vector3.zero,
                0.345f, 0.125f, 16, fur, 1.10f);
            // Petit flocon brodé au dos de la capuche (signature caméra).
            PrimitiveBuilder.Snowflake(hood, "HoodFlake", new Vector3(0f, 0.16f, -0.46f),
                0.24f, Glow(Cream, 0.25f), new Vector3(0f, 180f, 0f));

            // Cheveux bruns : frange en mèches sous la capuche + côtés.
            Material hair = HairM(pal.Hair);
            float[] tuftX = { -0.17f, -0.06f, 0.06f, 0.17f };
            for (int i = 0; i < tuftX.Length; i++)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairTuft",
                    new Vector3(tuftX[i], 0.30f, 0.20f - Mathf.Abs(tuftX[i]) * 0.25f),
                    new Vector3(0.15f, 0.24f, 0.13f), hair,
                    new Vector3(168f, 0f, tuftX[i] * 60f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.27f, 0.08f, 0.10f),
                    new Vector3(0.13f, 0.30f, 0.16f), hair,
                    new Vector3(180f, 0f, side * 8f));
            }
            // Cordons de capuche à embouts dorés, qui pendent sur la parka.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(rig.Hips, "HoodDrawstring",
                    new[]
                    {
                        new Vector3(side * 0.13f, 0.52f, 0.20f),
                        new Vector3(side * 0.16f, 0.40f, 0.26f),
                        new Vector3(side * 0.15f, 0.30f, 0.27f)
                    },
                    0.018f, 0.016f, Fabric(Cream), 8, false);
                PrimitiveBuilder.Sphere(rig.Hips, "DrawstringTip",
                    new Vector3(side * 0.15f, 0.285f, 0.27f), 0.042f,
                    Gold(pal.Accent, 0.5f), Vector3.zero, false);
                PrimitiveBuilder.StitchLine(rig.Hips, "PocketStitch",
                    new Vector3(side * 0.165f, -0.095f, 0.305f),
                    new Vector3(side * 0.315f, -0.095f, 0.26f), Fabric(Cream), 4, 0.013f);
            }
            // Bande réfléchissante dos de parka (lisible caméra, nuit).
            PrimitiveBuilder.RoundedBox(rig.Hips, "BackReflectStripe",
                new Vector3(0f, 0.34f, -0.255f), new Vector3(0.44f, 0.055f, 0.03f),
                0.012f, Glow(Hex(0xBFEFFF), 0.55f), Vector3.zero, false);
            // Lunettes orange relevées sur la capuche (fiche téméraire).
            AddForeheadGoggles(rig.Head, pal.Accent, Hex(0x2B3A4A), 0.40f, 0.22f, -18f);

            // --- Écharpe rouge à flocon (nœud Scarf : follow-through) ---
            GameObject scarfRing = PrimitiveBuilder.Torus(rig.Hips, "ScarfRing",
                new Vector3(0f, 0.485f, 0.015f), 0.205f, 0.080f, scarfMat,
                new Vector3(90f, 0f, 0f));
            scarfRing.transform.localScale = new Vector3(1f, 0.88f, 1f);
            PrimitiveBuilder.Blob(rig.Hips, "ScarfKnot", new Vector3(0.17f, 0.465f, 0.15f),
                new Vector3(0.17f, 0.15f, 0.15f), scarfMat, new Vector3(0f, 0f, -18f), 0.1f, 0.1f);
            Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf",
                new Vector3(0.14f, 0.52f, -0.20f));
            Vector3[] tailA =
            {
                new Vector3(0f, 0f, 0f), new Vector3(0.06f, -0.16f, -0.22f),
                new Vector3(0.0f, -0.35f, -0.40f), new Vector3(0.08f, -0.54f, -0.48f)
            };
            Vector3[] tailB =
            {
                new Vector3(-0.26f, -0.02f, 0.01f), new Vector3(-0.33f, -0.15f, -0.18f),
                new Vector3(-0.27f, -0.31f, -0.33f), new Vector3(-0.34f, -0.44f, -0.41f)
            };
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailA", tailA, 0.20f, 0.048f, scarfMat);
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailB", tailB, 0.165f, 0.045f,
                Fabric(Hex(0xB91C3A)));
            // Flocon blanc brodé au bout du grand pan, face caméra.
            PrimitiveBuilder.Snowflake(scarf, "ScarfFlake",
                new Vector3(0.045f, -0.44f, -0.475f), 0.17f,
                Glow(Cream, 0.30f), new Vector3(-14f, 180f, 0f));
            PrimitiveBuilder.Ribbon(scarf, "ScarfStripeB",
                new[] { new Vector3(-0.28f, -0.325f, -0.345f), new Vector3(-0.315f, -0.395f, -0.385f) },
                0.172f, 0.052f, Fabric(Cream), false);
            // Rayures crème tricotées près des franges (référence image).
            PrimitiveBuilder.Ribbon(scarf, "ScarfStripeA",
                new[] { new Vector3(0.012f, -0.385f, -0.44f), new Vector3(0.045f, -0.455f, -0.465f) },
                0.205f, 0.052f, Knit(Cream), false);
            AddFringe(scarf, tailA[3], 0.20f, scarfMat);
            AddFringe(scarf, tailB[3], 0.165f, scarfMat);
        }

        // ---------- SANTA : Père Noël mignon, refait de zéro ----------
        // Anti-peur : barbe NUAGE ronde (aucune pointe), joues roses bien
        // visibles au-dessus de la barbe, yeux doux enfoncés, petit sourire
        // sous une moustache tombante, bonnet souple, ventre rond.
        private static void DecorateSanta(Rig rig, Palette pal)
        {
            Material coat = Fabric(pal.Primary);
            Material fur = Fur(Cream);
            Material furShade = Fur(Hex(0xE4EBF6));
            Material brown = Leather(Hex(0x7C4A2D));
            Material sackMat = Fabric(Hex(0x9A3412));

            // --- Manteau premium : jupe, patte fourrure, boutons or, poches ---
            AddCoatSkirt(rig.Hips, coat, 1.20f);
            AddFurFrontTrim(rig.Hips, 1.12f);
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(rig.Hips, "GoldButton",
                    new Vector3(0.16f, 0.40f - i * 0.19f, 0.26f - i * 0.008f),
                    0.058f, Gold(pal.Accent, 0.45f), Vector3.zero, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "CoatPocket",
                    new Vector3(side * 0.28f, -0.17f, 0.29f),
                    new Vector3(0.19f, 0.16f, 0.055f), 0.035f,
                    Fabric(Hex(0xA81624)), new Vector3(-8f, side * -20f, 0f), false);
                PrimitiveBuilder.CapsuleBetween(rig.Hips, "CoatPocketTrim",
                    new Vector3(side * 0.20f, -0.095f, 0.315f),
                    new Vector3(side * 0.36f, -0.095f, 0.26f), 0.045f, fur, false);
            }
            // Col fourrure festonné.
            GameObject collar = PrimitiveBuilder.Torus(rig.Hips, "FurCollar",
                new Vector3(0f, 0.50f, 0f), 0.24f, 0.088f, fur, new Vector3(90f, 0f, 0f));
            collar.transform.localScale = new Vector3(1f, 0.85f, 1f);
            PrimitiveBuilder.ScallopRing(rig.Hips, "FurCollarBeads", new Vector3(0f, 0.515f, 0f),
                0.25f, 0.118f, 14, fur, 0.85f);
            AddBelt(rig.Hips, Hex(0x241A14), pal.Accent, 1.20f);

            // --- Barbe nuage (nœud Beard) : profil lathe ROND, bas festonné ---
            // Reculée et abaissée : joues roses et sourire restent visibles
            // devant la barbe (jamais de visage avalé par la masse blanche).
            Transform beard = PrimitiveBuilder.Group(rig.Head, "Beard",
                new Vector3(0f, -0.13f, 0.03f), new Vector3(-10f, 0f, 0f));
            Vector2[] beardProfile =
            {
                new Vector2(0.00f, -0.46f), new Vector2(0.14f, -0.44f),
                new Vector2(0.22f, -0.34f), new Vector2(0.265f, -0.18f),
                new Vector2(0.275f, -0.02f), new Vector2(0.25f, 0.10f),
                new Vector2(0.19f, 0.18f), new Vector2(0.00f, 0.22f)
            };
            PrimitiveBuilder.Lathe(beard, "BeardMain", Vector3.zero, beardProfile, fur,
                Vector3.zero, 26, true, new Vector3(1.16f, 1f, 0.82f));
            // Lobes duveteux au bas et sur les côtés : silhouette nuage.
            float[] lobeX = { -0.22f, -0.11f, 0f, 0.11f, 0.22f };
            for (int i = 0; i < lobeX.Length; i++)
            {
                PrimitiveBuilder.FluffyBall(beard, "BeardLobe",
                    new Vector3(lobeX[i], -0.40f + Mathf.Abs(lobeX[i]) * 0.35f,
                        0.10f - Mathf.Abs(lobeX[i]) * 0.18f),
                    0.19f, i % 2 == 0 ? fur : furShade, 7);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.FluffyBall(beard, "BeardCheek",
                    new Vector3(side * 0.27f, -0.08f, 0.06f), 0.22f, fur, 7);
                // Moustache tombante qui encadre le sourire sans le cacher.
                PrimitiveBuilder.TubeFlat(beard, side < 0 ? "MustacheL" : "MustacheR",
                    new[]
                    {
                        new Vector3(side * 0.02f, 0.045f, 0.215f),
                        new Vector3(side * 0.11f, 0.055f, 0.235f),
                        new Vector3(side * 0.19f, 0.01f, 0.20f),
                        new Vector3(side * 0.23f, -0.06f, 0.145f)
                    },
                    0.046f, 0.020f, 0.72f, fur, 10, false);
                // Cheveux latéraux + masse arrière sous le bonnet.
                PrimitiveBuilder.Teardrop(rig.Head, side < 0 ? "HairSideL" : "HairSideR",
                    new Vector3(side * 0.27f, -0.08f, -0.05f),
                    new Vector3(0.17f, 0.40f, 0.22f), furShade,
                    new Vector3(180f, 0f, side * 7f));
            }
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, -0.02f, -0.20f),
                new Vector3(0.52f, 0.50f, 0.28f), furShade, Vector3.zero, 0.1f, 0.25f);
            // Lunettes rondes dorées de grand-père : le visage devient
            // instantanément « Santa adorable », yeux toujours visibles.
            Transform spectacles = PrimitiveBuilder.Group(rig.Head, "Spectacles",
                new Vector3(0f, 0.10f, 0.285f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(spectacles, "SpectacleFrame",
                    new Vector3(side * 0.115f, 0f, 0f), 0.088f, 0.014f,
                    Gold(pal.Accent, 0.55f), Vector3.zero, false);
                PrimitiveBuilder.Tube(spectacles, "SpectacleArm",
                    new[]
                    {
                        new Vector3(side * 0.20f, 0.02f, -0.01f),
                        new Vector3(side * 0.30f, 0.03f, -0.14f),
                        new Vector3(side * 0.31f, 0.0f, -0.26f)
                    },
                    0.011f, 0.011f, Gold(pal.Accent, 0.4f), 8, false);
            }
            PrimitiveBuilder.CapsuleBetween(spectacles, "SpectacleBridge",
                new Vector3(-0.032f, 0.018f, 0f), new Vector3(0.032f, 0.018f, 0f),
                0.024f, Gold(pal.Accent, 0.55f), false);

            // --- Bonnet souple retombant (nœud Hat) + pompon duveteux ---
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.21f, -0.015f), new Vector3(-8f, 0f, 8f));
            Vector2[] hatBandProfile =
            {
                new Vector2(0.275f, -0.055f), new Vector2(0.308f, 0.0f),
                new Vector2(0.302f, 0.07f), new Vector2(0.270f, 0.105f)
            };
            PrimitiveBuilder.Lathe(hat, "HatBand", Vector3.zero, hatBandProfile, fur,
                Vector3.zero, 26, true, new Vector3(1f, 1f, 0.94f));
            PrimitiveBuilder.ScallopRing(hat, "HatBandBeads", new Vector3(0f, -0.035f, 0f),
                0.292f, 0.10f, 15, fur, 0.94f);
            PrimitiveBuilder.Tube(hat, "HatCone",
                new[]
                {
                    new Vector3(0f, 0.03f, 0f), new Vector3(0.015f, 0.24f, -0.02f),
                    new Vector3(0.09f, 0.41f, -0.08f), new Vector3(0.23f, 0.50f, -0.17f),
                    new Vector3(0.37f, 0.48f, -0.26f)
                },
                0.278f, 0.068f, coat, 16);
            PrimitiveBuilder.Star(hat, "HatStar", new Vector3(0f, 0.015f, 0.30f), 0.135f,
                Gold(DesignSystem.PremiumGold, 0.35f), Vector3.zero, false);
            PrimitiveBuilder.Star(hat, "HatStarBack", new Vector3(0f, 0.015f, -0.30f), 0.125f,
                Gold(DesignSystem.PremiumGold, 0.5f), new Vector3(0f, 180f, 0f), false);
            PrimitiveBuilder.FluffyBall(hat, "Pompon", new Vector3(0.40f, 0.465f, -0.28f),
                0.27f, fur, 11);
            PrimitiveBuilder.Sphere(hat, "PomponBell", new Vector3(0.335f, 0.41f, -0.235f),
                0.07f, Gold(pal.Accent, 0.7f), Vector3.zero, false);

            // --- Hotte affaissée pleine de cadeaux (nœud Hotte, vue caméra) ---
            Transform hotte = PrimitiveBuilder.Group(rig.Hips, "Hotte",
                new Vector3(0f, 0.27f, -0.40f));
            Vector2[] sackProfile =
            {
                new Vector2(0.00f, -0.44f), new Vector2(0.215f, -0.42f),
                new Vector2(0.325f, -0.28f), new Vector2(0.372f, -0.06f),
                new Vector2(0.355f, 0.15f), new Vector2(0.30f, 0.30f),
                new Vector2(0.255f, 0.385f)
            };
            PrimitiveBuilder.Lathe(hotte, "Sack", Vector3.zero, sackProfile, sackMat,
                Vector3.zero, 26, true, new Vector3(1f, 1f, 0.72f));
            PrimitiveBuilder.Blob(hotte, "SackBulgeL", new Vector3(-0.255f, -0.16f, -0.08f),
                new Vector3(0.31f, 0.37f, 0.30f), sackMat, Vector3.zero, 0.1f, 0.2f);
            PrimitiveBuilder.Blob(hotte, "SackBulgeR", new Vector3(0.265f, 0.02f, -0.06f),
                new Vector3(0.29f, 0.33f, 0.28f), sackMat, Vector3.zero, 0.15f, 0.1f);
            PrimitiveBuilder.Disc(hotte, "SackInside", new Vector3(0f, 0.365f, 0f), 0.235f, 0.03f,
                Fabric(Hex(0x4A1E0C)));
            GameObject rim = PrimitiveBuilder.Torus(hotte, "SackOpening", new Vector3(0f, 0.385f, 0f),
                0.245f, 0.055f, brown, new Vector3(90f, 0f, 0f));
            rim.transform.localScale = new Vector3(1f, 0.72f, 1f);
            GameObject rope = PrimitiveBuilder.Torus(hotte, "SackRope", new Vector3(0f, 0.30f, 0f),
                0.285f, 0.026f, Fabric(Hex(0xD9B36A)), new Vector3(90f, 0f, 0f), false);
            rope.transform.localScale = new Vector3(1f, 0.74f, 1f);
            PrimitiveBuilder.Blob(hotte, "RopeKnot", new Vector3(0f, 0.30f, -0.225f),
                new Vector3(0.11f, 0.09f, 0.07f), Fabric(Hex(0xD9B36A)),
                Vector3.zero, 0f, 0f, false);
            PrimitiveBuilder.RoundedBox(hotte, "SackPatch", new Vector3(0f, -0.06f, -0.245f),
                new Vector3(0.31f, 0.31f, 0.035f), 0.05f, coat, new Vector3(0f, 0f, 45f), false);
            PrimitiveBuilder.Star(hotte, "SackStar", new Vector3(0f, -0.06f, -0.295f), 0.24f,
                Gold(DesignSystem.PremiumGold, 0.55f), new Vector3(0f, 180f, 0f), false);
            GiftMini(hotte, new Vector3(-0.16f, 0.49f, 0.02f), 0x1D5FA8, 0xFFC247, 0.26f, -13f);
            GiftMini(hotte, new Vector3(0.14f, 0.53f, -0.05f), 0x1F9D66, 0xFF4655, 0.22f, 15f);
            GiftMini(hotte, new Vector3(0.02f, 0.44f, 0.10f), 0x7C3AED, 0xFFF8EC, 0.17f, 6f);
            // Canne en sucre qui dépasse.
            Transform cane = PrimitiveBuilder.Group(hotte, "CandyCane",
                new Vector3(0.27f, 0.38f, 0.05f), new Vector3(0f, 0f, -16f));
            PrimitiveBuilder.Tube(cane, "CaneBody",
                new[]
                {
                    new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.22f, 0f),
                    new Vector3(-0.01f, 0.42f, 0f), new Vector3(-0.08f, 0.54f, 0f),
                    new Vector3(-0.18f, 0.55f, 0f), new Vector3(-0.22f, 0.46f, 0f)
                },
                0.038f, 0.034f, Glossy(Cream), 10, false);
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Torus(cane, "CaneStripe", new Vector3(0f, 0.02f + i * 0.11f, 0f),
                    0.039f, 0.015f, Glossy(pal.Primary), new Vector3(90f, 0f, 0f), false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "StrapL" : "StrapR",
                    new[]
                    {
                        new Vector3(side * 0.22f, 0.52f, -0.32f),
                        new Vector3(side * 0.27f, 0.56f, -0.05f),
                        new Vector3(side * 0.25f, 0.42f, 0.22f),
                        new Vector3(side * 0.21f, 0.16f, 0.29f)
                    },
                    0.095f, 0.032f, brown, Vector3.right, false);
                PrimitiveBuilder.Sphere(hotte, "Bell", new Vector3(side * 0.335f, 0.16f, -0.12f),
                    0.10f, Gold(pal.Accent, 0.7f), Vector3.zero, false);
            }
            PrimitiveBuilder.Sphere(hotte, "RopeBell", new Vector3(0f, 0.205f, -0.245f),
                0.085f, Gold(pal.Accent, 0.75f), Vector3.zero, false);
        }

        // ---------- ZIA : rebelle néon, couettes lilas ----------
        // Silhouette de dos : couettes lilas qui balancent, casquette à
        // l'envers, mini sac étoile néon, bandes lumineuses.
        private static void DecorateZia(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            Material hairShade = HairM(Hex(0x9D7BD8));
            Material cyanGlow = Glow(pal.Secondary, 1.5f);
            Material magentaGlow = Glow(pal.Accent, 1.3f);
            Material dark = Fabric(Hex(0x1B2340));

            // Cheveux : masse arrière, frange balayée, mèches latérales.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.12f, -0.11f),
                new Vector3(0.62f, 0.64f, 0.52f), hair, Vector3.zero, 0.12f, 0.10f);
            PrimitiveBuilder.Blob(rig.Head, "Fringe", new Vector3(-0.06f, 0.32f, 0.17f),
                new Vector3(0.52f, 0.22f, 0.26f), hair, new Vector3(12f, 0f, -10f), 0.2f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.28f, 0.02f, 0.08f),
                    new Vector3(0.14f, 0.36f, 0.17f), hairShade,
                    new Vector3(180f, 0f, side * 10f));
            }
            // Couettes (nœud HairTail : follow-through acrobatique).
            Transform tails = PrimitiveBuilder.Group(rig.Head, "HairTail", new Vector3(0f, 0.34f, -0.04f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(tails, side < 0 ? "PigtailL" : "PigtailR",
                    new[]
                    {
                        new Vector3(side * 0.24f, 0.02f, 0f),
                        new Vector3(side * 0.40f, -0.10f, -0.06f),
                        new Vector3(side * 0.44f, -0.34f, -0.10f),
                        new Vector3(side * 0.38f, -0.56f, -0.08f)
                    },
                    0.105f, 0.045f, hair, 10);
                PrimitiveBuilder.Teardrop(tails, "PigtailTip",
                    new Vector3(side * 0.38f, -0.60f, -0.08f),
                    new Vector3(0.16f, 0.26f, 0.15f), hairShade,
                    new Vector3(180f, 0f, side * -8f));
                PrimitiveBuilder.Torus(tails, "HairTie", new Vector3(side * 0.25f, 0.01f, 0f),
                    0.085f, 0.032f, cyanGlow, new Vector3(20f, 0f, side * 55f), false);
                PrimitiveBuilder.Star(tails, "HairStar", new Vector3(side * 0.30f, -0.06f, 0.07f),
                    0.11f, magentaGlow, Vector3.zero, false);
            }
            // Reflets brillants le long des couettes (mèches lilas claires).
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(tails, "PigtailShine",
                    new[]
                    {
                        new Vector3(side * 0.30f, -0.02f, 0.055f),
                        new Vector3(side * 0.43f, -0.22f, 0.01f),
                        new Vector3(side * 0.42f, -0.44f, -0.01f)
                    },
                    0.026f, 0.016f, HairM(Lighten(pal.Hair, 0.45f)), 8, false);
            }
            // Casquette à l'envers : dôme violet, visière cyan dans le dos.
            Transform cap = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.34f, -0.02f), new Vector3(-10f, 0f, -6f));
            PrimitiveBuilder.Blob(cap, "CapDome", new Vector3(0f, 0.02f, 0f),
                new Vector3(0.56f, 0.34f, 0.54f), Fabric(pal.Primary), Vector3.zero, 0.25f, 0f);
            PrimitiveBuilder.RoundedBox(cap, "CapBrim", new Vector3(0f, -0.03f, -0.38f),
                new Vector3(0.40f, 0.045f, 0.30f), 0.02f, Fabric(pal.Accent),
                new Vector3(-8f, 0f, 0f));
            PrimitiveBuilder.Sphere(cap, "CapButton", new Vector3(0f, 0.19f, 0f), 0.075f,
                cyanGlow, Vector3.zero, false);
            PrimitiveBuilder.Star(cap, "CapStar", new Vector3(0f, 0.05f, 0.275f), 0.14f,
                magentaGlow, Vector3.zero, false);
            // Lunettes cyan relevées sur la casquette.
            AddForeheadGoggles(rig.Head, pal.Secondary, pal.Secondary, 0.42f, 0.20f, -22f);

            // Casque audio autour du cou : arceau + coques néon.
            Transform phones = PrimitiveBuilder.Group(rig.Hips, "Accessory",
                new Vector3(0f, 0.50f, 0.02f));
            PrimitiveBuilder.Tube(phones, "PhoneBand",
                new[]
                {
                    new Vector3(-0.24f, -0.02f, 0.06f), new Vector3(-0.20f, -0.16f, 0.16f),
                    new Vector3(0f, -0.20f, 0.20f), new Vector3(0.20f, -0.16f, 0.16f),
                    new Vector3(0.24f, -0.02f, 0.06f)
                },
                0.032f, 0.032f, dark, 8, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(phones, "EarCup", new Vector3(side * 0.26f, -0.03f, 0.05f),
                    0.115f, 0.085f, dark, new Vector3(0f, 0f, 90f));
                PrimitiveBuilder.Torus(phones, "EarCupGlow", new Vector3(side * 0.305f, -0.03f, 0.05f),
                    0.082f, 0.026f, side < 0 ? cyanGlow : magentaGlow,
                    new Vector3(0f, 90f, 0f), false);
            }

            // Veste ouverte sur top clair, zip cyan, ceinture + pochette.
            PrimitiveBuilder.RoundedBox(rig.Hips, "Top", new Vector3(0f, 0.26f, 0.225f),
                new Vector3(0.34f, 0.52f, 0.09f), 0.04f, Fabric(pal.Shirt),
                new Vector3(-4f, 0f, 0f), false);
            PrimitiveBuilder.Tube(rig.Hips, "Zip",
                new[]
                {
                    new Vector3(0f, 0.50f, 0.255f), new Vector3(0f, 0.28f, 0.285f),
                    new Vector3(0f, 0.04f, 0.285f)
                },
                0.024f, 0.024f, cyanGlow, 8, false);
            PrimitiveBuilder.Star(rig.Hips, "TopStar", new Vector3(0.10f, 0.36f, 0.285f), 0.13f,
                magentaGlow, Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                // Revers de veste + bande néon sur la manche.
                PrimitiveBuilder.RoundedBox(rig.Hips, "JacketPanel",
                    new Vector3(side * 0.235f, 0.28f, 0.21f),
                    new Vector3(0.20f, 0.52f, 0.07f), 0.035f, Fabric(pal.Primary),
                    new Vector3(-4f, side * -22f, side * 4f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "SleeveStripe",
                    new Vector3(0f, -0.10f, 0f), 0.098f, 0.026f,
                    side < 0 ? cyanGlow : magentaGlow, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "Bracelet",
                    new Vector3(0f, -0.26f, 0f), 0.092f, 0.028f,
                    side < 0 ? magentaGlow : cyanGlow, new Vector3(90f, 0f, 0f), false);
            }
            // Micro-casque : perche + capsule néon près de la bouche.
            PrimitiveBuilder.Tube(phones, "MicBoom",
                new[]
                {
                    new Vector3(0.26f, -0.08f, 0.08f), new Vector3(0.24f, -0.18f, 0.20f),
                    new Vector3(0.14f, -0.22f, 0.26f)
                },
                0.016f, 0.016f, dark, 8, false);
            PrimitiveBuilder.Sphere(phones, "MicTip", new Vector3(0.125f, -0.225f, 0.265f),
                0.045f, magentaGlow, Vector3.zero, false);
            // Ourlets de short néon + chaussettes rayées (silhouette jambes).
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(side < 0 ? rig.LegL : rig.LegR, "ShortsHem",
                    new Vector3(0f, -0.27f, 0f), 0.122f, 0.028f,
                    side < 0 ? cyanGlow : magentaGlow, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ShinL : rig.ShinR, "SockStripe",
                    new Vector3(0f, -0.16f, 0f), 0.098f, 0.024f, Fabric(Cream),
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ShinL : rig.ShinR, "SockStripe2",
                    new Vector3(0f, -0.215f, 0f), 0.098f, 0.020f,
                    side < 0 ? magentaGlow : cyanGlow, new Vector3(90f, 0f, 0f), false);
            }
            AddBelt(rig.Hips, Hex(0x141B33), pal.Secondary, 0.98f);
            PrimitiveBuilder.RoundedBox(rig.Hips, "HipPouch", new Vector3(0.33f, -0.06f, 0.10f),
                new Vector3(0.17f, 0.22f, 0.11f), 0.04f, dark, new Vector3(0f, -20f, 0f));
            // Bande lumineuse dos + mini sac néon étoile (vue caméra).
            PrimitiveBuilder.RoundedBox(rig.Hips, "BackGlowStripe", new Vector3(0f, 0.50f, -0.235f),
                new Vector3(0.10f, 0.20f, 0.03f), 0.012f, magentaGlow, Vector3.zero, false);
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack",
                new Vector3(0f, 0.24f, -0.35f));
            PrimitiveBuilder.RoundedBox(pack, "MiniPack", Vector3.zero,
                new Vector3(0.42f, 0.50f, 0.21f), 0.08f, dark);
            PrimitiveBuilder.RoundedBox(pack, "PackPocket", new Vector3(0f, -0.10f, -0.115f),
                new Vector3(0.28f, 0.22f, 0.04f), 0.03f, Fabric(pal.Primary),
                Vector3.zero, false);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, 0.10f, -0.125f), 0.26f,
                magentaGlow, new Vector3(0f, 180f, 0f), false);
            PrimitiveBuilder.Torus(pack, "PackRing", new Vector3(0f, 0.10f, -0.12f),
                0.17f, 0.020f, cyanGlow, Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "PackStrapL" : "PackStrapR",
                    new[]
                    {
                        new Vector3(side * 0.16f, 0.52f, -0.28f),
                        new Vector3(side * 0.22f, 0.54f, 0.0f),
                        new Vector3(side * 0.20f, 0.36f, 0.24f)
                    },
                    0.07f, 0.026f, dark, Vector3.right, false);
            }
        }

        // ---------- KAI : explorateur safari, jumelles et grappin ----------
        // Silhouette de dos : gros sac vert/brun, tapis roulé orange,
        // lanterne qui balance, chapeau safari.
        private static void DecorateKai(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            Material vest = Fabric(pal.Primary);
            Material brown = Leather(pal.Accent);
            Material cream = Fabric(pal.Shirt);

            // Cheveux bruns coiffés, mèche latérale.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.14f, -0.09f),
                new Vector3(0.60f, 0.56f, 0.52f), hair, Vector3.zero, 0.18f, 0.05f);
            PrimitiveBuilder.Blob(rig.Head, "Fringe", new Vector3(0.05f, 0.33f, 0.16f),
                new Vector3(0.50f, 0.20f, 0.25f), hair, new Vector3(14f, 0f, 8f), 0.2f, 0f);
            // Chapeau explorateur (nœud Hat) : bord large, dôme, bandeau cuir.
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.30f, -0.01f), new Vector3(7f, 0f, -5f));
            PrimitiveBuilder.Disc(hat, "HatBrim", Vector3.zero, 0.385f, 0.04f,
                Fabric(Hex(0xC9A86A)));
            PrimitiveBuilder.Blob(hat, "HatDome", new Vector3(0f, 0.08f, 0f),
                new Vector3(0.46f, 0.34f, 0.46f), Fabric(Hex(0xC9A86A)),
                Vector3.zero, 0.22f, 0f);
            PrimitiveBuilder.Cylinder(hat, "HatBand", new Vector3(0f, 0.035f, 0f),
                0.24f, 0.09f, brown);
            PrimitiveBuilder.Star(hat, "HatBadge", new Vector3(0f, 0.05f, 0.245f), 0.12f,
                Gold(DesignSystem.PremiumGold, 0.4f), Vector3.zero, false);

            // Jugulaire cuir du chapeau safari + perle bois.
            PrimitiveBuilder.Tube(rig.Head, "HatChinStrap",
                new[]
                {
                    new Vector3(-0.30f, 0.28f, 0f), new Vector3(-0.27f, 0.02f, 0.10f),
                    new Vector3(0f, -0.14f, 0.16f), new Vector3(0.27f, 0.02f, 0.10f),
                    new Vector3(0.30f, 0.28f, 0f)
                },
                0.014f, 0.014f, brown, 8, false);
            PrimitiveBuilder.Sphere(rig.Head, "ChinStrapBead", new Vector3(0f, -0.155f, 0.165f),
                0.040f, Leather(Hex(0xC9A86A)), Vector3.zero, false);
            // Manches roulées + montre-bracelet boussole au poignet gauche.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "RolledSleeve",
                    new Vector3(0f, -0.06f, 0f), 0.102f, 0.034f, cream,
                    new Vector3(90f, 0f, 0f), false);
            }
            PrimitiveBuilder.Torus(rig.ForearmL, "WatchStrap", new Vector3(0f, -0.27f, 0f),
                0.092f, 0.026f, brown, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Cylinder(rig.ForearmL, "WatchFace", new Vector3(0f, -0.27f, 0.095f),
                0.052f, 0.028f, Gold(DesignSystem.PremiumGold, 0.4f),
                new Vector3(90f, 0f, 0f));
            // Gilet vert ouvert sur chemise beige, poches, boutons.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "VestPanel",
                    new Vector3(side * 0.225f, 0.27f, 0.205f),
                    new Vector3(0.22f, 0.54f, 0.08f), 0.04f, vest,
                    new Vector3(-4f, side * -24f, side * 3f), false);
                PrimitiveBuilder.RoundedBox(rig.Hips, "VestPocket",
                    new Vector3(side * 0.21f, 0.12f, 0.255f),
                    new Vector3(0.16f, 0.15f, 0.045f), 0.03f, Fabric(Hex(0x166534)),
                    new Vector3(-4f, side * -18f, 0f), false);
                PrimitiveBuilder.Sphere(rig.Hips, "VestButton",
                    new Vector3(side * 0.13f, 0.38f, 0.265f), 0.04f,
                    Gold(DesignSystem.PremiumGold, 0.3f), Vector3.zero, false);
            }
            PrimitiveBuilder.RoundedBox(rig.Hips, "VestBack", new Vector3(0f, 0.30f, -0.24f),
                new Vector3(0.48f, 0.52f, 0.07f), 0.04f, vest, Vector3.zero, false);
            // Patch explorateur cousu au dos du gilet (sous le sac, bords visibles).
            PrimitiveBuilder.StitchLine(rig.Hips, "VestBackStitch",
                new Vector3(-0.20f, 0.52f, -0.278f), new Vector3(0.20f, 0.52f, -0.278f),
                Fabric(Hex(0xD9B36A)), 7, 0.014f);
            // Foulard orange au cou.
            PrimitiveBuilder.Wedge(rig.Hips, "Neckerchief", new Vector3(0f, 0.44f, 0.20f),
                new Vector3(0.24f, 0.20f, 0.10f), Fabric(pal.Secondary),
                new Vector3(180f, 0f, 0f), false);
            AddBelt(rig.Hips, pal.Accent, DesignSystem.PremiumGold, 1.04f);

            // Jumelles au cou : deux tubes, lentilles cyan, sangle.
            Transform binoc = PrimitiveBuilder.Group(rig.Hips, "Accessory",
                new Vector3(0f, 0.30f, 0.30f), new Vector3(10f, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(binoc, "BinocularTube",
                    new Vector3(side * 0.075f, 0f, 0f), 0.062f, 0.17f,
                    Leather(Hex(0x2B2118)), new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Disc(binoc, "BinocularLens",
                    new Vector3(side * 0.075f, 0f, 0.088f), 0.048f, 0.016f,
                    Glow(DesignSystem.ElectricCyan, 0.8f), new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Torus(binoc, "BinocularRing",
                    new Vector3(side * 0.075f, 0f, 0.07f), 0.058f, 0.016f,
                    Gold(DesignSystem.PremiumGold, 0.3f), Vector3.zero, false);
            }
            PrimitiveBuilder.RoundedBox(binoc, "BinocularBridge", new Vector3(0f, 0.01f, 0f),
                new Vector3(0.09f, 0.06f, 0.12f), 0.02f, Leather(Hex(0x2B2118)),
                Vector3.zero, false);
            PrimitiveBuilder.Tube(rig.Hips, "BinocularStrap",
                new[]
                {
                    new Vector3(-0.08f, 0.34f, 0.28f), new Vector3(-0.16f, 0.52f, 0.12f),
                    new Vector3(0f, 0.58f, -0.10f), new Vector3(0.16f, 0.52f, 0.12f),
                    new Vector3(0.08f, 0.34f, 0.28f)
                },
                0.020f, 0.020f, brown, 8, false);

            // Grappin à la ceinture : corde enroulée + crochet métal.
            Transform grapple = PrimitiveBuilder.Group(rig.Hips, "Grapple",
                new Vector3(0.36f, -0.02f, 0.06f));
            PrimitiveBuilder.Torus(grapple, "RopeCoil", Vector3.zero, 0.10f, 0.042f,
                Fabric(Hex(0xD9B36A)), new Vector3(0f, 90f, 0f));
            PrimitiveBuilder.Torus(grapple, "RopeCoil2", new Vector3(0.035f, 0f, 0f),
                0.088f, 0.036f, Fabric(Hex(0xC9A86A)), new Vector3(0f, 90f, 0f), false);
            PrimitiveBuilder.Tube(grapple, "Hook",
                new[]
                {
                    new Vector3(0.02f, -0.08f, 0f), new Vector3(0.03f, -0.20f, 0f),
                    new Vector3(-0.03f, -0.27f, 0f), new Vector3(-0.10f, -0.22f, 0f)
                },
                0.026f, 0.018f,
                MaterialLibrary.GetMetallic(Hex(0xC0C8D8), 0.15f), 8, false);
            // Boussole dorée de l'autre côté.
            PrimitiveBuilder.Cylinder(rig.Hips, "Compass", new Vector3(-0.35f, 0.0f, 0.10f),
                0.075f, 0.035f, Gold(DesignSystem.PremiumGold, 0.35f),
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Star(rig.Hips, "CompassStar", new Vector3(-0.35f, 0.0f, 0.125f),
                0.09f, Glow(Hex(0xD62839), 0.4f), Vector3.zero, false);

            // Gros sac à dos (nœud Backpack) + tapis roulé + carte + lanterne.
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack",
                new Vector3(0f, 0.28f, -0.38f));
            PrimitiveBuilder.Blob(pack, "PackBody", Vector3.zero,
                new Vector3(0.56f, 0.66f, 0.38f), Fabric(Hex(0x2F6B3A)),
                Vector3.zero, 0.20f, 0.12f);
            PrimitiveBuilder.RoundedBox(pack, "PackFlap", new Vector3(0f, 0.22f, -0.15f),
                new Vector3(0.46f, 0.26f, 0.09f), 0.04f, brown, Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(pack, "PackPocket", new Vector3(0f, -0.12f, -0.20f),
                new Vector3(0.32f, 0.28f, 0.06f), 0.04f, cream, Vector3.zero, false);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, -0.12f, -0.24f), 0.20f,
                Gold(DesignSystem.PremiumGold, 0.5f), new Vector3(0f, 180f, 0f), false);
            PrimitiveBuilder.Cylinder(pack, "Bedroll", new Vector3(0f, 0.42f, 0f),
                0.13f, 0.58f, Fabric(pal.Secondary), new Vector3(0f, 0f, 90f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Torus(pack, "BedrollStrap", new Vector3(side * 0.18f, 0.42f, 0f),
                    0.132f, 0.022f, brown, new Vector3(0f, 90f, 0f), false);
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "PackStrapL" : "PackStrapR",
                    new[]
                    {
                        new Vector3(side * 0.20f, 0.54f, -0.30f),
                        new Vector3(side * 0.26f, 0.56f, -0.02f),
                        new Vector3(side * 0.23f, 0.38f, 0.24f),
                        new Vector3(side * 0.20f, 0.14f, 0.27f)
                    },
                    0.085f, 0.030f, brown, Vector3.right, false);
            }
            PrimitiveBuilder.Cylinder(pack, "MapTube", new Vector3(0.31f, -0.02f, -0.05f),
                0.055f, 0.44f, cream, new Vector3(0f, 0f, 8f));
            Transform lantern = PrimitiveBuilder.Group(pack, "Lantern",
                new Vector3(-0.34f, 0.16f, -0.08f));
            PrimitiveBuilder.Cylinder(lantern, "LanternTop", new Vector3(0f, -0.06f, 0f),
                0.075f, 0.05f, brown);
            PrimitiveBuilder.Cylinder(lantern, "LanternGlass", new Vector3(0f, -0.17f, 0f),
                0.062f, 0.15f, Glow(Hex(0xFFD93D), 1.7f));
            PrimitiveBuilder.Cylinder(lantern, "LanternBase", new Vector3(0f, -0.27f, 0f),
                0.07f, 0.04f, brown);
            PrimitiveBuilder.Torus(lantern, "LanternHandle", new Vector3(0f, 0.0f, 0f),
                0.055f, 0.014f, brown, Vector3.zero, false);
        }

        // ---------- AMIRA : championne rousse, orange/turquoise/doré ----------
        // Silhouette de dos : chevelure rousse volumineuse + queue de cheval,
        // sac slim turquoise étoile dorée, bottes lacées.
        private static void DecorateAmira(Rig rig, Palette pal)
        {
            Material hair = HairM(pal.Hair);
            Material hairShade = HairM(Hex(0xC2521B));
            Material gold = Gold(pal.Accent, 0.4f);

            // Chevelure rousse volumineuse : masse, pointes, mèches avant.
            PrimitiveBuilder.Blob(rig.Head, "HairBack", new Vector3(0f, 0.10f, -0.13f),
                new Vector3(0.70f, 0.72f, 0.56f), hair, Vector3.zero, 0.10f, 0.18f);
            float[] spikeX = { -0.26f, -0.13f, 0f, 0.13f, 0.26f };
            for (int i = 0; i < spikeX.Length; i++)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSpike",
                    new Vector3(spikeX[i], 0.38f - Mathf.Abs(spikeX[i]) * 0.22f,
                        -0.06f - Mathf.Abs(spikeX[i]) * 0.30f),
                    new Vector3(0.17f, 0.34f, 0.16f), i % 2 == 0 ? hair : hairShade,
                    new Vector3(-18f, 0f, spikeX[i] * -70f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Teardrop(rig.Head, "HairSide",
                    new Vector3(side * 0.30f, -0.02f, 0.06f),
                    new Vector3(0.16f, 0.44f, 0.19f), hair,
                    new Vector3(180f, 0f, side * 12f));
                PrimitiveBuilder.Teardrop(rig.Head, "HairFront",
                    new Vector3(side * 0.20f, 0.30f, 0.18f),
                    new Vector3(0.14f, 0.26f, 0.13f), hairShade,
                    new Vector3(165f, 0f, side * 28f));
            }
            // Queue de cheval haute (nœud HairTail) + anneau doré.
            Transform tail = PrimitiveBuilder.Group(rig.Head, "HairTail",
                new Vector3(0f, 0.36f, -0.22f));
            PrimitiveBuilder.Tube(tail, "Ponytail",
                new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(0.03f, -0.22f, -0.14f),
                    new Vector3(-0.02f, -0.46f, -0.22f), new Vector3(0.04f, -0.66f, -0.26f)
                },
                0.115f, 0.045f, hair, 10);
            PrimitiveBuilder.Teardrop(tail, "PonytailTip", new Vector3(0.04f, -0.70f, -0.26f),
                new Vector3(0.17f, 0.28f, 0.16f), hairShade, new Vector3(180f, 0f, -6f));
            PrimitiveBuilder.Torus(tail, "HairRing", Vector3.zero, 0.095f, 0.034f,
                gold, new Vector3(35f, 0f, 0f), false);
            // Reflets cuivrés dans la chevelure et la queue de cheval.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(rig.Head, "HairShine",
                    new[]
                    {
                        new Vector3(side * 0.16f, 0.42f, -0.10f),
                        new Vector3(side * 0.30f, 0.24f, -0.16f),
                        new Vector3(side * 0.33f, 0.02f, -0.12f)
                    },
                    0.030f, 0.020f, HairM(Lighten(pal.Hair, 0.42f)), 8, false);
            }
            PrimitiveBuilder.Tube(tail, "PonytailShine",
                new[]
                {
                    new Vector3(0.05f, -0.04f, -0.06f), new Vector3(0.08f, -0.28f, -0.16f),
                    new Vector3(0.03f, -0.52f, -0.22f)
                },
                0.028f, 0.016f, HairM(Lighten(pal.Hair, 0.42f)), 8, false);
            // Lunettes vertes/dorées sur la tête (fiche championne).
            AddForeheadGoggles(rig.Head, Hex(0x1F9D66), Hex(0xFFD93D), 0.40f, 0.21f, -20f);

            // Combinaison : gilet turquoise, zip doré, emblème étoile, numéro.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "VestPanel",
                    new Vector3(side * 0.23f, 0.28f, 0.21f),
                    new Vector3(0.21f, 0.54f, 0.075f), 0.04f, Fabric(pal.Secondary),
                    new Vector3(-4f, side * -23f, side * 3f), false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ArmL : rig.ArmR, "Armband",
                    new Vector3(0f, -0.16f, 0f), 0.115f, 0.032f, gold,
                    new Vector3(90f, 0f, 0f), false);
                // Genouillère dorée.
                PrimitiveBuilder.Blob(side < 0 ? rig.ShinL : rig.ShinR, "KneePad",
                    new Vector3(0f, 0.02f, 0.10f), new Vector3(0.17f, 0.17f, 0.10f),
                    gold, Vector3.zero, 0.1f, 0.1f, false);
            }
            PrimitiveBuilder.Tube(rig.Hips, "Zip",
                new[]
                {
                    new Vector3(0f, 0.52f, 0.24f), new Vector3(0f, 0.30f, 0.285f),
                    new Vector3(0f, 0.06f, 0.285f)
                },
                0.026f, 0.026f, gold, 8, false);
            PrimitiveBuilder.Star(rig.Hips, "ChestEmblem", new Vector3(0f, 0.42f, 0.285f),
                0.16f, Gold(pal.Accent, 0.65f), Vector3.zero, false);
            TextMesh number = PrimitiveBuilder.Label(rig.Hips, "Number",
                new Vector3(0.14f, 0.16f, 0.275f), "7", Cream, 0.20f);
            PrimitiveBuilder.FitLabel(number, 0.20f, 0.22f);
            // Bandes racing turquoise le long des jambes + manchettes de
            // gants dorées : la championne se lit en mouvement, de dos.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Tube(side < 0 ? rig.ShinL : rig.ShinR, "LegStripe",
                    new[]
                    {
                        new Vector3(side * 0.105f, -0.02f, -0.03f),
                        new Vector3(side * 0.115f, -0.18f, -0.03f),
                        new Vector3(side * 0.110f, -0.32f, -0.02f)
                    },
                    0.024f, 0.024f, Fabric(pal.Secondary), 8, false);
                PrimitiveBuilder.Torus(side < 0 ? rig.ForearmL : rig.ForearmR, "GloveCuff",
                    new Vector3(0f, -0.28f, 0f), 0.096f, 0.030f, gold,
                    new Vector3(90f, 0f, 0f), false);
            }
            AddBelt(rig.Hips, Hex(0x5C3D24), pal.Accent, 1.00f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(rig.Hips, "BeltPouch",
                    new Vector3(side * 0.32f, -0.05f, 0.08f),
                    new Vector3(0.16f, 0.20f, 0.11f), 0.04f, Fabric(pal.Secondary),
                    new Vector3(0f, side * -18f, 0f));
                PrimitiveBuilder.Sphere(rig.Hips, "PouchClasp",
                    new Vector3(side * 0.345f, 0.01f, 0.135f), 0.045f, gold,
                    Vector3.zero, false);
            }
            // Écharpe courte turquoise dans le dos (nœud Scarf).
            Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf",
                new Vector3(-0.06f, 0.52f, -0.24f));
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailA",
                new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(0.03f, -0.26f, -0.16f),
                    new Vector3(-0.02f, -0.48f, -0.28f)
                },
                0.19f, 0.045f, Knit(pal.Secondary));
            PrimitiveBuilder.Ribbon(scarf, "ScarfTailB",
                new[]
                {
                    new Vector3(0.15f, -0.02f, 0.01f), new Vector3(0.19f, -0.22f, -0.13f),
                    new Vector3(0.14f, -0.38f, -0.23f)
                },
                0.15f, 0.042f, Fabric(pal.Primary));
            PrimitiveBuilder.Star(scarf, "ScarfStar", new Vector3(-0.01f, -0.40f, -0.30f),
                0.13f, Gold(pal.Accent, 0.55f), new Vector3(0f, 180f, 0f), false);

            // Sac slim turquoise + étoile dorée + gourde (vue caméra).
            Transform pack = PrimitiveBuilder.Group(rig.Hips, "Backpack",
                new Vector3(0f, 0.30f, -0.36f));
            PrimitiveBuilder.RoundedBox(pack, "SlimPack", Vector3.zero,
                new Vector3(0.44f, 0.56f, 0.21f), 0.09f, Fabric(pal.Secondary));
            PrimitiveBuilder.RoundedBox(pack, "PackStripe", new Vector3(0f, 0.16f, -0.11f),
                new Vector3(0.45f, 0.09f, 0.03f), 0.012f, Fabric(pal.Primary),
                Vector3.zero, false);
            PrimitiveBuilder.Star(pack, "PackStar", new Vector3(0f, -0.06f, -0.125f), 0.28f,
                Gold(pal.Accent, 0.6f), new Vector3(0f, 180f, 0f), false);
            TextMesh backNumber = PrimitiveBuilder.Label(pack, "BackNumber",
                new Vector3(0f, 0.17f, -0.135f), "7", Cream, 0.20f);
            backNumber.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            PrimitiveBuilder.FitLabel(backNumber, 0.20f, 0.22f);
            PrimitiveBuilder.Cylinder(pack, "Bottle", new Vector3(0.27f, -0.06f, 0f),
                0.062f, 0.26f, Glow(DesignSystem.ElectricCyan, 0.45f));
            PrimitiveBuilder.Cylinder(pack, "BottleCap", new Vector3(0.27f, 0.10f, 0f),
                0.04f, 0.06f, gold);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Ribbon(rig.Hips, side < 0 ? "PackStrapL" : "PackStrapR",
                    new[]
                    {
                        new Vector3(side * 0.17f, 0.54f, -0.29f),
                        new Vector3(side * 0.23f, 0.55f, 0.0f),
                        new Vector3(side * 0.21f, 0.37f, 0.24f)
                    },
                    0.075f, 0.028f, Fabric(pal.Primary), Vector3.right, false);
            }
        }
    }
}
