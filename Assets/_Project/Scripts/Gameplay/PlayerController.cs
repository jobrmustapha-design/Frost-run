using System;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Joueur fixe en Z = 0 : le monde défile vers lui (TrackManager).
    /// Le GameObject racine porte ce composant ; le modèle du héros est un
    /// enfant posé par CharacterManager (origine au sol, face vers +Z).
    /// Position racine : x = voie interpolée, y = hauteur de saut, z = 0.
    ///
    /// API SUPPOSÉE de l'expert DA :
    ///  - HeroAnimator : PlayRun(), PlayJump(), PlaySlide(), PlayStumble(),
    ///    PlayCrash(), PlayCelebrate(), PlayIdle(), SetSpeedFactor(float).
    /// Le grappin délègue à TrackManager.CollectAllVisible().
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        // ---- État exposé (TrackManager / UI) ----
        public HeroId Hero { get; private set; }
        public int CurrentLane { get; private set; }          // voie cible -1/0/+1
        public float LaneX { get { return transform.position.x; } }
        public float JumpHeight { get { return transform.position.y; } }
        public bool IsJumping { get { return _verticalVelocity != 0f || JumpHeight > 0.001f; } }
        public bool IsGrounded { get { return !IsJumping; } }
        public bool IsSliding { get { return _slideRemaining > 0f; } }
        public bool HasShield { get { return _shieldRemaining > 0f; } }
        public bool IsSprinting { get { return _sprintRemaining > 0f; } }
        public bool IsInvincible { get { return IsSprinting || _graceRemaining > 0f; } }
        public bool HasMagnet { get { return _magnetRemaining > 0f; } }
        public float MagnetRadius { get { return _magnetRadius; } }

        public float AbilityCharge { get; private set; }      // jauge 0..1
        public float AbilityCooldownRemaining { get; private set; }
        public bool IsAbilityReady
        {
            get { return AbilityCharge >= 1f && AbilityCooldownRemaining <= 0f; }
        }

        public float BootsRemaining { get { return _bootsRemaining; } }
        public float ScoreX2Remaining { get { return _scoreX2Remaining; } }
        public float ShieldRemaining { get { return _shieldRemaining; } }
        public float MagnetRemaining { get { return _magnetRemaining; } }
        public float SprintRemaining { get { return _sprintRemaining; } }
        public bool IceSliding { get { return _iceRemaining > 0f; } }

        /// <summary>Dernière correction de voie (rafale du désert, TrackManager).</summary>
        public float LastLaneChangeTime { get; private set; }
        public int LastLaneChangeDirection { get; private set; }

        /// <summary>Désactiver si un rig caméra du bootstrap gère déjà le FOV.</summary>
        public bool ControlCameraFov = true;

        public event Action OnJump;
        public event Action OnLand;
        public event Action<int> OnLaneChanged;

        // ---- Réglages de game feel ----
        private const float Gravity = -32f;
        private const float JumpVelocity = 11.5f;        // hauteur ~2,07 m, air ~0,72 s
        private const float BootsJumpVelocity = 13.8f;   // hauteur ~2,98 m
        private const float SlideSeconds = 0.75f;
        private const float SlamVelocity = -19f;
        private const float InputBufferSeconds = 0.18f;
        private const float GraceAfterShieldSeconds = 1.5f;
        private const float GraceAfterReviveSeconds = 2f;
        private const float BaseCameraFov = 60f;
        private const float SprintCameraFov = 72f;

        private HeroAnimator _animator;
        private string _lastAnimState;
        private bool _inputWired;
        private bool _dead;

        private float _laneVelocityX;
        private float _verticalVelocity;
        private float _slideRemaining;
        private float _iceRemaining;
        private float _graceRemaining;
        private float _bootsRemaining;
        private float _scoreX2Remaining;
        private float _shieldRemaining;
        private float _magnetRemaining;
        private float _magnetRadius = 8f;
        private float _sprintRemaining;
        private float _abilityActiveRemaining; // durée d'effet en cours (hors grappin)
        private bool _slideOnLand;
        private float _bufferedJumpUntil = -1f;
        private float _peakHeight;
        private float _stumbleUntil;

        private Camera _camera;
        private GameObject _shieldBubble;
        private GameObject _magnetRing;
        private float _visualTime;

        private GameManager GM { get { return GameManager.Instance; } }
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
            if (input == null) return; // réessayé chaque frame dans Update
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
            _lastAnimState = null; // nouvel animateur : forcer le prochain appel
            if (_animator == null) return;
            if (GM != null && GM.State == GameState.Playing) PlayAnim("run");
            else if (_dead) PlayAnim("crash", true);
            else PlayAnim("idle");
        }

        public void SetHero(HeroId hero)
        {
            Hero = hero;
        }

        // ================= Cycle de partie =================

        public void ResetForRun()
        {
            _dead = false;
            CurrentLane = 0;
            _laneVelocityX = 0f;
            _verticalVelocity = 0f;
            _slideRemaining = 0f;
            _iceRemaining = 0f;
            _graceRemaining = 0f;
            _bootsRemaining = 0f;
            _scoreX2Remaining = 0f;
            _shieldRemaining = 0f;
            _magnetRemaining = 0f;
            _sprintRemaining = 0f;
            _abilityActiveRemaining = 0f;
            AbilityCharge = 0f;
            AbilityCooldownRemaining = 0f;
            _slideOnLand = false;
            _bufferedJumpUntil = -1f;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            if (GM != null) GM.SetSprintBoost(false);
            UpdatePowerVisuals(0f);
        }

        /// <summary>Reprise après ContinueWithStars : recentré, invincible brièvement.</summary>
        public void Revive()
        {
            _dead = false;
            CurrentLane = 0;
            _verticalVelocity = 0f;
            _slideRemaining = 0f;
            _graceRemaining = GraceAfterReviveSeconds;
            transform.position = new Vector3(0f, 0f, 0f);
            PlayAnim("run");
        }

        public void Crash()
        {
            _dead = true;
            _slideRemaining = 0f;
            if (GM != null) GM.SetSprintBoost(false);
            _sprintRemaining = 0f;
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
            if (next == CurrentLane) return; // déjà au bord : pas de sfx parasite
            CurrentLane = next;
            LastLaneChangeTime = Time.time;
            LastLaneChangeDirection = direction;
            PlaySfx("lane", direction > 0 ? 1.06f : 0.94f);
            if (OnLaneChanged != null) OnLaneChanged.Invoke(CurrentLane);
        }

        /// <summary>Rafale du désert : poussée forcée d'une voie (TrackManager).</summary>
        public void PushLane(int direction)
        {
            if (_dead) return;
            int next = Mathf.Clamp(CurrentLane + direction, -1, 1);
            if (next == CurrentLane)
            {
                Stumble(); // déjà contre le bord : trébuchement sans crash
                return;
            }
            CurrentLane = next;
            PlaySfx("lane", 0.8f);
            if (OnLaneChanged != null) OnLaneChanged.Invoke(CurrentLane);
        }

        public void Jump()
        {
            if (!CanAct) return;
            if (IsGrounded) DoJump();
            else _bufferedJumpUntil = Time.time + InputBufferSeconds;
        }

        private void DoJump()
        {
            _slideRemaining = 0f;
            _slideOnLand = false;
            _verticalVelocity = _bootsRemaining > 0f ? BootsJumpVelocity : JumpVelocity;
            _peakHeight = 0f;
            PlayAnim("jump", true);
            PlaySfx("jump");
            if (GM != null) GM.RegisterJump();
            if (OnJump != null) OnJump.Invoke();
        }

        public void Slide()
        {
            if (!CanAct) return;
            if (!IsGrounded)
            {
                // Chute rapide + glissade à l'atterrissage.
                _verticalVelocity = Mathf.Min(_verticalVelocity, SlamVelocity);
                _slideOnLand = true;
                return;
            }
            StartSlide();
        }

        private void StartSlide()
        {
            _slideRemaining = SlideSeconds;
            PlayAnim("slide", true);
            PlaySfx("slide");
        }

        /// <summary>Rampe franchie : impulsion automatique, sans crash.</summary>
        public void LaunchFromRamp()
        {
            if (_dead) return;
            _slideRemaining = 0f;
            _verticalVelocity = JumpVelocity * 1.18f;
            _peakHeight = 0f;
            PlayAnim("jump", true);
            PlaySfx("jump", 1.25f);
        }

        public void Stumble()
        {
            if (_dead) return;
            _stumbleUntil = Time.time + 0.45f; // ne pas écraser l'anim par PlayRun
            PlayAnim("stumble", true);
        }

        /// <summary>Plaque de glace franchie : les voies glissent un moment.</summary>
        public void SetIceSliding(float seconds)
        {
            _iceRemaining = Mathf.Max(_iceRemaining, seconds);
        }

        // ================= Capacité spéciale =================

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
                case AbilityType.IceShield:
                    _shieldRemaining = Mathf.Max(_shieldRemaining, def.AbilityDuration);
                    _abilityActiveRemaining = def.AbilityDuration;
                    break;
                case AbilityType.Magnet:
                    _magnetRemaining = Mathf.Max(_magnetRemaining, def.AbilityDuration);
                    _magnetRadius = 10f;
                    _abilityActiveRemaining = def.AbilityDuration;
                    break;
                case AbilityType.Grapple:
                    _abilityActiveRemaining = 0f; // instantané
                    int collected = 0;
                    if (GM != null && GM.Track != null)
                        collected = GM.Track.CollectAllVisible();
                    PlaySfx("powerup", collected > 0 ? 1.2f : 0.9f);
                    break;
                case AbilityType.Sprint:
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

        // ================= Power-ups temporaires =================

        public void ApplyPowerUp(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Boots:
                    _bootsRemaining = 8f;
                    break;
                case PowerUpType.ScoreX2:
                    _scoreX2Remaining = 10f;
                    break;
                case PowerUpType.Shield:
                    _shieldRemaining = Mathf.Max(_shieldRemaining, 12f);
                    break;
                case PowerUpType.Magnet:
                    _magnetRemaining = Mathf.Max(_magnetRemaining, 8f);
                    if (_abilityActiveRemaining <= 0f) _magnetRadius = 8f;
                    break;
            }
            UpdatePowerVisuals(0f);
        }

        /// <summary>Consomme le bouclier sur un choc. True si le choc est absorbé.</summary>
        public bool ConsumeShield()
        {
            if (!HasShield) return false;
            _shieldRemaining = 0f;
            if (_abilityActiveRemaining > 0f && Definition.Ability == AbilityType.IceShield)
                _abilityActiveRemaining = 0f;
            _graceRemaining = GraceAfterShieldSeconds;
            Stumble();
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
                // Course sur place pendant le compte à rebours.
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

            TickTimers(dt);
            TickLane(dt);
            TickVertical(dt);
            TickLean(dt);

            if (_animator != null)
            {
                _animator.SetSpeedFactor(CurrentSpeedFactor());
                if (IsGrounded && !IsSliding && Time.time >= _stumbleUntil) PlayAnim("run");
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
            AbilityCooldownRemaining = Mathf.Max(0f, AbilityCooldownRemaining - dt);
            _abilityActiveRemaining = Mathf.Max(0f, _abilityActiveRemaining - dt);

            if (_sprintRemaining > 0f)
            {
                _sprintRemaining -= dt;
                if (_sprintRemaining <= 0f)
                {
                    _sprintRemaining = 0f;
                    if (GM != null) GM.SetSprintBoost(false);
                }
            }
        }

        private void TickLane(float dt)
        {
            // Ressort amorti : critique en temps normal, sous-amorti sur glace
            // (léger dépassement = sensation de glisse, mais contrôlable).
            float targetX = TrackLayout.LaneX(CurrentLane);
            float stiffness = IceSliding ? 85f : 190f;
            float damping = IceSliding ? 9.5f : 27.5f;
            float accel = stiffness * (targetX - transform.position.x) - damping * _laneVelocityX;
            _laneVelocityX += accel * dt;
            float x = transform.position.x + _laneVelocityX * dt;
            x = Mathf.Clamp(x, -TrackLayout.LaneWidth * 1.35f, TrackLayout.LaneWidth * 1.35f);
            transform.position = new Vector3(x, transform.position.y, 0f);
        }

        private void TickVertical(float dt)
        {
            if (IsGrounded && _verticalVelocity == 0f)
            {
                if (_bufferedJumpUntil >= Time.time)
                {
                    _bufferedJumpUntil = -1f;
                    DoJump();
                }
                else return;
            }

            _verticalVelocity += Gravity * dt;
            float y = transform.position.y + _verticalVelocity * dt;
            _peakHeight = Mathf.Max(_peakHeight, y);

            if (y <= 0f)
            {
                y = 0f;
                _verticalVelocity = 0f;
                transform.position = new Vector3(transform.position.x, 0f, 0f);
                if (_peakHeight > 0.45f) PlaySfx("land");
                if (OnLand != null) OnLand.Invoke();
                if (_slideOnLand)
                {
                    _slideOnLand = false;
                    StartSlide();
                }
                else if (_bufferedJumpUntil >= Time.time)
                {
                    _bufferedJumpUntil = -1f;
                    DoJump();
                }
                else if (!IsSliding && Time.time >= _stumbleUntil)
                {
                    PlayAnim("run");
                }
                return;
            }

            transform.position = new Vector3(transform.position.x, y, 0f);
        }

        private void TickLean(float dt)
        {
            // Inclinaison latérale selon la vitesse de voie + tangage en l'air.
            float roll = Mathf.Clamp(-_laneVelocityX * 2.4f, -20f, 20f);
            float pitch = 0f;
            if (!IsGrounded)
                pitch = _verticalVelocity > 0f ? -7f : 9f;
            Quaternion target = Quaternion.Euler(pitch, 0f, roll);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-10f * dt));
        }

        private float CurrentSpeedFactor()
        {
            if (GM == null) return 1f;
            float baseSpeed = GameCatalog.Track(GM.CurrentTrack).BaseSpeed;
            return Mathf.Clamp(GM.EffectiveSpeed / baseSpeed, 0.8f, 1.65f);
        }

        private void UpdateCameraFov(float dt)
        {
            if (!ControlCameraFov) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            float target = IsSprinting ? SprintCameraFov : BaseCameraFov;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, target, 1f - Mathf.Exp(-4.5f * dt));
        }

        // ================= Visuels procéduraux (bouclier / aimant) =================

        private void UpdatePowerVisuals(float dt)
        {
            _visualTime += dt;

            if (HasShield && !_dead)
            {
                if (_shieldBubble == null) _shieldBubble = BuildShieldBubble();
                _shieldBubble.SetActive(true);
                float pulse = 1.65f + Mathf.Sin(_visualTime * 5f) * 0.07f;
                _shieldBubble.transform.localScale = new Vector3(pulse, pulse, pulse);
                _shieldBubble.transform.localPosition = new Vector3(0f, 1.05f, 0f);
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
                _magnetRing.transform.Rotate(0f, 140f * dt, 0f, Space.Self);
            }
            else if (_magnetRing != null)
            {
                _magnetRing.SetActive(false);
            }
        }

        private GameObject BuildShieldBubble()
        {
            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name = "ShieldBubble";
            Destroy(bubble.GetComponent<Collider>());
            bubble.transform.SetParent(transform, false);
            Renderer renderer = bubble.GetComponent<Renderer>();
            renderer.sharedMaterial = TrackManager.UrpMaterial(
                DesignSystem.ElectricCyan, 0.28f, DesignSystem.ElectricCyan, 0.6f);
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
                    new Vector3(Mathf.Cos(angle) * 1.05f, 0f, Mathf.Sin(angle) * 1.05f);
                bead.transform.localScale = new Vector3(0.16f, 0.16f, 0.16f);
                Renderer renderer = bead.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return ring;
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
                default: _animator.PlayIdle(); break;
            }
        }

        private void PlaySfx(string name, float pitch = 1f)
        {
            if (GM != null && GM.Audio != null) GM.Audio.PlaySfx(name, pitch);
        }
    }
}
