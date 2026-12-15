// Stubs UnityEngine — VALIDATION DE COMPILATION UNIQUEMENT (hors Assets/, jamais importés par Unity).
// Surface API usuelle Unity 6.3 pour compiler tous les scripts du projet avec csc/dotnet.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    // ---------- Attributs ----------
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SpaceAttribute : Attribute { public SpaceAttribute() { } public SpaceAttribute(float h) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } public RangeAttribute(int min, int max) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class MinAttribute : Attribute { public MinAttribute(float min) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class TextAreaAttribute : Attribute { public TextAreaAttribute() { } public TextAreaAttribute(int min, int max) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class MultilineAttribute : Attribute { public MultilineAttribute() { } public MultilineAttribute(int lines) { } }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } public RequireComponent(Type a, Type b) { } public RequireComponent(Type a, Type b, Type c) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string s) { } public AddComponentMenu(string s, int order) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class ExecuteInEditMode : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class ExecuteAlways : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; public int order; }
    [AttributeUsage(AttributeTargets.Method)] public sealed class ContextMenu : Attribute { public ContextMenu(string s) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class InspectorNameAttribute : Attribute { public InspectorNameAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class ColorUsageAttribute : Attribute { public ColorUsageAttribute(bool showAlpha) { } public ColorUsageAttribute(bool showAlpha, bool hdr) { } }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }

    // ---------- Base ----------
    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        public int GetInstanceID() { return 0; }
        public override string ToString() { return name ?? GetType().Name; }
        public static implicit operator bool(Object exists) { return exists != null; }
        public static bool operator ==(Object a, Object b) { return ReferenceEquals(a, b); }
        public static bool operator !=(Object a, Object b) { return !ReferenceEquals(a, b); }
        public override bool Equals(object other) { return ReferenceEquals(this, other); }
        public override int GetHashCode() { return base.GetHashCode(); }
        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static T Instantiate<T>(T original) where T : Object { return original; }
        public static T Instantiate<T>(T original, Transform parent) where T : Object { return original; }
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object { return original; }
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation) where T : Object { return original; }
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation, Transform parent) where T : Object { return original; }
        public static Object Instantiate(Object original) { return original; }
        public static Object Instantiate(Object original, Vector3 position, Quaternion rotation) { return original; }
        public static T FindObjectOfType<T>() where T : Object { return null; }
        public static T FindObjectOfType<T>(bool includeInactive) where T : Object { return null; }
        public static T[] FindObjectsOfType<T>() where T : Object { return new T[0]; }
        public static T FindFirstObjectByType<T>() where T : Object { return null; }
        public static T FindAnyObjectByType<T>() where T : Object { return null; }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object { return new T[0]; }
        public static T[] FindObjectsByType<T>(FindObjectsInactive inactive, FindObjectsSortMode sortMode) where T : Object { return new T[0]; }
    }
    public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public enum FindObjectsSortMode { None, InstanceID }
    public enum FindObjectsInactive { Exclude, Include }

    public class Component : Object
    {
        public Transform transform { get { return null; } }
        public GameObject gameObject { get { return null; } }
        public string tag { get { return ""; } set { } }
        public bool CompareTag(string t) { return false; }
        public T GetComponent<T>() { return default(T); }
        public Component GetComponent(Type type) { return null; }
        public T GetComponentInChildren<T>() { return default(T); }
        public T GetComponentInChildren<T>(bool includeInactive) { return default(T); }
        public T[] GetComponentsInChildren<T>() { return new T[0]; }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return new T[0]; }
        public T GetComponentInParent<T>() { return default(T); }
        public T GetComponentInParent<T>(bool includeInactive) { return default(T); }
        public T[] GetComponentsInParent<T>() { return new T[0]; }
        public T[] GetComponents<T>() { return new T[0]; }
        public bool TryGetComponent<T>(out T component) { component = default(T); return false; }
        public void GetComponents<T>(List<T> results) { }
        public void GetComponentsInChildren<T>(List<T> results) { }
        public void GetComponentsInChildren<T>(bool includeInactive, List<T> results) { }
        public void BroadcastMessage(string method) { }
        public void SendMessage(string method) { }
        public void SendMessage(string method, object value) { }
    }

    public class Behaviour : Component
    {
        public bool enabled;
        public bool isActiveAndEnabled { get { return enabled; } }
    }

    public class Coroutine : YieldInstruction { }
    public class YieldInstruction { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float t) { } }
    public class WaitForSecondsRealtime : YieldInstruction { public WaitForSecondsRealtime(float t) { } }
    public class WaitForEndOfFrame : YieldInstruction { }
    public class WaitForFixedUpdate : YieldInstruction { }
    public class WaitUntil : YieldInstruction { public WaitUntil(Func<bool> p) { } }
    public class WaitWhile : YieldInstruction { public WaitWhile(Func<bool> p) { } }
    public class AsyncOperation : YieldInstruction
    {
        public bool isDone { get { return true; } }
        public float progress { get { return 1f; } }
        public int priority;
        public bool allowSceneActivation = true;
        public event Action<AsyncOperation> completed { add { } remove { } }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DefaultExecutionOrderAttribute : Attribute
    {
        public int order;
        public DefaultExecutionOrderAttribute(int order) { this.order = order; }
    }

    public class MonoBehaviour : Behaviour
    {
        public bool useGUILayout = true;
        public Coroutine StartCoroutine(IEnumerator routine) { return null; }
        public Coroutine StartCoroutine(string methodName) { return null; }
        public Coroutine StartCoroutine(string methodName, object value) { return null; }
        public void StopCoroutine(IEnumerator routine) { }
        public void StopCoroutine(Coroutine routine) { }
        public void StopCoroutine(string methodName) { }
        public void StopAllCoroutines() { }
        public void CancelInvoke() { }
        public void CancelInvoke(string methodName) { }
        public void Invoke(string methodName, float time) { }
        public void InvokeRepeating(string methodName, float time, float repeatRate) { }
        public bool IsInvoking(string methodName) { return false; }
        public static void print(object message) { }
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject { return null; }
        public static ScriptableObject CreateInstance(Type type) { return null; }
    }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { this.name = name; }
        public GameObject(string name, params Type[] components) { this.name = name; }
        public Transform transform { get { return null; } }
        public int layer;
        public string tag { get { return ""; } set { } }
        public bool activeSelf { get { return true; } }
        public bool activeInHierarchy { get { return true; } }
        public bool isStatic;
        public void SetActive(bool value) { }
        public bool CompareTag(string t) { return false; }
        public T AddComponent<T>() where T : Component { return null; }
        public Component AddComponent(Type componentType) { return null; }
        public T GetComponent<T>() { return default(T); }
        public Component GetComponent(Type type) { return null; }
        public T GetComponentInChildren<T>() { return default(T); }
        public T GetComponentInChildren<T>(bool includeInactive) { return default(T); }
        public T[] GetComponentsInChildren<T>() { return new T[0]; }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return new T[0]; }
        public T GetComponentInParent<T>() { return default(T); }
        public T[] GetComponentsInParent<T>() { return new T[0]; }
        public T[] GetComponents<T>() { return new T[0]; }
        public bool TryGetComponent<T>(out T component) { component = default(T); return false; }
        public void GetComponents<T>(List<T> results) { }
        public void GetComponentsInChildren<T>(bool includeInactive, List<T> results) { }
        public void BroadcastMessage(string method) { }
        public void SendMessage(string method) { }
        public void SendMessage(string method, object value) { }
        public static GameObject Find(string name) { return null; }
        public static GameObject FindWithTag(string tag) { return null; }
        public static GameObject FindGameObjectWithTag(string tag) { return null; }
        public static GameObject[] FindGameObjectsWithTag(string tag) { return new GameObject[0]; }
        public static GameObject CreatePrimitive(PrimitiveType type) { return new GameObject(type.ToString()); }
    }

    public class Transform : Component, IEnumerable
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 lossyScale { get { return Vector3.one; } }
        public Vector3 forward { get { return Vector3.forward; } set { } }
        public Vector3 right { get { return Vector3.right; } set { } }
        public Vector3 up { get { return Vector3.up; } set { } }
        public Transform parent { get { return null; } set { } }
        public Transform root { get { return this; } }
        public int childCount { get { return 0; } }
        public int hierarchyCount { get { return 0; } }
        public bool hasChanged { get; set; }
        public Matrix4x4 localToWorldMatrix { get { return Matrix4x4.identity; } }
        public Matrix4x4 worldToLocalMatrix { get { return Matrix4x4.identity; } }
        public Transform GetChild(int index) { return null; }
        public int GetSiblingIndex() { return 0; }
        public void SetSiblingIndex(int index) { }
        public void SetAsFirstSibling() { }
        public void SetAsLastSibling() { }
        public void SetParent(Transform parent) { }
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public void DetachChildren() { }
        public Transform Find(string n) { return null; }
        public bool IsChildOf(Transform parent) { return false; }
        public void Translate(Vector3 translation) { }
        public void Translate(float x, float y, float z) { }
        public void Translate(Vector3 translation, Space relativeTo) { }
        public void Rotate(Vector3 eulers) { }
        public void Rotate(float x, float y, float z) { }
        public void Rotate(Vector3 axis, float angle) { }
        public void Rotate(float x, float y, float z, Space relativeTo) { }
        public void Rotate(Vector3 eulers, Space relativeTo) { }
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { this.position = position; this.rotation = rotation; }
        public void RotateAround(Vector3 point, Vector3 axis, float angle) { }
        public void LookAt(Transform target) { }
        public void LookAt(Vector3 worldPosition) { }
        public void LookAt(Vector3 worldPosition, Vector3 worldUp) { }
        public Vector3 TransformPoint(Vector3 position) { return position; }
        public Vector3 InverseTransformPoint(Vector3 position) { return position; }
        public Vector3 TransformDirection(Vector3 direction) { return direction; }
        public Vector3 InverseTransformDirection(Vector3 direction) { return direction; }
        public Vector3 TransformVector(Vector3 vector) { return vector; }
        public Vector3 InverseTransformVector(Vector3 vector) { return vector; }
        public IEnumerator GetEnumerator() { yield break; }
    }
    public enum Space { World, Self }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 anchoredPosition3D { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Rect rect { get { return new Rect(); } }
        public void SetSizeWithCurrentAnchors(Axis axis, float size) { }
        public void SetInsetAndSizeFromParentEdge(Edge edge, float inset, float size) { }
        public void ForceUpdateRectTransforms() { }
        public enum Axis { Horizontal, Vertical }
        public enum Edge { Left, Right, Top, Bottom }
    }
    public static class RectTransformUtility
    {
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint) { return false; }
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam) { return false; }
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint) { localPoint = Vector2.zero; return false; }
        public static Vector2 WorldToScreenPoint(Camera cam, Vector3 worldPoint) { return Vector2.zero; }
        public static Vector3 ScreenToWorldPoint(RectTransform rect, Vector2 screenPoint) { return Vector3.zero; }
    }

    // ---------- Maths ----------
    public static class Mathf
    {
        public const float PI = 3.14159274f;
        public const float Deg2Rad = 0.017453292f;
        public const float Rad2Deg = 57.29578f;
        public const float Epsilon = 1.17549435E-38f;
        public const float Infinity = float.PositiveInfinity;
        public const float NegativeInfinity = float.NegativeInfinity;
        public static float Abs(float f) { return Math.Abs(f); }
        public static int Abs(int v) { return Math.Abs(v); }
        public static float Sign(float f) { return f >= 0 ? 1f : -1f; }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static float Max(params float[] values) { float m = values[0]; foreach (var v in values) m = Math.Max(m, v); return m; }
        public static float Min(float a, float b) { return Math.Min(a, b); }
        public static int Min(int a, int b) { return Math.Min(a, b); }
        public static float Min(params float[] values) { float m = values[0]; foreach (var v in values) m = Math.Min(m, v); return m; }
        public static float Clamp(float v, float min, float max) { return v < min ? min : (v > max ? max : v); }
        public static int Clamp(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float LerpUnclamped(float a, float b, float t) { return a + (b - a) * t; }
        public static float LerpAngle(float a, float b, float t) { return Lerp(a, b, t); }
        public static float InverseLerp(float a, float b, float v) { return a == b ? 0f : Clamp01((v - a) / (b - a)); }
        public static float MoveTowards(float cur, float target, float maxDelta) { return Math.Abs(target - cur) <= maxDelta ? target : cur + Sign(target - cur) * maxDelta; }
        public static float MoveTowardsAngle(float cur, float target, float maxDelta) { return MoveTowards(cur, target, maxDelta); }
        public static float SmoothDamp(float cur, float target, ref float vel, float smoothTime) { vel = 0; return target; }
        public static float SmoothDamp(float cur, float target, ref float vel, float smoothTime, float maxSpeed) { vel = 0; return target; }
        public static float SmoothDamp(float cur, float target, ref float vel, float smoothTime, float maxSpeed, float deltaTime) { vel = 0; return target; }
        public static float SmoothStep(float from, float to, float t) { t = Clamp01(t); return Lerp(from, to, t * t * (3 - 2 * t)); }
        public static float Floor(float f) { return (float)Math.Floor(f); }
        public static int FloorToInt(float f) { return (int)Math.Floor(f); }
        public static float Ceil(float f) { return (float)Math.Ceiling(f); }
        public static int CeilToInt(float f) { return (int)Math.Ceiling(f); }
        public static float Round(float f) { return (float)Math.Round(f); }
        public static int RoundToInt(float f) { return (int)Math.Round(f); }
        public static float Sqrt(float f) { return (float)Math.Sqrt(f); }
        public static float Pow(float f, float p) { return (float)Math.Pow(f, p); }
        public static float Exp(float p) { return (float)Math.Exp(p); }
        public static float Log(float f) { return (float)Math.Log(f); }
        public static float Log(float f, float b) { return (float)Math.Log(f, b); }
        public static float Log10(float f) { return (float)Math.Log10(f); }
        public static float Sin(float f) { return (float)Math.Sin(f); }
        public static float Cos(float f) { return (float)Math.Cos(f); }
        public static float Tan(float f) { return (float)Math.Tan(f); }
        public static float Asin(float f) { return (float)Math.Asin(f); }
        public static float Acos(float f) { return (float)Math.Acos(f); }
        public static float Atan(float f) { return (float)Math.Atan(f); }
        public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
        public static float Repeat(float t, float length) { return t - Floor(t / length) * length; }
        public static float PingPong(float t, float length) { t = Repeat(t, length * 2); return length - Abs(t - length); }
        public static float DeltaAngle(float cur, float target) { return Repeat(target - cur + 180f, 360f) - 180f; }
        public static bool Approximately(float a, float b) { return Abs(a - b) < 0.0001f; }
        public static bool IsPowerOfTwo(int v) { return v > 0 && (v & (v - 1)) == 0; }
        public static int NextPowerOfTwo(int v) { int p = 1; while (p < v) p <<= 1; return p; }
        public static int ClosestPowerOfTwo(int v) { return NextPowerOfTwo(v); }
        public static float GammaToLinearSpace(float v) { return v; }
        public static float LinearToGammaSpace(float v) { return v; }
        public static float PerlinNoise(float x, float y) { return 0.5f; }
        public static float PerlinNoise1D(float x) { return 0.5f; }
    }

    [Serializable]
    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
        public static Vector2 one { get { return new Vector2(1, 1); } }
        public static Vector2 up { get { return new Vector2(0, 1); } }
        public static Vector2 down { get { return new Vector2(0, -1); } }
        public static Vector2 left { get { return new Vector2(-1, 0); } }
        public static Vector2 right { get { return new Vector2(1, 0); } }
        public static Vector2 positiveInfinity { get { return new Vector2(float.PositiveInfinity, float.PositiveInfinity); } }
        public static Vector2 negativeInfinity { get { return new Vector2(float.NegativeInfinity, float.NegativeInfinity); } }
        public float magnitude { get { return Mathf.Sqrt(x * x + y * y); } }
        public float sqrMagnitude { get { return x * x + y * y; } }
        public Vector2 normalized { get { float m = magnitude; return m > 0 ? this / m : zero; } }
        public float this[int i] { get { return i == 0 ? x : y; } set { if (i == 0) x = value; else y = value; } }
        public void Set(float nx, float ny) { x = nx; y = ny; }
        public void Normalize() { var n = normalized; x = n.x; y = n.y; }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
        public static Vector2 operator -(Vector2 a) { return new Vector2(-a.x, -a.y); }
        public static Vector2 operator *(Vector2 a, float d) { return new Vector2(a.x * d, a.y * d); }
        public static Vector2 operator *(float d, Vector2 a) { return a * d; }
        public static Vector2 operator /(Vector2 a, float d) { return new Vector2(a.x / d, a.y / d); }
        public static Vector2 operator *(Vector2 a, Vector2 b) { return new Vector2(a.x * b.x, a.y * b.y); }
        public static Vector2 operator /(Vector2 a, Vector2 b) { return new Vector2(a.x / b.x, a.y / b.y); }
        public static bool operator ==(Vector2 a, Vector2 b) { return a.x == b.x && a.y == b.y; }
        public static bool operator !=(Vector2 a, Vector2 b) { return !(a == b); }
        public bool Equals(Vector2 o) { return this == o; }
        public override bool Equals(object o) { return o is Vector2 && Equals((Vector2)o); }
        public override int GetHashCode() { return x.GetHashCode() ^ (y.GetHashCode() << 2); }
        public override string ToString() { return "(" + x + ", " + y + ")"; }
        public static implicit operator Vector3(Vector2 v) { return new Vector3(v.x, v.y, 0); }
        public static float Dot(Vector2 a, Vector2 b) { return a.x * b.x + a.y * b.y; }
        public static float Distance(Vector2 a, Vector2 b) { return (a - b).magnitude; }
        public static float Angle(Vector2 from, Vector2 to) { return 0f; }
        public static float SignedAngle(Vector2 from, Vector2 to) { return 0f; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) { return a + (b - a) * t; }
        public static Vector2 MoveTowards(Vector2 cur, Vector2 target, float maxDelta) { return target; }
        public static Vector2 SmoothDamp(Vector2 cur, Vector2 target, ref Vector2 vel, float smoothTime) { vel = zero; return target; }
        public static Vector2 Scale(Vector2 a, Vector2 b) { return new Vector2(a.x * b.x, a.y * b.y); }
        public static Vector2 Min(Vector2 a, Vector2 b) { return new Vector2(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y)); }
        public static Vector2 Max(Vector2 a, Vector2 b) { return new Vector2(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)); }
        public static Vector2 ClampMagnitude(Vector2 v, float max) { return v.magnitude > max ? v.normalized * max : v; }
        public static Vector2 Perpendicular(Vector2 v) { return new Vector2(-v.y, v.x); }
        public static Vector2 Reflect(Vector2 dir, Vector2 normal) { return dir; }
    }

    [Serializable]
    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero { get { return new Vector3(0, 0, 0); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 up { get { return new Vector3(0, 1, 0); } }
        public static Vector3 down { get { return new Vector3(0, -1, 0); } }
        public static Vector3 left { get { return new Vector3(-1, 0, 0); } }
        public static Vector3 right { get { return new Vector3(1, 0, 0); } }
        public static Vector3 forward { get { return new Vector3(0, 0, 1); } }
        public static Vector3 back { get { return new Vector3(0, 0, -1); } }
        public static Vector3 positiveInfinity { get { return new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity); } }
        public static Vector3 negativeInfinity { get { return new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity); } }
        public float magnitude { get { return Mathf.Sqrt(x * x + y * y + z * z); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public Vector3 normalized { get { float m = magnitude; return m > 0 ? this / m : zero; } }
        public float this[int i] { get { return i == 0 ? x : (i == 1 ? y : z); } set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public void Set(float nx, float ny, float nz) { x = nx; y = ny; z = nz; }
        public void Normalize() { var n = normalized; x = n.x; y = n.y; z = n.z; }
        public void Scale(Vector3 s) { x *= s.x; y *= s.y; z *= s.z; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator *(float d, Vector3 a) { return a * d; }
        public static Vector3 operator /(Vector3 a, float d) { return new Vector3(a.x / d, a.y / d, a.z / d); }
        public static Vector3 operator *(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
        public static bool operator ==(Vector3 a, Vector3 b) { return a.x == b.x && a.y == b.y && a.z == b.z; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a == b); }
        public bool Equals(Vector3 o) { return this == o; }
        public override bool Equals(object o) { return o is Vector3 && Equals((Vector3)o); }
        public override int GetHashCode() { return x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2); }
        public override string ToString() { return "(" + x + ", " + y + ", " + z + ")"; }
        public string ToString(string format) { return ToString(); }
        public static implicit operator Vector2(Vector3 v) { return new Vector2(v.x, v.y); }
        public static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public static float Angle(Vector3 from, Vector3 to) { return 0f; }
        public static float SignedAngle(Vector3 from, Vector3 to, Vector3 axis) { return 0f; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) { return a + (b - a) * t; }
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) { return Lerp(a, b, t); }
        public static Vector3 MoveTowards(Vector3 cur, Vector3 target, float maxDelta) { var d = target - cur; return d.magnitude <= maxDelta ? target : cur + d.normalized * maxDelta; }
        public static Vector3 SmoothDamp(Vector3 cur, Vector3 target, ref Vector3 vel, float smoothTime) { vel = zero; return target; }
        public static Vector3 SmoothDamp(Vector3 cur, Vector3 target, ref Vector3 vel, float smoothTime, float maxSpeed) { vel = zero; return target; }
        public static Vector3 SmoothDamp(Vector3 cur, Vector3 target, ref Vector3 vel, float smoothTime, float maxSpeed, float deltaTime) { vel = zero; return target; }
        public static Vector3 Scale(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
        public static Vector3 Min(Vector3 a, Vector3 b) { return new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z)); }
        public static Vector3 Max(Vector3 a, Vector3 b) { return new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z)); }
        public static Vector3 ClampMagnitude(Vector3 v, float max) { return v.magnitude > max ? v.normalized * max : v; }
        public static Vector3 Reflect(Vector3 dir, Vector3 normal) { return dir - normal * (2f * Dot(dir, normal)); }
        public static Vector3 Project(Vector3 v, Vector3 normal) { return normal.normalized * Dot(v, normal.normalized); }
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 planeNormal) { return v - Project(v, planeNormal); }
        public static void OrthoNormalize(ref Vector3 normal, ref Vector3 tangent) { }
        public static void OrthoNormalize(ref Vector3 normal, ref Vector3 tangent, ref Vector3 binormal) { }
    }

    [Serializable]
    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public Vector4(float x, float y, float z) { this.x = x; this.y = y; this.z = z; w = 0; }
        public static Vector4 zero { get { return new Vector4(0, 0, 0, 0); } }
        public static Vector4 one { get { return new Vector4(1, 1, 1, 1); } }
        public float magnitude { get { return Mathf.Sqrt(x * x + y * y + z * z + w * w); } }
        public Vector4 normalized { get { float m = magnitude; return m > 0 ? this / m : zero; } }
        public static Vector4 operator +(Vector4 a, Vector4 b) { return new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w); }
        public static Vector4 operator -(Vector4 a, Vector4 b) { return new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w); }
        public static Vector4 operator *(Vector4 a, float d) { return new Vector4(a.x * d, a.y * d, a.z * d, a.w * d); }
        public static Vector4 operator /(Vector4 a, float d) { return new Vector4(a.x / d, a.y / d, a.z / d, a.w / d); }
        public static implicit operator Vector3(Vector4 v) { return new Vector3(v.x, v.y, v.z); }
        public static implicit operator Vector4(Vector3 v) { return new Vector4(v.x, v.y, v.z, 0); }
        public static float Dot(Vector4 a, Vector4 b) { return a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; }
        public static Vector4 Lerp(Vector4 a, Vector4 b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
    }

    [Serializable]
    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static Vector2Int zero { get { return new Vector2Int(0, 0); } }
        public static Vector2Int one { get { return new Vector2Int(1, 1); } }
        public float magnitude { get { return Mathf.Sqrt(x * x + y * y); } }
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) { return new Vector2Int(a.x + b.x, a.y + b.y); }
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) { return new Vector2Int(a.x - b.x, a.y - b.y); }
        public static Vector2Int operator *(Vector2Int a, int d) { return new Vector2Int(a.x * d, a.y * d); }
        public static bool operator ==(Vector2Int a, Vector2Int b) { return a.x == b.x && a.y == b.y; }
        public static bool operator !=(Vector2Int a, Vector2Int b) { return !(a == b); }
        public bool Equals(Vector2Int o) { return this == o; }
        public override bool Equals(object o) { return o is Vector2Int && Equals((Vector2Int)o); }
        public override int GetHashCode() { return x ^ (y << 2); }
        public static implicit operator Vector2(Vector2Int v) { return new Vector2(v.x, v.y); }
    }

    [Serializable]
    public struct Quaternion : IEquatable<Quaternion>
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity { get { return new Quaternion(0, 0, 0, 1); } }
        public Vector3 eulerAngles { get { return Vector3.zero; } set { } }
        public Quaternion normalized { get { return this; } }
        public void Set(float nx, float ny, float nz, float nw) { x = nx; y = ny; z = nz; w = nw; }
        public void Normalize() { }
        public static Quaternion Euler(float x, float y, float z) { return identity; }
        public static Quaternion Euler(Vector3 euler) { return identity; }
        public static Quaternion AngleAxis(float angle, Vector3 axis) { return identity; }
        public static Quaternion LookRotation(Vector3 forward) { return identity; }
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) { return identity; }
        public static Quaternion FromToRotation(Vector3 from, Vector3 to) { return identity; }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return b; }
        public static Quaternion SlerpUnclamped(Quaternion a, Quaternion b, float t) { return b; }
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) { return b; }
        public static Quaternion LerpUnclamped(Quaternion a, Quaternion b, float t) { return b; }
        public static Quaternion RotateTowards(Quaternion from, Quaternion to, float maxDegreesDelta) { return to; }
        public static float Angle(Quaternion a, Quaternion b) { return 0f; }
        public static float Dot(Quaternion a, Quaternion b) { return a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; }
        public static Quaternion Inverse(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return b; }
        public static Vector3 operator *(Quaternion q, Vector3 v) { return v; }
        public static bool operator ==(Quaternion a, Quaternion b) { return a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w; }
        public static bool operator !=(Quaternion a, Quaternion b) { return !(a == b); }
        public bool Equals(Quaternion o) { return this == o; }
        public override bool Equals(object o) { return o is Quaternion && Equals((Quaternion)o); }
        public override int GetHashCode() { return x.GetHashCode() ^ y.GetHashCode(); }
        public override string ToString() { return "(" + x + ", " + y + ", " + z + ", " + w + ")"; }
    }

    [Serializable]
    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color black { get { return new Color(0, 0, 0, 1); } }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static Color clear { get { return new Color(0, 0, 0, 0); } }
        public static Color red { get { return new Color(1, 0, 0, 1); } }
        public static Color green { get { return new Color(0, 1, 0, 1); } }
        public static Color blue { get { return new Color(0, 0, 1, 1); } }
        public static Color yellow { get { return new Color(1, 0.92f, 0.016f, 1); } }
        public static Color cyan { get { return new Color(0, 1, 1, 1); } }
        public static Color magenta { get { return new Color(1, 0, 1, 1); } }
        public static Color gray { get { return new Color(0.5f, 0.5f, 0.5f, 1); } }
        public static Color grey { get { return gray; } }
        public Color linear { get { return this; } }
        public Color gamma { get { return this; } }
        public float grayscale { get { return 0.299f * r + 0.587f * g + 0.114f * b; } }
        public float maxColorComponent { get { return Mathf.Max(r, g, b); } }
        public float this[int i] { get { return i == 0 ? r : (i == 1 ? g : (i == 2 ? b : a)); } set { if (i == 0) r = value; else if (i == 1) g = value; else if (i == 2) b = value; else a = value; } }
        public static Color operator +(Color a, Color b) { return new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a); }
        public static Color operator -(Color a, Color b) { return new Color(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a); }
        public static Color operator *(Color a, Color b) { return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); }
        public static Color operator *(Color a, float d) { return new Color(a.r * d, a.g * d, a.b * d, a.a * d); }
        public static Color operator *(float d, Color a) { return a * d; }
        public static Color operator /(Color a, float d) { return new Color(a.r / d, a.g / d, a.b / d, a.a / d); }
        public static bool operator ==(Color a, Color b) { return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a; }
        public static bool operator !=(Color a, Color b) { return !(a == b); }
        public bool Equals(Color o) { return this == o; }
        public override bool Equals(object o) { return o is Color && Equals((Color)o); }
        public override int GetHashCode() { return r.GetHashCode() ^ g.GetHashCode(); }
        public override string ToString() { return "RGBA(" + r + ", " + g + ", " + b + ", " + a + ")"; }
        public static implicit operator Vector4(Color c) { return new Vector4(c.r, c.g, c.b, c.a); }
        public static implicit operator Color(Vector4 v) { return new Color(v.x, v.y, v.z, v.w); }
        public static Color Lerp(Color a, Color b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
        public static Color LerpUnclamped(Color a, Color b, float t) { return a + (b - a) * t; }
        public static Color HSVToRGB(float h, float s, float v) { return white; }
        public static Color HSVToRGB(float h, float s, float v, bool hdr) { return white; }
        public static void RGBToHSV(Color rgb, out float h, out float s, out float v) { h = s = v = 0; }
    }

    [Serializable]
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color(Color32 c) { return new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }
        public static implicit operator Color32(Color c) { return new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255)); }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string htmlString, out Color color) { color = Color.white; return false; }
        public static string ToHtmlStringRGB(Color color) { return "FFFFFF"; }
        public static string ToHtmlStringRGBA(Color color) { return "FFFFFFFF"; }
    }

    [Serializable]
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Rect(Vector2 position, Vector2 size) { x = position.x; y = position.y; width = size.x; height = size.y; }
        public Vector2 position { get { return new Vector2(x, y); } set { x = value.x; y = value.y; } }
        public Vector2 size { get { return new Vector2(width, height); } set { width = value.x; height = value.y; } }
        public Vector2 center { get { return new Vector2(x + width / 2, y + height / 2); } set { x = value.x - width / 2; y = value.y - height / 2; } }
        public Vector2 min { get { return new Vector2(xMin, yMin); } set { xMin = value.x; yMin = value.y; } }
        public Vector2 max { get { return new Vector2(xMax, yMax); } set { xMax = value.x; yMax = value.y; } }
        public float xMin { get { return x; } set { width += x - value; x = value; } }
        public float yMin { get { return y; } set { height += y - value; y = value; } }
        public float xMax { get { return x + width; } set { width = value - x; } }
        public float yMax { get { return y + height; } set { height = value - y; } }
        public bool Contains(Vector2 point) { return point.x >= x && point.x < xMax && point.y >= y && point.y < yMax; }
        public bool Overlaps(Rect other) { return other.xMax > x && other.x < xMax && other.yMax > y && other.y < yMax; }
        public static Rect MinMaxRect(float xmin, float ymin, float xmax, float ymax) { return new Rect(xmin, ymin, xmax - xmin, ymax - ymin); }
        public static bool operator ==(Rect a, Rect b) { return a.x==b.x && a.y==b.y && a.width==b.width && a.height==b.height; }
        public static bool operator !=(Rect a, Rect b) { return !(a==b); }
        public override bool Equals(object o) { return o is Rect r && this==r; }
        public override int GetHashCode() { return x.GetHashCode()^y.GetHashCode()^width.GetHashCode()^height.GetHashCode(); }
    }

    [Serializable]
    public struct Bounds
    {
        public Vector3 center, extents;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; extents = size * 0.5f; }
        public Vector3 size { get { return extents * 2f; } set { extents = value * 0.5f; } }
        public Vector3 min { get { return center - extents; } set { var m = max; center = (value + m) * 0.5f; extents = (m - value) * 0.5f; } }
        public Vector3 max { get { return center + extents; } set { var m = min; center = (value + m) * 0.5f; extents = (value - m) * 0.5f; } }
        public bool Contains(Vector3 point) { return true; }
        public void Encapsulate(Vector3 point) { }
        public void Encapsulate(Bounds bounds) { }
        public void Expand(float amount) { extents += Vector3.one * amount * 0.5f; }
        public void Expand(Vector3 amount) { extents += amount * 0.5f; }
        public bool Intersects(Bounds other) { return true; }
        public float SqrDistance(Vector3 point) { return 0f; }
        public Vector3 ClosestPoint(Vector3 point) { return point; }
    }

    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 origin, Vector3 direction) { this.origin = origin; this.direction = direction.normalized; }
        public Vector3 GetPoint(float distance) { return origin + direction * distance; }
    }

    public struct Plane
    {
        public Vector3 normal;
        public float distance;
        public Plane(Vector3 inNormal, Vector3 inPoint) { normal = inNormal.normalized; distance = -Vector3.Dot(normal, inPoint); }
        public Plane(Vector3 a, Vector3 b, Vector3 c) { normal = Vector3.up; distance = 0; }
        public float GetDistanceToPoint(Vector3 point) { return Vector3.Dot(normal, point) + distance; }
        public bool GetSide(Vector3 point) { return GetDistanceToPoint(point) > 0; }
        public bool Raycast(Ray ray, out float enter) { enter = 0; return false; }
        public Vector3 ClosestPointOnPlane(Vector3 point) { return point; }
    }

    [Serializable]
    public struct Matrix4x4
    {
        public float m00, m01, m02, m03, m10, m11, m12, m13, m20, m21, m22, m23, m30, m31, m32, m33;
        public static Matrix4x4 identity { get { var m = new Matrix4x4(); m.m00 = m.m11 = m.m22 = m.m33 = 1; return m; } }
        public static Matrix4x4 zero { get { return new Matrix4x4(); } }
        public Vector4 GetColumn(int i) { return Vector4.zero; }
        public Vector4 GetRow(int i) { return Vector4.zero; }
        public void SetColumn(int i, Vector4 v) { }
        public void SetRow(int i, Vector4 v) { }
        public Vector3 MultiplyPoint(Vector3 v) { return v; }
        public Vector3 MultiplyPoint3x4(Vector3 v) { return v; }
        public Vector3 MultiplyVector(Vector3 v) { return v; }
        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s) { return identity; }
        public static Matrix4x4 Translate(Vector3 v) { return identity; }
        public static Matrix4x4 Scale(Vector3 v) { return identity; }
        public static Matrix4x4 Rotate(Quaternion q) { return identity; }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) { return b; }
        public static Vector4 operator *(Matrix4x4 m, Vector4 v) { return v; }
        public Matrix4x4 inverse { get { return identity; } }
        public Matrix4x4 transpose { get { return this; } }
    }

    [Serializable]
    public class AnimationCurve
    {
        public AnimationCurve() { }
        public AnimationCurve(params Keyframe[] keys) { }
        public Keyframe[] keys { get; set; }
        public int length { get { return keys != null ? keys.Length : 0; } }
        public WrapMode preWrapMode, postWrapMode;
        public float Evaluate(float time) { return 0f; }
        public int AddKey(float time, float value) { return 0; }
        public int AddKey(Keyframe key) { return 0; }
        public void RemoveKey(int index) { }
        public static AnimationCurve Linear(float t0, float v0, float t1, float v1) { return new AnimationCurve(); }
        public static AnimationCurve EaseInOut(float t0, float v0, float t1, float v1) { return new AnimationCurve(); }
        public static AnimationCurve Constant(float t0, float t1, float v) { return new AnimationCurve(); }
    }
    [Serializable]
    public struct Keyframe
    {
        public float time, value, inTangent, outTangent, inWeight, outWeight;
        public Keyframe(float time, float value) { this.time = time; this.value = value; inTangent = outTangent = inWeight = outWeight = 0; }
        public Keyframe(float time, float value, float inTangent, float outTangent) { this.time = time; this.value = value; this.inTangent = inTangent; this.outTangent = outTangent; inWeight = outWeight = 0; }
    }
    public enum WrapMode { Once, Loop, PingPong, Default, ClampForever, Clamp = ClampForever }

    [Serializable]
    public class Gradient
    {
        public GradientMode mode;
        public GradientColorKey[] colorKeys { get; set; }
        public GradientAlphaKey[] alphaKeys { get; set; }
        public Color Evaluate(float time) { return Color.white; }
        public void SetKeys(GradientColorKey[] colorKeys, GradientAlphaKey[] alphaKeys) { this.colorKeys = colorKeys; this.alphaKeys = alphaKeys; }
    }
    public enum GradientMode { Blend, Fixed, PerceptualBlend }
    [Serializable]
    public struct GradientColorKey { public Color color; public float time; public GradientColorKey(Color c, float t) { color = c; time = t; } }
    [Serializable]
    public struct GradientAlphaKey { public float alpha; public float time; public GradientAlphaKey(float a, float t) { alpha = a; time = t; } }

    public static class Random
    {
        private static readonly System.Random Rng = new System.Random(12345);
        public static float value { get { return (float)Rng.NextDouble(); } }
        public static float Range(float min, float max) { return min + value * (max - min); }
        public static int Range(int min, int max) { return Rng.Next(min, max); }
        public static Vector3 insideUnitSphere { get { return new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)).normalized * value; } }
        public static Vector2 insideUnitCircle { get { return new Vector2(Range(-1f, 1f), Range(-1f, 1f)).normalized * value; } }
        public static Vector3 onUnitSphere { get { return insideUnitSphere.normalized; } }
        public static Quaternion rotation { get { return Quaternion.identity; } }
        public static Quaternion rotationUniform { get { return Quaternion.identity; } }
        public static Color ColorHSV() { return Color.white; }
        public static Color ColorHSV(float hMin, float hMax) { return Color.white; }
        public static Color ColorHSV(float hMin, float hMax, float sMin, float sMax, float vMin, float vMax) { return Color.white; }
        public static void InitState(int seed) { }
    }

    // ---------- Système ----------
    public static class Time
    {
        public static float time { get { return 0f; } }
        public static float timeAsDouble { get { return 0f; } }
        public static double timeAsDoubleD { get { return 0; } }
        public static float deltaTime { get { return 0.016f; } }
        public static float fixedDeltaTime { get; set; }
        public static float fixedTime { get { return 0f; } }
        public static float unscaledTime { get { return 0f; } }
        public static float unscaledDeltaTime { get { return 0.016f; } }
        public static float fixedUnscaledDeltaTime { get { return 0.02f; } }
        public static float realtimeSinceStartup { get { return 0f; } }
        public static double realtimeSinceStartupAsDouble { get { return 0; } }
        public static float timeScale { get; set; }
        public static int frameCount { get { return 0; } }
        public static float smoothDeltaTime { get { return 0.016f; } }
        public static float maximumDeltaTime { get; set; }
        public static float maximumParticleDeltaTime { get; set; }
        public static int captureFramerate { get; set; }
        public static float captureDeltaTime { get { return 0f; } }
        public static bool inFixedTimeStep { get { return false; } }
        public static float renderedFrameCount { get { return 0f; } }
    }

    public static class Debug
    {
        public static bool isDebugBuild { get { return true; } }
        public static bool developerConsoleVisible { get; set; }
        public static void Log(object message) { }
        public static void Log(object message, Object context) { }
        public static void LogWarning(object message) { }
        public static void LogWarning(object message, Object context) { }
        public static void LogError(object message) { }
        public static void LogError(object message, Object context) { }
        public static void LogException(Exception exception) { }
        public static void LogException(Exception exception, Object context) { }
        public static void LogFormat(string format, params object[] args) { }
        public static void LogWarningFormat(string format, params object[] args) { }
        public static void LogErrorFormat(string format, params object[] args) { }
        public static void Assert(bool condition) { }
        public static void Assert(bool condition, object message) { }
        public static void Break() { }
        public static void DrawLine(Vector3 start, Vector3 end) { }
        public static void DrawLine(Vector3 start, Vector3 end, Color color) { }
        public static void DrawLine(Vector3 start, Vector3 end, Color color, float duration) { }
        public static void DrawRay(Vector3 start, Vector3 dir) { }
        public static void DrawRay(Vector3 start, Vector3 dir, Color color) { }
        public static void DrawRay(Vector3 start, Vector3 dir, Color color, float duration) { }
    }

    public enum RuntimePlatform { OSXEditor, OSXPlayer, WindowsPlayer, WindowsEditor, IPhonePlayer, Android, LinuxPlayer, LinuxEditor, WebGLPlayer, PS4, XboxOne, tvOS, Switch, PS5 }
    public enum SystemLanguage { Unknown, English, French, Spanish, German, Italian, Portuguese, Russian, Japanese, Korean, Chinese, ChineseSimplified, ChineseTraditional, Arabic, Dutch, Polish, Turkish }
    public enum NetworkReachability { NotReachable, ReachableViaCarrierDataNetwork, ReachableViaLocalAreaNetwork }

    public static class Application
    {
        public static RuntimePlatform platform { get { return RuntimePlatform.Android; } }
        public static bool isEditor { get { return false; } }
        public static bool isPlaying { get { return true; } }
        public static bool isMobilePlatform { get { return true; } }
        public static bool isConsolePlatform { get { return false; } }
        public static bool isFocused { get { return true; } }
        public static string dataPath { get { return ""; } }
        public static string persistentDataPath { get { return ""; } }
        public static string streamingAssetsPath { get { return ""; } }
        public static string temporaryCachePath { get { return ""; } }
        public static string version { get { return "1.0.0"; } }
        public static string unityVersion { get { return "6000.3.30f1"; } }
        public static string productName { get { return "Père Noël Dash"; } }
        public static string companyName { get { return "AI Made Practical"; } }
        public static string identifier { get { return "com.aimadepractical.perenoeldash"; } }
        public static string installerName { get { return ""; } }
        public static SystemLanguage systemLanguage { get { return SystemLanguage.French; } }
        public static NetworkReachability internetReachability { get { return NetworkReachability.ReachableViaLocalAreaNetwork; } }
        public static int targetFrameRate { get; set; }
        public static bool runInBackground { get; set; }
        public static bool genuine { get { return true; } }
        public static event Action<bool> focusChanged { add { } remove { } }
        public static event Action lowMemory { add { } remove { } }
        public static event Func<bool> wantsToQuit { add { } remove { } }
        public static event Action quitting { add { } remove { } }
        public static void Quit() { }
        public static void Quit(int exitCode) { }
        public static void OpenURL(string url) { }
        public static bool CanStreamedLevelBeLoaded(int levelIndex) { return true; }
        public static string[] GetStackTraceLogType(LogType logType) { return new string[0]; }
        public static void SetStackTraceLogType(LogType logType, StackTraceLogType stackTraceType) { }
        public static AsyncOperation RequestUserAuthorization(UserAuthorization mode) { return new AsyncOperation(); }
        public static bool HasUserAuthorization(UserAuthorization mode) { return false; }
    }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public enum StackTraceLogType { None, ScriptOnly, Full }
    public enum UserAuthorization { WebCam, Microphone }

    public enum ScreenOrientation { Portrait, PortraitUpsideDown, LandscapeLeft, LandscapeRight, AutoRotation }
    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }
    public struct Resolution { public int width; public int height; public int refreshRate; public RefreshRate refreshRateRatio; }
    public struct RefreshRate { public uint numerator; public uint denominator; public double value { get { return 60; } } }
    public static class Screen
    {
        public static int width { get { return 1080; } }
        public static int height { get { return 1920; } }
        public static float dpi { get { return 400f; } }
        public static Resolution currentResolution { get { return new Resolution { width = 1080, height = 1920, refreshRate = 60 }; } }
        public static Resolution[] resolutions { get { return new[] { currentResolution }; } }
        public static ScreenOrientation orientation { get; set; }
        public static bool autorotateToPortrait { get; set; }
        public static bool autorotateToPortraitUpsideDown { get; set; }
        public static bool autorotateToLandscapeLeft { get; set; }
        public static bool autorotateToLandscapeRight { get; set; }
        public static int sleepTimeout { get; set; }
        public static bool fullScreen { get; set; }
        public static FullScreenMode fullScreenMode { get; set; }
        public static Rect safeArea { get { return new Rect(0, 0, width, height); } }
        public static Rect[] cutouts { get { return new Rect[0]; } }
        public static float brightness { get; set; }
        public static void SetResolution(int width, int height, bool fullscreen) { }
        public static void SetResolution(int width, int height, FullScreenMode mode) { }
        public static void SetResolution(int width, int height, FullScreenMode mode, int refreshRate) { }
        public static void SetResolution(int width, int height, FullScreenMode mode, RefreshRate preferredRefreshRate) { }
    }
    public static class SleepTimeout { public const int NeverSleep = -1; public const int SystemSetting = -2; }
    public enum DeviceType { Unknown, Handheld, Console, Desktop }
    public enum BatteryStatus { Unknown, Charging, Discharging, NotCharging, Full }
    public enum DeviceOrientation { Unknown, Portrait, PortraitUpsideDown, LandscapeLeft, LandscapeRight, FaceUp, FaceDown }
    public static class SystemInfo
    {
        public static string deviceModel { get { return ""; } }
        public static string deviceName { get { return ""; } }
        public static DeviceType deviceType { get { return DeviceType.Handheld; } }
        public static string operatingSystem { get { return ""; } }
        public static string processorType { get { return ""; } }
        public static int processorCount { get { return 8; } }
        public static int systemMemorySize { get { return 4096; } }
        public static int graphicsMemorySize { get { return 2048; } }
        public static string graphicsDeviceName { get { return ""; } }
        public static bool supportsVibration { get { return true; } }
        public static bool supportsGyroscope { get { return true; } }
        public static bool supportsAccelerometer { get { return true; } }
        public static bool supportsLocationService { get { return false; } }
        public static bool supportsShadows { get { return true; } }
        public static int maxTextureSize { get { return 8192; } }
        public static string deviceUniqueIdentifier { get { return ""; } }
        public static bool batteryCharging { get { return false; } }
        public static float batteryLevel { get { return 1f; } }
        public static BatteryStatus batteryStatus { get { return BatteryStatus.Unknown; } }
    }
    public static class Handheld
    {
        public static void Vibrate() { }
        public static void SetActivityIndicatorStyle(int style) { }
        public static void StartActivityIndicator() { }
        public static void StopActivityIndicator() { }
    }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor
    {
        public static bool visible { get; set; }
        public static CursorLockMode lockState { get; set; }
        public static void SetCursor(Texture2D texture, Vector2 hotspot, CursorMode cursorMode) { }
    }
    public enum CursorMode { Auto, ForceSoftware }

    // ---------- Input legacy ----------
    public enum KeyCode
    {
        None, Backspace, Delete, Tab, Clear, Return, Pause, Escape, Space,
        Keypad0, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9,
        KeypadPeriod, KeypadDivide, KeypadMultiply, KeypadMinus, KeypadPlus, KeypadEnter, KeypadEquals,
        UpArrow, DownArrow, RightArrow, LeftArrow, Insert, Home, End, PageUp, PageDown,
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15,
        Alpha0, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        Exclaim, DoubleQuote, Hash, Dollar, Percent, Ampersand, Quote, LeftParen, RightParen, Asterisk,
        Plus, Comma, Minus, Period, Slash, Colon, Semicolon, Less, Equals, Greater, Question, At,
        LeftBracket, Backslash, RightBracket, Caret, Underscore, BackQuote,
        A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        LeftCurlyBracket, Pipe, RightCurlyBracket, Tilde,
        Numlock, CapsLock, ScrollLock, RightShift, LeftShift, RightControl, LeftControl,
        RightAlt, LeftAlt, LeftMeta, LeftCommand, LeftWindows, RightMeta, RightCommand, RightWindows,
        AltGr, Help, Print, SysReq, Break, Menu,
        Mouse0, Mouse1, Mouse2, Mouse3, Mouse4, Mouse5, Mouse6,
        JoystickButton0, JoystickButton1, JoystickButton2, JoystickButton3, JoystickButton4,
        JoystickButton5, JoystickButton6, JoystickButton7, JoystickButton8, JoystickButton9,
        JoystickButton10, JoystickButton11, JoystickButton12, JoystickButton13, JoystickButton14,
        JoystickButton15, JoystickButton16, JoystickButton17, JoystickButton18, JoystickButton19
    }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public struct Touch
    {
        public int fingerId;
        public Vector2 position;
        public Vector2 rawPosition;
        public Vector2 deltaPosition;
        public float deltaTime;
        public int tapCount;
        public TouchPhase phase;
        public float pressure;
        public float maximumPossiblePressure;
        public TouchType type;
        public float altitudeAngle;
        public float azimuthAngle;
        public float radius;
        public float radiusVariance;
    }
    public enum TouchType { Direct, Indirect, Stylus }
    public static class Input
    {
        public static int touchCount { get { return 0; } }
        public static Touch[] touches { get { return new Touch[0]; } }
        public static bool touchSupported { get { return true; } }
        public static bool multiTouchEnabled { get; set; }
        public static Vector3 mousePosition { get { return Vector3.zero; } }
        public static Vector2 mouseScrollDelta { get { return Vector2.zero; } }
        public static bool anyKey { get { return false; } }
        public static bool anyKeyDown { get { return false; } }
        public static string inputString { get { return ""; } }
        public static Vector3 acceleration { get { return Vector3.zero; } }
        public static DeviceOrientation deviceOrientation { get { return DeviceOrientation.Portrait; } }
        public static bool simulateMouseWithTouches { get; set; }
        public static bool backButtonLeavesApp { get; set; }
        public static Touch GetTouch(int index) { return new Touch(); }
        public static bool GetKey(KeyCode key) { return false; }
        public static bool GetKey(string name) { return false; }
        public static bool GetKeyDown(KeyCode key) { return false; }
        public static bool GetKeyDown(string name) { return false; }
        public static bool GetKeyUp(KeyCode key) { return false; }
        public static bool GetKeyUp(string name) { return false; }
        public static bool GetMouseButton(int button) { return false; }
        public static bool GetMouseButtonDown(int button) { return false; }
        public static bool GetMouseButtonUp(int button) { return false; }
        public static float GetAxis(string axisName) { return 0f; }
        public static float GetAxisRaw(string axisName) { return 0f; }
        public static bool GetButton(string buttonName) { return false; }
        public static bool GetButtonDown(string buttonName) { return false; }
        public static bool GetButtonUp(string buttonName) { return false; }
        public static string[] GetJoystickNames() { return new string[0]; }
        public static void ResetInputAxes() { }
    }

    // ---------- Persistance / JSON / Resources ----------
    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, object> Store = new Dictionary<string, object>();
        public static void SetInt(string key, int value) { Store[key] = value; }
        public static int GetInt(string key) { return GetInt(key, 0); }
        public static int GetInt(string key, int defaultValue) { object v; return Store.TryGetValue(key, out v) ? (int)v : defaultValue; }
        public static void SetFloat(string key, float value) { Store[key] = value; }
        public static float GetFloat(string key) { return GetFloat(key, 0f); }
        public static float GetFloat(string key, float defaultValue) { object v; return Store.TryGetValue(key, out v) ? (float)v : defaultValue; }
        public static void SetString(string key, string value) { Store[key] = value; }
        public static string GetString(string key) { return GetString(key, ""); }
        public static string GetString(string key, string defaultValue) { object v; return Store.TryGetValue(key, out v) ? (string)v : defaultValue; }
        public static bool HasKey(string key) { return Store.ContainsKey(key); }
        public static void DeleteKey(string key) { Store.Remove(key); }
        public static void DeleteAll() { Store.Clear(); }
        public static void Save() { }
    }
    public static class JsonUtility
    {
        // Implémentation fonctionnelle (champs publics) pour les tests logiques
        // hors Unity ; dans l'éditeur, c'est le vrai JsonUtility qui est utilisé.
        private static readonly System.Text.Json.JsonSerializerOptions Options =
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
        public static string ToJson(object obj) { return System.Text.Json.JsonSerializer.Serialize(obj, obj.GetType(), Options); }
        public static string ToJson(object obj, bool prettyPrint) { return ToJson(obj); }
        public static T FromJson<T>(string json) { return System.Text.Json.JsonSerializer.Deserialize<T>(json, Options); }
        public static object FromJson(string json, Type type) { return System.Text.Json.JsonSerializer.Deserialize(json, type, Options); }
        public static void FromJsonOverwrite(string json, object objectToOverwrite) { }
    }
    public static class ScreenCapture { public static void CaptureScreenshot(string filename) { } public static void CaptureScreenshot(string filename, int superSize) { } }
    public class ResourceRequest : AsyncOperation { public Object asset { get { return null; } } }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object { return null; }
        public static Object Load(string path) { return null; }
        public static Object Load(string path, Type systemTypeInstance) { return null; }
        public static T[] LoadAll<T>(string path) where T : Object { return new T[0]; }
        public static Object[] LoadAll(string path) { return new Object[0]; }
        public static ResourceRequest LoadAsync<T>(string path) where T : Object { return new ResourceRequest(); }
        public static ResourceRequest LoadAsync(string path) { return new ResourceRequest(); }
        public static AsyncOperation UnloadUnusedAssets() { return new AsyncOperation(); }
        public static void UnloadAsset(Object assetToUnload) { }
        public static T GetBuiltinResource<T>(string path) where T : Object { return null; }
    }

    // ---------- Rendu de base ----------
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror, MirrorOnce }
    public enum TextureFormat { Alpha8, RGB24, RGBA32, ARGB32, RGB565, DXT1, DXT5, RGBAFloat, RGBAHalf, RFloat, RHalf, R8, BC7 }
    public class Texture : Object
    {
        public int width { get; set; }
        public int height { get; set; }
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public TextureWrapMode wrapModeU, wrapModeV, wrapModeW;
        public int anisoLevel;
        public float mipMapBias;
        public static int masterTextureLimit { get; set; }
        public static int streamingTextureCount { get { return 0; } }
    }
    public enum CubemapFace { Unknown=-1, PositiveX=0, NegativeX=1, PositiveY=2, NegativeY=3, PositiveZ=4, NegativeZ=5 }
    public class Cubemap : Texture
    {
        public Cubemap(int size, TextureFormat format, bool mipmap) { width=size; height=size; }
        public void SetPixels(Color[] colors, CubemapFace face) { }
        public void Apply(bool updateMipmaps) { }
    }
    public class Texture2D : Texture
    {
        public TextureFormat format { get; private set; }
        public bool isReadable { get { return true; } }
        public Texture2D(int width, int height) { this.width = width; this.height = height; }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain) { this.width = width; this.height = height; this.format = format; }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain, bool linear) { this.width = width; this.height = height; this.format = format; }
        public void SetPixel(int x, int y, Color color) { }
        public Color GetPixel(int x, int y) { return Color.white; }
        public void SetPixels(Color[] colors) { }
        public void SetPixels(int x, int y, int blockWidth, int blockHeight, Color[] colors) { }
        public Color[] GetPixels() { return new Color[0]; }
        public void SetPixels32(Color32[] colors) { }
        public Color32[] GetPixels32() { return new Color32[0]; }
        public void ReadPixels(Rect source, int destX, int destY) { }
        public void ReadPixels(Rect source, int destX, int destY, bool recalculateMipMaps) { }
        public void Apply() { }
        public void Apply(bool updateMipmaps) { }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
        public byte[] EncodeToPNG() { return new byte[0]; }
        public byte[] EncodeToJPG() { return new byte[0]; }
        public byte[] EncodeToJPG(int quality) { return new byte[0]; }
        public bool LoadImage(byte[] data) { return false; }
        public static Texture2D whiteTexture { get { return new Texture2D(1, 1); } }
        public static Texture2D blackTexture { get { return new Texture2D(1, 1); } }
        public static Texture2D normalTexture { get { return new Texture2D(1, 1); } }
        public static Texture2D redTexture { get { return new Texture2D(1, 1); } }
        public static Texture2D grayTexture { get { return new Texture2D(1, 1); } }
        public static Texture2D linearGrayTexture { get { return new Texture2D(1, 1); } }
    }
    public enum RenderTextureFormat { ARGB32, Depth, ARGBHalf, Shadowmap, RGB565, ARGB4444, ARGB1555, Default, ARGB2101010, DefaultHDR, ARGB64, ARGBFloat, RGFloat, RGHalf, RFloat, RHalf, R8 }
    public class RenderTexture : Texture
    {
        public RenderTexture(int width, int height, int depth) { this.width = width; this.height = height; }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) { this.width = width; this.height = height; }
        public int depth;
        public int antiAliasing;
        public bool useMipMap;
        public bool autoGenerateMips;
        public bool isCreated() { return true; }
        public bool Create() { return true; }
        public void Release() { }
        public static RenderTexture active { get; set; }
        public static RenderTexture GetTemporary(int width, int height) { return new RenderTexture(width, height, 0); }
        public static RenderTexture GetTemporary(int width, int height, int depthBuffer) { return new RenderTexture(width, height, depthBuffer); }
        public static void ReleaseTemporary(RenderTexture temp) { }
    }
    public enum SpriteMeshType { FullRect, Tight }
    public class Sprite : Object
    {
        public Rect rect { get { return new Rect(); } }
        public Rect textureRect { get { return new Rect(); } }
        public Vector2 pivot { get { return Vector2.zero; } }
        public Bounds bounds { get { return new Bounds(); } }
        public Texture2D texture { get { return null; } }
        public float pixelsPerUnit { get { return 100f; } }
        public Vector4 border { get { return Vector4.zero; } }
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot) { return new Sprite(); }
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit) { return new Sprite(); }
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude) { return new Sprite(); }
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType) { return new Sprite(); }
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType, Vector4 border) { return new Sprite(); }
    }
    public class Shader : Object
    {
        public bool isSupported { get { return true; } }
        public int renderQueue { get { return 2000; } }
        public static Shader Find(string name) { return new Shader(); }
        public static void WarmupAllShaders() { }
        public static int PropertyToID(string name) { return name.GetHashCode(); }
        public static void EnableKeyword(string keyword) { }
        public static void DisableKeyword(string keyword) { }
        public static bool IsKeywordEnabled(string keyword) { return false; }
        public static void SetGlobalColor(string name, Color value) { }
        public static void SetGlobalFloat(string name, float value) { }
        public static void SetGlobalInt(string name, int value) { }
        public static void SetGlobalVector(string name, Vector4 value) { }
        public static void SetGlobalTexture(string name, Texture value) { }
        public static Color GetGlobalColor(string name) { return Color.white; }
        public static float GetGlobalFloat(string name) { return 0f; }
    }
    [Flags] public enum MaterialGlobalIlluminationFlags { None = 0, RealtimeEmissive = 1, BakedEmissive = 2, EmissiveIsBlack = 4 }
    public class Material : Object
    {
        public Material(Shader shader) { this.shader = shader; }
        public Material(Material source) { }
        public Shader shader { get; set; }
        public Color color { get; set; }
        public Texture mainTexture { get; set; }
        public Vector2 mainTextureOffset { get; set; }
        public Vector2 mainTextureScale { get; set; }
        public int renderQueue { get; set; }
        public bool enableInstancing { get; set; }
        public bool doubleSidedGI { get; set; }
        public MaterialGlobalIlluminationFlags globalIlluminationFlags { get; set; }
        public int passCount { get { return 1; } }
        public string[] shaderKeywords { get; set; }
        public bool HasProperty(string name) { return true; }
        public bool HasProperty(int nameID) { return true; }
        public bool HasColor(string name) { return true; }
        public bool HasFloat(string name) { return true; }
        public bool HasTexture(string name) { return true; }
        public void SetColor(string name, Color value) { }
        public void SetColor(int nameID, Color value) { }
        public Color GetColor(string name) { return Color.white; }
        public void SetFloat(string name, float value) { }
        public void SetFloat(int nameID, float value) { }
        public float GetFloat(string name) { return 0f; }
        public void SetInt(string name, int value) { }
        public int GetInt(string name) { return 0; }
        public void SetVector(string name, Vector4 value) { }
        public void SetVector(int nameID, Vector4 value) { }
        public Vector4 GetVector(string name) { return Vector4.zero; }
        public void SetTexture(string name, Texture value) { }
        public Texture GetTexture(string name) { return null; }
        public void SetTextureOffset(string name, Vector2 value) { }
        public void SetTextureScale(string name, Vector2 value) { }
        public void SetMatrix(string name, Matrix4x4 value) { }
        public void SetKeyword(string keyword, bool value) { }
        public void EnableKeyword(string keyword) { }
        public void DisableKeyword(string keyword) { }
        public bool IsKeywordEnabled(string keyword) { return false; }
        public void SetOverrideTag(string tag, string val) { }
        public string GetTag(string tag, bool searchFallbacks) { return ""; }
        public void CopyPropertiesFromMaterial(Material mat) { }
    }
    public class MaterialPropertyBlock
    {
        public void Clear() { }
        public void SetColor(string name, Color value) { }
        public void SetFloat(string name, float value) { }
        public void SetInt(string name, int value) { }
        public void SetVector(string name, Vector4 value) { }
        public void SetTexture(string name, Texture value) { }
        public bool isEmpty { get { return true; } }
    }
    public enum MeshTopology { Triangles, Quads, Lines, LineStrip, Points }
    public class Mesh : Object
    {
        public Vector3[] vertices { get; set; }
        public Vector3[] normals { get; set; }
        public Vector4[] tangents { get; set; }
        public Vector2[] uv { get; set; }
        public Vector2[] uv2 { get; set; }
        public Color[] colors { get; set; }
        public Color32[] colors32 { get; set; }
        public int[] triangles { get; set; }
        public Bounds bounds { get; set; }
        public int vertexCount { get { return vertices != null ? vertices.Length : 0; } }
        public int subMeshCount { get; set; }
        public bool isReadable { get { return true; } }
        public void Clear() { }
        public void Clear(bool keepVertexLayout) { }
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
        public void RecalculateTangents() { }
        public void Optimize() { }
        public void MarkDynamic() { }
        public void SetVertices(List<Vector3> inVertices) { vertices = inVertices.ToArray(); }
        public void SetNormals(List<Vector3> inNormals) { normals = inNormals.ToArray(); }
        public void SetUVs(int channel, List<Vector2> uvs) { uv = uvs.ToArray(); }
        public void SetColors(List<Color> inColors) { colors = inColors.ToArray(); }
        public void SetTriangles(int[] triangles, int submesh) { this.triangles = triangles; }
        public void SetTriangles(List<int> triangles, int submesh) { this.triangles = triangles.ToArray(); }
        public int[] GetTriangles(int submesh) { return triangles; }
        // Variantes buffer réutilisable (audit perf 5.0.1, signatures Unity réelles).
        public void GetVertices(List<Vector3> vertices) { vertices.Clear(); if (this.vertices != null) vertices.AddRange(this.vertices); }
        public void GetNormals(List<Vector3> normals) { normals.Clear(); if (this.normals != null) normals.AddRange(this.normals); }
        public void GetUVs(int channel, List<Vector2> uvs) { uvs.Clear(); if (uv != null) uvs.AddRange(uv); }
        public void GetTriangles(List<int> triangles, int submesh) { triangles.Clear(); if (this.triangles != null) triangles.AddRange(this.triangles); }
        public uint GetIndexCount(int submesh) { return triangles != null ? (uint)triangles.Length : 0u; }
        public void SetIndices(int[] indices, MeshTopology topology, int submesh) { }
    }
    public class Font : Object
    {
        public int fontSize;
        public bool dynamic { get { return true; } }
        public Material material { get; set; }
        public static Font CreateDynamicFontFromOSFont(string fontname, int size) { return new Font(); }
        public static Font CreateDynamicFontFromOSFont(string[] fontnames, int size) { return new Font(); }
        public static string[] GetOSInstalledFontNames() { return new string[0]; }
        public void RequestCharactersInTexture(string characters) { }
        public void RequestCharactersInTexture(string characters, int size, FontStyle style) { }
        public bool GetCharacterInfo(char ch, out CharacterInfo info, int size, FontStyle style) { info = new CharacterInfo(); return true; }
        public bool HasCharacter(char c) { return true; }
    }
    public struct CharacterInfo { public int index; public int size; public FontStyle style; public float advance; public float bearing; public float minX; public float maxX; public float minY; public float maxY; public Vector2 uvBottomLeft; public Vector2 uvBottomRight; public Vector2 uvTopLeft; public Vector2 uvTopRight; }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public class TextMesh : Component
    {
        public string text;
        public Font font;
        public int fontSize;
        public FontStyle fontStyle;
        public TextAnchor anchor;
        public TextAlignment alignment;
        public Color color;
        public float characterSize;
        public float offsetZ;
        public float lineSpacing;
        public float tabSize;
        public bool richText;
    }
    public enum TextAlignment { Left, Center, Right }

    public class Renderer : Component
    {
        public bool enabled;
        public bool isVisible { get { return true; } }
        public Material material { get; set; }
        public Material sharedMaterial { get; set; }
        public Material[] materials { get; set; }
        public Material[] sharedMaterials { get; set; }
        public Bounds bounds { get { return new Bounds(); } }
        public Bounds localBounds { get; set; }
        public int sortingLayerID { get; set; }
        public string sortingLayerName { get; set; }
        public int sortingOrder { get; set; }
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
        public bool allowOcclusionWhenDynamic { get; set; }
        public uint renderingLayerMask { get; set; }
        public int lightmapIndex { get; set; }
        public Vector4 lightmapScaleOffset { get; set; }
        public void GetPropertyBlock(MaterialPropertyBlock properties) { }
        public void SetPropertyBlock(MaterialPropertyBlock properties) { }
        public void SetPropertyBlock(MaterialPropertyBlock properties, int materialIndex) { }
    }
    public class MeshRenderer : Renderer { public Mesh additionalVertexStreams; }
    public class MeshFilter : Component
    {
        public Mesh mesh { get; set; }
        public Mesh sharedMesh { get; set; }
    }
    public class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh { get; set; }
        public Transform[] bones { get; set; }
        public Transform rootBone { get; set; }
        public void SetBlendShapeWeight(int index, float value) { }
        public float GetBlendShapeWeight(int index) { return 0f; }
    }
    public enum SpriteDrawMode { Simple, Sliced, Tiled }
    public enum SpriteTileMode { Continuous, Adaptive }
    public class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; }
        public Color color { get; set; }
        public bool flipX, flipY;
        public SpriteDrawMode drawMode;
        public Vector2 size { get; set; }
        public SpriteTileMode tileMode;
        public SpriteMaskInteraction maskInteraction;
    }
    public enum SpriteMaskInteraction { None, VisibleInsideMask, VisibleOutsideMask }
    public class LineRenderer : Renderer
    {
        public int positionCount { get; set; }
        public float startWidth { get; set; }
        public float endWidth { get; set; }
        public float widthMultiplier { get; set; }
        public Color startColor { get; set; }
        public Color endColor { get; set; }
        public bool loop { get; set; }
        public bool useWorldSpace { get; set; }
        public int numCornerVertices { get; set; }
        public int numCapVertices { get; set; }
        public AnimationCurve widthCurve { get; set; }
        public Gradient colorGradient { get; set; }
        public void SetPosition(int index, Vector3 position) { }
        public Vector3 GetPosition(int index) { return Vector3.zero; }
        public void SetPositions(Vector3[] positions) { }
        public int GetPositions(Vector3[] positions) { return 0; }
    }
    public class TrailRenderer : Renderer
    {
        public float time { get; set; }
        public float startWidth { get; set; }
        public float endWidth { get; set; }
        public Color startColor { get; set; }
        public Color endColor { get; set; }
        public bool emitting { get; set; }
        public float minVertexDistance { get; set; }
        public void Clear() { }
    }
    public class CanvasRenderer : Component
    {
        public void SetColor(Color color) { }
        public Color GetColor() { return Color.white; }
        public void SetAlpha(float alpha) { }
        public float GetAlpha() { return 1f; }
        public void SetMaterial(Material material, Texture texture) { }
        public void SetMesh(Mesh mesh) { }
        public void Clear() { }
        public bool cull { get; set; }
        public int absoluteDepth { get { return 0; } }
        public int relativeDepth { get { return 0; } }
        public bool hasPopInstruction { get; set; }
        public int popMaterialCount { get; set; }
        public bool hasRectClipping { get { return false; } }
        public void EnableRectClipping(Rect rect) { }
        public void DisableRectClipping() { }
    }

    // ---------- Caméra / lumière / réglages rendu ----------
    public enum CameraClearFlags { Skybox = 1, Color = 2, SolidColor = 2, Depth = 3, Nothing = 4 }
    public enum DepthTextureMode { None = 0, Depth = 1, DepthNormals = 2, MotionVectors = 4 }
    public enum RenderingPath { UsePlayerSettings = -1, VertexLit = 0, Forward = 1, DeferredLighting = 2, DeferredShading = 3 }
    public class Camera : Behaviour
    {
        public static Camera main { get { return null; } }
        public static Camera current { get { return null; } }
        public static Camera[] allCameras { get { return new Camera[0]; } }
        public static int allCamerasCount { get { return 0; } }
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public float aspect { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public int cullingMask { get; set; }
        public int eventMask { get; set; }
        public float depth { get; set; }
        public Rect rect { get; set; }
        public Rect pixelRect { get { return new Rect(0, 0, pixelWidth, pixelHeight); } }
        public int pixelWidth { get { return Screen.width; } }
        public int pixelHeight { get { return Screen.height; } }
        public RenderTexture targetTexture { get; set; }
        public RenderingPath renderingPath { get; set; }
        public DepthTextureMode depthTextureMode { get; set; }
        public bool allowHDR { get; set; }
        public bool allowMSAA { get; set; }
        public bool allowDynamicResolution { get; set; }
        public float[] layerCullDistances { get; set; }
        public Matrix4x4 projectionMatrix { get; set; }
        public Matrix4x4 worldToCameraMatrix { get; set; }
        public Matrix4x4 cameraToWorldMatrix { get { return Matrix4x4.identity; } }
        public Vector3 velocity { get { return Vector3.zero; } }
        public void ResetAspect() { }
        public void ResetProjectionMatrix() { }
        public Vector3 ScreenToWorldPoint(Vector3 position) { return position; }
        public Vector3 WorldToScreenPoint(Vector3 position) { return position; }
        public Vector3 ViewportToWorldPoint(Vector3 position) { return position; }
        public Vector3 WorldToViewportPoint(Vector3 position) { return position; }
        public Vector3 ScreenToViewportPoint(Vector3 position) { return position; }
        public Vector3 ViewportToScreenPoint(Vector3 position) { return position; }
        public Ray ScreenPointToRay(Vector3 position) { return new Ray(); }
        public Ray ViewportPointToRay(Vector3 position) { return new Ray(); }
        public void Render() { }
        public static int GetAllCameras(Camera[] cameras) { return 0; }
        public static void SetupCurrent(Camera cur) { }
    }
    public enum LightType { Spot, Directional, Point, Area, Rectangle, Disc }
    public enum LightShadows { None, Hard, Soft }
    public enum LightRenderMode { Auto, ForcePixel, ForceVertex }
    public class Light : Behaviour
    {
        public LightType type;
        public Color color;
        public float intensity;
        public float range;
        public float spotAngle;
        public float innerSpotAngle;
        public LightShadows shadows;
        public float shadowStrength;
        public float shadowBias;
        public float shadowNormalBias;
        public float shadowNearPlane;
        public int shadowCustomResolution;
        public LightRenderMode renderMode;
        public int cullingMask;
        public bool useColorTemperature;
        public float colorTemperature;
        public float bounceIntensity;
        public int renderingLayerMask;
        public static Light[] GetLights(LightType type, int layer) { return new Light[0]; }
    }
    public enum FogMode { Linear = 1, Exponential = 2, ExponentialSquared = 3 }
    public static class RenderSettings
    {
        public static bool fog { get; set; }
        public static Texture customReflectionTexture { get; set; }
        public static UnityEngine.Rendering.DefaultReflectionMode defaultReflectionMode { get; set; }
        public static Color fogColor { get; set; }
        public static FogMode fogMode { get; set; }
        public static float fogDensity { get; set; }
        public static float fogStartDistance { get; set; }
        public static float fogEndDistance { get; set; }
        public static UnityEngine.Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientLight { get; set; }
        public static Color ambientSkyColor { get; set; }
        public static Color ambientEquatorColor { get; set; }
        public static Color ambientGroundColor { get; set; }
        public static float ambientIntensity { get; set; }
        public static Material skybox { get; set; }
        public static Light sun { get; set; }
        public static float reflectionIntensity { get; set; }
        public static int reflectionBounces { get; set; }
        public static float haloStrength { get; set; }
        public static float flareStrength { get; set; }
        public static float flareFadeSpeed { get; set; }
        public static Color subtractiveShadowColor { get; set; }
    }
    public enum ShadowQuality { Disable, HardOnly, All }
    public enum ShadowResolution { Low, Medium, High, VeryHigh }
    public enum ShadowProjection { CloseFit, StableFit }
    public enum ShadowmaskMode { Shadowmask, DistanceShadowmask }
    public enum AnisotropicFiltering { Disable, Enable, ForceEnable }
    public enum SkinWeights { OneBone, TwoBones, FourBones, Unlimited }
    public static class QualitySettings
    {
        public static string[] names { get { return new[] { "Low", "Medium", "High" }; } }
        public static int antiAliasing { get; set; }
        public static AnisotropicFiltering anisotropicFiltering { get; set; }
        public static int asyncUploadBufferSize { get; set; }
        public static bool asyncUploadPersistentBuffer { get; set; }
        public static int asyncUploadTimeSlice { get; set; }
        public static bool billboardsFaceCameraPosition { get; set; }
        public static float lodBias { get; set; }
        public static int masterTextureLimit { get; set; }
        public static int mipmapLimit { get; set; }
        public static int maximumLODLevel { get; set; }
        public static int particleRaycastBudget { get; set; }
        public static int pixelLightCount { get; set; }
        public static bool realtimeReflectionProbes { get; set; }
        public static float resolutionScalingFixedDPIFactor { get; set; }
        public static int shadowCascade2Split { get; set; }
        public static int shadowCascades { get; set; }
        public static float shadowDistance { get; set; }
        public static float shadowNearPlaneOffset { get; set; }
        public static ShadowProjection shadowProjection { get; set; }
        public static ShadowQuality shadows { get; set; }
        public static ShadowResolution shadowResolution { get; set; }
        public static ShadowmaskMode shadowmaskMode { get; set; }
        public static SkinWeights skinWeights { get; set; }
        public static bool softParticles { get; set; }
        public static bool softVegetation { get; set; }
        public static bool streamingMipmapsActive { get; set; }
        public static int vSyncCount { get; set; }
        public static Rendering.RenderPipelineAsset renderPipeline { get; set; }
        public static int GetQualityLevel() { return 1; }
        public static void SetQualityLevel(int index) { }
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) { }
        public static void IncreaseLevel() { }
        public static void IncreaseLevel(bool applyExpensiveChanges) { }
        public static void DecreaseLevel() { }
        public static void DecreaseLevel(bool applyExpensiveChanges) { }
        public static bool IsQualityLevelSet(int index) { return true; }
    }
    public struct LayerMask
    {
        public int value;
        public static implicit operator int(LayerMask mask) { return mask.value; }
        public static implicit operator LayerMask(int intVal) { return new LayerMask { value = intVal }; }
        public static int NameToLayer(string layerName) { return 0; }
        public static string LayerToName(int layer) { return ""; }
        public static int GetMask(params string[] layerNames) { return ~0; }
    }
    public static class Gizmos
    {
        public static Color color { get; set; }
        public static Matrix4x4 matrix { get; set; }
        public static void DrawLine(Vector3 from, Vector3 to) { }
        public static void DrawRay(Vector3 from, Vector3 direction) { }
        public static void DrawRay(Ray ray) { }
        public static void DrawSphere(Vector3 center, float radius) { }
        public static void DrawWireSphere(Vector3 center, float radius) { }
        public static void DrawCube(Vector3 center, Vector3 size) { }
        public static void DrawWireCube(Vector3 center, Vector3 size) { }
        public static void DrawIcon(Vector3 center, string name) { }
        public static void DrawGUITexture(Rect screenRect, Texture texture) { }
    }

    // ---------- Physique ----------
    public enum ForceMode { Force, Acceleration, Impulse, VelocityChange }
    [Flags] public enum RigidbodyConstraints { None = 0, FreezePositionX = 2, FreezePositionY = 4, FreezePositionZ = 8, FreezeRotationX = 16, FreezeRotationY = 32, FreezeRotationZ = 64, FreezePosition = 14, FreezeRotation = 112, FreezeAll = 126 }
    public enum RigidbodyInterpolation { None, Interpolate, Extrapolate }
    public enum CollisionDetectionMode { Discrete, Continuous, ContinuousDynamic, ContinuousSpeculative }
    public class Rigidbody : Component
    {
        public Vector3 velocity { get; set; }
        public Vector3 linearVelocity { get; set; }
        public Vector3 angularVelocity { get; set; }
        public float mass;
        public float drag;
        public float linearDamping;
        public float angularDrag;
        public float angularDamping;
        public bool useGravity;
        public bool isKinematic;
        public bool freezeRotation;
        public RigidbodyConstraints constraints;
        public RigidbodyInterpolation interpolation;
        public CollisionDetectionMode collisionDetectionMode;
        public bool detectCollisions;
        public Vector3 position { get; set; }
        public Quaternion rotation { get; set; }
        public Vector3 centerOfMass { get; set; }
        public Vector3 worldCenterOfMass { get { return position; } }
        public float maxAngularVelocity;
        public float maxLinearVelocity;
        public float sleepThreshold;
        public bool IsSleeping() { return false; }
        public void Sleep() { }
        public void WakeUp() { }
        public void AddForce(Vector3 force) { }
        public void AddForce(Vector3 force, ForceMode mode) { }
        public void AddForce(float x, float y, float z) { }
        public void AddForce(float x, float y, float z, ForceMode mode) { }
        public void AddRelativeForce(Vector3 force) { }
        public void AddRelativeForce(Vector3 force, ForceMode mode) { }
        public void AddTorque(Vector3 torque) { }
        public void AddTorque(Vector3 torque, ForceMode mode) { }
        public void AddRelativeTorque(Vector3 torque) { }
        public void AddExplosionForce(float explosionForce, Vector3 explosionPosition, float explosionRadius) { }
        public void AddExplosionForce(float explosionForce, Vector3 explosionPosition, float explosionRadius, float upwardsModifier) { }
        public void MovePosition(Vector3 position) { }
        public void MoveRotation(Quaternion rotation) { }
        public Vector3 GetPointVelocity(Vector3 worldPoint) { return Vector3.zero; }
        public Vector3 GetRelativePointVelocity(Vector3 relativePoint) { return Vector3.zero; }
        public Vector3 ClosestPointOnBounds(Vector3 position) { return position; }
    }
    public enum PhysicMaterialCombine { Average, Multiply, Minimum, Maximum }
    public class PhysicsMaterial : Object
    {
        public float bounciness;
        public float dynamicFriction;
        public float staticFriction;
        public PhysicMaterialCombine bounceCombine;
        public PhysicMaterialCombine frictionCombine;
    }
    public class PhysicMaterial : PhysicsMaterial { }
    public class Collider : Component
    {
        public bool enabled;
        public bool isTrigger;
        public Bounds bounds { get { return new Bounds(); } }
        public PhysicsMaterial material { get; set; }
        public PhysicsMaterial sharedMaterial { get; set; }
        public Rigidbody attachedRigidbody { get { return null; } }
        public bool providesContacts;
        public Vector3 ClosestPoint(Vector3 position) { return position; }
        public Vector3 ClosestPointOnBounds(Vector3 position) { return position; }
        public bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance) { hitInfo = new RaycastHit(); return false; }
    }
    public class BoxCollider : Collider { public Vector3 center; public Vector3 size; }
    public class SphereCollider : Collider { public Vector3 center; public float radius; }
    public class CapsuleCollider : Collider { public Vector3 center; public float radius; public float height; public int direction; }
    public class MeshCollider : Collider { public Mesh sharedMesh; public bool convex; public MeshColliderCookingOptions cookingOptions; }
    [Flags] public enum MeshColliderCookingOptions { None = 0, CookForFasterSimulation = 1, EnableMeshCleaning = 2, WeldColocatedVertices = 4, UseFastMidphase = 8 }
    public class WheelCollider : Collider { public float radius; public float mass; public bool isGrounded { get { return true; } } }
    public class TerrainCollider : Collider { }
    public struct ContactPoint
    {
        public Vector3 point;
        public Vector3 normal;
        public float separation;
        public Collider thisCollider;
        public Collider otherCollider;
    }
    public class Collision
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public Collider collider { get { return null; } }
        public Rigidbody rigidbody { get { return null; } }
        public Vector3 relativeVelocity { get { return Vector3.zero; } }
        public ContactPoint[] contacts { get { return new ContactPoint[0]; } }
        public int contactCount { get { return 0; } }
        public Vector3 impulse { get { return Vector3.zero; } }
        public ContactPoint GetContact(int index) { return new ContactPoint(); }
    }
    public struct RaycastHit
    {
        public Vector3 point;
        public Vector3 normal;
        public float distance;
        public Vector2 textureCoord;
        public Collider collider;
        public Rigidbody rigidbody;
        public Transform transform;
        public int triangleIndex;
        public Vector3 barycentricCoordinate;
        public Vector2 lightmapCoord;
    }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public static class Physics
    {
        public const int DefaultRaycastLayers = -5;
        public const int AllLayers = -1;
        public const int IgnoreRaycastLayer = 2;
        public static Vector3 gravity { get; set; }
        public static float bounceThreshold { get; set; }
        public static float defaultContactOffset { get; set; }
        public static bool queriesHitTriggers { get; set; }
        public static bool queriesHitBackfaces { get; set; }
        public static bool Raycast(Vector3 origin, Vector3 direction) { return false; }
        public static bool Raycast(Vector3 origin, Vector3 direction, float maxDistance) { return false; }
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hitInfo) { hitInfo = new RaycastHit(); return false; }
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hitInfo, float maxDistance) { hitInfo = new RaycastHit(); return false; }
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hitInfo, float maxDistance, int layerMask) { hitInfo = new RaycastHit(); return false; }
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hitInfo, float maxDistance, int layerMask, QueryTriggerInteraction queryTriggerInteraction) { hitInfo = new RaycastHit(); return false; }
        public static bool Raycast(Ray ray) { return false; }
        public static bool Raycast(Ray ray, float maxDistance) { return false; }
        public static bool Raycast(Ray ray, out RaycastHit hitInfo) { hitInfo = new RaycastHit(); return false; }
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance) { hitInfo = new RaycastHit(); return false; }
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance, int layerMask) { hitInfo = new RaycastHit(); return false; }
        public static RaycastHit[] RaycastAll(Vector3 origin, Vector3 direction) { return new RaycastHit[0]; }
        public static RaycastHit[] RaycastAll(Vector3 origin, Vector3 direction, float maxDistance) { return new RaycastHit[0]; }
        public static RaycastHit[] RaycastAll(Vector3 origin, Vector3 direction, float maxDistance, int layerMask) { return new RaycastHit[0]; }
        public static RaycastHit[] RaycastAll(Ray ray, float maxDistance) { return new RaycastHit[0]; }
        public static int RaycastNonAlloc(Vector3 origin, Vector3 direction, RaycastHit[] results) { return 0; }
        public static int RaycastNonAlloc(Vector3 origin, Vector3 direction, RaycastHit[] results, float maxDistance) { return 0; }
        public static int RaycastNonAlloc(Vector3 origin, Vector3 direction, RaycastHit[] results, float maxDistance, int layerMask) { return 0; }
        public static Collider[] OverlapSphere(Vector3 position, float radius) { return new Collider[0]; }
        public static Collider[] OverlapSphere(Vector3 position, float radius, int layerMask) { return new Collider[0]; }
        public static int OverlapSphereNonAlloc(Vector3 position, float radius, Collider[] results) { return 0; }
        public static int OverlapSphereNonAlloc(Vector3 position, float radius, Collider[] results, int layerMask) { return 0; }
        public static Collider[] OverlapBox(Vector3 center, Vector3 halfExtents) { return new Collider[0]; }
        public static Collider[] OverlapBox(Vector3 center, Vector3 halfExtents, Quaternion orientation) { return new Collider[0]; }
        public static Collider[] OverlapBox(Vector3 center, Vector3 halfExtents, Quaternion orientation, int layerMask) { return new Collider[0]; }
        public static Collider[] OverlapCapsule(Vector3 point0, Vector3 point1, float radius) { return new Collider[0]; }
        public static bool CheckSphere(Vector3 position, float radius) { return false; }
        public static bool CheckSphere(Vector3 position, float radius, int layerMask) { return false; }
        public static bool CheckBox(Vector3 center, Vector3 halfExtents) { return false; }
        public static bool CheckCapsule(Vector3 start, Vector3 end, float radius) { return false; }
        public static bool SphereCast(Vector3 origin, float radius, Vector3 direction) { return false; }
        public static bool SphereCast(Vector3 origin, float radius, Vector3 direction, out RaycastHit hitInfo) { hitInfo = new RaycastHit(); return false; }
        public static bool SphereCast(Vector3 origin, float radius, Vector3 direction, out RaycastHit hitInfo, float maxDistance) { hitInfo = new RaycastHit(); return false; }
        public static bool SphereCast(Vector3 origin, float radius, Vector3 direction, out RaycastHit hitInfo, float maxDistance, int layerMask) { hitInfo = new RaycastHit(); return false; }
        public static bool BoxCast(Vector3 center, Vector3 halfExtents, Vector3 direction) { return false; }
        public static bool BoxCast(Vector3 center, Vector3 halfExtents, Vector3 direction, out RaycastHit hitInfo) { hitInfo = new RaycastHit(); return false; }
        public static bool BoxCast(Vector3 center, Vector3 halfExtents, Vector3 direction, out RaycastHit hitInfo, Quaternion orientation, float maxDistance) { hitInfo = new RaycastHit(); return false; }
        public static bool CapsuleCast(Vector3 point1, Vector3 point2, float radius, Vector3 direction) { return false; }
        public static bool CapsuleCast(Vector3 point1, Vector3 point2, float radius, Vector3 direction, out RaycastHit hitInfo, float maxDistance) { hitInfo = new RaycastHit(); return false; }
        public static bool Linecast(Vector3 start, Vector3 end) { return false; }
        public static bool Linecast(Vector3 start, Vector3 end, out RaycastHit hitInfo) { hitInfo = new RaycastHit(); return false; }
        public static bool Linecast(Vector3 start, Vector3 end, out RaycastHit hitInfo, int layerMask) { hitInfo = new RaycastHit(); return false; }
        public static void IgnoreCollision(Collider collider1, Collider collider2) { }
        public static void IgnoreCollision(Collider collider1, Collider collider2, bool ignore) { }
        public static bool GetIgnoreCollision(Collider collider1, Collider collider2) { return false; }
        public static void IgnoreLayerCollision(int layer1, int layer2) { }
        public static void IgnoreLayerCollision(int layer1, int layer2, bool ignore) { }
        public static bool GetIgnoreLayerCollision(int layer1, int layer2) { return false; }
        public static void Simulate(float step) { }
        public static void SyncTransforms() { }
        public static Vector3 ClosestPoint(Vector3 position, Collider collider, Vector3 colliderPosition, Quaternion colliderRotation) { return position; }
    }
    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public class CharacterController : Collider
    {
        public Vector3 velocity { get { return Vector3.zero; } }
        public bool isGrounded { get { return true; } }
        public CollisionFlags collisionFlags { get { return CollisionFlags.None; } }
        public float radius;
        public float height;
        public Vector3 center;
        public float slopeLimit;
        public float stepOffset;
        public float skinWidth;
        public float minMoveDistance;
        public bool detectCollisions;
        public bool enableOverlapRecovery;
        public CollisionFlags Move(Vector3 motion) { return CollisionFlags.None; }
        public bool SimpleMove(Vector3 speed) { return true; }
    }
    public class Joint : Component { public Rigidbody connectedBody; public bool enableCollision; public float breakForce; public float breakTorque; }
    public class HingeJoint : Joint { public Vector3 axis; public Vector3 anchor; public bool useSpring; public bool useMotor; public bool useLimits; }
    public class SpringJoint : Joint { public Vector3 anchor; public float spring; public float damper; public float minDistance; public float maxDistance; }
    public class FixedJoint : Joint { public Vector3 anchor; }
    public class ConfigurableJoint : Joint { public Vector3 anchor; public Vector3 axis; }

    // ---------- Audio ----------
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public enum AudioVelocityUpdateMode { Auto, Fixed, Dynamic }
    public class AudioClip : Object
    {
        public float length { get { return 0f; } }
        public int samples { get { return 0; } }
        public int channels { get { return 2; } }
        public int frequency { get { return 44100; } }
        public bool isReadyToPlay { get { return true; } }
        public AudioClipLoadType loadType { get { return AudioClipLoadType.DecompressOnLoad; } }
        public bool GetData(float[] data, int offsetSamples) { return false; }
        public bool SetData(float[] data, int offsetSamples) { return false; }
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) { return new AudioClip(); }
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream, AudioClip.PCMReaderCallback pcmreadercallback) { return new AudioClip(); }
        public delegate void PCMReaderCallback(float[] data);
        public delegate void PCMSetPositionCallback(int position);
    }
    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }
    public class AudioSource : Behaviour
    {
        public AudioClip clip;
        public float volume;
        public float pitch;
        public bool loop;
        public bool playOnAwake;
        public bool mute;
        public bool isPlaying { get { return false; } }
        public bool isVirtual { get { return false; } }
        public float time { get; set; }
        public int timeSamples { get; set; }
        public float spatialBlend;
        public float panStereo;
        public float dopplerLevel;
        public float spread;
        public int priority;
        public float minDistance;
        public float maxDistance;
        public AudioRolloffMode rolloffMode;
        public Audio.AudioMixerGroup outputAudioMixerGroup;
        public bool bypassEffects;
        public bool bypassListenerEffects;
        public bool bypassReverbZones;
        public float reverbZoneMix;
        public AnimationCurve customRolloffCurve;
        public void Play() { }
        public void Play(ulong delay) { }
        public void PlayDelayed(float delay) { }
        public void PlayScheduled(double time) { }
        public void PlayOneShot(AudioClip clip) { }
        public void PlayOneShot(AudioClip clip, float volumeScale) { }
        public void Pause() { }
        public void UnPause() { }
        public void Stop() { }
        public void SetScheduledStartTime(double time) { }
        public void SetScheduledEndTime(double time) { }
        public static void PlayClipAtPoint(AudioClip clip, Vector3 position) { }
        public static void PlayClipAtPoint(AudioClip clip, Vector3 position, float volume) { }
    }
    public class AudioListener : Behaviour
    {
        public static float volume { get; set; }
        public static bool pause { get; set; }
        public static void GetOutputData(float[] samples, int channel) { }
        public static float[] GetSpectrumData(int numSamples, int channel, FFTWindow window) { return new float[0]; }
    }
    public enum FFTWindow { Rectangular, Triangle, Hamming, Hanning, Blackman, BlackmanHarris }

    // ---------- Particules ----------
    public enum ParticleSystemSimulationSpace { Local, World, Custom }
    public enum ParticleSystemScalingMode { Hierarchy, Local, Shape }
    public enum ParticleSystemStopBehavior { StopEmitting, StopEmittingAndClear }
    public enum ParticleSystemShapeType { Sphere, Hemisphere, Cone, Box, Mesh, Circle, Edge, Donut, Rectangle, Sprite, MeshRenderer, SkinnedMeshRenderer, BoxShell, BoxEdge, SingleSidedEdge }
    public enum ParticleSystemRenderMode { Billboard, Stretch, HorizontalBillboard, VerticalBillboard, Mesh, None }
    public enum ParticleSystemSortMode { None, ByDistance, OldestInFront, YoungestInFront, Depth }
    public class ParticleSystem : Component
    {
        public struct EmitParams { public Vector3 position; public Vector3 velocity; public Color startColor; public float startSize; public bool applyShapeToPosition; }
        public void Emit(EmitParams p, int count) { }
        public struct MinMaxCurve
        {
            public float constant;
            public float constantMin, constantMax;
            public AnimationCurve curve;
            public ParticleSystemCurveMode mode;
            public float curveMultiplier;
            public MinMaxCurve(float constant) { this.constant = constant; constantMin = constantMax = constant; curve = null; mode = ParticleSystemCurveMode.Constant; curveMultiplier = 1; }
            public MinMaxCurve(float min, float max) { constant = max; constantMin = min; constantMax = max; curve = null; mode = ParticleSystemCurveMode.TwoConstants; curveMultiplier = 1; }
            public MinMaxCurve(float multiplier, AnimationCurve curve) { constant = 0; constantMin = constantMax = 0; this.curve = curve; mode = ParticleSystemCurveMode.Curve; curveMultiplier = multiplier; }
            public float Evaluate(float time) { return constant; }
            public static implicit operator MinMaxCurve(float constant) { return new MinMaxCurve(constant); }
        }
        public struct MinMaxGradient
        {
            public Color color;
            public Color colorMin, colorMax;
            public Gradient gradient;
            public ParticleSystemGradientMode mode;
            public MinMaxGradient(Color color) { this.color = color; colorMin = colorMax = color; gradient = null; mode = ParticleSystemGradientMode.Color; }
            public MinMaxGradient(Color min, Color max) { color = max; colorMin = min; colorMax = max; gradient = null; mode = ParticleSystemGradientMode.TwoColors; }
            public MinMaxGradient(Gradient gradient) { color = Color.white; colorMin = colorMax = Color.white; this.gradient = gradient; mode = ParticleSystemGradientMode.Gradient; }
            public Color Evaluate(float time) { return color; }
            public static implicit operator MinMaxGradient(Color color) { return new MinMaxGradient(color); }
            public static implicit operator MinMaxGradient(Gradient gradient) { return new MinMaxGradient(gradient); }
        }
        public class MainModule
        {
            public float duration;
            public bool loop;
            public bool prewarm;
            public MinMaxCurve startDelay;
            public MinMaxCurve startLifetime;
            public MinMaxCurve startSpeed;
            public bool startSize3D;
            public MinMaxCurve startSize;
            public MinMaxCurve startSizeX, startSizeY, startSizeZ;
            public bool startRotation3D;
            public MinMaxCurve startRotation;
            public MinMaxCurve startRotationX, startRotationY, startRotationZ;
            public float flipRotation;
            public MinMaxGradient startColor;
            public MinMaxCurve gravityModifier;
            public ParticleSystemSimulationSpace simulationSpace;
            public Transform customSimulationSpace;
            public float simulationSpeed;
            public bool useUnscaledTime;
            public ParticleSystemScalingMode scalingMode;
            public bool playOnAwake;
            public int maxParticles;
            public ParticleSystemEmitterVelocityMode emitterVelocityMode;
            public ParticleSystemStopAction stopAction;
            public ParticleSystemCullingMode cullingMode;
            public ParticleSystemRingBufferMode ringBufferMode;
        }
        public class EmissionModule
        {
            public bool enabled;
            public MinMaxCurve rateOverTime;
            public MinMaxCurve rateOverDistance;
            public int burstCount;
            public void SetBursts(Burst[] bursts) { }
            public Burst GetBurst(int index) { return new Burst(); }
            public void SetBurst(int index, Burst burst) { }
        }
        public struct Burst
        {
            public float time;
            public MinMaxCurve count;
            public int cycleCount;
            public float repeatInterval;
            public float probability;
            public Burst(float time, short count) { this.time = time; this.count = count; cycleCount = 0; repeatInterval = 0.01f; probability = 1f; }
            public Burst(float time, short minCount, short maxCount) { this.time = time; count = new MinMaxCurve(minCount, maxCount); cycleCount = 0; repeatInterval = 0.01f; probability = 1f; }
        }
        public class ShapeModule
        {
            public bool enabled;
            public ParticleSystemShapeType shapeType;
            public float angle;
            public float radius;
            public float radiusThickness;
            public float arc;
            public float length;
            public Vector3 boxThickness;
            public Vector3 position;
            public Vector3 rotation;
            public Vector3 scale;
            public Mesh mesh;
            public MeshRenderer meshRenderer;
            public SkinnedMeshRenderer skinnedMeshRenderer;
            public Sprite sprite;
            public Texture texture;
        }
        public class VelocityOverLifetimeModule
        {
            public bool enabled;
            public MinMaxCurve x, y, z;
            public MinMaxCurve speedModifier;
            public ParticleSystemSimulationSpace space;
            public MinMaxCurve orbitalX, orbitalY, orbitalZ;
            public MinMaxCurve radial;
        }
        public class ColorOverLifetimeModule { public bool enabled; public MinMaxGradient color; }
        public class SizeOverLifetimeModule { public bool enabled; public MinMaxCurve size; public MinMaxCurve x, y, z; public bool separateAxes; }
        public class RotationOverLifetimeModule { public bool enabled; public MinMaxCurve x, y, z; public bool separateAxes; }
        public class ForceOverLifetimeModule { public bool enabled; public MinMaxCurve x, y, z; public ParticleSystemSimulationSpace space; }
        public class NoiseModule { public bool enabled; public MinMaxCurve strength; public float frequency; public int octaveCount; public float scrollSpeed; public bool damping; }
        public class TrailModule { public bool enabled; public float ratio; public MinMaxCurve lifetime; public float minVertexDistance; public bool worldSpace; public bool dieWithParticles; public MinMaxGradient colorOverLifetime; public MinMaxCurve widthOverTrail; }
        public class TextureSheetAnimationModule { public bool enabled; public int numTilesX; public int numTilesY; public ParticleSystemAnimationType animation; public MinMaxCurve frameOverTime; }
        public MainModule main { get { return new MainModule(); } }
        public EmissionModule emission { get { return new EmissionModule(); } }
        public ShapeModule shape { get { return new ShapeModule(); } }
        public VelocityOverLifetimeModule velocityOverLifetime { get { return new VelocityOverLifetimeModule(); } }
        public ColorOverLifetimeModule colorOverLifetime { get { return new ColorOverLifetimeModule(); } }
        public SizeOverLifetimeModule sizeOverLifetime { get { return new SizeOverLifetimeModule(); } }
        public RotationOverLifetimeModule rotationOverLifetime { get { return new RotationOverLifetimeModule(); } }
        public ForceOverLifetimeModule forceOverLifetime { get { return new ForceOverLifetimeModule(); } }
        public NoiseModule noise { get { return new NoiseModule(); } }
        public TrailModule trails { get { return new TrailModule(); } }
        public TextureSheetAnimationModule textureSheetAnimation { get { return new TextureSheetAnimationModule(); } }
        public bool isPlaying { get { return false; } }
        public bool isPaused { get { return false; } }
        public bool isStopped { get { return true; } }
        public bool isEmitting { get { return false; } }
        public int particleCount { get { return 0; } }
        public float time { get; set; }
        public float totalTime { get { return 0f; } }
        public void Play() { }
        public void Play(bool withChildren) { }
        public void Pause() { }
        public void Pause(bool withChildren) { }
        public void Stop() { }
        public void Stop(bool withChildren) { }
        public void Stop(bool withChildren, ParticleSystemStopBehavior stopBehavior) { }
        public void Clear() { }
        public void Clear(bool withChildren) { }
        public void Emit(int count) { }
        public void Simulate(float t) { }
        public void Simulate(float t, bool withChildren) { }
        public void Simulate(float t, bool withChildren, bool restart) { }
    }
    public enum ParticleSystemCurveMode { Constant, Curve, TwoCurves, TwoConstants }
    public enum ParticleSystemGradientMode { Color, Gradient, TwoColors, TwoGradients, RandomColor }
    public enum ParticleSystemEmitterVelocityMode { Transform, Rigidbody }
    public enum ParticleSystemStopAction { None, Disable, Destroy, Callback }
    public enum ParticleSystemCullingMode { Automatic, PauseAndCatchup, Pause, AlwaysSimulate }
    public enum ParticleSystemRingBufferMode { Disabled, PauseUntilReplaced, LoopUntilReplaced }
    public enum ParticleSystemAnimationType { WholeSheet, SingleRow }
    public class ParticleSystemRenderer : Renderer
    {
        public ParticleSystemRenderMode renderMode;
        public Mesh mesh;
        public float lengthScale;
        public float velocityScale;
        public float cameraVelocityScale;
        public ParticleSystemSortMode sortMode;
        public float sortingFudge;
        public float minParticleSize;
        public float maxParticleSize;
        public Material trailMaterial;
    }

    // ---------- Animation ----------
    public class RuntimeAnimatorController : Object { public AnimationClip[] animationClips { get { return new AnimationClip[0]; } } }
    public class AnimatorOverrideController : RuntimeAnimatorController { }
    public class AnimationClip : Object
    {
        public float length { get { return 0f; } }
        public float frameRate;
        public WrapMode wrapMode;
        public bool legacy;
        public bool isLooping { get { return false; } }
        public void SampleAnimation(GameObject go, float time) { }
    }
    public struct AnimatorStateInfo
    {
        public float normalizedTime { get { return 0f; } }
        public float length { get { return 0f; } }
        public float speed { get { return 1f; } }
        public int fullPathHash { get { return 0; } }
        public int shortNameHash { get { return 0; } }
        public bool IsName(string name) { return false; }
        public bool IsTag(string tag) { return false; }
    }
    public enum AnimatorUpdateMode { Normal, AnimatePhysics, UnscaledTime }
    public enum AnimatorCullingMode { AlwaysAnimate, CullUpdateTransforms, CullCompletely }
    public class Animator : Behaviour
    {
        public RuntimeAnimatorController runtimeAnimatorController;
        public Avatar avatar;
        public bool applyRootMotion;
        public AnimatorUpdateMode updateMode;
        public AnimatorCullingMode cullingMode;
        public float speed;
        public bool isInitialized { get { return true; } }
        public bool isHuman { get { return false; } }
        public Vector3 velocity { get { return Vector3.zero; } }
        public Vector3 angularVelocity { get { return Vector3.zero; } }
        public Transform GetBoneTransform(HumanBodyBones humanBoneId) { return null; }
        public void SetFloat(string name, float value) { }
        public void SetFloat(int id, float value) { }
        public void SetFloat(string name, float value, float dampTime, float deltaTime) { }
        public float GetFloat(string name) { return 0f; }
        public void SetBool(string name, bool value) { }
        public void SetBool(int id, bool value) { }
        public bool GetBool(string name) { return false; }
        public void SetInteger(string name, int value) { }
        public void SetInteger(int id, int value) { }
        public int GetInteger(string name) { return 0; }
        public void SetTrigger(string name) { }
        public void SetTrigger(int id) { }
        public void ResetTrigger(string name) { }
        public void ResetTrigger(int id) { }
        public void Play(string stateName) { }
        public void Play(string stateName, int layer) { }
        public void Play(string stateName, int layer, float normalizedTime) { }
        public void Play(int stateNameHash) { }
        public void CrossFade(string stateName, float normalizedTransitionDuration) { }
        public void CrossFade(string stateName, float normalizedTransitionDuration, int layer) { }
        public AnimatorStateInfo GetCurrentAnimatorStateInfo(int layerIndex) { return new AnimatorStateInfo(); }
        public AnimatorStateInfo GetNextAnimatorStateInfo(int layerIndex) { return new AnimatorStateInfo(); }
        public bool IsInTransition(int layerIndex) { return false; }
        public int layerCount { get { return 1; } }
        public float GetLayerWeight(int layerIndex) { return 1f; }
        public void SetLayerWeight(int layerIndex, float weight) { }
        public void Update(float deltaTime) { }
        public void Rebind() { }
        public static int StringToHash(string name) { return name.GetHashCode(); }
    }
    public class Avatar : Object { public bool isValid { get { return true; } } public bool isHuman { get { return false; } } }
    public enum HumanBodyBones { Hips, LeftUpperLeg, RightUpperLeg, LeftLowerLeg, RightLowerLeg, LeftFoot, RightFoot, Spine, Chest, Neck, Head, LeftShoulder, RightShoulder, LeftUpperArm, RightUpperArm, LeftLowerArm, RightLowerArm, LeftHand, RightHand, LeftToes, RightToes, LeftEye, RightEye, Jaw, LeftThumbProximal, LeftThumbIntermediate, LeftThumbDistal, LeftIndexProximal, LeftIndexIntermediate, LeftIndexDistal, LeftMiddleProximal, LeftMiddleIntermediate, LeftMiddleDistal, LeftRingProximal, LeftRingIntermediate, LeftRingDistal, LeftLittleProximal, LeftLittleIntermediate, LeftLittleDistal, RightThumbProximal, RightThumbIntermediate, RightThumbDistal, RightIndexProximal, RightIndexIntermediate, RightIndexDistal, RightMiddleProximal, RightMiddleIntermediate, RightMiddleDistal, RightRingProximal, RightRingIntermediate, RightRingDistal, RightLittleProximal, RightLittleIntermediate, RightLittleDistal, UpperChest, LastBone }
    public class Animation : Behaviour
    {
        public AnimationClip clip;
        public bool playAutomatically;
        public WrapMode wrapMode;
        public bool isPlaying { get { return false; } }
        public bool Play() { return true; }
        public bool Play(string animation) { return true; }
        public void Stop() { }
        public void Stop(string name) { }
        public void Rewind() { }
        public void Sample() { }
        public AnimationState this[string name] { get { return new AnimationState(); } }
    }
    public class AnimationState
    {
        public float time;
        public float speed;
        public float length { get { return 0f; } }
        public float normalizedTime { get; set; }
        public bool enabled;
        public float weight;
        public int layer;
        public WrapMode wrapMode;
    }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 arg0);
    public delegate void UnityAction<T0, T1>(T0 arg0, T1 arg1);
    public delegate void UnityAction<T0, T1, T2>(T0 arg0, T1 arg1, T2 arg2);
    public delegate void UnityAction<T0, T1, T2, T3>(T0 arg0, T1 arg1, T2 arg2, T3 arg3);
    [Serializable]
    public class UnityEvent
    {
        public void AddListener(UnityAction call) { }
        public void RemoveListener(UnityAction call) { }
        public void RemoveAllListeners() { }
        public void Invoke() { }
        public int GetPersistentEventCount() { return 0; }
    }
    [Serializable]
    public class UnityEvent<T0>
    {
        public void AddListener(UnityAction<T0> call) { }
        public void RemoveListener(UnityAction<T0> call) { }
        public void RemoveAllListeners() { }
        public void Invoke(T0 arg0) { }
    }
    [Serializable] public class UnityEvent<T0, T1>
    {
        public void AddListener(UnityAction<T0, T1> call) { }
        public void RemoveListener(UnityAction<T0, T1> call) { }
        public void RemoveAllListeners() { }
        public void Invoke(T0 arg0, T1 arg1) { }
    }
}

