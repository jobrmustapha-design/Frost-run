// =============================================================================
// FROST RUN V3 — HeroReactionHud.cs (détails héros : réactions HUD)
// Le beau visage du héros apparaît en coin d'écran lors des grands moments :
// super pouvoir ramassé/activé, combo qui monte, record battu, danger
// (poursuivant proche / frôlement), victoire (record au game over).
// Portrait EXPRESSIF rendu depuis le modèle 3D (HeroPortraitProvider +
// HeroExpression : joie / détermination / peur), pop élastique, bulle avec
// phrase signature, fondu de sortie. Typographie premium existante réutilisée
// (UiFactory : Lilita One titres, Baloo 2 ExtraBold phrases) — aucun style
// concurrent.
//
// Auto-bootstrapé (RuntimeInitializeOnLoadMethod) : aucun branchement requis
// dans UIManager/GameBootstrap. Canvas propre sortingOrder 90, SOUS l'UI
// joueur (100) : l'alerte poursuivant et le HUD restent toujours au-dessus
// (priorité absolue). Position coin gauche, ~1/3 bas : au-dessus de l'alerte
// poursuivant (bas-gauche), sous le score (haut-gauche), loin du bouton
// pouvoir (bas-droite). Transitoire (2,2 s), raycast désactivé partout :
// ne masque ni ne bloque jamais le gameplay.
//
// Déclencheurs (événements existants, lecture seule) :
//  - GameManager.OnPowerUpActivated / OnAbilityActivated -> PowerUp
//  - GameManager.OnScoreChanged (multiplicateur en hausse) -> Combo
//  - Score > BestScore en course (une fois par run)        -> Record
//  - EffectsManager.DangerPulse01 franchit 0,55 / OnNearMiss -> Danger
//  - GameManager.OnGameOver(nouveau record)                 -> Victory
// API publique pour le coordinateur : HeroReactionHud.Show(kind).
//
// Captures de validation : lancer le player avec -reaction-capture
// -rc-out <dossier> (1080x2400) : dos de chaque héros en course +
// réactions pouvoir/combo/record/danger/victoire, puis quit.
// =============================================================================
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PereNoelDash
{
    public enum HeroReactionKind
    {
        PowerUp,
        Combo,
        Record,
        Danger,
        Victory
    }

    public class HeroReactionHud : MonoBehaviour
    {
        public static HeroReactionHud Instance { get; private set; }

        /// <summary>Déclenche une réaction du héros sélectionné (coordinateur).</summary>
        public static void Show(HeroReactionKind kind)
        {
            if (Instance != null) Instance.Request(kind, 0);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Instance != null) return;
            var go = new GameObject("HeroReactionHud");
            DontDestroyOnLoad(go);
            go.AddComponent<HeroReactionHud>();

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "-reaction-capture") continue;
                var director = new GameObject("ReactionCaptureDirector");
                DontDestroyOnLoad(director);
                director.AddComponent<ReactionCaptureDirector>();
                break;
            }
        }

        // ---------- état ----------
        private Canvas _canvas;
        private RectTransform _root;
        private CanvasGroup _group;
        private Image _disc;
        private Image _ring;
        private Image _portrait;
        private Image _bubble;
        private Image _bubbleTail;
        private Text _title;
        private Text _phrase;
        private readonly Image[] _sparkles = new Image[4];

        private GameManager _game;
        private bool _wired;
        private int _prevMultiplier = 1;
        private bool _recordShownThisRun;
        private bool _dangerArmed = true;
        private float _comboCooldownUntil;
        private float _powerCooldownUntil;
        private float _dangerCooldownUntil;

        private bool _showing;
        private HeroReactionKind _currentKind;
        private float _showStart;
        private float _showDuration = 2.2f;
        private const float FadeOutSeconds = 0.35f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildUi();
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unwire();
        }

        // ---------- construction UI (styles UiFactory existants) ----------
        private void BuildUi()
        {
            var canvasGo = new GameObject("HeroReactionCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Sous l'UI joueur (100) : alerte poursuivant prioritaire.
            _canvas.sortingOrder = 90;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f; // même réglage que UIManager

            // Racine coin gauche, tiers bas (unités référence 1080 de large).
            // Compacte, dans le coin gauche et semi-transparente : le héros
            // et la voie centrale restent entièrement visibles.
            _root = UiFactory.Rect(canvasGo.transform, "ReactionRoot",
                0f, 0.58f, 16f, 0f, 484f, 132f);
            _root.pivot = new Vector2(0f, 0.5f);
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.interactable = false;
            _group.blocksRaycasts = false;

            // Disque portrait : fond nuit + anneau accent + visage expressif.
            _disc = UiFactory.PanelAt(_root, "PortraitDisc", 0f, 0.5f,
                58f, 0f, 116f, 116f,
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.88f), 58);
            _disc.sprite = UiFactory.CircleSprite();
            _disc.type = Image.Type.Simple;

            // Masque circulaire : le portrait (tête+épaules, marges
            // transparentes) est zoomé pour que le VISAGE remplisse le
            // disque, découpé proprement par le cercle.
            var mask = _disc.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            _portrait = UiFactory.PanelAt(_disc.rectTransform, "Portrait",
                0.5f, 0.5f, 0f, -9f, 160f, 160f, Color.white, 58);
            _portrait.sprite = null;
            _portrait.type = Image.Type.Simple;
            _portrait.preserveAspect = true;

            _ring = UiFactory.PanelAt(_root, "PortraitRing", 0f, 0.5f,
                58f, 0f, 122f, 122f, DesignSystem.PremiumGold, 61);
            _ring.sprite = UiFactory.RingSprite();
            _ring.type = Image.Type.Simple;

            // Bulle phrase : crème arrondie + pointe vers le portrait.
            _bubbleTail = UiFactory.PanelAt(_root, "BubbleTail", 0f, 0.5f,
                126f, -10f, 28f, 28f,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f), 6);
            _bubbleTail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            _bubble = UiFactory.PanelAt(_root, "Bubble", 0f, 0.5f,
                310f, 4f, 348f, 124f,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.88f), 34);
            UiFactory.AddShadow(_bubble, 0f, -6f, 0.35f);

            _title = MakeLabel(_bubble.rectTransform, "ReactionTitle",
                26, UiFactory.FontButton, DesignSystem.CoralRed,
                new Vector2(0f, 36f), new Vector2(304f, 36f),
                TextAnchor.MiddleLeft);
            _title.horizontalOverflow = HorizontalWrapMode.Wrap;
            _title.verticalOverflow = VerticalWrapMode.Truncate;
            UiFactory.FitText(_title, 20);
            _phrase = MakeLabel(_bubble.rectTransform, "ReactionPhrase",
                30, UiFactory.Font, DesignSystem.MidnightNavy,
                new Vector2(0f, -24f), new Vector2(304f, 68f),
                TextAnchor.MiddleLeft);
            _phrase.horizontalOverflow = HorizontalWrapMode.Wrap;
            _phrase.verticalOverflow = VerticalWrapMode.Truncate;
            UiFactory.FitTextMultiline(_phrase, 22);

            for (int i = 0; i < _sparkles.Length; i++)
            {
                _sparkles[i] = UiFactory.PanelAt(_root, "Sparkle" + i, 0f, 0.5f,
                    58f, 0f, 28f, 28f, DesignSystem.PremiumGold, 6);
                _sparkles[i].sprite = UiFactory.SparkleSprite();
                _sparkles[i].type = Image.Type.Simple;
            }
        }

        private static Text MakeLabel(Transform parent, string name, int size,
            Font font, Color color, Vector2 pos, Vector2 dims, TextAnchor anchor)
        {
            RectTransform rt = UiFactory.Rect(parent, name, 0.5f, 0.5f,
                pos.x, pos.y, dims.x, dims.y);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        // ---------- branchement événements (lecture seule) ----------
        private void Update()
        {
            if (!_wired)
            {
                _game = GameManager.Instance;
                if (_game != null) Wire();
            }
            PollDangerAndRecord();
            Animate();
        }

        private void Wire()
        {
            _wired = true;
            _game.OnPowerUpActivated += OnPowerUp;
            _game.OnAbilityActivated += OnAbility;
            _game.OnScoreChanged += OnScore;
            _game.OnNearMiss += OnNearMiss;
            _game.OnGameOver += OnGameOver;
            _game.OnRunStarted += OnRunStarted;
        }

        private void Unwire()
        {
            if (!_wired || _game == null) return;
            _game.OnPowerUpActivated -= OnPowerUp;
            _game.OnAbilityActivated -= OnAbility;
            _game.OnScoreChanged -= OnScore;
            _game.OnNearMiss -= OnNearMiss;
            _game.OnGameOver -= OnGameOver;
            _game.OnRunStarted -= OnRunStarted;
            _wired = false;
        }

        private void OnPowerUp(PowerUpType type) { Request(HeroReactionKind.PowerUp, 0); }
        private void OnAbility(AbilityType type) { Request(HeroReactionKind.PowerUp, 0); }

        private void OnScore(int score, int multiplier)
        {
            if (multiplier > _prevMultiplier && multiplier >= 2)
                Request(HeroReactionKind.Combo, multiplier);
            _prevMultiplier = multiplier;
        }

        private void OnNearMiss()
        {
            // Frôlement : peur brève, mais jamais en spam.
            if (Time.unscaledTime >= _dangerCooldownUntil)
                Request(HeroReactionKind.Danger, 0);
        }

        private void OnGameOver(int score, bool newRecord)
        {
            if (newRecord) Request(HeroReactionKind.Victory, 0);
        }

        private void OnRunStarted(HeroId hero)
        {
            _recordShownThisRun = false;
            _prevMultiplier = 1;
            _dangerArmed = true;
        }

        private void PollDangerAndRecord()
        {
            if (_game == null || _game.State != GameState.Playing) return;

            // Poursuivant proche : front montant de la menace, réarmé
            // seulement quand Givre recule franchement (pas de clignotement).
            EffectsManager fx = EffectsManager.Instance;
            if (fx != null)
            {
                float threat = fx.DangerPulse01;
                if (_dangerArmed && threat > 0.55f &&
                    Time.unscaledTime >= _dangerCooldownUntil)
                {
                    _dangerArmed = false;
                    Request(HeroReactionKind.Danger, 0);
                }
                else if (threat < 0.28f)
                {
                    _dangerArmed = true;
                }
            }

            // Record battu EN COURSE (BestScore n'est mis à jour qu'au
            // game over : le franchissement est donc détectable ici).
            if (!_recordShownThisRun && _game.BestScore > 200 &&
                _game.Score > _game.BestScore)
            {
                _recordShownThisRun = true;
                Request(HeroReactionKind.Record, 0);
            }
        }

        // ---------- priorités / cooldowns ----------
        private static int Priority(HeroReactionKind kind)
        {
            switch (kind)
            {
                case HeroReactionKind.Danger: return 4;
                case HeroReactionKind.Victory: return 3;
                case HeroReactionKind.Record: return 3;
                case HeroReactionKind.PowerUp: return 2;
                default: return 1; // Combo
            }
        }

        public void Request(HeroReactionKind kind, int comboMultiplier)
        {
            float now = Time.unscaledTime;
            // Cooldowns anti-spam par famille.
            if (kind == HeroReactionKind.Combo && now < _comboCooldownUntil) return;
            if (kind == HeroReactionKind.PowerUp && now < _powerCooldownUntil) return;
            if (kind == HeroReactionKind.Danger && now < _dangerCooldownUntil) return;
            // Une réaction en cours n'est remplacée que par plus prioritaire
            // (le danger préempte combo/pouvoir) — sauf Record/Victoire,
            // moments uniques qui passent toujours.
            bool uniqueMoment = kind == HeroReactionKind.Record ||
                                kind == HeroReactionKind.Victory;
            if (_showing && !uniqueMoment &&
                Priority(kind) < Priority(_currentKind)) return;
            if (_showing && kind == _currentKind &&
                now - _showStart < _showDuration - FadeOutSeconds) return;

            if (kind == HeroReactionKind.Combo) _comboCooldownUntil = now + 7f;
            if (kind == HeroReactionKind.PowerUp) _powerCooldownUntil = now + 4f;
            if (kind == HeroReactionKind.Danger) _dangerCooldownUntil = now + 6f;

            Present(kind, comboMultiplier);
        }

        /// <summary>Présentation forcée (captures de validation, moments
        /// scénarisés du coordinateur) : ignore priorités et cooldowns.</summary>
        public void ForceShow(HeroReactionKind kind, int comboMultiplier = 0)
        {
            Present(kind, comboMultiplier);
        }

        // ---------- présentation ----------
        private void Present(HeroReactionKind kind, int comboMultiplier)
        {
            CharacterId hero = CurrentHero();
            CharacterDefinition def = CharacterCatalog.Get(hero);
            bool french = _game == null || _game.Language != "en";

            HeroExpression expression;
            Color accent;
            string title;
            string phrase;
            switch (kind)
            {
                case HeroReactionKind.PowerUp:
                    expression = HeroExpression.Determined;
                    accent = DesignSystem.ElectricCyan;
                    title = french ? "SUPER POUVOIR !" : "SUPER POWER!";
                    phrase = PhraseAt(def, french, 2);
                    break;
                case HeroReactionKind.Combo:
                    expression = HeroExpression.Joy;
                    accent = DesignSystem.Hex(0xFF4FD8);
                    title = "COMBO x" + Mathf.Max(2, comboMultiplier) + " !";
                    phrase = PhraseAt(def, french, 2);
                    break;
                case HeroReactionKind.Record:
                    expression = HeroExpression.Joy;
                    accent = DesignSystem.PremiumGold;
                    title = french ? "NOUVEAU RECORD !" : "NEW RECORD!";
                    phrase = french ? def.SignatureFr : def.SignatureEn;
                    break;
                case HeroReactionKind.Danger:
                    expression = HeroExpression.Fear;
                    accent = DesignSystem.CoralRed;
                    title = french ? "DANGER !" : "DANGER!";
                    phrase = french ? "Il se rapproche !" : "He's gaining on me!";
                    break;
                default: // Victory
                    expression = HeroExpression.Joy;
                    accent = DesignSystem.SuccessGreen;
                    title = french ? "VICTOIRE !" : "VICTORY!";
                    phrase = PhraseAt(def, french, 4);
                    break;
            }

            Sprite portrait = HeroPortraitProvider.GetPortraitSprite(
                hero, CurrentSkin(hero), 384, expression);
            _portrait.sprite = portrait;
            _portrait.enabled = portrait != null;
            _ring.color = accent;
            _title.text = title;
            _title.color = accent == DesignSystem.PremiumGold
                ? DesignSystem.Hex(0xB97A0B) : accent;
            _phrase.text = phrase;
            for (int i = 0; i < _sparkles.Length; i++)
            {
                _sparkles[i].color = accent;
                _sparkles[i].enabled = kind != HeroReactionKind.Danger;
            }
            // Victoire au game over : passer brièvement au-dessus de l'UI
            // (sinon le panneau de fin masque la célébration). En course,
            // on reste sous le HUD, alerte poursuivant prioritaire.
            _canvas.sortingOrder = kind == HeroReactionKind.Victory ? 110 : 90;

            _currentKind = kind;
            _showing = true;
            _showStart = Time.unscaledTime;
            _showDuration = kind == HeroReactionKind.Danger ? 1.8f : 2.3f;
            SetVisible(true);
            Animate();
        }

        private static string PhraseAt(CharacterDefinition def, bool french, int index)
        {
            string[] phrases = french ? def.PhrasesFr : def.PhrasesEn;
            if (phrases != null && index >= 0 && index < phrases.Length &&
                !string.IsNullOrEmpty(phrases[index]))
                return phrases[index];
            return french ? def.SignatureFr : def.SignatureEn;
        }

        private static CharacterId CurrentHero()
        {
            string id = UiIntegration.SelectedCharacterId;
            return HeroPortraitProvider.TryParseId(id, out CharacterId hero)
                ? hero : CharacterId.Niko;
        }

        private static int CurrentSkin(CharacterId hero)
        {
            try
            {
                SaveData data = SaveManager.Data;
                int index = (int)hero;
                if (data != null && data.EquippedSkins != null &&
                    index >= 0 && index < data.EquippedSkins.Length)
                    return data.EquippedSkins[index];
            }
            catch { /* sauvegarde pas encore chargée : skin 0 */ }
            return 0;
        }

        private void SetVisible(bool visible)
        {
            if (_root != null) _root.gameObject.SetActive(visible);
            if (!visible) _showing = false;
        }

        // Pop élastique + balancement + fondu/sortie latérale, en temps
        // réel non scalé (visible même en pause de fin de course).
        private void Animate()
        {
            if (!_showing) return;
            float t = Time.unscaledTime - _showStart;
            if (t >= _showDuration)
            {
                SetVisible(false);
                return;
            }

            float pop = UiFactory.EaseOutBack(Mathf.Clamp01(t / 0.38f));
            float bob = Mathf.Sin(t * 5.2f) * 5f * Mathf.Clamp01(t / 0.4f);
            float wobble = Mathf.Sin(t * 6.5f) * 2.4f *
                           Mathf.Exp(-t * 2.2f);
            float tremble = _currentKind == HeroReactionKind.Danger
                ? Mathf.Sin(t * 46f) * 3.5f * Mathf.Exp(-t * 1.6f) : 0f;

            float fade = 1f;
            float slideX = 0f;
            float remaining = _showDuration - t;
            if (remaining < FadeOutSeconds)
            {
                float f = remaining / FadeOutSeconds;
                fade = f;
                slideX = (1f - f) * -70f;
            }

            _group.alpha = fade;
            _root.anchoredPosition = new Vector2(16f + slideX + tremble, bob);
            float scale = Mathf.Max(0.01f, pop);
            _root.localScale = new Vector3(scale, scale, 1f);
            _root.localRotation = Quaternion.Euler(0f, 0f, wobble);

            // Étincelles qui orbitent le portrait (joie/record/pouvoir).
            for (int i = 0; i < _sparkles.Length; i++)
            {
                if (!_sparkles[i].enabled) continue;
                float angle = t * 2.6f + i * (Mathf.PI * 0.5f);
                float radius = 68f + Mathf.Sin(t * 7f + i) * 10f;
                RectTransform rt = _sparkles[i].rectTransform;
                rt.anchoredPosition = new Vector2(
                    58f + Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * 0.92f);
                float s = 0.7f + 0.45f * Mathf.Sin(t * 9f + i * 1.7f);
                rt.localScale = new Vector3(s, s, 1f);
                rt.localRotation = Quaternion.Euler(0f, 0f, t * 140f + i * 40f);
            }
        }
    }

    /// <summary>
    /// Captures de validation V3 (player, -reaction-capture) : dos de
    /// chaque héros en course réelle + réactions pouvoir/combo/record/
    /// danger/victoire à 1080x2400, dans -rc-out ou persistentDataPath.
    /// </summary>
    public class ReactionCaptureDirector : MonoBehaviour
    {
        private string _outDir;

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            _outDir = Path.Combine(Application.persistentDataPath, "reactions");
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-rc-out") _outDir = args[i + 1];
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[ReactionCapture] écran " + Screen.width + "x" +
                      Screen.height + " sortie=" + _outDir);

            yield return new WaitForSecondsRealtime(3f);
            GameManager game = GameManager.Instance;
            if (game == null)
            {
                Debug.LogError("[ReactionCapture] GameManager absent");
                Application.Quit();
                yield break;
            }
            HideCaptureChrome();

            CharacterId[] order = CharacterCatalog.DisplayOrder;
            for (int i = 0; i < order.Length; i++)
            {
                yield return StartPlaying(game, order[i]);
                yield return new WaitForSecondsRealtime(1.1f);
                HideCaptureChrome();
                yield return Capture("dos-" +
                    CharacterCatalog.IdString(order[i]) + "-course");
            }

            // Réactions sur une course fraîche de Niko.
            yield return StartPlaying(game, CharacterId.Niko);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return React(HeroReactionKind.PowerUp, "reaction-pouvoir");
            yield return React(HeroReactionKind.Combo, "reaction-combo");
            yield return React(HeroReactionKind.Record, "reaction-record");
            yield return React(HeroReactionKind.Danger, "reaction-danger");
            yield return React(HeroReactionKind.Victory, "reaction-victoire");

            // Peau/blush sur carnation mate : réaction de Zia.
            yield return StartPlaying(game, CharacterId.Zia);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return React(HeroReactionKind.PowerUp, "reaction-zia-pouvoir");

            Debug.Log("[ReactionCapture] terminé");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private IEnumerator React(HeroReactionKind kind, string name)
        {
            if (HeroReactionHud.Instance != null)
                HeroReactionHud.Instance.ForceShow(kind, 3);
            yield return new WaitForSecondsRealtime(0.55f);
            HideCaptureChrome();
            yield return Capture(name);
            yield return new WaitForSecondsRealtime(2.1f);
        }

        private IEnumerator StartPlaying(GameManager game, CharacterId id)
        {
            if (game.Characters != null)
            {
                game.Characters.GrantCharacter(id, false);
                game.Characters.TrySelectCharacter(id, -1, false);
            }
            game.StartRun();
            float waited = 0f;
            while (game.State != GameState.Playing && waited < 40f)
            {
                waited += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }

        private static void HideCaptureChrome()
        {
            GameObject chip = GameObject.Find("OwnerEntry");
            if (chip != null) chip.SetActive(false);
            GameObject onboarding = GameObject.Find("OnboardingCard");
            if (onboarding != null && onboarding.transform.parent != null)
                onboarding.transform.parent.gameObject.SetActive(false);
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[ReactionCapture] " + path);
            yield return new WaitForSecondsRealtime(0.8f);
        }
    }
}
