using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    /// <summary>Options de fusion statique (générique, réutilisable par
    /// tous les circuits/zones de la V2.0).</summary>
    public struct MergeOptions
    {
        /// <summary>Groupes à ne pas fusionner dans le scope parent
        /// (ils peuvent être fusionnés par un appel séparé sur leur
        /// racine : badge, kit train arrivant, etc.).</summary>
        public string[] ExcludedGroups;
        /// <summary>Quantifie les couleurs/émissions opaques sur une
        /// palette partagée : les centaines de teintes procédurales du
        /// décor retombent sur quelques dizaines de matériaux, donc
        /// quelques dizaines de draw calls par segment. À désactiver
        /// pour les objets gameplay aux couleurs de marque exactes
        /// (obstacles, collectibles : déjà en palette partagée).</summary>
        public bool QuantizePalette;
        /// <summary>Fusionne aussi à l'intérieur de chaque groupe
        /// « Anim_ » (scope local : l'animation du groupe est préservée,
        /// ses pièces statiques relatives sont combinées).</summary>
        public bool MergeAnimatedScopes;
        /// <summary>Sépare les petites pièces en tier « MergedDetail_ »
        /// masqué au loin par DecorCulling. À désactiver pour les items
        /// gameplay (obstacles/collectibles) : leur culling est global
        /// (TrackManager), le split ne faisait qu'ajouter un bucket —
        /// donc un draw call — par matériau partagé entre petite et
        /// grande pièce, sans aucun bénéfice de culling.</summary>
        public bool SplitDetailTier;

        public static MergeOptions Decor
        {
            get
            {
                return new MergeOptions
                {
                    ExcludedGroups = null,
                    QuantizePalette = true,
                    MergeAnimatedScopes = true,
                    SplitDetailTier = true,
                };
            }
        }

        public static MergeOptions Gameplay(string[] excludedGroups)
        {
            return new MergeOptions
            {
                ExcludedGroups = excludedGroups,
                QuantizePalette = false,
                MergeAnimatedScopes = true,
                SplitDetailTier = false,
            };
        }
    }

    /// <summary>Chiffres d'une fusion (mesure perf, journalisés à la
    /// construction des décors poolés).</summary>
    public struct MergeStats
    {
        public int RenderersBefore;
        public int RenderersAfter;
        public int Buckets;
        public int PiecesMerged;
        public long Triangles;
    }

    /// <summary>
    /// Fusion statique générique : tous les MeshRenderers statiques d'un
    /// scope partageant le même matériau résolu (et le même mode d'ombre)
    /// sont combinés en UN mesh par matériau. Scopes : la racine + chaque
    /// groupe « Anim_ » (fusion locale, animation préservée).
    ///
    /// Refonte 3.1 : quantification palette AFFINÉE (teinte 20->28 pas,
    /// saturation/valeur plus fines, smoothness 0,5 -> 0,25) — la
    /// quantification 1.3.0 écrasait toutes les matières du décor sur
    /// 3 finis (0 / 0,5 / 1) et des couleurs posterisées, une des
    /// causes du rendu « ancien ». Coût borné : les buckets restent
    /// partagés entre segments (cache statique), et la coupure
    /// d'ombre des petites pièces passe de 0,40 à 0,55 u pour
    /// compenser en passes d'ombre.
    ///
    /// Réductions 1.3.0 par rapport à la fusion 1.2.0 :
    ///  - quantification palette (option décor) : couleur HSV, émission,
    ///    metallic/smoothness retombent sur des paliers partagés entre
    ///    tous les segments/circuits (cache statique) ;
    ///  - matériaux pulsants (guirlandes) remappés sur 4 phases au lieu
    ///    de 8, émission quantifiée : moitié moins de buckets lumineux ;
    ///  - scopes Anim_ fusionnés localement (avant : exclus entiers) ;
    ///  - petites pièces (&lt; 0,4 u) : ombre coupée, elles rejoignent le
    ///    bucket sans ombre ; arrière-plan Far_ : jamais d'ombre ;
    ///  - receiveShadows/sortingOrder normalisés pour l'opaque ;
    ///  - chunking à 58 000 sommets (index 16 bits sans API dédiée).
    ///
    /// Exclusions volontaires : groupes nommés dans les options,
    /// TextMesh (panneaux), particules, meshes non lisibles ou
    /// multi-matériaux, pièces portant un script (sécurité), matériaux
    /// transparents quantifiés (fusion exacte seulement : le tri
    /// transparent reste celui d'origine).
    /// Deux tiers de distance : les pièces sous un groupe « Far_ » sont
    /// fusionnées à part (préfixe MergedFar_) pour le culling lointain
    /// (voir DecorCulling). Aucune allocation par frame : tout se joue à
    /// la construction, une fois par objet poolé. La racine doit être à
    /// l'origine (position/rotation identité, échelle 1) à l'appel.
    /// </summary>
    public static class EnvironmentMeshMerger
    {
        private const int MaxVerticesPerChunk = 58000;

        private class Bucket
        {
            public Material Material;
            public ShadowCastingMode ShadowMode;
            public bool ReceiveShadows;
            public int SortingOrder;
            public bool Far;
            public bool Detail;
            public readonly List<Vector3> Vertices = new List<Vector3>(1024);
            public readonly List<Vector3> Normals = new List<Vector3>(1024);
            public readonly List<Vector2> Uvs = new List<Vector2>(1024);
            public readonly List<int> Triangles = new List<int>(2048);
            public bool NeedsNormals;
            public int SourceCount;
            public int Chunks;
        }

        /// <summary>Fusion décor (compatibilité historique).</summary>
        public static int MergeStaticDecor(GameObject root)
        {
            return MergeStaticDecor(root, MergeOptions.Decor).RenderersAfter;
        }

        public static MergeStats MergeStaticDecor(GameObject root, MergeOptions options)
        {
            var stats = new MergeStats();
            if (root == null) return stats;
            stats.RenderersBefore =
                root.GetComponentsInChildren<MeshRenderer>(true).Length;

            // Scopes : racine + groupes Anim_ (hors groupes exclus).
            var scopes = new List<Transform> { root.transform };
            if (options.MergeAnimatedScopes)
                CollectAnimatedScopes(root.transform, options, scopes);

            for (int i = 0; i < scopes.Count; i++)
                MergeScope(scopes[i], options, ref stats);

            // Destroy est différé en play : les pièces fusionnées sont
            // encore dans la hiérarchie au moment du comptage, on les
            // retire du total (sinon le log affiche 99 -> 108).
            stats.RenderersAfter =
                root.GetComponentsInChildren<MeshRenderer>(true).Length
                - (Application.isPlaying ? stats.PiecesMerged : 0);
            return stats;
        }

        private static void CollectAnimatedScopes(Transform t,
            MergeOptions options, List<Transform> scopes)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform child = t.GetChild(i);
                if (IsExcluded(child.name, options)) continue;
                if (child.name.StartsWith("Anim_")) scopes.Add(child);
                CollectAnimatedScopes(child, options, scopes);
            }
        }

        private static bool IsExcluded(string name, MergeOptions options)
        {
            if (options.ExcludedGroups == null) return false;
            for (int i = 0; i < options.ExcludedGroups.Length; i++)
                if (name == options.ExcludedGroups[i]) return true;
            return false;
        }

        private static void MergeScope(Transform scope, MergeOptions options,
            ref MergeStats stats)
        {
            MeshRenderer[] renderers =
                scope.GetComponentsInChildren<MeshRenderer>(true);
            var buckets = new Dictionary<long, Bucket>();
            var bucketList = new List<Bucket>();
            var consumed = new List<GameObject>();
            var consumedKeys = new List<long>();

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                if (renderer == null || renderer.sharedMaterial == null) continue;
                GameObject go = renderer.gameObject;
                if (go == scope.gameObject) continue;
                if (!BelongsToScope(go.transform, scope, options)) continue;
                if (go.GetComponent<TextMesh>() != null) continue;
                if (renderer.sharedMaterials != null &&
                    renderer.sharedMaterials.Length > 1) continue;
                // Sécurité : une pièce portant un script peut être animée
                // ou référencée individuellement, on n'y touche pas.
                if (go.GetComponents<Component>().Length > 3) continue;
                MeshFilter filter = go.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                Mesh source = filter.sharedMesh;
                if (!source.isReadable || source.vertexCount == 0) continue;

                Material material = ResolveMaterial(
                    renderer.sharedMaterial, options.QuantizePalette);
                bool far = HasFarAncestor(go.transform, scope);
                bool transparent = material.renderQueue >= 3000;

                ShadowCastingMode shadow = renderer.shadowCastingMode;
                Vector3 boundsSize = renderer.bounds.size;
                float maxDim = Mathf.Max(boundsSize.x,
                    Mathf.Max(boundsSize.y, boundsSize.z));
                if (far) shadow = ShadowCastingMode.Off;
                else if (shadow == ShadowCastingMode.On && maxDim < 0.55f)
                    shadow = ShadowCastingMode.Off;
                // Tier détail : petites pièces opaques non pulsantes,
                // masquées au loin par DecorCulling (invisibles en fog).
                // Les guirlandes pulsantes restent en base : leurs points
                // lumineux portent la profondeur de nuit.
                bool detail = options.SplitDetailTier && !far &&
                              !transparent && maxDim < 0.60f &&
                              !renderer.sharedMaterial.name.StartsWith("PND_Pulse_");
                bool receive = transparent ? renderer.receiveShadows : true;
                int sorting = transparent ? renderer.sortingOrder : 0;

                long key = BucketKey(material, shadow, receive, sorting, far, detail);
                Bucket bucket;
                if (!buckets.TryGetValue(key, out bucket))
                {
                    bucket = new Bucket
                    {
                        Material = material,
                        ShadowMode = shadow,
                        ReceiveShadows = receive,
                        SortingOrder = sorting,
                        Far = far,
                        Detail = detail,
                    };
                    buckets[key] = bucket;
                    bucketList.Add(bucket);
                }

                // Chunking : ne jamais dépasser l'index 16 bits.
                if (bucket.Vertices.Count > 0 &&
                    bucket.Vertices.Count + source.vertexCount > MaxVerticesPerChunk)
                    FlushBucket(bucket, scope);

                AppendMesh(bucket, source, go.transform, scope);
                bucket.SourceCount++;
                consumed.Add(go);
                consumedKeys.Add(key);
                // GetIndexCount : source.triangles allouait un int[]
                // complet par pièce (plusieurs Mo de garbage par segment).
                for (int sub = 0; sub < source.subMeshCount; sub++)
                    stats.Triangles += (long)source.GetIndexCount(sub) / 3;
            }

            // Un bucket d'une seule pièce ne gagne rien : la pièce reste,
            // mais son matériau est remappé sur la palette partagée
            // (SRP Batcher plus efficace, cohérence visuelle).
            var mergedKeys = new HashSet<long>();
            for (int i = 0; i < bucketList.Count; i++)
            {
                Bucket bucket = bucketList[i];
                if (bucket.SourceCount < 2) continue;
                FlushBucket(bucket, scope);
                mergedKeys.Add(BucketKey(bucket.Material, bucket.ShadowMode,
                    bucket.ReceiveShadows, bucket.SortingOrder, bucket.Far,
                    bucket.Detail));
                stats.Buckets++;
            }

            for (int i = 0; i < consumed.Count; i++)
            {
                GameObject go = consumed[i];
                if (mergedKeys.Contains(consumedKeys[i]))
                {
                    stats.PiecesMerged++;
                    if (Application.isPlaying) Object.Destroy(go);
                    else Object.DestroyImmediate(go);
                }
                else
                {
                    MeshRenderer renderer = go.GetComponent<MeshRenderer>();
                    if (renderer != null)
                    {
                        renderer.sharedMaterial = ResolveMaterial(
                            renderer.sharedMaterial, options.QuantizePalette);
                    }
                }
            }
        }

        private static void FlushBucket(Bucket bucket, Transform scope)
        {
            if (bucket.Triangles.Count == 0) return;
            Mesh mesh = new Mesh
            {
                name = (bucket.Far ? "PND_MergedFar_" : "PND_Merged_") +
                       bucket.Material.name,
                hideFlags = HideFlags.DontSave,
            };
            mesh.SetVertices(bucket.Vertices);
            if (bucket.NeedsNormals) mesh.RecalculateNormals();
            else mesh.SetNormals(bucket.Normals);
            mesh.SetUVs(0, bucket.Uvs);
            mesh.SetTriangles(bucket.Triangles, 0);
            // Tangentes (revue visuelle P0-4) : sans elles, normal/
            // detail des matériaux Lit est dégénéré sur les meshes
            // fusionnés (décor principal).
            if (bucket.Uvs.Count == bucket.Vertices.Count
                && bucket.Vertices.Count > 0)
                mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            string suffix = bucket.Chunks > 0 ? "_" + bucket.Chunks : "";
            GameObject merged = new GameObject(
                (bucket.Far ? "MergedFar_"
                    : bucket.Detail ? "MergedDetail_" : "Merged_") +
                bucket.Material.name + suffix);
            merged.transform.SetParent(scope, false);
            merged.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mergedRenderer = merged.AddComponent<MeshRenderer>();
            mergedRenderer.sharedMaterial = bucket.Material;
            mergedRenderer.shadowCastingMode = bucket.ShadowMode;
            mergedRenderer.receiveShadows = bucket.ReceiveShadows;
            mergedRenderer.sortingOrder = bucket.SortingOrder;

            bucket.Chunks++;
            bucket.NeedsNormals = false;
            bucket.Vertices.Clear();
            bucket.Normals.Clear();
            bucket.Uvs.Clear();
            bucket.Triangles.Clear();
        }

        /// <summary>La pièce appartient-elle à ce scope (pas à un scope
        /// Anim_ imbriqué, pas à un groupe exclu) ?</summary>
        private static bool BelongsToScope(Transform t, Transform scope,
            MergeOptions options)
        {
            for (Transform p = t; p != null && p != scope; p = p.parent)
            {
                if (p != t && p.name.StartsWith("Anim_") &&
                    options.MergeAnimatedScopes)
                    return false;
                if (IsExcluded(p.name, options)) return false;
            }
            return true;
        }

        private static bool HasFarAncestor(Transform t, Transform scope)
        {
            for (Transform p = t; p != null && p != scope; p = p.parent)
                if (p.name.StartsWith("Far_")) return true;
            // Le scope lui-même peut être sous Far_ (groupe Anim_ lointain).
            for (Transform p = scope; p != null; p = p.parent)
                if (p.name.StartsWith("Far_")) return true;
            return false;
        }

        private static long BucketKey(Material material,
            ShadowCastingMode shadow, bool receive, int sorting, bool far,
            bool detail)
        {
            long key = material.GetInstanceID();
            key = key * 31 + (int)shadow;
            key = key * 31 + (receive ? 1 : 0);
            key = key * 31 + (sorting + 16);
            key = key * 31 + (far ? 1 : 0);
            key = key * 31 + (detail ? 1 : 0);
            return key;
        }

        // Buffers de lecture réutilisés (audit perf 5.0.1) : les
        // propriétés Mesh.vertices/normals/uv/triangles allouent un
        // tableau neuf à chaque accès — pour un segment de 400-870
        // pièces / 180-340 k tris, ~9 Mo de garbage par construction
        // de décor (hoquet GC au changement de zone/circuit). Les
        // variantes Get*(List) remplissent un buffer à capacité
        // conservée : sortie strictement identique, zéro allocation
        // en régime établi. Construction = thread principal uniquement.
        private static readonly List<Vector3> ReadVertices =
            new List<Vector3>(1024);
        private static readonly List<Vector3> ReadNormals =
            new List<Vector3>(1024);
        private static readonly List<Vector2> ReadUvs =
            new List<Vector2>(1024);
        private static readonly List<int> ReadTriangles =
            new List<int>(2048);

        private static void AppendMesh(Bucket bucket, Mesh source,
            Transform sourceTransform, Transform scope)
        {
            Matrix4x4 matrix = scope.worldToLocalMatrix *
                               sourceTransform.localToWorldMatrix;
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            source.GetVertices(ReadVertices);
            source.GetNormals(ReadNormals);
            source.GetUVs(0, ReadUvs);
            int offset = bucket.Vertices.Count;
            bool hasNormals = ReadNormals.Count == ReadVertices.Count;
            bool hasUvs = ReadUvs.Count == ReadVertices.Count;
            if (!hasNormals) bucket.NeedsNormals = true;
            // Échelle négative (miroir) : inverser l'ordre des triangles.
            Vector3 colX = new Vector3(matrix.m00, matrix.m10, matrix.m20);
            Vector3 colY = new Vector3(matrix.m01, matrix.m11, matrix.m21);
            Vector3 colZ = new Vector3(matrix.m02, matrix.m12, matrix.m22);
            bool mirrored = Vector3.Dot(colX, Vector3.Cross(colY, colZ)) < 0f;
            for (int i = 0; i < ReadVertices.Count; i++)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(ReadVertices[i]));
                Vector3 n = hasNormals
                    ? normalMatrix.MultiplyVector(ReadNormals[i]).normalized
                    : Vector3.up;
                bucket.Normals.Add(n);
                // Sans UV source : UV planaires XZ depuis la position
                // fusionnée (densité ~0,5/m comme les boîtes) au lieu
                // de (0,0) partout, qui rendait les tangentes
                // dégénérées et le detail/normal invisible (P0-4).
                Vector3 mergedPos = bucket.Vertices[bucket.Vertices.Count - 1];
                bucket.Uvs.Add(hasUvs ? ReadUvs[i]
                    : new Vector2(mergedPos.x * 0.5f, mergedPos.z * 0.5f));
            }
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                source.GetTriangles(ReadTriangles, sub);
                if (!mirrored)
                {
                    for (int i = 0; i < ReadTriangles.Count; i++)
                        bucket.Triangles.Add(offset + ReadTriangles[i]);
                }
                else
                {
                    for (int i = 0; i + 2 < ReadTriangles.Count; i += 3)
                    {
                        bucket.Triangles.Add(offset + ReadTriangles[i]);
                        bucket.Triangles.Add(offset + ReadTriangles[i + 2]);
                        bucket.Triangles.Add(offset + ReadTriangles[i + 1]);
                    }
                }
            }
        }

        // ================================================================
        // Résolution de matériau : palette quantifiée partagée
        // ================================================================
        private static readonly Dictionary<string, Material> PaletteCache =
            new Dictionary<string, Material>();
        private static readonly Dictionary<int, Material> PulseRemapCache =
            new Dictionary<int, Material>();

        /// <summary>Nombre de matériaux de palette créés (mesure).</summary>
        public static int PaletteMaterialCount { get { return PaletteCache.Count; } }

        // Résolution cachée par matériau source (audit perf 5.0.1) :
        // la clé palette complète (concaténations + string.Join des
        // keywords) était reconstruite pour CHAQUE pièce fusionnée
        // (400-870 par segment). Les matériaux de bibliothèque sont
        // immuables après création (seuls les pulsants mutent, exclus
        // ci-dessus ; la dégradation par palier s'applique au clone
        // enregistré, pas au source) : le premier résultat fait foi.
        private static readonly Dictionary<int, Material> ResolvedCache =
            new Dictionary<int, Material>();

        private static Material ResolveMaterial(Material source, bool quantize)
        {
            if (source == null) return null;
            if (source.name.StartsWith("PND_Pulse_"))
                return RemapPulsing(source);
            if (!quantize) return source;
            Material resolved;
            if (ResolvedCache.TryGetValue(source.GetInstanceID(),
                    out resolved) && resolved != null)
                return resolved;
            resolved = ResolveQuantized(source);
            ResolvedCache[source.GetInstanceID()] = resolved;
            return resolved;
        }

        private static Material ResolveQuantized(Material source)
        {
            if (source.renderQueue >= 3000) return source; // transparent : exact

            Color baseColor = source.HasProperty("_BaseColor")
                ? source.GetColor("_BaseColor") : source.color;
            // Texture porteuse de couleur (bannière, sucre d'orge, piste
            // texturée) : base quasi blanche, ne pas quantifier.
            Texture mainTex = source.mainTexture;
            if (mainTex != null && baseColor.r > 0.92f &&
                baseColor.g > 0.92f && baseColor.b > 0.92f)
                return source;

            Color quantized = QuantizeColor(baseColor);
            Color emission = source.HasProperty("_EmissionColor")
                ? source.GetColor("_EmissionColor") : Color.black;
            float emissionLevel = QuantizeEmission(
                Mathf.Max(emission.r, Mathf.Max(emission.g, emission.b)));
            float metallic = source.HasProperty("_Metallic")
                ? (source.GetFloat("_Metallic") >= 0.5f ? 1f : 0f) : 0f;
            float smoothness = source.HasProperty("_Smoothness")
                ? QuantizeStep(source.GetFloat("_Smoothness"), 0.25f) : 0.5f;
            // Clé COMPLÈTE : le clone hérite de TOUTES les propriétés
            // du premier source ; toute propriété absente de la clé
            // (detail, parallaxe, vernis, échelles UV, reflets…)
            // faisait partager un clone au mauvais fini.
            string key = source.shader.GetInstanceID() + "|" +
                ColorKey(quantized) + "|" +
                Mathf.RoundToInt(emissionLevel * 20f) + "|" +
                Mathf.RoundToInt(metallic * 4f) + "|" +
                Mathf.RoundToInt(smoothness * 8f) + "|" +
                string.Join(",", source.shaderKeywords) + "|" +
                TextureKey(source, "_BaseMap") + TextureKey(source, "_BumpMap") +
                TextureKey(source, "_DetailAlbedoMap") +
                TextureKey(source, "_DetailNormalMap") +
                TextureKey(source, "_ParallaxMap") +
                TextureKey(source, "_MetallicGlossMap") +
                TextureKey(source, "_OcclusionMap") +
                TextureKey(source, "_EmissionMap") + "|" +
                FloatKey(source, "_BumpScale") +
                FloatKey(source, "_DetailAlbedoMapScale") +
                FloatKey(source, "_DetailNormalMapScale") +
                FloatKey(source, "_Parallax") +
                FloatKey(source, "_EnvironmentReflections") +
                FloatKey(source, "_SpecularHighlights") +
                FloatKey(source, "_OcclusionStrength") +
                FloatKey(source, "_ClearCoatMask") +
                FloatKey(source, "_ClearCoatSmoothness");
            Material cached;
            if (PaletteCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Material clone = new Material(source)
            {
                name = "PND_Palette_" + ColorKey(quantized) +
                       (emissionLevel > 0f
                           ? "_E" + Mathf.RoundToInt(emissionLevel * 10f) : ""),
                hideFlags = HideFlags.DontSave,
            };
            if (clone.HasProperty("_BaseColor"))
                clone.SetColor("_BaseColor", quantized);
            if (clone.HasProperty("_Color"))
                clone.SetColor("_Color", quantized);
            if (clone.HasProperty("_Metallic"))
                clone.SetFloat("_Metallic", metallic);
            if (clone.HasProperty("_Smoothness"))
                clone.SetFloat("_Smoothness", smoothness);
            if (clone.HasProperty("_Glossiness"))
                clone.SetFloat("_Glossiness", smoothness);
            if (clone.HasProperty("_EmissionColor"))
            {
                if (emissionLevel > 0f)
                {
                    clone.EnableKeyword("_EMISSION");
                    Color e = quantized;
                    e.a = 1f;
                    clone.SetColor("_EmissionColor", e * emissionLevel);
                }
                else
                {
                    clone.DisableKeyword("_EMISSION");
                    clone.SetColor("_EmissionColor", Color.black);
                }
            }
            PaletteCache[key] = clone;
            // Le clone suit la dégradation fragment par palier comme
            // son source (detail/parallaxe coupés aux paliers bas).
            MaterialLibrary.RegisterAdaptiveMaterial(clone);
            return clone;
        }

        /// <summary>Guirlandes : 8 phases → 4, émission quantifiée.
        /// Le remap est caché par matériau source pour rester cohérent
        /// entre segments (l'émission lue pendant la pulsation varie).</summary>
        private static Material RemapPulsing(Material source)
        {
            Material cached;
            if (PulseRemapCache.TryGetValue(source.GetInstanceID(), out cached) &&
                cached != null)
                return cached;

            Color color = source.HasProperty("_BaseColor")
                ? source.GetColor("_BaseColor") : source.color;
            // Paramètres d'origine encodés dans le nom par
            // MaterialLibrary : PND_Pulse_r_g_b_phase_E.._S.._A...
            // Avant, l'émission était relue sur le matériau en pleine
            // pulsation : le niveau remappé dépendait de l'instant de
            // la première fusion, et rythme/amplitude étaient perdus.
            int phaseBucket = 0;
            float requested = -1f, speed = 2.2f, amplitude = 0.42f;
            string[] parts = source.name.Split('_');
            if (parts.Length > 5) int.TryParse(parts[5], out phaseBucket);
            for (int i = 6; i < parts.Length; i++)
            {
                int value;
                if (parts[i].Length < 2 ||
                    !int.TryParse(parts[i].Substring(1), out value))
                    continue;
                if (parts[i][0] == 'E') requested = value / 10f;
                else if (parts[i][0] == 'S') speed = value / 10f;
                else if (parts[i][0] == 'A') amplitude = value / 20f;
            }
            int phase4 = Mathf.RoundToInt(phaseBucket / 2f) % 4;
            if (requested < 0f)
            {
                // Ancien nom sans encodage : repli lecture émission.
                Color emission = source.HasProperty("_EmissionColor")
                    ? source.GetColor("_EmissionColor") : Color.black;
                float level = Mathf.Max(emission.r,
                    Mathf.Max(emission.g, emission.b));
                requested = Mathf.Clamp(
                    Mathf.Round(level / 1.35f * 2f) / 2f, 0.5f, 3f);
            }
            requested = Mathf.Clamp(
                Mathf.Round(requested * 2f) / 2f, 0.5f, 3f);

            Material remapped = MaterialLibrary.GetPulsing(
                color, phase4 * 0.25f, requested, speed, amplitude);
            PulseRemapCache[source.GetInstanceID()] = remapped;
            return remapped;
        }

        private static string TextureKey(Material mat, string property)
        {
            if (!mat.HasProperty(property)) return "-;";
            Texture tex = mat.GetTexture(property);
            // Échelles UV : déterministes par variante de texture dans
            // MaterialLibrary (la texture de base distingue la variante,
            // donc l'échelle detail/parallaxe associée).
            return (tex != null ? tex.GetInstanceID() : 0) + ";";
        }

        private static string FloatKey(Material mat, string property)
        {
            return mat.HasProperty(property)
                ? Mathf.RoundToInt(mat.GetFloat(property) * 100f) + ";"
                : "-;";
        }

        private static Color QuantizeColor(Color color)
        {
            float h, s, v;
            Color.RGBToHSV(color, out h, out s, out v);
            if (s < 0.10f)
            {
                s = 0f;
                v = QuantizeStep(v, 0.07f);
            }
            else
            {
                h = QuantizeStep(h, 1f / 28f) % 1f;
                s = QuantizeStep(s, 0.14f);
                v = QuantizeStep(v, 0.09f);
            }
            Color result = Color.HSVToRGB(h, Mathf.Clamp01(s), Mathf.Clamp01(v));
            result.a = 1f;
            return result;
        }

        private static float QuantizeEmission(float level)
        {
            float[] levels = { 0f, 0.5f, 1.0f, 1.8f, 2.8f };
            float best = 0f;
            float bestDist = float.MaxValue;
            for (int i = 0; i < levels.Length; i++)
            {
                float dist = Mathf.Abs(level - levels[i]);
                if (dist < bestDist) { bestDist = dist; best = levels[i]; }
            }
            return best;
        }

        private static float QuantizeStep(float value, float step)
        {
            return Mathf.Round(value / step) * step;
        }

        private static string ColorKey(Color c)
        {
            return Mathf.RoundToInt(c.r * 255f) + "_" +
                   Mathf.RoundToInt(c.g * 255f) + "_" +
                   Mathf.RoundToInt(c.b * 255f);
        }
    }
}
