using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Piste défilante, génération procédurale validée, collisions déterministes
    /// au franchissement du plan Z = 0 (joueur fixe), mécaniques de circuit.
    ///
    /// PRIORITÉ (Mustapha) : Niko + Royaume de glace parfaitement jouable.
    /// La mécanique glace est donc soignée (plaque annoncée par panneau
    /// « GLACE ! », phrase d'alerte, glissement latéral sous-amorti côté
    /// PlayerController). Les badges SAUTE / GLISSE / ESQUIVE sont ceux de
    /// l'ObstacleFactory (billboard ObstacleView.Badge) : affichés en
    /// permanence par défaut, astuces tutoriel en plus sur les 3 premières
    /// rangées. ShowObstacleBadges permet de les masquer (mode expert).
    /// Les mécaniques néon / jungle / désert sont des hooks minimaux
    /// fonctionnels, à approfondir seulement quand la glace sera excellente.
    ///
    /// API SUPPOSÉE de l'expert DA :
    ///  - ObstacleFactory.Create(TrackId, ObstacleAction, int lane) -> GameObject
    ///    avec ObstacleView { int Lane; ObstacleAction Action; string CauseFr;
    ///    string CauseEn; } sur la racine ou un enfant. Origine au sol (y=0),
    ///    centré sur la voie, profondeur ~1 unité. Sémantique des actions :
    ///    Jump = obstacle bas à sauter, Slide = obstacle haut à glisser dessous,
    ///    Dodge = bloc plein infranchissable (changer de voie),
    ///    Ramp = tremplin qui propulse (jamais de crash).
    ///  - CollectibleFactory.Create(CollectibleType, PowerUpType) -> GameObject
    ///    avec CollectibleView { CollectibleType Type; PowerUpType PowerUp; }.
    ///    Origine au centre de l'objet (on le place à y = 0,9 au sol, ~2,0 en l'air).
    ///  - TrackEnvironmentFactory : voir SegmentSpawner.
    /// Matériaux procéduraux : URP/Lit uniquement (URP obligatoire).
    /// </summary>
    public class TrackManager : MonoBehaviour
    {
        public TrackId CurrentTrack { get; private set; }
        public bool IsPreview { get; private set; }

        /// <summary>Vitesse réelle de défilement (0 hors partie, décélération au crash).</summary>
        public float CurrentSpeed
        {
            get
            {
                GameManager gm = GameManager.Instance;
                if (gm != null && gm.State == GameState.Playing) return gm.EffectiveSpeed;
                return _decelSpeed;
            }
        }

        public float Distance
        {
            get { return GameManager.Instance != null ? GameManager.Instance.Distance : 0f; }
        }

        /// <summary>Afficher les badges d'action de la factory (défaut : oui).</summary>
        public bool ShowObstacleBadges = true;

        /// <summary>"ice", "boost", "wind_warning", "wind_push", "wind_braced".</summary>
        public event Action<string> OnMechanicTriggered;

        // ---- Types internes ----
        private enum ItemKind { Obstacle, Collectible, Zone }
        private enum ZoneKind { Ice, Boost, Wind }

        private class TrackItem
        {
            public ItemKind Kind;
            public GameObject Object;
            public Transform Transform;
            public SegmentSpawner.SegmentSlot Slot;
            public float PrevZ;
            public bool Evaluated;
            // Obstacle
            public int Lane;
            public ObstacleAction Action;
            public ObstacleView ObstacleView;
            public string TutorialHint;
            public bool HintShown;
            // Collectible
            public CollectibleType CollectibleType;
            public PowerUpType PowerUp;
            public CollectibleView CollectibleView;
            public float BaseY;
            public bool Magnetized;
            // Zone
            public ZoneKind Zone;
            public int WindDirection;
            public bool WarningShown;
            public float WarningTime;
            public int PoolKey; // clé du pool d'origine, figée à la création
            public float RowZ; // z de rangée (anti double near-miss)
        }

        private SegmentSpawner _spawner;
        private Transform _poolRoot;
        private readonly List<TrackItem> _items = new List<TrackItem>(96);
        private readonly Stack<TrackItem> _itemPool = new Stack<TrackItem>();
        private readonly Dictionary<int, Stack<GameObject>> _obstaclePool =
            new Dictionary<int, Stack<GameObject>>();
        private readonly Dictionary<int, Stack<GameObject>> _collectiblePool =
            new Dictionary<int, Stack<GameObject>>();
        private readonly Dictionary<int, Stack<GameObject>> _zonePool =
            new Dictionary<int, Stack<GameObject>>();

        // ---- État de génération (coordonnées monde z, joueur en 0) ----
        private bool _trackSet;
        private float _nextRowZ;
        private float _nextGiftZ;
        private float _nextPowerUpZ;
        private float _nextZoneZ;
        private int _rowIndex;
        private readonly int[] _prevRow = { -1, -1, -1 }; // action par voie, -1 = libre
        private float _prevRowZ;
        private int _lastSafeLane;
        private float _lastNearMissRowZ = -100f;

        private float _decelSpeed;
        private GameState _lastState = GameState.Boot;
        private int _pendingWindDirection;
        private float _pendingWindTimer;

        private GameManager GM { get { return GameManager.Instance; } }
        private PlayerController Player { get { return GM != null ? GM.Player : null; } }
        private bool French { get { return GM == null || GM.Language != "en"; } }

        // ================= Cycle de vie =================

        private void Awake()
        {
            _spawner = GetComponent<SegmentSpawner>();
            if (_spawner == null) _spawner = gameObject.AddComponent<SegmentSpawner>();
            _spawner.EnsureInitialized();
            _spawner.OnSegmentRecycled += HandleSegmentRecycled;

            GameObject pool = new GameObject("ItemPool");
            pool.transform.SetParent(transform, false);
            pool.SetActive(false);
            _poolRoot = pool.transform;
        }

        private void OnDestroy()
        {
            if (_spawner != null) _spawner.OnSegmentRecycled -= HandleSegmentRecycled;
        }

        /// <summary>Change de circuit (décor). Appeler ensuite ClearRun ou BuildPreview.</summary>
        public void SetTrack(TrackId track)
        {
            if (_trackSet && track == CurrentTrack) return;
            CurrentTrack = track;
            _trackSet = true;
            _spawner.SetTrack(track);
        }

        /// <summary>Réinitialise la piste pour une nouvelle partie.</summary>
        public void ClearRun()
        {
            IsPreview = false;
            ClearAllItems();
            ResetGeneration();
            _spawner.ResetPositions();
            FillAllSegments();
            _decelSpeed = 0f;
            _pendingWindDirection = 0;
        }

        /// <summary>Décor statique pour les menus, avec quelques cadeaux décoratifs.</summary>
        public void BuildPreview(TrackId track)
        {
            SetTrack(track);
            IsPreview = true;
            ClearAllItems();
            ResetGeneration();
            _spawner.ResetPositions();
            // Lignes de cadeaux décoratives, aucun obstacle.
            PlaceGiftLine(_spawner.Slots[2], 0, -4f, 5, CollectibleType.Gift, false);
            PlaceGiftLine(_spawner.Slots[3], -1, 0f, 4, CollectibleType.Star, false);
            PlaceGiftLine(_spawner.Slots[4], 1, 2f, 4, CollectibleType.Gift, false);
            _decelSpeed = 0f;
        }

        private void ResetGeneration()
        {
            _nextRowZ = 55f;        // première rangée après une zone sûre
            _nextGiftZ = 16f;        // cadeaux tôt pour guider
            _nextPowerUpZ = 260f;
            _rowIndex = 0;
            _prevRow[0] = _prevRow[1] = _prevRow[2] = -1;
            _prevRowZ = 0f;
            _lastSafeLane = 0;
            _lastNearMissRowZ = -100f;
            switch (CurrentTrack)
            {
                case TrackId.IceKingdom: _nextZoneZ = 200f; break;
                case TrackId.NeonCity: _nextZoneZ = 190f; break;
                case TrackId.GoldenDesert: _nextZoneZ = 210f; break;
                default: _nextZoneZ = float.MaxValue; break; // jungle : cadeaux dorés
            }
        }

        // ================= Boucle =================

        private void Update()
        {
            GameState state = GM != null ? GM.State : GameState.Boot;

            if (state == GameState.GameOver && _lastState == GameState.Playing)
                _decelSpeed = GM.EffectiveSpeed; // le monde s'arrête en douceur
            _lastState = state;

            float dt = Time.deltaTime;
            if (state == GameState.Playing)
            {
                _spawner.Move(CurrentSpeed * dt);
                UpdateItems(dt, true);
                UpdatePendingWind(dt);
            }
            else if (state == GameState.GameOver && _decelSpeed > 0f)
            {
                _decelSpeed = Mathf.Max(0f, _decelSpeed - 26f * dt);
                _spawner.Move(_decelSpeed * dt);
                UpdateItems(dt, false); // défilement visuel, aucune collision
            }
        }

        private void UpdateItems(float dt, bool collisions)
        {
            PlayerController player = Player;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                float z = item.Transform.position.z;

                if (collisions && player != null)
                {
                    if (item.Kind == ItemKind.Collectible)
                        UpdateCollectible(item, player, dt, ref z);
                    else if (item.Kind == ItemKind.Obstacle)
                        UpdateObstacle(item, player, z);
                    else
                        UpdateZone(item, player, z);
                }

                item.PrevZ = z;

                bool collectedAndHidden = item.Kind == ItemKind.Collectible &&
                    item.Evaluated && !item.Object.activeSelf;
                if (z < -14f || collectedAndHidden)
                {
                    _items.RemoveAt(i);
                    ReturnItem(item);
                }
            }
        }

        // ================= Collisions =================

        private void UpdateObstacle(TrackItem item, PlayerController player, float z)
        {
            // Astuce tutoriel annoncée à l'approche des 3 premières rangées.
            if (!item.HintShown && item.TutorialHint != null && item.PrevZ > 32f && z <= 32f)
            {
                item.HintShown = true;
                if (GM != null) GM.EmitPhrase(item.TutorialHint);
            }

            if (item.Evaluated || item.PrevZ <= 0f || z > 0f) return;
            item.Evaluated = true;
            if (GM == null) return;

            float dx = player.LaneX - TrackLayout.LaneX(item.Lane);
            float absDx = Mathf.Abs(dx);

            if (item.Action == ObstacleAction.Ramp)
            {
                if (absDx < 1.0f)
                {
                    player.LaunchFromRamp();
                    GM.RegisterRamp();
                }
                return;
            }

            if (absDx >= 0.95f)
            {
                // Frôlement : ESQUIVE sur voie adjacente, ou passage entre deux voies.
                bool adjacentDodge = item.Action == ObstacleAction.Dodge && absDx < 2.65f;
                bool squeezedPast = absDx < 1.6f;
                if ((adjacentDodge || squeezedPast) &&
                    Mathf.Abs(item.RowZ - _lastNearMissRowZ) > 1f)
                {
                    _lastNearMissRowZ = item.RowZ;
                    GM.RegisterNearMiss();
                }
                return;
            }

            bool passed;
            bool closeCall = false;
            switch (item.Action)
            {
                case ObstacleAction.Jump:
                    passed = player.JumpHeight >= 0.55f;
                    closeCall = passed && player.JumpHeight < 0.92f;
                    break;
                case ObstacleAction.Slide:
                    passed = player.IsSliding && player.JumpHeight < 0.35f;
                    break;
                default: // Dodge : infranchissable dans la voie
                    passed = false;
                    break;
            }

            if (passed)
            {
                GM.RegisterObstaclePassed();
                if (closeCall && Mathf.Abs(item.RowZ - _lastNearMissRowZ) > 1f)
                {
                    _lastNearMissRowZ = item.RowZ;
                    GM.RegisterNearMiss();
                }
                return;
            }

            // Choc.
            if (player.IsSprinting)
            {
                item.Object.SetActive(false); // détruit au sprint
                GM.RegisterObstacleSmashed();
            }
            else if (player.IsInvincible)
            {
                // Grâce post-bouclier / reprise : on traverse sans pénalité.
            }
            else if (player.ConsumeShield())
            {
                item.Object.SetActive(false);
            }
            else
            {
                GM.GameOver(CrashCause(item));
            }
        }

        private string CrashCause(TrackItem item)
        {
            if (item.ObstacleView != null)
            {
                string cause = French ? item.ObstacleView.CauseFr : item.ObstacleView.CauseEn;
                if (!string.IsNullOrEmpty(cause)) return cause;
            }
            switch (item.Action)
            {
                case ObstacleAction.Jump:
                    return French ? "Tu as trébuché sur l'obstacle !" : "You tripped on the obstacle!";
                case ObstacleAction.Slide:
                    return French ? "Tu t'es cogné la tête !" : "You bumped your head!";
                default:
                    return French ? "Collision frontale !" : "Head-on crash!";
            }
        }

        private void UpdateCollectible(TrackItem item, PlayerController player, float dt, ref float z)
        {
            if (item.Evaluated) return;

            // Rotation/flottement gérés par CollectibleView (nœud Visual).

            // Aimant : attire les collectibles proches vers le joueur.
            if (player.HasMagnet && item.CollectibleType != CollectibleType.PowerUp &&
                z > -1f && z < player.MagnetRadius)
            {
                Vector3 pos = item.Transform.position;
                float dx = player.LaneX - pos.x;
                if (Mathf.Abs(dx) < 3.4f)
                {
                    item.Magnetized = true;
                    Vector3 target = new Vector3(player.LaneX, 1.0f + player.JumpHeight * 0.7f, 0f);
                    Vector3 next = Vector3.MoveTowards(pos, target, 27f * dt);
                    item.Transform.position = next;
                    z = next.z;
                    if (Vector3.Distance(next, target) < 0.85f)
                    {
                        Collect(item);
                        return;
                    }
                }
            }

            if (item.PrevZ <= 0f || z > 0f) return;
            item.Evaluated = true;

            float laneDx = Mathf.Abs(player.LaneX - item.Transform.position.x);
            if (laneDx >= 1.05f) return;

            bool airItem = item.BaseY > 1.25f;
            bool heightOk = airItem ? player.JumpHeight > 0.45f : player.JumpHeight < 1.5f;
            if (heightOk) Collect(item);
        }

        private void Collect(TrackItem item)
        {
            item.Evaluated = true;
            if (item.CollectibleView != null)
            {
                // Animation de collecte sur place : détacher du segment qui
                // continue de défiler, la vue se désactive toute seule.
                item.Object.transform.SetParent(transform, true);
                item.CollectibleView.PlayCollect();
            }
            else
            {
                item.Object.SetActive(false);
            }
            if (GM != null) GM.CollectItem(item.CollectibleType, item.PowerUp);
        }

        /// <summary>Grappin de Kai : collecte tous les trésors visibles (hors power-ups).</summary>
        public int CollectAllVisible()
        {
            int count = 0;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Collectible || item.Evaluated) continue;
                if (item.CollectibleType == CollectibleType.PowerUp) continue;
                float z = item.Transform.position.z;
                if (z < 0.5f || z > 65f) continue;
                Collect(item);
                count++;
            }
            return count;
        }

        /// <summary>Reprise après crash : dégage les obstacles devant le joueur.</summary>
        public void ClearObstaclesAhead(float meters)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle) continue;
                float z = item.Transform.position.z;
                if (z > -2f && z < meters)
                {
                    _items.RemoveAt(i);
                    ReturnItem(item);
                }
            }
        }

        // ================= Zones / mécaniques de circuit =================

        private void UpdateZone(TrackItem item, PlayerController player, float z)
        {
            // Annonces à l'approche : juste et prévisible, jamais en traître.
            if (!item.WarningShown)
            {
                float warnDistance = item.Zone == ZoneKind.Wind ? 44f : 38f;
                if (item.PrevZ > warnDistance && z <= warnDistance)
                {
                    item.WarningShown = true;
                    item.WarningTime = Time.time;
                    if (item.Zone == ZoneKind.Ice)
                    {
                        EmitMechanic("ice");
                        if (GM != null)
                            GM.EmitPhrase(French ? "Plaque de glace !" : "Ice patch ahead!");
                    }
                    else if (item.Zone == ZoneKind.Wind)
                    {
                        EmitMechanic("wind_warning");
                        if (GM != null)
                            GM.EmitPhrase(French ? "Rafale de vent !" : "Wind gust!");
                        PlaySfx("lane", 0.7f);
                    }
                }
            }

            if (item.Evaluated || item.PrevZ <= 0f || z > 0f) return;
            item.Evaluated = true;
            if (GM == null) return;

            switch (item.Zone)
            {
                case ZoneKind.Ice:
                    // Les changements de voie glissent pendant quelques secondes.
                    player.SetIceSliding(2.8f);
                    PlaySfx("slide", 1.5f);
                    break;
                case ZoneKind.Boost:
                    GM.ApplyNeonBoost();
                    EmitMechanic("boost");
                    break;
                case ZoneKind.Wind:
                    ApplyWindGust(item, player);
                    break;
            }
        }

        private void ApplyWindGust(TrackItem item, PlayerController player)
        {
            // Correction = le joueur a changé de voie contre le vent pendant
            // l'alerte : il s'est préparé, la rafale ne le pousse pas.
            bool corrected = player.LastLaneChangeDirection == -item.WindDirection &&
                             item.WarningShown &&
                             player.LastLaneChangeTime >= item.WarningTime;
            if (corrected)
            {
                EmitMechanic("wind_braced");
                GM.RegisterWindBraced();
                return;
            }

            // Équité : jamais de poussée si un obstacle arrive immédiatement.
            if (ObstacleWithin(0f, 7f))
            {
                _pendingWindDirection = item.WindDirection;
                _pendingWindTimer = 0.85f;
                return;
            }

            EmitMechanic("wind_push");
            player.PushLane(item.WindDirection);
        }

        private void UpdatePendingWind(float dt)
        {
            if (_pendingWindDirection == 0) return;
            _pendingWindTimer -= dt;
            if (_pendingWindTimer > 0f) return;
            int direction = _pendingWindDirection;
            _pendingWindDirection = 0;
            PlayerController player = Player;
            if (player == null) return;
            EmitMechanic("wind_push");
            player.PushLane(direction);
        }

        private bool ObstacleWithin(float minZ, float maxZ)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle || item.Evaluated) continue;
                float z = item.Transform.position.z;
                if (z >= minZ && z <= maxZ) return true;
            }
            return false;
        }

        private void EmitMechanic(string kind)
        {
            if (OnMechanicTriggered != null) OnMechanicTriggered.Invoke(kind);
        }

        private void PlaySfx(string name, float pitch)
        {
            if (GM != null && GM.Audio != null) GM.Audio.PlaySfx(name, pitch);
        }

        // ================= Génération =================

        private void HandleSegmentRecycled(SegmentSpawner.SegmentSlot slot)
        {
            // Sécurité : retirer tout item encore parenté à ce slot.
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i].Slot == slot)
                {
                    TrackItem item = _items[i];
                    _items.RemoveAt(i);
                    ReturnItem(item);
                }
            }
            if (!IsPreview) FillSegment(slot);
        }

        private void FillAllSegments()
        {
            SegmentSpawner.SegmentSlot[] slots = _spawner.Slots;
            for (int i = 0; i < slots.Length; i++)
                FillSegment(slots[i]);
        }

        private void FillSegment(SegmentSpawner.SegmentSlot slot)
        {
            float segStart = slot.CenterZ - TrackLayout.SegmentLength * 0.5f;
            float segEnd = slot.CenterZ + TrackLayout.SegmentLength * 0.5f;

            // Rangées d'obstacles.
            while (_nextRowZ < segEnd)
            {
                if (_nextRowZ >= segStart)
                    PlaceRow(slot, _nextRowZ - slot.CenterZ, _nextRowZ);
                _nextRowZ += NextRowSpacing();
            }

            // Lignes de cadeaux / étoiles.
            while (_nextGiftZ < segEnd)
            {
                if (_nextGiftZ >= segStart)
                    PlaceGiftGroup(slot, _nextGiftZ - slot.CenterZ);
                _nextGiftZ += UnityEngine.Random.Range(26f, 44f);
            }

            // Power-ups.
            while (_nextPowerUpZ < segEnd)
            {
                if (_nextPowerUpZ >= segStart)
                    PlacePowerUp(slot, _nextPowerUpZ - slot.CenterZ);
                _nextPowerUpZ += UnityEngine.Random.Range(240f, 340f);
            }

            // Zones de mécanique de circuit.
            while (_nextZoneZ < segEnd)
            {
                if (_nextZoneZ < segStart)
                {
                    _nextZoneZ += ZoneInterval();
                    continue;
                }
                // Pas de zone collée à une rangée d'obstacles.
                if (ObstacleNearZ(_nextZoneZ, 7f))
                {
                    _nextZoneZ += 13f;
                    continue;
                }
                PlaceZone(slot, _nextZoneZ - slot.CenterZ);
                _nextZoneZ += ZoneInterval();
            }
        }

        private float ZoneInterval()
        {
            switch (CurrentTrack)
            {
                case TrackId.IceKingdom: return UnityEngine.Random.Range(170f, 250f);
                case TrackId.NeonCity: return UnityEngine.Random.Range(190f, 280f);
                case TrackId.GoldenDesert: return UnityEngine.Random.Range(160f, 240f);
                default: return float.MaxValue;
            }
        }

        private bool ObstacleNearZ(float worldZ, float margin)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle) continue;
                if (Mathf.Abs(item.Transform.position.z - worldZ) < margin) return true;
            }
            return false;
        }

        private float SpeedAtDistance(float arrivalDistance)
        {
            TrackDefinition def = GameCatalog.Track(CurrentTrack);
            float t = 1f - Mathf.Exp(-arrivalDistance / 900f);
            return Mathf.Lerp(def.BaseSpeed, def.MaxSpeed, t);
        }

        private float NextRowSpacing()
        {
            // Espacement selon la vitesse à l'arrivée : le temps de réaction
            // reste juste (~0,9 s au début, ~0,56 s à vitesse max).
            float arrival = Distance + _nextRowZ;
            float speed = SpeedAtDistance(arrival);
            float spacing = Mathf.Clamp(6.5f + speed * 0.32f, 10f, 15.5f);
            if (_rowIndex <= 3) spacing = Mathf.Max(spacing, 16f); // tutoriel respirant
            return spacing + UnityEngine.Random.Range(0f, 2.5f);
        }

        private void PlaceRow(SegmentSpawner.SegmentSlot slot, float localZ, float worldZ)
        {
            int[] row = GenerateRow(worldZ);

            for (int laneIndex = 0; laneIndex < 3; laneIndex++)
            {
                int actionValue = row[laneIndex];
                if (actionValue < 0) continue;
                int lane = laneIndex - 1;
                ObstacleAction action = (ObstacleAction)actionValue;
                TrackItem item = SpawnObstacle(slot, lane, action, localZ, worldZ);

                if (_rowIndex < 3)
                    item.TutorialHint = TutorialHintFor(action);

                // Arc d'étoiles au-dessus d'un obstacle à sauter : récompense le saut.
                if (action == ObstacleAction.Jump && UnityEngine.Random.value < 0.4f)
                    PlaceStarArc(slot, lane, localZ);
            }

            _prevRow[0] = row[0];
            _prevRow[1] = row[1];
            _prevRow[2] = row[2];
            _prevRowZ = worldZ;
            _rowIndex++;
        }

        private string TutorialHintFor(ObstacleAction action)
        {
            switch (action)
            {
                case ObstacleAction.Jump: return French ? "SAUTE !" : "JUMP!";
                case ObstacleAction.Slide: return French ? "GLISSE !" : "SLIDE!";
                case ObstacleAction.Dodge: return French ? "ESQUIVE !" : "DODGE!";
                default: return null;
            }
        }

        /// <summary>
        /// Génère une rangée VALIDÉE : il existe toujours au moins une voie
        /// franchissable, atteignable depuis la rangée précédente dans le temps
        /// disponible, sans enchaînement vertical impossible (saut -> glissade
        /// collés). Repli garanti si aucun candidat ne passe.
        /// </summary>
        private int[] GenerateRow(float worldZ)
        {
            float arrivalDistance = Distance + worldZ;
            float spacing = Mathf.Max(6f, worldZ - _prevRowZ);
            float timeAvailable = spacing / Mathf.Max(6f, SpeedAtDistance(arrivalDistance));

            int[] candidate = new int[3];
            for (int attempt = 0; attempt < 14; attempt++)
            {
                BuildCandidate(candidate, arrivalDistance);
                if (IsRowFair(candidate, timeAvailable))
                {
                    RememberSafeLane(candidate);
                    return candidate;
                }
            }

            // Repli : un seul obstacle à sauter, hors de la voie sûre précédente.
            candidate[0] = candidate[1] = candidate[2] = -1;
            int lane = _lastSafeLane == 0 ? 1 : 0;
            candidate[lane + 1] = (int)ObstacleAction.Jump;
            RememberSafeLane(candidate);
            return candidate;
        }

        private void BuildCandidate(int[] row, float arrivalDistance)
        {
            row[0] = row[1] = row[2] = -1;

            // Tutoriel scripté : SAUTE, puis GLISSE, puis ESQUIVE, voie centrale.
            if (_rowIndex == 0) { row[1] = (int)ObstacleAction.Jump; return; }
            if (_rowIndex == 1) { row[1] = (int)ObstacleAction.Slide; return; }
            if (_rowIndex == 2) { row[1] = (int)ObstacleAction.Dodge; return; }

            float roll = UnityEngine.Random.value;
            int obstacleCount;
            if (arrivalDistance < 250f) obstacleCount = 1;
            else if (arrivalDistance < 700f) obstacleCount = roll < 0.55f ? 1 : 2;
            else obstacleCount = roll < 0.25f ? 1 : (roll < 0.8f ? 2 : 3);

            if (obstacleCount == 3)
            {
                // Trois voies bloquées seulement si une seule action suffit.
                ObstacleAction uniform = UnityEngine.Random.value < 0.5f
                    ? ObstacleAction.Jump : ObstacleAction.Slide;
                row[0] = row[1] = row[2] = (int)uniform;
                return;
            }

            // Voies tirées sans doublon.
            int first = UnityEngine.Random.Range(0, 3);
            row[first] = (int)RandomAction();
            if (obstacleCount == 2)
            {
                int second = (first + 1 + UnityEngine.Random.Range(0, 2)) % 3;
                row[second] = (int)RandomAction();
            }

            // Tremplin occasionnel à la place d'un obstacle.
            if (UnityEngine.Random.value < 0.09f)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (row[i] >= 0 && row[i] != (int)ObstacleAction.Dodge)
                    {
                        row[i] = (int)ObstacleAction.Ramp;
                        break;
                    }
                }
            }
        }

        private ObstacleAction RandomAction()
        {
            float roll = UnityEngine.Random.value;
            if (roll < 0.38f) return ObstacleAction.Jump;
            if (roll < 0.72f) return ObstacleAction.Slide;
            return ObstacleAction.Dodge;
        }

        private bool IsRowFair(int[] row, float timeAvailable)
        {
            int maxLaneChange = timeAvailable > 0.62f ? 2 : (timeAvailable > 0.34f ? 1 : 0);
            int prevVerticalNeed = VerticalNeed(_prevRow); // 0 rien, 1 saut, 2 glissade

            for (int laneIndex = 0; laneIndex < 3; laneIndex++)
            {
                int action = row[laneIndex];
                if (action == (int)ObstacleAction.Dodge) continue; // voie infranchissable
                int need = action == (int)ObstacleAction.Jump ? 1
                    : action == (int)ObstacleAction.Slide ? 2 : 0;

                // Enchaînement vertical opposé trop collé = impossible.
                if (prevVerticalNeed != 0 && need != 0 && need != prevVerticalNeed &&
                    timeAvailable < 0.8f)
                    continue;

                // Atteignable depuis une voie franchissable de la rangée précédente ?
                for (int prevIndex = 0; prevIndex < 3; prevIndex++)
                {
                    if (_prevRow[prevIndex] == (int)ObstacleAction.Dodge) continue;
                    if (Mathf.Abs(laneIndex - prevIndex) <= maxLaneChange)
                        return true;
                }
            }
            return false;
        }

        private int VerticalNeed(int[] row)
        {
            // Besoin vertical seulement si aucune voie libre / tremplin.
            bool hasJump = false;
            bool hasSlide = false;
            for (int i = 0; i < 3; i++)
            {
                if (row[i] < 0 || row[i] == (int)ObstacleAction.Ramp) return 0;
                if (row[i] == (int)ObstacleAction.Jump) hasJump = true;
                if (row[i] == (int)ObstacleAction.Slide) hasSlide = true;
            }
            if (hasJump && !hasSlide) return 1;
            if (hasSlide && !hasJump) return 2;
            return 0;
        }

        private void RememberSafeLane(int[] row)
        {
            for (int i = 0; i < 3; i++)
            {
                if (row[i] < 0 || row[i] == (int)ObstacleAction.Ramp)
                {
                    _lastSafeLane = i - 1;
                    return;
                }
            }
            _lastSafeLane = 0;
        }

        // ================= Placement d'items =================

        private TrackItem SpawnObstacle(SegmentSpawner.SegmentSlot slot, int lane,
            ObstacleAction action, float localZ, float worldZ)
        {
            GameObject obj = GetFromPool(_obstaclePool, ObstacleKey(action),
                delegate { return ObstacleFactory.Create(CurrentTrack, action, lane); });

            obj.transform.SetParent(slot.Root, false);
            obj.transform.localPosition = new Vector3(TrackLayout.LaneX(lane), 0f, localZ);
            obj.transform.localRotation = Quaternion.identity;
            obj.SetActive(true);

            ObstacleView view = obj.GetComponent<ObstacleView>();
            if (view == null) view = obj.GetComponentInChildren<ObstacleView>(true);
            if (view != null)
            {
                view.Lane = lane;
                view.Action = action;
                if (view.Badge != null)
                    view.Badge.gameObject.SetActive(ShowObstacleBadges);
                if (view.BadgeLabel != null)
                    view.BadgeLabel.text = BadgeText(action);
            }

            TrackItem item = RentItem();
            item.Kind = ItemKind.Obstacle;
            item.Object = obj;
            item.Transform = obj.transform;
            item.Slot = slot;
            item.Lane = lane;
            item.Action = action;
            item.ObstacleView = view;
            item.PoolKey = ObstacleKey(action);
            item.RowZ = worldZ;
            item.PrevZ = worldZ;
            _items.Add(item);
            return item;
        }

        private void PlaceGiftGroup(SegmentSpawner.SegmentSlot slot, float localZ)
        {
            // Souvent dans la voie sûre de la dernière rangée : guide le joueur.
            int lane = UnityEngine.Random.value < 0.55f
                ? _lastSafeLane
                : UnityEngine.Random.Range(-1, 2);
            CollectibleType type = UnityEngine.Random.value < 0.22f
                ? CollectibleType.Star : CollectibleType.Gift;
            bool air = UnityEngine.Random.value < 0.22f;
            int count = UnityEngine.Random.Range(4, 7);
            PlaceGiftLine(slot, lane, localZ, count, type, air);

            // Cadeau doré rare en fin de ligne (plus fréquent en jungle).
            float goldenChance = CurrentTrack == TrackId.Jungle ? 0.14f : 0.035f;
            if (UnityEngine.Random.value < goldenChance)
            {
                SpawnCollectible(slot, lane, CollectibleType.GoldenGift, PowerUpType.None,
                    localZ + count * 2f, air ? 2.0f : 0.95f);
            }
        }

        private void PlaceGiftLine(SegmentSpawner.SegmentSlot slot, int lane, float localZ,
            int count, CollectibleType type, bool air)
        {
            for (int i = 0; i < count; i++)
            {
                float y = air ? 1.65f + Mathf.Sin(i / (float)Mathf.Max(1, count - 1) * Mathf.PI) * 0.55f
                              : 0.9f;
                SpawnCollectible(slot, lane, type, PowerUpType.None, localZ + i * 2f, y);
            }
        }

        private void PlaceStarArc(SegmentSpawner.SegmentSlot slot, int lane, float localZ)
        {
            SpawnCollectible(slot, lane, CollectibleType.Star, PowerUpType.None, localZ - 2.2f, 1.55f);
            SpawnCollectible(slot, lane, CollectibleType.Star, PowerUpType.None, localZ, 2.05f);
            SpawnCollectible(slot, lane, CollectibleType.Star, PowerUpType.None, localZ + 2.2f, 1.55f);
        }

        private void PlacePowerUp(SegmentSpawner.SegmentSlot slot, float localZ)
        {
            int lane = UnityEngine.Random.Range(-1, 2);
            PowerUpType[] types =
            {
                PowerUpType.Boots, PowerUpType.ScoreX2,
                PowerUpType.Shield, PowerUpType.Magnet,
            };
            PowerUpType type = types[UnityEngine.Random.Range(0, types.Length)];
            SpawnCollectible(slot, lane, CollectibleType.PowerUp, type, localZ, 1.15f);
        }

        private void SpawnCollectible(SegmentSpawner.SegmentSlot slot, int lane,
            CollectibleType type, PowerUpType powerUp, float localZ, float y)
        {
            GameObject obj = GetFromPool(_collectiblePool, CollectibleKey(type, powerUp),
                delegate { return CollectibleFactory.Create(type, powerUp); });

            obj.transform.SetParent(slot.Root, false);
            obj.transform.localPosition = new Vector3(TrackLayout.LaneX(lane), y, localZ);
            obj.transform.localRotation = Quaternion.identity;
            obj.SetActive(true);

            CollectibleView view = obj.GetComponent<CollectibleView>();
            if (view == null) view = obj.GetComponentInChildren<CollectibleView>(true);
            if (view != null)
            {
                view.Type = type;
                view.PowerUp = powerUp;
            }

            TrackItem item = RentItem();
            item.Kind = ItemKind.Collectible;
            item.Object = obj;
            item.Transform = obj.transform;
            item.Slot = slot;
            item.Lane = lane;
            item.CollectibleType = type;
            item.PowerUp = powerUp;
            item.CollectibleView = view;
            item.PoolKey = CollectibleKey(type, powerUp);
            item.BaseY = y;
            item.PrevZ = slot.CenterZ + localZ;
            _items.Add(item);
        }

        private void PlaceZone(SegmentSpawner.SegmentSlot slot, float localZ)
        {
            ZoneKind kind;
            int windDirection = 0;
            switch (CurrentTrack)
            {
                case TrackId.NeonCity: kind = ZoneKind.Boost; break;
                case TrackId.GoldenDesert:
                    kind = ZoneKind.Wind;
                    windDirection = UnityEngine.Random.value < 0.5f ? -1 : 1;
                    break;
                default: kind = ZoneKind.Ice; break;
            }

            int key = (int)kind * 4 + (windDirection + 1);
            ZoneKind capturedKind = kind;
            int capturedDirection = windDirection;
            GameObject obj = GetFromPool(_zonePool, key,
                delegate { return BuildZoneMarker(capturedKind, capturedDirection); });

            obj.transform.SetParent(slot.Root, false);
            obj.transform.localPosition = new Vector3(0f, 0f, localZ);
            obj.transform.localRotation = Quaternion.identity;
            obj.SetActive(true);
            RefreshZoneLabel(obj, kind);

            TrackItem item = RentItem();
            item.Kind = ItemKind.Zone;
            item.Object = obj;
            item.Transform = obj.transform;
            item.Slot = slot;
            item.Zone = kind;
            item.WindDirection = windDirection;
            item.PoolKey = key;
            item.PrevZ = slot.CenterZ + localZ;
            _items.Add(item);
        }

        // ================= Libellés de badges (factory DA) =================

        private string BadgeText(ObstacleAction action)
        {
            switch (action)
            {
                case ObstacleAction.Jump: return French ? "\u2191 SAUTE" : "\u2191 JUMP";
                case ObstacleAction.Slide: return French ? "\u2193 GLISSE" : "\u2193 SLIDE";
                case ObstacleAction.Dodge: return French ? "\u2190\u2192 ESQUIVE" : "\u2190\u2192 DODGE";
                default: return French ? "RAMPE !" : "RAMP!";
            }
        }

        private static Font _badgeFont;
        private static bool _badgeFontLoaded;

        private static void ApplySignFont(TextMesh label)
        {
            if (!_badgeFontLoaded)
            {
                _badgeFontLoaded = true;
                _badgeFont = Resources.Load<Font>("Fonts/Baloo2");
            }
            if (_badgeFont != null)
            {
                label.font = _badgeFont;
                Renderer renderer = label.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = _badgeFont.material;
            }
        }

        // ================= Marqueurs de zones (procéduraux, URP) =================

        private GameObject BuildZoneMarker(ZoneKind kind, int windDirection)
        {
            GameObject marker = new GameObject("Zone_" + kind);
            switch (kind)
            {
                case ZoneKind.Ice: BuildIceMarker(marker); break;
                case ZoneKind.Boost: BuildBoostMarker(marker); break;
                case ZoneKind.Wind: BuildWindMarker(marker, windDirection); break;
            }
            return marker;
        }

        private void BuildIceMarker(GameObject marker)
        {
            Color ice = DesignSystem.Hex(0x9FE8FF);
            // Plaque translucide pleine largeur.
            AddBox(marker, new Vector3(0f, 0.04f, 4f), new Vector3(7.4f, 0.07f, 9f),
                UrpMaterial(ice, 0.55f, ice, 0.5f));
            // Chevrons d'alerte au début de la plaque.
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * TrackLayout.LaneWidth;
                AddBox(marker, new Vector3(x - 0.32f, 0.10f, 0.4f), new Vector3(0.85f, 0.06f, 0.28f),
                    UrpMaterial(DesignSystem.CoralRed, 1f, DesignSystem.CoralRed, 0.4f), 35f);
                AddBox(marker, new Vector3(x + 0.32f, 0.10f, 0.4f), new Vector3(0.85f, 0.06f, 0.28f),
                    UrpMaterial(DesignSystem.CoralRed, 1f, DesignSystem.CoralRed, 0.4f), -35f);
            }
            // Panneau latéral « GLACE ! ».
            AddSign(marker, new Vector3(4.1f, 0f, 0f), DesignSystem.ElectricCyan,
                DesignSystem.MidnightNavy);
        }

        private void BuildBoostMarker(GameObject marker)
        {
            Color neon = DesignSystem.Hex(0xFF4FD8);
            AddBox(marker, new Vector3(0f, 0.04f, 1.5f), new Vector3(7.4f, 0.07f, 4f),
                UrpMaterial(neon, 0.6f, neon, 1.2f));
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * TrackLayout.LaneWidth;
                AddBox(marker, new Vector3(x - 0.32f, 0.10f, 1.5f), new Vector3(0.85f, 0.06f, 0.28f),
                    UrpMaterial(DesignSystem.ElectricCyan, 1f, DesignSystem.ElectricCyan, 1.2f), 35f);
                AddBox(marker, new Vector3(x + 0.32f, 0.10f, 1.5f), new Vector3(0.85f, 0.06f, 0.28f),
                    UrpMaterial(DesignSystem.ElectricCyan, 1f, DesignSystem.ElectricCyan, 1.2f), -35f);
            }
        }

        private void BuildWindMarker(GameObject marker, int direction)
        {
            // Grande flèche au-dessus de la piste, dans le sens de la rafale.
            Color gold = DesignSystem.PremiumGold;
            Material material = UrpMaterial(gold, 1f, gold, 0.7f);
            AddBox(marker, new Vector3(-direction * 0.7f, 3.1f, 0f),
                new Vector3(2.2f, 0.42f, 0.42f), material);
            AddBox(marker, new Vector3(direction * 0.85f, 3.55f, 0f),
                new Vector3(1.15f, 0.42f, 0.42f), material, 0f, direction * 42f);
            AddBox(marker, new Vector3(direction * 0.85f, 2.65f, 0f),
                new Vector3(1.15f, 0.42f, 0.42f), material, 0f, -direction * 42f);
            AddSign(marker, new Vector3(-direction * 4.1f, 0f, 0f), gold,
                DesignSystem.MidnightNavy);
        }

        private void AddSign(GameObject parent, Vector3 basePosition, Color plateColor, Color textColor)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "SignPost";
            Destroy(post.GetComponent<Collider>());
            post.transform.SetParent(parent.transform, false);
            post.transform.localPosition = basePosition + new Vector3(0f, 0.9f, 0f);
            post.transform.localScale = new Vector3(0.12f, 0.9f, 0.12f);
            post.GetComponent<Renderer>().sharedMaterial =
                UrpMaterial(DesignSystem.DeepBlue, 1f, Color.black, 0f);

            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "SignPlate";
            Destroy(plate.GetComponent<Collider>());
            plate.transform.SetParent(parent.transform, false);
            plate.transform.localPosition = basePosition + new Vector3(0f, 2.0f, 0.07f);
            plate.transform.localScale = new Vector3(1.9f, 0.65f, 0.08f);
            Renderer plateRenderer = plate.GetComponent<Renderer>();
            plateRenderer.sharedMaterial = UrpMaterial(plateColor, 1f, plateColor, 0.35f);
            plateRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject labelObject = new GameObject("ZoneLabel");
            labelObject.transform.SetParent(parent.transform, false);
            labelObject.transform.localPosition = basePosition + new Vector3(0f, 2.0f, -0.02f);
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.34f;
            label.fontSize = 72;
            label.color = textColor;
            ApplySignFont(label);
        }

        private void RefreshZoneLabel(GameObject marker, ZoneKind kind)
        {
            TextMesh label = marker.GetComponentInChildren<TextMesh>(true);
            if (label == null) return;
            if (kind == ZoneKind.Ice) label.text = French ? "GLACE !" : "ICE!";
            else if (kind == ZoneKind.Wind) label.text = French ? "VENT !" : "WIND!";
            else label.text = string.Empty;
        }

        private static void AddBox(GameObject parent, Vector3 localPosition, Vector3 scale,
            Material material, float yawDegrees = 0f, float rollDegrees = 0f)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "MarkerPart";
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = localPosition;
            box.transform.localScale = scale;
            box.transform.localRotation = Quaternion.Euler(0f, yawDegrees, rollDegrees);
            Renderer renderer = box.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Matériau URP/Lit (transparent si alpha &lt; 1, émissif optionnel).</summary>
        internal static Material UrpMaterial(Color color, float alpha, Color emission,
            float emissionIntensity)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard"); // repli éditeur sans URP
            Material material = new Material(shader);
            Color baseColor = new Color(color.r, color.g, color.b, alpha);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
            material.color = baseColor;

            if (alpha < 1f && material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f); // transparent
                material.SetFloat("_Blend", 0f);   // alpha blend
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            if (emissionIntensity > 0f && material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", emission * emissionIntensity);
                material.EnableKeyword("_EMISSION");
            }
            return material;
        }

        // ================= Pools =================

        private int ObstacleKey(ObstacleAction action)
        {
            return (int)CurrentTrack * 8 + (int)action;
        }

        private static int CollectibleKey(CollectibleType type, PowerUpType powerUp)
        {
            return (int)type * 8 + (int)powerUp;
        }

        private GameObject GetFromPool(Dictionary<int, Stack<GameObject>> pool, int key,
            Func<GameObject> factory)
        {
            Stack<GameObject> stack;
            if (pool.TryGetValue(key, out stack) && stack.Count > 0)
                return stack.Pop();
            return factory.Invoke();
        }

        private void ReturnToPool(Dictionary<int, Stack<GameObject>> pool, int key, GameObject obj)
        {
            if (obj == null) return;
            obj.transform.SetParent(_poolRoot, false);
            obj.SetActive(false);
            Stack<GameObject> stack;
            if (!pool.TryGetValue(key, out stack))
            {
                stack = new Stack<GameObject>();
                pool[key] = stack;
            }
            stack.Push(obj);
        }

        private TrackItem RentItem()
        {
            TrackItem item = _itemPool.Count > 0 ? _itemPool.Pop() : new TrackItem();
            item.Evaluated = false;
            item.TutorialHint = null;
            item.HintShown = false;
            item.Magnetized = false;
            item.WarningShown = false;
            item.ObstacleView = null;
            item.CollectibleView = null;
            return item;
        }

        private void ReturnItem(TrackItem item)
        {
            switch (item.Kind)
            {
                case ItemKind.Obstacle:
                    ReturnToPool(_obstaclePool, item.PoolKey, item.Object);
                    break;
                case ItemKind.Collectible:
                    ReturnToPool(_collectiblePool, item.PoolKey, item.Object);
                    break;
                case ItemKind.Zone:
                    ReturnToPool(_zonePool, item.PoolKey, item.Object);
                    break;
            }
            item.Object = null;
            item.Transform = null;
            item.Slot = null;
            _itemPool.Push(item);
        }


        private void ClearAllItems()
        {
            for (int i = _items.Count - 1; i >= 0; i--)
                ReturnItem(_items[i]);
            _items.Clear();
        }
    }
}
