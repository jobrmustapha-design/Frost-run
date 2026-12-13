using System;
using UnityEngine;

namespace PereNoelDash
{
    public enum ChaserState { Hidden, Intro, Chasing, Danger, Capturing, Celebrating }

    /// <summary>
    /// POURSUITE — « Givre », le yéti-gobelin voleur de cadeaux, court
    /// réellement derrière le héros (façon Subway Surfers), suit sa voie
    /// avec un retard de 0,32 s, mime ses sauts et glissades, se rapproche
    /// à chaque erreur et le capture après plusieurs erreurs rapprochées.
    ///
    /// Repère : le joueur est fixe en z = 0, la caméra vers z = -5,9.
    /// Gap = distance derrière le joueur (m) ; position z = -Gap.
    /// ÉQUILIBRAGE (réglable dans l'inspecteur) :
    ///   Gap de départ ............ 2,90 m (bien visible, premier plan)
    ///   Danger (alerte+grognement) 1,70 m
    ///   Capture ................... 0,85 m
    ///   Disparition (sous caméra).. ~3,65 m ; recul max 4,60 m
    ///   Trébuchement .............. -0,85 m (fermeture à 3,4 m/s)
    ///   Collision non fatale ...... -1,06 m (NotifyCollision)
    ///   => 3 erreurs rapprochées depuis le départ = capture
    ///      (2,90 -> 2,05 -> 1,20 -> capture), 2 si déjà en danger.
    ///   Récupération .............. après 2,0 s sans erreur, +0,20 m/s
    ///      (x1,8 en sprint) : ~8 s de jeu propre pour le faire reculer
    ///      hors cadre depuis le départ, ~14 s depuis le danger.
    ///   Bonus / power-up .......... +0,65 m et annule la fermeture en cours
    ///   Erreur quand il est caché.. il resurgit en trombe jusqu'à 1,95 m
    ///      (rugissement + secousse caméra), sans capture immédiate.
    ///
    /// BRANCHEMENT (coordinateur) : ajouter ce composant à un GameObject
    /// (ou ChaserController.Ensure()) suffit : intro, course, recul en jeu
    /// propre, bonus (OnCollect), frôlements, et erreurs via les événements
    /// PlayerController.OnStumble(int) / OnCrash(string) auxquels il
    /// s'abonne tout seul (contrat RegisterHit : 3 erreurs en 7 s ou
    /// obstacle plein rapide = OnCrash -> capture animée -> GameOver).
    /// Le HUD est alimenté via IChaserHudProvider (UiIntegration.Chaser)
    /// et UIManager.NotifyChaser poussé à chaque changement d'alerte.
    /// API manuelle conservée pour les cas hors RegisterHit :
    /// NotifyStumble() / NotifyCollision() / NotifyShieldBroken() /
    /// NotifyBonus() / NotifyCleanRun(s) / ForceCapture().
    /// Caméra : lire Threat01 / RecommendedCameraShake chaque frame ou
    /// s'abonner à OnCameraThreat(threat01, gap).
    /// </summary>
    public class ChaserController : MonoBehaviour, IChaserHudProvider
    {
        public static ChaserController Instance { get; private set; }

        /// <summary>Crée le poursuivant s'il n'existe pas encore.</summary>
        public static ChaserController Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Chaser");
            return go.AddComponent<ChaserController>();
        }

        [Header("Équilibrage poursuite (mètres derrière le joueur)")]
        public float StartGap = 3.30f;
        public float DangerGap = 1.70f;
        public float CaptureGap = 0.85f;
        public float SafeGap = 4.60f;          // recul max (hors cadre)
        public float VisibleGap = 3.55f;       // en dessous : visible caméra
        public float ReentryGap = 1.95f;       // resurgit jusqu'ici après erreur
        public float StumblePenalty = 0.85f;
        public float ClosingSpeed = 3.4f;      // m/s quand il fond sur le joueur
        public float RecoveryDelay = 2.0f;     // s sans erreur avant recul
        public float RecoveryRate = 0.20f;     // m/s de recul en jeu propre
        public float BonusPushback = 0.65f;
        public float LaneDelay = 0.32f;        // retard de suivi de voie (s)
        public float CaptureGameOverDelay = 1.15f;

