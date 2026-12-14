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
    ///  - Post-traitement URP créé par code : Bloom sélectif
    ///    (guirlandes/étoiles), Vignette, contraste/saturation,
    ///    Tonemapping ACES, LiftGammaGain (ombres froides, hautes
    ///    lumières chaudes), balance des blancs, aberration
    ///    chromatique subtile qui monte avec la vitesse.
    ///  - Lune dorée chaude en lumière principale BASSE et latérale
    ///    (modelé + longues ombres), ambiance trilight CONTENUE,
    ///    brouillard atmosphérique assombri, rim light cyan derrière
    ///    le héros + fill chaud près de la caméra (aucune ombre
    ///    additionnelle).
    /// REFONTE 3.1 (retour Mustapha : 3.0.0 « trop ancienne ») : le
    /// diagnostic des captures Redmi est un éclairage PLAT — ambiance
    /// trilight si forte qu'elle effaçait le modelé du soleil, ombres
    /// à 62 % quasi invisibles, fill qui délavant le héros, fog clair
    /// qui voilait le fond, bloom à seuil bas qui lavait l'image.
    /// Correction : ratio clé/ambiance cinématographique (soleil
    /// renforcé, ambiance divisée ~2, ombres franches), profondeur
    /// atmosphérique sombre, étalonnage split-tone chaud/froid.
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

        /// <summary>
        /// Cadrage présentation 3.1 par écran et par format : le héros
        /// entier tient dans la fenêtre libre de l'UI (sélection : entre
        /// bulle signature et indice de rotation ; accueil : entre
        /// pastille record et chip héros, layouts UIManager). Sur écran
        /// court (1080x1920 / 720x1280, aspect 1,78) la fenêtre est plus
        /// basse : caméra reculée et point visé abaissé (héros remonté
        /// dans le cadre). Sur écran long (1080x2400, aspect 2,22),
        /// cadrage plus proche, héros en grand. Interpolation continue
        /// entre les deux ; la caméra de course n'est pas concernée.
        /// </summary>
        private void MenuFraming(out float cameraY, out float cameraZ, out float lookY)
        {
            // Portrait : aspect = hauteur/largeur (1,78 court -> 2,22 long).
            // L'ancien width/height clampait t à 1 : cadrage écran court
            // partout, héros plus petit sur Redmi (revue visuelle P0-1).
            float aspect = Screen.width > 0
                ? (float)Screen.height / Screen.width : 1.78f;
            float t = Mathf.Clamp01((2.22f - aspect) / (2.22f - 1.78f));
            // Écrans plus courts que 16:9 (tablette portrait, pliable
            // ouvert ~1,33) : t sature à 1, on recule encore pour
            // garder les marges tête/pieds au lieu de rogner le héros.
            float shortExtra = Mathf.Clamp(1.78f - aspect, 0f, 0.55f) * 1.35f;
            switch (_game != null ? _game.State : GameState.Home)
            {
                case GameState.CharacterSelect:
                    cameraY = 2.55f;
                    cameraZ = Mathf.Lerp(-5.9f, -6.9f, t) - shortExtra;
                    lookY = Mathf.Lerp(0.86f, 0.74f, t);
                    break;
                case GameState.Home:
                case GameState.Boot:
                // Boutique/game over : même fenêtre libre que l'accueil.
                // Avant, ils retombaient sur le cadrage fixe -6,2 sans
                // correction d'aspect ni marge pieds (P0-1 résiduel).
                case GameState.Shop:
                case GameState.GameOver:
                    cameraY = 2.6f;
                    // Recul +0,3 : marge garantie sous les pieds (rebond
                    // inclus) au-dessus du chip héros, formats court/long.
                    cameraZ = Mathf.Lerp(-6.85f, -7.85f, t) - shortExtra;
                    lookY = 1.0f;
                    break;
                default:
                    cameraY = MenuCameraPos.y;
                    cameraZ = MenuCameraPos.z;
                    lookY = MenuLookPos.y;
                    break;
            }
        }
        private static readonly Color GoldenMoon = new Color(1f, 0.80f, 0.55f);
        private static readonly Color RimColor = new Color(0.42f, 0.72f, 1f);
        private static readonly Color FillColor = new Color(1f, 0.70f, 0.42f);

        private GameManager _game;
        private Camera _camera;
        private Light _sun;
        private Light _rim;
        private Light _fill;
        private float _dayFactor;
        private GameObject _moon;
        private GameObject _moonGlow;
        private Material _moonMaterial;
        private Material _moonGlowMaterial;
        private Transform _sky;
        private GameObject _aurora;
        private Material _auroraMaterial;
        private Material _auroraMaterial2;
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
            // AdMob réel 3.1 : UMP (RGPD) puis SDK puis préchargement de
            // la pub récompensée volontaire. Sans effet hors mobile ;
            // repli simulation TEST étiquetée si indisponible.
            RewardedAdService.EnsureAdMobInitialized();

            if (UseTunedFraming)
            {
                CameraOffset = new Vector3(0f, 4.35f, -5.9f);
                CameraLookOffset = new Vector3(0f, 1.35f, 4.6f);
            }

            SaveManager.Load();
            // Expiration abonnement : retirer les clés unlock premium si
            // le droit a expiré pendant l'absence (revue P0-1). Accéder
            // d'abord à Subscriptions crée le service (le getter
            // réconcilie) ; ReconcilePremiumGrants seul était un no-op
            // tant que le service n'existait pas.
            _ = AdminStore.Subscriptions;
            AdminStore.ReconcilePremiumGrants();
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
            // 3.1 : soleil bas et latéral (42°/-48°) = modelé franc,
            // ombres longues lisibles sur la piste, héros détaché du sol.
            _sun.intensity = 1.62f;
            _sun.color = GoldenMoon;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.84f;
            _sun.shadowBias = 0.02f;
            _sun.shadowNormalBias = 0.35f;
            _sun.transform.rotation = Quaternion.Euler(42f, -48f, 0f);
            RenderSettings.sun = _sun;
            // Budget lumières additionnelles URP = 3/objet : soleil
            // (principal) + rim + fill = 2 additionnelles en course/
            // accueil. En sélection, l'UI éteint rim+fill et allume
            // clé+rim portrait (2). Les portraits HeroPortraitProvider
            // vivent sur le layer 31 avec leur propre trio : exclure
            // ce layer des lumières de scène, sinon soleil/rim/fill
            // s'y ajoutent et la limite de 3 en éjecte une au hasard.
            // V4 : le layer aperçu 30 (HeroPreviewRig/CircuitPreviewRig)
            // a aussi son trio dédié — même exclusion que le portrait 31.
            const int portraitLayerMask = (1 << 31) | (1 << HeroPreviewRig.PreviewLayer);
            _sun.cullingMask &= ~portraitLayerMask;

            // Rim cyan depuis l'horizon (derrière le héros) : détache la
            // silhouette du fond bleu nuit. Sans ombres, coût faible.
            var rimGo = new GameObject("Rim Light");
            var rim = rimGo.AddComponent<Light>();
            _rim = rim;
            rim.type = LightType.Directional;
            rim.color = RimColor;
            rim.intensity = 0.90f;
            rim.shadows = LightShadows.None;
            rim.cullingMask &= ~((1 << 31) | (1 << HeroPreviewRig.PreviewLayer));
            rimGo.transform.rotation = Quaternion.Euler(13f, 162f, 0f);

            // Fill chaud près de la caméra (lanterne) : visage en menu,
            // dos du héros et neige du premier plan en course. Suit la
            // caméra en X (voir LateUpdate). Portée courte, sans ombres.
            var fillGo = new GameObject("Hero Fill Light");
            _fill = fillGo.AddComponent<Light>();
            _fill.type = LightType.Point;
            _fill.color = FillColor;
            // 3.1 : fill contenu (4,2 -> 2,4, portée 11 -> 8) : il
            // délavant le visage/dos du héros et écrasait le modelé.
            _fill.intensity = 2.4f;
            _fill.range = 8f;
            _fill.shadows = LightShadows.None;
            _fill.cullingMask &= ~((1 << 31) | (1 << HeroPreviewRig.PreviewLayer));
            fillGo.transform.position = new Vector3(0f, 3.1f, -3.4f);

            // Ambiance nuit bleue trilight (retintée par circuit ensuite).
            // 3.1 : ambiance divisée ~2 et écart ciel/sol creusé — le
            // soleil redevient la source qui sculpte les volumes.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.24f, 0.46f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.14f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.045f, 0.06f, 0.12f);
            RenderSettings.reflectionIntensity = 1.05f;

            // Brouillard atmosphérique : la piste se perd dans la nuit,
            // les guirlandes lointaines deviennent des halos.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // 3.1 : début reculé (premier plan net et contrasté), fin
            // repoussée (couches de profondeur lisibles plus loin).
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 108f;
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

            // Bloom SÉLECTIF (3.1) : seuil relevé (0,72 -> 0,88) pour
            // que seules les vraies sources (guirlandes, étoiles, or)
            // rayonnent — avant, tout le premier plan bavait en halo
            // laiteux. Intensité/scatter relevés pour un halo ample.
            var bloom = _runtimeProfile.Add<Bloom>(true);
            bloom.threshold.Override(0.88f);
            bloom.intensity.Override(0.62f);
            bloom.scatter.Override(0.70f);
            bloom.tint.Override(new Color(1f, 0.95f, 0.88f));
            bloom.highQualityFiltering.Override(false); // perf mobile

            var vignette = _runtimeProfile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.02f, 0.035f, 0.10f));
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.45f);
            vignette.rounded.Override(true);

            var colors = _runtimeProfile.Add<ColorAdjustments>(true);
            // Exposition relevée : compense l'ambiance contenue 3.1,
            // le héros reste lumineux, les ombres deviennent profondes.
            colors.postExposure.Override(0.12f);
            colors.contrast.Override(23f);
            colors.saturation.Override(21f);
            colors.hueShift.Override(0f);

            // ACES : hautes lumières filmiques, la neige ne brûle plus.
            var tonemapping = _runtimeProfile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            // Split-tone cinématographique (3.1) : ombres froides
            // bleues légèrement écrasées, tons moyens neutres chauds,
            // hautes lumières dorées — la signature « nuit de Noël »
            // des films d'animation premium, en un seul passage LUT.
            var liftGammaGain = _runtimeProfile.Add<LiftGammaGain>(true);
            liftGammaGain.lift.Override(new Vector4(0.88f, 0.96f, 1.12f, -0.018f));
            liftGammaGain.gamma.Override(new Vector4(1.02f, 1.0f, 0.98f, 0.015f));
            liftGammaGain.gain.Override(new Vector4(1.05f, 1.0f, 0.93f, 0.02f));

            // Nuit à peine froide (3.1 : -12 -> -6, la dominante
            // turquoise des captures 3.0.0 venait aussi de là).
            var whiteBalance = _runtimeProfile.Add<WhiteBalance>(true);
            whiteBalance.temperature.Override(-6f);
            whiteBalance.tint.Override(1f);

            // Aberration chromatique quasi invisible au repos, monte avec
            // la vitesse (pilotée en LateUpdate, sans allocation).
            _chroma = _runtimeProfile.Add<ChromaticAberration>(true);
            _chroma.intensity.Override(0.02f);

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
        private void TintSkyDome(Color sky, Color fog, Color ground, float day)
        {
            if (_domeMesh == null || _domeColors == null) return;
            Vector3[] vertices = _domeMesh.vertices;
            // Jour : zénith bleu franc (avant : assombri à 74 % même en
            // plein désert/île, le ciel restait nocturne au-dessus
            // d'un sol diurne). Nuit : nuit profonde inchangée.
            Color zenith = Color.Lerp(sky, Color.black,
                Mathf.Lerp(0.74f, 0.06f, day));
            Color horizon = Color.Lerp(fog, sky, 0.60f);
            // Bande de lueur chaude juste au-dessus de l'horizon
            // (3.1) : le fond de piste baigne dans une lumière de
            // crépuscule, les silhouettes se découpent dessus.
            Color glowBand = Color.Lerp(horizon, GoldenMoon,
                Mathf.Lerp(0.34f, 0.12f, day));
            Color below = Color.Lerp(ground, Color.black,
                Mathf.Lerp(0.62f, 0.25f, day));
            for (int i = 0; i < vertices.Length; i++)
            {
                float h = vertices[i].y / 115f; // -1..1
                Color c;
                if (h >= 0f)
                {
                    c = Color.Lerp(horizon, zenith,
                        Mathf.Pow(Mathf.Clamp01(h * 1.45f), 0.58f));
                    float band = Mathf.Exp(-Mathf.Pow((h - 0.045f) / 0.075f, 2f));
                    c = Color.Lerp(c, glowBand, band * 0.55f);
                }
                else
                {
                    c = Color.Lerp(horizon, below, Mathf.Clamp01(-h * 3f));
                }
                c.a = 1f;
                _domeColors[i] = c;
            }
            _domeMesh.colors32 = _domeColors;
        }

        private void BuildStars(Shader shader)
        {
            const int count = 680;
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
                float azimuth = Mathf.Lerp(-0.85f, 0.85f, (float)rng.NextDouble());
                float elevation = 0.03f + Mathf.Pow((float)rng.NextDouble(), 0.7f) * 0.85f;
                var dir = new Vector3(
                    Mathf.Sin(azimuth) * Mathf.Cos(elevation),
                    Mathf.Sin(elevation),
                    Mathf.Cos(azimuth) * Mathf.Cos(elevation));
                Vector3 center = dir * radius;
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                Vector3 up = Vector3.Cross(dir, right);
                float size = 0.11f + Mathf.Pow((float)rng.NextDouble(), 2.6f) * 0.52f;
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
            _moonGlow = glowGo;
            glowGo.transform.SetParent(_sky, false);
            glowGo.transform.localPosition = center;
            glowGo.transform.localScale = new Vector3(20f, 20f, 1f);
            glowGo.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var glowRenderer = glowGo.AddComponent<MeshRenderer>();
            Material glowMat = SkyMaterial(shader, new Color(1f, 0.88f, 0.66f, 0.27f), 1090);
            if (glowMat.HasProperty("_MainTex")) glowMat.SetTexture("_MainTex", RadialTexture());
            _moonGlowMaterial = glowMat;
            glowRenderer.sharedMaterial = glowMat;
            glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
            glowRenderer.receiveShadows = false;

            // Disque lunaire doré, assez lumineux pour un halo de bloom.
            var moonGo = new GameObject("Moon");
            _moon = moonGo;
            moonGo.transform.SetParent(_sky, false);
            moonGo.transform.localPosition = center;
            moonGo.transform.localScale = new Vector3(8f, 8f, 1f);
            moonGo.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var moonRenderer = moonGo.AddComponent<MeshRenderer>();
            Material moonMat = SkyMaterial(shader, new Color(1.55f, 1.34f, 1.02f, 1f), 1100);
            if (moonMat.HasProperty("_MainTex")) moonMat.SetTexture("_MainTex", MoonTexture());
            _moonMaterial = moonMat;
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
            Material mat = SkyMaterial(shader, new Color(0.25f, 0.95f, 0.72f, 0.15f), 1080);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", AuroraTexture());
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _auroraMaterial = mat;

            // Second voile (3.1) : plus haut, plus pâle, déphasé — la
            // parallaxe entre les deux nappes donne le volume, et
            // l'offset UV animé (LateUpdate) les fait onduler lentement.
            var veil = new GameObject("AuroraVeil");
            veil.transform.SetParent(_aurora.transform, false);
            veil.transform.localPosition = new Vector3(0.06f, 0.34f, 0.01f);
            veil.transform.localRotation = Quaternion.Euler(0f, 0f, 4f);
            veil.transform.localScale = new Vector3(1.12f, 0.72f, 1f);
            veil.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var veilRenderer = veil.AddComponent<MeshRenderer>();
            Material veilMat = SkyMaterial(shader,
                new Color(0.45f, 0.75f, 1f, 0.09f), 1079);
            if (veilMat.HasProperty("_MainTex"))
                veilMat.SetTexture("_MainTex", AuroraTexture());
            veilRenderer.sharedMaterial = veilMat;
            veilRenderer.shadowCastingMode = ShadowCastingMode.Off;
            veilRenderer.receiveShadows = false;
            _auroraMaterial2 = veilMat;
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

        private static Texture2D _moonTexture;
        /// <summary>Disque lunaire texturé (3.1) : mers/cratères en
        /// bruit doux + terminateur ombré sur le bord gauche — la lune
        /// cesse d'être un rond blanc de dessin animé basique.</summary>
        private static Texture2D MoonTexture()
        {
            if (_moonTexture != null) return _moonTexture;
            const int size = 256;
            var pixels = new Color32[size * size];
            var rng = new System.Random(20261214);
            // Cratères déterministes : (x, y, rayon, profondeur).
            float[,] craters = new float[26, 4];
            for (int i = 0; i < 26; i++)
            {
                craters[i, 0] = (float)(rng.NextDouble() * 1.3 - 0.65);
                craters[i, 1] = (float)(rng.NextDouble() * 1.3 - 0.65);
                craters[i, 2] = 0.05f + (float)rng.NextDouble() * 0.13f;
                craters[i, 3] = 0.10f + (float)rng.NextDouble() * 0.20f;
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((1f - d) * 24f);
                float shade = 1f;
                // Terminateur : bord gauche dans l'ombre douce.
                shade *= 0.72f + 0.28f * Mathf.Clamp01((dx + 1f) * 0.62f);
                // Assombrissement du limbe.
                shade *= 1f - 0.22f * Mathf.Pow(Mathf.Clamp01(d), 3f);
                for (int i = 0; i < 26; i++)
                {
                    float cx = dx - craters[i, 0];
                    float cy = dy - craters[i, 1];
                    float cd = Mathf.Sqrt(cx * cx + cy * cy) / craters[i, 2];
                    if (cd < 1.4f)
                    {
                        float bowl = Mathf.Exp(-cd * cd * 2.2f);
                        float rim = Mathf.Exp(-Mathf.Pow(cd - 1f, 2f) * 14f);
                        shade -= bowl * craters[i, 3];
                        shade += rim * craters[i, 3] * 0.55f;
                    }
                }
                byte g = (byte)Mathf.RoundToInt(
                    Mathf.Clamp01(shade) * 255f);
                pixels[y * size + x] = new Color32(g, g, g,
                    (byte)Mathf.RoundToInt(alpha * 255f));
            }
            _moonTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "MoonDisc", hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            _moonTexture.SetPixels32(pixels);
            _moonTexture.Apply(true, true);
            return _moonTexture;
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
        private void BuildReflectionCube(Color sky, Color fog, Color ground,
            float day)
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
            Color zenith = Color.Lerp(sky, Color.black,
                Mathf.Lerp(0.2f, 0.0f, day));
            Color horizon = Color.Lerp(fog, GoldenMoon,
                Mathf.Lerp(0.18f, 0.05f, day)); // lueur chaude
            Color below = Color.Lerp(ground, fog, 0.45f);
            var pixels = new Color[size * size];
            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };
            // Direction de la lune dorée (alignée sur le soleil 42°/-48°) :
            // 3.1, les reflets métal/glace gagnent un point chaud
            // directionnel au lieu de bandes horizontales uniformes.
            Vector3 moonDir = Quaternion.Euler(42f, -48f, 0f) *
                              new Vector3(0f, 0f, -1f);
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
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)(size - 1) * 2f - 1f;
                        float w = v * 2f - 1f;
                        Vector3 dir;
                        switch (face)
                        {
                            case CubemapFace.PositiveX: dir = new Vector3(1f, w, -u); break;
                            case CubemapFace.NegativeX: dir = new Vector3(-1f, w, u); break;
                            case CubemapFace.PositiveY: dir = new Vector3(u, 1f, w); break;
                            case CubemapFace.NegativeY: dir = new Vector3(u, -1f, -w); break;
                            case CubemapFace.PositiveZ: dir = new Vector3(u, w, 1f); break;
                            default: dir = new Vector3(-u, w, -1f); break;
                        }
                        dir.Normalize();
                        float glow = Mathf.Pow(
                            Mathf.Max(0f, Vector3.Dot(dir, moonDir)), 18f);
                        Color px = c + GoldenMoon *
                            (glow * Mathf.Lerp(1.6f, 2.2f, day));
                        px.a = 1f;
                        pixels[y * size + x] = px;
                    }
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

            // Jour/nuit par circuit (revue visuelle P1) : Désert doré et
            // Île tropicale sont diurnes (DayFactor 1), Jungle/Montagnes
            // en demi-jour. Sans ce paramètre, l'atmosphère nuit 3.1
            // (ambiance divisée, brouillard assombri, lune dorée)
            // rendait ces circuits comme des nuits.
            float day = Mathf.Clamp01(track.DayFactor);
            _dayFactor = day;

            // Brouillard de profondeur (3.1) : assombri la nuit, clair
            // et lumineux le jour (perspective atmosphérique diurne).
            Color fog = Scale(
                Color.Lerp(track.FogColor, track.SkyColor, 0.32f),
                Mathf.Lerp(0.82f, 1.05f, day));
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = Mathf.Lerp(30f, 42f, day);
            RenderSettings.fogEndDistance = Mathf.Lerp(108f, 135f, day);

            if (_sun != null)
            {
                _sun.color = Color.Lerp(
                    Color.Lerp(track.SunColor, GoldenMoon, 0.30f),
                    track.SunColor, day);
                _sun.intensity = Mathf.Lerp(1.62f, 2.35f, day);
                _sun.shadowStrength = Mathf.Lerp(0.84f, 0.62f, day);
                // Soleil plus haut le jour (ombres courtes diurnes),
                // lune basse la nuit (longues ombres cinématographiques).
                _sun.transform.rotation = Quaternion.Euler(
                    Mathf.Lerp(42f, 58f, day), -48f, 0f);
            }
            // Rim cyan nocturne et fill lanterne : atténués le jour,
            // où le ciel clair fait le remplissage (sinon teinte nuit
            // sur désert/île/jungle/montagnes).
            if (_rim != null) _rim.intensity = Mathf.Lerp(0.90f, 0.28f, day);
            if (_fill != null) _fill.intensity = Mathf.Lerp(2.4f, 0.9f, day);

            // Ambiance : contenue la nuit (modelé par soleil/rim),
            // franche le jour (ciel clair qui remplit les ombres).
            RenderSettings.ambientSkyColor = Scale(
                Color.Lerp(track.SkyColor, new Color(0.42f, 0.56f, 0.92f), 0.62f),
                Mathf.Lerp(0.58f, 1.15f, day));
            RenderSettings.ambientEquatorColor = Scale(
                Color.Lerp(fog, track.SkyColor, 0.4f),
                Mathf.Lerp(0.46f, 0.85f, day));
            RenderSettings.ambientGroundColor = Scale(fog,
                Mathf.Lerp(0.20f, 0.55f, day));

            // Étoiles éteintes le jour (aurore déjà réservée à la glace).
            // Le scintillement LateUpdate multiplie par (1-jour) : avant,
            // il réécrivait 1,22 chaque frame et les étoiles restaient
            // visibles en plein jour malgré ce réglage.
            if (_starMaterial != null)
            {
                float star = Mathf.Lerp(1.45f, 0f, day);
                _starMaterial.SetColor(_starColorProperty,
                    new Color(star, star, star, 1f));
            }
            // Lune + halo masqués le jour (désert/île), fondus en
            // demi-jour (jungle 0,55 / montagnes 0,45 : lune pâle).
            float moonT = Mathf.Clamp01((day - 0.35f) / 0.5f);
            float moonFade = 1f - moonT * moonT * (3f - 2f * moonT);
            if (_moon != null) _moon.SetActive(moonFade > 0.01f);
            if (_moonGlow != null) _moonGlow.SetActive(moonFade > 0.01f);
            if (_moonMaterial != null)
            {
                Color mc = new Color(1.55f, 1.34f, 1.02f, 1f) * moonFade;
                mc.a = moonFade;
                if (_moonMaterial.HasProperty("_Color"))
                    _moonMaterial.SetColor("_Color", mc);
                if (_moonMaterial.HasProperty("_BaseColor"))
                    _moonMaterial.SetColor("_BaseColor", mc);
            }
            if (_moonGlowMaterial != null)
            {
                Color gc = new Color(1f, 0.88f, 0.66f, 0.27f * moonFade);
                if (_moonGlowMaterial.HasProperty("_Color"))
                    _moonGlowMaterial.SetColor("_Color", gc);
                if (_moonGlowMaterial.HasProperty("_BaseColor"))
                    _moonGlowMaterial.SetColor("_BaseColor", gc);
            }

            if (_atmosphereTrack != (int)trackId)
            {
                _atmosphereTrack = (int)trackId;
                TintSkyDome(track.SkyColor, fog, track.GroundColor, day);
                BuildReflectionCube(track.SkyColor, fog,
                    track.GroundColor, day);
                if (_aurora != null)
                    _aurora.SetActive(trackId == TrackId.IceKingdom);
            }
            ApplyAmbientSnowWeather();
        }

        /// <summary>
        /// Neige ambiante globale pilotée par le profil météo du circuit
        /// À LA DISTANCE COURANTE (GetTrackWeatherAt : neige occasionnelle
        /// du village par périodes, V4) et le budget particules
        /// adaptatif. EffectsManager réactive sa neige dans son Update :
        /// on ré-applique donc chaque frame en LateUpdate (3 débits,
        /// coût négligeable ; contournement documenté, à retirer quand
        /// EffectsManager lira lui-même le profil météo — équipe V2.0).
        /// </summary>
        private void ApplyAmbientSnowWeather()
        {
            var effects = EffectsManager.Instance;
            if (effects == null || _game == null) return;
            WeatherProfile weather = EnvironmentZones.GetTrackWeatherAt(
                _game.CurrentTrack, _game.Distance);
            // Garde stricte V4 (défense en profondeur) : même si un profil
            // Snow arrivait ici hors glace/village, aucune neige globale.
            if (!CircuitCatalog.SnowAllowed(_game.CurrentTrack))
                weather.Precipitation = PrecipitationType.None;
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
            float menuCameraY, menuCameraZ, menuLookY;
            MenuFraming(out menuCameraY, out menuCameraZ, out menuLookY);
            float targetY = menu ? menuCameraY
                : CameraOffset.y + (jetFlying
                    ? Mathf.Clamp(playerPos.y, 0f, 4.6f) * 0.52f
                    : Mathf.Clamp(playerPos.y, 0f, 2.2f) * 0.22f);
            float targetZ = menu ? menuCameraZ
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
                ? new Vector3(0f, menuLookY, 0f)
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
                _chroma.intensity.value = 0.02f + 0.13f * _speed01
                    + (fx != null ? fx.DangerPulse01 * 0.12f : 0f);

            // --- Le ciel et le fill suivent la caméra (parallaxe nulle) ---
            if (_sky != null)
                _sky.position = new Vector3(_cameraX * 0.85f, 0f, _cameraZ);
            if (_fill != null)
                _fill.transform.position = new Vector3(_cameraX, 3.1f, -3.4f);

            // --- Ondulation lente des aurores (offset UV, 2 matériaux) ---
            if (_auroraMaterial != null && _aurora != null && _aurora.activeSelf)
            {
                float t = Time.time;
                _auroraMaterial.mainTextureOffset =
                    new Vector2(Mathf.Sin(t * 0.05f) * 0.06f, 0f);
                if (_auroraMaterial2 != null)
                    _auroraMaterial2.mainTextureOffset =
                        new Vector2(0.35f + Mathf.Sin(t * 0.037f + 1.7f) * 0.08f, 0f);
            }

            // --- Scintillement lent des étoiles (1 matériau) ---
            if (_starMaterial != null)
            {
                float twinkle = (1.22f + Mathf.Sin(Time.time * 1.7f) * 0.13f)
                                * (1f - _dayFactor);
                _starMaterial.SetColor(_starColorProperty,
                    new Color(twinkle, twinkle, twinkle, 1f));
            }
        }
    }
}
