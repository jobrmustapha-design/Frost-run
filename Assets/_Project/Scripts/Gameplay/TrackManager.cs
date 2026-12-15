using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Piste défilante FROST RUN : génération dense et validée (TrackPlanner),
    /// trains de Noël longs à toit courable via rampes, wagons, barrières
    /// SAUTE, arches GLISSE, bonhommes/boules/murs ESQUIVE, pièces étoile
    /// dorées en lignes/arcs/zigzags, power-ups fréquents, collisions
    /// AABB logiques balayées chaque frame (CollisionLogic) : aucun
    /// obstacle solide traversable, trébuchement/éjection/capture selon
    /// la règle « une erreur » (PlayerController.RegisterHit).
    ///
    /// Coordonnée de génération : distance absolue de course D. Un item à la
    /// distance D est affiché à z = D - TrackDistance (joueur en z = 0).
    /// Les items ne sont plus parentés aux segments de décor : ils défilent
    /// ici, ce qui autorise les trains plus longs qu'un segment et un
    /// pooling propre. Zéro allocation par frame en régime établi (buffers
    /// et pools réutilisés, aucun LINQ, aucune chaîne dans la boucle).
    /// </summary>
    // Ordre d'exécution (revue M2) : PlayerController (-100) intègre
    // voies/saut, GameManager (0, défaut) avance Distance/EffectiveSpeed,
    // puis la piste déplace le monde du même dz et teste les collisions
    // sur des positions fraîches et synchrones (train arrivant inclus),
    // avant ChaserController (100) et PowerUpManager (500).
    [DefaultExecutionOrder(50)]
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

        /// <summary>Distance de piste (inclut la décélération post-crash).</summary>
        public float TrackDistance { get { return Distance + _extraScroll; } }

        /// <summary>Difficulté 0..1 à la position courante (HUD/debug).</summary>
        public float Difficulty01 { get { return TrackPlanner.DifficultyAt(TrackDistance); } }

        /// <summary>Palier de difficulté V4 courant (HUD/debug, nom +
        /// déblocages documentés dans DifficultyDirector).</summary>
        public DifficultyTier CurrentTier
        {
            get { return DifficultyDirector.TierAt(TrackDistance); }
        }

        /// <summary>Planificateur de génération (lecture : tests/debug).</summary>
        public TrackPlanner Planner { get { return _planner; } }

        /// <summary>Interrupteur global des badges tutoriel (défaut :
        /// oui). Même à true, les badges ne s'affichent que sur les
        /// 3 obstacles d'enseignement du tout début de course
        /// (TutorialBadgeLogic) ; hors début, aucun texte sur les
        /// obstacles, trains inclus.</summary>
        public bool ShowObstacleBadges = true;

        /// <summary>Badges tutoriel montrés dans la course courante
        /// (0..3, lecture : tests/debug).</summary>
        public int TutorialBadgesShown { get { return _tutorialBadgesShown; } }

        /// <summary>Masque des gestes déjà enseignés cette course
        /// (TutorialBadgeLogic, lecture : tests/debug).</summary>
        public int TutorialTaughtMask { get { return _tutorialTaughtMask; } }

        /// <summary>"ice", "boost", "wind_warning", "wind_push", "wind_braced".</summary>
        public event Action<string> OnMechanicTriggered;

        // ---- Types internes ----
        private int _contactResolvedFrame = -1;

        /// <summary>Reprise après pause : les boîtes précédentes sont
        /// périmées, le balayage repart de la position courante (pas de
        /// capture fantôme, revue M4).</summary>
        public void InvalidatePrevBoxes()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].HasPrevBox = false;
                // Un contact différé d'avant la pause/reprise ne doit
                // pas se résoudre après (capture fantôme, revue M4).
                _items[i].PendingContact = false;
            }
        }

        private enum ItemKind { Obstacle, Collectible, Zone }
        private enum ZoneKind { Ice, Boost, Wind }

        private class TrackItem
        {
            public ItemKind Kind;
            public GameObject Object;
            public Transform Transform;
            public float PrevZ;
            public bool Evaluated;
            public bool Collected;
            public int PoolKey;
            public float FrontDistance; // distance absolue du front (-Z)
            public float BackDistance;
            // Obstacle
            public int Lane;
            public ObstacleAction Action;
            public ObstacleKind ObstacleKind;
            public ObstacleView ObstacleView;
            public float Length;
            public float TopY;
            public float BaseY;
            public bool HasRamp;
            public bool OnRoof;
            // Collision AABB continue : verrou tant que le recouvrement
            // dure (réarmé à la sortie du volume), résolu définitif si
            // détruit/fatal, front effectif précédent pour le balayage.
            public bool ContactLatched;
            // Contact différé (revue M3) : un seul contact résolu par
            // frame ; les autres gardent leur nature (face/flanc) et
            // sont résolus la frame suivante, sans perdre le balayage.
            public bool PendingContact;
            public ContactKind PendingContactKind;
            // Évaluation du sous-pas courant (arbitrage M3).
            public ObstacleBox FrameBox;
            public bool FrameOverlaps;
            public bool FrameOnSupportPath;
            public bool Resolved;
            public bool PassedCounted;
            public float PrevFrontZ;
            public float PrevBackZ;
            public bool HasPrevBox;
            public string TutorialHint;
            public bool HintShown;
            // Tutoriel début de course (4.0.1) : obstacle
            // d'enseignement (un des 3 premiers) / badge réellement
            // autorisé à s'afficher (culling badge). Faux pour tout
            // le reste de la course, pooling inclus.
            public bool IsTutorialTeaching;
            public bool BadgeAllowed;
            // Collectible
            public CollectibleType CollectibleType;
            public PowerUpType PowerUp;
            public FrostPowerUpType FrostPowerUp;
            public CollectibleView CollectibleView;
            public bool Magnetized;
            // Zone
            public ZoneKind Zone;
            public int WindDirection;
            // Culling distance (1.3.0) : renderers cachés par objet poolé.
            public Renderer[] Renderers;
            public Renderer[] BadgeRenderers;
            public bool RenderersVisible = true;
            public bool BadgeVisible = true;
            public bool WarningShown;
            public float WarningTime;
        }

        private SegmentSpawner _spawner;
        private Transform _poolRoot;
        private readonly List<TrackItem> _items = new List<TrackItem>(192);
        private readonly Stack<TrackItem> _itemPool = new Stack<TrackItem>();
        private readonly Dictionary<int, Stack<GameObject>> _obstaclePool =
            new Dictionary<int, Stack<GameObject>>();
        private readonly Dictionary<int, Stack<GameObject>> _collectiblePool =
            new Dictionary<int, Stack<GameObject>>();
        private readonly Dictionary<int, Stack<GameObject>> _zonePool =
            new Dictionary<int, Stack<GameObject>>();

        private readonly TrackPlanner _planner = new TrackPlanner(12345);
        private readonly List<PlannedObstacle> _beatBuffer = new List<PlannedObstacle>(6);
        private bool _trackSet;
        private float _extraScroll;
        private float _nextCoinDistance;
        private float _nextPowerUpDistance;
        private float _nextFlightCoinDistance;
        private float _nextZoneDistance;
        private int _lastSafeLane;
        private float _lastNearMissDistance = -100f;

        // État tutoriel début de course (TutorialBadgeLogic) : remis
        // à zéro par ClearRun/BuildPreview uniquement — une reprise
        // ou un continue en pleine course ne réarme jamais les
        // badges. _beatsSpawnedThisRun compte les rangées spawnées
        // (pas générées : une rangée sautée derrière le segment ne
        // consomme pas le tutoriel).
        private int _beatsSpawnedThisRun;
        private int _tutorialTaughtMask;
        private int _tutorialBadgesShown;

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
            PowerUpManager.Ensure(transform);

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

        /// <summary>Réarme le tutoriel de début de course (3 badges
        /// d'enseignement). Appelé avant le remplissage initial :
        /// FillAllSegments spawne immédiatement les rangées tutoriel.</summary>
        private void ResetTutorialBadges()
        {
            _beatsSpawnedThisRun = 0;
            _tutorialTaughtMask = 0;
            _tutorialBadgesShown = 0;
        }

        /// <summary>Réinitialise la piste pour une nouvelle partie.</summary>
        public void ClearRun()
        {
            IsPreview = false;
            ClearAllItems();
            ResetTutorialBadges();
            _extraScroll = 0f;
            _planner.Reset(UnityEngine.Random.Range(1, int.MaxValue));
            _nextCoinDistance = 12f;      // pièces dès les premières secondes
            _nextPowerUpDistance = 135f;  // premier power-up tôt
            _nextFlightCoinDistance = 0f;
            _lastSafeLane = 0;
            _lastNearMissDistance = -100f;
            // Chaque circuit a sa mécanique de zone (voir PlaceZone).
            switch (CurrentTrack)
            {
                case TrackId.VolcanoKingdom: _nextZoneDistance = 190f; break;
                case TrackId.NeonCity:
                case TrackId.TropicalIsland: _nextZoneDistance = 200f; break;
                case TrackId.IceKingdom:
                case TrackId.ChristmasVillage:
                case TrackId.EnchantedForest: _nextZoneDistance = 210f; break;
                default: _nextZoneDistance = 220f; break; // désert, jungle, montagnes
            }
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null) powerUps.ResetForRun();
            _spawner.ResetPositions();
            FillAllSegments();
            _decelSpeed = 0f;
            _pendingWindDirection = 0;
        }

        /// <summary>Décor statique pour les menus, avec pièces/cadeaux décoratifs.</summary>
        public void BuildPreview(TrackId track)
        {
            SetTrack(track);
            IsPreview = true;
            ClearAllItems();
            ResetTutorialBadges();
            _extraScroll = 0f;
            _spawner.ResetPositions();
            PlaceCoinLine(0, TrackDistance + 18f, 6, CollectibleType.Star, 0.85f);
            PlaceCoinLine(-1, TrackDistance + 34f, 5, CollectibleType.Gift, 0.85f);
            PlaceCoinLine(1, TrackDistance + 48f, 5, CollectibleType.Star, 0.85f);
            _decelSpeed = 0f;
        }

        // ================= Boucle =================

        private void Update()
        {
            GameState state = GM != null ? GM.State : GameState.Boot;

            if (state == GameState.GameOver && _lastState == GameState.Playing)
                _decelSpeed = GM.EffectiveSpeed;
            _lastState = state;

            float dt = Time.deltaTime;
            if (state == GameState.Playing)
            {
                SpawnFlightCoinsIfNeeded();
                // Sous-pas de collision (revue M2) : le monde avance par
                // pas de <= 0,55 m (et <= 1/60 s) pour que support,
                // AABB balayée et push-out voient des positions
                // intermédiaires même à 44 m/s / frame de 0,33 s.
                // L'AABB balayée reste le filet anti-tunneling.
                float dz = CurrentSpeed * dt;
                int steps = Mathf.Clamp(Mathf.Max(
                    Mathf.CeilToInt(dt / (1f / 60f)),
                    Mathf.CeilToInt(dz / 0.55f)), 1, 40);
                float subDt = dt / steps;
                float subDz = dz / steps;
                for (int i = 0; i < steps; i++)
                {
                    _spawner.Move(subDz);
                    UpdateItems(subDt, subDz, true);
                }
                UpdatePendingWind(dt);
            }
            else if (state == GameState.GameOver && _decelSpeed > 0f)
            {
                _decelSpeed = Mathf.Max(0f, _decelSpeed - 26f * dt);
                float dz = _decelSpeed * dt;
                _extraScroll += dz;
                _spawner.Move(dz);
                UpdateItems(dt, dz, false);
            }
        }

        /// <summary>
        /// Front effectif d'un obstacle : pour un train ARRIVANT, le front
        /// est piloté en distance de course (ObstacleView.LateUpdate le
        /// recopie en visuel) ; le calculer ici synchronise collision et
        /// support sur la distance, sans retard d'une frame du visuel.
        /// </summary>
        private float EffectiveFrontZ(TrackItem item)
        {
            ObstacleView view = item.ObstacleView;
            if (view != null && view.Motion == ObstacleMotion.IncomingTrain)
                return (view.ArrivalDistance - TrackDistance) * view.MotionRatio;
            return item.Transform.position.z - item.Length * 0.5f;
        }

        private float EffectiveBackZ(TrackItem item)
        {
            return EffectiveFrontZ(item) + item.Length;
        }

        /// <summary>Hauteur de la rampe à z = 0 (0 avant, toit après).</summary>
        private float RampTopAtPlayer(TrackItem item)
        {
            float frontZ = EffectiveFrontZ(item);
            float progress = Mathf.Clamp01((0f - frontZ) / item.Length);
            return progress * TrackPlanner.TrainRoofHeight;
        }

        /// <summary>Boîte logique courante d'un obstacle (CollisionLogic).</summary>
        private ObstacleBox BoxOf(TrackItem item)
        {
            float frontZ = EffectiveFrontZ(item);
            float backZ = frontZ + item.Length;
            float prevFrontZ = item.HasPrevBox ? item.PrevFrontZ : frontZ;
            float prevBackZ = item.HasPrevBox ? item.PrevBackZ : backZ;
            float topOverride = item.ObstacleKind == ObstacleKind.TrainRamp
                ? RampTopAtPlayer(item) : 0f;
            return CollisionLogic.BoxFor(item.ObstacleKind,
                item.Transform.position.x, item.BaseY,
                frontZ, backZ, prevFrontZ, prevBackZ, topOverride);
        }

        /// <summary>
        /// Sol sous le joueur : rampe de train (montée progressive) ou toit
        /// de train/wagon si les pieds sont au niveau du toit (atterrissage,
        /// course sur toit, transition rampe -> toit). Jamais de
        /// téléportation depuis le sol ou le flanc : en dessous du seuil
        /// StepUpTolerance, c'est un contact solide (UpdateObstacles).
        /// </summary>
        private void UpdateSupportHeight()
        {
            PlayerController player = Player;
            if (player == null) return;
            float support = 0f;
            float playerY = player.JumpHeight;
            float prevSupport = player.GroundHeight;

            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle || item.Collected ||
                    item.Resolved) continue;
                float frontZ = EffectiveFrontZ(item);
                float backZ = frontZ + item.Length;
                if (Mathf.Abs(player.LaneX - TrackLayout.LaneX(item.Lane)) > 0.98f)
                    continue;
                // Rampe franchie EN UNE FRAME (hitch / bas FPS : dz peut
                // dépasser la longueur de rampe 4,6 m) : le support est
                // balayé comme la collision AABB, sinon le front du train
                // devient fatal alors que le joueur suivait la rampe.
                // Rampe ENTIÈRE franchie en un sous-pas (hitch) : le
                // joueur qui la suivait arrive sur le toit. Le simple
                // passage du FRONT de rampe ne donne que la hauteur
                // de rampe au joueur (branche TrainRamp ci-dessous),
                // jamais une téléportation au toit.
                bool crossedWholeRamp = item.HasPrevBox &&
                    item.PrevFrontZ > 0f && backZ <= 0f;
                bool crossedTrainFront = item.HasPrevBox &&
                    item.PrevFrontZ > 0f && frontZ <= 0f;
                if (player.IsGrounded &&
                    ((crossedWholeRamp &&
                      item.ObstacleKind == ObstacleKind.TrainRamp) ||
                     (crossedTrainFront && item.HasRamp &&
                      prevSupport > 0.35f)))
                {
                    support = Mathf.Max(support,
                        TrackPlanner.TrainRoofHeight);
                    continue;
                }
                if (frontZ > 0f || backZ < 0f) continue;

                if (item.ObstacleKind == ObstacleKind.TrainRamp)
                {
                    float rampHeight = RampTopAtPlayer(item);
                    // Suivi de rampe tolérant au retard d'une frame entre
                    // PlayerController.Update et TrackManager.Update
                    // (à haute vitesse les pieds peuvent laguer la rampe).
                    bool following = player.IsGrounded && prevSupport > 0.35f;
                    if (playerY >= rampHeight - 0.85f || following)
                        support = Mathf.Max(support, rampHeight);
                }
                else if (item.TopY > 1.2f &&
                    CollisionLogic.IsLong(item.ObstacleKind) &&
                    !item.OnRoof)
                {
                    // Support = toit de train/wagon uniquement (revue
                    // C2) : mur/bonhomme/arche ne portent jamais le héros.
                    bool landing = playerY >=
                        item.TopY - CollisionLogic.StepUpTolerance;
                    // Déjà sur rampe/toit (grounded, support haut) et
                    // au-dessus de ce toit : transition rampe -> toit
                    // malgré le retard d'une frame des pieds.
                    bool roofWalk = player.IsGrounded && prevSupport > 1.2f;
                    if (landing || roofWalk)
                        support = Mathf.Max(support, item.TopY);
                }
            }
            player.SetSupportHeight(support);
        }

        private void UpdateItems(float dt, float dz, bool collisions)
        {
            PlayerController player = Player;

            // Phase 1 : déplacement du monde vers le joueur (z = 0).
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                Vector3 pos = item.Transform.position;
                item.PrevZ = pos.z;

                if (item.Collected)
                {
                    // Animation de collecte sur place, retour au pool à la fin.
                    if (!item.Object.activeSelf)
                    {
                        _items.RemoveAt(i);
                        ReturnItem(item);
                    }
                    continue;
                }

                float move = dz;
                if (collisions && item.Kind == ItemKind.Obstacle &&
                    item.ObstacleKind == ObstacleKind.GiantSnowball &&
                    pos.z < 42f && pos.z > -4f)
                {
                    // Boule roulante : elle avance vers le joueur (activation
                    // à 46 m pour ne pas casser la planification).
                    float roll = (1.5f + Difficulty01 * 0.9f) * dt;
                    move += roll;
                    item.FrontDistance -= roll;
                    item.BackDistance -= roll;
                    if (item.ObstacleView != null) item.ObstacleView.Roll(move);
                }

                pos.z -= move;
                item.Transform.position = pos;
                // Mouvement propre synchronisé AVANT support/collisions
                // du même sous-pas (revue M2) : x du bonhomme glissant,
                // oscillation, serpentin et front du train arrivant
                // sont ceux que l'AABB va tester, pas ceux de la frame
                // précédente (ancien LateUpdate d'ObstacleView).
                if (item.Kind == ItemKind.Obstacle &&
                    item.ObstacleView != null)
                    item.ObstacleView.SyncMotionBeforeCollision();
            }

            // Phase 2 : support (rampe/toit) sur les positions à jour,
            // avant les collisions de la même frame.
            if (collisions) UpdateSupportHeight();

            // Phase 3 : collectes / zones, puis collisions obstacles
            // arbitrées (un seul contact résolu par frame, revue M3).
            if (collisions && player != null)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    TrackItem item = _items[i];
                    if (item.Collected) continue;
                    if (item.Kind == ItemKind.Collectible)
                        UpdateCollectible(item, player, dt);
                    else if (item.Kind == ItemKind.Zone)
                        UpdateZone(item, player);
                }
                UpdateObstacles(player);
            }

            // Phase 4 : culling + retour au pool derrière le joueur.
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                if (item.Collected) continue;
                Vector3 pos = item.Transform.position;
                ApplyItemCulling(item, pos.z);
                float backZ = item.Kind == ItemKind.Obstacle
                    ? EffectiveBackZ(item) : pos.z;
                if (backZ < -15f)
                {
                    _items.RemoveAt(i);
                    ReturnItem(item);
                }
            }
        }

        // ================= Collisions obstacles =================

        /// <summary>
        /// Collision continue d'un obstacle : AABB balayée en Z évaluée
        /// chaque frame (CollisionLogic.Overlaps), verrouillée tant que
        /// le recouvrement dure et réarmée à la sortie du volume. C'est
        /// ce qui rend tout solide infranchissable : front, flanc,
        /// retombée dans le corps, train arrivant et haute vitesse sont
        /// tous détectés, sans plan unique ni tunneling.
        /// </summary>
        /// <summary>
        /// Collisions obstacles d'un sous-pas, arbitrées (revue M3) :
        ///  1. chaque obstacle est évalué (AABB balayée, exemption
        ///     support limitée au volume porteur, revue C2) ;
        ///  2. UN seul contact est résolu par frame — le plus grave
        ///     (front solide &gt; flanc solide &gt; rampe &gt; cassable),
        ///     les contacts différés des frames précédentes d'abord à
        ///     gravité égale. Les autres sont différés en gardant leur
        ///     nature face/flanc : un front fatal ne dégénère plus en
        ///     flanc parce qu'un cassable de la même rangée a consommé
        ///     le budget de la frame, et le balayage n'est pas perdu si
        ///     l'obstacle finit de traverser pendant le différé ;
        ///  3. garantie géométrique (revue C3) : tout solide qui
        ///     recouvre encore le héros après résolution (verrouillé,
        ///     différé, grâce) le repousse positionnellement hors du
        ///     volume — jamais dedans, jamais de traversée intérieure.
        /// </summary>
        private void UpdateObstacles(PlayerController player)
        {
            float playerHeight = player.IsSliding
                ? CollisionLogic.SlidingHeight
                : CollisionLogic.StandingHeight;
            bool capturePhase = player.ChasePhase == ChasePhase.Attack ||
                player.ChasePhase == ChasePhase.Capture;

            // 1. Évaluation de tous les obstacles du sous-pas.
            TrackItem best = null;
            int bestPriority = -1;
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle || item.Collected)
                    continue;
                ObstacleBox box = BoxOf(item);
                item.FrameBox = box;

                // Phrase tutoriel dès que l'obstacle d'enseignement
                // est à portée de lecture (<= 34 m), une seule fois.
                // Le 1er obstacle spawne déjà à ~29,5 m (FirstBeat
                // 30 m) : l'ancien déclenchement sur franchissement
                // du seuil 34 m ne pouvait jamais l'émettre.
                if (!item.HintShown && item.TutorialHint != null &&
                    box.FrontZ <= 34f && box.BackZ > 0f)
                {
                    item.HintShown = true;
                    if (GM != null) GM.EmitPhrase(item.TutorialHint);
                }
                if (box.PrevFrontZ > 0f && box.FrontZ <= 0f)
                    item.Evaluated = true; // front franchi (zones/vent)

                // Trajectoire supportée légitime (rampe suivie, toit
                // couru, transition rampe -> toit) : les pieds peuvent
                // laguer le support d'une frame, ce n'est pas un choc.
                // Exemption STRICTEMENT limitée au volume porteur
                // (revue C2) : rampe suivie ou train/wagon dont le toit
                // porte le héros. Un obstacle posé SUR le toit, un mur,
                // un bonhomme ou une arche restent toujours actifs.
                bool onSupportPath = player.IsGrounded &&
                    player.GroundHeight > 0.35f &&
                    CollisionLogic.IsSupportCarrier(item.ObstacleKind,
                        item.OnRoof) &&
                    Mathf.Abs(player.LaneX -
                        TrackLayout.LaneX(item.Lane)) < 0.98f &&
                    (item.ObstacleKind == ObstacleKind.TrainRamp ||
                     (item.TopY > 1.2f &&
                      player.GroundHeight >= item.TopY - 0.35f &&
                      player.JumpHeight >= item.TopY - 0.90f));
                item.FrameOnSupportPath = onSupportPath;
                item.FrameOverlaps = !item.Resolved && GM != null &&
                    !player.IsDead && !onSupportPath && !capturePhase &&
                    CollisionLogic.Overlaps(box, player.LaneX,
                        player.JumpHeight, playerHeight);

                bool candidate = !item.Resolved && GM != null &&
                    !player.IsDead && !capturePhase &&
                    (item.PendingContact ||
                     (item.FrameOverlaps && !item.ContactLatched));
                if (candidate)
                {
                    ContactKind kind = item.PendingContact
                        ? item.PendingContactKind
                        : CollisionLogic.ContactOf(box, player.LaneX);
                    int priority = CollisionLogic.ContactPriority(
                        item.ObstacleKind, kind) +
                        (item.PendingContact ? 5 : 0);
                    if (priority > bestPriority)
                    {
                        bestPriority = priority;
                        best = item;
                    }
                }
            }

            // 2. Résolution : un seul contact par frame (tous sous-pas
            // confondus). Les autres candidats sont différés avec leur
            // nature de contact figée.
            bool budgetFree = _contactResolvedFrame != Time.frameCount;
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle || item.Collected)
                    continue;
                bool candidate = !item.Resolved && GM != null &&
                    !player.IsDead && !capturePhase &&
                    (item.PendingContact ||
                     (item.FrameOverlaps && !item.ContactLatched));
                if (!candidate) continue;
                if (item == best && budgetFree)
                {
                    _contactResolvedFrame = Time.frameCount;
                    ContactKind kind = item.PendingContact
                        ? item.PendingContactKind
                        : CollisionLogic.ContactOf(item.FrameBox,
                            player.LaneX);
                    item.PendingContact = false;
                    item.ContactLatched = true;
                    ResolveHit(item, player, item.FrameBox, kind);
                }
                else if (!item.PendingContact)
                {
                    item.PendingContact = true;
                    item.PendingContactKind = CollisionLogic.ContactOf(
                        item.FrameBox, player.LaneX);
                }
            }

            // 3. Push-out géométrique + sortie de volume + PrevBox.
            // Recalculé avec la position APRÈS résolution (une éjection
            // a pu sortir le héros d'un autre volume, ou l'y pousser).
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle || item.Collected)
                    continue;
                ObstacleBox box = item.FrameBox;
                // Le volume porteur exempté (C2) ne repousse jamais :
                // transition rampe -> toit pieds encore sous le toit.
                bool stillOverlaps = !item.Resolved && GM != null &&
                    !player.IsDead && !capturePhase &&
                    !item.FrameOnSupportPath &&
                    CollisionLogic.Overlaps(box, player.LaneX,
                        player.JumpHeight, playerHeight);
                if (stillOverlaps &&
                    CollisionLogic.IsSolid(item.ObstacleKind) &&
                    !item.OnRoof)
                {
                    player.PushOutOfSolid(box.CenterX, box.HalfWidth);
                }
                else if (!item.FrameOverlaps && !item.PendingContact)
                {
                    // Sortie du volume : un nouveau contact (réentrée
                    // contre le flanc d'un train) sera réévalué.
                    item.ContactLatched = false;
                    RegisterPassedIfNeeded(item, player, box);
                }
                item.PrevFrontZ = box.FrontZ;
                item.PrevBackZ = box.BackZ;
                item.HasPrevBox = true;
            }
        }

        /// <summary>Obstacle franchi proprement / frôlement / entrée rampe.</summary>
        private void RegisterPassedIfNeeded(TrackItem item,
            PlayerController player, ObstacleBox box)
        {
            if (GM == null || item.PassedCounted) return;

            if (item.ObstacleKind == ObstacleKind.TrainRamp)
            {
                if (box.PrevFrontZ > 0f && box.FrontZ <= 0f)
                {
                    item.PassedCounted = true;
                    float rampDx = Mathf.Abs(player.LaneX -
                        TrackLayout.LaneX(item.Lane));
                    if (rampDx < 0.98f && player.JumpHeight < 1.2f)
                        GM.RegisterRamp();
                }
                return;
            }

            if (box.BackZ >= -CollisionLogic.PlayerHalfDepth) return;
            item.PassedCounted = true;
            if (item.Resolved) return;

            float dx = Mathf.Abs(player.LaneX - box.CenterX);
            if (dx < 1.7f) GM.RegisterObstaclePassed();
            bool adjacentDodge = item.Action == ObstacleAction.Dodge &&
                Mathf.Abs(player.CurrentLane - item.Lane) == 1 &&
                dx < 2.65f;
            if (adjacentDodge &&
                Mathf.Abs(item.FrontDistance - _lastNearMissDistance) > 2f)
            {
                _lastNearMissDistance = item.FrontDistance;
                GM.RegisterNearMiss();
            }
        }

        private void ResolveHit(TrackItem item, PlayerController player,
            ObstacleBox box, ContactKind contact)
        {
            int safeLane = FindSafeEjectLane(item, player);
            string cause = CrashCause(item);
            HitOutcome outcome = player.RegisterHit(item.ObstacleKind,
                contact, cause, safeLane, box.CenterX, box.HalfWidth);
            bool smashable = CollisionLogic.IsSmashable(item.ObstacleKind);
            switch (outcome)
            {
                case HitOutcome.Smashed:
                    // Seuls les cassables sont détruits ; un solide ne
                    // disparaît jamais et ne se traverse jamais.
                    if (smashable)
                    {
                        item.Resolved = true;
                        item.Object.SetActive(false);
                    }
                    GM.RegisterObstacleSmashed();
                    break;
                case HitOutcome.ShieldAbsorbed:
                case HitOutcome.Stumbled:
                    if (smashable)
                    {
                        item.Resolved = true;
                        item.Object.SetActive(false);
                    }
                    // Solide : il reste en place, le héros a été éjecté
                    // latéralement par PlayerController ; le verrou de
                    // contact se réarme à la sortie du volume.
                    break;
                case HitOutcome.Fatal:
                    item.Resolved = true;
                    // Capture animée par le poursuivant (il appelle GameOver
                    // après l'étreinte, même cause) ; repli immédiat sinon.
                    if (ChaserController.Instance == null) GM.GameOver(cause);
                    break;
                default: // PassedGrace / Ejected : rien à détruire
                    break;
            }
        }

        /// <summary>
        /// Voie d'éjection sûre à côté d'un solide : voie adjacente sans
        /// aucun volume d'obstacle recouvrant le héros à z = 0 (les 3
        /// voies sont vérifiées, pas seulement la voie cible du joueur).
        /// -2 si aucune : la décision devient fatale (pas de traversée).
        /// </summary>
        private int FindSafeEjectLane(TrackItem obstacle,
            PlayerController player)
        {
            float offset = player.LaneX - TrackLayout.LaneX(obstacle.Lane);
            int preferred = offset > 0.2f ? 1 : (offset < -0.2f ? -1
                : (obstacle.Lane <= 0 ? 1 : -1));
            float playerHeight = player.IsSliding
                ? CollisionLogic.SlidingHeight
                : CollisionLogic.StandingHeight;

            for (int attempt = 0; attempt < 2; attempt++)
            {
                int direction = attempt == 0 ? preferred : -preferred;
                // Jamais d'éjection à travers le solide (revue M1) : si
                // le héros est décalé d'un côté (coin/flanc), seul ce
                // côté est permis ; l'autre traverserait le volume.
                if (!CollisionLogic.EjectDirectionAllowed(offset, direction))
                    continue;
                int lane = obstacle.Lane + direction;
                if (lane < -1 || lane > 1) continue;
                float candidateX = TrackLayout.LaneX(lane);
                bool blocked = false;
                for (int i = 0; i < _items.Count && !blocked; i++)
                {
                    TrackItem other = _items[i];
                    if (other == obstacle || other.Kind != ItemKind.Obstacle ||
                        other.Collected || other.Resolved) continue;
                    ObstacleBox otherBox = BoxOf(other);
                    // Solide dont le front arrive dans la voie d'éjection
                    // dans les 0,8 s (revue M1, horizon TEMPOREL : à
                    // 44 m/s cela fait 35 m, pas 6 m fixes ; un train
                    // ARRIVANT se rapproche Ratio fois plus vite, son
                    // horizon est allongé d'autant) : éjecter là serait
                    // un choc de face fatal quasi immédiat sans temps
                    // de réaction, voie refusée aussi.
                    float ratio = other.ObstacleView != null &&
                        other.ObstacleView.Motion ==
                            ObstacleMotion.IncomingTrain
                        ? other.ObstacleView.MotionRatio : 1f;
                    float horizon = CollisionLogic.EjectHorizon(
                        CurrentSpeed, ratio,
                        CollisionLogic.IsSolid(other.ObstacleKind));
                    if (otherBox.FrontZ > horizon || otherBox.BackZ < -0.45f)
                        continue;
                    // Boîte ramenée à z = 0 pour le test de voie (pour un
                    // solide en approche, on simule son arrivée).
                    if (otherBox.FrontZ > 0.45f)
                    {
                        otherBox.FrontZ = 0f;
                        otherBox.BackZ = other.Length;
                    }
                    otherBox.PrevFrontZ = otherBox.FrontZ;
                    otherBox.PrevBackZ = otherBox.BackZ;
                    if (CollisionLogic.Overlaps(otherBox, candidateX,
                            player.JumpHeight, playerHeight))
                        blocked = true;
                }
                if (!blocked) return lane;
            }
            return -2;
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

        // ================= Collectibles =================

        private void UpdateCollectible(TrackItem item, PlayerController player, float dt)
        {
            if (item.Evaluated) return;
            Vector3 pos = item.Transform.position;

            // Aimant (Zia / power-up) : pièces et cadeaux, pas les power-ups.
            if (player.HasMagnet && item.CollectibleType != CollectibleType.PowerUp &&
                pos.z > -1.5f && pos.z < player.MagnetRadius &&
                Mathf.Abs(player.LaneX - pos.x) < 3.6f)
            {
                item.Magnetized = true;
                Vector3 target = new Vector3(player.LaneX,
                    player.JumpHeight + 0.9f, 0f);
                Vector3 next = Vector3.MoveTowards(pos, target, 30f * dt);
                item.Transform.position = next;
                if (Vector3.Distance(next, target) < 0.85f)
                {
                    Collect(item);
                    return;
                }
                pos = next;
            }

            if (item.PrevZ <= 0f || pos.z > 0f) return;
            item.Evaluated = true;

            if (Mathf.Abs(player.LaneX - pos.x) >= 1.05f) return;
            float centerY = player.JumpHeight + (player.IsSliding ? 0.5f : 0.9f);
            if (Mathf.Abs(centerY - item.BaseY) < 0.98f)
                Collect(item);
        }

        private void Collect(TrackItem item)
        {
            item.Evaluated = true;
            item.Collected = true;
            Vector3 pos = item.Transform.position;
            if (item.CollectibleView != null)
                item.CollectibleView.PlayCollect();
            else
                item.Object.SetActive(false);

            PlayerController player = Player;
            if (item.FrostPowerUp != FrostPowerUpType.None)
            {
                PowerUpManager.Ensure(transform).Activate(item.FrostPowerUp);
                if (GM != null) GM.RegisterPowerUpCollected();
                if (player != null)
                {
                    player.NotifyCollect(pos, true);
                    player.AddAbilityCharge(0.05f);
                }
            }
            else if (GM != null)
            {
                GM.CollectItem(item.CollectibleType, item.PowerUp);
                if (player != null)
                    player.NotifyCollect(pos, item.CollectibleType != CollectibleType.Star);
            }
        }

        /// <summary>
        /// Grappin de Kai : récompenses à COURTE distance (24 m), hors power-ups.
        /// (Avant refonte : 65 m, trop généreux pour « courte distance ».)
        /// </summary>
        public int CollectAllVisible()
        {
            int count = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Collectible || item.Evaluated || item.Collected) continue;
                if (item.CollectibleType == CollectibleType.PowerUp) continue;
                float z = item.Transform.position.z;
                if (z < 0.5f || z > 24f) continue;
                Collect(item);
                count++;
            }
            return count;
        }

        /// <summary>
        /// QA/playtest uniquement (Qa31Director) : pose un obstacle réel
        /// (même SpawnObstacle + AABB balayée que la génération) dont le
        /// FRONT est à frontAheadMeters devant le joueur. incoming=true
        /// relie le mouvement train arrivant (ratio planificateur).
        /// N'est appelé par aucun code de gameplay.
        /// </summary>
        public ObstacleView DebugSpawnObstacle(ObstacleKind kind, int lane,
            float frontAheadMeters, float length, bool hasRamp, bool incoming)
        {
            float frontDistance = TrackDistance + frontAheadMeters;
            var planned = new PlannedObstacle
            {
                Distance = frontDistance + length * 0.5f,
                Lane = lane,
                Kind = kind,
                Length = length,
                HasRamp = hasRamp,
                OnRoof = false,
                Variant = 0,
            };
            // Spawn hors course (QA) : jamais de badge tutoriel, ne
            // consomme aucun geste enseigné (-1 = non éligible).
            TrackItem item = SpawnObstacle(planned, -1);
            if (hasRamp && kind == ObstacleKind.ChristmasTrain)
            {
                SpawnObstacle(new PlannedObstacle
                {
                    Distance = frontDistance - 2.6f,
                    Lane = lane,
                    Kind = ObstacleKind.TrainRamp,
                    Length = TrackPlanner.DefaultLength(ObstacleKind.TrainRamp),
                    HasRamp = false,
                    OnRoof = false,
                    Variant = 0,
                }, -1);
            }
            ObstacleView view = item != null ? item.ObstacleView : null;
            if (view != null && incoming)
            {
                var descriptor = new MotionDescriptor
                {
                    Kind = kind,
                    Lane = lane,
                    Length = length,
                    BeatDistance = frontDistance,
                    Motion = ObstacleMotion.IncomingTrain,
                    Speed = 7f,
                    Ratio = 1.4f,
                    Amplitude = 0f,
                    Phase = 0f,
                    SourceLane = lane,
                    Golden = false,
                };
                view.ApplyMotion(descriptor,
                    French ? "⚠ TRAIN !" : "⚠ TRAIN!");
            }
            else if (view != null)
            {
                view.MarkStatic();
            }
            return view;
        }

        /// <summary>
        /// Prépare la reprise « Continuer » au dernier emplacement :
        /// dégage les obstacles sur clearMeters devant le joueur,
        /// invalide les boîtes de collision périmées (pas de capture
        /// fantôme) et retourne la voie de reprise — la voie capturée
        /// si elle est sûre, sinon la voie sûre la plus proche.
        /// À appeler avant PlayerController.RestoreRunSnapshot.
        /// </summary>
        public int PrepareContinueResume(float clearMeters, int preferredLane)
        {
            ClearObstaclesAhead(clearMeters);
            InvalidatePrevBoxes();
            float probe = TrackDistance + 2f;
            return ContinueResume.PickResumeLane(preferredLane,
                !LaneBlockedAt(-1, probe),
                !LaneBlockedAt(0, probe),
                !LaneBlockedAt(1, probe));
        }

        /// <summary>Reprise après crash : dégage les obstacles devant le joueur.</summary>
        public void ClearObstaclesAhead(float meters)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle) continue;
                float frontZ = EffectiveFrontZ(item);
                float backZ = frontZ + item.Length;
                if (backZ > -2f && frontZ < meters)
                {
                    _items.RemoveAt(i);
                    ReturnItem(item);
                }
            }
        }

        // ================= Zones / mécaniques de circuit =================

        private void UpdateZone(TrackItem item, PlayerController player)
        {
            float z = item.Transform.position.z;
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
                            GM.EmitPhrase(CurrentTrack == TrackId.EnchantedForest
                            ? (French ? "Mousse glissante !" : "Slippery moss!")
                            : (French ? "Plaque de glace !" : "Ice patch ahead!"));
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
            bool corrected = player.LastLaneChangeDirection == -item.WindDirection &&
                             item.WarningShown &&
                             player.LastLaneChangeTime >= item.WarningTime;
            if (corrected)
            {
                EmitMechanic("wind_braced");
                GM.RegisterWindBraced();
                return;
            }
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
            float segStartD = TrackDistance + slot.CenterZ - TrackLayout.SegmentLength * 0.5f;
            float segEndD = segStartD + TrackLayout.SegmentLength;

            // Rangées d'obstacles (planificateur validé, route jamais vide).
            while (_planner.NextBeatDistance < segEndD)
            {
                float beatDistance = _planner.NextBeatDistance;
                PlannedBeat beat = _planner.GenerateNext(
                    SpeedAtDistance(beatDistance), _beatBuffer);
                _lastSafeLane = beat.SafeLane;
                if (beatDistance < segStartD) continue;
                SpawnBeat(beat);
            }

            // Pièces / cadeaux entre les rangées.
            while (_nextCoinDistance < segEndD)
            {
                if (_nextCoinDistance >= segStartD)
                    PlaceCoinPattern(_nextCoinDistance);
                _nextCoinDistance += UnityEngine.Random.Range(13f, 20f);
            }

            // Power-ups fréquents mais pas banals.
            while (_nextPowerUpDistance < segEndD)
            {
                if (_nextPowerUpDistance >= segStartD)
                    PlacePowerUp(_nextPowerUpDistance);
                _nextPowerUpDistance += UnityEngine.Random.Range(150f, 235f);
            }

            // Zones de mécanique de circuit.
            while (_nextZoneDistance < segEndD)
            {
                if (_nextZoneDistance < segStartD)
                {
                    _nextZoneDistance += ZoneInterval();
                    continue;
                }
                if (ObstacleNearDistance(_nextZoneDistance, 7f))
                {
                    _nextZoneDistance += 13f;
                    continue;
                }
                PlaceZone(_nextZoneDistance);
                _nextZoneDistance += ZoneInterval();
            }
        }

        private float ZoneInterval()
        {
            switch (CurrentTrack)
            {
                case TrackId.VolcanoKingdom: return UnityEngine.Random.Range(165f, 235f);
                case TrackId.GoldenDesert:
                case TrackId.FantasyMountains: return UnityEngine.Random.Range(170f, 250f);
                case TrackId.NeonCity:
                case TrackId.TropicalIsland:
                case TrackId.Jungle: return UnityEngine.Random.Range(200f, 290f);
                default: return UnityEngine.Random.Range(180f, 260f); // glace, village, forêt
            }
        }

        private bool ObstacleNearDistance(float distance, float margin)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle) continue;
                if (distance > item.FrontDistance - margin &&
                    distance < item.BackDistance + margin) return true;
            }
            return false;
        }

        /// <summary>Voie bloquée au sol à cette distance (train/wagon/bloc) ?</summary>
        private bool LaneBlockedAt(int lane, float distance)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Obstacle || item.Lane != lane || item.OnRoof) continue;
                if (item.Action != ObstacleAction.Dodge) continue;
                if (distance >= item.FrontDistance - 0.6f &&
                    distance <= item.BackDistance + 0.6f) return true;
            }
            return false;
        }

        private float SpeedAtDistance(float courseDistance)
        {
            // Même formule que GameManager (vitesse de progression),
            // source unique DifficultyDirector : la génération est
            // validée à la vitesse d'arrivée réelle du palier.
            TrackDefinition def = GameCatalog.Track(CurrentTrack);
            return DifficultyDirector.SpeedAt(courseDistance,
                def.BaseSpeed, def.MaxSpeed,
                CircuitCatalog.EffectiveDifficultyMultiplier(CurrentTrack));
        }

        private void SpawnBeat(PlannedBeat beat)
        {
            // Rangée spawnée n°0, 1, 2... de la course : seules les
            // 3 premières (tutoriel du planificateur) sont éligibles
            // aux badges d'enseignement (TutorialBadgeLogic).
            int beatSpawnIndex = _beatsSpawnedThisRun++;
            for (int i = 0; i < _beatBuffer.Count; i++)
            {
                PlannedObstacle planned = _beatBuffer[i];
                TrackItem item = SpawnObstacle(planned, beatSpawnIndex);
                // Phrase tutoriel uniquement sur les 3 obstacles
                // d'enseignement (même décision que le badge) : plus
                // de phrase répétée sur les obstacles latéraux.
                if (item != null && item.IsTutorialTeaching)
                    item.TutorialHint = TutorialHintFor(item.Action);

                // Récompenses liées à l'obstacle.
                if (planned.Kind == ObstacleKind.JumpBarrier ||
                    planned.Kind == ObstacleKind.GiftCrates ||
                    planned.Kind == ObstacleKind.FallenPine ||
                    planned.Kind == ObstacleKind.IceBlocks)
                {
                    if (!planned.OnRoof && UnityEngine.Random.value < 0.42f)
                        PlaceCoinArc(planned.Lane, planned.Distance, 0f);
                }
                else if (planned.Kind == ObstacleKind.SlideArch && !planned.OnRoof)
                {
                    if (UnityEngine.Random.value < 0.38f)
                        PlaceCoinLine(planned.Lane, planned.Distance - 3.6f, 4,
                            CollectibleType.Star, 0.55f);
                }
                else if (planned.Kind == ObstacleKind.ChristmasTrain && planned.HasRamp)
                {
                    // Ligne de pièces sur le toit : récompense la rampe.
                    float roofY = TrackPlanner.TrainRoofHeight + 0.85f;
                    int coins = Mathf.Min(9, Mathf.FloorToInt(planned.Length / 2.3f));
                    PlaceCoinLine(planned.Lane,
                        planned.FrontDistance + 2.2f, coins, CollectibleType.Star, roofY);
                }
            }
        }

        // Gestes enseignés au tout début (directive Mustapha) :
        // sauter, glisser bas, glisser gauche/droite.
        private string TutorialHintFor(ObstacleAction action)
        {
            switch (action)
            {
                case ObstacleAction.Jump: return French ? "↑ SAUTE !" : "↑ JUMP!";
                case ObstacleAction.Slide: return French ? "↓ GLISSE !" : "↓ SWIPE DOWN!";
                case ObstacleAction.Dodge: return French ? "←→ GLISSE !" : "←→ SWIPE!";
                default: return null;
            }
        }

        // ================= Placement d'items =================

        /// <summary>Spawn un obstacle. beatSpawnIndex : rangée spawnée
        /// de la course (0, 1, 2...), -1 hors course (debug/QA).
        /// Décide ici, une seule fois, du badge tutoriel : uniquement
        /// les 3 obstacles d'enseignement du tout début, puis plus
        /// aucun texte sur les obstacles de la course.</summary>
        private TrackItem SpawnObstacle(PlannedObstacle planned, int beatSpawnIndex)
        {
            // Longueur bucketisée pour le pooling des trains/wagons.
            float length = planned.Length;
            if (planned.Kind == ObstacleKind.ChristmasTrain)
                length = Mathf.Round(length / 2f) * 2f;
            else if (planned.Kind == ObstacleKind.Wagon)
                length = Mathf.Round(length);
            int variant = planned.Variant % 3;
            int key = ((int)CurrentTrack * 16 + (int)planned.Kind) * 128
                + Mathf.RoundToInt(length) * 4 + variant;

            GameObject obj = PopFromPool(_obstaclePool, key);
            if (obj == null)
                obj = ObstacleFactory.CreateKind(CurrentTrack, planned.Kind,
                    planned.Lane, length, variant, planned.HasRamp);

            // Boule roulante : posée plus loin, son roulement l'amène
            // approximativement à la distance planifiée (équité).
            if (planned.Kind == ObstacleKind.GiantSnowball)
                planned.Distance += 3.6f;
            float baseY = planned.OnRoof ? TrackPlanner.TrainRoofHeight : 0f;
            obj.transform.SetParent(transform, false);
            obj.transform.position = new Vector3(
                TrackLayout.LaneX(planned.Lane), baseY, planned.Distance - TrackDistance);
            obj.transform.rotation = Quaternion.identity;
            obj.SetActive(true);

            // Badge tutoriel : décision unique au spawn
            // (TutorialBadgeLogic). Le geste est marqué enseigné dès
            // la décision, même si l'interrupteur global masque
            // l'affichage : jamais de réapparition plus tard.
            ObstacleAction action = TrackPlanner.ActionOf(planned.Kind);
            bool isTeaching = TutorialBadgeLogic.ShouldShowBadge(
                action, beatSpawnIndex, _tutorialTaughtMask);
            if (isTeaching)
            {
                _tutorialTaughtMask = TutorialBadgeLogic.MarkTaught(
                    _tutorialTaughtMask, action);
                _tutorialBadgesShown++;
            }
            bool badgeVisible = isTeaching && ShowObstacleBadges;

            ObstacleView view = obj.GetComponent<ObstacleView>();
            if (view != null)
            {
                view.Lane = planned.Lane;
                view.Action = action;
                view.Kind = planned.Kind;
                view.Length = length;
                view.HasRamp = planned.HasRamp;
                view.OnRoof = planned.OnRoof;
                // Hors tutoriel : badge masqué ET texte effacé, pour
                // qu'un objet recyclé du pool (ex. ex-badge tutoriel,
                // ex-train arrivant « TRAIN ! ») ne réaffiche jamais
                // de texte sur l'obstacle.
                view.SetBadgeVisible(badgeVisible);
                if (view.BadgeLabel != null)
                    view.BadgeLabel.text = badgeVisible
                        ? BadgeText(planned.Kind)
                        : string.Empty;
            }

            TrackItem item = RentItem();
            item.Kind = ItemKind.Obstacle;
            item.Object = obj;
            item.Transform = obj.transform;
            item.Lane = planned.Lane;
            item.Action = action;
            item.IsTutorialTeaching = isTeaching;
            item.BadgeAllowed = badgeVisible;
            item.ObstacleKind = planned.Kind;
            item.ObstacleView = view;
            item.Length = length;
            item.BaseY = baseY;
            item.TopY = view != null ? view.TopY : 0f;
            item.HasRamp = planned.HasRamp;
            item.OnRoof = planned.OnRoof;
            item.PoolKey = key;
            item.FrontDistance = planned.Distance - length * 0.5f;
            item.BackDistance = planned.Distance + length * 0.5f;
            if (view != null) view.FrontDistance = item.FrontDistance;
            item.PrevZ = obj.transform.position.z;
            item.PrevFrontZ = obj.transform.position.z - length * 0.5f;
            item.PrevBackZ = obj.transform.position.z + length * 0.5f;
            item.HasPrevBox = true;
            PrepareItemCulling(item);
            ApplyItemCulling(item, obj.transform.position.z);
            _items.Add(item);

            // Un long obstacle ne doit pas contenir de pièces au sol.
            if (planned.IsLong) HideGroundCollectiblesInside(item);
            return item;
        }

        private void HideGroundCollectiblesInside(TrackItem obstacle)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                if (item.Kind != ItemKind.Collectible || item.Collected) continue;
                if (item.Lane != obstacle.Lane || item.BaseY > 1.6f) continue;
                float d = (item.FrontDistance + item.BackDistance) * 0.5f;
                if (d >= obstacle.FrontDistance && d <= obstacle.BackDistance)
                {
                    _items.RemoveAt(i);
                    ReturnItem(item);
                }
            }
        }

        // Libellés des 3 badges tutoriel uniquement (gestes :
        // sauter / glisser bas / glisser gauche-droite). Aucun autre
        // obstacle de la course n'affiche de texte, trains inclus :
        // l'ancien « RAMPE / ESQUIVE » des trains a disparu avec la
        // restriction au début de course.
        private string BadgeText(ObstacleKind kind)
        {
            switch (TrackPlanner.ActionOf(kind))
            {
                case ObstacleAction.Jump: return French ? "↑ SAUTE" : "↑ JUMP";
                case ObstacleAction.Slide: return French ? "↓ GLISSE" : "↓ SWIPE";
                case ObstacleAction.Dodge: return French ? "←→ GLISSE" : "←→ SWIPE";
                default: return string.Empty;
            }
        }

        // ---------- Pièces / cadeaux ----------

        private void PlaceCoinPattern(float distance)
        {
            float roll = UnityEngine.Random.value;
            int lane = UnityEngine.Random.value < 0.55f
                ? _lastSafeLane : UnityEngine.Random.Range(-1, 2);
            if (LaneBlockedAt(lane, distance))
            {
                lane = FreeLaneAt(distance);
                if (lane < -1) return;
            }
            CollectibleType type = UnityEngine.Random.value < 0.78f
                ? CollectibleType.Star : CollectibleType.Gift;

            if (roll < 0.45f)
            {
                // Ligne droite (référence : pièces étoile dorées en file).
                PlaceCoinLine(lane, distance, UnityEngine.Random.Range(5, 9), type, 0.85f);
            }
            else if (roll < 0.68f)
            {
                // Zigzag entre voies : oblige à bouger.
                int count = 7;
                int dir = lane >= 1 ? -1 : 1;
                for (int i = 0; i < count; i++)
                {
                    int zigLane = Mathf.Clamp(lane + ((i / 2) % 2 == 0 ? 0 : dir), -1, 1);
                    if (!LaneBlockedAt(zigLane, distance + i * 1.9f))
                        SpawnCollectible(zigLane, type, FrostPowerUpType.None,
                            distance + i * 1.9f, 0.85f);
                }
            }
            else if (roll < 0.86f)
            {
                // Diagonale complète -1 -> +1 (ou inverse).
                int dir = UnityEngine.Random.value < 0.5f ? 1 : -1;
                for (int i = 0; i < 6; i++)
                {
                    int diagLane = Mathf.Clamp(-dir + Mathf.RoundToInt(i / 5f * 2f) * dir, -1, 1);
                    if (!LaneBlockedAt(diagLane, distance + i * 2.1f))
                        SpawnCollectible(diagLane, type, FrostPowerUpType.None,
                            distance + i * 2.1f, 0.85f);
                }
            }
            else
            {
                // Arc en l'air : récompense un saut libre.
                PlaceCoinArc(lane, distance + 4f, 0f);
            }

            // Cadeau doré rare en fin de motif.
            float goldenChance = CurrentTrack == TrackId.Jungle ? 0.10f
                : CurrentTrack == TrackId.EnchantedForest
                    || CurrentTrack == TrackId.TropicalIsland ? 0.07f
                : CurrentTrack == TrackId.VolcanoKingdom
                    || CurrentTrack == TrackId.FantasyMountains ? 0.06f
                : 0.03f;
            if (UnityEngine.Random.value < goldenChance &&
                !LaneBlockedAt(lane, distance + 12f))
            {
                SpawnCollectible(lane, CollectibleType.GoldenGift,
                    FrostPowerUpType.None, distance + 12f, 0.95f);
            }
        }

        private int FreeLaneAt(float distance)
        {
            for (int lane = -1; lane <= 1; lane++)
                if (!LaneBlockedAt(lane, distance)) return lane;
            return -2;
        }

        private void PlaceCoinLine(int lane, float startDistance, int count,
            CollectibleType type, float y)
        {
            for (int i = 0; i < count; i++)
                SpawnCollectible(lane, type, FrostPowerUpType.None,
                    startDistance + i * 1.9f, y);
        }

        private void PlaceCoinArc(int lane, float centerDistance, float baseY)
        {
            SpawnCollectible(lane, CollectibleType.Star, FrostPowerUpType.None,
                centerDistance - 2.4f, baseY + 1.45f);
            SpawnCollectible(lane, CollectibleType.Star, FrostPowerUpType.None,
                centerDistance - 1.2f, baseY + 1.95f);
            SpawnCollectible(lane, CollectibleType.Star, FrostPowerUpType.None,
                centerDistance, baseY + 2.10f);
            SpawnCollectible(lane, CollectibleType.Star, FrostPowerUpType.None,
                centerDistance + 1.2f, baseY + 1.95f);
            SpawnCollectible(lane, CollectibleType.Star, FrostPowerUpType.None,
                centerDistance + 2.4f, baseY + 1.45f);
        }

        // ---------- Power-ups ----------

        private void PlacePowerUp(float distance)
        {
            int lane = UnityEngine.Random.value < 0.6f
                ? _lastSafeLane : UnityEngine.Random.Range(-1, 2);
            if (LaneBlockedAt(lane, distance))
            {
                lane = FreeLaneAt(distance);
                if (lane < -1) return;
            }
            // Tirage pondéré du catalogue V4 (SpawnWeight) + cadeau
            // mystère : tout véhicule/pouvoir est obtenable gratuitement
            // en course, effet complet au niveau 0.
            FrostPowerUpType type = RollPowerUpType();
            SpawnCollectible(lane, CollectibleType.PowerUp, type, distance, 1.05f);
        }

        private const int MysterySpawnWeight = 7;

        private FrostPowerUpType RollPowerUpType()
        {
            int total = MysterySpawnWeight;
            PowerCatalogEntry[] entries = PowerCatalog.All;
            for (int i = 0; i < entries.Length; i++)
                total += entries[i].SpawnWeight;
            int roll = UnityEngine.Random.Range(0, total);
            if (roll < MysterySpawnWeight)
                return FrostPowerUpType.MysteryGift;
            roll -= MysterySpawnWeight;
            for (int i = 0; i < entries.Length; i++)
            {
                if (roll < entries[i].SpawnWeight)
                    return (FrostPowerUpType)entries[i].FrostType;
                roll -= entries[i].SpawnWeight;
            }
            return FrostPowerUpType.Magnet;
        }

        /// <summary>Pièces en hauteur pendant le vol mini-avion : lignes et
        /// arcs atteignables, générés assez loin pour être lus, assez tôt
        /// pour être collectés avant l'atterrissage.</summary>
        private void SpawnFlightCoinsIfNeeded()
        {
            PlayerController player = Player;
            if (player == null || !player.IsJetFlying) return;
            if (player.JetpackRemaining < 3.1f) return;
            if (_nextFlightCoinDistance < TrackDistance + 34f)
                _nextFlightCoinDistance = TrackDistance + 42f;
            if (_nextFlightCoinDistance > TrackDistance + 58f) return;

            int lane = UnityEngine.Random.Range(-1, 2);
            float start = _nextFlightCoinDistance;
            bool arc = UnityEngine.Random.value < 0.45f;
            for (int i = 0; i < 6; i++)
            {
                float y = arc
                    ? 4.95f + Mathf.Sin(i / 5f * Mathf.PI) * 0.55f
                    : 5.25f;
                int coinLane = arc && i >= 3
                    ? Mathf.Clamp(lane + (lane >= 1 ? -1 : 1), -1, 1)
                    : lane;
                SpawnCollectible(coinLane, CollectibleType.Star,
                    FrostPowerUpType.None, start + i * 2.15f, y);
            }
            _nextFlightCoinDistance = start + 17f;
        }

        private void SpawnCollectible(int lane, CollectibleType type,
            FrostPowerUpType frostPowerUp, float distance, float y)
        {
            int key = frostPowerUp != FrostPowerUpType.None
                ? 64 + (int)frostPowerUp
                : (int)type;
            GameObject obj = PopFromPool(_collectiblePool, key);
            if (obj == null)
            {
                obj = frostPowerUp != FrostPowerUpType.None
                    ? CollectibleFactory.CreateFrostPowerUp(frostPowerUp)
                    : CollectibleFactory.CreateCollectible(type);
            }

            obj.transform.SetParent(transform, false);
            obj.transform.position = new Vector3(
                TrackLayout.LaneX(lane), y, distance - TrackDistance);
            obj.transform.rotation = Quaternion.identity;
            obj.SetActive(true);

            CollectibleView view = obj.GetComponent<CollectibleView>();
            if (view != null)
            {
                view.Type = type;
                view.FrostPowerUp = frostPowerUp;
                view.PowerUp = PowerUpManager.ToLegacy(frostPowerUp);
                // Types V4 : CollectibleFactory ne les connaît pas encore
                // (visuel pièce étoile trompeur). On remplace le groupe
                // visuel par le modèle dédié, une fois par objet poolé.
                if (VehicleVisuals.HasPickupVisual(frostPowerUp) &&
                    obj.transform.Find("V4PickupVisual") == null)
                {
                    Transform factoryVisual = obj.transform.Find("Visual");
                    if (factoryVisual != null)
                        factoryVisual.gameObject.SetActive(false);
                    view.Visual = VehicleVisuals.BuildPickupVisual(
                        obj.transform, frostPowerUp);
                }
            }

            TrackItem item = RentItem();
            item.Kind = ItemKind.Collectible;
            item.Object = obj;
            item.Transform = obj.transform;
            item.Lane = lane;
            item.CollectibleType = type;
            item.FrostPowerUp = frostPowerUp;
            item.PowerUp = PowerUpManager.ToLegacy(frostPowerUp);
            item.CollectibleView = view;
            item.PoolKey = key;
            item.BaseY = y;
            item.FrontDistance = distance;
            item.BackDistance = distance;
            item.PrevZ = obj.transform.position.z;
            PrepareItemCulling(item);
            ApplyItemCulling(item, obj.transform.position.z);
            _items.Add(item);
        }

        // ---------- Zones ----------

        private void PlaceZone(float distance)
        {
            ZoneKind kind;
            int windDirection = 0;
            switch (CurrentTrack)
            {
                // Boost : néons, élan de plage, ponts de lave, trésors jungle.
                case TrackId.NeonCity:
                case TrackId.TropicalIsland:
                case TrackId.VolcanoKingdom:
                case TrackId.Jungle:
                case TrackId.Paris:
                case TrackId.NewYork:
                    kind = ZoneKind.Boost; break;
                // Vent : rafales du désert et des sommets.
                case TrackId.GoldenDesert:
                case TrackId.FantasyMountains:
                    kind = ZoneKind.Wind;
                    windDirection = UnityEngine.Random.value < 0.5f ? -1 : 1;
                    break;
                // Glissant : glace, rue gelée du village, mousse enchantée.
                default: kind = ZoneKind.Ice; break;
            }

            int key = ((int)CurrentTrack * 4 + (int)kind) * 4 + (windDirection + 1);
            GameObject obj = PopFromPool(_zonePool, key);
            if (obj == null) obj = BuildZoneMarker(kind, windDirection, CurrentTrack);

            obj.transform.SetParent(transform, false);
            obj.transform.position = new Vector3(0f, 0f, distance - TrackDistance);
            obj.transform.rotation = Quaternion.identity;
            obj.SetActive(true);
            RefreshZoneLabel(obj, kind);

            TrackItem item = RentItem();
            item.Kind = ItemKind.Zone;
            item.Object = obj;
            item.Transform = obj.transform;
            item.Zone = kind;
            item.WindDirection = windDirection;
            item.PoolKey = key;
            item.FrontDistance = distance;
            item.BackDistance = distance;
            item.PrevZ = obj.transform.position.z;
            PrepareItemCulling(item);
            ApplyItemCulling(item, obj.transform.position.z);
            _items.Add(item);
        }

        // ================= Marqueurs de zones (procéduraux, URP) =================

        private GameObject BuildZoneMarker(ZoneKind kind, int windDirection, TrackId track)
        {
            GameObject marker = new GameObject("Zone_" + track + "_" + kind);
            switch (kind)
            {
                case ZoneKind.Ice: BuildIceMarker(marker, track); break;
                case ZoneKind.Boost: BuildBoostMarker(marker, track); break;
                case ZoneKind.Wind: BuildWindMarker(marker, windDirection); break;
            }
            return marker;
        }

        private void BuildIceMarker(GameObject marker, TrackId track)
        {
            // Plaque glissante : glace cyan, mousse verte en forêt enchantée.
            Color ice = track == TrackId.EnchantedForest
                ? DesignSystem.Hex(0x5FE8A8) : DesignSystem.Hex(0x9FE8FF);
            AddBox(marker, new Vector3(0f, 0.04f, 4f), new Vector3(7.4f, 0.07f, 9f),
                UrpMaterial(ice, 0.55f, ice, 0.5f));
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * TrackLayout.LaneWidth;
                AddBox(marker, new Vector3(x - 0.32f, 0.10f, 0.4f), new Vector3(0.85f, 0.06f, 0.28f),
                    UrpMaterial(DesignSystem.CoralRed, 1f, DesignSystem.CoralRed, 0.4f), 35f);
                AddBox(marker, new Vector3(x + 0.32f, 0.10f, 0.4f), new Vector3(0.85f, 0.06f, 0.28f),
                    UrpMaterial(DesignSystem.CoralRed, 1f, DesignSystem.CoralRed, 0.4f), -35f);
            }
            AddSign(marker, new Vector3(4.1f, 0f, 0f),
                track == TrackId.EnchantedForest
                    ? DesignSystem.Hex(0x37D995) : DesignSystem.ElectricCyan,
                DesignSystem.MidnightNavy);
        }

        private void BuildBoostMarker(GameObject marker, TrackId track)
        {
            Color neon = CircuitCatalog.Get(track).AccentColor;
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
            AddSign(marker, new Vector3(4.1f, 0f, 0f), neon, DesignSystem.MidnightNavy);
        }

        private void BuildWindMarker(GameObject marker, int direction)
        {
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
            if (kind == ZoneKind.Ice)
                label.text = CurrentTrack == TrackId.EnchantedForest
                    ? (French ? "MOUSSE !" : "MOSS!")
                    : (French ? "GLACE !" : "ICE!");
            else if (kind == ZoneKind.Wind) label.text = French ? "VENT !" : "WIND!";
            else label.text = CurrentTrack == TrackId.VolcanoKingdom
                ? (French ? "LAVE !" : "LAVA!")
                : "BOOST !";
        }

        private static Font _badgeFont;
        private static bool _badgeFontLoaded;

        private static void ApplySignFont(TextMesh label)
        {
            if (!_badgeFontLoaded)
            {
                _badgeFontLoaded = true;
                _badgeFont = Resources.Load<Font>("Fonts/Baloo2-ExtraBold")
                    ?? Resources.Load<Font>("Fonts/Baloo2"); // 3.0.0 ExtraBold
            }
            if (_badgeFont != null)
            {
                label.font = _badgeFont;
                Renderer renderer = label.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = _badgeFont.material;
            }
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

        private static readonly Dictionary<string, Material> UrpMaterialCache =
            new Dictionary<string, Material>();

        /// <summary>Matériau URP/Lit partagé (transparent si alpha &lt; 1,
        /// émissif optionnel). Caché par paramètres quantifiés : les
        /// marqueurs de zone poolés ne créent plus un matériau par pièce.</summary>
        internal static Material UrpMaterial(Color color, float alpha, Color emission,
            float emissionIntensity)
        {
            string key = Mathf.RoundToInt(color.r * 255f) + "," +
                         Mathf.RoundToInt(color.g * 255f) + "," +
                         Mathf.RoundToInt(color.b * 255f) + "," +
                         Mathf.RoundToInt(alpha * 100f) + "|" +
                         Mathf.RoundToInt(emission.r * 255f) + "," +
                         Mathf.RoundToInt(emission.g * 255f) + "," +
                         Mathf.RoundToInt(emission.b * 255f) + "|" +
                         Mathf.RoundToInt(emissionIntensity * 20f);
            Material cached;
            if (UrpMaterialCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            Color baseColor = new Color(color.r, color.g, color.b, alpha);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
            material.color = baseColor;

            if (alpha < 1f && material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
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
            material.name = "PND_TrackMarker_" + key;
            material.hideFlags = HideFlags.DontSave;
            UrpMaterialCache[key] = material;
            return material;
        }

        // ================= Pools =================

        private static GameObject PopFromPool(Dictionary<int, Stack<GameObject>> pool, int key)
        {
            Stack<GameObject> stack;
            if (pool.TryGetValue(key, out stack) && stack.Count > 0)
                return stack.Pop();
            return null;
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

        private static readonly Dictionary<int, Renderer[]> ItemRendererCache =
            new Dictionary<int, Renderer[]>();

        private static void PrepareItemCulling(TrackItem item)
        {
            int id = item.Object.GetInstanceID();
            Renderer[] renderers;
            if (!ItemRendererCache.TryGetValue(id, out renderers))
            {
                renderers = item.Object.GetComponentsInChildren<Renderer>(true);
                ItemRendererCache[id] = renderers;
            }
            item.Renderers = renderers;
            item.RenderersVisible = true;
            item.BadgeVisible = true;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].enabled = true;
            // Sous-ensemble badge (panneau SAUTE/GLISSE) : masqué au loin,
            // illisible au-delà de ~58 m de toute façon.
            item.BadgeRenderers = null;
            if (item.Kind == ItemKind.Obstacle && item.ObstacleView != null &&
                item.ObstacleView.Badge != null)
            {
                item.BadgeRenderers =
                    item.ObstacleView.Badge.GetComponentsInChildren<Renderer>(true);
            }
        }

        /// <summary>Masque les items encore dans le brouillard opaque
        /// (spawn à l'horizon ~110-120 m) : ils ne coûtent aucun draw
        /// call tant qu'ils sont invisibles. Seuil = fog + marge,
        /// plafonné par la qualité adaptative.</summary>
        private static void ApplyItemCulling(TrackItem item, float z)
        {
            if (item.Renderers == null || item.Collected) return;
            float frontZ = z - (item.Kind == ItemKind.Obstacle
                ? item.Length * 0.5f : 0f);
            float fogEnd = RenderSettings.fog
                ? RenderSettings.fogEndDistance : 120f;
            float limit = Mathf.Min(fogEnd, AdaptiveQuality.CullDistance);
            bool visible = frontZ < limit;
            if (visible != item.RenderersVisible)
            {
                item.RenderersVisible = visible;
                for (int i = 0; i < item.Renderers.Length; i++)
                    if (item.Renderers[i] != null)
                        item.Renderers[i].enabled = visible;
                item.BadgeVisible = visible;
                // Hors tutoriel, le badge ne doit jamais se rallumer
                // au niveau renderer non plus (son GameObject est
                // déjà inactif : double garde anti-réapparition).
                if (visible && !item.BadgeAllowed && item.BadgeRenderers != null)
                    for (int i = 0; i < item.BadgeRenderers.Length; i++)
                        if (item.BadgeRenderers[i] != null)
                            item.BadgeRenderers[i].enabled = false;
            }
            if (visible && item.BadgeRenderers != null)
            {
                bool badgeVisible = item.BadgeAllowed && frontZ < 58f;
                if (badgeVisible != item.BadgeVisible)
                {
                    item.BadgeVisible = badgeVisible;
                    for (int i = 0; i < item.BadgeRenderers.Length; i++)
                        if (item.BadgeRenderers[i] != null)
                            item.BadgeRenderers[i].enabled = badgeVisible;
                }
            }
        }

        private TrackItem RentItem()
        {
            TrackItem item = _itemPool.Count > 0 ? _itemPool.Pop() : new TrackItem();
            item.Evaluated = false;
            item.Collected = false;
            item.ContactLatched = false;
            item.PendingContact = false;
            item.FrameOverlaps = false;
            item.FrameOnSupportPath = false;
            item.Resolved = false;
            item.PassedCounted = false;
            item.HasPrevBox = false;
            item.PrevFrontZ = 0f;
            item.PrevBackZ = 0f;
            item.TutorialHint = null;
            item.HintShown = false;
            item.IsTutorialTeaching = false;
            item.BadgeAllowed = false;
            item.Magnetized = false;
            item.WarningShown = false;
            item.ObstacleView = null;
            item.CollectibleView = null;
            item.FrostPowerUp = FrostPowerUpType.None;
            item.OnRoof = false;
            item.HasRamp = false;
            item.TopY = 0f;
            item.BaseY = 0f;
            item.Length = 1f;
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
