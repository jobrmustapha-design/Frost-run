using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Géométrie 3D des tenues/accessoires V4, attachée au rig animé de
    /// HeroFactory (Hips/Head/ArmL/R/ForearmL/R/LegL/R/ShinL/R) : les
    /// pièces suivent course, saut, glissade et présentation.
    ///
    /// RÈGLE ANTI-RECOLORIAGE : chaque thème construit une silhouette
    /// différente (pièces listées dans OutfitDefinition.PiecesFr) et
    /// masque les pièces signature incompatibles du héros (chapeau de
    /// base sous un bonnet de Noël, sac à dos sous une cape...). Le visage
    /// n'est jamais couvert : visières/bandeaux vivent sur le front
    /// (y local tête &gt;= 0,20, yeux vers y 0), lunettes autour des yeux.
    /// Coordonnées : repère Hips (y 0 = hanches, torse rayon ~0,34,
    /// poitrine z +0,27, tête pivot y +0,605, crâne centre +0,07).
    /// Budget : 10-22 renderers par tenue, matériaux partagés
    /// MaterialLibrary, petites pièces sans ombre portée.
    /// </summary>
    public static class WardrobeGeometry
    {
        /// <summary>Applique tenue + accessoires effectifs sur un modèle
        /// fraîchement créé par HeroFactory. Classique sans accessoire =
        /// modèle d'origine inchangé.</summary>
        public static void Apply(GameObject root, CharacterId character,
            OutfitDefinition outfit, List<AccessoryDefinition> accessories)
        {
            if (root == null) return;
            Transform hips = FindDeep(root.transform, "Hips");
            if (hips == null) return;
            var rig = new Rig
            {
                Root = root.transform,
                Hips = hips,
                Head = FindDeep(root.transform, "Head"),
                ArmL = FindDeep(root.transform, "ArmL"),
                ArmR = FindDeep(root.transform, "ArmR"),
                ForearmL = FindDeep(root.transform, "ForearmL"),
                ForearmR = FindDeep(root.transform, "ForearmR"),
                ShinL = FindDeep(root.transform, "ShinL"),
                ShinR = FindDeep(root.transform, "ShinR"),
            };
            if (rig.Head == null) return;

            if (outfit != null && outfit.Theme != OutfitTheme.Classic)
                BuildOutfit(rig, character, outfit);
            if (accessories != null)
                foreach (AccessoryDefinition acc in accessories)
                    BuildAccessory(rig, character, acc);
        }

        private struct Rig
        {
            public Transform Root, Hips, Head, ArmL, ArmR;
            public Transform ForearmL, ForearmR, ShinL, ShinR;
        }

        // ---------- tenues par thème ----------
        private static void BuildOutfit(Rig rig, CharacterId character,
            OutfitDefinition def)
        {
            Transform group = PrimitiveBuilder.Group(rig.Hips,
                "Wardrobe_" + def.Theme, Vector3.zero);
            Material primary = MaterialLibrary.GetFabric(def.PrimaryColor);
            Material secondary = MaterialLibrary.GetFabric(def.SecondaryColor);
            Material accent = MaterialLibrary.GetFabric(def.AccentColor);

            switch (def.Theme)
            {
                case OutfitTheme.Sport: BuildSport(rig, group, primary, secondary, accent, def); break;
                case OutfitTheme.Winter: BuildWinter(rig, group, primary, secondary, accent); break;
                case OutfitTheme.Tropical: BuildTropical(rig, group, primary, secondary, accent); break;
                case OutfitTheme.Christmas: BuildChristmas(rig, group, primary, secondary, accent); break;
                case OutfitTheme.Futuristic: BuildFuturistic(rig, group, primary, secondary, accent, def); break;
                case OutfitTheme.Legendary: BuildLegendary(rig, group, primary, secondary, accent, def); break;
            }
        }

        private static void BuildSport(Rig rig, Transform group,
            Material primary, Material secondary, Material accent,
            OutfitDefinition def)
        {
            HideBase(rig, "Hat");
            // Bandeau frontal (front dégagé, yeux libres).
            PrimitiveBuilder.Torus(rig.Head, "SportHeadband",
                new Vector3(0f, 0.235f, 0.01f), 0.315f, 0.055f, primary,
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Star(rig.Head, "SportHeadbandStar",
                new Vector3(0f, 0.245f, 0.345f), 0.075f,
                MaterialLibrary.GetGold(def.AccentColor, 0.5f),
                Vector3.zero, false);
            // Dossard numéroté sur la poitrine + liseré.
            PrimitiveBuilder.RoundedBox(group, "SportBib",
                new Vector3(0f, 0.16f, 0.285f), new Vector3(0.34f, 0.30f, 0.035f),
                0.03f, secondary, new Vector3(-6f, 0f, 0f), false);
            PrimitiveBuilder.Label(group, "SportBibNumber",
                new Vector3(0f, 0.16f, 0.315f),
                ((int)def.Character + 1).ToString(),
                def.PrimaryColor, 0.20f, new Vector3(0f, 180f, 0f));
            // Manchettes + genouillères (suivent les membres).
            foreach (Transform forearm in new[] { rig.ForearmL, rig.ForearmR })
                if (forearm != null)
                    PrimitiveBuilder.Torus(forearm, "SportWristband",
                        new Vector3(0f, -0.13f, 0f), 0.115f, 0.045f, accent,
                        new Vector3(90f, 0f, 0f), false);
            foreach (Transform shin in new[] { rig.ShinL, rig.ShinR })
                if (shin != null)
                    PrimitiveBuilder.Torus(shin, "SportKneeBand",
                        new Vector3(0f, -0.03f, 0f), 0.135f, 0.05f, primary,
                        new Vector3(90f, 0f, 0f), false);
            // Mini-sac dorsal aérodynamique (dos lisible en course).
            HideBase(rig, "Backpack"); HideBase(rig, "Hotte");
            PrimitiveBuilder.RoundedBox(group, "SportBackPack",
                new Vector3(0f, 0.22f, -0.335f), new Vector3(0.36f, 0.44f, 0.16f),
                0.07f, primary, Vector3.zero, true);
            PrimitiveBuilder.Box(group, "SportBackStripe",
                new Vector3(0f, 0.22f, -0.425f), new Vector3(0.10f, 0.40f, 0.02f),
                accent, Vector3.zero, false);
        }

        private static void BuildWinter(Rig rig, Transform group,
            Material primary, Material secondary, Material accent)
        {
            Material fur = MaterialLibrary.GetFur(DesignSystem.SoftWhite);
            // Col de fourrure festonné autour du cou (menton libre).
            PrimitiveBuilder.ScallopRing(group, "WinterFurCollar",
                new Vector3(0f, 0.47f, 0f), 0.27f, 0.15f, 12, fur, 0.88f);
            // Cache-oreilles : arceau + coques fourrure.
            PrimitiveBuilder.Torus(rig.Head, "WinterEarmuffBand",
                new Vector3(0f, 0.16f, 0f), 0.335f, 0.028f, primary,
                new Vector3(0f, 0f, 0f), false);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.FluffyBall(rig.Head, "WinterEarmuff",
                    new Vector3(side * 0.335f, 0.02f, 0f), 0.20f, fur, 7, false);
            // Écharpe dorsale qui flotte (nœud Scarf = follow-through animator).
            HideBase(rig, "Scarf");
            Transform scarf = PrimitiveBuilder.Group(group, "Scarf",
                new Vector3(0f, 0.44f, -0.24f));
            PrimitiveBuilder.RoundedBox(scarf, "WinterScarfTail",
                new Vector3(0.10f, -0.26f, -0.10f), new Vector3(0.20f, 0.52f, 0.045f),
                0.02f, accent, new Vector3(14f, 0f, -7f), false);
            PrimitiveBuilder.Box(scarf, "WinterScarfStripe",
                new Vector3(0.10f, -0.46f, -0.145f), new Vector3(0.20f, 0.07f, 0.05f),
                secondary, new Vector3(14f, 0f, -7f), false);
            // Revers de bottes fourrure + manchettes fourrure.
            foreach (Transform shin in new[] { rig.ShinL, rig.ShinR })
                if (shin != null)
                    PrimitiveBuilder.ScallopRing(shin, "WinterBootCuff",
                        new Vector3(0f, -0.02f, 0f), 0.145f, 0.11f, 10, fur, 1.05f);
            foreach (Transform forearm in new[] { rig.ForearmL, rig.ForearmR })
                if (forearm != null)
                    PrimitiveBuilder.ScallopRing(forearm, "WinterWristCuff",
                        new Vector3(0f, -0.24f, 0f), 0.125f, 0.10f, 9, fur, 1f);
            // Plastron matelassé polaire sur le torse.
            PrimitiveBuilder.RoundedBox(group, "WinterChestPanel",
                new Vector3(0f, 0.14f, 0.255f), new Vector3(0.46f, 0.52f, 0.10f),
                0.05f, MaterialLibrary.GetQuilted(DesignSystem.Hex(0x1D5FA8)),
                new Vector3(-4f, 0f, 0f), false);
        }

        private static void BuildTropical(Rig rig, Transform group,
            Material primary, Material secondary, Material accent)
        {
            HideBase(rig, "Hat");
            Material straw = MaterialLibrary.GetFabric(DesignSystem.Hex(0xE7C98A));
            // Chapeau de paille : large bord + calotte + ruban.
            PrimitiveBuilder.Disc(rig.Head, "TropicalHatBrim",
                new Vector3(0f, 0.30f, 0f), 0.52f, 0.035f, straw,
                new Vector3(4f, 0f, -3f));
            PrimitiveBuilder.Sphere(rig.Head, "TropicalHatCrown",
                new Vector3(0f, 0.33f, 0f), new Vector3(0.46f, 0.30f, 0.46f),
                straw, Vector3.zero, true);
            PrimitiveBuilder.Torus(rig.Head, "TropicalHatBand",
                new Vector3(0f, 0.315f, 0f), 0.235f, 0.035f, primary,
                new Vector3(90f, 0f, 0f), false);
            // Collier de fleurs (lei) : anneau de petites fleurs colorées.
            Color[] flowerColors =
            {
                DesignSystem.Hex(0xFF4FD8), DesignSystem.Hex(0xFFD93D),
                DesignSystem.Hex(0xFF7A59), DesignSystem.Hex(0xFFF8EC),
            };
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                PrimitiveBuilder.Sphere(group, "TropicalLeiFlower",
                    new Vector3(Mathf.Sin(a) * 0.26f,
                        0.40f - Mathf.Max(0f, Mathf.Cos(a)) * 0.16f,
                        Mathf.Cos(a) * 0.24f),
                    0.085f,
                    MaterialLibrary.GetFabric(flowerColors[i % flowerColors.Length]),
                    Vector3.zero, false);
            }
            // Pans de chemise ouverte sur les flancs du torse.
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.RoundedBox(group, "TropicalShirtPanel",
                    new Vector3(side * 0.27f, 0.10f, 0.16f),
                    new Vector3(0.20f, 0.56f, 0.05f), 0.02f,
                    side < 0 ? primary : secondary,
                    new Vector3(-4f, side * -28f, side * 5f), false);
            // Bracelets de cheville.
            foreach (Transform shin in new[] { rig.ShinL, rig.ShinR })
                if (shin != null)
                    PrimitiveBuilder.Torus(shin, "TropicalAnkleBand",
                        new Vector3(0f, -0.27f, 0f), 0.125f, 0.032f, accent,
                        new Vector3(90f, 0f, 0f), false);
        }

        private static void BuildChristmas(Rig rig, Transform group,
            Material primary, Material secondary, Material accent)
        {
            HideBase(rig, "Hat");
            Material fur = MaterialLibrary.GetFur(DesignSystem.SoftWhite);
            // Bonnet de fête retombant + pompon (nœud Hat/Pompon animés).
            Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat",
                new Vector3(0f, 0.26f, -0.02f));
            PrimitiveBuilder.ScallopRing(hat, "ChristmasHatTrim",
                Vector3.zero, 0.315f, 0.13f, 12, fur, 0.92f);
            PrimitiveBuilder.Cone(hat, "ChristmasHatCone",
                new Vector3(0.10f, 0.30f, -0.06f), 0.30f, 0.62f, primary,
                new Vector3(-18f, 0f, -24f), true);
            PrimitiveBuilder.FluffyBall(hat, "Pompon",
                new Vector3(0.30f, 0.52f, -0.16f), 0.17f, fur, 7, false);
            // Guirlande à grelots en travers du torse.
            PrimitiveBuilder.Torus(group, "ChristmasGarland",
                new Vector3(0f, 0.20f, 0.02f), 0.345f, 0.045f, secondary,
                new Vector3(78f, 0f, 18f), false);
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f - 0.5f) * 1.9f;
                PrimitiveBuilder.Sphere(group, "ChristmasBell",
                    new Vector3(Mathf.Sin(a) * 0.35f,
                        0.20f - Mathf.Cos(a) * 0.10f + 0.10f,
                        0.30f - Mathf.Abs(Mathf.Sin(a)) * 0.10f),
                    0.075f, MaterialLibrary.GetGold(DesignSystem.PremiumGold, 0.55f),
                    Vector3.zero, false);
            }
            // Hotte cadeau dorsale + canne en sucre.
            HideBase(rig, "Backpack"); HideBase(rig, "Hotte");
            Transform sack = PrimitiveBuilder.Group(group, "Hotte",
                new Vector3(0f, 0.16f, -0.36f));
            PrimitiveBuilder.RoundedBox(sack, "ChristmasGiftSack",
                Vector3.zero, new Vector3(0.48f, 0.56f, 0.30f), 0.09f,
                secondary, Vector3.zero, true);
            PrimitiveBuilder.Box(sack, "ChristmasSackRibbonV",
                new Vector3(0f, 0f, -0.16f), new Vector3(0.10f, 0.56f, 0.02f),
                accent, Vector3.zero, false);
            PrimitiveBuilder.Box(sack, "ChristmasSackRibbonH",
                new Vector3(0f, 0f, -0.16f), new Vector3(0.48f, 0.10f, 0.02f),
                accent, Vector3.zero, false);
            PrimitiveBuilder.Tube(sack, "ChristmasCandyCane",
                new[]
                {
                    new Vector3(0.22f, 0.10f, -0.05f),
                    new Vector3(0.26f, 0.42f, -0.05f),
                    new Vector3(0.20f, 0.56f, -0.05f),
                    new Vector3(0.08f, 0.54f, -0.05f),
                }, 0.035f, MaterialLibrary.GetCandyStripe(0.15f), 10, false);
        }

        private static void BuildFuturistic(Rig rig, Transform group,
            Material primary, Material secondary, Material accent,
            OutfitDefinition def)
        {
            HideBase(rig, "Hat");
            Material darkMetal = MaterialLibrary.GetMetallic(def.PrimaryColor, 0.10f);
            Material glowCyan = MaterialLibrary.Get(def.SecondaryColor, 1.6f);
            Material glowAccent = MaterialLibrary.Get(def.AccentColor, 1.4f);
            // Visière frontale lumineuse (au-dessus des yeux, jamais dessus).
            PrimitiveBuilder.RoundedBox(rig.Head, "FutureVisor",
                new Vector3(0f, 0.27f, 0.24f), new Vector3(0.52f, 0.11f, 0.16f),
                0.04f, darkMetal, new Vector3(-10f, 0f, 0f), false);
            PrimitiveBuilder.Box(rig.Head, "FutureVisorGlow",
                new Vector3(0f, 0.255f, 0.325f), new Vector3(0.46f, 0.035f, 0.02f),
                glowCyan, new Vector3(-10f, 0f, 0f), false);
            // Plastron angulaire + cœur énergétique.
            PrimitiveBuilder.RoundedBox(group, "FutureChestPlate",
                new Vector3(0f, 0.16f, 0.24f), new Vector3(0.54f, 0.58f, 0.14f),
                0.05f, darkMetal, new Vector3(-4f, 0f, 0f), true);
            PrimitiveBuilder.Cylinder(group, "FutureCoreRing",
                new Vector3(0f, 0.22f, 0.325f), 0.115f, 0.035f,
                MaterialLibrary.GetMetallic(DesignSystem.Hex(0x8FE3FF), 0.4f),
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Sphere(group, "FutureCore",
                new Vector3(0f, 0.22f, 0.335f), 0.15f, glowCyan,
                Vector3.zero, false);
            // Épaulières angulaires + liserés lumineux.
            foreach (Transform arm in new[] { rig.ArmL, rig.ArmR })
            {
                if (arm == null) continue;
                int side = arm == rig.ArmL ? -1 : 1;
                PrimitiveBuilder.RoundedBox(arm, "FuturePauldron",
                    new Vector3(side * 0.05f, 0.10f, 0f),
                    new Vector3(0.34f, 0.20f, 0.36f), 0.05f, darkMetal,
                    new Vector3(0f, 0f, side * -10f), true);
                PrimitiveBuilder.Box(arm, "FuturePauldronGlow",
                    new Vector3(side * 0.05f, 0.015f, 0f),
                    new Vector3(0.30f, 0.03f, 0.32f), glowAccent,
                    new Vector3(0f, 0f, side * -10f), false);
            }
            // Propulseurs dorsaux jumeaux.
            HideBase(rig, "Backpack"); HideBase(rig, "Hotte");
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(group, "FutureThruster",
                    new Vector3(side * 0.20f, 0.24f, -0.36f), 0.11f, 0.52f,
                    darkMetal, Vector3.zero, true);
                PrimitiveBuilder.Cone(group, "FutureThrusterNozzle",
                    new Vector3(side * 0.20f, -0.06f, -0.36f), 0.13f, 0.16f,
                    MaterialLibrary.GetMetallic(DesignSystem.Hex(0x6E7A8A), 0.2f),
                    new Vector3(180f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(group, "FutureThrusterGlow",
                    new Vector3(side * 0.20f, -0.15f, -0.36f), 0.11f,
                    glowCyan, Vector3.zero, false);
            }
            // Jambières lumineuses.
            foreach (Transform shin in new[] { rig.ShinL, rig.ShinR })
                if (shin != null)
                    PrimitiveBuilder.RoundedBox(shin, "FutureShinGuard",
                        new Vector3(0f, -0.14f, 0.115f),
                        new Vector3(0.20f, 0.34f, 0.06f), 0.025f, darkMetal,
                        Vector3.zero, false);
        }

        private static void BuildLegendary(Rig rig, Transform group,
            Material primary, Material secondary, Material accent,
            OutfitDefinition def)
        {
            Material gold = MaterialLibrary.GetGold(def.SecondaryColor, 0.45f);
            // Halo doré flottant au-dessus de la tête.
            PrimitiveBuilder.Torus(rig.Head, "LegendaryHalo",
                new Vector3(0f, 0.52f, -0.02f), 0.24f, 0.032f,
                MaterialLibrary.Get(def.SecondaryColor, 1.5f),
                new Vector3(82f, 0f, 0f), false);
            PrimitiveBuilder.Star(rig.Head, "LegendaryHaloStar",
                new Vector3(0f, 0.60f, 0.20f), 0.09f, gold, Vector3.zero, false);
            // Gemme étoile sur la poitrine + plastron royal.
            PrimitiveBuilder.RoundedBox(group, "LegendaryChestPlate",
                new Vector3(0f, 0.15f, 0.245f), new Vector3(0.50f, 0.56f, 0.11f),
                0.05f, MaterialLibrary.GetFabric(def.PrimaryColor),
                new Vector3(-4f, 0f, 0f), true);
            PrimitiveBuilder.Star(group, "LegendaryChestGem",
                new Vector3(0f, 0.24f, 0.325f), 0.17f,
                MaterialLibrary.Get(def.AccentColor, 1.2f), Vector3.zero, false);
            // Épaulières dorées bombées.
            foreach (Transform arm in new[] { rig.ArmL, rig.ArmR })
            {
                if (arm == null) continue;
                int side = arm == rig.ArmL ? -1 : 1;
                PrimitiveBuilder.Sphere(arm, "LegendaryPauldron",
                    new Vector3(side * 0.05f, 0.09f, 0f),
                    new Vector3(0.36f, 0.26f, 0.38f), gold, Vector3.zero, true);
            }
            // Cape de héros dorsale (ruban évasé, dos spectaculaire).
            HideBase(rig, "Backpack"); HideBase(rig, "Hotte");
            PrimitiveBuilder.Ribbon(group, "LegendaryCape",
                new[]
                {
                    new Vector3(0f, 0.48f, -0.26f),
                    new Vector3(0f, 0.10f, -0.42f),
                    new Vector3(0f, -0.34f, -0.52f),
                    new Vector3(0f, -0.72f, -0.46f),
                }, 0.62f, 0.035f,
                MaterialLibrary.GetFabric(def.PrimaryColor), true);
            PrimitiveBuilder.Torus(group, "LegendaryCapeClasp",
                new Vector3(0f, 0.46f, 0.24f), 0.20f, 0.028f, gold,
                new Vector3(72f, 0f, 0f), false);
            // Anneau d'aura au sol (suit le héros, sans ombre).
            GameObject aura = PrimitiveBuilder.Torus(rig.Root, "LegendaryAuraRing",
                new Vector3(0f, 0.035f, 0f), 0.52f, 0.028f,
                MaterialLibrary.Get(def.SecondaryColor, 1.1f),
                new Vector3(90f, 0f, 0f), false);
            MeshRenderer auraRenderer = aura.GetComponent<MeshRenderer>();
            if (auraRenderer != null) auraRenderer.receiveShadows = false;
        }

        // ---------- accessoires ----------
        private static void BuildAccessory(Rig rig, CharacterId character,
            AccessoryDefinition def)
        {
            Material primary = MaterialLibrary.GetFabric(def.PrimaryColor);
            Material accent = MaterialLibrary.GetFabric(def.AccentColor);
            switch (def.Id)
            {
                case "acc:star-glasses":
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Star(rig.Head, "AccStarFrame",
                            new Vector3(side * 0.125f, 0.015f, 0.295f), 0.20f,
                            MaterialLibrary.GetGold(def.PrimaryColor, 0.5f),
                            Vector3.zero, false);
                        PrimitiveBuilder.Disc(rig.Head, "AccStarLens",
                            new Vector3(side * 0.125f, 0.015f, 0.30f), 0.062f, 0.015f,
                            MaterialLibrary.GetTransparent(
                                new Color(0.26f, 0.78f, 1f, 0.45f), 0.6f),
                            new Vector3(90f, 0f, 0f));
                    }
                    PrimitiveBuilder.Box(rig.Head, "AccGlassesBridge",
                        new Vector3(0f, 0.03f, 0.30f), new Vector3(0.09f, 0.025f, 0.02f),
                        primary, Vector3.zero, false);
                    break;
                }
                case "acc:neon-visor":
                {
                    PrimitiveBuilder.RoundedBox(rig.Head, "AccNeonVisor",
                        new Vector3(0f, 0.26f, 0.235f), new Vector3(0.54f, 0.10f, 0.15f),
                        0.04f, MaterialLibrary.GetMetallic(def.PrimaryColor, 0.1f),
                        new Vector3(-10f, 0f, 0f), false);
                    PrimitiveBuilder.Box(rig.Head, "AccNeonVisorGlow",
                        new Vector3(0f, 0.245f, 0.32f), new Vector3(0.48f, 0.032f, 0.02f),
                        MaterialLibrary.Get(def.AccentColor, 1.7f),
                        new Vector3(-10f, 0f, 0f), false);
                    break;
                }
                case "acc:gold-crown":
                {
                    HideBase(rig, "Hat");
                    Transform crown = PrimitiveBuilder.Group(rig.Head, "Hat",
                        new Vector3(0f, 0.34f, 0f));
                    Material gold = MaterialLibrary.GetGold(def.PrimaryColor, 0.5f);
                    PrimitiveBuilder.Cylinder(crown, "AccCrownBand",
                        Vector3.zero, 0.27f, 0.14f, gold, Vector3.zero, true);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f;
                        PrimitiveBuilder.Cone(crown, "AccCrownSpike",
                            new Vector3(Mathf.Sin(a) * 0.24f, 0.16f,
                                Mathf.Cos(a) * 0.24f),
                            0.065f, 0.20f, gold, Vector3.zero, false);
                        PrimitiveBuilder.Sphere(crown, "AccCrownGem",
                            new Vector3(Mathf.Sin(a) * 0.275f, 0f,
                                Mathf.Cos(a) * 0.275f),
                            0.05f, MaterialLibrary.Get(def.AccentColor, 0.9f),
                            Vector3.zero, false);
                    }
                    break;
                }
                case "acc:explorer-hat":
                {
                    HideBase(rig, "Hat");
                    Transform hat = PrimitiveBuilder.Group(rig.Head, "Hat",
                        new Vector3(0f, 0.29f, 0f));
                    PrimitiveBuilder.Disc(hat, "AccExplorerBrim",
                        Vector3.zero, 0.46f, 0.03f, primary,
                        new Vector3(3f, 0f, 2f));
                    PrimitiveBuilder.Cylinder(hat, "AccExplorerCrown",
                        new Vector3(0f, 0.09f, 0f), 0.25f, 0.20f, primary,
                        Vector3.zero, true);
                    PrimitiveBuilder.Torus(hat, "AccExplorerBand",
                        new Vector3(0f, 0.015f, 0f), 0.255f, 0.032f, accent,
                        new Vector3(90f, 0f, 0f), false);
                    break;
                }
                case "acc:gem-necklace":
                {
                    PrimitiveBuilder.Torus(rig.Hips, "AccNecklaceChain",
                        new Vector3(0f, 0.44f, 0.03f), 0.21f, 0.018f,
                        MaterialLibrary.GetGold(def.PrimaryColor, 0.5f),
                        new Vector3(68f, 0f, 0f), false);
                    PrimitiveBuilder.Cone(rig.Hips, "AccNecklaceGem",
                        new Vector3(0f, 0.24f, 0.30f), 0.065f, 0.16f,
                        MaterialLibrary.GetIce(def.AccentColor, 0.9f),
                        new Vector3(180f, 0f, 0f), false);
                    break;
                }
                case "acc:hero-scarf":
                {
                    HideBase(rig, "Scarf");
                    // Pivot au CENTRE du cou (centre de l'anneau) : avant,
                    // pivot derrière le cou (z -0,20) et anneau à z +0,16
                    // du pivot — le ressort faisait orbiter l'anneau
                    // autour du cou (flottement/cisaillement). Repos
                    // identique, offsets compensés.
                    Transform scarf = PrimitiveBuilder.Group(rig.Hips, "Scarf",
                        new Vector3(0f, 0.48f, -0.04f));
                    PrimitiveBuilder.Torus(scarf, "AccScarfWrap",
                        Vector3.zero, 0.24f, 0.075f, primary,
                        new Vector3(82f, 0f, 0f), false);
                    PrimitiveBuilder.RoundedBox(scarf, "AccScarfTail",
                        new Vector3(-0.12f, -0.36f, -0.32f),
                        new Vector3(0.22f, 0.68f, 0.045f), 0.02f, primary,
                        new Vector3(16f, 0f, 9f), false);
                    PrimitiveBuilder.Box(scarf, "AccScarfStripe",
                        new Vector3(-0.12f, -0.62f, -0.385f),
                        new Vector3(0.22f, 0.08f, 0.05f), accent,
                        new Vector3(16f, 0f, 9f), false);
                    break;
                }
                case "acc:angel-wings":
                {
                    HideBase(rig, "Backpack"); HideBase(rig, "Hotte");
                    Material feather = MaterialLibrary.GetFur(def.PrimaryColor);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Transform wing = PrimitiveBuilder.Group(rig.Hips,
                            "AccAngelWing", new Vector3(side * 0.16f, 0.34f, -0.30f),
                            new Vector3(0f, side * -18f, side * 28f));
                        for (int i = 0; i < 4; i++)
                            PrimitiveBuilder.Sphere(wing, "AccWingFeather",
                                new Vector3(side * (0.14f + i * 0.15f),
                                    0.22f - i * 0.13f, -0.02f * i),
                                new Vector3(0.42f - i * 0.05f, 0.16f, 0.07f),
                                feather, new Vector3(0f, 0f, side * -24f), true);
                        PrimitiveBuilder.Sphere(wing, "AccWingJoint",
                            Vector3.zero, 0.16f,
                            MaterialLibrary.GetGold(def.AccentColor, 0.4f),
                            Vector3.zero, false);
                    }
                    break;
                }
                case "acc:gift-jetpack":
                {
                    HideBase(rig, "Backpack"); HideBase(rig, "Hotte");
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Transform gift = PrimitiveBuilder.Group(rig.Hips,
                            "AccGiftThruster",
                            new Vector3(side * 0.22f, 0.20f, -0.38f));
                        PrimitiveBuilder.RoundedBox(gift, "AccGiftBox",
                            Vector3.zero, new Vector3(0.30f, 0.44f, 0.26f), 0.05f,
                            primary, Vector3.zero, true);
                        PrimitiveBuilder.Box(gift, "AccGiftRibbon",
                            new Vector3(0f, 0f, -0.14f), new Vector3(0.08f, 0.44f, 0.02f),
                            accent, Vector3.zero, false);
                        PrimitiveBuilder.Cone(gift, "AccGiftNozzle",
                            new Vector3(0f, -0.30f, 0f), 0.11f, 0.15f,
                            MaterialLibrary.GetMetallic(
                                DesignSystem.Hex(0x6E7A8A), 0.2f),
                            new Vector3(180f, 0f, 0f), false);
                        PrimitiveBuilder.Sphere(gift, "AccGiftGlow",
                            new Vector3(0f, -0.40f, 0f), 0.10f,
                            MaterialLibrary.Get(DesignSystem.Hex(0xFFC247), 1.5f),
                            Vector3.zero, false);
                    }
                    break;
                }
            }
        }

        // ---------- utilitaires ----------
        /// <summary>Masque TOUTES les pièces de ce nom (base + éventuel
        /// remplacement de tenue déjà posé) : le dernier remplacement
        /// gagne et il ne reste qu'UN nœud actif par nom animé
        /// (Hat/Scarf/Hotte/Backpack). Avant, seul le premier nœud
        /// trouvé était masqué : tenue Noël + couronne = deux chapeaux
        /// actifs superposés, et l'animateur suivait le mauvais.
        /// Ne masque jamais visage/cheveux/barbe : l'identité reste.</summary>
        private static void HideBase(Rig rig, string nodeName)
        {
            HideAllNamed(rig.Root, nodeName);
        }

        private static void HideAllNamed(Transform node, string nodeName)
        {
            if (node == null) return;
            if (node.name == nodeName)
                node.gameObject.SetActive(false);
            foreach (Transform child in node)
                HideAllNamed(child, nodeName);
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
