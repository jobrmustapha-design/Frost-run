using System;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Résultat d'un choc, décidé par PlayerController.RegisterHit.</summary>
    public enum HitOutcome
    {
        Smashed = 0,        // cassable détruit (sprint Amira / fusée / invincibilité)
        PassedGrace = 1,    // cassable traversé pendant la grâce post-choc/reprise
        ShieldAbsorbed = 2, // bouclier consommé : erreur comptée, Givre proche
        Stumbled = 3,       // trébuchement : erreur comptée, Givre proche
        Fatal = 4,          // capture : mur/train de face ou 2e erreur fenêtre proche
        Ejected = 5         // flanc solide : éjection latérale (voir NeedsEject du choc)
    }

    /// <summary>
    /// Joueur fixe en Z = 0 : le monde défile vers lui (TrackManager).
    /// Contrôles instantanés : 3 voies (ressort rapide), saut, glissade,
    /// input buffering (saut + glissade), coyote time, slam, annulation de
    /// glissade par saut, tactile + clavier via InputManager.
    /// Support de sol variable : sol 0, rampe et toit de train (TrackManager
    /// appelle SetSupportHeight chaque frame) — on court sur les trains.
    ///
    /// POUVOIRS HÉROS : Niko bouclier de glace, Zia aimant, Kai grappin
    /// courte distance (TrackManager.CollectAllVisible), Amira sprint qui
    /// détruit les obstacles CASSABLES seulement (jamais mur/train/wagon).
    /// MYTHIQUES ELARUSH (abonnement, CharacterCatalog = source unique,
    /// valeurs traduites/bornées par HeroPowerLogic) : Elaphe dash étoilé
    /// 4 s (proxy sprint Amira : cassables détruits, solides toujours
    /// réels) + aimant compagnon 9 s / rayon 9 ; Arsalan bouclier comète
    /// 2 charges réelles (capacité 14 s + source compagnon 14 s, une
    /// source consommée par choc) + double saut passif. Le grant
    /// compagnon est déclenché par CharacterManager à l'activation et
    /// routé ici en activation silencieuse aux durées catalogue.
    ///
    /// COLLISIONS + POURSUITE (CollisionLogic / ChaseRule, logique pure) :
    ///   event Action&lt;int&gt; OnStumble        // 1 = Givre proche (fenêtre ouverte)
    ///   event Action&lt;string&gt; OnCrash       // capture (face solide / 2e erreur)
    ///   event Action OnChaserEscaped          // fenêtre propre terminée, pardonné
    ///   bool IsChaserClose / ChasePhase ChasePhase / float ChaseRecovery01
    /// Une erreur non fatale = Givre réapparaît proche ; courir proprement
    /// ChaseRule.RecoverySeconds le distance ; 2e erreur pendant la
    /// fenêtre ou mur/train de face = capture immédiate.
    /// </summary>
    // Ordre d'exécution (revue collisions M2) : le joueur intègre
    // voies/saut AVANT que TrackManager déplace le monde et teste les
    // collisions sur la position fraîche ; Givre lit ensuite l'état.
    [DefaultExecutionOrder(-100)]
    public class PlayerController : MonoBehaviour
    {
        // ---- État exposé (TrackManager / UI / Chaser) ----
        public HeroId Hero { get; private set; }
        public int CurrentLane { get; private set; }          // voie cible -1/0/+1
        public float LaneX { get { return transform.position.x; } }
        public float JumpHeight { get { return transform.position.y; } } // hauteur monde
        public float GroundHeight { get { return _supportHeight; } }     // sol/toit sous le joueur
        public float HeightAboveGround { get { return transform.position.y - _supportHeight; } }
        public bool IsJumping { get { return !_grounded; } }
        public bool IsGrounded { get { return _grounded; } }
        public bool IsOnRoof { get { return _grounded && _supportHeight > 1.2f; } }
        public bool IsSliding { get { return _slideRemaining > 0f; } }
        public bool HasShield { get { return _shieldRemaining > 0f || PowerUps.IsActive(FrostPowerUpType.IceShield); } }
        /// <summary>Charges de bouclier actives (1 par source : capacité
        /// + power-up/compagnon). Arsalan = 2 après activation, Niko = 1.
        /// Pour HUD/effets ; ConsumeShield n'en retire qu'une par choc.</summary>
        public int ShieldCharges
        {
            get
            {
                return HeroPowerLogic.ActiveShieldCharges(
                    _shieldRemaining > 0f,
                    PowerUps.IsActive(FrostPowerUpType.IceShield));
            }
        }
        /// <summary>Personnage réel sélectionné (Elaphe/Arsalan inclus),
        /// pas le proxy legacy Hero. Repli legacy si pas de manager.</summary>
        public CharacterId SelectedCharacterId
        {
            get
            {
                return GM != null && GM.Characters != null
                    ? GM.Characters.SelectedCharacter
                    : CharacterCatalog.FromLegacyHero(Hero);
            }
        }
        /// <summary>Facteur de vitesse de base du personnage
        /// (catalogue : Elaphe 1,08, Arsalan 1,03). À appliquer par
        /// GameManager sur la vitesse de progression.</summary>
        public float CharacterBaseSpeedFactor
        {
            get { return HeroPowerLogic.BaseSpeedFactor(PowerModifiers); }
        }
        /// <summary>Ratio sprint héros vs facteur historique 1,4 de
        /// GameManager (Elaphe 1,45/1,4, Amira 1). 1 hors dash/sprint.</summary>
        public float HeroSprintRatio
        {
            get
            {
                return HeroPowerLogic.HeroSprintRatio(
                    PowerModifiers, IsSprinting, 1.4f);
            }
        }
        /// <summary>Facteur de score du personnage (Elaphe 1,15,
        /// Arsalan 1,10). À appliquer par GameManager/ScoreManager.</summary>
        public float CharacterScoreFactor
        {
            get { return HeroPowerLogic.ScoreFactor(PowerModifiers); }
        }
        public bool IsSprinting { get { return _sprintRemaining > 0f; } }       // Amira
        public bool IsRocketing { get { return _rocketRemaining > 0f; } }       // fusée de Noël
        public bool HasInvincibility { get { return _invincibleRemaining > 0f; } }
        public bool IsInvincible
        {
            get { return IsSprinting || IsRocketing || HasInvincibility || _graceRemaining > 0f; }
        }
        public bool HasMagnet { get { return _magnetRemaining > 0f; } }
        public bool IsHoverboarding { get { return _hoverRemaining > 0f; } }
        public bool IsJetFlying { get { return _jetRemaining > 0f; } }
        public float HoverboardRemaining { get { return _hoverRemaining; } }
        public float JetpackRemaining { get { return _jetRemaining; } }
        // ---- V4 véhicules / super-pouvoirs (PowerCatalog) ----
        /// <summary>Véhicule au sol actif (Scooter/Skate/Moto) ou None.</summary>
        public FrostPowerUpType GroundVehicleType { get { return _groundVehicle; } }
        public bool IsGroundVehicleActive { get { return _groundVehicleRemaining > 0f; } }
        public float GroundVehicleRemaining { get { return _groundVehicleRemaining; } }
        /// <summary>Charges d'absorption du véhicule au sol (moto niv. 3+ : 2).</summary>
        public int VehicleCharges { get { return _vehicleCharges; } }
        /// <summary>Véhicule volant actif (MiniPlane/Jetpack/FlyingVehicle).</summary>
        public FrostPowerUpType FlightVehicleType
        {
            get { return IsJetFlying ? _flightVehicle : FrostPowerUpType.None; }
        }
        public bool IsDoubleJumpActive { get { return _doubleJumpRemaining > 0f; } }
        public float DoubleJumpRemaining { get { return _doubleJumpRemaining; } }
        public bool IsSlowTimeActive { get { return _slowRemaining > 0f; } }
        /// <summary>Ralenti restant en secondes RÉELLES.</summary>
        public float SlowTimeRemaining { get { return _slowRemaining; } }
        public float TurboRemaining { get { return _turboRemaining; } }
        /// <summary>Charges de résurrection stockées (annulent une capture).</summary>
        public int ResurrectionCharges { get { return _resurrectionCharges; } }
        /// <summary>Comptabilité des continuations de la course (API UI :
        /// Offer/TryUse, voir ContinuePolicy). Réinitialisé à chaque course.</summary>
        public RunContinueTracker RunContinues { get { return _continueTracker; } }
        /// <summary>Dernier instantané capturé à la capture (reprise Continuer).</summary>
        public RunSnapshot LastRunSnapshot { get { return _lastSnapshot; } }
        public float MagnetRadius { get { return _magnetRadius; } }
        public bool IsDead { get { return _dead; } }

        public float AbilityCharge { get; private set; }      // jauge 0..1
        public float AbilityCooldownRemaining { get; private set; }
        public bool IsAbilityReady
        {
            get { return AbilityCharge >= 1f && AbilityCooldownRemaining <= 0f; }
        }

        /// <summary>Progression du cooldown du pouvoir héros 0..1
        /// pour le HUD (bouclier de Niko inclus) : 0 juste après
        /// l'activation, 1 quand le cooldown est terminé et que la
        /// jauge peut à nouveau se charger (AbilityCharge). Évite
        /// une jauge figée à 0 sans retour pendant la recharge.</summary>
        public float AbilityCooldown01
        {
            get
            {
                if (AbilityCooldownRemaining <= 0f) return 1f;
                float total = _abilityCooldownTotal > 0f
                    ? _abilityCooldownTotal
                    : HeroPowerLogic.AbilityCooldown(
                        PowerModifiers, Definition.AbilityCooldown);
                if (total <= 0f) return 1f;
                return Mathf.Clamp01(
                    1f - AbilityCooldownRemaining / total);
            }
        }

        public float BootsRemaining { get { return Mathf.Max(_bootsRemaining, PowerUps.GetRemaining(FrostPowerUpType.SuperJump)); } }
        public float ScoreX2Remaining { get { return Mathf.Max(_scoreX2Remaining, PowerUps.GetRemaining(FrostPowerUpType.ScoreX2)); } }
        public float ShieldRemaining { get { return Mathf.Max(_shieldRemaining, PowerUps.GetRemaining(FrostPowerUpType.IceShield)); } }
        public float MagnetRemaining { get { return Mathf.Max(_magnetRemaining, PowerUps.GetRemaining(FrostPowerUpType.Magnet)); } }
        public float SprintRemaining { get { return _sprintRemaining; } }
        public float RocketRemaining { get { return _rocketRemaining; } }
        public float HoverRemaining { get { return _hoverRemaining; } }
        public float JetRemaining { get { return _jetRemaining; } }
        public float InvincibilityRemaining { get { return _invincibleRemaining; } }
        public bool IceSliding { get { return _iceRemaining > 0f; } }
        /// <summary>Séquence d'anneaux boost en cours (FOV + grâce).</summary>
        public bool IsBoostKicking { get { return _boostKickRemaining > 0f; } }

        /// <summary>1 si la fenêtre « Givre proche » est ouverte, sinon 0.</summary>
        public int RecentErrorCount
        {
            get { return _chase.ErrorWindowActive ? 1 : 0; }
        }
        /// <summary>Givre est proche : la prochaine erreur = capture.</summary>
        public bool IsChaserClose { get { return _chase.ErrorWindowActive; } }
        /// <summary>Phase de poursuite (FOLLOW/THREATEN/CATCH_UP/ATTACK/CAPTURE/RECOVER).</summary>
        public ChasePhase ChasePhase { get { return _chase.Phase; } }
        /// <summary>Récupération propre 0..1 pendant la fenêtre proche.</summary>
        public float ChaseRecovery01 { get { return _chase.Recovery01; } }
        /// <summary>Distance cible de Givre selon la phase (ChaserController).</summary>
        public float ChaseTargetGap { get { return _chase.TargetGap; } }
        public float LastStumbleTime { get; private set; }
        public bool IsStumbling { get { return Time.time < _stumbleUntil; } }
        /// <summary>1 au moment du trébuchement, retombe à 0 (proximité poursuivant).</summary>
        public float Stumble01
        {
            get { return Mathf.Clamp01((_stumbleUntil - Time.time) / StumbleSeconds); }
        }

        /// <summary>Dernière correction de voie (rafale du désert, TrackManager).</summary>
        public float LastLaneChangeTime { get; private set; }
        public int LastLaneChangeDirection { get; private set; }

        /// <summary>Désactiver si un rig caméra du bootstrap gère déjà le FOV.</summary>
        public bool ControlCameraFov = true;

        public event Action OnJump;
        public event Action OnLand;
        public event Action<int> OnLaneChanged;
        /// <summary>Trébuchement : nombre d'erreurs récentes après ce choc.</summary>
        public event Action<int> OnStumble;
        /// <summary>Anneau boost franchi (directeur d'événements).</summary>
        public event Action OnBoostRing;
        /// <summary>Crash fatal : cause localisée (capture par le poursuivant).</summary>
        public event Action<string> OnCrash;
        /// <summary>Erreur pardonnée : Givre distancé après course propre.</summary>
        public event Action OnChaserEscaped;
        /// <summary>Une charge de résurrection a annulé la capture.</summary>
        public event Action OnResurrected;

        // ---- Réglages de game feel ----
        private const float Gravity = -34f;
        private const float FallGravityMultiplier = 1.38f;
        private const float JumpVelocity = 12.0f;        // hauteur ~2,12 m, air ~0,66 s
        private const float BootsJumpVelocity = 14.6f;   // super saut ~3,13 m
        private const float SlideSeconds = 0.72f;
        private const float SlamVelocity = -21f;
        private const float InputBufferSeconds = 0.22f;
        private const float CoyoteSeconds = 0.12f;
        private const float GraceAfterStumbleSeconds = 1.35f;
        private const float GraceAfterShieldSeconds = 1.5f;
        private const float GraceAfterReviveSeconds = 2.2f;
        private const float GraceAfterRocketSeconds = 1.1f;
        private const float StumbleSeconds = 0.65f;
        private const float BaseCameraFov = 60f;
        private const float BoostCameraFov = 73f;

        private HeroAnimator _animator;
        private string _lastAnimState;
        private bool _inputWired;
        private bool _dead;
        private bool _shieldVisualActive;

        private float _laneVelocityX;
        private float _verticalVelocity;
        private bool _grounded = true;
        private float _supportHeight;
        private float _coyoteUntil = -1f;
        private float _slideRemaining;
        private float _iceRemaining;
        private float _graceRemaining;
        private float _bootsRemaining;
        private float _scoreX2Remaining;
        private float _shieldRemaining;
        private float _magnetRemaining;
        private float _magnetRadius = 9f;
        private float _sprintRemaining;
        private float _rocketRemaining;
        private float _invincibleRemaining;
        private float _abilityActiveRemaining;
        private float _abilityCooldownTotal;   // cooldown catalogue de la dernière activation (HUD)
        private float _abilityActivatedAt = -99f; // routage du grant compagnon mythique
        private float _boostKickRemaining;
        private float _hoverRemaining;
        private float _jetRemaining;
        private float _jetDuration;
        // V4 véhicules / pouvoirs
        private FrostPowerUpType _groundVehicle = FrostPowerUpType.None;
        private float _groundVehicleRemaining;
        private int _vehicleCharges;
        private FrostPowerUpType _flightVehicle = FrostPowerUpType.JetpackPlane;
        private float _doubleJumpRemaining;
        private float _slowRemaining;
        private bool _slowApplied;
        private float _turboRemaining;
        private int _resurrectionCharges;
        private RunSnapshot _lastSnapshot;
        private readonly RunContinueTracker _continueTracker =
            new RunContinueTracker();
        private const float SlowTimeScale = 0.65f;
        private bool _slideOnLand;
        private float _bufferedJumpUntil = -1f;
        private float _bufferedSlideUntil = -1f;
        private float _peakHeight;
        private float _stumbleUntil = -1f;
        private readonly ChaseRule _chase = new ChaseRule();

        private Camera _camera;
        private GameObject _shieldBubble;
        private Renderer _shieldBubbleRenderer;
        private GameObject _magnetRing;
        private Renderer[] _magnetBeadRenderers;
        private GameObject _rocketFlames;
        private GameObject _hoverboard;
        private GameObject _jetPlane;
        private GameObject _scooterVisual;
        private GameObject _skateVisual;
        private GameObject _motoVisual;
        private GameObject _flyingVehicleVisual;
        private GameObject _jetpackVisual;
        private Transform _jetPropeller;
        private Transform _hoverTrail;
        private Transform _jetFlames;
        private float _visualTime;

        private GameManager GM { get { return GameManager.Instance; } }
        private PowerUpManager PowerUps { get { return PowerUpManager.Ensure(transform.parent); } }
        private HeroDefinition Definition { get { return GameCatalog.Hero(Hero); } }

        /// <summary>Modificateurs du personnage RÉEL sélectionné
        /// (CharacterCatalog via CharacterManager : Elaphe/Arsalan ont
        /// leurs propres valeurs, pas celles du proxy Amira/Niko).
        /// Repli : fiche catalogue du proxy legacy, jamais un struct
        /// à zéro (HeroPowerLogic traite l'absent comme neutre).</summary>
        private CharacterPowerModifiers PowerModifiers
        {
            get
            {
                if (GM != null && GM.Characters != null)
                    return GM.Characters.CurrentModifiers;
                return CharacterCatalog.Get(
                    CharacterCatalog.FromLegacyHero(Hero)).Modifiers;
            }
        }

        // ================= Branchement =================

        private void OnEnable() { TryWireInput(); }

        private void OnDisable()
        {
            InputManager input = InputManager.Instance;
            if (_inputWired && input != null)
            {
                input.OnSwipeLeft -= MoveLeft;
                input.OnSwipeRight -= MoveRight;
                input.OnSwipeUp -= Jump;
                input.OnSwipeDown -= Slide;
                input.OnAbilityPressed -= TryActivateAbility;
            }
            _inputWired = false;
        }

        private void TryWireInput()
        {
            if (_inputWired) return;
            InputManager input = InputManager.Instance;
            if (input == null) return;
            input.OnSwipeLeft += MoveLeft;
            input.OnSwipeRight += MoveRight;
            input.OnSwipeUp += Jump;
            input.OnSwipeDown += Slide;
            input.OnAbilityPressed += TryActivateAbility;
            _inputWired = true;
        }

        /// <summary>Appelé par CharacterManager quand le modèle change.</summary>
        public void SetAnimator(HeroAnimator animator)
        {
            _animator = animator;
            _lastAnimState = null;
            _shieldVisualActive = false;
            if (_animator == null) return;
            _animator.SetGroundHeight(_supportHeight);
            if (GM != null && GM.State == GameState.Playing) PlayAnim("run");
            else if (_dead) PlayAnim("crash", true);
            else PlayAnim("idle");
        }

        public void SetHero(HeroId hero)
        {
            Hero = hero;
        }

        /// <summary>Sol sous le joueur (0, rampe, toit de train) — TrackManager, chaque frame.</summary>
        public void SetSupportHeight(float height)
        {
            _supportHeight = Mathf.Max(0f, height);
            // Pieds collés au support MONTANT (rampe) dès le sous-pas
            // TrackManager qui le calcule : à grand dt (bas FPS, rendu
            // logiciel QA), attendre le TickVertical de la frame
            // suivante laissait les pieds ~1 m sous le toit quand le
            // front du train arrivait -> choc de face au lieu de la
            // montée (échec QA rampe-toit, solMax 0,38).
            if (_grounded && !_dead)
            {
                float target = _supportHeight +
                    (IsHoverboarding ? HoverOffset : 0f);
                if (target > transform.position.y)
                    transform.position = new Vector3(
                        transform.position.x, target, 0f);
            }
        }

        /// <summary>Effet de collecte (hooks HeroAnimator si présents).</summary>
        public void NotifyCollect(Vector3 worldPos, bool big)
        {
            if (_animator != null && big) _animator.PlayCollectBurst(worldPos);
        }

        // ================= Cycle de partie =================

        public void ResetForRun()
        {
            _dead = false;
            CurrentLane = 0;
            _laneVelocityX = 0f;
            _verticalVelocity = 0f;
            _grounded = true;
            _supportHeight = 0f;
            _slideRemaining = 0f;
            _iceRemaining = 0f;
            _graceRemaining = 0f;
            _bootsRemaining = 0f;
            _scoreX2Remaining = 0f;
            _shieldRemaining = 0f;
            _magnetRemaining = 0f;
            _sprintRemaining = 0f;
            _rocketRemaining = 0f;
            _invincibleRemaining = 0f;
            _abilityActiveRemaining = 0f;
            _boostKickRemaining = 0f;
            _hoverRemaining = 0f;
            _jetRemaining = 0f;
            _jetDuration = 0f;
            _groundVehicle = FrostPowerUpType.None;
            _groundVehicleRemaining = 0f;
            _vehicleCharges = 0;
            _flightVehicle = FrostPowerUpType.JetpackPlane;
            _doubleJumpRemaining = 0f;
            _slowRemaining = 0f;
            RestoreTimeScaleIfMine();
            _turboRemaining = 0f;
            _resurrectionCharges = 0;
            _lastSnapshot = default(RunSnapshot);
            _continueTracker.BeginRun();
            AbilityCharge = 0f;
            AbilityCooldownRemaining = 0f;
            _abilityCooldownTotal = 0f;
            _abilityActivatedAt = -99f;
            // Double saut passif (Kai/Arsalan) : repartir plein, même
            // si la course précédente s'est finie en l'air après usage.
            _extraJumpsUsed = 0;
            _slideOnLand = false;
            _bufferedJumpUntil = -1f;
            _bufferedSlideUntil = -1f;
            _chase.BeginRun();
            _stumbleUntil = -1f;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            if (GM != null) GM.SetSprintBoost(false);
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null) powerUps.ResetForRun();
            UpdatePowerVisuals(0f);
        }

        /// <summary>
        /// Reprise après Continuer : restaure l'instantané capturé à la
        /// capture (voie du dernier emplacement, pouvoirs/véhicules actifs,
        /// jauge, charges) ; le score, la distance, le circuit et les
        /// collectés vivent dans GameManager et ne sont pas réinitialisés
        /// par la reprise. Sans instantané (ancien flux), reprise centrée.
        /// Les obstacles proches doivent avoir été dégagés par
        /// TrackManager (ClearObstaclesAhead / PrepareContinueResume).
        /// </summary>
        public void Revive()
        {
            if (_lastSnapshot.Valid)
            {
                RestoreRunSnapshot(_lastSnapshot, _lastSnapshot.Lane);
                return;
            }
            ReviveAt(0);
        }

        /// <summary>Reprise simple sur une voie donnée, grâce de reprise.</summary>
        public void ReviveAt(int lane)
        {
            _dead = false;
            CurrentLane = Mathf.Clamp(lane, -1, 1);
            _verticalVelocity = 0f;
            _grounded = true;
            _supportHeight = 0f;
            _slideRemaining = 0f;
            _hoverRemaining = 0f;
            _jetRemaining = 0f;
            _jetDuration = 0f;
            _groundVehicle = FrostPowerUpType.None;
            _groundVehicleRemaining = 0f;
            _vehicleCharges = 0;
            // Timers PowerUpManager des véhicules éteints aussi :
            // sinon HUD fantôme et re-ramassage prolongé par un
            // restant périmé. (Vol : pas d'API d'extinction côté
            // PowerUpManager, son timer s'éteindra seul sans effet
            // car _jetRemaining vaut 0.)
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null)
            {
                powerUps.NotifyHoverboardConsumed();
                powerUps.NotifyVehicleConsumed(FrostPowerUpType.Scooter);
                powerUps.NotifyVehicleConsumed(FrostPowerUpType.Skate);
                powerUps.NotifyVehicleConsumed(FrostPowerUpType.Moto);
            }
            _graceRemaining = GraceAfterReviveSeconds;
            _extraJumpsUsed = 0;
            _chase.Revive();
            transform.position = new Vector3(
                TrackLayout.LaneX(CurrentLane), 0f, 0f);
            RefreshSpeedBoost();
            PlayAnim("run");
        }

        /// <summary>Stocke des charges de résurrection (plafond = charges
        /// du niveau possédé ; ramasser à nouveau ne dépasse pas le plafond).</summary>
        public void GrantResurrection(int maxCharges)
        {
            int cap = Mathf.Max(1, maxCharges);
            _resurrectionCharges = Mathf.Min(cap, _resurrectionCharges + 1);
        }

        /// <summary>
        /// Fige l'état de course (position, circuit, distance, vitesse,
        /// score, collectés, pouvoirs) avant les effets du crash.
        /// Appelé automatiquement à la capture ; public pour l'UI/tests.
        /// </summary>
        public RunSnapshot CaptureRunSnapshot()
        {
            RunSnapshot snap;
            snap.Valid = true;
            snap.TrackId = GM != null ? (int)GM.CurrentTrack : 0;
            snap.HeroId = (int)Hero;
            snap.Lane = CurrentLane;
            snap.Distance = GM != null ? GM.Distance : 0f;
            snap.ProgressionSpeed = GM != null ? GM.ProgressionSpeed : 0f;
            snap.Score = GM != null ? GM.Score : 0;
            snap.RunGifts = GM != null ? GM.RunGifts : 0;
            snap.RunStars = GM != null ? GM.RunStars : 0;
            snap.RunNearMisses = GM != null ? GM.RunNearMisses : 0;
            snap.ComboMultiplier = GM != null ? GM.ComboMultiplier : 1;
            snap.AbilityCharge = AbilityCharge;
            snap.ResurrectionCharges = _resurrectionCharges;
            snap.GroundVehicleType = IsGroundVehicleActive
                ? (int)_groundVehicle : 0;
            snap.FlightVehicleType = IsJetFlying ? (int)_flightVehicle : 0;
            snap.VehicleCharges = _vehicleCharges;
            snap.ShieldAbilityRemaining = _shieldRemaining;
            snap.SprintRemaining = _sprintRemaining;
            snap.PowerUpRemaining =
                new float[PowerUpManager.TypeSlotCount];
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null)
                powerUps.CaptureRemaining(snap.PowerUpRemaining);
            // Aimant de CAPACITÉ (Zia) : son timer vit côté joueur,
            // pas dans PowerUpManager — sans ceci il était perdu à
            // la reprise Continuer alors que bouclier/sprint de
            // capacité, eux, sont restaurés. Encodé dans le slot
            // aimant de l'instantané (max des deux sources).
            int magnetSlot = (int)FrostPowerUpType.Magnet;
            if (magnetSlot < snap.PowerUpRemaining.Length)
                snap.PowerUpRemaining[magnetSlot] = Mathf.Max(
                    snap.PowerUpRemaining[magnetSlot], _magnetRemaining);
            _lastSnapshot = snap;
            return snap;
        }

        /// <summary>
        /// Restaure un instantané sur la voie de reprise choisie
        /// (TrackManager.PrepareContinueResume) : pouvoirs et véhicules
        /// actifs repartent avec leur temps restant, fenêtre Givre
        /// refermée, grâce de reprise. Ne touche ni score ni distance
        /// (GameManager les a conservés ; vérifier avec
        /// ContinueResume.ValidateResume côté intégrateur si besoin).
        /// </summary>
        public void RestoreRunSnapshot(RunSnapshot snap, int resumeLane)
        {
            _dead = false;
            CurrentLane = Mathf.Clamp(resumeLane, -1, 1);
            _laneVelocityX = 0f;
            _verticalVelocity = 0f;
            _grounded = true;
            _supportHeight = 0f;
            _slideRemaining = 0f;
            _slideOnLand = false;
            AbilityCharge = Mathf.Clamp01(snap.AbilityCharge);
            _resurrectionCharges = Mathf.Max(0, snap.ResurrectionCharges);
            _shieldRemaining = Mathf.Max(0f, snap.ShieldAbilityRemaining);
            _sprintRemaining = Mathf.Max(0f, snap.SprintRemaining);

            float[] rem = snap.PowerUpRemaining;
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null && rem != null)
                powerUps.RestoreRemaining(rem);
            _magnetRemaining = RemainingOf(rem, FrostPowerUpType.Magnet);
            if (_magnetRemaining > 0f)
                _magnetRadius = HeroPowerLogic.MagnetRadius(
                    PowerModifiers, 9f);
            _bootsRemaining = RemainingOf(rem, FrostPowerUpType.SuperJump);
            _scoreX2Remaining = RemainingOf(rem, FrostPowerUpType.ScoreX2);
            _invincibleRemaining =
                RemainingOf(rem, FrostPowerUpType.Invincibility);
            _rocketRemaining =
                RemainingOf(rem, FrostPowerUpType.ChristmasRocket);
            _hoverRemaining = RemainingOf(rem, FrostPowerUpType.Hoverboard);
            _doubleJumpRemaining =
                RemainingOf(rem, FrostPowerUpType.DoubleJump);
            _slowRemaining = RemainingOf(rem, FrostPowerUpType.SlowTime);
            _turboRemaining = RemainingOf(rem, FrostPowerUpType.Turbo);

            // Véhicule au sol restauré avec ses charges restantes.
            _groundVehicle = (FrostPowerUpType)snap.GroundVehicleType;
            _groundVehicleRemaining = _groundVehicle != FrostPowerUpType.None
                ? RemainingOf(rem, _groundVehicle) : 0f;
            if (_groundVehicleRemaining <= 0f)
                _groundVehicle = FrostPowerUpType.None;
            _vehicleCharges = _groundVehicle != FrostPowerUpType.None
                ? Mathf.Max(1, snap.VehicleCharges) : 0;

            // Vol restauré (mini-avion / jetpack / véhicule volant).
            _flightVehicle = snap.FlightVehicleType != 0
                ? (FrostPowerUpType)snap.FlightVehicleType
                : FrostPowerUpType.JetpackPlane;
            _jetRemaining = RemainingOf(rem, _flightVehicle);
            _jetDuration = _jetRemaining > 0f
                ? Mathf.Max(_jetRemaining,
                    PowerUpManager.DefaultDuration(_flightVehicle))
                : 0f;
            if (_jetRemaining > 0f) _grounded = false;

            _extraJumpsUsed = 0;
            _graceRemaining = Mathf.Max(_graceRemaining,
                ContinuePolicy.ResumeGraceSeconds);
            _chase.Revive();
            transform.position = new Vector3(
                TrackLayout.LaneX(CurrentLane),
                _jetRemaining > 0f ? CruiseHeight() : 0f, 0f);
            transform.rotation = Quaternion.identity;
            // Instantané consommé : une prochaine capture en prendra un
            // nouveau, jamais de restauration d'un état périmé.
            _lastSnapshot.Valid = false;
            RefreshSpeedBoost();
            UpdatePowerVisuals(0f);
            PlayAnim(_jetRemaining > 0f ? "jet"
                : (IsGroundVehicleActive || IsHoverboarding)
                    ? "hover" : "run", true);
        }

        private static float RemainingOf(float[] remaining,
            FrostPowerUpType type)
        {
            if (remaining == null) return 0f;
            int i = (int)type;
            return i >= 0 && i < remaining.Length
                ? Mathf.Max(0f, remaining[i]) : 0f;
        }

        /// <summary>Hauteur de croisière selon le véhicule volant actif.</summary>
        private float CruiseHeight()
        {
            return _flightVehicle == FrostPowerUpType.FlyingVehicle
                ? 3.10f : JetCruiseHeight;
        }

        /// <summary>Restaure le temps réel si le ralenti appliqué est le
        /// nôtre (ne touche jamais au ralenti de capture de Givre, 0,45).</summary>
        private void RestoreTimeScaleIfMine()
        {
            if (!_slowApplied) return;
            _slowApplied = false;
            if (Mathf.Abs(Time.timeScale - SlowTimeScale) < 0.01f)
                Time.timeScale = 1f;
        }

        public void Crash()
        {
            if (_dead) { PlayAnim("crash", true); return; }
            // Instantané avant tout effacement (si la capture fatale ne
            // l'a pas déjà pris) : la reprise Continuer restaure l'état.
            if (!_lastSnapshot.Valid) CaptureRunSnapshot();
            _dead = true;
            _slideRemaining = 0f;
            if (GM != null) GM.SetSprintBoost(false);
            _sprintRemaining = 0f;
            _rocketRemaining = 0f;
            _hoverRemaining = 0f;
            _jetRemaining = 0f;
            _jetDuration = 0f;
            _groundVehicle = FrostPowerUpType.None;
            _groundVehicleRemaining = 0f;
            _vehicleCharges = 0;
            _doubleJumpRemaining = 0f;
            _turboRemaining = 0f;
            _slowRemaining = 0f;
            RestoreTimeScaleIfMine();
            PlayAnim("crash", true);
            UpdatePowerVisuals(0f);
        }

        public void Celebrate()
        {
            PlayAnim("celebrate", true);
        }

        public void PlayIdlePreview()
        {
            if (!_dead) PlayAnim("idle");
        }

        public void SetPausedVisual(bool paused)
        {
            if (_animator != null)
                _animator.SetSpeedFactor(paused ? 0f : CurrentSpeedFactor());
        }

        // ================= Actions =================

        private bool CanAct
        {
            get { return !_dead && GM != null && GM.State == GameState.Playing; }
        }

        public void MoveLeft() { ChangeLane(-1); }
        public void MoveRight() { ChangeLane(1); }

        private void ChangeLane(int direction)
        {
            if (!CanAct) return;
            int next = Mathf.Clamp(CurrentLane + direction, -1, 1);
            if (next == CurrentLane) return;
            CurrentLane = next;
            LastLaneChangeTime = Time.time;
            LastLaneChangeDirection = direction;
            PlaySfx("lane", direction > 0 ? 1.06f : 0.94f);
            if (_animator != null) _animator.PlayLaneChange(direction);
            if (OnLaneChanged != null) OnLaneChanged.Invoke(CurrentLane);
        }

        /// <summary>Rafale du désert : poussée forcée d'une voie (TrackManager).</summary>
        public void PushLane(int direction)
        {
            if (_dead) return;
            int next = Mathf.Clamp(CurrentLane + direction, -1, 1);
            if (next == CurrentLane)
            {
                RegisterStumbleVisual();
                return;
            }
            CurrentLane = next;
            PlaySfx("lane", 0.8f);
            if (_animator != null) _animator.PlayLaneChange(direction);
            if (OnLaneChanged != null) OnLaneChanged.Invoke(CurrentLane);
        }

        private int _extraJumpsUsed;

        public void Jump()
        {
            if (!CanAct || IsJetFlying) return;
            if (_grounded || Time.time <= _coyoteUntil) DoJump();
            else if (_extraJumpsUsed < ExtraJumpsAvailable())
            {
                // Kai : double saut passif (modificateur personnage).
                _extraJumpsUsed++;
                DoJump();
                if (_animator != null) _animator.PlayLandBurst(0.6f);
            }
            else _bufferedJumpUntil = Time.time + InputBufferSeconds;
        }

        private int ExtraJumpsAvailable()
        {
            // Passif personnage (Kai/Arsalan : ExtraJumps catalogue = 1)
            // + V4 : pouvoir double saut + skate (double saut en ride).
            return HeroPowerLogic.ExtraJumps(PowerModifiers,
                _doubleJumpRemaining > 0f,
                IsGroundVehicleActive &&
                    _groundVehicle == FrostPowerUpType.Skate);
        }

        private void DoJump()
        {
            _slideRemaining = 0f;
            _slideOnLand = false;
            _bufferedJumpUntil = -1f;
            _grounded = false;
            _coyoteUntil = -1f;
            // Vélocité catalogue du personnage réel (Elaphe x1,04,
            // Arsalan x1,08) appliquée au saut et au super saut bottes.
            _verticalVelocity = HeroPowerLogic.JumpVelocity(
                BootsRemaining > 0f ? BootsJumpVelocity : JumpVelocity,
                PowerModifiers);
            _peakHeight = transform.position.y;
            if (!IsHoverboarding) PlayAnim("jump", true);
            PlaySfx("jump");
            if (GM != null) GM.RegisterJump();
            if (OnJump != null) OnJump.Invoke();
        }

        public void Slide()
        {
            // Pas de glissade en vol ni sur hoverboard (planche
            // volante : esquive par les voies / le saut). Véhicule au
            // sol (trottinette/skate/moto) : glissade LIBRE, comme le
            // promet le catalogue (« saut et glissade libres ») —
            // avant, une arche en trottinette coûtait forcément la
            // charge du véhicule ou un changement de voie.
            if (!CanAct || IsJetFlying || IsHoverboarding) return;
            if (!_grounded)
            {
                // Chute rapide + glissade à l'atterrissage (bufferisée).
                _verticalVelocity = Mathf.Min(_verticalVelocity, SlamVelocity);
                _slideOnLand = true;
                _bufferedSlideUntil = Time.time + InputBufferSeconds + 0.35f;
                return;
            }
            StartSlide();
        }

        private void StartSlide()
        {
            _slideRemaining = SlideSeconds;
            _bufferedSlideUntil = -1f;
            PlayAnim("slide", true);
            PlaySfx("slide");
        }

        /// <summary>Rampe libre franchie : impulsion automatique, sans crash.</summary>
        public void LaunchFromRamp()
        {
            if (_dead) return;
            _slideRemaining = 0f;
            _grounded = false;
            _verticalVelocity = HeroPowerLogic.JumpVelocity(
                JumpVelocity * 1.18f, PowerModifiers);
            _peakHeight = transform.position.y;
            PlayAnim("jump", true);
            PlaySfx("jump", 1.25f);
        }

        /// <summary>Trébuchement visuel seul (rafale, ancien API).</summary>
        public void Stumble()
        {
            if (_dead) return;
            RegisterStumbleVisual();
        }

        private void RegisterStumbleVisual()
        {
            _stumbleUntil = Time.time + StumbleSeconds;
            LastStumbleTime = Time.time;
            PlayAnim("stumble", true);
        }

        /// <summary>
        /// Anneau boost franchi : coup de FOV + courte invincibilité qui
        /// couvre l'accélération (la génération est validée à la vitesse de
        /// progression ; le boost ne doit jamais rendre une rangée injuste).
        /// L'accélération elle-même vient de GameManager.ApplyNeonBoost.
        /// </summary>
        public void ApplyBoostKick(float seconds)
        {
            if (_dead) return;
            _boostKickRemaining = Mathf.Max(_boostKickRemaining, seconds);
            _invincibleRemaining = Mathf.Max(_invincibleRemaining, 0.9f);
            PlaySfx("combo", 1.3f);
            Haptics.Tick();
            if (OnBoostRing != null) OnBoostRing.Invoke();
        }

        /// <summary>Plaque de glace franchie : les voies glissent un moment.</summary>
        public void SetIceSliding(float seconds)
        {
            _iceRemaining = Mathf.Max(_iceRemaining, seconds);
        }

        // ================= Chocs / erreurs =================

        /// <summary>
        /// Point d'entrée unique des collisions (TrackManager, AABB
        /// balayée de CollisionLogic). La décision est pure
        /// (CollisionLogic.Decide) ; ici on applique les effets :
        ///  - cassable détruit/traversé en grâce : aucun effet ;
        ///  - bouclier/hoverboard : consommé, erreur comptée (Givre
        ///    proche), éjection si solide ;
        ///  - trébuchement : erreur comptée, Givre proche, grâce courte ;
        ///  - fatal : capture (mur/train de face, ou 2e erreur pendant
        ///    que Givre est proche).
        /// safeLane = voie d'éjection choisie par TrackManager (-2 si
        /// aucune) ; l'éjection est appliquée ici pour sortir le héros
        /// du volume solide (il ne traverse plus jamais un train).
        /// </summary>
        public HitOutcome RegisterHit(ObstacleKind kind, ContactKind contact,
            string cause, int safeLane,
            float obstacleCenterX = float.NaN, float obstacleHalfWidth = 0f)
        {
            if (_dead) return HitOutcome.Fatal;

            CollisionPlayerState state;
            state.Sprinting = IsSprinting;
            state.Rocketing = IsRocketing;
            state.Invincible = HasInvincibility;
            state.Grace = _graceRemaining > 0f;
            state.Shield = HasShield;
            // Protection véhicule : hoverboard ou véhicule au sol V4
            // (trottinette/skate/moto encaissent un crash, voir catalogue).
            state.Hoverboard = IsHoverboarding || IsGroundVehicleActive;
            state.ErrorWindow = _chase.ErrorWindowActive;
            state.SafeLaneAvailable = safeLane >= -1 && safeLane <= 1;
            // Vol actif (avion/jetpack/véhicule volant) : décision
            // dédiée — décollage/atterrissage sans erreur ni capture
            // ni charge consommée (voir CollisionLogic.DecideFlying).
            // Avant, atterrir sur le front d'un train pendant la
            // descente de l'avion = capture, pouvoir actif compris.
            CollisionDecision decision = IsJetFlying
                ? CollisionLogic.DecideFlying(kind,
                    state.SafeLaneAvailable)
                : CollisionLogic.Decide(kind, contact, state);
            Debug.Log("[Hit] " + kind + " " + contact + " -> " +
                decision.Verdict + " lane=" + CurrentLane +
                " x=" + transform.position.x.ToString("F2") +
                " pieds=" + transform.position.y.ToString("F2") +
                " support=" + _supportHeight.ToString("F2") +
                " shield=" + state.Shield + " hover=" + state.Hoverboard +
                " grace=" + state.Grace + " fenetre=" + state.ErrorWindow);

            if (decision.NeedsEject && state.SafeLaneAvailable)
                EjectToLane(safeLane, obstacleCenterX, obstacleHalfWidth);

            switch (decision.Verdict)
            {
                case CollisionVerdict.Smashed:
                    return HitOutcome.Smashed;
                case CollisionVerdict.PassedGrace:
                    return HitOutcome.PassedGrace;
                case CollisionVerdict.EjectedGrace:
                    RegisterStumbleVisual();
                    Haptics.Thud();
                    return HitOutcome.Ejected;
                case CollisionVerdict.HoverAbsorbed:
                    if (!IsHoverboarding && IsGroundVehicleActive)
                    {
                        // Véhicule au sol : consomme une charge. La moto
                        // niveau 3+ en a deux et continue de rouler.
                        _vehicleCharges--;
                        if (_vehicleCharges > 0)
                        {
                            _graceRemaining = Mathf.Max(_graceRemaining,
                                GraceAfterShieldSeconds);
                            RegisterCountedError(absorbed: true);
                            RegisterStumbleVisual();
                            if (_animator != null) _animator.PlayShieldBreak();
                            PlaySfx("shieldbreak", 0.9f);
                            Haptics.Thud();
                            if (GM != null)
                                GM.EmitPhrase(GM.Language == "en"
                                    ? "Vehicle armor held! Givre is close!"
                                    : "Le véhicule a tenu ! Givre est proche !");
                            UpdatePowerVisuals(0f);
                            return HitOutcome.ShieldAbsorbed;
                        }
                        PowerUps.NotifyVehicleConsumed(_groundVehicle);
                        _groundVehicle = FrostPowerUpType.None;
                        _groundVehicleRemaining = 0f;
                    }
                    else
                    {
                        PowerUps.NotifyHoverboardConsumed();
                        _hoverRemaining = 0f;
                    }
                    _graceRemaining = Mathf.Max(_graceRemaining,
                        GraceAfterShieldSeconds);
                    RegisterCountedError(absorbed: true);
                    RegisterStumbleVisual();
                    if (_animator != null) _animator.PlayShieldBreak();
                    PlaySfx("shieldbreak", 0.9f);
                    Haptics.Thud();
                    if (GM != null)
                        GM.EmitPhrase(GM.Language == "en"
                            ? "Hoverboard saved you! Givre is close!"
                            : "L'hoverboard t'a sauvé ! Givre est proche !");
                    RefreshSpeedBoost();
                    UpdatePowerVisuals(0f);
                    return HitOutcome.ShieldAbsorbed;
                case CollisionVerdict.ShieldAbsorbed:
                    ConsumeShield(); // grâce + visuel + notification GM
                    RegisterCountedError(absorbed: true);
                    Haptics.Thud();
                    if (GM != null)
                        GM.EmitPhrase(GM.Language == "en"
                            ? "Shield broken! Givre is close!"
                            : "Bouclier brisé ! Givre est proche !");
                    return HitOutcome.ShieldAbsorbed;
                case CollisionVerdict.FatalCapture:
                    // Résurrection V4 : une charge stockée annule la
                    // capture (obstacles proches dégagés, fenêtre Givre
                    // refermée, grâce). Ne compte pas comme continuation
                    // payante et ne déclenche aucun achat.
                    if (_resurrectionCharges > 0)
                    {
                        _resurrectionCharges--;
                        if (GM != null && GM.Track != null)
                            GM.Track.ClearObstaclesAhead(30f);
                        _graceRemaining = Mathf.Max(_graceRemaining, 2.5f);
                        _chase.Revive();
                        RegisterStumbleVisual();
                        PlaySfx("powerup", 1.2f);
                        Haptics.Thud();
                        if (GM != null)
                            GM.EmitPhrase(GM.Language == "en"
                                ? "Resurrection! You are back!"
                                : "Résurrection ! Tu repars !");
                        if (OnResurrected != null) OnResurrected.Invoke();
                        UpdatePowerVisuals(0f);
                        return HitOutcome.ShieldAbsorbed;
                    }
                    // Instantané de reprise avant les effets du crash.
                    CaptureRunSnapshot();
                    // Tout verdict fatal = état capture, quel que soit le
                    // chemin (face, 2e erreur, rampe, sans voie sûre) :
                    // jamais de FatalCapture sans capture (revue C4).
                    _chase.RegisterFatal();
                    RegisterStumbleVisual();
                    PlaySfx("crash", 0.9f);
                    Haptics.Thud();
                    if (OnCrash != null) OnCrash.Invoke(cause);
                    return HitOutcome.Fatal;
                default: // Stumbled
                    RegisterCountedError();
                    RegisterStumbleVisual();
                    _graceRemaining = GraceAfterStumbleSeconds;
                    _slideRemaining = 0f;
                    PlaySfx("crash", 1.25f);
                    Haptics.Thud();
                    if (GM != null)
                        GM.EmitPhrase(GM.Language == "en"
                            ? "Ouch! Givre is close — run clean!"
                            : "Aïe ! Givre est proche — cours proprement !");
                    return decision.NeedsEject
                        ? HitOutcome.Ejected : HitOutcome.Stumbled;
            }
        }

        /// <summary>
        /// Ancien API (PlaytestDirector) : choc générique non fatal.
        /// heavy = mur de face (fatal), sinon barrière (trébuchement).
        /// </summary>
        public HitOutcome RegisterHit(bool heavy, string cause)
        {
            return RegisterHit(
                heavy ? ObstacleKind.IceWall : ObstacleKind.JumpBarrier,
                ContactKind.Front, cause, -2);
        }

        /// <summary>
        /// Erreur comptée : ouvre la fenêtre « Givre proche » et prévient
        /// le poursuivant (OnStumble(1)). La 2e erreur est interceptée
        /// avant par CollisionLogic.Decide (FatalCapture).
        /// </summary>
        private void RegisterCountedError(bool absorbed = false)
        {
            if (absorbed)
            {
                // Bouclier/hoverboard : fenêtre relancée, jamais capture.
                _chase.RegisterAbsorbedError();
            }
            else if (_chase.RegisterError())
            {
                // Filet de sécurité : une erreur comptée qui capture doit
                // toujours produire le game over, jamais un état fantôme.
                if (OnCrash != null) OnCrash.Invoke("capture");
                return;
            }
            if (OnStumble != null) OnStumble.Invoke(1);
        }

        /// <summary>
        /// Push-out positionnel hors d'un volume solide (revue C3) :
        /// garantit que le héros n'est jamais DANS un train/mur, même
        /// après un swipe immédiat vers le solide pendant le verrou de
        /// contact ou la grâce. Sortie par le flanc le plus proche.
        /// </summary>
        public void PushOutOfSolid(float centerX, float halfWidth)
        {
            if (_dead) return;
            // Sortie positionnelle immédiate par le flanc qui reste sur
            // la piste (CollisionLogic.PushOutX) : pour un train de voie
            // de bord, l'ancien clamp laissait le héros DANS le volume.
            float targetX = CollisionLogic.PushOutX(transform.position.x,
                centerX, halfWidth, TrackLayout.LaneWidth);
            float side = targetX >= centerX ? 1f : -1f;
            transform.position = new Vector3(targetX,
                transform.position.y, 0f);
            _laneVelocityX = side * 4.5f;
            int lane = Mathf.Clamp(Mathf.RoundToInt(
                targetX / TrackLayout.LaneWidth), -1, 1);
            if (lane != CurrentLane)
            {
                CurrentLane = lane;
                if (OnLaneChanged != null) OnLaneChanged.Invoke(CurrentLane);
            }
        }

        /// <summary>
        /// Éjection latérale hors d'un volume solide (flanc de train,
        /// choc absorbé de face) : voie cible + impulsion, le ressort
        /// de voie termine le déplacement. Jamais de traversée.
        /// </summary>
        public void EjectToLane(int lane,
            float obstacleCenterX = float.NaN, float obstacleHalfWidth = 0f)
        {
            lane = Mathf.Clamp(lane, -1, 1);
            int direction = lane > CurrentLane ? 1
                : (lane < CurrentLane ? -1
                    : (transform.position.x >= TrackLayout.LaneX(lane) ? 1 : -1));
            // Avec la boîte du solide, la direction est celle de la voie
            // d'éjection PAR RAPPORT AU SOLIDE (pas à la voie courante) :
            // héros déjà en voie cible mais encore dans l'emprise du
            // train voisin, le flanc de sortie est côté voie cible.
            if (obstacleHalfWidth > 0f && !float.IsNaN(obstacleCenterX))
                direction = TrackLayout.LaneX(lane) >= obstacleCenterX
                    ? 1 : -1;
            // Sortie POSITIONNELLE immédiate (revues C3/M1) : si le
            // héros est encore dans l'emprise latérale du solide, on le
            // pose sur le flanc côté voie d'éjection avant que le
            // ressort de voie ne prenne le relais. L'ancien code ne
            // changeait que la voie cible : le héros animait sa sortie
            // À TRAVERS le train, dedans pendant ~0,25 s.
            if (obstacleHalfWidth > 0f && !float.IsNaN(obstacleCenterX))
            {
                float clearance = obstacleHalfWidth +
                    CollisionLogic.PlayerHalfWidth + 0.04f;
                float flankX = obstacleCenterX + direction * clearance;
                float x = transform.position.x;
                bool insideSpan = Mathf.Abs(x - obstacleCenterX) < clearance;
                bool wrongSide = (x - obstacleCenterX) * direction < 0f;
                if (insideSpan || wrongSide)
                {
                    float bound = TrackLayout.LaneWidth * 1.35f;
                    transform.position = new Vector3(
                        Mathf.Clamp(flankX, -bound, bound),
                        transform.position.y, 0f);
                }
            }
            CurrentLane = lane;
            _laneVelocityX = direction * 7.5f;
            LastLaneChangeTime = Time.time;
            LastLaneChangeDirection = direction;
            if (_animator != null) _animator.PlayLaneChange(direction);
            if (OnLaneChanged != null) OnLaneChanged.Invoke(CurrentLane);
        }

        /// <summary>
        /// Bonus/frôlement pendant la fenêtre proche : aucun effet sur
        /// le temps de récupération (règle Mustapha, revue M6 : 7 s
        /// propres, sans accélération). API conservée pour les
        /// appelants (ChaserController), volontairement neutre.
        /// </summary>
        public void NotifyRecoveryBoost(float seconds)
        {
            _chase.BoostRecovery(seconds);
        }

        // ================= Capacité spéciale (pouvoirs héros) =================

        public void AddAbilityCharge(float amount)
        {
            if (AbilityCooldownRemaining > 0f || _abilityActiveRemaining > 0f) return;
            AbilityCharge = Mathf.Clamp01(AbilityCharge + amount);
        }

        public void TryActivateAbility()
        {
            if (!CanAct || !IsAbilityReady) return;

            HeroDefinition def = Definition;
            // Valeurs du personnage RÉEL (CharacterCatalog), pas du
            // proxy legacy : Elaphe dash 4 s / cooldown 4 s, Arsalan
            // bouclier 8 s d'activation (timer charge 14 s) / cd 4 s.
            // Repli legacy + bornes anti-abus : HeroPowerLogic.
            CharacterPowerModifiers mods = PowerModifiers;
            float duration = HeroPowerLogic.AbilityDuration(
                mods, def.AbilityDuration);
            AbilityCharge = 0f;
            _abilityCooldownTotal = HeroPowerLogic.AbilityCooldown(
                mods, def.AbilityCooldown);
            AbilityCooldownRemaining = _abilityCooldownTotal;
            _abilityActivatedAt = Time.time;

            switch (def.Ability)
            {
                case AbilityType.IceShield: // Niko / Arsalan (comète)
                    // Timer de charge = ShieldDuration catalogue
                    // (Arsalan 14 s, Niko 8 s) ; la jauge ne recharge
                    // qu'après la durée d'activation (anti-abus).
                    _shieldRemaining = Mathf.Max(_shieldRemaining,
                        HeroPowerLogic.ShieldTimer(mods, def.AbilityDuration));
                    _abilityActiveRemaining = duration;
                    if (_animator != null) _animator.PlayShieldPulse();
                    break;
                case AbilityType.Magnet: // Zia
                    _magnetRemaining = Mathf.Max(_magnetRemaining, duration);
                    _magnetRadius = HeroPowerLogic.MagnetRadius(mods, 9f);
                    _abilityActiveRemaining = duration;
                    break;
                case AbilityType.Grapple: // Kai : récompenses à courte distance
                    _abilityActiveRemaining = 0f;
                    int collected = 0;
                    if (GM != null && GM.Track != null)
                        collected = GM.Track.CollectAllVisible();
                    PlaySfx("powerup", collected > 0 ? 1.2f : 0.9f);
                    break;
                case AbilityType.Sprint: // Amira / Elaphe dash étoilé :
                    // détruit les cassables (jamais mur/train/wagon,
                    // CollisionLogic.Decide garde les solides réels).
                    _sprintRemaining = duration;
                    _abilityActiveRemaining = duration;
                    if (GM != null) GM.SetSprintBoost(true);
                    PlaySfx("combo", 1.1f);
                    break;
            }

            if (def.Ability != AbilityType.Grapple && def.Ability != AbilityType.Sprint)
                PlaySfx("powerup");
            if (GM != null) GM.NotifyAbilityActivated(def.Ability);
            UpdatePowerVisuals(0f);
        }

        // ================= Power-ups ramassés =================

        /// <summary>Ancien API (GameManager.CollectItem) : délègue au PowerUpManager.
        /// Exception MYTHIQUE : le grant compagnon déclenché par
        /// CharacterManager dans la foulée de l'activation (aimant
        /// d'Elaphe, 2e charge d'Arsalan) n'est pas un ramassage : il
        /// part en activation silencieuse (pas de phrase/son de
        /// power-up) aux durées catalogue (9 s / 14 s), sans les
        /// bonus d'amélioration boutique. Un vrai ramassage du même
        /// type hors de cette fenêtre garde le chemin normal.</summary>
        public void ApplyPowerUp(PowerUpType type)
        {
            FrostPowerUpType frost = PowerUpManager.FromLegacy(type);
            if (frost == FrostPowerUpType.None) return;
            MythicCompanion grant = frost == FrostPowerUpType.Magnet
                ? MythicCompanion.Magnet
                : frost == FrostPowerUpType.IceShield
                    ? MythicCompanion.Shield : MythicCompanion.None;
            if (HeroPowerLogic.IsCompanionGrant(SelectedCharacterId, grant)
                && Time.time - _abilityActivatedAt <= 0.5f)
            {
                PowerUps.ActivateSilent(frost,
                    HeroPowerLogic.CompanionDuration(PowerModifiers, grant));
                return;
            }
            PowerUps.Activate(frost);
        }

        /// <summary>Effet physique d'un power-up (appelé par PowerUpManager).</summary>
        internal void ApplyPowerUpEffect(FrostPowerUpType type, float duration)
        {
            switch (type)
            {
                case FrostPowerUpType.Magnet:
                    _magnetRemaining = Mathf.Max(_magnetRemaining, duration);
                    // Rayon catalogue du héros réel, y compris pendant
                    // le dash d'Elaphe (9) : avant, le rayon restait
                    // celui d'un effet précédent pendant l'activation.
                    _magnetRadius = HeroPowerLogic.MagnetRadius(
                        PowerModifiers, 9f);
                    break;
                case FrostPowerUpType.IceShield:
                    // Le timer vit dans PowerUpManager (consommation notifiée).
                    if (_animator != null) _animator.PlayShieldPulse();
                    break;
                case FrostPowerUpType.SuperJump:
                    _bootsRemaining = Mathf.Max(_bootsRemaining, duration);
                    break;
                case FrostPowerUpType.ChristmasRocket:
                    _rocketRemaining = duration;
                    if (GM != null) GM.SetSprintBoost(true);
                    Haptics.Tick();
                    break;
                case FrostPowerUpType.ScoreX2:
                    _scoreX2Remaining = Mathf.Max(_scoreX2Remaining, duration);
                    break;
                case FrostPowerUpType.Invincibility:
                    _invincibleRemaining = Mathf.Max(_invincibleRemaining, duration);
                    break;
                case FrostPowerUpType.Hoverboard:
                    _hoverRemaining = Mathf.Max(_hoverRemaining, duration);
                    _slideRemaining = 0f;
                    _slideOnLand = false;
                    if (_grounded)
                        transform.position = new Vector3(transform.position.x,
                            _supportHeight + HoverOffset, 0f);
                    RefreshSpeedBoost();
                    Haptics.Tick();
                    if (_animator != null)
                    {
                        _animator.SetExpression(HeroExpression.Joy, 1.6f);
                        _animator.PlayCollectBurst(transform.position + Vector3.up * 0.7f);
                    }
                    PlayAnim("hover", true);
                    break;
                case FrostPowerUpType.FlyingVehicle:
                case FrostPowerUpType.Jetpack:
                case FrostPowerUpType.JetpackPlane:
                    _flightVehicle = type;
                    // Re-ramassage en vol (revue M5) : prolonger sans
                    // réinitialiser la phase, sinon le facteur de
                    // décollage repart de 0 et l'avion plonge au sol.
                    if (_jetRemaining > 0f && _jetDuration > 0f)
                    {
                        float elapsed = Mathf.Max(0f,
                            _jetDuration - _jetRemaining);
                        float total;
                        _jetRemaining = CollisionLogic.JetTimerRefresh(
                            elapsed, _jetRemaining, duration, out total);
                        _jetDuration = Mathf.Max(0.1f, total);
                    }
                    else
                    {
                        _jetRemaining = duration;
                        _jetDuration = Mathf.Max(0.1f, duration);
                    }
                    _slideRemaining = 0f;
                    _slideOnLand = false;
                    _grounded = false;
                    RefreshSpeedBoost();
                    Haptics.Tick();
                    if (_animator != null)
                    {
                        _animator.SetExpression(HeroExpression.Joy, 1.8f);
                        _animator.PlayCollectBurst(transform.position + Vector3.up * 0.9f);
                    }
                    PlayAnim("jet", true);
                    break;
                case FrostPowerUpType.Scooter:
                case FrostPowerUpType.Skate:
                case FrostPowerUpType.Moto:
                    // Véhicule au sol V4 : remplace le véhicule courant
                    // (son timer boutique/HUD est éteint proprement).
                    // Changement de type : le timer joueur repart sur
                    // la durée du NOUVEAU véhicule (celle du
                    // PowerUpManager) — avant, Max(ancien restant,
                    // nouvelle durée) affichait un restant long mais
                    // l'expiration PowerUpManager coupait le véhicule
                    // plus tôt, sans rapport avec le HUD.
                    bool sameVehicle = IsGroundVehicleActive &&
                        _groundVehicle == type;
                    if (IsGroundVehicleActive && !sameVehicle)
                        PowerUps.NotifyVehicleConsumed(_groundVehicle);
                    _groundVehicle = type;
                    _groundVehicleRemaining = sameVehicle
                        ? Mathf.Max(_groundVehicleRemaining, duration)
                        : duration;
                    _vehicleCharges = PowerUpManager.UpgradedUses(type);
                    _slideRemaining = 0f;
                    _slideOnLand = false;
                    RefreshSpeedBoost();
                    Haptics.Tick();
                    if (_animator != null)
                    {
                        _animator.SetExpression(HeroExpression.Joy, 1.6f);
                        _animator.PlayCollectBurst(
                            transform.position + Vector3.up * 0.7f);
                    }
                    PlayAnim("hover", true);
                    break;
                case FrostPowerUpType.DoubleJump:
                    _doubleJumpRemaining =
                        Mathf.Max(_doubleJumpRemaining, duration);
                    break;
                case FrostPowerUpType.SlowTime:
                    // Durée en secondes réelles (voir TickSlowTime).
                    _slowRemaining = Mathf.Max(_slowRemaining, duration);
                    break;
                case FrostPowerUpType.Turbo:
                    _turboRemaining = Mathf.Max(_turboRemaining, duration);
                    // Protection sur TOUTE la rafale (catalogue :
                    // Turbo + Protection) : avant, 1,0 s fixe laissait
                    // la fin du turbo — amélioré jusqu'à ~2,8 s — à
                    // pleine vitesse sans protection, trébuchement
                    // garanti sur la rangée suivante.
                    _invincibleRemaining =
                        Mathf.Max(_invincibleRemaining, duration);
                    _boostKickRemaining =
                        Mathf.Max(_boostKickRemaining, 0.8f);
                    RefreshSpeedBoost();
                    Haptics.Tick();
                    break;
                case FrostPowerUpType.Resurrection:
                    // Charge stockée par PowerUpManager.Activate.
                    break;
            }
            UpdatePowerVisuals(0f);
        }

        /// <summary>Fin d'un power-up (appelé par PowerUpManager).
        /// Le timer JOUEUR est la source de vérité de la fin d'effet
        /// (grâce d'atterrissage, descente avion) : si le timer
        /// PowerUpManager expire nettement avant lui — changement de
        /// véhicule volant en plein vol, restants désynchronisés —
        /// on ne coupe RIEN ici, TickTimers terminera proprement à
        /// 0. Avant, l'avion pouvait s'éteindre en pleine croisière
        /// (chute de 4,35 m) quand le nouveau type ramassé avait un
        /// timer plus court que le restant joueur prolongé.</summary>
        internal void OnPowerUpEffectExpired(FrostPowerUpType type)
        {
            if (type == FrostPowerUpType.ChristmasRocket &&
                _rocketRemaining > 0f && _rocketRemaining <= 0.05f)
            {
                _rocketRemaining = 0f;
                _graceRemaining = Mathf.Max(_graceRemaining, GraceAfterRocketSeconds);
            }
            else if (type == FrostPowerUpType.Hoverboard &&
                     _hoverRemaining > 0f && _hoverRemaining <= 0.05f)
            {
                _hoverRemaining = 0f;
                _graceRemaining = Mathf.Max(_graceRemaining, 0.9f);
                if (_grounded)
                    transform.position = new Vector3(transform.position.x,
                        _supportHeight, 0f);
                PlayAnim("run", true);
            }
            else if ((type == FrostPowerUpType.JetpackPlane ||
                      type == FrostPowerUpType.FlyingVehicle ||
                      type == FrostPowerUpType.Jetpack) &&
                     _jetRemaining > 0f && _jetRemaining <= 0.05f &&
                     type == _flightVehicle)
            {
                _jetRemaining = 0f;
                _jetDuration = 0f;
                _grounded = transform.position.y <= _supportHeight + 0.08f;
                if (_grounded)
                    transform.position = new Vector3(transform.position.x,
                        _supportHeight, 0f);
                _verticalVelocity = 0f;
                _graceRemaining = Mathf.Max(_graceRemaining, 1.15f);
                PlaySfx("land", 0.9f);
                if (_animator != null) _animator.PlayLandBurst(0.8f);
                PlayAnim("run", true);
            }
            else if ((type == FrostPowerUpType.Scooter ||
                      type == FrostPowerUpType.Skate ||
                      type == FrostPowerUpType.Moto) &&
                     type == _groundVehicle &&
                     _groundVehicleRemaining > 0f &&
                     _groundVehicleRemaining <= 0.05f)
            {
                _groundVehicle = FrostPowerUpType.None;
                _groundVehicleRemaining = 0f;
                _vehicleCharges = 0;
                _graceRemaining = Mathf.Max(_graceRemaining, 0.9f);
                PlayAnim("run", true);
            }
            else if (type == FrostPowerUpType.DoubleJump)
            {
                _doubleJumpRemaining = 0f;
            }
            else if (type == FrostPowerUpType.SlowTime)
            {
                _slowRemaining = 0f;
                RestoreTimeScaleIfMine();
            }
            else if (type == FrostPowerUpType.Turbo)
            {
                _turboRemaining = 0f;
            }
            RefreshSpeedBoost();
            UpdatePowerVisuals(0f);
        }

        private const float HoverOffset = 0.30f;
        private const float JetCruiseHeight = 4.35f;

        private void RefreshSpeedBoost()
        {
            if (GM != null)
                GM.SetSprintBoost(IsSprinting || IsRocketing ||
                                  IsHoverboarding || IsJetFlying ||
                                  IsGroundVehicleActive ||
                                  _turboRemaining > 0f);
        }

        /// <summary>Consomme le bouclier sur un choc. True si le choc est absorbé.</summary>
        public bool ConsumeShield()
        {
            bool fromPowerUp = PowerUps.IsActive(FrostPowerUpType.IceShield);
            if (!fromPowerUp && _shieldRemaining <= 0f) return false;
            // Une seule source consommée par choc (revue M7) : power-up
            // prioritaire, sinon le timer de capacité ; l'autre reste.
            if (fromPowerUp) PowerUps.NotifyShieldConsumed();
            else
            {
                _shieldRemaining = 0f;
                if (_abilityActiveRemaining > 0f && Definition.Ability == AbilityType.IceShield)
                    _abilityActiveRemaining = 0f;
            }
            // Max : ne jamais raccourcir une grâce plus longue déjà
            // active (résurrection 2,5 s, reprise) en absorbant un choc.
            _graceRemaining = Mathf.Max(_graceRemaining,
                GraceAfterShieldSeconds);
            RegisterStumbleVisual();
            if (_animator != null) _animator.PlayShieldBreak();
            if (GM != null) GM.NotifyShieldBroken();
            UpdatePowerVisuals(0f);
            return true;
        }

        // ================= Boucle =================

        private void Update()
        {
            if (!_inputWired) TryWireInput();
            float dt = Time.deltaTime;
            GameState state = GM != null ? GM.State : GameState.Boot;

            if (state == GameState.Countdown && !_dead)
            {
                PlayAnim("run");
                if (_animator != null) _animator.SetSpeedFactor(0.65f);
                UpdatePowerVisuals(dt);
                return;
            }

            if (state != GameState.Playing || _dead)
            {
                UpdatePowerVisuals(dt);
                return;
            }

            TickSlowTime();

            // Sous-pas d'intégration (<= 1/60 s) : à bas FPS (dt plafonné
            // à 0,33 s), un saut intégré en une frame culminait à 0,22 m
            // au lieu de 2,12 m. Le sous-découpage rend saut/glissade/
            // voies identiques quelle que soit la cadence d'affichage.
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / (1f / 60f)), 1, 20);
            float subDt = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                TickTimers(subDt);
                TickLane(subDt);
                TickVertical(subDt);
            }
            // Fenêtre « Givre proche » : 7 s propres RÉELLES (revue M6),
            // aucune accélération sprint/hoverboard/avion, puis pardon.
            if (_chase.Tick(dt))
            {
                if (GM != null)
                    GM.EmitPhrase(GM.Language == "en"
                        ? "You shook off Givre!" : "Tu as distancé Givre !");
                if (OnChaserEscaped != null) OnChaserEscaped.Invoke();
            }
            TickLean(dt);

            if (_animator != null)
            {
                _animator.SetSpeedFactor(CurrentSpeedFactor());
                _animator.SetGroundHeight(_supportHeight);
                if (IsJetFlying) PlayAnim("jet");
                // Glissade en véhicule au sol : l'animation slide
                // prime sur hover, sinon elle était écrasée dès la
                // frame suivante (hauteur logique glissée, visuel debout).
                else if (IsSliding && _grounded) PlayAnim("slide");
                else if (IsHoverboarding || IsGroundVehicleActive)
                    PlayAnim("hover");
                else if (_grounded && !IsSliding && Time.time >= _stumbleUntil) PlayAnim("run");
            }
            UpdatePowerVisuals(dt);
            UpdateCameraFov(dt);
        }

        /// <summary>
        /// Ralenti du temps V4 : timeScale 0,65 pendant la durée RÉELLE
        /// du pouvoir. Ne s'applique qu'en course, jamais pendant la
        /// capture de Givre (son ralenti 0,45 reste prioritaire) et se
        /// restaure dès la fin / pause / crash sans toucher un timeScale
        /// qui n'est pas le nôtre.
        /// </summary>
        private void TickSlowTime()
        {
            if (_slowRemaining > 0f && !_dead && !_chase.Captured)
            {
                _slowRemaining -= Time.unscaledDeltaTime;
                if (_slowRemaining <= 0f)
                {
                    _slowRemaining = 0f;
                    RestoreTimeScaleIfMine();
                    return;
                }
                if (!_slowApplied &&
                    Mathf.Abs(Time.timeScale - 1f) < 0.01f)
                {
                    Time.timeScale = SlowTimeScale;
                    _slowApplied = true;
                }
            }
            else if (_slowApplied &&
                     (GM == null || GM.State != GameState.Playing || _dead))
            {
                RestoreTimeScaleIfMine();
            }
        }

        private void TickTimers(float dt)
        {
            _slideRemaining = Mathf.Max(0f, _slideRemaining - dt);
            _iceRemaining = Mathf.Max(0f, _iceRemaining - dt);
            _graceRemaining = Mathf.Max(0f, _graceRemaining - dt);
            _bootsRemaining = Mathf.Max(0f, _bootsRemaining - dt);
            _scoreX2Remaining = Mathf.Max(0f, _scoreX2Remaining - dt);
            _shieldRemaining = Mathf.Max(0f, _shieldRemaining - dt);
            _magnetRemaining = Mathf.Max(0f, _magnetRemaining - dt);
            if (_invincibleRemaining > 0f)
            {
                _invincibleRemaining -= dt;
                if (_invincibleRemaining <= 0f)
                {
                    _invincibleRemaining = 0f;
                    // Fin propre comme sprint/fusée/véhicules : courte
                    // grâce à 0, sinon l'invincibilité qui s'éteint
                    // dans une rangée = trébuchement immédiat à
                    // pleine vitesse, sans fenêtre de réaction.
                    _graceRemaining = Mathf.Max(_graceRemaining, 0.8f);
                }
            }
            _boostKickRemaining = Mathf.Max(0f, _boostKickRemaining - dt);
            _doubleJumpRemaining = Mathf.Max(0f, _doubleJumpRemaining - dt);
            if (_turboRemaining > 0f)
            {
                _turboRemaining -= dt;
                if (_turboRemaining <= 0f)
                {
                    _turboRemaining = 0f;
                    RefreshSpeedBoost();
                }
            }
            if (_groundVehicleRemaining > 0f)
            {
                _groundVehicleRemaining -= dt;
                if (_groundVehicleRemaining <= 0f)
                {
                    _groundVehicleRemaining = 0f;
                    _groundVehicle = FrostPowerUpType.None;
                    _vehicleCharges = 0;
                    _graceRemaining = Mathf.Max(_graceRemaining, 0.9f);
                    RefreshSpeedBoost();
                }
            }
            // Avion/hoverboard (revue M5) : le timer joueur est la source
            // unique de fin d'effet. L'expiration applique ici la grâce
            // d'atterrissage ; OnPowerUpEffectExpired (PowerUpManager,
            // ordre 500) ne fait que confirmer si son timer finit avant.
            // Avant : les deux timers couraient en parallèle et la grâce
            // pouvait manquer selon l'ordre d'exécution de la frame.
            if (_hoverRemaining > 0f)
            {
                _hoverRemaining -= dt;
                if (_hoverRemaining <= 0f)
                {
                    _hoverRemaining = 0f;
                    _graceRemaining = Mathf.Max(_graceRemaining, 0.9f);
                    RefreshSpeedBoost();
                }
            }
            if (_jetRemaining > 0f)
            {
                _jetRemaining -= dt;
                if (_jetRemaining <= 0f)
                {
                    _jetRemaining = 0f;
                    _jetDuration = 0f;
                    // Grâce d'atterrissage (revue M5) + vitesse verticale
                    // remise à zéro : la dérivée de descente de l'avion
                    // ne doit pas se transformer en slam au sol.
                    _verticalVelocity = 0f;
                    _graceRemaining = Mathf.Max(_graceRemaining, 1.15f);
                    RefreshSpeedBoost();
                }
            }
            AbilityCooldownRemaining = Mathf.Max(0f, AbilityCooldownRemaining - dt);
            _abilityActiveRemaining = Mathf.Max(0f, _abilityActiveRemaining - dt);

            if (_sprintRemaining > 0f)
            {
                _sprintRemaining -= dt;
                if (_sprintRemaining <= 0f)
                {
                    _sprintRemaining = 0f;
                    _graceRemaining = Mathf.Max(_graceRemaining, 0.8f);
                    RefreshSpeedBoost();
                }
            }
            if (_rocketRemaining > 0f)
            {
                _rocketRemaining -= dt;
                if (_rocketRemaining <= 0f)
                {
                    _rocketRemaining = 0f;
                    _graceRemaining = Mathf.Max(_graceRemaining, GraceAfterRocketSeconds);
                    RefreshSpeedBoost();
                }
            }
        }

        private void TickLane(float dt)
        {
            // Ressort rapide quasi critique : voie rejointe en ~0,25 s.
            // Sur glace : sous-amorti (léger dépassement, contrôlable).
            float targetX = TrackLayout.LaneX(CurrentLane);
            float stiffness = IceSliding ? 120f : 300f;
            float damping = IceSliding ? 14f : 34f;
            // Véhicules agiles : skate très vif, trottinette vive.
            if (IsGroundVehicleActive && !IceSliding)
            {
                if (_groundVehicle == FrostPowerUpType.Skate)
                { stiffness *= 1.30f; damping *= 1.12f; }
                else if (_groundVehicle == FrostPowerUpType.Scooter)
                { stiffness *= 1.15f; damping *= 1.06f; }
            }
            float accel = stiffness * (targetX - transform.position.x) - damping * _laneVelocityX;
            _laneVelocityX += accel * dt;
            float x = transform.position.x + _laneVelocityX * dt;
            x = Mathf.Clamp(x, -TrackLayout.LaneWidth * 1.35f, TrackLayout.LaneWidth * 1.35f);
            transform.position = new Vector3(x, transform.position.y, 0f);
        }

        private void TickVertical(float dt)
        {
            Vector3 pos = transform.position;

            if (IsJetFlying)
            {
                float elapsed = Mathf.Max(0f, _jetDuration - _jetRemaining);
                float takeoff = Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(elapsed / 0.85f));
                float landing = Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(_jetRemaining / 1.25f));
                float factor = Mathf.Min(takeoff, landing);
                float bob = Mathf.Sin(_visualTime * 5.6f) * 0.10f * factor;
                float targetY = Mathf.Lerp(_supportHeight,
                    Mathf.Max(CruiseHeight(), _supportHeight + 2.2f), factor) + bob;
                // Montée/descente bornée en vitesse : la cible saute
                // d'un coup au changement de véhicule volant
                // (croisière 4,35 <-> 3,10) ou quand le support passe
                // au toit d'un train — avant, pos.y téléportait de
                // plus d'un mètre en une frame. 8 m/s couvre la pente
                // max du décollage smoothstep (~7,7 m/s) sans retard.
                float newY = Mathf.MoveTowards(pos.y, targetY, 8f * dt);
                _verticalVelocity = dt > 0f ? (newY - pos.y) / dt : 0f;
                pos.y = newY;
                _grounded = factor <= 0.01f && _jetRemaining < 0.2f;
                transform.position = pos;
                return;
            }

            float groundY = _supportHeight + (IsHoverboarding ? HoverOffset : 0f);
            if (_grounded)
            {
                if (groundY >= pos.y - 0.02f)
                {
                    // Rampe / toit : on suit le support en montant.
                    pos.y = groundY;
                    transform.position = pos;
                    TryBufferedActions();
                    return;
                }
                if (pos.y - groundY <= 0.35f)
                {
                    pos.y = groundY; // petite marche descendante
                    transform.position = pos;
                    TryBufferedActions();
                    return;
                }
                // Le support disparaît (fin de train, changement de voie) : chute.
                _grounded = false;
                _verticalVelocity = 0f;
                _coyoteUntil = Time.time + CoyoteSeconds;
                _peakHeight = pos.y;
            }

            float gravity = Gravity * (_verticalVelocity < 0f ? FallGravityMultiplier : 1f);
            _verticalVelocity += gravity * dt;
            float y = pos.y + _verticalVelocity * dt;
            _peakHeight = Mathf.Max(_peakHeight, y);

            if (y <= groundY && _verticalVelocity <= 0f)
            {
                float fallSpeed = -_verticalVelocity;
                y = groundY;
                _verticalVelocity = 0f;
                _grounded = true;
                _extraJumpsUsed = 0;
                transform.position = new Vector3(pos.x, y, 0f);
                if (_peakHeight - y > 0.45f)
                {
                    PlaySfx("land");
                    if (_animator != null)
                        _animator.PlayLandBurst(Mathf.Clamp(fallSpeed / 14f, 0.4f, 1.4f));
                }
                if (OnLand != null) OnLand.Invoke();
                if (!TryBufferedActions() && !IsSliding && Time.time >= _stumbleUntil)
                    PlayAnim("run");
                return;
            }

            transform.position = new Vector3(pos.x, y, 0f);
        }

        /// <summary>Actions bufferisées à l'atterrissage. True si une action part.</summary>
        private bool TryBufferedActions()
        {
            if (_slideOnLand || _bufferedSlideUntil >= Time.time)
            {
                // La glissade bufferisée ne part que si elle a été demandée en l'air.
                if (_slideOnLand)
                {
                    _slideOnLand = false;
                    StartSlide();
                    return true;
                }
            }
            if (_bufferedJumpUntil >= Time.time)
            {
                DoJump();
                return true;
            }
            return false;
        }

        private void TickLean(float dt)
        {
            float roll = Mathf.Clamp(-_laneVelocityX * 2.2f, -20f, 20f);
            float pitch = 0f;
            if (IsJetFlying)
            {
                roll = Mathf.Clamp(-_laneVelocityX * 3.2f, -28f, 28f);
                pitch = Mathf.Clamp(-_verticalVelocity * 2.4f, -14f, 12f);
            }
            else if (IsHoverboarding)
            {
                roll = Mathf.Clamp(-_laneVelocityX * 2.8f, -24f, 24f);
                pitch = _grounded ? 4f : (_verticalVelocity > 0f ? -8f : 7f);
            }
            else if (!_grounded)
                pitch = _verticalVelocity > 0f ? -7f : 9f;
            Quaternion target = Quaternion.Euler(pitch, 0f, roll);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-11f * dt));
        }

        private float CurrentSpeedFactor()
        {
            if (GM == null) return 1f;
            float baseSpeed = GameCatalog.Track(GM.CurrentTrack).BaseSpeed;
            return Mathf.Clamp(GM.EffectiveSpeed / baseSpeed, 0.8f, 1.8f);
        }

        private void UpdateCameraFov(float dt)
        {
            if (!ControlCameraFov) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            float speed01 = GM != null
                ? Mathf.Clamp01((GM.EffectiveSpeed - 11f) / 16f) : 0f;
            float target = BaseCameraFov + speed01 * 5f;
            if (IsSprinting || IsRocketing || IsBoostKicking ||
                IsHoverboarding || IsJetFlying ||
                IsGroundVehicleActive || _turboRemaining > 0f)
                target = BoostCameraFov;
            if (IsStumbling) target -= 4f;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, target, 1f - Mathf.Exp(-4.5f * dt));
        }

        // ================= Visuels procéduraux =================

        private void UpdatePowerVisuals(float dt)
        {
            _visualTime += dt;

            bool shield = HasShield && !_dead;
            if (_animator != null && shield != _shieldVisualActive)
            {
                _shieldVisualActive = shield;
                _animator.SetShieldActive(shield);
            }
            if (shield)
            {
                if (_shieldBubble == null) _shieldBubble = BuildShieldBubble();
                _shieldBubble.SetActive(true);
                // Bulle comète d'Arsalan : bleu <-> orange ELARUSH
                // (blend quantifié : le cache matériaux reste borné).
                // Autres héros : cyan glace historique.
                if (_shieldBubbleRenderer != null)
                {
                    Color bubbleColor = DesignSystem.ElectricCyan;
                    if (SelectedCharacterId == CharacterId.Arsalan)
                    {
                        float blend = Mathf.Round(
                            HeroPowerLogic.TrailBlend01(_visualTime) * 8f) / 8f;
                        bubbleColor = Color.Lerp(
                            DesignSystem.Hex(0x1E9BD7),
                            DesignSystem.Hex(0xF97316), blend);
                    }
                    _shieldBubbleRenderer.sharedMaterial =
                        TrackManager.UrpMaterial(
                            bubbleColor, 0.22f, bubbleColor, 0.6f);
                }
                float pulse = 1.55f + Mathf.Sin(_visualTime * 5f) * 0.06f;
                _shieldBubble.transform.localScale = new Vector3(pulse, pulse, pulse);
                _shieldBubble.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            }
            else if (_shieldBubble != null)
            {
                _shieldBubble.SetActive(false);
            }

            if (HasMagnet && !_dead)
            {
                if (_magnetRing == null) _magnetRing = BuildMagnetRing();
                _magnetRing.SetActive(true);
                // Anneau aimant d'Elaphe : perles rose <-> turquoise
                // ELARUSH pendant le dash étoilé ; or pour les autres.
                if (_magnetBeadRenderers != null)
                {
                    Color beadColor = DesignSystem.PremiumGold;
                    if (SelectedCharacterId == CharacterId.Elaphe)
                    {
                        float blend = Mathf.Round(
                            HeroPowerLogic.TrailBlend01(_visualTime) * 8f) / 8f;
                        beadColor = Color.Lerp(
                            DesignSystem.Hex(0xF04E8C),
                            DesignSystem.Hex(0x12B5C9), blend);
                    }
                    Material beadMaterial = TrackManager.UrpMaterial(
                        beadColor, 0.9f, beadColor, 0.8f);
                    for (int i = 0; i < _magnetBeadRenderers.Length; i++)
                        if (_magnetBeadRenderers[i] != null)
                            _magnetBeadRenderers[i].sharedMaterial = beadMaterial;
                }
                _magnetRing.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                _magnetRing.transform.Rotate(0f, 150f * dt, 0f, Space.Self);
            }
            else if (_magnetRing != null)
            {
                _magnetRing.SetActive(false);
            }

            if ((IsRocketing || HasInvincibility) && !_dead)
            {
                if (_rocketFlames == null) _rocketFlames = BuildRocketFlames();
                _rocketFlames.SetActive(true);
                float flicker = 1f + Mathf.Sin(_visualTime * 34f) * 0.18f;
                _rocketFlames.transform.localScale = new Vector3(1f, 1f, flicker);
                _rocketFlames.transform.localPosition = new Vector3(0f, 0.85f, -0.55f);
            }
            else if (_rocketFlames != null)
            {
                _rocketFlames.SetActive(false);
            }

            if (IsHoverboarding && !_dead)
            {
                if (_hoverboard == null) _hoverboard = BuildHoverboard();
                _hoverboard.SetActive(true);
                float bob = Mathf.Sin(_visualTime * 7.5f) * 0.035f;
                _hoverboard.transform.localPosition = new Vector3(0f, -0.16f + bob, 0.03f);
                _hoverboard.transform.localRotation = Quaternion.Euler(
                    _grounded ? 3f : (_verticalVelocity > 0f ? -9f : 8f),
                    Mathf.Clamp(_laneVelocityX * 2.0f, -14f, 14f),
                    Mathf.Clamp(-_laneVelocityX * 3.0f, -22f, 22f));
                if (_hoverTrail != null)
                {
                    float flicker = 1f + Mathf.Sin(_visualTime * 26f) * 0.16f;
                    _hoverTrail.localScale = new Vector3(1f, 1f, flicker);
                }
            }
            else if (_hoverboard != null) _hoverboard.SetActive(false);

            // Véhicules au sol V4 (un seul visible à la fois).
            UpdateGroundVehicleVisual(
                FrostPowerUpType.Scooter, ref _scooterVisual);
            UpdateGroundVehicleVisual(
                FrostPowerUpType.Skate, ref _skateVisual);
            UpdateGroundVehicleVisual(
                FrostPowerUpType.Moto, ref _motoVisual);

            if (IsJetFlying && !_dead &&
                _flightVehicle == FrostPowerUpType.JetpackPlane)
            {
                if (_jetPlane == null) _jetPlane = BuildJetPlane();
                _jetPlane.SetActive(true);
                float bob = Mathf.Sin(_visualTime * 5.6f) * 0.045f;
                _jetPlane.transform.localPosition = new Vector3(0f, -0.18f + bob, 0.02f);
                _jetPlane.transform.localRotation = Quaternion.Euler(
                    Mathf.Clamp(-_verticalVelocity * 1.8f, -12f, 10f),
                    Mathf.Clamp(_laneVelocityX * 1.6f, -12f, 12f),
                    Mathf.Clamp(-_laneVelocityX * 3.4f, -26f, 26f));
                if (_jetPropeller != null)
                    _jetPropeller.Rotate(0f, 0f, -1450f * dt, Space.Self);
                if (_jetFlames != null)
                {
                    float flicker = 1f + Mathf.Sin(_visualTime * 31f) * 0.20f;
                    _jetFlames.localScale = new Vector3(1f, 1f, flicker);
                }
            }
            else if (_jetPlane != null) _jetPlane.SetActive(false);

            // Véhicule volant / jetpack V4 : même physique de vol que le
            // mini-avion, visuel et hauteur de croisière propres.
            if (IsJetFlying && !_dead &&
                _flightVehicle == FrostPowerUpType.FlyingVehicle)
            {
                if (_flyingVehicleVisual == null)
                    _flyingVehicleVisual =
                        VehicleVisuals.BuildFlyingVehicleRide(transform);
                _flyingVehicleVisual.SetActive(true);
                float bobF = Mathf.Sin(_visualTime * 6.2f) * 0.05f;
                _flyingVehicleVisual.transform.localPosition =
                    new Vector3(0f, -0.30f + bobF, 0.02f);
                _flyingVehicleVisual.transform.localRotation =
                    Quaternion.Euler(
                        Mathf.Clamp(-_verticalVelocity * 1.6f, -12f, 10f),
                        Mathf.Clamp(_laneVelocityX * 1.6f, -12f, 12f),
                        Mathf.Clamp(-_laneVelocityX * 3.2f, -26f, 26f));
            }
            else if (_flyingVehicleVisual != null)
                _flyingVehicleVisual.SetActive(false);

            if (IsJetFlying && !_dead &&
                _flightVehicle == FrostPowerUpType.Jetpack)
            {
                if (_jetpackVisual == null)
                    _jetpackVisual =
                        VehicleVisuals.BuildJetpackRide(transform);
                _jetpackVisual.SetActive(true);
                float flickerJ = 1f + Mathf.Sin(_visualTime * 30f) * 0.06f;
                _jetpackVisual.transform.localScale =
                    new Vector3(1f, flickerJ, 1f);
                _jetpackVisual.transform.localRotation =
                    Quaternion.Euler(
                        Mathf.Clamp(-_verticalVelocity * 1.4f, -10f, 8f),
                        0f,
                        Mathf.Clamp(-_laneVelocityX * 2.6f, -20f, 20f));
            }
            else if (_jetpackVisual != null)
                _jetpackVisual.SetActive(false);
        }

        private void UpdateGroundVehicleVisual(FrostPowerUpType type,
            ref GameObject visual)
        {
            bool active = IsGroundVehicleActive &&
                _groundVehicle == type && !_dead;
            if (!active)
            {
                if (visual != null) visual.SetActive(false);
                return;
            }
            if (visual == null)
            {
                if (type == FrostPowerUpType.Scooter)
                    visual = VehicleVisuals.BuildScooterRide(transform);
                else if (type == FrostPowerUpType.Skate)
                    visual = VehicleVisuals.BuildSkateRide(transform);
                else
                    visual = VehicleVisuals.BuildMotoRide(transform);
            }
            visual.SetActive(true);
            float baseY = type == FrostPowerUpType.Scooter ? -0.30f
                : type == FrostPowerUpType.Skate ? -0.24f : -0.42f;
            float bob = _grounded
                ? Mathf.Sin(_visualTime * 11f) * 0.015f : 0f;
            visual.transform.localPosition =
                new Vector3(0f, baseY + bob, 0.04f);
            visual.transform.localRotation = Quaternion.Euler(
                _grounded ? 0f : (_verticalVelocity > 0f ? -9f : 8f),
                Mathf.Clamp(_laneVelocityX * 2.0f, -14f, 14f),
                Mathf.Clamp(-_laneVelocityX * 3.0f, -22f, 22f));
        }

        private GameObject BuildHoverboard()
        {
            Transform board = PrimitiveBuilder.Group(transform, "Hoverboard",
                new Vector3(0f, -0.16f, 0.03f));
            Material body = MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x123B8F), 0.55f);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.75f);
            Material cyan = MaterialLibrary.Get(DesignSystem.ElectricCyan, 2.0f);
            Material pink = MaterialLibrary.Get(PrimitiveBuilder.Hex(0xFF4FD8), 1.8f);
            PrimitiveBuilder.RoundedBox(board, "Deck", Vector3.zero,
                new Vector3(0.66f, 0.13f, 1.72f), 0.06f, body);
            PrimitiveBuilder.Box(board, "DeckStripe", new Vector3(0f, 0.075f, 0f),
                new Vector3(0.22f, 0.03f, 1.48f), cyan, Vector3.zero, false);
            PrimitiveBuilder.Cone(board, "Nose", new Vector3(0f, 0.02f, 0.98f),
                0.31f, 0.52f, gold, new Vector3(90f, 0f, 0f), false);
            PrimitiveBuilder.Box(board, "TailFin", new Vector3(0f, 0.16f, -0.78f),
                new Vector3(0.07f, 0.34f, 0.34f), pink, new Vector3(-12f, 0f, 0f), false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Box(board, "SideRail",
                    new Vector3(side * 0.36f, 0.04f, 0f),
                    new Vector3(0.07f, 0.10f, 1.42f), gold, Vector3.zero, false);
                PrimitiveBuilder.Box(board, "FootPad",
                    new Vector3(side * 0.17f, 0.085f, side < 0 ? 0.34f : -0.34f),
                    new Vector3(0.26f, 0.025f, 0.42f),
                    PrimitiveBuilder.MatHex(0x0B1226), Vector3.zero, false);
                PrimitiveBuilder.Torus(board, "HoverPadFront",
                    new Vector3(side * 0.24f, -0.13f, 0.52f), 0.16f, 0.045f,
                    cyan, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(board, "HoverPadRear",
                    new Vector3(side * 0.24f, -0.13f, -0.52f), 0.16f, 0.045f,
                    pink, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Sphere(board, "PadCore",
                    new Vector3(side * 0.24f, -0.13f, 0.52f), 0.13f,
                    MaterialLibrary.Get(DesignSystem.SoftWhite, 1.6f), Vector3.zero, false);
                PrimitiveBuilder.Sphere(board, "PadCore",
                    new Vector3(side * 0.24f, -0.13f, -0.52f), 0.13f,
                    MaterialLibrary.Get(DesignSystem.SoftWhite, 1.6f), Vector3.zero, false);
            }
            _hoverTrail = PrimitiveBuilder.Group(board, "LightTrail",
                new Vector3(0f, -0.05f, -0.92f));
            for (int side = -1; side <= 1; side += 2)
                PrimitiveBuilder.Cone(_hoverTrail, "TrailBeam",
                    new Vector3(side * 0.20f, 0f, -0.62f), 0.11f, 1.35f,
                    MaterialLibrary.GetTransparent(
                        side < 0 ? new Color(0.20f, 0.85f, 1f, 0.58f)
                                 : new Color(1f, 0.30f, 0.85f, 0.52f), 1.7f),
                    new Vector3(-90f, 0f, 0f), false);
            PrimitiveBuilder.Star(board, "DeckStar", new Vector3(0f, 0.11f, 0.62f),
                0.24f, gold, new Vector3(-90f, 0f, 0f), false);
            return board.gameObject;
        }

        private GameObject BuildJetPlane()
        {
            Transform plane = PrimitiveBuilder.Group(transform, "JetpackPlane",
                new Vector3(0f, -0.18f, 0.02f));
            Material red = MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0xE11D48), 0.55f);
            Material blue = MaterialLibrary.GetMetallic(PrimitiveBuilder.Hex(0x2563EB), 0.60f);
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.75f);
            Material cyan = MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.9f);
            PrimitiveBuilder.Cylinder(plane, "Fuselage", new Vector3(0f, 0f, 0f),
                0.27f, 1.72f, red, new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.Sphere(plane, "Nose", new Vector3(0f, 0f, 0.88f),
                new Vector3(0.52f, 0.52f, 0.62f), gold, Vector3.zero, false);
            PrimitiveBuilder.Sphere(plane, "Cockpit", new Vector3(0f, 0.22f, 0.18f),
                new Vector3(0.46f, 0.34f, 0.68f),
                MaterialLibrary.GetIceTransparent(new Color(0.55f, 0.90f, 1f, 0.82f), 0.7f),
                Vector3.zero, false);
            PrimitiveBuilder.Box(plane, "MainWing", new Vector3(0f, -0.04f, 0.05f),
                new Vector3(2.05f, 0.09f, 0.58f), gold);
            PrimitiveBuilder.Box(plane, "WingStripe", new Vector3(0f, 0.02f, 0.05f),
                new Vector3(1.92f, 0.035f, 0.16f), cyan, Vector3.zero, false);
            PrimitiveBuilder.Box(plane, "TailWing", new Vector3(0f, 0.06f, -0.86f),
                new Vector3(1.02f, 0.07f, 0.34f), blue);
            PrimitiveBuilder.Box(plane, "TailFin", new Vector3(0f, 0.34f, -0.86f),
                new Vector3(0.08f, 0.58f, 0.38f), blue);
            PrimitiveBuilder.Star(plane, "TailStar", new Vector3(0f, 0.42f, -1.06f),
                0.30f, gold, Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cylinder(plane, "Engine",
                    new Vector3(side * 0.62f, -0.12f, -0.08f), 0.17f, 0.72f,
                    blue, new Vector3(90f, 0f, 0f), false);
                PrimitiveBuilder.Torus(plane, "EngineRing",
                    new Vector3(side * 0.62f, -0.12f, 0.30f), 0.17f, 0.04f,
                    cyan, Vector3.zero, false);
                PrimitiveBuilder.Sphere(plane, "WingLight",
                    new Vector3(side * 1.04f, 0.02f, 0.05f), 0.16f,
                    MaterialLibrary.Get(side < 0 ? DesignSystem.CoralRed
                        : DesignSystem.SuccessGreen, 2.0f), Vector3.zero, false);
                PrimitiveBuilder.Box(plane, "FootRest",
                    new Vector3(side * 0.34f, 0.16f, -0.18f),
                    new Vector3(0.34f, 0.05f, 0.52f),
                    PrimitiveBuilder.MatHex(0x0B1226), Vector3.zero, false);
            }
            _jetPropeller = PrimitiveBuilder.Group(plane, "Propeller",
                new Vector3(0f, 0f, 1.22f));
            PrimitiveBuilder.Torus(_jetPropeller, "PropRing", Vector3.zero,
                0.42f, 0.045f, cyan, Vector3.zero, false);
            PrimitiveBuilder.Box(_jetPropeller, "PropBlade", Vector3.zero,
                new Vector3(0.10f, 0.82f, 0.045f),
                PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
            PrimitiveBuilder.Box(_jetPropeller, "PropBlade", Vector3.zero,
                new Vector3(0.82f, 0.10f, 0.045f),
                PrimitiveBuilder.Mat(DesignSystem.SoftWhite), Vector3.zero, false);
            PrimitiveBuilder.Sphere(_jetPropeller, "PropHub", Vector3.zero, 0.20f,
                gold, Vector3.zero, false);
            _jetFlames = PrimitiveBuilder.Group(plane, "JetFlames",
                new Vector3(0f, -0.10f, -0.92f));
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveBuilder.Cone(_jetFlames, "FlameOuter",
                    new Vector3(side * 0.62f, -0.02f, -0.48f), 0.16f, 1.05f,
                    MaterialLibrary.GetTransparent(new Color(1f, 0.45f, 0.10f, 0.68f), 1.9f),
                    new Vector3(-90f, 0f, 0f), false);
                PrimitiveBuilder.Cone(_jetFlames, "FlameCore",
                    new Vector3(side * 0.62f, -0.02f, -0.38f), 0.09f, 0.78f,
                    MaterialLibrary.GetTransparent(new Color(1f, 0.85f, 0.25f, 0.82f), 2.1f),
                    new Vector3(-90f, 0f, 0f), false);
            }
            PrimitiveBuilder.Cone(_jetFlames, "CenterFlame",
                new Vector3(0f, 0.02f, -0.42f), 0.13f, 0.92f,
                MaterialLibrary.GetTransparent(new Color(0.30f, 0.85f, 1f, 0.62f), 1.8f),
                new Vector3(-90f, 0f, 0f), false);
            return plane.gameObject;
        }

        private GameObject BuildShieldBubble()
        {
            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name = "ShieldBubble";
            Destroy(bubble.GetComponent<Collider>());
            bubble.transform.SetParent(transform, false);
            Renderer renderer = bubble.GetComponent<Renderer>();
            _shieldBubbleRenderer = renderer;
            renderer.sharedMaterial = TrackManager.UrpMaterial(
                DesignSystem.ElectricCyan, 0.22f, DesignSystem.ElectricCyan, 0.6f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return bubble;
        }

        private GameObject BuildMagnetRing()
        {
            GameObject ring = new GameObject("MagnetRing");
            ring.transform.SetParent(transform, false);
            Material material = TrackManager.UrpMaterial(
                DesignSystem.PremiumGold, 0.9f, DesignSystem.PremiumGold, 0.8f);
            _magnetBeadRenderers = new Renderer[8];
            for (int i = 0; i < 8; i++)
            {
                GameObject bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bead.name = "Bead";
                Destroy(bead.GetComponent<Collider>());
                bead.transform.SetParent(ring.transform, false);
                float angle = i * Mathf.PI * 2f / 8f;
                bead.transform.localPosition =
                    new Vector3(Mathf.Cos(angle) * 1.0f, 0f, Mathf.Sin(angle) * 1.0f);
                bead.transform.localScale = new Vector3(0.15f, 0.15f, 0.15f);
                Renderer renderer = bead.GetComponent<Renderer>();
                _magnetBeadRenderers[i] = renderer;
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return ring;
        }

        private GameObject BuildRocketFlames()
        {
            GameObject flames = new GameObject("RocketFlames");
            flames.transform.SetParent(transform, false);
            Material orange = TrackManager.UrpMaterial(
                DesignSystem.Hex(0xF97316), 0.85f, DesignSystem.Hex(0xF97316), 1.8f);
            Material gold = TrackManager.UrpMaterial(
                DesignSystem.PremiumGold, 0.9f, DesignSystem.PremiumGold, 2.0f);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cone.name = "Flame";
                Destroy(cone.GetComponent<Collider>());
                cone.transform.SetParent(flames.transform, false);
                cone.transform.localPosition = new Vector3(side * 0.28f, 0f, -0.35f);
                cone.transform.localScale = new Vector3(0.34f, 0.34f, 0.95f);
                Renderer renderer = cone.GetComponent<Renderer>();
                renderer.sharedMaterial = side < 0 ? orange : gold;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return flames;
        }

        /// <summary>Évite de relancer la même animation en boucle (run/idle).</summary>
        private void PlayAnim(string state, bool force = false)
        {
            if (_animator == null) return;
            if (!force && _lastAnimState == state) return;
            _lastAnimState = state;
            switch (state)
            {
                case "run": _animator.PlayRun(); break;
                case "jump": _animator.PlayJump(); break;
                case "slide": _animator.PlaySlide(); break;
                case "stumble": _animator.PlayStumble(); break;
                case "crash": _animator.PlayCrash(); break;
                case "celebrate": _animator.PlayCelebrate(); break;
                case "hover": _animator.PlayHoverRide(); break;
                case "jet": _animator.PlayJetFly(); break;
                default: _animator.PlayIdle(); break;
            }
        }

        private void PlaySfx(string name, float pitch = 1f)
        {
            if (GM != null && GM.Audio != null) GM.Audio.PlaySfx(name, pitch);
        }
    }
}
