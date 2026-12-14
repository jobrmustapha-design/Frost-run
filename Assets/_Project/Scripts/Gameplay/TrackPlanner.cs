using System;
using System.Collections.Generic;

namespace PereNoelDash
{
    /// <summary>
    /// Types d'obstacles FROST RUN. Défini ici (fichier PUR, sans UnityEngine)
    /// pour que la génération soit testable hors éditeur (tools/logic-tests).
    /// ObstacleFactory sait construire chaque Kind ; ObstacleView le porte.
    /// </summary>
    public enum ObstacleKind
    {
        None = 0,
        // SAUTE (bas, franchissable en sautant)
        JumpBarrier = 1,    // barrière rayée givrée
        GiftCrates = 2,     // caisses de cadeaux basses
        FallenPine = 3,     // sapin tombé en travers
        IceBlocks = 4,      // blocs de glace
        // GLISSE (suspendu, franchissable en glissant dessous)
        SlideArch = 5,      // branche / arche de guirlandes suspendue
        // ESQUIVE (plein, changer de voie)
        Snowman = 6,        // bonhomme de neige
        GiantSnowball = 7,  // boule de neige géante (roule vers le joueur)
        IceWall = 8,        // mur de glace plein
        Wagon = 9,          // wagon de Noël seul (long)
        ChristmasTrain = 10,// train de Noël long (loco + wagons, toit courable si rampe)
        // Spécial
        TrainRamp = 11      // rampe d'accès au toit d'un train (jamais de crash)
    }

    /// <summary>Exigence d'une voie à une rangée donnée.</summary>
    public enum LaneRequirement
    {
        Free = 0,    // rien (ou rampe)
        Jump = 1,    // sauter
        Slide = 2,   // glisser
        Blocked = 3  // infranchissable au sol (esquive / train / wagon)
    }

    /// <summary>Un obstacle planifié, en coordonnée de distance absolue (m).</summary>
    public struct PlannedObstacle
    {
        public float Distance;   // centre de l'obstacle (distance absolue de course)
        public int Lane;         // -1 / 0 / +1
        public ObstacleKind Kind;
        public float Length;     // emprise en Z (train/wagon : long)
        public bool HasRamp;     // train avec rampe d'accès au toit
        public bool OnRoof;      // obstacle posé sur le toit d'un train à rampe
        public int Variant;      // variante visuelle 0..2

        public float FrontDistance { get { return Distance - Length * 0.5f; } }
        public float BackDistance { get { return Distance + Length * 0.5f; } }
        public bool IsLong { get { return Kind == ObstacleKind.Wagon || Kind == ObstacleKind.ChristmasTrain; } }
    }

    /// <summary>Résultat d'une rangée générée (sans allocation : struct).</summary>
    public struct PlannedBeat
    {
        public float Distance;      // distance absolue de la rangée
        public float SpacingAfter;  // distance jusqu'à la rangée suivante
        public int SafeLane;        // voie conseillée (pièces / power-up) -1/0/+1
        public int ObstacleCount;   // obstacles émis dans la liste fournie
        public bool HasLongObstacle;
        public bool HasIncomingTrain; // train qui ARRIVE face au joueur
        public bool IsSequenceBeat;   // rangée d'une séquence sauts/glissades
        public int TierIndex;         // palier de difficulté (DifficultyDirector)
    }

    /// <summary>
    /// Mouvement d'un obstacle planifié (passe premium « gameplay addictif »).
    /// INVARIANT DE JUSTICE : un mouvement ne change JAMAIS l'exigence de la
    /// voie, ni la voie de collision, ni la distance d'arrivée validée.
    ///  - IncomingTrain : le front arrive exactement à la distance de la
    ///    rangée validée, mais le train est affiché plus loin et se rapproche
    ///    plus vite que le défilement (ratio (vitesse+vitesseTrain)/vitesse,
    ///    piloté en distance de course par ObstacleView : déterministe même
    ///    si la vitesse de défilement change). Klaxon + gyrophare dès que le
    ///    front est à 72 m visuels, soit >= ~1,9 s d'avertissement.
    ///  - LateralSlide : le bonhomme part de la voie voisine LIBRE à cette
    ///    rangée et glisse dans sa voie de collision, arrivée terminée dès
    ///    z = 22 m (badge déjà sur la voie de destination).
    ///  - Oscillate / BobbingArch / RollingWeave : balancement DANS la voie
    ///    (amplitude &lt;= 0,42 m), l'action requise reste identique.
    /// </summary>
    public enum ObstacleMotion
    {
        None = 0,
        IncomingTrain = 1,
        LateralSlide = 2,
        Oscillate = 3,
        BobbingArch = 4,
        RollingWeave = 5
    }

    /// <summary>
    /// Descripteur de mouvement émis par le planificateur, consommé par le
    /// directeur d'événements (PowerUpManager) qui le relie à l'ObstacleView
    /// spawnée par TrackManager (même Kind/voie/longueur). File bornée.
    /// </summary>
    public struct MotionDescriptor
    {
        public ObstacleKind Kind;
        public int Lane;            // voie de collision (destination)
        public float Length;
        public float BeatDistance;  // distance d'arrivée du front (train)
        public ObstacleMotion Motion;
        public float Speed;         // vitesse propre du train (m/s)
        public float Ratio;         // rapprochement visuel / défilement
        public float Amplitude;     // balancement latéral/vertical (m)
        public float Phase;
        public int SourceLane;      // LateralSlide : voie de départ (libre)
        public bool Golden;         // train doré spécial
    }

    /// <summary>Bonus rares / séquences de vitesse émis par le planificateur.</summary>
    public enum PlannedBonusKind
    {
        None = 0,
        GoldenGiftRare = 1,     // cadeau doré rare, grosse récompense
        ShootingStar = 2,       // étoile filante à intercepter sur sa voie
        BoostRingSequence = 3,  // 4 anneaux boost enchaînés
        CoinArcGuide = 4,       // arc de pièces guidant un saut de séquence
        CoinLineLow = 5         // ligne basse guidant une glissade de séquence
    }

    /// <summary>
    /// Bonus planifié en distance absolue, toujours sur une voie atteignable
    /// et hors de l'emprise d'un train/wagon. Consommé par PowerUpManager.
    /// </summary>
    public struct BonusDescriptor
    {
        public PlannedBonusKind Kind;
        public float Distance;  // distance d'arrivée / de collecte
        public int Lane;
    }

