using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    /// <summary>
    /// Fabrique de primitives stylisées partagées (aucun modèle externe).
    /// Convention : le héros regarde +Z, la caméra est derrière (-Z).
    /// Tous les colliders sont retirés (collision logique côté gameplay),
    /// les matériaux viennent de MaterialLibrary (partagés).
    ///
    /// Niveau « cartoon premium » : en plus des primitives Unity, meshes
    /// personnalisés lissés et cachés — lathe/tour (profil révolutionné),
    /// sphère déformée (blob), goutte, boîte arrondie, tube/ruban le long
    /// d'une courbe Catmull-Rom, capsule orientée, boule duveteuse.
    /// Normales lisses (sommets soudés, pas de couture), UV simples,
    /// segments raisonnables pour mobile. Aucune signature existante
    /// n'a été retirée ni renommée : l'API historique est intégralement
    /// conservée, seules des méthodes ont été ajoutées.
    ///
    /// REFONTE 3.1 : (a) Box = mesh maison à UV « densité monde »
    /// (0,5 tuile/m par face) — fini le cube Unity 0..1 qui étirait la
    /// même texture sur un cadeau de 0,3 m et le sol de 34 m ; les
    /// REFONTE 5.0.0 anti-« robot fait main » : silhouettes relevées
    /// (sphère 28 seg/18 anneaux, capsule 22, torus 32x14, tube 12,
    /// boîte arrondie div 6), cône organique convexe à pointe arrondie,
    /// étoile biseautée « gemme », ruban à section super-elliptique
    /// bombée à normales analytiques, profils de lathe lissés en
    /// Catmull-Rom (les arêtes franches &gt; ~57° et les doublons sont
    /// préservés : bouchons, ourlets nets). Boîtes/coins/pyramides
    /// restent nets (architecture, raccords de piste). Aucune
    /// signature retirée ; ajouts : Ellipsoid, TorusArc,
    /// MergedEllipsoids. Meshes toujours partagés/cachés, lisibles
    /// (EnvironmentMeshMerger lit les sommets : pas d'UploadMeshData).
    /// textures calées (piste de glace, neige) ont leurs échelles
    /// compensées dans TrackEnvironmentFactory. (b) Résolution des
    /// silhouettes relevée (sphère 18->24 segments, capsule 14->18) :
    /// le héros remplit l'écran en menu, les facettes se voyaient.
    /// (c) Couture UV des lathes corrigée (sommet dupliqué u=0/1 +
    /// normales soudées par position) : avant, la texture bavait en
    /// une bande étirée sur chaque sphère/blob/torse.
    /// </summary>
    public static class PrimitiveBuilder
    {
        // ---------- raccourcis ----------
        public static Color Hex(int rgb) { return DesignSystem.Hex(rgb); }
        public static Material Mat(Color color, float emission = 0f) { return MaterialLibrary.Get(color, emission); }
        public static Material MatHex(int rgb, float emission = 0f) { return MaterialLibrary.Get(DesignSystem.Hex(rgb), emission); }

        public static Transform Group(Transform parent, string name, Vector3 pos, Vector3 euler = default(Vector3))
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            return go.transform;
        }

        // ---------- primitives ----------
        /// <summary>Boîte à UV densité monde (3.1) : chaque face reçoit
        /// des UV proportionnels à sa taille (0,5 tuile par mètre,
        /// calé sur la densité des lathes héros), donc
        /// une densité de texture constante du cadeau au sol de segment.
        /// Mesh caché par taille quantifiée, normales plates par face.</summary>
        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(BoxMesh(size), parent, name, pos, Vector3.one,
                mat, euler, castShadow);
        }

        private static readonly Dictionary<string, Mesh> BoxCache =
            new Dictionary<string, Mesh>();

        private static Mesh BoxMesh(Vector3 size)
        {
            size = new Vector3(Mathf.Max(0.01f, size.x),
                Mathf.Max(0.01f, size.y), Mathf.Max(0.01f, size.z));
            // Clé au millimètre : aucune collision de taille (une ligne
            // de voie de 0,025 m ne doit pas hériter d'un mesh de 0,02).
            string key = Mathf.RoundToInt(size.x * 1000f) + "x"
                       + Mathf.RoundToInt(size.y * 1000f) + "x"
                       + Mathf.RoundToInt(size.z * 1000f);
            Mesh cached;
            if (BoxCache.TryGetValue(key, out cached) && cached != null)
                return cached;
            const float uvPerMeter = 0.5f;
            Vector3 h = size * 0.5f;
            // 6 faces : normale, axe U, axe V (U x V = normale sortante).
            Vector3[] normals =
            {
                Vector3.right, Vector3.left, Vector3.up,
                Vector3.down, Vector3.forward, Vector3.back
            };
            Vector3[] uAxes =
            {
                Vector3.back, Vector3.forward, Vector3.right,
                Vector3.right, Vector3.right, Vector3.left
            };
            var verts = new Vector3[24];
            var norms = new Vector3[24];
            var uvs = new Vector2[24];
            var tris = new int[36];
            for (int face = 0; face < 6; face++)
            {
                Vector3 n = normals[face];
                Vector3 u = uAxes[face];
                Vector3 v = Vector3.Cross(n, u);
                Vector3 center = new Vector3(n.x * h.x, n.y * h.y, n.z * h.z);
                float uHalf = Mathf.Abs(u.x) * h.x + Mathf.Abs(u.y) * h.y
                            + Mathf.Abs(u.z) * h.z;
                float vHalf = Mathf.Abs(v.x) * h.x + Mathf.Abs(v.y) * h.y
                            + Mathf.Abs(v.z) * h.z;
                int b = face * 4;
                Vector3[] corners =
                {
                    center - u * uHalf - v * vHalf,
                    center + u * uHalf - v * vHalf,
                    center + u * uHalf + v * vHalf,
                    center - u * uHalf + v * vHalf,
                };
                for (int i = 0; i < 4; i++)
                {
                    verts[b + i] = corners[i];
                    norms[b + i] = n;
                }
                float uw = uHalf * 2f * uvPerMeter;
                float vh = vHalf * 2f * uvPerMeter;
                uvs[b] = new Vector2(0f, 0f);
                uvs[b + 1] = new Vector2(uw, 0f);
                uvs[b + 2] = new Vector2(uw, vh);
                uvs[b + 3] = new Vector2(0f, vh);
                int t = face * 6;
                tris[t] = b; tris[t + 1] = b + 1; tris[t + 2] = b + 2;
                tris[t + 3] = b; tris[t + 4] = b + 2; tris[t + 5] = b + 3;
            }
            Mesh mesh = new Mesh { name = "PND_Box", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            BoxCache[key] = mesh;
            return mesh;
        }

        // Sphère/cylindre/capsule : meshes unitaires lissés maison, bien plus
        // légers que les primitives Unity (mêmes dimensions de référence :
        // sphère diamètre 1, cylindre/capsule rayon 0,5 et hauteur totale 2),
        // donc mêmes échelles, aucun collider à retirer.
        // LOD par taille (audit perf 5.0.1) : la sphère 28 seg/18
        // anneaux (~950 tris) servait aussi aux ornements de 0,15 m
        // et aux éclats de pièce — un segment de décor mesuré à
        // 180-340 k tris. Normales lisses partout : à taille égale
        // sur écran, l'écart de silhouette des paliers bas est
        // sub-pixel (<= 0,34 m : 16 seg ; <= 0,60 m : 22 seg ;
        // au-delà : pleine résolution 5.0.0 inchangée, tête héros
        // 0,68 m incluse). Même bbox, mêmes UV, meshes cachés.
        private static int LodTier(float maxDim)
        {
            return maxDim <= 0.34f ? 2 : maxDim <= 0.60f ? 1 : 0;
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = true)
        {
            float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            return SpawnMesh(SphereMesh(LodTier(maxDim)), parent, name, pos, size, mat, euler, castShadow);
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat,
            bool castShadow = true)
        {
            return SpawnMesh(SphereMesh(LodTier(diameter)), parent, name, pos,
                new Vector3(diameter, diameter, diameter), mat, Vector3.zero, castShadow);
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat,
            Vector3 euler, bool castShadow = true)
        {
            return SpawnMesh(SphereMesh(LodTier(diameter)), parent, name, pos,
                new Vector3(diameter, diameter, diameter), mat, euler, castShadow);
        }

        /// <summary>Cylindre axe Y, rayon + hauteur totaux, bouchons fermés.</summary>
        public static GameObject Cylinder(Transform parent, string name, Vector3 pos, float radius, float height,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(CylinderMesh(LodTier(radius * 2f)), parent, name, pos,
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), mat, euler, castShadow);
        }

        /// <summary>Disque plat (ombre au sol, socle, pièce).</summary>
        public static GameObject Disc(Transform parent, string name, Vector3 pos, float radius, float thickness,
            Material mat, Vector3 euler = default(Vector3))
        {
            return Cylinder(parent, name, pos, radius, thickness, mat, euler, false);
        }

        /// <summary>Capsule axe Y, diamètre + hauteur totale approximative.</summary>
        public static GameObject Capsule(Transform parent, string name, Vector3 pos, float diameter, float height,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = true)
        {
            // Mesh unitaire maison : rayon 0.5, hauteur totale 2 (cylindre 1 + 2 hémisphères).
            float sy = Mathf.Max(0.05f, (height - diameter) * 0.5f + diameter * 0.5f);
            return SpawnMesh(CapsuleMesh(LodTier(diameter)), parent, name, pos,
                new Vector3(diameter, sy, diameter), mat, euler, castShadow);
        }

        // ---------- meshes custom partagés (historique) ----------
        /// <summary>Cône pointe en haut (+Y), base en bas. Flancs lissés.</summary>
        public static GameObject Cone(Transform parent, string name, Vector3 pos, float radius, float height,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(ConeMesh(LodTier(radius * 2f)), parent, name, pos,
                new Vector3(radius * 2f, height, radius * 2f), mat, euler, castShadow);
        }

        /// <summary>Pyramide à base carrée, pointe en haut.</summary>
        public static GameObject Pyramid(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(PyramidMesh(), parent, name, pos, size, mat, euler, castShadow);
        }

        /// <summary>
        /// Coin/rampe : bas côté -Z, haut côté +Z, origine au centre.
        /// size = (largeur X, hauteur Y, longueur Z).
        /// </summary>
        public static GameObject Wedge(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(WedgeMesh(), parent, name, pos, size, mat, euler, castShadow);
        }

        /// <summary>Étoile 5 branches extrudée, face vers -Z (caméra), pointe en haut.</summary>
        public static GameObject Star(Transform parent, string name, Vector3 pos, float size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = false)
        {
            return SpawnMesh(StarMesh(), parent, name, pos,
                new Vector3(size, size, size), mat, euler, castShadow);
        }

        /// <summary>Anneau dans le plan XY (axe Z). radius = rayon du tube central.</summary>
        public static GameObject Torus(Transform parent, string name, Vector3 pos, float radius, float tube,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = false)
        {
            return SpawnMesh(TorusMesh(radius, tube), parent, name, pos,
                Vector3.one, mat, euler, castShadow);
        }

        /// <summary>Ellipsoïde organique (alias sémantique de Sphere
        /// à taille XYZ) : joues, ventres, museaux, galets.</summary>
        public static GameObject Ellipsoid(Transform parent, string name, Vector3 pos, Vector3 size,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return Sphere(parent, name, pos, size, mat, euler, castShadow);
        }

        /// <summary>
        /// Arc de torus dans le plan XY (arche, sourire, anse, halo
        /// partiel, guidon) : startDeg/sweepDeg en degrés, extrémités
        /// fermées en dôme plat. Même résolution que Torus, mesh caché.
        /// </summary>
        public static GameObject TorusArc(Transform parent, string name, Vector3 pos, float radius,
            float tube, float startDeg, float sweepDeg, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = false)
        {
            return SpawnMesh(TorusArcMesh(radius, tube, startDeg, sweepDeg),
                parent, name, pos, Vector3.one, mat, euler, castShadow);
        }

        /// <summary>Alias lisible de MergedBlobs (ellipsoïdes fusionnés,
        /// 1 renderer).</summary>
        public static GameObject MergedEllipsoids(Transform parent, string name,
            Vector3[] centers, Vector3[] sizes, Material mat, bool castShadow = false)
        {
            return MergedBlobs(parent, name, centers, sizes, mat, castShadow);
        }

        /// <summary>
        /// Flocon de neige stylisé dans le plan XY (face +Z, comme Star) :
        /// 6 branches principales + ramifications, FUSIONNÉES en un seul
        /// renderer (MergedCapsules) + cœur sphérique. size = diamètre total.
        /// Signature de l'écharpe de Niko, lisible de dos comme de face.
        /// </summary>
        public static GameObject Snowflake(Transform parent, string name, Vector3 pos, float size,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = false)
        {
            Transform group = Group(parent, name, pos, euler);
            float r = size * 0.5f;
            // 6 bras + 2 ramifications par bras = 18 capsules fusionnées.
            Vector3[] from = new Vector3[18];
            Vector3[] to = new Vector3[18];
            int index = 0;
            for (int arm = 0; arm < 6; arm++)
            {
                float angle = arm * Mathf.PI / 3f + Mathf.PI * 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                from[index] = dir * (r * 0.10f);
                to[index] = dir * r;
                index++;
                Vector3 branchBase = dir * (r * 0.58f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float branchAngle = angle + side * 0.72f;
                    Vector3 branchDir = new Vector3(Mathf.Cos(branchAngle), Mathf.Sin(branchAngle), 0f);
                    from[index] = branchBase;
                    to[index] = branchBase + branchDir * (r * 0.36f);
                    index++;
                }
            }
            MergedCapsules(group, "FlakeArms", from, to, size * 0.085f, mat, castShadow);
            Sphere(group, "FlakeCore", Vector3.zero, size * 0.20f, mat, Vector3.zero, castShadow);
            return group.gameObject;
        }

        // ================================================================
        //  NOUVELLE FABRIQUE CARTOON PREMIUM (ajouts uniquement)
        // ================================================================

        /// <summary>
        /// Lathe / tour : profil 2D révolutionné autour de l'axe Y.
        /// profile[i] = (rayon &gt;= 0, hauteur Y), du bas vers le haut.
        /// Un rayon 0 ferme le mesh en pôle. Idéal : torse ventru, barbe
        /// pointue, hotte affaissée, cloche, jupe de manteau, manchette.
        /// Mesh caché par profil quantifié ; normales lisses sans couture.
        /// </summary>
        public static GameObject Lathe(Transform parent, string name, Vector3 pos, Vector2[] profile,
            Material mat, Vector3 euler = default(Vector3), int segments = 28, bool castShadow = true,
            Vector3 scale = default(Vector3))
        {
            // scale elliptique optionnelle (ex. z 0,78 : ventre moins profond que large).
            if (scale.sqrMagnitude < 0.0001f) scale = Vector3.one;
            return SpawnMesh(LatheMesh(profile, segments), parent, name, pos,
                scale, mat, euler, castShadow);
        }

        /// <summary>Mesh de lathe caché (partageable entre plusieurs objets).</summary>
        public static Mesh LatheMesh(Vector2[] profile, int segments = 28)
        {
            if (profile == null || profile.Length < 2)
                return MakeMesh("PND_LatheEmpty", new List<Vector3>(), new List<int>());
            segments = Mathf.Clamp(segments, 8, 48);
            string key = ProfileKey(profile, segments);
            Mesh cached;
            if (LatheCache.TryGetValue(key, out cached) && cached != null) return cached;
            Mesh mesh = BuildLathe(profile, segments, "PND_Lathe");
            LatheCache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Sphère déformée lisse (« blob » cartoon) : size = diamètres XYZ,
        /// topTaper &gt; 0 resserre le haut (crâne, ventre), &lt; 0 le gonfle ;
        /// bottomTaper idem pour le bas. Normales recalculées sur le profil.
        /// </summary>
        public static GameObject Blob(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), float topTaper = 0f, float bottomTaper = 0f, bool castShadow = true)
        {
            float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            return SpawnMesh(BlobMesh(topTaper, bottomTaper, LodTier(maxDim)),
                parent, name, pos, size, mat, euler, castShadow);
        }

        /// <summary>
        /// Goutte / larme : pointe en haut (+Y), ventre rond en bas.
        /// Retourner avec euler (180,0,0) pour une mèche de barbe qui pend.
        /// size = (diamètre max, hauteur, profondeur).
        /// </summary>
        public static GameObject Teardrop(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(TeardropMesh(), parent, name, pos, size, mat, euler, castShadow);
        }

        /// <summary>
        /// Boîte arrondie / biseautée lisse. radius = rayon des coins
        /// (borné à la moitié du plus petit côté). Cadeaux, boucle,
        /// bottes, sacs : fini les angles durs de Cube.
        /// </summary>
        public static GameObject RoundedBox(Transform parent, string name, Vector3 pos, Vector3 size,
            float radius, Material mat, Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(RoundedBoxMesh(size, radius), parent, name, pos,
                Vector3.one, mat, euler, castShadow);
        }

        /// <summary>
        /// Tube lisse le long d'une courbe Catmull-Rom passant par points
        /// (coordonnées locales du parent). radiusStart -&gt; radiusEnd :
        /// effilement (bonnet courbé, moustache, canne en sucre, bordures).
        /// Extrémités fermées en dôme. Non caché (courbe unique) mais léger :
        /// ~8 sommets par anneau, échantillonnage proportionnel à la longueur.
        /// </summary>
        public static GameObject Tube(Transform parent, string name, Vector3[] points,
            float radiusStart, float radiusEnd, Material mat, int radialSegments = 12, bool castShadow = true)
        {
            Mesh mesh = BuildTube(points, radiusStart, radiusEnd, radialSegments, 1f, "PND_Tube_" + name);
            return SpawnMesh(mesh, parent, name, Vector3.zero, Vector3.one, mat, Vector3.zero, castShadow);
        }

        /// <summary>
        /// Tube aplati le long d'une courbe (flatten &lt; 1 écrase la section
        /// sur l'axe haut du repère) : moustache, sourcil épais, bordure.
        /// </summary>
        public static GameObject TubeFlat(Transform parent, string name, Vector3[] points,
            float radiusStart, float radiusEnd, float flatten, Material mat,
            int radialSegments = 12, bool castShadow = true)
        {
            Mesh mesh = BuildTube(points, radiusStart, radiusEnd, radialSegments,
                Mathf.Clamp(flatten, 0.15f, 1.5f), "PND_TubeFlat_" + name);
            return SpawnMesh(mesh, parent, name, Vector3.zero, Vector3.one, mat, Vector3.zero, castShadow);
        }

        /// <summary>Tube à rayon constant (raccourci).</summary>
        public static GameObject Tube(Transform parent, string name, Vector3[] points, float radius,
            Material mat, int radialSegments = 12, bool castShadow = true)
        {
            return Tube(parent, name, points, radius, radius, mat, radialSegments, castShadow);
        }

        /// <summary>
        /// Ruban épais le long d'une courbe (écharpe, bretelle, ruban de
        /// cadeau) : largeur width, épaisseur thickness, face large
        /// perpendiculaire à sideHint (défaut : X local, donc ruban lisible
        /// de dos quand la courbe part vers -Z).
        /// </summary>
        public static GameObject Ribbon(Transform parent, string name, Vector3[] points,
            float width, float thickness, Material mat, bool castShadow = true)
        {
            return Ribbon(parent, name, points, width, thickness, mat, Vector3.right, castShadow);
        }

        public static GameObject Ribbon(Transform parent, string name, Vector3[] points,
            float width, float thickness, Material mat, Vector3 sideHint, bool castShadow = true)
        {
            Mesh mesh = BuildRibbon(points, width, thickness, sideHint, "PND_Ribbon_" + name);
            return SpawnMesh(mesh, parent, name, Vector3.zero, Vector3.one, mat, Vector3.zero, castShadow);
        }

        /// <summary>
        /// Capsule orientée entre deux points locaux (membre, pouce de
        /// moufle, frange, barreau). diameter constant, bouts ronds.
        /// </summary>
        public static GameObject CapsuleBetween(Transform parent, string name, Vector3 from, Vector3 to,
            float diameter, Material mat, bool castShadow = true)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            GameObject go = Capsule(parent, name, (from + to) * 0.5f, diameter,
                length + diameter, mat, Vector3.zero, castShadow);
            if (length > 0.0001f)
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta / length);
            return go;
        }

        /// <summary>
        /// Boule duveteuse : cœur + lobes satellites (pompon, bordure
        /// fourrure, nuage, buisson), FUSIONNÉS en un seul mesh/renderer
        /// (avant : 1 renderer par lobe). Lobes déterministes (spirale de
        /// Fibonacci : même silhouette à chaque partie), mesh caché.
        /// </summary>
        public static GameObject FluffyBall(Transform parent, string name, Vector3 pos, float diameter,
            Material mat, int lobes = 7, bool castShadow = true)
        {
            return SpawnMesh(FluffyBallMesh(diameter, lobes), parent, name, pos,
                Vector3.one, mat, Vector3.zero, castShadow);
        }

        /// <summary>
        /// Couronne festonnée fourrure (ourlet, col, manchette, revers de
        /// botte) : perles légèrement aplaties et alternées, FUSIONNÉES en
        /// un seul mesh/renderer (avant : 1 renderer par perle, ~75 pour
        /// Niko). Anneau dans le plan XZ, aplati en Z par zScale, mesh caché.
        /// </summary>
        public static GameObject ScallopRing(Transform parent, string name, Vector3 pos, float ringRadius,
            float beadDiameter, int beads, Material mat, float zScale = 1f, bool castShadow = true)
        {
            return SpawnMesh(ScallopRingMesh(ringRadius, beadDiameter, beads, zScale),
                parent, name, pos, Vector3.one, mat, Vector3.zero, castShadow);
        }

        /// <summary>
        /// Plusieurs capsules orientées fusionnées en un seul renderer
        /// (franges d'écharpe, coutures, barreaux) : from[i] -&gt; to[i],
        /// coordonnées locales du parent, diamètre commun.
        /// </summary>
        public static GameObject MergedCapsules(Transform parent, string name,
            Vector3[] from, Vector3[] to, float diameter, Material mat, bool castShadow = true)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            int count = from != null && to != null ? Mathf.Min(from.Length, to.Length) : 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 delta = to[i] - from[i];
                float length = delta.magnitude;
                Quaternion rot = length > 0.0001f
                    ? Quaternion.FromToRotation(Vector3.up, delta / length)
                    : Quaternion.identity;
                // Capsule unitaire (rayon 0,5, hauteur 2) mise à l'échelle
                // comme Capsule() : longueur totale = length + diameter.
                Vector3 scale = new Vector3(diameter, (length + diameter) * 0.5f, diameter);
                AppendCapsule(v, uv, t, (from[i] + to[i]) * 0.5f, scale, rot,
                    LodTier(diameter));
            }
            Mesh mesh = MakeMesh("PND_MergedCapsules_" + name, v, t, uv, true);
            return SpawnMesh(mesh, parent, name, Vector3.zero, Vector3.one, mat,
                Vector3.zero, castShadow);
        }

        /// <summary>
        /// Plusieurs ellipsoïdes statiques fusionnés en un seul renderer
        /// (boutons, clous de ceinture, taches de rousseur, reflets de
        /// joues, crampons de semelle) : centers[i] + sizes[i] = diamètres
        /// XYZ, coordonnées locales du parent. C'est l'outil « détail
        /// premium sans coût de draw call » des personnages.
        /// </summary>
        public static GameObject MergedBlobs(Transform parent, string name,
            Vector3[] centers, Vector3[] sizes, Material mat, bool castShadow = false)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            int count = centers != null && sizes != null
                ? Mathf.Min(centers.Length, sizes.Length) : 0;
            for (int i = 0; i < count; i++)
                AppendSphere(v, uv, t, centers[i], sizes[i] * 0.5f);
            Mesh mesh = MakeMesh("PND_MergedBlobs_" + name, v, t, uv, true);
            return SpawnMesh(mesh, parent, name, Vector3.zero, Vector3.one, mat,
                Vector3.zero, castShadow);
        }

        /// <summary>
        /// Couture en pointillés fusionnée (1 renderer) : tirets le long du
        /// segment from -&gt; to, coordonnées locales du parent. Détail
        /// « fait main » des poches, bottes, sacs et ceintures.
        /// </summary>
        public static GameObject StitchLine(Transform parent, string name,
            Vector3 from, Vector3 to, Material mat, int dashes = 6, float thickness = 0.016f)
        {
            dashes = Mathf.Clamp(dashes, 2, 24);
            Vector3[] starts = new Vector3[dashes];
            Vector3[] ends = new Vector3[dashes];
            for (int i = 0; i < dashes; i++)
            {
                float a = (i + 0.12f) / dashes;
                float b = (i + 0.82f) / dashes;
                starts[i] = Vector3.Lerp(from, to, a);
                ends[i] = Vector3.Lerp(from, to, b);
            }
            return MergedCapsules(parent, name, starts, ends, thickness, mat, false);
        }

        /// <summary>
        /// Disque doux à dégradé radial (ombre de contact au sol, flash de
        /// collecte, halo) : plan XZ, normale +Y, alpha fondu vers le bord
        /// via une texture procédurale cachée. Matériau transparent partagé,
        /// teinte/alpha par MaterialPropertyBlock (déjà posé avec color ;
        /// l'animateur peut le reposer chaque frame sans allocation).
        /// Ne projette ni ne reçoit d'ombre, depth-write coupé.
        /// </summary>
        public static GameObject SoftDisc(Transform parent, string name, Vector3 pos, float radius,
            Color color)
        {
            GameObject go = SpawnMesh(SoftDiscMesh(), parent, name, pos,
                new Vector3(radius, 1f, radius), SoftDiscMaterial(), Vector3.zero, false);
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.receiveShadows = false;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                renderer.SetPropertyBlock(block);
            }
            return go;
        }

        private static Material _softDiscMaterial;
        private static Texture2D _softDiscTexture;

        /// <summary>Matériau partagé des disques doux (URP Unlit transparent, double face).</summary>
        public static Material SoftDiscMaterial()
        {
            if (_softDiscMaterial != null) return _softDiscMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _softDiscMaterial = new Material(shader)
            {
                name = "PND_SoftDisc",
                hideFlags = HideFlags.DontSave
            };
            if (_softDiscTexture == null)
            {
                const int size = 64;
                _softDiscTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
                {
                    name = "PND_SoftDiscGradient",
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                Color32[] pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        // Cœur dense, bord fondu : ombre douce, pas un cercle dur.
                        float alpha = Mathf.Pow(Mathf.Clamp01((1f - r) / 0.72f), 1.6f);
                        pixels[y * size + x] = new Color32(255, 255, 255,
                            (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
                _softDiscTexture.SetPixels32(pixels);
                _softDiscTexture.Apply(true, true);
            }
            Material mat = _softDiscMaterial;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", _softDiscTexture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", _softDiscTexture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // URP transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);     // alpha classique
            if (mat.HasProperty("_SrcBlend"))
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);       // double face
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent + 5;
            return mat;
        }

        // ---------- texte world-space ----------
        private static Font _font;
        private static bool _fontSearched;

        /// <summary>Baloo 2 ExtraBold via Resources (3.0.0, cohérence
        /// typo des textes 3D), replis ancienne Baloo variable puis
        /// police intégrée.</summary>
        public static Font GetFont()
        {
            if (_fontSearched) return _font;
            _fontSearched = true;
            _font = Resources.Load<Font>("Fonts/Baloo2-ExtraBold");
            if (_font == null) _font = Resources.Load<Font>("Fonts/Baloo2");
            if (_font == null)
            {
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                catch { _font = null; }
            }
            return _font;
        }

        /// <summary>
        /// Label 3D centré, lisible depuis -Z (côté caméra).
        /// height = hauteur de capitale visée en unités monde (approx., voir FitLabel).
        /// </summary>
        public static TextMesh Label(Transform parent, string name, Vector3 pos, string text, Color color,
            float height, Vector3 euler = default(Vector3))
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            TextMesh tm = go.AddComponent<TextMesh>();
            Font font = GetFont();
            if (font != null)
            {
                tm.font = font;
                MeshRenderer renderer = go.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sharedMaterial = font.material;
            }
            tm.text = text;
            tm.fontSize = 96;
            // Hauteur monde ≈ characterSize * fontSize * 0.1
            tm.characterSize = height / 9.6f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.richText = false;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return tm;
        }

        /// <summary>
        /// Recale un label pour tenir dans maxWidth x maxHeight (unités monde locales du parent).
        /// À appeler après création, et une fois en Start si le mesh n'était pas encore généré.
        /// </summary>
        public static bool FitLabel(TextMesh tm, float maxWidth, float maxHeight)
        {
            if (tm == null) return false;
            MeshRenderer renderer = tm.GetComponent<MeshRenderer>();
            if (renderer == null) return false;
            Vector3 size = renderer.bounds.size;
            if (size.x < 0.001f || size.y < 0.001f) return false;
            // Repasser en échelle locale du parent (badge non scalé en pratique).
            Transform parent = tm.transform.parent;
            Vector3 parentScale = parent != null ? parent.lossyScale : Vector3.one;
            float localW = size.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x));
            float localH = size.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y));
            float current = tm.transform.localScale.x;
            float factor = Mathf.Min(maxWidth / localW, maxHeight / localH);
            if (factor > 1.6f) factor = 1.6f; // ne pas gonfler démesurément
            tm.transform.localScale = new Vector3(current * factor, current * factor, current * factor);
            return true;
        }

        // ---------- interne : spawn ----------
        private static GameObject SpawnMesh(Mesh mesh, Transform parent, string name, Vector3 pos,
            Vector3 scale, Material mat, Vector3 euler, bool castShadow)
        {
            GameObject go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return Finish(go, parent, name, pos, scale, mat, euler, castShadow);
        }

        private static GameObject Finish(GameObject go, Transform parent, string name, Vector3 pos,
            Vector3 scale, Material mat, Vector3 euler, bool castShadow)
        {
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying) Object.Destroy(collider);
                else Object.DestroyImmediate(collider);
            }
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
            return go;
        }

        // ---------- génération des meshes unitaires (cachés) ----------
        private static Mesh _cone, _pyramid, _wedge, _star, _teardrop;
        private static Mesh _sphere, _cylinder, _capsule, _softDisc;
        private static readonly Dictionary<long, Mesh> TorusCache = new Dictionary<long, Mesh>();
        private static readonly Dictionary<string, Mesh> LatheCache = new Dictionary<string, Mesh>();
        private static readonly Dictionary<int, Mesh> BlobCache = new Dictionary<int, Mesh>();
        private static readonly Dictionary<long, Mesh> RoundedBoxCache = new Dictionary<long, Mesh>();
        private static readonly Dictionary<long, Mesh> MergedCache = new Dictionary<long, Mesh>();

        // ---------- meshes unitaires légers (remplacent les primitives Unity) ----------
        private static Mesh _sphereMid, _sphereLow;

        private static Mesh SphereMesh(int tier)
        {
            if (tier == 0 && _sphere != null) return _sphere;
            if (tier == 1 && _sphereMid != null) return _sphereMid;
            if (tier == 2 && _sphereLow != null) return _sphereLow;
            // Diamètre 1. Palier 0 : 28 segments / 18 anneaux (5.0.0,
            // héros en gros plan, ~950 tris). Paliers 1/2 (audit
            // 5.0.1) : 22/14 (~550 tris) et 16/10 (~290 tris) pour
            // les petites pièces, silhouette lisse inchangée à
            // l'écran.
            int segments = tier == 0 ? 28 : tier == 1 ? 22 : 16;
            int rings = tier == 0 ? 18 : tier == 1 ? 14 : 10;
            Vector2[] profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float phi = i / (float)rings * Mathf.PI;
                profile[i] = new Vector2(Mathf.Sin(phi) * 0.5f, -Mathf.Cos(phi) * 0.5f);
            }
            profile[0].x = 0f;
            profile[rings].x = 0f;
            Mesh mesh = BuildLathe(profile, segments, "PND_Sphere" + tier);
            if (tier == 0) _sphere = mesh;
            else if (tier == 1) _sphereMid = mesh;
            else _sphereLow = mesh;
            return mesh;
        }

        private static Mesh _cylinderMid, _cylinderLow;

        private static Mesh CylinderMesh(int tier)
        {
            if (tier == 0 && _cylinder != null) return _cylinder;
            if (tier == 1 && _cylinderMid != null) return _cylinderMid;
            if (tier == 2 && _cylinderLow != null) return _cylinderLow;
            // Rayon 0,5, hauteur totale 2, bouchons en pôles. Points
            // de coin dupliqués (V différent) : arête franche entre
            // bouchon et fût au lieu d'un shading « bombé ».
            Vector2[] profile =
            {
                new Vector2(0f, -1f), new Vector2(0.5f, -1f),
                new Vector2(0.5f, -1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, 1f)
            };
            int segments = tier == 0 ? 28 : tier == 1 ? 22 : 16;
            Mesh mesh = BuildLathe(profile, segments, "PND_Cylinder" + tier);
            if (tier == 0) _cylinder = mesh;
            else if (tier == 1) _cylinderMid = mesh;
            else _cylinderLow = mesh;
            return mesh;
        }

        private static Mesh _capsuleMid, _capsuleLow;

        private static Mesh CapsuleMesh(int tier)
        {
            if (tier == 0 && _capsule != null) return _capsule;
            if (tier == 1 && _capsuleMid != null) return _capsuleMid;
            if (tier == 2 && _capsuleLow != null) return _capsuleLow;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            AppendCapsule(v, uv, t, Vector3.zero, Vector3.one,
                Quaternion.identity, tier);
            Mesh mesh = MakeMesh("PND_Capsule" + tier, v, t, uv, true);
            if (tier == 0) _capsule = mesh;
            else if (tier == 1) _capsuleMid = mesh;
            else _capsuleLow = mesh;
            return mesh;
        }

        /// <summary>
        /// Capsule unitaire (rayon 0,5, hauteur 2) transformée, ajoutée aux
        /// listes : hémisphères échantillonnés + fût, anneaux soudés.
        /// </summary>
        private static void AppendCapsule(List<Vector3> v, List<Vector2> uv, List<int> t,
            Vector3 center, Vector3 scale, Quaternion rot, int tier)
        {
            // Palier 0 = résolution 5.0.0 (22 seg) ; 1/2 = petites
            // capsules (coutures, franges, barreaux) allégées.
            int segments = tier == 0 ? 22 : tier == 1 ? 19 : 16;
            int capSteps = tier == 0 ? 7 : tier == 1 ? 6 : 5;
            // Profil bas -> haut : pôle, calotte basse, fût, calotte haute, pôle.
            List<Vector2> profile = new List<Vector2>();
            profile.Add(new Vector2(0f, -1f));
            for (int i = 1; i < capSteps; i++)
            {
                float a = -Mathf.PI * 0.5f + i / (float)capSteps * Mathf.PI * 0.5f;
                profile.Add(new Vector2(Mathf.Cos(a) * 0.5f, -0.5f + Mathf.Sin(a) * 0.5f));
            }
            profile.Add(new Vector2(0.5f, -0.5f));
            profile.Add(new Vector2(0.5f, 0.5f));
            for (int i = 1; i < capSteps; i++)
            {
                float a = i / (float)capSteps * Mathf.PI * 0.5f;
                profile.Add(new Vector2(Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            profile.Add(new Vector2(0f, 1f));
            AppendLathe(v, uv, t, profile, segments, center, scale, rot);
        }

        /// <summary>Sphère basse résolution transformée (perles/lobes fusionnés).</summary>
        private static void AppendSphere(List<Vector3> v, List<Vector2> uv, List<int> t,
            Vector3 center, Vector3 radii)
        {
            const int rings = 10;
            List<Vector2> profile = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float phi = i / (float)rings * Mathf.PI;
                profile.Add(new Vector2(Mathf.Sin(phi), -Mathf.Cos(phi)));
            }
            profile[0] = new Vector2(0f, -1f);
            profile[rings] = new Vector2(0f, 1f);
            AppendLathe(v, uv, t, profile, 14, center, radii, Quaternion.identity);
        }

        /// <summary>
        /// Lathe transformé ajouté aux listes (fusion de pièces) : même
        /// topologie soudée que BuildLathe, pôles en éventail.
        /// </summary>
        private static void AppendLathe(List<Vector3> v, List<Vector2> uv, List<int> t,
            List<Vector2> profile, int segments, Vector3 center, Vector3 scale, Quaternion rot)
        {
            int[] ringStart = new int[profile.Count];
            for (int i = 0; i < profile.Count; i++)
            {
                float radius = Mathf.Max(0f, profile[i].x);
                float y = profile[i].y;
                float vCoord = profile.Count > 1 ? i / (float)(profile.Count - 1) : 0f;
                if (radius < 0.0005f)
                {
                    ringStart[i] = -v.Count - 1;
                    v.Add(center + rot * new Vector3(0f, y * scale.y, 0f));
                    uv.Add(new Vector2(0.5f, vCoord));
                }
                else
                {
                    ringStart[i] = v.Count;
                    for (int j = 0; j <= segments; j++)
                    {
                        float a = j / (float)segments * Mathf.PI * 2f;
                        v.Add(center + rot * new Vector3(
                            Mathf.Cos(a) * radius * scale.x, y * scale.y,
                            Mathf.Sin(a) * radius * scale.z));
                        uv.Add(new Vector2(j / (float)segments, vCoord));
                    }
                }
            }
            for (int i = 0; i < profile.Count - 1; i++)
            {
                int aStart = ringStart[i];
                int bStart = ringStart[i + 1];
                bool aPole = aStart < 0;
                bool bPole = bStart < 0;
                if (aPole && bPole) continue;
                if (aPole)
                {
                    int pole = -aStart - 1;
                    for (int j = 0; j < segments; j++)
                    {
                        t.Add(pole); t.Add(bStart + j); t.Add(bStart + j + 1);
                    }
                }
                else if (bPole)
                {
                    int pole = -bStart - 1;
                    for (int j = 0; j < segments; j++)
                    {
                        t.Add(aStart + j); t.Add(pole); t.Add(aStart + j + 1);
                    }
                }
                else
                {
                    for (int j = 0; j < segments; j++)
                    {
                        int a0 = aStart + j, a1 = aStart + j + 1;
                        int b0 = bStart + j, b1 = bStart + j + 1;
                        t.Add(a0); t.Add(b0); t.Add(a1);
                        t.Add(a1); t.Add(b0); t.Add(b1);
                    }
                }
            }
        }

        private static Mesh ScallopRingMesh(float ringRadius, float beadDiameter, int beads, float zScale)
        {
            beads = Mathf.Clamp(beads, 6, 28);
            long key = ((long)Mathf.Clamp(Mathf.RoundToInt(ringRadius * 200f), 0, 4000) << 42)
                     | ((long)Mathf.Clamp(Mathf.RoundToInt(beadDiameter * 200f), 0, 4000) << 28)
                     | ((long)beads << 14)
                     | (long)Mathf.Clamp(Mathf.RoundToInt(zScale * 200f), 0, 4000);
            Mesh cached;
            if (MergedCache.TryGetValue(key, out cached) && cached != null) return cached;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i < beads; i++)
            {
                float a = i / (float)beads * Mathf.PI * 2f;
                // Alternance organique : perles inégales, léger décalage vertical.
                float size = beadDiameter * (i % 2 == 0 ? 1f : 0.90f);
                Vector3 p = new Vector3(Mathf.Cos(a) * ringRadius,
                    (i % 2 == 0 ? 0.010f : -0.010f), Mathf.Sin(a) * ringRadius * zScale);
                AppendSphere(v, uv, t, p,
                    new Vector3(size * 0.5f, size * 0.42f, size * 0.5f));
            }
            Mesh mesh = MakeMesh("PND_ScallopRing", v, t, uv, true);
            MergedCache[key] = mesh;
            return mesh;
        }

        private static Mesh FluffyBallMesh(float diameter, int lobes)
        {
            lobes = Mathf.Clamp(lobes, 3, 16);
            long key = ((long)1 << 56)
                     | ((long)Mathf.Clamp(Mathf.RoundToInt(diameter * 200f), 0, 4000) << 14)
                     | (long)lobes;
            Mesh cached;
            if (MergedCache.TryGetValue(key, out cached) && cached != null) return cached;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            float core = diameter * 0.43f;
            AppendSphere(v, uv, t, Vector3.zero, new Vector3(core, core, core));
            for (int i = 0; i < lobes; i++)
            {
                float tt = (i + 0.5f) / lobes;
                float phi = Mathf.Acos(1f - 2f * tt);
                float theta = i * 2.399963f; // angle d'or
                Vector3 dir = new Vector3(
                    Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi),
                    Mathf.Sin(phi) * Mathf.Sin(theta));
                float lobe = diameter * (0.21f + 0.05f * Mathf.Sin(i * 12.9898f));
                AppendSphere(v, uv, t, dir * diameter * 0.30f,
                    new Vector3(lobe, lobe, lobe));
            }
            Mesh mesh = MakeMesh("PND_FluffyBall", v, t, uv, true);
            MergedCache[key] = mesh;
            return mesh;
        }

        private static Mesh SoftDiscMesh()
        {
            if (_softDisc != null) return _softDisc;
            // Disque unitaire XZ (rayon 1), UV planaires pour le dégradé.
            const int segments = 36;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            v.Add(Vector3.zero);
            uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(a), z = Mathf.Sin(a);
                v.Add(new Vector3(x, 0f, z));
                uv.Add(new Vector2(x * 0.5f + 0.5f, z * 0.5f + 0.5f));
            }
            for (int i = 0; i < segments; i++)
            {
                // Normale +Y (visible du dessus ; matériau double face de toute façon).
                t.Add(0); t.Add(1 + (i + 1) % segments); t.Add(1 + i);
            }
            _softDisc = MakeMesh("PND_SoftDisc", v, t, uv);
            return _softDisc;
        }

        private static Mesh MakeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            return MakeMesh(name, verts, tris, null);
        }

        private static Mesh MakeMesh(string name, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
        {
            return MakeMesh(name, verts, tris, uvs, false);
        }

        /// <summary>weldNormals : moyenne les normales des sommets de
        /// même position (couture UV des lathes, pièces fusionnées) —
        /// shading continu malgré les sommets dupliqués pour les UV.
        /// weldByV : la clé inclut la coordonnée V, donc seuls les
        /// doublons de couture (même V, U 0/1) sont soudés ; un point
        /// de profil dupliqué à V différent garde son arête franche
        /// (bouchons de cylindre/cône).</summary>
        private static Mesh MakeMesh(string name, List<Vector3> verts, List<int> tris,
            List<Vector2> uvs, bool weldNormals, bool weldByV = false,
            List<Vector3> analyticNormals = null)
        {
            Mesh mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(verts);
            if (uvs != null && uvs.Count == verts.Count) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            if (analyticNormals != null && analyticNormals.Count == verts.Count)
            {
                // Normales analytiques (ruban bombé) : shading continu
                // exact, là où RecalculateNormals facetterait.
                mesh.SetNormals(analyticNormals);
                weldNormals = false;
            }
            if (weldNormals && verts.Count > 0)
            {
                Vector3[] normals = mesh.normals;
                // Clé quantifiée au millimètre SANS clamp : l'ancien
                // packing 16 bits clampait à ±32 u et soudait entre
                // elles des normales de pièces lointaines fusionnées.
                var sums = new Dictionary<Vector4, Vector3>();
                var keys = new Vector4[verts.Count];
                for (int i = 0; i < verts.Count; i++)
                {
                    Vector3 p = verts[i];
                    float vKey = weldByV && uvs != null && uvs.Count == verts.Count
                        ? Mathf.RoundToInt(uvs[i].y * 1000f) : 0f;
                    var k = new Vector4(
                        Mathf.RoundToInt(p.x * 1000f),
                        Mathf.RoundToInt(p.y * 1000f),
                        Mathf.RoundToInt(p.z * 1000f), vKey);
                    keys[i] = k;
                    Vector3 sum;
                    sums.TryGetValue(k, out sum);
                    sums[k] = sum + normals[i];
                }
                for (int i = 0; i < verts.Count; i++)
                {
                    Vector3 sum = sums[keys[i]];
                    if (sum.sqrMagnitude > 0.000001f)
                        normals[i] = sum.normalized;
                }
                mesh.normals = normals;
            }
            // Tangentes obligatoires pour normal/detail/parallax :
            // sans elles le bump est dégénéré sur appareil (P0-4).
            if (uvs != null && uvs.Count == verts.Count && verts.Count > 0)
                mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static string ProfileKey(Vector2[] profile, int segments)
        {
            StringBuilder sb = new StringBuilder(segments * 4 + profile.Length * 12);
            sb.Append(segments);
            for (int i = 0; i < profile.Length; i++)
            {
                sb.Append('|');
                sb.Append(Mathf.RoundToInt(profile[i].x * 1000f));
                sb.Append(',');
                sb.Append(Mathf.RoundToInt(profile[i].y * 1000f));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Lissage Catmull-Rom des profils organiques (5.0.0) : un
        /// profil de torse/barbe défini en 6 points ne doit plus se
        /// lire en segments droits. Subdivise seulement les segments
        /// dont un coude voisin est organique (14°..57°) ; les arêtes
        /// franches (bouchons de cylindre, base de cône, ourlets) et
        /// les points dupliqués sont préservés tels quels, les points
        /// d'origine aussi (dimensions/bbox inchangées, rayon borné
        /// pour éviter tout renflement parasite).
        /// </summary>
        private static Vector2[] SmoothProfile(Vector2[] profile)
        {
            if (profile == null || profile.Length < 3) return profile;
            var result = new List<Vector2>(profile.Length * 2);
            result.Add(profile[0]);
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 p1 = profile[i], p2 = profile[i + 1];
                float segLen = Vector2.Distance(p1, p2);
                int subdiv = 1;
                if (segLen > 0.03f)
                {
                    float turn = Mathf.Max(TurnAngle(profile, i),
                        TurnAngle(profile, i + 1));
                    if (turn > 0.24f && turn < 1.0f)
                        subdiv = segLen > 0.35f && turn > 0.5f ? 3 : 2;
                }
                if (subdiv > 1)
                {
                    Vector2 p0 = i > 0 && TurnAngle(profile, i) < 1.0f
                        ? profile[i - 1] : p1;
                    Vector2 p3 = i + 2 < profile.Length
                        && TurnAngle(profile, i + 1) < 1.0f
                        ? profile[i + 2] : p2;
                    float maxR = Mathf.Max(p1.x, p2.x) * 1.15f + 0.01f;
                    float minY = Mathf.Min(p1.y, p2.y);
                    float maxY = Mathf.Max(p1.y, p2.y);
                    for (int k = 1; k < subdiv; k++)
                    {
                        float u = k / (float)subdiv;
                        float u2 = u * u, u3 = u2 * u;
                        Vector2 q = 0.5f * ((2f * p1) + (-p0 + p2) * u
                            + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2
                            + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
                        q.x = Mathf.Clamp(q.x, 0f, maxR);
                        q.y = Mathf.Clamp(q.y, minY, maxY);
                        result.Add(q);
                    }
                }
                result.Add(p2);
            }
            return result.ToArray();
        }

        /// <summary>Angle de coude (rad) au point i du profil ; 0 aux
        /// extrémités et sur les doublons (arête franche voulue).</summary>
        private static float TurnAngle(Vector2[] profile, int i)
        {
            if (i <= 0 || i >= profile.Length - 1) return 0f;
            Vector2 a = profile[i] - profile[i - 1];
            Vector2 b = profile[i + 1] - profile[i];
            if (a.sqrMagnitude < 0.000001f || b.sqrMagnitude < 0.000001f)
                return 0f;
            return Vector2.Angle(a, b) * Mathf.Deg2Rad;
        }

        /// <summary>
        /// Lathe soudé : anneaux partagés, pôles en éventail, aucune couture
        /// de normales. Sens de révolution choisi pour des faces sortantes
        /// avec un profil montant (bas -&gt; haut).
        /// </summary>
        private static Mesh BuildLathe(Vector2[] profile, int segments, string meshName)
        {
            profile = SmoothProfile(profile);
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            int[] ringStart = new int[profile.Length]; // -1 = pôle (sommet unique)

            for (int i = 0; i < profile.Length; i++)
            {
                float radius = Mathf.Max(0f, profile[i].x);
                float y = profile[i].y;
                float vCoord = profile.Length > 1 ? i / (float)(profile.Length - 1) : 0f;
                if (radius < 0.0005f)
                {
                    ringStart[i] = -v.Count - 1; // encode l'index du pôle
                    v.Add(new Vector3(0f, y, 0f));
                    uv.Add(new Vector2(0.5f, vCoord));
                }
                else
                {
                    ringStart[i] = v.Count;
                    // Sommet de couture dupliqué (j = segments, u = 1) :
                    // sans lui, l'interpolation UV traverse toute la
                    // texture en une bande étirée (défaut 3.0.0).
                    for (int j = 0; j <= segments; j++)
                    {
                        float a = j / (float)segments * Mathf.PI * 2f;
                        v.Add(new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
                        uv.Add(new Vector2(j / (float)segments, vCoord));
                    }
                }
            }

            for (int i = 0; i < profile.Length - 1; i++)
            {
                int aStart = ringStart[i];
                int bStart = ringStart[i + 1];
                bool aPole = aStart < 0;
                bool bPole = bStart < 0;
                if (aPole && bPole) continue;
                if (aPole)
                {
                    int pole = -aStart - 1;
                    for (int j = 0; j < segments; j++)
                    {
                        int cur = bStart + j;
                        int next = bStart + j + 1;
                        t.Add(pole); t.Add(cur); t.Add(next);
                    }
                }
                else if (bPole)
                {
                    int pole = -bStart - 1;
                    for (int j = 0; j < segments; j++)
                    {
                        int cur = aStart + j;
                        int next = aStart + j + 1;
                        t.Add(cur); t.Add(pole); t.Add(next);
                    }
                }
                else
                {
                    for (int j = 0; j < segments; j++)
                    {
                        int a0 = aStart + j, a1 = aStart + j + 1;
                        int b0 = bStart + j, b1 = bStart + j + 1;
                        t.Add(a0); t.Add(b0); t.Add(a1);
                        t.Add(a1); t.Add(b0); t.Add(b1);
                    }
                }
            }
            return MakeMesh(meshName, v, t, uv, true, true);
        }

        private static Mesh BlobMesh(float topTaper, float bottomTaper, int tier)
        {
            int key = (Mathf.RoundToInt(Mathf.Clamp(topTaper, -1f, 1f) * 20f) * 64
                    + Mathf.RoundToInt(Mathf.Clamp(bottomTaper, -1f, 1f) * 20f) + 32)
                    * 4 + tier;
            Mesh cached;
            if (BlobCache.TryGetValue(key, out cached) && cached != null) return cached;
            // Profil sphérique unitaire (rayon 0,5), resserré/gonflé par pôle.
            // Palier 0 = 20 anneaux/28 seg (5.0.0) ; 1/2 allégés pour
            // les petites pièces (oreilles, nez, ornements décor).
            int rings = tier == 0 ? 20 : tier == 1 ? 16 : 12;
            Vector2[] profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float phi = i / (float)rings * Mathf.PI;      // 0 = bas, PI = haut
                float y = -Mathf.Cos(phi) * 0.5f;
                float radius = Mathf.Sin(phi) * 0.5f;
                float taper = y > 0f ? topTaper : bottomTaper;
                // Smoothstep (5.0.0) : l'ancien |y| linéaire créait un
                // pli de silhouette à l'équateur.
                float tt = Mathf.Abs(y) * 2f;
                radius *= 1f - taper * 0.7f * tt * tt * (3f - 2f * tt);
                profile[i] = new Vector2(Mathf.Max(0f, radius), y);
            }
            profile[0].x = 0f;
            profile[rings].x = 0f;
            Mesh mesh = BuildLathe(profile, tier == 0 ? 28 : tier == 1 ? 22 : 16,
                "PND_Blob_" + key);
            BlobCache[key] = mesh;
            return mesh;
        }

        private static Mesh TeardropMesh()
        {
            if (_teardrop != null) return _teardrop;
            // Pointe en haut, ventre bas : profil unitaire (hauteur 1, rayon 0,5).
            Vector2[] profile =
            {
                new Vector2(0.00f, -0.50f), new Vector2(0.30f, -0.46f),
                new Vector2(0.46f, -0.34f), new Vector2(0.50f, -0.18f),
                new Vector2(0.46f,  0.00f), new Vector2(0.36f,  0.18f),
                new Vector2(0.22f,  0.34f), new Vector2(0.10f,  0.45f),
                new Vector2(0.00f,  0.50f)
            };
            _teardrop = BuildLathe(profile, 26, "PND_Teardrop");
            return _teardrop;
        }

        private static Mesh RoundedBoxMesh(Vector3 size, float radius)
        {
            size = new Vector3(Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y), Mathf.Max(0.01f, size.z));
            radius = Mathf.Clamp(radius, 0.001f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.5f);
            long key = ((long)Mathf.Clamp(Mathf.RoundToInt(size.x * 100f), 0, 16000) << 42)
                     | ((long)Mathf.Clamp(Mathf.RoundToInt(size.y * 100f), 0, 16000) << 28)
                     | ((long)Mathf.Clamp(Mathf.RoundToInt(size.z * 100f), 0, 16000) << 14)
                     | (long)Mathf.Clamp(Mathf.RoundToInt(radius * 100f), 0, 16000);
            Mesh cached;
            if (RoundedBoxCache.TryGetValue(key, out cached) && cached != null) return cached;

            // Cube subdivisé projeté sur la boîte arrondie, sommets soudés
            // par position quantifiée => normales lisses sur les coins.
            // Subdivisions par arête : 6 = coins vraiment ronds 5.0.0
            // (~430 tris) pour les grandes pièces ; petites boîtes
            // (cadeaux, boutons) à 4/5, normales lisses inchangées.
            float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            int div = maxDim <= 0.55f ? 4 : maxDim <= 1.1f ? 5 : 6;
            Vector3 half = size * 0.5f;
            Vector3 inner = half - new Vector3(radius, radius, radius);
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            Dictionary<long, int> weld = new Dictionary<long, int>();
            // Soudure par face uniquement : souder entre faces gardait
            // l'UV de la première face sur tout le coin (texture
            // étirée). Les normales, elles, sont soudées par position
            // dans MakeMesh : coins lisses, UV propres par face.

            // 6 faces : (normale, axe U, axe V)
            Vector3[] normals =
            {
                Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
            };
            for (int face = 0; face < 6; face++)
            {
                Vector3 n = normals[face];
                Vector3 uAxis = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 vAxis = Vector3.Cross(n, uAxis);
                int[,] grid = new int[div + 1, div + 1];
                for (int iy = 0; iy <= div; iy++)
                {
                    for (int ix = 0; ix <= div; ix++)
                    {
                        float fu = ix / (float)div * 2f - 1f;
                        float fv = iy / (float)div * 2f - 1f;
                        Vector3 p = new Vector3(n.x * half.x, n.y * half.y, n.z * half.z)
                                  + new Vector3(uAxis.x * fu * half.x, uAxis.y * fu * half.y, uAxis.z * fu * half.z)
                                  + new Vector3(vAxis.x * fv * half.x, vAxis.y * fv * half.y, vAxis.z * fv * half.z);
                        Vector3 q = new Vector3(
                            Mathf.Clamp(p.x, -inner.x, inner.x),
                            Mathf.Clamp(p.y, -inner.y, inner.y),
                            Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 d = p - q;
                        Vector3 pos = d.sqrMagnitude > 0.000001f ? q + d.normalized * radius : p;
                        long wkey = ((long)Mathf.Clamp(Mathf.RoundToInt((pos.x + 8f) * 250f), 0, 4000) << 42)
                                  | ((long)Mathf.Clamp(Mathf.RoundToInt((pos.y + 8f) * 250f), 0, 4000) << 21)
                                  | (long)Mathf.Clamp(Mathf.RoundToInt((pos.z + 8f) * 250f), 0, 4000);
                        int index;
                        if (!weld.TryGetValue(wkey, out index))
                        {
                            index = v.Count;
                            weld[wkey] = index;
                            v.Add(pos);
                            uv.Add(new Vector2(ix / (float)div, iy / (float)div));
                        }
                        grid[ix, iy] = index;
                    }
                }
                for (int iy = 0; iy < div; iy++)
                {
                    for (int ix = 0; ix < div; ix++)
                    {
                        int a = grid[ix, iy], b = grid[ix + 1, iy];
                        int c = grid[ix, iy + 1], d = grid[ix + 1, iy + 1];
                        // Orientation sortante vérifiée par le produit vectoriel.
                        Vector3 triN = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                        if (Vector3.Dot(triN, n) >= 0f)
                        {
                            t.Add(a); t.Add(b); t.Add(c);
                            t.Add(b); t.Add(d); t.Add(c);
                        }
                        else
                        {
                            t.Add(a); t.Add(c); t.Add(b);
                            t.Add(b); t.Add(c); t.Add(d);
                        }
                    }
                }
            }
            Mesh mesh = MakeMesh("PND_RoundedBox", v, t, uv, true);
            RoundedBoxCache[key] = mesh;
            return mesh;
        }

        // ---------- courbes : Catmull-Rom + transport parallèle ----------
        private static List<Vector3> SampleCurve(Vector3[] points, int samplesPerSegment)
        {
            List<Vector3> samples = new List<Vector3>();
            if (points == null || points.Length == 0) return samples;
            if (points.Length == 1) { samples.Add(points[0]); samples.Add(points[0]); return samples; }
            if (points.Length == 2)
            {
                for (int i = 0; i <= samplesPerSegment; i++)
                    samples.Add(Vector3.Lerp(points[0], points[1], i / (float)samplesPerSegment));
                return samples;
            }
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 p0 = points[Mathf.Max(0, i - 1)];
                Vector3 p1 = points[i];
                Vector3 p2 = points[i + 1];
                Vector3 p3 = points[Mathf.Min(points.Length - 1, i + 2)];
                int steps = samplesPerSegment;
                for (int s = 0; s < steps; s++)
                {
                    float u = s / (float)steps;
                    float u2 = u * u, u3 = u2 * u;
                    samples.Add(0.5f * ((2f * p1) + (-p0 + p2) * u
                        + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2
                        + (-p0 + 3f * p1 - 3f * p2 + p3) * u3));
                }
            }
            samples.Add(points[points.Length - 1]);
            return samples;
        }

        private static int SamplesFor(Vector3[] points)
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += Vector3.Distance(points[i - 1], points[i]);
            // ~14 échantillons par unité (5.0.0), borné pour le mobile.
            int total = Mathf.Clamp(Mathf.RoundToInt(length * 14f), 6, 48);
            return Mathf.Max(2, total / Mathf.Max(1, points.Length - 1));
        }

        /// <summary>Repères (tangente, normale, binormale) sans vrille brutale.</summary>
        private static void CurveFrames(List<Vector3> samples, Vector3 sideHint,
            out Vector3[] tangents, out Vector3[] sides, out Vector3[] ups)
        {
            int count = samples.Count;
            tangents = new Vector3[count];
            sides = new Vector3[count];
            ups = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 a = samples[Mathf.Max(0, i - 1)];
                Vector3 b = samples[Mathf.Min(count - 1, i + 1)];
                Vector3 tan = b - a;
                tangents[i] = tan.sqrMagnitude > 0.000001f ? tan.normalized : Vector3.forward;
            }
            Vector3 side = sideHint - tangents[0] * Vector3.Dot(sideHint, tangents[0]);
            if (side.sqrMagnitude < 0.001f)
            {
                side = Vector3.Cross(tangents[0], Vector3.up);
                if (side.sqrMagnitude < 0.001f) side = Vector3.Cross(tangents[0], Vector3.right);
            }
            side.Normalize();
            for (int i = 0; i < count; i++)
            {
                // Transport parallèle : reprojeter le côté sur le plan normal.
                side = side - tangents[i] * Vector3.Dot(side, tangents[i]);
                if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(tangents[i], Vector3.up);
                side.Normalize();
                sides[i] = side;
                ups[i] = Vector3.Cross(tangents[i], side).normalized;
            }
        }

        private static Mesh BuildTube(Vector3[] points, float radiusStart, float radiusEnd,
            int radialSegments, float flatten, string meshName)
        {
            radialSegments = Mathf.Clamp(radialSegments, 6, 18);
            if (points == null || points.Length < 2)
                return MakeMesh(meshName, new List<Vector3>(), new List<int>());
            List<Vector3> samples = SampleCurve(points, SamplesFor(points));
            Vector3[] tangents, sides, ups;
            CurveFrames(samples, Vector3.right, out tangents, out sides, out ups);

            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            int count = samples.Count;

            // Dômes d'extrémité : anneaux resserrés au-delà des bouts.
            AddTubeRing(v, uv, samples[0] - tangents[0] * radiusStart * 0.85f,
                sides[0], ups[0], radiusStart * 0.18f, flatten, radialSegments, 0f);
            for (int i = 0; i < count; i++)
            {
                float f = count > 1 ? i / (float)(count - 1) : 0f;
                float radius = Mathf.Lerp(radiusStart, radiusEnd, f);
                // Renflement organique +5 % au milieu (5.0.0) : un tube
                // à rayon strictement constant se lit « tuyau ».
                radius *= 1f + 0.05f * Mathf.Sin(f * Mathf.PI);
                AddTubeRing(v, uv, samples[i], sides[i], ups[i], radius, flatten, radialSegments, f);
            }
            AddTubeRing(v, uv, samples[count - 1] + tangents[count - 1] * radiusEnd * 0.85f,
                sides[count - 1], ups[count - 1], radiusEnd * 0.18f, flatten, radialSegments, 1f);

            int rings = count + 2;
            int ringVerts = radialSegments + 1; // + doublon de couture
            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < radialSegments; j++)
                {
                    int a0 = i * ringVerts + j, a1 = a0 + 1;
                    int b0 = (i + 1) * ringVerts + j, b1 = b0 + 1;
                    t.Add(a0); t.Add(a1); t.Add(b0);
                    t.Add(a1); t.Add(b1); t.Add(b0);
                }
            }
            return MakeMesh(meshName, v, t, uv, true);
        }

        private static void AddTubeRing(List<Vector3> v, List<Vector2> uv, Vector3 center,
            Vector3 side, Vector3 up, float radius, float flatten, int radialSegments, float vCoord)
        {
            // j = radialSegments : doublon de couture (U=1), sinon la
            // texture traverse tout l'intervalle en une bande étirée.
            for (int j = 0; j <= radialSegments; j++)
            {
                float a = j / (float)radialSegments * Mathf.PI * 2f;
                v.Add(center + side * (Mathf.Cos(a) * radius) + up * (Mathf.Sin(a) * radius * flatten));
                uv.Add(new Vector2(j / (float)radialSegments, vCoord));
            }
        }

        private static Mesh BuildRibbon(Vector3[] points, float width, float thickness,
            Vector3 sideHint, string meshName)
        {
            if (points == null || points.Length < 2)
                return MakeMesh(meshName, new List<Vector3>(), new List<int>());
            List<Vector3> samples = SampleCurve(points, SamplesFor(points));
            Vector3[] tangents, sides, ups;
            CurveFrames(samples, sideHint, out tangents, out sides, out ups);
            int count = samples.Count;
            float hw = width * 0.5f, ht = thickness * 0.5f;

            // Section super-elliptique bombée (5.0.0) : fini le ruban
            // « carton » à 4 faces plates et arêtes vives. 16 points
            // de section, faces larges légèrement couronnées, coins
            // ronds, normales analytiques (gradient de la super-
            // ellipse) pour un shading continu type tissu épais.
            const int section = 16;
            var secPos = new Vector2[section + 1];
            var secNormal = new Vector2[section + 1];
            for (int j = 0; j <= section; j++)
            {
                float a = j / (float)section * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                // Exposant 0,5 = super-ellipse d'ordre 4 (carré doux).
                float x = hw * Mathf.Sign(ca) * Mathf.Sqrt(Mathf.Abs(ca));
                float y = ht * Mathf.Sign(sa) * Mathf.Sqrt(Mathf.Abs(sa));
                secPos[j] = new Vector2(x, y);
                Vector2 grad = new Vector2(
                    x / Mathf.Max(0.0001f, hw * hw),
                    y / Mathf.Max(0.0001f, ht * ht));
                secNormal[j] = grad.sqrMagnitude > 0.000001f
                    ? grad.normalized : new Vector2(ca, sa);
            }

            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Vector3> normals = new List<Vector3>();
            List<int> t = new List<int>();
            int ringVerts = section + 1; // + doublon de couture UV
            for (int i = 0; i < count; i++)
            {
                float f = count > 1 ? i / (float)(count - 1) : 0f;
                for (int j = 0; j <= section; j++)
                {
                    v.Add(samples[i] + sides[i] * secPos[j].x
                        + ups[i] * secPos[j].y);
                    uv.Add(new Vector2(j / (float)section, f));
                    normals.Add((sides[i] * secNormal[j].x
                        + ups[i] * secNormal[j].y).normalized);
                }
            }
            for (int i = 0; i < count - 1; i++)
            {
                for (int j = 0; j < section; j++)
                {
                    int a0 = i * ringVerts + j, a1 = a0 + 1;
                    int b0 = (i + 1) * ringVerts + j, b1 = b0 + 1;
                    // Même sens que l'ancien ruban (faces sortantes).
                    t.Add(a0); t.Add(a1); t.Add(b0);
                    t.Add(a1); t.Add(b1); t.Add(b0);
                }
            }
            // Capuchons de bout en éventail (normale = tangente).
            for (int end = 0; end < 2; end++)
            {
                int station = end == 0 ? 0 : count - 1;
                int center = v.Count;
                v.Add(samples[station]);
                uv.Add(new Vector2(0.5f, 0.5f));
                normals.Add(end == 0 ? -tangents[station] : tangents[station]);
                int ring = v.Count;
                for (int j = 0; j < section; j++)
                {
                    v.Add(samples[station] + sides[station] * secPos[j].x
                        + ups[station] * secPos[j].y);
                    uv.Add(new Vector2(secPos[j].x / Mathf.Max(0.001f, width) + 0.5f,
                        secPos[j].y / Mathf.Max(0.001f, thickness) + 0.5f));
                    normals.Add(end == 0 ? -tangents[station] : tangents[station]);
                }
                for (int j = 0; j < section; j++)
                {
                    int cur = ring + j, next = ring + (j + 1) % section;
                    if (end == 0) { t.Add(center); t.Add(next); t.Add(cur); }
                    else { t.Add(center); t.Add(cur); t.Add(next); }
                }
            }
            return MakeMesh(meshName, v, t, uv, false, false, normals);
        }

        private static Mesh _coneMid, _coneLow;

        private static Mesh ConeMesh(int tier)
        {
            if (tier == 0 && _cone != null) return _cone;
            if (tier == 1 && _coneMid != null) return _coneMid;
            if (tier == 2 && _coneLow != null) return _coneLow;
            // Cône organique 5.0.0 : flanc légèrement convexe (sapin,
            // bonnet, toit), base biseautée, pointe arrondie — fini le
            // triangle droit « fait main ». Bbox inchangée (rayon 0,5,
            // hauteur 1) ; doublon de base = arête du dessous nette.
            Vector2[] profile =
            {
                new Vector2(0f, -0.5f), new Vector2(0.44f, -0.5f),
                new Vector2(0.44f, -0.5f), new Vector2(0.5f, -0.44f),
                new Vector2(0.43f, -0.30f), new Vector2(0.375f, -0.20f),
                new Vector2(0.325f, -0.10f), new Vector2(0.285f, 0f),
                new Vector2(0.24f, 0.10f), new Vector2(0.20f, 0.18f),
                new Vector2(0.155f, 0.26f), new Vector2(0.12f, 0.33f),
                new Vector2(0.085f, 0.40f), new Vector2(0.055f, 0.44f),
                new Vector2(0.03f, 0.485f), new Vector2(0f, 0.5f)
            };
            int segments = tier == 0 ? 28 : tier == 1 ? 22 : 16;
            Mesh mesh = BuildLathe(profile, segments, "PND_Cone" + tier);
            if (tier == 0) _cone = mesh;
            else if (tier == 1) _coneMid = mesh;
            else _coneLow = mesh;
            return mesh;
        }

        private static Mesh PyramidMesh()
        {
            if (_pyramid != null) return _pyramid;
            Vector3 apex = new Vector3(0f, 0.5f, 0f);
            Vector3[] c =
            {
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, 0.5f)
            };
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                int b = v.Count;
                v.Add(apex); v.Add(c[(i + 1) % 4]); v.Add(c[i]);
                uv.Add(new Vector2(0.5f, 1f));
                uv.Add(new Vector2(1f, 0f));
                uv.Add(new Vector2(0f, 0f));
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            int q = v.Count;
            v.Add(c[0]); v.Add(c[1]); v.Add(c[2]); v.Add(c[3]);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
            uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
            t.Add(q); t.Add(q + 1); t.Add(q + 2);
            t.Add(q); t.Add(q + 2); t.Add(q + 3);
            _pyramid = MakeMesh("PND_Pyramid", v, t, uv);
            return _pyramid;
        }

        private static Mesh WedgeMesh()
        {
            if (_wedge != null) return _wedge;
            // Bas -Z, haut +Z. y bas = -0.5, y haut = +0.5.
            Vector3 a = new Vector3(-0.5f, -0.5f, -0.5f); // bas avant gauche
            Vector3 b = new Vector3(0.5f, -0.5f, -0.5f);  // bas avant droit
            Vector3 c = new Vector3(0.5f, -0.5f, 0.5f);   // bas arrière droit
            Vector3 d = new Vector3(-0.5f, -0.5f, 0.5f);  // bas arrière gauche
            Vector3 e = new Vector3(0.5f, 0.5f, 0.5f);    // haut arrière droit
            Vector3 f = new Vector3(-0.5f, 0.5f, 0.5f);   // haut arrière gauche
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            // pente (face visible joueur, normale haut/avant)
            AddQuad(v, uv, t, a, f, e, b);
            // dos vertical
            AddQuad(v, uv, t, c, e, f, d);
            // dessous
            AddQuad(v, uv, t, a, b, c, d);
            // côtés triangulaires
            int s = v.Count;
            v.Add(a); v.Add(d); v.Add(f);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
            uv.Add(new Vector2(1f, 1f));
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            s = v.Count;
            v.Add(b); v.Add(e); v.Add(c);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 1f));
            uv.Add(new Vector2(1f, 0f));
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            _wedge = MakeMesh("PND_Wedge", v, t, uv);
            return _wedge;
        }

        private static void AddQuad(List<Vector3> v, List<Vector2> uv,
            List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            int b = v.Count;
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            // UV 0..1 par face : sans elles, pas de tangentes et le
            // bump/detail des matériaux Lit est dégénéré (P0-4).
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
            uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
            t.Add(b); t.Add(b + 1); t.Add(b + 2);
            t.Add(b); t.Add(b + 2); t.Add(b + 3);
        }

        private static Mesh StarMesh()
        {
            if (_star != null) return _star;
            const int points = 5;
            Vector3[] outline = new Vector3[points * 2];
            for (int i = 0; i < points * 2; i++)
            {
                float radius = (i % 2 == 0) ? 0.5f : 0.21f;
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / points;
                outline[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            }
            // Étoile « gemme » biseautée (5.0.0) : anneau médian plein,
            // faces avant/arrière réduites à 86 % — reflets de facettes
            // premium au lieu d'une plaque extrudée à arêtes vives.
            // Bbox inchangée (diamètre 1, épaisseur 0,18).
            const float depth = 0.09f;
            float[] ringZ = { -depth, 0f, depth };
            float[] ringScale = { 0.86f, 1f, 0.86f };
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            int[] ringStart = new int[3];
            for (int ring = 0; ring < 3; ring++)
            {
                ringStart[ring] = v.Count;
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector3 p = outline[i] * ringScale[ring];
                    p.z = ringZ[ring];
                    v.Add(p);
                    uv.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
                }
            }
            // Biseaux avant -> médian -> arrière (même sens sortant
            // que l'ancienne tranche).
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < outline.Length; i++)
                {
                    int next = (i + 1) % outline.Length;
                    AddQuad(v, uv, t,
                        v[ringStart[ring] + i], v[ringStart[ring] + next],
                        v[ringStart[ring + 1] + next], v[ringStart[ring + 1] + i]);
                }
            }
            // Faces avant (-Z, caméra) et arrière (+Z) en éventail.
            for (int side = 0; side < 2; side++)
            {
                int ring = side == 0 ? 0 : 2;
                int center = v.Count;
                v.Add(new Vector3(0f, 0f, ringZ[ring]));
                uv.Add(new Vector2(0.5f, 0.5f));
                int fan = v.Count;
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector3 p = outline[i] * ringScale[ring];
                    p.z = ringZ[ring];
                    v.Add(p);
                    uv.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
                }
                for (int i = 0; i < outline.Length; i++)
                {
                    int cur = fan + i;
                    int next = fan + (i + 1) % outline.Length;
                    if (side == 0) { t.Add(center); t.Add(next); t.Add(cur); }
                    else { t.Add(center); t.Add(cur); t.Add(next); }
                }
            }
            _star = MakeMesh("PND_Star", v, t, uv);
            return _star;
        }

        private static Mesh TorusMesh(float radius, float tube)
        {
            long key = ((long)Mathf.RoundToInt(radius * 1000f) << 32)
                     | (uint)Mathf.RoundToInt(tube * 1000f);
            Mesh cached;
            if (TorusCache.TryGetValue(key, out cached) && cached != null) return cached;
            // 5.0.0 : 32x14 gros plan ; petits anneaux (halos, boutons,
            // anneaux de pièce) allégés par diamètre extérieur.
            float outer = (radius + tube) * 2f;
            int ringSeg = outer <= 0.55f ? 20 : outer <= 1.15f ? 26 : 32;
            int tubeSeg = outer <= 0.55f ? 10 : outer <= 1.15f ? 12 : 14;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            // Doublons de couture sur les DEUX axes (U anneau, V tube) :
            // sans eux, l'interpolation UV retraverse toute la texture
            // en une bande étirée visible sur l'arche/anneau de
            // sélection. Normales soudées par position dans MakeMesh.
            for (int i = 0; i <= ringSeg; i++)
            {
                float a = i / (float)ringSeg * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= tubeSeg; j++)
                {
                    float b = j / (float)tubeSeg * Mathf.PI * 2f;
                    v.Add(center + radial * (Mathf.Cos(b) * tube) + Vector3.forward * (Mathf.Sin(b) * tube));
                    uv.Add(new Vector2(i / (float)ringSeg, j / (float)tubeSeg));
                }
            }
            int tubeVerts = tubeSeg + 1;
            for (int i = 0; i < ringSeg; i++)
            {
                for (int j = 0; j < tubeSeg; j++)
                {
                    int p0 = i * tubeVerts + j;
                    int p1 = (i + 1) * tubeVerts + j;
                    t.Add(p0); t.Add(p1); t.Add(p0 + 1);
                    t.Add(p0 + 1); t.Add(p1); t.Add(p1 + 1);
                }
            }
            Mesh mesh = MakeMesh("PND_Torus_" + key, v, t, uv, true);
            TorusCache[key] = mesh;
            return mesh;
        }

        private static Mesh TorusArcMesh(float radius, float tube,
            float startDeg, float sweepDeg)
        {
            sweepDeg = Mathf.Clamp(sweepDeg, 5f, 360f);
            long key = (1L << 60) | ((long)Mathf.RoundToInt(radius * 1000f) << 42)
                     | ((long)Mathf.RoundToInt(tube * 1000f) << 28)
                     | ((long)Mathf.RoundToInt(Mathf.Repeat(startDeg, 360f)) << 14)
                     | (long)Mathf.RoundToInt(sweepDeg);
            Mesh cached;
            if (TorusCache.TryGetValue(key, out cached) && cached != null) return cached;
            float outer = (radius + tube) * 2f;
            int fullSeg = outer <= 0.55f ? 20 : outer <= 1.15f ? 26 : 32;
            int ringSeg = Mathf.Clamp(
                Mathf.RoundToInt(fullSeg * sweepDeg / 360f), 4, fullSeg);
            int tubeSeg = outer <= 0.55f ? 10 : outer <= 1.15f ? 12 : 14;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i <= ringSeg; i++)
            {
                float a = (startDeg + sweepDeg * i / ringSeg) * Mathf.Deg2Rad;
                Vector3 center = new Vector3(Mathf.Cos(a) * radius,
                    Mathf.Sin(a) * radius, 0f);
                Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= tubeSeg; j++)
                {
                    float b = j / (float)tubeSeg * Mathf.PI * 2f;
                    v.Add(center + radial * (Mathf.Cos(b) * tube)
                        + Vector3.forward * (Mathf.Sin(b) * tube));
                    uv.Add(new Vector2(i / (float)ringSeg, j / (float)tubeSeg));
                }
            }
            int tubeVerts = tubeSeg + 1;
            for (int i = 0; i < ringSeg; i++)
            {
                for (int j = 0; j < tubeSeg; j++)
                {
                    int p0 = i * tubeVerts + j;
                    int p1 = (i + 1) * tubeVerts + j;
                    t.Add(p0); t.Add(p1); t.Add(p0 + 1);
                    t.Add(p0 + 1); t.Add(p1); t.Add(p1 + 1);
                }
            }
            // Capuchons d'extrémité en éventail (sauf anneau fermé).
            if (sweepDeg < 359f)
            {
                for (int end = 0; end < 2; end++)
                {
                    float a = (end == 0 ? startDeg
                        : startDeg + sweepDeg) * Mathf.Deg2Rad;
                    int center = v.Count;
                    v.Add(new Vector3(Mathf.Cos(a) * radius,
                        Mathf.Sin(a) * radius, 0f));
                    uv.Add(new Vector2(end, 0.5f));
                    int ring = end == 0 ? 0 : ringSeg * tubeVerts;
                    for (int j = 0; j < tubeSeg; j++)
                    {
                        int cur = ring + j, next = ring + j + 1;
                        if (end == 0) { t.Add(center); t.Add(next); t.Add(cur); }
                        else { t.Add(center); t.Add(cur); t.Add(next); }
                    }
                }
            }
            Mesh mesh = MakeMesh("PND_TorusArc_" + key, v, t, uv, true);
            TorusCache[key] = mesh;
            return mesh;
        }
    }
}
