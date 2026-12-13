// =============================================================================
// FROST RUN — VoiceReactions.cs  (V3 réactions vocales)
// Service autonome (auto-bootstrap, aucun branchement bootstrap requis) :
//  - écoute les événements GameManager / ChaserController (frôlement,
//    combo, super pouvoir, capacité, cadeau doré, danger, record,
//    victoire/défaite, départ) et réagit en voix + texte animé,
//  - phrase choisie par VoicePhraseBank (FR/EN selon la langue du jeu,
//    prénom du joueur injecté, anti-répétition, cooldowns),
//  - voix = TTS natif du téléphone (NativeTts, hors-ligne), pitch/débit
//    par héros (Niko jeune, Santa grave chaleureux, Zia vive, Kai calme,
//    Amira déterminée) ; repli texte animé seul si TTS/langue absents,
//  - arbitrage VoiceGate : file d'UNE phrase, danger = interruption,
//    crash/capture coupent la voix, musique duckée pendant la phrase,
//    les SFX critiques ne sont jamais couverts,
//  - texte animé en pilule avec portrait expressif du héros
//    (HeroPortraitProvider + HeroExpression), synchronisé avec le HUD
//    via l'événement statique OnReaction (HeroReactionHud peut s'y
//    abonner ; ShowPortraitInOverlay=false si le HUD affiche le sien),
//  - réglages autonomes : bouton « Voix » dans l'écran Paramètres ouvrant
//    une modale (prénom, on/off, volume, test). Panneau autonome comme
//    FrameRateSettingsPanel : l'écran Paramètres d'UIManager est en
//    refonte par une autre équipe, on ne le touche pas.
// Capture de contrôle : -voice-capture -voice-out <dossier>
//   [-voice-name Mustapha] [-voice-lang fr|en] [-voice-event praise|...]
// Voir docs/VOICE.md.
// =============================================================================
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PereNoelDash
{
    /// <summary>Réaction émise, pour synchroniser portrait HUD / effets.</summary>
    public struct VoiceReactionInfo
    {
        public VoiceEvent Event;
        public string Text;
        public VoiceHero Hero;
        public HeroExpression Expression;
        public VoicePriority Priority;
        public bool IncludesName;
        public bool Spoken; // false = texte animé seul (TTS absent/désactivé)
    }

    public class VoiceReactions : MonoBehaviour
    {
        public static VoiceReactions Instance { get; private set; }

        /// <summary>
        /// Émis à chaque réaction affichée/prononcée. Point de synchro
        /// officiel pour HeroReactionHud (portrait) et les effets.
        /// </summary>
        public static event Action<VoiceReactionInfo> OnReaction;

        /// <summary>
        /// Portrait expressif dans la pilule de texte. À passer à false si
        /// HeroReactionHud affiche son propre portrait (éviter le doublon).
        /// </summary>
        public static bool ShowPortraitInOverlay = true;

        // ---------------- Réglages persistés (SaveManager) ----------------
        public static string PlayerName
        {
            get { return SaveManager.Data.PlayerName ?? string.Empty; }
            set
            {
                SaveManager.Data.PlayerName =
                    VoicePhraseBank.SanitizePlayerName(value);
                SaveManager.Save();
            }
        }

        public static bool VoiceEnabled
        {
            get { return SaveManager.Data.VoiceEnabled; }
            set { SaveManager.Data.VoiceEnabled = value; SaveManager.Save(); }
        }

        public static float VoiceVolume
        {
            get { return Mathf.Clamp01(SaveManager.Data.VoiceVolume); }
            set
            {
                SaveManager.Data.VoiceVolume = Mathf.Clamp01(value);
                SaveManager.Save();
            }
        }

        // ---------------- État interne ----------------
        private readonly VoiceLineSelector _selector =
            new VoiceLineSelector(() => UnityEngine.Random.value);
        private readonly VoiceGate _gate = new VoiceGate();

        private GameManager _game;
        private ChaserController _chaser;
        private float _pollTimer;
        private float _speakingUntil;          // estimation fin de phrase
        private VoicePriority _speakingPriority;
        private float _lastReactionAt = -99f;
        private float _nextEncouragementAt;
        private int _lastComboMultiplier = 1;
        private int _nextMilestone = 1500;
        private bool _recordAnnounced;
        private bool _wasDanger;
        private string _nameOverride;          // capture uniquement, non persisté

        // ---------------- UI : pilule de réaction ----------------
        private GameObject _overlayRoot;
        private RectTransform _pill;
        private CanvasGroup _pillGroup;
        private Image _pillBg;
        private Text _pillText;
        private RectTransform _pillTextBox;
        private Image _portrait;
        private GameObject _portraitRoot;
        private float _pillShownAt = -99f;
        private float _pillDuration = 2f;

        // ---------------- UI : réglages ----------------
        private GameObject _entryRoot;
        private GameObject _modalRoot;
        private Text _entryLabel;
        private Text _modalTitle, _nameLabel, _toggleLabel, _volumeLabel;
        private Text _volumeValue, _statusLabel, _testLabel, _closeLabel;
        private Text _namePlaceholder;
        private InputField _nameField;
        private UiToggle _voiceToggle;
        private Slider _volumeSlider;
        private bool _modalOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Instance != null) return;
            var go = new GameObject("VoiceReactions");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<VoiceReactions>();
        }

        private void Awake()
        {
            Instance = this;
            BuildOverlay();
            BuildEntryButton();
            BuildModal();
            Localization.Changed += RefreshSettingsTexts;
            StartCoroutine(CaptureModeIfRequested());
        }

        private void OnDestroy()
        {
            Localization.Changed -= RefreshSettingsTexts;
            UnwireGame();
            UnwireChaser();
            if (Instance == this) Instance = null;
        }

        private void OnApplicationQuit() { NativeTts.Shutdown(); }

        // =================================================================
        // API publique
        // =================================================================

        /// <summary>Déclenche une réaction (soumise à cooldown/priorités).</summary>
        public void React(VoiceEvent e, float delaySeconds = 0f)
        {
            double now = (double)Time.unscaledTime;
            bool speaking = IsSpeakingNow();
            VoiceDecision decision = _gate.Decide(
                e, now, speaking, _speakingPriority, now + delaySeconds);
            switch (decision)
            {
                case VoiceDecision.SpeakNow:
                    SpeakLine(_selector.Pick(e, Localization.IsFrench,
                                             EffectiveName(), CurrentHero()));
                    break;
                case VoiceDecision.InterruptAndSpeak:
                    NativeTts.Stop();
                    SpeakLine(_selector.Pick(e, Localization.IsFrench,
                                             EffectiveName(), CurrentHero()));
                    break;
                // Queue / Drop : rien à faire, Update dépilera.
            }
        }

        /// <summary>Réaction immédiate hors arbitrage (test réglages, capture).</summary>
        public void ReactNow(VoiceEvent e)
        {
            _gate.ClearQueue();
            NativeTts.Stop();
            SpeakLine(_selector.Pick(e, Localization.IsFrench,
                                     EffectiveName(), CurrentHero()),
                      forceVoice: true);
        }

        /// <summary>
        /// Coupe la voix et vide la file : crash, capture, pause — les sons
        /// critiques du gameplay ont toujours la priorité.
        /// </summary>
        public void StopVoice()
        {
            _gate.ClearQueue();
            NativeTts.Stop();
            _speakingUntil = 0f;
        }

        public void OpenSettings()
        {
            _modalOpen = true;
            _modalRoot.SetActive(true);
            RefreshSettingsTexts();
            _nameField.SetTextWithoutNotify(PlayerName);
            _voiceToggle.SetOn(VoiceEnabled);
            _volumeSlider.value = VoiceVolume;
            _volumeValue.text = Percent(VoiceVolume);
        }

        public void CloseSettings()
        {
            // Valide le prénom même sans Entrée (fermeture directe).
            PlayerName = _nameField.text;
            _nameField.SetTextWithoutNotify(PlayerName);
            _modalOpen = false;
            _modalRoot.SetActive(false);
        }

        /// <summary>Bouton « Tester » : parle même si la voix est désactivée
        /// pour le gameplay (action explicite du joueur).</summary>
        public void TestVoice()
        {
            string name = VoicePhraseBank.SanitizePlayerName(_nameField.text);
            PlayerName = name;
            bool french = Localization.IsFrench;
            string template = name.Length > 0
                ? (french ? "Bravo {name} !" : "Great job, {name}!")
                : (french ? "Bravo !" : "Great job!");
            _gate.ClearQueue();
            NativeTts.Stop();
            SpeakLine(new VoiceLine
            {
                Event = VoiceEvent.Praise,
                Priority = VoicePriority.Normal,
                Text = VoicePhraseBank.FormatLine(template, name),
                IncludesName = name.Length > 0
            }, forceVoice: true);
        }

        // =================================================================
        // Émission d'une phrase : TTS + ducking + texte animé + événement
        // =================================================================
        private void SpeakLine(VoiceLine line, bool forceVoice = false)
        {
            VoiceHero hero = CurrentHero();
            bool french = Localization.IsFrench;
            bool spoken = false;

            if (forceVoice || VoiceEnabled)
            {
                HeroVoiceProfile profile = VoicePhraseBank.ProfileFor(hero);
                spoken = NativeTts.Speak(line.Text,
                    french ? "fr-FR" : "en-US",
                    profile.Pitch, profile.Rate, VoiceVolume);
            }

            float estimate = EstimateSeconds(line.Text);
            _speakingUntil = Time.unscaledTime + estimate;
            _speakingPriority = line.Priority;
            _lastReactionAt = Time.unscaledTime;
            _nextEncouragementAt = Time.unscaledTime +
                                   UnityEngine.Random.Range(25f, 35f);

            // Ducking musique uniquement : les SFX (dont alertes) restent
            // à pleine puissance, la voix passe au-dessus de la musique.
            AudioManager audio = _game != null && _game.Audio != null
                ? _game.Audio : AudioManager.Instance;
            if (audio != null && spoken)
                audio.DuckMusic(0.35f, estimate + 0.25f);

            ShowPill(line, hero);
            if (OnReaction != null)
            {
                OnReaction.Invoke(new VoiceReactionInfo
                {
                    Event = line.Event,
                    Text = line.Text,
                    Hero = hero,
                    Expression = ExpressionFor(line.Event),
                    Priority = line.Priority,
                    IncludesName = line.IncludesName,
                    Spoken = spoken
                });
            }
        }

        private static float EstimateSeconds(string text)
        {
            int chars = string.IsNullOrEmpty(text) ? 8 : text.Length;
            return Mathf.Clamp(0.55f + chars * 0.055f, 0.9f, 3.0f);
        }

        private bool IsSpeakingNow()
        {
            return Time.unscaledTime < _speakingUntil || NativeTts.IsSpeaking;
        }

        private string EffectiveName()
        {
            return _nameOverride ?? PlayerName;
        }

        private VoiceHero CurrentHero()
        {
            if (_game != null && _game.Characters != null)
                return (VoiceHero)(int)_game.Characters.SelectedCharacter;
            if (_game != null)
                return (VoiceHero)(int)_game.CurrentHero;
            return VoiceHero.Niko;
        }

        public static HeroExpression ExpressionFor(VoiceEvent e)
        {
            switch (e)
            {
                case VoiceEvent.Danger:
                case VoiceEvent.NearMiss: return HeroExpression.Fear;
                case VoiceEvent.Combo:
                case VoiceEvent.PowerUp:
                case VoiceEvent.Ability: return HeroExpression.Determined;
                case VoiceEvent.Praise:
                case VoiceEvent.Record:
                case VoiceEvent.Victory:
                case VoiceEvent.GoldenGift: return HeroExpression.Joy;
                default: return HeroExpression.Smile;
            }
        }

        // =================================================================
        // Branchements gameplay (polling léger, instances recréées)
        // =================================================================
        private void Update()
        {
            float now = Time.unscaledTime;

            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer <= 0f)
            {
                _pollTimer = 0.5f;
                WireIfNeeded();
                RefreshEntryVisibility();
            }

            // Dépile la phrase en attente dès que la voix se libère.
            if (!IsSpeakingNow())
            {
                VoiceEvent queued;
                if (_gate.TryDequeue((double)Time.unscaledTime, out queued))
                    SpeakLine(_selector.Pick(queued, Localization.IsFrench,
                                             EffectiveName(), CurrentHero()));
            }

            // Encouragement spontané si la course dure sans réaction.
            if (_game != null && _game.State == GameState.Playing &&
                now >= _nextEncouragementAt && _nextEncouragementAt > 0f)
            {
                _nextEncouragementAt = now + UnityEngine.Random.Range(25f, 35f);
                React(VoiceEvent.Encouragement);
            }

            AnimatePill(now);
        }

        private void WireIfNeeded()
        {
            GameManager gm = GameManager.Instance;
            if (gm != _game)
            {
                UnwireGame();
                _game = gm;
                if (_game != null)
                {
                    _game.OnStateChanged += OnStateChanged;
                    _game.OnScoreChanged += OnScoreChanged;
                    _game.OnCollect += OnCollect;
                    _game.OnCrash += OnCrash;
                    _game.OnGameOver += OnGameOver;
                    _game.OnNearMiss += OnNearMiss;
                    _game.OnAbilityActivated += OnAbility;
                    _game.OnPowerUpActivated += OnPowerUp;
                    _game.OnRunStarted += OnRunStarted;
                }
            }
            ChaserController chaser = ChaserController.Instance;
            if (chaser != _chaser)
            {
                UnwireChaser();
                _chaser = chaser;
                if (_chaser != null)
                {
                    _chaser.OnDangerEntered += OnDangerEntered;
                    _chaser.OnBecameHidden += OnChaserHidden;
                    _chaser.OnCaptureStarted += OnCaptureStarted;
                }
            }
        }

        private void UnwireGame()
        {
            if (_game == null) return;
            _game.OnStateChanged -= OnStateChanged;
            _game.OnScoreChanged -= OnScoreChanged;
            _game.OnCollect -= OnCollect;
            _game.OnCrash -= OnCrash;
            _game.OnGameOver -= OnGameOver;
            _game.OnNearMiss -= OnNearMiss;
            _game.OnAbilityActivated -= OnAbility;
            _game.OnPowerUpActivated -= OnPowerUp;
            _game.OnRunStarted -= OnRunStarted;
            _game = null;
        }

        private void UnwireChaser()
        {
            if (_chaser == null) return;
            _chaser.OnDangerEntered -= OnDangerEntered;
            _chaser.OnBecameHidden -= OnChaserHidden;
            _chaser.OnCaptureStarted -= OnCaptureStarted;
            _chaser = null;
        }

        private void OnRunStarted(HeroId hero)
        {
            _lastComboMultiplier = 1;
            _nextMilestone = 1500;
            _recordAnnounced = false;
            _wasDanger = false;
            _nextEncouragementAt = Time.unscaledTime +
                                   UnityEngine.Random.Range(25f, 35f);
        }

        private void OnStateChanged(GameState before, GameState after)
        {
            if (after == GameState.Playing && before == GameState.Countdown)
                React(VoiceEvent.RunStart, 0.25f);
            else if (after == GameState.Paused || after == GameState.Home)
                StopVoice();
        }

        private void OnScoreChanged(int score, int comboMultiplier)
        {
            if (_game == null || _game.State != GameState.Playing) return;
            if (comboMultiplier > _lastComboMultiplier && comboMultiplier >= 3)
                React(VoiceEvent.Combo);
            _lastComboMultiplier = comboMultiplier;

            if (!_recordAnnounced && _game.BestScore > 0 &&
                score > _game.BestScore)
            {
                _recordAnnounced = true;
                React(VoiceEvent.Record);
                return;
            }
            if (score >= _nextMilestone)
            {
                _nextMilestone += 1500;
                React(VoiceEvent.Encouragement);
            }
        }

        private void OnCollect(CollectibleType type, PowerUpType powerUp)
        {
            if (type == CollectibleType.GoldenGift)
                React(VoiceEvent.GoldenGift);
        }

        private void OnNearMiss() { React(VoiceEvent.NearMiss); }
        private void OnAbility(AbilityType ability) { React(VoiceEvent.Ability); }
        private void OnPowerUp(PowerUpType powerUp) { React(VoiceEvent.PowerUp); }

        private void OnCrash(string cause)
        {
            // Le crash (puis le game over) prime : on coupe la voix.
            StopVoice();
        }

        private void OnGameOver(int score, bool newRecord)
        {
            // Délai : laisser le SFX game_over/victoire respirer d'abord.
            React(newRecord ? VoiceEvent.Victory : VoiceEvent.Defeat, 1.4f);
        }

        private void OnDangerEntered()
        {
            _wasDanger = true;
            React(VoiceEvent.Danger); // Critical : interrompt tout
        }

        private void OnChaserHidden()
        {
            if (_wasDanger && _game != null &&
                _game.State == GameState.Playing)
                React(VoiceEvent.Praise); // semé !
            _wasDanger = false;
        }

        private void OnCaptureStarted()
        {
            _wasDanger = false;
            StopVoice(); // cinématique de capture : SFX critiques seuls
        }

        // =================================================================
        // Pilule de texte animé (+ portrait expressif)
        // =================================================================
        private void BuildOverlay()
        {
            _overlayRoot = MakeCanvas("VoiceReactionOverlay", 29000, false);
            _pill = UiFactory.Rect(_overlayRoot.transform, "ReactionPill",
                0.5f, 0.735f, 0f, 0f, 720f, 132f);
            _pillGroup = _pill.gameObject.AddComponent<CanvasGroup>();
            _pillGroup.alpha = 0f;
            _pillGroup.blocksRaycasts = false;
            _pillGroup.interactable = false;
            _pillBg = UiFactory.Panel(_pill, "PillBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), 72);
            _pillBg.raycastTarget = false;

            _portraitRoot = new GameObject("Portrait",
                typeof(RectTransform));
            _portraitRoot.transform.SetParent(_pill, false);
            RectTransform portraitRt =
                _portraitRoot.GetComponent<RectTransform>();
            portraitRt.anchorMin = portraitRt.anchorMax = new Vector2(0f, 0.5f);
            portraitRt.pivot = new Vector2(0.5f, 0.5f);
            portraitRt.anchoredPosition = new Vector2(82f, 0f);
            portraitRt.sizeDelta = new Vector2(112f, 112f);
            Image ring = _portraitRoot.AddComponent<Image>();
            ring.sprite = UiFactory.CircleSprite();
            ring.color = DesignSystem.PremiumGold;
            ring.raycastTarget = false;
            var faceGo = new GameObject("Face", typeof(RectTransform));
            faceGo.transform.SetParent(_portraitRoot.transform, false);
            RectTransform faceRt = faceGo.GetComponent<RectTransform>();
            faceRt.anchorMin = faceRt.anchorMax = new Vector2(0.5f, 0.5f);
            faceRt.pivot = new Vector2(0.5f, 0.5f);
            faceRt.sizeDelta = new Vector2(100f, 100f);
            _portrait = faceGo.AddComponent<Image>();
            _portrait.raycastTarget = false;
            _portrait.preserveAspect = true;

            _pillTextBox = UiFactory.Rect(_pill, "ReactionText",
                0.5f, 0.5f, 58f, 0f, 560f, 116f);
            _pillText = UiFactory.Label(_pillTextBox, "Label", string.Empty, 62,
                DesignSystem.SoftWhite);
            _pillText.font = UiFactory.FontDisplay;
            _pillText.supportRichText = true;
            UiFactory.AddOutline(_pillText, DesignSystem.MidnightNavy, 3f);
            UiFactory.AddShadow(_pillText, 0f, -4f, 0.45f);
            _pill.gameObject.SetActive(false);
        }

        private void ShowPill(VoiceLine line, VoiceHero hero)
        {
            string name = EffectiveName();
            string display = line.Text;
            if (line.IncludesName && name.Length > 0)
                display = display.Replace(name,
                    "<color=#FFC247>" + name + "</color>");
            _pillText.text = display;

            float width = Mathf.Clamp(430f + line.Text.Length * 27f,
                                      540f, 840f);
            _pill.sizeDelta = new Vector2(width, 132f);
            _pillTextBox.sizeDelta = new Vector2(width - 176f, 116f);
            // Police adaptative : les phrases longues (danger + prénom)
            // tiennent sur une ligne sans chevaucher le portrait.
            // Largeur moyenne d'un glyphe Lilita One ≈ 0,50 × taille.
            float fitSize = (width - 196f) /
                            Mathf.Max(1f, line.Text.Length * 0.50f);
            _pillText.fontSize = Mathf.Clamp(
                Mathf.FloorToInt(fitSize), 34, 56);

            Color accent = line.Priority == VoicePriority.Critical
                ? DesignSystem.CoralRed
                : line.Priority == VoicePriority.High
                    ? DesignSystem.PremiumGold
                    : DesignSystem.ElectricCyan;
            _pillBg.color = DesignSystem.WithAlpha(
                line.Priority == VoicePriority.Critical
                    ? DesignSystem.Hex(0x4A1420) : DesignSystem.DeepBlue,
                0.92f);
            _portraitRoot.GetComponent<Image>().color = accent;

            bool showPortrait = ShowPortraitInOverlay;
            if (showPortrait)
            {
                Sprite sprite = HeroPortraitProvider.GetPortraitSprite(
                    (CharacterId)(int)hero, 0, 256, ExpressionFor(line.Event));
                _portrait.sprite = sprite;
                showPortrait = sprite != null;
            }
            _portraitRoot.SetActive(showPortrait);
            _pillTextBox.anchoredPosition =
                new Vector2(showPortrait ? 58f : 0f, 0f);
            if (!showPortrait)
                _pillTextBox.sizeDelta = new Vector2(width - 56f, 116f);

            _pillShownAt = Time.unscaledTime;
            _pillDuration = Mathf.Clamp(1.5f + line.Text.Length * 0.045f,
                                        1.9f, 3.2f);
            _pill.gameObject.SetActive(true);
        }

        private void AnimatePill(float now)
        {
            if (_pill == null || !_pill.gameObject.activeSelf) return;
            float t = now - _pillShownAt;
            if (t >= _pillDuration)
            {
                _pill.gameObject.SetActive(false);
                _pillGroup.alpha = 0f;
                return;
            }
            // Pop élastique à l'entrée, fondu + légère montée à la sortie.
            float pop = UiFactory.EaseOutBack(Mathf.Clamp01(t / 0.30f));
            float scale = Mathf.LerpUnclamped(0.55f, 1f, pop);
            float wobble = Mathf.Sin(t * 14f) * 2.2f *
                           Mathf.Exp(-t * 4.5f);
            _pill.localScale = new Vector3(scale, scale, 1f);
            _pill.localRotation = Quaternion.Euler(0f, 0f, wobble);
            float fadeIn = Mathf.Clamp01(t / 0.12f);
            float fadeOut = Mathf.Clamp01((_pillDuration - t) / 0.35f);
            _pillGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            _pill.anchoredPosition = new Vector2(0f,
                Mathf.Lerp(0f, 26f, Mathf.Clamp01(
                    (t - (_pillDuration - 0.35f)) / 0.35f)));
        }

        // =================================================================
        // Réglages : bouton d'entrée (écran Paramètres) + modale autonome
        // =================================================================
        private void BuildEntryButton()
        {
            _entryRoot = MakeCanvas("VoiceSettingsEntry", 30000, true);
            Button button = UiFactory.ButtonAt(_entryRoot.transform,
                "VoiceEntryButton", string.Empty,
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.95f),
                DesignSystem.SoftWhite,
                1f, 1f, -168f, -196f, 288f, 104f, 44, OpenSettings,
                radius: 52);
            _entryLabel = button.GetComponentInChildren<Text>();
            _entryRoot.SetActive(false);
        }

        private void RefreshEntryVisibility()
        {
            bool show = !_modalOpen && _game != null &&
                        _game.State == GameState.Settings;
            if (_entryRoot.activeSelf != show) _entryRoot.SetActive(show);
            if (show) RefreshSettingsTexts();
        }

        private void BuildModal()
        {
            _modalRoot = MakeCanvas("VoiceSettingsModal", 31500, true);
            Image dim = UiFactory.Dim(_modalRoot.transform, 0.78f);
            dim.raycastTarget = true; // bloque les clics derrière la modale

            RectTransform card = UiFactory.Rect(_modalRoot.transform,
                "VoiceCard", 0.5f, 0.5f, 0f, 60f, 900f, 1100f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.98f),
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.45f),
                52, 5f);

            _modalTitle = RowLabel(card, "Title", 430f, 64,
                DesignSystem.Hex(0xFFE9A8), TextAnchor.MiddleCenter);
            _modalTitle.font = UiFactory.FontDisplay;

            // Prénom du joueur
            _nameLabel = RowLabel(card, "NameLabel", 320f, 46,
                DesignSystem.SoftWhite, TextAnchor.MiddleLeft);
            RectTransform fieldRt = UiFactory.Rect(card, "NameField",
                0.5f, 0.5f, 0f, 228f, 780f, 118f);
            Image fieldBg = UiFactory.Panel(fieldRt, "FieldBg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.9f), 36);
            fieldBg.raycastTarget = true;
            RectTransform inputTextRt = UiFactory.Stretch(fieldRt, "Text",
                28f);
            Text inputText = UiFactory.Label(inputTextRt, "Label",
                string.Empty, 54, DesignSystem.SoftWhite,
                TextAnchor.MiddleLeft);
            RectTransform placeholderRt = UiFactory.Stretch(fieldRt,
                "Placeholder", 28f);
            _namePlaceholder = UiFactory.Label(placeholderRt, "Label",
                string.Empty, 46, DesignSystem.MutedBlue,
                TextAnchor.MiddleLeft);
            _nameField = fieldRt.gameObject.AddComponent<InputField>();
            _nameField.textComponent = inputText;
            _nameField.placeholder = _namePlaceholder;
            _nameField.characterLimit = VoicePhraseBank.MaxPlayerNameLength;
            _nameField.contentType = InputField.ContentType.Name;
            _nameField.onEndEdit.AddListener(value =>
            {
                PlayerName = value;
                _nameField.SetTextWithoutNotify(PlayerName);
            });

            // Voix on/off
            _toggleLabel = RowLabel(card, "ToggleLabel", 78f, 46,
                DesignSystem.SoftWhite, TextAnchor.MiddleLeft);
            _voiceToggle = UiFactory.ToggleAt(card, "VoiceToggle",
                1f, 0.5f, -150f, 78f, VoiceEnabled, value =>
                {
                    VoiceEnabled = value;
                    if (!value) StopVoice();
                });

            // Volume voix
            _volumeLabel = RowLabel(card, "VolumeLabel", -62f, 46,
                DesignSystem.SoftWhite, TextAnchor.MiddleLeft);
            RectTransform valueRt = UiFactory.Rect(card, "VolumeValue",
                1f, 0.5f, -110f, -62f, 160f, 64f);
            _volumeValue = UiFactory.Label(valueRt, "Label", string.Empty,
                42, DesignSystem.ElectricCyan, TextAnchor.MiddleRight);
            _volumeSlider = UiFactory.SliderAt(card, "VoiceVolumeSlider",
                0.5f, 0.5f, 0f, -152f, 780f, VoiceVolume, value =>
                {
                    VoiceVolume = value;
                    _volumeValue.text = Percent(value);
                });

            // Tester + fermer
            Button test = UiFactory.ButtonAt(card, "TestVoiceButton",
                string.Empty, DesignSystem.PremiumGold,
                DesignSystem.MidnightNavy,
                0.5f, 0.5f, 0f, -292f, 780f, 124f, 50, TestVoice,
                radius: 62);
            _testLabel = test.GetComponentInChildren<Text>();
            Button close = UiFactory.ButtonAt(card, "CloseVoiceButton",
                string.Empty,
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f),
                DesignSystem.ElectricCyan,
                0.5f, 0.5f, 0f, -432f, 780f, 110f, 48, CloseSettings,
                radius: 55);
            _closeLabel = close.GetComponentInChildren<Text>();

            RectTransform statusRt = UiFactory.Rect(card, "Status",
                0.5f, 0.5f, 0f, -508f, 820f, 52f);
            _statusLabel = UiFactory.Label(statusRt, "Label", string.Empty,
                34, DesignSystem.MutedBlue);

            _modalRoot.SetActive(false);
            RefreshSettingsTexts();
        }

        private Text RowLabel(RectTransform card, string name, float posY,
                              int fontSize, Color color, TextAnchor align)
        {
            RectTransform rt = UiFactory.Rect(card, name, 0f, 0.5f,
                430f, posY, 800f, 76f);
            // Rect centre le pivot : on recale pour un libellé pleine largeur.
            rt.anchoredPosition = new Vector2(450f, posY);
            Text label = UiFactory.Label(rt, "Label", string.Empty,
                fontSize, color, align);
            return label;
        }

        private void RefreshSettingsTexts()
        {
            bool fr = Localization.IsFrench;
            if (_entryLabel != null)
                _entryLabel.text = fr ? "🎙 Voix" : "🎙 Voice";
            if (_modalTitle == null) return;
            _modalTitle.text = fr ? "Réactions vocales" : "Voice reactions";
            _nameLabel.text = fr ? "Ton prénom (prononcé en jeu)"
                                 : "Your first name (spoken in game)";
            _namePlaceholder.text = fr ? "Ex. Mustapha" : "E.g. Mustapha";
            _toggleLabel.text = fr ? "Voix du héros" : "Hero voice";
            _volumeLabel.text = fr ? "Volume de la voix" : "Voice volume";
            _testLabel.text = fr ? "▶ Tester la voix" : "▶ Test voice";
            _closeLabel.text = fr ? "Fermer" : "Close";
            _statusLabel.text = NativeTts.StatusDescription(fr);
        }

        private static string Percent(float value)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + " %";
        }

        private GameObject MakeCanvas(string name, int sortingOrder,
                                      bool raycast)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            if (raycast) root.AddComponent<GraphicRaycaster>();
            return root;
        }

        // =================================================================
        // Capture de contrôle (-voice-capture) : texte animé + modale.
        // Nom/langue/événement forcés SANS persistance, puis sortie.
        // =================================================================
        private IEnumerator CaptureModeIfRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            string outDir = null, name = "Mustapha", lang = "fr";
            VoiceEvent captureEvent = VoiceEvent.Praise;
            bool requested = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-voice-capture") requested = true;
                else if (args[i] == "-voice-out" && i + 1 < args.Length)
                    outDir = args[++i];
                else if (args[i] == "-voice-name" && i + 1 < args.Length)
                    name = args[++i];
                else if (args[i] == "-voice-lang" && i + 1 < args.Length)
                    lang = args[++i];
                else if (args[i] == "-voice-event" && i + 1 < args.Length)
                    Enum.TryParse(args[++i], true, out captureEvent);
            }
            if (!requested) yield break;
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Application.persistentDataPath,
                                      "voice-capture");
            Directory.CreateDirectory(outDir);
            Application.runInBackground = true;

            yield return new WaitForSecondsRealtime(3f);
            Localization.SetLanguage(lang);
            _nameOverride = VoicePhraseBank.SanitizePlayerName(name);
            if (_game != null) _game.SetState(GameState.Playing);
            ReactNow(captureEvent);
            _pillDuration = 30f; // capture : rendu logiciel lent, pilule figée
            yield return new WaitForSecondsRealtime(0.5f); // pic du pop
            ScreenCapture.CaptureScreenshot(
                Path.Combine(outDir, "voice-reaction.png"));
            yield return new WaitForSecondsRealtime(0.6f);

            OpenSettings();
            _nameField.SetTextWithoutNotify(_nameOverride);
            yield return new WaitForSecondsRealtime(0.6f);
            ScreenCapture.CaptureScreenshot(
                Path.Combine(outDir, "voice-settings.png"));
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[VoiceReactions] Captures écrites dans " + outDir);
            Application.Quit();
        }
    }
}
