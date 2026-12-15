using System;
using UnityEngine;

namespace PereNoelDash
{
    public enum ChaserState { Hidden, Intro, Chasing, Danger, Capturing, Celebrating }

    /// <summary>Moments critiques pour la caméra (GameBootstrap s'y abonne).</summary>
    public enum ChaserCameraCue
    {
        Intro,          // Givre surgit derrière le héros
        Stumble,        // erreur : bond en avant + rugissement
        Danger,         // entrée en zone de danger
        CaptureWindup,  // il s'accroupit, prêt à bondir
        CaptureLeap,    // saut de capture (ralenti bref)
        CaptureImpact,  // griffes sur le héros
        Escaped         // le joueur l'a semé
    }

    /// <summary>
    /// POURSUITE — « Givre », le yéti-gobelin voleur de cadeaux, court
    /// réellement derrière le héros (façon Subway Surfers), suit sa voie
    /// avec un retard de 0,32 s, mime ses sauts et glissades.
    ///
    /// RÈGLE « UNE ERREUR » (Mustapha, ChaseRule dans CollisionLogic) :
    ///   Départ ......... visible à 3,30 m, puis recule hors cadre (4,60 m)
    ///   1re erreur ..... CATCH_UP : il fond jusqu'à 1,55 m, THREATEN
    ///                    (alerte HUD Danger), puis RECOVER pendant
    ///                    7,0 s de course propre (bonus/sprint accélèrent)
    ///   Erreur pardonnée  FOLLOW : distancé, fenêtre refermée
    ///   2e erreur proche  ATTACK -> CAPTURE immédiate + game over
    ///   Mur/train de face ATTACK -> CAPTURE directe, même sans erreur
    /// La fenêtre d'erreur vit dans PlayerController/ChaseRule (source de
    /// vérité, testée hors Unity) ; ce contrôleur pilote le gap visuel
    /// vers ChaseTargetGap et pousse l'état HUD existant
    /// (UiChaserAlert.Danger pendant toute la fenêtre proche).
    ///
    /// BRANCHEMENT : ChaserController.Ensure() suffit ; erreurs via
    /// PlayerController.OnStumble / OnCrash / OnChaserEscaped.
    /// API manuelle conservée : NotifyStumble() / NotifyCollision() /
    /// NotifyShieldBroken() / NotifyBonus() / NotifyCleanRun(s) /
    /// ForceCapture() — même règle une erreur.
    /// </summary>
    [DefaultExecutionOrder(100)] // après collisions (TrackManager 50)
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
        public float ReentryGap = ChaseRule.CloseGap; // proche après 1 erreur (1,55 m)
        public float StumblePenalty = 0.85f;
        public float ClosingSpeed = 3.4f;      // m/s quand il fond sur le joueur
        public float RecoveryDelay = 2.0f;     // s sans erreur avant recul
        public float RecoveryRate = 0.40f;     // m/s de recul (départ/récupération)
        public float BonusPushback = 0.65f;
        public float LaneDelay = 0.32f;        // retard de suivi de voie (s)
        public float CaptureGameOverDelay = 1.50f; // cinématique complète avant GameOver

        // ---- État exposé ----
        public float Gap { get { return _gap; } }
        public float Threat01 { get { return _threat01; } }
        public bool IsVisible { get { return _visible; } }
        /// <summary>
        /// Danger HUD : fenêtre « une erreur » ouverte (Givre proche),
        /// du trébuchement jusqu'au pardon, pas seulement gap &lt;= seuil.
        /// </summary>
        public bool IsDanger
        {
            get
            {
                return _mode == Mode.Chasing &&
                    ((_player != null && _player.IsChaserClose) ||
                     _manualErrorWindow || _gap <= DangerGap);
            }
        }
        /// <summary>Phase FOLLOW/THREATEN/CATCH_UP/ATTACK/CAPTURE/RECOVER.</summary>
        public ChasePhase Phase
        {
            get
            {
                if (_mode == Mode.Capturing)
                    return _captureTime < 0.68f
                        ? ChasePhase.Attack : ChasePhase.Capture;
                if (_mode == Mode.Celebrating) return ChasePhase.Capture;
                if (_mode == Mode.Chasing && _player != null)
                    return _player.ChasePhase;
                return ChasePhase.Follow;
            }
        }
        public bool IsCapturing { get { return _mode == Mode.Capturing || _mode == Mode.Celebrating; } }
        public int StumblesThisRun { get; private set; }
        public float TimeSinceLastStumble { get { return _sinceStumble; } }
        /// <summary>Amplitude de secousse caméra conseillée (0..~0,06).</summary>
        public float RecommendedCameraShake
        {
            get { return _threat01 * _threat01 * 0.045f + (_pendingClose > 0.01f ? 0.02f : 0f); }
        }
        /// <summary>Rage courante 0..1 (bras levés, tremblement, yeux incandescents).</summary>
        public float Rage01 { get { return _rage01; } }
        /// <summary>Bond en avant courant 0..1 (réaction à une erreur).</summary>
        public float Lunge01 { get { return _lunge01; } }