    /// <summary>
    /// Générateur de piste DENSE et VALIDÉ (refonte FROST RUN).
    ///
    /// Principe : des « beats » (rangées) rapprochés — jamais de route vide —
    /// tirés de patrons variés (doubles mixtes, triples uniformes, passages
    /// dangereux, trains longs occupant une voie sur plusieurs rangées,
    /// boules roulantes, slaloms). Chaque candidat est validé par propagation
    /// des voies/postures atteignables depuis la rangée précédente, avec le
    /// temps réellement disponible à la vitesse d'arrivée : changements de
    /// voie (1 voie / 0,28 s, 2 voies / 0,55 s) et enchaînements verticaux
    /// (saut-&gt;glissade &gt;= 0,50 s, glissade-&gt;saut &gt;= 0,35 s,
    /// saut-&gt;saut &gt;= 0,60 s). Si un candidat est injuste, on retire /
    /// dégrade ses obstacles jusqu'à ce qu'il passe ; le repli ultime (rangée
    /// sans nouvel obstacle, seuls les trains déjà posés bloquent au plus
    /// 2 voies) est toujours franchissable. Il existe donc TOUJOURS un chemin.
    ///
    /// Le toit d'un train à rampe est un chemin BONUS : le validateur ne le
    /// compte jamais comme voie de secours, le sol reste toujours jouable.
    ///
    /// Difficulté progressive PAR PALIERS documentés
    /// (DifficultyDirector, V4) : espacement temporel 0,95 s -&gt; 0,60 s
    /// (plancher), densité 1-2 -&gt; 2-3 voies, wagons dès 110 m, trains
    /// dès 170 m, boules roulantes dès 320 m, triples, mobiles et
    /// passages dangereux de plus en plus fréquents, paramètres constants
    /// après 10 000 m. Validation à vitesse majorée x1,25 : le boost de
    /// zone ne peut pas rendre une rangée impossible.
    ///
    /// Fichier pur (System uniquement) : testé par simulation sur de très
    /// grandes distances dans tools/logic-tests.
    /// </summary>
    public class TrackPlanner
    {
        public const float FirstBeatDistance = 30f;
        public const float TrainRoofHeight = 2.55f;

        private Random _rng;
        private float _nextBeatDistance;
        private int _beatIndex;

        // État de validation : postures atteignables à la rangée précédente.
        // Index lane+1 ; valeur = LaneRequirement atteignable, -1 = inatteignable.
        private readonly int[] _prevReachable = new int[3];
        private float _prevBeatDistance;

        // Occupation longue (trains/wagons) : distance de fin par voie.
        private readonly float[] _blockedUntil = new float[3];
        private readonly bool[] _roofRampActive = new bool[3];
        private readonly float[] _roofUntil = new float[3];
        private float _lastRoofObstacleDistance = -100f;

        private int _lastSafeLane;
        private ObstacleKind _lastKind;
        private int _sameKindStreak;

        // ---- Passe premium : mouvements, séquences, bonus, événements ----
        private readonly List<MotionDescriptor> _pendingMotions = new List<MotionDescriptor>(24);
        private readonly List<BonusDescriptor> _pendingBonuses = new List<BonusDescriptor>(12);
        private float _nextIncomingAllowedAt;
        private float _nextGoldenGiftAt;
        private float _nextShootingStarAt;
        private float _nextBoostRingsAt;
        private float _narrowCooldownUntil;
        private float _sequenceCooldownUntil;
        private int _sequenceRemaining;   // rangées de séquence restantes (à venir)
        private bool _sequenceIsJump;
        private bool _beatWasSequence;
        private bool _beatSequenceIsJump;
        private bool _beatHadIncoming;
        private bool _pendingGoldenTrain;

        // Compteurs de simulation (tests logiques / debug, lecture seule).
        public int IncomingTrainCount { get; private set; }
        public int GoldenTrainCount { get; private set; }
        public int LateralSlideCount { get; private set; }
        public int MobileObstacleCount { get; private set; }
        public int SequenceCount { get; private set; }
        public int NarrowPassageCount { get; private set; }
        public int BonusCount { get; private set; }
        /// <summary>Rangées retombées sur le repli garanti (aucun nouvel
        /// obstacle) : doit rester rarissime (tests V4).</summary>
        public int FallbackBeatCount { get; private set; }
        /// <summary>Obstacles retirés par le validateur pour rendre une
        /// rangée franchissable à vitesse majorée (tests V4).</summary>
        public int DowngradeCount { get; private set; }
        /// <summary>Rangées re-remplies après dégradation totale
        /// (route jamais vide) ; validées à vitesse de progression.</summary>
        public int RefillBeatCount { get; private set; }

        /// <summary>Mouvements en attente de liaison à une ObstacleView.</summary>
        public List<MotionDescriptor> PendingMotions { get { return _pendingMotions; } }
        /// <summary>Bonus en attente de spawn par le directeur d'événements.</summary>
        public List<BonusDescriptor> PendingBonuses { get { return _pendingBonuses; } }

        /// <summary>
        /// Événement « train spécial doré » : le prochain train éligible
        /// devient un train doré qui arrive face au joueur (validé comme les
        /// autres). Appelé par le directeur d'événements (PowerUpManager).
        /// </summary>
        public void RequestGoldenTrain() { _pendingGoldenTrain = true; }
        /// <summary>Annule une demande non honorée (fin d'événement).</summary>
        public void CancelGoldenTrainRequest() { _pendingGoldenTrain = false; }
        public bool GoldenTrainPending { get { return _pendingGoldenTrain; } }

        public TrackPlanner(int seed) { Reset(seed); }

        public float NextBeatDistance { get { return _nextBeatDistance; } }
        public int BeatIndex { get { return _beatIndex; } }

        public void Reset(int seed)
        {
            _rng = new Random(seed);
            _nextBeatDistance = FirstBeatDistance;
            _beatIndex = 0;
            _prevBeatDistance = 0f;
            _prevReachable[0] = _prevReachable[1] = _prevReachable[2] = (int)LaneRequirement.Free;
            for (int i = 0; i < 3; i++)
            {
                _blockedUntil[i] = 0f;
                _roofUntil[i] = 0f;
                _roofRampActive[i] = false;
            }
            _lastRoofObstacleDistance = -100f;
            _lastSafeLane = 0;
            _lastKind = ObstacleKind.None;
            _sameKindStreak = 0;
            _pendingMotions.Clear();
            _pendingBonuses.Clear();
            _nextIncomingAllowedAt = 450f;
            _nextGoldenGiftAt = 700f + (float)_rng.NextDouble() * 350f;
            _nextShootingStarAt = 1150f + (float)_rng.NextDouble() * 500f;
            _nextBoostRingsAt = 540f + (float)_rng.NextDouble() * 260f;
            _narrowCooldownUntil = 0f;
            _sequenceCooldownUntil = 380f;
            _sequenceRemaining = 0;
            _sequenceIsJump = true;
            _beatWasSequence = false;
            _beatHadIncoming = false;
            _pendingGoldenTrain = false;
            IncomingTrainCount = 0;
            GoldenTrainCount = 0;
            LateralSlideCount = 0;
            MobileObstacleCount = 0;
            SequenceCount = 0;
            NarrowPassageCount = 0;
            BonusCount = 0;
            FallbackBeatCount = 0;
            DowngradeCount = 0;
            RefillBeatCount = 0;
        }

