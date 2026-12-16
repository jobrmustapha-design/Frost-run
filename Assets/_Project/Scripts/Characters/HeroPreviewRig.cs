using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Aperçu 3D rotatif du vestiaire/sélection (V4) : le VRAI modèle
    /// HeroFactory (tenue + accessoires explicites, aucun achat ni
    /// sauvegarde touchés) sur un piédestal, héros ENTIÈREMENT visible
    /// (cadrage calculé sur les bounds réels des renderers, marge 18 %,
    /// recalculé à chaque changement de tenue/accessoire).
    ///
    /// Usage UI :
    ///   var rig = HeroPreviewRig.Create(previewCamera);
    ///   rig.Show(CharacterId.Zia, skin, "outfit:zia:futuristic", accIds);
    ///   rig.Drag(deltaPixels);      // depuis l'EventSystem UI
    ///   rig.ZoomBy(pinchFactor);    // pincement / molette
    ///   rig.Dispose();              // ou Destroy(rig.gameObject)
    /// Rotation automatique lente, suspendue 2,5 s après un drag.
    /// Scène isolée : layer 30 + stage à y=-300, trio de lumières dédié
    /// (clé chaude avec ombres douces sur le piédestal, fill froid, rim
    /// cyan) masqué du reste du jeu — GameBootstrap exclut ce layer de
    /// ses lumières de scène, comme le layer portrait 31.
    /// </summary>
    public class HeroPreviewRig : MonoBehaviour
    {
        public const int PreviewLayer = 30;
        private static readonly Vector3 StageOrigin = new Vector3(0f, -300f, 0f);

        private Camera _camera;
        private Transform _turntable;
        private GameObject _hero;
        private MeshRenderer _pedestalRing;
        private float _yaw = 180f;      // face caméra (héros regarde +Z)
        private float _pitch = 8f;
        private float _distance = 4.2f;
        private float _fitDistance = 4.2f;
        private float _zoom = 1f;       // 0,62 (près) .. 1,35 (loin)
        private Vector3 _center = new Vector3(0f, 0.95f, 0f);
        private float _resumeAutoAt;
        private bool _builtInInput;

        public bool AutoRotate = true;
        public CharacterId ShownCharacter { get; private set; }
        public string ShownOutfitId { get; private set; }

        public static HeroPreviewRig Create(Camera camera, bool builtInInput = false)
        {
            GameObject go = new GameObject("HeroPreviewRig");
            go.transform.position = StageOrigin;
            HeroPreviewRig rig = go.AddComponent<HeroPreviewRig>();
            rig._camera = camera;
            rig._builtInInput = builtInInput;
            rig.BuildStage();
            return rig;
        }

        private void BuildStage()
        {
            _turntable = PrimitiveBuilder.Group(transform, "Turntable", Vector3.zero);

            // Piédestal premium : socle sombre + anneau accent du héros.
            GameObject pedestal = PrimitiveBuilder.Cylinder(_turntable, "Pedestal",
                new Vector3(0f, -0.07f, 0f), 0.78f, 0.14f,
                MaterialLibrary.GetStone(DesignSystem.Hex(0x1B2340), 0f, 0.6f),
                Vector3.zero, false);
            SetLayerRecursive(pedestal.transform, PreviewLayer);
            GameObject ring = PrimitiveBuilder.Torus(_turntable, "PedestalRing",
                new Vector3(0f, 0.005f, 0f), 0.70f, 0.022f,
                MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.1f),
                new Vector3(90f, 0f, 0f), false);
            _pedestalRing = ring.GetComponent<MeshRenderer>();
            SetLayerRecursive(ring.transform, PreviewLayer);

            // Trio de lumières dédié (budget URP : 1 principale + 2 add.).
            AddLight(new Vector3(2.4f, 3.4f, -3.2f), new Color(1f, 0.94f, 0.86f),
                2.4f, true);
            AddLight(new Vector3(-3.2f, 1.4f, -2.0f), new Color(0.65f, 0.8f, 1f),
                0.9f, false);
            AddLight(new Vector3(0f, 2.6f, 3.4f), new Color(0.4f, 0.9f, 1f),
                1.5f, false);

            if (_camera != null)
            {
                _camera.cullingMask = 1 << PreviewLayer;
                _camera.nearClipPlane = 0.1f;
                _camera.farClipPlane = 30f;
            }
        }

        private void AddLight(Vector3 localPos, Color color, float intensity,
            bool shadows)
        {
            GameObject go = new GameObject("PreviewLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << PreviewLayer;
            if (shadows)
            {
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.55f;
                light.shadowBias = 0.02f;
                light.shadowNormalBias = 0.3f;
            }
            go.transform.LookAt(StageOrigin + new Vector3(0f, 0.9f, 0f));
        }

        /// <summary>Affiche un héros avec tenue/accessoires explicites
        /// (essayage visuel : aucune possession requise, rien n'est
        /// sauvegardé). Recadre le corps entier sur les bounds réels.</summary>
        public void Show(CharacterId character, int skinIndex, string outfitId,
            IEnumerable<string> accessoryIds = null)
        {
            // Nouveau héros = repartir de face ; même héros (essayage
            // tenue/accessoire) = garder l'angle d'inspection courant.
            bool newCharacter = _hero == null || ShownCharacter != character;
            ShownCharacter = character;
            ShownOutfitId = outfitId;
            if (newCharacter) { _yaw = 180f; _pitch = 8f; }
            if (_hero != null) Destroy(_hero);
            _hero = HeroFactory.Create(character, skinIndex, outfitId, accessoryIds);
            _hero.transform.SetParent(_turntable, false);
            _hero.transform.localPosition = Vector3.zero;
            _hero.transform.localRotation = Quaternion.identity;
            SetLayerRecursive(_hero.transform, PreviewLayer);
            Transform shadow = _hero.transform.Find("ContactShadow");
            if (shadow != null) shadow.gameObject.SetActive(false);
            HeroAnimator animator = _hero.GetComponent<HeroAnimator>();
            if (animator != null)
            {
                // L'animateur a capturé _groundY=0 à la création, avant
                // le parentage sur le stage à y=-300 : sans ceci, hauteur
                // de saut/ombre/effets visaient un sol à 300 unités.
                animator.SetGroundHeight(StageOrigin.y);
                animator.PlayPresent();
                // Poser la signature tenue avant cadrage/première image :
                // pas de snap depuis la pose de repos, bounds réels.
                for (int i = 0; i < 30; i++) animator.Simulate(1f / 60f);
            }

            if (_pedestalRing != null)
                _pedestalRing.sharedMaterial = MaterialLibrary.Get(
                    CharacterCatalog.Get(character).AccentColor, 1.1f);
            FrameFullBody();
        }

        /// <summary>Cadrage corps entier valable sur 360° : hauteur des
        /// bounds réels + rayon horizontal maximal autour de l'axe du
        /// turntable (chapeau, cape, ailes, queue, hotte compris).
        /// Avant, la largeur était mesurée au yaw courant seulement :
        /// de profil, la profondeur devenait largeur et les pièces
        /// asymétriques (pompon Santa, queue Elaphe) sortaient du cadre
        /// ou semblaient flotter hors axe pendant la rotation.</summary>
        public void FrameFullBody()
        {
            if (_hero == null) return;
            float minY = 0f, maxY = 1.8f, maxRadius = 0.4f;
            bool first = true;
            foreach (MeshRenderer renderer in
                     _hero.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.gameObject.activeInHierarchy) continue;
                if (renderer.name == "ContactShadow") continue;
                Bounds world = renderer.bounds;
                Vector3 center = world.center - StageOrigin;
                Vector3 extents = world.extents;
                if (first)
                {
                    minY = center.y - extents.y;
                    maxY = center.y + extents.y;
                    first = false;
                }
                else
                {
                    minY = Mathf.Min(minY, center.y - extents.y);
                    maxY = Mathf.Max(maxY, center.y + extents.y);
                }
                // Coin horizontal le plus éloigné de l'axe de rotation.
                float cornerX = Mathf.Abs(center.x) + extents.x;
                float cornerZ = Mathf.Abs(center.z) + extents.z;
                maxRadius = Mathf.Max(maxRadius,
                    Mathf.Sqrt(cornerX * cornerX + cornerZ * cornerZ));
            }
            _center = new Vector3(0f,
                Mathf.Clamp((minY + maxY) * 0.5f, 0.55f, 1.25f), 0f);
            float fov = _camera != null ? _camera.fieldOfView : 32f;
            float aspect = _camera != null && _camera.aspect > 0.1f
                ? _camera.aspect : 0.6f;
            float heightNeeded = (maxY - minY) + 0.22f; // piédestal + halo
            float widthNeeded = (maxRadius * 2f + 0.25f) / aspect;
            float needed = Mathf.Max(heightNeeded, widthNeeded);
            _fitDistance = needed / (2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad))
                * 1.10f;
            _distance = _fitDistance * _zoom;
        }

        /// <summary>Rotation par drag UI (pixels). Suspend l'auto-rotation.</summary>
        public void Drag(Vector2 deltaPixels)
        {
            _yaw -= deltaPixels.x * 0.35f;
            _pitch = Mathf.Clamp(_pitch + deltaPixels.y * 0.18f, -12f, 38f);
            _resumeAutoAt = Time.unscaledTime + 2.5f;
        }

        /// <summary>Zoom pincement/molette : facteur &gt; 1 = rapprocher.
        /// Borné pour ne jamais couper le corps ni traverser le modèle.</summary>
        public void ZoomBy(float factor)
        {
            if (factor <= 0f) return;
            _zoom = Mathf.Clamp(_zoom / factor, 0.62f, 1.35f);
            _distance = _fitDistance * _zoom;
            _resumeAutoAt = Time.unscaledTime + 2.5f;
        }

        public void ResetView()
        {
            _yaw = 180f; _pitch = 8f; _zoom = 1f;
            _distance = _fitDistance;
        }

        private void Update()
        {
            if (_builtInInput) PollInput();
            if (AutoRotate && Time.unscaledTime >= _resumeAutoAt)
                _yaw += Time.unscaledDeltaTime * 24f;
            _yaw = Mathf.Repeat(_yaw, 360f); // borne flottante, 360° propre
            _turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_camera == null) return;
            Quaternion orbit = Quaternion.Euler(_pitch, 0f, 0f);
            Vector3 offset = orbit * new Vector3(0f, 0f, -_distance);
            _camera.transform.position = StageOrigin + _center + offset;
            _camera.transform.LookAt(StageOrigin + _center);
        }

        private Vector3 _lastMouse;
        private float _lastPinch;

        private void PollInput()
        {
            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Moved) Drag(touch.deltaPosition);
            }
            else if (Input.touchCount == 2)
            {
                float pinch = Vector2.Distance(Input.GetTouch(0).position,
                    Input.GetTouch(1).position);
                if (_lastPinch > 1f) ZoomBy(pinch / _lastPinch);
                _lastPinch = pinch;
            }
            else _lastPinch = 0f;

            if (Input.GetMouseButtonDown(0)) _lastMouse = Input.mousePosition;
            else if (Input.GetMouseButton(0))
            {
                Vector3 delta = Input.mousePosition - _lastMouse;
                _lastMouse = Input.mousePosition;
                Drag(new Vector2(delta.x, delta.y));
            }
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) ZoomBy(1f + wheel * 0.08f);
        }

        public void Dispose()
        {
            if (this != null) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            // La caméra appartient à l'UI : on ne la détruit pas.
            _hero = null;
        }

        internal static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root)
                SetLayerRecursive(child, layer);
        }
    }
}
