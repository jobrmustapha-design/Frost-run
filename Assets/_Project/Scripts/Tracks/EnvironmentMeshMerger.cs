using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    /// <summary>
    /// Fusion statique du décor d'un segment : tous les MeshRenderers
    /// statiques partageant le même matériau (et le même mode d'ombre /
    /// sortingOrder) sont combinés en UN mesh par matériau. Un segment
    /// riche de ~600 pièces passe ainsi à ~45-70 renderers, ce qui laisse
    /// la place à beaucoup plus de décor sans exploser les draw calls.
    ///
    /// Exclusions volontaires :
    ///  - sous-arbres « Anim_ » (animés par EnvironmentAnimator),
    ///  - TextMesh (panneaux), ParticleSystems,
    ///  - meshes non lisibles (sécurité : laissés tels quels).
    /// Deux tiers de distance : les pièces sous un groupe « Far_ »
    /// (montagnes, forêt silhouette, château lointain) sont fusionnées à
    /// part (préfixe MergedFar_) pour pouvoir être culées au loin par
    /// EnvironmentDirector. Aucune allocation par frame : tout se joue à
    /// la construction, une fois par décor poolé.
    /// </summary>
    public static class EnvironmentMeshMerger
    {
        private class Bucket
        {
            public Material Material;
            public ShadowCastingMode ShadowMode;
            public bool ReceiveShadows;
            public int SortingOrder;
            public bool Far;
            public readonly List<Vector3> Vertices = new List<Vector3>(1024);
            public readonly List<Vector3> Normals = new List<Vector3>(1024);
            public readonly List<Vector2> Uvs = new List<Vector2>(1024);
            public readonly List<int> Triangles = new List<int>(2048);
            public int SourceCount;
        }

        /// <summary>
        /// Fusionne le décor sous root (en place). Retourne le nombre de
        /// renderers restants (fusionnés + exclus). root doit être à
        /// l'origine (position/rotation identité, échelle 1) au moment de
        /// l'appel — c'est le cas à la construction en factory.
        /// </summary>
        public static int MergeStaticDecor(GameObject root)
        {
            if (root == null) return 0;
            Transform rootTransform = root.transform;
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            var buckets = new Dictionary<long, Bucket>();
            var bucketList = new List<Bucket>();
            var consumed = new List<GameObject>();

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                if (renderer == null || renderer.sharedMaterial == null) continue;
                GameObject go = renderer.gameObject;
                if (go == root) continue;
                if (go.GetComponent<TextMesh>() != null) continue;
                if (HasAnimatedAncestor(go.transform, rootTransform)) continue;
                MeshFilter filter = go.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                Mesh source = filter.sharedMesh;
                if (!source.isReadable || source.vertexCount == 0) continue;

                bool far = HasFarAncestor(go.transform, rootTransform);
                long key = BucketKey(renderer, far);
                Bucket bucket;
                if (!buckets.TryGetValue(key, out bucket))
                {
                    bucket = new Bucket
                    {
                        Material = renderer.sharedMaterial,
                        ShadowMode = renderer.shadowCastingMode,
                        ReceiveShadows = renderer.receiveShadows,
                        SortingOrder = renderer.sortingOrder,
                        Far = far,
                    };
                    buckets[key] = bucket;
                    bucketList.Add(bucket);
                }
                AppendMesh(bucket, source, go.transform, rootTransform);
                bucket.SourceCount++;
                consumed.Add(go);
            }

            // Matériaux distincts = renderers fusionnés. On ne fusionne pas
            // un bucket d'une seule pièce (aucun gain, mesh dupliqué).
            int mergedRenderers = 0;
            for (int i = 0; i < bucketList.Count; i++)
            {
                Bucket bucket = bucketList[i];
                if (bucket.SourceCount < 2 || bucket.Triangles.Count == 0) continue;
                Mesh mesh = new Mesh
                {
                    name = (bucket.Far ? "PND_MergedFar_" : "PND_Merged_") + bucket.Material.name,
                    hideFlags = HideFlags.DontSave,
                };
                mesh.SetVertices(bucket.Vertices);
                mesh.SetNormals(bucket.Normals);
                mesh.SetUVs(0, bucket.Uvs);
                mesh.SetTriangles(bucket.Triangles, 0);
                mesh.RecalculateBounds();

                GameObject merged = new GameObject(
                    (bucket.Far ? "MergedFar_" : "Merged_") + bucket.Material.name);
                merged.transform.SetParent(rootTransform, false);
                merged.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mergedRenderer = merged.AddComponent<MeshRenderer>();
                mergedRenderer.sharedMaterial = bucket.Material;
                mergedRenderer.shadowCastingMode = bucket.ShadowMode;
                mergedRenderer.receiveShadows = bucket.ReceiveShadows;
                mergedRenderer.sortingOrder = bucket.SortingOrder;
                mergedRenderers++;
            }

            // Détruire les pièces consommées dont le bucket a été fusionné ;
            // celles d'un bucket unitaire restent en place.
            var mergedKeys = new HashSet<long>();
            for (int i = 0; i < bucketList.Count; i++)
                if (bucketList[i].SourceCount >= 2 && bucketList[i].Triangles.Count > 0)
                    mergedKeys.Add(BucketKeyOf(bucketList[i]));

            int remaining = mergedRenderers;
            for (int i = 0; i < consumed.Count; i++)
            {
                GameObject go = consumed[i];
                MeshRenderer renderer = go.GetComponent<MeshRenderer>();
                bool far = HasFarAncestor(go.transform, rootTransform);
                if (renderer != null && mergedKeys.Contains(BucketKey(renderer, far)))
                {
                    if (Application.isPlaying) Object.Destroy(go);
                    else Object.DestroyImmediate(go);
                }
                else
                {
                    remaining++;
                }
            }

            // Renderers exclus (animés, labels) : comptés pour le budget.
            MeshRenderer[] after = root.GetComponentsInChildren<MeshRenderer>(true);
            return after.Length;
        }

        private static long BucketKey(MeshRenderer renderer, bool far)
        {
            long key = renderer.sharedMaterial.GetInstanceID();
            key = key * 31 + (int)renderer.shadowCastingMode;
            key = key * 31 + (renderer.receiveShadows ? 1 : 0);
            key = key * 31 + (renderer.sortingOrder + 16);
            key = key * 31 + (far ? 1 : 0);
            return key;
        }

        private static long BucketKeyOf(Bucket bucket)
        {
            long key = bucket.Material.GetInstanceID();
            key = key * 31 + (int)bucket.ShadowMode;
            key = key * 31 + (bucket.ReceiveShadows ? 1 : 0);
            key = key * 31 + (bucket.SortingOrder + 16);
            key = key * 31 + (bucket.Far ? 1 : 0);
            return key;
        }

        private static bool HasAnimatedAncestor(Transform t, Transform root)
        {
            while (t != null && t != root)
            {
                if (t.name.StartsWith("Anim_")) return true;
                t = t.parent;
            }
            return false;
        }

        private static bool HasFarAncestor(Transform t, Transform root)
        {
            while (t != null && t != root)
            {
                if (t.name.StartsWith("Far_")) return true;
                t = t.parent;
            }
            return false;
        }

        private static void AppendMesh(Bucket bucket, Mesh source,
            Transform sourceTransform, Transform root)
        {
            // Matrice locale au segment (root est à l'origine à la construction).
            Matrix4x4 matrix = root.worldToLocalMatrix * sourceTransform.localToWorldMatrix;
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uvs = source.uv;
            int[] triangles = source.triangles;
            int offset = bucket.Vertices.Count;
            bool hasNormals = normals != null && normals.Length == vertices.Length;
            bool hasUvs = uvs != null && uvs.Length == vertices.Length;
            for (int i = 0; i < vertices.Length; i++)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(vertices[i]));
                Vector3 n = hasNormals
                    ? normalMatrix.MultiplyVector(normals[i]).normalized
                    : Vector3.up;
                bucket.Normals.Add(n);
                bucket.Uvs.Add(hasUvs ? uvs[i] : Vector2.zero);
            }
            for (int i = 0; i < triangles.Length; i++)
                bucket.Triangles.Add(offset + triangles[i]);
        }
    }
}