        // ---- État exposé ----
        public float Gap { get { return _gap; } }
        public float Threat01 { get { return _threat01; } }
        public bool IsVisible { get { return _visible; } }
        public bool IsDanger { get { return _mode == Mode.Chasing && _gap <= DangerGap; } }
        public bool IsCapturing { get { return _mode == Mode.Capturing || _mode == Mode.Celebrating; } }
        public int StumblesThisRun { get; private set; }
        public float TimeSinceLastStumble { get { return _sinceStumble; } }
        /// <summary>Amplitude de secousse caméra conseillée (0..~0,06).</summary>
        public float RecommendedCameraShake
        {
            get { return _threat01 * _threat01 * 0.045f + (_pendingClose > 0.01f ? 0.02f : 0f); }
        }
        /// <summary>Distance derrière le joueur (HUD).</summary>
        public float DistanceBehind { get { return _gap; } }
        /// <summary>Proximité 0..1 (HUD) : = Threat01.</summary>
        public float Proximity01 { get { return _threat01; } }
        public UiChaserAlert AlertLevel
        {
            get
            {
                if (_mode == Mode.Capturing || _mode == Mode.Celebrating)
                    return UiChaserAlert.Caught;
                if (_mode != Mode.Chasing && _mode != Mode.Intro)
                    return UiChaserAlert.None;
                if (IsDanger) return UiChaserAlert.Danger;
                if (_visible) return UiChaserAlert.Near;
                return UiChaserAlert.Far;
            }
        }

        /// <summary>Provider HUD (UiIntegration.Chaser, demandé par l'agent UI).</summary>
        public bool TryGetChaser(out UiChaserState state)
        {
            state = new UiChaserState
            {
                IsChasing = _mode == Mode.Chasing || _mode == Mode.Intro
                            || _mode == Mode.Capturing,
                DistanceMeters = _gap,
                Proximity01 = _threat01,
                Alert = AlertLevel
            };
            return state.IsChasing;
        }

        public ChaserState State
        {
            get
            {
                switch (_mode)
                {
                    case Mode.Intro: return ChaserState.Intro;
                    case Mode.Capturing: return ChaserState.Capturing;
                    case Mode.Celebrating: return ChaserState.Celebrating;
                    case Mode.Chasing:
                        if (!_visible) return ChaserState.Hidden;
                        return IsDanger ? ChaserState.Danger : ChaserState.Chasing;
                    default: return ChaserState.Hidden;
                }
            }
        }

        public event Action<float> OnThreatChanged;            // threat01
        public event Action<float, float> OnCameraThreat;      // (threat01, gap)
        public event Action OnDangerEntered;
        public event Action OnBecameVisible;
        public event Action OnBecameHidden;
        public event Action<int, float> OnStumbleReaction;     // (nb erreurs, gap visé)
        public event Action OnCaptureStarted;
        public event Action OnCaptureCompleted;

        private enum Mode { Hidden, Intro, Chasing, Capturing, Celebrating }

        private Mode _mode = Mode.Hidden;
        private ChaserModel _model;
        private GameManager _gm;
        private PlayerController _player;
        private bool _wired;
        private float _gap = 4.6f;
        private float _pendingClose;       // mètres restant à fermer (erreur)
        private float _pendingRetreat;     // mètres restant à reculer (bonus)
        private float _sinceStumble = 99f;
        private float _threat01;
        private float _lastThreatSent = -1f;
        private bool _visible;
        private bool _wasDanger;
        private float _x, _xVelocity, _y, _slide01, _air01, _leanX;
        private float _roar01, _capture01, _celebrate01, _captureTime;
        private bool _gameOverSent;
        private float _growlTimer = 2f, _phraseCooldown, _hudPushTimer;
        private string _captureCause;
        private bool _playerWired;
        private float _introTime;