        // ---- Caméra dynamique (à lire chaque frame dans GameBootstrap) ----
        // targetFov   += RecommendedFovOffset + EffectsManager.Instance.FovOffset;
        // cameraZ     -= RecommendedDollyBack;   (remplace threat * 0.9)
        // cameraY     += RecommendedHeightOffset;(remplace threat * 0.35)
        // roll        += RecommendedRollDegrees + EffectsManager.Instance.ShakeRollDegrees;
        // aberration  += EffectsManager.Instance.DangerPulse01 * 0.12f;
        /// <summary>FOV : resserrement sous menace, punch à la capture.</summary>
        public float RecommendedFovOffset
        {
            get
            {
                float fov = -_threat01 * _threat01 * 3.5f;
                if (_mode == Mode.Capturing)
                    fov += _captureTime < 0.68f ? -4f : 2.5f;
                return fov;
            }
        }
        /// <summary>Recul caméra (m) pour garder Givre dans le cadre.</summary>
        public float RecommendedDollyBack
        {
            get
            {
                float dolly = _threat01 * 0.9f;
                if (_mode == Mode.Capturing || _mode == Mode.Celebrating)
                    dolly += 0.55f;
                return dolly;
            }
        }
        /// <summary>Montée caméra (m) sous menace / capture.</summary>
        public float RecommendedHeightOffset
        {
            get
            {
                float h = _threat01 * 0.35f;
                if (_mode == Mode.Capturing) h += 0.30f;
                return h;
            }
        }
        /// <summary>Roll caméra (degrés) : bond et lutte de capture.</summary>
        public float RecommendedRollDegrees
        {
            get
            {
                float roll = _lunge01 * 2.2f;
                if (_mode == Mode.Capturing && _captureTime > 0.68f)
                    roll += Mathf.Sin(_captureTime * 9f) * 1.8f;
                return roll;
            }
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
        /// <summary>Moment critique caméra : (type, intensité 0..1).</summary>
        public event Action<ChaserCameraCue, float> OnCameraCue;
        public event Action OnCaptureLeap;
        public event Action OnCaptureImpact;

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
        private bool _manualErrorWindow; // API manuelle NotifyStumble
        private float _introTime;
        private float _rage01, _rageTarget, _lunge01, _lungeTime = 99f;
        private float _breathTimer = 1.2f, _dangerMemory;
        private bool _captureImpactDone, _captureLeapDone, _slowMoActive;
        private float _captureLeapStartGap;
        private int _stepCount;
        // Paramètres d'animation lissés (5.0) : les valeurs brutes
        // (menace/vitesse/rugissement) sautaient d'une frame à l'autre et
        // Givre « claquait » ; seuls les paramètres envoyés au modèle sont
        // lissés, Threat01/HUD et la logique restent inchangés.
        private float _animSpeed01 = 0.45f, _animThreat01, _animRoar01, _animYaw;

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
            RestoreTimeScale();
            if (Instance == this) Instance = null;
            Unwire();
        }

        private void EmitCue(ChaserCameraCue cue, float intensity01)
        {
            if (OnCameraCue != null) OnCameraCue.Invoke(cue, Mathf.Clamp01(intensity01));
        }

        /// <summary>Déclenche la rage (enveloppe rapide puis retombée).</summary>
        private void TriggerRage(float amount01)
        {
            _rageTarget = Mathf.Max(_rageTarget, Mathf.Clamp01(amount01));
            _roar01 = 1f;
        }