namespace UnityEngine.SceneManagement
{
    public enum LoadSceneMode { Single, Additive }
    public enum LoadSceneParametersPhysicsMode { None, Physics2D, Physics3D }
    public struct LoadSceneParameters
    {
        public LoadSceneMode loadSceneMode;
        public LoadSceneParametersPhysicsMode localPhysicsMode;
        public LoadSceneParameters(LoadSceneMode mode) { loadSceneMode = mode; localPhysicsMode = LoadSceneParametersPhysicsMode.None; }
    }
    public struct Scene
    {
        public string name { get { return ""; } }
        public string path { get { return ""; } }
        public int buildIndex { get { return 0; } }
        public bool isLoaded { get { return true; } }
        public bool isDirty { get { return false; } }
        public bool isSubScene { get; set; }
        public int rootCount { get { return 0; } }
        public GameObject[] GetRootGameObjects() { return new GameObject[0]; }
        public void GetRootGameObjects(List<GameObject> rootGameObjects) { }
        public bool IsValid() { return true; }
    }
    public static class SceneManager
    {
        public static int sceneCount { get { return 1; } }
        public static int sceneCountInBuildSettings { get { return 3; } }
        public static Scene GetActiveScene() { return new Scene(); }
        public static bool SetActiveScene(Scene scene) { return true; }
        public static Scene GetSceneAt(int index) { return new Scene(); }
        public static Scene GetSceneByName(string name) { return new Scene(); }
        public static Scene GetSceneByPath(string scenePath) { return new Scene(); }
        public static Scene GetSceneByBuildIndex(int buildIndex) { return new Scene(); }
        public static Scene CreateScene(string sceneName) { return new Scene(); }
        public static void LoadScene(string sceneName) { }
        public static void LoadScene(string sceneName, LoadSceneMode mode) { }
        public static void LoadScene(int sceneBuildIndex) { }
        public static void LoadScene(int sceneBuildIndex, LoadSceneMode mode) { }
        public static AsyncOperation LoadSceneAsync(string sceneName) { return new AsyncOperation(); }
        public static AsyncOperation LoadSceneAsync(string sceneName, LoadSceneMode mode) { return new AsyncOperation(); }
        public static AsyncOperation LoadSceneAsync(int sceneBuildIndex) { return new AsyncOperation(); }
        public static AsyncOperation LoadSceneAsync(int sceneBuildIndex, LoadSceneMode mode) { return new AsyncOperation(); }
        public static AsyncOperation UnloadSceneAsync(string sceneName) { return new AsyncOperation(); }
        public static AsyncOperation UnloadSceneAsync(int sceneBuildIndex) { return new AsyncOperation(); }
        public static AsyncOperation UnloadSceneAsync(Scene scene) { return new AsyncOperation(); }
        public static void MoveGameObjectToScene(GameObject go, Scene scene) { }
        public static void MergeScenes(Scene sourceScene, Scene destinationScene) { }
        public static event Action<Scene, LoadSceneMode> sceneLoaded { add { } remove { } }
        public static event Action<Scene> sceneUnloaded { add { } remove { } }
        public static event Action<Scene, Scene> activeSceneChanged { add { } remove { } }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum BlendMode { Zero, One, DstColor, SrcColor, OneMinusDstColor, SrcAlpha, OneMinusSrcColor, DstAlpha, OneMinusDstAlpha, SrcAlphaSaturate, OneMinusSrcAlpha }
    public enum BlendOp { Add, Subtract, ReverseSubtract, Min, Max, LogicalClear, LogicalSet, LogicalCopy, LogicalCopyInverted, LogicalNoop, LogicalInvert, LogicalAnd, LogicalNand, LogicalOr, LogicalNor, LogicalXor, LogicalEquiv, LogicalAndReverse, LogicalAndInverted, LogicalOrReverse, LogicalOrInverted }
    public enum CompareFunction { Disabled, Never, Less, Equal, LessEqual, Greater, NotEqual, GreaterEqual, Always }
    public enum CullMode { Off, Front, Back }
    public enum RenderQueue { Background = 1000, Geometry = 2000, AlphaTest = 2450, GeometryLast = 2500, Transparent = 3000, Overlay = 4000 }
    public enum LightProbeUsage { Off, BlendProbes, UseProxyVolume, CustomProvided }
    public enum ReflectionProbeUsage { Off, BlendProbes, BlendProbesAndSkybox, Simple }
    public enum AmbientMode { Skybox, Trilight, Flat, Custom }
    public enum DefaultReflectionMode { Skybox, Custom }
    public enum CameraEvent { BeforeDepthTexture, AfterDepthTexture, BeforeDepthNormalsTexture, AfterDepthNormalsTexture, BeforeGBuffer, AfterGBuffer, BeforeLighting, AfterLighting, BeforeFinalPass, AfterFinalPass, BeforeForwardOpaque, AfterForwardOpaque, BeforeForwardAlpha, AfterForwardAlpha, BeforeImageEffectsOpaque, AfterImageEffectsOpaque, BeforeImageEffects, AfterImageEffects, AfterEverything, BeforeReflections, AfterReflections, BeforeHaloAndLensFlares, AfterHaloAndLensFlares }
    public enum LightEvent { BeforeShadowMap, AfterShadowMap, BeforeScreenspaceMask, AfterScreenspaceMask, BeforeShadowMapPass, AfterShadowMapPass }
    public enum BuiltinRenderTextureType { None, CurrentActive, CameraTarget, Depth, DepthNormals, ResolvedDepth, PrepassNormalsSpec, PrepassLight, PrepassLightSpec, GBuffer0, GBuffer1, GBuffer2, GBuffer3, Reflections, MotionVectors, GBuffer4, GBuffer5, GBuffer6, GBuffer7 }
    public enum ColorSpace { Uninitialized = -1, Gamma = 0, Linear = 1 }
    public enum GraphicsDeviceType { OpenGLES2, OpenGLES3, Metal, Vulkan, Direct3D11, Direct3D12, Null }
    public enum ReflectionProbeType { Cube, Card }
    public enum ReflectionProbeRefreshMode { OnAwake, EveryFrame, ViaScripting }
    public enum ReflectionProbeTimeSlicingMode { AllFacesAtOnce, IndividualFaces, NoTimeSlicing }
    public enum ReflectionProbeClearFlags { Skybox, SolidColor }
    public enum LightProbeProxyVolumeResolutionMode { Automatic, Custom }
    public enum LightShadowResolution { FromQualitySettings = -1, Low = 0, Medium = 1, High = 2, VeryHigh = 3 }
    public enum LightUnit { Lumen, Candela, Lux, Nits, Ev100 }
    public enum LightmapBakeType { Realtime, Baked, Mixed }
    public enum LightmapsMode { NonDirectional, CombinedDirectional }
    public enum MixedLightingMode { IndirectOnly, Shadowmask, Subtractive }
    public enum ProbePlacement { }
    public class RenderPipelineAsset : ScriptableObject
    {
        public virtual string pipelineType { get { return ""; } }
        public virtual Material defaultMaterial { get { return null; } }
        public virtual Shader defaultShader { get { return null; } }
        public virtual Material defaultParticleMaterial { get { return null; } }
        public virtual Material defaultLineMaterial { get { return null; } }
        public virtual Material defaultTerrainMaterial { get { return null; } }
        public virtual Material defaultUIMaterial { get { return null; } }
        public virtual Material defaultUIOverdrawMaterial { get { return null; } }
        public virtual Material defaultUIETC1SupportedMaterial { get { return null; } }
        public virtual Material default2DMaterial { get { return null; } }
        public virtual Shader defaultSpeedTree7Shader { get { return null; } }
        public virtual Shader defaultSpeedTree8Shader { get { return null; } }
        public virtual Shader autodeskInteractiveShader { get { return null; } }
        public virtual Shader autodeskInteractiveTransparentShader { get { return null; } }
        public virtual Shader autodeskInteractiveMaskedShader { get { return null; } }
        public virtual Shader terrainDetailLitShader { get { return null; } }
        public virtual Shader terrainDetailGrassShader { get { return null; } }
        public virtual Shader terrainDetailGrassBillboardShader { get { return null; } }
        public virtual Shader defaultDecalShader { get { return null; } }
        public string[] renderingLayerMaskNames { get { return new string[0]; } }
        public string[] prefixedRenderingLayerMaskNames { get { return new string[0]; } }
        public string[] lightLayerNames { get { return new string[0]; } }
        public string[] prefixedLightLayerNames { get { return new string[0]; } }
        public virtual void OnValidate() { }
    }
    public static class GraphicsSettings
    {
        public static RenderPipelineAsset defaultRenderPipeline { get; set; }
        public static RenderPipelineAsset currentRenderPipeline { get { return defaultRenderPipeline; } }
        public static RenderPipelineAsset renderPipelineAsset { get { return defaultRenderPipeline; } set { defaultRenderPipeline = value; } }
        public static bool lightsUseLinearIntensity { get; set; }
        public static bool lightsUseColorTemperature { get; set; }
        public static bool logWhenShaderIsCompiled { get; set; }
        public static TransparencySortMode transparencySortMode { get; set; }
        public static Vector3 transparencySortAxis { get; set; }
        public static bool cameraRelativeLightCulling { get; set; }
        public static bool cameraRelativeShadowCulling { get; set; }
        public static bool useScriptableRenderPipelineBatching { get; set; }
        public static bool disableBuiltinCustomRenderTextureUpdate { get; set; }
        public static int defaultRenderingLayerMask { get; set; }
        public static string[] GetCustomRenderPipelineSettings() { return new string[0]; }
    }
    public enum TransparencySortMode { Default, Perspective, Orthographic, CustomAxis }
    public class ReflectionProbe : Behaviour
    {
        public ReflectionProbeType type;
        public Vector3 size;
        public Vector3 center;
        public float nearClipPlane;
        public float farClipPlane;
        public float intensity;
        public float blendDistance;
        public int resolution;
        public bool boxProjection;
        public bool hdr;
        public ReflectionProbeRefreshMode refreshMode;
        public ReflectionProbeTimeSlicingMode timeSlicingMode;
        public ReflectionProbeClearFlags clearFlags;
        public Color backgroundColor;
        public int cullingMask;
        public Texture bakedTexture;
        public RenderTexture realtimeTexture;
        public int RenderProbe() { return 0; }
        public int RenderProbe(RenderTexture targetTexture) { return 0; }
        public bool IsFinishedRendering(int renderId) { return true; }
    }
    public class LightProbeGroup : Component
    {
        public Vector3[] probePositions { get; set; }
    }
    public class LightProbes : Object { }
    public static class LightmapSettings
    {
        public static LightmapsMode lightmapsMode { get; set; }
        public static LightProbes lightProbes { get; set; }
        public static LightmapData[] lightmaps { get; set; }
    }
    public class LightmapData : Object
    {
        public Texture2D lightmapColor;
        public Texture2D lightmapDir;
        public Texture2D shadowMask;
    }
    // Volume (post-traitement URP)
    public class VolumeParameter
    {
        public bool overrideState;
        public virtual void SetValue(VolumeParameter parameter) { }
    }
    public class VolumeParameter<T> : VolumeParameter
    {
        public T value;
        public VolumeParameter() { }
        public VolumeParameter(T value) { this.value = value; }
        public VolumeParameter(T value, bool overrideState) { this.value = value; this.overrideState = overrideState; }
        public virtual void Override(T x) { value = x; overrideState = true; }
        public static implicit operator T(VolumeParameter<T> prop) { return prop.value; }
    }
    public class FloatParameter : VolumeParameter<float>
    {
        public FloatParameter(float value) : base(value) { }
        public FloatParameter(float value, bool overrideState) : base(value, overrideState) { }
    }
    public class ClampedFloatParameter : FloatParameter
    {
        public float min, max;
        public ClampedFloatParameter(float value, float min, float max) : base(value) { this.min = min; this.max = max; }
        public ClampedFloatParameter(float value, float min, float max, bool overrideState) : base(value, overrideState) { this.min = min; this.max = max; }
    }
    public class MinFloatParameter : FloatParameter
    {
        public float min;
        public MinFloatParameter(float value, float min) : base(value) { this.min = min; }
        public MinFloatParameter(float value, float min, bool overrideState) : base(value, overrideState) { this.min = min; }
    }
    public class IntParameter : VolumeParameter<int>
    {
        public IntParameter(int value) : base(value) { }
        public IntParameter(int value, bool overrideState) : base(value, overrideState) { }
    }
    public class BoolParameter : VolumeParameter<bool>
    {
        public BoolParameter(bool value) : base(value) { }
        public BoolParameter(bool value, bool overrideState) : base(value, overrideState) { }
    }
    public class ColorParameter : VolumeParameter<Color>
    {
        public bool hdr;
        public bool showAlpha;
        public ColorParameter(Color value) : base(value) { }
        public ColorParameter(Color value, bool overrideState) : base(value, overrideState) { }
        public ColorParameter(Color value, bool hdr, bool showAlpha, bool overrideState) : base(value, overrideState) { this.hdr = hdr; this.showAlpha = showAlpha; }
    }
    public class Vector2Parameter : VolumeParameter<Vector2> { public Vector2Parameter(Vector2 v) : base(v) { } public Vector2Parameter(Vector2 v, bool o) : base(v, o) { } }
    public class Vector3Parameter : VolumeParameter<Vector3> { public Vector3Parameter(Vector3 v) : base(v) { } public Vector3Parameter(Vector3 v, bool o) : base(v, o) { } }
    public class Vector4Parameter : VolumeParameter<Vector4> { public Vector4Parameter(Vector4 v) : base(v) { } public Vector4Parameter(Vector4 v, bool o) : base(v, o) { } }
    public class TextureParameter : VolumeParameter<Texture> { public TextureParameter(Texture v) : base(v) { } public TextureParameter(Texture v, bool o) : base(v, o) { } }
    public class VolumeComponent : ScriptableObject
    {
        public bool active = true;
        public virtual void OnEnable() { }
        public virtual void OnDisable() { }
        public virtual void Override(VolumeComponent state, float interpFactor) { }
        public virtual bool IsActive() { return active; }
        public void SetAllOverridesTo(bool state) { }
    }
    public class VolumeProfile : ScriptableObject
    {
        public List<VolumeComponent> components = new List<VolumeComponent>();
        public bool Has<T>() where T : VolumeComponent { return false; }
        public bool Has(Type type) { return false; }
        public bool TryGet<T>(out T component) where T : VolumeComponent { component = null; return false; }
        public T Add<T>(bool overrides = false) where T : VolumeComponent { return null; }
        public VolumeComponent Add(Type type, bool overrides = false) { return null; }
        public void Remove<T>() where T : VolumeComponent { }
        public void Remove(Type type) { }
        public void Reset() { }
    }
    public class Volume : MonoBehaviour
    {
        public bool isGlobal;
        public float blendDistance;
        public float weight;
        public float priority;
        public VolumeProfile profile;
        public VolumeProfile sharedProfile;
        public bool HasInstantiatedProfile() { return profile != null; }
    }
    public class VolumeManager
    {
        public static VolumeManager instance { get { return new VolumeManager(); } }
        public VolumeStack stack { get { return null; } }
        public void Update(Transform trigger, LayerMask layerMask) { }
        public void ResetMainStack() { }
    }
    public class VolumeStack
    {
        public T GetComponent<T>() where T : VolumeComponent { return null; }
        public bool RequiresReset() { return false; }
    }
    // Haut rafraîchissement : temps de travail CPU/GPU (FrameRateManager).
    public struct FrameTiming
    {
        public double cpuFrameTime;
        public double gpuFrameTime;
        public double cpuMainThreadFrameTime;
        public double cpuRenderThreadFrameTime;
    }
    public static class FrameTimingManager
    {
        public static void CaptureFrameTimings() { }
        public static uint GetLatestTimings(uint numFrames, FrameTiming[] timings) { return 0; }
    }
}

namespace UnityEngine.Rendering.Universal
{
    public enum LightRenderingMode { PerPixel, PerVertex, Disabled }
    public enum ShadowResolution { _256 = 256, _512 = 512, _1024 = 1024, _2048 = 2048, _4096 = 4096 }
    public enum MsaaQuality { Disabled = 1, _2x = 2, _4x = 4, _8x = 8 }
    public enum ColorGradingMode { LowDynamicRange, HighDynamicRange }
    public enum TonemappingMode { None, Neutral, ACES }
    public enum RenderingMode { Forward, ForwardPlus, Deferred }
    public enum DepthPrimingMode { Disabled, Auto, Forced }
    public enum CopyDepthMode { AfterTransparents, AfterOpaques }
    public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing, TemporalAntiAliasing }
    public enum AntialiasingQuality { Low, Medium, High }
    public enum CameraRenderType { Base, Overlay }
    public enum CameraOverrideOption { Off, On, UsePipelineSettings }
    public class ScriptableRendererData : ScriptableObject
    {
        public List<ScriptableRendererFeature> rendererFeatures = new List<ScriptableRendererFeature>();
        public void SetDirty() { }
        public virtual ScriptableRenderer Create() { return null; }
        public virtual void OnValidate() { }
    }
    public class ScriptableRendererFeature : ScriptableObject
    {
        public bool isActive = true;
        public virtual void Create() { }
        public virtual void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) { }
        public virtual void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData) { }
        public void SetActive(bool active) { isActive = active; }
    }
    public class ScriptableRenderer { }
    public struct RenderingData { }
    public class ScreenSpaceAmbientOcclusion : ScriptableRendererFeature { }
    public class UniversalRendererData : ScriptableRendererData
    {
        public RenderingMode renderingMode;
        public DepthPrimingMode depthPrimingMode;
        public CopyDepthMode copyDepthMode;
        public bool useNativeRenderPass;
        public UniversalRendererData() { }
    }
    public class Renderer2DData : ScriptableRendererData { }
    public class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public ScriptableRendererData[] rendererDataList { get; set; }
        public ScriptableRendererData scriptableRendererData { get { return null; } }
        public int defaultRendererIndex { get; set; }
        public bool supportsCameraDepthTexture { get; set; }
        public bool supportsCameraOpaqueTexture { get; set; }
        public bool supportsHDR { get; set; }
        public bool supportsDynamicBatching { get; set; }
        public bool supportsMixedLighting { get; set; }
        public int msaaSampleCount { get; set; }
        public float renderScale { get; set; }
        public LightRenderingMode mainLightRenderingMode { get; set; }
        public bool mainLightShadowsSupported { get; set; }
        public int mainLightShadowmapResolution { get; set; }
        public LightRenderingMode additionalLightsRenderingMode { get; set; }
        public bool additionalLightShadowsSupported { get; set; }
        public int additionalLightsShadowmapResolution { get; set; }
        public int additionalLightsPerObjectLimit { get; set; }
        public int maxAdditionalLightsCount { get; set; }
        public float shadowDistance { get; set; }
        public int shadowCascadeCount { get; set; }
        public float shadowCascade2Split { get; set; }
        public Vector3 shadowCascade4Split { get; set; }
        public float shadowDepthBias { get; set; }
        public float shadowNormalBias { get; set; }
        public float shadowCascadeBorder { get; set; }
        public float maxShadowDistance { get; set; }
        public bool useSRPBatcher { get; set; }
        public bool useAdaptivePerformance { get; set; }
        public ColorGradingMode colorGradingMode { get; set; }
        public int colorGradingLutSize { get; set; }
        public bool useFastSRGBLinearConversion { get; set; }
        public bool storeActionsOptimization { get; set; }
        public bool useRenderPassEnabled { get; set; }
        public bool supportsTerrainHoles { get; set; }
        public bool supportsLightLayers { get; set; }
        public bool supportsLightCookies { get; set; }
        public bool supportsClusterLightLoop { get; set; }
        public bool supportsSoftShadows { get; set; }
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData rendererData) { return new UniversalRenderPipelineAsset(); }
        public ScriptableRenderer GetRenderer(int index) { return null; }
    }
    public static class UniversalRenderPipeline
    {
        public static bool debugDisplaySettingsEnabled { get { return false; } }
    }
    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public CameraRenderType renderType;
        public bool renderShadows;
        public CameraOverrideOption requiresDepthTextureOption;
        public CameraOverrideOption requiresColorTextureOption;
        public bool renderPostProcessing;
        public AntialiasingMode antialiasing;
        public AntialiasingQuality antialiasingQuality;
        public bool stopNaN;
        public bool dithering;
        public bool allowXRRendering;
        public bool allowHDROutput;
        public int rendererIndex;
        public List<Camera> cameraStack = new List<Camera>();
        public LayerMask volumeLayerMask;
        public Transform volumeTrigger;
        public VolumeProfile volumeProfile;
    }
    public class UniversalAdditionalLightData : MonoBehaviour
    {
        public bool usePipelineSettings;
        public LightShadowResolution shadowResolution;
        public int shadowResolutionTier;
        public int lightLayerMask;
        public Vector2 lightCookieOffset;
        public Vector2 lightCookieSize;
    }
    // Effets de post-traitement (VolumeComponents URP)
    public sealed class Bloom : VolumeComponent
    {
        public MinFloatParameter threshold = new MinFloatParameter(0.9f, 0f);
        public MinFloatParameter intensity = new MinFloatParameter(0f, 0f);
        public ClampedFloatParameter scatter = new ClampedFloatParameter(0.7f, 0f, 1f);
        public ColorParameter tint = new ColorParameter(Color.white);
        public BoolParameter highQualityFiltering = new BoolParameter(false);
        public ClampedFloatParameter clamp = new ClampedFloatParameter(65472f, 0f, 65472f);
        public FloatParameter dirtIntensity = new FloatParameter(0f);
        public TextureParameter dirtTexture = new TextureParameter(null);
        public override bool IsActive() { return active && intensity.value > 0f; }
    }
    public sealed class Vignette : VolumeComponent
    {
        public ColorParameter color = new ColorParameter(Color.black);
        public Vector2Parameter center = new Vector2Parameter(new Vector2(0.5f, 0.5f));
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);
        public ClampedFloatParameter smoothness = new ClampedFloatParameter(0.2f, 0.01f, 1f);
        public BoolParameter rounded = new BoolParameter(false);
        public override bool IsActive() { return active && intensity.value > 0f; }
    }
    public sealed class ColorAdjustments : VolumeComponent
    {
        public FloatParameter postExposure = new FloatParameter(0f);
        public ClampedFloatParameter contrast = new ClampedFloatParameter(0f, -100f, 100f);
        public ColorParameter colorFilter = new ColorParameter(Color.white);
        public ClampedFloatParameter hueShift = new ClampedFloatParameter(0f, -180f, 180f);
        public ClampedFloatParameter saturation = new ClampedFloatParameter(0f, -100f, 100f);
        public override bool IsActive() { return active; }
    }
    public class TonemappingModeParameter : VolumeParameter<TonemappingMode>
    {
        public TonemappingModeParameter(TonemappingMode value) : base(value) { }
        public TonemappingModeParameter(TonemappingMode value, bool overrideState) : base(value, overrideState) { }
    }
    public sealed class Tonemapping : VolumeComponent
    {
        public TonemappingModeParameter mode = new TonemappingModeParameter(TonemappingMode.None);
        public override bool IsActive() { return active && mode.value != TonemappingMode.None; }
    }
    public sealed class ChromaticAberration : VolumeComponent
    {
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);
        public override bool IsActive() { return active && intensity.value > 0f; }
    }
    public sealed class FilmGrain : VolumeComponent
    {
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);
        public ClampedFloatParameter response = new ClampedFloatParameter(0.8f, 0f, 1f);
        public override bool IsActive() { return active && intensity.value > 0f; }
    }
    public sealed class MotionBlur : VolumeComponent
    {
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);
        public ClampedFloatParameter clamp = new ClampedFloatParameter(0.05f, 0f, 0.2f);
        public override bool IsActive() { return active && intensity.value > 0f; }
    }
    public sealed class DepthOfField : VolumeComponent
    {
        public MinFloatParameter focusDistance = new MinFloatParameter(10f, 0.1f);
        public MinFloatParameter aperture = new MinFloatParameter(5.6f, 0.05f);
        public MinFloatParameter focalLength = new MinFloatParameter(50f, 1f);
        public override bool IsActive() { return active; }
    }
    public sealed class WhiteBalance : VolumeComponent
    {
        public ClampedFloatParameter temperature = new ClampedFloatParameter(0f, -100f, 100f);
        public ClampedFloatParameter tint = new ClampedFloatParameter(0f, -100f, 100f);
        public override bool IsActive() { return active; }
    }
    public sealed class LiftGammaGain : VolumeComponent
    {
        public Vector4Parameter lift = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public Vector4Parameter gamma = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public Vector4Parameter gain = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public override bool IsActive() { return active; }
    }
    public sealed class LensDistortion : VolumeComponent
    {
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, -1f, 1f);
        public ClampedFloatParameter xMultiplier = new ClampedFloatParameter(1f, 0f, 1f);
        public ClampedFloatParameter yMultiplier = new ClampedFloatParameter(1f, 0f, 1f);
        public Vector2Parameter center = new Vector2Parameter(new Vector2(0.5f, 0.5f));
        public ClampedFloatParameter scale = new ClampedFloatParameter(1f, 0.01f, 5f);
        public override bool IsActive() { return active && intensity.value != 0f; }
    }
}

