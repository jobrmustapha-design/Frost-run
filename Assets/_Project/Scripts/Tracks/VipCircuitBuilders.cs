using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Circuits VIP ELARUSH : Paris (ELAPHE, crépuscule doré) et
    /// New York (ARSALAN, jour bleuté). Décor 100 % vraie 3D depuis la
    /// caméra gameplay : volumes, toits, ponts, véhicules et monuments
    /// stylisés reconnaissables, aucun panneau plat comme décor
    /// principal, aucune marque (enseignes génériques uniquement).
    /// Même contrat que les autres builders : segment 20 u, origine
    /// centre, sol y=0, voies x=-2,2/0/+2,2, décors latéraux hors
    /// piste (|x| &gt;= 4,3 ; les arches/ponts au-dessus de la piste
    /// ont leurs piliers hors voies et un tablier &gt;= 4,6 de haut,
    /// donc aucun obstacle visuel dans les voies), fusion statique
    /// ensuite, groupes animés préfixés Anim_, arrière-plan Far_.
    /// Météo propre par circuit (CircuitCatalog) : pétales dorés à
    /// Paris, jour dégagé à New York, jamais de neige.
    /// Refonte 5.0 (retour capture) : Paris n'est plus un contre-jour
    /// sombre — façades crème en rebond doré, globes de réverbère
    /// sphériques (plus de cylindres blancs « carrés »), platanes
    /// irréguliers vert chaud éclairés (plus de boules noires),
    /// trottoirs/reflets au sol et skyline lointaine en profondeur.
    /// New York : canyon éclairci, verre bleuté réfléchissant,
    /// skyline lointaine et trottoirs/stationnement lisibles.
    /// Aucune lumière temps réel, aucun collider : émissif quantifié
    /// compatible fusion statique + pooling existant inchangé.
    /// </summary>
    public static partial class TrackEnvironmentFactory
    {
        // =====================================================================
        // PARIS VIP — Tour Eiffel, Seine/ponts, haussmannien toits zinc,
        // réverbères dorés, monuments génériques, lumière crépuscule.
        // =====================================================================
        private static void BuildParisProps(Transform t, int variant, System.Random rng)
        {
            // Sol latéral lisible : trottoirs pierre chaude + reflets
            // dorés (hors piste, bord interne |x| = 3,95).
            ParisSidewalks(t);
            // Profondeur : skyline haussmannienne lointaine des deux
            // côtés (au-delà de la Seine sur les variantes quais).
            ParisFarSkyline(t, variant);
            // Rangée haussmannienne à droite sur toutes les variantes :
            // l'avenue parisienne est la signature de fond permanente.
            for (int i = 0; i < 3; i++)
            {
                float z = -7.5f + i * 7.5f;
                HaussmannBuilding(t, new Vector3(8.6f, 0f, z), 1,
                    5.2f + (i % 2) * 0.9f, rng);
            }
            // Réverbères à globe rond + platanes des deux côtés.
            for (int side = -1; side <= 1; side += 2)
            {
                ParisLamp(t, new Vector3(side * 4.55f, 0f, -5f));
                ParisLamp(t, new Vector3(side * 4.55f, 0f, 5f));
                PlaneTree(t, new Vector3(side * 5.25f, 0f, 0f), 1.0f, rng);
                PlaneTree(t, new Vector3(side * 5.25f, 0f, -9f), 0.85f, rng);
            }
            // Soleil couchant bas + nuages chauds volumétriques.
            Transform far = PrimitiveBuilder.Group(t, "Far_ParisSky", Vector3.zero);
            PrimitiveBuilder.Sphere(far, "SettingSun", new Vector3(-10.5f, 7.8f, 16f), 4.8f,
                MaterialLibrary.Get(DesignSystem.Hex(0xFFC27A), 1.35f), Vector3.zero, false);
            PrimitiveBuilder.Sphere(far, "SunHalo", new Vector3(-10.5f, 7.8f, 16.4f), 7.6f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.66f, 0.36f, 0.18f), 0.9f),
                Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                Transform cloud = PrimitiveBuilder.Group(far, "Anim_DuskCloud",
                    new Vector3(-8f + i * 8f, 10.8f + (i % 2) * 1.6f, 13f + i * 2f));
                Material cloudMat = MaterialLibrary.GetTransparent(
                    new Color(1f, 0.78f, 0.68f, 0.62f), 0.45f);
                Material cloudShade = MaterialLibrary.GetTransparent(
                    new Color(0.86f, 0.62f, 0.72f, 0.50f), 0.30f);
                SmallSphere(cloud, "CloudPuff", Vector3.zero,
                    new Vector3(4.8f, 1.35f, 1.7f), cloudMat, Vector3.zero, false);
                SmallSphere(cloud, "CloudPuffTop", new Vector3(0.9f, 0.55f, 0f),
                    new Vector3(3.0f, 1.15f, 1.5f), cloudMat, Vector3.zero, false);
                SmallSphere(cloud, "CloudPuffSide", new Vector3(-1.7f, 0.28f, 0.2f),
                    new Vector3(2.5f, 0.95f, 1.35f), cloudShade, Vector3.zero, false);
                SmallSphere(cloud, "CloudPuffGold", new Vector3(1.9f, -0.18f, -0.15f),
                    new Vector3(2.2f, 0.72f, 1.25f),
                    MaterialLibrary.GetTransparent(
                        new Color(1f, 0.72f, 0.42f, 0.55f), 0.55f),
                    Vector3.zero, false);
                RegisterAnim(cloud, EnvironmentAnimMode.BobY, i * 1.9f, 0.35f, 0.30f);
            }

            switch (variant)
            {
                case 0: // Signature : Tour Eiffel au-delà de la Seine + pont
                    SeineQuay(t, -1);
                    SeineBridge(t, -2.5f);
                    EiffelTower(t, new Vector3(-13.6f, 0f, 8.0f), 1.05f);
                    HaussmannBuilding(t, new Vector3(-13.5f, 0f, -6.5f), -1, 5.6f, rng);
                    break;
                case 1: // Avenue : haussmannien des deux côtés, café, kiosque, dôme
                    for (int i = 0; i < 3; i++)
                        HaussmannBuilding(t, new Vector3(-8.6f, 0f, -7.5f + i * 7.5f),
                            -1, 5.6f - (i % 2) * 0.7f, rng);
                    CafeTerrace(t, new Vector3(5.6f, 0f, 2.5f), 1);
                    ParisKiosk(t, new Vector3(-5.4f, 0f, -3.5f));
                    GoldenDomeMonument(t, new Vector3(13.5f, 0f, 9f));
                    break;
                case 2: // Quais : péniche animée, pont à statues, Tour lointaine
                    SeineQuay(t, -1);
                    SeineBridge(t, 3.5f);
                    SeineBarge(t, new Vector3(-10.5f, 0f, -4f));
                    EiffelTower(t, new Vector3(-14.6f, 0f, 10f), 0.85f);
                    break;
                default: // Place : arc de triomphe stylisé au-dessus de la piste
                    TriumphalArch(t, 6.5f);
                    ParisFountain(t, new Vector3(-6.8f, 0f, -4.5f));
                    Obelisk(t, new Vector3(6.8f, 0f, -5.5f));
                    for (int i = 0; i < 2; i++)
                        HaussmannBuilding(t, new Vector3(-8.6f, 0f, -6f + i * 8f),
                            -1, 5.4f, rng);
                    break;
            }
        }

        /// <summary>Trottoirs parisiens : dalles pierre chaude en rebond
        /// doré, joints, bordure claire et rubans de reflet rasant.
        /// Bord interne |x| = 3,95 : jamais dans les voies.</summary>
        private static void ParisSidewalks(Transform t)
        {
            Material slab = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xC7A982), 0.46f, 0f, 0.30f);
            Material slabAlt = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xB99B7A), 0.42f, 0f, 0.30f);
            Material joint = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x7A6752), 0.35f, 0f, 0.30f);
            Material reflection = MaterialLibrary.GetTransparent(
                new Color(1f, 0.70f, 0.38f, 0.30f), 0.85f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    float z = -8.75f + i * 2.5f;
                    PrimitiveBuilder.Box(t, "ParisSidewalkSlab",
                        new Vector3(side * 4.90f, 0.025f, z),
                        new Vector3(1.90f, 0.05f, 2.38f),
                        i % 2 == 0 ? slab : slabAlt, Vector3.zero, false);
                    PrimitiveBuilder.Box(t, "ParisSidewalkJoint",
                        new Vector3(side * 4.90f, 0.055f, z + 1.22f),
                        new Vector3(1.90f, 0.02f, 0.07f), joint,
                        Vector3.zero, false);
                }
                PrimitiveBuilder.Box(t, "ParisCurbGlow",
                    new Vector3(side * 4.02f, 0.06f, 0f),
                    new Vector3(0.14f, 0.05f, SegmentLength),
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFE0A8), 0.55f),
                    Vector3.zero, false);
                for (int i = 0; i < 4; i++)
                {
                    PrimitiveBuilder.Box(t, "ParisGroundReflection",
                        new Vector3(side * 4.78f, 0.065f, -7.5f + i * 5f),
                        new Vector3(0.62f, 0.02f, 2.7f), reflection,
                        Vector3.zero, false);
                }
            }
        }

        /// <summary>Skyline parisienne lointaine (Far_, sans ombre) :
        /// silhouettes mauve-dorées, toits zinc et fenêtres chaudes
        /// derrière la rangée proche — profondeur, pas un panneau.</summary>
        private static void ParisFarSkyline(Transform t, int variant)
        {
            Transform far = PrimitiveBuilder.Group(t, "Far_ParisSkyline",
                Vector3.zero);
            Material facade = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xC9A58E), 0.38f, 0f, 0.30f);
            Material facadeAlt = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xB99AA6), 0.38f, 0f, 0.30f);
            Material zinc = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x71869C), 0.55f, 0.30f, 0.30f);
            Material window = MaterialLibrary.Get(
                DesignSystem.Hex(0xFFD9A0), 0.85f);
            bool riverSide = variant == 0 || variant == 2;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (side < 0 && riverSide ? 18.6f : 15.6f);
                if (side < 0 && riverSide)
                {
                    // Rive opposée : socle pierre sous la skyline.
                    PrimitiveBuilder.Box(far, "FarBank",
                        new Vector3(x, -0.10f, 0f),
                        new Vector3(7.5f, 0.35f, SegmentLength),
                        MaterialLibrary.GetSurface(
                            PrimitiveBuilder.Hex(0xA98F72), 0.4f, 0f, 0.30f),
                        Vector3.zero, false);
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = -8f + i * 8f + (side > 0 ? 1.5f : -1f);
                    float height = 6.8f + ((i + (side > 0 ? 1 : 0)) % 3) * 1.15f;
                    Transform b = PrimitiveBuilder.Group(far, "FarHaussmann",
                        new Vector3(x, 0f, z), new Vector3(0f, side * 90f, 0f));
                    PrimitiveBuilder.Box(b, "FarBody",
                        new Vector3(0f, height * 0.5f, 0f),
                        new Vector3(6.6f, height, 3.6f),
                        i % 2 == 0 ? facade : facadeAlt,
                        Vector3.zero, false);
                    PrimitiveBuilder.Wedge(b, "FarZincRoof",
                        new Vector3(0f, height + 0.62f, -0.85f),
                        new Vector3(6.8f, 1.3f, 1.9f), zinc,
                        new Vector3(0f, 180f, 0f), false);
                    PrimitiveBuilder.Wedge(b, "FarZincRoofBack",
                        new Vector3(0f, height + 0.62f, 0.85f),
                        new Vector3(6.8f, 1.3f, 1.9f), zinc,
                        Vector3.zero, false);
                    for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 4; col++)
                    {
                        if ((row * 4 + col + i) % 3 == 0) continue;
                        PrimitiveBuilder.Box(b, "FarWindow",
                            new Vector3(-2.35f + col * 1.55f,
                                1.35f + row * 1.45f, -1.84f),
                            new Vector3(0.52f, 0.82f, 0.06f), window,
                            Vector3.zero, false);
                    }
                }
            }
        }

        /// <summary>Immeuble haussmannien : pierre claire, balcons filants,
        /// fenêtres chaudes, toit zinc mansardé + cheminées. Face piste.</summary>
        private static void HaussmannBuilding(Transform parent, Vector3 pos, int side,
            float height, System.Random rng)
        {
            Transform b = PrimitiveBuilder.Group(parent, "Haussmann", pos,
                new Vector3(0f, side * 90f, 0f));
            // Rebond doré du crépuscule : albédo crème clair SANS texture
            // pierre (qui multipliait 0,62-1,0 et noircissait la façade
            // en contre-jour) + émission 0,30 calibrée pour survivre à
            // la quantification du merger (palier 0,5) sans brûler.
            int[] facadeTones = { 0xF2DFBA, 0xEFD3AC, 0xF5E7C8 };
            Material stone = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(facadeTones[rng.Next(facadeTones.Length)]),
                0.44f, 0f, 0.30f);
            Material stoneLight = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xFFF0D2), 0.46f, 0f, 0.30f);
            Material stoneDark = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xD9BE92), 0.42f, 0f, 0.30f);
            Material zinc = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x8298AE), 0.62f, 0.32f, 0.30f);
            Material zincDark = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x647A92), 0.58f, 0.32f, 0.30f);
            Material windowWarm = MaterialLibrary.Get(
                DesignSystem.Hex(0xFFCE82), 1.15f);
            Material windowSoft = MaterialLibrary.Get(
                DesignSystem.Hex(0xFFE3B3), 0.85f);
            Material windowDark = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x5E7A9E), 0.88f, 0.12f, 0.30f);
            Material rail = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x4A4038), 0.5f, 0.35f, 0.30f);
            Material shutter = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x6E8A9E), 0.5f, 0f, 0.30f);
            // Corps + soubassement + pilastres verticaux (rythme façade).
            PrimitiveBuilder.Box(b, "Body", new Vector3(0f, height * 0.5f, 0f),
                new Vector3(6.4f, height, 3.4f), stone);
            PrimitiveBuilder.Box(b, "Base", new Vector3(0f, 0.45f, -0.06f),
                new Vector3(6.55f, 0.9f, 3.55f), stoneDark);
            for (int i = 0; i < 6; i++)
            {
                PrimitiveBuilder.Box(b, "Pilaster",
                    new Vector3(-3.05f + i * 1.22f, height * 0.52f, -1.73f),
                    new Vector3(0.20f, height - 0.7f, 0.10f), stoneLight,
                    Vector3.zero, false);
            }
            // Rez-de-chaussée : vitrines chaudes + auvents génériques.
            Material awning = PrimitiveBuilder.MatHex(
                rng.Next(2) == 0 ? 0x9E3A44 : 0x2E6E62, 0.30f);
            for (int i = 0; i < 4; i++)
            {
                float x = -2.35f + i * 1.57f;
                PrimitiveBuilder.Box(b, "ShopWindow",
                    new Vector3(x, 0.62f, -1.80f),
                    new Vector3(1.18f, 1.05f, 0.07f), windowSoft,
                    Vector3.zero, false);
                PrimitiveBuilder.Box(b, "ShopMullion",
                    new Vector3(x, 0.62f, -1.85f),
                    new Vector3(0.06f, 1.05f, 0.04f), rail,
                    Vector3.zero, false);
                PrimitiveBuilder.Box(b, "ShopAwning",
                    new Vector3(x, 1.28f, -1.98f),
                    new Vector3(1.34f, 0.07f, 0.52f), awning,
                    new Vector3(22f, 0f, 0f), false);
            }
            int floors = Mathf.Max(3, Mathf.RoundToInt(height / 1.45f));
            for (int f = 0; f < floors; f++)
            {
                float y = 2.05f + f * 1.38f;
                if (y > height - 0.55f) break;
                // Corniche + balcon filant : dalle, lisses et barreaux.
                PrimitiveBuilder.Box(b, "Cornice", new Vector3(0f, y - 0.66f, -1.76f),
                    new Vector3(6.5f, 0.14f, 0.16f), stoneLight, Vector3.zero, false);
                PrimitiveBuilder.Box(b, "BalconySlab", new Vector3(0f, y - 0.55f, -1.90f),
                    new Vector3(6.3f, 0.09f, 0.38f), stoneDark, Vector3.zero, false);
                PrimitiveBuilder.Box(b, "BalconyRailTop", new Vector3(0f, y - 0.16f, -2.06f),
                    new Vector3(6.3f, 0.055f, 0.055f), rail, Vector3.zero, false);
                PrimitiveBuilder.Box(b, "BalconyRailLow", new Vector3(0f, y - 0.46f, -2.06f),
                    new Vector3(6.3f, 0.04f, 0.04f), rail, Vector3.zero, false);
                for (int bar = 0; bar < 13; bar++)
                {
                    PrimitiveBuilder.Box(b, "BalconyBar",
                        new Vector3(-3.0f + bar * 0.5f, y - 0.31f, -2.06f),
                        new Vector3(0.035f, 0.32f, 0.035f), rail,
                        Vector3.zero, false);
                }
                for (int w = 0; w < 5; w++)
                {
                    float x = -2.45f + w * 1.22f;
                    double roll = rng.NextDouble();
                    Material glass = roll < 0.58f ? windowWarm
                        : roll < 0.78f ? windowSoft : windowDark;
                    // Encadrement clair + fenêtre + meneaux + linteau.
                    PrimitiveBuilder.Box(b, "WindowFrame",
                        new Vector3(x, y, -1.735f),
                        new Vector3(0.78f, 1.16f, 0.07f), stoneLight,
                        Vector3.zero, false);
                    PrimitiveBuilder.Box(b, "Window", new Vector3(x, y, -1.775f),
                        new Vector3(0.62f, 1.02f, 0.06f), glass,
                        Vector3.zero, false);
                    PrimitiveBuilder.Box(b, "WindowMullionV",
                        new Vector3(x, y, -1.81f),
                        new Vector3(0.045f, 1.02f, 0.03f), rail,
                        Vector3.zero, false);
                    PrimitiveBuilder.Box(b, "WindowMullionH",
                        new Vector3(x, y + 0.12f, -1.81f),
                        new Vector3(0.62f, 0.045f, 0.03f), rail,
                        Vector3.zero, false);
                    PrimitiveBuilder.Box(b, "WindowArch",
                        new Vector3(x, y + 0.64f, -1.75f),
                        new Vector3(0.86f, 0.15f, 0.09f), stoneDark,
                        Vector3.zero, false);
                    // Volets bleu-gris sur une fenêtre sur deux.
                    if ((w + f) % 2 == 0)
                    {
                        for (int sh = -1; sh <= 1; sh += 2)
                            PrimitiveBuilder.Box(b, "Shutter",
                                new Vector3(x + sh * 0.52f, y, -1.74f),
                                new Vector3(0.24f, 1.05f, 0.05f), shutter,
                                Vector3.zero, false);
                    }
                    // Jardinière fleurie au balcon (touche couleur).
                    if (roll < 0.45f)
                    {
                        PrimitiveBuilder.Box(b, "FlowerBox",
                            new Vector3(x, y - 0.48f, -2.02f),
                            new Vector3(0.66f, 0.16f, 0.20f),
                            MaterialLibrary.GetFoliage(
                                PrimitiveBuilder.Hex(0x6E9E4A)),
                            Vector3.zero, false);
                        SmallSphere(b, "FlowerBoxBloom",
                            new Vector3(x, y - 0.34f, -2.04f),
                            new Vector3(0.62f, 0.24f, 0.24f),
                            MaterialLibrary.Get(DesignSystem.Hex(
                                w % 2 == 0 ? 0xFF8FA8 : 0xFFD166), 0.55f),
                            Vector3.zero, false);
                    }
                }
            }
            // Toit mansardé zinc clair : pentes, gouttière dorée,
            // faîtage, lucarnes éclairées, cheminées + pots.
            PrimitiveBuilder.Wedge(b, "MansardFront", new Vector3(0f, height + 0.55f, -0.95f),
                new Vector3(6.5f, 1.15f, 1.7f), zinc, new Vector3(0f, 180f, 0f));
            PrimitiveBuilder.Wedge(b, "MansardBack", new Vector3(0f, height + 0.55f, 0.95f),
                new Vector3(6.5f, 1.15f, 1.7f), zincDark);
            PrimitiveBuilder.Box(b, "Gutter", new Vector3(0f, height + 0.02f, -1.84f),
                new Vector3(6.55f, 0.10f, 0.14f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.35f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(b, "Ridge", new Vector3(0f, height + 1.16f, 0f),
                new Vector3(6.5f, 0.14f, 0.55f), zincDark, Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                float x = -2.1f + i * 2.1f;
                PrimitiveBuilder.Box(b, "Dormer", new Vector3(x, height + 0.42f, -1.62f),
                    new Vector3(0.58f, 0.76f, 0.32f), stoneLight, Vector3.zero, false);
                PrimitiveBuilder.Box(b, "DormerWindow", new Vector3(x, height + 0.42f, -1.80f),
                    new Vector3(0.40f, 0.54f, 0.05f), windowWarm, Vector3.zero, false);
                PrimitiveBuilder.Pyramid(b, "DormerRoof", new Vector3(x, height + 0.94f, -1.62f),
                    new Vector3(0.72f, 0.36f, 0.44f), zincDark, Vector3.zero, false);
                PrimitiveBuilder.Box(b, "Chimney", new Vector3(x + 0.7f, height + 1.45f, 0.25f),
                    new Vector3(0.42f, 0.85f, 0.42f),
                    MaterialLibrary.GetSurface(
                        PrimitiveBuilder.Hex(0xD9A186), 0.45f, 0f, 0.30f),
                    Vector3.zero, false);
                PrimitiveBuilder.Cylinder(b, "ChimneyPot",
                    new Vector3(x + 0.7f, height + 1.98f, 0.25f), 0.11f, 0.28f,
                    PrimitiveBuilder.MatHex(0xC06A44, 0.30f), Vector3.zero, false);
            }
        }

        /// <summary>Tour Eiffel stylisée reconnaissable : 4 piliers courbes
        /// ajourés (poutres + croisillons), 2 étages, flèche + phare doré
        /// pulsant. Silhouette vraie 3D, lisible de tous les angles.</summary>
        private static void EiffelTower(Transform parent, Vector3 pos, float scale)
        {
            Transform tower = PrimitiveBuilder.Group(parent, "Far_EiffelTower", pos,
                new Vector3(0f, 18f, 0f));
            tower.localScale = Vector3.one * scale;
            Material iron = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x9A6A3E), 0.48f, 0.35f, 0.35f);
            Material ironDark = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x7A5230), 0.44f, 0.35f, 0.35f);
            Material gold = MaterialLibrary.Get(DesignSystem.PremiumGold, 1.5f);
            // Socle Champ-de-Mars : pelouse + allées dorées, la tour
            // ne flotte plus sur l'eau/le vide au bord du segment.
            PrimitiveBuilder.Box(tower, "EiffelPlinth", new Vector3(0f, -0.14f, 0f),
                new Vector3(8.6f, 0.30f, 8.6f),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x7A9E5A),
                    0.4f, 0f, 0.30f), Vector3.zero, false);
            PrimitiveBuilder.Box(tower, "EiffelPlinthPath", new Vector3(0f, 0.03f, 0f),
                new Vector3(1.5f, 0.06f, 8.6f),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xE8D2A4),
                    0.45f, 0f, 0.30f), Vector3.zero, false);
            PrimitiveBuilder.Box(tower, "EiffelPlinthPathCross",
                new Vector3(0f, 0.03f, 0f), new Vector3(8.6f, 0.06f, 1.5f),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xE8D2A4),
                    0.45f, 0f, 0.30f), Vector3.zero, false);
            // Profil : demi-largeur à chaque hauteur (courbe signature).
            float[] heights = { 0f, 2.6f, 5.2f, 7.6f, 10.2f, 12.6f, 14.6f };
            float[] half = { 3.1f, 2.35f, 1.62f, 1.12f, 0.72f, 0.42f, 0.20f };
            // 4 piliers : poutres entre niveaux + croisillons en X par face.
            for (int level = 0; level < heights.Length - 1; level++)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 from = new Vector3(sx * half[level], heights[level], sz * half[level]);
                    Vector3 to = new Vector3(sx * half[level + 1], heights[level + 1],
                        sz * half[level + 1]);
                    PrimitiveBuilder.CapsuleBetween(tower, "EiffelPillar", from, to,
                        0.42f - level * 0.035f, level % 2 == 0 ? iron : ironDark, false);
                }
                // Anneau horizontal + croisillons des 4 faces.
                float y0 = heights[level], y1 = heights[level + 1];
                float h0 = half[level], h1 = half[level + 1];
                for (int face = 0; face < 4; face++)
                {
                    float a = face * Mathf.PI * 0.5f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 sideDir = new Vector3(-dir.z, 0f, dir.x);
                    Vector3 bl = dir * h0 - sideDir * h0 + Vector3.up * y0;
                    Vector3 br = dir * h0 + sideDir * h0 + Vector3.up * y0;
                    Vector3 tl = dir * h1 - sideDir * h1 + Vector3.up * y1;
                    Vector3 tr = dir * h1 + sideDir * h1 + Vector3.up * y1;
                    PrimitiveBuilder.CapsuleBetween(tower, "EiffelCross", bl, tr, 0.13f,
                        ironDark, false);
                    PrimitiveBuilder.CapsuleBetween(tower, "EiffelCross", br, tl, 0.13f,
                        ironDark, false);
                    PrimitiveBuilder.CapsuleBetween(tower, "EiffelRing", bl, br, 0.15f,
                        iron, false);
                }
            }
            // Arche entre piliers (signature du premier étage).
            for (int face = 0; face < 4; face++)
            {
                float a = face * Mathf.PI * 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 sideDir = new Vector3(-dir.z, 0f, dir.x);
                Vector3[] arc = new Vector3[7];
                for (int i = 0; i < 7; i++)
                {
                    float u = i / 6f;
                    float lateral = Mathf.Lerp(-3.0f, 3.0f, u);
                    float lift = Mathf.Sin(u * Mathf.PI) * 2.5f;
                    arc[i] = dir * 2.95f + sideDir * lateral + Vector3.up * (0.25f + lift);
                }
                PrimitiveBuilder.Tube(tower, "EiffelArch", arc, 0.22f, iron, 8, false);
            }
            // Étages : dalles + garde-corps dorés + fenêtres chaudes.
            float[] deckY = { 5.2f, 10.2f };
            float[] deckHalf = { 1.95f, 1.02f };
            for (int d = 0; d < 2; d++)
            {
                PrimitiveBuilder.Box(tower, "EiffelDeck",
                    new Vector3(0f, deckY[d], 0f),
                    new Vector3(deckHalf[d] * 2f, 0.34f, deckHalf[d] * 2f), ironDark,
                    Vector3.zero, false);
                PrimitiveBuilder.Box(tower, "EiffelDeckGlow",
                    new Vector3(0f, deckY[d] + 0.30f, 0f),
                    new Vector3(deckHalf[d] * 2f + 0.08f, 0.10f, deckHalf[d] * 2f + 0.08f),
                    gold, Vector3.zero, false);
                PrimitiveBuilder.Box(tower, "EiffelDeckRoom",
                    new Vector3(0f, deckY[d] + 0.72f, 0f),
                    new Vector3(deckHalf[d] * 1.25f, 0.72f, deckHalf[d] * 1.25f),
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFE3B3), 1.1f),
                    Vector3.zero, false);
            }
            // Flèche + phare tournant (halo pulsant, groupe animé).
            PrimitiveBuilder.Cone(tower, "EiffelSpire", new Vector3(0f, 15.6f, 0f),
                0.30f, 2.0f, iron, Vector3.zero, false);
            Transform beacon = PrimitiveBuilder.Group(tower, "Anim_EiffelBeacon",
                new Vector3(0f, 16.75f, 0f));
            PrimitiveBuilder.Sphere(beacon, "BeaconCore", Vector3.zero, 0.55f,
                MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, 0f, 2.4f, 1.8f, 0.45f),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(beacon, "BeaconHalo", Vector3.zero, 1.7f,
                MaterialLibrary.GetTransparent(new Color(1f, 0.78f, 0.35f, 0.22f), 1.2f),
                Vector3.zero, false);
            RegisterAnim(beacon, EnvironmentAnimMode.PulseScale, 0f, 0.8f, 0.9f);
            // Contour illuminé : ampoules dorées sur les 4 arêtes du
            // profil signature (lisible de loin, scintillement du soir).
            for (int level = 0; level < heights.Length; level++)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    SmallSphere(tower, "EiffelContourLight",
                        new Vector3(sx * half[level], heights[level] + 0.15f,
                            sz * half[level]),
                        0.30f, MaterialLibrary.GetPulsing(
                            DesignSystem.Hex(0xFFD98A),
                            (level * 4 + (sx > 0 ? 1 : 0) + (sz > 0 ? 2 : 0)) * 0.07f,
                            2.0f, 2.2f, 0.5f), Vector3.zero, false);
                }
            }
            for (int i = 0; i < 10; i++)
            {
                float y = 1.2f + i * 1.35f;
                float h = Mathf.Lerp(2.75f, 0.42f, y / 14.6f);
                float angle = i * 2.4f;
                SmallSphere(tower, "EiffelSparkle",
                    new Vector3(Mathf.Cos(angle) * h, y, Mathf.Sin(angle) * h),
                    0.24f, MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFFE3B3),
                        i * 0.31f, 2.0f, 2.2f, 0.5f), Vector3.zero, false);
            }
        }

        /// <summary>Quais de Seine : eau réfléchissante crépuscule, mur de
        /// quai en pierre, parapet, reflets dorés, bouées.</summary>
        private static void SeineQuay(Transform t, int side)
        {
            Material water = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x3E6E9E), 0.94f, 0.1f, 0.30f);
            PrimitiveBuilder.Box(t, "SeineWater", new Vector3(side * 11.8f, -0.34f, 0f),
                new Vector3(11.5f, 0.22f, SegmentLength), water, Vector3.zero, false);
            // Reflets du couchant : rubans dorés rasants sur l'eau.
            Material reflection = MaterialLibrary.GetTransparent(
                new Color(1f, 0.70f, 0.38f, 0.50f), 1.0f);
            for (int i = 0; i < 8; i++)
            {
                PrimitiveBuilder.Box(t, "SeineReflection",
                    new Vector3(side * (7.9f + (i % 4) * 1.55f), -0.20f,
                        -8.75f + i * 2.5f),
                    new Vector3(0.62f, 0.05f, 1.9f), reflection,
                    Vector3.zero, false);
            }
            // Reflet vertical de la Tour/des lampes : colonne dorée.
            PrimitiveBuilder.Box(t, "SeineTowerReflection",
                new Vector3(side * 10.6f, -0.19f, 6.5f),
                new Vector3(1.15f, 0.05f, 5.5f),
                MaterialLibrary.GetTransparent(
                    new Color(1f, 0.76f, 0.42f, 0.36f), 1.0f),
                Vector3.zero, false);
            // Mur de quai + parapet pierre + anneaux d'amarrage.
            Material quayStone = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xB8A284), 0.45f, 0f, 0.30f);
            PrimitiveBuilder.Box(t, "QuayWall", new Vector3(side * 6.05f, -0.18f, 0f),
                new Vector3(0.55f, 0.85f, SegmentLength), quayStone);
            PrimitiveBuilder.Box(t, "QuayParapet", new Vector3(side * 5.85f, 0.42f, 0f),
                new Vector3(0.34f, 0.42f, SegmentLength),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xD2BC96), 0.46f, 0f, 0.30f));
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Torus(t, "MooringRing",
                    new Vector3(side * 6.36f, 0.02f, -7.5f + i * 5f), 0.16f, 0.045f,
                    MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x3A3A42), 0.3f),
                    new Vector3(0f, 90f, 0f), false);
                PrimitiveBuilder.Sphere(t, "Buoy",
                    new Vector3(side * (8.6f + (i % 2) * 2.2f), -0.16f, -6f + i * 4.2f),
                    new Vector3(0.42f, 0.34f, 0.42f),
                    PrimitiveBuilder.MatHex(i % 2 == 0 ? 0xC93A47 : 0xFFF3C4),
                    Vector3.zero, false);
            }
        }

        /// <summary>Pont sur la Seine (perpendiculaire, hors piste) : arches
        /// pierre, tablier, réverbères, statues génériques aux piles.</summary>
        private static void SeineBridge(Transform t, float z)
        {
            Transform bridge = PrimitiveBuilder.Group(t, "SeineBridge",
                new Vector3(-11.5f, 0f, z));
            Material stone = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xE2CCA6), 0.46f, 0f, 0.30f);
            Material stoneDark = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xC6AC82), 0.44f, 0f, 0.30f);
            // Tablier + parapets.
            PrimitiveBuilder.Box(bridge, "BridgeDeck", new Vector3(0f, 1.55f, 0f),
                new Vector3(12.5f, 0.42f, 2.6f), stone);
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(bridge, "BridgeParapet",
                    new Vector3(0f, 2.05f, s * 1.22f),
                    new Vector3(12.5f, 0.55f, 0.20f), stoneDark, Vector3.zero, false);
                PrimitiveBuilder.Box(bridge, "BridgeRailGlow",
                    new Vector3(0f, 2.38f, s * 1.22f),
                    new Vector3(12.5f, 0.09f, 0.24f),
                    MaterialLibrary.Get(DesignSystem.PremiumGold, 0.9f),
                    Vector3.zero, false);
            }
            // 3 arches : piles + arcs en tube pierre.
            for (int i = 0; i < 4; i++)
            {
                float x = -5.4f + i * 3.6f;
                PrimitiveBuilder.Box(bridge, "BridgePier", new Vector3(x, 0.45f, 0f),
                    new Vector3(0.85f, 1.9f, 2.3f), stoneDark);
                PrimitiveBuilder.Cone(bridge, "PierCutwater", new Vector3(x, 0.1f, 1.45f),
                    0.55f, 1.1f, stoneDark, new Vector3(90f, 0f, 0f), false);
            }
            for (int i = 0; i < 3; i++)
            {
                float cx = -3.6f + i * 3.6f;
                Vector3[] arc = new Vector3[7];
                for (int j = 0; j < 7; j++)
                {
                    float u = j / 6f;
                    arc[j] = new Vector3(cx + Mathf.Lerp(-1.75f, 1.75f, u),
                        0.15f + Mathf.Sin(u * Mathf.PI) * 1.15f, 1.18f);
                }
                PrimitiveBuilder.Tube(bridge, "BridgeArch", arc, 0.21f, stone, 8, false);
                Vector3[] arcBack = new Vector3[7];
                for (int j = 0; j < 7; j++)
                    arcBack[j] = new Vector3(arc[j].x, arc[j].y, -1.18f);
                PrimitiveBuilder.Tube(bridge, "BridgeArchBack", arcBack, 0.21f, stone, 8, false);
            }
            // Réverbères du pont + statues génériques (silhouettes dorées).
            for (int i = 0; i < 3; i++)
            {
                float x = -4.2f + i * 4.2f;
                ParisLamp(bridge, new Vector3(x, 1.76f, 1.05f));
                Transform statue = PrimitiveBuilder.Group(bridge, "BridgeStatue",
                    new Vector3(x + 2.1f, 1.76f, -1.0f));
                PrimitiveBuilder.Box(statue, "StatuePedestal", new Vector3(0f, 0.4f, 0f),
                    new Vector3(0.55f, 0.8f, 0.55f), stoneDark, Vector3.zero, false);
                PrimitiveBuilder.Capsule(statue, "StatueBody", new Vector3(0f, 1.35f, 0f),
                    0.42f, 1.15f, MaterialLibrary.GetMetallic(
                        DesignSystem.Hex(0xB08A4A), 0.35f), Vector3.zero, false);
                PrimitiveBuilder.Sphere(statue, "StatueHead", new Vector3(0f, 2.08f, 0f),
                    0.34f, MaterialLibrary.GetMetallic(DesignSystem.Hex(0xB08A4A), 0.35f),
                    Vector3.zero, false);
                PrimitiveBuilder.Cone(statue, "StatueTorch", new Vector3(0.34f, 1.95f, 0f),
                    0.13f, 0.42f, MaterialLibrary.Get(DesignSystem.PremiumGold, 1.9f),
                    Vector3.zero, false);
            }
        }

        /// <summary>Péniche sur la Seine : coque, cabine éclairée, cargaison,
        /// balancement doux (Anim_).</summary>
        private static void SeineBarge(Transform t, Vector3 pos)
        {
            Transform barge = PrimitiveBuilder.Group(t, "Anim_SeineBarge", pos);
            Material hull = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x4E6A86), 0.55f, 0.2f, 0.30f);
            PrimitiveBuilder.Box(barge, "BargeHull", new Vector3(0f, 0.02f, 0f),
                new Vector3(2.5f, 0.72f, 7.6f), hull);
            PrimitiveBuilder.Wedge(barge, "BargeBow", new Vector3(0f, 0.02f, 4.35f),
                new Vector3(2.5f, 0.72f, 1.3f), hull, new Vector3(0f, 90f, 0f));
            PrimitiveBuilder.Box(barge, "BargeDeck", new Vector3(0f, 0.44f, -0.6f),
                new Vector3(2.3f, 0.14f, 6.4f),
                MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34)),
                Vector3.zero, false);
            // Cabine éclairée + toit + cheminée fumante douce.
            PrimitiveBuilder.Box(barge, "BargeCabin", new Vector3(0f, 1.05f, -2.7f),
                new Vector3(1.9f, 1.1f, 1.7f),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xF2DFBA), 0.44f, 0f, 0.30f));
            PrimitiveBuilder.Box(barge, "BargeCabinRoof", new Vector3(0f, 1.68f, -2.7f),
                new Vector3(2.1f, 0.16f, 1.9f), PrimitiveBuilder.MatHex(0x5A6B7E),
                Vector3.zero, false);
            for (int s = -1; s <= 1; s += 2)
                PrimitiveBuilder.Box(barge, "BargeWindow",
                    new Vector3(s * 0.97f, 1.12f, -2.7f),
                    new Vector3(0.05f, 0.52f, 0.85f),
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFD9A0), 1.5f),
                    Vector3.zero, false);
            PrimitiveBuilder.Cylinder(barge, "BargeStack", new Vector3(0.55f, 1.95f, -3.3f),
                0.13f, 0.75f, PrimitiveBuilder.MatHex(0x2B2B33), Vector3.zero, false);
            // Cargaison : caisses + tonneaux + guirlande dorée.
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Box(barge, "BargeCrate",
                    new Vector3(i % 2 == 0 ? -0.55f : 0.55f, 0.82f, -0.9f + i * 1.15f),
                    new Vector3(0.95f, 0.62f, 0.95f),
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(
                        i % 2 == 0 ? 0xA8763E : 0x8B5E34)),
                    new Vector3(0f, i * 9f, 0f), false);
            }
            for (int i = 0; i < 5; i++)
            {
                SmallSphere(barge, "BargeGarland",
                    new Vector3(-1.05f + i * 0.52f, 1.55f - Mathf.Sin(i / 4f * Mathf.PI) * 0.28f,
                        1.6f),
                    0.13f, MaterialLibrary.GetPulsing(DesignSystem.PremiumGold,
                        i * 0.25f, 1.9f), Vector3.zero, false);
            }
            RegisterAnim(barge, EnvironmentAnimMode.BobY, pos.z, 0.55f, 0.5f);
        }

        /// <summary>Arc de triomphe stylisé au-dessus de la piste (piliers
        /// hors voies, voûte à 4,8) : on court dessous, moment signature.</summary>
        private static void TriumphalArch(Transform t, float z)
        {
            Transform arch = PrimitiveBuilder.Group(t, "TriumphalArch",
                new Vector3(0f, 0f, z));
            Material stone = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xF0DCB2), 0.46f, 0f, 0.30f);
            Material stoneDark = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xD8BE92), 0.44f, 0f, 0.30f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(arch, "ArchPillar",
                    new Vector3(side * 5.3f, 2.9f, 0f),
                    new Vector3(1.7f, 5.8f, 2.2f), stone);
                PrimitiveBuilder.Box(arch, "ArchPillarBase",
                    new Vector3(side * 5.3f, 0.35f, 0f),
                    new Vector3(2.0f, 0.7f, 2.5f), stoneDark, Vector3.zero, false);
                // Bas-relief générique : médaillon doré + étoile.
                PrimitiveBuilder.Disc(arch, "ArchMedallion",
                    new Vector3(side * 5.3f, 3.6f, -1.13f), 0.62f, 0.10f,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f),
                    new Vector3(90f, 0f, 0f));
                PrimitiveBuilder.Star(arch, "ArchStar",
                    new Vector3(side * 5.3f, 3.6f, -1.22f), 0.72f,
                    MaterialLibrary.Get(DesignSystem.PremiumGold, 1.2f),
                    Vector3.zero, false);
                ParisLamp(arch, new Vector3(side * 4.35f, 0f, -1.6f));
            }
            // Voûte : arc en tube + entablement + attique + frise dorée.
            Vector3[] vault = new Vector3[9];
            for (int i = 0; i < 9; i++)
            {
                float u = i / 8f;
                vault[i] = new Vector3(Mathf.Lerp(-5.3f, 5.3f, u),
                    4.55f + Mathf.Sin(u * Mathf.PI) * 1.55f, 0f);
            }
            PrimitiveBuilder.Tube(arch, "ArchVault", vault, 0.95f, stone, 10, false);
            PrimitiveBuilder.Box(arch, "ArchEntablature", new Vector3(0f, 6.55f, 0f),
                new Vector3(12.4f, 0.85f, 2.35f), stone);
            PrimitiveBuilder.Box(arch, "ArchFrieze", new Vector3(0f, 6.12f, -1.20f),
                new Vector3(12.4f, 0.22f, 0.06f),
                MaterialLibrary.Get(DesignSystem.PremiumGold, 1.0f), Vector3.zero, false);
            PrimitiveBuilder.Box(arch, "ArchAttic", new Vector3(0f, 7.35f, 0f),
                new Vector3(11.6f, 0.80f, 2.1f), stoneDark);
            PrimitiveBuilder.Label(arch, "ArchLabel", new Vector3(0f, 7.35f, -1.10f),
                "ELARUSH", DesignSystem.PremiumGold, 0.52f);
            // Quadrige générique stylisé au sommet.
            Transform quad = PrimitiveBuilder.Group(arch, "ArchQuadriga",
                new Vector3(0f, 7.75f, 0f));
            Material bronze = MaterialLibrary.GetMetallic(DesignSystem.Hex(0x8A6A3A), 0.4f);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.85f : 0.85f;
                PrimitiveBuilder.Capsule(quad, "QuadHorse", new Vector3(x, 0.55f, 0f),
                    0.42f, 1.05f, bronze, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Cone(quad, "QuadHorseHead", new Vector3(x, 0.92f, -0.62f),
                    0.17f, 0.55f, bronze, new Vector3(-55f, 0f, 0f), false);
                for (int leg = 0; leg < 4; leg++)
                    PrimitiveBuilder.Cylinder(quad, "QuadLeg",
                        new Vector3(x + (leg % 2 == 0 ? -0.14f : 0.14f), 0.22f,
                            leg < 2 ? -0.32f : 0.32f),
                        0.055f, 0.45f, bronze, Vector3.zero, false);
            }
            PrimitiveBuilder.Box(quad, "QuadChariot", new Vector3(0f, 0.62f, 0.75f),
                new Vector3(1.15f, 0.55f, 0.7f), bronze, Vector3.zero, false);
            PrimitiveBuilder.Capsule(quad, "QuadFigure", new Vector3(0f, 1.25f, 0.75f),
                0.36f, 0.95f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f),
                Vector3.zero, false);
            PrimitiveBuilder.Star(quad, "QuadStar", new Vector3(0f, 2.05f, 0.75f), 0.62f,
                MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, 0.2f, 1.9f),
                Vector3.zero, false);
        }

        /// <summary>Réverbère parisien à GLOBE ROND (retour capture :
        /// l'ancien cylindre émissif saturé lisait comme un carré
        /// blanc) : sphère dorée chaude non brûlée, cœur lumineux,
        /// anneaux de cage, chapeau conique, halo contenu.</summary>
        private static void ParisLamp(Transform parent, Vector3 pos)
        {
            Transform lamp = PrimitiveBuilder.Group(parent, "ParisLamp", pos);
            Material iron = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x3E4A4A), 0.5f, 0.3f, 0.30f);
            Material brass = MaterialLibrary.GetMetallic(
                DesignSystem.PremiumGold, 0.35f);
            PrimitiveBuilder.Cylinder(lamp, "LampBase", new Vector3(0f, 0.22f, 0f),
                0.18f, 0.44f, iron, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(lamp, "LampBaseRing", new Vector3(0f, 0.46f, 0f),
                0.13f, 0.10f, brass, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(lamp, "LampPost", new Vector3(0f, 1.65f, 0f),
                0.065f, 2.9f, iron, Vector3.zero, false);
            PrimitiveBuilder.Torus(lamp, "LampCollar", new Vector3(0f, 1.15f, 0f),
                0.10f, 0.035f, brass, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Torus(lamp, "LampCollarTop", new Vector3(0f, 2.72f, 0f),
                0.09f, 0.032f, brass, new Vector3(90f, 0f, 0f), false);
            // Globe sphérique doré : silhouette ronde de tous les angles,
            // émission contenue (1,15) pour garder le modelé + cœur.
            PrimitiveBuilder.Sphere(lamp, "LampGlobe", new Vector3(0f, 3.22f, 0f),
                0.62f, MaterialLibrary.Get(DesignSystem.Hex(0xFFCE82), 1.15f),
                Vector3.zero, false);
            SmallSphere(lamp, "LampCore", new Vector3(0f, 3.22f, 0f), 0.30f,
                MaterialLibrary.Get(DesignSystem.Hex(0xFFF0C8), 1.65f),
                Vector3.zero, false);
            // Cage : anneau équatorial + méridien, lecture « lanterne ».
            PrimitiveBuilder.Torus(lamp, "LampGlobeRing", new Vector3(0f, 3.22f, 0f),
                0.315f, 0.028f, brass, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Torus(lamp, "LampGlobeMeridian",
                new Vector3(0f, 3.22f, 0f), 0.315f, 0.024f, brass,
                Vector3.zero, false);
            PrimitiveBuilder.Cone(lamp, "LampCap", new Vector3(0f, 3.68f, 0f),
                0.40f, 0.40f, iron, Vector3.zero, false);
            PrimitiveBuilder.Sphere(lamp, "LampFinial", new Vector3(0f, 3.96f, 0f), 0.14f,
                brass, Vector3.zero, false);
            // Halo contenu + flaque de lumière au sol (reflet trottoir).
            SmallSphere(lamp, "LampHalo", new Vector3(0f, 3.22f, 0f), 1.25f,
                MaterialLibrary.GetTransparent(
                    new Color(1f, 0.76f, 0.42f, 0.13f), 0.9f),
                Vector3.zero, false);
            PrimitiveBuilder.Disc(lamp, "LampPool", new Vector3(0f, 0.07f, 0f),
                1.05f, 0.03f, MaterialLibrary.GetTransparent(
                    new Color(1f, 0.76f, 0.42f, 0.22f), 0.75f));
        }

        /// <summary>Platane d'alignement (retour capture : plus de
        /// « boule noire ») : tronc/branches visibles, couronne
        /// IRRÉGULIÈRE en lobes vert chaud éclairés par le couchant,
        /// lobes dorés côté lumière, grille d'arbre au sol.</summary>
        private static void PlaneTree(Transform parent, Vector3 pos, float scale,
            System.Random rng)
        {
            Transform tree = PrimitiveBuilder.Group(parent, "PlaneTree", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            tree.localScale = Vector3.one * scale;
            Material bark = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x9A7E5E), 0.42f, 0f, 0.30f);
            PrimitiveBuilder.Cylinder(tree, "Trunk", new Vector3(0f, 1.15f, 0f),
                0.17f, 2.3f, bark);
            PrimitiveBuilder.Cylinder(tree, "TrunkFlare", new Vector3(0f, 0.18f, 0f),
                0.26f, 0.36f, bark, Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + 0.5f;
                PrimitiveBuilder.CapsuleBetween(tree, "Branch",
                    new Vector3(0f, 2.05f, 0f),
                    new Vector3(Mathf.Cos(a) * 0.95f, 3.0f, Mathf.Sin(a) * 0.95f),
                    0.17f, bark, false);
            }
            // Verts chauds clairs sans texture feuillage assombrissante
            // (0,58-1,0) : la couronne reste verte au crépuscule.
            Material leaf = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x5E9E4A), 0.34f, 0f, 0.30f);
            Material leafWarm = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x7FAE4E), 0.34f, 0f, 0.30f);
            Material leafGold = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xA8B85A), 0.36f, 0f, 0.30f);
            // Lobes décalés/asymétriques (SmallSphere basse résolution,
            // fusionnés ensuite) : silhouette taillée mais organique.
            SmallSphere(tree, "CanopyMain", new Vector3(0f, 3.55f, 0f),
                new Vector3(2.05f, 1.45f, 2.05f), leaf, Vector3.zero, false);
            SmallSphere(tree, "CanopyTop", new Vector3(0.42f, 4.22f, 0.18f),
                new Vector3(1.35f, 0.95f, 1.35f), leafGold, Vector3.zero, false);
            SmallSphere(tree, "CanopyLow", new Vector3(-0.55f, 3.05f, -0.35f),
                new Vector3(1.25f, 0.85f, 1.25f), leafWarm, Vector3.zero, false);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.35f;
                float r = 0.92f + (i % 2) * 0.16f;
                SmallSphere(tree, "CanopyCluster",
                    new Vector3(Mathf.Cos(a) * r,
                        3.28f + (i % 3) * 0.34f, Mathf.Sin(a) * r),
                    new Vector3(0.98f, 0.72f, 0.98f),
                    i % 3 == 0 ? leafGold : i % 2 == 0 ? leafWarm : leaf,
                    Vector3.zero, false);
            }
            // Quelques fruits dorés du platane, points de lumière.
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + 0.9f;
                SmallSphere(tree, "PlaneFruit",
                    new Vector3(Mathf.Cos(a) * 1.02f, 2.95f + (i % 2) * 0.3f,
                        Mathf.Sin(a) * 1.02f),
                    0.15f, MaterialLibrary.Get(DesignSystem.Hex(0xFFD166), 0.7f),
                    Vector3.zero, false);
            }
            PrimitiveBuilder.Disc(tree, "TreeGrate", new Vector3(0f, 0.07f, 0f),
                0.62f, 0.05f, MaterialLibrary.GetSurface(
                    PrimitiveBuilder.Hex(0x5A5A64), 0.5f, 0.3f, 0.30f));
        }

        /// <summary>Terrasse de café générique : auvent rayé, tables rondes,
        /// chaises, jardinières fleuries. Aucune marque.</summary>
        private static void CafeTerrace(Transform parent, Vector3 pos, int side)
        {
            Transform cafe = PrimitiveBuilder.Group(parent, "CafeTerrace", pos,
                new Vector3(0f, side * 90f, 0f));
            // Auvent incliné rayé rouge/crème (bandes volumétriques).
            for (int i = 0; i < 6; i++)
            {
                PrimitiveBuilder.Box(cafe, "AwningStripe",
                    new Vector3(-1.55f + i * 0.62f, 2.42f, -0.55f),
                    new Vector3(0.62f, 0.07f, 1.85f),
                    PrimitiveBuilder.MatHex(i % 2 == 0 ? 0xA8323E : 0xFFF3DC),
                    new Vector3(24f, 0f, 0f), false);
            }
            PrimitiveBuilder.Box(cafe, "CafeSignBoard", new Vector3(0f, 2.95f, -0.25f),
                new Vector3(3.6f, 0.55f, 0.14f), PrimitiveBuilder.MatHex(0x2E3A3A),
                Vector3.zero, false);
            PrimitiveBuilder.Label(cafe, "CafeSign", new Vector3(0f, 2.95f, -0.34f),
                "CAFÉ", DesignSystem.Hex(0xFFD98A), 0.38f);
            for (int i = 0; i < 3; i++)
            {
                float x = -1.35f + i * 1.35f;
                PrimitiveBuilder.Cylinder(cafe, "CafeTableTop",
                    new Vector3(x, 0.72f, -0.85f), 0.42f, 0.06f,
                    MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xFFF4DE), 0.46f, 0f, 0.30f),
                    Vector3.zero, false);
                PrimitiveBuilder.Cylinder(cafe, "CafeTableLeg",
                    new Vector3(x, 0.36f, -0.85f), 0.045f, 0.72f,
                    PrimitiveBuilder.MatHex(0x2B2B33), Vector3.zero, false);
                PrimitiveBuilder.Sphere(cafe, "CafeCup", new Vector3(x + 0.14f, 0.80f, -0.85f),
                    0.11f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
                for (int c = 0; c < 2; c++)
                {
                    float cx = x + (c == 0 ? -0.62f : 0.62f);
                    PrimitiveBuilder.Box(cafe, "CafeChairSeat",
                        new Vector3(cx, 0.45f, -0.85f),
                        new Vector3(0.42f, 0.06f, 0.42f),
                        MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0xA8763E)),
                        Vector3.zero, false);
                    PrimitiveBuilder.Box(cafe, "CafeChairBack",
                        new Vector3(cx + (c == 0 ? -0.20f : 0.20f), 0.78f, -0.85f),
                        new Vector3(0.06f, 0.62f, 0.42f),
                        MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0xA8763E)),
                        Vector3.zero, false);
                }
            }
            // Jardinières fleuries.
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1.95f : 1.95f;
                PrimitiveBuilder.Box(cafe, "Planter", new Vector3(x, 0.30f, -0.85f),
                    new Vector3(0.55f, 0.60f, 0.55f),
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x5C4A32)),
                    Vector3.zero, false);
                PrimitiveBuilder.Sphere(cafe, "PlanterBush", new Vector3(x, 0.82f, -0.85f),
                    new Vector3(0.72f, 0.55f, 0.72f),
                    MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x3E7A34)),
                    Vector3.zero, false);
                for (int f = 0; f < 4; f++)
                    SmallSphere(cafe, "PlanterFlower",
                        new Vector3(x + (f % 2 == 0 ? -0.22f : 0.22f), 1.02f,
                            -0.85f + (f < 2 ? -0.18f : 0.18f)),
                        0.14f, MaterialLibrary.Get(DesignSystem.Hex(
                            f % 2 == 0 ? 0xFF8FD8 : 0xFFD166), 0.9f),
                        Vector3.zero, false);
            }
        }

        /// <summary>Kiosque parisien : colonne Morris générique, dôme vert,
        /// affiches colorées sans marque.</summary>
        private static void ParisKiosk(Transform parent, Vector3 pos)
        {
            Transform kiosk = PrimitiveBuilder.Group(parent, "ParisKiosk", pos);
            Material green = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x2E7A62), 0.55f, 0.2f, 0.30f);
            PrimitiveBuilder.Cylinder(kiosk, "KioskBody", new Vector3(0f, 1.35f, 0f),
                0.72f, 2.7f, green);
            PrimitiveBuilder.Cylinder(kiosk, "KioskBase", new Vector3(0f, 0.16f, 0f),
                0.85f, 0.32f, PrimitiveBuilder.MatHex(0x2B2B33), Vector3.zero, false);
            PrimitiveBuilder.Sphere(kiosk, "KioskDome", new Vector3(0f, 2.85f, 0f),
                new Vector3(1.65f, 1.05f, 1.65f), green, Vector3.zero, false);
            PrimitiveBuilder.Sphere(kiosk, "KioskFinial", new Vector3(0f, 3.55f, 0f), 0.22f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f),
                Vector3.zero, false);
            int[] posterColors = { 0xFF8A5A, 0x43C8FF, 0xFFD166, 0xFF8FD8 };
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + 0.4f;
                PrimitiveBuilder.Box(kiosk, "KioskPoster",
                    new Vector3(Mathf.Cos(a) * 0.74f, 1.45f, Mathf.Sin(a) * 0.74f),
                    new Vector3(0.78f, 1.55f, 0.05f),
                    MaterialLibrary.Get(DesignSystem.Hex(posterColors[i]), 0.55f),
                    new Vector3(0f, -a * Mathf.Rad2Deg + 90f, 0f), false);
            }
        }

        /// <summary>Monument générique à dôme doré (silhouette d'inspiration
        /// parisienne, sans reproduction d'un bâtiment précis).</summary>
        private static void GoldenDomeMonument(Transform parent, Vector3 pos)
        {
            Transform m = PrimitiveBuilder.Group(parent, "Far_GoldenDome", pos);
            Material stone = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xEED9AE), 0.46f, 0f, 0.30f);
            PrimitiveBuilder.Box(m, "DomeBase", new Vector3(0f, 2.2f, 0f),
                new Vector3(5.2f, 4.4f, 5.2f), stone, Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + Mathf.PI * 0.25f;
                PrimitiveBuilder.Cylinder(m, "DomeColumn",
                    new Vector3(Mathf.Cos(a) * 2.45f, 2.2f, Mathf.Sin(a) * 2.45f),
                    0.30f, 4.4f, stone, Vector3.zero, false);
            }
            PrimitiveBuilder.Cylinder(m, "DomeDrum", new Vector3(0f, 5.15f, 0f),
                1.95f, 1.5f, stone, Vector3.zero, false);
            PrimitiveBuilder.Sphere(m, "DomeGold", new Vector3(0f, 6.55f, 0f),
                new Vector3(3.9f, 3.1f, 3.9f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.55f),
                Vector3.zero, false);
            PrimitiveBuilder.Cone(m, "DomeLantern", new Vector3(0f, 8.55f, 0f),
                0.42f, 1.15f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(m, "DomeBeacon", new Vector3(0f, 9.30f, 0f), 0.34f,
                MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, 0.6f, 2.2f),
                Vector3.zero, false);
        }

        /// <summary>Fontaine de place : bassin, vasques étagées, jets d'eau
        /// animés en douceur.</summary>
        private static void ParisFountain(Transform parent, Vector3 pos)
        {
            Transform f = PrimitiveBuilder.Group(parent, "ParisFountain", pos);
            Material stone = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xE2CCA6), 0.46f, 0f, 0.30f);
            PrimitiveBuilder.Cylinder(f, "FountainBasin", new Vector3(0f, 0.38f, 0f),
                1.75f, 0.76f, stone);
            PrimitiveBuilder.Disc(f, "FountainWater", new Vector3(0f, 0.72f, 0f),
                1.58f, 0.08f, MaterialLibrary.GetSurface(
                    PrimitiveBuilder.Hex(0x3E7AB8), 0.9f, 0f, 0.25f));
            PrimitiveBuilder.Cylinder(f, "FountainStem", new Vector3(0f, 1.25f, 0f),
                0.20f, 1.15f, stone, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(f, "FountainBowl", new Vector3(0f, 1.88f, 0f),
                0.95f, 0.22f, stone, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(f, "FountainStemTop", new Vector3(0f, 2.30f, 0f),
                0.13f, 0.70f, stone, Vector3.zero, false);
            PrimitiveBuilder.Sphere(f, "FountainOrb", new Vector3(0f, 2.82f, 0f), 0.42f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f),
                Vector3.zero, false);
            Material jet = MaterialLibrary.GetTransparent(
                new Color(0.65f, 0.88f, 1f, 0.55f), 0.7f);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Vector3[] arc = new Vector3[5];
                for (int j = 0; j < 5; j++)
                {
                    float u = j / 4f;
                    arc[j] = new Vector3(Mathf.Cos(a) * (0.25f + u * 1.25f),
                        2.62f + Mathf.Sin(u * Mathf.PI) * 0.55f - u * 1.75f,
                        Mathf.Sin(a) * (0.25f + u * 1.25f));
                }
                PrimitiveBuilder.Tube(f, "FountainJet", arc, 0.045f, jet, 6, false);
            }
        }

        /// <summary>Obélisque générique sur socle, pointe dorée.</summary>
        private static void Obelisk(Transform parent, Vector3 pos)
        {
            Transform o = PrimitiveBuilder.Group(parent, "Obelisk", pos);
            Material stone = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xEAD6AC), 0.46f, 0f, 0.30f);
            PrimitiveBuilder.Box(o, "ObeliskBase", new Vector3(0f, 0.45f, 0f),
                new Vector3(1.5f, 0.9f, 1.5f), stone);
            PrimitiveBuilder.Box(o, "ObeliskShaft", new Vector3(0f, 3.15f, 0f),
                new Vector3(0.72f, 4.5f, 0.72f), stone);
            PrimitiveBuilder.Pyramid(o, "ObeliskTip", new Vector3(0f, 5.75f, 0f),
                new Vector3(0.78f, 0.75f, 0.78f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.8f),
                Vector3.zero, false);
            for (int s = -1; s <= 1; s += 2)
                ParisLamp(o, new Vector3(s * 1.35f, 0f, -0.9f));
        }

        // =====================================================================
        // NEW YORK VIP — gratte-ciel, avenues, taxis jaunes génériques,
        // pont suspendu, enseignes génériques, lumière jour bleutée.
        // =====================================================================
        private static void BuildNewYorkProps(Transform t, int variant, System.Random rng)
        {
            // Trottoirs béton clair + bande de stationnement asphalte
            // bleuté (reflets jour), bord interne |x| = 3,95.
            NySidewalks(t);
            // Profondeur : skyline lointaine bleu pâle derrière le canyon.
            NyFarSkyline(t, variant);
            // Canyon d'avenue : gratte-ciel des deux côtés, hauteurs variées.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -7.5f + i * 7.5f + (side > 0 ? 1.2f : -0.6f);
                    float height = 8.5f + (float)rng.NextDouble() * 6.5f;
                    NySkyscraper(t, new Vector3(side * 9.2f, 0f, z), side, height, rng);
                }
                // Feux de circulation + lampadaires d'avenue.
                TrafficLight(t, new Vector3(side * 4.6f, 0f, -4f), side);
                NyStreetLamp(t, new Vector3(side * 4.55f, 0f, 4.5f), side);
            }
            // Ciel bleuté : soleil haut + nuages blancs volumétriques.
            Transform far = PrimitiveBuilder.Group(t, "Far_NySky", Vector3.zero);
            PrimitiveBuilder.Sphere(far, "DaySun", new Vector3(10f, 13f, 16f), 3.6f,
                MaterialLibrary.Get(DesignSystem.Hex(0xFFF6E0), 1.35f), Vector3.zero, false);
            PrimitiveBuilder.Sphere(far, "DaySunHalo", new Vector3(10f, 13f, 16.4f), 6.2f,
                MaterialLibrary.GetTransparent(
                    new Color(0.82f, 0.92f, 1f, 0.16f), 0.8f),
                Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                Transform cloud = PrimitiveBuilder.Group(far, "Anim_DayCloud",
                    new Vector3(-9f + i * 9f, 12f + (i % 2) * 1.8f, 14f + i * 2f));
                Material cloudMat = MaterialLibrary.GetTransparent(
                    new Color(1f, 1f, 1f, 0.72f), 0.30f);
                SmallSphere(cloud, "CloudPuff", Vector3.zero,
                    new Vector3(5.2f, 1.7f, 2.1f), cloudMat, Vector3.zero, false);
                SmallSphere(cloud, "CloudPuffTop", new Vector3(1.1f, 0.72f, 0f),
                    new Vector3(3.2f, 1.45f, 1.9f), cloudMat, Vector3.zero, false);
                SmallSphere(cloud, "CloudPuffSide", new Vector3(-1.9f, 0.38f, 0.2f),
                    new Vector3(2.7f, 1.15f, 1.7f), cloudMat, Vector3.zero, false);
                SmallSphere(cloud, "CloudShade", new Vector3(0.4f, -0.55f, 0.1f),
                    new Vector3(4.2f, 0.85f, 1.8f),
                    MaterialLibrary.GetTransparent(
                        new Color(0.78f, 0.86f, 0.98f, 0.55f), 0.22f),
                    Vector3.zero, false);
                RegisterAnim(cloud, EnvironmentAnimMode.BobY, i * 2.2f, 0.30f, 0.26f);
            }

            switch (variant)
            {
                case 0: // Signature : pont suspendu au-dessus de la piste + taxis
                    SuspensionBridge(t, 5.5f);
                    YellowTaxi(t, new Vector3(-6.05f, 0f, -3.5f), 0f);
                    YellowTaxi(t, new Vector3(6.05f, 0f, 0.5f), 180f);
                    NySign(t, new Vector3(6.2f, 0f, -6.5f), 1, "HOTEL",
                        DesignSystem.Hex(0xFF5A5A));
                    break;
                case 1: // Avenue : taxis, bouche de métro générique, vapeur
                    YellowTaxi(t, new Vector3(-6.05f, 0f, 2f), 0f);
                    YellowTaxi(t, new Vector3(6.05f, 0f, -5f), 180f);
                    YellowTaxi(t, new Vector3(-6.05f, 0f, -7f), 0f);
                    SubwayEntrance(t, new Vector3(6.0f, 0f, 3.5f), 1);
                    SteamVent(t, new Vector3(-4.9f, 0f, -1f));
                    NySign(t, new Vector3(-6.2f, 0f, 6f), -1, "CAFE",
                        DesignSystem.Hex(0x2E9E8A));
                    break;
                case 2: // Carrefour lumineux : enseignes géantes génériques
                    GiantBillboard(t, new Vector3(-8.8f, 0f, 1f), -1, "ELARUSH",
                        DesignSystem.Hex(0xFFC61A));
                    GiantBillboard(t, new Vector3(8.8f, 0f, -3f), 1, "VIP ★",
                        DesignSystem.Hex(0x43C8FF));
                    YellowTaxi(t, new Vector3(-6.05f, 0f, -6f), 0f);
                    YellowTaxi(t, new Vector3(6.05f, 0f, 4f), 180f);
                    Crosswalk(t, -1.5f);
                    break;
                default: // Toits : réservoirs d'eau, brownstones, voie surélevée
                    WaterTower(t, new Vector3(-9.2f, 9.6f, -2f));
                    WaterTower(t, new Vector3(9.2f, 11.2f, 4f));
                    for (int i = 0; i < 2; i++)
                        Brownstone(t, new Vector3(-7.4f, 0f, -6f + i * 6.5f), -1, rng);
                    ElevatedRail(t, 1);
                    YellowTaxi(t, new Vector3(-6.05f, 0f, 5f), 0f);
                    FireHydrant(t, new Vector3(4.85f, 0f, -6f));
                    break;
            }
        }

        /// <summary>Trottoirs NY : dalles béton clair, joints, bordure
        /// jaune, bande de stationnement asphalte bleuté réfléchissant
        /// et tirets blancs. Bord interne |x| = 3,95, hors voies.</summary>
        private static void NySidewalks(Transform t)
        {
            Material slab = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xB9C2CC), 0.44f);
            Material slabAlt = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xA9B4C0), 0.42f);
            Material asphalt = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x556270), 0.72f, 0.05f, 0.30f);
            Material joint = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x7E8A96), 0.4f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    float z = -8.75f + i * 2.5f;
                    PrimitiveBuilder.Box(t, "NySidewalkSlab",
                        new Vector3(side * 4.62f, 0.025f, z),
                        new Vector3(1.35f, 0.05f, 2.38f),
                        i % 2 == 0 ? slab : slabAlt, Vector3.zero, false);
                    PrimitiveBuilder.Box(t, "NySidewalkJoint",
                        new Vector3(side * 4.62f, 0.055f, z + 1.22f),
                        new Vector3(1.35f, 0.02f, 0.07f), joint,
                        Vector3.zero, false);
                }
                PrimitiveBuilder.Box(t, "NyParkingLane",
                    new Vector3(side * 6.15f, 0.015f, 0f),
                    new Vector3(1.70f, 0.03f, SegmentLength), asphalt,
                    Vector3.zero, false);
                PrimitiveBuilder.Box(t, "NyCurbYellow",
                    new Vector3(side * 5.32f, 0.05f, 0f),
                    new Vector3(0.13f, 0.06f, SegmentLength),
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFC61A), 0.45f),
                    Vector3.zero, false);
                for (int i = 0; i < 5; i++)
                {
                    PrimitiveBuilder.Box(t, "NyParkingDash",
                        new Vector3(side * 6.92f, 0.045f, -8f + i * 4f),
                        new Vector3(0.10f, 0.025f, 1.7f),
                        MaterialLibrary.Get(DesignSystem.SoftWhite, 0.35f),
                        Vector3.zero, false);
                }
            }
        }

        /// <summary>Skyline NY lointaine (Far_, sans ombre) : tours
        /// bleu pâle, couronnes/flèches génériques, fenêtres jour —
        /// profondeur derrière le canyon proche.</summary>
        private static void NyFarSkyline(Transform t, int variant)
        {
            Transform far = PrimitiveBuilder.Group(t, "Far_NySkyline",
                Vector3.zero);
            Material[] bodies =
            {
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x9FB4C8), 0.5f, 0.1f, 0.30f),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xB4C2D2), 0.5f, 0.1f, 0.30f),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xC2B4A2), 0.48f, 0f, 0.30f),
            };
            Material window = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xD8EEFA), 0.9f, 0.1f, 0.30f);
            Material crown = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x6E9EB8), 0.65f, 0.3f, 0.30f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -8f + i * 8f + (side > 0 ? -1.5f : 1.5f);
                    float height = 13f + ((i + variant + (side > 0 ? 1 : 0)) % 3) * 3.2f;
                    Transform b = PrimitiveBuilder.Group(far, "FarTower",
                        new Vector3(side * 15.4f, 0f, z),
                        new Vector3(0f, side * 90f, 0f));
                    PrimitiveBuilder.Box(b, "FarTowerBody",
                        new Vector3(0f, height * 0.5f, 0f),
                        new Vector3(5.6f, height, 4.2f),
                        bodies[(i + (side > 0 ? 1 : 0)) % bodies.Length],
                        Vector3.zero, false);
                    PrimitiveBuilder.Box(b, "FarTowerSetback",
                        new Vector3(0f, height + 0.9f, 0f),
                        new Vector3(4.0f, 1.8f, 3.2f), crown,
                        Vector3.zero, false);
                    if ((i + variant) % 2 == 0)
                    {
                        PrimitiveBuilder.Cone(b, "FarTowerSpire",
                            new Vector3(0f, height + 3.1f, 0f), 0.85f, 2.8f,
                            crown, Vector3.zero, false);
                        SmallSphere(b, "FarTowerBeacon",
                            new Vector3(0f, height + 4.65f, 0f), 0.30f,
                            MaterialLibrary.GetPulsing(
                                DesignSystem.CoralRed, i * 0.3f, 1.8f),
                            Vector3.zero, false);
                    }
                    for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 4; col++)
                    {
                        if ((row * 4 + col + i * 2) % 3 == 0) continue;
                        float y = 1.8f + row * (height - 3f) / 6f;
                        PrimitiveBuilder.Box(b, "FarTowerWindow",
                            new Vector3(-1.95f + col * 1.3f, y, -2.14f),
                            new Vector3(0.72f, 0.95f, 0.06f), window,
                            Vector3.zero, false);
                    }
                }
            }
        }

        /// <summary>Gratte-ciel : corps à retraits (setbacks), grille de
        /// fenêtres jour (verre bleuté + reflets), couronne + antenne.</summary>
        private static void NySkyscraper(Transform parent, Vector3 pos, int side,
            float height, System.Random rng)
        {
            Transform b = PrimitiveBuilder.Group(parent, "NySkyscraper", pos,
                new Vector3(0f, side * 90f, 0f));
            // Canyon jour éclairci : corps clairs sans texture pierre
            // assombrissante + rebond bleuté (émission 0,30, palier
            // merger 0,5) — la façade à l'ombre reste lisible.
            int[] bodies = { 0xA8B4C4, 0x93A6BC, 0xC4AC8E, 0x9FB2C6, 0xB8A28E };
            Material body = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(bodies[rng.Next(bodies.Length)]),
                0.52f, 0.08f, 0.30f);
            Material trim = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xEDE6D6), 0.5f, 0f, 0.30f);
            Material glass = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xAEE0F6), 0.94f, 0.15f, 0.30f);
            Material glassDark = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x6E9EC4), 0.90f, 0.15f, 0.30f);
            Material glassWarm = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xFFE0B0), 0.85f, 0.05f, 0.45f);
            // Socle commercial + vitrines.
            PrimitiveBuilder.Box(b, "TowerBase", new Vector3(0f, 1.05f, 0f),
                new Vector3(5.6f, 2.1f, 4.4f),
                MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x7E8A98), 0.5f, 0.05f, 0.30f));
            for (int i = 0; i < 4; i++)
                PrimitiveBuilder.Box(b, "Storefront",
                    new Vector3(-2.05f + i * 1.37f, 0.95f, -2.22f),
                    new Vector3(1.12f, 1.55f, 0.06f), glass, Vector3.zero, false);
            for (int i = 0; i < 5; i++)
                PrimitiveBuilder.Box(b, "StorefrontMullion",
                    new Vector3(-2.72f + i * 1.37f, 0.95f, -2.26f),
                    new Vector3(0.09f, 1.62f, 0.05f), trim,
                    Vector3.zero, false);
            PrimitiveBuilder.Box(b, "StoreSignBand", new Vector3(0f, 1.86f, -2.24f),
                new Vector3(5.6f, 0.30f, 0.06f),
                MaterialLibrary.Get(DesignSystem.Hex(
                    rng.Next(2) == 0 ? 0x43C8FF : 0xFFC61A), 0.55f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(b, "Awning", new Vector3(0f, 1.95f, -2.45f),
                new Vector3(5.7f, 0.10f, 0.65f),
                PrimitiveBuilder.MatHex(rng.Next(2) == 0 ? 0x2E8A72 : 0xB84A4A, 0.30f),
                new Vector3(14f, 0f, 0f), false);
            // Fût à retraits : 3 volumes décroissants.
            float y = 2.1f;
            float[] widths = { 4.9f, 4.1f, 3.2f };
            float[] depths = { 3.9f, 3.3f, 2.6f };
            for (int tier = 0; tier < 3; tier++)
            {
                float tierHeight = (height - 2.1f) * (tier == 0 ? 0.46f
                    : tier == 1 ? 0.32f : 0.22f);
                PrimitiveBuilder.Box(b, "TowerTier",
                    new Vector3(0f, y + tierHeight * 0.5f, 0f),
                    new Vector3(widths[tier], tierHeight, depths[tier]), body);
                // Pilastres d'angle clairs : arêtes lisibles en canyon.
                for (int corner = -1; corner <= 1; corner += 2)
                    PrimitiveBuilder.Box(b, "TowerPilaster",
                        new Vector3(corner * (widths[tier] * 0.5f - 0.09f),
                            y + tierHeight * 0.5f, -depths[tier] * 0.5f - 0.03f),
                        new Vector3(0.20f, tierHeight, 0.10f), trim,
                        Vector3.zero, false);
                // Reflet ciel diagonal sur le verre du niveau.
                PrimitiveBuilder.Box(b, "TowerGlassReflection",
                    new Vector3(-widths[tier] * 0.14f,
                        y + tierHeight * 0.55f, -depths[tier] * 0.5f - 0.075f),
                    new Vector3(widths[tier] * 0.72f, 0.34f, 0.02f),
                    MaterialLibrary.GetTransparent(
                        new Color(1f, 1f, 1f, 0.20f), 0.7f),
                    new Vector3(0f, 0f, 16f), false);
                // Bandes de fenêtres sur la face piste.
                int rows = Mathf.Max(2, Mathf.RoundToInt(tierHeight / 1.15f));
                int cols = Mathf.Max(3, Mathf.RoundToInt(widths[tier] / 0.95f));
                for (int r = 0; r < rows; r++)
                {
                    float wy = y + 0.65f + r * 1.12f;
                    if (wy > y + tierHeight - 0.4f) break;
                    PrimitiveBuilder.Box(b, "TowerSpandrel",
                        new Vector3(0f, wy - 0.52f, -depths[tier] * 0.5f - 0.025f),
                        new Vector3(widths[tier] - 0.25f, 0.13f, 0.05f), trim,
                        Vector3.zero, false);
                    for (int c = 0; c < cols; c++)
                    {
                        float wx = (c - (cols - 1) * 0.5f) * 0.95f;
                        PrimitiveBuilder.Box(b, "TowerWindow",
                            new Vector3(wx, wy, -depths[tier] * 0.5f - 0.035f),
                            new Vector3(0.58f, 0.78f, 0.05f),
                            rng.NextDouble() < 0.62 ? glass : rng.NextDouble() < 0.35 ? glassWarm : glassDark,
                            Vector3.zero, false);
                    }
                }
                // Corniche de retrait.
                PrimitiveBuilder.Box(b, "SetbackCornice",
                    new Vector3(0f, y + tierHeight + 0.09f, 0f),
                    new Vector3(widths[tier] + 0.35f, 0.18f, depths[tier] + 0.35f),
                    trim,
                    Vector3.zero, false);
                y += tierHeight;
            }
            // Couronne : lanterne + flèche ou antenne + balise rouge.
            if (rng.Next(2) == 0)
            {
                PrimitiveBuilder.Cylinder(b, "CrownLantern", new Vector3(0f, y + 0.55f, 0f),
                    0.85f, 1.1f, glass, Vector3.zero, false);
                PrimitiveBuilder.Cone(b, "CrownSpire", new Vector3(0f, y + 1.85f, 0f),
                    0.75f, 1.6f, MaterialLibrary.GetSurface(
                        PrimitiveBuilder.Hex(0x5E9EB2), 0.65f, 0.3f, 0.30f),
                    Vector3.zero, false);
            }
            else
            {
                PrimitiveBuilder.Box(b, "RoofBox", new Vector3(0.6f, y + 0.4f, 0.3f),
                    new Vector3(1.5f, 0.8f, 1.3f),
                    MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x93A6BC), 0.5f, 0.05f, 0.30f),
                    Vector3.zero, false);
                PrimitiveBuilder.Cylinder(b, "Antenna", new Vector3(-0.7f, y + 1.3f, -0.4f),
                    0.045f, 2.6f, PrimitiveBuilder.MatHex(0x3A3A42), Vector3.zero, false);
                PrimitiveBuilder.Sphere(b, "AntennaBeacon",
                    new Vector3(-0.7f, y + 2.68f, -0.4f), 0.17f,
                    MaterialLibrary.GetPulsing(DesignSystem.CoralRed, pos.z * 0.2f, 2.0f),
                    Vector3.zero, false);
            }
        }

        /// <summary>Taxi jaune générique (aucune marque) : carrosserie
        /// arrondie, vitres, damier latéral, enseigne TAXI de toit,
        /// phares, roues à enjoliveurs. Stationné hors piste.</summary>
        private static void YellowTaxi(Transform parent, Vector3 pos, float yaw)
        {
            Transform taxi = PrimitiveBuilder.Group(parent, "YellowTaxi", pos,
                new Vector3(0f, yaw, 0f));
            Material yellow = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xFFD02E), 0.74f, 0.05f, 0.30f);
            Material glass = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x4E7AA6), 0.94f, 0.1f, 0.30f);
            Material black = PrimitiveBuilder.MatHex(0x1E1E24);
            // Carrosserie basse + capot/coffre + habitacle vitré.
            PrimitiveBuilder.RoundedBox(taxi, "TaxiBody", new Vector3(0f, 0.52f, 0f),
                new Vector3(1.72f, 0.62f, 3.9f), 0.16f, yellow);
            PrimitiveBuilder.RoundedBox(taxi, "TaxiCabin", new Vector3(0f, 1.08f, 0.12f),
                new Vector3(1.52f, 0.62f, 2.05f), 0.14f, glass);
            PrimitiveBuilder.RoundedBox(taxi, "TaxiRoof", new Vector3(0f, 1.43f, 0.12f),
                new Vector3(1.56f, 0.13f, 2.0f), 0.05f, yellow, Vector3.zero, false);
            // Montants + damier latéral (signature taxi générique).
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(taxi, "TaxiPillarB",
                    new Vector3(side * 0.78f, 1.08f, 0.12f),
                    new Vector3(0.06f, 0.60f, 0.14f), yellow, Vector3.zero, false);
                for (int i = 0; i < 8; i++)
                {
                    PrimitiveBuilder.Box(taxi, "TaxiChecker",
                        new Vector3(side * 0.875f, 0.52f, -1.55f + i * 0.44f),
                        new Vector3(0.03f, 0.20f, 0.42f),
                        i % 2 == 0 ? black : PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                        Vector3.zero, false);
                }
                PrimitiveBuilder.Box(taxi, "TaxiDoorLine",
                    new Vector3(side * 0.87f, 0.62f, 0.12f),
                    new Vector3(0.025f, 0.52f, 0.05f), black, Vector3.zero, false);
                PrimitiveBuilder.Sphere(taxi, "TaxiMirror",
                    new Vector3(side * 0.95f, 1.02f, -0.78f),
                    new Vector3(0.16f, 0.20f, 0.10f), black, Vector3.zero, false);
            }
            // Enseigne de toit TAXI (mot générique) + halo.
            PrimitiveBuilder.RoundedBox(taxi, "TaxiSign", new Vector3(0f, 1.66f, 0.12f),
                new Vector3(0.78f, 0.34f, 0.30f), 0.06f,
                MaterialLibrary.Get(DesignSystem.Hex(0xFFF3C4), 1.15f),
                Vector3.zero, false);
            PrimitiveBuilder.Label(taxi, "TaxiSignText", new Vector3(0f, 1.66f, -0.045f),
                "TAXI", DesignSystem.Hex(0x2B2B33), 0.24f);
            // Face arrière lisible aussi (taxi vu de dos = sens de
            // circulation opposé, plus de « IXAT » inversé en capture).
            PrimitiveBuilder.Label(taxi, "TaxiSignTextBack",
                new Vector3(0f, 1.66f, 0.285f), "TAXI",
                DesignSystem.Hex(0x2B2B33), 0.24f, new Vector3(0f, 180f, 0f));
            // Phares, calandre, pare-chocs, plaque générique.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Sphere(taxi, "TaxiHeadlight",
                    new Vector3(side * 0.58f, 0.62f, -1.96f),
                    new Vector3(0.34f, 0.24f, 0.10f),
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFF6D8), 1.5f),
                    Vector3.zero, false);
                PrimitiveBuilder.Box(taxi, "TaxiTailLight",
                    new Vector3(side * 0.58f, 0.66f, 1.96f),
                    new Vector3(0.36f, 0.16f, 0.06f),
                    MaterialLibrary.Get(DesignSystem.CoralRed, 1.1f),
                    Vector3.zero, false);
            }
            PrimitiveBuilder.Box(taxi, "TaxiGrille", new Vector3(0f, 0.50f, -1.97f),
                new Vector3(0.72f, 0.26f, 0.06f), black, Vector3.zero, false);
            PrimitiveBuilder.Box(taxi, "TaxiBumperFront", new Vector3(0f, 0.30f, -1.98f),
                new Vector3(1.78f, 0.20f, 0.14f), black, Vector3.zero, false);
            PrimitiveBuilder.Box(taxi, "TaxiBumperBack", new Vector3(0f, 0.30f, 1.98f),
                new Vector3(1.78f, 0.20f, 0.14f), black, Vector3.zero, false);
            // Roues + enjoliveurs.
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                PrimitiveBuilder.Cylinder(taxi, "TaxiWheel",
                    new Vector3(sx * 0.80f, 0.34f, sz * 1.28f), 0.34f, 0.24f, black,
                    new Vector3(0f, 0f, 90f), false);
                PrimitiveBuilder.Cylinder(taxi, "TaxiHubcap",
                    new Vector3(sx * 0.93f, 0.34f, sz * 1.28f), 0.17f, 0.05f,
                    MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xC9D2DE), 0.4f),
                    new Vector3(0f, 0f, 90f), false);
            }
        }

        /// <summary>Pont suspendu au-dessus de la piste : 2 pylônes hors
        /// voies, câbles principaux en chaînette, suspentes, tablier
        /// haut (5,4) — on court dessous, aucun obstacle dans les voies.</summary>
        private static void SuspensionBridge(Transform t, float z)
        {
            Transform bridge = PrimitiveBuilder.Group(t, "SuspensionBridge",
                new Vector3(0f, 0f, z));
            Material steel = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x6E9EC2), 0.60f, 0.35f, 0.30f);
            Material steelDark = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x4E7A96), 0.55f, 0.35f, 0.30f);
            Material cable = PrimitiveBuilder.MatHex(0x46586A, 0.30f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Pylône : 2 jambes + entretoises + chapeau.
                for (int leg = -1; leg <= 1; leg += 2)
                {
                    PrimitiveBuilder.Box(bridge, "BridgeTowerLeg",
                        new Vector3(side * 5.6f, 4.4f, leg * 0.85f),
                        new Vector3(0.62f, 8.8f, 0.62f), steel);
                }
                for (int i = 0; i < 3; i++)
                {
                    PrimitiveBuilder.Box(bridge, "BridgeTowerBrace",
                        new Vector3(side * 5.6f, 2.2f + i * 2.6f, 0f),
                        new Vector3(0.5f, 0.55f, 2.3f), steelDark, Vector3.zero, false);
                }
                PrimitiveBuilder.Box(bridge, "BridgeTowerCap",
                    new Vector3(side * 5.6f, 9.0f, 0f),
                    new Vector3(0.95f, 0.45f, 2.5f), steelDark, Vector3.zero, false);
                PrimitiveBuilder.Sphere(bridge, "BridgeBeacon",
                    new Vector3(side * 5.6f, 9.45f, 0f), 0.24f,
                    MaterialLibrary.GetPulsing(DesignSystem.CoralRed, side, 2.0f),
                    Vector3.zero, false);
                // Câble principal en chaînette (tube) entre pylônes.
                Vector3[] mainCable = new Vector3[13];
                for (int i = 0; i < 13; i++)
                {
                    float u = i / 12f;
                    float x = Mathf.Lerp(-5.6f, 5.6f, u);
                    float sag = Mathf.Sin(u * Mathf.PI);
                    mainCable[i] = new Vector3(x, 8.85f - sag * 2.55f, side * 0.85f);
                }
                PrimitiveBuilder.Tube(bridge, "MainCable", mainCable, 0.09f, cable, 8, false);
                // Suspentes verticales câble -> tablier.
                for (int i = 1; i < 12; i++)
                {
                    float u = i / 12f;
                    float x = Mathf.Lerp(-5.6f, 5.6f, u);
                    float topY = 8.85f - Mathf.Sin(u * Mathf.PI) * 2.55f;
                    PrimitiveBuilder.Cylinder(bridge, "Hanger",
                        new Vector3(x, (topY + 5.55f) * 0.5f, side * 0.85f),
                        0.035f, topY - 5.55f, cable, Vector3.zero, false);
                }
            }
            // Tablier haut + garde-corps + lampadaires du pont + fanions.
            PrimitiveBuilder.Box(bridge, "BridgeDeck", new Vector3(0f, 5.45f, 0f),
                new Vector3(13.5f, 0.38f, 2.5f), steelDark);
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(bridge, "BridgeRail",
                    new Vector3(0f, 6.05f, s * 1.18f),
                    new Vector3(13.5f, 0.10f, 0.10f), steel, Vector3.zero, false);
                for (int i = 0; i < 7; i++)
                {
                    PrimitiveBuilder.Cylinder(bridge, "BridgeRailPost",
                        new Vector3(-5.4f + i * 1.8f, 5.85f, s * 1.18f),
                        0.04f, 0.55f, steel, Vector3.zero, false);
                }
            }
            for (int i = 0; i < 3; i++)
                NyStreetLamp(bridge, new Vector3(-3.6f + i * 3.6f, 5.64f, 0.95f), 1);
            // Liseré lumineux du tablier (lecture du pont de loin).
            for (int s = -1; s <= 1; s += 2)
                PrimitiveBuilder.Box(bridge, "BridgeDeckGlow",
                    new Vector3(0f, 5.30f, s * 1.28f),
                    new Vector3(13.5f, 0.09f, 0.09f),
                    MaterialLibrary.Get(DesignSystem.Hex(0xBFE6FA), 0.85f),
                    Vector3.zero, false);
            Transform flags = PrimitiveBuilder.Group(bridge, "Anim_BridgeFlags",
                new Vector3(0f, 6.35f, -1.18f));
            int[] flagColors = { 0xFFC61A, 0x43C8FF, 0xFF5A5A, 0x37D995, 0xFF8FD8 };
            for (int i = 0; i < 9; i++)
            {
                PrimitiveBuilder.Cone(flags, "BridgeFlag",
                    new Vector3(-4.8f + i * 1.2f, -0.22f, 0f), 0.30f, 0.55f,
                    PrimitiveBuilder.MatHex(flagColors[i % flagColors.Length]),
                    new Vector3(0f, 0f, 180f), false);
            }
            RegisterAnim(flags, EnvironmentAnimMode.SwayZ, 0.4f, 0.8f, 1.1f);
        }

        /// <summary>Enseigne verticale générique (HOTEL/CAFE...) : caisson
        /// volumétrique émissif + lettres, support mural.</summary>
        private static void NySign(Transform parent, Vector3 pos, int side,
            string text, Color color)
        {
            Transform sign = PrimitiveBuilder.Group(parent, "NySign", pos,
                new Vector3(0f, side * 90f, 0f));
            PrimitiveBuilder.Box(sign, "SignBracket", new Vector3(0f, 3.9f, 0.55f),
                new Vector3(0.12f, 0.12f, 1.3f), PrimitiveBuilder.MatHex(0x2B2B33),
                Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(sign, "SignBox", new Vector3(0f, 2.9f, -0.15f),
                new Vector3(0.95f, 2.5f, 0.28f), 0.08f,
                MaterialLibrary.Get(color, 0.85f));
            // Lettres verticales génériques.
            for (int i = 0; i < text.Length; i++)
            {
                PrimitiveBuilder.Label(sign, "SignLetter",
                    new Vector3(0f, 3.85f - i * 0.52f, -0.32f),
                    text[i].ToString(), DesignSystem.SoftWhite, 0.42f);
            }
            PrimitiveBuilder.Sphere(sign, "SignGlow", new Vector3(0f, 2.9f, -0.45f),
                new Vector3(1.5f, 3.0f, 0.6f),
                MaterialLibrary.GetTransparent(
                    new Color(color.r, color.g, color.b, 0.14f), 0.8f),
                Vector3.zero, false);
        }

        /// <summary>Panneau géant de carrefour lumineux : structure 3D,
        /// écran émissif incliné, texte générique, projecteurs.</summary>
        private static void GiantBillboard(Transform parent, Vector3 pos, int side,
            string text, Color color)
        {
            Transform board = PrimitiveBuilder.Group(parent, "GiantBillboard", pos,
                new Vector3(0f, side * 90f, 0f));
            Material frame = PrimitiveBuilder.MatHex(0x2B3442);
            for (int leg = -1; leg <= 1; leg += 2)
                PrimitiveBuilder.Box(board, "BillboardLeg",
                    new Vector3(leg * 1.7f, 2.6f, 0.55f),
                    new Vector3(0.32f, 5.2f, 0.32f), frame, Vector3.zero, false);
            PrimitiveBuilder.Box(board, "BillboardFrame", new Vector3(0f, 6.3f, 0f),
                new Vector3(5.4f, 3.1f, 0.35f), frame);
            PrimitiveBuilder.Box(board, "BillboardScreen", new Vector3(0f, 6.3f, -0.22f),
                new Vector3(5.05f, 2.75f, 0.10f),
                MaterialLibrary.Get(color, 1.05f), Vector3.zero, false);
            PrimitiveBuilder.Label(board, "BillboardText", new Vector3(0f, 6.55f, -0.32f),
                text, DesignSystem.MidnightNavy, 0.95f);
            PrimitiveBuilder.Label(board, "BillboardSub", new Vector3(0f, 5.55f, -0.32f),
                "NEW YORK", DesignSystem.MidnightNavy, 0.45f);
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Sphere(board, "BillboardSpot",
                    new Vector3(-1.8f + i * 1.8f, 4.55f, -0.55f), 0.20f,
                    MaterialLibrary.Get(DesignSystem.Hex(0xFFF6D8), 1.8f),
                    Vector3.zero, false);
            }
        }

        /// <summary>Feu de circulation d'avenue : mât, potence, 3 feux.</summary>
        private static void TrafficLight(Transform parent, Vector3 pos, int side)
        {
            Transform light = PrimitiveBuilder.Group(parent, "TrafficLight", pos);
            Material pole = PrimitiveBuilder.MatHex(0x46565E, 0.30f);
            PrimitiveBuilder.Cylinder(light, "LightPole", new Vector3(0f, 1.9f, 0f),
                0.07f, 3.8f, pole, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(light, "LightArm",
                new Vector3(-side * 0.55f, 3.78f, 0f), 0.055f, 1.25f, pole,
                new Vector3(0f, 0f, 90f), false);
            PrimitiveBuilder.RoundedBox(light, "LightBox",
                new Vector3(-side * 1.05f, 3.25f, 0f),
                new Vector3(0.34f, 0.95f, 0.30f), 0.06f,
                PrimitiveBuilder.MatHex(0x2E3844, 0.30f), Vector3.zero, false);
            Color[] lamps = { DesignSystem.CoralRed, DesignSystem.PremiumGold,
                DesignSystem.SuccessGreen };
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Box(light, "LightVisor",
                    new Vector3(-side * 1.05f, 3.66f - i * 0.30f, -0.24f),
                    new Vector3(0.26f, 0.05f, 0.20f), pole,
                    new Vector3(18f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(light, "LightLamp",
                    new Vector3(-side * 1.05f, 3.55f - i * 0.30f, -0.18f), 0.20f,
                    MaterialLibrary.Get(lamps[i], i == 2 ? 1.65f : 0.45f),
                    Vector3.zero, false);
            }
        }

        /// <summary>Lampadaire d'avenue NY : mât courbe, tête LED bleutée.</summary>
        private static void NyStreetLamp(Transform parent, Vector3 pos, int side)
        {
            Transform lamp = PrimitiveBuilder.Group(parent, "NyStreetLamp", pos);
            Material pole = PrimitiveBuilder.MatHex(0x5A6E82, 0.30f);
            PrimitiveBuilder.Cylinder(lamp, "LampPole", new Vector3(0f, 2.1f, 0f),
                0.07f, 4.2f, pole, Vector3.zero, false);
            Vector3[] arm = {
                new Vector3(0f, 4.15f, 0f),
                new Vector3(-side * 0.55f, 4.42f, 0f),
                new Vector3(-side * 1.05f, 4.45f, 0f),
            };
            PrimitiveBuilder.Tube(lamp, "LampArm", arm, 0.055f, pole, 8, false);
            PrimitiveBuilder.RoundedBox(lamp, "LampHead",
                new Vector3(-side * 1.18f, 4.42f, 0f),
                new Vector3(0.62f, 0.13f, 0.26f), 0.05f,
                MaterialLibrary.Get(DesignSystem.Hex(0xDFF2FF), 1.25f),
                Vector3.zero, false);
            SmallSphere(lamp, "LampHeadHalo",
                new Vector3(-side * 1.18f, 4.42f, 0f), 0.95f,
                MaterialLibrary.GetTransparent(
                    new Color(0.82f, 0.92f, 1f, 0.14f), 0.8f),
                Vector3.zero, false);
            PrimitiveBuilder.Disc(lamp, "LampGroundPool",
                new Vector3(-side * 1.05f, 0.07f, 0f), 0.95f, 0.03f,
                MaterialLibrary.GetTransparent(
                    new Color(0.82f, 0.92f, 1f, 0.18f), 0.65f));
        }

        /// <summary>Bouche de métro générique : escalier descendant, garde-
        /// corps, globe vert lumineux, panneau SUBWAY (mot générique).</summary>
        private static void SubwayEntrance(Transform parent, Vector3 pos, int side)
        {
            Transform sub = PrimitiveBuilder.Group(parent, "SubwayEntrance", pos,
                new Vector3(0f, side * 90f, 0f));
            Material iron = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x2E7A62), 0.55f, 0.25f, 0.30f);
            // Trémie + marches descendantes.
            PrimitiveBuilder.Box(sub, "SubwayPit", new Vector3(0f, -0.30f, 0f),
                new Vector3(1.7f, 0.62f, 3.4f), PrimitiveBuilder.MatHex(0x14181F),
                Vector3.zero, false);
            for (int i = 0; i < 5; i++)
            {
                PrimitiveBuilder.Box(sub, "SubwayStep",
                    new Vector3(0f, -0.06f - i * 0.13f, -1.35f + i * 0.42f),
                    new Vector3(1.5f, 0.09f, 0.42f),
                    MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xA8B4C4), 0.5f, 0.05f, 0.30f),
                    Vector3.zero, false);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Box(sub, "SubwayRail",
                    new Vector3(s * 0.92f, 0.62f, 0f),
                    new Vector3(0.07f, 0.07f, 3.5f), iron, Vector3.zero, false);
                for (int i = 0; i < 5; i++)
                    PrimitiveBuilder.Cylinder(sub, "SubwayRailPost",
                        new Vector3(s * 0.92f, 0.31f, -1.6f + i * 0.8f),
                        0.035f, 0.62f, iron, Vector3.zero, false);
            }
            // Globe vert + panneau générique.
            PrimitiveBuilder.Cylinder(sub, "SubwayGlobePost",
                new Vector3(1.15f, 1.15f, -1.7f), 0.055f, 2.3f, iron,
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(sub, "SubwayGlobe",
                new Vector3(1.15f, 2.55f, -1.7f), 0.52f,
                MaterialLibrary.Get(DesignSystem.Hex(0x37D995), 1.7f),
                Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(sub, "SubwaySign",
                new Vector3(0f, 1.55f, 1.95f),
                new Vector3(1.9f, 0.52f, 0.14f), 0.06f,
                PrimitiveBuilder.MatHex(0x1E242E), Vector3.zero, false);
            PrimitiveBuilder.Label(sub, "SubwaySignText",
                new Vector3(0f, 1.55f, 1.86f), "SUBWAY",
                DesignSystem.SoftWhite, 0.36f, new Vector3(0f, 180f, 0f));
            for (int s = -1; s <= 1; s += 2)
                PrimitiveBuilder.Cylinder(sub, "SubwaySignPost",
                    new Vector3(s * 0.8f, 0.65f, 1.95f), 0.05f, 1.3f, iron,
                    Vector3.zero, false);
        }

        /// <summary>Évent de vapeur urbaine : cône orange générique +
        /// panache translucide pulsant.</summary>
        private static void SteamVent(Transform parent, Vector3 pos)
        {
            Transform vent = PrimitiveBuilder.Group(parent, "SteamVent", pos);
            PrimitiveBuilder.Disc(vent, "VentGrate", new Vector3(0f, 0.04f, 0f),
                0.55f, 0.07f, PrimitiveBuilder.MatHex(0x2B3442));
            PrimitiveBuilder.Cylinder(vent, "SteamPipe", new Vector3(0f, 0.55f, 0f),
                0.30f, 1.1f, PrimitiveBuilder.MatHex(0xE86A2A), Vector3.zero, false);
            PrimitiveBuilder.Cylinder(vent, "SteamPipeBand", new Vector3(0f, 0.85f, 0f),
                0.325f, 0.16f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            Transform plume = PrimitiveBuilder.Group(vent, "Anim_SteamPlume",
                new Vector3(0f, 1.15f, 0f));
            Material steam = MaterialLibrary.GetTransparent(
                new Color(1f, 1f, 1f, 0.34f), 0.25f);
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Sphere(plume, "SteamPuff",
                    new Vector3((i % 2 == 0 ? -0.14f : 0.16f), 0.35f + i * 0.52f, 0f),
                    new Vector3(0.62f + i * 0.30f, 0.52f + i * 0.20f, 0.62f + i * 0.30f),
                    steam, Vector3.zero, false);
            }
            RegisterAnim(plume, EnvironmentAnimMode.BobY, pos.z, 0.7f, 0.8f);
        }

        /// <summary>Passage piéton sur la piste (marquage au sol uniquement,
        /// aucune collision : les voies restent libres).</summary>
        private static void Crosswalk(Transform t, float z)
        {
            Material stripe = MaterialLibrary.Get(DesignSystem.SoftWhite, 0.35f);
            for (int i = 0; i < 7; i++)
            {
                PrimitiveBuilder.Box(t, "CrosswalkStripe",
                    new Vector3(-3.3f + i * 1.1f, 0.035f, z),
                    new Vector3(0.62f, 0.035f, 2.6f), stripe, Vector3.zero, false);
            }
        }

        /// <summary>Réservoir d'eau de toit NY : cuve bois cerclée, toit
        /// conique, pieds tréteaux. Posé sur un toit (y fourni).</summary>
        private static void WaterTower(Transform parent, Vector3 pos)
        {
            Transform tower = PrimitiveBuilder.Group(parent, "WaterTower", pos);
            Material wood = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xB08A5E), 0.45f, 0f, 0.30f);
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + Mathf.PI * 0.25f;
                PrimitiveBuilder.CapsuleBetween(tower, "TowerLeg",
                    new Vector3(Mathf.Cos(a) * 1.05f, 0f, Mathf.Sin(a) * 1.05f),
                    new Vector3(Mathf.Cos(a) * 0.78f, 1.5f, Mathf.Sin(a) * 0.78f),
                    0.14f, PrimitiveBuilder.MatHex(0x3A3A42), false);
            }
            PrimitiveBuilder.Cylinder(tower, "TowerTank", new Vector3(0f, 2.55f, 0f),
                1.12f, 2.1f, wood);
            for (int i = 0; i < 3; i++)
            {
                PrimitiveBuilder.Torus(tower, "TankBand",
                    new Vector3(0f, 1.85f + i * 0.72f, 0f), 1.13f, 0.045f,
                    PrimitiveBuilder.MatHex(0x2B2B33), new Vector3(90f, 0f, 0f), false);
            }
            PrimitiveBuilder.Cone(tower, "TowerRoof", new Vector3(0f, 4.05f, 0f),
                1.32f, 0.95f, MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x8A6A48), 0.45f, 0f, 0.30f),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(tower, "TowerFinial", new Vector3(0f, 4.62f, 0f),
                0.16f, PrimitiveBuilder.MatHex(0x2B2B33), Vector3.zero, false);
        }

        /// <summary>Brownstone : façade brun-rouge, perron (stoop), fenêtres
        /// à linteaux, corniche, escalier de secours métallique.</summary>
        private static void Brownstone(Transform parent, Vector3 pos, int side,
            System.Random rng)
        {
            Transform b = PrimitiveBuilder.Group(parent, "Brownstone", pos,
                new Vector3(0f, side * 90f, 0f));
            Material brick = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0x9E6250), 0.48f, 0f, 0.30f);
            Material trim = MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xE2CCA6), 0.46f, 0f, 0.30f);
            Material glass = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xAEE0F6), 0.92f, 0.1f, 0.30f);
            PrimitiveBuilder.Box(b, "BrownBody", new Vector3(0f, 3.1f, 0f),
                new Vector3(4.6f, 6.2f, 3.2f), brick);
            PrimitiveBuilder.Box(b, "BrownCornice", new Vector3(0f, 6.35f, -0.1f),
                new Vector3(4.85f, 0.32f, 3.5f), trim, Vector3.zero, false);
            for (int f = 0; f < 4; f++)
            {
                float y = 1.35f + f * 1.42f;
                for (int w = 0; w < 3; w++)
                {
                    float x = -1.45f + w * 1.45f;
                    PrimitiveBuilder.Box(b, "BrownWindow", new Vector3(x, y, -1.62f),
                        new Vector3(0.72f, 1.05f, 0.06f), glass, Vector3.zero, false);
                    PrimitiveBuilder.Box(b, "BrownLintel", new Vector3(x, y + 0.62f, -1.64f),
                        new Vector3(0.92f, 0.16f, 0.08f), trim, Vector3.zero, false);
                }
            }
            // Perron + porte + garde-corps.
            for (int i = 0; i < 4; i++)
            {
                PrimitiveBuilder.Box(b, "StoopStep",
                    new Vector3(-1.45f, 0.14f + i * 0.17f, -2.55f + i * 0.30f),
                    new Vector3(1.15f, 0.16f, 0.34f), trim, Vector3.zero, false);
            }
            PrimitiveBuilder.Box(b, "BrownDoor", new Vector3(-1.45f, 1.55f, -1.63f),
                new Vector3(0.85f, 1.85f, 0.08f),
                MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x3E2A1E)),
                Vector3.zero, false);
            // Escalier de secours : paliers + diagonales + garde-corps.
            Material iron = PrimitiveBuilder.MatHex(0x2B2B33);
            for (int f = 0; f < 3; f++)
            {
                float y = 2.15f + f * 1.42f;
                PrimitiveBuilder.Box(b, "FireEscapeDeck", new Vector3(0.75f, y, -2.05f),
                    new Vector3(2.9f, 0.08f, 0.85f), iron, Vector3.zero, false);
                PrimitiveBuilder.Box(b, "FireEscapeRail", new Vector3(0.75f, y + 0.52f, -2.45f),
                    new Vector3(2.9f, 0.06f, 0.06f), iron, Vector3.zero, false);
                for (int i = 0; i < 6; i++)
                    PrimitiveBuilder.Cylinder(b, "FireEscapeBar",
                        new Vector3(-0.55f + i * 0.52f, y + 0.27f, -2.45f),
                        0.028f, 0.52f, iron, Vector3.zero, false);
                if (f < 2)
                    PrimitiveBuilder.CapsuleBetween(b, "FireEscapeStair",
                        new Vector3(-0.45f, y + 0.05f, -2.05f),
                        new Vector3(1.95f, y + 1.47f, -2.05f), 0.09f, iron, false);
            }
        }

        /// <summary>Voie ferrée surélevée latérale : piliers acier, tablier,
        /// rame générique animée en tangage doux (hors piste).</summary>
        private static void ElevatedRail(Transform t, int side)
        {
            Transform rail = PrimitiveBuilder.Group(t, "ElevatedRail",
                new Vector3(side * 7.6f, 0f, 0f));
            Material steel = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x6E8296), 0.55f, 0.35f, 0.30f);
            for (int i = 0; i < 4; i++)
            {
                float z = -8.25f + i * 5.5f;
                for (int s = -1; s <= 1; s += 2)
                    PrimitiveBuilder.Box(rail, "RailPillar",
                        new Vector3(s * 1.05f, 2.5f, z),
                        new Vector3(0.34f, 5.0f, 0.34f), steel, Vector3.zero, false);
                PrimitiveBuilder.Box(rail, "RailCrossBeam", new Vector3(0f, 4.85f, z),
                    new Vector3(2.7f, 0.4f, 0.4f), steel, Vector3.zero, false);
            }
            PrimitiveBuilder.Box(rail, "RailDeck", new Vector3(0f, 5.25f, 0f),
                new Vector3(2.9f, 0.42f, SegmentLength), steel);
            for (int s = -1; s <= 1; s += 2)
                PrimitiveBuilder.Box(rail, "RailTrack", new Vector3(s * 0.72f, 5.52f, 0f),
                    new Vector3(0.12f, 0.12f, SegmentLength),
                    MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xC9D2DE), 0.5f),
                    Vector3.zero, false);
            // Rame générique argentée à bande bleue (aucune marque).
            Transform train = PrimitiveBuilder.Group(rail, "Anim_ElevatedTrain",
                new Vector3(0f, 5.58f, 1.5f));
            Material silver = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xDCE6F0), 0.78f, 0.45f, 0.30f);
            Material glass = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x4E7AA6), 0.94f, 0.1f, 0.30f);
            for (int car = 0; car < 2; car++)
            {
                float z = -3.4f + car * 6.9f;
                PrimitiveBuilder.RoundedBox(train, "TrainCar", new Vector3(0f, 1.05f, z),
                    new Vector3(2.35f, 2.1f, 6.5f), 0.22f, silver);
                PrimitiveBuilder.Box(train, "TrainStripe", new Vector3(0f, 0.72f, z),
                    new Vector3(2.40f, 0.34f, 6.52f),
                    MaterialLibrary.Get(DesignSystem.Hex(0x2E6FB8), 0.35f),
                    Vector3.zero, false);
                for (int s = -1; s <= 1; s += 2)
                    for (int w = 0; w < 5; w++)
                        PrimitiveBuilder.Box(train, "TrainWindow",
                            new Vector3(s * 1.19f, 1.42f, z - 2.5f + w * 1.25f),
                            new Vector3(0.05f, 0.68f, 0.88f), glass,
                            Vector3.zero, false);
                PrimitiveBuilder.Box(train, "TrainRoofBox", new Vector3(0f, 2.28f, z),
                    new Vector3(1.5f, 0.30f, 3.6f),
                    MaterialLibrary.GetSurface(PrimitiveBuilder.Hex(0xA8B4C4), 0.5f, 0.05f, 0.30f),
                    Vector3.zero, false);
            }
            RegisterAnim(train, EnvironmentAnimMode.TrainBob, 0.3f, 0.5f, 0.9f);
        }

        /// <summary>Bouche d'incendie rouge générique.</summary>
        private static void FireHydrant(Transform parent, Vector3 pos)
        {
            Transform h = PrimitiveBuilder.Group(parent, "FireHydrant", pos);
            Material red = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0xC93A3A), 0.55f, 0.15f);
            PrimitiveBuilder.Cylinder(h, "HydrantBody", new Vector3(0f, 0.38f, 0f),
                0.19f, 0.76f, red, Vector3.zero, false);
            PrimitiveBuilder.Sphere(h, "HydrantDome", new Vector3(0f, 0.80f, 0f),
                new Vector3(0.40f, 0.34f, 0.40f), red, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(h, "HydrantCap", new Vector3(0f, 1.02f, 0f),
                0.09f, 0.16f, MaterialLibrary.GetMetallic(
                    PrimitiveBuilder.Hex(0xC9D2DE), 0.4f), Vector3.zero, false);
            for (int s = -1; s <= 1; s += 2)
                PrimitiveBuilder.Cylinder(h, "HydrantOutlet",
                    new Vector3(s * 0.24f, 0.52f, 0f), 0.10f, 0.22f, red,
                    new Vector3(0f, 0f, 90f), false);
        }
    }
}
