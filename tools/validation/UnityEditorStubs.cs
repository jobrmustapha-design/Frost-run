// Stubs UnityEditor — VALIDATION UNIQUEMENT (hors Assets/, jamais importés par Unity).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public class GUIContent
    {
        public string text;
        public Texture image;
        public string tooltip;
        public GUIContent() { }
        public GUIContent(string text) { this.text = text; }
        public GUIContent(Texture image) { this.image = image; }
        public GUIContent(string text, string tooltip) { this.text = text; this.tooltip = tooltip; }
        public GUIContent(string text, Texture image) { this.text = text; this.image = image; }
        public GUIContent(string text, Texture image, string tooltip) { this.text = text; this.image = image; this.tooltip = tooltip; }
        public GUIContent(GUIContent src) { text = src.text; image = src.image; tooltip = src.tooltip; }
        public static GUIContent none { get { return new GUIContent(""); } }
    }
    public class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
        public string name;
        public Font font;
        public int fontSize;
        public FontStyle fontStyle;
        public TextAnchor alignment;
        public bool wordWrap;
        public TextClipping clipping;
        public RectOffset padding;
        public RectOffset margin;
        public RectOffset border;
        public RectOffset overflow;
        public float fixedWidth;
        public float fixedHeight;
        public bool stretchWidth;
        public bool stretchHeight;
        public GUIStyleState normal { get; set; }
        public GUIStyleState hover { get; set; }
        public GUIStyleState active { get; set; }
        public GUIStyleState focused { get; set; }
        public GUIStyleState onNormal { get; set; }
        public GUIStyleState onHover { get; set; }
        public GUIStyleState onActive { get; set; }
        public GUIStyleState onFocused { get; set; }
        public Vector2 CalcSize(GUIContent content) { return Vector2.zero; }
        public float CalcHeight(GUIContent content, float width) { return 16f; }
        public void Draw(Rect position, GUIContent content, int controlID) { }
        public void Draw(Rect position, GUIContent content, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) { }
    }
    public enum TextClipping { Overflow, Clip }
    public class GUIStyleState
    {
        public Color textColor;
        public Texture2D background;
        public Texture2D[] scaledBackgrounds;
    }
    public static class GUI
    {
        public static Color color { get; set; }
        public static Color backgroundColor { get; set; }
        public static Color contentColor { get; set; }
        public static bool enabled { get; set; }
        public static int depth { get; set; }
        public static GUISkin skin { get; set; }
        public static Matrix4x4 matrix { get; set; }
        public static void Label(Rect position, string text) { }
        public static void Label(Rect position, GUIContent content) { }
        public static void Label(Rect position, string text, GUIStyle style) { }
        public static void Label(Rect position, GUIContent content, GUIStyle style) { }
        public static bool Button(Rect position, string text) { return false; }
        public static bool Button(Rect position, GUIContent content) { return false; }
        public static bool Button(Rect position, string text, GUIStyle style) { return false; }
        public static void Box(Rect position, string text) { }
        public static void Box(Rect position, GUIContent content) { }
        public static void Box(Rect position, string text, GUIStyle style) { }
        public static string TextField(Rect position, string text) { return text; }
        public static string TextField(Rect position, string text, GUIStyle style) { return text; }
        public static string TextArea(Rect position, string text) { return text; }
        public static bool Toggle(Rect position, bool value, string text) { return value; }
        public static bool Toggle(Rect position, bool value, GUIContent content) { return value; }
        public static float HorizontalSlider(Rect position, float value, float leftValue, float rightValue) { return value; }
        public static float VerticalSlider(Rect position, float value, float topValue, float bottomValue) { return value; }
        public static void DrawTexture(Rect position, Texture image) { }
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode) { }
        public static void BeginGroup(Rect position) { }
        public static void EndGroup() { }
        public static void BringWindowToFront(int windowID) { }
        public static void FocusWindow(int windowID) { }
        public static void SetNextControlName(string name) { }
        public static string GetNameOfFocusedControl() { return ""; }
        public static void FocusControl(string name) { }
    }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public class GUISkin : ScriptableObject
    {
        public GUIStyle label { get { return new GUIStyle(); } }
        public GUIStyle button { get { return new GUIStyle(); } }
        public GUIStyle box { get { return new GUIStyle(); } }
        public GUIStyle textField { get { return new GUIStyle(); } }
        public GUIStyle textArea { get { return new GUIStyle(); } }
        public GUIStyle toggle { get { return new GUIStyle(); } }
        public GUIStyle window { get { return new GUIStyle(); } }
        public GUIStyle horizontalSlider { get { return new GUIStyle(); } }
        public GUIStyle verticalSlider { get { return new GUIStyle(); } }
        public GUIStyle horizontalScrollbar { get { return new GUIStyle(); } }
        public GUIStyle verticalScrollbar { get { return new GUIStyle(); } }
        public GUIStyle scrollView { get { return new GUIStyle(); } }
        public Font font;
        public GUIStyle GetStyle(string styleName) { return new GUIStyle(); }
        public GUIStyle FindStyle(string styleName) { return new GUIStyle(); }
    }
    public static class GUILayout
    {
        public static void Label(string text) { }
        public static void Label(GUIContent content) { }
        public static void Label(string text, GUIStyle style) { }
        public static void Label(string text, params GUILayoutOption[] options) { }
        public static bool Button(string text) { return false; }
        public static bool Button(GUIContent content) { return false; }
        public static bool Button(string text, GUIStyle style) { return false; }
        public static bool Button(string text, params GUILayoutOption[] options) { return false; }
        public static void Box(string text) { }
        public static void Box(GUIContent content) { }
        public static void Box(string text, params GUILayoutOption[] options) { }
        public static string TextField(string text) { return text; }
        public static string TextField(string text, params GUILayoutOption[] options) { return text; }
        public static string TextArea(string text) { return text; }
        public static bool Toggle(bool value, string text) { return value; }
        public static bool Toggle(bool value, GUIContent content) { return value; }
        public static float HorizontalSlider(float value, float leftValue, float rightValue) { return value; }
        public static float HorizontalSlider(float value, float leftValue, float rightValue, params GUILayoutOption[] options) { return value; }
        public static void Space(float pixels) { }
        public static void FlexibleSpace() { }
        public static void BeginHorizontal() { }
        public static void BeginHorizontal(GUIStyle style) { }
        public static void BeginHorizontal(params GUILayoutOption[] options) { }
        public static void EndHorizontal() { }
        public static void BeginVertical() { }
        public static void BeginVertical(GUIStyle style) { }
        public static void BeginVertical(params GUILayoutOption[] options) { }
        public static void EndVertical() { }
        public static Vector2 BeginScrollView(Vector2 scrollPosition) { return scrollPosition; }
        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options) { return scrollPosition; }
        public static void EndScrollView() { }
        public static void BeginArea(Rect screenRect) { }
        public static void EndArea() { }
        public static GUILayoutOption Width(float width) { return new GUILayoutOption(); }
        public static GUILayoutOption Height(float height) { return new GUILayoutOption(); }
        public static GUILayoutOption MinWidth(float minWidth) { return new GUILayoutOption(); }
        public static GUILayoutOption MaxWidth(float maxWidth) { return new GUILayoutOption(); }
        public static GUILayoutOption MinHeight(float minHeight) { return new GUILayoutOption(); }
        public static GUILayoutOption MaxHeight(float maxHeight) { return new GUILayoutOption(); }
        public static GUILayoutOption ExpandWidth(bool expand) { return new GUILayoutOption(); }
        public static GUILayoutOption ExpandHeight(bool expand) { return new GUILayoutOption(); }
    }
    public class GUILayoutOption { }
}

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItem : Attribute
    {
        public MenuItem(string itemName) { }
        public MenuItem(string itemName, bool isValidateFunction) { }
        public MenuItem(string itemName, bool isValidateFunction, int priority) { }
    }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CustomEditor : Attribute
    {
        public CustomEditor(Type inspectedType) { }
        public CustomEditor(Type inspectedType, bool editorForChildClasses) { }
    }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class InitializeOnLoadAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class InitializeOnLoadMethodAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CanEditMultipleObjects : Attribute { }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CustomPropertyDrawer : Attribute
    {
        public CustomPropertyDrawer(Type type) { }
        public CustomPropertyDrawer(Type type, bool useForChildren) { }
    }

    public enum BuildTargetGroup { Unknown, Standalone, iOS, Android, WebGL, PS4, XboxOne, tvOS, Switch, PS5 }
    public enum BuildTarget { StandaloneOSX, StandaloneWindows, iOS, Android, StandaloneWindows64, WebGL, StandaloneLinux64, PS4, XboxOne, tvOS, Switch, PS5 }
    [Flags]
    public enum BuildOptions
    {
        None = 0, Development = 1, AutoRunPlayer = 2, ShowBuiltPlayer = 4, BuildAdditionalStreamedScenes = 8,
        AcceptExternalModificationsToPlayer = 16, InstallInBuildFolder = 32, CleanBuildCache = 64,
        ConnectWithProfiler = 128, AllowDebugging = 256, SymlinkSources = 512, UncompressedAssetBundle = 1024,
        ConnectToHost = 2048, CustomConnectionID = 4096, BuildScriptsOnly = 8192, CompressWithLz4 = 16384,
        CompressWithLz4HC = 32768, StrictMode = 65536, IncludeTestAssemblies = 131072, NoUniqueIdentifier = 262144,
        WaitForPlayerConnection = 524288, EnableCodeCoverage = 1048576, EnableDeepProfilingSupport = 2097152,
        DetailedBuildReport = 4194304
    }
    public struct BuildPlayerOptions
    {
        public string[] scenes;
        public string locationPathName;
        public string assetBundleManifestPath;
        public BuildTargetGroup targetGroup;
        public BuildTarget target;
        public int subtarget;
        public BuildOptions options;
        public string[] extraScriptingDefines;
    }
    public enum ScriptingImplementation { Mono2x, IL2CPP, WinRTDotNET }
    public enum ApiCompatibilityLevel { NET_2_0, NET_2_0_Subset, NET_4_6, NET_Web, NET_Micro, NET_Standard_2_0, NET_Standard_2_1, NET_Standard, NET }
    public enum UIOrientation { Portrait, PortraitUpsideDown, LandscapeRight, LandscapeLeft, AutoRotation }
    public enum IconKind { Application, Settings, Notification, Spotlight, Store, Any }
    public enum AndroidSdkVersions
    {
        AndroidApiLevelAuto = 0, AndroidApiLevel16 = 16, AndroidApiLevel19 = 19, AndroidApiLevel21 = 21,
        AndroidApiLevel22 = 22, AndroidApiLevel23 = 23, AndroidApiLevel24 = 24, AndroidApiLevel25 = 25,
        AndroidApiLevel26 = 26, AndroidApiLevel27 = 27, AndroidApiLevel28 = 28, AndroidApiLevel29 = 29,
        AndroidApiLevel30 = 30, AndroidApiLevel31 = 31, AndroidApiLevel32 = 32, AndroidApiLevel33 = 33,
        AndroidApiLevel34 = 34, AndroidApiLevel35 = 35, AndroidApiLevel36 = 36
    }
    [Flags] public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2, X86 = 4, X86_64 = 8, All = 15 }
    public enum AndroidPreferredInstallLocation { Auto, PreferExternal, ForceInternal }
    public enum AndroidShowActivityIndicatorOnLoading { DontShow, Large, InversedLarge, Small, InversedSmall }
    public enum iOSSdkVersion { DeviceSDK, SimulatorSDK }
    public enum iOSTargetDevice { iPhoneOnly, iPadOnly, iPhoneAndiPad }
    public enum iOSShowActivityIndicatorOnLoading { DontShow, WhiteLarge, White, Gray }
    public enum ColorSpace2 { }
    public enum SplashScreenLogoStyle { LightOnDark, DarkOnLight }

    public static class PlayerSettings
    {
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static string bundleVersion { get; set; }
        public static UIOrientation defaultInterfaceOrientation { get; set; }
        public static bool allowedAutorotateToPortrait { get; set; }
        public static bool allowedAutorotateToPortraitUpsideDown { get; set; }
        public static bool allowedAutorotateToLandscapeLeft { get; set; }
        public static bool allowedAutorotateToLandscapeRight { get; set; }
        public static bool useOSAutorotation { get; set; }
        public static UnityEngine.Rendering.ColorSpace colorSpace { get; set; }
        public static bool runInBackground { get; set; }
        public static bool submitAnalytics { get; set; }
        public static bool muteOtherAudioSources { get; set; }
        public static Texture2D defaultCursor { get; set; }
        public static Vector2 cursorHotspot { get; set; }
        public static bool gpuSkinning { get; set; }
        public static bool graphicsJobs { get; set; }
        public static bool stripEngineCode { get; set; }
        public static int activeInputHandler { get; set; }
        public static string GetApplicationIdentifier(BuildTargetGroup targetGroup) { return ""; }
        public static void SetApplicationIdentifier(BuildTargetGroup targetGroup, string identifier) { }
        public static ScriptingImplementation GetScriptingBackend(BuildTargetGroup targetGroup) { return ScriptingImplementation.IL2CPP; }
        public static void SetScriptingBackend(BuildTargetGroup targetGroup, ScriptingImplementation backend) { }
        public static ApiCompatibilityLevel GetApiCompatibilityLevel(BuildTargetGroup targetGroup) { return ApiCompatibilityLevel.NET_Standard_2_1; }
        public static void SetApiCompatibilityLevel(BuildTargetGroup targetGroup, ApiCompatibilityLevel level) { }
        public static string GetScriptingDefineSymbolsForGroup(BuildTargetGroup targetGroup) { return ""; }
        public static void SetScriptingDefineSymbolsForGroup(BuildTargetGroup targetGroup, string defines) { }
        public static Texture2D[] GetIconsForTargetGroup(BuildTargetGroup platform) { return new Texture2D[0]; }
        public static Texture2D[] GetIconsForTargetGroup(BuildTargetGroup platform, IconKind kind) { return new Texture2D[0]; }
        public static void SetIconsForTargetGroup(BuildTargetGroup platform, Texture2D[] icons) { }
        public static void SetIconsForTargetGroup(BuildTargetGroup platform, Texture2D[] icons, IconKind kind) { }
        public static PlatformIcon[] GetPlatformIcons(Build.NamedBuildTarget platform, global::UnityEditor.Android.AndroidPlatformIconKind kind) { return new PlatformIcon[0]; }
        public static void SetPlatformIcons(Build.NamedBuildTarget platform, global::UnityEditor.Android.AndroidPlatformIconKind kind, PlatformIcon[] icons) { }
        public static int[] GetIconSizesForTargetGroup(BuildTargetGroup platform) { return new int[0]; }
        public static int[] GetIconSizesForTargetGroup(BuildTargetGroup platform, IconKind kind) { return new int[0]; }
        public static UnityEngine.Rendering.GraphicsDeviceType[] GetGraphicsAPIs(BuildTarget platform) { return new UnityEngine.Rendering.GraphicsDeviceType[0]; }
        public static void SetGraphicsAPIs(BuildTarget platform, UnityEngine.Rendering.GraphicsDeviceType[] apis) { }
        public static bool GetUseDefaultGraphicsAPIs(BuildTarget platform) { return true; }
        public static void SetUseDefaultGraphicsAPIs(BuildTarget platform, bool automatic) { }
        public static bool GetMobileMTRendering(BuildTargetGroup targetGroup) { return true; }
        public static void SetMobileMTRendering(BuildTargetGroup targetGroup, bool enable) { }

        public static class Android
        {
            public static int bundleVersionCode { get; set; }
            public static AndroidSdkVersions minSdkVersion { get; set; }
            public static AndroidSdkVersions targetSdkVersion { get; set; }
            public static AndroidPreferredInstallLocation preferredInstallLocation { get; set; }
            public static AndroidArchitecture targetArchitectures { get; set; }
            public static bool useCustomKeystore { get; set; }
            public static string keystoreName { get; set; }
            public static string keystorePass { get; set; }
            public static string keyaliasName { get; set; }
            public static string keyaliasPass { get; set; }
            public static bool buildApkPerCpuArchitecture { get; set; }
            public static bool androidTVCompatibility { get; set; }
            public static bool isGame { get; set; }
            public static AndroidShowActivityIndicatorOnLoading showActivityIndicatorOnLoading { get; set; }
            public static bool startInFullscreen { get; set; }
            public static bool renderOutsideSafeArea { get; set; }
            public static bool resizeableActivity { get; set; }
            public static float maxAspectRatio { get; set; }
            public static bool useSwappy { get; set; }
            public static bool forceInternetPermission { get; set; }
            public static bool forceSDCardPermission { get; set; }
            public static bool APKExpansionFiles { get; set; }
            public static bool disableDepthAndStencilBuffers { get; set; }
            public static Texture2D splashScreen { get; set; }
        }
        public static class iOS
        {
            public static string buildNumber { get; set; }
            public static string targetOSVersionString { get; set; }
            public static iOSSdkVersion sdkVersion { get; set; }
            public static iOSTargetDevice targetDevice { get; set; }
            public static bool requiresFullScreen { get; set; }
            public static bool requiresPersistentWiFi { get; set; }
            public static string cameraUsageDescription { get; set; }
            public static string locationUsageDescription { get; set; }
            public static string microphoneUsageDescription { get; set; }
            public static string appleDeveloperTeamID { get; set; }
            public static bool appleEnableAutomaticSigning { get; set; }
            public static string iOSManualSigningProvisioningProfileID { get; set; }
            public static iOSShowActivityIndicatorOnLoading showActivityIndicatorOnLoading { get; set; }
            public static bool hideHomeButton { get; set; }
            public static bool deferSystemGesturesMode { get; set; }
            public static bool forceHardShadows { get; set; }
            public static bool requireARKit { get; set; }
            public static bool allowHTTPDownload { get; set; }
        }
        public static class SplashScreen
        {
            public static bool show { get; set; }
            public static bool showUnityLogo { get; set; }
            public static SplashScreenLogoStyle unityLogoStyle { get; set; }
            public static float overlayOpacity { get; set; }
            public static Color backgroundColor { get; set; }
        }
    }

    [Serializable]
    public class EditorBuildSettingsScene
    {
        public string path;
        public bool enabled;
        public string guid { get { return ""; } }
        public EditorBuildSettingsScene() { }
        public EditorBuildSettingsScene(string path, bool enabled) { this.path = path; this.enabled = enabled; }
        public EditorBuildSettingsScene(GUID guid, bool enabled) { this.enabled = enabled; }
    }
    public struct GUID : IEquatable<GUID>
    {
        private string m_Value;
        public GUID(string hex) { m_Value = hex; }
        public bool Empty() { return string.IsNullOrEmpty(m_Value); }
        public override string ToString() { return m_Value ?? ""; }
        public bool Equals(GUID other) { return m_Value == other.m_Value; }
        public override bool Equals(object obj) { return obj is GUID && Equals((GUID)obj); }
        public override int GetHashCode() { return m_Value != null ? m_Value.GetHashCode() : 0; }
        public static bool operator ==(GUID a, GUID b) { return a.Equals(b); }
        public static bool operator !=(GUID a, GUID b) { return !a.Equals(b); }
    }
    public static class EditorBuildSettings
    {
        public static EditorBuildSettingsScene[] scenes { get; set; }
    }
    public enum AndroidBuildSystem { Internal, Gradle, VisualStudio }
    public enum AndroidBuildType { Debug, Release, Development }
    public enum iOSBuildType { Debug, Release }
    public static class EditorUserBuildSettings
    {
        public static BuildTarget activeBuildTarget { get { return BuildTarget.Android; } }
        public static BuildTargetGroup selectedBuildTargetGroup { get; set; }
        public static bool development { get; set; }
        public static bool connectProfiler { get; set; }
        public static bool allowDebugging { get; set; }
        public static bool buildScriptsOnly { get; set; }
        public static bool buildAppBundle { get; set; }
        public static bool exportAsGoogleAndroidProject { get; set; }
        public static AndroidBuildSystem androidBuildSystem { get; set; }
        public static AndroidBuildType androidBuildType { get; set; }
        public static bool androidCreateSymbols { get; set; }
        public static bool switchActiveBuildTarget(BuildTargetGroup targetGroup, BuildTarget target) { return true; }
        public static bool SwitchActiveBuildTarget(BuildTargetGroup targetGroup, BuildTarget target) { return true; }
        public static string GetBuildLocation(BuildTarget target) { return ""; }
        public static void SetBuildLocation(BuildTarget target, string location) { }
    }
    public static class BuildPipeline
    {
        public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions buildPlayerOptions) { return new Build.Reporting.BuildReport(); }
        public static Build.Reporting.BuildReport BuildPlayer(string[] levels, string locationPathName, BuildTarget target, BuildOptions options) { return new Build.Reporting.BuildReport(); }
        public static bool IsBuildTargetSupported(BuildTargetGroup buildTargetGroup, BuildTarget target) { return true; }
        public static string GetPlaybackEngineDirectory(BuildTarget target, BuildOptions options) { return ""; }
        public static string[] GetBootStrapExtraScenes(BuildTarget target) { return new string[0]; }
    }
    public static class AssetDatabase
    {
        public static void Refresh() { }
        public static void Refresh(ImportAssetOptions options) { }
        public static void SaveAssets() { }
        public static void CreateAsset(UnityEngine.Object asset, string path) { }
        public static string CreateFolder(string parentFolder, string newFolderName) { return ""; }
        public static bool IsValidFolder(string path) { return true; }
        public static bool DeleteAsset(string path) { return true; }
        public static bool MoveAsset(string oldPath, string newPath) { return true; }
        public static string RenameAsset(string pathName, string newName) { return ""; }
        public static bool CopyAsset(string path, string newPath) { return true; }
        public static void ImportAsset(string path) { }
        public static void ImportAsset(string path, ImportAssetOptions options) { }
        public static T LoadAssetAtPath<T>(string assetPath) where T : UnityEngine.Object { return null; }
        public static UnityEngine.Object LoadAssetAtPath(string assetPath, Type type) { return null; }
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string assetPath) { return new UnityEngine.Object[0]; }
        public static UnityEngine.Object LoadMainAssetAtPath(string assetPath) { return null; }
        public static string GetAssetPath(UnityEngine.Object assetObject) { return ""; }
        public static string GetAssetPath(int instanceID) { return ""; }
        public static string AssetPathToGUID(string path) { return ""; }
        public static string GUIDToAssetPath(string guid) { return ""; }
        public static string GUIDToAssetPath(GUID guid) { return ""; }
        public static string[] FindAssets(string filter) { return new string[0]; }
        public static string[] FindAssets(string filter, string[] searchInFolders) { return new string[0]; }
        public static string[] GetAllAssetPaths() { return new string[0]; }
        public static string[] GetDependencies(string pathName) { return new string[0]; }
        public static string[] GetDependencies(string pathName, bool recursive) { return new string[0]; }
        public static bool Contains(UnityEngine.Object obj) { return false; }
        public static bool IsMainAsset(UnityEngine.Object obj) { return false; }
        public static bool IsSubAsset(UnityEngine.Object obj) { return false; }
        public static void AddObjectToAsset(UnityEngine.Object objectToAdd, string path) { }
        public static void AddObjectToAsset(UnityEngine.Object objectToAdd, UnityEngine.Object assetObject) { }
        public static void RemoveObjectFromAsset(UnityEngine.Object objectToRemove) { }
        public static void StartAssetEditing() { }
        public static void StopAssetEditing() { }
        public static void ReleaseCachedFileHandles() { }
        public static bool OpenAsset(UnityEngine.Object target) { return true; }
        public static bool OpenAsset(int instanceID) { return true; }
        public static string GenerateUniqueAssetPath(string path) { return path; }
        public static bool ValidateMoveAsset(string oldPath, string newPath) { return true; }
        public static event Action<string[]> onImportPackageItemsCompleted { add { } remove { } }
    }
    [Flags] public enum ImportAssetOptions { Default = 0, ForceUpdate = 1, ForceSynchronousImport = 8, ImportRecursive = 256, DontDownloadFromCacheServer = 8192, ForceUncompressedImport = 16384 }
    public class AssetImporter : UnityEngine.Object
    {
        public string assetPath { get { return ""; } }
        public string userData { get; set; }
        public string assetBundleName { get; set; }
        public string assetBundleVariant { get; set; }
        public void SaveAndReimport() { }
        public static AssetImporter GetAtPath(string path) { return null; }
        public void SetAssetBundleNameAndVariant(string assetBundleName, string assetBundleVariant) { }
    }
    public enum TextureImporterType { Default, NormalMap, GUI, Sprite, Cursor, Cookie, Lightmap, SingleChannel, DirectionalLightmap, Shadowmask, Advanced }
    public enum TextureImporterShape { Texture2D, TextureCube, Texture2DArray, Texture3D }
    public enum TextureImporterCompression { Uncompressed, Compressed, CompressedHQ, CompressedLQ }
    public enum SpriteImportMode { None, Single, Multiple, Polygon }
    public class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType;
        public TextureImporterShape textureShape;
        public TextureImporterCompression textureCompression;
        public bool isReadable;
        public bool mipmapEnabled;
        public bool sRGBTexture;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public int anisoLevel;
        public int maxTextureSize;
        public SpriteImportMode spriteImportMode;
        public float spritePixelsPerUnit;
        public Vector2 spritePivot;
        public Vector4 spriteBorder;
        public bool alphaIsTransparency;
        public bool alphaTestReferenceValue;
        public TextureImporterPlatformSettings GetPlatformTextureSettings(string platform) { return new TextureImporterPlatformSettings(); }
        public void SetPlatformTextureSettings(TextureImporterPlatformSettings platformSettings) { }
        public void ClearPlatformTextureSettings(string platform) { }
    }
    [Serializable]
    public class TextureImporterPlatformSettings
    {
        public string name;
        public bool overridden;
        public int maxTextureSize;
        public TextureImporterFormat format;
        public TextureImporterCompression textureCompression;
        public int compressionQuality;
        public bool allowsAlphaSplitting;
        public AndroidETC2FallbackOverride androidETC2FallbackOverride;
    }
    public enum TextureImporterFormat { Automatic, RGB24, RGBA32, ASTC_4x4, ASTC_6x6, ASTC_8x8, ETC2_RGB, ETC2_RGBA8, PVRTC_RGB4, PVRTC_RGBA4 }
    public enum AndroidETC2FallbackOverride { UseBuildSettings, Quality32Bit, Quality16Bit, Quality32BitDownscaled }
    public class ModelImporter : AssetImporter
    {
        public bool importBlendShapes;
        public bool importVisibility;
        public bool importCameras;
        public bool importLights;
        public bool addCollider;
        public float globalScale;
    }
    public class AudioImporter : AssetImporter
    {
        public bool loadInBackground;
        public bool ambisonic;
        public AudioImporterSampleSettings defaultSampleSettings;
        public AudioImporterSampleSettings GetOverrideSampleSettings(string platform) { return new AudioImporterSampleSettings(); }
        public void SetOverrideSampleSettings(string platform, AudioImporterSampleSettings settings) { }
        public void ClearSampleSettingOverride(string platform) { }
        public bool ContainsSampleSettingsOverride(string platform) { return false; }
    }
    [Serializable]
    public struct AudioImporterSampleSettings
    {
        public AudioClipLoadType loadType;
        public AudioCompressionFormat compressionFormat;
        public float quality;
        public AudioSampleRateSetting sampleRateSetting;
        public uint sampleRateOverride;
        public bool preloadAudioData;
    }
    public enum AudioCompressionFormat { PCM, Vorbis, ADPCM, MP3, VAG, HEVAG, XMA, AAC, GCADPCM, ATRAC9 }
    public enum AudioSampleRateSetting { PreserveSampleRate, OptimizeSampleRate, OverrideSampleRate }
    public class AssetPostprocessor
    {
        public string assetPath { get; set; }
        public AssetImporter assetImporter { get { return null; } }
        public UnityEngine.Object context { get { return null; } }
        public virtual int GetPostprocessOrder() { return 0; }
        public virtual uint GetVersion() { return 1; }
        public void LogWarning(string warning) { }
        public void LogError(string warning) { }
    }
    public static class EditorUtility
    {
        public static bool DisplayDialog(string title, string message, string ok) { return true; }
        public static bool DisplayDialog(string title, string message, string ok, string cancel) { return true; }
        public static int DisplayDialogComplex(string title, string message, string ok, string cancel, string alt) { return 0; }
        public static void DisplayProgressBar(string title, string info, float progress) { }
        public static bool DisplayCancelableProgressBar(string title, string info, float progress) { return false; }
        public static void ClearProgressBar() { }
        public static void SetDirty(UnityEngine.Object target) { }
        public static bool IsDirty(int instanceID) { return false; }
        public static bool IsPersistent(UnityEngine.Object target) { return false; }
        public static string OpenFilePanel(string title, string directory, string extension) { return ""; }
        public static string OpenFolderPanel(string title, string folder, string defaultName) { return ""; }
        public static string SaveFilePanel(string title, string directory, string defaultName, string extension) { return ""; }
        public static string SaveFilePanelInProject(string title, string defaultName, string extension, string message) { return ""; }
        public static void RevealInFinder(string path) { }
        public static void FocusProjectWindow() { }
        public static void RequestScriptReload() { }
        public static bool CompileCSharp(string[] sources, string[] references, string[] defines, string outputFile) { return true; }
        public static void UnloadUnusedAssetsImmediate() { }
        public static UnityEngine.Object[] CollectDependencies(UnityEngine.Object[] roots) { return new UnityEngine.Object[0]; }
        public static void CopySerialized(UnityEngine.Object source, UnityEngine.Object dest) { }
        public static string GetObjectEnabled(UnityEngine.Object target) { return ""; }
    }
    public static class Selection
    {
        public static UnityEngine.Object activeObject { get; set; }
        public static GameObject activeGameObject { get; set; }
        public static Transform activeTransform { get { return null; } }
        public static UnityEngine.Object[] objects { get; set; }
        public static GameObject[] gameObjects { get { return new GameObject[0]; } }
        public static Transform[] transforms { get { return new Transform[0]; } }
        public static int count { get { return 0; } }
        public static event Action selectionChanged { add { } remove { } }
        public static bool Contains(int instanceID) { return false; }
        public static bool Contains(UnityEngine.Object obj) { return false; }
        public static T[] GetFiltered<T>(SelectionMode mode) where T : UnityEngine.Object { return new T[0]; }
    }
    [Flags] public enum SelectionMode { Unfiltered = 0, TopLevel = 1, Deep = 2, ExcludePrefab = 4, Editable = 8, Assets = 16, DeepAssets = 32 }
    public static class PrefabUtility
    {
        public static GameObject SaveAsPrefabAsset(GameObject instanceRoot, string assetPath) { return instanceRoot; }
        public static GameObject SaveAsPrefabAssetAndConnect(GameObject instanceRoot, string assetPath, InteractionMode action) { return instanceRoot; }
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object assetComponentOrGameObject) { return assetComponentOrGameObject; }
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object assetComponentOrGameObject, Transform parent) { return assetComponentOrGameObject; }
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object assetComponentOrGameObject, Scene destinationScene) { return assetComponentOrGameObject; }
        public static bool IsPartOfPrefabInstance(UnityEngine.Object componentOrGameObject) { return false; }
        public static bool IsPartOfPrefabAsset(UnityEngine.Object componentOrGameObject) { return false; }
        public static bool IsPartOfAnyPrefab(UnityEngine.Object componentOrGameObject) { return false; }
        public static GameObject GetCorrespondingObjectFromSource(GameObject source) { return source; }
        public static T GetCorrespondingObjectFromSource<T>(T source) where T : UnityEngine.Object { return source; }
        public static string GetPrefabAssetPathOfNearestInstanceRoot(UnityEngine.Object instanceComponentOrGameObject) { return ""; }
        public static void ApplyPrefabInstance(GameObject instanceRoot, InteractionMode action) { }
        public static void RevertPrefabInstance(GameObject instanceRoot, InteractionMode action) { }
        public static void UnpackPrefabInstance(GameObject instanceRoot, PrefabUnpackMode unpackMode, InteractionMode action) { }
        public static GameObject LoadPrefabContents(string assetPath) { return new GameObject(); }
        public static void UnloadPrefabContents(GameObject contentsRoot) { }
    }
    public enum InteractionMode { UserAction, AutomatedAction }
    public enum PrefabUnpackMode { OutermostRoot, Completely }
    public static class EditorApplication
    {
        public static bool isPlaying { get; set; }
        public static bool isPaused { get; set; }
        public static bool isCompiling { get { return false; } }
        public static bool isUpdating { get { return false; } }
        public static bool isPlayingOrWillChangePlaymode { get { return false; } }
        public static string applicationPath { get { return ""; } }
        public static string applicationContentsPath { get { return ""; } }
        public static double timeSinceStartup { get { return 0; } }
        public static event Action update { add { } remove { } }
        public static event Action delayCall { add { } remove { } }
        public static event Action<PlayModeStateChange> playModeStateChanged { add { } remove { } }
        public static event Action<PauseState> pauseStateChanged { add { } remove { } }
        public static event Action hierarchyChanged { add { } remove { } }
        public static event Action projectChanged { add { } remove { } }
        public static event Action quitting { add { } remove { } }
        public static bool ExecuteMenuItem(string menuItemPath) { return true; }
        public static void Exit(int returnValue) { }
        public static void ExitPlaymode() { }
        public static void EnterPlaymode() { }
        public static void Step() { }
        public static void OpenProject(string projectPath) { }
        public static void Beep() { }
    }
    public enum PlayModeStateChange { EnteredEditMode, ExitingEditMode, EnteredPlayMode, ExitingPlayMode }
    public enum PauseState { Paused, Unpaused }
    public static class EditorPrefs
    {
        public static bool GetBool(string key) { return false; }
        public static bool GetBool(string key, bool defaultValue) { return defaultValue; }
        public static void SetBool(string key, bool value) { }
        public static int GetInt(string key) { return 0; }
        public static int GetInt(string key, int defaultValue) { return defaultValue; }
        public static void SetInt(string key, int value) { }
        public static float GetFloat(string key) { return 0f; }
        public static float GetFloat(string key, float defaultValue) { return defaultValue; }
        public static void SetFloat(string key, float value) { }
        public static string GetString(string key) { return ""; }
        public static string GetString(string key, string defaultValue) { return defaultValue; }
        public static void SetString(string key, string value) { }
        public static bool HasKey(string key) { return false; }
        public static void DeleteKey(string key) { }
        public static void DeleteAll() { }
    }
    public static class SessionState
    {
        public static bool GetBool(string key, bool defaultValue) { return defaultValue; }
        public static void SetBool(string key, bool value) { }
        public static int GetInt(string key, int defaultValue) { return defaultValue; }
        public static void SetInt(string key, int value) { }
        public static float GetFloat(string key, float defaultValue) { return defaultValue; }
        public static void SetFloat(string key, float value) { }
        public static string GetString(string key, string defaultValue) { return defaultValue; }
        public static void SetString(string key, string value) { }
        public static void EraseBool(string key) { }
        public static void EraseInt(string key) { }
        public static void EraseFloat(string key) { }
        public static void EraseString(string key) { }
    }
    public static class Undo
    {
        public static void RecordObject(UnityEngine.Object objectToUndo, string name) { }
        public static void RecordObjects(UnityEngine.Object[] objectsToUndo, string name) { }
        public static void RegisterCreatedObjectUndo(UnityEngine.Object objectToUndo, string name) { }
        public static void DestroyObjectImmediate(UnityEngine.Object objectToUndo) { }
        public static Component AddComponent(GameObject gameObject, Type type) { return null; }
        public static T AddComponent<T>(GameObject gameObject) where T : Component { return null; }
        public static void SetTransformParent(Transform transform, Transform newParent, string name) { }
        public static void SetTransformParent(Transform transform, Transform newParent, bool worldPositionStays, string name) { }
        public static void PerformUndo() { }
        public static void PerformRedo() { }
        public static void ClearAll() { }
        public static void IncrementCurrentGroup() { }
        public static int GetCurrentGroup() { return 0; }
        public static void SetCurrentGroupName(string name) { }
    }
    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object obj) { }
        public SerializedObject(UnityEngine.Object[] objs) { }
        public UnityEngine.Object targetObject { get { return null; } }
        public UnityEngine.Object[] targetObjects { get { return new UnityEngine.Object[0]; } }
        public bool isEditingMultipleObjects { get { return false; } }
        public SerializedProperty FindProperty(string propertyPath) { return new SerializedProperty(); }
        public SerializedProperty GetIterator() { return new SerializedProperty(); }
        public void Update() { }
        public void UpdateIfRequiredOrScript() { }
        public bool ApplyModifiedProperties() { return true; }
        public bool ApplyModifiedPropertiesWithoutUndo() { return true; }
        public void SetIsDifferentCacheDirty() { }
        public void Dispose() { }
    }
    public class SerializedProperty
    {
        public string name { get { return ""; } }
        public string displayName { get { return ""; } }
        public string type { get { return ""; } }
        public SerializedPropertyType propertyType { get { return SerializedPropertyType.Generic; } }
        public string propertyPath { get { return ""; } }
        public bool isArray { get { return false; } }
        public int arraySize { get; set; }
        public bool isExpanded { get; set; }
        public bool hasChildren { get { return false; } }
        public bool hasVisibleChildren { get { return false; } }
        public int depth { get { return 0; } }
        public int intValue { get; set; }
        public long longValue { get; set; }
        public bool boolValue { get; set; }
        public float floatValue { get; set; }
        public double doubleValue { get; set; }
        public string stringValue { get; set; }
        public Color colorValue { get; set; }
        public AnimationCurve animationCurveValue { get; set; }
        public UnityEngine.Object objectReferenceValue { get; set; }
        public int enumValueIndex { get; set; }
        public string[] enumNames { get { return new string[0]; } }
        public string[] enumDisplayNames { get { return new string[0]; } }
        public Vector2 vector2Value { get; set; }
        public Vector3 vector3Value { get; set; }
        public Vector4 vector4Value { get; set; }
        public Vector2Int vector2IntValue { get; set; }
        public Rect rectValue { get; set; }
        public Bounds boundsValue { get; set; }
        public Quaternion quaternionValue { get; set; }
        public SerializedObject serializedObject { get { return null; } }
        public SerializedProperty Copy() { return new SerializedProperty(); }
        public SerializedProperty FindPropertyRelative(string relativePropertyPath) { return new SerializedProperty(); }
        public SerializedProperty GetArrayElementAtIndex(int index) { return new SerializedProperty(); }
        public void InsertArrayElementAtIndex(int index) { }
        public void DeleteArrayElementAtIndex(int index) { }
        public void ClearArray() { }
        public bool Next(bool enterChildren) { return false; }
        public bool NextVisible(bool enterChildren) { return false; }
        public void Reset() { }
    }
    public enum SerializedPropertyType { Generic, Integer, Boolean, Float, String, Color, ObjectReference, LayerMask, Enum, Vector2, Vector3, Vector4, Rect, ArraySize, Character, AnimationCurve, Bounds, Gradient, Quaternion, ExposedReference, FixedBufferSize, Vector2Int, Vector3Int, RectInt, BoundsInt, ManagedReference, Hash128, RenderingLayerMask }
    public class Editor : ScriptableObject
    {
        public UnityEngine.Object target { get { return null; } }
        public UnityEngine.Object[] targets { get { return new UnityEngine.Object[0]; } }
        public SerializedObject serializedObject { get { return null; } }
        public virtual void OnInspectorGUI() { DrawDefaultInspector(); }
        public virtual void OnSceneGUI() { }
        public bool DrawDefaultInspector() { return true; }
        public virtual bool HasPreviewGUI() { return false; }
        public virtual void OnPreviewGUI(Rect r, GUIStyle background) { }
        public virtual GUIContent GetPreviewTitle() { return new GUIContent(); }
        public virtual void ReloadPreviewInstances() { }
        public virtual bool UseDefaultMargins() { return true; }
        public virtual bool RequiresConstantRepaint() { return false; }
        public void Repaint() { }
        public static Editor CreateEditor(UnityEngine.Object targetObject) { return null; }
        public static Editor CreateEditor(UnityEngine.Object targetObject, Type editorType) { return null; }
    }
    public class PropertyDrawer
    {
        public SerializedProperty property { get { return null; } }
        public virtual void OnGUI(Rect position, SerializedProperty property, GUIContent label) { }
        public virtual float GetPropertyHeight(SerializedProperty property, GUIContent label) { return 16f; }
    }
    public class EditorWindow : ScriptableObject
    {
        public GUIContent titleContent;
        public Rect position { get; set; }
        public Vector2 minSize { get; set; }
        public Vector2 maxSize { get; set; }
        public bool wantsMouseMove;
        public bool wantsMouseEnterLeaveWindow;
        public bool autoRepaintOnSceneChange;
        public bool maximized { get; set; }
        public bool hasFocus { get { return false; } }
        public bool docked { get { return false; } }
        public static EditorWindow focusedWindow { get { return null; } }
        public static EditorWindow mouseOverWindow { get { return null; } }
        public void Show() { }
        public void Show(bool immediateDisplay) { }
        public void ShowUtility() { }
        public void ShowPopup() { }
        public void ShowModal() { }
        public void ShowModalUtility() { }
        public void ShowAsDropDown(Rect buttonRect, Vector2 windowSize) { }
        public void Close() { }
        public void Focus() { }
        public void Repaint() { }
        public void ShowNotification(GUIContent notification) { }
        public void ShowNotification(GUIContent notification, double fadeoutWait) { }
        public void RemoveNotification() { }
        public static T GetWindow<T>() where T : EditorWindow { return null; }
        public static T GetWindow<T>(string title) where T : EditorWindow { return null; }
        public static T GetWindow<T>(bool utility) where T : EditorWindow { return null; }
        public static T GetWindow<T>(bool utility, string title) where T : EditorWindow { return null; }
        public static T GetWindow<T>(bool utility, string title, bool focus) where T : EditorWindow { return null; }
        public static EditorWindow GetWindow(Type t) { return null; }
        public static EditorWindow GetWindowWithRect(Type t, Rect rect) { return null; }
        public static T GetWindowWithRect<T>(Rect rect) where T : EditorWindow { return null; }
        public static T CreateWindow<T>() where T : EditorWindow { return null; }
        public static T CreateWindow<T>(string title) where T : EditorWindow { return null; }
        public static bool HasOpenInstances<T>() where T : EditorWindow { return false; }
        public static void FocusWindowIfItsOpen<T>() where T : EditorWindow { }
    }
    public enum MessageType { None, Info, Warning, Error }
    public static class EditorGUI
    {
        public static bool BeginChangeCheck() { return false; }
        public static bool EndChangeCheck() { return false; }
        public static void BeginDisabledGroup(bool disabled) { }
        public static void EndDisabledGroup() { }
        public static bool disabled { get { return false; } }
        public static int indentLevel { get; set; }
        public static bool showMixedValue { get; set; }
        public static void LabelField(Rect position, string label) { }
        public static void LabelField(Rect position, GUIContent label) { }
        public static void LabelField(Rect position, string label, string label2) { }
        public static string TextField(Rect position, string label, string text) { return text; }
        public static string TextField(Rect position, GUIContent label, string text) { return text; }
        public static int IntField(Rect position, string label, int value) { return value; }
        public static float FloatField(Rect position, string label, float value) { return value; }
        public static bool Toggle(Rect position, string label, bool value) { return value; }
        public static bool Toggle(Rect position, GUIContent label, bool value) { return value; }
        public static float Slider(Rect position, string label, float value, float leftValue, float rightValue) { return value; }
        public static int IntSlider(Rect position, string label, int value, int leftValue, int rightValue) { return value; }
        public static Color ColorField(Rect position, string label, Color value) { return value; }
        public static Vector2 Vector2Field(Rect position, string label, Vector2 value) { return value; }
        public static Vector3 Vector3Field(Rect position, string label, Vector3 value) { return value; }
        public static Enum EnumPopup(Rect position, string label, Enum selected) { return selected; }
        public static UnityEngine.Object ObjectField(Rect position, string label, UnityEngine.Object obj, Type objType, bool allowSceneObjects) { return obj; }
        public static void PropertyField(Rect position, SerializedProperty property) { }
        public static bool PropertyField(Rect position, SerializedProperty property, GUIContent label) { return true; }
        public static bool PropertyField(Rect position, SerializedProperty property, GUIContent label, bool includeChildren) { return true; }
        public static void HelpBox(Rect position, string message, MessageType type) { }
        public static float GetPropertyHeight(SerializedProperty property) { return 16f; }
        public static float GetPropertyHeight(SerializedProperty property, GUIContent label) { return 16f; }
        public static Rect IndentedRect(Rect source) { return source; }
        public static Rect PrefixLabel(Rect totalPosition, GUIContent label) { return totalPosition; }
    }
    public static class EditorGUILayout
    {
        public static void LabelField(string label) { }
        public static void LabelField(GUIContent label) { }
        public static void LabelField(string label, string label2) { }
        public static void LabelField(string label, GUIStyle style) { }
        public static string TextField(string label, string text) { return text; }
        public static string TextField(GUIContent label, string text) { return text; }
        public static string TextField(string text) { return text; }
        public static string TextArea(string text) { return text; }
        public static int IntField(string label, int value) { return value; }
        public static int IntField(GUIContent label, int value) { return value; }
        public static float FloatField(string label, float value) { return value; }
        public static float FloatField(GUIContent label, float value) { return value; }
        public static bool Toggle(string label, bool value) { return value; }
        public static bool Toggle(GUIContent label, bool value) { return value; }
        public static bool Toggle(bool value) { return value; }
        public static bool ToggleLeft(string label, bool value) { return value; }
        public static float Slider(string label, float value, float leftValue, float rightValue) { return value; }
        public static float Slider(float value, float leftValue, float rightValue) { return value; }
        public static int IntSlider(string label, int value, int leftValue, int rightValue) { return value; }
        public static Color ColorField(string label, Color value) { return value; }
        public static Color ColorField(Color value) { return value; }
        public static Vector2 Vector2Field(string label, Vector2 value) { return value; }
        public static Vector3 Vector3Field(string label, Vector3 value) { return value; }
        public static Vector4 Vector4Field(string label, Vector4 value) { return value; }
        public static Enum EnumPopup(string label, Enum selected) { return selected; }
        public static Enum EnumPopup(Enum selected) { return selected; }
        public static UnityEngine.Object ObjectField(string label, UnityEngine.Object obj, Type objType, bool allowSceneObjects) { return obj; }
        public static UnityEngine.Object ObjectField(UnityEngine.Object obj, Type objType, bool allowSceneObjects) { return obj; }
        public static bool PropertyField(SerializedProperty property) { return true; }
        public static bool PropertyField(SerializedProperty property, GUIContent label) { return true; }
        public static bool PropertyField(SerializedProperty property, GUIContent label, bool includeChildren) { return true; }
        public static void HelpBox(string message, MessageType type) { }
        public static void Space() { }
        public static void Space(float width) { }
        public static void Separator() { }
        public static bool Foldout(bool foldout, string content) { return foldout; }
        public static bool Foldout(bool foldout, GUIContent content) { return foldout; }
        public static bool BeginFoldoutHeaderGroup(bool foldout, string content) { return foldout; }
        public static void EndFoldoutHeaderGroup() { }
        public static void BeginHorizontal() { }
        public static void BeginHorizontal(GUIStyle style) { }
        public static void EndHorizontal() { }
        public static void BeginVertical() { }
        public static void BeginVertical(GUIStyle style) { }
        public static void EndVertical() { }
        public static Vector2 BeginScrollView(Vector2 scrollPosition) { return scrollPosition; }
        public static void EndScrollView() { }
        public static int Popup(string label, int selectedIndex, string[] displayedOptions) { return selectedIndex; }
        public static int Popup(int selectedIndex, string[] displayedOptions) { return selectedIndex; }
        public static AnimationCurve CurveField(string label, AnimationCurve value) { return value; }
        public static Bounds BoundsField(string label, Bounds value) { return value; }
        public static Rect RectField(string label, Rect value) { return value; }
    }
    public static class EditorGUIUtility
    {
        public static float singleLineHeight { get { return 18f; } }
        public static float standardVerticalSpacing { get { return 2f; } }
        public static float labelWidth { get; set; }
        public static float fieldWidth { get; set; }
        public static bool isProSkin { get { return true; } }
        public static GUIContent ObjectContent(UnityEngine.Object obj, Type type) { return new GUIContent(); }
        public static Texture2D FindTexture(string name) { return null; }
        public static UnityEngine.Object Load(string path) { return null; }
        public static void PingObject(UnityEngine.Object obj) { }
        public static void PingObject(int targetInstanceID) { }
        public static Color HexToRGB(string hex) { return Color.white; }
        public static string ToHtmlStringRGB(Color color) { return "FFFFFF"; }
    }
    public static class EditorStyles
    {
        public static GUIStyle label { get { return new GUIStyle(); } }
        public static GUIStyle boldLabel { get { return new GUIStyle(); } }
        public static GUIStyle miniLabel { get { return new GUIStyle(); } }
        public static GUIStyle miniBoldLabel { get { return new GUIStyle(); } }
        public static GUIStyle largeLabel { get { return new GUIStyle(); } }
        public static GUIStyle textField { get { return new GUIStyle(); } }
        public static GUIStyle textArea { get { return new GUIStyle(); } }
        public static GUIStyle numberField { get { return new GUIStyle(); } }
        public static GUIStyle popup { get { return new GUIStyle(); } }
        public static GUIStyle foldout { get { return new GUIStyle(); } }
        public static GUIStyle toggle { get { return new GUIStyle(); } }
        public static GUIStyle toolbar { get { return new GUIStyle(); } }
        public static GUIStyle toolbarButton { get { return new GUIStyle(); } }
        public static GUIStyle helpBox { get { return new GUIStyle(); } }
        public static GUIStyle centeredGreyMiniLabel { get { return new GUIStyle(); } }
        public static GUIStyle wordWrappedLabel { get { return new GUIStyle(); } }
        public static GUIStyle wordWrappedMiniLabel { get { return new GUIStyle(); } }
    }
    public static class Handles
    {
        public static Color color { get; set; }
        public static Matrix4x4 matrix { get; set; }
        public static void DrawLine(Vector3 p1, Vector3 p2) { }
        public static void DrawLine(Vector3 p1, Vector3 p2, float thickness) { }
        public static void DrawWireCube(Vector3 center, Vector3 size) { }
        public static void DrawWireDisc(Vector3 center, Vector3 normal, float radius) { }
        public static void DrawSolidDisc(Vector3 center, Vector3 normal, float radius) { }
        public static void DrawAAPolyLine(params Vector3[] points) { }
        public static void Label(Vector3 position, string text) { }
        public static void Label(Vector3 position, GUIContent content) { }
        public static Vector3 PositionHandle(Vector3 position, Quaternion rotation) { return position; }
        public static Quaternion RotationHandle(Quaternion rotation, Vector3 position) { return rotation; }
        public static float ScaleValueHandle(float value, Vector3 position, Quaternion rotation, float size, System.Action capFunction, float snap) { return value; }
        public static void BeginGUI() { }
        public static void EndGUI() { }
        public static bool Button(Vector3 position, Quaternion direction, float size, float pickSize, System.Action capFunction) { return false; }
    }
    public class SceneView : EditorWindow
    {
        public static SceneView lastActiveSceneView { get { return null; } }
        public static List<SceneView> sceneViews { get { return new List<SceneView>(); } }
        public Camera camera { get { return null; } }
        public Vector3 pivot { get; set; }
        public Quaternion rotation { get; set; }
        public float size { get; set; }
        public bool orthographic { get; set; }
        public bool in2DMode { get; set; }
        public void FrameSelected() { }
        public void FrameSelected(bool lockView) { }
        public void LookAt(Vector3 point) { }
        public void LookAt(Vector3 point, Quaternion direction) { }
        public void LookAt(Vector3 point, Quaternion direction, float newSize) { }
        public void AlignViewToObject(Transform t) { }
        public void MoveToView(Transform target) { }
        public void RepaintAll() { }
        public static void RepaintAllViews() { }
    }
    public enum Tool { View, Move, Rotate, Scale, Rect, Transform, Custom }
    public static class Tools
    {
        public static Tool current { get; set; }
        public static bool hidden { get; set; }
    }
}

