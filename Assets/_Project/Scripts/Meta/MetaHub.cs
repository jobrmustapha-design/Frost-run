// =============================================================================
// FROST RUN V3 — MetaHub.cs (équipe Méta / boucle quotidienne)
// Interface Méta autonome (canvas propre, sortingOrder 200, match-width
// 1080x1920 comme l'UI principale) : onboarding 90 s, hub quotidien
// (calendrier 7 jours, coffre, événement hebdo, missions reliées),
// collection de traîneaux, boutique SIMULÉE TEST et pubs récompensées
// SIMULÉES. Aucun fichier existant n'est modifié : branchement par
// RuntimeInitializeOnLoadMethod + événements publics de GameManager.
// Hors-ligne complet : aucun appel réseau, aucun store, aucune vraie pub.
// =============================================================================
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PereNoelDash
{
    public class MetaHub : MonoBehaviour
    {
        public static MetaHub Instance { get; private set; }

        private RectTransform _root;
        private RectTransform _entryButton;
        private RectTransform _entryBadge;
        private RectTransform _overlay;      // hub / onboarding / pub test
        private RectTransform _content;      // contenu d'onglet reconstruit
        private Text _toastLabel;
        private RectTransform _toast;
        private int _tab;                    // 0 quotidien, 1 collection, 2 boutique
        private int _onboardingStep;
        private bool _onboardingReplay;
        private bool _wired;
        private bool _autoShown;
        private Coroutine _rewardedRoutine;
        private Coroutine _toastRoutine;

        private static bool Fr { get { return Localization.IsFrench; } }
        private static string T(string fr, string en) { return Fr ? fr : en; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Instance != null) return;
            var go = new GameObject("MetaHub");
            DontDestroyOnLoad(go);
            go.AddComponent<MetaHub>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            // Analytics locale : journal JSON-lines, opt-out persisté.
            MetaAnalytics.Instance.Configure(new LocalFileAnalyticsSink(
                System.IO.Path.Combine(Application.persistentDataPath, "analytics_local.jsonl")));
            MetaAnalytics.Instance.OptOut = MetaStore.Data.AnalyticsOptOut;
            MetaAnalytics.Instance.Track(MetaEvents.SessionStart,
                "lang", Localization.Language, "offline", "1");
            BuildCanvas();
            Localization.Changed += OnLanguageChanged;
            StartCoroutine(WireAndAutoShow());
        }

        private void OnDestroy()
        {
            Localization.Changed -= OnLanguageChanged;
            if (Instance == this) Instance = null;
        }

        private void OnApplicationQuit()
        {
            FlushAllSaves();
            MetaAnalytics.Instance.Track(MetaEvents.SessionEnd);
        }

        // Sauvegarde fermeture/veille (4.0.1) : MetaHub est toujours
        // vivant (DontDestroyOnLoad), c'est le point de flush global.
        // Android envoie pause+focus avant la mise en arrière-plan,
        // le swipe depuis les récentes et la plupart des fermetures :
        // crédits coalescés en course, progression missions (sauts/
        // pouvoirs comptés en direct) et état Méta sont écrits ici,
        // pas seulement en fin de course.
        private void OnApplicationPause(bool paused)
        {
            if (paused) FlushAllSaves();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) FlushAllSaves();
        }

        private static void FlushAllSaves()
        {
            try
            {
                MissionManager missions = MissionManager.InstanceIfCreated;
                if (missions != null) missions.Flush();
                SaveManager.FlushPending();
                MetaStore.Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MetaHub] Flush sauvegarde : " + e.Message);
            }
        }

        private void OnLanguageChanged()
        {
            bool wasOpen = _overlay != null;
            int tab = _tab;
            CloseOverlay();
            BuildEntryButton();
            if (wasOpen) ShowHub(tab);
        }

        // ------------------------------------------------------------------
        // Branchement analytics + affichage automatique (une fois/session)
        // ------------------------------------------------------------------
        private IEnumerator WireAndAutoShow()
        {
            // Laisser le bootstrap construire GameManager/UI.
            float waited = 0f;
            while (GameManager.Instance == null && waited < 10f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            GameManager game = GameManager.Instance;
            if (game != null && !_wired)
            {
                _wired = true;
                game.OnRunStarted += hero => MetaAnalytics.Instance.Track(
                    MetaEvents.RunStart, "hero", hero.ToString(),
                    "circuit", game.CurrentTrack.ToString());
                game.OnGameOver += (score, record) => MetaAnalytics.Instance.Track(
                    MetaEvents.RunEnd, "score", score.ToString(),
                    "circuit", game.CurrentTrack.ToString(),
                    "hero", game.CurrentHero.ToString());
                game.OnAbilityActivated += ability => MetaAnalytics.Instance.Track(
                    MetaEvents.AbilityUsed, "ability", ability.ToString());
                game.OnStateChanged += (before, after) => RefreshEntryVisibility();
            }
            RefreshEntryVisibility();

            // Ne jamais polluer les captures des autres équipes :
            // aucun auto-affichage dans leurs modes capture.
            if (HasArg("-playtest") || HasArg("-responsive-capture")
                || HasArg("-circuit-capture") || HasArg("-circuit-presentation")
                || HasArg("-meta-capture")
                || HasArg("-reaction-capture") || HasArg("-presentation-capture")
                || HasArg("-qa31") || HasArg("-qa-capture")
                || HasArg("-perfprobe"))
                yield break;

            yield return new WaitForSecondsRealtime(1.4f);
            if (_autoShown || _overlay != null) yield break;
            if (game != null && game.State != GameState.Home) yield break;
            _autoShown = true;
            if (MetaLogic.ShouldShowOnboarding(MetaStore.Data))
                ShowOnboarding(replay: false);
            else if (MetaLogic.LoginStateFor(MetaStore.Data, DateTime.UtcNow).ClaimableToday)
                ShowHub(0);
        }

        private static bool HasArg(string arg)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == arg) return true;
            return false;
        }

        // ------------------------------------------------------------------
        // Canvas + bouton d'entrée (bord droit, menus uniquement)
        // ------------------------------------------------------------------
        private void BuildCanvas()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("MetaEventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }
            var canvasGo = new GameObject("MetaCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // au-dessus de l'UI joueur (100), sous OWNER (500)
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f; // match-width, comme UIManager
            _root = UiFactory.Stretch(canvasGo.transform, "MetaSafeArea");
            _root.gameObject.AddComponent<UiSafeArea>();
            BuildEntryButton();
            BuildToast();
        }

        private void BuildEntryButton()
        {
            if (_entryButton != null) Destroy(_entryButton.gameObject);
            _entryButton = UiFactory.Rect(_root, "MetaEntry", 1f, 0.5f, -84f, 110f, 140f, 168f); // bord droit, zone libre accueil (sous la bannière, au-dessus de la carte héros)
            Image bg = UiFactory.PanelAt(_entryButton, "Bg", 0.5f, 0.5f, 0f, 0f, 140f, 168f,
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.92f), 36);
            bg.raycastTarget = true;
            UiFactory.GiftIcon(_entryButton, "Gift", DesignSystem.CoralRed,
                DesignSystem.PremiumGold, 0.5f, 0.5f, 0f, 26f, 84f);
            Text label = UiFactory.LabelAt(_entryButton, "Label", T("JOUR", "DAILY"), 34,
                DesignSystem.SoftWhite, 0.5f, 0.5f, 0f, -52f, 132f, 48f);
            UiFactory.ApplyButtonFont(label);
            UiFactory.FitText(label, 20);
            _entryBadge = UiFactory.Rect(_entryButton, "Badge", 1f, 1f, -6f, -6f, 34f, 34f);
            Image dot = _entryBadge.gameObject.AddComponent<Image>();
            dot.sprite = UiFactory.CircleSprite();
            dot.color = DesignSystem.CoralRed;
            dot.raycastTarget = false;
            UiFactory.TapArea(_entryButton, () => ShowHub(0));
            RefreshEntryVisibility();
        }

        private void RefreshEntryVisibility()
        {
            if (_entryButton == null) return;
            GameManager game = GameManager.Instance;
            // Intégration 3.0.0 : bouton JOUR sur l'accueil uniquement.
            // Sur les autres écrans (circuits, boutique, missions...) il
            // recouvrait les cartes (ex. Forêt enchantée, écran circuits).
            bool homeState = game == null || game.State == GameState.Home;
            _entryButton.gameObject.SetActive(homeState && _overlay == null);
            if (_entryBadge != null)
            {
                MetaData data = MetaStore.Data;
                DateTime now = DateTime.UtcNow;
                bool claimable = MetaLogic.LoginStateFor(data, now).ClaimableToday
                    || MetaLogic.ChestAvailable(data, now)
                    || MetaLogic.WeeklyEventFor(data, now).BonusClaimable;
                _entryBadge.gameObject.SetActive(claimable);
            }
        }

        private void BuildToast()
        {
            // Bande toast accueil (y 156..240) : entre navigation (<= 154)
            // et bouton JOUER (>= 252 en long), à droite de la pastille
            // OWNER (x <= 132). 3.1 : hauteur 104 -> 84, elle mordait sur
            // le haut du bouton JOUER.
            _toast = UiFactory.Rect(_root, "MetaToast", 0.5f, 0f, 0f, 198f, 720f, 84f);
            UiFactory.PanelAt(_toast, "Bg", 0.5f, 0.5f, 0f, 0f, 720f, 84f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.94f), 42);
            _toastLabel = UiFactory.LabelAt(_toast, "Label", "", 40, DesignSystem.PremiumGold,
                0.5f, 0.5f, 0f, 0f, 660f, 76f);
            UiFactory.FitText(_toastLabel, 22);
            _toast.gameObject.SetActive(false);
        }

        private void ShowToast(string message)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            _toastLabel.text = message;
            UiFactory.FitText(_toastLabel, 22);
            // Écran non long (3.1) : le bouton JOUER resserré descend
            // à 161 en 1080x1920, la bande 156..240 le recouvrait.
            // Même repli que le toast UIManager : bande navigation
            // (50..114, sous la carte hub qui finit à >= 130 en court).
            float height = _root != null ? _root.rect.height : 2400f;
            if (height < 2350f)
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, 82f, 720f, 64f);
            else
                UiFactory.SetRect(_toast, 0.5f, 0f, 0f, 198f, 720f, 84f);
            _toast.gameObject.SetActive(true);
            _toast.SetAsLastSibling();
            yield return new WaitForSecondsRealtime(2.6f);
            _toast.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // Helpers d'affichage
        // ------------------------------------------------------------------
        private RectTransform NewOverlay()
        {
            CloseOverlay();
            _overlay = UiFactory.Stretch(_root, "MetaOverlay");
            UiFactory.Dim(_overlay, 0.62f);
            RefreshEntryVisibility();
            return _overlay;
        }

        public void CloseOverlay()
        {
            if (_rewardedRoutine != null) { StopCoroutine(_rewardedRoutine); _rewardedRoutine = null; }
            if (_overlay != null) Destroy(_overlay.gameObject);
            _overlay = null;
            _content = null;
            RefreshEntryVisibility();
        }

        private static Text Title(Transform parent, string text, float y, int size = 58)
        {
            Text label = UiFactory.LabelAt(parent, "Title", text, size, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -y, 880f, 92f);
            UiFactory.ApplyDisplay(label, new Color(0.55f, 0.8f, 1f), DesignSystem.MidnightNavy, 3.5f);
            UiFactory.FitText(label, 30);
            return label;
        }

        private static Text SectionTitle(Transform parent, string text, float y)
        {
            Text label = UiFactory.LabelAt(parent, "Section", text, 42, DesignSystem.PremiumGold,
                0.5f, 1f, 0f, -y, 880f, 64f, TextAnchor.MiddleLeft);
            label.rectTransform.anchoredPosition = new Vector2(-440f, -y);
            label.rectTransform.pivot = new Vector2(0f, 1f);
            UiFactory.FitText(label, 24);
            return label;
        }

        private static Text Body(Transform parent, string text, float y, float width, float height,
            int size = 36, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            Text label = UiFactory.LabelAt(parent, "Body", text, size,
                color ?? DesignSystem.SoftWhite, 0.5f, 1f, 0f, -y, width, height, align, false);
            UiFactory.FitTextMultiline(label, 22);
            return label;
        }

        private void CreditReward(MetaReward reward, string toastFr, string toastEn)
        {
            if (!reward.Granted) return;
            // Récompense à usage unique (onboarding/calendrier/coffre/
            // hebdo) : crédit + marque anti-double dans la même écriture
            // save.json. Si le registre dit "déjà crédité" (crash avant
            // l'écriture meta.json, meta.json réinitialisé…), on ne
            // re-crédite pas et le toast n'annonce aucun montant.
            // RewardId null = répétable (packs TEST) : crédit direct
            // immédiat, jamais différé.
            bool credited;
            if (!string.IsNullOrEmpty(reward.RewardId))
            {
                credited = EconomyManager.Instance.TryCreditRewardOnce(
                    reward.RewardId, reward.Stars, reward.Gifts);
            }
            else
            {
                if (reward.Stars > 0)
                    EconomyManager.Instance.AddStars(reward.Stars, immediate: true);
                if (reward.Gifts > 0)
                    EconomyManager.Instance.AddGifts(reward.Gifts, immediate: true);
                credited = true;
            }
            MetaStore.Save();
            string msg = T(toastFr, toastEn);
            if (credited && reward.Stars > 0) msg += "  +" + reward.Stars + " ★";
            if (credited && reward.Gifts > 0) msg += "  +" + reward.Gifts + T(" cadeaux", " gifts");
            if (reward.SledId != null)
            {
                SledDefinition sled = MetaConfig.Sled(reward.SledId);
                if (sled != null) msg += "  •  " + sled.Name(Fr);
            }
            ShowToast(msg);
            RefreshEntryVisibility();
        }


        /// <summary>Confirmation explicite avant tout achat MetaHub
        /// (fusion 3.1 : aucun achat en 1 tap, étoiles comme TEST $).</summary>
        private void ShowConfirm(string title, string body, string confirmLabel,
            Action onConfirm)
        {
            if (_overlay == null) return;
            RectTransform overlay = UiFactory.Stretch(_overlay, "MetaConfirm");
            Image dim = UiFactory.Dim(overlay, 0.78f);
            dim.raycastTarget = true;
            RectTransform card = UiFactory.Rect(overlay, "ConfirmCard",
                0.5f, 0.5f, 0f, 0f, 880f, 680f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.98f),
                DesignSystem.PremiumGold, 48, 5f);
            Text titleLabel = UiFactory.LabelAt(card, "Title", title,
                52, DesignSystem.SoftWhite, 0.5f, 1f, 0f, -72f, 800f, 76f);
            UiFactory.ApplyButtonFont(titleLabel);
            UiFactory.FitText(titleLabel, 32);
            Text bodyLabel = UiFactory.LabelAt(card, "Body", body,
                38, DesignSystem.MutedBlue, 0.5f, 1f, 0f, -190f, 780f, 220f,
                TextAnchor.UpperCenter, bold: false);
            UiFactory.FitTextMultiline(bodyLabel, 26);
            UiFactory.ButtonAt(card, "Confirm", confirmLabel,
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0f, 0f, 208f, 740f, 104f, 40,
                () =>
                {
                    Destroy(overlay.gameObject);
                    if (onConfirm != null) onConfirm();
                }, radius: 48);
            UiFactory.ButtonAt(card, "Cancel", T("Annuler", "Cancel"),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.85f),
                DesignSystem.SoftWhite,
                0.5f, 0f, 0f, 80f, 740f, 96f, 40,
                () => Destroy(overlay.gameObject), radius: 44);
            overlay.SetAsLastSibling();
        }

        /// <summary>Fusion 3.1 : Club/Pass se vendent dans LA boutique
        /// principale (onglet Club, confirmation + droits PremiumAccess),
        /// jamais ici. Ce hub ne fait que rediriger.</summary>
        private void OpenMainShopClub()
        {
            CloseOverlay();
            GameManager game = GameManager.Instance;
            if (game != null && game.UI != null) game.UI.ShowShopTab(6); // onglet Club (7 catégories V4)
        }

        // ------------------------------------------------------------------
        // ONBOARDING 90 s (skippable, récompense garantie, une seule fois)
        // ------------------------------------------------------------------
        public void ShowOnboarding(bool replay)
        {
            _onboardingReplay = replay;
            _onboardingStep = 0;
            MetaAnalytics.Instance.Track(MetaEvents.ScreenView, "screen", "onboarding");
            BuildOnboardingStep();
        }

        private void BuildOnboardingStep()
        {
            RectTransform overlay = NewOverlay();
            OnboardingStep step = MetaConfig.OnboardingSteps[_onboardingStep];
            MetaStore.Data.OnboardingStepReached =
                Math.Max(MetaStore.Data.OnboardingStepReached, _onboardingStep);
            MetaStore.Save();
            MetaAnalytics.Instance.Track(MetaEvents.OnboardingStep,
                "step", step.Id, "index", _onboardingStep.ToString());

            RectTransform card = UiFactory.Rect(overlay, "OnboardingCard",
                0.5f, 0.5f, 0f, 0f, 920f, 1280f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.97f),
                DesignSystem.ElectricCyan, 48, 5f);

            // Pastille glyph
            RectTransform disc = UiFactory.Rect(card, "GlyphDisc", 0.5f, 1f, 0f, -230f, 300f, 300f);
            Image discImage = disc.gameObject.AddComponent<Image>();
            discImage.sprite = UiFactory.CircleSprite();
            discImage.color = DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.22f);
            discImage.raycastTarget = false;
            Text glyph = UiFactory.LabelAt(card, "Glyph", step.Glyph, 300, DesignSystem.PremiumGold,
                0.5f, 1f, 0f, -70f, 640f, 320f);
            UiFactory.FitText(glyph, 80);
            UiFactory.AddShadow(glyph, 0f, -5f, 0.45f);

            Title(card, step.Title(Fr), 410f, 56);
            Body(card, step.Body(Fr), 520f, 780f, 300f, 40);

            // Points de progression
            int count = MetaConfig.OnboardingSteps.Length;
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * 56f;
                RectTransform dotRt = UiFactory.Rect(card, "Dot" + i, 0.5f, 0f, x, 250f, 30f, 30f);
                Image dot = dotRt.gameObject.AddComponent<Image>();
                dot.sprite = UiFactory.CircleSprite();
                dot.color = i == _onboardingStep
                    ? DesignSystem.PremiumGold
                    : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.6f);
                dot.raycastTarget = false;
            }

            bool last = _onboardingStep >= count - 1;
            UiFactory.ButtonAt(card, "Next",
                last ? T("RÉCUPÉRER ET JOUER", "CLAIM AND PLAY") : T("SUIVANT", "NEXT"),
                DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                0.5f, 0f, 120f, 130f, 560f, 124f, 44, () =>
                {
                    if (!last) { _onboardingStep++; BuildOnboardingStep(); }
                    else FinishOnboarding(skipped: false);
                });
            UiFactory.ButtonAt(card, "Skip", T("Passer", "Skip"),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), DesignSystem.SoftWhite,
                0.5f, 0f, -310f, 130f, 240f, 124f, 36, () => FinishOnboarding(skipped: true));
            Body(card, T("Moins de 90 secondes • récompense garantie même si tu passes",
                         "Under 90 seconds • reward guaranteed even if you skip"),
                900f, 800f, 60f, 30, DesignSystem.MutedBlue);
        }

        private void FinishOnboarding(bool skipped)
        {
            MetaReward reward = MetaLogic.CompleteOnboarding(MetaStore.Data, skipped);
            MetaAnalytics.Instance.Track(MetaEvents.OnboardingComplete,
                "skipped", skipped ? "1" : "0", "replay", _onboardingReplay ? "1" : "0");
            CloseOverlay();
            if (reward.Granted)
                CreditReward(reward, "Bienvenue !", "Welcome!");
            else
                MetaStore.Save();
        }

        // ------------------------------------------------------------------
        // HUB (Quotidien / Collection / Boutique TEST)
        // ------------------------------------------------------------------
        public void ShowHub(int tab)
        {
            _tab = Mathf.Clamp(tab, 0, 2);
            RectTransform overlay = NewOverlay();
            MetaAnalytics.Instance.Track(MetaEvents.ScreenView,
                "screen", _tab == 0 ? "daily" : _tab == 1 ? "collection" : "shop_test");

            RectTransform card = UiFactory.Rect(overlay, "HubCard", 0.5f, 0.5f, 0f, 0f, 960f, 1660f);
            UiFactory.OutlinePanel(card, "CardBg",
                DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.97f),
                DesignSystem.ElectricCyan, 48, 5f);

            Title(card, _tab == 0 ? T("QUOTIDIEN", "DAILY")
                : _tab == 1 ? T("COLLECTION", "COLLECTION")
                : T("BOUTIQUE", "SHOP"), 24f, 60);

            // Soldes
            Text stars = UiFactory.BalancePill(card, "Stars", "★", DesignSystem.PremiumGold,
                0f, 1f, 150f, -70f, 240f, 76f);
            stars.text = EconomyManager.Instance.Stars.ToString();
            Text gifts = UiFactory.GiftBalancePill(card, "Gifts", 1f, 1f, -150f, -70f, 240f, 76f);
            gifts.text = EconomyManager.Instance.Gifts.ToString();

            UiFactory.ButtonAt(card, "Close", "✕", DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0.5f, 1f, 434f, -176f, 80f, 96f, 40, CloseOverlay);

            string[] tabs = { T("Quotidien", "Daily"), T("Collection", "Collection"), T("Boutique TEST", "Shop TEST") };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                float x = (i - 1) * 264f - 40f;
                UiFactory.ButtonAt(card, "Tab" + i, tabs[i],
                    i == _tab ? DesignSystem.PremiumGold
                              : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f),
                    i == _tab ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite,
                    0.5f, 1f, x, -176f, 248f, 96f, 34, () => ShowHub(index));
            }

            _content = UiFactory.Rect(card, "Content", 0.5f, 1f, 0f, -720f, 920f, 1400f);
            // Contenu ancré en haut de la carte : on travaille en offsets
            // négatifs depuis le haut via un conteneur plein cadre.
            _content.anchorMin = new Vector2(0f, 0f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.offsetMin = new Vector2(20f, 20f);
            _content.offsetMax = new Vector2(-20f, -240f);

            if (_tab == 0) BuildDailyTab(_content);
            else if (_tab == 1) BuildCollectionTab(_content);
            else BuildShopTab(_content);
        }

        private void RebuildHub() { ShowHub(_tab); }

        // ---------------- Onglet Quotidien ----------------
        private void BuildDailyTab(RectTransform root)
        {
            MetaData data = MetaStore.Data;
            DateTime now = DateTime.UtcNow;
            LoginState login = MetaLogic.LoginStateFor(data, now);

            SectionTitle(root, T("Calendrier de connexion", "Login calendar"), 0f);
            // 7 cellules
            float cellW = 124f, gap = 8f;
            float totalW = cellW * 7 + gap * 6;
            for (int day = 1; day <= 7; day++)
            {
                float x = -totalW / 2f + cellW / 2f + (day - 1) * (cellW + gap);
                bool claimed = !login.ClaimableToday
                    ? day <= login.LastClaimedDay
                    : day < login.NextDay;
                bool today = login.ClaimableToday && day == login.NextDay;
                Color fill = today ? DesignSystem.PremiumGold
                    : claimed ? DesignSystem.WithAlpha(DesignSystem.SuccessGreen, 0.55f)
                    : DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.75f);
                RectTransform cell = UiFactory.Rect(root, "Day" + day, 0.5f, 1f, x, -170f, cellW, 196f);
                UiFactory.PanelAt(cell, "Bg", 0.5f, 0.5f, 0f, 0f, cellW, 196f, fill, 28);
                Color textColor = today ? DesignSystem.MidnightNavy : DesignSystem.SoftWhite;
                Text dayLabel = UiFactory.LabelAt(cell, "DayLabel",
                    T("Jour ", "Day ") + day, 30, textColor, 0.5f, 1f, 0f, -12f, cellW - 10f, 44f);
                UiFactory.FitText(dayLabel, 18);
                Text amount = UiFactory.LabelAt(cell, "Amount",
                    MetaConfig.LoginRewardStars[day - 1] + " ★", 38, textColor,
                    0.5f, 1f, 0f, -62f, cellW - 8f, 56f);
                UiFactory.FitText(amount, 20);
                string sub = day == 7 ? T("Traîneau !", "Sled!")
                    : MetaConfig.LoginRewardGifts[day - 1] > 0
                        ? "+" + MetaConfig.LoginRewardGifts[day - 1] + T(" cad.", " gifts")
                        : claimed ? "✓" : "";
                Text subLabel = UiFactory.LabelAt(cell, "Sub", sub, 28, textColor,
                    0.5f, 1f, 0f, -126f, cellW - 8f, 48f);
                UiFactory.FitText(subLabel, 16);
            }

            UiFactory.ButtonAt(root, "ClaimLogin",
                login.ClaimableToday
                    ? T("RÉCLAMER LE JOUR ", "CLAIM DAY ") + login.NextDay
                    : T("REVIENS DEMAIN", "COME BACK TOMORROW"),
                login.ClaimableToday ? DesignSystem.SuccessGreen
                                     : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.4f),
                DesignSystem.SoftWhite, 0.5f, 1f, 0f, -336f, 640f, 104f, 42, () =>
                {
                    MetaReward reward = MetaLogic.ClaimLoginReward(MetaStore.Data, DateTime.UtcNow);
                    if (reward.Granted)
                    {
                        MetaAnalytics.Instance.Track(MetaEvents.DailyClaim,
                            "kind", "login", "day", login.NextDay.ToString());
                        CreditReward(reward, "Jour " + login.NextDay + " !", "Day " + login.NextDay + "!");
                        RebuildHub();
                    }
                });

            // Coffre + événement hebdo côte à côte
            BuildChestCard(root, -238f, 440f);
            BuildWeeklyCard(root, 238f, 440f);

            // Missions du jour reliées (existantes)
            SectionTitle(root, T("Missions du jour", "Today's missions"), 880f);
            int row = 0;
            foreach (Mission mission in MissionManager.Instance.Missions)
            {
                if (!mission.IsDaily || row >= 3) continue;
                float y = 952f + row * 72f;
                string mark = mission.Claimed ? "✓ " : mission.IsComplete ? "★ " : "• ";
                Text line = UiFactory.LabelAt(root, "Mission" + row,
                    mark + mission.Title(Fr ? "fr" : "en")
                    + "   " + mission.Progress + "/" + mission.Target,
                    36, mission.IsComplete && !mission.Claimed
                        ? DesignSystem.PremiumGold : DesignSystem.SoftWhite,
                    0.5f, 1f, -440f, -y, 700f, 64f, TextAnchor.MiddleLeft, false);
                line.rectTransform.pivot = new Vector2(0f, 1f);
                UiFactory.FitText(line, 22);
                row++;
            }
            UiFactory.ButtonAt(root, "GoMissions", T("MISSIONS", "MISSIONS"),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 1f, 300f, -912f, 280f, 84f, 36, () =>
                {
                    CloseOverlay();
                    if (GameManager.Instance != null)
                        GameManager.Instance.SetState(GameState.Missions);
                });

            // Pub récompensée volontaire : MÊME service que la boutique
            // (RewardedAdService +25, même compteur/limite OWNER,
            // confirmation explicite, AdMob réel ou repli TEST). L'ancien
            // placement MetaHub +75 avec cap séparé contournait la limite
            // OWNER : supprimé (revue économie P0-3).
            bool rewardedOk = RewardedAdService.CanWatch;
            UiFactory.ButtonAt(root, "RewardedTest",
                rewardedOk ? T("PUB ▶ +25 ★ (volontaire, " +
                               RewardedAdService.RemainingToday + " restantes)",
                               "AD ▶ +25 ★ (voluntary, " +
                               RewardedAdService.RemainingToday + " left)")
                           : T("PUB — plafond du jour atteint", "AD — daily cap reached"),
                rewardedOk ? DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.85f)
                           : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.4f),
                DesignSystem.MidnightNavy, 0.5f, 1f, -140f, -1236f, 600f, 96f, 34,
                () =>
                {
                    if (!rewardedOk) return;
                    CloseOverlay();
                    if (GameManager.Instance != null &&
                        GameManager.Instance.UI != null)
                        GameManager.Instance.UI.RequestRewardedAd(null);
                });
            UiFactory.ButtonAt(root, "ReplayTutorial", T("Tutoriel", "Tutorial"),
                DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.35f), DesignSystem.SoftWhite,
                0.5f, 1f, 320f, -1236f, 240f, 96f, 34, () => ShowOnboarding(replay: true));

            Body(root, T("Un jour manqué repart au jour 1 — rien de gagné n'est jamais retiré.",
                         "Missing a day restarts at day 1 — earned rewards are never taken away."),
                1312f, 880f, 64f, 30, DesignSystem.MutedBlue);
        }

        private void BuildChestCard(RectTransform root, float x, float y)
        {
            MetaData data = MetaStore.Data;
            bool available = MetaLogic.ChestAvailable(data, DateTime.UtcNow);
            RectTransform card = UiFactory.Rect(root, "ChestCard", 0.5f, 1f, x, -y - 150f, 452f, 300f);
            UiFactory.PanelAt(card, "Bg", 0.5f, 0.5f, 0f, 0f, 452f, 300f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.8f), 36);
            UiFactory.GiftIcon(card, "Gift", DesignSystem.PremiumGold, DesignSystem.CoralRed,
                0.5f, 1f, 0f, -78f, 110f);
            Text title = UiFactory.LabelAt(card, "Title", T("Coffre quotidien", "Daily chest"),
                38, DesignSystem.SoftWhite, 0.5f, 1f, 0f, -140f, 420f, 50f);
            UiFactory.FitText(title, 22);
            UiFactory.ButtonAt(card, "OpenChest",
                available ? T("OUVRIR", "OPEN") : T("OUVERT ✓", "OPENED ✓"),
                available ? DesignSystem.PremiumGold
                          : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.4f),
                DesignSystem.MidnightNavy, 0.5f, 0f, 0f, 62f, 320f, 92f, 38, () =>
                {
                    MetaReward reward = MetaLogic.ClaimDailyChest(MetaStore.Data, DateTime.UtcNow);
                    if (reward.Granted)
                    {
                        MetaAnalytics.Instance.Track(MetaEvents.ChestClaim);
                        CreditReward(reward, "Coffre du jour !", "Daily chest!");
                        RebuildHub();
                    }
                });
        }

        private void BuildWeeklyCard(RectTransform root, float x, float y)
        {
            MetaData data = MetaStore.Data;
            WeeklyEvent ev = MetaLogic.WeeklyEventFor(data, DateTime.UtcNow);
            TrackDefinition track = GameCatalog.Track((TrackId)ev.CircuitIndex);
            RectTransform card = UiFactory.Rect(root, "WeeklyCard", 0.5f, 1f, x, -y - 150f, 452f, 300f);
            UiFactory.PanelAt(card, "Bg", 0.5f, 0.5f, 0f, 0f, 452f, 300f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.8f), 36);
            Text theme = UiFactory.LabelAt(card, "Theme", "❄ " + ev.Theme.Name(Fr),
                36, DesignSystem.ElectricCyan, 0.5f, 1f, 0f, -16f, 424f, 54f);
            UiFactory.FitText(theme, 20);
            Text circuit = UiFactory.LabelAt(card, "Circuit",
                Fr ? track.DisplayNameFr : track.DisplayNameEn,
                40, DesignSystem.SoftWhite, 0.5f, 1f, 0f, -74f, 424f, 60f);
            UiFactory.FitText(circuit, 22);
            Text bonus = UiFactory.LabelAt(card, "Bonus", ev.Theme.Bonus(Fr),
                26, DesignSystem.MutedBlue, 0.5f, 1f, 0f, -134f, 404f, 62f, TextAnchor.MiddleCenter, false);
            UiFactory.FitTextMultiline(bonus, 18);
            UiFactory.ButtonAt(card, "WeeklyBonus",
                ev.BonusClaimable
                    ? T("BONUS +" + MetaConfig.WeeklyBonusStars + " ★",
                        "BONUS +" + MetaConfig.WeeklyBonusStars + " ★")
                    : T("BONUS RÉCLAMÉ ✓", "BONUS CLAIMED ✓"),
                ev.BonusClaimable ? DesignSystem.SuccessGreen
                                  : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.4f),
                DesignSystem.SoftWhite, 0.5f, 0f, -104f, 58f, 248f, 84f, 32, () =>
                {
                    MetaReward reward = MetaLogic.ClaimWeeklyBonus(MetaStore.Data, DateTime.UtcNow);
                    if (reward.Granted)
                    {
                        MetaAnalytics.Instance.Track(MetaEvents.WeeklyClaim,
                            "theme", ev.Theme.Id, "circuit", track.Id.ToString());
                        CreditReward(reward, "Bonus de la semaine !", "Weekly bonus!");
                        RebuildHub();
                    }
                });
            UiFactory.ButtonAt(card, "WeeklyPlay", T("JOUER", "PLAY"),
                DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                0.5f, 0f, 128f, 58f, 176f, 84f, 34, () =>
                {
                    if (CircuitCatalog.TrySelect((TrackId)ev.CircuitIndex))
                    {
                        CloseOverlay();
                        ShowToast(T("Circuit de la semaine sélectionné !",
                                    "Weekly circuit selected!"));
                    }
                    else
                    {
                        ShowToast(T("Circuit pas encore débloqué — joue pour l'ouvrir !",
                                    "Circuit not unlocked yet — play to open it!"));
                    }
                });
        }

        // ---------------- Onglet Collection ----------------
        private void BuildCollectionTab(RectTransform root)
        {
            MetaData data = MetaStore.Data;
            SectionTitle(root, T("Traîneaux cosmétiques", "Cosmetic sleds"), 0f);
            Text count = UiFactory.LabelAt(root, "Count",
                MetaLogic.OwnedSledCount(data) + " / " + MetaConfig.Sleds.Length,
                40, DesignSystem.PremiumGold, 0.5f, 1f, 330f, -4f, 200f, 60f);
            UiFactory.FitText(count, 24);

            for (int i = 0; i < MetaConfig.Sleds.Length; i++)
            {
                SledDefinition sled = MetaConfig.Sleds[i];
                int col = i % 2, rowIndex = i / 2;
                float x = col == 0 ? -238f : 238f;
                float y = 84f + rowIndex * 372f;
                BuildSledCard(root, sled, x, y);
            }

            Body(root, T("Tout se débloque en jouant (étoiles de course et missions). "
                         + "Le prix € n'est qu'un raccourci TEST, jamais une exclusivité, "
                         + "et aucun traîneau ne donne de pouvoir.",
                         "Everything unlocks by playing (run and mission stars). "
                         + "The € price is only a TEST shortcut, never exclusive, "
                         + "and no sled grants power."),
                1212f, 880f, 130f, 30, DesignSystem.MutedBlue);
        }

        private void BuildSledCard(RectTransform root, SledDefinition sled, float x, float y)
        {
            MetaData data = MetaStore.Data;
            bool owned = MetaLogic.OwnsSled(data, sled.Id);
            bool equipped = data.EquippedSledId == sled.Id;
            RectTransform card = UiFactory.Rect(root, "Sled_" + sled.Id,
                0.5f, 1f, x, -y - 176f, 452f, 352f);
            UiFactory.OutlinePanel(card, "Bg",
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f),
                equipped ? DesignSystem.PremiumGold : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.5f),
                36, equipped ? 6f : 3f);
            DrawSledPreview(card, sled);
            Text name = UiFactory.LabelAt(card, "Name", sled.Name(Fr), 38,
                DesignSystem.SoftWhite, 0.5f, 1f, 0f, -168f, 424f, 56f);
            UiFactory.FitText(name, 20);
            Text rarity = UiFactory.LabelAt(card, "Rarity",
                sled.Rarity(Fr) + " • " + sled.UnlockHint(Fr), 27, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -220f, 424f, 40f, TextAnchor.MiddleCenter, false);
            UiFactory.FitText(rarity, 16);

            if (equipped)
            {
                UiFactory.Badge(card, "Equipped", T("ÉQUIPÉ ✓", "EQUIPPED ✓"),
                    DesignSystem.SuccessGreen, DesignSystem.SoftWhite,
                    0.5f, 0f, 0f, 52f, 300f, 80f, 34);
            }
            else if (owned)
            {
                UiFactory.ButtonAt(card, "Equip", T("ÉQUIPER", "EQUIP"),
                    DesignSystem.ElectricCyan, DesignSystem.MidnightNavy,
                    0.5f, 0f, 0f, 52f, 300f, 80f, 34, () =>
                    {
                        if (MetaLogic.EquipSled(MetaStore.Data, sled.Id))
                        {
                            MetaStore.Save();
                            MetaAnalytics.Instance.Track(MetaEvents.SledEquipped, "sled", sled.Id);
                            ShowToast(sled.Name(Fr) + T(" équipé !", " equipped!"));
                            RebuildHub();
                        }
                    });
            }
            else
            {
                UiFactory.ButtonAt(card, "BuyStars", sled.StarPrice + " ★",
                    DesignSystem.PremiumGold, DesignSystem.MidnightNavy,
                    0.5f, 0f, -112f, 52f, 208f, 80f, 36, () =>
                    {
                        if (EconomyManager.Instance.Stars < sled.StarPrice)
                        {
                            ShowToast(T("Pas assez d'étoiles — joue pour en gagner !",
                                        "Not enough stars — play to earn more!"));
                            return;
                        }
                        ShowConfirm(T("Confirmer l'achat ?", "Confirm purchase?"),
                            sled.Name(Fr) + "\n★ " + sled.StarPrice
                            + T("  ·  solde après : ★ ", "  ·  balance after: ★ ")
                            + (EconomyManager.Instance.Stars - sled.StarPrice),
                            T("Confirmer · ★ ", "Confirm · ★ ") + sled.StarPrice,
                            () =>
                            {
                                bool ok = MetaLogic.TryBuySledWithStars(MetaStore.Data, sled.Id,
                                    cost => EconomyManager.Instance.SpendStars(cost));
                                if (ok)
                                {
                                    MetaStore.Save();
                                    ShowToast(sled.Name(Fr) + T(" débloqué !", " unlocked!"));
                                    RebuildHub();
                                }
                                else ShowToast(T("Pas assez d'étoiles — joue pour en gagner !",
                                                 "Not enough stars — play to earn more!"));
                            });
                    });
                if (sled.PriceUsdCents > 0)
                {
                    string price = (sled.PriceUsdCents / 100.0).ToString("0.00");
                    UiFactory.ButtonAt(card, "BuyTest",
                        "TEST " + (Fr ? price.Replace('.', ',') + " €" : "€" + price),
                        DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f),
                        DesignSystem.SoftWhite, 0.5f, 0f, 124f, 52f, 216f, 80f, 32, () =>
                        {
                            string label = Fr ? price.Replace('.', ',') + " €" : "€" + price;
                            ShowConfirm(T("Confirmer l'achat TEST ?", "Confirm TEST purchase?"),
                                sled.Name(Fr) + "\n" + label
                                + T(" — simulation TEST, aucun paiement réel.",
                                    " — TEST simulation, no real payment."),
                                T("Confirmer TEST · ", "Confirm TEST · ") + label,
                                () =>
                                {
                                    if (!DevTools.Enabled)
                                    {
                                        ShowToast(T("Simulation TEST réservée aux builds de développement.",
                                                    "TEST simulation is limited to development builds."));
                                        return;
                                    }
                                    MetaReward reward = MetaLogic.SimulateSledPurchase(
                                        MetaStore.Data, sled.Id, DateTime.UtcNow,
                                        testGrantsAllowed: DevTools.Enabled);
                                    if (reward.Granted)
                                    {
                                        MetaAnalytics.Instance.Track(MetaEvents.PurchaseSimulated,
                                            "product", sled.Id, "price_cents",
                                            sled.PriceUsdCents.ToString(), "test", "1");
                                        CreditReward(reward, "Achat TEST simulé — aucun paiement.",
                                                     "TEST purchase simulated — no payment.");
                                        RebuildHub();
                                    }
                                });
                        });
                }
            }
        }

        /// <summary>Aperçu traîneau dessiné en panneaux UI (patins, caisse, cadeau).</summary>
        private static void DrawSledPreview(RectTransform card, SledDefinition sled)
        {
            Color body = DesignSystem.Hex(sled.BodyColorHex);
            Color trim = DesignSystem.Hex(sled.TrimColorHex);
            Color runner = DesignSystem.Hex(sled.RunnerColorHex);
            // Patins
            UiFactory.PanelAt(card, "Runner", 0.5f, 1f, 0f, -138f, 330f, 22f, runner, 11);
            UiFactory.PanelAt(card, "RunnerTip", 0.5f, 1f, 178f, -128f, 70f, 22f, runner, 11);
            // Montants
            UiFactory.PanelAt(card, "PostL", 0.5f, 1f, -110f, -112f, 24f, 52f, runner, 10);
            UiFactory.PanelAt(card, "PostR", 0.5f, 1f, 110f, -112f, 24f, 52f, runner, 10);
            // Caisse + liseré
            UiFactory.PanelAt(card, "Body", 0.5f, 1f, 0f, -78f, 320f, 74f, body, 30);
            UiFactory.PanelAt(card, "Trim", 0.5f, 1f, 0f, -48f, 320f, 20f, trim, 10);
            // Cadeau à bord
            UiFactory.GiftIcon(card, "Cargo", DesignSystem.CoralRed, DesignSystem.PremiumGold,
                0.5f, 1f, -70f, -52f, 76f);
            UiFactory.GiftIcon(card, "Cargo2", trim, body, 0.5f, 1f, 60f, -46f, 62f);
        }

        // ---------------- Onglet Boutique TEST ----------------
        private void BuildShopTab(RectTransform root)
        {
            MetaData data = MetaStore.Data;
            DateTime now = DateTime.UtcNow;

            RectTransform banner = UiFactory.Rect(root, "TestBanner", 0.5f, 1f, 0f, -52f, 920f, 104f);
            UiFactory.PanelAt(banner, "Bg", 0.5f, 0.5f, 0f, 0f, 920f, 104f,
                DesignSystem.WithAlpha(DesignSystem.CoralRed, 0.88f), 36);
            Text bannerText = UiFactory.LabelAt(banner, "Label",
                T("SIMULATION TEST — aucun paiement réel, aucun store branché",
                  "TEST SIMULATION — no real payment, no store connected"),
                34, DesignSystem.SoftWhite, 0.5f, 0.5f, 0f, 0f, 880f, 96f);
            UiFactory.FitTextMultiline(bannerText, 20);

            float y = 132f;
            for (int i = 0; i < MetaConfig.Products.Length; i++)
            {
                MetaProduct product = MetaConfig.Products[i];
                BuildProductRow(root, product, y, now);
                y += 188f;
            }

            // État des droits simulés + opt-out analytics
            string status = T("Droits TEST : ", "TEST entitlements: ")
                + (MetaLogic.AdsRemoved(data, now) ? T("sans pub ✓  ", "ad-free ✓  ") : "")
                + (MetaLogic.SeasonPassActive(data, now) ? T("pass actif ✓  ", "pass active ✓  ") : "")
                + (MetaLogic.ClubActive(data, now) ? T("Club actif ✓", "Club active ✓") : "");
            if (status.EndsWith(": ")) status += T("aucun", "none");
            Body(root, status, y + 8f, 880f, 56f, 32, DesignSystem.ElectricCyan);

            Text optLabel = UiFactory.LabelAt(root, "OptOutLabel",
                T("Analytics locale (aucune donnée personnelle, aucun envoi)",
                  "Local analytics (no personal data, nothing sent)"),
                32, DesignSystem.SoftWhite, 0.5f, 1f, -440f, -(y + 76f), 640f, 88f,
                TextAnchor.MiddleLeft, false);
            optLabel.rectTransform.pivot = new Vector2(0f, 1f);
            UiFactory.FitTextMultiline(optLabel, 20);
            UiFactory.ToggleAt(root, "AnalyticsToggle", 0.5f, 1f, 340f, -(y + 120f),
                !data.AnalyticsOptOut, on =>
                {
                    MetaStore.Data.AnalyticsOptOut = !on;
                    MetaAnalytics.Instance.OptOut = !on;
                    MetaStore.Save();
                    ShowToast(on ? T("Analytics locale activée", "Local analytics on")
                                 : T("Analytics locale désactivée", "Local analytics off"));
                });

            Body(root, T("Équité : tout le gameplay se débloque en jouant. L'argent ne vend "
                         + "que du confort et du cosmétique — jamais de pouvoir.",
                         "Fairness: all gameplay unlocks by playing. Money only buys "
                         + "comfort and cosmetics — never power."),
                y + 196f, 880f, 110f, 30, DesignSystem.MutedBlue);
        }

        private void BuildProductRow(RectTransform root, MetaProduct product, float y, DateTime now)
        {
            MetaData data = MetaStore.Data;
            bool owned = (product.Kind == MetaProductKind.RemoveAds && data.AdsRemovedSimulated)
                || (product.OneTimeOnly && data.StarterPackOwnedSimulated);
            bool active = (product.Kind == MetaProductKind.SeasonPass && MetaLogic.SeasonPassActive(data, now))
                || ((product.Kind == MetaProductKind.ClubMonthly
                     || product.Kind == MetaProductKind.Lifetime) && MetaLogic.ClubActive(data, now));

            RectTransform row = UiFactory.Rect(root, "Product_" + product.Id,
                0.5f, 1f, 0f, -y - 86f, 920f, 172f);
            UiFactory.PanelAt(row, "Bg", 0.5f, 0.5f, 0f, 0f, 920f, 172f,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.8f), 36);
            Text name = UiFactory.LabelAt(row, "Name", product.Name(Fr), 40,
                DesignSystem.SoftWhite, 0.5f, 1f, -432f, -18f, 560f, 60f, TextAnchor.MiddleLeft);
            name.rectTransform.pivot = new Vector2(0f, 1f);
            UiFactory.FitText(name, 22);
            Text desc = UiFactory.LabelAt(row, "Desc", product.Desc(Fr), 29,
                DesignSystem.MutedBlue, 0.5f, 1f, -432f, -84f, 560f, 88f,
                TextAnchor.MiddleLeft, false);
            desc.rectTransform.pivot = new Vector2(0f, 1f);
            UiFactory.FitTextMultiline(desc, 18);

            bool subscription = product.Kind == MetaProductKind.SeasonPass
                || product.Kind == MetaProductKind.ClubMonthly
                || product.Kind == MetaProductKind.Lifetime;
            string buttonLabel = owned ? T("POSSÉDÉ ✓", "OWNED ✓")
                : active ? T("ACTIF ✓", "ACTIVE ✓") + "\n" + product.PriceLabel(Fr)
                : subscription ? T("Boutique\nClub →", "Shop\nClub →")
                : "TEST\n" + product.PriceLabel(Fr)
                    + (product.DurationDays == 30 && product.Kind == MetaProductKind.ClubMonthly
                        ? T("/mois", "/mo")
                        : product.DurationDays == 365 ? T("/an", "/yr") : "");
            UiFactory.ButtonAt(row, "Buy", buttonLabel,
                owned ? DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.4f)
                      : DesignSystem.PremiumGold,
                owned ? DesignSystem.SoftWhite : DesignSystem.MidnightNavy,
                0.5f, 0.5f, 312f, 0f, 248f, 132f, 34, () =>
                {
                    if (owned) return;
                    // Fusion 3.1 : une seule boutique/état pour Club/Pass.
                    if (subscription) { OpenMainShopClub(); return; }
                    ShowConfirm(T("Confirmer l'achat TEST ?", "Confirm TEST purchase?"),
                        product.Name(Fr) + "\n" + product.PriceLabel(Fr)
                        + T(" — simulation TEST, aucun paiement réel.",
                            " — TEST simulation, no real payment."),
                        T("Confirmer TEST · ", "Confirm TEST · ") + product.PriceLabel(Fr),
                        () =>
                        {
                            if (!DevTools.Enabled)
                            {
                                ShowToast(T("Simulation TEST réservée aux builds de développement.",
                                            "TEST simulation is limited to development builds."));
                                return;
                            }
                            MetaReward reward = MetaLogic.SimulatePurchase(
                                MetaStore.Data, product.Id, DateTime.UtcNow,
                                testGrantsAllowed: DevTools.Enabled);
                            if (reward.Granted)
                            {
                                MetaAnalytics.Instance.Track(MetaEvents.PurchaseSimulated,
                                    "product", product.Id, "price_cents",
                                    product.PriceUsdCents.ToString(), "test", "1");
                                CreditReward(reward, "Achat TEST simulé — aucun paiement.",
                                             "TEST purchase simulated — no payment.");
                                RebuildHub();
                            }
                        });
                });
        }

        // ------------------------------------------------------------------
        // Pub récompensée SIMULÉE (volontaire, compte à rebours local TEST)
        // ------------------------------------------------------------------
        /// <summary>Compat capture/QA : délègue au service unique
        /// RewardedAdService via l'UI principale (confirmation, limite
        /// OWNER, +25). Aucun second système de pub.</summary>
        public void ShowRewardedSimulation(string placementId, float durationSeconds = 3f)
        {
            CloseOverlay();
            if (GameManager.Instance != null && GameManager.Instance.UI != null)
                GameManager.Instance.UI.RequestRewardedAd(null);
        }
    }
}