        /// <summary>Difficulté 0..1 selon la distance (HUD/debug).
        /// La génération V4 est pilotée par les paliers documentés de
        /// <see cref="DifficultyDirector"/> ; ceci reste l'indicateur
        /// normalisé historique.</summary>
        public static float DifficultyAt(float distance)
        {
            return DifficultyDirector.Difficulty01(distance);
        }

        /// <summary>Temps cible entre deux rangées à cette distance
        /// (palier courant, plancher de justice 0,60 s).</summary>
        public static float BeatIntervalSeconds(float distance)
        {
            return DifficultyDirector.BeatIntervalSeconds(distance);
        }

        public static LaneRequirement RequirementOf(ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.JumpBarrier:
                case ObstacleKind.GiftCrates:
                case ObstacleKind.FallenPine:
                case ObstacleKind.IceBlocks:
                    return LaneRequirement.Jump;
                case ObstacleKind.SlideArch:
                    return LaneRequirement.Slide;
                case ObstacleKind.Snowman:
                case ObstacleKind.GiantSnowball:
                case ObstacleKind.IceWall:
                case ObstacleKind.Wagon:
                case ObstacleKind.ChristmasTrain:
                    return LaneRequirement.Blocked;
                default:
                    return LaneRequirement.Free;
            }
        }

        public static ObstacleAction ActionOf(ObstacleKind kind)
        {
            switch (RequirementOf(kind))
            {
                case LaneRequirement.Jump: return ObstacleAction.Jump;
                case LaneRequirement.Slide: return ObstacleAction.Slide;
                case LaneRequirement.Blocked: return ObstacleAction.Dodge;
                default: return ObstacleAction.Ramp;
            }
        }

