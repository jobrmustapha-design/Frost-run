using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Aperçu 3D fidèle d'un circuit (V4) : miniature rotative du VRAI
    /// segment de course (TrackEnvironmentFactory.CreateSegmentAtDistance
    /// à CircuitCatalog.PreviewDistance) — même décor vraie 3D, mêmes
    /// matériaux, mêmes particules météo strictes que la course (neige
    /// uniquement glace/village, via le profil sanitizé). Aucune
    /// illustration procédurale ni fausse carte : ce qu'on voit est ce
    /// qu'on court, à l'échelle 0,30.
    ///
    /// Usage UI :
    ///   var rig = CircuitPreviewRig.Create(previewCamera);
    ///   rig.Show(TrackId.VolcanoKingdom);
    ///   rig.Drag(deltaPixels); rig.ZoomBy(pinchFactor);
    ///   rig.Dispose();
    /// Scène isolée layer 30 / y=-300 comme HeroPreviewRig, fond aux
    /// couleurs ciel du circuit (CircuitDefinition), trio de lumières
    /// dédié. Le segment construit est détruit à chaque changement de
    /// circuit (aucune accumulation) ; ses particules ambiantes vivent
    /// avec lui. Coût : un segment fusionné (EnvironmentMeshMerger),
    /// identique à un segment de course en pool.
    /// </summary>
    public class CircuitPreviewRig : MonoBehaviour
    {
        public const int PreviewLayer = HeroPreviewRig.PreviewLayer;
        private static readonly Vector3 StageOrigin = new Vector3(0f, -300f, 0f);
        // Audit 5.0.0 : à 0,30 le segment (34x20) débordait du cadre,
        // l'aperçu Paris/NY n'était qu'un aplat clair quasi blanc.
        private const float MiniatureScale = 0.18f;

        private Camera _camera;
        private Transform _turntable;
        private GameObject _segment;
        private float _yaw = 32f;
        private float _pitch = 24f;
        private float _zoom = 1f;
        private float _resumeAutoAt;
        private bool _builtInInput;

        public bool AutoRotate = true;
        public TrackId ShownTrack { get; private set; }
        /// <summary>Profil météo réellement affiché (preuve UI/debug).</summary>
        public WeatherProfile ShownWeather { get; private set; }

        public static CircuitPreviewRig Create(Camera camera,
            bool builtInInput = false)
        {
            GameObject go = new GameObject("CircuitPreviewRig");
            go.transform.position = StageOrigin;
            CircuitPreviewRig rig = go.AddComponent<CircuitPreviewRig>();
            rig._camera = camera;
            rig._builtInInput = builtInInput;
            rig.BuildStage();
            return rig;
        }

        private void BuildStage()
        {
            _turntable = PrimitiveBuilder.Group(transform, "Turntable", Vector3.zero);
            AddLight(new Vector3(6f, 9f, -7f), new Color(1f, 0.94f, 0.86f),
                2.2f, true);
            AddLight(new Vector3(-8f, 4f, -5f), new Color(0.65f, 0.8f, 1f),
                0.8f, false);
            AddLight(new Vector3(0f, 6f, 9f), new Color(0.4f, 0.9f, 1f),
                1.1f, false);
            if (_camera != null)
            {
                _camera.cullingMask = 1 << PreviewLayer;
                _camera.nearClipPlane = 0.1f;
                _camera.farClipPlane = 60f;
                _camera.clearFlags = CameraClearFlags.SolidColor;
            }
        }

        private void AddLight(Vector3 localPos, Color color, float intensity,
            bool shadows)
        {
            GameObject go = new GameObject("CircuitPreviewLight");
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
                light.shadowStrength = 0.5f;
                light.shadowBias = 0.02f;
                light.shadowNormalBias = 0.3f;
            }
            go.transform.LookAt(StageOrigin + new Vector3(0f, 1f, 0f));
        }

        /// <summary>Construit l'aperçu du circuit (segment réel miniature).
        /// Fond caméra = ciel du circuit ; météo affichée = profil strict
        /// à la distance d'aperçu (jamais de neige hors glace/village).</summary>
        public void Show(TrackId track)
        {
            ShownTrack = track;
            float distance = CircuitCatalog.PreviewDistance(track);
            ShownWeather = EnvironmentZones.GetTrackWeatherAt(track, distance);
            if (_segment != null) Destroy(_segment);
            _segment = TrackEnvironmentFactory.CreateSegmentAtDistance(track, distance);
            _segment.transform.SetParent(_turntable, false);
            _segment.transform.localPosition = Vector3.zero;
            _segment.transform.localRotation = Quaternion.identity;
            _segment.transform.localScale = Vector3.one * MiniatureScale;
            HeroPreviewRig.SetLayerRecursive(_segment.transform, PreviewLayer);
            // Les labels 3D du décor (enseignes) restent : ils font partie
            // du circuit réel. Les colliders n'existent pas dans le décor.
            if (_camera != null)
            {
                CircuitDefinition def = CircuitCatalog.Get(track);
                // Fond intermédiaire : SkyBottom NY (quasi blanc) noyait
                // le décor clair ; le haut de ciel donne le contraste.
                _camera.backgroundColor = Color.Lerp(
                    def.SkyTopColor, def.SkyBottomColor, 0.45f);
            }
        }

        public void Drag(Vector2 deltaPixels)
        {
            _yaw -= deltaPixels.x * 0.30f;
            _pitch = Mathf.Clamp(_pitch + deltaPixels.y * 0.15f, 6f, 52f);
            _resumeAutoAt = Time.unscaledTime + 2.5f;
        }

        public void ZoomBy(float factor)
        {
            if (factor <= 0f) return;
            _zoom = Mathf.Clamp(_zoom / factor, 0.6f, 1.4f);
            _resumeAutoAt = Time.unscaledTime + 2.5f;
        }

        public void ResetView()
        {
            _yaw = 32f; _pitch = 24f; _zoom = 1f;
        }

        private void Update()
        {
            if (_builtInInput) PollInput();
            if (AutoRotate && Time.unscaledTime >= _resumeAutoAt)
                _yaw += Time.unscaledDeltaTime * 10f;
            _turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_camera == null) return;
            // Cadrage diorama : segment 20 u * 0,30 = 6 u de long, décor
            // signature centré ; le sol large déborde volontairement du
            // cadre (profondeur), la piste 3 voies reste lisible.
            float fov = _camera.fieldOfView > 1f ? _camera.fieldOfView : 34f;
            float aspect = _camera.aspect > 0.1f ? _camera.aspect : 0.6f;
            float fit = Mathf.Max(4.4f, 7.4f / aspect)
                / (2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
            Vector3 center = StageOrigin + new Vector3(0f, 0.70f, 0f);
            Quaternion orbit = Quaternion.Euler(_pitch, 0f, 0f);
            _camera.transform.position = center
                + orbit * new Vector3(0f, 0f, -fit * _zoom);
            _camera.transform.LookAt(center);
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
    }
}
