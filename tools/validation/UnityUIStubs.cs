// Stubs UnityEngine.UI + EventSystems — VALIDATION UNIQUEMENT (hors Assets/).
using System;
using System.Collections.Generic;
using UnityEngine.Events;

namespace UnityEngine.EventSystems
{
    public class BaseEventData
    {
        public GameObject selectedObject { get; set; }
        public bool used { get; private set; }
        public void Use() { used = true; }
        public BaseEventData(EventSystem eventSystem) { }
    }
    public enum PointerEventDataInputButton { Left, Right, Middle }
    public class PointerEventData : BaseEventData
    {
        public PointerEventData(EventSystem eventSystem) : base(eventSystem) { }
        public int pointerId;
        public Vector2 position;
        public Vector2 delta;
        public Vector2 pressPosition;
        public Vector2 scrollDelta;
        public bool eligibleForClick;
        public int clickCount;
        public float clickTime;
        public PointerEventDataInputButton button;
        public Camera enterEventCamera;
        public Camera pressEventCamera;
        public GameObject pointerEnter;
        public GameObject pointerPress;
        public GameObject rawPointerPress;
        public GameObject pointerDrag;
        public GameObject pointerCurrentRaycastGo { get { return pointerEnter; } }
        public RaycastResult pointerCurrentRaycast;
        public RaycastResult pointerPressRaycast;
        public bool dragging;
        public bool IsPointerMoving() { return delta.sqrMagnitude > 0f; }
        public bool IsScrolling() { return scrollDelta.sqrMagnitude > 0f; }
    }
    public struct RaycastResult
    {
        public GameObject gameObject;
        public float distance;
        public float index;
        public int depth;
        public int sortingLayer;
        public int sortingOrder;
        public Vector3 worldPosition;
        public Vector3 worldNormal;
        public Vector2 screenPosition;
        public int displayIndex;
        public bool isValid { get { return gameObject != null; } }
        public void Clear() { gameObject = null; }
    }
    public interface IEventSystemHandler { }
    public interface IPointerEnterHandler : IEventSystemHandler { void OnPointerEnter(PointerEventData eventData); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData eventData); }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData eventData); }
    public interface IBeginDragHandler : IEventSystemHandler { void OnBeginDrag(PointerEventData eventData); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData eventData); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData eventData); }
    public interface IScrollHandler : IEventSystemHandler { void OnScroll(PointerEventData eventData); }
    public interface ISelectHandler : IEventSystemHandler { void OnSelect(BaseEventData eventData); }
    public interface IDeselectHandler : IEventSystemHandler { void OnDeselect(BaseEventData eventData); }
    public interface ISubmitHandler : IEventSystemHandler { void OnSubmit(BaseEventData eventData); }
    public interface ICancelHandler : IEventSystemHandler { void OnCancel(BaseEventData eventData); }
    public interface IMoveHandler : IEventSystemHandler { void OnMove(AxisEventData eventData); }
    public enum MoveDirection { Left, Up, Right, Down, None }
    public class AxisEventData : BaseEventData
    {
        public AxisEventData(EventSystem eventSystem) : base(eventSystem) { }
        public Vector2 moveVector;
        public MoveDirection moveDir;
    }
    public class UIBehaviour : MonoBehaviour
    {
        protected virtual void Awake() { }
        protected virtual void OnEnable() { }
        protected virtual void Start() { }
        protected virtual void OnDisable() { }
        protected virtual void OnDestroy() { }
        protected virtual void OnRectTransformDimensionsChange() { }
        protected virtual void OnBeforeTransformParentChanged() { }
        protected virtual void OnTransformParentChanged() { }
        protected virtual void OnDidApplyAnimationProperties() { }
        protected virtual void OnCanvasGroupChanged() { }
        protected virtual void OnCanvasHierarchyChanged() { }
        public bool IsActive() { return isActiveAndEnabled; }
        public bool IsDestroyed() { return false; }
    }
    public abstract class BaseRaycaster : UIBehaviour
    {
        public abstract Camera eventCamera { get; }
        public virtual int sortOrderPriority { get { return 0; } }
        public virtual int renderOrderPriority { get { return 0; } }
        public abstract void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList);
    }
    public class PhysicsRaycaster : BaseRaycaster
    {
        public override Camera eventCamera { get { return null; } }
        public LayerMask eventMask;
        public int maxRayIntersections;
        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) { }
    }
    public class Physics2DRaycaster : BaseRaycaster
    {
        public override Camera eventCamera { get { return null; } }
        public LayerMask eventMask;
        public int maxRayIntersections;
        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) { }
    }
    public abstract class BaseInputModule : UIBehaviour
    {
        protected EventSystem m_EventSystem;
        public EventSystem eventSystem { get { return m_EventSystem; } }
        public abstract void Process();
        public virtual bool IsPointerOverGameObject(int pointerId) { return false; }
        public virtual bool ShouldActivateModule() { return true; }
        public virtual void DeactivateModule() { }
        public virtual void ActivateModule() { }
        public virtual void UpdateModule() { }
    }
    public class PointerInputModule : BaseInputModule
    {
        public override void Process() { }
        protected class MouseState { }
    }
    public class StandaloneInputModule : PointerInputModule
    {
        public float horizontalAxisDeadZone;
        public float verticalAxisDeadZone;
        public float inputActionsPerSecond;
        public float repeatDelay;
        public string horizontalAxis;
        public string verticalAxis;
        public string submitButton;
        public string cancelButton;
        public bool forceModuleActive;
    }
    public class TouchInputModule : PointerInputModule { }
    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }
        public BaseInputModule currentInputModule { get { return null; } }
        public GameObject currentSelectedGameObject { get { return null; } }
        public GameObject firstSelectedGameObject;
        public bool sendNavigationEvents;
        public int pixelDragThreshold;
        public bool alreadySelecting { get { return false; } }
        public void SetSelectedGameObject(GameObject selected) { }
        public void SetSelectedGameObject(GameObject selected, BaseEventData pointer) { }
        public bool IsPointerOverGameObject() { return false; }
        public bool IsPointerOverGameObject(int pointerId) { return false; }
        public void RaycastAll(PointerEventData eventData, List<RaycastResult> raycastResults) { }
        public void UpdateModules() { }
    }
    public static class ExecuteEvents
    {
        public static bool Execute<T>(GameObject target, BaseEventData eventData, EventFunction<T> functor) where T : IEventSystemHandler { return false; }
        public delegate void EventFunction<T>(T handler, BaseEventData eventData);
        public static GameObject ExecuteHierarchy<T>(GameObject root, BaseEventData eventData, EventFunction<T> callbackFunction) where T : IEventSystemHandler { return null; }
        public static bool CanHandleEvent<T>(GameObject go) where T : IEventSystemHandler { return false; }
        public static GameObject GetEventHandler<T>(GameObject root) where T : IEventSystemHandler { return null; }
        public static EventFunction<IPointerClickHandler> pointerClickHandler { get { return null; } }
        public static EventFunction<IPointerDownHandler> pointerDownHandler { get { return null; } }
        public static EventFunction<IPointerUpHandler> pointerUpHandler { get { return null; } }
        public static EventFunction<IPointerEnterHandler> pointerEnterHandler { get { return null; } }
        public static EventFunction<IPointerExitHandler> pointerExitHandler { get { return null; } }
        public static EventFunction<IBeginDragHandler> beginDragHandler { get { return null; } }
        public static EventFunction<IDragHandler> dragHandler { get { return null; } }
        public static EventFunction<IEndDragHandler> endDragHandler { get { return null; } }
        public static EventFunction<IScrollHandler> scrollHandler { get { return null; } }
    }
}

namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;

    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public enum Unit { Centimeters, Millimeters, Inches, Points, Picas }
        public ScaleMode uiScaleMode;
        public float scaleFactor;
        public Vector2 referenceResolution;
        public ScreenMatchMode screenMatchMode;
        public float matchWidthOrHeight;
        public float referencePixelsPerUnit;
        public float dynamicPixelsPerUnit;
        public Unit physicalUnit;
        public float fallbackScreenDPI;
        public float defaultSpriteDPI;
    }
    public class GraphicRaycaster : BaseRaycaster
    {
        public override Camera eventCamera { get { return null; } }
        public bool ignoreReversedGraphics;
        public enum BlockingObjects { None, TwoD, ThreeD, All }
        public BlockingObjects blockingObjects;
        public LayerMask blockingMask;
        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) { }
    }
    public abstract class Graphic : UIBehaviour
    {
        public Color color { get; set; }
        public bool raycastTarget { get; set; }
        public RectTransform rectTransform { get { return null; } }
        public Canvas canvas { get { return null; } }
        public CanvasRenderer canvasRenderer { get { return null; } }
        public virtual Material material { get; set; }
        public virtual Material materialForRendering { get { return material; } }
        public virtual Texture mainTexture { get { return null; } }
        public virtual float depth { get { return 0f; } }
        public virtual void SetAllDirty() { }
        public virtual void SetLayoutDirty() { }
        public virtual void SetVerticesDirty() { }
        public virtual void SetMaterialDirty() { }
        public virtual void OnCullingChanged() { }
        public virtual bool Raycast(Vector2 sp, Camera eventCamera) { return true; }
        public virtual Vector2 PixelAdjustPoint(Vector2 point) { return point; }
        public virtual Rect GetPixelAdjustedRect() { return new Rect(); }
        public void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha) { }
        public void CrossFadeAlpha(float alpha, float duration, bool ignoreTimeScale) { }
        protected virtual void UpdateMaterial() { }
        protected virtual void UpdateGeometry() { }
    }
    public abstract class MaskableGraphic : Graphic
    {
        public bool maskable;
        public virtual void RecalculateClipping() { }
        public virtual void RecalculateMasking() { }
        public virtual Material GetModifiedMaterial(Material baseMaterial) { return baseMaterial; }
    }
    public class Image : MaskableGraphic
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public enum FillMethod { Horizontal, Vertical, Radial90, Radial180, Radial360 }
        public enum OriginHorizontal { Left, Right }
        public enum OriginVertical { Bottom, Top }
        public enum Origin90 { BottomLeft, TopLeft, TopRight, BottomRight }
        public enum Origin180 { Bottom, Left, Top, Right }
        public enum Origin360 { Bottom, Right, Top, Left }
        public Sprite sprite { get; set; }
        public Sprite overrideSprite { get; set; }
        public Type type;
        public bool preserveAspect;
        public bool fillCenter;
        public FillMethod fillMethod;
        public int fillOrigin;
        public float fillAmount;
        public bool fillClockwise;
        public float alphaHitTestMinimumThreshold;
        public float pixelsPerUnitMultiplier;
        public float pixelsPerUnit { get { return 100f; } }
        public override Texture mainTexture { get { return sprite != null ? sprite.texture : null; } }
        public void SetNativeSize() { }
    }
    public class RawImage : MaskableGraphic
    {
        public Texture texture { get; set; }
        public Rect uvRect;
        public override Texture mainTexture { get { return texture; } }
        public void SetNativeSize() { }
    }
    public class Text : MaskableGraphic
    {
        public string text { get; set; }
        public Font font { get; set; }
        public int fontSize;
        public FontStyle fontStyle;
        public float lineSpacing;
        public bool supportRichText;
        public TextAnchor alignment;
        public bool alignByGeometry;
        public HorizontalWrapMode horizontalOverflow;
        public VerticalWrapMode verticalOverflow;
        public bool resizeTextForBestFit;
        public int resizeTextMinSize;
        public int resizeTextMaxSize;
        public float preferredWidth { get { return 0f; } }
        public float preferredHeight { get { return 0f; } }
        public float minWidth { get { return 0f; } }
        public float minHeight { get { return 0f; } }
        public float flexibleWidth { get { return -1f; } }
        public float flexibleHeight { get { return -1f; } }
        public int layoutPriority { get { return 0; } }
        public TextGenerator cachedTextGenerator { get { return null; } }
        public override Texture mainTexture { get { return font != null && font.material != null ? font.material.mainTexture : null; } }
    }
    public class TextGenerator
    {
        public int characterCount { get { return 0; } }
        public int lineCount { get { return 0; } }
        public Rect rectExtents { get { return new Rect(); } }
        public void Invalidate() { }
    }
    [Serializable]
    public struct ColorBlock
    {
        public Color normalColor;
        public Color highlightedColor;
        public Color pressedColor;
        public Color selectedColor;
        public Color disabledColor;
        public float colorMultiplier;
        public float fadeDuration;
        public static ColorBlock defaultColorBlock { get { return new ColorBlock { normalColor = Color.white, highlightedColor = new Color(0.96f, 0.96f, 0.96f), pressedColor = new Color(0.78f, 0.78f, 0.78f), selectedColor = new Color(0.96f, 0.96f, 0.96f), disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f), colorMultiplier = 1f, fadeDuration = 0.1f }; } }
    }
    [Serializable]
    public struct Navigation
    {
        public enum Mode { None, Horizontal, Vertical, Automatic, Explicit }
        public Mode mode;
        public bool wrapAround;
        public Selectable selectOnUp;
        public Selectable selectOnDown;
        public Selectable selectOnLeft;
        public Selectable selectOnRight;
        public static Navigation defaultNavigation { get { return new Navigation { mode = Mode.Automatic }; } }
    }
    public class Selectable : UIBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public enum Transition { None, ColorTint, SpriteSwap, Animation }
        public bool interactable { get; set; }
        public Transition transition;
        public Graphic targetGraphic;
        public ColorBlock colors;
        public Navigation navigation;
        public bool isPointerDown { get { return false; } }
        public bool isPointerInside { get { return false; } }
        public bool hasSelection { get { return false; } }
        public virtual void OnPointerDown(PointerEventData eventData) { }
        public virtual void OnPointerUp(PointerEventData eventData) { }
        public virtual void OnPointerEnter(PointerEventData eventData) { }
        public virtual void OnPointerExit(PointerEventData eventData) { }
        public virtual void OnSelect(BaseEventData eventData) { }
        public virtual void OnDeselect(BaseEventData eventData) { }
        public virtual Selectable FindSelectable(Vector3 dir) { return null; }
        public virtual Selectable FindSelectableOnLeft() { return null; }
        public virtual Selectable FindSelectableOnRight() { return null; }
        public virtual Selectable FindSelectableOnUp() { return null; }
        public virtual Selectable FindSelectableOnDown() { return null; }
        public static Selectable[] allSelectablesArray { get { return new Selectable[0]; } }
        public static int allSelectableCount { get { return 0; } }
    }
    public class Button : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [Serializable] public class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick = new ButtonClickedEvent();
        public virtual void OnPointerClick(PointerEventData eventData) { }
        public virtual void OnSubmit(BaseEventData eventData) { }
    }
    public class Toggle : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [Serializable] public class ToggleEvent : UnityEvent<bool> { }
        public ToggleEvent onValueChanged = new ToggleEvent();
        public bool isOn { get; set; }
        public Graphic graphic;
        public ToggleGroup group;
        public void SetIsOnWithoutNotify(bool value) { }
        public virtual void OnPointerClick(PointerEventData eventData) { }
        public virtual void OnSubmit(BaseEventData eventData) { }
    }
    public class ToggleGroup : UIBehaviour
    {
        public bool allowSwitchOff;
        public IEnumerable<Toggle> ActiveToggles() { return new Toggle[0]; }
        public bool AnyTogglesOn() { return false; }
        public void SetAllTogglesOff() { }
        public void SetAllTogglesOff(bool sendCallback) { }
        public void RegisterToggle(Toggle toggle) { }
        public void UnregisterToggle(Toggle toggle) { }
        public void NotifyToggleOn(Toggle toggle) { }
        public void NotifyToggleOn(Toggle toggle, bool sendCallback) { }
    }
    public class Slider : Selectable, IBeginDragHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public enum Direction { LeftToRight, RightToLeft, BottomToTop, TopToBottom }
        [Serializable] public class SliderEvent : UnityEvent<float> { }
        public SliderEvent onValueChanged = new SliderEvent();
        public RectTransform fillRect;
        public RectTransform handleRect;
        public Direction direction;
        public float minValue;
        public float maxValue;
        public bool wholeNumbers;
        public float value { get; set; }
        public float normalizedValue { get; set; }
        public void SetValueWithoutNotify(float input) { }
        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnInitializePotentialDrag(PointerEventData eventData) { }
    }
    public interface IInitializePotentialDragHandler : IEventSystemHandler { void OnInitializePotentialDrag(PointerEventData eventData); }
    public class Scrollbar : Selectable, IBeginDragHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public enum Direction { LeftToRight, RightToLeft, BottomToTop, TopToBottom }
        [Serializable] public class ScrollEvent : UnityEvent<float> { }
        public ScrollEvent onValueChanged = new ScrollEvent();
        public RectTransform handleRect;
        public Direction direction;
        public float value { get; set; }
        public float size;
        public int numberOfSteps;
        public void SetValueWithoutNotify(float input) { }
        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnInitializePotentialDrag(PointerEventData eventData) { }
    }
    public class ScrollRect : UIBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IInitializePotentialDragHandler
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public enum ScrollbarVisibility { Permanent, AutoHide, AutoHideAndExpandViewport }
        [Serializable] public class ScrollRectEvent : UnityEvent<Vector2> { }
        public ScrollRectEvent onValueChanged = new ScrollRectEvent();
        public RectTransform content;
        public bool horizontal;
        public bool vertical;
        public MovementType movementType;
        public float elasticity;
        public bool inertia;
        public float decelerationRate;
        public float scrollSensitivity;
        public RectTransform viewport;
        public Scrollbar horizontalScrollbar;
        public Scrollbar verticalScrollbar;
        public ScrollbarVisibility horizontalScrollbarVisibility;
        public ScrollbarVisibility verticalScrollbarVisibility;
        public float horizontalScrollbarSpacing;
        public float verticalScrollbarSpacing;
        public Vector2 velocity;
        public Vector2 normalizedPosition { get; set; }
        public float horizontalNormalizedPosition { get; set; }
        public float verticalNormalizedPosition { get; set; }
        public void StopMovement() { }
        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnEndDrag(PointerEventData eventData) { }
        public virtual void OnScroll(PointerEventData eventData) { }
        public virtual void OnInitializePotentialDrag(PointerEventData eventData) { }
    }
    public class Dropdown : Selectable, IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        [Serializable] public class DropdownEvent : UnityEvent<int> { }
        [Serializable]
        public class OptionData
        {
            public string text;
            public Sprite image;
            public OptionData() { }
            public OptionData(string text) { this.text = text; }
            public OptionData(Sprite image) { this.image = image; }
            public OptionData(string text, Sprite image) { this.text = text; this.image = image; }
        }
        [Serializable] public class OptionDataList { public List<OptionData> options = new List<OptionData>(); }
        public DropdownEvent onValueChanged = new DropdownEvent();
        public RectTransform template;
        public Text captionText;
        public Image captionImage;
        public Text itemText;
        public Image itemImage;
        public List<OptionData> options = new List<OptionData>();
        public int value { get; set; }
        public void SetValueWithoutNotify(int input) { }
        public void RefreshShownValue() { }
        public void AddOptions(List<OptionData> options) { }
        public void AddOptions(List<string> options) { }
        public void AddOptions(List<Sprite> options) { }
        public void ClearOptions() { }
        public void Show() { }
        public void Hide() { }
        public virtual void OnPointerClick(PointerEventData eventData) { }
        public virtual void OnSubmit(BaseEventData eventData) { }
        public virtual void OnCancel(BaseEventData eventData) { }
    }
    public class InputField : Selectable, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, ISubmitHandler, IUpdateSelectedHandler
    {
        public enum ContentType { Standard, Autocorrected, IntegerNumber, DecimalNumber, Alphanumeric, Name, EmailAddress, Password, Pin, Custom }
        public enum InputType { Standard, AutoCorrect, Password }
        public enum LineType { SingleLine, MultiLineSubmit, MultiLineNewline }
        public enum CharacterValidation { None, Integer, Decimal, Alphanumeric, Name, EmailAddress }
        [Serializable] public class OnChangeEvent : UnityEvent<string> { }
        [Serializable] public class SubmitEvent : UnityEvent<string> { }
        public OnChangeEvent onValueChanged = new OnChangeEvent();
        public SubmitEvent onEndEdit = new SubmitEvent();
        public SubmitEvent onSubmit = new SubmitEvent();
        public Text textComponent;
        public Graphic placeholder;
        public string text { get; set; }
        public int characterLimit;
        public Color caretColor { get; set; }
        public int caretWidth { get; set; }
        public Color selectionColor { get; set; }
        public ContentType contentType;
        public InputType inputType;
        public LineType lineType;
        public CharacterValidation characterValidation;
        public bool readOnly;
        public bool isFocused { get { return false; } }
        public int caretPosition { get; set; }
        public int selectionAnchorPosition { get; set; }
        public int selectionFocusPosition { get; set; }
        public void SetTextWithoutNotify(string input) { }
        public void ActivateInputField() { }
        public void DeactivateInputField() { }
        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnEndDrag(PointerEventData eventData) { }
        public virtual void OnPointerClick(PointerEventData eventData) { }
        public virtual void OnSubmit(BaseEventData eventData) { }
        public virtual void OnUpdateSelected(BaseEventData eventData) { }
    }
    public interface IUpdateSelectedHandler : IEventSystemHandler { void OnUpdateSelected(BaseEventData eventData); }
    public abstract class LayoutGroup : UIBehaviour
    {
        public RectOffset padding;
        public TextAnchor childAlignment;
        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
        public virtual void SetLayoutHorizontal() { }
        public virtual void SetLayoutVertical() { }
        public float minWidth { get { return 0f; } }
        public float preferredWidth { get { return 0f; } }
        public float flexibleWidth { get { return -1f; } }
        public float minHeight { get { return 0f; } }
        public float preferredHeight { get { return 0f; } }
        public float flexibleHeight { get { return -1f; } }
        public int layoutPriority { get { return 0; } }
    }
    public class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing;
        public bool childForceExpandWidth;
        public bool childForceExpandHeight;
        public bool childControlWidth;
        public bool childControlHeight;
        public bool childScaleWidth;
        public bool childScaleHeight;
        public bool reverseArrangement;
    }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class GridLayoutGroup : LayoutGroup
    {
        public enum Corner { UpperLeft, UpperRight, LowerLeft, LowerRight }
        public enum Axis { Horizontal, Vertical }
        public enum Constraint { Flexible, FixedColumnCount, FixedRowCount }
        public Vector2 cellSize;
        public Vector2 spacing;
        public Corner startCorner;
        public Axis startAxis;
        public Constraint constraint;
        public int constraintCount;
    }
    public class ContentSizeFitter : UIBehaviour
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }
        public FitMode horizontalFit;
        public FitMode verticalFit;
        public void SetLayoutHorizontal() { }
        public void SetLayoutVertical() { }
    }
    public class AspectRatioFitter : UIBehaviour
    {
        public enum AspectMode { None, WidthControlsHeight, HeightControlsWidth, FitInParent, EnvelopeParent }
        public AspectMode aspectMode;
        public float aspectRatio;
    }
    public class LayoutElement : UIBehaviour
    {
        public bool ignoreLayout;
        public float minWidth;
        public float minHeight;
        public float preferredWidth;
        public float preferredHeight;
        public float flexibleWidth;
        public float flexibleHeight;
        public int layoutPriority;
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
    }
    public static class LayoutRebuilder
    {
        public static void ForceRebuildLayoutImmediate(RectTransform layoutRoot) { }
        public static void MarkLayoutForRebuild(RectTransform rect) { }
    }
    public static class LayoutUtility
    {
        public static float GetMinWidth(RectTransform rect) { return 0f; }
        public static float GetPreferredWidth(RectTransform rect) { return 0f; }
        public static float GetFlexibleWidth(RectTransform rect) { return -1f; }
        public static float GetMinHeight(RectTransform rect) { return 0f; }
        public static float GetPreferredHeight(RectTransform rect) { return 0f; }
        public static float GetFlexibleHeight(RectTransform rect) { return -1f; }
    }
    public abstract class BaseMeshEffect : UIBehaviour
    {
        public virtual void ModifyMesh(VertexHelper vh) { }
        public virtual void ModifyMesh(Mesh mesh) { }
    }
    public class VertexHelper : IDisposable
    {
        public int currentVertCount { get { return 0; } }
        public int currentIndexCount { get { return 0; } }
        public void Clear() { }
        public void Dispose() { }
        public void AddVert(Vector3 position, Color32 color, Vector2 uv0) { }
        public void AddVert(UIVertex vertex) { }
        public void AddTriangle(int idx0, int idx1, int idx2) { }
        public void PopulateUIVertex(ref UIVertex vertex, int i) { }
        public void SetUIVertex(UIVertex vertex, int i) { }
        public void FillMesh(Mesh mesh) { }
        public void GetUIVertexStream(List<UIVertex> stream) { }
        public void AddUIVertexTriangleStream(List<UIVertex> verts) { }
    }
    public struct UIVertex
    {
        public Vector3 position;
        public Vector3 normal;
        public Vector4 tangent;
        public Color32 color;
        public Vector2 uv0;
        public Vector2 uv1;
        public Vector2 uv2;
        public Vector2 uv3;
        public static UIVertex simpleVert { get { return new UIVertex { color = new Color32(255, 255, 255, 255) }; } }
    }
    public class Shadow : BaseMeshEffect
    {
        public Color effectColor;
        public Vector2 effectDistance;
        public bool useGraphicAlpha;
    }
    public class Outline : Shadow { }
    public class PositionAsUV1 : BaseMeshEffect { }
    public class Mask : UIBehaviour
    {
        public RectTransform rectTransform { get { return null; } }
        public bool showMaskGraphic;
        public Graphic graphic { get { return null; } }
        public bool MaskEnabled() { return true; }
    }
    public class RectMask2D : UIBehaviour
    {
        public RectTransform rectTransform { get { return null; } }
        public Vector4 padding;
        public Vector2Int softness;
        public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera) { return true; }
    }
    public class CanvasScalerStub { }
    public static class DefaultControls
    {
        public struct Resources
        {
            public Sprite standard;
            public Sprite background;
            public Sprite inputField;
            public Sprite knob;
            public Sprite checkmark;
            public Sprite dropdown;
            public Sprite mask;
        }
        public static GameObject CreatePanel(Resources resources) { return new GameObject("Panel"); }
        public static GameObject CreateButton(Resources resources) { return new GameObject("Button"); }
        public static GameObject CreateText(Resources resources) { return new GameObject("Text"); }
        public static GameObject CreateImage(Resources resources) { return new GameObject("Image"); }
        public static GameObject CreateRawImage(Resources resources) { return new GameObject("RawImage"); }
        public static GameObject CreateSlider(Resources resources) { return new GameObject("Slider"); }
        public static GameObject CreateScrollbar(Resources resources) { return new GameObject("Scrollbar"); }
        public static GameObject CreateToggle(Resources resources) { return new GameObject("Toggle"); }
        public static GameObject CreateInputField(Resources resources) { return new GameObject("InputField"); }
        public static GameObject CreateDropdown(Resources resources) { return new GameObject("Dropdown"); }
        public static GameObject CreateScrollView(Resources resources) { return new GameObject("Scroll View"); }
    }
}
