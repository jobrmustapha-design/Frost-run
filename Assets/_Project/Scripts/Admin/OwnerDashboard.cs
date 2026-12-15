using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PereNoelDash
{
    // =====================================================================
    // DASHBOARD OWNER — interface d'administration locale, séparée de
    // l'interface joueur, auto-bootstrapée (aucun branchement dans
    // UIManager : overlay indépendant, canvas sortingOrder 500).
    //
    // ACCÈS (DEV/STAGING UNIQUEMENT) : appui long (1,2 s) sur la pastille
    // discrète « OWNER » en bas à gauche de l'accueil et des réglages
    // (seuls écrans où elle ne recouvre rien, 3.1) ou touche F9 dans
    // l'éditeur. Premier accès : le propriétaire définit son code PIN
    // (hash salé, voir OwnerSecurity). Fermer le dashboard reverrouille.
    //
    // PRODUCTION : AUCUN accès joueur. EnvironmentConfig.OwnerToolsAllowed
    // est faux (défaut fermé : build release sans symbole = PRODUCTION),
    // Bootstrap ne crée ni overlay ni pastille, F9/OpenPin sont inertes.
    // Le PIN n'est donc pas la barrière de production : avant ce gate,
    // n'importe quel joueur pouvait définir le PIN au premier accès et
    // s'octroyer Premium TEST / tout débloquer.
    //
    // TRANSPARENCE : utilisateurs et abonnements affichés sont SIMULÉS
    // (TEST) tant qu'aucun backend/store n'est branché — étiquetés comme
    // tels partout. Les actions sur le compte LOCAL (étoiles, déblocages,
    // Premium TEST) sont réelles sur cet appareil uniquement.
    // Voir docs/OWNER_ADMIN.md.
    // =====================================================================

    /// <summary>Détecte un appui long sur la pastille d'entrée OWNER.</summary>
    public class OwnerLongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float HoldSeconds = 1.2f;
        public Action OnLongPress;
        private float _downAt = -1f;
        private bool _fired;

        public void OnPointerDown(PointerEventData eventData) { _downAt = Time.unscaledTime; _fired = false; }
        public void OnPointerUp(PointerEventData eventData) { _downAt = -1f; }
        public void OnPointerExit(PointerEventData eventData) { _downAt = -1f; }

        private void Update()
        {
            if (_downAt >= 0f && !_fired && Time.unscaledTime - _downAt >= HoldSeconds)
            {
                _fired = true;
                _downAt = -1f;
                if (OnLongPress != null) OnLongPress();
            }
        }
    }

    public class OwnerDashboard : MonoBehaviour
    {
        private static OwnerDashboard _instance;

        /// <summary>Masque la pastille d'entrée (captures présentation :
        /// RefreshChrome la réaffichait aussitôt après un SetActive(false)
        /// externe, la pastille fuyait dans les captures marketing).</summary>
        public static bool SuppressEntryChip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // PRODUCTION : jamais d'overlay OWNER (voir en-tête).
            // Avec le symbole FROST_PRODUCTION, ce retour est éliminé
            // à la compilation ; sans symbole, un build release est
            // PRODUCTION par défaut (EnvironmentConfig.Resolve).
            if (!EnvironmentConfig.OwnerToolsAllowed) return;
            if (_instance != null) return;
            GameObject go = new GameObject("OwnerAdminOverlay");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<OwnerDashboard>();
        }

        // ---------- état UI ----------
        private RectTransform _root;
        private CanvasScaler _scaler;
        private RectTransform _entryChip;
        private RectTransform _testBadge;
        private Text _testBadgeLabel;
        // Cache RefreshChrome (3.1) : appelé chaque frame, il ne doit
        // toucher la hiérarchie que si l'état affiché change (les
        // SetActive répétés relançaient layout/canvas à chaque frame).
        private int _chromeKey = int.MinValue;
        private GameObject _pinScreen;
        private GameObject _dashboardScreen;
        private Text _pinTitle;
        private Text _pinDots;
        private Text _pinMessage;
        private string _pinBuffer = "";
        private string _pinFirstEntry;      // création : première saisie en attente de confirmation
        private bool _pinChangeMode;        // changement de code (ancien vérifié d'abord)
        private bool _pinOldVerified;
        private bool _unlocked;
        private int _tab;                   // 0 users, 1 héros, 2 circuits, 3 éco, 4 abos, 5 radio, 6 réglages
        private RectTransform _content;
        private Text _statusLine;
        private string _userSearch = "";
        private string _selectedUserId;
        private float _cursor;              // curseur vertical de construction du contenu

        private static readonly string[] TabNames =
            { "Utilisateurs", "Personnages", "Circuits", "Économie", "Abonnements", "Radio", "Réglages" };

        private void Awake()
        {
            // Défense en profondeur : même si le composant était ajouté
            // par une scène ou un autre script en PRODUCTION, il se
            // détruit sans créer ni pastille ni écran PIN.
            if (!EnvironmentConfig.OwnerToolsAllowed)
            {
                Destroy(gameObject);
                return;
            }
            // S'assurer que les services existent (PremiumAccess lié) dès le boot,
            // pour que le badge TEST et les droits soient corrects en jeu.
            LocalSimulatedSubscriptionService subs = AdminStore.Subscriptions;
            subs.Refresh();
            BuildCanvas();
            BuildEntryChip();
            BuildTestBadge();
            RefreshChrome();
        }

        private void Update()
        {
            if (EnvironmentConfig.OwnerToolsAllowed
                && Input.GetKeyDown(KeyCode.F9)) OpenPin();
            RefreshChrome();
        }

        // ================= chrome (pastille + badge TEST) =================

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("OwnerCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // au-dessus de l'UI joueur (100)
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            _scaler = scaler;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Aligné sur le canvas joueur V4 : match width si écran plus
            // haut que 16:9, match height si plus large/court (petits
            // écrans) — le badge garde la même place relative que l'UI.
            scaler.matchWidthOrHeight = 0f;
            // Racine safe-area (3.1) : la pastille suit la même zone que
            // l'UI joueur, sinon elle glissait sur la navigation sur les
            // appareils à barre système / encoche basse.
            _root = UiFactory.Stretch(canvasGo.transform, "OwnerSafeArea");
            _root.gameObject.AddComponent<UiSafeArea>();
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }
        }

        private void BuildEntryChip()
        {
            // Pastille discrète bas-gauche (x 8..132, y 200..248), dans
            // la seule bande libre commune à l'accueil et aux réglages :
            // au-dessus de la navigation (y <= 154), à gauche du toast
            // (x >= 140) et du bouton JOUER, sous les cartes missions.
            // 3.1 : visible UNIQUEMENT sur ces deux écrans (RefreshChrome)
            // — partout ailleurs elle recouvrait un élément (jauge
            // « Pouvoir » en sélection, REJOUER au game over, cartes
            // accessoires en boutique 1080x1920, captures Redmi 3.0.0).
            // Appui long pour ouvrir (anti-tap accidentel).
            _entryChip = UiFactory.Rect(_root, "OwnerEntry", 0f, 0f, 70f, 224f, 124f, 48f);
            Image bg = _entryChip.gameObject.AddComponent<Image>();
            bg.sprite = UiFactory.RoundedSprite(24);
            bg.type = Image.Type.Sliced;
            bg.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.45f);
            bg.raycastTarget = true;
            Text label = UiFactory.Label(_entryChip, "Label", "OWNER", 25,
                DesignSystem.WithAlpha(DesignSystem.SoftWhite, 0.70f));
            label.rectTransform.offsetMin = new Vector2(8f, 2f);
            label.rectTransform.offsetMax = new Vector2(-8f, -2f);
            OwnerLongPress press = _entryChip.gameObject.AddComponent<OwnerLongPress>();
            press.OnLongPress = OpenPin;
        }

        private void BuildTestBadge()
        {
            // Badge MODE TEST visible quand des droits simulés sont
            // actifs, positionné par écran dans RefreshChrome : à poste
            // fixe -168 il recouvrait logo/club (accueil long), détail
            // (circuits), monnaies (boutique/missions) et pastille
            // étoiles (sélection) — revue visuelle 3.1.
            _testBadge = UiFactory.Badge(_root, "TestBadge", "MODE TEST — aucun paiement réel",
                DesignSystem.CoralRed, DesignSystem.SoftWhite, 0.5f, 1f, 0f, -168f, 560f, 56f, 32);
            _testBadgeLabel = _testBadge.GetComponentInChildren<Text>();
            _testBadge.gameObject.SetActive(false);
        }

        private void RefreshChrome()
        {
            if (_scaler != null && Screen.height > 0)
            {
                float match = Screen.width / (float)Screen.height
                    > 1080f / 1920f ? 1f : 0f;
                if (Mathf.Abs(_scaler.matchWidthOrHeight - match) > 0.01f)
                    _scaler.matchWidthOrHeight = match;
            }
            bool dashboardOpen = _dashboardScreen != null && _dashboardScreen.activeSelf;
            bool pinOpen = _pinScreen != null && _pinScreen.activeSelf;
            GameManager gm = GameManager.Instance;
            GameState state = gm != null ? gm.State : GameState.Boot;
            bool testActive = AdminStore.Data.TestModeEnabled || PremiumAccess.IsTestPremium;
            float height = _root != null ? _root.rect.height : 0f;
            int key = ((int)state * 31 + (testActive ? 1 : 0)) * 31
                + (SuppressEntryChip ? 1 : 0);
            // Profil / Mon abonnement superposés (V4) : le GameState ne
            // change pas, la clé doit inclure la superposition.
            key = key * 31 + (UIManager.IsOverlayOpen ? 1 : 0);
            key = key * 31 + (dashboardOpen ? 1 : 0);
            key = key * 31 + (pinOpen ? 1 : 0);
            key = key * 31 + Mathf.RoundToInt(height / 10f);
            if (key == _chromeKey) return;
            _chromeKey = key;

            // Accueil + réglages uniquement : seuls écrans où la bande
            // bas-gauche est libre à tous les formats (voir BuildEntryChip).
            bool chipScreen = gm != null && !UIManager.IsOverlayOpen
                && (state == GameState.Home || state == GameState.Settings);
            if (_entryChip != null)
                _entryChip.gameObject.SetActive(
                    chipScreen && !SuppressEntryChip && !dashboardOpen && !pinOpen);
            if (_testBadge == null) return;
            bool show = testActive && !dashboardOpen && !pinOpen
                && !SuppressEntryChip && PlaceTestBadge(state, height);
            _testBadge.gameObject.SetActive(show);
        }

        /// <summary>Pose le badge MODE TEST dans une bande libre de
        /// l'écran courant ; false = masqué (course/boot : HUD libre ;
        /// circuits : libellé MODE TEST dédié déjà affiché ;
        /// boutique/missions écran court : aucune bande libre, les
        /// étiquettes TEST des cartes restent visibles).</summary>
        private bool PlaceTestBadge(GameState state, float height)
        {
            const string wide = "MODE TEST — aucun paiement réel";
            const string stacked = "MODE TEST\naucun paiement réel";
            float t = Mathf.Clamp01((2400f - height) / 480f);
            // Profil / Mon abonnement (V4) : coin haut-droit réservé par
            // l'en-tête (titre borné à 640, défilement dès -250) : le
            // badge ne recouvre ni titre, ni contenu, ni navigation.
            if (UIManager.IsOverlayOpen)
            {
                SetBadge(1f, 1f, -125f, -114f, 230f, 104f, stacked);
                return true;
            }
            switch (state)
            {
                case GameState.Home:
                    // Colonne gauche libre : monnaies au-dessus (-116),
                    // logo à droite (x >= 250), slogan/record plus bas.
                    SetBadge(0f, 1f, 118f, -300f, 220f, 104f, stacked);
                    return true;
                case GameState.CharacterSelect:
                    // Coin haut-droit libre : titre au-dessus (-156),
                    // archétype en dessous (-345), étoiles à gauche.
                    SetBadge(1f, 1f, -129f, -218f, 242f, 104f, stacked);
                    return true;
                case GameState.Settings:
                case GameState.Help:
                case GameState.Paused:
                case GameState.GameOver:
                    // Bande haute libre sous le titre / au-dessus de la
                    // carte (haut de carte <= -220 à tous les formats).
                    SetBadge(0.5f, 1f, 0f, -168f, 560f, 56f, wide);
                    return true;
                case GameState.Shop:
                {
                    // Entre onglets (bas -360) et contenu boutique.
                    float contentTop = height
                        - (height * 0.5f - 60f + 685f * Mathf.Lerp(1f, 0.94f, t));
                    if (contentTop - 360f < 72f) return false;
                    SetBadge(0.5f, 1f, 0f, -(360f + contentTop) * 0.5f,
                        560f, 56f, wide);
                    return true;
                }
                case GameState.Missions:
                {
                    // Entre résumé (bas -565) et contenu missions.
                    float contentTop = height - (height * 0.5f - 188f + 535f);
                    if (contentTop - 565f < 72f) return false;
                    SetBadge(0.5f, 1f, 0f, -(565f + contentTop) * 0.5f,
                        560f, 56f, wide);
                    return true;
                }
                default:
                    return false;
            }
        }

        private void SetBadge(float anchorX, float anchorY, float x, float y,
            float width, float height, string text)
        {
            UiFactory.SetRect(_testBadge, anchorX, anchorY, x, y, width, height);
            if (_testBadgeLabel != null && _testBadgeLabel.text != text)
                _testBadgeLabel.text = text;
        }

        // ================= écran PIN =================

        private void OpenPin()
        {
            if (!EnvironmentConfig.OwnerToolsAllowed) return;
            if (_dashboardScreen != null && _dashboardScreen.activeSelf) return;
            if (_pinScreen == null) BuildPinScreen();
            _pinBuffer = "";
            _pinFirstEntry = null;
            _pinChangeMode = false;
            _pinOldVerified = false;
            _pinScreen.SetActive(true);
            UpdatePinUi();
            RefreshChrome();
        }

        private void ClosePin()
        {
            if (_pinScreen != null) _pinScreen.SetActive(false);
            _pinBuffer = "";
            _pinFirstEntry = null;
            RefreshChrome();
        }

        private void BuildPinScreen()
        {
            RectTransform screen = UiFactory.Stretch(_root, "OwnerPinScreen");
            _pinScreen = screen.gameObject;
            Image dim = screen.gameObject.AddComponent<Image>();
            dim.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.97f);
            dim.raycastTarget = true;

            UiFactory.LabelAt(screen, "Brand", "FROST RUN — OWNER", 44, DesignSystem.ElectricCyan,
                0.5f, 1f, 0f, -190f, 900f, 70f);
            _pinTitle = UiFactory.LabelAt(screen, "Title", "", 52, DesignSystem.SoftWhite,
                0.5f, 1f, 0f, -280f, 960f, 80f);
            _pinDots = UiFactory.LabelAt(screen, "Dots", "", 72, DesignSystem.PremiumGold,
                0.5f, 1f, 0f, -400f, 800f, 100f);
            _pinMessage = UiFactory.LabelAt(screen, "Message", "", 38, DesignSystem.MutedBlue,
                0.5f, 1f, 0f, -520f, 940f, 130f);
            UiFactory.FitText(_pinMessage, 28);

            // Clavier numérique 3x4.
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                int col = i % 3, row = i / 3;
                float x = (col - 1) * 240f;
                float y = -760f - row * 190f;
                Color bg = key == "OK" ? DesignSystem.SuccessGreen
                    : key == "C" ? DesignSystem.CoralRed : DesignSystem.DeepBlue;
                UiFactory.ButtonAt(screen, "Key_" + key, key, bg, DesignSystem.SoftWhite,
                    0.5f, 1f, x, y, 210f, 160f, 56, () => OnPinKey(key), 44);
            }
            UiFactory.ButtonAt(screen, "Cancel", "Annuler", DesignSystem.DeepBlue, DesignSystem.MutedBlue,
                0.5f, 0f, 0f, 110f, 420f, 110f, 42, ClosePin, 40);
            _pinScreen.SetActive(false);
        }

        private void UpdatePinUi(string message = null)
        {
            bool isSet = AdminStore.Data.Pin.IsSet;
            if (!isSet)
                _pinTitle.text = _pinFirstEntry == null
                    ? "Crée ton code OWNER" : "Confirme ton code OWNER";
            else if (_pinChangeMode && !_pinOldVerified)
                _pinTitle.text = "Code OWNER actuel";
            else if (_pinChangeMode)
                _pinTitle.text = _pinFirstEntry == null ? "Nouveau code OWNER" : "Confirme le nouveau code";
            else
                _pinTitle.text = "Code OWNER";
            _pinDots.text = _pinBuffer.Length == 0 ? "• • • •"
                : new string('●', _pinBuffer.Length).Replace("●", "● ");
            if (message != null) _pinMessage.text = message;
            else if (!isSet)
                _pinMessage.text = "Premier accès : choisis un code de 4 à 12 chiffres.\nIl est stocké hashé sur cet appareil, jamais en clair.";
            else
                _pinMessage.text = "Saisis ton code puis OK.";
        }

        private void OnPinKey(string key)
        {
            if (key == "C") { _pinBuffer = ""; UpdatePinUi(); return; }
            if (key == "OK") { SubmitPin(); return; }
            if (_pinBuffer.Length < OwnerPin.MaxLength) _pinBuffer += key;
            UpdatePinUi();
        }

        private void SubmitPin()
        {
            AdminData data = AdminStore.Data;
            DateTime now = DateTime.UtcNow;

            // Création / changement : double saisie.
            bool creating = !data.Pin.IsSet || (_pinChangeMode && _pinOldVerified);
            if (creating)
            {
                if (!OwnerPin.IsValidFormat(_pinBuffer))
                {
                    UpdatePinUi("Code invalide : 4 à 12 chiffres.");
                    _pinBuffer = "";
                    return;
                }
                if (_pinFirstEntry == null)
                {
                    _pinFirstEntry = _pinBuffer;
                    _pinBuffer = "";
                    UpdatePinUi("Saisis le même code pour confirmer.");
                    return;
                }
                if (_pinFirstEntry != _pinBuffer)
                {
                    _pinFirstEntry = null;
                    _pinBuffer = "";
                    UpdatePinUi("Les deux codes diffèrent. Recommence.");
                    return;
                }
                data.Pin = OwnerPin.Create(_pinBuffer, now);
                AdminStore.Save();
                AdminStore.Audit(_pinChangeMode ? "pin_changed" : "pin_created",
                    "Code OWNER " + (_pinChangeMode ? "modifié" : "créé") + " (hash salé local).");
                _pinBuffer = "";
                _pinFirstEntry = null;
                _pinChangeMode = false;
                UnlockDashboard();
                return;
            }

            PinCheckResult result = OwnerPin.Verify(data.Pin, _pinBuffer, now);
            AdminStore.Save(); // compteurs / verrouillage
            _pinBuffer = "";
            switch (result)
            {
                case PinCheckResult.Ok:
                    if (_pinChangeMode && !_pinOldVerified)
                    {
                        _pinOldVerified = true;
                        UpdatePinUi("Code actuel vérifié. Choisis le nouveau code.");
                    }
                    else
                    {
                        AdminStore.Audit("unlock_ok", "Dashboard OWNER déverrouillé.");
                        UnlockDashboard();
                    }
                    break;
                case PinCheckResult.LockedOut:
                    AdminStore.Audit("unlock_locked", "Verrouillage après échecs répétés.");
                    UpdatePinUi("Trop d'échecs. Réessaie dans "
                        + OwnerPin.LockoutRemainingSeconds(data.Pin, now) + " s.");
                    break;
                case PinCheckResult.InvalidFormat:
                    UpdatePinUi("Code invalide : 4 à 12 chiffres.");
                    break;
                default:
                    AdminStore.Audit("unlock_failed", "Code OWNER incorrect.");
                    UpdatePinUi("Code incorrect.");
                    break;
            }
        }

        // ================= dashboard : structure =================

        private void UnlockDashboard()
        {
            _unlocked = true;
            ClosePin();
            if (_dashboardScreen == null) BuildDashboard();
            _dashboardScreen.SetActive(true);
            RefreshLocalPlayerMirror();
            RebuildTab();
            RefreshChrome();
        }

        private void LockDashboard()
        {
            _unlocked = false;
            if (_dashboardScreen != null) _dashboardScreen.SetActive(false);
            AdminStore.Audit("locked", "Dashboard OWNER verrouillé.");
            RefreshChrome();
        }

        private void BuildDashboard()
        {
            RectTransform screen = UiFactory.Stretch(_root, "OwnerDashboard");
            _dashboardScreen = screen.gameObject;
            Image bg = screen.gameObject.AddComponent<Image>();
            bg.color = DesignSystem.MidnightNavy;
            bg.raycastTarget = true;

            // En-tête
            UiFactory.LabelAt(screen, "Title", "OWNER — FROST RUN", 50, DesignSystem.SoftWhite,
                0f, 1f, 40f, -36f, 640f, 76f, TextAnchor.MiddleLeft);
            UiFactory.Badge(screen, "TestBadge", "TEST", DesignSystem.CoralRed, DesignSystem.SoftWhite,
                0f, 1f, 605f, -74f, 150f, 64f, 36); // 3.0.0 : ne recouvre plus Verrouiller
            UiFactory.ButtonAt(screen, "Lock", "Verrouiller", DesignSystem.CoralRed, DesignSystem.SoftWhite,
                1f, 1f, -160f, -74f, 280f, 84f, 38, LockDashboard, 36);
            UiFactory.LabelAt(screen, "Subtitle",
                "Admin local — utilisateurs & abonnements SIMULÉS (TEST).", // 3.0.0 : une ligne, pas de clip sous les onglets
                32, DesignSystem.MutedBlue, 0f, 1f, 40f, -134f, 1000f, 48f, TextAnchor.MiddleLeft);

            // Onglets (2 rangées de 3, lisibles en portrait)
            for (int i = 0; i < TabNames.Length; i++)
            {
                int index = i;
                int col = i % 3, row = i / 3;
                UiFactory.ButtonAt(screen, "Tab_" + i, TabNames[i],
                    DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                    0f, 1f, 190f + col * 350f, -228f - row * 104f, 330f, 88f, 36,
                    () => { _tab = index; RebuildTab(); }, 32);
            }

            // Zone défilante
            RectTransform viewport = UiFactory.Rect(screen, "Viewport", 0.5f, 0.5f, 0f, -60f, 1080f, 1330f);
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(0f, 120f);
            viewport.offsetMax = new Vector2(0f, -520f); // 7 onglets = 3 rangées
            viewport.gameObject.AddComponent<RectMask2D>();
            Image vpImage = viewport.gameObject.AddComponent<Image>();
            vpImage.color = new Color(0f, 0f, 0f, 0f);
            vpImage.raycastTarget = true;

            _content = UiFactory.Rect(viewport, "Content", 0.5f, 1f, 0f, 0f, 1080f, 100f);
            _content.pivot = new Vector2(0.5f, 1f);

            ScrollRect scroll = screen.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = _content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            // Ligne de statut
            _statusLine = UiFactory.LabelAt(screen, "Status", "", 34, DesignSystem.PremiumGold,
                0.5f, 0f, 0f, 34f, 1000f, 76f);
            UiFactory.FitText(_statusLine, 26);
            _dashboardScreen.SetActive(false);
        }

        private void SetStatus(string message) { if (_statusLine != null) _statusLine.text = message; }

        private void RefreshLocalPlayerMirror()
        {
            SaveData save = SaveManager.Data;
            SubscriptionState sub = AdminStore.Subscriptions.State;
            UserAccount local = new UserAccount
            {
                Id = "local-player",
                DisplayName = "Joueur local (cet appareil)",
                Email = "",
                Country = "",
                Role = (int)UserRole.Owner,
                Status = (int)AccountStatus.Active,
                IsSimulated = false,
                IsLocalPlayer = true,
                Level = 1 + save.TotalRuns / 25,
                BestScore = save.BestScore,
                BestDistance = save.BestDistance,
                TotalRuns = save.TotalRuns,
                TotalDistance = save.TotalDistance,
                Stars = save.Stars,
                Gifts = save.Gifts,
                SubscriptionPlanId = sub.PlanId,
                SubscriptionStatusId = sub.Status,
            };
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
            {
                GameManager gm = GameManager.Instance;
                bool unlocked = gm != null && gm.Characters != null
                    ? gm.Characters.IsUnlocked(id)
                    : CharacterCatalog.Get(id).IsFree
                      || save.OwnedSkins.Contains("frost:unlock:" + (int)id);
                if (unlocked) local.UnlockedCharacters.Add(CharacterCatalog.Get(id).DisplayName);
            }
            local.OwnedSkins = new List<string>(save.OwnedSkins);
            AdminStore.Auth.SetLocalPlayer(local);
        }

        // ================= helpers de construction de lignes =================
        // Curseur vertical manuel : aucun chevauchement, hauteurs explicites.

        private void BeginContent()
        {
            for (int i = _content.childCount - 1; i >= 0; i--)
                Destroy(_content.GetChild(i).gameObject);
            _cursor = 16f;
        }

        private void EndContent()
        {
            _content.sizeDelta = new Vector2(1080f, _cursor + 40f);
            _content.anchoredPosition = Vector2.zero;
        }

        private Text RowLabel(string text, int size, Color color, float height = 56f,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            Text label = UiFactory.LabelAt(_content, "Row", text, size, color,
                0.5f, 1f, 0f, -_cursor, 980f, height, align);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            _cursor += height + 6f;
            return label;
        }

        private void SectionTitle(string text)
        {
            _cursor += 14f;
            RowLabel(text, 44, DesignSystem.ElectricCyan, 64f);
        }

        private void InfoCard(string title, string body, Color accent)
        {
            // 3.0.0 : estimer aussi les retours à la ligne automatiques
            // (35 px dans 940 de large ≈ 50 caractères/ligne), sinon le
            // bas du texte était coupé par la carte.
            int lines = 0;
            foreach (string part in body.Split('\n'))
                lines += Mathf.Max(1, Mathf.CeilToInt(part.Length / 50f));
            float bodyHeight = 46f * lines + 8f;
            float height = 64f + bodyHeight + 20f;
            Image card = UiFactory.PanelAt(_content, "Card", 0.5f, 1f, 0f, -_cursor - height / 2f,
                1000f, height, DesignSystem.DeepBlue, 30);
            RectTransform rt = card.rectTransform;
            UiFactory.LabelAt(rt, "CardTitle", title, 40, accent, 0.5f, 1f, 0f, -10f, 940f, 58f,
                TextAnchor.MiddleLeft);
            UiFactory.LabelAt(rt, "CardBody", body, 35, DesignSystem.SoftWhite, 0.5f, 1f, 0f, -72f,
                940f, bodyHeight, TextAnchor.UpperLeft);
            _cursor += height + 16f;
        }

        private void ButtonRow(params KeyValuePair<string, Action>[] buttons)
        {
            float height = 96f;
            int n = buttons.Length;
            float width = (1000f - (n - 1) * 18f) / n;
            for (int i = 0; i < n; i++)
            {
                float x = -500f + width / 2f + i * (width + 18f);
                Action action = buttons[i].Value;
                UiFactory.ButtonAt(_content, "Btn", buttons[i].Key,
                    DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                    0.5f, 1f, x, -_cursor - height / 2f, width, height, 36,
                    () => { action(); }, 32);
            }
            _cursor += height + 16f;
        }

        private static KeyValuePair<string, Action> Btn(string label, Action action)
        {
            return new KeyValuePair<string, Action>(label, action);
        }

        private void ToggleRow(string label, bool value, Action<bool> onChanged)
        {
            float height = 104f;
            UiFactory.LabelAt(_content, "ToggleLabel", label, 38, DesignSystem.SoftWhite,
                0f, 1f, 50f, -_cursor - 8f, 760f, 88f, TextAnchor.MiddleLeft);
            UiFactory.ToggleAt(_content, "Toggle", 1f, 1f, -140f, -_cursor - height / 2f,
                value, v => { onChanged(v); });
            _cursor += height + 10f;
        }

        private void StepperRow(string label, string valueLabel, Action<int> onStep)
        {
            float height = 100f;
            UiFactory.LabelAt(_content, "StepLabel", label, 38, DesignSystem.SoftWhite,
                0f, 1f, 50f, -_cursor - 6f, 520f, 88f, TextAnchor.MiddleLeft);
            UiFactory.ButtonAt(_content, "Minus", "−", DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                1f, 1f, -430f, -_cursor - height / 2f, 110f, 88f, 48, () => onStep(-1), 30);
            UiFactory.LabelAt(_content, "StepValue", valueLabel, 38, DesignSystem.PremiumGold,
                1f, 1f, -185f, -_cursor - 6f, 150f, 88f);
            UiFactory.ButtonAt(_content, "Plus", "+", DesignSystem.DeepBlue, DesignSystem.SoftWhite,
                1f, 1f, -110f, -_cursor - height / 2f, 110f, 88f, 48, () => onStep(1), 30);
            _cursor += height + 10f;
        }

        private InputField SearchField(string initial, Action<string> onSubmit)
        {
            float height = 100f;
            RectTransform rt = UiFactory.Rect(_content, "Search", 0.5f, 1f, 0f, -_cursor - height / 2f, 1000f, height);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = UiFactory.RoundedSprite(30);
            bg.type = Image.Type.Sliced;
            bg.color = DesignSystem.DeepBlue;
            bg.raycastTarget = true;
            Text text = UiFactory.Label(rt, "Text", initial, 38, DesignSystem.SoftWhite, TextAnchor.MiddleLeft);
            text.rectTransform.offsetMin = new Vector2(30f, 4f);
            text.rectTransform.offsetMax = new Vector2(-30f, -4f);
            Text placeholder = UiFactory.Label(rt, "Placeholder", "Rechercher (nom, email, pays)…",
                38, DesignSystem.MutedBlue, TextAnchor.MiddleLeft, false);
            placeholder.rectTransform.offsetMin = new Vector2(30f, 4f);
            placeholder.rectTransform.offsetMax = new Vector2(-30f, -4f);
            InputField field = rt.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = placeholder;
            field.text = initial;
            field.onEndEdit.AddListener(v => onSubmit(v ?? ""));
            _cursor += height + 16f;
            return field;
        }

        private void RebuildTab()
        {
            if (!_unlocked || _content == null) return;
            BeginContent();
            switch (_tab)
            {
                case 0: BuildUsersTab(); break;
                case 1: BuildHeroesTab(); break;
                case 2: BuildTracksTab(); break;
                case 3: BuildEconomyTab(); break;
                case 4: BuildSubscriptionsTab(); break;
                case 5: BuildRadioTab(); break;
                default: BuildSettingsTab(); break;
            }
            EndContent();
        }

        // ================= onglet Utilisateurs =================

        private void BuildUsersTab()
        {
            InfoCard("Utilisateurs — SIMULATION (TEST)",
                "Aucun backend : seul le joueur local est réel (cet appareil).\n"
                + "Les autres comptes sont fictifs (TEST) pour valider ce dashboard.\n"
                + "Suspensions/rôles n'affectent aucun joueur réel.",
                DesignSystem.PremiumGold);
            SearchField(_userSearch, v => { _userSearch = v; RebuildTab(); });

            List<UserAccount> users = AdminStore.Auth.Search(_userSearch);
            RowLabel(users.Count + " compte(s)", 36, DesignSystem.MutedBlue);
            foreach (UserAccount u in users)
            {
                UserAccount user = u;
                string tags = user.IsLocalPlayer ? "[LOCAL RÉEL]" : "[TEST]";
                string premium = user.IsPremium ? " · Premium" : "";
                string status = user.StatusEnum != AccountStatus.Active
                    ? " · " + user.StatusEnum : "";
                ButtonRow(Btn(user.DisplayName + "  " + tags + "\n"
                        + user.RoleEnum + premium + status + " · Niv. " + user.Level
                        + " · Record " + user.BestScore,
                    () => { _selectedUserId = user.Id; RebuildTab(); }));
            }
            ButtonRow(Btn("+ Ajouter un utilisateur TEST", () =>
            {
                UserAccount created = AdminStore.Auth.AddSimulatedUser(
                    "Joueur TEST " + (AdminStore.Auth.SimulatedUsers.Count + 1), "FR");
                AdminStore.Audit("test_user_added", created.DisplayName + " (" + created.Id + ")");
                _selectedUserId = created.Id;
                SetStatus("Utilisateur TEST ajouté.");
                RebuildTab();
            }));

            UserAccount selected = _selectedUserId != null
                ? AdminStore.Auth.GetById(_selectedUserId) : null;
            if (selected == null) return;

            SectionTitle("Profil — " + selected.DisplayName);
            string sub = selected.SubscriptionPlanId == (int)SubscriptionPlanId.None
                ? "aucun"
                : SubscriptionCatalog.Get((SubscriptionPlanId)selected.SubscriptionPlanId).DisplayNameFr
                  + " (" + (SubscriptionStatus)selected.SubscriptionStatusId + ")";
            InfoCard(selected.IsLocalPlayer ? "Compte local réel" : "Compte simulé TEST",
                "Id : " + selected.Id + "\n"
                + "Email : " + (string.IsNullOrEmpty(selected.Email) ? "—" : selected.Email)
                + " · Pays : " + (string.IsNullOrEmpty(selected.Country) ? "—" : selected.Country) + "\n"
                + "Rôle : " + selected.RoleEnum + " · Statut : " + selected.StatusEnum
                + (string.IsNullOrEmpty(selected.SuspensionReason) ? "" : "\nMotif : " + selected.SuspensionReason) + "\n"
                + "Niveau " + selected.Level + " · Courses " + selected.TotalRuns
                + " · Distance totale " + Mathf.RoundToInt(selected.TotalDistance) + " m\n"
                + "Record " + selected.BestScore + " pts / " + Mathf.RoundToInt(selected.BestDistance) + " m\n"
                + "Étoiles " + selected.Stars + " · Cadeaux " + selected.Gifts + "\n"
                + "Personnages : " + (selected.UnlockedCharacters.Count == 0
                    ? "—" : string.Join(", ", selected.UnlockedCharacters.ToArray())) + "\n"
                + "Skins : " + selected.OwnedSkins.Count + "\n"
                + "Abonnement : " + sub + "\n"
                + "Achats : " + selected.PurchaseCount + " · Dépensé (simulé) : "
                + (selected.TotalSpentCents / 100f).ToString("0.00") + " €",
                DesignSystem.ElectricCyan);

            if (!selected.IsLocalPlayer)
            {
                ButtonRow(
                    Btn(selected.StatusEnum == AccountStatus.Active ? "Suspendre (TEST)" : "Réactiver (TEST)", () =>
                    {
                        AccountStatus next = selected.StatusEnum == AccountStatus.Active
                            ? AccountStatus.Suspended : AccountStatus.Active;
                        if (AdminStore.Auth.SetStatus(selected.Id, next, "Action OWNER depuis le dashboard (TEST)."))
                        {
                            AdminStore.Audit("user_status", selected.DisplayName + " -> " + next + " (TEST)");
                            SetStatus(selected.DisplayName + " : " + next + " (TEST).");
                        }
                        else SetStatus("Action refusée (compte protégé).");
                        RebuildTab();
                    }),
                    Btn("Rôle suivant (TEST)", () =>
                    {
                        UserRole next = selected.RoleEnum >= UserRole.Admin
                            ? UserRole.Player : selected.RoleEnum + 1;
                        if (AdminStore.Auth.SetRole(selected.Id, next))
                        {
                            AdminStore.Audit("user_role", selected.DisplayName + " -> " + next + " (TEST)");
                            SetStatus(selected.DisplayName + " : rôle " + next + " (TEST).");
                        }
                        else SetStatus("Changement de rôle refusé.");
                        RebuildTab();
                    }));
            }
            else
            {
                RowLabel("Compte local : non suspendable depuis son propre appareil.",
                    34, DesignSystem.MutedBlue, 80f);
            }
        }

        // ================= onglet Personnages =================

        private void BuildHeroesTab()
        {
            InfoCard("Personnages",
                "Déblocages et skins agissent sur le compte LOCAL de cet appareil.\n"
                + "Prix/stats : surcharges lues via OwnerOverrides par l'UI/gameplay.",
                DesignSystem.PremiumGold);
            ButtonRow(Btn("Tout débloquer (local)", () =>
            {
                AdminStore.GrantAllForOwner();
                foreach (HeroOverride o in AdminStore.Data.Heroes) o.ForceUnlocked = true;
                AdminStore.Save();
                AdminStore.Audit("heroes_unlock_all", "Tous personnages + skins débloqués (local).");
                RefreshLocalPlayerMirror();
                SetStatus("Tous les personnages et skins sont débloqués (local).");
                RebuildTab();
            }));

            foreach (CharacterId id in CharacterCatalog.DisplayOrder)
            {
                CharacterId heroId = id;
                CharacterDefinition def = CharacterCatalog.Get(heroId);
                HeroOverride o = OwnerOverrides.Hero(heroId);
                GameManager gm = GameManager.Instance;
                bool unlocked = gm != null && gm.Characters != null
                    ? gm.Characters.IsUnlocked(heroId)
                    : def.IsFree || SaveManager.Data.OwnedSkins.Contains("frost:unlock:" + (int)heroId);
                SectionTitle(def.DisplayName + " — " + def.TitleFr
                    + (unlocked ? "  [débloqué]" : "  [verrouillé]"));
                RowLabel("Pouvoir : " + def.PowerNameFr + " · Circuit : " + def.TrackNameFr
                    + " · Prix catalogue : " + def.UnlockCostStars + " étoiles / "
                    + def.UnlockCostGifts + " cadeaux", 34, DesignSystem.MutedBlue, 84f);
                ToggleRow("Activé (sélection)", o.Enabled, v =>
                {
                    o.Enabled = v; AdminStore.Save();
                    AdminStore.Audit("hero_enabled", def.DisplayName + " activé=" + v);
                    SetStatus(def.DisplayName + (v ? " activé." : " désactivé (réglage)."));
                });
                ToggleRow("Déblocage forcé OWNER", o.ForceUnlocked, v =>
                {
                    o.ForceUnlocked = v;
                    if (v && !unlocked) AdminStore.GrantAllForOwner();
                    AdminStore.Save();
                    AdminStore.Audit("hero_force_unlock", def.DisplayName + " forcé=" + v);
                    RefreshLocalPlayerMirror();
                    SetStatus(def.DisplayName + (v ? " débloqué (local)." : " : déblocage forcé retiré."));
                    RebuildTab();
                });
                StepperRow("Prix étoiles", o.PriceStarsOverride < 0 ? "catalogue" : o.PriceStarsOverride.ToString(),
                    step =>
                    {
                        int current = o.PriceStarsOverride < 0 ? def.UnlockCostStars : o.PriceStarsOverride;
                        o.PriceStarsOverride = Mathf.Max(0, current + step * 50);
                        AdminStore.Save();
                        AdminStore.Audit("hero_price", def.DisplayName + " prix étoiles=" + o.PriceStarsOverride);
                        RebuildTab();
                    });
                StepperRow("Vitesse x", o.SpeedMultiplier.ToString("0.0"), step =>
                {
                    o.SpeedMultiplier = Mathf.Clamp(o.SpeedMultiplier + step * 0.1f, 0.5f, 2f);
                    AdminStore.Save();
                    AdminStore.Audit("hero_stat", def.DisplayName + " vitesse x" + o.SpeedMultiplier.ToString("0.0"));
                    RebuildTab();
                });
                StepperRow("Pouvoir x", o.PowerMultiplier.ToString("0.0"), step =>
                {
                    o.PowerMultiplier = Mathf.Clamp(o.PowerMultiplier + step * 0.25f, 0.25f, 4f);
                    AdminStore.Save();
                    AdminStore.Audit("hero_stat", def.DisplayName + " pouvoir x" + o.PowerMultiplier.ToString("0.0"));
                    RebuildTab();
                });
                if (CharacterCatalog.HasLegacyHero(heroId))
                {
                    HeroId legacy = CharacterCatalog.ToLegacyHero(heroId);
                    ButtonRow(Btn("Donner les skins de " + def.DisplayName + " (local)", () =>
                    {
                        AdminStore.GrantAllForOwner();
                        AdminStore.Audit("hero_skins_granted", def.DisplayName + " skins donnés (local).");
                        SetStatus("Skins de " + def.DisplayName + " débloqués (local, héros " + legacy + ").");
                        RebuildTab();
                    }));
                }
            }
        }

        // ================= onglet Circuits =================

        private void BuildTracksTab()
        {
            InfoCard("Circuits — météo & effets",
                "Toggles = interface de réglage : le système météo lit\n"
                + "OwnerOverrides (WeatherEnabledFor / WeatherModeFor).\n"
                + "Effets appliqués à EffectsManager quand il est présent.",
                DesignSystem.PremiumGold);
            foreach (TrackDefinition track in GameCatalog.Tracks)
            {
                TrackId trackId = track.Id;
                TrackOverride o = OwnerOverrides.Track(trackId);
                SectionTitle(track.DisplayNameFr);
                RowLabel(track.MechanicFr, 34, DesignSystem.MutedBlue, 84f);
                ToggleRow("Circuit activé", o.Enabled, v =>
                {
                    o.Enabled = v; AdminStore.Save();
                    AdminStore.Audit("track_enabled", track.DisplayNameFr + " activé=" + v);
                    SetStatus(track.DisplayNameFr + (v ? " activé." : " désactivé (réglage)."));
                });
                ToggleRow("Déblocage forcé OWNER", o.ForceUnlocked, v =>
                {
                    o.ForceUnlocked = v; AdminStore.Save();
                    AdminStore.Audit("track_force_unlock", track.DisplayNameFr + " forcé=" + v);
                    SetStatus(track.DisplayNameFr + (v ? " débloqué (réglage)." : " : déblocage forcé retiré."));
                });
                StepperRow("Difficulté x", o.DifficultyMultiplier.ToString("0.0"), step =>
                {
                    o.DifficultyMultiplier = Mathf.Clamp(o.DifficultyMultiplier + step * 0.1f, 0.5f, 2f);
                    AdminStore.Save();
                    AdminStore.Audit("track_difficulty", track.DisplayNameFr + " difficulté x" + o.DifficultyMultiplier.ToString("0.0"));
                    RebuildTab();
                });
                StepperRow("Récompenses x", o.RewardMultiplier.ToString("0.0"), step =>
                {
                    o.RewardMultiplier = Mathf.Clamp(o.RewardMultiplier + step * 0.5f, 0f, 5f);
                    AdminStore.Save();
                    AdminStore.Audit("track_reward", track.DisplayNameFr + " récompenses x" + o.RewardMultiplier.ToString("0.0"));
                    RebuildTab();
                });
                ToggleRow("Météo activée", o.WeatherEnabled, v =>
                {
                    o.WeatherEnabled = v; AdminStore.Save();
                    AdminStore.ApplyTrackEnvironment(trackId);
                    AdminStore.Audit("track_weather", track.DisplayNameFr + " météo=" + v);
                    SetStatus("Météo " + track.DisplayNameFr + " : " + (v ? "activée" : "coupée") + " (réglage).");
                });
                ButtonRow(Btn("Mode météo : " + (WeatherMode)o.WeatherMode + "  (changer)", () =>
                {
                    o.WeatherMode = (o.WeatherMode + 1) % 6;
                    AdminStore.Save();
                    AdminStore.ApplyTrackEnvironment(trackId);
                    AdminStore.Audit("track_weather_mode", track.DisplayNameFr + " mode=" + (WeatherMode)o.WeatherMode);
                    RebuildTab();
                }));
                ToggleRow("Effets activés", o.EffectsEnabled, v =>
                {
                    o.EffectsEnabled = v; AdminStore.Save();
                    AdminStore.ApplyTrackEnvironment(trackId);
                    AdminStore.Audit("track_effects", track.DisplayNameFr + " effets=" + v);
                    SetStatus("Effets " + track.DisplayNameFr + " : " + (v ? "activés" : "coupés") + ".");
                });
                ButtonRow(Btn("Lancer un test sur " + track.DisplayNameFr, () =>
                {
                    GameManager gm = GameManager.Instance;
                    if (gm == null) { SetStatus("GameManager absent : test impossible ici."); return; }
                    HeroId hero = HeroForTrack(trackId);
                    AdminStore.ApplyTrackEnvironment(trackId);
                    AdminStore.Audit("track_test_run", "Test lancé : " + track.DisplayNameFr + " (" + hero + ")");
                    _dashboardScreen.SetActive(false);
                    _unlocked = false;
                    gm.StartRun(hero);
                    RefreshChrome();
                }));
            }
        }

        private static HeroId HeroForTrack(TrackId track)
        {
            foreach (HeroDefinition hero in GameCatalog.Heroes)
                if (hero.Track == track) return hero.Id;
            return HeroId.Niko;
        }

        // ================= onglet Économie =================

        private void BuildEconomyTab()
        {
            EconomyManager eco = EconomyManager.Instance;
            EconomyConfig cfg = AdminStore.Data.Economy;
            InfoCard("Économie — compte local",
                "Étoiles : " + eco.Stars + " · Cadeaux : " + eco.Gifts + "\n"
                + "Distribué par le OWNER : " + cfg.TotalStarsGrantedByOwner + " étoiles, "
                + cfg.TotalGiftsGrantedByOwner + " cadeaux\n"
                + "Offre active : " + (string.IsNullOrEmpty(cfg.ActiveOfferName) ? "aucune" : cfg.ActiveOfferName)
                + (cfg.OfferDiscountPercent > 0 ? " (-" + cfg.OfferDiscountPercent + "%)" : ""),
                DesignSystem.PremiumGold);
            SectionTitle("Distribuer au compte local");
            ButtonRow(
                Btn("+100 étoiles", () => GrantCurrency(100, 0)),
                Btn("+500 étoiles", () => GrantCurrency(500, 0)),
                Btn("+1000 étoiles", () => GrantCurrency(1000, 0)));
            ButtonRow(
                Btn("+100 cadeaux", () => GrantCurrency(0, 100)),
                Btn("+500 cadeaux", () => GrantCurrency(0, 500)),
                Btn("+1000 cadeaux", () => GrantCurrency(0, 1000)));
            SectionTitle("Prix & récompenses (réglages)");
            StepperRow("Prix skin 1 (étoiles)",
                cfg.SkinPrice1Override < 0 ? "catalogue" : cfg.SkinPrice1Override.ToString(), step =>
                {
                    int current = cfg.SkinPrice1Override < 0 ? 400 : cfg.SkinPrice1Override;
                    cfg.SkinPrice1Override = Mathf.Max(0, current + step * 25);
                    AdminStore.Save();
                    AdminStore.Audit("skin_price", "Skin 1 = " + cfg.SkinPrice1Override + " étoiles");
                    RebuildTab();
                });
            StepperRow("Prix skin 2 (étoiles)",
                cfg.SkinPrice2Override < 0 ? "catalogue" : cfg.SkinPrice2Override.ToString(), step =>
                {
                    int current = cfg.SkinPrice2Override < 0 ? 1000 : cfg.SkinPrice2Override;
                    cfg.SkinPrice2Override = Mathf.Max(0, current + step * 25);
                    AdminStore.Save();
                    AdminStore.Audit("skin_price", "Skin 2 = " + cfg.SkinPrice2Override + " étoiles");
                    RebuildTab();
                });
            StepperRow("Récompenses globales x", cfg.GlobalRewardMultiplier.ToString("0.0"), step =>
            {
                cfg.GlobalRewardMultiplier = Mathf.Clamp(cfg.GlobalRewardMultiplier + step * 0.5f, 0f, 5f);
                AdminStore.Save();
                AdminStore.Audit("global_reward", "x" + cfg.GlobalRewardMultiplier.ToString("0.0"));
                RebuildTab();
            });
            StepperRow("Pub récompensée +25 étoiles : limite/jour (0 = off)",
                cfg.RewardedAdDailyLimit.ToString(), step =>
                {
                    cfg.RewardedAdDailyLimit = Mathf.Clamp(cfg.RewardedAdDailyLimit + step, 0, 20);
                    AdminStore.Save();
                    AdminStore.Audit("rewarded_ad_limit", cfg.RewardedAdDailyLimit + "/jour (AdMob réel + UMP, repli TEST dev)");
                    RebuildTab();
                });
            SectionTitle("Offre promotionnelle (réglage, pas de store)");
            ButtonRow(Btn("Offre : " + (string.IsNullOrEmpty(cfg.ActiveOfferName) ? "aucune" : cfg.ActiveOfferName)
                + "  (changer)", () =>
            {
                string[] offers = { "", "Noël", "Week-end", "Lancement Premium" };
                int index = Array.IndexOf(offers, cfg.ActiveOfferName);
                cfg.ActiveOfferName = offers[(index + 1) % offers.Length];
                AdminStore.Save();
                AdminStore.Audit("offer", "Offre = " + (string.IsNullOrEmpty(cfg.ActiveOfferName) ? "aucune" : cfg.ActiveOfferName));
                RebuildTab();
            }));
            StepperRow("Remise offre %", cfg.OfferDiscountPercent + "%", step =>
            {
                cfg.OfferDiscountPercent = Mathf.Clamp(cfg.OfferDiscountPercent + step * 5, 0, 90);
                AdminStore.Save();
                AdminStore.Audit("offer_discount", cfg.OfferDiscountPercent + "%");
                RebuildTab();
            });

            SectionTitle("Rapport (simulation TEST)");
            int premiumCount = 0, spentCents = 0, purchases = 0;
            foreach (UserAccount u in AdminStore.Auth.Users)
            {
                if (u.IsPremium) premiumCount++;
                spentCents += u.TotalSpentCents;
                purchases += u.PurchaseCount;
            }
            InfoCard("Indicateurs simulés",
                "Comptes (local + TEST) : " + AdminStore.Auth.Users.Count + "\n"
                + "Premium actifs (TEST) : " + premiumCount + "\n"
                + "Achats simulés : " + purchases + " · Revenu simulé : "
                + (spentCents / 100f).ToString("0.00") + " €\n"
                + "Aucun revenu réel : aucun store n'est branché.",
                DesignSystem.ElectricCyan);
        }

        private void GrantCurrency(int stars, int gifts)
        {
            if (stars > 0) EconomyManager.Instance.AddStars(stars);
            if (gifts > 0) EconomyManager.Instance.AddGifts(gifts);
            AdminStore.Data.Economy.TotalStarsGrantedByOwner += stars;
            AdminStore.Data.Economy.TotalGiftsGrantedByOwner += gifts;
            AdminStore.Save();
            AdminStore.Audit("grant_currency", "+" + stars + " étoiles, +" + gifts + " cadeaux (compte local)");
            RefreshLocalPlayerMirror();
            SetStatus("Crédité : +" + stars + " étoiles, +" + gifts + " cadeaux (local).");
            RebuildTab();
        }

        // ================= onglet Abonnements =================

        private void BuildSubscriptionsTab()
        {
            LocalSimulatedSubscriptionService subs = AdminStore.Subscriptions;
            SubscriptionState state = subs.State;
            PremiumEntitlements ent = subs.Entitlements;

            InfoCard("Abonnement du compte local — SIMULATION TEST",
                "Aucun paiement réel, aucune vérification serveur.\n"
                + "Google Play Billing : non branché (stub).\n"
                + "StoreKit Sandbox : non branché (stub).\n"
                + "Droits Premium ci-dessous = droits de test sur cet appareil.",
                DesignSystem.CoralRed);

            string planName = state.Plan == SubscriptionPlanId.None
                ? "aucune" : SubscriptionCatalog.Get(state.Plan).DisplayNameFr;
            string periodEnd = state.CurrentPeriodEndUtcTicks == 0
                ? (state.Plan == SubscriptionPlanId.None ? "—" : "sans fin (TEST)")
                : new DateTime(state.CurrentPeriodEndUtcTicks, DateTimeKind.Utc)
                    .ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            InfoCard("État actuel" + (ent.IsPremium ? " — PREMIUM TEST ACTIF" : ""),
                "Formule : " + planName + "\n"
                + "Statut : " + state.StatusEnum + " · Source : "
                + (string.IsNullOrEmpty(state.Source) ? "—" : state.Source)
                + (state.IsTest ? " (TEST)" : "") + "\n"
                + "Fin de période : " + periodEnd + "\n"
                + "Renouvellement auto : " + (state.AutoRenew ? "oui" : "non")
                + " · Renouvellements : " + state.RenewalCount + "\n"
                + "Transaction : " + (string.IsNullOrEmpty(state.TransactionId) ? "—" : state.TransactionId),
                ent.IsPremium ? DesignSystem.SuccessGreen : DesignSystem.ElectricCyan);

            SectionTitle("Avantages Premium");
            foreach (string perk in SubscriptionCatalog.PremiumPerksFr)
                RowLabel("•  " + perk, 36, DesignSystem.SoftWhite, 52f);

            SectionTitle("Formules (simulation TEST)");
            foreach (SubscriptionPlan plan in SubscriptionCatalog.Plans)
            {
                SubscriptionPlan p = plan;
                InfoCard(p.DisplayNameFr + (p.TestOnly ? "  [TEST OWNER]" : ""),
                    p.PriceLabelFr + " · Produit futur : " + p.ProductId
                    + (p.TrialDays > 0 ? "\nEssai simulé : " + p.TrialDays + " jours" : ""),
                    DesignSystem.PremiumGold);
                if (p.TrialDays > 0)
                    ButtonRow(
                        Btn("Essai TEST", () => SubAction(subs.Subscribe(p.Id, true), "sim_trial")),
                        Btn("S'abonner TEST", () => SubAction(subs.Subscribe(p.Id, false), "sim_subscribe")));
                else
                    ButtonRow(Btn("Activer TEST", () => SubAction(subs.Subscribe(p.Id, false), "sim_subscribe")));
            }

            SectionTitle("Simulations du cycle de vie (TEST isolées)");
            ButtonRow(
                Btn("Renouvellement", () => SubAction(subs.SimulateRenewal(), "sim_renewal")),
                Btn("Annulation", () => SubAction(subs.Cancel(), "sim_cancel")));
            ButtonRow(
                Btn("Échec paiement (grâce)", () => SubAction(subs.SimulatePaymentFailure(), "sim_grace")),
                Btn("Expiration", () => SubAction(subs.SimulateExpiration(), "sim_expiration")));
            ButtonRow(
                Btn("Restauration", () => SubAction(subs.Restore(), "sim_restore")),
                Btn("Remboursement", () => SubAction(subs.SimulateRefund(), "sim_refund")));
            ButtonRow(Btn("Effacer la simulation (retour gratuit)", () =>
            {
                subs.ClearSimulation();
                AdminStore.RevertPremiumTestGrants();
                AdminStore.Audit("sim_cleared", "Simulation d'abonnement effacée.");
                RefreshLocalPlayerMirror();
                SetStatus("Simulation effacée : compte local gratuit.");
                RebuildTab();
            }));

            SectionTitle("Historique (TEST)");
            List<SubscriptionEvent> history = state.History;
            if (history.Count == 0) RowLabel("Aucun événement.", 36, DesignSystem.MutedBlue);
            for (int i = history.Count - 1; i >= 0 && i >= history.Count - 15; i--)
            {
                SubscriptionEvent e = history[i];
                RowLabel(new DateTime(e.UtcTicks, DateTimeKind.Utc).ToLocalTime()
                    .ToString("MM-dd HH:mm") + "  " + e.Kind + " — " + e.Detail,
                    32, DesignSystem.MutedBlue, 76f);
            }
        }

        private void SubAction(BillingResult result, string auditAction)
        {
            // Droits effectifs en jeu : Premium TEST débloque réellement le
            // compte local ; perte de Premium retire uniquement ces grants.
            if (PremiumAccess.IsPremium) AdminStore.ApplyPremiumTestGrants();
            else AdminStore.RevertPremiumTestGrants();
            AdminStore.Audit(auditAction, result.Message);
            RefreshLocalPlayerMirror();
            SetStatus(result.Message);
            RebuildTab();
        }

        // ================= onglet Radio =================

        private void BuildRadioTab()
        {
            InfoCard("Radio FROST RUN — catalogue OWNER",
                "Musiques originales synthétisées, aucune licence tierce.\n"
                + "Active/désactive chaque station, règle prix et accès.\n"
                + "Achat joueur = SIMULATION TEST tant que le billing store\n"
                + "n'est pas branché (aucun paiement réel).",
                DesignSystem.ElectricCyan);
            foreach (RadioStation station in RadioCatalog.Stations)
            {
                RadioStation s = station;
                RadioStationOverride o = AdminStore.Data.RadioStations
                    .Find(r => r.StationId == s.Id);
                if (o == null)
                {
                    o = new RadioStationOverride { StationId = s.Id };
                    AdminStore.Data.RadioStations.Add(o);
                }
                RadioStationOverride ov = o;
                int price = ov.PriceCents >= 0 ? ov.PriceCents : s.PriceCents;
                RadioAccess access = ov.Access >= 0
                    ? (RadioAccess)ov.Access : s.Access;
                SectionTitle(s.NameFr + " — " + s.StyleFr);
                ToggleRow("Station activée", ov.Enabled, v =>
                {
                    ov.Enabled = v;
                    AdminStore.Save();
                    AdminStore.Audit("radio_station_enabled",
                        s.Id + " -> " + (v ? "activée" : "désactivée"));
                    RebuildTab();
                });
                StepperRow("Prix (centimes)", price.ToString(), step =>
                {
                    int next = Mathf.Clamp(price + step * 50, 0, 999);
                    ov.PriceCents = next;
                    AdminStore.Save();
                    AdminStore.Audit("radio_station_price",
                        s.Id + " -> " + next + " centimes");
                    RebuildTab();
                });
                ButtonRow(Btn("Accès : " + access + "  (changer)", () =>
                {
                    ov.Access = ((int)access + 1) % 4;
                    AdminStore.Save();
                    AdminStore.Audit("radio_station_access",
                        s.Id + " -> " + (RadioAccess)ov.Access);
                    RebuildTab();
                }));
            }
            InfoCard("Accès",
                "Free = gratuit · ClubOrPurchase = Club ELARUSH ou achat ·\n"
                + "ClubOnly = Club uniquement · PurchaseOnly = achat uniquement.",
                DesignSystem.PremiumGold);
        }

        // ================= onglet Réglages =================

        private void BuildSettingsTab()
        {
            SectionTitle("MODE TEST OWNER");
            InfoCard("Premium complet sans paiement réel",
                "Active le Premium TEST à vie, débloque personnages, skins\n"
                + "et circuits sur cet appareil, badge MODE TEST visible en jeu.\n"
                + "Jamais confondu avec la production : tout est étiqueté TEST.",
                DesignSystem.CoralRed);
            ToggleRow("Mode TEST OWNER", AdminStore.Data.TestModeEnabled, v => SetTestMode(v));

            SectionTitle("Sécurité");
            ButtonRow(Btn("Changer le code OWNER", () =>
            {
                _dashboardScreen.SetActive(false);
                _unlocked = false;
                if (_pinScreen == null) BuildPinScreen();
                _pinBuffer = "";
                _pinFirstEntry = null;
                _pinChangeMode = true;
                _pinOldVerified = false;
                _pinScreen.SetActive(true);
                UpdatePinUi();
                RefreshChrome();
            }));
            ButtonRow(Btn("Verrouiller maintenant", LockDashboard));
            RowLabel("Code stocké hashé (PBKDF2 salé) sur l'appareil. "
                + "5 échecs = verrouillage 60 s. Fermer = reverrouiller.",
                34, DesignSystem.MutedBlue, 110f);

            SectionTitle("Limites exactes");
            InfoCard("Ce qui exige un serveur / les stores",
                "• Comptes joueurs réels, rôles et suspensions appliqués.\n"
                + "• Paiements Google Play / App Store + vérification de reçus.\n"
                + "• Renouvellements, remboursements et grâce réels (notifications store).\n"
                + "• Économie et progression synchronisées entre appareils.\n"
                + "Détail complet : docs/OWNER_ADMIN.md",
                DesignSystem.ElectricCyan);

            SectionTitle("Journal d'audit local");
            List<AuditEntry> audit = AdminStore.Data.Audit;
            if (audit.Count == 0) RowLabel("Aucune action journalisée.", 36, DesignSystem.MutedBlue);
            for (int i = audit.Count - 1; i >= 0 && i >= audit.Count - 30; i--)
                RowLabel(audit[i].WhenLocal + "  " + audit[i].Action + " — " + audit[i].Detail,
                    32, DesignSystem.MutedBlue, 76f);
        }

        private void SetTestMode(bool enabled)
        {
            AdminStore.Data.TestModeEnabled = enabled;
            if (enabled)
            {
                AdminStore.Subscriptions.GrantOwnerTestPremium();
                AdminStore.ApplyPremiumTestGrants();
                foreach (HeroOverride o in AdminStore.Data.Heroes) o.ForceUnlocked = true;
                foreach (TrackOverride o in AdminStore.Data.Tracks) o.ForceUnlocked = true;
                AdminStore.Save();
                AdminStore.Audit("test_mode_on", "MODE TEST OWNER activé (Premium TEST, tout débloqué).");
                SetStatus("MODE TEST activé : Premium complet TEST, tout débloqué.");
            }
            else
            {
                AdminStore.Subscriptions.ClearSimulation();
                AdminStore.RevertPremiumTestGrants();
                foreach (HeroOverride o in AdminStore.Data.Heroes) o.ForceUnlocked = false;
                foreach (TrackOverride o in AdminStore.Data.Tracks) o.ForceUnlocked = false;
                AdminStore.Save();
                AdminStore.Audit("test_mode_off", "MODE TEST OWNER désactivé, grants TEST retirés.");
                SetStatus("MODE TEST désactivé : retour au compte gratuit local.");
            }
            RefreshLocalPlayerMirror();
            RefreshChrome();
            RebuildTab();
        }
    }
}
