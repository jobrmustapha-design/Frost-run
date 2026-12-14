using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Visuels procéduraux V4 des véhicules et de leurs pickups
    /// (trottinette, skate, moto, véhicule volant, jetpack + icônes
    /// double saut / ralenti / résurrection / turbo). Même langage
    /// visuel que l'hoverboard et le mini-avion de PlayerController :
    /// primitives PrimitiveBuilder, matériaux MaterialLibrary partagés,
    /// aucun asset externe, colliders supprimés par le builder.
    ///
    /// Ride visuals : construits une fois, parentés au joueur, activés /
    /// désactivés par PlayerController.UpdatePowerVisuals.
    /// Pickup visuals : CollectibleFactory (hors périmètre gameplay) ne
    /// connaît pas encore les types V4 et rendrait une pièce étoile ;
    /// TrackManager remplace donc le groupe "Visual" par celui-ci, une
    /// seule fois par objet poolé (marqueur "V4PickupVisual").
    /// </summary>
    public static class VehicleVisuals
    {
        /// <summary>True si ce type a un visuel de pickup V4 dédié.</summary>
        public static bool HasPickupVisual(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.Scooter:
                case FrostPowerUpType.Skate:
                case FrostPowerUpType.Moto:
                case FrostPowerUpType.FlyingVehicle:
                case FrostPowerUpType.Jetpack:
                case FrostPowerUpType.DoubleJump:
                case FrostPowerUpType.SlowTime:
                case FrostPowerUpType.Resurrection:
                case FrostPowerUpType.Turbo:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Construit le visuel de pickup sous root et retourne le groupe
        /// (à assigner à CollectibleView.Visual pour le spin/flottement).
        /// Échelle pickup ~0,9 m, lisible à distance de réaction.
        /// </summary>
        public static Transform BuildPickupVisual(Transform root,
            FrostPowerUpType type)
        {
            Transform visual = PrimitiveBuilder.Group(root, "V4PickupVisual",
                Vector3.zero);
            switch (type)
            {
                case FrostPowerUpType.Scooter: BuildScooter(visual, 0.62f); break;
                case FrostPowerUpType.Skate: BuildSkate(visual, 0.72f); break;
                case FrostPowerUpType.Moto: BuildMoto(visual, 0.58f); break;
                case FrostPowerUpType.FlyingVehicle: BuildFlyingVehicle(visual, 0.55f); break;
                case FrostPowerUpType.Jetpack: BuildJetpack(visual, 0.8f); break;
                case FrostPowerUpType.DoubleJump: BuildDoubleJumpIcon(visual); break;
                case FrostPowerUpType.SlowTime: BuildSlowTimeIcon(visual); break;
                case FrostPowerUpType.Resurrection: BuildResurrectionIcon(visual); break;
                case FrostPowerUpType.Turbo: BuildTurboIcon(visual); break;
            }
            return visual;
        }

        // ================= Véhicules (ride, échelle 1) =================

        public static GameObject BuildScooterRide(Transform parent)
        {
            Transform root = PrimitiveBuilder.Group(parent, "ScooterRide",
                new Vector3(0f, -0.30f, 0.05f));
            BuildScooter(root, 1f);
            return root.gameObject;
        }

        public static GameObject BuildSkateRide(Transform parent)
        {
            Transform root = PrimitiveBuilder.Group(parent, "SkateRide",
                new Vector3(0f, -0.24f, 0.03f));
            BuildSkate(root, 1f);
            return root.gameObject;
        }

        public static GameObject BuildMotoRide(Transform parent)
        {
            Transform root = PrimitiveBuilder.Group(parent, "MotoRide",
                new Vector3(0f, -0.42f, 0.05f));
            BuildMoto(root, 1f);
            return root.gameObject;
        }

        public static GameObject BuildFlyingVehicleRide(Transform parent)
        {
            Transform root = PrimitiveBuilder.Group(parent, "FlyingVehicleRide",
                new Vector3(0f, -0.30f, 0.02f));
            BuildFlyingVehicle(root, 1f);
            return root.gameObject;
        }

        public static GameObject BuildJetpackRide(Transform parent)
        {
            // Dorsal : derrière le héros, tuyères vers le bas.
            Transform root = PrimitiveBuilder.Group(parent, "JetpackRide",
                new Vector3(0f, 0.95f, -0.34f));
            BuildJetpack(root, 1f);
            return root.gameObject;
        }

        // ================= Constructions partagées =================

        private static void BuildScooter(Transform root, float s)
        {
            Material body = MaterialLibrary.GetMetallic(
                PrimitiveBuilder.Hex(0x0EA5E9), 0.5f);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.7f);
            Material dark = PrimitiveBuilder.MatHex(0x0B1226);
            Material glow = MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.8f);
            // Deck + bande lumineuse
            PrimitiveBuilder.RoundedBox(root, "Deck",
                new Vector3(0f, 0.22f * s, 0f),
                new Vector3(0.34f, 0.09f, 1.35f) * s, 0.04f * s, body);
            PrimitiveBuilder.Box(root, "DeckStripe",
                new Vector3(0f, 0.275f * s, -0.05f * s),
                new Vector3(0.14f, 0.025f, 1.1f) * s, glow, Vector3.zero, false);
            // Roues + garde-boue
            Wheel(root, new Vector3(0f, 0.17f * s, 0.62f * s), 0.17f * s, dark, gold);
            Wheel(root, new Vector3(0f, 0.17f * s, -0.62f * s), 0.17f * s, dark, gold);
            // Colonne de direction inclinée + guidon + phare
            PrimitiveBuilder.CapsuleBetween(root, "Stem",
                new Vector3(0f, 0.28f * s, 0.58f * s),
                new Vector3(0f, 1.12f * s, 0.40f * s), 0.07f * s, gold);
            PrimitiveBuilder.Cylinder(root, "Handlebar",
                new Vector3(0f, 1.14f * s, 0.40f * s), 0.035f * s, 0.62f * s,
                dark, new Vector3(0f, 0f, 90f), false);
            PrimitiveBuilder.Sphere(root, "Headlight",
                new Vector3(0f, 1.02f * s, 0.50f * s), 0.13f * s,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 2.0f),
                Vector3.zero, false);
            PrimitiveBuilder.Star(root, "DeckStar",
                new Vector3(0f, 0.29f * s, 0.42f * s), 0.20f * s, gold,
                new Vector3(-90f, 0f, 0f), false);
        }

        private static void BuildSkate(Transform root, float s)
        {
            Material deck = MaterialLibrary.GetMetallic(
                PrimitiveBuilder.Hex(0x7C3AED), 0.5f);
            Material ice = MaterialLibrary.GetIce(
                PrimitiveBuilder.Hex(0xBFE9FF), 0.5f);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.7f);
            Material glow = MaterialLibrary.Get(
                PrimitiveBuilder.Hex(0xFF4FD8), 1.7f);
            PrimitiveBuilder.RoundedBox(root, "Deck",
                new Vector3(0f, 0.20f * s, 0f),
                new Vector3(0.52f, 0.08f, 1.45f) * s, 0.05f * s, deck);
            // Nez et tail relevés (kicktail)
            PrimitiveBuilder.Box(root, "Nose",
                new Vector3(0f, 0.27f * s, 0.78f * s),
                new Vector3(0.48f, 0.07f, 0.34f) * s, deck,
                new Vector3(-22f, 0f, 0f), false);
            PrimitiveBuilder.Box(root, "Tail",
                new Vector3(0f, 0.27f * s, -0.78f * s),
                new Vector3(0.48f, 0.07f, 0.34f) * s, deck,
                new Vector3(22f, 0f, 0f), false);
            PrimitiveBuilder.Box(root, "GripStripe",
                new Vector3(0f, 0.25f * s, 0f),
                new Vector3(0.16f, 0.02f, 1.2f) * s, glow, Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Wheel(root, new Vector3(side * 0.24f * s, 0.11f * s, 0.48f * s),
                    0.11f * s, ice, gold);
                Wheel(root, new Vector3(side * 0.24f * s, 0.11f * s, -0.48f * s),
                    0.11f * s, ice, gold);
            }
            PrimitiveBuilder.Star(root, "DeckStar",
                new Vector3(0f, 0.26f * s, 0.30f * s), 0.22f * s, gold,
                new Vector3(-90f, 0f, 0f), false);
        }

        private static void BuildMoto(Transform root, float s)
        {
            Material body = MaterialLibrary.GetMetallic(
                PrimitiveBuilder.Hex(0xE11D48), 0.55f);
            Material dark = PrimitiveBuilder.MatHex(0x111827);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.7f);
            Material glow = MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.8f);
            // Roues + patins neige (moto des neiges)
            Wheel(root, new Vector3(0f, 0.34f * s, 0.72f * s), 0.34f * s, dark, gold);
            Wheel(root, new Vector3(0f, 0.34f * s, -0.72f * s), 0.34f * s, dark, gold);
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Box(root, "SnowSki",
                    new Vector3(side * 0.30f * s, 0.06f * s, 0.55f * s),
                    new Vector3(0.14f, 0.05f, 0.95f) * s, gold,
                    Vector3.zero, false);
            // Corps, selle, réservoir
            PrimitiveBuilder.RoundedBox(root, "Body",
                new Vector3(0f, 0.52f * s, -0.05f * s),
                new Vector3(0.42f, 0.42f, 1.25f) * s, 0.12f * s, body);
            PrimitiveBuilder.RoundedBox(root, "Tank",
                new Vector3(0f, 0.78f * s, 0.28f * s),
                new Vector3(0.40f, 0.30f, 0.62f) * s, 0.12f * s, body);
            PrimitiveBuilder.RoundedBox(root, "Seat",
                new Vector3(0f, 0.80f * s, -0.38f * s),
                new Vector3(0.38f, 0.16f, 0.62f) * s, 0.06f * s, dark);
            PrimitiveBuilder.Box(root, "SideStripe",
                new Vector3(0.22f * s, 0.55f * s, 0f),
                new Vector3(0.03f, 0.10f, 0.9f) * s, glow, Vector3.zero, false);
            PrimitiveBuilder.Box(root, "SideStripe",
                new Vector3(-0.22f * s, 0.55f * s, 0f),
                new Vector3(0.03f, 0.10f, 0.9f) * s, glow, Vector3.zero, false);
            // Fourche, guidon, phare, pare-brise
            PrimitiveBuilder.CapsuleBetween(root, "Fork",
                new Vector3(0f, 0.36f * s, 0.72f * s),
                new Vector3(0f, 1.02f * s, 0.48f * s), 0.08f * s, gold);
            PrimitiveBuilder.Cylinder(root, "Handlebar",
                new Vector3(0f, 1.05f * s, 0.46f * s), 0.04f * s, 0.72f * s,
                dark, new Vector3(0f, 0f, 90f), false);
            PrimitiveBuilder.Sphere(root, "Headlight",
                new Vector3(0f, 0.92f * s, 0.62f * s), 0.16f * s,
                MaterialLibrary.Get(DesignSystem.SoftWhite, 2.0f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(root, "Windshield",
                new Vector3(0f, 1.08f * s, 0.52f * s),
                new Vector3(0.44f, 0.42f, 0.04f) * s,
                MaterialLibrary.GetIceTransparent(
                    new Color(0.55f, 0.90f, 1f, 0.55f), 0.6f),
                new Vector3(-18f, 0f, 0f), false);
            // Échappement + flamme
            PrimitiveBuilder.Cylinder(root, "Exhaust",
                new Vector3(0.24f * s, 0.42f * s, -0.72f * s),
                0.09f * s, 0.55f * s, gold, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Cone(root, "ExhaustFlame",
                new Vector3(0.24f * s, 0.42f * s, -1.12f * s),
                0.10f * s, 0.42f * s,
                MaterialLibrary.GetTransparent(
                    new Color(0.30f, 0.85f, 1f, 0.65f), 1.9f),
                new Vector3(-90f, 0f, 0f), false);
        }

        private static void BuildFlyingVehicle(Transform root, float s)
        {
            Material body = MaterialLibrary.GetMetallic(
                PrimitiveBuilder.Hex(0x2563EB), 0.55f);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.7f);
            Material glow = MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.9f);
            // Capsule centrale + cockpit
            PrimitiveBuilder.Capsule(root, "Hull",
                new Vector3(0f, 0.30f * s, 0f), 0.72f * s, 1.55f * s, body,
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Sphere(root, "Cockpit",
                new Vector3(0f, 0.58f * s, 0.22f * s),
                new Vector3(0.56f, 0.42f, 0.78f) * s,
                MaterialLibrary.GetIceTransparent(
                    new Color(0.55f, 0.90f, 1f, 0.8f), 0.7f),
                Vector3.zero, false);
            PrimitiveBuilder.Torus(root, "HullRing",
                new Vector3(0f, 0.30f * s, -0.30f * s), 0.38f * s, 0.05f * s,
                glow, Vector3.zero, false);
            // Bras + rotors annulaires (4, façon drone premium)
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 hub = new Vector3(sx * 0.85f * s, 0.42f * s,
                    sz * 0.55f * s);
                PrimitiveBuilder.CapsuleBetween(root, "Arm",
                    new Vector3(sx * 0.25f * s, 0.34f * s, sz * 0.30f * s),
                    hub, 0.07f * s, gold);
                PrimitiveBuilder.Torus(root, "RotorRing", hub,
                    0.30f * s, 0.045f * s, glow,
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Box(root, "RotorBlade", hub,
                    new Vector3(0.56f, 0.03f, 0.09f) * s,
                    PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(root, "RotorLight",
                    hub + new Vector3(0f, -0.10f * s, 0f), 0.11f * s,
                    MaterialLibrary.Get(sx < 0
                        ? DesignSystem.CoralRed : DesignSystem.SuccessGreen,
                        2.0f), Vector3.zero, false);
            }
            PrimitiveBuilder.Star(root, "TailStar",
                new Vector3(0f, 0.42f * s, -0.86f * s), 0.30f * s, gold,
                Vector3.zero, false);
        }

        private static void BuildJetpack(Transform root, float s)
        {
            Material tank = MaterialLibrary.GetMetallic(
                PrimitiveBuilder.Hex(0xF97316), 0.55f);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.7f);
            Material dark = PrimitiveBuilder.MatHex(0x111827);
            // Plaque dorsale + 2 réservoirs + tuyères + flammes
            PrimitiveBuilder.RoundedBox(root, "BackPlate",
                new Vector3(0f, 0f, 0.10f * s),
                new Vector3(0.52f, 0.78f, 0.16f) * s, 0.06f * s, dark);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Capsule(root, "Tank",
                    new Vector3(side * 0.20f * s, 0.08f * s, -0.08f * s),
                    0.30f * s, 0.85f * s, tank, Vector3.zero);
                PrimitiveBuilder.Torus(root, "TankRing",
                    new Vector3(side * 0.20f * s, 0.30f * s, -0.08f * s),
                    0.16f * s, 0.035f * s, gold,
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Cone(root, "Nozzle",
                    new Vector3(side * 0.20f * s, -0.48f * s, -0.08f * s),
                    0.13f * s, 0.26f * s, gold,
                    new Vector3(180f, 0f, 0f), false);
                PrimitiveBuilder.Cone(root, "Flame",
                    new Vector3(side * 0.20f * s, -0.82f * s, -0.08f * s),
                    0.12f * s, 0.55f * s,
                    MaterialLibrary.GetTransparent(
                        new Color(1f, 0.50f, 0.12f, 0.70f), 2.0f),
                    new Vector3(180f, 0f, 0f), false);
            }
            PrimitiveBuilder.Star(root, "BackStar",
                new Vector3(0f, 0.12f * s, -0.20f * s), 0.26f * s, gold,
                Vector3.zero, false);
        }

        // ================= Icônes pouvoirs =================

        private static void BuildDoubleJumpIcon(Transform root)
        {
            Material green = MaterialLibrary.Get(
                DesignSystem.SuccessGreen, 1.6f);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.7f);
            // Deux chevrons montants + étoile
            for (int i = 0; i < 2; i++)
            {
                float y = -0.18f + i * 0.34f;
                PrimitiveBuilder.Box(root, "ChevronL",
                    new Vector3(-0.17f, y, 0f),
                    new Vector3(0.42f, 0.11f, 0.11f), green,
                    new Vector3(0f, 0f, 38f), false);
                PrimitiveBuilder.Box(root, "ChevronR",
                    new Vector3(0.17f, y, 0f),
                    new Vector3(0.42f, 0.11f, 0.11f), green,
                    new Vector3(0f, 0f, -38f), false);
            }
            PrimitiveBuilder.Star(root, "TopStar",
                new Vector3(0f, 0.42f, 0f), 0.30f, gold, Vector3.zero, false);
        }

        private static void BuildSlowTimeIcon(Transform root)
        {
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.7f);
            Material face = MaterialLibrary.Get(DesignSystem.SoftWhite, 0.8f);
            Material hand = PrimitiveBuilder.MatHex(0x1E3A8A);
            PrimitiveBuilder.Torus(root, "ClockRing", Vector3.zero,
                0.42f, 0.07f, gold, Vector3.zero, false);
            PrimitiveBuilder.Disc(root, "ClockFace",
                new Vector3(0f, 0f, -0.02f), 0.40f, 0.05f, face,
                new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Box(root, "HourHand",
                new Vector3(0f, 0.13f, 0.05f),
                new Vector3(0.07f, 0.30f, 0.04f), hand, Vector3.zero, false);
            PrimitiveBuilder.Box(root, "MinuteHand",
                new Vector3(0.13f, -0.02f, 0.05f),
                new Vector3(0.36f, 0.06f, 0.04f), hand,
                new Vector3(0f, 0f, -18f), false);
            PrimitiveBuilder.Sphere(root, "ClockPin",
                new Vector3(0f, 0f, 0.07f), 0.10f, gold, Vector3.zero, false);
            PrimitiveBuilder.Sphere(root, "ClockBell",
                new Vector3(0f, 0.52f, 0f), 0.14f, gold, Vector3.zero, false);
        }

        private static void BuildResurrectionIcon(Transform root)
        {
            Material pink = MaterialLibrary.Get(
                PrimitiveBuilder.Hex(0xFF4FD8), 1.6f);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.75f);
            Material white = MaterialLibrary.Get(DesignSystem.SoftWhite, 1.2f);
            // Cœur stylisé (2 sphères + cône inversé) + halo + étoile
            PrimitiveBuilder.Sphere(root, "HeartL",
                new Vector3(-0.17f, 0.16f, 0f), 0.36f, pink,
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(root, "HeartR",
                new Vector3(0.17f, 0.16f, 0f), 0.36f, pink,
                Vector3.zero, false);
            PrimitiveBuilder.Cone(root, "HeartTip",
                new Vector3(0f, -0.16f, 0f), 0.30f, 0.52f, pink,
                new Vector3(180f, 0f, 0f), false);
            PrimitiveBuilder.Torus(root, "Halo",
                new Vector3(0f, 0.48f, 0f), 0.26f, 0.045f, gold,
                new Vector3(78f, 0f, 0f), false);
            PrimitiveBuilder.Star(root, "HeartStar",
                new Vector3(0f, 0.08f, 0.16f), 0.24f, white,
                Vector3.zero, false);
        }

        private static void BuildTurboIcon(Transform root)
        {
            Material orange = MaterialLibrary.Get(
                PrimitiveBuilder.Hex(0xF97316), 1.7f);
            Material gold = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.75f);
            // Éclair stylisé (3 segments) + anneau de vitesse
            PrimitiveBuilder.Box(root, "BoltTop",
                new Vector3(0.10f, 0.30f, 0f),
                new Vector3(0.20f, 0.52f, 0.12f), orange,
                new Vector3(0f, 0f, 24f), false);
            PrimitiveBuilder.Box(root, "BoltMid",
                new Vector3(-0.02f, 0.02f, 0f),
                new Vector3(0.44f, 0.16f, 0.12f), gold,
                new Vector3(0f, 0f, -12f), false);
            PrimitiveBuilder.Box(root, "BoltBottom",
                new Vector3(-0.12f, -0.30f, 0f),
                new Vector3(0.18f, 0.52f, 0.12f), orange,
                new Vector3(0f, 0f, 24f), false);
            PrimitiveBuilder.Torus(root, "SpeedRing", Vector3.zero,
                0.52f, 0.04f,
                MaterialLibrary.GetTransparent(
                    new Color(1f, 0.62f, 0.15f, 0.55f), 1.6f),
                Vector3.zero, false);
        }

        private static void Wheel(Transform root, Vector3 pos, float radius,
            Material tire, Material hub)
        {
            PrimitiveBuilder.Cylinder(root, "Wheel", pos, radius,
                radius * 0.55f, tire, new Vector3(0f, 0f, 90f), false);
            PrimitiveBuilder.Cylinder(root, "WheelHub", pos, radius * 0.45f,
                radius * 0.62f, hub, new Vector3(0f, 0f, 90f), false);
        }
    }
}
