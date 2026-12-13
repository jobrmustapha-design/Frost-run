using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PereNoelDash
{
    /// <summary>
    /// Point d'entrée unique du jeu (scènes Bootstrap / MainMenu / Gameplay).
    /// Crée ou ADOPTE caméra, éclairage, volume post-traitement et ciel,
    /// crée les managers, assigne les références du GameManager puis
    /// l'initialise. Un seul GameObject avec ce composant suffit, et si la
    /// scène contient déjà caméra/lumière/volume (ProjectSetup), ils sont
    /// réutilisés au lieu d'être dupliqués (double lumière = double coût
    /// d'ombres et image délavée).
    ///
    /// Direction artistique « nuit de Noël cinématographique » :
    ///  - Post-traitement URP créé par code : Bloom (guirlandes/étoiles),
    ///    Vignette douce, saturation/contraste, Tonemapping ACES,
    ///    balance des blancs légèrement froide, aberration chromatique
    ///    subtile qui monte avec la vitesse.
    ///  - Lune dorée chaude en lumière principale, ambiance nuit bleue
    ///    trilight, brouillard atmosphérique, rim light cyan derrière le
    ///    héros + fill chaud près de la caméra (aucune ombre additionnelle).
    ///  - Ciel procédural sans fog (Sprites/Default) : dôme dégradé,
    ///    étoiles scintillantes, lune + halo, aurore boréale discrète
    ///    (Royaume de glace). Suit la caméra en X/Z, coût quasi nul.
    ///  - Cubemap de réflexion générée par code : l'or et la glace ont
    ///    enfin un environnement à réfléchir (sinon métal = noir).
    ///  - Caméra dynamique : cadrage resserré sur Niko, FOV qui s'élargit
    ///    avec la vitesse réelle, roll lors des changements de voie,
    ///    micro-shake à l'atterrissage, impact au crash, lissage soyeux.
    /// Zéro allocation par frame dans LateUpdate.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Caméra de course")]
        public Vector3 CameraOffset = new Vector3(0f, 4.35f, -5.9f);
        public Vector3 CameraLookOffset = new Vector3(0f, 1.35f, 4.6f);
        public float CameraFollowDamping = 4.5f;
        /// <summary>Les scènes existantes sérialisent l'ancien cadrage
        /// (5.2 / -7.5) : sans ce forçage, le cadrage premium ne
        /// s'appliquerait jamais. Décocher pour régler à l'inspecteur.</summary>
        public bool UseTunedFraming = true;

        [Header("Caméra dynamique")]
        public float BaseFov = 62f;
        public float MaxFov = 74f;
        public float MenuFov = 56f;
        [Range(0f, 8f)] public float MaxRollDegrees = 4f;

        // Cadrage menu (héros face caméra) et constantes de feel.
        private static readonly Vector3 MenuCameraPos = new Vector3(0f, 2.6f, -6.2f);
        private static readonly Vector3 MenuLookPos = new Vector3(0f, 1.15f, 0f);
        private static readonly Color GoldenMoon = new Color(1f, 0.80f, 0.55f);
        private static readonly Color RimColor = new Color(0.42f, 0.72f, 1f);
        private static readonly Color FillColor = new Color(1f, 0.70f, 0.42f);

        private GameManager _game;
        private Camera _camera;
        private Light _sun;
        private Light _fill;
        private Transform _sky;
        private GameObject _aurora;
        private Material _starMaterial;
        private string _starColorProperty = "_Color";
        private Mesh _domeMesh;
        private Color32[] _domeColors;
        private Cubemap _reflectionCube;
        private VolumeProfile _runtimeProfile;
        private ChromaticAberration _chroma;
        private int _atmosphereTrack = -1;
        private PowerUpManager _wiredPowerUps; // événements HUD déjà branchés

        // État caméra (structs uniquement : zéro allocation par frame).
        private float _cameraX;
        private float _cameraY = MenuCameraPos.y;
        private float _cameraZ = MenuCameraPos.z;
        private Vector3 _lookPoint = MenuLookPos;
        private float _fov = 56f;
        private float _fovPulse;
        private float _speed01;
        private float _roll;
        private float _laneVelocity;
        private float _prevPlayerX;
        private float _dip;
        private float _dipVelocity;
        private float _shakeTime;
        private float _shakeDuration = 1f;
        private float _shakeAmplitude;

        private void Awake()
        {
            // Cadence 60/90/120 Hz : détection écran + réglage joueur
            // + régulation Auto (remplace l'ancien cap 60 en dur).
            FrameRateManager.Ensure();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            if (UseTunedFraming)
            {
                CameraOffset = new Vector3(0f, 4.35f, -5.9f);
                CameraLookOffset = new Vector3(0f, 1.35f, 4.6f);
            }

            SaveManager.Load();
            BuildCameraAndLights();
            BuildPostProcessing();
            BuildSky();

            // Chaque manager a SON GameObject : le joueur bouge (voies/saut),
            // le monde défile sous TrackManager — les partager déplacerait
            // tout le décor avec le joueur.
            _game = new GameObject("GameManager").AddComponent<GameManager>();
            _game.Player = new GameObject("Player").AddComponent<PlayerController>();
            _game.Track = new GameObject("Track").AddComponent<TrackManager>();
            _game.Characters = new GameObject("Characters").AddComponent<CharacterManager>();
            _game.Input = new GameObject("Input").AddComponent<InputManager>();
            _game.Audio = AudioManager.Instance;
            _game.Economy = EconomyManager.Instance;
            _game.Missions = MissionManager.Instance;
            _game.UI = new GameObject("UI").AddComponent<UIManager>();
            _game.Language = SaveManager.Data.Language;

            // Le rig caméra du bootstrap pilote le FOV (vitesse réelle) :
            // PlayerController a un flag prévu exactement pour cela.
            _game.Player.ControlCameraFov = false;
            _game.Player.OnLand += HandleLand;
            _game.OnCrash += HandleCrash;
            _game.OnNearMiss += HandleNearMiss;

            _game.OnStateChanged += OnStateChanged;
            _game.UI.Initialize(_game);
            _game.Initialize();

            // Refonte premium : sélection 5 héros, poursuivant, effets.
            UiIntegration.Characters = new CharacterRosterAdapter(_game.Characters);
            var effects = EffectsManager.Instance; // auto-créé (neige, bursts, shake)
            // Neige ambiante pilotée par la météo du circuit (V2.0) :
            // uniquement les circuits neige, intensité du profil.
            ApplyAmbientSnowWeather();
            AdaptiveQuality.Ensure();
            ChaserController.Ensure();
            WirePowerUpEvents();
            ApplyTrackAtmosphere(_game.CurrentTrack);
        }

        private void OnDestroy()
        {
            if (_game != null)
            {
                _game.OnStateChanged -= OnStateChanged;
                _game.OnCrash -= HandleCrash;
                _game.OnNearMiss -= HandleNearMiss;
                if (_game.Player != null) _game.Player.OnLand -= HandleLand;
            }
            UnwirePowerUpEvents();
            if (_runtimeProfile != null) Destroy(_runtimeProfile);
            if (_reflectionCube != null) Destroy(_reflectionCube);
        }

        // ================================================================
        // Caméra + éclairage cinématographique
        // ================================================================
        private void BuildCameraAndLights()
        {
            // Adopter la caméra de scène si elle existe (ProjectSetup),
            // sinon en créer une : jamais deux "MainCamera".
            _camera = Camera.main;
            if (_camera == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _camera = camGo.AddComponent<Camera>();
            }
            _camera.fieldOfView = MenuFov;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 140f; // dôme céleste scalé 0,30 (~35)
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = DesignSystem.MidnightNavy;
            _camera.transform.position = MenuCameraPos;
            _camera.transform.LookAt(MenuLookPos);
            if (_camera.GetComponent<AudioListener>() == null)
                _camera.gameObject.AddComponent<AudioListener>();

            var camData = _camera.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
                camData = _camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None; // MSAA du pipeline
            camData.renderShadows = true;
            camData.dithering = true; // tue le banding du ciel/brouillard
            camData.volumeLayerMask = ~0;

            // Lumière principale : lune dorée chaude, ombres douces.
            _sun = FindDirectionalLight();
            if (_sun == null)
            {
                var sunGo = new GameObject("Directional Light");
                _sun = sunGo.AddComponent<Light>();
                _sun.type = LightType.Directional;
            }
            _sun.intensity = 1.18f;
            _sun.color = GoldenMoon;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.62f;
            _sun.shadowBias = 0.03f;
            _sun.shadowNormalBias = 0.5f;
            _sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.sun = _sun;

            // Rim cyan depuis l'horizon (derrière le héros) : détache la
            // silhouette du fond bleu nuit. Sans ombres, coût faible.
            var rimGo = new GameObject("Rim Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = RimColor;
            rim.intensity = 0.55f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(16f, 158f, 0f);

            // Fill chaud près de la caméra (lanterne) : visage en menu,
            // dos du héros et neige du premier plan en course. Suit la
            // caméra en X (voir LateUpdate). Portée courte, sans ombres.
            var fillGo = new GameObject("Hero Fill Light");
            _fill = fillGo.AddComponent<Light>();
            _fill.type = LightType.Point;
            _fill.color = FillColor;
            _fill.intensity = 4.2f;
            _fill.range = 11f;
            _fill.shadows = LightShadows.None;
            fillGo.transform.position = new Vector3(0f, 3.1f, -3.4f);

            // Ambiance nuit bleue trilight (retintée par circuit ensuite).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.44f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.20f, 0.27f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.13f, 0.24f);
            RenderSettings.reflectionIntensity = 1f;

            // Brouillard atmosphérique : la piste se perd dans la nuit,
            // les guirlandes lointaines deviennent des halos.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 92f;
            RenderSettings.fogColor = DesignSystem.Hex(0x1B3A66);
        }

        private static Light FindDirectionalLight()
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) return lights[i];
            return null;
        }

        // ================================================================
        // Post-traitement URP (profil créé par code, priorité haute pour
        // primer sur un éventuel volume d'asset déjà présent en scène)
        // ================================================================
        private void BuildPostProcessing()
        {
            _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            _runtimeProfile.name = "FrostRun_RuntimeVolume";
            _runtimeProfile.hideFlags = HideFlags.DontSave;

            // Bloom : seuil bas pour que guirlandes/étoiles (émission
            // 1.5-3) rayonnent, intensité modérée pour rester premium.
            var bloom = _runtimeProfile.Add<Bloom>(true);
            bloom.threshold.Override(0.72f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.62f);
            bloom.tint.Override(new Color(1f, 0.96f, 0.90f));
            bloom.highQualityFiltering.Override(false); // perf mobile

            var vignette = _runtimeProfile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.03f, 0.05f, 0.13f));
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.5f);
            vignette.rounded.Override(true);

            var colors = _runtimeProfile.Add<ColorAdjustments>(true);
            colors.postExposure.Override(0.02f); // compense le rolloff ACES
            colors.contrast.Override(14f);
            colors.saturation.Override(16f);

            // ACES : hautes lumières filmiques, la neige ne brûle plus.
            var tonemapping = _runtimeProfile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            // Nuit légèrement froide : le chaud des guirlandes ressort.
            var whiteBalance = _runtimeProfile.Add<WhiteBalance>(true);
            whiteBalance.temperature.Override(-12f);
            whiteBalance.tint.Override(2f);

            // Aberration chromatique quasi invisible au repos, monte avec
            // la vitesse (pilotée en LateUpdate, sans allocation).
            _chroma = _runtimeProfile.Add<ChromaticAberration>(true);
            _chroma.intensity.Override(0.05f);

            Volume volume = FindAnyObjectByType<Volume>();
            if (volume == null)
            {
                var volumeGo = new GameObject("Global Volume");
                volume = volumeGo.AddComponent<Volume>();
            }
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 1f;
            volume.blendDistance = 0f;
            volume.profile = _runtimeProfile;
        }

        // ================================================================
        // Ciel procédural : dôme dégradé + étoiles + lune + aurore.
        // Sprites/Default = non éclairé et SANS brouillard (les shaders
        // URP Lit/Unlit appliqueraient le fog et effaceraient le ciel).
        // ================================================================
        private void BuildSky()
        {
            var skyGo = new GameObject("Night Sky");
            skyGo.transform.SetParent(transform, false);
            _sky = skyGo.transform;
            // Échelle réduite : le dôme reste avant le fog (Sprites/Default
            // subit le brouillard, un dôme à 110 devenait gris voilé).
            _sky.localScale = Vector3.one * 0.30f;

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null) spriteShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (spriteShader == null) return; // fond uni : dégradation propre

            BuildSkyDome(spriteShader);
            BuildStars(spriteShader);
            BuildMoon(spriteShader);
            BuildAurora(spriteShader);
        }

        private static Material SkyMaterial(Shader shader, Color color, int queue)
        {
            var mat = new Material(shader)
            {
                name = "FrostRun_Sky",
                hideFlags = HideFlags.DontSave,
                renderQueue = queue
            };
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return mat;
        }

        private void BuildSkyDome(Shader shader)
        {
            const int rings = 14, sectors = 28;
            const float radius = 115f;
            var vertices = new Vector3[(rings + 1) * (sectors + 1)];
            _domeColors = new Color32[vertices.Length];
            var indices = new int[rings * sectors * 6];
            int v = 0;
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings; // 0 = zénith
                float y = Mathf.Cos(phi), ringRadius = Mathf.Sin(phi);
                for (int s = 0; s <= sectors; s++)
                {
                    float theta = 2f * Mathf.PI * s / sectors;
                    vertices[v++] = new Vector3(
                        Mathf.Cos(theta) * ringRadius, y, Mathf.Sin(theta) * ringRadius) * radius;
                }
            }
            int idx = 0;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sectors; s++)
                {
                    int a = r * (sectors + 1) + s, b = a + 1, c = a + sectors + 1, d = c + 1;
                    indices[idx++] = a; indices[idx++] = c; indices[idx++] = b;
                    indices[idx++] = b; indices[idx++] = c; indices[idx++] = d;
                }
            }
            _domeMesh = new Mesh { name = "SkyDome", hideFlags = HideFlags.DontSave };
            _domeMesh.vertices = vertices;
            _domeMesh.triangles = indices;
            _domeMesh.RecalculateBounds();

            var go = new GameObject("Sky Dome");
            go.transform.SetParent(_sky, false);
            go.AddComponent<MeshFilter>().sharedMesh = _domeMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            // Queue Background : dessiné en premier, le décor passe devant.
            renderer.sharedMaterial = SkyMaterial(shader, Color.white, 1000);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Retinte le dôme selon le circuit (horizon = brouillard,
        /// zénith = ciel profond, sous l'horizon = sol sombre).</summary>
        private void TintSkyDome(Color sky, Color fog, Color ground)
        {
            if (_domeMesh == null || _domeColors == null) return;
            Vector3[] vertices = _domeMesh.vertices;
            Color zenith = Color.Lerp(sky, Color.black, 0.64f); // nuit profonde
            Color horizon = Color.Lerp(fog, sky, 0.60f);
            Color below = Color.Lerp(ground, Color.black, 0.55f);
            for (int i = 0; i < vertices.Length; i++)
            {
                float h = vertices[i].y / 115f; // -1..1
                Color c = h >= 0f
                    ? Color.Lerp(horizon, zenith, Mathf.Pow(Mathf.Clamp01(h * 1.6f), 0.65f))
                    : Color.Lerp(horizon, below, Mathf.Clamp01(-h * 3f));
                c.a = 1f;
                _domeColors[i] = c;
            }
            _domeMesh.colors32 = _domeColors;
        }

        private void BuildStars(Shader shader)
        {
            const int count = 420;
            const float radius = 108f;
            var rng = new System.Random(20261225);
            var vertices = new Vector3[count * 4];
            var uvs = new Vector2[count * 4];
            var colors = new Color32[count * 4];
            var indices = new int[count * 6];
            var tints = new[]
            {
                new Color(1f, 0.98f, 0.92f), new Color(0.82f, 0.90f, 1f),
                new Color(1f, 0.90f, 0.74f), Color.white
            };
            for (int i = 0; i < count; i++)
            {
                // Bande visible en portrait comme en paysage, plus dense
                // et plus brillante vers le haut du ciel.
                float azimuth = Mathf.Lerp(-0.62f, 0.62f, (float)rng.NextDouble());
                float elevation = 0.03f + Mathf.Pow((float)rng.NextDouble(), 0.7f) * 0.85f;
                var dir = new Vector3(
                    Mathf.Sin(azimuth) * Mathf.Cos(elevation),
                    Mathf.Sin(elevation),
                    Mathf.Cos(azimuth) * Mathf.Cos(elevation));
                Vector3 center = dir * radius;
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                Vector3 up = Vector3.Cross(dir, right);
                float size = 0.16f + Mathf.Pow((float)rng.NextDouble(), 2.2f) * 0.55f;
                float alpha = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(elevation * 1.8f))
                              * (0.55f + 0.45f * (float)rng.NextDouble());
                Color tint = tints[rng.Next(tints.Length)];
                tint.a = alpha;
                int v = i * 4;
                vertices[v] = center + (-right - up) * size;
                vertices[v + 1] = center + (right - up) * size;
                vertices[v + 2] = center + (right + up) * size;
                vertices[v + 3] = center + (-right + up) * size;
                for (int k = 0; k < 4; k++) colors[v + k] = tint;
                uvs[v] = new Vector2(0f, 0f); uvs[v + 1] = new Vector2(1f, 0f);
                uvs[v + 2] = new Vector2(1f, 1f); uvs[v + 3] = new Vector2(0f, 1f);
                int t = i * 6;
                indices[t] = v; indices[t + 1] = v + 1; indices[t + 2] = v + 2;
                indices[t + 3] = v; indices[t + 4] = v + 2; indices[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Stars", hideFlags = HideFlags.DontSave };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = indices;
            mesh.RecalculateBounds();

            var go = new GameObject("Stars");
            go.transform.SetParent(_sky, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            // Couleur > 1 : les étoiles accrochent légèrement le bloom.
            _starMaterial = SkyMaterial(shader, new Color(1.45f, 1.45f, 1.45f, 1f), 1100);
            if (_starMaterial.HasProperty("_MainTex")) _starMaterial.SetTexture("_MainTex", RadialTexture());
            _starColorProperty = _starMaterial.HasProperty("_Color") ? "_Color" : "_BaseColor";
            renderer.sharedMaterial = _starMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildMoon(Shader shader)
        {
            // Haut-gauche du cadre portrait, au-dessus des montagnes.
            Vector3 center = new Vector3(-0.30f, 0.34f, 1f).normalized * 106f;

            // Halo doux (texture radiale générée, mise en cache locale).
            var glowGo = new GameObject("Moon Glow");
            glowGo.transform.SetParent(_sky, false);
            glowGo.transform.localPosition = center;
            glowGo.transform.localScale = new Vector3(20f, 20f, 1f);
            glowGo.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var glowRenderer = glowGo.AddComponent<MeshRenderer>();
            Material glowMat = SkyMaterial(shader, new Color(1f, 0.88f, 0.66f, 0.27f), 1090);
            if (glowMat.HasProperty("_MainTex")) glowMat.SetTexture("_MainTex", RadialTexture());
            glowRenderer.sharedMaterial = glowMat;
            glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
            glowRenderer.receiveShadows = false;

            // Disque lunaire doré, assez lumineux pour un halo de bloom.
            var moonGo = new GameObject("Moon");
            moonGo.transform.SetParent(_sky, false);
            moonGo.transform.localPosition = center;
            moonGo.transform.localScale = new Vector3(8f, 8f, 1f);
            moonGo.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var moonRenderer = moonGo.AddComponent<MeshRenderer>();
            Material moonMat = SkyMaterial(shader, new Color(1.55f, 1.34f, 1.02f, 1f), 1100);
            if (moonMat.HasProperty("_MainTex")) moonMat.SetTexture("_MainTex", RadialTexture());
            moonRenderer.sharedMaterial = moonMat;
            moonRenderer.shadowCastingMode = ShadowCastingMode.Off;
            moonRenderer.receiveShadows = false;
        }

        private void BuildAurora(Shader shader)
        {
            // Voile d'aurore très discret, Royaume de glace uniquement.
            _aurora = new GameObject("Aurora");
            _aurora.transform.SetParent(_sky, false);
            _aurora.transform.localPosition = new Vector3(6f, 34f, 100f);
            _aurora.transform.localRotation = Quaternion.Euler(0f, 0f, -7f);
            _aurora.transform.localScale = new Vector3(120f, 26f, 1f);
            _aurora.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var renderer = _aurora.AddComponent<MeshRenderer>();
            Material mat = SkyMaterial(shader, new Color(0.25f, 0.95f, 0.72f, 0.13f), 1080);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", AuroraTexture());
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Mesh _quadMesh;
        private static Mesh QuadMesh()
        {
            if (_quadMesh != null) return _quadMesh;
            _quadMesh = new Mesh { name = "SkyQuad", hideFlags = HideFlags.DontSave };
            _quadMesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
            };
            _quadMesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            _quadMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _quadMesh.RecalculateBounds();
            return _quadMesh;
        }

        private static Texture2D _radialTexture;
        private static Texture2D RadialTexture()
        {
            if (_radialTexture != null) return _radialTexture;
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                // Disque net au centre, fondu doux au bord (lune + halo).
                float a = Mathf.Clamp01((1f - d) * 3.2f);
                a = a * a * (3f - 2f * a);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            _radialTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "MoonRadial", hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            _radialTexture.SetPixels32(pixels);
            _radialTexture.Apply(true, true);
            return _radialTexture;
        }

        private static Texture2D _auroraTexture;
        private static Texture2D AuroraTexture()
        {
            if (_auroraTexture != null) return _auroraTexture;
            const int w = 256, h = 64;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1), v = y / (float)(h - 1);
                float band = Mathf.Sin(v * Mathf.PI);            // fondu vertical
                float rays = 0.72f + 0.28f * Mathf.Sin(u * 46f + Mathf.Sin(u * 9f) * 2.4f);
                float edges = Mathf.Sin(u * Mathf.PI);           // fondu latéral
                float a = Mathf.Clamp01(band * band * rays * edges);
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            _auroraTexture = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "AuroraBand", hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            _auroraTexture.SetPixels32(pixels);
            _auroraTexture.Apply(true, true);
            return _auroraTexture;
        }

        /// <summary>Cubemap de réflexion nuit générée par code : sans elle,
        /// or/glace (métal) n'ont rien à réfléchir et virent au noir.</summary>
        private void BuildReflectionCube(Color sky, Color fog, Color ground)
        {
            const int size = 64;
            if (_reflectionCube == null)
            {
                _reflectionCube = new Cubemap(size, TextureFormat.RGBA32, true)
                {
                    name = "FrostRun_NightReflection",
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear
                };
            }
            Color zenith = Color.Lerp(sky, Color.black, 0.2f);
            Color horizon = Color.Lerp(fog, GoldenMoon, 0.18f); // lueur chaude
            Color below = Color.Lerp(ground, fog, 0.45f);
            var pixels = new Color[size * size];
            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };
            foreach (CubemapFace face in faces)
            {
                for (int y = 0; y < size; y++)
                {
                    float v = y / (float)(size - 1); // 0 bas, 1 haut (approx.)
                    Color c;
                    if (face == CubemapFace.PositiveY) c = zenith;
                    else if (face == CubemapFace.NegativeY) c = below;
                    else c = v < 0.5f
                        ? Color.Lerp(below, horizon, v * 2f)
                        : Color.Lerp(horizon, zenith, (v - 0.5f) * 2f);
                    c.a = 1f;
                    for (int x = 0; x < size; x++) pixels[y * size + x] = c;
                }
                _reflectionCube.SetPixels(pixels, face);
            }
            _reflectionCube.Apply(true);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = _reflectionCube;
        }

        // ================================================================
        // Atmosphère par circuit
        // ================================================================
        /// <summary>Atmosphère URP par circuit : ciel, brouillard, soleil,
        /// ambiance trilight, dôme céleste et réflexions.</summary>
        public void ApplyTrackAtmosphere(TrackId trackId)
        {
            var track = GameCatalog.Track(trackId);
            if (_camera != null) _camera.backgroundColor = track.SkyColor;

            // Brouillard approfondi vers la couleur du ciel : profondeur
            // atmosphérique plutôt que voile plat.
            Color fog = Color.Lerp(track.FogColor, track.SkyColor, 0.55f);
            RenderSettings.fogColor = fog;

            if (_sun != null)
                _sun.color = Color.Lerp(track.SunColor, GoldenMoon, 0.30f);

            RenderSettings.ambientSkyColor = Scale(
                Color.Lerp(track.SkyColor, new Color(0.42f, 0.56f, 0.92f), 0.62f), 1.05f);
            RenderSettings.ambientEquatorColor = Scale(
                Color.Lerp(fog, track.SkyColor, 0.4f), 0.85f);
            RenderSettings.ambientGroundColor = Scale(fog, 0.42f);

            if (_atmosphereTrack != (int)trackId)
            {
                _atmosphereTrack = (int)trackId;
                TintSkyDome(track.SkyColor, fog, track.GroundColor);
                BuildReflectionCube(track.SkyColor, fog, track.GroundColor);
                if (_aurora != null)
                    _aurora.SetActive(trackId == TrackId.IceKingdom);
            }
            ApplyAmbientSnowWeather();
        }

        /// <summary>
        /// Neige ambiante globale pilotée par le profil météo du circuit
        /// (EnvironmentZones.GetTrackWeather) et le budget particules
        /// adaptatif. EffectsManager réactive sa neige dans son Update :
        /// on ré-applique donc chaque frame en LateUpdate (3 débits,
        /// coût négligeable ; contournement documenté, à retirer quand
        /// EffectsManager lira lui-même le profil météo — équipe V2.0).
        /// </summary>
        private void ApplyAmbientSnowWeather()
        {
            var effects = EffectsManager.Instance;
            if (effects == null || _game == null) return;
            WeatherProfile weather =
                EnvironmentZones.GetTrackWeather(_game.CurrentTrack);
            bool racing = _game.State == GameState.Playing ||
                          _game.State == GameState.Countdown;
            float intensity = weather.HasSnow
                ? Mathf.Clamp01(weather.Intensity) *
                  (racing ? 1f : 0.45f) * AdaptiveQuality.ParticleScale
                : 0f;
            effects.SetAmbientSnow(weather.HasSnow, intensity);
        }

        private static Color Scale(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }


        // ================================================================
        // Branchement événements de course -> bannière HUD (1.2.0)
        // PowerUpManager est créé par TrackManager/PlayerController :
        // on branche dès qu'il existe (Awake, puis filet en LateUpdate
        // si l'instance a été recréée). Aucune allocation par frame.
        // ================================================================
        private void WirePowerUpEvents()
        {
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps == null || powerUps == _wiredPowerUps) return;
            UnwirePowerUpEvents();
            _wiredPowerUps = powerUps;
            _wiredPowerUps.OnWorldEventStarted += HandleWorldEventStarted;
            _wiredPowerUps.OnWorldEventEnded += HandleWorldEventEnded;
            _wiredPowerUps.OnIncomingTrainWarning += HandleIncomingTrainWarning;
        }

        private void UnwirePowerUpEvents()
        {
            if (_wiredPowerUps == null) return;
            _wiredPowerUps.OnWorldEventStarted -= HandleWorldEventStarted;
            _wiredPowerUps.OnWorldEventEnded -= HandleWorldEventEnded;
            _wiredPowerUps.OnIncomingTrainWarning -= HandleIncomingTrainWarning;
            _wiredPowerUps = null;
        }

        private static void HandleWorldEventStarted(WorldEventType type, float duration)
        {
            switch (type)
            {
                case WorldEventType.Snowstorm:
                    UiIntegration.NotifyHudEvent(UiHudEventKind.Storm, duration);
                    break;
                case WorldEventType.GiftRain:
                    UiIntegration.NotifyHudEvent(UiHudEventKind.GiftRain, duration);
                    break;
                case WorldEventType.GoldenTrain:
                    UiIntegration.NotifyHudEvent(UiHudEventKind.GoldenTrain, duration);
                    break;
            }
        }

        private static void HandleWorldEventEnded(WorldEventType type)
        {
            UiIntegration.ClearHudEvent();
        }

        private static void HandleIncomingTrainWarning(bool golden, int lane)
        {
            // Train doré : bannière dédiée. Train normal : alerte courte
            // personnalisée (la phrase HUD de PowerUpManager reste affichée).
            if (golden)
                UiIntegration.NotifyHudEvent(UiHudEventKind.GoldenTrain, 3.5f);
            else
                UiIntegration.NotifyHudEvent(new UiHudEventState
                {
                    Kind = UiHudEventKind.Custom,
                    Title = Localization.IsFrench ? "⚠ TRAIN EN FACE !" : "⚠ TRAIN COMING!",
                    Subtitle = Localization.IsFrench
                        ? "Change de voie, vite !" : "Switch lanes, quick!",
                    Glyph = "⚠",
                    Color = DesignSystem.CoralRed,
                    DurationSeconds = 2.2f,
                });
        }

        private void OnStateChanged(GameState previous, GameState next)
        {
            ApplyTrackAtmosphere(_game.CurrentTrack);
            // Menu : héros face caméra (présentation). Course : de dos, face +Z.
            if (_game.Player != null)
            {
                bool menu = next == GameState.Home || next == GameState.CharacterSelect
                            || next == GameState.Shop || next == GameState.GameOver;
                _game.Player.transform.rotation = Quaternion.Euler(0f, menu ? 180f : 0f, 0f);
            }
        }

        // ================================================================
        // Game feel caméra (événements existants, aucun autre fichier touché)
        // ================================================================
        private void HandleLand()
        {
            _dipVelocity -= 1.5f;                 // léger enfoncement
            StartShake(0.012f, 0.16f);            // micro-shake d'impact
        }

        private void HandleCrash(string cause)
        {
            _dipVelocity -= 2.6f;
            StartShake(0.085f, 0.45f);            // vrai choc, bref
            _fovPulse = -3f;                      // coup de frein visuel
        }

        private void HandleNearMiss()
        {
            _fovPulse = 1.6f;                     // frisson de vitesse
        }

        private void StartShake(float amplitude, float duration)
        {
            _shakeAmplitude = amplitude;
            _shakeDuration = duration;
            _shakeTime = duration;
        }

        private static float Damp(float current, float target, float rate, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-rate * dt));
        }

        private void LateUpdate()
        {
            ApplyAmbientSnowWeather();
            if (_camera == null || _game == null || _game.Player == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 playerPos = _game.Player.transform.position;
            bool menu = _game.State == GameState.Home || _game.State == GameState.CharacterSelect
                        || _game.State == GameState.Shop || _game.State == GameState.GameOver
                        || _game.State == GameState.Boot;

            // --- Suivi latéral + vitesse de voie (pour le roll) ---
            float rawLaneVelocity = Mathf.Clamp((playerPos.x - _prevPlayerX) / dt, -9f, 9f);
            _prevPlayerX = playerPos.x;
            _laneVelocity = Damp(_laneVelocity, menu ? 0f : rawLaneVelocity, 10f, dt);
            _cameraX = Damp(_cameraX, menu ? 0f : playerPos.x * 0.55f,
                CameraFollowDamping, dt);

            // --- Hauteur / profondeur : dolly doux menu -> course,
            //     la caméra monte légèrement pendant les sauts ---
            bool jetFlying = !menu && _game.Player.IsJetFlying;
            bool hoverboarding = !menu && _game.Player.IsHoverboarding;
            float targetY = menu ? MenuCameraPos.y
                : CameraOffset.y + (jetFlying
                    ? Mathf.Clamp(playerPos.y, 0f, 4.6f) * 0.52f
                    : Mathf.Clamp(playerPos.y, 0f, 2.2f) * 0.22f);
            float targetZ = menu ? MenuCameraPos.z
                : CameraOffset.z - (jetFlying ? 1.7f : hoverboarding ? 0.7f : 0f);
            _cameraY = Damp(_cameraY, targetY, 5.5f, dt);
            _cameraZ = Damp(_cameraZ, targetZ, 3.5f, dt);

            // --- Ressort d'enfoncement (atterrissage / crash) ---
            // dt borné : l'Euler explicite explose à bas FPS (caméra perdue).
            float springDt = Mathf.Min(dt, 0.033f);
            _dipVelocity += (-_dip * 95f - _dipVelocity * 13f) * springDt;
            _dipVelocity = Mathf.Clamp(_dipVelocity, -6f, 6f);
            _dip = Mathf.Clamp(_dip + _dipVelocity * springDt, -0.35f, 0.35f);

            // --- Shake décroissant, fréquences non harmoniques ---
            float shakeX = 0f, shakeY = 0f;
            if (_shakeTime > 0f)
            {
                _shakeTime -= dt;
                float amp = _shakeAmplitude * Mathf.Clamp01(_shakeTime / _shakeDuration);
                float t = Time.time;
                shakeX = Mathf.Sin(t * 71f) * amp;
                shakeY = Mathf.Sin(t * 83f + 1.7f) * amp;
            }

            // Passe premium 1.2.0 : le poursuivant et les effets pilotent
            // recul/hauteur/FOV/roll/aberration (remplace les anciennes
            // constantes threat*0.9 / threat*0.35, sans double comptage).
            // SetDangerPulse(menace) est appelé par ChaserController.
            WirePowerUpEvents(); // filet si PowerUpManager recréé
            ChaserController chaser = menu ? null : ChaserController.Instance;
            EffectsManager fx = EffectsManager.Instance;
            Vector3 fxShake = fx != null ? fx.ShakeOffset : Vector3.zero;
            float dollyBack = chaser != null ? chaser.RecommendedDollyBack : 0f;
            float heightOffset = chaser != null ? chaser.RecommendedHeightOffset : 0f;
            _camera.transform.position = new Vector3(
                _cameraX + shakeX + fxShake.x,
                _cameraY + _dip + shakeY + fxShake.y + heightOffset,
                _cameraZ - dollyBack);

            // --- Point visé lissé (anticipe légèrement le saut) ---
            Vector3 lookTarget = menu
                ? MenuLookPos
                : new Vector3(_cameraX * 0.8f,
                    CameraLookOffset.y + (jetFlying
                        ? Mathf.Clamp(playerPos.y, 0f, 4.6f) * 0.62f
                        : Mathf.Clamp(playerPos.y, 0f, 2.2f) * 0.35f),
                    CameraLookOffset.z);
            float lookBlend = 1f - Mathf.Exp(-7f * dt);
            _lookPoint = Vector3.Lerp(_lookPoint, lookTarget, lookBlend);
            _camera.transform.LookAt(_lookPoint);

            // --- Roll : la caméra penche dans le changement de voie ---
            float targetRoll = menu ? 0f
                : Mathf.Clamp(-_laneVelocity * 0.65f, -MaxRollDegrees, MaxRollDegrees)
                  + (chaser != null ? chaser.RecommendedRollDegrees : 0f)
                  + (fx != null ? fx.ShakeRollDegrees : 0f);
            _roll = Damp(_roll, targetRoll, 8f, dt);
            if (Mathf.Abs(_roll) > 0.001f)
                _camera.transform.rotation *= Quaternion.Euler(0f, 0f, _roll);

            // --- FOV piloté par la vitesse réelle du défilement ---
            TrackDefinition track = GameCatalog.Track(_game.CurrentTrack);
            float speed = menu ? 0f : _game.EffectiveSpeed;
            float speed01 = Mathf.Clamp01(
                (speed - track.BaseSpeed) / (track.MaxSpeed * 1.4f - track.BaseSpeed));
            _speed01 = Damp(_speed01, speed01, 1.6f, dt);
            _fovPulse = Damp(_fovPulse, 0f, 5f, dt);
            float targetFov = menu
                ? MenuFov
                : BaseFov + (MaxFov - BaseFov) * (_speed01 * _speed01 * (3f - 2f * _speed01))
                  + _fovPulse
                  + (chaser != null ? chaser.RecommendedFovOffset : 0f)
                  + (fx != null ? fx.FovOffset : 0f);
            _fov = Damp(_fov, targetFov, 2.4f, dt);
            _camera.fieldOfView = _fov;

            // --- Aberration chromatique liée à la vitesse ---
            if (_chroma != null)
                _chroma.intensity.value = 0.05f + 0.13f * _speed01
                    + (fx != null ? fx.DangerPulse01 * 0.12f : 0f);

            // --- Le ciel et le fill suivent la caméra (parallaxe nulle) ---
            if (_sky != null)
                _sky.position = new Vector3(_cameraX * 0.85f, 0f, _cameraZ);
            if (_fill != null)
                _fill.transform.position = new Vector3(_cameraX, 3.1f, -3.4f);

            // --- Scintillement lent des étoiles (1 matériau) ---
            if (_starMaterial != null)
            {
                float twinkle = 1.22f + Mathf.Sin(Time.time * 1.7f) * 0.13f;
                _starMaterial.SetColor(_starColorProperty,
                    new Color(twinkle, twinkle, twinkle, 1f));
            }
        }
    }
}
