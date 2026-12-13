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

        public static GameObject Create(TrackId track, ObstacleAction action, int lane)
        {
            lane = Mathf.Clamp(lane, -1, 1);
            GameObject root = new GameObject("Obstacle_" + track + "_" + action);
            root.transform.position = new Vector3(lane * LaneWidth, 0f, 0f);
            Transform t = root.transform;

            // Ombre au sol douce (lisibilité + ancrage), en plus des vraies ombres.
            float shadowRadius = action == ObstacleAction.Ramp ? 1.0f : 1.05f;
            GameObject shadow = PrimitiveBuilder.Disc(t, "GroundShadow", new Vector3(0f, 0.02f, 0f),
                shadowRadius, 0.02f,
                MaterialLibrary.GetTransparent(new Color(0.02f, 0.04f, 0.10f, 0.30f)));
            if (action == ObstacleAction.Ramp)
                shadow.transform.localScale = new Vector3(shadow.transform.localScale.x,
                    shadow.transform.localScale.y, shadow.transform.localScale.z * 1.7f);
            else
                shadow.transform.localScale = new Vector3(shadow.transform.localScale.x,
                    shadow.transform.localScale.y, shadow.transform.localScale.z * 0.62f);

            switch (action)
            {
                case ObstacleAction.Jump: BuildJump(t, track); break;
                case ObstacleAction.Slide: BuildSlide(t, track); break;
                case ObstacleAction.Dodge: BuildDodge(t, track); break;
                case ObstacleAction.Ramp: BuildRamp(t, track); break;
            }

            ObstacleView view = root.AddComponent<ObstacleView>();
            view.Lane = lane;
            view.Action = action;
            view.CauseFr = "Collision avec : " + NameFr(track, action) + " !";
            view.CauseEn = "You crashed into the " + NameEn(track, action) + "!";
            BuildBadge(t, action, view);
            return root;
        }

        // ---------- badge de lisibilité ----------
        private static void BuildBadge(Transform parent, ObstacleAction action, ObstacleView view)
        {
            string text;
            Color color;
            float y;
            switch (action)
            {
                case ObstacleAction.Jump:
                    text = "↑ SAUTE"; color = DesignSystem.SuccessGreen; y = 1.66f; break;
                case ObstacleAction.Slide:
                    text = "↓ GLISSE"; color = PrimitiveBuilder.Hex(0xF97316); y = 2.34f; break;
                case ObstacleAction.Dodge:
                    text = "←→ ESQUIVE"; color = DesignSystem.CoralRed; y = 2.66f; break;
                default:
                    text = "RAMPE !"; color = DesignSystem.PremiumGold; y = 2.00f; break;
            }

            Transform badge = PrimitiveBuilder.Group(parent, "Badge", new Vector3(0f, y, 0f));
            // Cadre couleur action (émissif léger) + panneau bleu nuit + texte Baloo2.
            PrimitiveBuilder.Box(badge, "BadgeBorder", new Vector3(0f, 0f, 0.02f),
                new Vector3(2.34f, 0.74f, 0.05f), MaterialLibrary.Get(color, 0.45f), Vector3.zero, false);
            PrimitiveBuilder.Box(badge, "BadgePanel", new Vector3(0f, 0f, -0.015f),
                new Vector3(2.20f, 0.60f, 0.06f), PrimitiveBuilder.Mat(DesignSystem.MidnightNavy),
                Vector3.zero, false);
            TextMesh label = PrimitiveBuilder.Label(badge, "BadgeLabel", new Vector3(0f, 0.01f, -0.07f),
                text, color, 0.42f);
            // Petite pointe vers l'obstacle.
            PrimitiveBuilder.Cone(badge, "BadgePointer", new Vector3(0f, -0.54f, 0f),
                0.13f, 0.24f, MaterialLibrary.Get(color, 0.45f), new Vector3(0f, 0f, 180f), false);

            view.Badge = badge;
            view.BadgeLabel = label;
            view.FitBadgeLabel();
        }

        // ---------- noms / causes ----------
        private static string NameFr(TrackId track, ObstacleAction action)
        {
            switch (action)
            {
                case ObstacleAction.Jump:
                    return track == TrackId.IceKingdom ? "barrière givrée" : track == TrackId.NeonCity ? "barrière laser"
                        : track == TrackId.Jungle ? "tronc moussu" : "gros rocher";
                case ObstacleAction.Slide:
                    return track == TrackId.IceKingdom ? "branche givrée" : track == TrackId.NeonCity ? "panneau néon"
                        : track == TrackId.Jungle ? "liane épaisse" : "arche de pierre";
                case ObstacleAction.Dodge:
                    return track == TrackId.IceKingdom ? "bonhomme de neige" : track == TrackId.NeonCity ? "drone de sécurité"
                        : track == TrackId.Jungle ? "plante géante" : "chariot de marché";
                default:
                    return track == TrackId.IceKingdom ? "traîneau-rampe" : track == TrackId.NeonCity ? "rampe néon"
                        : track == TrackId.Jungle ? "racine-rampe" : "dune-rampe";
            }
        }

        private static string NameEn(TrackId track, ObstacleAction action)
        {
            switch (action)
            {
                case ObstacleAction.Jump:
                    return track == TrackId.IceKingdom ? "frosty barrier" : track == TrackId.NeonCity ? "laser barrier"
                        : track == TrackId.Jungle ? "mossy log" : "big rock";
                case ObstacleAction.Slide:
                    return track == TrackId.IceKingdom ? "frosty branch" : track == TrackId.NeonCity ? "neon sign"
                        : track == TrackId.Jungle ? "thick vine" : "stone arch";
                case ObstacleAction.Dodge:
                    return track == TrackId.IceKingdom ? "snowman" : track == TrackId.NeonCity ? "security drone"
                        : track == TrackId.Jungle ? "giant plant" : "market cart";
                default:
                    return track == TrackId.IceKingdom ? "sleigh ramp" : track == TrackId.NeonCity ? "neon ramp"
                        : track == TrackId.Jungle ? "root ramp" : "dune ramp";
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
            else // Désert : rocher
            {
                Material rock = PrimitiveBuilder.MatHex(0xB08968);
                PrimitiveBuilder.Sphere(t, "RockMain", new Vector3(-0.25f, 0.42f, 0f),
                    new Vector3(1.25f, 0.92f, 0.80f), rock);
                PrimitiveBuilder.Sphere(t, "RockSide", new Vector3(0.55f, 0.32f, 0.08f),
                    new Vector3(0.85f, 0.68f, 0.70f), PrimitiveBuilder.MatHex(0x9C6644));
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
                PrimitiveBuilder.Label(t, "SignText", new Vector3(0f, 1.40f, -0.10f), "NEON",
                    DesignSystem.ElectricCyan, 0.36f);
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
    }
}
