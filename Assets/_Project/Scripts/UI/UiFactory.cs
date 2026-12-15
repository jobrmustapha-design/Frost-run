// =============================================================================
// Père Noël Dash — UiFactory.cs  (expert UX/UI)
// Fabrique d'éléments uGUI 100 % code, aucun package externe, aucun asset requis
// (les sprites arrondis / cercles / dégradés sont générés par Texture2D et mis
// en cache). Typographie premium V3.0 (toutes OFL, docs/LICENSES.md) :
//   Titan One        = display gonflé (titres d'écran, nom héros, gros chiffres)
//   Lilita One       = boutons / badges / CTA (condensé, lisible en majuscules)
//   Baloo 2 ExtraBold= UI, HUD, chiffres score/monnaie (instance statique 800)
//   Baloo 2 SemiBold = texte courant / descriptions (instance statique 600)
// L'ancien Baloo2.ttf variable (défaut Regular + gras synthétisé, rendu
// générique) n'est plus utilisé par l'UI ; il reste pour les textes 3D
// des autres équipes. Symboles absents des display (★ ▶ ✓) : repli
// fallbackFontReferences -> Baloo2-ExtraBold dans les .meta des polices.
// Design system : voir DesignSystem dans GameContracts.cs
//   MidnightNavy #101A38 · DeepBlue #192B54 · ElectricCyan #43C8FF
//   PremiumGold #FFC247 · CoralRed #FF4655 · SuccessGreen #37D995
//   SoftWhite #FFF8EC · MutedBlue #8297BE
// Référence de mise en page : portrait 1080x1920 (Canvas Scaler côté UIManager).
// 5.0.0 (agent UI) : verre premium plus lisible sur décor clair (Paris jour /
// crépuscule) — pastilles HUD bleu nuit profond (le voile blanc plein cadre
// qui les délavait en gris est remplacé par un vrai liseré), ombres douces
// double couche, reflets en dégradé (plus de bande plate), contour de texte
// selon luminance du libellé, auto-fit qui suit les changements de police,
// ambiance (étincelles/neige/halos) allégée pour désencombrer l'accueil.
// API existante inchangée ; ajouts : GlassPanel + HudBanner (voir bas de
// fichier) pour les bandeaux tutoriel/danger/pouvoir côté UIManager.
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

        /// <summary>Échelle de repos (layout responsive 3.1) : la pression
        /// animée revient à cette échelle, pas à 1.</summary>
        public void SetBaseScale(Vector3 scale) { _baseScale = scale; }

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

        /// <summary>Échelle de repos (layout responsive 3.1).</summary>
        public void SetBaseScale(Vector3 scale) { _baseScale = scale; }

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

        /// <summary>Position de repos (layout responsive 3.1).</summary>
        public void SetBasePosition(Vector2 pos) { _basePos = pos; }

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
            // Le reflet enfant suit l'état du remplissage : à 0 %,
            // aucune bande claire orpheline ne flotte sur la piste.
            foreach (Transform child in Fill.transform)
            {
                var childImage = child.GetComponent<Image>();
                if (childImage != null) childImage.enabled = Fill.enabled;
            }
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

    /// <summary>Neige qui tombe en continu sur un écran menu (décor vivant).</summary>
    public class UiSnowfall : MonoBehaviour
    {
        public int FlakeCount = 42;
        private readonly List<RectTransform> _flakes = new List<RectTransform>();
        private readonly List<float> _speeds = new List<float>();
        private readonly List<float> _phases = new List<float>();
        private RectTransform _rect;
        private bool _built;

        private void Awake() { _rect = GetComponent<RectTransform>(); }

        private void OnEnable()
        {
            if (_built) return;
            _built = true;
            float startWidth = _rect != null && _rect.rect.width > 10f ? _rect.rect.width : 1080f;
            float startHeight = _rect != null && _rect.rect.height > 10f ? _rect.rect.height : 1920f;
            for (int i = 0; i < FlakeCount; i++)
            {
                // 5.0.0 : flocons plus fins/discrets — l'accueil chargé
                // (logo + slogan + record + héros + missions + nav) ne
                // doit pas rivaliser avec la météo décorative.
                float size = UnityEngine.Random.Range(6f, 15f);
                var go = new GameObject("Snowflake", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(
                    UnityEngine.Random.Range(0f, startWidth),
                    UnityEngine.Random.Range(-startHeight, 0f));
                var image = go.AddComponent<Image>();
                image.sprite = UiFactory.CircleSprite();
                image.color = new Color(1f, 1f, 1f, UnityEngine.Random.Range(0.22f, 0.6f));
                image.raycastTarget = false;
                _flakes.Add(rt);
                _speeds.Add(UnityEngine.Random.Range(55f, 150f));
                _phases.Add(UnityEngine.Random.Range(0f, 6.28f));
            }
        }

        private void Update()
        {
            float width = _rect != null && _rect.rect.width > 10f ? _rect.rect.width : 1080f;
            float height = _rect != null && _rect.rect.height > 10f ? _rect.rect.height : 1920f;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _flakes.Count; i++)
            {
                if (_flakes[i] == null) continue;
                Vector2 pos = _flakes[i].anchoredPosition;
                pos.y -= _speeds[i] * dt;
                pos.x += Mathf.Sin(Time.unscaledTime * 1.4f + _phases[i]) * 26f * dt;
                if (pos.y < -height - 30f)
                {
                    pos.y = 30f;
                    pos.x = UnityEngine.Random.Range(0f, width);
                }
                if (pos.x < -30f) pos.x = width + 20f;
                if (pos.x > width + 30f) pos.x = -20f;
                _flakes[i].anchoredPosition = pos;
            }
        }
    }

    /// <summary>
    /// Rotation tactile du héros 3D en présentation (sélection personnages) :
    /// glisser horizontalement fait tourner le héros, avec inertie, puis
    /// retour doux de face après quelques secondes sans toucher.
    /// 3.1 : la rotation est appliquée au PARENT du modèle, pas au modèle
    /// lui-même — HeroAnimator (état Present) réécrit chaque frame la
    /// rotation locale du modèle (oscillation ±28°), ce qui écrasait le
    /// glisser et rendait la rotation au doigt inopérante. Le parent
    /// (joueur, orienté face caméra en menu) porte BaseYawDegrees +
    /// l'angle du doigt ; l'oscillation de présentation s'ajoute dessus.
    /// </summary>
    public class UiDragRotate : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Modèle 3D présenté (fourni par UIManager) ; son parent est tourné.</summary>
        public Func<Transform> Target;
        /// <summary>Rotation pour un glisser couvrant toute la largeur
        /// d'écran (3.1 : normalisée — en degrés/pixel, le même geste
        /// tournait 1,5x plus sur un écran 1440 que sur un 720).
        /// 432 = l'ancien 0,40 °/px sur la référence 1080.</summary>
        public float DegreesPerScreenWidth = 432f;
        public float AutoRotateDegreesPerSecond = 14f;
        /// <summary>Orientation de repos du parent (180 = face caméra en menu).</summary>
        public float BaseYawDegrees;
        /// <summary>Délai sans toucher avant le retour doux de face (s).</summary>
        public float ReturnToFrontDelay = 2.5f;
        private float _angle;
        private float _velocity;
        private bool _dragging;
        private float _lastTouchTime = -10f;

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragging = true;
            _velocity = 0f;
            _lastTouchTime = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData eventData)
        {
            _lastTouchTime = Time.unscaledTime;
            float delta = -eventData.delta.x
                / Mathf.Max(Screen.width, 1) * DegreesPerScreenWidth;
            _angle += delta;
            Apply();
            // Vitesse lissée : l'inertie ne dépend pas d'un dernier
            // échantillon aberrant (delta nul ou pic d'une frame).
            float instant = delta / Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            _velocity = Mathf.Lerp(_velocity, instant, 0.55f);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _dragging = false;
            _lastTouchTime = Time.unscaledTime;
            _velocity = Mathf.Clamp(_velocity, -540f, 540f);
        }

        private void Update()
        {
            if (_dragging) return;
            float dt = Time.unscaledDeltaTime;
            if (Mathf.Abs(_velocity) > 4f)
            {
                _angle += _velocity * dt;
                _velocity *= Mathf.Exp(-3.2f * dt);
                Apply();
            }
            else if (AutoRotateDegreesPerSecond > 0f
                     && Time.unscaledTime - _lastTouchTime > 3f)
            {
                _angle += AutoRotateDegreesPerSecond * dt;
                Apply();
            }
            else if (Time.unscaledTime - _lastTouchTime > ReturnToFrontDelay
                     && Mathf.Abs(Mathf.DeltaAngle(_angle, 0f)) > 0.05f)
            {
                // Retour de face par le plus court chemin : le héros ne
                // reste jamais de dos sur l'écran de sélection.
                _angle = Mathf.LerpAngle(_angle, 0f, 1f - Mathf.Exp(-2.6f * dt));
                Apply();
            }
        }

        private void Apply()
        {
            Transform target = Target != null ? Target() : null;
            if (target == null) return;
            Transform pivot = target.parent != null ? target.parent : target;
            pivot.localRotation = Quaternion.Euler(0f, BaseYawDegrees + _angle, 0f);
        }

        /// <summary>Remet le héros face caméra (sortie de l'écran sélection).</summary>
        public void ResetRotation()
        {
            _velocity = 0f;
            _angle = 0f;
            Apply();
        }
    }

    /// <summary>Compteur qui défile jusqu'à sa valeur (score game over, soldes).</summary>
    public class UiCountUp : MonoBehaviour
    {
        public Text Label;
        public Func<int, string> Formatter;
        /// <summary>Durée du défilement (secondes, temps non mis à l'échelle).</summary>
        public float Duration = 0.85f;
        /// <summary>Retard avant démarrage : cascade score -> stats game over.</summary>
        public float Delay;
        private Coroutine _anim;

        public void SetValue(int value, bool animate = true)
        {
            if (Label == null) return;
            if (_anim != null) StopCoroutine(_anim);
            if (!animate || !isActiveAndEnabled || value <= 0)
            {
                Label.text = Format(value);
                return;
            }
            _anim = StartCoroutine(CountRoutine(value));
        }

        private string Format(int value)
        {
            return Formatter != null ? Formatter(value) : value.ToString();
        }

        private IEnumerator CountRoutine(int target)
        {
            if (Delay > 0f)
            {
                if (Label != null) Label.text = Format(0);
                yield return new WaitForSecondsRealtime(Delay);
            }
            float duration = Mathf.Max(0.05f, Duration);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = UiFactory.EaseOutCubic(Mathf.Clamp01(t / duration));
                if (Label != null) Label.text = Format(Mathf.RoundToInt(target * k));
                yield return null;
            }
            if (Label != null) Label.text = Format(target);
            _anim = null;
        }
    }

    /// <summary>
    /// Entrée animée à l'activation : pop élastique + légère montée, avec
    /// retard optionnel pour les cascades (étoiles/stats game over, cartes).
    /// Rejoue à chaque activation de l'écran ; restaure l'état d'origine
    /// à la désactivation pour ne jamais laisser un élément décalé.
    /// Ne pas combiner avec UiPulse/UiButtonFx (ils pilotent aussi l'échelle).
    /// </summary>
    public class UiEntrance : MonoBehaviour
    {
        public float Delay;
        public float Duration = 0.36f;
        public float FromScale = 0.6f;
        public float Rise = 26f;
        private RectTransform _rect;
        private Vector2 _basePos;
        private Vector3 _baseScale = Vector3.one;
        private bool _captured;
        private Coroutine _anim;

        private void Awake() { Capture(); }

        /// <summary>
        /// Configure puis applique immédiatement l'état initial : à utiliser
        /// pour les éléments créés dynamiquement (cartes), car OnEnable a
        /// déjà tourné avec les valeurs par défaut au moment de l'ajout.
        /// </summary>
        public void Configure(float delay, float fromScale, float rise, float duration)
        {
            Delay = delay;
            FromScale = fromScale;
            Rise = rise;
            Duration = duration;
            Capture();
            if (isActiveAndEnabled) Apply(0f);
        }

        private void Capture()
        {
            if (_captured) return;
            _captured = true;
            _rect = GetComponent<RectTransform>();
            if (_rect != null) _basePos = _rect.anchoredPosition;
            _baseScale = transform.localScale;
        }

        /// <summary>Recale la position/échelle de repos (layout
        /// responsive 3.1) : sans cela, OnDisable/Apply(1) restaurait
        /// l'ancien layout et annulait le resserrement écran court.</summary>
        public void SetBaseLayout(Vector2 pos, Vector3 scale)
        {
            _rect = GetComponent<RectTransform>();
            _basePos = pos;
            _baseScale = scale;
            _captured = true;
        }

        private void OnEnable()
        {
            Capture();
            if (_anim != null) StopCoroutine(_anim);
            Apply(0f);
            _anim = StartCoroutine(EntranceRoutine());
        }

        private void OnDisable()
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = null;
            Apply(1f);
        }

        private void Apply(float k)
        {
            float eased = UiFactory.EaseOutBack(Mathf.Clamp01(k));
            float scale = Mathf.LerpUnclamped(FromScale, 1f, eased);
            transform.localScale = _baseScale * scale;
            if (_rect != null)
                _rect.anchoredPosition = _basePos + Vector2.down * (Rise * (1f - UiFactory.EaseOutCubic(Mathf.Clamp01(k))));
        }

        private IEnumerator EntranceRoutine()
        {
            float waited = 0f;
            while (waited < Delay)
            {
                Apply(0f);
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            float duration = Mathf.Max(0.05f, Duration);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                Apply(t / duration);
                yield return null;
            }
            Apply(1f);
            _anim = null;
        }
    }

    /// <summary>Halo dont l'opacité respire (bouton JOUER, alerte poursuite).</summary>
    public class UiGlowPulse : MonoBehaviour
    {
        public Image Target;
        public float MinAlpha = 0.22f;
        public float MaxAlpha = 0.55f;
        public float Speed = 2.6f;

        private void Update()
        {
            if (Target == null) return;
            Color c = Target.color;
            c.a = Mathf.Lerp(MinAlpha, MaxAlpha, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Speed));
            Target.color = c;
        }
    }

    /// <summary>Secousse horizontale brève (achat impossible, héros verrouillé).</summary>
    public class UiShake : MonoBehaviour
    {
        private RectTransform _rect;
        private Coroutine _anim;

        private void Awake() { _rect = GetComponent<RectTransform>(); }

        public void Shake()
        {
            if (_rect == null || !isActiveAndEnabled) return;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(ShakeRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            Vector2 basePos = _rect.anchoredPosition;
            float t = 0f;
            float duration = 0.38f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = t / duration;
                float offset = Mathf.Sin(k * 28f) * 16f * (1f - k);
                _rect.anchoredPosition = basePos + new Vector2(offset, 0f);
                yield return null;
            }
            _rect.anchoredPosition = basePos;
            _anim = null;
        }
    }

    /// <summary>Pop élastique rejouable (changement de circuit focalisé,
    /// carte profil) : préserve l'échelle de repos responsive, contrairement
    /// à un retour forcé à 1 qui cassait les layouts écran court.</summary>
    public class UiPop : MonoBehaviour
    {
        private Coroutine _anim;
        private Vector3 _baseScale = Vector3.one;
        private bool _hasBase;

        public void Play(float duration = 0.28f, float fromScale = 0.94f)
        {
            if (!isActiveAndEnabled) return;
            if (!_hasBase) { _baseScale = transform.localScale; _hasBase = true; }
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(PopRoutine(duration, fromScale));
        }

        /// <summary>Échelle de repos (layout responsive) à restaurer.</summary>
        public void SetBaseScale(Vector3 scale)
        {
            _baseScale = scale;
            _hasBase = true;
        }

        private IEnumerator PopRoutine(float duration, float fromScale)
        {
            float t = 0f;
            duration = Mathf.Max(0.05f, duration);
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.LerpUnclamped(fromScale, 1f,
                    UiFactory.EaseOutBack(Mathf.Clamp01(t / duration)));
                transform.localScale = _baseScale * k;
                yield return null;
            }
            transform.localScale = _baseScale;
            _anim = null;
        }

        private void OnDisable()
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = null;
            if (_hasBase) transform.localScale = _baseScale;
        }
    }

    /// <summary>
    /// Dégradé vertical sur les glyphes (façon logo jeu mobile) :
    /// multiplie la couleur des sommets par un facteur haut->bas.
    /// Le haut reste la couleur du label, le bas est teinté ; les
    /// copies contour/ombre (sombres) restent sombres car multipliées.
    /// À ajouter APRÈS contour/ombres (ordre des BaseMeshEffect).
    /// </summary>
    public class UiGradientText : BaseMeshEffect
    {
        public Color BottomTint = new Color(0.62f, 0.82f, 1f, 1f);

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            float minY = float.MaxValue, maxY = float.MinValue;
            var verts = new List<UIVertex>();
            vh.GetUIVertexStream(verts);
            for (int i = 0; i < verts.Count; i++)
            {
                minY = Mathf.Min(minY, verts[i].position.y);
                maxY = Mathf.Max(maxY, verts[i].position.y);
            }
            float range = Mathf.Max(1f, maxY - minY);
            for (int i = 0; i < verts.Count; i++)
            {
                UIVertex v = verts[i];
                float t = (v.position.y - minY) / range; // 0 bas, 1 haut
                Color factor = Color.Lerp(BottomTint, Color.white, Mathf.Pow(t, 0.8f));
                Color c = v.color;
                v.color = new Color(c.r * factor.r, c.g * factor.g, c.b * factor.b, c.a);
                verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }

    /// <summary>Rotation lente continue (rayons de soleil derrière le héros/logo).</summary>
    public class UiSlowSpin : MonoBehaviour
    {
        public float DegreesPerSecond = 6f;
        private void Update()
        {
            transform.localRotation = Quaternion.Euler(0f, 0f,
                transform.localEulerAngles.z + DegreesPerSecond * Time.unscaledDeltaTime);
        }
    }

    /// <summary>
    /// Étincelles dorées/cyan qui montent et scintillent (ambiance
    /// trailer sur accueil/sélection). Non interactif, coût faible.
    /// </summary>
    public class UiSparkles : MonoBehaviour
    {
        public int Count = 26;
        private readonly List<RectTransform> _items = new List<RectTransform>();
        private readonly List<Image> _images = new List<Image>();
        private readonly List<float> _speeds = new List<float>();
        private readonly List<float> _phases = new List<float>();
        private RectTransform _rect;
        private bool _built;

        private void Awake() { _rect = GetComponent<RectTransform>(); }

        private void OnEnable()
        {
            if (_built) return;
            _built = true;
            Color[] palette =
            {
                new Color(1f, 0.82f, 0.35f), new Color(1f, 1f, 1f),
                new Color(0.45f, 0.88f, 1f), new Color(1f, 0.62f, 0.85f),
            };
            float startWidth = _rect != null && _rect.rect.width > 10f ? _rect.rect.width : 1080f;
            float startHeight = _rect != null && _rect.rect.height > 10f ? _rect.rect.height : 1920f;
            for (int i = 0; i < Count; i++)
            {
                // 5.0.0 : étincelles plus petites — à 44 px elles
                // lisaient comme des confettis pastel sur l'accueil.
                float size = UnityEngine.Random.Range(11f, 28f);
                var go = new GameObject("Sparkle", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(
                    UnityEngine.Random.Range(20f, Mathf.Max(40f, startWidth - 20f)),
                    UnityEngine.Random.Range(0f, startHeight + 180f));
                var image = go.AddComponent<Image>();
                image.sprite = UiFactory.SparkleSprite();
                Color c = palette[i % palette.Length];
                c.a = 0.8f;
                image.color = c;
                image.raycastTarget = false;
                _items.Add(rt);
                _images.Add(image);
                _speeds.Add(UnityEngine.Random.Range(28f, 75f));
                _phases.Add(UnityEngine.Random.Range(0f, 6.28f));
            }
        }

        private void Update()
        {
            float height = _rect != null && _rect.rect.height > 10f ? _rect.rect.height : 1920f;
            float width = _rect != null && _rect.rect.width > 10f ? _rect.rect.width : 1080f;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] == null) continue;
                Vector2 pos = _items[i].anchoredPosition;
                pos.y += _speeds[i] * dt;
                pos.x += Mathf.Sin(Time.unscaledTime * 0.9f + _phases[i]) * 18f * dt;
                if (pos.y > height + 40f)
                {
                    pos.y = -40f;
                    pos.x = UnityEngine.Random.Range(20f, width - 20f);
                }
                _items[i].anchoredPosition = pos;
                float twinkle = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.1f + _phases[i]));
                Color c = _images[i].color;
                c.a = 0.55f * twinkle; // 5.0.0 : scintillement discret
                _images[i].color = c;
                float scale = 0.75f + 0.45f * twinkle;
                _items[i].localScale = new Vector3(scale, scale, 1f);
                _items[i].localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Sin(Time.unscaledTime * 0.7f + _phases[i]) * 24f);
            }
        }
    }

    /// <summary>
    /// Auto-fit mesuré d'un libellé une ligne : réduit la police
    /// jusqu'à ce que la largeur réelle des glyphes tienne dans la
    /// boîte. Remplace resizeTextForBestFit, inopérant ici : avec
    /// horizontalOverflow=Overflow il ignore la largeur (libellé qui
    /// déborde du bouton), avec Wrap il accepte un repli 2 lignes
    /// qui déborde sur l'élément voisin (bugs Redmi). Refit si le
    /// texte ou la largeur changent (soldes, score, sélection…).
    /// </summary>
    public class UiAutoFit : MonoBehaviour
    {
        public int MinSize = 18;
        public int MaxSize = 40;
        private Text _label;
        private string _lastText;
        private float _lastWidth = -1f;
        private float _lastHeight = -1f;
        private int _lastMaxSize = -1;
        private Font _lastFont;
        private FontStyle _lastStyle;

        private void Awake() { _label = GetComponent<Text>(); }

        private void OnEnable() { Fit(); }
        private void LateUpdate() { Fit(); }

        public void Fit()
        {
            if (_label == null) _label = GetComponent<Text>();
            if (_label == null || _label.font == null) return;
            float width = _label.rectTransform.rect.width;
            float height = _label.rectTransform.rect.height;
            if (width < 10f) return;
            // 5.0.0 : la police fait partie de la clé de cache —
            // ApplyButtonFont/ApplyDisplay après FitText changeaient
            // les advances sans déclencher de refit (libellé mesuré
            // en Baloo, rendu en Lilita/Titan, débordement possible).
            if (_label.text == _lastText && Mathf.Abs(width - _lastWidth) < 1f
                && Mathf.Abs(height - _lastHeight) < 1f && MaxSize == _lastMaxSize
                && _label.font == _lastFont && _label.fontStyle == _lastStyle) return;
            _lastText = _label.text;
            _lastWidth = width;
            _lastHeight = height;
            _lastMaxSize = MaxSize;
            _lastFont = _label.font;
            _lastStyle = _label.fontStyle;
            // Marge de sécurité 4 % : les advances mesurées ne comptent
            // ni l'ombre portée ni l'arrondi d'hinting — sans elle le
            // libellé CONTINUER touchait/débordait les bords du bouton
            // sur Redmi alors que la mesure le disait « tenant ».
            float available = width * 0.96f;
            float textWidth = Measure(_label.text, MaxSize, _label.fontStyle);
            int size = MaxSize;
            if (textWidth > available && textWidth > 0f)
                size = Mathf.FloorToInt(MaxSize * available / textWidth);
            // Texte multi-lignes (bouton CONTINUER 2 lignes) : la
            // hauteur réservée borne aussi la police.
            int lines = LineCount(_label.text);
            if (lines > 1 && height > 10f)
            {
                float lineHeight = Mathf.Max(0.8f, _label.lineSpacing) * 1.18f;
                int byHeight = Mathf.FloorToInt(height / (lines * lineHeight));
                size = Mathf.Min(size, byHeight);
            }
            // Contenu garanti : on descend SOUS MinSize si nécessaire
            // (plancher absolu 12) plutôt que de déborder du bouton,
            // puis on vérifie à la taille choisie (advances non
            // strictement linéaires selon la taille).
            size = Mathf.Clamp(size, 12, MaxSize);
            while (size > 12 && Measure(_label.text, size, _label.fontStyle) > available)
                size--;
            _label.fontSize = size;
        }

        private static int LineCount(string text)
        {
            if (string.IsNullOrEmpty(text)) return 1;
            int lines = 1;
            foreach (char c in text) if (c == '\n') lines++;
            return lines;
        }

        /// <summary>Largeur de la ligne la plus longue (multi-lignes
        /// compris : avant, le '\n' et les deux lignes étaient mesurés
        /// comme une seule ligne géante).</summary>
        private float Measure(string text, int size, FontStyle style)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            // Rich text : les balises <color=…>/<b> ne sont pas des
            // glyphes — les mesurer rétrécissait le libellé pour rien.
            if (_label.supportRichText && text.IndexOf('<') >= 0)
                text = StripRichTextTags(text);
            Font font = _label.font;
            font.RequestCharactersInTexture(text, size, style);
            float widest = 0f;
            float total = 0f;
            foreach (char c in text)
            {
                if (c == '\n')
                {
                    widest = Mathf.Max(widest, total);
                    total = 0f;
                    continue;
                }
                CharacterInfo info;
                if (font.GetCharacterInfo(c, out info, size, style))
                    total += info.advance;
                else
                    total += size * 0.5f;
            }
            return Mathf.Max(widest, total);
        }

        private static string StripRichTextTags(string text)
        {
            var builder = new System.Text.StringBuilder(text.Length);
            bool inTag = false;
            foreach (char c in text)
            {
                if (c == '<') { inTag = true; continue; }
                if (c == '>' && inTag) { inTag = false; continue; }
                if (!inTag) builder.Append(c);
            }
            return builder.ToString();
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
        private static Font _fontBody;
        private static Font _fontDisplay;
        private static Font _fontButton;
        private static bool _fontsSearched;

        private static void EnsureFonts()
        {
            if (_fontsSearched) return;
            _fontsSearched = true;
            _font = Resources.Load<Font>("Fonts/Baloo2-ExtraBold");
            _fontBody = Resources.Load<Font>("Fonts/Baloo2-SemiBold");
            _fontDisplay = Resources.Load<Font>("Fonts/TitanOne");
            _fontButton = Resources.Load<Font>("Fonts/LilitaOne");
            if (_font == null) _font = Resources.Load<Font>("Fonts/Baloo2");
            if (_font == null)
            {
                // Repli : police intégrée (nom selon version d'Unity).
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { _font = null; }
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { _font = null; }
                }
            }
            if (_fontBody == null) _fontBody = _font;
            if (_fontDisplay == null) _fontDisplay = _font;
            if (_fontButton == null) _fontButton = _font;
        }

        /// <summary>Baloo 2 ExtraBold : UI, HUD, chiffres (défaut des labels gras).</summary>
        public static Font Font { get { EnsureFonts(); return _font; } }
        /// <summary>Baloo 2 SemiBold : texte courant, descriptions.</summary>
        public static Font FontBody { get { EnsureFonts(); return _fontBody; } }
        /// <summary>Titan One : display gonflé des titres et gros chiffres.</summary>
        public static Font FontDisplay { get { EnsureFonts(); return _fontDisplay; } }
        /// <summary>Lilita One : boutons, badges, CTA.</summary>
        public static Font FontButton { get { EnsureFonts(); return _fontButton; } }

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

        /// <summary>Alpha d'anti-alias adouci (smoothstep) pour les
        /// bords de sprites générés : moins de crénelage qu'un clamp
        /// linéaire à même résolution.</summary>
        private static float SmoothAlpha(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Rectangle arrondi blanc 9-slice : teinter via Image.color.</summary>
        public static Sprite RoundedSprite(int radius)
        {
            radius = Mathf.Clamp(radius, 2, 96);
            string key = "rounded_" + radius;
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;

            // 5.0.0 : génération 2x + alpha en smoothstep. À 1x, les
            // coins des grands panneaux HUD (score, bandeaux) étaient
            // crénelés une fois le canvas 1080 mis à l'échelle écran.
            // Bordure 9-slice doublée en conséquence (unités texture).
            const int ss = 2;
            int r = radius * ss;
            int size = r * 2 + 8 * ss;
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
                // Distance signée à un rectangle arrondi plein cadre.
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - r), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - r), 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                float alpha = SmoothAlpha(0.5f - dist / ss);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            var border = new Vector4(r, r, r, r);
            // ppu doublé : le rayon AFFICHÉ reste `radius` unités canvas
            // malgré la texture 2x (sinon coins deux fois plus grands).
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f * ss, 0, SpriteMeshType.FullRect, border);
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
                float alpha = SmoothAlpha(center - dist + 0.5f);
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
                float alpha = SmoothAlpha(outer - dist + 0.5f) * SmoothAlpha(dist - inner + 0.5f);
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

        /// <summary>Halo radial doux blanc (lumière golden hour, aura héros, glow logo).</summary>
        public static Sprite RadialGlowSprite()
        {
            const string key = "radial_glow";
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
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - center) * (x + 0.5f - center)
                                   + (y + 0.5f - center) * (y + 0.5f - center)) / center;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SpriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>Rayons de soleil alternés translucides (burst derrière héros/logo).</summary>
        public static Sprite SunburstSprite()
        {
            const string key = "sunburst";
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;
            const int size = 512;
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
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / center;
                float angle = Mathf.Atan2(dy, dx);
                float ray = 0.5f + 0.5f * Mathf.Sin(angle * 14f);
                ray = Mathf.Pow(ray, 1.6f);
                float alpha = ray * Mathf.Pow(Mathf.Clamp01(1f - d), 1.35f)
                            * Mathf.Clamp01(d * 6f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SpriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>Étoile à 4 branches (étincelles d'ambiance).</summary>
        public static Sprite SparkleSprite()
        {
            const string key = "sparkle";
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;
            const int size = 128;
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
                float dx = Mathf.Abs(x + 0.5f - center) / center;
                float dy = Mathf.Abs(y + 0.5f - center) / center;
                // Croix effilée : finesse croissante vers les pointes.
                float vertical = Mathf.Clamp01(1f - dx * (3.2f + dy * 9f)) * Mathf.Clamp01(1f - dy);
                float horizontal = Mathf.Clamp01(1f - dy * (3.2f + dx * 9f)) * Mathf.Clamp01(1f - dx);
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 3.4f);
                float alpha = Mathf.Clamp01(Mathf.Max(vertical, horizontal) + core);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SpriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>Vignette cinéma : centre transparent, bords assombris.</summary>
        public static Sprite VignetteSprite()
        {
            const string key = "vignette";
            Sprite cached;
            if (SpriteCache.TryGetValue(key, out cached)) return cached;
            const int w = 256, h = 448;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f;
                float dy = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.82f + dy * dy);
                float alpha = Mathf.Pow(Mathf.Clamp01((d - 0.62f) / 0.62f), 1.7f);
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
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

        // ------------------------------------------------------------------
        // Matériau verre 5.0.0 (helpers privés, aucun impact API)
        // ------------------------------------------------------------------
        /// <summary>Luminance perçue 0..1 (choix ombre/contour de texte).</summary>
        private static float Luminance(Color c)
            => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>Couleur assombrie (liseré bas / bordure d'un badge clair).</summary>
        private static Color Shade(Color c, float factor)
            => new Color(c.r * factor, c.g * factor, c.b * factor, c.a);

        /// <summary>
        /// Ombre portée douce double couche sous un élément arrondi :
        /// halo large très transparent + contact plus dense, en
        /// bandes sous le bord bas uniquement. (Une ombre plein cadre
        /// en enfant se dessine PAR-DESSUS le fond du parent en uGUI
        /// et le salissait — ancien comportement des boutons.)
        /// Bandes rentrées latéralement : l'ombre ne mord jamais le
        /// voisin dans les rangées HUD/cartes empilées.
        /// </summary>
        private static void AddSoftShadow(RectTransform rt, int radius, float strength = 1f)
        {
            float inset = Mathf.Clamp(radius * 0.45f, 8f, 42f);
            RectTransform haloRt = Stretch(rt, "ShadowHalo");
            haloRt.anchorMin = new Vector2(0f, 0f);
            haloRt.anchorMax = new Vector2(1f, 0f);
            haloRt.offsetMin = new Vector2(inset * 0.5f, -19f);
            haloRt.offsetMax = new Vector2(-inset * 0.5f, -3f);
            PanelOn(haloRt, new Color(0.01f, 0.02f, 0.08f, 0.15f * strength), 8);
            RectTransform contactRt = Stretch(rt, "Shadow");
            contactRt.anchorMin = new Vector2(0f, 0f);
            contactRt.anchorMax = new Vector2(1f, 0f);
            contactRt.offsetMin = new Vector2(inset, -12f);
            contactRt.offsetMax = new Vector2(-inset, -2f);
            PanelOn(contactRt, new Color(0.01f, 0.02f, 0.08f, 0.28f * strength), 5);
        }

        /// <summary>
        /// Reflet verre en dégradé (opaque en haut, fondu vers le bas)
        /// sur la moitié haute. Remplace les bandes plates qui
        /// laissaient une arête horizontale visible en travers des
        /// panneaux/boutons. Enfant non interactif, à créer après le
        /// fond et avant le contenu.
        /// </summary>
        private static void AddGlossGradient(RectTransform rt, float alpha, int radius = 36, float topFraction = 0.55f)
        {
            RectTransform glossRt = Stretch(rt, "Gloss");
            glossRt.anchorMin = new Vector2(0f, 1f - topFraction);
            glossRt.anchorMax = Vector2.one;
            // Rentré latéral selon le rayon : sans masque, les coins
            // carrés du dégradé dépasseraient l'arrondi du panneau.
            // Inset borné par la largeur : sur les petits onglets
            // boutique le gloss devenait un rectangle gris centré (5.0.0).
            float bw = rt.sizeDelta.x > 0f ? rt.sizeDelta.x : 360f;
            float inset = Mathf.Min(Mathf.Clamp(radius * 0.55f, 6f, 44f), bw * 0.10f);
            glossRt.offsetMin = new Vector2(inset, 0f);
            glossRt.offsetMax = new Vector2(-inset, -6f);
            // Le sprite dégradé est opaque en bas : rotation 180°
            // dans ses propres bornes pour l'opaque en haut.
            glossRt.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var gloss = glossRt.gameObject.AddComponent<Image>();
            gloss.sprite = VerticalGradientSprite();
            gloss.color = new Color(1f, 1f, 1f, alpha);
            gloss.raycastTarget = false;
        }

        /// <summary>Assombrissement en dégradé du bas (assise du verre,
        /// lisibilité d'un libellé posé en bas de carte).</summary>
        private static void AddBottomShadeGradient(RectTransform rt, float alpha, int radius = 36)
        {
            RectTransform shadeRt = Stretch(rt, "BottomShade");
            shadeRt.anchorMin = new Vector2(0f, 0f);
            shadeRt.anchorMax = new Vector2(1f, 0.45f);
            float inset = Mathf.Clamp(radius * 0.55f, 14f, 44f);
            shadeRt.offsetMin = new Vector2(inset, 6f);
            shadeRt.offsetMax = new Vector2(-inset, 0f);
            var shade = shadeRt.gameObject.AddComponent<Image>();
            shade.sprite = VerticalGradientSprite(); // opaque en bas
            shade.color = new Color(0.01f, 0.02f, 0.08f, alpha);
            shade.raycastTarget = false;
        }

        /// <summary>Fine ligne de lumière sur l'arête haute (bord verre).</summary>
        private static void AddTopEdge(RectTransform rt, int radius, float alpha = 0.4f)
        {
            RectTransform edgeRt = Stretch(rt, "TopEdge");
            edgeRt.anchorMin = new Vector2(0f, 1f);
            edgeRt.anchorMax = Vector2.one;
            float inset = Mathf.Clamp(radius * 0.7f, 10f, 64f);
            edgeRt.offsetMin = new Vector2(inset, -9f);
            edgeRt.offsetMax = new Vector2(-inset, -3f);
            PanelOn(edgeRt, new Color(1f, 1f, 1f, alpha), 3);
        }

        /// <summary>
        /// Ombre/contour de libellé selon sa luminance : texte clair =
        /// contour nuit fin + ombre (lisible sur ciel clair de Paris),
        /// texte sombre = liseré clair en dessous (effet gravé, le
        /// noir salissait JOUER doré). Évite les doublons si l'appelant
        /// ajoute ensuite sa propre ombre via AddShadow (dédupliqué).
        /// </summary>
        private static void AddLabelContrast(Text label, Color labelColor)
        {
            if (label == null) return;
            if (Luminance(labelColor) > 0.55f)
            {
                AddOutline(label, new Color(0.02f, 0.04f, 0.12f, 0.32f), 1.8f);
                AddShadow(label, 0f, -3f, 0.4f);
            }
            else
            {
                var emboss = label.gameObject.AddComponent<Shadow>();
                emboss.effectColor = new Color(1f, 1f, 1f, 0.35f);
                emboss.effectDistance = new Vector2(0f, -2f);
                emboss.useGraphicAlpha = true;
            }
        }

        /// <summary>Contour arrondi : panel légèrement plus grand derrière le contenu.
        /// 5.0.0 : ombre douce + reflet dégradé intégrés (cartes score,
        /// poursuite, slogan accueil se détachent du décor sans que
        /// l'appelant ait à les empiler lui-même).</summary>
        public static Image OutlinePanel(Transform parent, string name, Color fill, Color outline, int radius = 36, float thickness = 5f)
        {
            RectTransform rt = Stretch(parent, name);
            AddSoftShadow(rt, radius, 0.8f);
            Image outer = PanelOn(rt, outline, radius);
            RectTransform inner = Stretch(rt, "Fill", thickness);
            PanelOn(inner, fill, Mathf.Max(8, radius - (int)thickness));
            AddGlossGradient(rt, 0.07f, radius);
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
            // Pleine largeur réelle (canvas > 1080 en format large/court) :
            // avant, les côtés restaient sans voile au-delà de 1080.
            RectTransform rt = Rect(parent, "BottomGradient", 0.5f, 0f, 0f, height * 0.5f, 1080f, height);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, height * 0.5f);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = VerticalGradientSprite();
            image.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, alpha);
            image.raycastTarget = false;
            return image;
        }

        public static Image TopGradient(Transform parent, float height = 620f, float alpha = 0.8f)
        {
            RectTransform rt = Rect(parent, "TopGradient", 0.5f, 1f, 0f, -height * 0.5f, 1080f, height);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, -height * 0.5f);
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
            // Graisse réelle par fichier (ExtraBold/SemiBold) : aucun gras
            // synthétisé, qui écrasait les glyphes de l'ancienne variable.
            label.font = bold ? Font : FontBody;
            label.text = text ?? string.Empty;
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Normal;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Overflow vertical par défaut : avec Truncate, Unity masque
            // ENTIÈREMENT une ligne dont la hauteur de police (Baloo,
            // ~1,4x la taille) dépasse la boîte — glyphes et libellés
            // courts disparaissaient (captures responsive 1080x2400).
            // La protection anti-chevauchement vient de FitText (une
            // ligne, auto-fit) et FitTextMultiline (hauteur réservée).
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.05f;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>
        /// Texte UNE ligne garanti : pas de wrap (Overflow horizontal),
        /// l'auto-fit réduit la police jusqu'à tenir dans la largeur de
        /// la boîte, et le vertical est tronqué à la boîte réservée.
        /// C'est le réglage par défaut des titres, noms, boutons, badges
        /// et compteurs : avec Wrap, Unity considérait un texte replié
        /// sur 2 lignes comme « tenant » dans la boîte et ne réduisait
        /// pas la police — les glyphes débordaient alors sur la ligne
        /// suivante (retour appareil Redmi, boutique/missions).
        /// maxSize = taille de conception ; minSize doit rester assez
        /// bas pour que le libellé le plus long tienne en une ligne.
        /// </summary>
        public static Text FitText(Text label, int minSize)
        {
            if (label == null) return label;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Overflow vertical : une seule ligne centrée dans sa zone
            // réservée ; Truncate la masquerait si la hauteur de police
            // dépasse la boîte (voir LabelOn).
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.resizeTextForBestFit = false;
            UiAutoFit fit = label.gameObject.GetComponent<UiAutoFit>();
            if (fit == null) fit = label.gameObject.AddComponent<UiAutoFit>();
            fit.MinSize = Mathf.Max(12, minSize);
            fit.MaxSize = label.fontSize;
            fit.Fit();
            return label;
        }

        /// <summary>Change la taille de conception d'un label auto-fit
        /// (ex. CONTINUER grisé plus petit) : sans cela UiAutoFit
        /// réécrasait fontSize à l'ancien MaxSize à la frame suivante.</summary>
        public static void SetFitMaxSize(Text label, int maxSize)
        {
            if (label == null) return;
            UiAutoFit fit = label.gameObject.GetComponent<UiAutoFit>();
            if (fit == null) { label.fontSize = maxSize; return; }
            fit.MaxSize = Mathf.Max(12, maxSize);
            fit.Fit();
        }

        /// <summary>
        /// Texte multi-lignes borné (descriptions, causes, phrases) :
        /// wrap autorisé DANS la hauteur réservée par l'appelant,
        /// auto-fit, et troncature verticale — jamais de débordement
        /// sur l'élément suivant, quelle que soit la longueur.
        /// </summary>
        public static Text FitTextMultiline(Text label, int minSize)
        {
            if (label == null) return label;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Max(12, minSize);
            label.resizeTextMaxSize = label.fontSize;
            return label;
        }

        public static void AddShadow(Component target, float offsetX = 0f, float offsetY = -4f, float alpha = 0.45f)
        {
            if (target == null) return;
            // 5.0.0 : pas d'empilement si la fabrique a déjà posé la
            // même ombre (boutons/badges) et que l'appelant la redemande
            // — double ombre = texte baveux sur les captures Redmi.
            foreach (Shadow existing in target.gameObject.GetComponents<Shadow>())
            {
                if (Mathf.Abs(existing.effectDistance.x - offsetX) < 0.01f
                    && Mathf.Abs(existing.effectDistance.y - offsetY) < 0.01f
                    && existing.effectColor.r < 0.05f && existing.effectColor.g < 0.05f)
                    return;
            }
            var shadow = target.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(offsetX, offsetY);
            shadow.useGraphicAlpha = true;
        }

        public static void AddOutline(Component target, Color color, float distance = 2.5f)
        {
            if (target == null) return;
            foreach (Outline existing in target.gameObject.GetComponents<Outline>())
            {
                if (Mathf.Abs(existing.effectDistance.x - distance) < 0.01f
                    && Mathf.Abs(existing.effectDistance.y + distance) < 0.01f)
                    return;
            }
            var outline = target.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = true;
        }

        /// <summary>
        /// Traitement display premium d'un titre : police Titan One,
        /// dégradé vertical (haut = couleur du label, bas teinté),
        /// contour épais façon logo (diagonales + cardinales) et ombre
        /// portée décalée. bottomTint multiplie la couleur de base.
        /// L'auto-fit éventuel reste à appliquer par l'appelant.
        /// </summary>
        public static Text ApplyDisplay(Text label, Color bottomTint, Color outlineColor,
            float outlineThickness = 4.5f)
        {
            if (label == null) return label;
            label.font = FontDisplay;
            label.fontStyle = FontStyle.Normal;
            // Ombre portée profonde (sous le contour).
            var drop = label.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0.02f, 0.04f, 0.12f, 0.55f);
            drop.effectDistance = new Vector2(0f, -outlineThickness * 1.9f);
            drop.useGraphicAlpha = true;
            // Contour épais : diagonales (Outline) + cardinales (Shadow).
            AddOutline(label, outlineColor, outlineThickness);
            float d = outlineThickness;
            foreach (Vector2 offset in new[]
                     { new Vector2(d, 0f), new Vector2(-d, 0f), new Vector2(0f, d), new Vector2(0f, -d) })
            {
                var edge = label.gameObject.AddComponent<Shadow>();
                edge.effectColor = outlineColor;
                edge.effectDistance = offset;
                edge.useGraphicAlpha = true;
            }
            // Dégradé en dernier : il teinte aussi les copies sombres,
            // qui restent sombres (multiplication).
            var gradient = label.gameObject.AddComponent<UiGradientText>();
            gradient.BottomTint = bottomTint;
            return label;
        }

        /// <summary>Police boutons/badges (Lilita One) sur un label existant.</summary>
        public static Text ApplyButtonFont(Text label)
        {
            if (label == null) return label;
            label.font = FontButton;
            label.fontStyle = FontStyle.Normal;
            return label;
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
            // 5.0.0 : ombre douce en bandes sous le bouton (avant :
            // panneau noir plein cadre en enfant, dessiné PAR-DESSUS
            // le fond, qui salissait la couleur choisie par l'appelant).
            AddSoftShadow(rt, radius);

            Image bg = PanelOn(rt, background, radius);
            bg.raycastTarget = true;

            // Profondeur bonbon : assise sombre en dégradé en bas +
            // reflet verre en dégradé en haut + arête de lumière.
            // Aucun masque (le graphique de masque blanchissait les
            // boutons sur le player Linux), aucun voile plein cadre.
            AddBottomShadeGradient(rt, 0.20f, radius);
            AddGlossGradient(rt, 0.15f, radius, 0.46f); // reflet adouci (chapeau gris sur onglets sombres)
            AddTopEdge(rt, radius, 0.5f);

            Text text = Label(rt, "Label", label, fontSize, labelColor);
            ApplyButtonFont(text);
            // Marges proportionnelles : le texte auto-fit ne touche
            // jamais les bords arrondis (débordement Redmi 4.0.0),
            // sans voler de largeur aux petits boutons (avant : 24
            // fixes partout, libellés longs écrasés en petit).
            float w = rt.sizeDelta.x > 0f ? rt.sizeDelta.x : 360f;
            float h = rt.sizeDelta.y > 0f ? rt.sizeDelta.y : 110f;
            float marginX = Mathf.Clamp(w * 0.07f, 18f, 38f);
            float marginY = Mathf.Clamp(h * 0.06f, 3f, 10f);
            text.rectTransform.offsetMin = new Vector2(marginX, marginY);
            text.rectTransform.offsetMax = new Vector2(-marginX, -marginY);
            FitText(text, Mathf.Max(18, Mathf.RoundToInt(fontSize * 0.46f)));
            AddLabelContrast(text, labelColor);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.75f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            // Pas de navigation clavier/manette fantôme entre boutons
            // tactiles (surbrillance parasite sur certains Android TV).
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) button.onClick.AddListener(() => onClick());
            rt.gameObject.AddComponent<UiButtonFx>();
            return button;
        }

        /// <summary>Bouton rond à glyphe (pause, réglages, aide, retour…).</summary>
        public static Button IconButtonAt(Transform parent, string name, string glyph, Color background, Color glyphColor,
            float anchorX, float anchorY, float posX, float posY, float diameter, int glyphSize, Action onClick)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, diameter, diameter);

            // Ombre douce sous le disque (bandes, pas de voile plein cadre).
            AddSoftShadow(rt, (int)(diameter * 0.5f), 0.9f);

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = CircleSprite();
            bg.color = background;
            bg.raycastTarget = true;

            // Reflet verre : ellipse claire en haut du disque.
            RectTransform glossRt = Stretch(rt, "Gloss");
            glossRt.anchorMin = new Vector2(0.18f, 0.58f);
            glossRt.anchorMax = new Vector2(0.82f, 0.94f);
            glossRt.offsetMin = Vector2.zero;
            glossRt.offsetMax = Vector2.zero;
            var gloss = glossRt.gameObject.AddComponent<Image>();
            gloss.sprite = CircleSprite();
            gloss.color = new Color(1f, 1f, 1f, 0.16f);
            gloss.raycastTarget = false;

            // Liseré intérieur plus présent : le bouton pause HUD se
            // détache des façades claires de Paris.
            RectTransform ringRt = Stretch(rt, "Ring", 5f);
            var ring = ringRt.gameObject.AddComponent<Image>();
            ring.sprite = RingSprite();
            ring.color = new Color(1f, 1f, 1f, 0.34f);
            ring.raycastTarget = false;

            Text text = Label(rt, "Glyph", glyph, glyphSize, glyphColor);
            // Glyphe borné au disque (❚❚, ▶, ⚙ longs) : jamais de
            // débordement hors du cercle sur petit diamètre.
            float glyphMargin = diameter * 0.16f;
            text.rectTransform.offsetMin = new Vector2(glyphMargin, glyphMargin * 0.5f);
            text.rectTransform.offsetMax = new Vector2(-glyphMargin, -glyphMargin * 0.5f);
            FitText(text, Mathf.Max(16, Mathf.RoundToInt(glyphSize * 0.5f)));
            AddLabelContrast(text, glyphColor);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.75f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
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
        // Défilement vertical fluide (V4) + champ de saisie (pseudo profil)
        // ------------------------------------------------------------------
        /// <summary>
        /// Zone défilante verticale premium : inertie, rebond élastique
        /// borné, barre de défilement fine toujours visible (repère de
        /// position), masque rectangulaire (RectMask2D, pas de stencil).
        /// Retourne le contenu : enfants ancrés (0.5, 1), posY négatif
        /// vers le bas, contentHeight = hauteur totale du contenu.
        /// Le viewport ne déborde jamais sur l'en-tête ni la navigation :
        /// c'est l'appelant qui borne posY/height dans la safe area.
        /// </summary>
        public static RectTransform ScrollView(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY,
            float width, float height, float contentHeight,
            out ScrollRect scroll)
        {
            RectTransform root = Rect(parent, name, anchorX, anchorY,
                posX, posY, width, height);
            RectTransform viewport = Stretch(root, "Viewport");
            viewport.offsetMax = new Vector2(-26f, 0f); // place barre fine
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = Rect(viewport, "Content",
                0.5f, 1f, 0f, 0f, width - 26f, contentHeight);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, contentHeight);

            // Barre fine à droite : piste + curseur doré.
            RectTransform barRt = Rect(root, "Scrollbar", 1f, 0.5f,
                -11f, 0f, 14f, height - 24f);
            Image barBg = PanelOn(barRt,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.55f), 7);
            barBg.raycastTarget = true;
            RectTransform sliding = Stretch(barRt, "SlidingArea", 2f);
            RectTransform handle = Stretch(sliding, "Handle");
            Image handleImage = PanelOn(handle,
                DesignSystem.WithAlpha(DesignSystem.PremiumGold, 0.85f), 6);
            handleImage.raycastTarget = true;
            var scrollbar = barRt.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.targetGraphic = handleImage;

            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.08f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 42f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 0f;
            return content;
        }

        /// <summary>Variante pleine hauteur : le viewport s'étire entre
        /// l'en-tête (topInset) et la navigation (bottomInset), quelle
        /// que soit la hauteur d'écran (1920, 2400, pliable).</summary>
        public static RectTransform ScrollViewBetween(Transform parent,
            string name, float width, float topInset, float bottomInset,
            float contentHeight, out ScrollRect scroll)
        {
            RectTransform content = ScrollView(parent, name, 0.5f, 0.5f,
                0f, 0f, width, 1200f, contentHeight, out scroll);
            RectTransform root = content.parent.parent as RectTransform;
            if (root != null)
            {
                root.anchorMin = new Vector2(0.5f, 0f);
                root.anchorMax = new Vector2(0.5f, 1f);
                root.pivot = new Vector2(0.5f, 0.5f);
                root.offsetMin = new Vector2(-width * 0.5f, bottomInset);
                root.offsetMax = new Vector2(width * 0.5f, -topInset);
                Transform bar = root.Find("Scrollbar");
                if (bar != null)
                {
                    var barRt = bar as RectTransform;
                    barRt.anchorMin = new Vector2(1f, 0f);
                    barRt.anchorMax = new Vector2(1f, 1f);
                    barRt.pivot = new Vector2(0.5f, 0.5f);
                    barRt.offsetMin = new Vector2(-18f, 12f);
                    barRt.offsetMax = new Vector2(-4f, -12f);
                }
            }
            return content;
        }

        /// <summary>
        /// Champ de saisie une ligne stylé (pseudo du profil) : fond
        /// arrondi, placeholder, limite de caractères, callback à la
        /// validation (touche Entrée / fermeture du clavier mobile).
        /// Aucune donnée n'est envoyée : persistance locale côté appelant.
        /// </summary>
        public static InputField TextInputAt(Transform parent, string name,
            string placeholder, string initial,
            float anchorX, float anchorY, float posX, float posY,
            float width, float height, int fontSize, int characterLimit,
            Action<string> onEndEdit)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY,
                posX, posY, width, height);
            // Vrai liseré cyan + fond nuit profond (avant : voile cyan
            // plein cadre qui délavait le champ en bleu gris).
            Image bg = PanelOn(rt,
                DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f),
                (int)(height * 0.5f));
            bg.raycastTarget = true;
            RectTransform ringRt = Stretch(rt, "Fill", 3f);
            PanelOn(ringRt,
                DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.94f),
                Mathf.Max(8, (int)(height * 0.5f) - 3));
            AddGlossGradient(rt, 0.08f, (int)(height * 0.5f), 0.55f);

            // Placeholder éclairci : MutedBlue pur sur navy passait
            // sous le seuil de lisibilité en plein soleil.
            Text placeholderText = Label(rt, "Placeholder", placeholder,
                fontSize, Color.Lerp(DesignSystem.MutedBlue, DesignSystem.SoftWhite, 0.45f),
                TextAnchor.MiddleLeft, bold: false);
            placeholderText.fontStyle = FontStyle.Italic;
            placeholderText.rectTransform.offsetMin = new Vector2(36f, 6f);
            placeholderText.rectTransform.offsetMax = new Vector2(-36f, -6f);
            FitText(placeholderText, 24);

            Text text = Label(rt, "Text", initial ?? string.Empty,
                fontSize, DesignSystem.SoftWhite, TextAnchor.MiddleLeft);
            text.rectTransform.offsetMin = new Vector2(36f, 6f);
            text.rectTransform.offsetMax = new Vector2(-36f, -6f);
            FitText(text, 24);

            var input = rt.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = placeholderText;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Standard;
            input.characterLimit = characterLimit;
            input.caretColor = DesignSystem.ElectricCyan;
            input.caretWidth = 3;
            input.selectionColor = DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.35f);
            input.text = initial ?? string.Empty;
            if (onEndEdit != null)
                input.onEndEdit.AddListener(value => onEndEdit(value));
            return input;
        }

        // ------------------------------------------------------------------
        // Pastilles / badges / jauges
        // ------------------------------------------------------------------
        /// <summary>
        /// Fond verre d'une pastille de solde 5.0.0 : ombre douce,
        /// vrai liseré cyan clair, fond bleu nuit PROFOND quasi
        /// opaque, reflet dégradé. Avant : un panneau blanc 10 %
        /// plein cadre posé sur le navy le délavait en gris — les
        /// pastilles HUD/accueil lisaient « éteintes » sur décor clair
        /// et le chiffre blanc perdait son contraste.
        /// </summary>
        private static void PillBackground(RectTransform rt, float height)
        {
            int radius = (int)(height * 0.5f);
            AddSoftShadow(rt, radius, 0.85f);
            PanelOn(rt, DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.42f), radius);
            RectTransform fillRt = Stretch(rt, "Fill", 3f);
            PanelOn(fillRt, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.93f),
                Mathf.Max(8, radius - 3));
            AddGlossGradient(rt, 0.10f, radius, 0.6f);
            AddTopEdge(rt, radius, 0.35f);
        }

        /// <summary>
        /// Valeur d'une pastille de solde : zone réservée à droite de
        /// l'icône (x >= 108, l'icône occupe 16..92), une ligne,
        /// auto-fit. Avant : boîte centrée qui commençait sous l'icône
        /// (★ recouvrait le « 1 » de 121 sur Redmi). 5.0.0 : taille
        /// proportionnelle à la hauteur (pastilles compactes 76 px
        /// des écrans courts : le 50 fixe débordait verticalement).
        /// </summary>
        private static Text PillValue(RectTransform rt, float width, float height)
        {
            int fontSize = Mathf.Clamp(Mathf.RoundToInt(height * 0.58f), 30, 50);
            Text value = LabelAt(rt, "Value", "0", fontSize, DesignSystem.SoftWhite,
                0f, 0.5f, 108f, 0f, Mathf.Max(60f, width - 124f), height,
                TextAnchor.MiddleLeft);
            FitText(value, 24);
            return value;
        }

        /// <summary>Pastille de solde (icône + valeur). Retourne le Text de la valeur.</summary>
        public static Text BalancePill(Transform parent, string name, string glyph, Color glyphColor,
            float anchorX, float anchorY, float posX, float posY, float width = 250f, float height = 84f)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            PillBackground(rt, height);
            int glyphSize = Mathf.Clamp(Mathf.RoundToInt(height * 0.6f), 32, 52);
            Text icon = LabelAt(rt, "Icon", glyph, glyphSize, glyphColor, 0f, 0.5f, 16f, 2f, 76f, height);
            FitText(icon, 24);
            AddShadow(icon, 0f, -3f, 0.4f);
            Text value = PillValue(rt, width, height);
            AddShadow(value, 0f, -3f, 0.4f);
            return value;
        }

        /// <summary>Pastille de solde cadeaux (icône cadeau dessinée en code).</summary>
        public static Text GiftBalancePill(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, float width = 250f, float height = 84f)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            PillBackground(rt, height);
            float iconSize = Mathf.Min(58f, height - 20f);
            GiftIcon(rt, "GiftIcon", DesignSystem.CoralRed, DesignSystem.PremiumGold, 0f, 0.5f, 54f, 0f, iconSize);
            Text value = PillValue(rt, width, height);
            AddShadow(value, 0f, -3f, 0.4f);
            return value;
        }

        /// <summary>Petit badge coloré (SAUTE / GLISSE / ESQUIVE, NOUVEAU RECORD…).</summary>
        public static RectTransform Badge(Transform parent, string name, string text, Color background, Color labelColor,
            float anchorX, float anchorY, float posX, float posY, float width, float height, int fontSize = 40)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            int radius = (int)(height * 0.5f);
            AddSoftShadow(rt, radius, 0.9f);
            // Bordure assombrie de la couleur du badge : un badge
            // blanc/crème (tutoriel « ↓ GLISSE ! ») se détache enfin
            // de la chaussée claire, un badge doré des façades jaunes.
            PanelOn(rt, Shade(background, 0.68f), radius);
            RectTransform fillRt = Stretch(rt, "Fill", 3f);
            PanelOn(fillRt, background, Mathf.Max(8, radius - 3));
            AddGlossGradient(rt, 0.16f, radius, 0.55f);
            AddTopEdge(rt, radius, 0.4f);
            Text label = Label(rt, "Label", text, fontSize, labelColor);
            ApplyButtonFont(label);
            float marginX = Mathf.Clamp(height * 0.22f, 12f, 26f);
            label.rectTransform.offsetMin = new Vector2(marginX, 2f);
            label.rectTransform.offsetMax = new Vector2(-marginX, -2f);
            FitText(label, Mathf.Max(16, Mathf.RoundToInt(fontSize * 0.46f)));
            AddLabelContrast(label, labelColor);
            return rt;
        }

        /// <summary>
        /// Badge VIP / abonnement premium (héros MYTHIQUES Elaphe/Arsalan,
        /// circuits VIP Paris/New York) : pastille or PremiumGold, liseré
        /// nuit, texte nuit gras — lisible sur carte claire comme sombre,
        /// jamais tronqué ni déformé (FitText une ligne, marges internes
        /// fixes, hauteur réservée par l'appelant). Texte localisé par
        /// l'appelant (badge_vip / badge_subscription_required /
        /// badge_vip_circuit) ; largeur conseillée >= 120 pour "♛ VIP",
        /// >= 340 pour "♛ ABONNEMENT REQUIS" à fontSize 34.
        /// </summary>
        public static RectTransform VipBadge(Transform parent, string name, string text,
            float anchorX, float anchorY, float posX, float posY,
            float width, float height, int fontSize = 34)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            AddSoftShadow(rt, (int)(height * 0.5f), 0.9f);
            // Liseré nuit : détache l'or des fonds dorés/clairs des cartes VIP.
            PanelOn(rt, DesignSystem.MidnightNavy, (int)(height * 0.5f));
            RectTransform goldRt = Stretch(rt, "Gold", 3f);
            PanelOn(goldRt, DesignSystem.PremiumGold, Mathf.Max(8, (int)(height * 0.5f) - 3));
            AddGlossGradient(rt, 0.20f, (int)(height * 0.5f), 0.55f);
            AddTopEdge(rt, (int)(height * 0.5f), 0.45f);
            Text label = Label(rt, "Label", text, fontSize, DesignSystem.MidnightNavy);
            ApplyButtonFont(label);
            label.rectTransform.offsetMin = new Vector2(14f, 2f);
            label.rectTransform.offsetMax = new Vector2(-14f, -2f);
            FitText(label, Mathf.Max(16, Mathf.RoundToInt(fontSize * 0.5f)));
            return rt;
        }

        /// <summary>
        /// Icône signature des héros MYTHIQUES, fidèle au design validé et
        /// lisible en très petit (chips, HUD, listes) : disque aux couleurs
        /// du hoodie + étoile du bandeau (Elaphe : disque turquoise,
        /// étoile rose ; Arsalan : disque bleu, étoile orange), anneau or
        /// premium. Ne remplace jamais le portrait fidèle
        /// (HeroPortraitProvider) : marqueur d'identité à côté de lui.
        /// heroId inconnu -> étoile or sur nuit (jamais les couleurs
        /// d'un autre héros présenté comme le sien).
        /// </summary>
        public static RectTransform HeroSignatureIcon(Transform parent, string name, string heroId,
            float anchorX, float anchorY, float posX, float posY, float size)
        {
            string id = string.IsNullOrEmpty(heroId) ? "" : heroId.ToLowerInvariant();
            Color disc = DesignSystem.MidnightNavy;
            Color star = DesignSystem.PremiumGold;
            if (id == "elaphe")
            {
                disc = DesignSystem.Hex(0x12B5C9); // hoodie turquoise/cyan
                star = DesignSystem.Hex(0xF04E8C); // étoile rose du bandeau
            }
            else if (id == "arsalan")
            {
                disc = DesignSystem.Hex(0x1E9BD7); // hoodie bleu
                star = DesignSystem.Hex(0xF97316); // étoile orange du bandeau
            }
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, size, size);
            RectTransform discRt = Stretch(rt, "Disc");
            var discImage = discRt.gameObject.AddComponent<Image>();
            discImage.sprite = CircleSprite();
            discImage.color = disc;
            discImage.raycastTarget = false;
            // Étoile centrée à 62 % : marge franche, jamais coupée par l'anneau.
            RectTransform starRt = Rect(rt, "Star", 0.5f, 0.5f, 0f, 0f, size * 0.62f, size * 0.62f);
            var starImage = starRt.gameObject.AddComponent<Image>();
            starImage.sprite = SparkleSprite();
            starImage.color = star;
            starImage.preserveAspect = true;
            starImage.raycastTarget = false;
            RectTransform ringRt = Stretch(rt, "Ring");
            var ring = ringRt.gameObject.AddComponent<Image>();
            ring.sprite = RingSprite();
            ring.color = DesignSystem.PremiumGold;
            ring.raycastTarget = false;
            return rt;
        }

        /// <summary>Barre de progression arrondie avec remplissage animé.</summary>
        public static UiGauge ProgressBar(Transform parent, string name, Color fillColor,
            float anchorX, float anchorY, float posX, float posY, float width, float height)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            int radius = (int)(height * 0.5f);
            // 5.0.0 : piste nuit profonde bordée clair — la jauge du
            // bandeau pouvoir / poursuite reste lisible même à 10 %
            // sur chaussée claire (avant : piste translucide délavée).
            PanelOn(rt, new Color(1f, 1f, 1f, 0.28f), radius);
            RectTransform trackRt = Stretch(rt, "Track", 2f);
            PanelOn(trackRt, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.82f),
                Mathf.Max(6, radius - 2));

            RectTransform fillTrack = Stretch(rt, "FillTrack", 5f);
            RectTransform fillRt = Stretch(fillTrack, "Fill");
            fillRt.anchorMax = new Vector2(0.0001f, 1f);
            Image fill = PanelOn(fillRt, fillColor, (int)(Mathf.Max(height - 10f, 8f) * 0.5f));
            // Reflet verre en surcouche fixe (piste + remplissage) :
            // un enfant du remplissage animé se retournait en bande
            // parasite quand la jauge approchait 0 %.
            AddGlossGradient(rt, 0.14f, radius, 0.62f);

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
            AddSoftShadow(rt, 46, 0.8f);
            Image track = PanelOn(rt, DesignSystem.SuccessGreen, 46);
            track.raycastTarget = true;
            AddGlossGradient(rt, 0.18f, 46, 0.55f);
            AddTopEdge(rt, 46, 0.4f);

            Text state = LabelAt(rt, "State", string.Empty, 34, DesignSystem.SoftWhite, 0.5f, 0.5f, -38f, 0f, 90f, 92f);
            AddShadow(state, 0f, -2f, 0.35f);

            RectTransform knobRt = Rect(rt, "Knob", 0.5f, 0.5f, 34f, 0f, 76f, 76f);
            var knob = knobRt.gameObject.AddComponent<Image>();
            knob.sprite = CircleSprite();
            knob.color = DesignSystem.SoftWhite;
            knob.raycastTarget = false;
            AddShadow(knob, 0f, -4f, 0.35f);
            RectTransform knobGlossRt = Stretch(knobRt, "Gloss");
            knobGlossRt.anchorMin = new Vector2(0.2f, 0.6f);
            knobGlossRt.anchorMax = new Vector2(0.8f, 0.92f);
            knobGlossRt.offsetMin = Vector2.zero;
            knobGlossRt.offsetMax = Vector2.zero;
            var knobGloss = knobGlossRt.gameObject.AddComponent<Image>();
            knobGloss.sprite = CircleSprite();
            knobGloss.color = new Color(1f, 1f, 1f, 0.55f);
            knobGloss.raycastTarget = false;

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
            PanelOn(trackRt, new Color(1f, 1f, 1f, 0.25f), 15);
            RectTransform trackInnerRt = Stretch(trackRt, "TrackInner", 2f);
            PanelOn(trackInnerRt, DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.85f), 13);

            RectTransform fillAreaRt = Rect(rt, "FillArea", 0.5f, 0.5f, 0f, 0f, width - 24f, 30f);
            RectTransform fillRt = Stretch(fillAreaRt, "Fill");
            Image fill = PanelOn(fillRt, DesignSystem.ElectricCyan, 15);
            // Reflet fixe sur la piste (même raison que ProgressBar).
            RectTransform trackGlossRt = Rect(rt, "Gloss", 0.5f, 0.5f, 0f, 7f, Mathf.Max(10f, width - 40f), 14f);
            trackGlossRt.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var trackGloss = trackGlossRt.gameObject.AddComponent<Image>();
            trackGloss.sprite = VerticalGradientSprite();
            trackGloss.color = new Color(1f, 1f, 1f, 0.22f);
            trackGloss.raycastTarget = false;

            RectTransform handleAreaRt = Rect(rt, "HandleArea", 0.5f, 0.5f, 0f, 0f, width - 64f, 84f);
            RectTransform handleRt = Rect(handleAreaRt, "Handle", 0f, 0.5f, 0f, 0f, 64f, 64f);
            var handle = handleRt.gameObject.AddComponent<Image>();
            handle.sprite = CircleSprite();
            handle.preserveAspect = true; // poignée ronde, jamais ovale étirée
            handle.color = DesignSystem.SoftWhite;
            AddShadow(handle, 0f, -4f, 0.4f);
            RectTransform dotRt = Stretch(handleRt, "Dot", 20f);
            var dot = dotRt.gameObject.AddComponent<Image>();
            dot.sprite = CircleSprite();
            dot.preserveAspect = true;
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
        private static readonly Dictionary<string, Sprite> PortraitCache =
            new Dictionary<string, Sprite>();

        /// <summary>
        /// Résolution UNIQUE du portrait d'un héros par heroId :
        /// 1) provider branché par l'équipe personnages
        ///    (UiIntegration.HeroPortraitProvider),
        /// 2) Resources/Portraits/hero_&lt;id&gt; (Sprite, sinon Texture2D),
        /// 3) null -> avatar de repli dessiné en code.
        /// Jamais le portrait d'un autre héros : la clé est l'id exact.
        /// </summary>
        public static Sprite ResolveHeroPortraitSprite(string heroId, int skinIndex = 0)
        {
            if (string.IsNullOrEmpty(heroId)) return null;
            string id = heroId.ToLowerInvariant();
            string cacheKey = id + "_" + skinIndex;
            Sprite cached;
            if (PortraitCache.TryGetValue(cacheKey, out cached)) return cached;
            Sprite sprite = null;
            if (UiIntegration.HeroPortraitProvider != null)
            {
                try { sprite = UiIntegration.HeroPortraitProvider(id); }
                catch { sprite = null; }
            }
            // Portraits fidèles rendus depuis les modèles 3D (équipe
            // personnages) : source principale, par heroId + tenue.
            if (sprite == null)
            {
                try { sprite = HeroPortraitProvider.GetPortraitSprite(id, skinIndex); }
                catch { sprite = null; }
            }
            if (sprite == null) sprite = Resources.Load<Sprite>("Portraits/hero_" + id);
            if (sprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Portraits/hero_" + id);
                if (texture != null)
                    sprite = Sprite.Create(texture,
                        new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), 100f);
            }
            // Ne pas mettre null en cache : si le provider portraits est
            // branché après un premier affichage, il doit prendre effet.
            if (sprite != null) PortraitCache[cacheKey] = sprite;
            return sprite;
        }

        /// <summary>
        /// Portrait héros affiché partout où un avatar héros apparaît
        /// (sélection, boutique, accueil, aide, game over) : sprite
        /// fidèle du héros si disponible, sinon avatar de repli aux
        /// couleurs du héros. Même géométrie que HeroAvatarColors.
        /// </summary>
        public static RectTransform HeroPortrait(Transform parent, string name, string heroId,
            Color primary, Color secondary, Color accent,
            float anchorX, float anchorY, float posX, float posY, float size,
            bool santaBeard = false, int skinIndex = 0)
        {
            Sprite sprite = ResolveHeroPortraitSprite(heroId, skinIndex);
            if (sprite == null)
                return HeroAvatarColors(parent, name, primary, secondary, accent,
                    anchorX, anchorY, posX, posY, size, santaBeard: santaBeard);
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, size, size);
            // Présentation soignée et FIDÈLE : disque nuit + anneau
            // accent derrière, portrait du modèle 3D du héros tel
            // quel (aucune teinte, aucun recoloriage) par-dessus.
            RectTransform haloRt = Stretch(rt, "Halo", -size * 0.06f);
            var halo = haloRt.gameObject.AddComponent<Image>();
            halo.sprite = CircleSprite();
            halo.color = DesignSystem.WithAlpha(accent, 0.28f);
            halo.raycastTarget = false;
            RectTransform discRt = Stretch(rt, "PortraitDisc", size * 0.015f);
            var disc = discRt.gameObject.AddComponent<Image>();
            disc.sprite = CircleSprite();
            disc.color = DesignSystem.WithAlpha(DesignSystem.MidnightNavy, 0.88f);
            disc.raycastTarget = false;
            RectTransform imageRt = Stretch(rt, "Portrait", size * 0.03f);
            var image = imageRt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white; // jamais teinté/recoloré
            image.preserveAspect = true;
            image.raycastTarget = false;
            RectTransform ringRt = Stretch(rt, "PortraitRing", size * 0.005f);
            var ring = ringRt.gameObject.AddComponent<Image>();
            ring.sprite = RingSprite();
            ring.color = DesignSystem.WithAlpha(accent, 0.85f);
            ring.raycastTarget = false;
            return rt;
        }

        public static RectTransform HeroAvatar(Transform parent, string name, HeroDefinition hero,
            float anchorX, float anchorY, float posX, float posY, float size,
            Color? primaryOverride = null, Color? secondaryOverride = null, Color? accentOverride = null)
        {
            return HeroAvatarColors(parent, name,
                primaryOverride ?? hero.PrimaryColor,
                secondaryOverride ?? hero.SecondaryColor,
                accentOverride ?? hero.AccentColor,
                anchorX, anchorY, posX, posY, size, santaBeard: false);
        }

        /// <summary>Avatar héros aux couleurs libres (Santa, skins, vignettes sélection).</summary>
        public static RectTransform HeroAvatarColors(Transform parent, string name,
            Color primary, Color secondary, Color accent,
            float anchorX, float anchorY, float posX, float posY, float size,
            bool santaBeard = false)
        {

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

            if (santaBeard)
            {
                // Barbe blanche de Santa par-dessus le bas du visage.
                RectTransform beardRt = Rect(rt, "Beard", 0.5f, 0.5f, 0f, -size * 0.02f,
                    size * 0.50f, size * 0.42f);
                PanelOn(beardRt, DesignSystem.SoftWhite, (int)(size * 0.20f));
                MakeDot(rt, 0f, size * 0.10f, size * 0.10f, DesignSystem.Hex(0xE88B7D)); // nez
            }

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
        // Identité ELARUSH : logo duo Ela+garçon validé (4.0.2)
        // ------------------------------------------------------------------
        private static Sprite _logoSprite;
        private static bool _logoSearched;

        /// <summary>
        /// Logo officiel ELARUSH (carte carrée coins arrondis, duo
        /// Ela+garçon, ELA/RUSH, ENDLESS RUNNER) depuis
        /// Resources/Identity/logo_elarush.png. Retourne null si
        /// l'asset est absent : titre texte de repli. Ratio 1:1.
        /// </summary>
        public static RectTransform LogoImage(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, float width)
        {
            if (!_logoSearched)
            {
                _logoSearched = true;
                Sprite sprite = Resources.Load<Sprite>("Identity/logo_elarush");
                if (sprite == null)
                {
                    Texture2D texture = Resources.Load<Texture2D>("Identity/logo_elarush");
                    if (texture != null)
                        sprite = Sprite.Create(texture,
                            new Rect(0f, 0f, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f), 100f);
                }
                _logoSprite = sprite;
            }
            if (_logoSprite == null) return null;
            float height = width; // logo ELARUSH carré 1:1
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = _logoSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            AddShadow(image, 0f, -8f, 0.45f);
            return rt;
        }

        /// <summary>Panneau « verre gelé » 5.0.0 : ombre douce, liseré
        /// cyan, fond bleu nuit quasi opaque (0,94 — le bandeau
        /// pouvoir « Invincibilité » restait translucide sur le ciel
        /// de Paris et le titre du décor transparaissait dedans),
        /// reflet dégradé + arête de lumière + assise sombre en bas.
        /// Le contenu ajouté par l'appelant se pose au-dessus.</summary>
        public static RectTransform FrozenGlassPanel(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, float width, float height,
            int radius = 48)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            int safeRadius = Mathf.Min(radius, Mathf.Max(8, (int)(Mathf.Min(width, height) * 0.5f) - 2));
            AddSoftShadow(rt, safeRadius, 0.9f);
            RectTransform bgRt = Stretch(rt, "GlassBg");
            PanelOn(bgRt, DesignSystem.WithAlpha(DesignSystem.ElectricCyan, 0.55f), safeRadius);
            RectTransform fillRt = Stretch(bgRt, "Fill", 3f);
            PanelOn(fillRt, DesignSystem.WithAlpha(DesignSystem.DeepBlue, 0.94f),
                Mathf.Max(8, safeRadius - 3));
            AddBottomShadeGradient(rt, 0.22f, safeRadius);
            AddGlossGradient(rt, 0.11f, safeRadius, 0.55f);
            AddTopEdge(rt, safeRadius, 0.45f);
            return rt;
        }

        /// <summary>Ruban rouge festif bordé or (sous-titre du logo, victoires).</summary>
        public static RectTransform RibbonBanner(Transform parent, string name, string text,
            float anchorX, float anchorY, float posX, float posY, float width, float height,
            int fontSize = 44)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            // Pans latéraux du ruban.
            RectTransform leftTail = Rect(rt, "TailLeft", 0f, 0.5f, -26f, -12f, 110f, height * 0.72f);
            leftTail.localRotation = Quaternion.Euler(0f, 0f, 14f);
            PanelOn(leftTail, DesignSystem.Hex(0xB91C2E), 18);
            RectTransform rightTail = Rect(rt, "TailRight", 1f, 0.5f, 26f, -12f, 110f, height * 0.72f);
            rightTail.localRotation = Quaternion.Euler(0f, 0f, -14f);
            PanelOn(rightTail, DesignSystem.Hex(0xB91C2E), 18);
            OutlinePanel(rt, "RibbonBg", DesignSystem.CoralRed, DesignSystem.PremiumGold,
                (int)(height * 0.32f), 5f);
            Text label = Label(rt, "RibbonText", text, fontSize, DesignSystem.SoftWhite);
            ApplyButtonFont(label);
            label.rectTransform.offsetMin = new Vector2(28f, 2f);
            label.rectTransform.offsetMax = new Vector2(-28f, -2f);
            FitText(label, Mathf.Max(20, Mathf.RoundToInt(fontSize * 0.55f)));
            AddLabelContrast(label, DesignSystem.SoftWhite);
            return rt;
        }

        /// <summary>Pièce dorée étoilée dessinée en code (monnaie pièces).</summary>
        public static RectTransform CoinIcon(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, float size)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, size, size);
            var coin = rt.gameObject.AddComponent<Image>();
            coin.sprite = CircleSprite();
            coin.color = DesignSystem.PremiumGold;
            coin.raycastTarget = false;
            RectTransform ringRt = Stretch(rt, "CoinRing", size * 0.10f);
            var ring = ringRt.gameObject.AddComponent<Image>();
            ring.sprite = RingSprite();
            ring.color = DesignSystem.Hex(0xB97A0A);
            ring.raycastTarget = false;
            Text star = Label(rt, "CoinStar", "★", Mathf.RoundToInt(size * 0.52f), DesignSystem.Hex(0xB97A0A));
            star.raycastTarget = false;
            return rt;
        }

        /// <summary>Pastille de solde pièces. Retourne le Text de la valeur.</summary>
        public static Text CoinBalancePill(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY, float width = 250f, float height = 84f)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            PillBackground(rt, height);
            CoinIcon(rt, "CoinIcon", 0f, 0.5f, 52f, 0f, Mathf.Min(58f, height - 20f));
            Text value = PillValue(rt, width, height);
            AddShadow(value, 0f, -3f, 0.4f);
            return value;
        }

        /// <summary>
        /// Ligne de jauge de statistique (Vitesse/Saut/Pouvoir) : libellé,
        /// barre, pourcentage (gauge.Label). Retourne la jauge.
        /// </summary>
        public static UiGauge StatGaugeRow(Transform parent, string name, string label,
            float anchorX, float anchorY, float posX, float posY, float width, Color fillColor)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, 58f);
            Text caption = LabelAt(rt, "Caption", label, 36, DesignSystem.SoftWhite,
                0f, 0.5f, 0f, 0f, 230f, 58f, TextAnchor.MiddleLeft);
            FitText(caption, 24);
            AddShadow(caption, 0f, -3f, 0.4f);
            UiGauge gauge = ProgressBar(rt, "Gauge", fillColor,
                0f, 0.5f, 240f + (width - 370f) * 0.5f, 0f, width - 370f, 30f);
            Text percent = LabelAt(rt, "Percent", "0 %", 40, fillColor,
                1f, 0.5f, 0f, 0f, 120f, 58f, TextAnchor.MiddleRight);
            ApplyButtonFont(percent);
            FitText(percent, 24);
            AddShadow(percent, 0f, -3f, 0.4f);
            gauge.Label = percent;
            return gauge;
        }

        /// <summary>
        /// Bande diagonale colorée. ATTENTION 3.1 : posée sur le Canvas
        /// overlay, elle passe DEVANT le héros 3D — ne l'utiliser qu'aux
        /// bords extrêmes, hors silhouette (rails de sélection), jamais
        /// en panneau central (bug captures Redmi 3.0.0).
        /// </summary>
        public static Image DiagonalPanel(Transform parent, string name, Color color,
            float anchorX, float anchorY, float posX, float posY, float width, float height,
            float angleDegrees = -12f)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            rt.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);
            Image image = PanelOn(rt, color, 36);
            image.raycastTarget = false;
            RectTransform edgeRt = Stretch(rt, "Edge");
            edgeRt.anchorMin = new Vector2(0.94f, 0f);
            edgeRt.anchorMax = Vector2.one;
            edgeRt.offsetMin = Vector2.zero;
            edgeRt.offsetMax = Vector2.zero;
            PanelOn(edgeRt, new Color(1f, 1f, 1f, 0.35f), 8);
            return image;
        }

        /// <summary>Halo radial teinté (lumière d'ambiance, aura).</summary>
        public static Image Glow(Transform parent, string name, Color color,
            float anchorX, float anchorY, float posX, float posY, float width, float height)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = RadialGlowSprite();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// Fond cinématographique des écrans de présentation (accueil,
        /// sélection) : lumière golden hour chaude en haut, néons cyan /
        /// magenta sur les côtés, profondeur colorée. À poser en premier
        /// enfant (au-dessus du 3D, sous le contenu). Aucune interaction.
        /// </summary>
        public static void CinematicBackdrop(Transform screen, Color accent)
        {
            // Voile coloré global : saturation chaude haut / froide bas.
            RectTransform warmRt = Rect(screen, "GoldenHour", 0.5f, 1f, 0f, -260f, 1500f, 1150f);
            var warm = warmRt.gameObject.AddComponent<Image>();
            warm.sprite = RadialGlowSprite();
            // 5.0.0 : halos réduits d'environ un tiers — sur l'accueil
            // déjà chargé, ils délavaient le décor et les panneaux.
            warm.color = new Color(1f, 0.62f, 0.28f, 0.19f);
            warm.raycastTarget = false;
            Glow(screen, "NeonLeft", new Color(0.15f, 0.75f, 1f, 0.15f),
                0f, 0.62f, -60f, 0f, 760f, 1300f);
            Glow(screen, "NeonRight", new Color(1f, 0.30f, 0.72f, 0.11f),
                1f, 0.55f, 60f, 0f, 760f, 1300f);
            Glow(screen, "AccentGlow", DesignSystem.WithAlpha(accent, 0.10f),
                0.5f, 0.52f, 0f, 0f, 1050f, 1050f);
        }

        /// <summary>
        /// Rayons de soleil tournants + halo derrière le héros ou le logo
        /// (composition trailer). Retourne le conteneur.
        /// </summary>
        public static RectTransform HeroBurst(Transform parent, string name, Color color,
            float anchorX, float anchorY, float posX, float posY, float size)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, size, size);
            var rays = rt.gameObject.AddComponent<Image>();
            rays.sprite = SunburstSprite();
            rays.color = DesignSystem.WithAlpha(color, 0.20f);
            rays.raycastTarget = false;
            rt.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 5f;
            RectTransform haloRt = Stretch(rt, "Halo", size * 0.16f);
            var halo = haloRt.gameObject.AddComponent<Image>();
            halo.sprite = RadialGlowSprite();
            halo.color = DesignSystem.WithAlpha(color, 0.24f);
            halo.raycastTarget = false;
            return rt;
        }

        /// <summary>Étincelles d'ambiance plein écran.</summary>
        public static RectTransform Sparkles(Transform parent, string name, int count = 26)
        {
            RectTransform rt = Stretch(parent, name);
            // 5.0.0 : Count réglé AVANT activation — OnEnable construit
            // les étincelles dès l'ajout du composant, l'ancien code
            // réglait Count trop tard (toujours 26, quel que soit l'appel).
            rt.gameObject.SetActive(false);
            rt.gameObject.AddComponent<UiSparkles>().Count = count;
            rt.gameObject.SetActive(true);
            return rt;
        }

        /// <summary>
        /// Vignette cinéma plein écran, à poser en DERNIER enfant :
        /// assombrit les bords, concentre l'œil sur le héros/logo.
        /// </summary>
        public static Image Vignette(Transform parent, float alpha = 0.55f)
        {
            RectTransform rt = Stretch(parent, "CinematicVignette");
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = VignetteSprite();
            image.color = new Color(0.02f, 0.03f, 0.10f, alpha);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Neige animée plein écran (à poser en premier enfant d'un écran menu).</summary>
        public static RectTransform Snowfall(Transform parent, string name, int flakeCount = 42)
        {
            RectTransform rt = Stretch(parent, name);
            // Même correction que Sparkles : FlakeCount avant OnEnable.
            rt.gameObject.SetActive(false);
            var snowfall = rt.gameObject.AddComponent<UiSnowfall>();
            snowfall.FlakeCount = flakeCount;
            rt.gameObject.SetActive(true);
            return rt;
        }

        // ------------------------------------------------------------------
        // Ajouts 5.0.0 (API nouvelle, rien d'existant modifié)
        // ------------------------------------------------------------------
        /// <summary>
        /// Panneau verre premium générique : ombre douce, liseré
        /// accent, fond bleu nuit quasi opaque, assise sombre, reflet
        /// dégradé, arête de lumière. À utiliser pour les cartes HUD /
        /// accueil à la place d'un Panel plat + OutlinePanel empilés
        /// à la main. Le contenu ajouté ensuite se pose au-dessus ;
        /// prévoir ~28 px de marge interne pour le texte.
        /// </summary>
        public static RectTransform GlassPanel(Transform parent, string name,
            float anchorX, float anchorY, float posX, float posY,
            float width, float height, Color accent,
            int radius = 40, float fillAlpha = 0.93f)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            int safeRadius = Mathf.Min(radius,
                Mathf.Max(8, (int)(Mathf.Min(width, height) * 0.5f) - 2));
            AddSoftShadow(rt, safeRadius, 0.9f);
            PanelOn(rt, DesignSystem.WithAlpha(accent, 0.55f), safeRadius);
            RectTransform fillRt = Stretch(rt, "Fill", 3f);
            PanelOn(fillRt, DesignSystem.WithAlpha(DesignSystem.DeepBlue, fillAlpha),
                Mathf.Max(8, safeRadius - 3));
            AddBottomShadeGradient(rt, 0.22f, safeRadius);
            AddGlossGradient(rt, 0.11f, safeRadius, 0.55f);
            AddTopEdge(rt, safeRadius, 0.45f);
            return rt;
        }

        /// <summary>
        /// Bandeau HUD une ligne (tutoriel, danger/poursuite, pouvoir
        /// actif) : pilule verre, libellé auto-fit à gauche et valeur
        /// droite (« 6 s », « 4 m ») dans des zones RÉSERVÉES qui ne
        /// se recouvrent jamais, quelle que soit la langue/longueur.
        /// rightText vide = libellé centré pleine largeur.
        /// L'appelant peut recolorer rightLabel, ou ajouter une icône
        /// enfant à gauche en décalant label.rectTransform.offsetMin.x.
        /// </summary>
        public static RectTransform HudBanner(Transform parent, string name,
            string text, string rightText, Color background, Color labelColor,
            float anchorX, float anchorY, float posX, float posY,
            float width, float height, int fontSize,
            out Text label, out Text rightLabel)
        {
            RectTransform rt = Rect(parent, name, anchorX, anchorY, posX, posY, width, height);
            int radius = Mathf.Min(52, (int)(height * 0.5f));
            AddSoftShadow(rt, radius, 0.95f);
            PanelOn(rt, Shade(background, 0.66f), radius);
            RectTransform fillRt = Stretch(rt, "Fill", 3f);
            PanelOn(fillRt, background, Mathf.Max(8, radius - 3));
            AddBottomShadeGradient(rt, 0.18f, radius);
            AddGlossGradient(rt, 0.14f, radius, 0.55f);
            AddTopEdge(rt, radius, 0.45f);

            bool hasRight = !string.IsNullOrEmpty(rightText);
            float rightReserve = hasRight ? 158f : 36f;
            label = Label(rt, "Label", text, fontSize, labelColor,
                hasRight ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            ApplyButtonFont(label);
            label.rectTransform.offsetMin = new Vector2(36f, 2f);
            label.rectTransform.offsetMax = new Vector2(-rightReserve, -2f);
            FitText(label, Mathf.Max(18, Mathf.RoundToInt(fontSize * 0.5f)));
            AddLabelContrast(label, labelColor);

            rightLabel = Label(rt, "RightLabel", rightText ?? string.Empty,
                fontSize, labelColor, TextAnchor.MiddleRight);
            ApplyButtonFont(rightLabel);
            // Ancré à droite : la zone suit un éventuel
            // redimensionnement du bandeau par le layout responsive.
            rightLabel.rectTransform.anchorMin = new Vector2(1f, 0f);
            rightLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightLabel.rectTransform.offsetMin = new Vector2(-158f, 2f);
            rightLabel.rectTransform.offsetMax = new Vector2(-30f, -2f);
            FitText(rightLabel, Mathf.Max(18, Mathf.RoundToInt(fontSize * 0.5f)));
            AddLabelContrast(rightLabel, labelColor);
            rightLabel.gameObject.SetActive(hasRight);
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
            // Échelle de repos préservée (V4) : un élément resserré par le
            // layout responsive (0,88/0,92) ne doit pas revenir à 1.
            Vector3 baseScale = rt.localScale;
            if (baseScale.x < 0.2f || baseScale.y < 0.2f) baseScale = Vector3.one;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.LerpUnclamped(fromScale, 1f, EaseOutBack(Mathf.Clamp01(t / duration)));
                rt.localScale = baseScale * s;
                yield return null;
            }
            rt.localScale = baseScale;
        }

        private static readonly Dictionary<RectTransform, Vector2> SlideBasePositions =
            new Dictionary<RectTransform, Vector2>();

        /// <summary>Entrée d'écran : glissement horizontal + fondu (transition premium).</summary>
        public static IEnumerator SlideIn(RectTransform rt, CanvasGroup group,
            float fromOffsetX = 90f, float duration = 0.32f)
        {
            if (rt == null) yield break;
            // Position de conception mémorisée : relancer la transition en
            // plein glissement ne doit pas décaler l'écran définitivement.
            Vector2 basePos;
            if (!SlideBasePositions.TryGetValue(rt, out basePos))
            {
                basePos = rt.anchoredPosition;
                SlideBasePositions[rt] = basePos;
            }
            float t = 0f;
            if (group != null) group.alpha = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseOutCubic(Mathf.Clamp01(t / duration));
                rt.anchoredPosition = basePos + new Vector2(fromOffsetX * (1f - k), 0f);
                if (group != null) group.alpha = k;
                yield return null;
            }
            rt.anchoredPosition = basePos;
            if (group != null) group.alpha = 1f;
        }
    }
}
