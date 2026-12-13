using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Résultat d'un choc, décidé par PlayerController.RegisterHit.</summary>
    public enum HitOutcome
    {
        Smashed = 0,        // traversé en force (sprint Amira / fusée / invincibilité)
        PassedGrace = 1,    // traversé pendant la grâce post-choc/reprise
        ShieldAbsorbed = 2, // bouclier de glace consommé, pas d'erreur comptée
        Stumbled = 3,       // trébuchement : erreur comptée, le poursuivant se rapproche
        Fatal = 4           // crash : obstacle plein à pleine vitesse ou 3e erreur rapprochée
    }

    /// <summary>
    /// Joueur fixe en Z = 0 : le monde défile vers lui (TrackManager).
    /// Contrôles instantanés : 3 voies (ressort rapide), saut, glissade,
    /// input buffering (saut + glissade), coyote time, slam, annulation de
    /// glissade par saut, tactile + clavier via InputManager.
    /// Support de sol variable : sol 0, rampe et toit de train (TrackManager
    /// appelle SetSupportHeight chaque frame) — on court sur les trains.
    ///
    /// POUVOIRS HÉROS (inchangés) : Niko bouclier de glace, Zia aimant,
    /// Kai grappin courte distance (TrackManager.CollectAllVisible),
    /// Amira accélération traversant les obstacles.
    ///
    /// COORDINATION POURSUITE (ChaserController) :
    ///   event Action&lt;int&gt; OnStumble        // erreurs récentes après le choc
    ///   event Action&lt;string&gt; OnCrash       // cause localisée, crash fatal
    ///   int RecentErrorCount                  // erreurs dans la fenêtre (7 s)
    ///   float LastStumbleTime / bool IsStumbling / float Stumble01
    /// Le poursuivant se rapproche à chaque OnStumble, recule quand
    /// RecentErrorCount retombe, capture sur OnCrash (3e erreur rapprochée
    /// ou obstacle plein à pleine vitesse).
    /// </summary>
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
        public float MagnetRadius { get { return _magnetRadius; } }
        public bool IsDead { get { return _dead; } }

        public float AbilityCharge { get; private set; }      // jauge 0..1
        public float AbilityCooldownRemaining { get; private set; }
        public bool IsAbilityReady
        {
            get { return AbilityCharge >= 1f && AbilityCooldownRemaining <= 0f; }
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

        /// <summary>Erreurs récentes (fenêtre glissante) : lu par le poursuivant.</summary>
        public int RecentErrorCount
        {
            get { PruneErrors(); return _errorTimes.Count; }
        }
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
        private const float ErrorWindowSeconds = 7f;
        private const int MaxRecentErrors = 3;
        private const float HeavyCrashSpeed = 19f;       // obstacle plein fatal au-delà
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
        private float _boostKickRemaining;
        private float _hoverRemaining;
        private float _jetRemaining;
        private float _jetDuration;
        private bool _slideOnLand;
        private float _bufferedJumpUntil = -1f;
        private float _bufferedSlideUntil = -1f;
        private float _peakHeight;
        private float _stumbleUntil = -1f;
        private readonly List<float> _errorTimes = new List<float>(4);

        private Camera _camera;
        private GameObject _shieldBubble;
        private GameObject _magnetRing;
        private GameObject _rocketFlames;
        private GameObject _hoverboard;
        private GameObject _jetPlane;
        private Transform _jetPropeller;
        private Transform _hoverTrail;
        private Transform _jetFlames;
        private float _visualTime;

        private GameManager GM { get { return GameManager.Instance; } }
        private PowerUpManager PowerUps { get { return PowerUpManager.Ensure(transform.parent); } }
        private HeroDefinition Definition { get { return GameCatalog.Hero(Hero); } }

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
            AbilityCharge = 0f;
            AbilityCooldownRemaining = 0f;
            _slideOnLand = false;
            _bufferedJumpUntil = -1f;
            _bufferedSlideUntil = -1f;
            _errorTimes.Clear();
            _stumbleUntil = -1f;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            if (GM != null) GM.SetSprintBoost(false);
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps != null) powerUps.ResetForRun();
            UpdatePowerVisuals(0f);
        }

        /// <summary>Reprise après ContinueWithStars : recentré, invincible brièvement.</summary>
        public void Revive()
        {
            _dead = false;
            CurrentLane = 0;
            _verticalVelocity = 0f;
            _grounded = true;
            _supportHeight = 0f;
            _slideRemaining = 0f;
            _hoverRemaining = 0f;
            _jetRemaining = 0f;
            _jetDuration = 0f;
            _graceRemaining = GraceAfterReviveSeconds;
            _errorTimes.Clear();
            transform.position = new Vector3(0f, 0f, 0f);
            PlayAnim("run");
        }

        public void Crash()
        {
            if (_dead) { PlayAnim("crash", true); return; }
            _dead = true;
            _slideRemaining = 0f;
            if (GM != null) GM.SetSprintBoost(false);
            _sprintRemaining = 0f;
            _rocketRemaining = 0f;
            _hoverRemaining = 0f;
            _jetRemaining = 0f;
            _jetDuration = 0f;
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
            if (GM == null || GM.Characters == null) return 0;
            return GM.Characters.CurrentModifiers.ExtraJumps;
        }

        private void DoJump()
        {
            _slideRemaining = 0f;
            _slideOnLand = false;
            _bufferedJumpUntil = -1f;
            _grounded = false;
            _coyoteUntil = -1f;
            _verticalVelocity = BootsRemaining > 0f ? BootsJumpVelocity : JumpVelocity;
            _peakHeight = transform.position.y;
            if (!IsHoverboarding) PlayAnim("jump", true);
            PlaySfx("jump");
            if (GM != null) GM.RegisterJump();
            if (OnJump != null) OnJump.Invoke();
        }

        public void Slide()
        {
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
            _verticalVelocity = JumpVelocity * 1.18f;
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
        /// Point d'entrée unique des collisions (TrackManager).
        /// heavy = obstacle plein (train, wagon, bonhomme, boule, mur).
        /// Pas de mort immédiate : trébuchement + grâce, sauf obstacle plein
        /// à pleine vitesse (&gt;= 19 m/s) ou 3e erreur dans la fenêtre de 7 s.
        /// Le bouclier absorbe sans compter d'erreur.
        /// </summary>
        public HitOutcome RegisterHit(bool heavy, string cause)
        {
            if (_dead) return HitOutcome.Fatal;

            if (IsSprinting || IsRocketing || HasInvincibility)
                return HitOutcome.Smashed;
            if (_graceRemaining > 0f)
                return HitOutcome.PassedGrace;
            if (IsJetFlying && transform.position.y > 2.35f)
                return HitOutcome.PassedGrace; // vol au-dessus des obstacles
            if (IsHoverboarding)
            {
                // Protection crash : la planche absorbe un choc puis se brise.
                PowerUps.NotifyHoverboardConsumed();
                _graceRemaining = Mathf.Max(_graceRemaining, GraceAfterShieldSeconds);
                RegisterStumbleVisual();
                if (_animator != null) _animator.PlayShieldBreak();
                PlaySfx("shieldbreak", 0.9f);
                Haptics.Thud();
                if (GM != null)
                    GM.EmitPhrase(GM.Language == "en"
                        ? "Hoverboard saved you!" : "L'hoverboard t'a sauvé !");
                UpdatePowerVisuals(0f);
                return HitOutcome.ShieldAbsorbed;
            }
            if (ConsumeShield())
                return HitOutcome.ShieldAbsorbed;

            PruneErrors();
            _errorTimes.Add(Time.time);
            float speed = GM != null ? GM.EffectiveSpeed : 0f;
            bool fatal = _errorTimes.Count >= MaxRecentErrors ||
                         (heavy && speed >= HeavyCrashSpeed);

            if (fatal)
            {
                if (OnCrash != null) OnCrash.Invoke(cause);
                return HitOutcome.Fatal;
            }

            RegisterStumbleVisual();
            _graceRemaining = GraceAfterStumbleSeconds;
            _slideRemaining = 0f;
            PlaySfx("crash", 1.25f);
            Haptics.Thud();
            if (GM != null)
                GM.EmitPhrase(GM.Language == "en" ? "Ouch! Keep running!" : "Aïe ! Continue de courir !");
            if (OnStumble != null) OnStumble.Invoke(_errorTimes.Count);
            return HitOutcome.Stumbled;
        }

        private void PruneErrors()
        {
            float cutoff = Time.time - ErrorWindowSeconds;
            for (int i = _errorTimes.Count - 1; i >= 0; i--)
                if (_errorTimes[i] < cutoff) _errorTimes.RemoveAt(i);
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
            AbilityCharge = 0f;
            AbilityCooldownRemaining = def.AbilityCooldown;

            switch (def.Ability)
            {
                case AbilityType.IceShield: // Niko
                    _shieldRemaining = Mathf.Max(_shieldRemaining, def.AbilityDuration);
                    _abilityActiveRemaining = def.AbilityDuration;
                    if (_animator != null) _animator.PlayShieldPulse();
                    break;
                case AbilityType.Magnet: // Zia
                    _magnetRemaining = Mathf.Max(_magnetRemaining, def.AbilityDuration);
                    _magnetRadius = 10.5f;
                    _abilityActiveRemaining = def.AbilityDuration;
                    break;
                case AbilityType.Grapple: // Kai : récompenses à courte distance
                    _abilityActiveRemaining = 0f;
                    int collected = 0;
                    if (GM != null && GM.Track != null)
                        collected = GM.Track.CollectAllVisible();
                    PlaySfx("powerup", collected > 0 ? 1.2f : 0.9f);
                    break;
                case AbilityType.Sprint: // Amira : traverse les obstacles
                    _sprintRemaining = def.AbilityDuration;
                    _abilityActiveRemaining = def.AbilityDuration;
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

        /// <summary>Ancien API (GameManager.CollectItem) : délègue au PowerUpManager.</summary>
        public void ApplyPowerUp(PowerUpType type)
        {
            FrostPowerUpType frost = PowerUpManager.FromLegacy(type);
            if (frost != FrostPowerUpType.None) PowerUps.Activate(frost);
        }

        /// <summary>Effet physique d'un power-up (appelé par PowerUpManager).</summary>
        internal void ApplyPowerUpEffect(FrostPowerUpType type, float duration)
        {
            switch (type)
            {
                case FrostPowerUpType.Magnet:
                    _magnetRemaining = Mathf.Max(_magnetRemaining, duration);
                    if (_abilityActiveRemaining <= 0f) _magnetRadius = 9f;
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
                case FrostPowerUpType.JetpackPlane:
                    _jetRemaining = duration;
                    _jetDuration = Mathf.Max(0.1f, duration);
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
            }
            UpdatePowerVisuals(0f);
        }

        /// <summary>Fin d'un power-up (appelé par PowerUpManager).</summary>
        internal void OnPowerUpEffectExpired(FrostPowerUpType type)
        {
            if (type == FrostPowerUpType.ChristmasRocket && _rocketRemaining > 0f)
            {
                _rocketRemaining = 0f;
                _graceRemaining = Mathf.Max(_graceRemaining, GraceAfterRocketSeconds);
            }
            else if (type == FrostPowerUpType.Hoverboard && _hoverRemaining > 0f)
            {
                _hoverRemaining = 0f;
                _graceRemaining = Mathf.Max(_graceRemaining, 0.9f);
                if (_grounded)
                    transform.position = new Vector3(transform.position.x,
                        _supportHeight, 0f);
                PlayAnim("run", true);
            }
            else if (type == FrostPowerUpType.JetpackPlane && _jetRemaining > 0f)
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
            RefreshSpeedBoost();
            UpdatePowerVisuals(0f);
        }

        private const float HoverOffset = 0.30f;
        private const float JetCruiseHeight = 4.35f;

        private void RefreshSpeedBoost()
        {
            if (GM != null)
                GM.SetSprintBoost(IsSprinting || IsRocketing ||
                                  IsHoverboarding || IsJetFlying);
        }

        /// <summary>Consomme le bouclier sur un choc. True si le choc est absorbé.</summary>
        public bool ConsumeShield()
        {
            bool fromPowerUp = PowerUps.IsActive(FrostPowerUpType.IceShield);
            if (!fromPowerUp && _shieldRemaining <= 0f) return false;
            if (fromPowerUp) PowerUps.NotifyShieldConsumed();
            _shieldRemaining = 0f;
            if (_abilityActiveRemaining > 0f && Definition.Ability == AbilityType.IceShield)
                _abilityActiveRemaining = 0f;
            _graceRemaining = GraceAfterShieldSeconds;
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
            TickLean(dt);

            if (_animator != null)
            {
                _animator.SetSpeedFactor(CurrentSpeedFactor());
                _animator.SetGroundHeight(_supportHeight);
                if (IsJetFlying) PlayAnim("jet");
                else if (IsHoverboarding) PlayAnim("hover");
                else if (_grounded && !IsSliding && Time.time >= _stumbleUntil) PlayAnim("run");
            }
            UpdatePowerVisuals(dt);
            UpdateCameraFov(dt);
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
            _invincibleRemaining = Mathf.Max(0f, _invincibleRemaining - dt);
            _boostKickRemaining = Mathf.Max(0f, _boostKickRemaining - dt);
            _hoverRemaining = Mathf.Max(0f, _hoverRemaining - dt);
            _jetRemaining = Mathf.Max(0f, _jetRemaining - dt);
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
                    Mathf.Max(JetCruiseHeight, _supportHeight + 2.2f), factor) + bob;
                _verticalVelocity = dt > 0f ? (targetY - pos.y) / dt : 0f;
                pos.y = targetY;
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
                IsHoverboarding || IsJetFlying) target = BoostCameraFov;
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

            if (IsJetFlying && !_dead)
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