        private void RestoreTimeScale()
        {
            if (!_slowMoActive) return;
            _slowMoActive = false;
            Time.timeScale = 1f;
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
            _player.OnChaserEscaped -= HandleChaserEscaped;
                _player.OnChaserEscaped -= HandleChaserEscaped;
            }
            _playerWired = false;
            if ((object)UiIntegration.Chaser == this) UiIntegration.Chaser = null;
            _wired = false;
        }

        /// <summary>Joueur explicite (tests / coordinateur). Sinon GameManager.Player.</summary>
        public void SetPlayer(PlayerController player)
        {
            if (_playerWired && _player != null && _player != player)
            {
                _player.OnStumble -= HandlePlayerStumble;
                _player.OnCrash -= HandlePlayerCrash;
            _player.OnChaserEscaped -= HandleChaserEscaped;
                _player.OnChaserEscaped -= HandleChaserEscaped;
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
            _player.OnChaserEscaped += HandleChaserEscaped;
            _playerWired = true;
        }

        // Erreur comptée par RegisterHit : 1re erreur = Givre proche
        // (CATCH_UP vers CloseGap, alerte HUD Danger). La 2e erreur
        // pendant la fenêtre arrive par OnCrash (capture), jamais ici.
        private void HandlePlayerStumble(int recentErrors)
        {
            if (_mode != Mode.Chasing && _mode != Mode.Intro) return;
            if (_mode == Mode.Intro) _mode = Mode.Chasing;
            StumblesThisRun++;
            _sinceStumble = 0f;
            _pendingRetreat = 0f;
            _roar01 = 1f;
            float targetGap = ReentryGap;
            if (_gap > VisibleGap)
                _gap = VisibleGap + 0.15f; // resurgit dans le cadre
            _pendingClose = Mathf.Max(0f, _gap - targetGap);
            if (_player != null)
                EffectsManager.Instance.PlayStumble(
                    _player.transform.position + Vector3.up * 0.9f);
            TriggerStumbleReaction(recentErrors);
            PushHudState(true);
            if (OnStumbleReaction != null)
                OnStumbleReaction.Invoke(recentErrors, targetGap);
        }

        /// <summary>Erreur pardonnée : Givre distancé, HUD repasse au calme.</summary>
        private void HandleChaserEscaped()
        {
            _manualErrorWindow = false;
            EmitCue(ChaserCameraCue.Escaped, 0.8f);
            PushHudState(true);
        }

        /// <summary>Réaction spectaculaire à une erreur : rage, bond, rugissement.</summary>
        private void TriggerStumbleReaction(int recentErrors)
        {
            float intensity = Mathf.Clamp01(0.55f + recentErrors * 0.25f);
            TriggerRage(0.75f + recentErrors * 0.15f);
            _lungeTime = 0f;
            AudioManager.Instance.PlayChaserRoar(intensity);
            AudioManager.Instance.PlayChaserLunge(intensity);
            EffectsManager fx = EffectsManager.Instance;
            fx.PlayRoarBurst(_model.MouthWorldPosition, transform.forward);
            fx.PlayClawSwipe(_model.HandRWorldPosition, 1);
            fx.PlayClawSwipe(_model.HandLWorldPosition, -1);
            fx.RequestShake(0.045f + intensity * 0.03f, 0.4f);
            fx.RequestFovPunch(3.2f, 0.45f);
            fx.SetDangerPulse(Mathf.Max(_threat01, 0.6f));
            if (_player != null)
            {
                HeroAnimator animator = _player.GetComponentInChildren<HeroAnimator>(true);
                if (animator != null) animator.PlayFear(0.9f);
            }
            EmitCue(ChaserCameraCue.Stumble, intensity);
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

        private UiChaserAlert _lastAlertSent = UiChaserAlert.None;
        private float _lastGapSent = -1f;

        private void PushHudState(bool force)
        {
            // Distance affichée cohérente avec le poursuivant réel :
            // push au plus tard toutes les 0,1 s, et immédiatement
            // si le niveau d'alerte change ou si le gap a bougé de
            // plus de 0,05 m depuis le dernier envoi (l'ancien
            // throttle 0,25 s laissait la distance HUD en retard
            // visible pendant les fermetures/reculs).
            _hudPushTimer -= Time.deltaTime;
            UiChaserAlert alert = AlertLevel;
            if (!force && _hudPushTimer > 0f &&
                alert == _lastAlertSent &&
                Mathf.Abs(_gap - _lastGapSent) <= 0.05f) return;
            _hudPushTimer = 0.1f;
            _lastAlertSent = alert;
            _lastGapSent = _gap;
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
            else if (after == GameState.Paused || after == GameState.GameOver)
            {
                RestoreTimeScale();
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
            _manualErrorWindow = false;
            _historyCount = 0;
            _historyHead = 0;
            _x = _player != null ? _player.LaneX : 0f;
            _y = 0f;
            _rage01 = 0f; _rageTarget = 0f; _lunge01 = 0f; _lungeTime = 99f;
            _captureImpactDone = false; _captureLeapDone = false;
            RestoreTimeScale();
            _model.SetVisible(true);
            transform.position = new Vector3(_x, 0f, -_gap);
            // Entrée en scène : rugissement, rage, vapeur, secousse — dès le départ.
            TriggerRage(0.9f);
            AudioManager.Instance.PlayChaserRoar(0.65f);
            EffectsManager fx = EffectsManager.Instance;
            fx.PlayRoarBurst(transform.position + Vector3.up * 1.7f, Vector3.forward);
            fx.PlayGroundShockwave(transform.position,
                new Color(0.80f, 0.93f, 1f), 1.0f);
            fx.RequestShake(0.055f, 0.45f);
            fx.RequestFovPunch(-2.5f, 0.5f);
            EmitCue(ChaserCameraCue.Intro, 0.8f);
        }

        public void Hide()
        {
            RestoreTimeScale();
            _mode = Mode.Hidden;
            _manualErrorWindow = false;
            _pendingClose = 0f;
            _pendingRetreat = 0f;
            _threat01 = 0f;
            SetVisibleFlag(false);
            _model.SetVisible(false);
            AudioManager.Instance.SetChaseThreat(0f);
        }

        /// <summary>
        /// Trébuchement manuel (hors RegisterHit) : même règle une
        /// erreur. 1er = Givre proche ; 2e pendant la fenêtre (manuelle
        /// ou joueur) = capture. Retourne true si capture (ne pas appeler
        /// GameOver : la séquence de capture s'en charge).
        /// </summary>
        public bool NotifyStumble(float severity = 1f)
        {
            if (_mode != Mode.Chasing && _mode != Mode.Intro) return false;
            if (_mode == Mode.Intro) _mode = Mode.Chasing;
            bool secondError = _manualErrorWindow ||
                (_player != null && _player.IsChaserClose);
            StumblesThisRun++;
            _sinceStumble = 0f;
            _pendingRetreat = 0f;
            _roar01 = 1f;
            _manualErrorWindow = true;

            if (_gap > VisibleGap)
            {
                _gap = VisibleGap + 0.15f; // resurgit dans le cadre
                EffectsManager.Instance.RequestShake(0.05f, 0.35f);
            }
            _pendingClose = Mathf.Max(0f, _gap - ReentryGap);

            if (_player != null)
            {
                _player.Stumble();
                HeroAnimator animator = _player.GetComponentInChildren<HeroAnimator>(true);
                if (animator != null) animator.PlayStumble();
                EffectsManager.Instance.PlayStumble(_player.transform.position + Vector3.up * 0.9f);
            }
            AudioManager.Instance.PlayStumble();
            TriggerStumbleReaction(StumblesThisRun);
            PushHudState(true);
            if (OnStumbleReaction != null)
                OnStumbleReaction.Invoke(StumblesThisRun, ReentryGap);
            if (secondError)
            {
                StartCapture();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Collision manuelle : true = capture (2e erreur proche),
        /// false = trébuchement, Givre proche, fenêtre de récupération.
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

        /// <summary>
        /// Bonus ramassé (revue M6) : aucun raccourcissement de la
        /// fenêtre de récupération — 7 s propres, règle Mustapha.
        /// Seul un petit recul visuel hors fenêtre subsiste ; pendant
        /// la fenêtre, le bonus ne change ni le temps ni le gap cible.
        /// </summary>
        public void NotifyBonus(float strength = 1f)
        {
            if (_mode != Mode.Chasing) return;
            if (_player != null)
                _player.NotifyRecoveryBoost(0.35f * Mathf.Max(0f, strength));
            _pendingRetreat += BonusPushback * 0.35f *
                Mathf.Max(0f, strength);
        }

        /// <summary>Jeu propre signalé par le coordinateur : sans effet
        /// sur les 7 s propres (revue M6), API conservée.</summary>
        public void NotifyCleanRun(float seconds)
        {
            if (_mode != Mode.Chasing || seconds <= 0f) return;
            if (_player != null) _player.NotifyRecoveryBoost(seconds * 0.5f);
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
            // Enveloppes rage (attaque vive, retombée lente) et bond (0,5 s).
            _rageTarget = Mathf.Max(0f, _rageTarget - dt * 0.55f);
            float rageRate = _rageTarget > _rage01 ? 9f : 2.2f;
            _rage01 = Mathf.Lerp(_rage01, _rageTarget, 1f - Mathf.Exp(-rageRate * dt));
            _lungeTime += dt;
            _lunge01 = _lungeTime < 0.5f
                ? Mathf.Sin(Mathf.Clamp01(_lungeTime / 0.5f) * Mathf.PI) : 0f;
            _dangerMemory = Mathf.Max(0f, _dangerMemory - dt);
            if (IsDanger) _dangerMemory = 6f;
            EffectsManager.Instance.SetDangerPulse(
                _mode == Mode.Chasing || _mode == Mode.Capturing ? _threat01 : 0f);
            // Souffle visible et audible quand il est dans le cadre.
            if (_visible && (_mode == Mode.Chasing || _mode == Mode.Intro))
            {
                _breathTimer -= dt;
                if (_breathTimer <= 0f)
                {
                    _breathTimer = Mathf.Lerp(2.2f, 1.15f, _threat01);
                    EffectsManager.Instance.PlayBreathSteam(
                        _model.MouthWorldPosition, transform.forward,
                        0.45f + _threat01 * 0.55f);
                    if (_threat01 > 0.40f)
                        AudioManager.Instance.PlayChaserBreath(_threat01);
                }
            }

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

            // Gap piloté par la phase (ChaseRule) : départ visible puis
            // recul, proche après une erreur, recul régulier pendant la
            // récupération propre, distancé après le pardon.
            bool window = (_player != null && _player.IsChaserClose) ||
                          _manualErrorWindow;
            float targetGap;
            if (_player != null && _player.IsChaserClose)
                targetGap = _player.ChaseTargetGap;
            else if (_manualErrorWindow)
            {
                float t = Mathf.Clamp01(
                    (_sinceStumble - ChaseRule.ThreatenSeconds) /
                    (ChaseRule.RecoverySeconds - ChaseRule.ThreatenSeconds));
                targetGap = Mathf.Lerp(ReentryGap, ChaseRule.ForgiveGap, t);
                if (_sinceStumble >= ChaseRule.RecoverySeconds)
                {
                    _manualErrorWindow = false;
                    targetGap = SafeGap;
                    EmitCue(ChaserCameraCue.Escaped, 0.8f);
                    PushHudState(true);
                }
            }
            else targetGap = SafeGap;

            float speed;
            if (targetGap < _gap) speed = ClosingSpeed;      // il fond
            else if (window) speed = 0.45f;                  // récupération
            else speed = RecoveryRate;                       // recul départ
            if (_player != null && _player.IsSprinting && targetGap > _gap)
                speed *= 1.8f;
            _gap = Mathf.MoveTowards(_gap, targetGap, speed * dt);

            // Bonus : petit recul supplémentaire, borné, sans pardon.
            if (_pendingRetreat > 0f && !window)
            {
                float step = Mathf.Min(_pendingRetreat, 2.4f * dt);
                _gap = Mathf.Min(SafeGap, _gap + step);
                _pendingRetreat -= step;
            }
            else if (_pendingRetreat > 0f)
            {
                _pendingRetreat = Mathf.Max(0f, _pendingRetreat - dt);
            }
            _pendingClose = Mathf.Max(0f, _gap - targetGap);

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
            _capture01 = 0f;
            _captureImpactDone = false;
            _captureLeapDone = false;
            _pendingClose = 0f;
            _pendingRetreat = 0f;
            _roar01 = 1f;
            TriggerRage(1f);
            _model.SetVisible(true);
            SetVisibleFlag(true);
            // Phase 1 (0-0,30 s) : il s'accroupit et rugit avant de bondir.
            AudioManager.Instance.PlayChaserRoar(1f);
            AudioManager.Instance.DuckMusic(0.45f, 2.0f);
            EffectsManager fx = EffectsManager.Instance;
            fx.PlayRoarBurst(_model.MouthWorldPosition, transform.forward);
            fx.RequestShake(0.06f, 0.4f);
            fx.RequestFovPunch(-3.5f, 0.5f);
            if (_player != null)
            {
                HeroAnimator animator = _player.GetComponentInChildren<HeroAnimator>(true);
                if (animator != null) animator.PlayFear(1.1f);
            }
            EmitCue(ChaserCameraCue.CaptureWindup, 1f);
            PushHudState(true);
            if (OnCaptureStarted != null) OnCaptureStarted.Invoke();
        }

        private void CaptureLeap()
        {
            _captureLeapDone = true;
            _captureLeapStartGap = _gap;
            // Ralenti bref pendant le saut (restauré à l'impact, toujours).
            _slowMoActive = true;
            Time.timeScale = 0.45f;
            AudioManager.Instance.PlayChaserLunge(1f);
            AudioManager.Instance.PlayClawSwipe(1f);
            EffectsManager fx = EffectsManager.Instance;
            fx.PlayGroundShockwave(transform.position,
                new Color(0.80f, 0.93f, 1f), 1.2f);
            fx.PlayClawSwipe(_model.HandRWorldPosition, 1);
            fx.PlayClawSwipe(_model.HandLWorldPosition, -1);
            fx.RequestFovPunch(4.5f, 0.5f);
            EmitCue(ChaserCameraCue.CaptureLeap, 1f);
            if (OnCaptureLeap != null) OnCaptureLeap.Invoke();
        }

        private void CaptureImpact()
        {
            _captureImpactDone = true;
            RestoreTimeScale();
            Haptics.Thud();
            AudioManager.Instance.PlayCapture();
            AudioManager.Instance.PlayCaptureImpact();
            AudioManager.Instance.PlayGiftSpill();
            Vector3 hitPos = _player != null
                ? _player.transform.position + Vector3.up * 1f
                : transform.position + Vector3.up * 1f;
            EffectsManager.Instance.PlayCaptureImpact(hitPos);
            if (_player != null)
            {
                _player.Stumble();
                HeroAnimator animator = _player.GetComponentInChildren<HeroAnimator>(true);
                if (animator != null) animator.PlayCaptured();
            }
            EmitCue(ChaserCameraCue.CaptureImpact, 1f);
            if (OnCaptureImpact != null) OnCaptureImpact.Invoke();
        }

        private void TickCapture(float dt)
        {
            // Temps réel : la cinématique garde son rythme malgré le ralenti.
            // Plafonné : à très bas FPS, un realDt de ~0,9 s sautait
            // toutes les phases (élan/saut/impact) en 2 frames.
            float realDt = Time.unscaledDeltaTime > 0f
                ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : dt;
            _captureTime += realDt;
            float t = _captureTime;
            if (t < 0.30f)
            {
                // Élan : léger recul, accroupissement (modèle), menace maximale.
                _gap = Mathf.MoveTowards(_gap, CaptureGap + 0.35f,
                    Mathf.Max(1.4f, _gap * 3.2f) * realDt);
                _capture01 = 0f;
            }
            else if (t < 0.68f)
            {
                // Saut : il fond sur le héros en arc, griffes devant.
                if (!_captureLeapDone) CaptureLeap();
                float k = Mathf.Clamp01((t - 0.30f) / 0.38f);
                float ease = k * k * (3f - 2f * k);
                _gap = Mathf.Lerp(_captureLeapStartGap, 0.58f, ease);
                _capture01 = Mathf.Clamp01((k - 0.45f) / 0.55f);
            }
            else
            {
                // Impact puis lutte : il serre le héros, cadeaux qui se renversent.
                if (!_captureImpactDone) CaptureImpact();
                _capture01 = 1f;
                _gap = Mathf.MoveTowards(_gap, 0.55f, 1.2f * realDt);
                if ((t > 0.95f && t - realDt <= 0.95f)
                    || (t > 1.25f && t - realDt <= 1.25f))
                {
                    EffectsManager.Instance.PlayGiftSpill(
                        transform.position + Vector3.up * 1.7f - transform.forward * 0.5f);
                    AudioManager.Instance.PlayGiftSpill();
                    EffectsManager.Instance.RequestShake(0.05f, 0.3f);
                }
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
                AudioManager.Instance.PlayDangerRiser();
                TriggerRage(0.65f);
                EffectsManager.Instance.RequestShake(0.05f, 0.35f);
                EffectsManager.Instance.RequestFovPunch(-2.2f, 0.45f);
                EmitCue(ChaserCameraCue.Danger, 0.85f);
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
            else
            {
                if (OnBecameHidden != null) OnBecameHidden.Invoke();
                // Semé après une vraie menace : Givre frustré, soulagement.
                if (_mode == Mode.Chasing && _dangerMemory > 0f)
                {
                    _dangerMemory = 0f;
                    AudioManager.Instance.PlayChaserEscaped();
                    EffectsManager.Instance.RequestFovPunch(2.4f, 0.5f);
                    EmitCue(ChaserCameraCue.Escaped, 0.8f);
                }
            }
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
            float leap01 = 0f, crouch01 = 0f, leapHeight = 0f, swayX = 0f;
            if (_mode == Mode.Capturing)
            {
                if (_captureTime < 0.30f)
                    crouch01 = Mathf.Sin(Mathf.Clamp01(_captureTime / 0.30f)
                                         * Mathf.PI * 0.5f);
                else if (_captureTime < 0.68f)
                {
                    leap01 = Mathf.Clamp01((_captureTime - 0.30f) / 0.38f);
                    leapHeight = Mathf.Sin(leap01 * Mathf.PI) * 0.95f;
                }
                else
                    swayX = Mathf.Sin(_captureTime * 9f) * 0.07f; // lutte
            }
            transform.position = new Vector3(_x + swayX, _y + leapHeight,
                                             playerZ - _gap);
            float yaw = _player != null
                ? Mathf.Clamp((_player.LaneX - _x) * 7f, -16f, 16f) : 0f;
            _animYaw = Mathf.Lerp(_animYaw, yaw, 1f - Mathf.Exp(-8f * dt));
            transform.rotation = Quaternion.Euler(0f, _animYaw, 0f);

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

            // Lissage exponentiel : vitesse = foulée qui glisse au lieu de
            // changer de fréquence d'un coup ; rugissement = attaque rapide
            // mais sans snap d'une frame ; menace = bras qui se tendent
            // progressivement.
            _animSpeed01 = Mathf.Lerp(_animSpeed01, speed01, 1f - Mathf.Exp(-5f * dt));
            _animThreat01 = Mathf.Lerp(_animThreat01, _threat01, 1f - Mathf.Exp(-9f * dt));
            float roarRate = _roar01 > _animRoar01 ? 16f : 14f;
            _animRoar01 = Mathf.Lerp(_animRoar01, _roar01, 1f - Mathf.Exp(-roarRate * dt));

            ChaserAnimParams p;
            p.Running = running;
            p.Speed01 = _animSpeed01;
            p.Threat01 = _animThreat01;
            p.Air01 = _air01;
            p.Slide01 = _slide01;
            p.Capture01 = _capture01;
            p.Celebrate01 = _celebrate01;
            p.Roar01 = _animRoar01;
            p.LeanX = _leanX;
            p.Rage01 = _rage01;
            p.Lunge01 = _lunge01;
            p.Leap01 = leap01;
            p.Crouch01 = crouch01;
            int step = _model.Tick(dt, p);
            if (step >= 0 && _visible && state == GameState.Playing)
            {
                _stepCount++;
                AudioManager.Instance.PlayChaserStep(_threat01, step == 0);
                Vector3 foot = transform.position
                    + new Vector3(step == 0 ? -0.30f : 0.30f, 0.06f, 0.25f);
                EffectsManager.Instance.PlayFootstep(foot, true);
                if (_threat01 > 0.45f)
                {
                    // Pas lourds ressentis dans la caméra quand il approche.
                    EffectsManager.Instance.RequestShake(
                        0.010f + _threat01 * 0.016f, 0.16f);
                    if (_threat01 > 0.78f && (_stepCount & 1) == 0)
                        EffectsManager.Instance.PlayGroundShockwave(foot,
                            new Color(0.85f, 0.94f, 1f), 0.55f);
                }
            }
        }
    }
}
