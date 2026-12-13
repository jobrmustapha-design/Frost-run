using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Constantes partagées de la piste (à respecter par les factories DA).</summary>
    public static class TrackLayout
    {
        public const float LaneWidth = 2.2f;     // voies x = -2,2 / 0 / +2,2
        public const float SegmentLength = 20f;  // un segment couvre z local [-10, +10]

        public static float LaneX(int lane)
        {
            return Mathf.Clamp(lane, -1, 1) * LaneWidth;
        }
    }

    /// <summary>
    /// Pool de segments de décor recyclés. Chaque slot possède une racine vide
    /// persistante (position z = centre du segment) ; le décor thématique est
    /// un enfant échangé via pool quand le circuit ou la variante change.
    /// FROST RUN : obstacles/collectibles ne sont plus parentés aux slots
    /// (trains plus longs qu'un segment) ; TrackManager les fait défiler et
    /// utilise OnSegmentRecycled comme déclencheur de génération.
    ///
    /// API SUPPOSÉE de l'expert DA :
    ///  - TrackEnvironmentFactory.CreateSegment(TrackId, int variant) -> GameObject
    ///    décor complet de 20 unités (sol + voies + props), origine au centre
    ///    du segment, sol à y = 0, voies centrées x = -2,2 / 0 / +2,2,
    ///    variantes 0..3 (vérifié dans Tracks/TrackEnvironmentFactory.cs).
    /// </summary>
    public class SegmentSpawner : MonoBehaviour
    {
        public class SegmentSlot
        {
            public Transform Root;
            public GameObject Decor;
            public TrackId DecorTrack;
            public int Variant;
            public float CenterZ { get { return Root.position.z; } }
            /// <summary>Culling générique du décor (tous circuits).</summary>
            public readonly DecorCullingState Culling = new DecorCullingState();
        }

        public const int SegmentCount = 7;
        public const int VariantCount = 4;

        public TrackId CurrentTrack { get; private set; }
        public SegmentSlot[] Slots { get { return _slots; } }
        public float TotalLength { get { return SegmentCount * TrackLayout.SegmentLength; } }

        /// <summary>
        /// Horizon de génération en z monde (bord avant du segment le plus
        /// lointain, ~+120). Le directeur d'événements (PowerUpManager) s'en
        /// sert pour spawner les bonus planifiés juste avant qu'ils entrent
        /// dans le brouillard, sans les faire apparaître en plein écran.
        /// </summary>
        public float HorizonZ
        {
            get
            {
                EnsureInitialized();
                float max = float.MinValue;
                for (int i = 0; i < _slots.Length; i++)
                {
                    float edge = _slots[i].Root.position.z +
                        TrackLayout.SegmentLength * 0.5f;
                    if (edge > max) max = edge;
                }
                return max;
            }
        }

        /// <summary>Émis quand un slot est recyclé à l'avant (à re-remplir).</summary>
        public event Action<SegmentSlot> OnSegmentRecycled;

        private readonly SegmentSlot[] _slots = new SegmentSlot[SegmentCount];
        private readonly Dictionary<int, Stack<GameObject>> _decorPool =
            new Dictionary<int, Stack<GameObject>>();
        private Transform _poolRoot;
        private bool _initialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            GameObject poolObject = new GameObject("DecorPool");
            poolObject.transform.SetParent(transform, false);
            poolObject.SetActive(false);
            _poolRoot = poolObject.transform;

            for (int i = 0; i < SegmentCount; i++)
            {
                GameObject root = new GameObject("Segment_" + i);
                root.transform.SetParent(transform, false);
                _slots[i] = new SegmentSlot
                {
                    Root = root.transform,
                    Decor = null,
                    DecorTrack = TrackId.IceKingdom,
                    Variant = i % VariantCount,
                };
            }
        }

        /// <summary>Change de circuit : échange tous les décors (poolés par circuit).</summary>
        public void SetTrack(TrackId track)
        {
            EnsureInitialized();
            CurrentTrack = track;
            for (int i = 0; i < _slots.Length; i++)
                RefreshDecor(_slots[i], true);
        }

        /// <summary>Replace les segments de z = -10 (centre) à z = +110, sans trou.</summary>
        public void ResetPositions()
        {
            EnsureInitialized();
            for (int i = 0; i < _slots.Length; i++)
            {
                float centerZ = -TrackLayout.SegmentLength * 0.5f + i * TrackLayout.SegmentLength;
                _slots[i].Root.position = new Vector3(0f, 0f, centerZ);
                _slots[i].Variant = i % VariantCount;
                RefreshDecor(_slots[i], false);
                ApplyCulling(_slots[i]);
            }
        }

        /// <summary>
        /// Fait défiler les segments vers le joueur (dz positif = avance).
        /// Un slot entièrement derrière la caméra est recyclé à l'avant et
        /// signalé via OnSegmentRecycled pour être re-rempli par TrackManager.
        /// </summary>
        public void Move(float dz)
        {
            if (dz <= 0f) return;
            float recycleBelow = -TrackLayout.SegmentLength * 1.5f; // centre < -30

            for (int i = 0; i < _slots.Length; i++)
            {
                SegmentSlot slot = _slots[i];
                Vector3 pos = slot.Root.position;
                pos.z -= dz;

                if (pos.z < recycleBelow)
                {
                    pos.z += TotalLength;
                    slot.Root.position = pos;
                    // Nouvelle variante pour varier le décor.
                    slot.Variant = (slot.Variant + 1 + UnityEngine.Random.Range(0, 2)) % VariantCount;
                    RefreshDecor(slot, false);
                    if (OnSegmentRecycled != null) OnSegmentRecycled.Invoke(slot);
                }
                else
                {
                    slot.Root.position = pos;
                }
                ApplyCulling(slot);
            }
        }

        /// <summary>Culling du décor du slot (décor masqué au-delà du
        /// brouillard, Far_/ombres/particules par paliers). Si le
        /// directeur de zones a masqué ce décor au profit du sien, il
        /// applique son propre culling : on ne touche à rien.</summary>
        private static void ApplyCulling(SegmentSlot slot)
        {
            if (slot.Decor == null || !slot.Decor.activeSelf) return;
            slot.Culling.Apply(slot.CenterZ);
        }

        private void RefreshDecor(SegmentSlot slot, bool forceTrackChange)
        {
            if (slot.Decor != null && !forceTrackChange &&
                slot.DecorTrack == CurrentTrack &&
                slot.Decor.name == DecorName(CurrentTrack, slot.Variant))
            {
                return; // déjà le bon décor
            }

            if (slot.Decor != null)
            {
                slot.Decor.transform.SetParent(_poolRoot, false);
                slot.Decor.SetActive(false);
                int oldKey = PoolKey(slot.DecorTrack, VariantOf(slot.Decor));
                Stack<GameObject> stack;
                if (!_decorPool.TryGetValue(oldKey, out stack))
                {
                    stack = new Stack<GameObject>();
                    _decorPool[oldKey] = stack;
                }
                stack.Push(slot.Decor);
                slot.Decor = null;
            }

            int key = PoolKey(CurrentTrack, slot.Variant);
            Stack<GameObject> available;
            GameObject decor = null;
            if (_decorPool.TryGetValue(key, out available) && available.Count > 0)
                decor = available.Pop();
            if (decor == null)
            {
                decor = TrackEnvironmentFactory.CreateSegment(CurrentTrack, slot.Variant);
                decor.name = DecorName(CurrentTrack, slot.Variant);
            }

            decor.transform.SetParent(slot.Root, false);
            decor.transform.localPosition = Vector3.zero;
            decor.transform.localRotation = Quaternion.identity;
            decor.SetActive(true);
            slot.Decor = decor;
            slot.DecorTrack = CurrentTrack;
            slot.Culling.Cache(decor);
            ApplyCulling(slot);
        }

        private static int PoolKey(TrackId track, int variant)
        {
            return (int)track * 16 + variant;
        }

        private static string DecorName(TrackId track, int variant)
        {
            return "Decor_" + track + "_" + variant;
        }

        private static int VariantOf(GameObject decor)
        {
            // Le nom porte la variante (voir DecorName) : évite un composant dédié.
            string name = decor.name;
            int underscore = name.LastIndexOf('_');
            int variant;
            if (underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out variant))
                return variant;
            return 0;
        }
    }
}