        // Historique joueur (voie/hauteur/glissade) pour le suivi retardé.
        private struct Sample { public float T, X, Ground, Air; public bool Sliding; }
        private readonly Sample[] _history = new Sample[160];
        private int _historyHead, _historyCount;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            transform.localScale = Vector3.one * 0.80f; // impressionnant sans masquer le héros
            _model = ChaserModel.Build(transform);
            _model.SetVisible(false);
            transform.position = new Vector3(0f, 0f, -SafeGap);
            UiIntegration.Chaser = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unwire();
        }

        // ================= Branchement automatique =================

        private void TryWire()
        {
            if (_wired) return;
            _gm = GameManager.Instance;
            if (_gm == null) return;
            _player = _gm.Player;
            _gm.OnRunStarted += HandleRunStarted;
            _gm.OnStateChanged += HandleStateChanged;
            _gm.OnCollect += HandleCollect;
            _gm.OnNearMiss += HandleNearMiss;
            _gm.OnCrash += HandleCrash;
            WirePlayer();
            _wired = true;
        }

        private void Unwire()
        {
            if (!_wired || _gm == null) return;
            _gm.OnRunStarted -= HandleRunStarted;
            _gm.OnStateChanged -= HandleStateChanged;
            _gm.OnCollect -= HandleCollect;
            _gm.OnNearMiss -= HandleNearMiss;
            _gm.OnCrash -= HandleCrash;
            if (_playerWired && _player != null)
            {
                _player.OnStumble -= HandlePlayerStumble;
                _player.OnCrash -= HandlePlayerCrash;
            }
            _playerWired = false;
            if (UiIntegration.Chaser == this) UiIntegration.Chaser = null;
            _wired = false;
        }

        /// <summary>Joueur explicite (tests / coordinateur). Sinon GameManager.Player.</summary>
        public void SetPlayer(PlayerController player)
        {
            if (_playerWired && _player != null && _player != player)
            {
                _player.OnStumble -= HandlePlayerStumble;
                _player.OnCrash -= HandlePlayerCrash;
                _playerWired = false;
            }
            _player = player;
            WirePlayer();
        }

        private void WirePlayer()
        {
            if (_playerWired || _player == null) return;
            _player.OnStumble += HandlePlayerStumble;
            _player.OnCrash += HandlePlayerCrash;
            _playerWired = true;
        }

        // Erreur comptée par RegisterHit : la distance cible suit le nombre
        // d'erreurs récentes (1 -> ~2,05 m, 2 -> ~1,20 m, 3 = OnCrash).
        private void HandlePlayerStumble(int recentErrors)
        {
            if (_mode != Mode.Chasing && _mode != Mode.Intro) return;
            if (_mode == Mode.Intro) _mode = Mode.Chasing;
            StumblesThisRun++;
            _sinceStumble = 0f;
            _pendingRetreat = 0f;
            _roar01 = 1f;
            float targetGap = Mathf.Max(CaptureGap + 0.30f,
                StartGap - recentErrors * StumblePenalty);
            if (_gap > VisibleGap)
            {
                _gap = VisibleGap + 0.15f; // resurgit dans le cadre
                targetGap = Mathf.Max(targetGap, ReentryGap - (recentErrors - 1) * StumblePenalty);
            }
            _pendingClose = Mathf.Max(_pendingClose, _gap - targetGap);
            if (_player != null)
                EffectsManager.Instance.PlayStumble(
                    _player.transform.position + Vector3.up * 0.9f);
            AudioManager.Instance.PlayChaserGrowl(Mathf.Clamp01(_threat01 + 0.4f));
            PushHudState(true);
            if (OnStumbleReaction != null)
                OnStumbleReaction.Invoke(recentErrors, targetGap);
        }

        // Crash fatal (3e erreur / obstacle plein rapide) : capture animée,
        // puis GameOver appelé par TickCapture si TrackManager ne l'a pas
        // déjà fait. La cause d'origine est conservée.
        private void HandlePlayerCrash(string cause)
        {
            if (_mode == Mode.Capturing || _mode == Mode.Celebrating) return;
            _captureCause = cause;
            if (_mode == Mode.Hidden)
            {
                _mode = Mode.Chasing;
                _gap = Mathf.Min(_gap, VisibleGap);
                _model.SetVisible(true);
            }
            StartCapture();
        }

        private void PushHudState(bool force)
        {
            _hudPushTimer -= Time.deltaTime;
            if (!force && _hudPushTimer > 0f) return;
            _hudPushTimer = 0.25f;
            if (_gm != null && _gm.UI != null)
            {
                UiChaserState state;
                TryGetChaser(out state);
                _gm.UI.NotifyChaser(state);
            }
        }

        private void HandleRunStarted(HeroId hero) { BeginRun(); }

        private void HandleStateChanged(GameState before, GameState after)
        {
            if (after == GameState.Home || after == GameState.CharacterSelect
                || after == GameState.Boot)
            {
                Hide();
            }
            else if (after == GameState.Countdown && _mode == Mode.Celebrating)
            {
                BeginRun(); // reprise après capture (ContinueWithStars)
            }
            else if (after == GameState.Playing && _mode == Mode.Intro)
            {
                _mode = Mode.Chasing;
            }
        }

        private void HandleCollect(CollectibleType type, PowerUpType powerUp)
        {
            if (type == CollectibleType.GoldenGift) NotifyBonus(1.2f);
            else if (type == CollectibleType.PowerUp) NotifyBonus(1f);
            else if (type == CollectibleType.Star) NotifyBonus(0.18f);
        }

        private void HandleNearMiss() { NotifyBonus(0.22f); }

        private void HandleCrash(string cause)
        {
            // Crash classique (pas notre capture) : s'il était là, il célèbre.
            if (_mode == Mode.Chasing && _visible)
            {
                _mode = Mode.Celebrating;
                _pendingClose = 0f;
            }
            else if (_mode != Mode.Capturing)
            {
                Hide();
            }
        }

        // ================= API publique erreurs / bonus =================

        /// <summary>Début de partie : visible derrière le joueur dès le compte à rebours.</summary>
        public void BeginRun()
        {
            _mode = Mode.Intro;
            _gap = VisibleGap + 0.25f;
            _pendingClose = 0f;
            _pendingRetreat = 0f;
            _sinceStumble = 99f;
            _capture01 = 0f;
            _celebrate01 = 0f;
            _captureTime = 0f;
            _gameOverSent = false;
            _captureCause = null;
            _introTime = 0f;
            _roar01 = 1f;
            _growlTimer = 1.2f;
            StumblesThisRun = 0;
            _historyCount = 0;
            _historyHead = 0;
            _x = _player != null ? _player.LaneX : 0f;
            _y = 0f;
            _model.SetVisible(true);
            AudioManager.Instance.PlayChaserGrowl(0.35f);
        }

        public void Hide()
        {
            _mode = Mode.Hidden;
            _pendingClose = 0f;
            _pendingRetreat = 0f;
            _threat01 = 0f;
            SetVisibleFlag(false);
            _model.SetVisible(false);
            AudioManager.Instance.SetChaseThreat(0f);
        }

        /// <summary>
        /// Trébuchement / choc absorbé (bouclier, bord de piste...).
        /// Retourne true si la capture est inévitable (ne pas appeler
        /// GameOver : la séquence de capture s'en charge).
        /// </summary>
        public bool NotifyStumble(float severity = 1f)
        {
            if (_mode != Mode.Chasing && _mode != Mode.Intro) return false;
            if (_mode == Mode.Intro) _mode = Mode.Chasing;
            StumblesThisRun++;
            _sinceStumble = 0f;
            _pendingRetreat = 0f;
            _roar01 = 1f;

            if (_gap > VisibleGap)
            {
                // Il était hors cadre : il resurgit en trombe, menaçant
                // mais sans capture immédiate (première erreur = alerte).
                _gap = VisibleGap + 0.15f;
                _pendingClose = Mathf.Max(0f, _gap - ReentryGap);
                EffectsManager.Instance.RequestShake(0.05f, 0.35f);
            }
            else
            {
                _pendingClose += StumblePenalty * Mathf.Max(0.1f, severity);
            }

            // Réaction de peur du héros + sons + effets.
            if (_player != null)
            {
                _player.Stumble();
                HeroAnimator animator = _player.GetComponentInChildren<HeroAnimator>(true);
                if (animator != null) animator.PlayStumble();
                EffectsManager.Instance.PlayStumble(_player.transform.position + Vector3.up * 0.9f);
            }
            AudioManager.Instance.PlayStumble();
            AudioManager.Instance.PlayChaserGrowl(Mathf.Clamp01(_threat01 + 0.35f));
            if (OnStumbleReaction != null)
                OnStumbleReaction.Invoke(StumblesThisRun, _gap - _pendingClose);
            return _gap - _pendingClose <= CaptureGap;
        }

        /// <summary>
        /// Collision avec un obstacle. À appeler À LA PLACE du GameOver
        /// immédiat : true = capture inévitable (le poursuivant termine la
        /// partie après son animation) ; false = le héros trébuche et continue.
        /// </summary>
        public bool NotifyCollision()
        {
            bool captured = NotifyStumble(1.25f);
            EffectsManager.Instance.RequestShake(0.09f, 0.45f);
            if (_player != null)
                EffectsManager.Instance.PlayCrash(_player.transform.position + Vector3.up * 0.8f);
            return captured;
        }

        /// <summary>Bouclier consommé par un choc = erreur classique.</summary>
        public bool NotifyShieldBroken() { return NotifyStumble(0.9f); }

        /// <summary>Bonus ramassé : il recule et la fermeture en cours est annulée.</summary>
        public void NotifyBonus(float strength = 1f)
        {
            if (_mode != Mode.Chasing) return;
            _pendingClose = 0f;
            _pendingRetreat += BonusPushback * Mathf.Max(0f, strength);
        }

        /// <summary>Jeu propre prolongé signalé par le coordinateur (secondes).</summary>
        public void NotifyCleanRun(float seconds)
        {
            if (_mode != Mode.Chasing || seconds <= 0f) return;
            _pendingClose = Mathf.Max(0f, _pendingClose - seconds * 0.5f);
            _pendingRetreat += seconds * RecoveryRate * 0.6f;
        }

        /// <summary>Force la capture (tests, cinématique, fin de niveau).</summary>
        public void ForceCapture()
        {
            if (_mode == Mode.Chasing || _mode == Mode.Intro) StartCapture();
        }

        /// <summary>Positionne la distance (tests / réglage fin).</summary>
        public void SetGap(float gap, bool immediate = false)
        {
            gap = Mathf.Clamp(gap, CaptureGap, SafeGap);
            if (immediate) { _gap = gap; _pendingClose = 0f; _pendingRetreat = 0f; }
            else if (gap < _gap) _pendingClose = _gap - gap;
            else _pendingRetreat = gap - _gap;
        }

        // ================= Boucle =================

        private void Update()
        {
            TryWire();
            if (_player == null && _gm != null) _player = _gm.Player;
            WirePlayer();
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            GameState state = _gm != null ? _gm.State : GameState.Playing;
            if (state == GameState.Paused) return;

            RecordPlayerSample();
            _sinceStumble += dt;
            _phraseCooldown = Mathf.Max(0f, _phraseCooldown - dt);
            _roar01 = Mathf.Max(0f, _roar01 - dt * 1.6f);

            switch (_mode)
            {
                case Mode.Intro: TickIntro(dt, state); break;
                case Mode.Chasing: TickChasing(dt, state); break;
                case Mode.Capturing: TickCapture(dt); break;
                case Mode.Celebrating: TickCelebrate(dt); break;
                default: return;
            }

            UpdateThreat();
            PushHudState(false);
            Pose(dt, state);
        }

        private void TickIntro(float dt, GameState state)
        {
            _introTime += dt;
            // Il surgit derrière le héros pendant le compte à rebours.
            _gap = Mathf.MoveTowards(_gap, StartGap, 1.1f * dt);
            if (state == GameState.Playing) _mode = Mode.Chasing;
        }

        private void TickChasing(float dt, GameState state)
        {
            if (state != GameState.Playing) return;

            // Fermeture après erreur (rapide, lisible, terrifiante).
            if (_pendingClose > 0f)
            {
                float step = Mathf.Min(_pendingClose, ClosingSpeed * dt);
                _gap -= step;
                _pendingClose -= step;
                if (_gap <= CaptureGap)
                {
                    _gap = CaptureGap;
                    StartCapture();
                    return;
                }
            }
            // Recul bonus (rapide) puis recul jeu propre (lent, mérité).
            if (_pendingRetreat > 0f)
            {
                float step = Mathf.Min(_pendingRetreat, 2.4f * dt);
                _gap = Mathf.Min(SafeGap, _gap + step);
                _pendingRetreat -= step;
            }
            else if (_sinceStumble > RecoveryDelay && _gap < SafeGap)
            {
                float rate = RecoveryRate;
                if (_player != null && _player.IsSprinting) rate *= 1.8f;
                _gap = Mathf.Min(SafeGap, _gap + rate * dt);
            }

            // Grognements d'ambiance, de plus en plus fréquents quand il approche.
            if (_visible)
            {
                _growlTimer -= dt;
                if (_growlTimer <= 0f)
                {
                    _growlTimer = Mathf.Lerp(4.5f, 1.5f, _threat01);
                    AudioManager.Instance.PlayChaserGrowl(_threat01);
                }
            }
        }

        private void StartCapture()
        {
            _mode = Mode.Capturing;
            _captureTime = 0f;
            _pendingClose = 0f;
            _pendingRetreat = 0f;
            _roar01 = 1f;
            _model.SetVisible(true);
            SetVisibleFlag(true);
            AudioManager.Instance.PlayCapture();
            AudioManager.Instance.DuckMusic(0.35f, 1.6f);
            EffectsManager.Instance.RequestShake(0.11f, 0.6f);
            if (_player != null)
            {
                _player.Stumble();
                HeroAnimator animator = _player.GetComponentInChildren<HeroAnimator>(true);
                if (animator != null) animator.PlayStumble();
                EffectsManager.Instance.PlayCapture(_player.transform.position + Vector3.up * 1f);
            }
            if (OnCaptureStarted != null) OnCaptureStarted.Invoke();
        }

        private void TickCapture(float dt)
        {
            _captureTime += dt;
            _capture01 = Mathf.Clamp01(_captureTime / 0.55f);
            // Bond final : il se jette sur le héros et le serre contre lui.
            _gap = Mathf.MoveTowards(_gap, 0.62f, 2.6f * dt);
            if (_captureTime > 0.45f && _player != null)
            {
                HeroAnimator animator = _player.GetComponentInChildren<HeroAnimator>(true);
                if (animator != null && animator.State != HeroAnimState.Crash)
                    animator.PlayCrash();
            }
            if (!_gameOverSent && _captureTime >= CaptureGameOverDelay)
            {
                _gameOverSent = true;
                if (_gm != null && _gm.State == GameState.Playing)
                {
                    string cause = !string.IsNullOrEmpty(_captureCause)
                        ? _captureCause
                        : (_gm.Language == "en"
                            ? "Givre the gift thief caught you!"
                            : "Givre, le voleur de cadeaux, t'a attrapé !");
                    _gm.GameOver(cause);
                }
                if (OnCaptureCompleted != null) OnCaptureCompleted.Invoke();
                _mode = Mode.Celebrating;
            }
        }

        private void TickCelebrate(float dt)
        {
            _celebrate01 = Mathf.Min(1f, _celebrate01 + dt * 2.2f);
            _capture01 = Mathf.Max(0f, _capture01 - dt * 1.4f);
            _gap = Mathf.MoveTowards(_gap, 1.15f, 0.8f * dt);
        }

        // ================= Menace / visibilité =================

        private void UpdateThreat()
        {
            float target = (_mode == Mode.Chasing || _mode == Mode.Intro
                            || _mode == Mode.Capturing)
                ? Mathf.InverseLerp(3.4f, CaptureGap, _gap)
                : 0f;
            _threat01 = target;
            if (Mathf.Abs(_threat01 - _lastThreatSent) > 0.01f)
            {
                _lastThreatSent = _threat01;
                if (OnThreatChanged != null) OnThreatChanged.Invoke(_threat01);
                if (OnCameraThreat != null) OnCameraThreat.Invoke(_threat01, _gap);
            }
            AudioManager.Instance.SetChaseThreat(
                _mode == Mode.Chasing || _mode == Mode.Capturing ? _threat01 : 0f);

            bool visible = _gap < VisibleGap || _mode == Mode.Capturing
                           || _mode == Mode.Celebrating;
            if (_gap > VisibleGap + 0.3f && _mode == Mode.Chasing) visible = false;
            SetVisibleFlag(visible);
            _model.SetVisible(_gap < SafeGap - 0.05f || visible);

            bool danger = IsDanger;
            if (danger && !_wasDanger)
            {
                AudioManager.Instance.PlayChaserAlert();
                EffectsManager.Instance.RequestShake(0.045f, 0.3f);
                if (OnDangerEntered != null) OnDangerEntered.Invoke();
                if (_gm != null && _phraseCooldown <= 0f)
                {
                    _phraseCooldown = 14f;
                    _gm.EmitPhrase(_gm.Language == "en"
                        ? "He's right behind me!" : "Il est juste derrière moi !");
                }
            }
            _wasDanger = danger;
        }

        private void SetVisibleFlag(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            if (visible) { if (OnBecameVisible != null) OnBecameVisible.Invoke(); }
            else if (OnBecameHidden != null) OnBecameHidden.Invoke();
        }

        // ================= Suivi retardé + pose =================

        private void RecordPlayerSample()
        {
            if (_player == null) return;
            Sample s;
            s.T = Time.time;
            s.X = _player.LaneX;
            s.Ground = _player.GroundHeight;
            s.Air = _player.HeightAboveGround;
            s.Sliding = _player.IsSliding;
            _history[_historyHead] = s;
            _historyHead = (_historyHead + 1) % _history.Length;
            _historyCount = Mathf.Min(_historyCount + 1, _history.Length);
        }

        private Sample DelayedSample()
        {
            Sample fallback;
            fallback.T = Time.time;
            fallback.X = _player != null ? _player.LaneX : 0f;
            fallback.Ground = _player != null ? _player.GroundHeight : 0f;
            fallback.Air = 0f;
            fallback.Sliding = false;
            if (_historyCount == 0) return fallback;
            float targetT = Time.time - LaneDelay;
            Sample best = fallback;
            float bestDelta = float.MaxValue;
            for (int i = 0; i < _historyCount; i++)
            {
                int idx = (_historyHead - 1 - i + _history.Length * 2) % _history.Length;
                float delta = Mathf.Abs(_history[idx].T - targetT);
                if (delta < bestDelta) { bestDelta = delta; best = _history[idx]; }
                if (_history[idx].T < targetT - 0.1f) break;
            }
            return best;
        }

        private void Pose(float dt, GameState state)
        {
            Sample delayed = DelayedSample();
            bool capturing = _mode == Mode.Capturing || _mode == Mode.Celebrating;
            float targetX = capturing && _player != null ? _player.LaneX : delayed.X;
            float prevX = _x;
            _x = Mathf.SmoothDamp(_x, targetX, ref _xVelocity, 0.16f, 14f, dt);
            float xVel = dt > 0f ? (_x - prevX) / dt : 0f;
            _leanX = Mathf.Lerp(_leanX, Mathf.Clamp(-xVel * 2.2f, -16f, 16f),
                1f - Mathf.Exp(-8f * dt));
            _y = Mathf.Lerp(_y, delayed.Ground + delayed.Air * 0.82f,
                1f - Mathf.Exp(-14f * dt));
            _slide01 = Mathf.Lerp(_slide01, delayed.Sliding && !capturing ? 1f : 0f,
                1f - Mathf.Exp(-10f * dt));
            _air01 = Mathf.Lerp(_air01, delayed.Air > 0.28f && !capturing ? 1f : 0f,
                1f - Mathf.Exp(-10f * dt));

            float playerZ = _player != null ? _player.transform.position.z : 0f;
            transform.position = new Vector3(_x, _y, playerZ - _gap);
            float yaw = _player != null
                ? Mathf.Clamp((_player.LaneX - _x) * 7f, -16f, 16f) : 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            float speed01 = 0.45f;
            if (_gm != null)
            {
                TrackDefinition def = GameCatalog.Track(_gm.CurrentTrack);
                speed01 = Mathf.Clamp01((_gm.EffectiveSpeed - def.BaseSpeed * 0.7f)
                                        / Mathf.Max(1f, def.MaxSpeed - def.BaseSpeed * 0.7f));
            }
            bool running = _mode == Mode.Intro || _mode == Mode.Chasing
                           || (_mode == Mode.Capturing && _capture01 < 0.6f);
            if (state == GameState.Countdown) speed01 = Mathf.Max(speed01, 0.35f);

            ChaserAnimParams p;
            p.Running = running;
            p.Speed01 = speed01;
            p.Threat01 = _threat01;
            p.Air01 = _air01;
            p.Slide01 = _slide01;
            p.Capture01 = _capture01;
            p.Celebrate01 = _celebrate01;
            p.Roar01 = _roar01;
            p.LeanX = _leanX;
            int step = _model.Tick(dt, p);
            if (step >= 0 && _visible && state == GameState.Playing)
            {
                AudioManager.Instance.PlayChaserStep(_threat01, step == 0);
                Vector3 foot = transform.position
                    + new Vector3(step == 0 ? -0.30f : 0.30f, 0.06f, 0.25f);
                EffectsManager.Instance.PlayFootstep(foot, true);
            }
        }
    }
}
