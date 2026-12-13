using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    /// <summary>
    /// Fabrique de primitives stylisées partagées (aucun modèle externe).
    /// Convention : le héros regarde +Z, la caméra est derrière (-Z).
    /// Tous les colliders sont retirés (collision logique côté gameplay),
    /// les matériaux viennent de MaterialLibrary (partagés).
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

        // ---------- primitives Unity ----------
        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return Spawn(PrimitiveType.Cube, parent, name, pos, size, mat, euler, castShadow);
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return Spawn(PrimitiveType.Sphere, parent, name, pos, size, mat, euler, castShadow);
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat,
            bool castShadow = true)
        {
            return Spawn(PrimitiveType.Sphere, parent, name, pos,
                new Vector3(diameter, diameter, diameter), mat, Vector3.zero, castShadow);
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat,
            Vector3 euler, bool castShadow = true)
        {
            return Spawn(PrimitiveType.Sphere, parent, name, pos,
                new Vector3(diameter, diameter, diameter), mat, euler, castShadow);
        }

        /// <summary>Cylindre axe Y, rayon + hauteur totaux.</summary>
        public static GameObject Cylinder(Transform parent, string name, Vector3 pos, float radius, float height,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = true)
        {
            // Primitive Unity : rayon 0.5, hauteur 2.
            return Spawn(PrimitiveType.Cylinder, parent, name, pos,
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
            // Primitive Unity : rayon 0.5, hauteur totale 2 (cylindre 1 + 2 hémisphères).
            float sy = Mathf.Max(0.05f, (height - diameter) * 0.5f + diameter * 0.5f);
            return Spawn(PrimitiveType.Capsule, parent, name, pos,
                new Vector3(diameter, sy, diameter), mat, euler, castShadow);
        }

        // ---------- meshes custom partagés ----------
        /// <summary>Cône pointe en haut (+Y), base en bas.</summary>
        public static GameObject Cone(Transform parent, string name, Vector3 pos, float radius, float height,
            Material mat, Vector3 euler = default(Vector3), bool castShadow = true)
        {
            return SpawnMesh(ConeMesh(), parent, name, pos,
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

        // ---------- texte world-space ----------
        private static Font _font;
        private static bool _fontSearched;

        /// <summary>Baloo2 via Resources, fallback police intégrée.</summary>
        public static Font GetFont()
        {
            if (_fontSearched) return _font;
            _fontSearched = true;
            _font = Resources.Load<Font>("Fonts/Baloo2");
            if (_font == null)
            {
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                catch { _font = null; }
            }
            if (_font == null)
            {
                try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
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

        // ---------- interne ----------
        private static GameObject Spawn(PrimitiveType type, Transform parent, string name, Vector3 pos,
            Vector3 scale, Material mat, Vector3 euler, bool castShadow)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            return Finish(go, parent, name, pos, scale, mat, euler, castShadow);
        }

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
        private static Mesh _cone, _pyramid, _wedge, _star;
        private static readonly Dictionary<int, Mesh> TorusCache = new Dictionary<int, Mesh>();

        private static Mesh MakeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            Mesh mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh ConeMesh()
        {
            if (_cone != null) return _cone;
            const int seg = 20;
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            Vector3 apex = new Vector3(0f, 0.5f, 0f);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                int b = v.Count;
                v.Add(apex); v.Add(p1); v.Add(p0);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                // capuchon de base
                int c = v.Count;
                v.Add(new Vector3(0f, -0.5f, 0f)); v.Add(p0); v.Add(p1);
                t.Add(c); t.Add(c + 1); t.Add(c + 2);
            }
            _cone = MakeMesh("PND_Cone", v, t);
            return _cone;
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
            List<int> t = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                int b = v.Count;
                v.Add(apex); v.Add(c[(i + 1) % 4]); v.Add(c[i]);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            int q = v.Count;
            v.Add(c[0]); v.Add(c[1]); v.Add(c[2]); v.Add(c[3]);
            t.Add(q); t.Add(q + 1); t.Add(q + 2);
            t.Add(q); t.Add(q + 2); t.Add(q + 3);
            _pyramid = MakeMesh("PND_Pyramid", v, t);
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
            List<int> t = new List<int>();
            // pente (face visible joueur, normale haut/avant)
            AddQuad(v, t, a, f, e, b);
            // dos vertical
            AddQuad(v, t, c, e, f, d);
            // dessous
            AddQuad(v, t, a, b, c, d);
            // côtés triangulaires
            int s = v.Count;
            v.Add(a); v.Add(d); v.Add(f);
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            s = v.Count;
            v.Add(b); v.Add(e); v.Add(c);
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            _wedge = MakeMesh("PND_Wedge", v, t);
            return _wedge;
        }

        private static void AddQuad(List<Vector3> v, List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            int b = v.Count;
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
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
            const float depth = 0.09f;
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            // face avant (-Z) et arrière (+Z) en éventail
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -depth : depth;
                int center = v.Count;
                v.Add(new Vector3(0f, 0f, z));
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector3 p = outline[i]; p.z = z; v.Add(p);
                }
                for (int i = 0; i < outline.Length; i++)
                {
                    int cur = center + 1 + i;
                    int next = center + 1 + (i + 1) % outline.Length;
                    if (side == 0) { t.Add(center); t.Add(next); t.Add(cur); }
                    else { t.Add(center); t.Add(cur); t.Add(next); }
                }
            }
            // tranche
            for (int i = 0; i < outline.Length; i++)
            {
                Vector3 p0 = outline[i];
                Vector3 p1 = outline[(i + 1) % outline.Length];
                AddQuad(v, t,
                    new Vector3(p0.x, p0.y, -depth), new Vector3(p1.x, p1.y, -depth),
                    new Vector3(p1.x, p1.y, depth), new Vector3(p0.x, p0.y, depth));
            }
            _star = MakeMesh("PND_Star", v, t);
            return _star;
        }

        private static Mesh TorusMesh(float radius, float tube)
        {
            int key = Mathf.RoundToInt(radius * 100f) * 1000 + Mathf.RoundToInt(tube * 100f);
            Mesh cached;
            if (TorusCache.TryGetValue(key, out cached) && cached != null) return cached;
            const int ringSeg = 24, tubeSeg = 10;
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i <= ringSeg; i++)
            {
                float a = i / (float)ringSeg * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= tubeSeg; j++)
                {
                    float b = j / (float)tubeSeg * Mathf.PI * 2f;
                    v.Add(center + radial * (Mathf.Cos(b) * tube) + Vector3.forward * (Mathf.Sin(b) * tube));
                }
            }
            for (int i = 0; i < ringSeg; i++)
            {
                for (int j = 0; j < tubeSeg; j++)
                {
                    int p0 = i * (tubeSeg + 1) + j;
                    int p1 = p0 + tubeSeg + 1;
                    t.Add(p0); t.Add(p1); t.Add(p0 + 1);
                    t.Add(p0 + 1); t.Add(p1); t.Add(p1 + 1);
                }
            }
            Mesh mesh = MakeMesh("PND_Torus_" + key, v, t);
            TorusCache[key] = mesh;
            return mesh;
        }
    }
}