namespace UnityEditor.Build
{
    public class NamedBuildTarget
    {
        public static readonly NamedBuildTarget Android = new NamedBuildTarget();
        public static readonly NamedBuildTarget iOS = new NamedBuildTarget();
    }
}

namespace UnityEditor.Android
{
    public enum AndroidPlatformIconKind { Legacy, Round, Adaptive }
}

namespace UnityEditor
{
    public class PlatformIcon
    {
        public Android.AndroidPlatformIconKind kind { get; set; }
        public void SetTextures(params Texture2D[] textures) { }
    }
}

namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public enum OpenSceneMode { Single, Additive, AdditiveWithoutLoading }
    public static class EditorSceneManager
    {
        public static Scene NewScene(NewSceneSetup setup) { return new Scene(); }
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) { return new Scene(); }
        public static Scene OpenScene(string scenePath) { return new Scene(); }
        public static Scene OpenScene(string scenePath, OpenSceneMode mode) { return new Scene(); }
        public static bool SaveScene(Scene scene) { return true; }
        public static bool SaveScene(Scene scene, string dstScenePath) { return true; }
        public static bool SaveScene(Scene scene, string dstScenePath, bool saveAsCopy) { return true; }
        public static bool SaveOpenScenes() { return true; }
        public static bool SaveModifiedScenesIfUserWantsTo(Scene[] scenes) { return true; }
        public static Scene GetActiveScene() { return new Scene(); }
        public static bool SetActiveScene(Scene scene) { return true; }
        public static Scene GetSceneAt(int index) { return new Scene(); }
        public static Scene GetSceneByPath(string scenePath) { return new Scene(); }
        public static Scene GetSceneByName(string name) { return new Scene(); }
        public static int sceneCount { get { return 1; } }
        public static int loadedSceneCount { get { return 1; } }
        public static bool MarkSceneDirty(Scene scene) { return true; }
        public static void MarkAllScenesDirty() { }
        public static bool CloseScene(Scene scene, bool removeScene) { return true; }
        public static AsyncOperation LoadSceneAsyncInPlayMode(string path, LoadSceneParameters parameters) { return new AsyncOperation(); }
        public static Scene LoadSceneInPlayMode(string path, LoadSceneParameters parameters) { return new Scene(); }
        public static event Action<Scene, NewSceneSetup, NewSceneMode> newSceneCreated { add { } remove { } }
        public static event Action<Scene, OpenSceneMode> sceneOpened { add { } remove { } }
        public static event Action<Scene> sceneClosing { add { } remove { } }
        public static event Action<Scene> sceneClosed { add { } remove { } }
        public static event Action<Scene> sceneSaving { add { } remove { } }
        public static event Action<Scene, string> sceneSaved { add { } remove { } }
    }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown, Succeeded, Failed, Cancelled }
    public struct BuildSummary
    {
        public BuildResult result;
        public BuildTarget platform;
        public BuildTargetGroup platformGroup;
        public BuildOptions options;
        public string outputPath;
        public ulong totalSize;
        public TimeSpan totalTime;
        public DateTime buildStartedAt;
        public DateTime buildEndedAt;
        public int totalErrors;
        public int totalWarnings;
    }
    public class BuildReport : UnityEngine.Object
    {
        public BuildSummary summary { get { return new BuildSummary { result = BuildResult.Succeeded }; } }
        public BuildStep[] steps { get { return new BuildStep[0]; } }
        public BuildFile[] files { get { return new BuildFile[0]; } }
        public StrippingInfo strippingInfo { get { return null; } }
    }
    public class BuildStep
    {
        public string name;
        public int depth;
        public BuildStepMessage[] messages { get { return new BuildStepMessage[0]; } }
        public TimeSpan duration;
    }
    public struct BuildStepMessage
    {
        public LogType type;
        public string content;
    }
    public struct BuildFile
    {
        public uint id;
        public string path;
        public string role;
        public ulong size;
    }
    public class StrippingInfo : UnityEngine.Object { }
}
