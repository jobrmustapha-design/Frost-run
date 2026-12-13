// =============================================================================
// Père Noël Dash — UiFactory.cs  (expert UX/UI)
// Fabrique d'éléments uGUI 100 % code, aucun package externe, aucun asset requis
// (les sprites arrondis / cercles / dégradés sont générés par Texture2D et mis
// en cache). Police : Resources.Load<Font>("Fonts/Baloo2"), repli Arial intégré.
// Design system : voir DesignSystem dans GameContracts.cs
//   MidnightNavy #101A38 · DeepBlue #192B54 · ElectricCyan #43C8FF
//   PremiumGold #FFC247 · CoralRed #FF4655 · SuccessGreen #37D995
//   SoftWhite #FFF8EC · MutedBlue #8297BE
// Référence de mise en page : portrait 1080x1920 (Canvas Scaler côté UIManager).
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PereNoelDash
{
    // =========================================================================
    // Petits composants d'animation / d'état (attachés par la fabrique)
    // =========================================================================

    /// <summary>Pression animée d'un bouton : enfoncement + rebond élastique.</summary>
    public class UiButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float PressedScale = 0.92f;
        private Vector3 _baseScale = Vector3.one;
        private Coroutine _anim;
        private Button _button;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _button = GetComponent<Button>();
        }

        private bool Interactable => _button == null || _button.interactable;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable) return;
            AnimateTo(_baseScale * PressedScale, 0.07f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!Interactable) return;
            AnimateTo(_baseScale, 0.22f, overshoot: true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            AnimateTo(_baseScale, 0.15f);
        }

        private void AnimateTo(Vector3 target, float duration, bool overshoot = false)
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(ScaleRoutine(target, duration, overshoot));
        }

        private IEnumerator ScaleRoutine(Vector3 target, float duration, bool overshoot)
        {
            Vector3 from = transform.localScale;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float eased = overshoot ? UiFactory.EaseOutBack(k) : UiFactory.EaseOutCubic(k);
                transform.localScale = Vector3.LerpUnclamped(from, target, eased);
                yield return null;
            }
            transform.localScale = target;
            _anim = null;
        }
    }

    /// <summary>Pulsation douce en boucle (bouton JOUER, badge record, pouvoir prêt).</summary>
    public class UiPulse : MonoBehaviour
    {
        public float Amplitude = 0.045f;
        public float Speed = 2.4f;
        private Vector3 _baseScale = Vector3.one;

        private void Awake() => _baseScale = transform.localScale;

        private void Update()
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * Speed) * Amplitude;
            transform.localScale = _baseScale * s;
        }

        private void OnDisable() => transform.localScale = _baseScale;
    }

    /// <summary>Flottement vertical doux (titre, icônes).</summary>
    public class UiFloaty : MonoBehaviour
    {
        public float Amplitude = 10f;
        public float Speed = 1.6f;
        private Vector2 _basePos;
        private RectTransform _rect;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            if (_rect != null) _basePos = _rect.anchoredPosition;
        }

        private void Update()
        {
            if (_rect == null) return;
            _rect.anchoredPosition = _basePos + Vector2.up * (Mathf.Sin(Time.unscaledTime * Speed) * Amplitude);
        }
    }

    /// <summary>Jauge / barre de progression arrondie (remplissage animé).</summary>
    public class UiGauge : MonoBehaviour
    {
        public Image Fill;
        public Text Label;
        private float _displayed;
        private float _target;

        public void Set01(float value, bool instant = false)
        {
            _target = Mathf.Clamp01(value);
            if (instant) _displayed = _target;
            Apply();
        }

        public void SetColor(Color color)
        {
            if (Fill != null) Fill.color = color;
        }

        private void Update()
        {
            if (Mathf.Abs(_displayed - _target) > 0.001f)
            {
                _displayed = Mathf.Lerp(_displayed, _target, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
                Apply();
            }
        }

        private void Apply()
        {
            if (Fill == null) return;
            RectTransform rt = Fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Max(_displayed, 0.0001f), 1f);
            Fill.enabled = _displayed > 0.001f;
        }
    }

    /// <summary>Interrupteur on/off stylé (pastille + curseur animé).</summary>
    public class UiToggle : MonoBehaviour
    {
        public Image Track;
        public RectTransform Knob;
        public Text StateLabel;
        public bool IsOn { get; private set; }
        public Action<bool> OnChanged;
        private Coroutine _anim;

        public void SetOn(bool value, bool notify = false)
        {
            IsOn = value;
            if (Track != null) Track.color = value ? DesignSystem.SuccessGreen : DesignSystem.WithAlpha(DesignSystem.MutedBlue, 0.45f);
            if (StateLabel != null) StateLabel.text = value ? Localization.T("on") : Localization.T("off");
            if (Knob != null)
            {
                if (_anim != null) StopCoroutine(_anim);
                _anim = StartCoroutine(MoveKnob(value ? 34f : -34f));
            }
            if (notify) OnChanged?.Invoke(value);
        }

        private IEnumerator MoveKnob(float targetX)
        {
            Vector2 from = Knob.anchoredPosition;
            Vector2 to = new Vector2(targetX, from.y);
            float t = 0f;
            const float duration = 0.18f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                Knob.anchoredPosition = Vector2.Lerp(from, to, UiFactory.EaseOutCubic(Mathf.Clamp01(t / duration)));
                yield return null;
            }
            Knob.anchoredPosition = to;
            _anim = null;
        }
    }

    /// <summary>Respecte l'encoche / les barres système (safe area).</summary>
    public class UiSafeArea : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
                Apply();
        }

        private void Apply()
        {
            if (_rect == null || Screen.width == 0 || Screen.height == 0) return;
            _lastSafeArea = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            Vector2 min = _lastSafeArea.position;
            Vector2 max = _lastSafeArea.position + _lastSafeArea.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }

    // =========================================================================
    // Fabrique
    // =========================================================================
    public static class UiFactory
    {
        // ------------------------------------------------------------------
        // Police
        // ------------------------------------------------------------------
        private static Font _font;
        private static bool _fontSearched;

        public static Font Font
        {
            get
            {
                if (_fontSearched) return _font;
                _fontSearched = true;
                _font = Resources.Load<Font>("Fonts/Baloo2");
                if (_font == null)
                {
                    // Repli : police intégrée (nom selon version d'Unity).
                    try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { _font = null; }
                    if (_font == null)
                    {
                        try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { _font = null; }
                    }
                }
                return _font;
            }
        }

        // ------------------------------------------------------------------
        // Easings
        // ------------------------------------------------------------------
        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float EaseInCubic(float t) => t * t * t;
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // ------------------------------------------------------------------
        // Sprites générés par code (mis en cache)
        // ------------------------------------------------------------------
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        /// <summary>Rectangle arrondi blanc 9-slice : teinter via Image.color.</summary>
        public static Sprite RoundedSprite(int radius)
        {
            radius = Mathf.Clamp(radius, 2, 96);
            string key = "rounded_" + radius;
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;

            int size = radius * 2 + 8;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance signée à un rectangle arrondi plein cadre (anti-alias 1 px).
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius), 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float alpha = Mathf.Clamp01(0.5f - dist);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SpriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>Cercle blanc plein (boutons ronds, pastilles, avatar).</summary>
        public static Sprite CircleSprite()
        {
            const string key = "circle";
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;
            const int size = 192;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[size * size];
            float center = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dist = Mathf.Sqrt((x + 0.5f - center) * (x + 0.5f - center) + (y + 0.5f - center) * (y + 0.5f - center));
                float alpha = Mathf.Clamp01(center - dist + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SpriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>Anneau blanc (jauge radiale du pouvoir, contours circulaires).</summary>
        public static Sprite RingSprite()
        {
            const string key = "ring";
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[size * size];
            float center = size * 0.5f;
            float outer = center - 2f;
            float inner = outer * 0.80f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dist = Mathf.Sqrt((x + 0.5f - center) * (x + 0.5f - center) + (y + 0.5f - center) * (y + 0.5f - center));
                float alpha = Mathf.Clamp01(outer - dist + 0.5f) * Mathf.Clamp01(dist - inner + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SpriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>Dégradé vertical blanc->transparent (voiles, fonds d'écran).</summary>
        public static Sprite VerticalGradientSprite()
        {
            const string key = "vgradient";
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;
            const int h = 256;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[4 * h];
            for (int y = 0; y < h; y++)
            {
                byte a = (byte)(Mathf.Pow(1f - y / (float)(h - 1), 1.4f) * 255f); // opaque en bas, transparent en haut
                for (int x = 0; x < 4; x++) pixels[y * 4 + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SpriteCache[key] = sprite;
            return sprite;
        }

        // ------------------------------------------------------------------
        // RectTransform helpers
        // ------------------------------------------------------------------
        /// <summary>Crée un enfant UI vide ancré en (anchorX, anchorY), pivot au centre.</summary>
        public static RectTransform Rect(Transform parent, string name, float anchorX, float anchorY,
            float posX, float posY, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(anchorX, anchorY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posX, posY);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        /// <summary>Enfant qui remplit tout le parent (avec marges optionnelles).</summary>
        public static RectTransform Stretch(Transform parent, string name, float margin = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
            return rt;
        }

        public static void SetRect(RectTransform rt, float anchorX, float anchorY, float posX, float posY, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(anchorX, anchorY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posX, posY);
            rt.sizeDelta = new Vector2(width, height);
        }

        // ------------------------------------------------------------------
        // Panels / cartes
        // ------------------------------------------------------------------
        /// <summary>Panel arrondi teinté. Retourne l'Image (le RectTransform = image.rectTransform).</summary>
        public static Image Panel(Transform parent, string name, Color color, int radius = 36)
        {
            RectTransform rt = Stretch(parent, name);
            return PanelOn(rt, color, radius);
        }

        public static Image PanelAt(Transform parent, string name, float anchorX, float anchorY,
            float posX, float posY, float width, float height, Color color, int radius = 36)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            // Rayon >= moitié de la hauteur => sprite 9-slice invisible : on borne.
            int safeRadius = Mathf.Min(radius, Mathf.Max(4, (int)(Mathf.Min(width, height) * 0.5f) - 4));
            return PanelOn(rt, color, safeRadius);
        }

        private static Image PanelOn(RectTransform rt, Color color, int radius)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = RoundedSprite(radius);
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Contour arrondi : panel légèrement plus grand derrière le contenu.</summary>
        public static Image OutlinePanel(Transform parent, string name, Color fill, Color outline, int radius = 36, float thickness = 5f)
        {
            RectTransform rt = Stretch(parent, name);
            Image outer = PanelOn(rt, outline, radius);
            RectTransform inner = Stretch(rt, "Fill", thickness);
            PanelOn(inner, fill, Mathf.Max(8, radius - (int)thickness));
            return outer;
        }

        /// <summary>Voile plein écran (assombrit le 3D derrière les menus).</summary>
        public static Image Dim(Transform parent, float alpha = 0.55f)
        {
            RectTransform rt = Stretch(parent, "Dim");
            var image = rt.gameObject.AddComponent<Image>();
            image.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, alpha);
            image.raycastTarget = true; // bloque les touches vers le gameplay
            return image;
        }

        /// <summary>Dégradé bas d'écran (lisibilité des boutons sur le 3D).</summary>
        public static Image BottomGradient(Transform parent, float height = 900f, float alpha = 0.85f)
        {
            RectTransform rt = Rect(parent, "BottomGradient", 0.5f, 0f, 0f, height * 0.5f, 1080f, height);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = VerticalGradientSprite();
            image.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, alpha);
            image.raycastTarget = false;
            return image;
        }

        public static Image TopGradient(Transform parent, float height = 620f, float alpha = 0.8f)
        {
            RectTransform rt = Rect(parent, "TopGradient", 0.5f, 1f, 0f, -height * 0.5f, 1080f, height);
            rt.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = VerticalGradientSprite();
            image.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, alpha);
            image.raycastTarget = false;
            return image;
        }

        // ------------------------------------------------------------------
        // Texte
        // ------------------------------------------------------------------
        public static Text Label(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = true)
        {
            RectTransform rt = Stretch(parent, name);
            return LabelOn(rt, text, fontSize, color, alignment, bold);
        }

        public static Text LabelAt(Transform parent, string name, string text, int fontSize, Color color,
            float anchorX, float anchorY, float posX, float posY, float width, float height,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = true)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            rt.pivot = new Vector2(anchorX, anchorY); // les appelants positionnent depuis le bord ancré
            return LabelOn(rt, text, fontSize, color, alignment, bold);
        }

        private static Text LabelOn(RectTransform rt, string text, int fontSize, Color color, TextAnchor alignment, bool bold)
        {
            var label = rt.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text ?? string.Empty;
            label.fontSize = fontSize;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.05f;
            label.raycastTarget = false;
            return label;
        }

        public static void AddShadow(Component target, float offsetX = 0f, float offsetY = -4f, float alpha = 0.45f)
        {
            var shadow = target.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(offsetX, offsetY);
            shadow.useGraphicAlpha = true;
        }

        public static void AddOutline(Component target, Color color, float distance = 2.5f)
        {
            var outline = target.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = true;
        }

        // ------------------------------------------------------------------
        // Boutons
        // ------------------------------------------------------------------
        /// <summary>
        /// Bouton premium : fond arrondi, liseré clair en haut (reflet), ombre,
        /// label centré, pression animée. Le label est accessible via
        /// button.GetComponentInChildren&lt;Text&gt;().
        /// </summary>
        public static Button ButtonAt(Transform parent, string name, string label, Color background, Color labelColor,
            float anchorX, float anchorY, float posX, float posY, float width, float height,
            int fontSize, Action onClick, int radius = 40)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            return ButtonOn(rt, label, background, labelColor, fontSize, onClick, radius);
        }

        public static Button ButtonOn(RectTransform rt, string label, Color background, Color labelColor,
            int fontSize, Action onClick, int radius = 40)
        {
            // Ombre portée (décalée, derrière).
            RectTransform shadowRt = Stretch(rt, "Shadow");
            shadowRt.offsetMin = new Vector2(0f, -10f);
            shadowRt.offsetMax = new Vector2(0f, -2f);
            Image shadow = PanelOn(shadowRt, new Color(0f, 0f, 0f, 0.35f), radius);
            shadow.raycastTarget = false;

            Image bg = PanelOn(rt, background, radius);
            bg.raycastTarget = true;

            // Reflet supérieur.
            RectTransform glossRt = Stretch(rt, "Gloss");
            glossRt.anchorMin = new Vector2(0f, 0.55f);
            glossRt.anchorMax = Vector2.one;
            glossRt.offsetMin = new Vector2(10f, 0f);
            glossRt.offsetMax = new Vector2(-10f, -8f);
            Image gloss = PanelOn(glossRt, new Color(1f, 1f, 1f, 0.16f), Mathf.Max(12, radius - 10));
            gloss.raycastTarget = false;

            Text text = Label(rt, "Label", label, fontSize, labelColor);
            text.rectTransform.offsetMin = new Vector2(16f, 4f);
            text.rectTransform.offsetMax = new Vector2(-16f, -2f);
            AddShadow(text, 0f, -3f, 0.35f);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.75f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            rt.gameObject.AddComponent<UiButtonFx>();
            return button;
        }

        /// <summary>Bouton rond à glyphe (pause, réglages, aide, retour…).</summary>
        public static Button IconButtonAt(Transform parent, string name, string glyph, Color background, Color glyphColor,
            float anchorX, float anchorY, float posX, float posY, float diameter, int glyphSize, Action onClick)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, diameter, diameter);

            RectTransform shadowRt = Stretch(rt, "Shadow");
            shadowRt.offsetMin = new Vector2(0f, -8f);
            shadowRt.offsetMax = new Vector2(0f, -2f);
            var shadow = shadowRt.gameObject.AddComponent<Image>();
            shadow.sprite = CircleSprite();
            shadow.color = new Color(0f, 0f, 0f, 0.35f);
            shadow.raycastTarget = false;

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = CircleSprite();
            bg.color = background;
            bg.raycastTarget = true;

            // Liseré intérieur.
            RectTransform ringRt = Stretch(rt, "Ring", 5f);
            var ring = ringRt.gameObject.AddComponent<Image>();
            ring.sprite = RingSprite();
            ring.color = new Color(1f, 1f, 1f, 0.22f);
            ring.raycastTarget = false;

            Text text = Label(rt, "Glyph", glyph, glyphSize, glyphColor);
            AddShadow(text, 0f, -3f, 0.35f);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            rt.gameObject.AddComponent<UiButtonFx>();
            return button;
        }

        /// <summary>Zone tactile invisible (carte héros, chip accueil…).</summary>
        public static Button TapArea(RectTransform rt, Action onClick)
        {
            var image = rt.gameObject.GetComponent<Image>();
            if (image == null) image = rt.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            rt.gameObject.AddComponent<UiButtonFx>().PressedScale = 0.97f;
            return button;
        }

        // ------------------------------------------------------------------
        // Pastilles / badges / jauges
        // ------------------------------------------------------------------
        /// <summary>Pastille de solde (icône + valeur). Retourne le Text de la valeur.</summary>
        public static Text BalancePill(Transform parent, string name, string glyph, Color glyphColor,
            float anchorX, float anchorY, float posX, float posY, float width = 250f, float height = 84f)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            Image bg = PanelOn(rt, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.72f), (int)(height * 0.5f));
            bg.raycastTarget = false;
            RectTransform ringRt = Stretch(rt, "Ring", 3f);
            PanelOn(ringRt, new Color(1f, 1f, 1f, 0.10f), (int)(height * 0.5f));

            Text icon = LabelAt(rt, "Icon", glyph, 52, glyphColor, 0f, 0.5f, 52f, 2f, 84f, height);
            AddShadow(icon, 0f, -3f, 0.4f);
            Text value = LabelAt(rt, "Value", "0", 46, DesignSystem.SoftWhite, 0.5f, 0.5f, 34f, 0f, width - 110f, height,
                TextAnchor.MiddleLeft);
            AddShadow(value, 0f, -3f, 0.4f);
            return value;
        }

        /// <summary>Pastille de solde cadeaux (icône cadeau dessinée en code).</summary>
        public static Text GiftBalancePill(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, float width = 250f, float height = 84f)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            Image bg = PanelOn(rt, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.72f), (int)(height * 0.5f));
            bg.raycastTarget = false;
            RectTransform ringRt = Stretch(rt, "Ring", 3f);
            PanelOn(ringRt, new Color(1f, 1f, 1f, 0.10f), (int)(height * 0.5f));
            GiftIcon(rt, "GiftIcon", DesignSystem.CoralRed, DesignSystem.PremiumGold, 0f, 0.5f, 54f, 0f, 58f);
            Text value = LabelAt(rt, "Value", "0", 46, DesignSystem.SoftWhite, 0.5f, 0.5f, 34f, 0f, width - 110f, height,
                TextAnchor.MiddleLeft);
            AddShadow(value, 0f, -3f, 0.4f);
            return value;
        }

        /// <summary>Petit badge coloré (SAUTE / GLISSE / ESQUIVE, NOUVEAU RECORD…).</summary>
        public static RectTransform Badge(Transform parent, string name, string text, Color background, Color labelColor,
            float anchorX, float anchorY, float posX, float posY, float width, float height, int fontSize = 40)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            RectTransform shadowRt = Stretch(rt, "Shadow");
            shadowRt.offsetMin = new Vector2(0f, -7f);
            shadowRt.offsetMax = new Vector2(0f, -1f);
            PanelOn(shadowRt, new Color(0f, 0f, 0f, 0.32f), (int)(height * 0.5f));
            PanelOn(rt, background, (int)(height * 0.5f));
            Text label = Label(rt, "Label", text, fontSize, labelColor);
            AddShadow(label, 0f, -3f, 0.35f);
            return rt;
        }

        /// <summary>Barre de progression arrondie avec remplissage animé.</summary>
        public static UiGauge ProgressBar(Transform parent, string name, Color fillColor,
            float anchorX, float anchorY, float posX, float posY, float width, float height)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            PanelOn(rt, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.65f), (int)(height * 0.5f));

            RectTransform fillTrack = Stretch(rt, "FillTrack", 5f);
            RectTransform fillRt = Stretch(fillTrack, "Fill");
            fillRt.anchorMax = new Vector2(0.0001f, 1f);
            Image fill = PanelOn(fillRt, fillColor, (int)(Mathf.Max(height - 10f, 8f) * 0.5f));

            var gauge = rt.gameObject.AddComponent<UiGauge>();
            gauge.Fill = fill;
            gauge.Set01(0f, instant: true);
            return gauge;
        }

        // ------------------------------------------------------------------
        // Toggle / slider stylés
        // ------------------------------------------------------------------
        public static UiToggle ToggleAt(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, bool initial, Action<bool> onChanged)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, 170f, 92f);
            Image track = PanelOn(rt, DesignSystem.SuccessGreen, 46);
            track.raycastTarget = true;

            Text state = LabelAt(rt, "State", string.Empty, 34, DesignSystem.SoftWhite, 0.5f, 0.5f, -38f, 0f, 90f, 92f);
            AddShadow(state, 0f, -2f, 0.35f);

            RectTransform knobRt = Rect(rt, "Knob", 0.5f, 0.5f, 34f, 0f, 76f, 76f);
            var knob = knobRt.gameObject.AddComponent<Image>();
            knob.sprite = CircleSprite();
            knob.color = DesignSystem.SoftWhite;
            knob.raycastTarget = false;
            AddShadow(knob, 0f, -4f, 0.35f);

            var toggle = rt.gameObject.AddComponent<UiToggle>();
            toggle.Track = track;
            toggle.Knob = knobRt;
            toggle.StateLabel = state;
            toggle.OnChanged = onChanged;

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = track;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => toggle.SetOn(!toggle.IsOn, notify: true));
            rt.gameObject.AddComponent<UiButtonFx>().PressedScale = 0.95f;

            toggle.SetOn(initial);
            // Le libellé se place du côté opposé au curseur.
            state.rectTransform.anchoredPosition = new Vector2(initial ? -40f : 40f, 0f);
            toggle.OnChanged += value =>
            {
                if (state != null) state.rectTransform.anchoredPosition = new Vector2(value ? -40f : 40f, 0f);
            };
            return toggle;
        }

        /// <summary>Curseur stylé (musique / effets). Valeur 0..1.</summary>
        public static Slider SliderAt(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, float width,
            float initial, Action<float> onChanged)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, 84f);

            RectTransform trackRt = Rect(rt, "Track", 0.5f, 0.5f, 0f, 0f, width, 30f);
            PanelOn(trackRt, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.7f), 15);

            RectTransform fillAreaRt = Rect(rt, "FillArea", 0.5f, 0.5f, 0f, 0f, width - 24f, 30f);
            RectTransform fillRt = Stretch(fillAreaRt, "Fill");
            Image fill = PanelOn(fillRt, DesignSystem.ElectricCyan, 15);

            RectTransform handleAreaRt = Rect(rt, "HandleArea", 0.5f, 0.5f, 0f, 0f, width - 64f, 84f);
            RectTransform handleRt = Rect(handleAreaRt, "Handle", 0f, 0.5f, 0f, 0f, 64f, 64f);
            var handle = handleRt.gameObject.AddComponent<Image>();
            handle.sprite = CircleSprite();
            handle.color = DesignSystem.SoftWhite;
            AddShadow(handle, 0f, -4f, 0.4f);
            RectTransform dotRt = Stretch(handleRt, "Dot", 20f);
            var dot = dotRt.gameObject.AddComponent<Image>();
            dot.sprite = CircleSprite();
            dot.color = DesignSystem.CoralRed;
            dot.raycastTarget = false;

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = Mathf.Clamp01(initial);
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        // ------------------------------------------------------------------
        // Avatar héros (silhouette dessinée en code : tête + bonnet + corps)
        // ------------------------------------------------------------------
        public static RectTransform HeroAvatar(Transform parent, string name, HeroDefinition hero,
            float anchorX, float anchorY, float posX, float posY, float size,
            Color? primaryOverride = null, Color? secondaryOverride = null, Color? accentOverride = null)
        {
            Color primary = primaryOverride ?? hero.PrimaryColor;
            Color secondary = secondaryOverride ?? hero.SecondaryColor;
            Color accent = accentOverride ?? hero.AccentColor;

            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, size, size);

            // Halo derrière le héros.
            RectTransform haloRt = Stretch(rt, "Halo", -size * 0.06f);
            var halo = haloRt.gameObject.AddComponent<Image>();
            halo.sprite = CircleSprite();
            halo.color = DesignSystem.WithAlpha(accent, 0.28f);
            halo.raycastTarget = false;

            // Corps (manteau).
            RectTransform bodyRt = Rect(rt, "Body", 0.5f, 0.5f, 0f, -size * 0.30f, size * 0.62f, size * 0.52f);
            PanelOn(bodyRt, primary, (int)(size * 0.20f));
            // Ceinture.
            RectTransform beltRt = Rect(rt, "Belt", 0.5f, 0.5f, 0f, -size * 0.38f, size * 0.62f, size * 0.10f);
            PanelOn(beltRt, DesignSystem.MidnightNavy, (int)(size * 0.05f));
            RectTransform buckleRt = Rect(rt, "Buckle", 0.5f, 0.5f, 0f, -size * 0.38f, size * 0.16f, size * 0.12f);
            PanelOn(buckleRt, accent, (int)(size * 0.04f));
            // Écharpe / col.
            RectTransform scarfRt = Rect(rt, "Scarf", 0.5f, 0.5f, 0f, -size * 0.06f, size * 0.56f, size * 0.16f);
            PanelOn(scarfRt, secondary, (int)(size * 0.08f));

            // Tête.
            RectTransform headRt = Rect(rt, "Head", 0.5f, 0.5f, 0f, size * 0.16f, size * 0.52f, size * 0.52f);
            var head = headRt.gameObject.AddComponent<Image>();
            head.sprite = CircleSprite();
            head.color = DesignSystem.Hex(0xFFD9B3);
            head.raycastTarget = false;
            // Yeux + sourire.
            MakeDot(rt, -size * 0.11f, size * 0.18f, size * 0.055f, DesignSystem.MidnightNavy);
            MakeDot(rt, size * 0.11f, size * 0.18f, size * 0.055f, DesignSystem.MidnightNavy);
            RectTransform mouthRt = Rect(rt, "Mouth", 0.5f, 0.5f, 0f, size * 0.055f, size * 0.20f, size * 0.045f);
            PanelOn(mouthRt, DesignSystem.Hex(0xB3543F), (int)(size * 0.02f));
            // Joues.
            MakeDot(rt, -size * 0.19f, size * 0.08f, size * 0.09f, DesignSystem.WithAlpha(DesignSystem.CoralRed, 0.45f));
            MakeDot(rt, size * 0.19f, size * 0.08f, size * 0.09f, DesignSystem.WithAlpha(DesignSystem.CoralRed, 0.45f));

            // Bonnet incliné + pompon.
            RectTransform hatRt = Rect(rt, "Hat", 0.5f, 0.5f, size * 0.05f, size * 0.42f, size * 0.58f, size * 0.30f);
            hatRt.localRotation = Quaternion.Euler(0f, 0f, -14f);
            PanelOn(hatRt, primary, (int)(size * 0.14f));
            RectTransform brimRt = Rect(rt, "Brim", 0.5f, 0.5f, 0f, size * 0.33f, size * 0.60f, size * 0.13f);
            PanelOn(brimRt, DesignSystem.SoftWhite, (int)(size * 0.06f));
            RectTransform pomRt = Rect(rt, "Pompon", 0.5f, 0.5f, size * 0.33f, size * 0.52f, size * 0.20f, size * 0.20f);
            var pom = pomRt.gameObject.AddComponent<Image>();
            pom.sprite = CircleSprite();
            pom.color = DesignSystem.SoftWhite;
            pom.raycastTarget = false;

            return rt;
        }

        private static void MakeDot(Transform parent, float posX, float posY, float diameter, Color color)
        {
            RectTransform rt = Rect(parent, "Dot", 0.5f, 0.5f, posX, posY, diameter, diameter);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = CircleSprite();
            image.color = color;
            image.raycastTarget = false;
        }

        /// <summary>Icône cadeau dessinée en code (boîte + ruban).</summary>
        public static RectTransform GiftIcon(Transform parent, string name, Color boxColor, Color ribbonColor,
            float anchorX, float anchorY, float posX, float posY, float size)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, size, size);
            RectTransform boxRt = Rect(rt, "Box", 0.5f, 0.5f, 0f, -size * 0.08f, size * 0.82f, size * 0.72f);
            PanelOn(boxRt, boxColor, (int)(size * 0.10f));
            RectTransform lidRt = Rect(rt, "Lid", 0.5f, 0.5f, 0f, size * 0.34f, size * 0.94f, size * 0.20f);
            PanelOn(lidRt, boxColor, (int)(size * 0.08f));
            RectTransform ribbonRt = Rect(rt, "Ribbon", 0.5f, 0.5f, 0f, 0f, size * 0.18f, size * 0.96f);
            PanelOn(ribbonRt, ribbonColor, (int)(size * 0.06f));
            return rt;
        }

        // ------------------------------------------------------------------
        // Animations d'écran
        // ------------------------------------------------------------------
        public static IEnumerator FadeIn(CanvasGroup group, float duration = 0.28f)
        {
            if (group == null) yield break;
            group.alpha = 0f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = EaseOutCubic(Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = 1f;
        }

        public static IEnumerator PopIn(RectTransform rt, float duration = 0.32f, float fromScale = 0.82f)
        {
            if (rt == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.LerpUnclamped(fromScale, 1f, EaseOutBack(Mathf.Clamp01(t / duration)));
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }
    }
}