        /// <summary>Longueur Z par défaut d'un type d'obstacle court.</summary>
        public static float DefaultLength(ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.Wagon: return 8f;
                case ObstacleKind.ChristmasTrain: return 20f;
                case ObstacleKind.TrainRamp: return 4.6f;
                case ObstacleKind.GiantSnowball: return 1.9f;
                case ObstacleKind.FallenPine: return 1.4f;
                default: return 1.0f;
            }
        }

        /// <summary>
        /// Génère la rangée suivante dans <paramref name="output"/> (vidée
        /// d'abord, réutilisable : zéro allocation en régime établi).
        /// <paramref name="speedAtBeat"/> = vitesse de défilement prévue à
        /// l'arrivée du joueur sur cette rangée (m/s).
        /// </summary>
        public PlannedBeat GenerateNext(float speedAtBeat, List<PlannedObstacle> output)
        {
            output.Clear();
            float distance = _nextBeatDistance;
            float speed = Math.Max(6f, speedAtBeat);
            DifficultyParams difficulty = DifficultyDirector.ParamsAt(distance);

            // Exigences de base : voies déjà occupées par un train/wagon.
            int[] requirements = new int[3];
            int longBlockedLanes = 0;
            for (int i = 0; i < 3; i++)
            {
                if (_blockedUntil[i] > distance - 0.6f) // pas de chevauchement avec la queue d'un train
                {
                    requirements[i] = (int)LaneRequirement.Blocked;
                    longBlockedLanes++;
                }
                else requirements[i] = (int)LaneRequirement.Free;
            }

            _beatWasSequence = false;
            BuildCandidate(distance, difficulty, requirements, longBlockedLanes, output);

            // Validation + mutation jusqu'à rangée juste. Le temps
            // disponible est calculé à vitesse MAJORÉE (x1,25, boost de
            // zone néon) : une rangée validée ici reste franchissable
            // même si le joueur est boosté à son arrivée.
            float dt = (distance - _prevBeatDistance) /
                (speed * DifficultyDirector.FairnessSpeedFactor);
            int[] reachable = new int[3];
            while (!TryValidate(requirements, dt, reachable))
            {
                if (!DowngradeCandidate(requirements, output))
                {
                    // Repli garanti : aucun nouvel obstacle. Au plus 2 voies
                    // sont bloquées par des trains, la 3e est libre et
                    // l'espacement (>= 0,60 s) permet 2 changements de voie.
                    output.Clear();
                    FallbackBeatCount++;
                    for (int i = 0; i < 3; i++)
                        if (requirements[i] != (int)LaneRequirement.Blocked)
                            requirements[i] = (int)LaneRequirement.Free;
                    // Repli garanti à la vitesse de progression
                    // (espacement >= 0,60 s = 2 changements de voie).
                    TryValidate(requirements,
                        Math.Max(dt * DifficultyDirector.FairnessSpeedFactor, 0.60f),
                        reachable);
                    break;
                }
            }

            // Route jamais vide : si la dégradation a tout retiré et
            // qu'aucun train n'occupe la rangée, on repose UN obstacle
            // franchissable à vitesse majorée (saut ou glissade selon
            // l'enchaînement possible depuis la rangée précédente).
            if (output.Count == 0)
                RefillEmptyBeat(distance, dt,
                    dt * DifficultyDirector.FairnessSpeedFactor,
                    requirements, reachable, output);

            // Enregistrer l'occupation des longs obstacles retenus.
            bool hasLong = false;
            for (int i = 0; i < output.Count; i++)
            {
                PlannedObstacle o = output[i];
                if (!o.IsLong) continue;
                hasLong = true;
                int idx = o.Lane + 1;
                _blockedUntil[idx] = Math.Max(_blockedUntil[idx], o.BackDistance);
                if (o.HasRamp)
                {
                    _roofRampActive[idx] = true;
                    _roofUntil[idx] = o.BackDistance;
                }
            }

            // Voie sûre conseillée : atteignable et libre de préférence.
            int safeLane = PickSafeLane(requirements, reachable);
            _lastSafeLane = safeLane;

            // Mouvements premium : assignés APRÈS validation, ils ne changent
            // ni exigence, ni voie, ni distance d'arrivée (voir ObstacleMotion).
            _beatHadIncoming = false;
            AssignMotions(distance, speed, difficulty, requirements, longBlockedLanes, output);

            // Démarrage éventuel d'une séquence (sauts enchaînés / glissades
            // en série) à la rangée suivante : décidé maintenant pour que
            // l'espacement d'entrée soit déjà assez grand (>= 0,70 s).
            MaybeStartSequence(distance, difficulty);

            // Espacement jusqu'à la rangée suivante.
            float spacing = ComputeSpacing(distance, speed, difficulty, output);

            // Bonus rares / anneaux boost / guidage de séquence.
            EmitBonuses(distance, spacing, safeLane, requirements);
            _nextBeatDistance = distance + spacing;
            _prevBeatDistance = distance;
            for (int i = 0; i < 3; i++) _prevReachable[i] = reachable[i];
            _beatIndex++;

            PlannedBeat beat;
            beat.Distance = distance;
            beat.SpacingAfter = spacing;
            beat.SafeLane = safeLane;
            beat.ObstacleCount = output.Count;
            beat.HasLongObstacle = hasLong;
            beat.HasIncomingTrain = _beatHadIncoming;
            beat.IsSequenceBeat = _beatWasSequence;
            beat.TierIndex = difficulty.TierIndex;
            return beat;
        }

        // ================= Construction des candidats =================

        private void BuildCandidate(float distance, DifficultyParams difficulty, int[] requirements,
            int longBlockedLanes, List<PlannedObstacle> output)
        {
            // Tutoriel dense mais lisible : SAUTE, GLISSE, ESQUIVE au centre,
            // avec déjà un obstacle latéral dès la 2e rangée (route jamais vide).
            if (_beatIndex == 0)
            {
                AddObstacle(output, requirements, distance, 0, ObstacleKind.JumpBarrier);
                return;
            }
            if (_beatIndex == 1)
            {
                AddObstacle(output, requirements, distance, 0, ObstacleKind.SlideArch);
                AddObstacle(output, requirements, distance, -1, ObstacleKind.GiftCrates);
                return;
            }
            if (_beatIndex == 2)
            {
                AddObstacle(output, requirements, distance, 0, ObstacleKind.Snowman);
                AddObstacle(output, requirements, distance, 1, ObstacleKind.JumpBarrier);
                return;
            }
            if (_beatIndex == 3)
            {
                // Premier wagon tôt : le joueur voit tout de suite les longs.
                AddLongObstacle(output, requirements, distance, SideLane(), ObstacleKind.Wagon, 8f, false);
                AddObstacle(output, requirements, distance, 0, ObstacleKind.JumpBarrier);
                return;
            }

            _beatWasSequence = false;
            int freeLanes = 3 - longBlockedLanes;
            double roll = _rng.NextDouble();

            // Séquence en cours : 3 rangées uniformes SAUTE (arcs de pièces
            // guidants) ou GLISSE (lignes basses), espacement élargi à
            // >= 0,70 s par ComputeSpacing. Si un train occupe une voie, les
            // voies libres portent quand même l'action de la séquence.
            if (_sequenceRemaining > 0)
            {
                _sequenceRemaining--;
                _beatWasSequence = true;
                _beatSequenceIsJump = _sequenceIsJump;
                for (int lane = -1; lane <= 1; lane++)
                {
                    if (requirements[lane + 1] != (int)LaneRequirement.Free) continue;
                    AddObstacle(output, requirements, distance, lane,
                        _sequenceIsJump ? JumpKind() : ObstacleKind.SlideArch);
                }
                return;
            }

            // Obstacle sur un toit de train à rampe (bonus, chemin sol intact).
            // Seulement de temps en temps et jamais collé au précédent.
            if (distance - _lastRoofObstacleDistance > 26f && roll < 0.16)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (_roofRampActive[i] && _roofUntil[i] > distance + 6f &&
                        _blockedUntil[i] > distance + 6f)
                    {
                        PlannedObstacle roof = MakeObstacle(distance, i - 1,
                            _rng.NextDouble() < 0.6 ? ObstacleKind.JumpBarrier : ObstacleKind.SlideArch,
                            DefaultLength(ObstacleKind.JumpBarrier), false);
                        roof.OnRoof = true;
                        output.Add(roof);
                        _lastRoofObstacleDistance = distance;
                        break;
                    }
                }
            }

            // --- Patrons selon difficulté / voies libres ---
            // Trains / wagons : cœur du gameplay façon Subway.
            bool canTrain = distance > DifficultyDirector.TrainUnlockDistance &&
                freeLanes >= 2 && longBlockedLanes < 2;
            bool canWagon = distance > DifficultyDirector.WagonUnlockDistance &&
                freeLanes >= 2 && longBlockedLanes < 2;
            double trainChance = difficulty.TrainChance;
            double wagonChance = difficulty.WagonChance;
            // Événement train doré demandé : un train arrive très vite.
            if (_pendingGoldenTrain &&
                distance > DifficultyDirector.IncomingUnlockDistance)
                trainChance = 0.60;

            // Passage étroit : deux wagons latéraux, couloir central unique
            // avec saut/glissade. Validé comme les autres patrons, cooldown
            // pour rester un moment fort, pas une routine.
            if (freeLanes == 3 &&
                distance > DifficultyDirector.NarrowUnlockDistance &&
                distance > _narrowCooldownUntil && roll < difficulty.NarrowChance)
            {
                _narrowCooldownUntil = distance + 200f + (float)_rng.NextDouble() * 160f;
                NarrowPassageCount++;
                AddLongObstacle(output, requirements, distance, -1, ObstacleKind.Wagon,
                    7f + (float)_rng.NextDouble() * 2.5f, false);
                AddLongObstacle(output, requirements, distance, 1, ObstacleKind.Wagon,
                    7f + (float)_rng.NextDouble() * 2.5f, false);
                AddObstacle(output, requirements, distance, 0,
                    _rng.NextDouble() < 0.55 ? JumpKind() : ObstacleKind.SlideArch);
                return;
            }

            if (canTrain && roll < trainChance)
            {
                int lane = RandomFreeLane(requirements);
                float length = 15f + (float)_rng.NextDouble() * 11f; // 15..26 m
                bool ramp = length >= 17f && _rng.NextDouble() < 0.60;
                AddLongObstacle(output, requirements, distance, lane,
                    ObstacleKind.ChristmasTrain, length, ramp);
                // Réaction immédiate sur une autre voie (jamais bloquée).
                if (_rng.NextDouble() < 0.85)
                    AddReactionObstacle(output, requirements, distance, lane, difficulty);
                return;
            }
            if (canWagon && roll < trainChance + wagonChance)
            {
                int lane = RandomFreeLane(requirements);
                float length = 7f + (float)_rng.NextDouble() * 3f; // 7..10 m
                AddLongObstacle(output, requirements, distance, lane,
                    ObstacleKind.Wagon, length, false);
                if (_rng.NextDouble() < 0.88)
                    AddReactionObstacle(output, requirements, distance, lane, difficulty);
                // Parfois un 2e wagon en regard : couloir dangereux.
                if (difficulty.TierIndex >= 2 && longBlockedLanes == 0 &&
                    _rng.NextDouble() < 0.30)
                {
                    int other = lane == 0 ? SideLane() : -lane;
                    if (requirements[other + 1] == (int)LaneRequirement.Free)
                        AddLongObstacle(output, requirements, distance, other,
                            ObstacleKind.Wagon, 7f + (float)_rng.NextDouble() * 3f, false);
                }
                return;
            }

            if (freeLanes <= 1)
            {
                // Deux trains/wagons occupent déjà 2 voies : la voie libre
                // reçoit au plus un saut/glissade (passage dangereux).
                int lane = RandomFreeLane(requirements);
                if (lane >= -1 && _rng.NextDouble() < 0.92)
                    AddObstacle(output, requirements, distance, lane,
                        _rng.NextDouble() < 0.5 ? JumpKind() : ObstacleKind.SlideArch);
                return;
            }

            // Patrons courts. Densité croissante : presque toujours 2-3 voies.
            double pattern = _rng.NextDouble();
            double tripleChance = difficulty.TripleChance;
            double doubleChance = difficulty.DoubleChance;
            // Palier Découverte : pas de triple avant 260 m, doubles rares.
            if (distance < 260f) { tripleChance = 0f; doubleChance = 0.45; }

            if (pattern < tripleChance && freeLanes == 3)
            {
                // Triple uniforme : une seule action suffit, très lisible.
                ObstacleKind kind = _rng.NextDouble() < 0.62 ? JumpKind() : ObstacleKind.SlideArch;
                for (int lane = -1; lane <= 1; lane++)
                    AddObstacle(output, requirements, distance, lane,
                        kind == ObstacleKind.SlideArch ? kind : JumpKind());
                return;
            }

            if (pattern < tripleChance + doubleChance)
            {
                // Double mixte : choix de chemin + enchaînement.
                int first = RandomFreeLane(requirements);
                int second = OtherFreeLane(requirements, first);
                AddObstacle(output, requirements, distance, first, MixedKind(distance, difficulty));
                if (second >= -1 && second != first)
                    AddObstacle(output, requirements, distance, second, MixedKind(distance, difficulty));
                // 3e voie parfois occupée par un saut/glissade (jamais bloquée
                // si les deux autres le sont : le validateur tranche).
                if (freeLanes == 3 && difficulty.TierIndex >= 2 &&
                    _rng.NextDouble() < (difficulty.TierIndex >= 3 ? 0.45 : 0.35))
                {
                    int third = -first - second; // lanes -1/0/1 : somme nulle
                    if (requirements[third + 1] == (int)LaneRequirement.Free)
                        AddObstacle(output, requirements, distance, third,
                            _rng.NextDouble() < 0.5 ? JumpKind() : ObstacleKind.SlideArch);
                }
                return;
            }

            // Simple mais jamais seul longtemps : obstacle + parfois boule.
            int single = RandomFreeLane(requirements);
            AddObstacle(output, requirements, distance, single, MixedKind(distance, difficulty));
            if (distance > DifficultyDirector.SnowballUnlockDistance &&
                _rng.NextDouble() < 0.30)
            {
                int other = OtherFreeLane(requirements, single);
                if (other >= -1 && other != single)
                    AddObstacle(output, requirements, distance, other, ObstacleKind.GiantSnowball);
            }
        }

        private void AddReactionObstacle(List<PlannedObstacle> output, int[] requirements,
            float distance, int excludedLane, DifficultyParams difficulty)
        {
            // Sur une voie libre autre que le train : saut ou glissade
            // (jamais un blocage plein qui fermerait le couloir).
            int lane = OtherFreeLane(requirements, excludedLane);
            if (lane < -1 || lane == excludedLane) return;
            if (requirements[lane + 1] != (int)LaneRequirement.Free) return;
            AddObstacle(output, requirements, distance, lane,
                _rng.NextDouble() < 0.55 ? JumpKind() : ObstacleKind.SlideArch);
        }

        private ObstacleKind JumpKind()
        {
            double r = _rng.NextDouble();
            if (r < 0.40) return ObstacleKind.JumpBarrier;
            if (r < 0.62) return ObstacleKind.GiftCrates;
            if (r < 0.82) return ObstacleKind.FallenPine;
            return ObstacleKind.IceBlocks;
        }

        private ObstacleKind MixedKind(float distance, DifficultyParams difficulty)
        {
            double r = _rng.NextDouble();
            double blockedChance = difficulty.BlockedChance;
            if (r < blockedChance)
            {
                if (distance > DifficultyDirector.SnowballUnlockDistance &&
                    _rng.NextDouble() < 0.38) return ObstacleKind.GiantSnowball;
                return _rng.NextDouble() < 0.68 ? ObstacleKind.Snowman : ObstacleKind.IceWall;
            }
            if (r < blockedChance + 0.30) return ObstacleKind.SlideArch;
            return JumpKind();
        }

        private void AddObstacle(List<PlannedObstacle> output, int[] requirements,
            float distance, int lane, ObstacleKind kind)
        {
            if (lane < -1 || lane > 1) return;
            if (requirements[lane + 1] != (int)LaneRequirement.Free) return;
            // Queue de train/wagon encore proche : ne pas poser un
            // obstacle qui la chevaucherait (sapin/boule longs).
            if (_blockedUntil[lane + 1] >
                distance - DefaultLength(kind) * 0.5f - 0.1f)
                return;
            // Éviter la répétition monotone du même obstacle.
            if (kind == _lastKind && _sameKindStreak >= 3 && RequirementOf(kind) == LaneRequirement.Jump)
                kind = JumpKind();
            if (kind == _lastKind) _sameKindStreak++;
            else { _lastKind = kind; _sameKindStreak = 1; }
            output.Add(MakeObstacle(distance, lane, kind, DefaultLength(kind), false));
            requirements[lane + 1] = (int)RequirementOf(kind);
        }

        private void AddLongObstacle(List<PlannedObstacle> output, int[] requirements,
            float distance, int lane, ObstacleKind kind, float length, bool ramp)
        {
            if (lane < -1 || lane > 1) return;
            if (requirements[lane + 1] != (int)LaneRequirement.Free) return;
            // Le centre est décalé : le FRONT du train est à la rangée, le
            // corps s'étend vers l'avant (distance croissante).
            PlannedObstacle o = MakeObstacle(distance + length * 0.5f, lane, kind, length, ramp);
            output.Add(o);
            requirements[lane + 1] = (int)LaneRequirement.Blocked;
            if (ramp)
            {
                // Rampe juste avant le front, même voie (exigence libre).
                PlannedObstacle r = MakeObstacle(distance - 2.6f, lane, ObstacleKind.TrainRamp,
                    DefaultLength(ObstacleKind.TrainRamp), false);
                output.Add(r);
            }
        }

        private PlannedObstacle MakeObstacle(float distance, int lane, ObstacleKind kind,
            float length, bool ramp)
        {
            PlannedObstacle o;
            o.Distance = distance;
            o.Lane = lane;
            o.Kind = kind;
            o.Length = length;
            o.HasRamp = ramp;
            o.OnRoof = false;
            o.Variant = _rng.Next(0, 3);
            return o;
        }

        private int SideLane() { return _rng.NextDouble() < 0.5 ? -1 : 1; }

        private int RandomFreeLane(int[] requirements)
        {
            int start = _rng.Next(0, 3);
            for (int k = 0; k < 3; k++)
            {
                int idx = (start + k) % 3;
                if (requirements[idx] == (int)LaneRequirement.Free) return idx - 1;
            }
            return -2; // aucune voie libre (ne devrait pas arriver)
        }

        private int OtherFreeLane(int[] requirements, int excludedLane)
        {
            int start = _rng.Next(0, 3);
            for (int k = 0; k < 3; k++)
            {
                int idx = (start + k) % 3;
                int lane = idx - 1;
                if (lane != excludedLane && requirements[idx] == (int)LaneRequirement.Free)
                    return lane;
            }
            return -2;
        }

        // ================= Validation =================

        /// <summary>
        /// Propagation des postures atteignables. reachable[i] = exigence de
        /// la voie i si elle est atteignable, sinon -1. True si au moins une
        /// voie de la rangée candidate est atteignable.
        /// </summary>
        private bool TryValidate(int[] requirements, float dt, int[] reachable)
        {
            bool any = false;
            for (int laneIdx = 0; laneIdx < 3; laneIdx++)
            {
                reachable[laneIdx] = -1;
                int req = requirements[laneIdx];
                if (req == (int)LaneRequirement.Blocked) continue;
                for (int prevIdx = 0; prevIdx < 3; prevIdx++)
                {
                    int prevReq = _prevReachable[prevIdx];
                    if (prevReq < 0) continue;
                    if (!TransitionFeasible(prevReq, req, Math.Abs(laneIdx - prevIdx), dt))
                        continue;
                    reachable[laneIdx] = req;
                    any = true;
                    break;
                }
            }
            return any;
        }

        /// <summary>Règles de faisabilité d'un enchaînement (conservatrices).</summary>
        public static bool TransitionFeasible(int prevRequirement, int requirement,
            int laneChanges, float dtSeconds)
        {
            // Changements de voie : ressort latéral du PlayerController.
            if (laneChanges == 1 && dtSeconds < 0.28f) return false;
            if (laneChanges >= 2 && dtSeconds < 0.55f) return false;
            // Enchaînements verticaux.
            if (prevRequirement == (int)LaneRequirement.Jump &&
                requirement == (int)LaneRequirement.Slide && dtSeconds < 0.50f) return false;
            if (prevRequirement == (int)LaneRequirement.Slide &&
                requirement == (int)LaneRequirement.Jump && dtSeconds < 0.35f) return false;
            if (prevRequirement == (int)LaneRequirement.Jump &&
                requirement == (int)LaneRequirement.Jump && dtSeconds < 0.60f) return false;
            return true;
        }

        /// <summary>
        /// Repose un obstacle unique franchissable sur une rangée vidée
        /// par la dégradation. Cherche (voie, action) faisable depuis
        /// _prevReachable au dt majoré ; met à jour requirements/reachable.
        /// </summary>
        private void RefillEmptyBeat(float distance, float boostedDt,
            float progressionDt, int[] requirements, int[] reachable,
            List<PlannedObstacle> output)
        {
            // D'abord à vitesse majorée ; sinon à vitesse de progression
            // (un obstacle unique saut/glissade reste lisible et la
            // route n'est jamais vide — invariant historique prioritaire).
            for (int pass = 0; pass < 2; pass++)
            {
                float dt = pass == 0 ? boostedDt : progressionDt;
                int[] actions = { (int)LaneRequirement.Jump,
                                  (int)LaneRequirement.Slide };
                for (int a = 0; a < actions.Length; a++)
                {
                    for (int laneIdx = 0; laneIdx < 3; laneIdx++)
                    {
                        if (requirements[laneIdx] !=
                            (int)LaneRequirement.Free)
                            continue;
                        // Pas de chevauchement avec la queue d'un train
                        // qui vient de passer sur cette voie.
                        if (_blockedUntil[laneIdx] > distance - 1.2f)
                            continue;
                        bool feasible = false;
                        for (int prevIdx = 0; prevIdx < 3 && !feasible;
                             prevIdx++)
                        {
                            if (_prevReachable[prevIdx] < 0) continue;
                            feasible = TransitionFeasible(
                                _prevReachable[prevIdx], actions[a],
                                Math.Abs(laneIdx - prevIdx), dt);
                        }
                        if (!feasible) continue;
                        ObstacleKind kind = actions[a] ==
                            (int)LaneRequirement.Jump
                            ? JumpKind() : ObstacleKind.SlideArch;
                        output.Add(MakeObstacle(distance, laneIdx - 1, kind,
                            DefaultLength(kind), false));
                        requirements[laneIdx] = actions[a];
                        TryValidate(requirements, dt, reachable);
                        RefillBeatCount++;
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Dégrade le candidat : retire l'obstacle court le plus contraignant
        /// (bloqué d'abord, puis glissade, puis saut). Les trains déjà émis
        /// dans ce candidat peuvent aussi être retirés en dernier recours
        /// (avec leur rampe). False s'il ne reste rien à retirer.
        /// </summary>
        private bool DowngradeCandidate(int[] requirements, List<PlannedObstacle> output)
        {
            int[] priority = { (int)LaneRequirement.Blocked, (int)LaneRequirement.Slide, (int)LaneRequirement.Jump };
            for (int p = 0; p < priority.Length; p++)
            {
                for (int i = output.Count - 1; i >= 0; i--)
                {
                    PlannedObstacle o = output[i];
                    if (o.OnRoof || o.Kind == ObstacleKind.TrainRamp) continue;
                    if ((int)RequirementOf(o.Kind) != priority[p]) continue;
                    // Ne pas retirer un train qui vient d'être posé si un
                    // obstacle court peut sauter à la place (priorité ci-dessus
                    // mélange les deux : on préfère retirer le court).
                    bool hasShortSamePriority = false;
                    if (o.IsLong)
                    {
                        for (int j = 0; j < output.Count; j++)
                            if (!output[j].IsLong && !output[j].OnRoof &&
                                (int)RequirementOf(output[j].Kind) == priority[p])
                                hasShortSamePriority = true;
                    }
                    if (hasShortSamePriority) continue;
                    output.RemoveAt(i);
                    DowngradeCount++;
                    requirements[o.Lane + 1] = (int)LaneRequirement.Free;
                    if (o.IsLong)
                    {
                        // Retirer aussi sa rampe.
                        for (int j = output.Count - 1; j >= 0; j--)
                            if (output[j].Kind == ObstacleKind.TrainRamp && output[j].Lane == o.Lane)
                                output.RemoveAt(j);
                    }
                    return true;
                }
            }
            return false;
        }

        private int PickSafeLane(int[] requirements, int[] reachable)
        {
            // Libre atteignable > saut/glissade atteignable > ancienne voie sûre.
            for (int pass = 0; pass < 2; pass++)
            {
                int best = -2;
                int bestDist = 99;
                for (int i = 0; i < 3; i++)
                {
                    if (reachable[i] < 0) continue;
                    if (pass == 0 && requirements[i] != (int)LaneRequirement.Free) continue;
                    int dist = Math.Abs(i - 1 - _lastSafeLane);
                    if (dist < bestDist) { bestDist = dist; best = i - 1; }
                }
                if (best >= -1) return best;
            }
            return _lastSafeLane;
        }

        // ================= Mouvements / séquences / bonus (premium) =================

        private void MaybeStartSequence(float distance, DifficultyParams difficulty)
        {
            if (_sequenceRemaining > 0 ||
                distance < DifficultyDirector.SequenceUnlockDistance ||
                distance < _sequenceCooldownUntil) return;
            if (_rng.NextDouble() >= difficulty.SequenceChance) return;
            _sequenceRemaining = 3;
            _sequenceIsJump = _rng.NextDouble() < 0.55;
            _sequenceCooldownUntil = distance + 430f + (float)_rng.NextDouble() * 320f;
            SequenceCount++;
        }

        /// <summary>
        /// Assigne les mouvements aux obstacles RETENUS après validation.
        /// Aucun mouvement ne modifie l'exigence validée (voir ObstacleMotion).
        /// </summary>
        private void AssignMotions(float distance, float speed, DifficultyParams difficulty,
            int[] requirements, int longBlockedLanes, List<PlannedObstacle> output)
        {
            int rampIndexToRemove = -1;
            for (int i = 0; i < output.Count; i++)
            {
                PlannedObstacle o = output[i];
                if (o.OnRoof || o.Kind == ObstacleKind.TrainRamp) continue;

                if (o.Kind == ObstacleKind.ChristmasTrain)
                {
                    // Train qui ARRIVE : seulement sur scène dégagée (aucun
                    // autre long obstacle), après 450 m, avec cooldown.
                    bool eligible = distance > DifficultyDirector.IncomingUnlockDistance &&
                        longBlockedLanes == 0 &&
                        distance >= _nextIncomingAllowedAt;
                    if (eligible && (_pendingGoldenTrain ||
                        _rng.NextDouble() < difficulty.IncomingChance))
                    {
                        bool golden = _pendingGoldenTrain || _rng.NextDouble() < 0.13;
                        _pendingGoldenTrain = false;
                        if (o.HasRamp)
                        {
                            // La rampe resterait en arrière : on la retire,
                            // le train arrivant s'esquive (ou toit en super
                            // saut). Le sol reste le chemin validé.
                            o.HasRamp = false;
                            output[i] = o;
                            for (int j = 0; j < output.Count; j++)
                                if (output[j].Kind == ObstacleKind.TrainRamp &&
                                    output[j].Lane == o.Lane)
                                    rampIndexToRemove = j;
                        }
                        float trainSpeed = 5f + difficulty.TierIndex * 0.65f +
                            (golden ? 1f : 0f);
                        MotionDescriptor d = MakeDescriptor(o, distance,
                            ObstacleMotion.IncomingTrain);
                        d.Speed = trainSpeed;
                        d.Ratio = Math.Min(1.45f, (speed + trainSpeed) / speed);
                        d.Golden = golden;
                        PushMotion(d);
                        _beatHadIncoming = true;
                        IncomingTrainCount++;
                        if (golden) GoldenTrainCount++;
                        _nextIncomingAllowedAt = distance + (golden
                            ? 540f + (float)_rng.NextDouble() * 320f
                            : 270f + (float)_rng.NextDouble() * 230f);
                    }
                    continue;
                }

                if (o.Kind == ObstacleKind.Snowman &&
                    distance > DifficultyDirector.LateralSlideUnlockDistance &&
                    _rng.NextDouble() < MobileChance(0.42, difficulty))
                {
                    // Glisse latérale depuis une voie voisine LIBRE à cette
                    // rangée (sinon le bonhomme traverserait un obstacle).
                    int source = -2;
                    int firstTry = _rng.NextDouble() < 0.5 ? o.Lane - 1 : o.Lane + 1;
                    for (int k = 0; k < 2; k++)
                    {
                        int candidate = k == 0 ? firstTry : o.Lane * 2 - firstTry;
                        if (candidate < -1 || candidate > 1) continue;
                        if (requirements[candidate + 1] == (int)LaneRequirement.Free)
                        {
                            source = candidate;
                            break;
                        }
                    }
                    if (source >= -1)
                    {
                        MotionDescriptor d = MakeDescriptor(o, distance,
                            ObstacleMotion.LateralSlide);
                        d.SourceLane = source;
                        PushMotion(d);
                        LateralSlideCount++;
                        MobileObstacleCount++;
                    }
                    continue;
                }

                if (o.Kind == ObstacleKind.GiantSnowball &&
                    _rng.NextDouble() < MobileChance(0.55, difficulty))
                {
                    MotionDescriptor d = MakeDescriptor(o, distance,
                        ObstacleMotion.RollingWeave);
                    d.Amplitude = 0.42f;
                    PushMotion(d);
                    MobileObstacleCount++;
                    continue;
                }

                if (o.Kind == ObstacleKind.SlideArch &&
                    _rng.NextDouble() < MobileChance(0.36, difficulty))
                {
                    MotionDescriptor d = MakeDescriptor(o, distance,
                        ObstacleMotion.BobbingArch);
                    d.Amplitude = 0.09f; // le bas reste toujours à hauteur de tête
                    PushMotion(d);
                    MobileObstacleCount++;
                    continue;
                }

                if (RequirementOf(o.Kind) == LaneRequirement.Jump &&
                    _rng.NextDouble() < MobileChance(0.28, difficulty))
                {
                    MotionDescriptor d = MakeDescriptor(o, distance,
                        ObstacleMotion.Oscillate);
                    d.Amplitude = 0.32f;
                    PushMotion(d);
                    MobileObstacleCount++;
                    continue;
                }

                if (o.Kind == ObstacleKind.IceWall &&
                    _rng.NextDouble() < MobileChance(0.25, difficulty))
                {
                    MotionDescriptor d = MakeDescriptor(o, distance,
                        ObstacleMotion.Oscillate);
                    d.Amplitude = 0.18f;
                    PushMotion(d);
                    MobileObstacleCount++;
                }
            }
            if (rampIndexToRemove >= 0) output.RemoveAt(rampIndexToRemove);
        }

        /// <summary>Probabilité d'obstacle mobile au palier courant :
        /// base x MobileScale, plafonnée (jamais systématique à 100 % :
        /// le joueur doit pouvoir lire un obstacle fixe de temps en temps).</summary>
        private static double MobileChance(double baseChance, DifficultyParams difficulty)
        {
            double chance = baseChance * difficulty.MobileScale;
            return chance > 0.85 ? 0.85 : chance;
        }

        private MotionDescriptor MakeDescriptor(PlannedObstacle o, float beatDistance,
            ObstacleMotion motion)
        {
            MotionDescriptor d;
            d.Kind = o.Kind;
            d.Lane = o.Lane;
            d.Length = o.Length;
            d.BeatDistance = beatDistance;
            d.Motion = motion;
            d.Speed = 0f;
            d.Ratio = 1f;
            d.Amplitude = 0f;
            d.Phase = (float)_rng.NextDouble() * 6.283f;
            d.SourceLane = o.Lane;
            d.Golden = false;
            return d;
        }

        private void PushMotion(MotionDescriptor descriptor)
        {
            _pendingMotions.Add(descriptor);
            // File bornée : si le directeur ne consomme pas (tests, preview),
            // on jette les plus anciens plutôt que de grossir sans fin.
            while (_pendingMotions.Count > 96) _pendingMotions.RemoveAt(0);
        }

        private void PushBonus(PlannedBonusKind kind, float distance, int lane)
        {
            BonusDescriptor b;
            b.Kind = kind;
            b.Distance = distance;
            b.Lane = lane;
            _pendingBonuses.Add(b);
            while (_pendingBonuses.Count > 48) _pendingBonuses.RemoveAt(0);
            BonusCount++;
        }

        private void EmitBonuses(float distance, float spacing, int safeLane,
            int[] requirements)
        {
            // Guidage de séquence : arc de pièces sur le saut, ligne basse
            // sous l'arche, au centre si possible, sinon voie sûre.
            if (_beatWasSequence)
            {
                int guideLane = requirements[1] ==
                    (int)(_beatSequenceIsJump ? LaneRequirement.Jump : LaneRequirement.Slide)
                    ? 0 : safeLane;
                PushBonus(_beatSequenceIsJump
                        ? PlannedBonusKind.CoinArcGuide
                        : PlannedBonusKind.CoinLineLow,
                    distance, guideLane);
            }

            // Bonus rares à mi-rangée, sur la voie sûre atteignable : jamais
            // dans un train (le front du prochain long est à la rangée
            // suivante, le corps s'étend vers l'avant, mi-rangée est libre).
            float midGap = distance + spacing * 0.5f;
            if (distance >= _nextGoldenGiftAt)
            {
                PushBonus(PlannedBonusKind.GoldenGiftRare, midGap, safeLane);
                _nextGoldenGiftAt = distance + 760f + (float)_rng.NextDouble() * 560f;
            }
            else if (distance >= _nextBoostRingsAt && distance > 420f)
            {
                PushBonus(PlannedBonusKind.BoostRingSequence, midGap, safeLane);
                _nextBoostRingsAt = distance + 570f + (float)_rng.NextDouble() * 430f;
            }
            else if (distance >= _nextShootingStarAt)
            {
                // Voie cible jamais bloquée par un train à cette rangée :
                // l'étoile doit pouvoir être interceptée en sécurité.
                int lane = safeLane;
                int start = _rng.Next(0, 3);
                for (int k = 0; k < 3; k++)
                {
                    int candidate = (start + k) % 3 - 1;
                    if (requirements[candidate + 1] != (int)LaneRequirement.Blocked)
                    {
                        lane = candidate;
                        break;
                    }
                }
                PushBonus(PlannedBonusKind.ShootingStar, midGap + spacing, lane);
                _nextShootingStarAt = distance + 960f + (float)_rng.NextDouble() * 720f;
            }
        }

        private float ComputeSpacing(float distance, float speed, DifficultyParams difficulty,
            List<PlannedObstacle> output)
        {
            float interval = difficulty.BeatIntervalSeconds;
            if (interval < DifficultyDirector.MinBeatIntervalSeconds)
                interval = DifficultyDirector.MinBeatIntervalSeconds;
            // Légère variation pour éviter le métronome, JAMAIS sous
            // l'intervalle du palier : dt >= 0,60 s garantit les
            // 2 changements de voie à la vitesse de progression.
            interval *= 1.00f + (float)_rng.NextDouble() * 0.10f;
            // Boule roulante : elle avance vers le joueur, on laisse de l'air.
            bool hasSnowball = false;
            bool hasTrainStart = false;
            for (int i = 0; i < output.Count; i++)
            {
                if (output[i].Kind == ObstacleKind.GiantSnowball) hasSnowball = true;
                if (output[i].Kind == ObstacleKind.ChristmasTrain) hasTrainStart = true;
            }
            if (hasSnowball) interval += 0.10f;
            if (hasTrainStart) interval += 0.04f;
            if (_beatHadIncoming) interval += 0.06f; // souffle après le train arrivant
            // Séquence (entrée ou enchaînement) : saut->saut exige >= 0,60 s,
            // on garantit >= 0,70 s pour que la séquence reste intacte.
            bool sequenceSpacing = _sequenceRemaining > 0 || _beatWasSequence;
            if (sequenceSpacing && interval < 0.70f) interval = 0.70f;
            float spacing = speed * interval;
            // Bornes : jamais un trou, jamais un mur. Le plafond en
            // mètres suit la vitesse : un plafond fixe (15,5 m) écrasait
            // l'intervalle temporel à 0,49 s sur le circuit le plus
            // rapide (31,9 m/s), sous le plancher de justice 0,60 s.
            if (spacing < 8.0f) spacing = 8.0f;
            float maxSpacing = sequenceSpacing
                ? Math.Max(16.5f, speed * 0.66f)
                : Math.Max(15.5f, speed * 0.62f);
            if (spacing > maxSpacing) spacing = maxSpacing;
            return spacing;
        }
    }
}
