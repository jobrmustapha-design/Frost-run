using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PereNoelDash
{
    /// <summary>
    /// Garde des simulations TEST gratuites (revue économie P0-2, durcie
    /// V4 agent 6) : achats Club/Pass/Starter/RemoveAds simulés, stations
    /// radio TEST et repli pub simulation +25 ne sont actifs qu'en
    /// environnement DEV (éditeur, build de développement ou symbole
    /// FROST_DEV — voir EnvironmentConfig). Dans un build STAGING, les
    /// achats passent par la sandbox du store ; dans un build store
    /// PRODUCTION, aucun grant gratuit : les boutons TEST refusent
    /// proprement et seule la vraie pub AdMob crédite.
    ///
    /// Durcissement V4 : les arguments QA (-qa31/-playtest/-qa-capture)
    /// n'activent plus rien dans un player Android/iOS. Avant, un build
    /// release lancé avec -qa31 aurait activé les grants TEST. Le player
    /// QA automatisé est un build Linux/éditeur : il reste couvert.
    /// Le dashboard OWNER est fermé en PRODUCTION
    /// (EnvironmentConfig.OwnerToolsAllowed : DEV/STAGING uniquement,
    /// PIN en plus dans ces environnements).
    /// </summary>
    public static class DevTools
    {
        private static bool? _qaFlag;

        /// <summary>Masque la pastille « TEST ACHATS » (captures DEV).</summary>
        public static bool SuppressPurchaseChip;

        public static bool Enabled
        {
            get
            {
                // Environnement explicite : DEV = TEST autorisés,
                // STAGING/PRODUCTION = jamais de grant gratuit, quels
                // que soient les arguments de lancement.
                if (EnvironmentConfig.AllowsTestGrants) return true;
                if (EnvironmentConfig.IsStaging ||
                    EnvironmentConfig.IsProduction)
                {
#if UNITY_ANDROID || UNITY_IOS
                    return false;
#else
                    // Player QA desktop (Linux/éditeur) en release :
                    // les directeurs QA testent aussi les simulations
                    // TEST. Jamais atteignable dans un build store
                    // Android/iOS (branche ci-dessus).
                    return HasQaArgument();
#endif
                }
                return false;
            }
        }

        private static bool HasQaArgument()
        {
            if (_qaFlag == null)
            {
                _qaFlag = false;
                foreach (string arg in
                    System.Environment.GetCommandLineArgs())
                    if (arg == "-qa31" || arg == "-playtest" ||
                        arg == "-qa-capture")
                        _qaFlag = true;
            }
            return _qaFlag.Value;
        }
    }

    /// <summary>
    /// Panneau d'achats TEST autonome (correctif DEV/STAGING, agent 1) :
    /// permet à Mustapha de tester sur le Redmi, en build DEV
    /// (FROST_DEV) uniquement, tout le cycle d'achat simulé sans PIN
    /// OWNER et sans passer par la boutique : Club mensuel (avec/sans
    /// essai), Season Pass, Lifetime, confirmation/annulation d'achat,
    /// annulation du renouvellement, renouvellement simulé, expiration
    /// forcée, remboursement, restauration et reset des droits TEST.
    /// L'état affiché inclut Elaphe/Arsalan et VIP Paris/New York
    /// (le Pass ne les inclut pas, Club/Lifetime oui).
    ///
    /// Accès : pastille « TEST ACHATS » bas-droite, toujours visible en
    /// DEV. Jamais créé en STAGING (sandbox store) ni en PRODUCTION :
    /// le bootstrap et Awake revérifient DevTools.Enabled, et le
    /// service refuse de toute façon la simulation hors DEV (gate
    /// compilé dans LocalSimulatedSubscriptionService). Aucun paiement
    /// réel : tout est étiqueté « TEST — aucun paiement réel ».
    /// UI brute UnityEngine.UI, sans dépendance UIManager/UiFactory,
    /// pour rester autonome et compilable dans les tests logiques.
    /// </summary>
    public class DevPurchaseTestPanel : MonoBehaviour
    {
        private static DevPurchaseTestPanel _instance;

        private GameObject _chip;
        private GameObject _panel;
        private Text _status;
        private Text _pendingLabel;
        private Text _resultLabel;
        private Button _confirmButton;
        private Button _cancelPurchaseButton;
        private string _pendingToken;
        private Font _font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // DEV uniquement : en STAGING/PRODUCTION, aucun overlay,
            // aucune pastille (et le service refuserait la simulation).
            if (!DevTools.Enabled) return;
            if (_instance != null) return;
            GameObject go = new GameObject("DevPurchaseTestPanel");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DevPurchaseTestPanel>();
        }

        private void Awake()
        {
            if (!DevTools.Enabled)
            {
                Destroy(gameObject);
                return;
            }
            _font = LoadFont();
            BuildCanvas();
        }

        private void Update()
        {
            if (_chip != null)
            {
                bool show = !DevTools.SuppressPurchaseChip
                    && (_panel == null || !_panel.activeSelf);
                if (_chip.activeSelf != show) _chip.SetActive(show);
            }
        }

        private static Font LoadFont()
        {
            try
            {
                Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (f != null) return f;
            }
            catch { }
            try { return Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            catch { return null; }
        }

        private LocalSimulatedSubscriptionService Service
        {
            get
            {
                // Lié par AdminStore dès le boot DEV (dashboard OWNER /
                // boutique) ; résolution paresseuse à chaque action.
                return PremiumAccess.Service
                    as LocalSimulatedSubscriptionService;
            }
        }

        // ---------------- construction UI ----------------

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("DevPurchaseCanvas",
                typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600; // au-dessus UI joueur (100) et OWNER (500)
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }

            // Pastille d'accès haut-gauche, sous les compteurs : ne
            // recouvre ni JOUER, ni la navigation, ni les statistiques
            // (capture QA 720x1280 : l'ancien bas-droite masquait JOUER
            // et le libellé se repliait et se tronquait).
            _chip = MakeButton(canvasGo.transform, "TestAchatsChip",
                "TEST ACHATS", new Color(0.72f, 0.12f, 0.12f, 0.92f),
                Color.white, 26, OpenPanel);
            RectTransform chipRect = _chip.GetComponent<RectTransform>();
            chipRect.anchorMin = chipRect.anchorMax = new Vector2(0f, 1f);
            chipRect.pivot = new Vector2(0f, 1f);
            chipRect.anchoredPosition = new Vector2(16f, -176f);
            chipRect.sizeDelta = new Vector2(260f, 84f);

            BuildPanel(canvasGo.transform);
            _panel.SetActive(false);
        }

        private void BuildPanel(Transform parent)
        {
            _panel = new GameObject("DevPurchasePanel",
                typeof(RectTransform), typeof(Image));
            _panel.transform.SetParent(parent, false);
            RectTransform root = _panel.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            _panel.GetComponent<Image>().color =
                new Color(0.02f, 0.04f, 0.10f, 0.96f);

            float y = -36f;
            MakeLabel(_panel.transform, "Title",
                "TEST — aucun paiement réel", 52, FontStyle.Bold,
                new Color(1f, 0.45f, 0.40f), y, 76f);
            y -= 76f;
            MakeLabel(_panel.transform, "Subtitle",
                "Achats simulés DEV (FROST_DEV) · STAGING = sandbox store · PROD = rien",
                28, FontStyle.Normal, Color.white, y, 44f);
            y -= 52f;
            _status = MakeLabel(_panel.transform, "Status", "", 32,
                FontStyle.Normal, new Color(0.75f, 0.90f, 1f), y, 196f);
            _status.alignment = TextAnchor.UpperLeft;
            y -= 204f;
            _pendingLabel = MakeLabel(_panel.transform, "Pending",
                "Choisis une offre : rien n'est activé avant confirmation.",
                30, FontStyle.Italic, new Color(1f, 0.85f, 0.45f), y, 150f);
            _pendingLabel.alignment = TextAnchor.UpperLeft;
            y -= 158f;

            // Deux colonnes d'actions, zones tactiles >= 96 px (réf. 1080).
            string[] left =
            {
                "Club mensuel TEST\n(essai 7 jours)",
                "Season Pass 30 j TEST",
                "CONFIRMER l'achat TEST",
                "Annuler le\nrenouvellement",
                "Expiration forcée",
                "Restaurer les\nachats TEST",
                "Reset droits TEST\n(+ oublier l'achat)",
            };
            string[] right =
            {
                "Club mensuel TEST\n(sans essai)",
                "Lifetime TEST\n(à vie)",
                "Annuler l'achat\n(sans confirmer)",
                "Renouveler\n(simuler)",
                "Remboursement TEST\n(retrait immédiat)",
                "Reset droits TEST\n(restauration possible)",
                "FERMER",
            };
            Action[] leftActions =
            {
                () => Begin(SubscriptionPlanId.PremiumMonthly, true),
                () => Begin(SubscriptionPlanId.SeasonPass, false),
                ConfirmPending,
                () => Act(s => s.Cancel()),
                () => Act(s => s.SimulateExpiration()),
                () => Act(s => s.Restore()),
                () => Act(s => s.ResetTestEntitlements(clearStoreLedger: true)),
            };
            Action[] rightActions =
            {
                () => Begin(SubscriptionPlanId.PremiumMonthly, false),
                () => Begin(SubscriptionPlanId.PremiumLifetime, false),
                CancelPending,
                () => Act(s => s.SimulateRenewal()),
                () => Act(s => s.SimulateRefund()),
                () => Act(s => s.ResetTestEntitlements(clearStoreLedger: false)),
                ClosePanel,
            };
            for (int i = 0; i < left.Length; i++)
            {
                float rowY = y - i * 112f;
                GameObject l = MakeButton(_panel.transform, "BtnL" + i,
                    left[i], new Color(0.10f, 0.28f, 0.55f, 1f),
                    Color.white, 31, leftActions[i]);
                Place(l, 0.25f, rowY);
                GameObject r = MakeButton(_panel.transform, "BtnR" + i,
                    right[i], new Color(0.16f, 0.16f, 0.20f, 1f),
                    Color.white, 31, rightActions[i]);
                Place(r, 0.75f, rowY);
                if (i == 2)
                {
                    _confirmButton = l.GetComponent<Button>();
                    _cancelPurchaseButton = r.GetComponent<Button>();
                }
            }
            y -= left.Length * 112f + 16f;
            _resultLabel = MakeLabel(_panel.transform, "Result", "", 30,
                FontStyle.Normal, new Color(0.65f, 1f, 0.70f), y, 150f);
            _resultLabel.alignment = TextAnchor.UpperLeft;
        }

        private static void Place(GameObject go, float anchorX, float topY)
        {
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(anchorX, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, topY);
            rect.sizeDelta = new Vector2(500f, 100f);
        }

        private Text MakeLabel(Transform parent, string name, string text,
            int size, FontStyle style, Color color, float topY, float height)
        {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, topY);
            rect.sizeDelta = new Vector2(1020f, height);
            Text label = go.GetComponent<Text>();
            label.text = text;
            label.font = _font;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAnchor.UpperCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        private GameObject MakeButton(Transform parent, string name,
            string text, Color bg, Color fg, int size, Action onClick)
        {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bg;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(() => { if (onClick != null) onClick(); });
            GameObject labelGo = new GameObject("Label",
                typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            RectTransform rect = labelGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10f, 4f);
            rect.offsetMax = new Vector2(-10f, -4f);
            Text label = labelGo.GetComponent<Text>();
            label.text = text;
            label.font = _font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.color = fg;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.raycastTarget = false;
            return go;
        }

        // ---------------- actions ----------------

        private void OpenPanel()
        {
            if (!DevTools.Enabled) return;
            _panel.SetActive(true);
            RefreshStatus(null);
        }

        private void ClosePanel()
        {
            // Fermer abandonne une confirmation en attente : aucun achat.
            CancelPending(silent: true);
            _panel.SetActive(false);
        }

        private void Begin(SubscriptionPlanId plan, bool withTrial)
        {
            LocalSimulatedSubscriptionService svc = Service;
            if (svc == null) { RefreshStatus(ServiceMissing); return; }
            PurchaseConfirmation pending = svc.BeginPurchase(plan, withTrial);
            if (pending == null)
            {
                _pendingToken = null;
                RefreshStatus("Offre refusée (simulation DEV uniquement).");
                return;
            }
            _pendingToken = pending.Token;
            _pendingLabel.text = "À confirmer : " + pending.SummaryFr;
            RefreshStatus("Achat TEST en attente de confirmation — aucun droit activé.");
        }

        private void ConfirmPending()
        {
            if (_pendingToken == null)
            {
                RefreshStatus("Aucun achat en attente : choisis d'abord une offre.");
                return;
            }
            string token = _pendingToken;
            _pendingToken = null;
            Act(s => s.ConfirmPurchase(token, userConfirmed: true));
            _pendingLabel.text =
                "Choisis une offre : rien n'est activé avant confirmation.";
        }

        private void CancelPending() { CancelPending(silent: false); }

        private void CancelPending(bool silent)
        {
            LocalSimulatedSubscriptionService svc = Service;
            if (svc != null) svc.CancelPendingPurchase();
            bool had = _pendingToken != null;
            _pendingToken = null;
            if (_pendingLabel != null)
                _pendingLabel.text =
                    "Choisis une offre : rien n'est activé avant confirmation.";
            if (!silent)
                RefreshStatus(had
                    ? "Achat TEST annulé avant confirmation : aucun droit, aucun débit."
                    : "Aucun achat en attente à annuler.");
        }

        private const string ServiceMissing =
            "Service d'abonnement non lié : ouvre une fois la boutique ou le dashboard OWNER, puis reviens ici.";

        private void Act(Func<LocalSimulatedSubscriptionService, BillingResult> action)
        {
            LocalSimulatedSubscriptionService svc = Service;
            if (svc == null) { RefreshStatus(ServiceMissing); return; }
            BillingResult result = action(svc);
            RefreshStatus(result != null ? result.Message : "");
        }

        private void RefreshStatus(string result)
        {
            if (_confirmButton != null)
                _confirmButton.interactable = _pendingToken != null;
            if (_cancelPurchaseButton != null)
                _cancelPurchaseButton.interactable = _pendingToken != null;
            if (result != null && _resultLabel != null)
                _resultLabel.text = result;
            if (_status == null) return;
            LocalSimulatedSubscriptionService svc = Service;
            if (svc == null)
            {
                _status.text = ServiceMissing;
                return;
            }
            SubscriptionState state = svc.State;
            PremiumEntitlements ent = svc.Entitlements;
            SubscriptionPlan plan = SubscriptionCatalog.Get(state.Plan);
            string end = state.CurrentPeriodEndUtcTicks > 0
                ? new DateTime(state.CurrentPeriodEndUtcTicks,
                    DateTimeKind.Utc).ToString("dd/MM/yyyy HH:mm") + " UTC"
                : "sans fin";
            _status.text =
                "État : " + (plan != null ? plan.DisplayNameFr : "aucune offre")
                + " · " + state.StatusEnum
                + (state.IsTest ? " · TEST" : "")
                + "\nFin de période : " + end
                + " · renouvellement auto : " + OuiNon(state.AutoRenew)
                + "\nElaphe + Arsalan (MYTHIQUES) : " + OuiNon(ent.MythicHeroesUnlocked)
                + " · VIP Paris/New York : " + OuiNon(ent.VipTracksUnlocked)
                + "\nTenues + sans-pub : " + OuiNon(ent.AllSkinsUnlocked)
                + " · piste saison premium : " + OuiNon(ent.SeasonPremiumTrack)
                + " · x2 étoiles : " + OuiNon(ent.RewardMultiplier > 1f);
        }

        private static string OuiNon(bool value) { return value ? "OUI" : "non"; }
    }
}