namespace UnityEngine.Serialization
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class FormerlySerializedAsAttribute : Attribute
    {
        public string oldName { get; private set; }
        public FormerlySerializedAsAttribute(string oldName) { this.oldName = oldName; }
    }
}

namespace UnityEngine.Audio
{
    public class AudioMixerGroup : Object
    {
        public AudioMixer audioMixer { get { return null; } }
    }
    public class AudioMixer : Object
    {
        public bool SetFloat(string name, float value) { return true; }
        public bool GetFloat(string name, out float value) { value = 0f; return true; }
        public bool ClearFloat(string name) { return true; }
        public AudioMixerGroup[] FindMatchingGroups(string subPath) { return new AudioMixerGroup[0]; }
    }
    public class AudioMixerSnapshot : Object
    {
        public void TransitionTo(float timeToReach) { }
    }
}

namespace UnityEngine
{
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public class Canvas : Behaviour
    {
        public RenderMode renderMode;
        public Camera worldCamera;
        public int sortingOrder;
        public int sortingLayerID;
        public string sortingLayerName;
        public float planeDistance;
        public float scaleFactor { get; set; }
        public float referencePixelsPerUnit;
        public bool pixelPerfect;
        public bool overrideSorting;
        public bool overridePixelPerfect;
        public int targetDisplay;
        public Rect pixelRect { get { return new Rect(0, 0, Screen.width, Screen.height); } }
        public bool isRootCanvas { get { return true; } }
        public Canvas rootCanvas { get { return this; } }
        public AdditionalCanvasShaderChannels additionalShaderChannels;
        public static void ForceUpdateCanvases() { }
    }
    [Flags] public enum AdditionalCanvasShaderChannels { None = 0, TexCoord1 = 1, TexCoord2 = 2, TexCoord3 = 4, Normal = 8, Tangent = 16 }
    public class CanvasGroup : Behaviour
    {
        public float alpha;
        public bool interactable;
        public bool blocksRaycasts;
        public bool ignoreParentGroups;
    }
    [Serializable]
    public class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { this.left = left; this.right = right; this.top = top; this.bottom = bottom; }
        public int horizontal { get { return left + right; } }
        public int vertical { get { return top + bottom; } }
    }
}
