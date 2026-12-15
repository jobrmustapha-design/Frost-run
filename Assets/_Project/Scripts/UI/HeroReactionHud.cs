// =============================================================================
// FROST RUN V3 — HeroReactionHud.cs (détails héros : réactions HUD)
// Le beau visage du héros apparaît en coin d'écran lors des grands moments :
// super pouvoir ramassé/activé, combo qui monte, record battu, danger
// (poursuivant proche / frôlement), victoire (record au game over).
// Portrait EXPRESSIF rendu depuis le modèle 3D (HeroPortraitProvider +
// HeroExpression : joie / détermination / peur), pop élastique, bulle avec
// libellé d'événement factuel (COMBO x3, NOUVEAU RECORD…), fondu de sortie.
// AUCUNE voix ni phrase de félicitation : réactions vocales/TTS supprimées
// le 2026-12-13 sur ordre de Mustapha (voir docs/VOICE.md).
// Typographie premium existante réutilisée (UiFactory) — aucun style
// concurrent.
//
// Auto-bootstrapé (RuntimeInitializeOnLoadMethod) : aucun branchement requis
// dans UIManager/GameBootstrap. Canvas propre sortingOrder 90, SOUS l'UI
// joueur (100) : l'alerte poursuivant et le HUD restent toujours au-dessus
// (priorité absolue). AUCUN GraphicRaycaster : ne bloque jamais un toucher
// (bouton pouvoir compris).
//
// Emplacement 4.0.1 (bug captures 4.0.0 : la bulle à 58 % de hauteur,
// large de 484, recouvrait voie/badges et le portrait pouvait rester un
// cercle rouge vide) : pastille compacte haut-gauche dans la seule bande
// libre du HUD de course, ancrée au HAUT (stable 540x960 -> 1080x2400) :
// x 16..356, y 452..556 depuis le haut (unités réf. 1080 de large).
// Voisins vérifiés : pièces y<=314, barre bonus y 340..444 (x>=250),
// combo x>=360, bannière/événement y>=602, phrase bas y 406..498 du bas,
// poursuite bas-gauche, pouvoir bas-droite x>=786 : aucun recouvrement.
// À cette hauteur la voie est au centre (point de fuite) : le joueur,
// les obstacles proches et les badges restent entièrement visibles.
// Safe area réelle (UiSafeArea) + match adaptatif identique à UIManager.
//
// Perf visuelle sobre (remarques Mustapha 4.0.1, Redmi) : canvas séparé
// de 6 graphiques (le fondu ne reconstruit jamais le canvas HUD entier),
// aucune particule/étincelle, aucune ombre portée, portrait 256 px
// (affiché <=104) pré-rendu en menu une expression à la fois pour ne
// jamais payer un rendu 3D pendant la course, contrôles d'écran à 4 Hz.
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

            // PRODUCTION Android/iOS : capture QA fermée (argument
            // injectable via l'intent ; le directeur octroie des héros).
            if (!EnvironmentConfig.QaAutomationAllowed) return;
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
        // Géométrie 4.0.1 (unités référence, voir en-tête) : racine
        // 340x104 ancrée haut-gauche, pivot bord gauche/centre.
        private const float RootX = 16f;
        private const float RootTopY = -504f; // centre, depuis le haut
        private const float RootWidth = 340f;
        private const float RootHeight = 104f;

        private Canvas _canvas;
        private CanvasScaler _scaler;
        private RectTransform _root;
        private CanvasGroup _group;
        private Image _disc;
        private Image _ring;
        private Image _portrait;
        private Text _fallbackGlyph;
        private Image _bubble;
        private Text _title;
        private RectTransform _vipBadge;

        private GameManager _game;
        private bool _wired;
        private int _prevMultiplier = 1;
        private bool _recordShownThisRun;
        private bool _dangerArmed = true;
        private float _comboCooldownUntil;
        private float _powerCooldownUntil;
        private float _dangerCooldownUntil;

        private float _nextMatchCheck;
        private string _prewarmKey;
        private int _prewarmIndex;
        private float _prewarmNext;

        private bool _showing;
        private HeroReactionKind _currentKind;
        private float _showStart;
        private float _showDuration = 2.2f;
        private const float FadeOutSeconds = 0.30f;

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
            // Pas de GraphicRaycaster : aucun toucher n'est intercepté.
            _canvas.sortingOrder = 90;
            _scaler = canvasGo.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080f, 1920f);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            UpdateCanvasMatch();

            // Safe area réelle (encoche/barre gestuelle), comme UIManager :
            // la pastille ne peut pas sortir de la zone sûre.
            RectTransform safe = UiFactory.Stretch(canvasGo.transform, "ReactionSafeArea");
            safe.gameObject.AddComponent<UiSafeArea>();

            _root = UiFactory.Rect(safe, "ReactionRoot",
                0f, 1f, RootX, RootTopY, RootWidth, RootHeight);
            _root.pivot = new Vector2(0f, 0.5f);
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.interactable = false;
            _group.blocksRaycasts = false;

            // Disque portrait : fond nuit + anneau accent. SANS Mask
            // (4.0.1) : le masque circulaire pouvait laisser un cercle
            // vide ; on reprend la géométrie prouvée du portrait HUD
            // d'UIManager (halo + image preserveAspect, fond transparent).
            _disc = UiFactory.PanelAt(_root, "PortraitDisc", 0f, 0.5f,
                48f, 0f, 96f, 96f,
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), 48);
            _disc.sprite = UiFactory.CircleSprite();
            _disc.type = Image.Type.Simple;
            _disc.raycastTarget = false;

            // Repli JAMAIS vide : initiale du héros, visible seulement si
            // aucun portrait n'a pu être rendu (voir Present).
            _fallbackGlyph = MakeLabel(_root, "PortraitFallback",
                48, UiFactory.FontButton, DesignSystem.SoftWhite,
                new Vector2(48f, 0f), new Vector2(92f, 92f),
                TextAnchor.MiddleCenter);
            _fallbackGlyph.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _fallbackGlyph.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _fallbackGlyph.rectTransform.anchoredPosition = new Vector2(48f, 0f);

            // 104 px : le visage (tête+épaules, marges transparentes du
            // sprite) remplit le disque sans toucher la bulle (x>=104).
            _portrait = UiFactory.PanelAt(_root, "Portrait", 0f, 0.5f,
                48f, 0f, 104f, 104f, Color.white, 52);
            _portrait.sprite = null;
            _portrait.type = Image.Type.Simple;
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            _portrait.enabled = false;

            _ring = UiFactory.PanelAt(_root, "PortraitRing", 0f, 0.5f,
                48f, 0f, 104f, 104f, DesignSystem.PremiumGold, 52);
            _ring.sprite = UiFactory.RingSprite();
            _ring.type = Image.Type.Simple;
            _ring.raycastTarget = false;

            // Bulle libellé compacte, sans pointe orpheline : x 104..340.
            _bubble = UiFactory.PanelAt(_root, "Bubble", 0f, 0.5f,
                222f, 0f, 236f, 64f,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.92f), 32);
            _bubble.raycastTarget = false;

            // Badge VIP des héros MYTHIQUES (Elaphe/Arsalan) : pastille or
            // centrée sous le portrait (x 6..90, bas à -59 du centre,
            // soit y<=563 du haut même pop 1,02 + balancement) — dans la
            // bande libre, sans toucher la bulle (x>=104) ni la bannière
            // (y>=602). Masqué pour les autres héros (voir Present).
            _vipBadge = UiFactory.VipBadge(_root, "VipBadge",
                Localization.T("badge_vip"), 0f, 0.5f, 48f, -44f, 84f, 30f, 24);
            _vipBadge.gameObject.SetActive(false);

            _title = MakeLabel(_bubble.rectTransform, "ReactionTitle",
                36, UiFactory.FontButton, DesignSystem.CoralRed,
                Vector2.zero, new Vector2(208f, 56f),
                TextAnchor.MiddleCenter);
            UiFactory.FitText(_title, 24);
        }

        // Même match adaptatif qu'UIManager : écran plus haut que 16:9
        // -> match WIDTH, plus large/court -> match HEIGHT. Les deux
        // canvas partagent ainsi exactement la même géométrie à tous
        // les formats (540x960 .. 1080x2400 et au-delà).
        private void UpdateCanvasMatch()
        {
            if (_scaler == null || Screen.height <= 0) return;
            float aspect = Screen.width / (float)Screen.height;
            float match = aspect > 1080f / 1920f ? 1f : 0f;
            if (Mathf.Abs(_scaler.matchWidthOrHeight - match) > 0.01f)
                _scaler.matchWidthOrHeight = match;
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
            // 4 Hz suffit pour rotation/redimensionnement (perf Redmi).
            if (Time.unscaledTime >= _nextMatchCheck)
            {
                _nextMatchCheck = Time.unscaledTime + 0.25f;
                UpdateCanvasMatch();
            }
            if (!_wired)
            {
                _game = GameManager.Instance;
                if (_game != null) Wire();
            }
            // Jamais d'élément orphelin hors course : une réaction de
            // course disparaît dès qu'on quitte Playing/Countdown
            // (pause, menus) ; la victoire ne vit qu'en course (capture)
            // et au game over.
            if (_showing && _game != null)
            {
                GameState state = _game.State;
                bool allowed = _currentKind == HeroReactionKind.Victory
                    ? state == GameState.Playing || state == GameState.GameOver
                    : state == GameState.Playing || state == GameState.Countdown;
                if (!allowed) SetVisible(false);
            }
            PollDangerAndRecord();
            PrewarmPortraitsInMenu();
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
            SetVisible(false);
            _recordShownThisRun = false;
            _prevMultiplier = 1;
            _dangerArmed = true;
        }

        // Pré-rendu des portraits expressifs EN MENU, une expression
        // toutes les 0,6 s : le premier DANGER/COMBO en course ne paie
        // jamais un rendu 3D (à-coup Redmi). Clé héros+skin+tenue :
        // un changement d'équipement relance le pré-rendu en menu.
        private static readonly HeroExpression[] PrewarmExpressions =
        {
            HeroExpression.Fear, HeroExpression.Joy,
            HeroExpression.Determined, HeroExpression.Smile
        };

        private void PrewarmPortraitsInMenu()
        {
            if (_game == null || _showing) return;
            GameState state = _game.State;
            if (state != GameState.Home &&
                state != GameState.CharacterSelect &&
                state != GameState.CircuitSelect) return;
            if (Time.unscaledTime < _prewarmNext) return;

            CharacterId hero = CurrentHero();
            int skin = CurrentSkin(hero);
            string outfit = string.Empty;
            try { outfit = WardrobeCatalog.EffectiveOutfit(hero).Id; }
            catch { /* tenue inconnue : clé héros+skin suffit */ }
            string key = hero + "_" + skin + "_" + outfit;
            if (key != _prewarmKey)
            {
                _prewarmKey = key;
                _prewarmIndex = 0;
            }
            if (_prewarmIndex >= PrewarmExpressions.Length) return;
            _prewarmNext = Time.unscaledTime + 0.6f;
            try
            {
                HeroPortraitProvider.GetPortraitSprite(hero, skin, 256,
                    PrewarmExpressions[_prewarmIndex]);
            }
            catch { /* repli initiale/sourire géré dans Present */ }
            _prewarmIndex++;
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
            bool mythic = (int)hero == 5 || (int)hero == 6; // Elaphe / Arsalan

            HeroExpression expression;
            Color accent;
            string title;
            switch (kind)
            {
                case HeroReactionKind.PowerUp:
                    expression = HeroExpression.Determined;
                    accent = DesignSystem.ElectricCyan;
                    title = Localization.T("reaction_power");
                    break;
                case HeroReactionKind.Combo:
                    expression = HeroExpression.Joy;
                    accent = DesignSystem.Hex(0xFF4FD8);
                    title = Localization.T("reaction_combo", Mathf.Max(2, comboMultiplier));
                    break;
                case HeroReactionKind.Record:
                    expression = HeroExpression.Joy;
                    accent = DesignSystem.PremiumGold;
                    title = Localization.T("reaction_record");
                    break;
                case HeroReactionKind.Danger:
                    expression = HeroExpression.Fear;
                    accent = DesignSystem.CoralRed;
                    title = Localization.T("reaction_danger");
                    break;
                default: // Victory
                    expression = HeroExpression.Joy;
                    accent = DesignSystem.SuccessGreen;
                    title = Localization.T("reaction_victory");
                    break;
            }

            // Chaîne de repli anti-cercle-vide (4.0.1) : portrait
            // expressif -> portrait sourire prouvé (même résolution que
            // le HUD UIManager) -> initiale du héros. Chaque étape est
            // protégée : une exception du rendu ne laisse plus jamais
            // un anneau rouge sans visage.
            int skin = CurrentSkin(hero);
            Sprite portrait = null;
            try
            {
                portrait = HeroPortraitProvider.GetPortraitSprite(
                    hero, skin, 256, expression);
            }
            catch { portrait = null; }
            if (portrait == null)
            {
                // Sourire du même héros/tenue (clé cache fidèle tenue),
                // avant le repli générique UiFactory.
                try
                {
                    portrait = HeroPortraitProvider.GetPortraitSprite(
                        hero, skin, 256, HeroExpression.Smile);
                }
                catch { portrait = null; }
            }
            if (portrait == null)
            {
                try
                {
                    portrait = UiFactory.ResolveHeroPortraitSprite(
                        HeroIdString(hero), skin);
                }
                catch { portrait = null; }
            }
            _portrait.sprite = portrait;
            _portrait.enabled = portrait != null;
            _fallbackGlyph.text = hero.ToString().Substring(0, 1);
            _fallbackGlyph.color = accent;
            _fallbackGlyph.enabled = portrait == null;
            _ring.color = accent;
            // Identité MYTHIQUE lisible même en petit : disque teinté aux
            // couleurs du design validé (Elaphe rose profond/hoodie
            // turquoise-rose, Arsalan bleu profond/hoodie bleu-orange,
            // portrait fidèle inchangé par-dessus) + badge VIP or.
            _disc.color = (int)hero == 5
                ? DesignSystem.WithAlpha(DesignSystem.Hex(0x7A1440), 0.94f)
                : (int)hero == 6
                    ? DesignSystem.WithAlpha(DesignSystem.Hex(0x0E3A6E), 0.94f)
                    : DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f);
            if (_vipBadge != null) _vipBadge.gameObject.SetActive(mythic);
            _title.text = title;
            _title.color = accent == DesignSystem.PremiumGold
                ? DesignSystem.Hex(0xB97A0B) : accent;
            // Victoire au game over : passer brièvement au-dessus de l'UI
            // (sinon le panneau de fin masque la célébration). En course,
            // on reste sous le HUD, alerte poursuivant prioritaire.
            _canvas.sortingOrder = kind == HeroReactionKind.Victory ? 110 : 90;

            _currentKind = kind;
            _showing = true;
            _showStart = Time.unscaledTime;
            _showDuration = kind == HeroReactionKind.Danger ? 1.6f : 2.0f;
            SetVisible(true);
            Animate();
        }

        private static string HeroIdString(CharacterId hero)
        {
            switch (hero)
            {
                case CharacterId.Zia: return "zia";
                case CharacterId.Kai: return "kai";
                case CharacterId.Amira: return "amira";
                case CharacterId.Santa: return "santa";
                default:
                    // Elaphe (5) / Arsalan (6) en cast défensif : le repli
                    // portrait doit rester LEUR portrait, jamais Niko.
                    if ((int)hero == 5) return "elaphe";
                    if ((int)hero == 6) return "arsalan";
                    return "niko";
            }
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
                // Non-legacy (Santa/Elaphe/Arsalan) : EquippedSkins[4]
                // ne les couvre pas, le skin équipé vit en clé
                // "frost:skin:<id>:<skin>" (CharacterManager) — sans
                // cette lecture, le portrait HUD restait en tenue
                // classique malgré un skin équipé.
                if (data != null && data.OwnedSkins != null)
                {
                    string prefix = "frost:skin:" + index + ":";
                    for (int i = 0; i < data.OwnedSkins.Count; i++)
                    {
                        string key = data.OwnedSkins[i];
                        int skin;
                        if (key != null && key.StartsWith(prefix) &&
                            int.TryParse(key.Substring(prefix.Length), out skin))
                            return Mathf.Max(0, skin);
                    }
                }
            }
            catch { /* sauvegarde pas encore chargée : skin 0 */ }
            return 0;
        }

        private void SetVisible(bool visible)
        {
            if (_root != null) _root.gameObject.SetActive(visible);
            if (!visible) _showing = false;
        }

        // Entrée douce + fondu sur place, bornés à la bande libre :
        // échelle plafonnée à 1,02 (jamais d'overshoot sur la barre
        // bonus au-dessus ni la bannière en dessous), balancement
        // ±3, tremblement danger ±2, aucune sortie latérale hors
        // safe area. Bornes extrêmes : x 12..365, y 448..560 du haut.
        private void Animate()
        {
            if (!_showing) return;
            float t = Time.unscaledTime - _showStart;
            if (t >= _showDuration)
            {
                SetVisible(false);
                return;
            }

            float pop = Mathf.Min(1.02f,
                UiFactory.EaseOutBack(Mathf.Clamp01(t / 0.34f)));
            float bob = Mathf.Sin(t * 5.2f) * 3f * Mathf.Clamp01(t / 0.4f);
            float tremble = _currentKind == HeroReactionKind.Danger
                ? Mathf.Sin(t * 46f) * 2f * Mathf.Exp(-t * 1.6f) : 0f;

            float fade = Mathf.Clamp01(t / 0.16f);
            float remaining = _showDuration - t;
            if (remaining < FadeOutSeconds)
                fade = Mathf.Min(fade, remaining / FadeOutSeconds);

            _group.alpha = fade;
            _root.anchoredPosition = new Vector2(
                RootX + tremble, RootTopY + bob);
            float scale = Mathf.Max(0.01f, pop);
            _root.localScale = new Vector3(scale, scale, 1f);
            _root.localRotation = Quaternion.identity;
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
            // SuppressEntryChip : un SetActive(false) externe était
            // annulé par RefreshChrome à la frame suivante (3.1).
            OwnerDashboard.SuppressEntryChip = true;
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
