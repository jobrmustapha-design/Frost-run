using System;
using System.Collections;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Orchestrateur central : machine à états, score/distance/combo, vitesse
    /// progressive, économie de partie, événements pour l'UI et l'audio.
    ///
    /// Le GameBootstrap (coordinateur) crée les managers puis assigne les
    /// propriétés publiques ci-dessous, et appelle Initialize() (sinon un
    /// filet de sécurité l'appelle après une frame si l'état est encore Boot).
    ///
    /// API des autres experts (vérifiée dans leurs fichiers livrés) :
    ///  - AudioManager   : PlayMusic(), StopMusic(), PauseMusic(bool),
    ///                     PlaySfx(string, float pitch = 1), SetVolumes(float, float)
    ///                     Noms SFX utilisés (fichiers existants) : gift, star,
    ///                     combo, powerup, near_miss, jump, land, slide, lane,
    ///                     crash, game_over, shield_break, click.
    ///  - SaveManager    : classe STATIQUE. Data (SaveData : BestScore, Language,
    ///                     MusicVolume, SfxVolume, SelectedHero, EquippedSkins…),
    ///                     Load(), Save(). Pas de champ Save ici.
    ///  - EconomyManager : Stars, Gifts, AddStars(int), AddGifts(int),
    ///                     SpendStars(int) -> bool.
    ///  - MissionManager : NotifyRun(float distance, int gifts, int stars,
    ///                     int nearMisses, int score) — met à jour totaux, records
    ///                     et missions, puis persiste. NotifyJump(), NotifyAbility().
    ///  - UIManager      : ShowScreen(GameState), RefreshHud(),
    ///                     ShowPhrase(string), ShowCountdown(Action onDone).
    ///                     ShowScreen(Playing) doit afficher le HUD ;
    ///                     ShowCountdown affiche 3-2-1-GO puis appelle onDone
    ///                     (un watchdog démarre la course après 4,5 s sinon).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // ---- Managers assignés par GameBootstrap ----
        public PlayerController Player;
        public TrackManager Track;
        public CharacterManager Characters;
        public InputManager Input;
        public AudioManager Audio;
        public EconomyManager Economy;
        public MissionManager Missions;
        public UIManager UI;

        // ---- État / partie ----
        public GameState State { get; private set; }
        public HeroId CurrentHero { get; private set; }
        /// <summary>Circuit choisi par le joueur (V2.0, sélection libre avant
        /// partie, persisté) — indépendant du héros sélectionné.</summary>
        public TrackId CurrentTrack { get { return CircuitCatalog.SelectedTrack; } }
        public string Language = "fr"; // "fr" ou "en", réglé par le bootstrap/UI

        public int Score { get; private set; }
        public float Distance { get; private set; }
        public int ComboStreak { get; private set; }
        public int ComboMultiplier { get; private set; }
        public float ComboTimeRemaining { get; private set; }
        public int RunGifts { get; private set; }
        public int RunStars { get; private set; }
        public int RunNearMisses { get; private set; }
        public int RunJumps { get; private set; }
        public int BestScore { get; private set; }
        public bool IsNewRecord { get; private set; }
        public string LastCrashCause { get; private set; }
        public int ContinueCount { get; private set; }
        public int ContinueCost { get { return 25 * (ContinueCount + 1); } }

        /// <summary>Vitesse de progression (sans boost), selon le circuit.</summary>
        public float ProgressionSpeed { get; private set; }
        /// <summary>Vitesse réelle du défilement (progression x sprint x zone néon).</summary>
        public float EffectiveSpeed { get; private set; }
        public bool SprintBoostActive { get; private set; }

        // ---- Événements (UI / audio / personnages) ----
        public event Action<GameState, GameState> OnStateChanged; // (avant, après)
        public event Action<int, int> OnScoreChanged;             // (score, multiplicateur combo)
        public event Action<CollectibleType, PowerUpType> OnCollect;
        public event Action<string> OnCrash;                      // cause localisée
        public event Action<int, bool> OnGameOver;                // (score, nouveau record)
        public event Action OnNearMiss;
        public event Action<AbilityType> OnAbilityActivated;
        public event Action<PowerUpType> OnPowerUpActivated;
        public event Action<string> OnPhrase;
        public event Action<HeroId> OnRunStarted;

        private const float ComboWindowSeconds = 4f;
        private const float SprintSpeedFactor = 1.4f;
        private const float NeonBoostFactor = 1.25f;
        private const float NeonBoostSeconds = 2.5f;

        private float _scoreFloat;
        private int _lastScoreInt = -1;
        private float _neonBoostRemaining;
        private bool _initialized;
        private bool _inputWired;
        private Coroutine _countdownWatchdog;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            State = GameState.Boot;
            ComboMultiplier = 1;
        }

        private void Start()
        {
            // Filet de sécurité si le bootstrap n'appelle pas Initialize().
            StartCoroutine(InitializeIfNeededNextFrame());
        }

        private IEnumerator InitializeIfNeededNextFrame()
        {
            yield return null;
            if (!_initialized && State == GameState.Boot) Initialize();
        }

        /// <summary>À appeler par le bootstrap une fois les managers assignés.</summary>
        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            SaveManager.Load();
            WireInput();

            SaveData data = SaveManager.Data;
            if (data.Language == "fr" || data.Language == "en")
                Language = data.Language;
            BestScore = data.BestScore;
            if (Audio != null)
            {
                Audio.SetVolumes(data.MusicVolume, data.SfxVolume);
                Audio.PlayMusic();
            }

            // Héros/skin sauvegardés (défaut : Niko, héros prioritaire).
            if (Characters != null)
            {
                int heroIndex = Mathf.Clamp(data.SelectedHero, 0, GameCatalog.Heroes.Length - 1);
                int skin = 0;
                if (data.EquippedSkins != null && heroIndex < data.EquippedSkins.Length)
                    skin = Mathf.Max(0, data.EquippedSkins[heroIndex]);
                Characters.SelectHero((HeroId)heroIndex, skin, false);
                CurrentHero = Characters.SelectedHero;
            }
            if (Track != null)
                Track.BuildPreview(CurrentTrack);

            SetState(GameState.Home);
        }

        private void WireInput()
        {
            if (_inputWired) return;
            InputManager input = Input != null ? Input : InputManager.Instance;
            if (input == null) return;
            Input = input;
            input.OnPausePressed += TogglePause;
            _inputWired = true;
        }

        private void OnDestroy()
        {
            if (_inputWired && Input != null) Input.OnPausePressed -= TogglePause;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_inputWired) WireInput(); // l'InputManager peut arriver après nous
            if (State != GameState.Playing) return;

            float dt = Time.deltaTime;

            // Vitesse progressive juste : montée asymptotique vers MaxSpeed,
            // ~63 % du chemin à 900 m, ~86 % à 1 800 m.
            TrackDefinition def = GameCatalog.Track(CurrentTrack);
            float t = 1f - Mathf.Exp(-Distance / 900f);
            ProgressionSpeed = Mathf.Lerp(def.BaseSpeed, def.MaxSpeed, t)
                * CircuitCatalog.EffectiveDifficultyMultiplier(CurrentTrack);

            float factor = Player != null ? Player.CharacterBaseSpeedFactor : 1f;
            if (SprintBoostActive) factor *= SprintSpeedFactor
                * (Player != null ? Player.HeroSprintRatio : 1f);
            if (_neonBoostRemaining > 0f)
            {
                _neonBoostRemaining -= dt;
                factor *= NeonBoostFactor;
            }
            EffectiveSpeed = Mathf.Min(ProgressionSpeed * factor, def.MaxSpeed * 1.55f);

            float deltaDistance = EffectiveSpeed * dt;
            Distance += deltaDistance;

            // 1 point par mètre (x2 si power-up actif ; le combo ne s'applique
            // qu'aux bonus, pour ne pas faire exploser le score).
            float scoreFactor = ((Player != null && Player.ScoreX2Remaining > 0f) ? 2f : 1f)
                * (Player != null ? Player.CharacterScoreFactor : 1f);
            _scoreFloat += deltaDistance * scoreFactor;
            PublishScoreIfChanged();

            if (ComboTimeRemaining > 0f)
            {
                ComboTimeRemaining -= dt;
                if (ComboTimeRemaining <= 0f) ResetCombo();
            }
        }

        // ================= Transitions =================

        /// <summary>Navigation menus (Home, Shop, Missions…) et transitions internes.</summary>
        public void SetState(GameState next)
        {
            if (State == next && next != GameState.Home) return;
            GameState previous = State;
            State = next;
            if (UI != null) UI.ShowScreen(next);
            if (OnStateChanged != null) OnStateChanged.Invoke(previous, next);
        }

        public void StartRun()
        {
            StartRun(Characters != null ? Characters.SelectedHero : CurrentHero);
        }

        public void StartRun(HeroId hero)
        {
            CurrentHero = hero;
            Score = 0;
            _scoreFloat = 0f;
            _lastScoreInt = -1;
            Distance = 0f;
            RunGifts = 0;
            RunStars = 0;
            RunNearMisses = 0;
            RunJumps = 0;
            ContinueCount = 0;
            IsNewRecord = false;
            LastCrashCause = null;
            SprintBoostActive = false;
            _neonBoostRemaining = 0f;
            ResetCombo();
            if (Missions != null) Missions.BeginRun();

            TrackDefinition def = GameCatalog.Track(CurrentTrack);
            ProgressionSpeed = def.BaseSpeed
                * CircuitCatalog.EffectiveDifficultyMultiplier(CurrentTrack);
            EffectiveSpeed = ProgressionSpeed;
            CircuitCatalog.ResetRewardCarry();

            if (Characters != null)
                Characters.SelectHero(hero, Characters.SelectedSkin, false);
            if (Track != null)
            {
                Track.SetTrack(CurrentTrack);
                Track.ClearRun();
            }
            if (Player != null) Player.ResetForRun();
            if (Audio != null)
            {
                Audio.PauseMusic(false);
                Audio.PlayMusic();
            }

            if (OnRunStarted != null) OnRunStarted.Invoke(hero);
            BeginCountdown();
            PublishScoreIfChanged();
            if (UI != null) UI.RefreshHud();
        }

        private void BeginCountdown()
        {
            SetState(GameState.Countdown);
            if (_countdownWatchdog != null) StopCoroutine(_countdownWatchdog);
            _countdownWatchdog = StartCoroutine(CountdownWatchdog());
            if (UI != null) UI.ShowCountdown(BeginPlaying);
            else BeginPlaying();
        }

        private IEnumerator CountdownWatchdog()
        {
            // Si l'UI n'appelle jamais onDone, la course démarre quand même.
            yield return new WaitForSecondsRealtime(4.5f);
            if (State == GameState.Countdown) BeginPlaying();
        }

        private void BeginPlaying()
        {
            if (State != GameState.Countdown) return; // idempotent (UI + watchdog)
            if (_countdownWatchdog != null) { StopCoroutine(_countdownWatchdog); _countdownWatchdog = null; }
            SetState(GameState.Playing);
            if (UI != null) UI.RefreshHud();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            if (Audio != null) Audio.PauseMusic(true);
            if (Player != null) Player.SetPausedVisual(true);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            if (Track != null) Track.InvalidatePrevBoxes();
            if (Player != null) Player.SetPausedVisual(false);
            if (Audio != null) Audio.PauseMusic(false);
            SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void GameOver(string cause)
        {
            if (State != GameState.Playing) return;
            LastCrashCause = cause;

            if (Player != null) Player.Crash();
            if (Audio != null) Audio.PlaySfx("crash");
            StartCoroutine(PlayGameOverSfxDelayed());

            IsNewRecord = Score > BestScore;
            if (IsNewRecord) BestScore = Score;

            if (Missions != null)
            {
                // Met à jour totaux, records, missions, puis persiste.
                Missions.NotifyRun(Distance, RunGifts, RunStars, RunNearMisses, Score);
            }
            else
            {
                if (Score > SaveManager.Data.BestScore)
                    SaveManager.Data.BestScore = Score;
                SaveManager.Save();
            }
            // Record du circuit + déblocages de circuits par progression.
            CircuitCatalog.RecordDistance(CurrentTrack, Distance);

            SetState(GameState.GameOver);
            if (OnCrash != null) OnCrash.Invoke(cause);
            if (OnGameOver != null) OnGameOver.Invoke(Score, IsNewRecord);
            if (UI != null) UI.RefreshHud();
        }

        private IEnumerator PlayGameOverSfxDelayed()
        {
            yield return new WaitForSecondsRealtime(0.65f);
            if (State == GameState.GameOver && Audio != null) Audio.PlaySfx("game_over");
        }

        /// <summary>Offre Continuer V4 (tracker consulté AVANT tout débit :
        /// limite 3/course, 4 Premium, pub 1/course, Premium 1 offerte).</summary>
        public ContinueOffer CurrentContinueOffer()
        {
            int stars = Economy != null ? Economy.Stars : 0;
            if (Player != null)
                return Player.RunContinues.Offer(PremiumAccess.IsPremium,
                    stars, RewardedAdService.CanWatch);
            return ContinuePolicy.Evaluate(ContinueCount, 0, 0,
                PremiumAccess.IsPremium, stars, RewardedAdService.CanWatch);
        }

        /// <summary>Reprise contre des étoiles (25, puis 50, 75…). False si impossible.</summary>
        public bool ContinueWithStars()
        {
            return ContinueWithMethod(ContinueMethod.Stars);
        }

        /// <summary>
        /// Continuer V4 : le tracker est consulté et le moyen validé
        /// AVANT tout débit (limite 3/course, 4 Premium ; pub volontaire
        /// 1/course déjà terminée par l'UI ; Premium 1 offerte/course).
        /// Étoiles : débit uniquement si l'offre le permet, remboursement
        /// si l'enregistrement échoue. Aucun achat automatique.
        /// </summary>
        public bool ContinueWithMethod(ContinueMethod method,
            bool adCompleted = false)
        {
            if (State != GameState.GameOver) return false;
            bool premium = PremiumAccess.IsPremium;
            int stars = Economy != null ? Economy.Stars : 0;
            RunContinueTracker tracker =
                Player != null ? Player.RunContinues : null;
            // Pub déjà terminée : CanWatch a pu passer à false à cause
            // de CE visionnage (plafond journalier) — ne pas refuser
            // après coup un joueur qui a regardé la pub en entier.
            bool adAvailable = RewardedAdService.CanWatch || adCompleted;
            ContinueOffer offer = tracker != null
                ? tracker.Offer(premium, stars, adAvailable)
                : ContinuePolicy.Evaluate(ContinueCount, 0, 0, premium,
                    stars, adAvailable);
            if (offer.RemainingContinues <= 0) return false;
            if (method == ContinueMethod.Stars && !offer.StarsAffordable)
                return false;
            if (method == ContinueMethod.RewardedAd
                && !offer.AdOptionAvailable) return false;
            if (method == ContinueMethod.PremiumFree
                && !offer.PremiumFreeAvailable) return false;
            if (method == ContinueMethod.None) return false;
            int cost = offer.StarCost;
            if (method == ContinueMethod.Stars
                && (Economy == null || !Economy.SpendStars(cost)))
                return false;
            if (tracker != null && !tracker.TryUse(method, premium,
                    adAvailable))
            {
                // Jamais payé et mort : remboursement intégral.
                if (method == ContinueMethod.Stars && Economy != null)
                    Economy.AddStars(cost);
                return false;
            }
            ContinueCount = tracker != null
                ? tracker.ContinuesUsed : ContinueCount + 1;
            if (Track != null)
            {
                Track.ClearObstaclesAhead(38f);
                // Boîtes précédentes périmées pendant le game over
                // (revue M4) : pas de balayage fantôme à la reprise.
                Track.InvalidatePrevBoxes();
            }
            if (Player != null) Player.Revive();
            if (Audio != null)
            {
                Audio.PauseMusic(false);
                Audio.PlaySfx("powerup");
            }
            if (UI != null) UI.RefreshHud();
            BeginCountdown();
            return true;
        }

        public void QuitToHome()
        {
            SprintBoostActive = false;
            _neonBoostRemaining = 0f;
            if (Player != null) Player.ResetForRun();
            if (Track != null) Track.BuildPreview(CurrentTrack);
            if (Audio != null) Audio.PauseMusic(false);
            SetState(GameState.Home);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && State == GameState.Playing) Pause();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && State == GameState.Playing) Pause();
        }

        // ================= Gameplay (appelé par Player / Track) =================

        public void ActivateAbility()
        {
            if (State == GameState.Playing && Player != null)
                Player.TryActivateAbility();
        }

        internal void NotifyAbilityActivated(AbilityType ability)
        {
            if (Missions != null) Missions.NotifyAbility();
            if (OnAbilityActivated != null) OnAbilityActivated.Invoke(ability);
            if (UI != null) UI.RefreshHud();
        }

        internal void SetSprintBoost(bool active)
        {
            SprintBoostActive = active;
        }

        /// <summary>Notification réaction/effets pour les power-ups
        /// Frost sans équivalent dans l'ancien enum.</summary>
        internal void NotifyFrostPowerUpActivated(FrostPowerUpType type)
        {
            if (OnPowerUpActivated != null)
                OnPowerUpActivated.Invoke(PowerUpManager.ToLegacy(type));
            if (UI != null) UI.RefreshHud();
        }

        /// <summary>Zone d'accélération du circuit néon (appelée par TrackManager).</summary>
        public void ApplyNeonBoost()
        {
            if (State != GameState.Playing) return;
            _neonBoostRemaining = NeonBoostSeconds;
            AddBonusScore(30);
            if (Audio != null) Audio.PlaySfx("combo", 1.15f);
        }

        /// <summary>Collecte d'un item (collision TrackManager ou grappin).</summary>
        public void CollectItem(CollectibleType type, PowerUpType powerUp)
        {
            if (State != GameState.Playing) return;

            switch (type)
            {
                case CollectibleType.Gift:
                {
                    int granted = CircuitCatalog.RollReward(1, CurrentTrack);
                    RunGifts += granted;
                    if (Economy != null) Economy.AddGifts(granted);
                    AddBonusScore(10);
                    if (Player != null) Player.AddAbilityCharge(0.06f);
                    PlayCollectSfx("gift");
                    break;
                }
                case CollectibleType.Star:
                {
                    int granted = CircuitCatalog.RollReward(PowerUpManager.Instance != null ? PowerUpManager.Instance.CoinMultiplier : 1, CurrentTrack);
                    RunStars += granted;
                    if (Economy != null) Economy.AddStars(granted);
                    AddBonusScore(25);
                    if (Player != null) Player.AddAbilityCharge(0.10f);
                    PlayCollectSfx("star");
                    break;
                }
                case CollectibleType.GoldenGift:
                {
                    int granted = CircuitCatalog.RollReward(5, CurrentTrack);
                    RunGifts += granted;
                    if (Economy != null) Economy.AddGifts(granted);
                    AddBonusScore(100);
                    if (Player != null) Player.AddAbilityCharge(0.25f);
                    PlayCollectSfx("combo");
                    break;
                }
                case CollectibleType.PowerUp:
                    if (Player != null) Player.ApplyPowerUp(powerUp);
                    if (Audio != null) Audio.PlaySfx("powerup");
                    if (OnPowerUpActivated != null) OnPowerUpActivated.Invoke(powerUp);
                    break;
            }

            BumpCombo();
            if (OnCollect != null) OnCollect.Invoke(type, powerUp);
            if (UI != null) UI.RefreshHud();
        }

        /// <summary>Power-up Frost collecté (activation hors CollectItem) : combo + événement, sans réactivation.</summary>
        public void RegisterPowerUpCollected()
        {
            if (State != GameState.Playing) return;
            BumpCombo();
            if (OnCollect != null) OnCollect.Invoke(CollectibleType.PowerUp, PowerUpType.None);
            if (UI != null) UI.RefreshHud();
        }

        public void RegisterNearMiss()
        {
            if (State != GameState.Playing) return;
            RunNearMisses++;
            AddBonusScore(15);
            if (Player != null) Player.AddAbilityCharge(0.08f);
            BumpCombo();
            if (Audio != null) Audio.PlaySfx("near_miss");
            if (OnNearMiss != null) OnNearMiss.Invoke();
            if (UI != null) UI.RefreshHud();
        }

        /// <summary>Obstacle franchi proprement : entretient le combo sans l'augmenter.</summary>
        public void RegisterObstaclePassed()
        {
            if (State != GameState.Playing) return;
            if (ComboStreak > 0) ComboTimeRemaining = ComboWindowSeconds;
        }

        /// <summary>Obstacle détruit en sprint : bonus, le combo continue.</summary>
        public void RegisterObstacleSmashed()
        {
            if (State != GameState.Playing) return;
            AddBonusScore(20);
            BumpCombo();
            if (Audio != null) Audio.PlaySfx("crash", 1.45f);
            PublishScoreIfChanged();
        }

        /// <summary>Tremplin franchi : bonus, le combo continue (sfx côté joueur).</summary>
        public void RegisterRamp()
        {
            if (State != GameState.Playing) return;
            AddBonusScore(20);
            BumpCombo();
            if (UI != null) UI.RefreshHud();
        }

        /// <summary>Rafale de vent anticipée par une correction de voie.</summary>
        public void RegisterWindBraced()
        {
            if (State != GameState.Playing) return;
            AddBonusScore(15);
            BumpCombo();
            if (Audio != null) Audio.PlaySfx("near_miss", 0.9f);
            if (UI != null) UI.RefreshHud();
        }

        public void RegisterJump()
        {
            if (State != GameState.Playing) return;
            RunJumps++;
            if (Missions != null) Missions.NotifyJump();
        }

        /// <summary>Bouclier consommé par un choc : le combo retombe.</summary>
        public void NotifyShieldBroken()
        {
            ResetCombo();
            if (Audio != null) Audio.PlaySfx("shield_break");
            if (UI != null) UI.RefreshHud();
        }

        /// <summary>Affiche une bulle de phrase du héros (CharacterManager / Track).</summary>
        public void EmitPhrase(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (OnPhrase != null) OnPhrase.Invoke(text);
            if (UI != null) UI.ShowPhrase(text);
        }

        public void SetVolumes(float music, float sfx)
        {
            SaveManager.Data.MusicVolume = music;
            SaveManager.Data.SfxVolume = sfx;
            SaveManager.Save();
            if (Audio != null) Audio.SetVolumes(music, sfx);
        }

        // ================= Score / combo =================

        private void AddBonusScore(int basePoints)
        {
            float factor = ComboMultiplier;
            if (Player != null && Player.ScoreX2Remaining > 0f) factor *= 2f;
            _scoreFloat += basePoints * factor;
            PublishScoreIfChanged();
        }

        private void BumpCombo()
        {
            ComboStreak++;
            ComboTimeRemaining = ComboWindowSeconds;
            int multiplier = 1 + Mathf.Min(4, ComboStreak / 8); // x5 dès 32 enchaînés
            if (multiplier != ComboMultiplier)
            {
                ComboMultiplier = multiplier;
                if (Audio != null) Audio.PlaySfx("combo", 0.9f + 0.1f * multiplier);
            }
            PublishScoreIfChanged(true);
        }

        private void ResetCombo()
        {
            ComboStreak = 0;
            ComboMultiplier = 1;
            ComboTimeRemaining = 0f;
            PublishScoreIfChanged(true);
        }

        private void PublishScoreIfChanged(bool force = false)
        {
            int scoreInt = Mathf.FloorToInt(_scoreFloat);
            if (!force && scoreInt == _lastScoreInt) return;
            _lastScoreInt = scoreInt;
            Score = scoreInt;
            if (OnScoreChanged != null) OnScoreChanged.Invoke(Score, ComboMultiplier);
        }

        private void PlayCollectSfx(string name)
        {
            if (Audio == null) return;
            float pitch = 1f + Mathf.Min(0.5f, ComboStreak * 0.012f);
            Audio.PlaySfx(name, pitch);
        }
    }
}
