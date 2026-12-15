using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Builders des zones du monde FROST RUN (partie de
    /// TrackEnvironmentFactory). Cible visuelle : piste de glace
    /// réfléchissante, lampadaires dorés à bannières rouges à flocon,
    /// cristaux émissifs, château illuminé, aurores — déclinée en
    /// 9 zones qui alternent (6 glace/Noël dominantes + touches néon,
    /// jungle, désert/candy des 3 autres univers).
    ///
    /// Profondeur en couches à chaque segment :
    ///  premier plan proche piste (bornes, cristaux, cadeaux — défilent
    ///  vite, sensation de vitesse) → couche médiane thématique
    ///  (chalets, sapins, train, piliers) → arrière-plan Far_ culé au
    ///  loin (forêt silhouette fusionnée, montagnes, château).
    /// Tout le statique est fusionné par matériau après construction
    /// (EnvironmentMeshMerger) ; seuls les objets Anim_ restent séparés.
    /// Aucune lumière temps réel ajoutée : émissif pulsant + halos +
    /// flaques de lumière au sol.
    /// </summary>
    public static partial class TrackEnvironmentFactory
    {
        // ---------- petites sphères basse résolution (ampoules, boules) ----------
        private static Mesh _smallSphereMesh;
        private static Mesh SmallSphereMesh()
        {
            if (_smallSphereMesh != null) return _smallSphereMesh;
            const int segments = 10, rings = 7;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = r / (float)rings * Mathf.PI;
                float y = -Mathf.Cos(phi) * 0.5f;
                float radius = Mathf.Sin(phi) * 0.5f;
                for (int sIdx = 0; sIdx <= segments; sIdx++)
                {
                    float a = sIdx / (float)segments * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                    verts.Add(p);
                    normals.Add(p.sqrMagnitude > 0.0001f ? p.normalized : Vector3.up);
                    uvs.Add(new Vector2(sIdx / (float)segments, r / (float)rings));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int sIdx = 0; sIdx < segments; sIdx++)
            {
                int a = r * (segments + 1) + sIdx;
                int b = a + segments + 1;
                tris.Add(a); tris.Add(b); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
            }
            _smallSphereMesh = new Mesh { name = "PND_SmallSphere", hideFlags = HideFlags.DontSave };
            _smallSphereMesh.SetVertices(verts);
            _smallSphereMesh.SetNormals(normals);
            _smallSphereMesh.SetUVs(0, uvs);
            _smallSphereMesh.SetTriangles(tris, 0);
            _smallSphereMesh.RecalculateTangents(); // P0-4
            _smallSphereMesh.RecalculateBounds();
            return _smallSphereMesh;
        }

        private static GameObject SmallSphere(Transform parent, string name, Vector3 pos,
            float diameter, Material mat, Vector3 euler = default(Vector3), bool castShadow = false)
        {
            return SmallSphere(parent, name, pos,
                new Vector3(diameter, diameter, diameter), mat, euler, castShadow);
        }

        private static GameObject SmallSphere(Transform parent, string name, Vector3 pos,
            Vector3 size, Material mat, Vector3 euler = default(Vector3), bool castShadow = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = SmallSphereMesh();
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = castShadow
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return go;
        }


        // ---------- décor volumétrique partagé (V3 qualité) ----------
        // Fleur complète : tige courbée, feuilles épaisses, 6 pétales
        // volumétriques inclinés, cœur et étamines. Remplace les anciennes
        // sphères lumineuses isolées qui lisaient comme des aplats.
        private static void Flower3D(Transform parent, Vector3 pos, float scale,
            Material petal, Material center, float phase = 0f)
        {
            Transform flower = PrimitiveBuilder.Group(parent, "Flower3D", pos,
                new Vector3(0f, phase * 57.2958f, 0f));
            flower.localScale = Vector3.one * scale;
            Material stem = PrimitiveBuilder.MatHex(0x2F7A3E);
            Material leaf = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x37A852));
            PrimitiveBuilder.CapsuleBetween(flower, "FlowerStem",
                new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.62f, 0f), 0.075f, stem, false);
            for (int i = 0; i < 2; i++)
            {
                float a = phase + i * Mathf.PI + 0.55f;
                SmallSphere(flower, "FlowerLeaf",
                    new Vector3(Mathf.Cos(a) * 0.17f, 0.24f + i * 0.13f, Mathf.Sin(a) * 0.17f),
                    new Vector3(0.42f, 0.10f, 0.20f), leaf,
                    new Vector3(0f, -a * Mathf.Rad2Deg, i == 0 ? -18f : 14f), false);
            }
            Vector3 head = new Vector3(0.07f, 0.68f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + phase;
                SmallSphere(flower, "FlowerPetal",
                    head + new Vector3(Mathf.Cos(a) * 0.20f, 0.015f, Mathf.Sin(a) * 0.20f),
                    new Vector3(0.40f, 0.14f, 0.24f), petal,
                    new Vector3(Mathf.Sin(a) * 20f, -a * Mathf.Rad2Deg, -Mathf.Cos(a) * 20f), false);
            }
            SmallSphere(flower, "FlowerCenter", head + new Vector3(0f, 0.07f, 0f),
                new Vector3(0.24f, 0.18f, 0.24f), center, Vector3.zero, false);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f + phase;
                SmallSphere(flower, "FlowerStamen",
                    head + new Vector3(Mathf.Cos(a) * 0.07f, 0.17f, Mathf.Sin(a) * 0.07f),
                    0.055f, MaterialLibrary.Get(DesignSystem.PremiumGold, 1.15f),
                    Vector3.zero, false);
            }
        }

        // Rocher irrégulier multi-volumes : masse principale déformée,
        // éclat latéral, chapeau (neige/mousse/lave) et contact au sol.
        private static void Rock3D(Transform parent, Vector3 pos, Vector3 size,
            Material rock, Material cap, float seed = 0f)
        {
            Transform group = PrimitiveBuilder.Group(parent, "Rock3D", pos,
                new Vector3(0f, seed * 57.2958f, 0f));
            PrimitiveBuilder.Blob(group, "RockMain", new Vector3(0f, size.y * 0.42f, 0f),
                size, rock, new Vector3(4f, seed * 31f, -5f), 0.58f, 0.16f, true);
            PrimitiveBuilder.Cone(group, "RockShard",
                new Vector3(size.x * 0.34f, size.y * 0.48f, size.z * 0.18f),
                size.x * 0.30f, size.y * 1.05f, rock,
                new Vector3(8f, 0f, -17f), true);
            SmallSphere(group, "RockCap",
                new Vector3(-size.x * 0.08f, size.y * 0.88f, -size.z * 0.05f),
                new Vector3(size.x * 0.54f, size.y * 0.17f, size.z * 0.50f), cap,
                new Vector3(0f, seed * 23f, 3f), false);
            SmallSphere(group, "RockBase",
                new Vector3(size.x * 0.10f, size.y * 0.08f, size.z * 0.12f),
                new Vector3(size.x * 0.92f, size.y * 0.24f, size.z * 0.88f), rock,
                Vector3.zero, false);
        }

        // Tissu épais ondulé : panneau central + plis latéraux décalés en
        // profondeur, ourlets cylindriques et bordures. Évite l'aplat 0,04.
        private static void BannerCloth3D(Transform parent, Vector3 pos,
            float width, float height, Material cloth, Material trim)
        {
            Transform banner = PrimitiveBuilder.Group(parent, "BannerCloth3D", pos);
            PrimitiveBuilder.RoundedBox(banner, "BannerCenter", Vector3.zero,
                new Vector3(width * 0.72f, height, 0.11f), 0.045f, cloth,
                Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.RoundedBox(banner, "BannerFold",
                    new Vector3(side * width * 0.43f, -height * 0.015f, 0.055f),
                    new Vector3(width * 0.24f, height * 0.97f, 0.10f), 0.04f, trim,
                    new Vector3(0f, side * -16f, side * 1.5f), false);
                PrimitiveBuilder.Cylinder(banner, "BannerCord",
                    new Vector3(side * width * 0.52f, 0f, 0.02f), 0.028f, height,
                    trim, Vector3.zero, false);
            }
            PrimitiveBuilder.Cylinder(banner, "BannerHemTop",
                new Vector3(0f, height * 0.50f, 0f), 0.045f, width * 1.08f,
                trim, new Vector3(0f, 0f, 90f), false);
            PrimitiveBuilder.Cylinder(banner, "BannerHemBottom",
                new Vector3(0f, -height * 0.50f, 0.025f), 0.04f, width * 1.02f,
                trim, new Vector3(0f, 0f, 90f), false);
        }

        // Drapeau segmenté et épais, avec hampe/ourlet et pointe volumique.
        private static void Flag3D(Transform parent, Vector3 pos, int side,
            float width, float height, Material cloth, Material trim)
        {
            Transform flag = PrimitiveBuilder.Group(parent, "Flag3D", pos);
            for (int i = 0; i < 3; i++)
            {
                float f = i / 2f;
                PrimitiveBuilder.RoundedBox(flag, "FlagSegment",
                    new Vector3(-side * width * (0.18f + f * 0.34f),
                        -f * height * 0.10f, Mathf.Sin(f * Mathf.PI) * 0.055f),
                    new Vector3(width * 0.38f, height * (1f - f * 0.16f), 0.085f),
                    0.035f, cloth, new Vector3(0f, side * (8f + f * 13f), side * 4f), false);
            }
            PrimitiveBuilder.Cylinder(flag, "FlagHem",
                new Vector3(-side * width * 0.03f, 0f, 0f), 0.035f, height,
                trim, Vector3.zero, false);
            PrimitiveBuilder.Cone(flag, "FlagTip",
                new Vector3(-side * width * 0.96f, -height * 0.12f, 0.02f),
                height * 0.30f, width * 0.34f, trim,
                new Vector3(0f, 0f, side > 0 ? 90f : -90f), false);
        }


        // ---------- végétation / brume volumétriques partagés (5.0) ----------
        /// <summary>Banc de brume bas : 3 volumes translucides décalés,
        /// jamais un panneau plat. Teinte = météo du circuit (blanc-bleu
        /// réservé aux circuits enneigés).</summary>
        private static void FogBank(Transform parent, Vector3 pos, Vector3 size,
            Color tint, float alpha)
        {
            Material mist = MaterialLibrary.GetTransparent(
                new Color(tint.r, tint.g, tint.b, alpha), 0.22f);
            for (int i = 0; i < 3; i++)
            {
                float f = i / 2f;
                GameObject puff = SmallSphere(parent, "FogBank",
                    pos + new Vector3((f - 0.5f) * size.x * 0.42f,
                        (i % 2) * size.y * 0.22f, (0.5f - f) * size.z * 0.30f),
                    new Vector3(size.x * (0.72f - i * 0.10f),
                        size.y * (0.85f - i * 0.12f), size.z * 0.72f),
                    mist, new Vector3(0f, i * 27f, 0f), false);
                MeshRenderer renderer = puff.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sortingOrder = 3;
            }
        }

        /// <summary>Fougère : 7 frondes épaisses arquées + cœur.</summary>
        private static void FernCluster(Transform parent, Vector3 pos,
            float scale, float phase = 0f)
        {
            Transform fern = PrimitiveBuilder.Group(parent, "FernCluster", pos,
                new Vector3(0f, phase * 57.2958f, 0f));
            fern.localScale = Vector3.one * scale;
            Material leaf = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2F9E44));
            Material leafLight = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x37D995));
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f + phase;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                SmallSphere(fern, "FernFrond", dir * 0.34f + Vector3.up * 0.30f,
                    new Vector3(0.85f, 0.13f, 0.30f), i % 2 == 0 ? leaf : leafLight,
                    new Vector3(Mathf.Sin(a) * -26f, -a * Mathf.Rad2Deg,
                        Mathf.Cos(a) * 26f), false);
                SmallSphere(fern, "FernTip", dir * 0.68f + Vector3.up * 0.42f,
                    new Vector3(0.55f, 0.10f, 0.22f), leafLight,
                    new Vector3(Mathf.Sin(a) * 14f, -a * Mathf.Rad2Deg,
                        -Mathf.Cos(a) * 14f), false);
            }
            SmallSphere(fern, "FernHeart", new Vector3(0f, 0.16f, 0f),
                new Vector3(0.42f, 0.30f, 0.42f), leaf, Vector3.zero, false);
        }

        /// <summary>Touffe d'herbe sèche/verte : lames coniques inclinées.</summary>
        private static void GrassTuft(Transform parent, Vector3 pos,
            float scale, Color color, float phase = 0f)
        {
            Transform tuft = PrimitiveBuilder.Group(parent, "GrassTuft", pos);
            tuft.localScale = Vector3.one * scale;
            Material blade = MaterialLibrary.GetFoliage(color);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + phase;
                PrimitiveBuilder.Cone(tuft, "GrassBlade",
                    new Vector3(Mathf.Cos(a) * 0.14f, 0.30f, Mathf.Sin(a) * 0.14f),
                    0.075f, 0.62f, blade,
                    new Vector3(Mathf.Sin(a) * 24f, 0f, -Mathf.Cos(a) * 24f), false);
            }
        }

        /// <summary>Cactus saguaro stylisé : tronc, bras, fleur, ombre de sable.</summary>
        private static void Cactus(Transform parent, Vector3 pos, float scale, int side)
        {
            Transform cactus = PrimitiveBuilder.Group(parent, "Cactus", pos,
                new Vector3(0f, side * 24f, 0f));
            cactus.localScale = Vector3.one * scale;
            Material green = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x2E8B57));
            Material greenLight = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(0x3CB371));
            PrimitiveBuilder.Capsule(cactus, "CactusTrunk", new Vector3(0f, 0.95f, 0f),
                0.52f, 1.9f, green, Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                PrimitiveBuilder.CapsuleBetween(cactus, "CactusArmLow",
                    new Vector3(sx * 0.22f, 1.05f + (sx > 0 ? 0.28f : 0f), 0f),
                    new Vector3(sx * 0.62f, 1.05f + (sx > 0 ? 0.28f : 0f), 0f),
                    0.30f, greenLight, false);
                PrimitiveBuilder.Capsule(cactus, "CactusArmUp",
                    new Vector3(sx * 0.62f, 1.42f + (sx > 0 ? 0.28f : 0f), 0f),
                    0.32f, 0.85f, green, Vector3.zero, false);
            }
            Flower3D(cactus, new Vector3(0.12f, 1.92f, 0.05f), 0.55f,
                MaterialLibrary.GetGlossy(DesignSystem.Hex(0xFF4FD8), 0.25f),
                MaterialLibrary.Get(DesignSystem.PremiumGold, 1.1f), side);
            PrimitiveBuilder.Sphere(cactus, "CactusSandBase", new Vector3(0f, 0.02f, 0f),
                new Vector3(1.05f, 0.24f, 1.05f),
                MaterialLibrary.GetSand(PrimitiveBuilder.Hex(0xF0BE68)),
                Vector3.zero, false);
        }

        /// <summary>Buisson en grappes multi-tons + baies/fleurs.</summary>
        private static void BushCluster(Transform parent, Vector3 pos,
            float scale, int darkHex, int lightHex, float phase = 0f)
        {
            Transform bush = PrimitiveBuilder.Group(parent, "BushCluster", pos,
                new Vector3(0f, phase * 57.2958f, 0f));
            bush.localScale = Vector3.one * scale;
            Material dark = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(darkHex));
            Material light = MaterialLibrary.GetFoliage(PrimitiveBuilder.Hex(lightHex));
            SmallSphere(bush, "BushMain", new Vector3(0f, 0.42f, 0f),
                new Vector3(1.25f, 0.85f, 1.05f), dark, Vector3.zero, true);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + phase;
                SmallSphere(bush, "BushClusterPuff",
                    new Vector3(Mathf.Cos(a) * 0.48f, 0.55f + (i % 2) * 0.22f,
                        Mathf.Sin(a) * 0.42f),
                    new Vector3(0.72f, 0.55f, 0.66f), i % 2 == 0 ? light : dark,
                    new Vector3(0f, -a * Mathf.Rad2Deg, i % 2 == 0 ? -8f : 8f), false);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f + phase + 0.5f;
                SmallSphere(bush, "BushBerry",
                    new Vector3(Mathf.Cos(a) * 0.62f, 0.72f, Mathf.Sin(a) * 0.52f),
                    0.11f, MaterialLibrary.GetPulsing(DesignSystem.PremiumGold,
                        i * 0.25f, 1.6f), Vector3.zero, false);
            }
        }

        private static readonly Color[] GarlandColors =
        {
            DesignSystem.CoralRed, DesignSystem.PremiumGold,
            DesignSystem.ElectricCyan, DesignSystem.Hex(0xFF4FD8),
            DesignSystem.SuccessGreen,
        };

        /// <summary>Guirlande lumineuse en chaînette entre deux points (ampoules pulsantes).</summary>
        private static void StringLights(Transform parent, Vector3 from, Vector3 to,
            int bulbs, float sag, float phaseOffset)
        {
            Material wire = PrimitiveBuilder.MatHex(0x14532D);
            Vector3 prev = from;
            for (int i = 1; i <= bulbs; i++)
            {
                float f = i / (float)bulbs;
                Vector3 p = Vector3.Lerp(from, to, f);
                p.y -= Mathf.Sin(f * Mathf.PI) * sag;
                // Fil en segments fins (fusionnés ensuite).
                Vector3 mid = (prev + p) * 0.5f;
                float len = Vector3.Distance(prev, p);
                if (len > 0.01f)
                {
                    GameObject seg = PrimitiveBuilder.Cylinder(parent, "StringWire", mid,
                        0.022f, len, wire, Vector3.zero, false);
                    seg.transform.localRotation = Quaternion.FromToRotation(
                        Vector3.up, (p - prev).normalized);
                }
                if (i < bulbs)
                {
                    SmallSphere(parent, "StringLightBulb", p + new Vector3(0f, -0.10f, 0f),
                        0.15f, MaterialLibrary.GetPulsing(
                            GarlandColors[i % GarlandColors.Length],
                            phaseOffset + i * 0.14f, 2.25f), Vector3.zero, false);
                }
                prev = p;
            }
        }

        /// <summary>Pilier de glace 5.0 : fût facetté en tronçons, éclats
        /// latéraux, collier doré, chapeau de neige sculpté + orbe.</summary>
        private static void IcePillar(Transform parent, Vector3 pos, float height)
        {
            Transform pillar = PrimitiveBuilder.Group(parent, "IcePillar", pos);
            Material ice = MaterialLibrary.GetIceTransparent(
                new Color(0.45f, 0.78f, 1f, 0.78f), 0.42f);
            Material iceDark = MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x3E8FC4), 0.25f);
            Material snow = MaterialLibrary.GetSnow(DesignSystem.SoftWhite);
            PrimitiveBuilder.Cylinder(pillar, "PillarBaseWide",
                new Vector3(0f, height * 0.16f, 0f), 0.52f, height * 0.34f,
                iceDark, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(pillar, "PillarBody",
                new Vector3(0f, height * 0.52f, 0f), 0.40f, height * 0.52f,
                ice, new Vector3(0f, 22f, 0f), false);
            PrimitiveBuilder.Cone(pillar, "PillarSpire",
                new Vector3(0f, height * 0.90f, 0f), 0.38f, height * 0.30f,
                ice, Vector3.zero, false);
            PrimitiveBuilder.Torus(pillar, "PillarCollar",
                new Vector3(0f, height * 0.72f, 0f), 0.42f, 0.06f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f),
                new Vector3(90f, 0f, 0f), false);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f + pos.z * 0.3f;
                PrimitiveBuilder.Cone(pillar, "PillarShard",
                    new Vector3(Mathf.Cos(a) * 0.52f, height * 0.20f,
                        Mathf.Sin(a) * 0.52f),
                    0.17f, height * 0.42f, ice,
                    new Vector3(Mathf.Sin(a) * 16f, 0f, -Mathf.Cos(a) * 16f), false);
            }
            SmallSphere(pillar, "PillarSnow", new Vector3(0f, height + 0.10f, 0f),
                new Vector3(0.72f, 0.30f, 0.72f), snow, Vector3.zero, false);
            SmallSphere(pillar, "PillarOrb", new Vector3(0f, height + 0.48f, 0f), 0.30f,
                MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, pos.z * 0.05f, 1.9f, 1.6f, 0.35f),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(pillar, "PillarBase", new Vector3(0f, 0.03f, 0f),
                new Vector3(1.25f, 0.32f, 1.25f), snow, Vector3.zero, false);
        }

        /// <summary>Portail d'entrée de zone : piliers + poutre + enseigne + guirlande.</summary>
        private static void ZoneGateway(Transform t, TrackId track, EnvironmentZone zone)
        {
            Transform gate = PrimitiveBuilder.Group(t, "ZoneGateway", new Vector3(0f, 0f, -8.6f));
            // Emprise réduite (1.3.0) : le portail et son enseigne ne
            // recouvrent plus le HUD haut au passage près de la caméra,
            // lisibilité du nom de zone préservée (texte inchangé).
            gate.localScale = new Vector3(0.94f, 0.90f, 1f);
            Color accent = EnvironmentZones.GetPalette(zone).AccentColor;
            Material accentMat = MaterialLibrary.GetPulsing(accent, 0.3f, 1.9f, 1.8f, 0.30f);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.55f);
            for (int side = -1; side <= 1; side += 2)
            {
                IcePillar(gate, new Vector3(side * 4.85f, 0f, 0f), 4.35f);
                PrimitiveBuilder.Star(gate, "GateStar", new Vector3(side * 4.85f, 5.25f, 0f),
                    0.52f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.35f));
            }
            PrimitiveBuilder.Cylinder(gate, "GateBeam", new Vector3(0f, 4.78f, 0f),
                0.16f, 10.1f, PrimitiveBuilder.MatHex(0x14532D), new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 9; i++)
            {
                float x = -4.2f + i * 1.05f;
                SmallSphere(gate, "GateTuft", new Vector3(x, 4.78f, 0f), 0.46f,
                    PrimitiveBuilder.MatHex(i % 2 == 0 ? 0x1E7A46 : 0x166534), Vector3.zero, false);
                SmallSphere(gate, "GateBulb", new Vector3(x, 4.42f, -0.18f), 0.16f,
                    MaterialLibrary.GetPulsing(GarlandColors[i % GarlandColors.Length],
                        i * 0.12f, 2.3f), Vector3.zero, false);
            }
            // Enseigne centrale de la zone.
            // Enseigne resserrée : à 5,2 elle remplissait le haut de
            // l'écran et tronquait le nom de zone au passage (5.0.0).
            PrimitiveBuilder.RoundedBox(gate, "GateSign", new Vector3(0f, 5.55f, 0f),
                new Vector3(4.4f, 0.72f, 0.18f), 0.10f, PrimitiveBuilder.MatHex(0x7C2D3E));
            PrimitiveBuilder.Box(gate, "GateSignGlow", new Vector3(0f, 5.55f, -0.11f),
                new Vector3(4.46f, 0.77f, 0.03f), accentMat, Vector3.zero, false);
            TextMesh gateText = PrimitiveBuilder.Label(gate, "GateSignText",
                new Vector3(0f, 5.55f, -0.16f), ZoneDisplayName(track, zone),
                DesignSystem.SoftWhite, 0.42f);
            PrimitiveBuilder.FitLabel(gateText, 4.10f, 0.54f);
            PrimitiveBuilder.Sphere(gate, "GateSignSnow", new Vector3(0f, 5.95f, 0f),
                new Vector3(4.5f, 0.30f, 0.42f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            StringLights(gate, new Vector3(-4.85f, 4.30f, -0.30f),
                new Vector3(4.85f, 4.30f, -0.30f), 13, 0.55f, 0.2f);
            // Bannières latérales du portail.
            for (int side = -1; side <= 1; side += 2)
            {
                Transform pivot = PrimitiveBuilder.Group(gate, "Anim_GateBanner",
                    new Vector3(side * 4.85f, 4.15f, -0.55f));
                BannerCloth3D(pivot, new Vector3(0f, -0.72f, 0f), 0.78f, 1.40f,
                    MaterialLibrary.GetBanner(), PrimitiveBuilder.MatHex(0x8F1224));
                RegisterAnim(pivot, EnvironmentAnimMode.SwayZ, side > 0 ? 2.1f : 0.7f, 0.9f, 0.85f);
            }
        }

        private static string ZoneDisplayName(TrackId track, EnvironmentZone zone)
        {
            switch (zone)
            {
                case EnvironmentZone.Village: return "VILLAGE DE NOËL";
                case EnvironmentZone.PineForest: return "FORÊT DE SAPINS";
                case EnvironmentZone.Station: return "GARE DE NOËL";
                case EnvironmentZone.FrozenLakeBridge: return "LAC GELÉ";
                case EnvironmentZone.IceTunnel: return "TUNNEL DE GLACE";
                case EnvironmentZone.CastleApproach: return "CHÂTEAU DE GLACE";
                case EnvironmentZone.NeonDistrict: return "VILLE FUTURISTE";
                case EnvironmentZone.JungleRuins: return "JUNGLE TROPICALE";
                case EnvironmentZone.CandyDesert: return "DÉSERT DORÉ";
                default: return "ELARUSH";
            }
        }

        /// <summary>
        /// Couches communes : lampadaires à bannières, premier plan rapide,
        /// arrière-plan lointain. Paramétré par zone pour garder l'identité
        /// FROST RUN sans uniformiser les univers.
        /// </summary>
        private static void BuildZoneCommon(Transform t, EnvironmentZone zone,
            int index, System.Random rng)
        {
            bool neon = zone == EnvironmentZone.NeonDistrict;
            bool jungle = zone == EnvironmentZone.JungleRuins;
            bool desert = zone == EnvironmentZone.CandyDesert;
            bool lake = zone == EnvironmentZone.FrozenLakeBridge;
            bool tunnel = zone == EnvironmentZone.IceTunnel;

            for (int side = -1; side <= 1; side += 2)
            {
                // Lampadaires dorés à bannières : signature de la référence,
                // présents partout sauf tunnel (cristaux) et jungle (torches).
                if (!tunnel && !jungle)
                {
                    LampPost(t, new Vector3(side * 4.45f, 0f, -5f), side);
                    LampPost(t, new Vector3(side * 4.45f, 0f, 5f), side);
                }
                // Premier plan rapide : bornes/cristaux proches piste tous
                // les 5 m (parallaxe forte = sensation de vitesse).
                for (int i = 0; i < 4; i++)
                {
                    float z = -7.5f + i * 5f;
                    if (neon)
                    {
                        PrimitiveBuilder.Box(t, "NeonSpeedPost",
                            new Vector3(side * 4.30f, 0.55f, z),
                            new Vector3(0.16f, 1.10f, 0.16f),
                            MaterialLibrary.GetPulsing(
                                i % 2 == 0 ? DesignSystem.ElectricCyan : DesignSystem.Hex(0xFF4FD8),
                                i * 0.2f, 1.8f, 2.8f, 0.35f), Vector3.zero, false);
                    }
                    else if (jungle)
                    {
                        PrimitiveBuilder.Cylinder(t, "JungleSpeedPost",
                            new Vector3(side * 4.30f, 0.45f, z), 0.11f, 0.90f,
                            MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)),
                            Vector3.zero, false);
                        Flower3D(t, new Vector3(side * 4.30f, 0.48f, z), 0.78f,
                            MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF4FD8),
                                i * 0.18f, 1.7f),
                            MaterialLibrary.Get(DesignSystem.PremiumGold, 1.25f), i * 0.7f);
                    }
                    else if (desert)
                    {
                        PrimitiveBuilder.Cylinder(t, "CandySpeedPost",
                            new Vector3(side * 4.30f, 0.55f, z), 0.12f, 1.10f,
                            MaterialLibrary.GetCandyStripe(), Vector3.zero, false);
                        SmallSphere(t, "CandyPostTop",
                            new Vector3(side * 4.30f, 1.18f, z), 0.24f,
                            MaterialLibrary.GetGlossy(DesignSystem.CoralRed, 0.35f),
                            Vector3.zero, false);
                    }
                    else if (!tunnel)
                    {
                        // Éclat de cristal de bord de piste (référence).
                        PrimitiveBuilder.Cone(t, "EdgeCrystal",
                            new Vector3(side * 4.38f, 0.34f, z), 0.20f, 0.72f,
                            MaterialLibrary.GetIceTransparent(
                                new Color(0.55f, 0.86f, 1f, 0.85f), 0.55f),
                            new Vector3(0f, 0f, side * -9f), false);
                    }
                }
                // Congères / dunes / buissons sculptés (couche médiane basse).
                if (!neon && !lake && !tunnel)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -8f + i * 7f + (float)rng.NextDouble() * 2f;
                        float x = side * (5.1f + (float)rng.NextDouble() * 2.2f);
                        Material mound = jungle ? PrimitiveBuilder.MatHex(0x2F7A3E)
                            : desert ? PrimitiveBuilder.MatHex(0xF0BE68)
                            : i % 2 == 0 ? SnowGroundMaterial(true)
                            : PrimitiveBuilder.Mat(PrimitiveBuilder.Hex(0xC4DDF4));
                        PrimitiveBuilder.Sphere(t, "Mound", new Vector3(x, -0.06f, z),
                            new Vector3(1.6f + (float)rng.NextDouble() * 0.9f, 0.54f, 1.2f),
                            mound, Vector3.zero, false);
                    }
                }
            }

            // Brume basse teintée par zone (météo stricte : blanc-bleu
            // uniquement zones neige/glace du Royaume/Village).
            Color zoneMist = neon ? new Color(0.55f, 0.30f, 0.95f)
                : jungle ? new Color(0.55f, 0.95f, 0.75f)
                : desert ? new Color(1f, 0.72f, 0.38f)
                : new Color(0.80f, 0.90f, 1f);
            for (int side = -1; side <= 1; side += 2)
                FogBank(t, new Vector3(side * 9.5f, 0.75f, index % 2 == 0 ? -4f : 4f),
                    new Vector3(6.5f, 1.35f, 3.8f), zoneMist,
                    tunnel ? 0.10f : 0.14f);

            // Arrière-plan lointain (Far_ : culé au-delà de ~85 m).
            Transform far = PrimitiveBuilder.Group(t, "Far_Background", Vector3.zero);
            if (neon)
            {
                for (int side = -1; side <= 1; side += 2)
                    NeonBuilding(far, new Vector3(side * 15.5f, 0f, side > 0 ? 3f : -4f),
                        side, 13f + index, rng);
            }
            else if (jungle)
            {
                JungleTree(far, new Vector3(-13.5f, 0f, -3f), 2.3f, rng);
                JungleTree(far, new Vector3(13.5f, 0f, 4f), 2.5f, rng);
                JungleTemple(far, new Vector3(index % 2 == 0 ? -14.5f : 14.5f, 0f, 7f),
                    index % 2 == 0 ? -1 : 1);
            }
            else if (desert)
            {
                PyramidProp(far, new Vector3(-13.5f, 0f, -2f), 6.4f);
                PyramidProp(far, new Vector3(14f, 0f, 5f), 5.0f);
            }
            else
            {
                SilhouetteForest(far, index + (int)zone);
                Mountain(far, new Vector3(-14.8f, 0f, -5f), 1.5f);
                Mountain(far, new Vector3(14.8f, 0f, 4f), 1.7f);
                Mountain(far, new Vector3(-15.2f, 0f, 8f), 1.1f);
                if (zone == EnvironmentZone.CastleApproach || lake)
                {
                    // Château plus présent et plus proche (référence).
                    Transform castleHolder = PrimitiveBuilder.Group(far, "Far_Castle",
                        new Vector3(index % 2 == 0 ? 12.6f : -12.6f, 0f, 2f));
                    castleHolder.localScale = Vector3.one * 1.30f;
                    IceCastle(castleHolder, 0f, 0f);
                }
                else if (index % 2 == 0)
                {
                    IceCastle(far, index == 0 ? -13.8f : 13.8f, 1f);
                }
            }
        }

        /// <summary>Dispatch des zones + portail d'entrée + transition douce.</summary>
        private static void BuildZone(Transform t, TrackId track, EnvironmentZone zone, int index, System.Random rng)
        {
            BuildZoneCommon(t, zone, index, rng);
            switch (zone)
            {
                case EnvironmentZone.Village: BuildVillageZone(t, index, rng); break;
                case EnvironmentZone.PineForest: BuildForestZone(t, index, rng); break;
                case EnvironmentZone.Station: BuildStationZone(t, index, rng); break;
                case EnvironmentZone.FrozenLakeBridge: BuildLakeBridgeZone(t, index, rng); break;
                case EnvironmentZone.IceTunnel: BuildIceTunnelZone(t, index, rng); break;
                case EnvironmentZone.CastleApproach: BuildCastleZone(t, index, rng); break;
                case EnvironmentZone.NeonDistrict: BuildNeonZone(t, index, rng); break;
                case EnvironmentZone.JungleRuins: BuildJungleZone(t, index, rng); break;
                case EnvironmentZone.CandyDesert: BuildDesertZone(t, index, rng); break;
            }
            if (index == 0)
            {
                ZoneGateway(t, track, zone);
                // Transition progressive : deux props signature de la zone
                // précédente subsistent en arrière-plan latéral, la nouvelle
                // zone occupe déjà le premier plan. Pas de coupure brutale.
                EnvironmentZone previous = EnvironmentZones.GetPreviousZone(track, zone);
                SignatureProp(t, previous, -1, 6.5f, rng);
                SignatureProp(t, previous, 1, -1.5f, rng);
            }
        }

        /// <summary>Prop signature d'une zone (transitions + rappels lointains).</summary>
        private static void SignatureProp(Transform t, EnvironmentZone zone,
            int side, float z, System.Random rng)
        {
            Vector3 pos = new Vector3(side * 10.6f, 0f, z);
            switch (zone)
            {
                case EnvironmentZone.Village: Chalet(t, pos, side, 0.95f); break;
                case EnvironmentZone.PineForest:
                    PineTree(t, pos, 1.9f, true, rng); break;
                case EnvironmentZone.Station:
                    ClockTower(t, pos, side, 0.9f); break;
                case EnvironmentZone.FrozenLakeBridge:
                    IcePillar(t, new Vector3(side * 7.6f, 0f, z), 2.6f);
                    IceCrystals(t, new Vector3(side * 9.4f, 0f, z + 1.5f), rng);
                    break;
                case EnvironmentZone.IceTunnel:
                    IceCrystals(t, pos, rng);
                    IcePillar(t, new Vector3(side * 8.2f, 0f, z - 2f), 3.0f);
                    break;
                case EnvironmentZone.CastleApproach:
                    IcePillar(t, new Vector3(side * 7.8f, 0f, z), 3.4f);
                    break;
                case EnvironmentZone.NeonDistrict:
                    NeonBuilding(t, pos, side, 8.5f, rng); break;
                case EnvironmentZone.JungleRuins:
                    JungleTree(t, pos, 1.7f, rng); break;
                case EnvironmentZone.CandyDesert:
                    PalmTree(t, pos, 1.25f, rng); break;
            }
        }

        // =====================================================================
        // VILLAGE DE NOËL — chalets, marché, sapin géant, guirlandes de rue
        // =====================================================================
        private static void BuildVillageZone(Transform t, int index, System.Random rng)
        {
            // Chalets illuminés des deux côtés, décalés (rue de village).
            Chalet(t, new Vector3(-7.7f, 0f, index % 2 == 0 ? -4.5f : 3.5f), -1, 1.02f);
            Chalet(t, new Vector3(7.7f, 0f, index % 2 == 0 ? 4.5f : -3.5f), 1, 0.95f);
            if (index != 2)
                Chalet(t, new Vector3(index % 2 == 0 ? -8.4f : 8.4f, 0f,
                    index % 2 == 0 ? 6.8f : -7.2f), index % 2 == 0 ? -1 : 1, 0.82f);

            // Sapins décorés de rue + sapin géant de la place (index 2).
            PineTree(t, new Vector3(-5.8f, 0f, 7.6f), 1.15f, true, rng);
            PineTree(t, new Vector3(5.8f, 0f, -7.6f), 1.05f, true, rng);
            if (index == 2)
            {
                Transform giant = PrimitiveBuilder.Group(t, "Anim_GiantTree",
                    new Vector3(-7.5f, 0f, 0.5f));
                PineTree(giant, Vector3.zero, 2.45f, true, rng);
                RegisterAnim(giant, EnvironmentAnimMode.SwayZ, 0.4f, 0.35f, 0.55f);
                // Couronne de cadeaux au pied du sapin géant.
                for (int i = 0; i < 5; i++)
                {
                    float a = i / 5f * Mathf.PI * 2f;
                    GiftBox(t, new Vector3(-7.5f + Mathf.Cos(a) * 1.9f, 0.24f,
                        0.5f + Mathf.Sin(a) * 1.9f), 0.52f,
                        GarlandColors[i % GarlandColors.Length], DesignSystem.PremiumGold,
                        i * 37f);
                }
                MiniSnowman(t, new Vector3(5.3f, 0f, 2.5f), 0.95f);
            }

            // Étal de marché de Noël (auvent rayé, caisses, lanternes).
            MarketStall(t, new Vector3(6.1f, 0f, index % 2 == 0 ? -1.5f : 6.0f), 1, rng);
            if (index == 1 || index == 3)
                MarketStall(t, new Vector3(-6.1f, 0f, index == 1 ? 1.0f : -6.0f), -1, rng);

            // Guirlandes de rue en travers de la piste (hauteur libre 4,6).
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? -3.5f : 5.5f;
                for (int side = -1; side <= 1; side += 2)
                    PrimitiveBuilder.Cylinder(t, "StreetPole",
                        new Vector3(side * 5.05f, 2.55f, z), 0.07f, 5.1f,
                        PrimitiveBuilder.MatHex(0x192B54), Vector3.zero, false);
                StringLights(t, new Vector3(-5.05f, 5.05f, z),
                    new Vector3(5.05f, 5.05f, z), 15, 0.62f, i * 0.35f);
            }

            CandyFence(t, -4.55f, -0.5f);
            CandyFence(t, 4.55f, 8.4f);
            GiftPile(t, new Vector3(-5.2f, 0f, -3.2f), 1.0f, rng);
            GiftPile(t, new Vector3(5.2f, 0f, 3.4f), 0.9f, rng);
            if (index == 4) NorthPoleSign(t, new Vector3(5.4f, 0f, -4.0f));
            FallenDetails(t, index, rng);
        }

        private static void MarketStall(Transform parent, Vector3 pos, int side, System.Random rng)
        {
            Transform stall = PrimitiveBuilder.Group(parent, "MarketStall", pos,
                new Vector3(0f, side * 90f, 0f));
            Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34));
            Material woodDark = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x5F3B1E));
            // Comptoir + caisses de marchandises colorées.
            PrimitiveBuilder.Box(stall, "Counter", new Vector3(0f, 0.55f, -0.55f),
                new Vector3(2.5f, 1.05f, 0.95f), wood);
            PrimitiveBuilder.Box(stall, "CounterTop", new Vector3(0f, 1.12f, -0.55f),
                new Vector3(2.65f, 0.10f, 1.10f), woodDark);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.92f + i * 0.62f;
                PrimitiveBuilder.Box(stall, "Crate", new Vector3(x, 1.32f, -0.55f),
                    new Vector3(0.52f, 0.30f, 0.62f), woodDark, Vector3.zero, false);
                SmallSphere(stall, "Goods", new Vector3(x, 1.55f, -0.55f),
                    new Vector3(0.46f, 0.30f, 0.52f),
                    MaterialLibrary.GetGlossy(GarlandColors[(i + (side > 0 ? 1 : 3)) % GarlandColors.Length], 0.25f),
                    Vector3.zero, false);
            }
            // Poteaux + auvent rayé rouge/blanc enneigé.
            for (int sx = -1; sx <= 1; sx += 2)
                PrimitiveBuilder.Cylinder(stall, "StallPost", new Vector3(sx * 1.25f, 1.45f, -0.95f),
                    0.06f, 2.9f, woodDark);
            for (int i = 0; i < 6; i++)
            {
                float x = -1.25f + i * 0.50f;
                PrimitiveBuilder.Box(stall, "AwningStripe", new Vector3(x, 2.78f, -0.35f),
                    new Vector3(0.52f, 0.08f, 1.85f),
                    i % 2 == 0 ? PrimitiveBuilder.MatHex(0xC93A47)
                               : PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                    new Vector3(-16f, 0f, 0f), false);
            }
            PrimitiveBuilder.Box(stall, "AwningSnow", new Vector3(0f, 2.95f, -0.18f),
                new Vector3(3.05f, 0.12f, 1.15f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                new Vector3(-16f, 0f, 0f), false);
            // Lanternes chaudes + guirlande de façade + halo.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                PrimitiveBuilder.Box(stall, "StallLantern", new Vector3(sx * 1.25f, 2.30f, -1.02f),
                    new Vector3(0.20f, 0.30f, 0.20f),
                    MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFD9A0), sx > 0 ? 0.7f : 0.1f,
                        2.3f, 1.4f, 0.18f), Vector3.zero, false);
            }
            StringLights(stall, new Vector3(-1.25f, 2.62f, -1.05f),
                new Vector3(1.25f, 2.62f, -1.05f), 7, 0.22f, side > 0 ? 0.4f : 0f);
            GameObject glow = SmallSphere(stall, "StallGlow", new Vector3(0f, 1.55f, -0.95f),
                new Vector3(2.9f, 1.9f, 0.7f),
                MaterialLibrary.GetTransparent(new Color(1f, 0.70f, 0.36f, 0.12f), 0.85f),
                Vector3.zero, false);
            MeshRenderer glowRenderer = glow.GetComponent<MeshRenderer>();
            if (glowRenderer != null) glowRenderer.sortingOrder = 2;
            PrimitiveBuilder.Sphere(stall, "StallSnow", new Vector3(0f, 0.02f, -0.5f),
                new Vector3(3.0f, 0.34f, 1.6f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
        }

        // =====================================================================
        // FORÊT DE SAPINS DÉCORÉS — rangées denses, cerf, étang, arches
        // =====================================================================
        private static void BuildForestZone(Transform t, int index, System.Random rng)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // Rang proche décoré (premier plan), rang médian, rang lointain.
                PineTree(t, new Vector3(side * 5.7f, 0f, -6.5f), 1.20f, true, rng);
                PineTree(t, new Vector3(side * 5.9f, 0f, 3.5f), 1.05f, true, rng);
                PineTree(t, new Vector3(side * 7.6f, 0f, -1.5f), 1.45f, index % 2 == 0, rng);
                PineTree(t, new Vector3(side * 8.9f, 0f, 7.5f), 1.75f, false, rng);
                PineTree(t, new Vector3(side * 9.6f, 0f, -8.0f), 1.95f, false, rng);
                IceCrystals(t, new Vector3(side * 5.0f, 0f, index % 2 == 0 ? 8.4f : -0.5f), rng);
            }
            // Guirlandes entre sapins proches, au-dessus des bas-côtés.
            StringLights(t, new Vector3(-5.7f, 3.6f, -6.5f), new Vector3(-5.9f, 3.3f, 3.5f),
                11, 0.55f, 0.1f);
            StringLights(t, new Vector3(5.9f, 3.3f, 3.5f), new Vector3(5.7f, 3.6f, -6.5f),
                11, 0.55f, 0.55f);

            if (index == 1 || index == 3) GarlandArch(t, 0.5f);
            if (index == 2)
            {
                DeerStatue(t, new Vector3(-6.2f, 0f, 0.8f), -1);
                // Étang gelé + bonhomme pêcheur décoratif.
                PrimitiveBuilder.Disc(t, "FrozenPondRim", new Vector3(6.6f, 0.012f, 5.5f),
                    2.05f, 0.025f, PrimitiveBuilder.Mat(DesignSystem.SoftWhite));
                PrimitiveBuilder.Disc(t, "FrozenPond", new Vector3(6.6f, 0.028f, 5.5f),
                    1.85f, 0.03f,
                    MaterialLibrary.GetIceTransparent(new Color(0.55f, 0.82f, 1f, 0.88f), 0.35f));
                MiniSnowman(t, new Vector3(5.2f, 0f, 3.8f), 0.80f);
            }
            if (index == 4)
            {
                NorthPoleSign(t, new Vector3(-5.3f, 0f, 5.5f));
                GiftPile(t, new Vector3(5.3f, 0f, -3.5f), 1.05f, rng);
            }
            if (index == 0) GiftPile(t, new Vector3(-5.2f, 0f, 6.8f), 0.95f, rng);
            FallenDetails(t, index + 1, rng);
        }

        /// <summary>Cerf de neige/bois décoratif, tête animée, collier de grelots.</summary>
        private static void DeerStatue(Transform parent, Vector3 pos, int side)
        {
            Transform deer = PrimitiveBuilder.Group(parent, "DeerStatue", pos,
                new Vector3(0f, side * -38f, 0f));
            Material body = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x9A6B4F));
            Material dark = PrimitiveBuilder.MatHex(0x5C3D24);
            Material snow = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            PrimitiveBuilder.Sphere(deer, "DeerBody", new Vector3(0f, 1.02f, 0f),
                new Vector3(0.78f, 0.82f, 1.45f), body);
            PrimitiveBuilder.Sphere(deer, "DeerSnowBack", new Vector3(0f, 1.38f, 0.05f),
                new Vector3(0.72f, 0.30f, 1.25f), snow, Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                PrimitiveBuilder.Cylinder(deer, "DeerLeg",
                    new Vector3(sx * 0.26f, 0.42f, sz * 0.52f), 0.085f, 0.85f, body);
            Transform head = PrimitiveBuilder.Group(deer, "Anim_DeerHead",
                new Vector3(0f, 1.55f, -0.72f));
            PrimitiveBuilder.Cylinder(head, "DeerNeck", new Vector3(0f, 0.18f, 0.10f),
                0.17f, 0.62f, body, new Vector3(24f, 0f, 0f));
            PrimitiveBuilder.Sphere(head, "DeerSkull", new Vector3(0f, 0.55f, -0.08f),
                new Vector3(0.46f, 0.52f, 0.62f), body);
            PrimitiveBuilder.Sphere(head, "DeerMuzzle", new Vector3(0f, 0.42f, -0.42f),
                new Vector3(0.30f, 0.28f, 0.34f), PrimitiveBuilder.MatHex(0xC8A075),
                Vector3.zero, false);
            SmallSphere(head, "DeerNose", new Vector3(0f, 0.48f, -0.60f), 0.13f,
                MaterialLibrary.GetGlossy(DesignSystem.CoralRed, 0.5f), Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                SmallSphere(head, "DeerEye", new Vector3(sx * 0.19f, 0.62f, -0.28f), 0.085f,
                    PrimitiveBuilder.MatHex(0x1F2937), Vector3.zero, false);
                // Bois ramifiés en tubes.
                PrimitiveBuilder.Tube(head, "DeerAntler", new[]
                {
                    new Vector3(sx * 0.16f, 0.82f, 0.02f),
                    new Vector3(sx * 0.34f, 1.18f, 0.10f),
                    new Vector3(sx * 0.42f, 1.52f, 0.22f),
                }, 0.045f, 0.025f, dark, 7, false);
                PrimitiveBuilder.Tube(head, "DeerAntlerBranch", new[]
                {
                    new Vector3(sx * 0.30f, 1.10f, 0.08f),
                    new Vector3(sx * 0.52f, 1.30f, -0.06f),
                }, 0.032f, 0.018f, dark, 7, false);
                PrimitiveBuilder.Sphere(head, "DeerEar", new Vector3(sx * 0.30f, 0.74f, 0.02f),
                    new Vector3(0.26f, 0.12f, 0.16f), body, new Vector3(0f, 0f, sx * -24f), false);
            }
            RegisterAnim(head, EnvironmentAnimMode.DeerHead, 0.8f, 1f, 0.8f);
            // Collier rouge à grelots dorés pulsants.
            PrimitiveBuilder.Torus(deer, "DeerCollar", new Vector3(0f, 1.42f, -0.62f),
                0.30f, 0.07f, PrimitiveBuilder.MatHex(0xD62839), new Vector3(18f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                SmallSphere(deer, "DeerBell", new Vector3((i - 1) * 0.22f, 1.14f, -0.82f),
                    0.13f, MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, i * 0.2f, 1.8f),
                    Vector3.zero, false);
            PrimitiveBuilder.Sphere(deer, "DeerSnowBase", new Vector3(0f, 0.02f, 0f),
                new Vector3(1.5f, 0.30f, 2.0f), snow, Vector3.zero, false);
        }

        // =====================================================================
        // GARE DE NOËL — quais, train rouge latéral, horloge, bagages
        // (référence : rue de Noël, train rouge, pièces étoile dorées)
        // =====================================================================
        private static void BuildStationZone(Transform t, int index, System.Random rng)
        {
            // Quais surélevés des deux côtés, liseré doré, neige.
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "Platform", new Vector3(side * 6.05f, 0.26f, 0f),
                    new Vector3(3.1f, 0.52f, SegmentLength),
                    PrimitiveBuilder.MatHex(0x8A8FA3), Vector3.zero, false);
                PrimitiveBuilder.Box(t, "PlatformSnow", new Vector3(side * 6.15f, 0.55f, 0f),
                    new Vector3(2.9f, 0.08f, SegmentLength),
                    PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
                PrimitiveBuilder.Box(t, "PlatformEdge", new Vector3(side * 4.62f, 0.50f, 0f),
                    new Vector3(0.22f, 0.10f, SegmentLength),
                    MaterialLibrary.Get(DesignSystem.PremiumGold, 0.75f), Vector3.zero, false);
                // Bancs + valises/cadeaux en attente sur le quai.
                for (int i = 0; i < 2; i++)
                {
                    float z = -5.5f + i * 11f + (index % 2) * 1.5f;
                    Bench(t, new Vector3(side * 6.6f, 0.58f, z), side);
                    GiftBox(t, new Vector3(side * 5.5f, 0.82f, z + 1.6f), 0.5f,
                        GarlandColors[(i + index) % GarlandColors.Length],
                        DesignSystem.SoftWhite, side * 14f);
                }
            }

            // Train rouge décoratif latéral (côté droit), continu de segment
            // en segment ; locomotive sur l'index 2.
            if (index == 2) TrainLoco(t, new Vector3(9.3f, 0f, 0f));
            else TrainWagon(t, new Vector3(9.3f, 0f, 0f), index);
            // Rails du train + traverses.
            for (int r = -1; r <= 1; r += 2)
                PrimitiveBuilder.Box(t, "TrainRail", new Vector3(9.3f + r * 0.72f, 0.10f, 0f),
                    new Vector3(0.10f, 0.12f, SegmentLength),
                    MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xB8C4D8), 0.25f),
                    Vector3.zero, false);
            for (int i = 0; i < 8; i++)
                PrimitiveBuilder.Box(t, "TrainSleeper", new Vector3(9.3f, 0.04f, -8.75f + i * 2.5f),
                    new Vector3(2.1f, 0.08f, 0.42f),
                    MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x5F3B1E)), Vector3.zero, false);

            // Bâtiment de gare + tour d'horloge (côté gauche).
            if (index == 2 || index == 0)
                ClockTower(t, new Vector3(-9.2f, 0f, index == 2 ? 0f : 4.5f), -1, 1.15f);
            Chalet(t, new Vector3(-8.6f, 0f, index % 2 == 0 ? -6.0f : 6.5f), -1, 1.08f);
            PineTree(t, new Vector3(-5.9f, 0.55f, 8.2f), 0.95f, true, rng);

            // Panneau de gare suspendu + guirlande de quai.
            if (index == 1 || index == 3)
            {
                Transform sign = PrimitiveBuilder.Group(t, "StationSign",
                    new Vector3(-6.0f, 0f, 0f));
                for (int sz = -1; sz <= 1; sz += 2)
                    PrimitiveBuilder.Cylinder(sign, "SignPost", new Vector3(0f, 2.1f, sz * 1.7f),
                        0.07f, 4.2f, PrimitiveBuilder.MatHex(0x192B54));
                PrimitiveBuilder.RoundedBox(sign, "SignBoard", new Vector3(0f, 3.85f, 0f),
                    new Vector3(0.16f, 0.85f, 3.9f), 0.08f, PrimitiveBuilder.MatHex(0x7C2D3E));
                PrimitiveBuilder.Label(sign, "SignText", new Vector3(0.12f, 3.85f, 0f),
                    "GARE DE NOËL", DesignSystem.SoftWhite, 0.44f, new Vector3(0f, -90f, 0f));
                StringLights(sign, new Vector3(0.15f, 3.35f, -1.8f),
                    new Vector3(0.15f, 3.35f, 1.8f), 9, 0.25f, 0.3f);
            }

            // Feux de passage clignotants (pulsation rouge rapide).
            for (int side = -1; side <= 1; side += 2)
            {
                Transform signal = PrimitiveBuilder.Group(t, "CrossingSignal",
                    new Vector3(side * 4.75f, 0f, index % 2 == 0 ? -8.8f : 8.8f));
                PrimitiveBuilder.Cylinder(signal, "SignalPost", new Vector3(0f, 1.5f, 0f),
                    0.06f, 3.0f, PrimitiveBuilder.MatHex(0x192B54));
                PrimitiveBuilder.Box(signal, "SignalBox", new Vector3(0f, 3.05f, 0f),
                    new Vector3(0.34f, 0.62f, 0.22f), PrimitiveBuilder.MatHex(0x232B4D),
                    Vector3.zero, false);
                SmallSphere(signal, "SignalRedA", new Vector3(-0.09f, 3.20f, -0.13f), 0.15f,
                    MaterialLibrary.GetPulsing(DesignSystem.CoralRed, 0f, 2.4f, 4.4f, 0.75f),
                    Vector3.zero, false);
                SmallSphere(signal, "SignalRedB", new Vector3(0.09f, 3.20f, -0.13f), 0.15f,
                    MaterialLibrary.GetPulsing(DesignSystem.CoralRed, 0.5f, 2.4f, 4.4f, 0.75f),
                    Vector3.zero, false);
                SmallSphere(signal, "SignalGreen", new Vector3(0f, 2.90f, -0.13f), 0.13f,
                    MaterialLibrary.GetPulsing(DesignSystem.SuccessGreen, 0.25f, 1.8f, 2.2f, 0.4f),
                    Vector3.zero, false);
            }
            FallenDetails(t, index + 2, rng);
        }

        private static void Bench(Transform parent, Vector3 pos, int side)
        {
            Transform bench = PrimitiveBuilder.Group(parent, "Bench", pos,
                new Vector3(0f, side * 90f, 0f));
            Material wood = MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34));
            PrimitiveBuilder.Box(bench, "BenchSeat", new Vector3(0f, 0.42f, 0f),
                new Vector3(1.7f, 0.10f, 0.48f), wood);
            PrimitiveBuilder.Box(bench, "BenchBack", new Vector3(0f, 0.82f, 0.24f),
                new Vector3(1.7f, 0.42f, 0.09f), wood, new Vector3(-8f, 0f, 0f), false);
            PrimitiveBuilder.Box(bench, "BenchSnow", new Vector3(0f, 0.52f, -0.02f),
                new Vector3(1.72f, 0.09f, 0.50f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
                PrimitiveBuilder.Box(bench, "BenchLeg", new Vector3(sx * 0.72f, 0.20f, 0f),
                    new Vector3(0.10f, 0.42f, 0.42f), PrimitiveBuilder.MatHex(0x192B54),
                    Vector3.zero, false);
        }

        /// <summary>Wagon rouge à fenêtres chaudes (train de Noël latéral).</summary>
        private static void TrainWagon(Transform parent, Vector3 pos, int index)
        {
            Transform wagon = PrimitiveBuilder.Group(parent, "TrainWagon", pos);
            Material red = MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(0xC1272D), 0.10f);
            Material cream = PrimitiveBuilder.Mat(PrimitiveBuilder.Hex(0xFFF3D6));
            Material dark = PrimitiveBuilder.MatHex(0x232B4D);
            PrimitiveBuilder.RoundedBox(wagon, "WagonBody", new Vector3(0f, 1.85f, 0f),
                new Vector3(2.45f, 2.35f, 19.7f), 0.28f, red);
            PrimitiveBuilder.Box(wagon, "WagonStripe", new Vector3(-1.24f, 1.28f, 0f),
                new Vector3(0.04f, 0.30f, 19.3f),
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.5f), Vector3.zero, false);
            PrimitiveBuilder.RoundedBox(wagon, "WagonRoof", new Vector3(0f, 3.18f, 0f),
                new Vector3(2.30f, 0.42f, 19.3f), 0.18f, dark);
            PrimitiveBuilder.Sphere(wagon, "WagonRoofSnow", new Vector3(0f, 3.42f, 0f),
                new Vector3(2.25f, 0.34f, 18.9f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            // Fenêtres chaudes côté piste + cadres crème.
            Material window = MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFC978),
                0.15f + index * 0.1f, 2.15f, 0.8f, 0.14f);
            for (int i = 0; i < 7; i++)
            {
                float z = -7.8f + i * 2.6f;
                PrimitiveBuilder.Box(wagon, "WagonWindowFrame", new Vector3(-1.24f, 2.25f, z),
                    new Vector3(0.05f, 1.02f, 1.32f), cream, Vector3.zero, false);
                PrimitiveBuilder.Box(wagon, "WagonWindow", new Vector3(-1.27f, 2.25f, z),
                    new Vector3(0.04f, 0.88f, 1.16f), window, Vector3.zero, false);
            }
            // Roues + bogies.
            for (int i = 0; i < 4; i++)
            {
                float z = -7.5f + i * 5f;
                PrimitiveBuilder.Box(wagon, "Bogie", new Vector3(0f, 0.48f, z),
                    new Vector3(1.9f, 0.42f, 1.7f), dark, Vector3.zero, false);
                for (int sx = -1; sx <= 1; sx += 2)
                    PrimitiveBuilder.Cylinder(wagon, "Wheel", new Vector3(sx * 0.78f, 0.42f, z),
                        0.42f, 0.16f, PrimitiveBuilder.MatHex(0x39415E),
                        new Vector3(0f, 0f, 90f), false);
            }
            // Guirlande le long du toit, côté piste.
            StringLights(wagon, new Vector3(-1.30f, 3.05f, -8.8f),
                new Vector3(-1.30f, 3.05f, 8.8f), 17, 0.16f, index * 0.22f);
            // Halo chaud latéral (reflet sur le quai).
            GameObject glow = SmallSphere(wagon, "WagonGlow", new Vector3(-1.55f, 2.1f, 0f),
                new Vector3(0.8f, 2.4f, 16.5f),
                MaterialLibrary.GetTransparent(new Color(1f, 0.68f, 0.34f, 0.10f), 0.8f),
                Vector3.zero, false);
            MeshRenderer glowRenderer = glow.GetComponent<MeshRenderer>();
            if (glowRenderer != null) glowRenderer.sortingOrder = 2;
        }

        /// <summary>Locomotive de Noël : chaudière, cheminée fumante, phare doré.</summary>
        private static void TrainLoco(Transform parent, Vector3 pos)
        {
            Transform loco = PrimitiveBuilder.Group(parent, "TrainLoco", pos);
            Material red = MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(0xC1272D), 0.10f);
            Material dark = PrimitiveBuilder.MatHex(0x232B4D);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.6f);
            // Cabine + chaudière cylindrique vers -Z (sens de la course).
            PrimitiveBuilder.RoundedBox(loco, "LocoCab", new Vector3(0f, 2.05f, 4.6f),
                new Vector3(2.5f, 2.9f, 3.4f), 0.24f, red);
            PrimitiveBuilder.Box(loco, "LocoCabWindow", new Vector3(-1.27f, 2.75f, 4.6f),
                new Vector3(0.05f, 0.95f, 1.5f),
                MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFC978), 0.3f, 2.2f, 0.9f, 0.15f),
                Vector3.zero, false);
            PrimitiveBuilder.Sphere(loco, "LocoCabSnow", new Vector3(0f, 3.58f, 4.6f),
                new Vector3(2.55f, 0.36f, 3.45f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            PrimitiveBuilder.Cylinder(loco, "LocoBoiler", new Vector3(0f, 1.95f, -1.2f),
                1.02f, 8.6f, MaterialLibrary.GetGlossy(PrimitiveBuilder.Hex(0x1E4D3B), 0.08f),
                new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                PrimitiveBuilder.Torus(loco, "BoilerBand", new Vector3(0f, 1.95f, -4.2f + i * 2.6f),
                    1.04f, 0.07f, gold, Vector3.zero, false);
            PrimitiveBuilder.Cylinder(loco, "LocoChimney", new Vector3(0f, 3.35f, -4.4f),
                0.34f, 1.15f, dark);
            PrimitiveBuilder.Cone(loco, "LocoChimneyCap", new Vector3(0f, 4.05f, -4.4f),
                0.52f, 0.42f, gold, Vector3.zero, false);
            PrimitiveBuilder.Sphere(loco, "LocoDome", new Vector3(0f, 3.05f, -1.6f),
                0.78f, gold, Vector3.zero, false);
            // Chasse-neige + phare avant émissif + étoile.
            PrimitiveBuilder.Wedge(loco, "LocoPlow", new Vector3(0f, 0.55f, -6.1f),
                new Vector3(2.5f, 1.1f, 1.5f), red, new Vector3(0f, 180f, 0f));
            SmallSphere(loco, "LocoHeadlamp", new Vector3(0f, 2.15f, -5.65f), 0.52f,
                MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFE3A3), 0.1f, 2.6f, 1.2f, 0.18f),
                Vector3.zero, false);
            PrimitiveBuilder.Star(loco, "LocoStar", new Vector3(-1.30f, 2.15f, 4.6f), 0.85f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.4f),
                new Vector3(0f, -90f, 0f), false);
            // Grandes roues motrices rouges + petites roues avant.
            for (int i = 0; i < 3; i++)
            {
                float z = 1.2f + i * 2.3f;
                for (int sx = -1; sx <= 1; sx += 2)
                    PrimitiveBuilder.Cylinder(loco, "DriveWheel", new Vector3(sx * 0.85f, 0.78f, z),
                        0.78f, 0.18f, red, new Vector3(0f, 0f, 90f), false);
            }
            for (int sx = -1; sx <= 1; sx += 2)
                PrimitiveBuilder.Cylinder(loco, "FrontWheel", new Vector3(sx * 0.80f, 0.44f, -4.6f),
                    0.44f, 0.16f, dark, new Vector3(0f, 0f, 90f), false);
            PrimitiveBuilder.Box(loco, "LocoFrame", new Vector3(0f, 0.72f, -0.6f),
                new Vector3(2.1f, 0.34f, 13.6f), dark, Vector3.zero, false);
            StringLights(loco, new Vector3(-1.32f, 3.35f, 3.0f),
                new Vector3(-1.32f, 3.35f, 6.2f), 7, 0.18f, 0.45f);
            // Fumée douce de cheminée (particules locales, préchauffées).
            AddParticles(loco, "LocoSmoke", new Color(0.95f, 0.97f, 1f, 0.42f),
                new Vector3(0.25f, 1.55f, 0.85f), 7f, 0.42f, 0.95f, 3.2f, 26, 0.30f,
                new Vector3(0f, 4.35f, -4.4f), new Vector3(0.55f, 0.4f, 0.55f));
        }

        /// <summary>Tour d'horloge de gare : cadran lumineux, aiguilles animées.</summary>
        private static void ClockTower(Transform parent, Vector3 pos, int side, float scale)
        {
            Transform tower = PrimitiveBuilder.Group(parent, "ClockTower", pos,
                new Vector3(0f, side * 90f, 0f));
            tower.localScale = Vector3.one * scale;
            Material brick = PrimitiveBuilder.MatHex(0x9A4A3A);
            Material cream = PrimitiveBuilder.Mat(PrimitiveBuilder.Hex(0xFFF3D6));
            Material snow = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            PrimitiveBuilder.Box(tower, "TowerBody", new Vector3(0f, 2.6f, 0f),
                new Vector3(2.3f, 5.2f, 2.3f), brick);
            for (int i = 0; i < 3; i++)
                PrimitiveBuilder.Box(tower, "TowerWindow", new Vector3(0f, 1.2f + i * 1.35f, -1.17f),
                    new Vector3(0.55f, 0.85f, 0.06f),
                    MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFBE62), i * 0.25f, 2.1f, 0.9f, 0.15f),
                    Vector3.zero, false);
            PrimitiveBuilder.Box(tower, "TowerCornice", new Vector3(0f, 5.32f, 0f),
                new Vector3(2.65f, 0.28f, 2.65f), cream);
            // Cadran face piste (-Z local) + aiguilles animées.
            PrimitiveBuilder.Cylinder(tower, "ClockFace", new Vector3(0f, 4.35f, -1.20f),
                0.82f, 0.10f,
                MaterialLibrary.GetPulsing(PrimitiveBuilder.Hex(0xFFF6DC), 0.05f, 1.55f, 0.7f, 0.10f),
                new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Torus(tower, "ClockRim", new Vector3(0f, 4.35f, -1.26f),
                0.82f, 0.09f, MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.7f),
                Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                SmallSphere(tower, "ClockDot",
                    new Vector3(Mathf.Sin(a) * 0.64f, 4.35f + Mathf.Cos(a) * 0.64f, -1.27f),
                    0.11f, PrimitiveBuilder.MatHex(0x7C2D3E), Vector3.zero, false);
            }
            Transform minute = PrimitiveBuilder.Group(tower, "Anim_ClockMinute",
                new Vector3(0f, 4.35f, -1.29f));
            PrimitiveBuilder.Box(minute, "MinuteHand", new Vector3(0f, 0.30f, 0f),
                new Vector3(0.07f, 0.62f, 0.03f), PrimitiveBuilder.MatHex(0x232B4D),
                Vector3.zero, false);
            RegisterAnim(minute, EnvironmentAnimMode.ClockMinute, 0f, 1f, 1f);
            Transform hour = PrimitiveBuilder.Group(tower, "Anim_ClockHour",
                new Vector3(0f, 4.35f, -1.28f));
            PrimitiveBuilder.Box(hour, "HourHand", new Vector3(0f, 0.20f, 0f),
                new Vector3(0.10f, 0.42f, 0.03f), PrimitiveBuilder.MatHex(0x7C2D3E),
                Vector3.zero, false);
            RegisterAnim(hour, EnvironmentAnimMode.ClockHour, 0f, 1f, 1f);
            // Toit pointu enneigé + étoile.
            PrimitiveBuilder.Cone(tower, "TowerRoof", new Vector3(0f, 6.45f, 0f),
                1.85f, 2.1f, PrimitiveBuilder.MatHex(0x2B4A7A));
            PrimitiveBuilder.Cone(tower, "TowerRoofSnow", new Vector3(0f, 6.85f, 0f),
                1.25f, 1.45f, snow, Vector3.zero, false);
            PrimitiveBuilder.Star(tower, "TowerStar", new Vector3(0f, 7.85f, 0f), 0.55f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.5f));
            PrimitiveBuilder.Sphere(tower, "TowerSnowBase", new Vector3(0f, 0.02f, -0.6f),
                new Vector3(3.0f, 0.36f, 2.2f), snow, Vector3.zero, false);
        }

        // =====================================================================
        // PONT SUR LAC GELÉ — garde-corps dorés, icebergs, brume, reflets
        // =====================================================================
        private static void BuildLakeBridgeZone(Transform t, int index, System.Random rng)
        {
            // Surface du lac réfléchissante de chaque côté, plus bas que le pont.
            Material lakeIce = MaterialLibrary.GetSurface(
                PrimitiveBuilder.Hex(0x4E96CC), 0.96f, 0f, 0.06f);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(t, "LakeSurface", new Vector3(side * 11.5f, -0.07f, 0f),
                    new Vector3(15f, 0.18f, SegmentLength), lakeIce, Vector3.zero, false);
                // Flaques de reflet doré sur le lac (lampadaires/château).
                for (int i = 0; i < 3; i++)
                {
                    GameObject refl = PrimitiveBuilder.Disc(t, "LakeReflection",
                        new Vector3(side * (6.5f + i * 2.6f), 0.035f, -6f + i * 6f + (index % 2)),
                        1.5f + i * 0.4f, 0.02f,
                        MaterialLibrary.GetTransparent(
                            new Color(1f, 0.72f, 0.38f, 0.15f), 0.6f));
                    MeshRenderer mr = refl.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 1;
                }
                // Garde-corps du pont : poteaux dorés, lisse de glace, guirlande.
                for (int i = 0; i < 5; i++)
                {
                    float z = -8f + i * 4f;
                    PrimitiveBuilder.Cylinder(t, "BridgePost",
                        new Vector3(side * 4.42f, 0.55f, z), 0.09f, 1.10f,
                        MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.45f),
                        Vector3.zero, false);
                    SmallSphere(t, "BridgePostOrb", new Vector3(side * 4.42f, 1.20f, z), 0.20f,
                        MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, i * 0.16f, 1.9f),
                        Vector3.zero, false);
                }
                PrimitiveBuilder.Cylinder(t, "BridgeRail", new Vector3(side * 4.42f, 1.02f, 0f),
                    0.07f, SegmentLength,
                    MaterialLibrary.GetIceTransparent(new Color(0.65f, 0.90f, 1f, 0.85f), 0.45f),
                    new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Cylinder(t, "BridgeRailLow", new Vector3(side * 4.42f, 0.55f, 0f),
                    0.045f, SegmentLength,
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.4f),
                    new Vector3(90f, 0f, 0f), false);
                StringLights(t, new Vector3(side * 4.42f, 0.95f, -8f),
                    new Vector3(side * 4.42f, 0.95f, 8f), 13, 0.12f, side > 0 ? 0.5f : 0f);
                // Arches de soutien visibles sous le tablier.
                for (int i = 0; i < 2; i++)
                {
                    PrimitiveBuilder.Torus(t, "BridgeArch",
                        new Vector3(side * 5.1f, -1.15f, -5f + i * 10f), 2.6f, 0.34f,
                        MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x7FD4F2), 0.28f),
                        new Vector3(0f, 90f, 0f), false);
                }
                // Icebergs et cristaux émergeant du lac.
                Iceberg(t, new Vector3(side * 8.6f, 0.0f, index % 2 == 0 ? -4f : 5f),
                    1.15f, rng);
                Iceberg(t, new Vector3(side * 12.4f, 0.0f, index % 2 == 0 ? 6.5f : -6.5f),
                    1.65f, rng);
                IceCrystals(t, new Vector3(side * 6.4f, 0.02f, index % 2 == 0 ? 7.8f : -7.8f), rng);
                // Crêtes de pression + fissures claires sur la glace du lac.
                for (int i = 0; i < 4; i++)
                {
                    float cz = -7.5f + i * 5f + (index % 2) * 1.4f;
                    PrimitiveBuilder.Cone(t, "PressureRidge",
                        new Vector3(side * (6.3f + (i % 2) * 2.2f), 0.22f, cz),
                        0.42f, 0.72f,
                        MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0xBDEFFF), 0.35f),
                        new Vector3(0f, i * 37f, side * 14f), false);
                    PrimitiveBuilder.Box(t, "LakeCrack",
                        new Vector3(side * 7.6f, 0.045f, cz + 1.8f),
                        new Vector3(2.6f, 0.03f, 0.09f),
                        MaterialLibrary.Get(PrimitiveBuilder.Hex(0xEAF6FF), 0.55f),
                        new Vector3(0f, side * (18f + i * 11f), 0f), false);
                }
                // Nappes de brume basse sur le lac.
                for (int i = 0; i < 2; i++)
                {
                    GameObject mist = SmallSphere(t, "LakeMist",
                        new Vector3(side * (7.5f + i * 3.5f), 0.28f, -4f + i * 9f),
                        new Vector3(4.6f, 0.55f, 2.6f),
                        MaterialLibrary.GetTransparent(new Color(0.85f, 0.92f, 1f, 0.16f), 0.25f),
                        Vector3.zero, false);
                    MeshRenderer mr = mist.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 3;
                }
            }
            if (index == 2)
            {
                // Arche de pont monumentale au milieu du lac.
                GarlandArch(t, 0f);
                MiniSnowman(t, new Vector3(-5.1f, 0f, 4.6f), 0.85f);
            }
            FallenDetails(t, index + 3, rng);
        }

        private static void Iceberg(Transform parent, Vector3 pos, float scale, System.Random rng)
        {
            Transform berg = PrimitiveBuilder.Group(parent, "Iceberg", pos,
                new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            berg.localScale = Vector3.one * scale;
            Material ice = MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x9FD8F2), 0.30f);
            Material iceDark = MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x5FA8D8), 0.20f);
            PrimitiveBuilder.Cone(berg, "BergMain", new Vector3(0f, 0.85f, 0f), 1.35f, 2.3f, ice);
            PrimitiveBuilder.Cone(berg, "BergSide", new Vector3(0.95f, 0.55f, 0.35f),
                0.85f, 1.5f, iceDark, new Vector3(0f, 0f, -12f), false);
            PrimitiveBuilder.Cone(berg, "BergSide2", new Vector3(-0.85f, 0.42f, -0.30f),
                0.65f, 1.15f, ice, new Vector3(6f, 0f, 10f), false);
            PrimitiveBuilder.Sphere(berg, "BergSnow", new Vector3(0f, 1.72f, 0f),
                new Vector3(0.95f, 0.42f, 0.95f), PrimitiveBuilder.Mat(DesignSystem.SoftWhite),
                Vector3.zero, false);
            PrimitiveBuilder.Disc(berg, "BergFoam", new Vector3(0f, 0.06f, 0f), 1.75f, 0.05f,
                MaterialLibrary.GetTransparent(new Color(0.92f, 0.97f, 1f, 0.55f), 0.30f));
        }

        // =====================================================================
        // TUNNEL DE GLACE — arceaux translucides, glaçons, guirlandes
        // Ouverture rayon 5 : caméra (y 4,35) et joueur passent sans occlusion.
        // =====================================================================
        private static void BuildIceTunnelZone(Transform t, int index, System.Random rng)
        {
            Material ribIce = MaterialLibrary.GetIceTransparent(
                new Color(0.52f, 0.84f, 1f, 0.62f), 0.50f);
            Material wallGlass = MaterialLibrary.GetFrostedGlass(
                new Color(0.55f, 0.82f, 1f, 0.34f), 0.30f);
            // Parois latérales de verre givré (panneaux entre arceaux).
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = -7.5f + i * 5f;
                    GameObject panel = PrimitiveBuilder.Box(t, "TunnelWall",
                        new Vector3(side * 5.35f, 1.65f, z),
                        new Vector3(0.16f, 3.3f, 4.55f), wallGlass, Vector3.zero, false);
                    MeshRenderer mr = panel.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 2;
                }
                // Socle de glace sculpté + cristaux lumineux au pied.
                PrimitiveBuilder.Sphere(t, "TunnelBase", new Vector3(side * 5.15f, 0.02f, 0f),
                    new Vector3(1.15f, 0.55f, 19.4f),
                    MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x8FC9F0), 0.22f),
                    Vector3.zero, false);
                IceCrystals(t, new Vector3(side * 4.85f, 0f, -5f), rng);
                IceCrystals(t, new Vector3(side * 4.85f, 0f, 5f), rng);
                // Flaques de lumière cyan au sol du tunnel.
                for (int i = 0; i < 2; i++)
                {
                    GameObject pool = PrimitiveBuilder.Disc(t, "TunnelPool",
                        new Vector3(side * 3.4f, 0.02f, -5f + i * 10f), 1.7f, 0.012f,
                        MaterialLibrary.GetTransparent(new Color(0.40f, 0.85f, 1f, 0.20f), 0.7f));
                    MeshRenderer mr = pool.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 1;
                }
            }
            // Arceaux de glace tous les 5 m + glaçons + guirlande sommitale.
            for (int i = 0; i < 4; i++)
            {
                float z = -7.5f + i * 5f;
                GameObject rib = PrimitiveBuilder.Torus(t, "TunnelRib",
                    new Vector3(0f, 0.15f, z), 5.05f, 0.30f, ribIce, Vector3.zero, false);
                MeshRenderer ribRenderer = rib.GetComponent<MeshRenderer>();
                if (ribRenderer != null) ribRenderer.sortingOrder = 2;
                // Anneau doré intérieur fin (reflet chaud dans le froid).
                PrimitiveBuilder.Torus(t, "TunnelRibGold", new Vector3(0f, 0.15f, z),
                    4.78f, 0.055f,
                    MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, i * 0.2f, 1.7f, 1.8f, 0.35f),
                    Vector3.zero, false);
                // Glaçons suspendus à l'arceau (hors trajectoire centrale basse).
                for (int k = 0; k < 5; k++)
                {
                    float a = Mathf.Lerp(0.55f, Mathf.PI - 0.55f, k / 4f);
                    float x = Mathf.Cos(a) * 4.72f;
                    float y = 0.15f + Mathf.Sin(a) * 4.72f;
                    PrimitiveBuilder.Cone(t, "TunnelIcicle", new Vector3(x, y - 0.28f, z),
                        0.075f, 0.55f + (k % 2) * 0.25f,
                        MaterialLibrary.GetIceTransparent(new Color(0.80f, 0.94f, 1f, 0.85f), 0.45f),
                        new Vector3(0f, 0f, 180f), false);
                }
                SmallSphere(t, "TunnelRibOrb", new Vector3(0f, 5.42f, z), 0.30f,
                    MaterialLibrary.GetPulsing(DesignSystem.ElectricCyan, i * 0.25f, 2.1f),
                    Vector3.zero, false);
            }
            // Guirlandes longitudinales reliant les arceaux (plafond latéral).
            for (int side = -1; side <= 1; side += 2)
            {
                StringLights(t, new Vector3(side * 3.55f, 4.05f, -7.5f),
                    new Vector3(side * 3.55f, 4.05f, 7.5f), 15, 0.10f, side > 0 ? 0.4f : 0f);
                StringLights(t, new Vector3(side * 4.85f, 2.55f, -7.5f),
                    new Vector3(side * 4.85f, 2.55f, 7.5f), 13, 0.10f, side > 0 ? 0.65f : 0.2f);
            }
            if (index == 2)
            {
                // Cristal géant flottant animé au centre du tunnel (haut).
                Transform crystal = PrimitiveBuilder.Group(t, "Anim_FloatingCrystal",
                    new Vector3(0f, 4.35f, 0f));
                PrimitiveBuilder.Cone(crystal, "FloatCrystalTop", new Vector3(0f, 0.42f, 0f),
                    0.34f, 0.95f,
                    MaterialLibrary.GetIceTransparent(new Color(0.60f, 0.90f, 1f, 0.88f), 0.75f),
                    Vector3.zero, false);
                PrimitiveBuilder.Cone(crystal, "FloatCrystalBottom", new Vector3(0f, -0.42f, 0f),
                    0.34f, 0.95f,
                    MaterialLibrary.GetIceTransparent(new Color(0.45f, 0.80f, 1f, 0.88f), 0.75f),
                    new Vector3(0f, 0f, 180f), false);
                SmallSphere(crystal, "FloatCrystalCore", Vector3.zero, 0.34f,
                    MaterialLibrary.GetPulsing(DesignSystem.ElectricCyan, 0.2f, 2.4f),
                    Vector3.zero, false);
                RegisterAnim(crystal, EnvironmentAnimMode.BobY, 0f, 1.4f, 0.9f);
            }
            FallenDetails(t, index + 4, rng);
        }

        // =====================================================================
        // ABORDS DU CHÂTEAU — piliers de glace, bannières, jardin de cristaux
        // =====================================================================
        private static void BuildCastleZone(Transform t, int index, System.Random rng)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // Rangée de piliers de glace (référence) + bannières entre eux.
                for (int i = 0; i < 3; i++)
                {
                    float z = -7.5f + i * 7.5f;
                    IcePillar(t, new Vector3(side * 5.15f, 0f, z), 2.55f + (i % 2) * 0.45f);
                }
                StringLights(t, new Vector3(side * 5.15f, 3.05f, -7.5f),
                    new Vector3(side * 5.15f, 3.05f, 7.5f), 15, 0.14f, side > 0 ? 0.45f : 0f);
                // Mur d'enceinte de glace bas + créneaux dorés.
                PrimitiveBuilder.Box(t, "CastleWall", new Vector3(side * 8.6f, 0.85f, 0f),
                    new Vector3(0.85f, 1.7f, SegmentLength),
                    MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x6FB6E4), 0.24f),
                    Vector3.zero, false);
                for (int i = 0; i < 6; i++)
                {
                    PrimitiveBuilder.Box(t, "CastleCrenel",
                        new Vector3(side * 8.6f, 1.95f, -8.3f + i * 3.33f),
                        new Vector3(0.95f, 0.55f, 1.15f),
                        MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x9FD8F2), 0.30f),
                        Vector3.zero, false);
                    SmallSphere(t, "CastleWallOrb",
                        new Vector3(side * 8.6f, 2.42f, -8.3f + i * 3.33f), 0.24f,
                        MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, i * 0.15f, 1.85f),
                        Vector3.zero, false);
                }
                for (int i = 0; i < 3; i++)
                {
                    float bz = -6.6f + i * 6.6f;
                    PrimitiveBuilder.Box(t, "CastleButtress",
                        new Vector3(side * 7.95f, 0.95f, bz),
                        new Vector3(0.62f, 1.95f, 0.85f),
                        MaterialLibrary.GetIce(PrimitiveBuilder.Hex(0x3E8FC4), 0.22f),
                        new Vector3(0f, 0f, side * 8f), false);
                    Flag3D(t, new Vector3(side * 8.15f, 2.55f, bz + 1.6f), side,
                        0.95f, 0.58f, MaterialLibrary.GetBanner(),
                        PrimitiveBuilder.MatHex(0x8F1224));
                }
                IceCrystals(t, new Vector3(side * 6.7f, 0f, index % 2 == 0 ? 3.8f : -3.8f), rng);
                PineTree(t, new Vector3(side * 7.4f, 0f, index % 2 == 0 ? -6.8f : 6.8f),
                    1.25f, true, rng);
            }
            if (index == 2)
            {
                // Grande arche d'honneur + bonhommes gardes qui saluent.
                GarlandArch(t, 1.5f);
                WavingSnowman(t, new Vector3(-5.0f, 0f, -2.5f), -1);
                WavingSnowman(t, new Vector3(5.0f, 0f, -2.5f), 1);
            }
            GiftPile(t, new Vector3(-5.3f, 0f, 6.2f), 1.0f, rng);
            GiftPile(t, new Vector3(5.3f, 0f, -6.2f), 0.9f, rng);
            FallenDetails(t, index + 5, rng);
        }

        /// <summary>Bonhomme de neige garde qui salue (bras animé).</summary>
        private static void WavingSnowman(Transform parent, Vector3 pos, int side)
        {
            Transform snowman = PrimitiveBuilder.Group(parent, "WavingSnowman", pos,
                new Vector3(0f, side * -30f, 0f));
            Material white = PrimitiveBuilder.Mat(DesignSystem.SoftWhite);
            PrimitiveBuilder.Sphere(snowman, "GuardBase", new Vector3(0f, 0.48f, 0f),
                new Vector3(1.05f, 0.92f, 0.92f), white);
            PrimitiveBuilder.Sphere(snowman, "GuardHead", new Vector3(0f, 1.28f, 0f), 0.72f, white);
            PrimitiveBuilder.Cone(snowman, "GuardCarrot", new Vector3(0f, 1.24f, -0.46f),
                0.085f, 0.46f, PrimitiveBuilder.MatHex(0xF97316),
                new Vector3(-90f, 0f, 0f), false);
            PrimitiveBuilder.Torus(snowman, "GuardScarf", new Vector3(0f, 0.98f, 0f),
                0.33f, 0.10f, PrimitiveBuilder.MatHex(0xD62839), new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Cylinder(snowman, "GuardHat", new Vector3(0f, 1.72f, 0f),
                0.24f, 0.42f, PrimitiveBuilder.MatHex(0x192B54));
            PrimitiveBuilder.Disc(snowman, "GuardHatBrim", new Vector3(0f, 1.55f, 0f),
                0.36f, 0.05f, PrimitiveBuilder.MatHex(0x192B54));
            SmallSphere(snowman, "GuardHatOrb", new Vector3(0f, 1.98f, 0f), 0.16f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.0f), Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                SmallSphere(snowman, "GuardEye", new Vector3(sx * 0.13f, 1.38f, -0.32f), 0.075f,
                    PrimitiveBuilder.MatHex(0x1F2937), Vector3.zero, false);
                SmallSphere(snowman, "GuardCheek", new Vector3(sx * 0.24f, 1.17f, -0.29f),
                    new Vector3(0.16f, 0.11f, 0.07f),
                    MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF9FB2), 0.4f), Vector3.zero, false);
            }
            // Bras fixe + bras qui salue (pivot épaule).
            PrimitiveBuilder.Cylinder(snowman, "GuardArmFixed", new Vector3(-side * 0.62f, 0.88f, 0f),
                0.042f, 0.72f, PrimitiveBuilder.MatHex(0x5C3D24),
                new Vector3(0f, 0f, -side * 58f), false);
            Transform armPivot = PrimitiveBuilder.Group(snowman, "Anim_SnowmanArm",
                new Vector3(side * 0.42f, 1.02f, 0f));
            PrimitiveBuilder.Cylinder(armPivot, "GuardArmWave", new Vector3(side * 0.30f, 0.22f, 0f),
                0.042f, 0.78f, PrimitiveBuilder.MatHex(0x5C3D24),
                new Vector3(0f, 0f, side * -52f), false);
            RegisterAnim(armPivot, EnvironmentAnimMode.WaveArm, side > 0 ? 1.2f : 0f, 1f, 1f);
            PrimitiveBuilder.Sphere(snowman, "GuardSnowBase", new Vector3(0f, 0.02f, 0f),
                new Vector3(1.35f, 0.28f, 1.15f), white, Vector3.zero, false);
        }

        // =====================================================================
        // TOUCHE MÉTROPOLE NÉON (Zia) — tours, enseignes, piste mouillée
        // =====================================================================
        private static void BuildNeonZone(Transform t, int index, System.Random rng)
        {
            string[] signs = { "NEON", "ELARUSH", "HOTEL", "CLUB", "RAMEN", "24H", "RUN", "BAR" };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -7f + i * 7f + (float)rng.NextDouble() * 1.2f;
                    float height = 6.0f + (float)rng.NextDouble() * 5.0f;
                    NeonBuilding(t, new Vector3(side * 8.4f, 0f, z), side, height, rng);
                }
                // Enseigne verticale lumineuse près de la piste.
                Transform sign = PrimitiveBuilder.Group(t, "NeonSign",
                    new Vector3(side * 5.1f, 0f, index % 2 == 0 ? 0f : -6f),
                    new Vector3(0f, side * 90f, 0f));
                Color signColor = side < 0 ? DesignSystem.Hex(0xFF4FD8) : DesignSystem.ElectricCyan;
                PrimitiveBuilder.Cylinder(sign, "SignPost", new Vector3(0f, 1.6f, 0f),
                    0.07f, 3.2f, PrimitiveBuilder.MatHex(0x1B2340));
                PrimitiveBuilder.Box(sign, "SignBoard", new Vector3(0f, 3.55f, 0f),
                    new Vector3(2.1f, 0.85f, 0.10f), PrimitiveBuilder.MatHex(0x12082E));
                PrimitiveBuilder.Box(sign, "SignGlow", new Vector3(0f, 3.55f, -0.06f),
                    new Vector3(2.16f, 0.91f, 0.03f),
                    MaterialLibrary.GetPulsing(signColor, side > 0 ? 0.6f : 0.1f, 1.65f, 2.4f, 0.38f),
                    Vector3.zero, false);
                PrimitiveBuilder.Label(sign, "SignText", new Vector3(0f, 3.55f, -0.11f),
                    signs[(index * 2 + (side < 0 ? 0 : 1)) % signs.Length], signColor, 0.46f);
                // Lampadaire néon cyan/magenta.
                for (int i = 0; i < 2; i++)
                {
                    Transform lamp = PrimitiveBuilder.Group(t, "NeonLamp",
                        new Vector3(side * 4.55f, 0f, -5f + i * 10f));
                    PrimitiveBuilder.Cylinder(lamp, "Pole", new Vector3(0f, 1.85f, 0f),
                        0.06f, 3.7f, PrimitiveBuilder.MatHex(0x1B2340));
                    PrimitiveBuilder.Box(lamp, "LampHead", new Vector3(-side * 0.38f, 3.72f, 0f),
                        new Vector3(0.95f, 0.11f, 0.24f),
                        MaterialLibrary.GetPulsing(
                            i % 2 == 0 ? DesignSystem.ElectricCyan : DesignSystem.Hex(0xFF4FD8),
                            i * 0.3f, 2.0f, 2.2f, 0.30f), Vector3.zero, false);
                    GameObject halo = SmallSphere(lamp, "NeonHalo",
                        new Vector3(-side * 0.38f, 3.65f, 0f), 1.15f,
                        MaterialLibrary.GetTransparent(
                            i % 2 == 0 ? new Color(0.35f, 0.80f, 1f, 0.14f)
                                       : new Color(1f, 0.40f, 0.85f, 0.14f), 0.9f),
                        Vector3.zero, false);
                    MeshRenderer mr = halo.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 2;
                }
                for (int i = 0; i < 2; i++)
                {
                    GameObject puddle = PrimitiveBuilder.Disc(t, "NeonZonePuddle",
                        new Vector3(side * 5.4f, 0.02f, -4f + i * 8f), 1.15f, 0.015f,
                        MaterialLibrary.GetTransparent(i % 2 == 0
                            ? new Color(0.30f, 0.80f, 1f, 0.26f)
                            : new Color(1f, 0.35f, 0.85f, 0.22f), 0.85f));
                    MeshRenderer puddleRenderer = puddle.GetComponent<MeshRenderer>();
                    if (puddleRenderer != null) puddleRenderer.sortingOrder = 1;
                }
                // Sapin de Noël néon : rappel FROST RUN dans la métropole.
                PineTree(t, new Vector3(side * 5.9f, 0f, side > 0 ? 7.8f : -7.8f), 0.95f, true, rng);
            }
            if (index == 2)
            {
                // Passerelle néon au-dessus de la piste.
                Transform bridge = PrimitiveBuilder.Group(t, "NeonBridge", new Vector3(0f, 0f, 1f));
                for (int side = -1; side <= 1; side += 2)
                {
                    PrimitiveBuilder.Box(bridge, "BridgePillar", new Vector3(side * 4.55f, 2.3f, 0f),
                        new Vector3(0.48f, 4.6f, 0.48f), PrimitiveBuilder.MatHex(0x1B2340));
                    PrimitiveBuilder.Box(bridge, "PillarGlow", new Vector3(side * 4.55f, 2.3f, -0.26f),
                        new Vector3(0.13f, 4.4f, 0.04f),
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF4FD8), 0.2f, 1.9f),
                        Vector3.zero, false);
                }
                PrimitiveBuilder.Box(bridge, "BridgeDeck", new Vector3(0f, 4.75f, 0f),
                    new Vector3(9.7f, 0.36f, 1.6f), PrimitiveBuilder.MatHex(0x232B4D));
                PrimitiveBuilder.Box(bridge, "BridgeGlow", new Vector3(0f, 4.52f, -0.62f),
                    new Vector3(9.7f, 0.10f, 0.06f),
                    MaterialLibrary.GetPulsing(DesignSystem.ElectricCyan, 0.7f, 2.1f),
                    Vector3.zero, false);
                PrimitiveBuilder.Label(bridge, "BridgeText", new Vector3(0f, 4.78f, -0.86f),
                    "ELARUSH", DesignSystem.ElectricCyan, 0.38f);
                StringLights(bridge, new Vector3(-4.55f, 4.35f, -0.85f),
                    new Vector3(4.55f, 4.35f, -0.85f), 13, 0.30f, 0.15f);
            }
        }

        // =====================================================================
        // TOUCHE JUNGLE MYSTÉRIEUSE (Kai) — temple, cascade, lianes, torches
        // =====================================================================
        private static void BuildJungleZone(Transform t, int index, System.Random rng)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                JungleTree(t, new Vector3(side * 5.9f, 0f, -7f), 1.05f, rng);
                JungleTree(t, new Vector3(side * 6.5f, 0f, 3f), 1.30f, rng);
                JungleTree(t, new Vector3(side * 9.2f, 0f, -1.5f), 1.65f, rng);
                JungleTree(t, new Vector3(side * 8.8f, 0f, 8f), 1.45f, rng);
                for (int i = 0; i < 4; i++)
                {
                    float z = -8f + i * 5f + (float)rng.NextDouble() * 2f;
                    PrimitiveBuilder.Sphere(t, "Bush", new Vector3(side * 4.85f, 0.28f, z),
                        new Vector3(1.05f, 0.65f, 0.90f), PrimitiveBuilder.MatHex(0x2F6B3A),
                        Vector3.zero, false);
                    Flower3D(t, new Vector3(side * 4.60f, 0.04f, z - 0.2f), 0.82f,
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF4FD8), i * 0.17f, 1.8f),
                        MaterialLibrary.Get(DesignSystem.PremiumGold, 1.25f), i * 0.9f + side);
                }
                FernCluster(t, new Vector3(side * 4.80f, 0f, -1.2f), 1.0f, side * 0.8f);
                BushCluster(t, new Vector3(side * 5.6f, 0f, 6.8f), 1.05f,
                    0x1E5B34, 0x37D995, side * 1.3f);
                // Torches dorées à flamme pulsante + halo.
                for (int i = 0; i < 2; i++)
                {
                    Transform torch = PrimitiveBuilder.Group(t, "Torch",
                        new Vector3(side * 4.50f, 0f, -5f + i * 10f));
                    PrimitiveBuilder.Cylinder(torch, "TorchPost", new Vector3(0f, 0.95f, 0f),
                        0.07f, 1.9f, MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)));
                    Transform flame = PrimitiveBuilder.Group(torch, "Anim_TorchFlame",
                        new Vector3(0f, 2.12f, 0f));
                    PrimitiveBuilder.Cone(flame, "Flame", Vector3.zero, 0.21f, 0.58f,
                        MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFF9F1C),
                            i * 0.35f, 2.3f, 5.2f, 0.45f), Vector3.zero, false);
                    RegisterAnim(flame, EnvironmentAnimMode.PulseScale, i * 1.3f, 1f, 1.6f);
                    GameObject halo = SmallSphere(torch, "FlameHalo", new Vector3(0f, 2.12f, 0f),
                        0.92f, MaterialLibrary.GetTransparent(
                            new Color(1f, 0.65f, 0.25f, 0.14f), 0.9f), Vector3.zero, false);
                    MeshRenderer mr = halo.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 2;
                }
                // Sapin de Noël incongru : identité FROST RUN conservée.
                if (index == 2)
                    PineTree(t, new Vector3(side * 6.0f, 0f, side > 0 ? -3.5f : 6.5f),
                        1.0f, true, rng);
            }
            switch (index)
            {
                case 0:
                    JungleTemple(t, new Vector3(-8.4f, 0f, 0f), -1);
                    break;
                case 1:
                {
                    Transform arch = PrimitiveBuilder.Group(t, "VineArch", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                        PrimitiveBuilder.Cylinder(arch, "ArchTrunk",
                            new Vector3(side * 4.45f, 2.1f, 0f), 0.23f, 4.2f,
                            MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x6B4423)));
                    PrimitiveBuilder.Cylinder(arch, "ArchVine", new Vector3(0f, 4.25f, 0f),
                        0.21f, 9.1f, PrimitiveBuilder.MatHex(0x2F6B3A),
                        new Vector3(0f, 0f, 90f));
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -3.6f + i * 0.9f;
                        SmallSphere(arch, "ArchLeaf", new Vector3(x, 4.25f, 0f), 0.58f,
                            PrimitiveBuilder.MatHex(i % 2 == 0 ? 0x2F9E44 : 0x37D995),
                            Vector3.zero, false);
                        PrimitiveBuilder.Cylinder(arch, "HangingVine",
                            new Vector3(x, 3.72f, -0.1f), 0.035f, 0.78f,
                            PrimitiveBuilder.MatHex(0x2F6B3A), Vector3.zero, false);
                        SmallSphere(arch, "ArchGlowFruit", new Vector3(x, 3.30f, -0.1f), 0.14f,
                            MaterialLibrary.GetPulsing(DesignSystem.PremiumGold, i * 0.14f, 1.9f),
                            Vector3.zero, false);
                    }
                    break;
                }
                case 2:
                    JungleWaterfall(t, new Vector3(8.6f, 0f, -2f), 1);
                    JungleTemple(t, new Vector3(-8.8f, 0f, 5f), -1);
                    break;
                case 3:
                    JungleTemple(t, new Vector3(8.4f, 0f, 2f), 1);
                    JungleWaterfall(t, new Vector3(-8.6f, 0f, -5f), -1);
                    break;
                default:
                    GarlandArch(t, 0f);
                    break;
            }
        }

        // =====================================================================
        // TOUCHE DÉSERT DORÉ / CANDY (Amira) — dunes, pyramides, cannes
        // =====================================================================
        private static void BuildDesertZone(Transform t, int index, System.Random rng)
        {
            Material sand = PrimitiveBuilder.MatHex(0xE7B958);
            Material sandDark = PrimitiveBuilder.MatHex(0xD9A44A);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -7.5f + i * 7f + (float)rng.NextDouble() * 2f;
                    PrimitiveBuilder.Sphere(t, "Dune",
                        new Vector3(side * (7.8f + i * 1.7f), -0.55f, z),
                        new Vector3(5.6f, 1.95f, 4.3f), i % 2 == 0 ? sand : sandDark,
                        Vector3.zero, false);
                }
                PalmTree(t, new Vector3(side * 5.5f, 0f, index % 2 == 0 ? -4f : 5f), 1.05f, rng);
                PalmTree(t, new Vector3(side * 7.2f, 0f, index % 2 == 0 ? 6.5f : -6.5f), 0.9f, rng);
                // Canne en sucre géante décorative (candy).
                CandyCane(t, new Vector3(side * 5.0f, 0f, side > 0 ? 1.5f : -1.5f), side, 1.5f);
                Cactus(t, new Vector3(side * 6.1f, 0f, index % 2 == 0 ? 1.8f : -2.4f),
                    0.95f, side);
                Rock3D(t, new Vector3(side * 5.0f, 0f, index % 2 == 0 ? -6.2f : 6.4f),
                    new Vector3(1.2f, 0.9f, 1.05f),
                    MaterialLibrary.GetStone(PrimitiveBuilder.Hex(0xC98F3D)),
                    MaterialLibrary.GetSand(PrimitiveBuilder.Hex(0xF0BE68)), side * 2.1f);
                // Lanterne dorée de piste.
                Transform lantern = PrimitiveBuilder.Group(t, "DesertLantern",
                    new Vector3(side * 4.50f, 0f, index % 2 == 0 ? 4f : -4f));
                PrimitiveBuilder.Cylinder(lantern, "Post", new Vector3(0f, 1.15f, 0f),
                    0.06f, 2.3f, MaterialLibrary.GetWood(PrimitiveBuilder.Hex(0x8B5E34)));
                PrimitiveBuilder.Box(lantern, "LanternGlass", new Vector3(0f, 2.52f, 0f),
                    new Vector3(0.32f, 0.42f, 0.32f),
                    MaterialLibrary.GetPulsing(DesignSystem.Hex(0xFFD9A0), side > 0 ? 0.5f : 0f,
                        2.15f, 1.5f, 0.20f), Vector3.zero, false);
                PrimitiveBuilder.Pyramid(lantern, "LanternCap", new Vector3(0f, 2.90f, 0f),
                    new Vector3(0.55f, 0.36f, 0.55f),
                    MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.55f));
                GameObject halo = SmallSphere(lantern, "LanternHalo", new Vector3(0f, 2.52f, 0f),
                    1.05f, MaterialLibrary.GetTransparent(
                        new Color(1f, 0.78f, 0.42f, 0.15f), 0.9f), Vector3.zero, false);
                MeshRenderer mr = halo.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 2;
            }
            switch (index)
            {
                case 0:
                    PyramidProp(t, new Vector3(-10.8f, 0f, -2f), 5.4f);
                    PyramidProp(t, new Vector3(11.2f, 0f, 5f), 4.0f);
                    break;
                case 1:
                {
                    Transform arch = PrimitiveBuilder.Group(t, "StoneArch", new Vector3(0f, 0f, 0f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PrimitiveBuilder.Box(arch, "ArchPillar", new Vector3(side * 4.5f, 2.2f, 0f),
                            new Vector3(0.68f, 4.4f, 0.68f), PrimitiveBuilder.MatHex(0xC9A86A));
                        PrimitiveBuilder.Pyramid(arch, "ArchCap", new Vector3(side * 4.5f, 4.75f, 0f),
                            new Vector3(0.98f, 0.72f, 0.98f),
                            MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.65f));
                    }
                    PrimitiveBuilder.Box(arch, "ArchLintel", new Vector3(0f, 4.55f, 0f),
                        new Vector3(9.8f, 0.64f, 0.74f), PrimitiveBuilder.MatHex(0xC9A86A));
                    PrimitiveBuilder.Star(arch, "ArchStar", new Vector3(0f, 4.55f, -0.44f), 0.58f,
                        MaterialLibrary.GetMetallic(DesignSystem.Hex(0x14B8A6), 0.85f));
                    StringLights(arch, new Vector3(-4.5f, 4.15f, -0.45f),
                        new Vector3(4.5f, 4.15f, -0.45f), 13, 0.32f, 0.25f);
                    break;
                }
                case 2:
                    // Oasis turquoise + palmiers + sapin de Noël sur le sable.
                    PrimitiveBuilder.Disc(t, "OasisPool", new Vector3(-6.8f, 0.03f, 1f),
                        2.15f, 0.06f,
                        MaterialLibrary.GetTransparent(new Color(0.08f, 0.72f, 0.65f, 0.88f), 0.5f));
                    PalmTree(t, new Vector3(-5.4f, 0f, -0.8f), 1.2f, rng);
                    PalmTree(t, new Vector3(-8.2f, 0f, 2.8f), 1.0f, rng);
                    PineTree(t, new Vector3(6.2f, 0f, -2.5f), 1.05f, true, rng);
                    PyramidProp(t, new Vector3(10.8f, 0f, -3f), 4.6f);
                    break;
                case 3:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Color[] strata =
                        {
                            DesignSystem.Hex(0xB45309), DesignSystem.Hex(0xD97706),
                            DesignSystem.Hex(0xC98F3D), DesignSystem.Hex(0x9A3412),
                        };
                        for (int i = 0; i < 4; i++)
                            PrimitiveBuilder.Box(t, "CanyonWall",
                                new Vector3(side * (8.8f + i * 0.55f), 0.9f + i * 1.55f, 0f),
                                new Vector3(3.2f - i * 0.35f, 1.7f, 19f),
                                PrimitiveBuilder.Mat(strata[i]), Vector3.zero, false);
                    }
                    break;
                default:
                    CandyCane(t, new Vector3(-5.2f, 0f, 6.5f), -1, 2.0f);
                    CandyCane(t, new Vector3(5.2f, 0f, -6.5f), 1, 2.0f);
                    GiftPile(t, new Vector3(5.4f, 0f, 3.5f), 0.95f, rng);
                    break;
            }
        }

        /// <summary>Canne en sucre géante (tube courbé rayé) à étoile dorée.</summary>
        private static void CandyCane(Transform parent, Vector3 pos, int side, float height)
        {
            Transform cane = PrimitiveBuilder.Group(parent, "CandyCane", pos);
            var points = new List<Vector3>();
            points.Add(new Vector3(0f, 0f, 0f));
            points.Add(new Vector3(0f, height * 0.55f, 0f));
            points.Add(new Vector3(0f, height * 0.82f, 0f));
            for (int i = 1; i <= 5; i++)
            {
                float a = i / 5f * Mathf.PI * 0.95f;
                points.Add(new Vector3(
                    side * Mathf.Sin(a) * height * 0.20f,
                    height * 0.82f + (1f - Mathf.Cos(a)) * height * 0.20f, 0f));
            }
            PrimitiveBuilder.Tube(cane, "CaneBody", points.ToArray(), 0.13f, 0.11f,
                MaterialLibrary.GetCandyStripe(), 10, false);
            PrimitiveBuilder.Star(cane, "CaneStar",
                new Vector3(side * height * 0.20f, height * 1.24f, 0f), 0.42f,
                MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 1.35f));
            PrimitiveBuilder.Sphere(cane, "CaneBase", new Vector3(0f, 0.02f, 0f),
                new Vector3(0.85f, 0.26f, 0.85f), PrimitiveBuilder.MatHex(0xF0BE68),
                Vector3.zero, false);
            StringLights(cane, new Vector3(0f, height * 0.80f, -0.16f),
                new Vector3(side * height * 0.38f, height * 1.02f, -0.16f), 5, 0.06f, 0.3f);
        }
    }
}
