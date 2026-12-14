using UnityEngine;
using UnityEngine.UI;

namespace PereNoelDash
{
    /// <summary>
    /// Réglage joueur « Fluidité » Auto / 60 / 90 / 120 + overlay FPS,
    /// en panneau autonome auto-bootstrapé.
    ///
    /// Pourquoi pas dans UIManager.BuildSettingsScreen : cet écran est
    /// en cours de refonte responsive/typographie par une autre équipe
    /// et sa carte est déjà pleine. Ce panneau s'affiche uniquement
    /// quand l'état de jeu est Settings, en barre basse sous la carte
    /// (référence 1080×1920 : carte jusqu'à ~380 px du bas, version
    /// à 260, barre à 24–174), sans toucher à UIManager. Le jour où
    /// l'écran Paramètres est stabilisé, brancher les mêmes boutons
    /// sur FrameRateManager.SetMode/SetOverlay et supprimer ce fichier.
    ///
    /// Les cadences supérieures à l'écran sont grisées/désactivées ;
    /// la ligne d'info affiche le taux détecté et la cible effective
    /// (ex. choix 120 sur écran 90 Hz → cible 90).
    /// </summary>
    public class FrameRateSettingsPanel : MonoBehaviour
    {
        private static FrameRateSettingsPanel _instance;

        private GameObject _root;
        private Text _infoText;
        private Text _titleText;
        private Text _overlayButtonText;
        private readonly Button[] _modeButtons = new Button[4];
        private readonly Image[] _modeImages = new Image[4];
        private readonly int[] _modes = { 0, 60, 90, 120 };
        private float _pollTimer;
        private bool _visible;

        private static readonly Color SelectedBg =
            new Color(0.10f, 0.75f, 0.95f, 1f);   // cyan électrique
        private static readonly Color IdleBg =
            new Color(0.05f, 0.12f, 0.28f, 0.95f); // bleu nuit
        private static readonly Color DisabledBg =
            new Color(0.10f, 0.13f, 0.20f, 0.55f);
        private static readonly Color SelectedText =
            new Color(0.03f, 0.07f, 0.16f, 1f);
        private static readonly Color IdleText =
            new Color(0.75f, 0.85f, 1f, 1f);
        private static readonly Color DisabledText =
            new Color(0.45f, 0.50f, 0.60f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (_instance != null) return;
            var go = new GameObject("FrameRateSettingsPanel");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<FrameRateSettingsPanel>();
        }

        private void Awake()
        {
            _instance = this;
            Build();
            _root.SetActive(false);
            FrameRateManager.OnChanged += Refresh;
        }

        private void OnDestroy()
        {
            FrameRateManager.OnChanged -= Refresh;
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer > 0f) return;
            _pollTimer = 0.25f;
            GameManager gm = GameManager.Instance;
            bool show = gm != null && gm.State == GameState.Settings;
            if (show == _visible) return;
            _visible = show;
            _root.SetActive(show);
            if (show) Refresh();
        }

        private void Refresh()
        {
            if (_root == null) return;
            bool french = Localization.IsFrench;
            _titleText.text = french ? "Fluidité" : "Smoothness";
            for (int i = 0; i < _modes.Length; i++)
            {
                int mode = _modes[i];
                bool supported = mode == 0 ||
                    FrameRatePolicy.IsSupported(mode,
                        FrameRateManager.MaxDisplayHz);
                bool selected = FrameRateManager.Mode == mode;
                _modeButtons[i].interactable = supported;
                _modeImages[i].color = !supported ? DisabledBg
                    : selected ? SelectedBg : IdleBg;
                Text label = _modeButtons[i].GetComponentInChildren<Text>();
                if (label != null)
                    label.color = !supported ? DisabledText
                        : selected ? SelectedText : IdleText;
            }
            _overlayButtonText.text = "FPS " +
                (FrameRateManager.OverlayEnabled ? "ON" : "OFF");
            _infoText.text = (french ? "Écran " : "Display ") +
                FrameRateManager.MaxDisplayHz.ToString("F0") + " Hz · " +
                (french ? "cible " : "target ") +
                FrameRateManager.TargetFps + " Hz";
        }

        // ============================================================
        // Construction (uGUI brut, aucune dépendance à UiFactory)
        // ============================================================

        private void Build()
        {
            _root = new GameObject("FrameRateSettingsRoot");
            DontDestroyOnLoad(_root);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000; // sous l'overlay FPS (32000)
            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Match-width comme tous les canvas 3.1 (P0-1) : à 0,5 la
            // barre de 940 bordait l'écran sur 1080x2400 (canvas 966).
            scaler.matchWidthOrHeight = 0f;
            _root.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf");

            // Barre basse centrée, 940×150 (alignée sur la carte).
            GameObject bar = Panel(_root.transform, "Bar",
                new Vector2(0.5f, 0f), new Vector2(0f, 99f),
                new Vector2(940f, 150f),
                new Color(0.04f, 0.10f, 0.24f, 0.96f));

            _titleText = Label(bar.transform, "Title", "Fluidité", font,
                40, IdleText, new Vector2(0f, 0.5f),
                new Vector2(170f, 34f), new Vector2(320f, 56f),
                TextAnchor.MiddleLeft);
            _infoText = Label(bar.transform, "Info", "", font,
                32, new Color(0.55f, 0.68f, 0.88f, 1f),
                new Vector2(0f, 0.5f), new Vector2(170f, -34f),
                new Vector2(320f, 48f), TextAnchor.MiddleLeft);

            string[] labels = { "Auto", "60", "90", "120" };
            for (int i = 0; i < _modes.Length; i++)
            {
                int mode = _modes[i];
                Button button = MakeButton(bar.transform,
                    "Mode" + labels[i], labels[i], font,
                    new Vector2(1f, 0.5f),
                    new Vector2(-534f + i * 112f, 0f),
                    new Vector2(100f, 104f),
                    () => FrameRateManager.SetMode(mode));
                _modeButtons[i] = button;
                _modeImages[i] = button.GetComponent<Image>();
            }

            Button overlay = MakeButton(bar.transform, "OverlayToggle",
                "FPS OFF", font, new Vector2(1f, 0.5f),
                new Vector2(-76f, 0f), new Vector2(120f, 104f),
                () => FrameRateManager.SetOverlay(
                    !FrameRateManager.OverlayEnabled));
            _overlayButtonText = overlay.GetComponentInChildren<Text>();
            _overlayButtonText.fontSize = 34;
        }

        private static GameObject Panel(Transform parent, string name,
            Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return go;
        }

        private static Text Label(Transform parent, string name,
            string text, Font font, int fontSize, Color color,
            Vector2 anchor, Vector2 pos, Vector2 size, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var label = go.AddComponent<Text>();
            label.text = text;
            label.font = font;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            return label;
        }

        private static Button MakeButton(Transform parent, string name,
            string text, Font font, Vector2 anchor, Vector2 pos,
            Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = Panel(parent, name, anchor, pos, size, IdleBg);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(onClick);
            Label(go.transform, "Label", text, font, 40, IdleText,
                new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(size.x, size.y), TextAnchor.MiddleCenter);
            return button;
        }
    }
}
