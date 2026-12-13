using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Point d'entrée unique du jeu (scènes Bootstrap / MainMenu / Gameplay).
    /// Crée caméra, éclairage, managers et UI au runtime, assigne les
    /// références du GameManager puis l'initialise. Le jeu fonctionne donc
    /// même si les scènes sont minimales : un seul GameObject avec ce
    /// composant suffit. Priorité produit : Niko + Royaume de glace.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Caméra de course")]
        public Vector3 CameraOffset = new Vector3(0f, 5.2f, -7.5f);
        public Vector3 CameraLookOffset = new Vector3(0f, 1.4f, 6f);
        public float CameraFollowDamping = 4.5f;

        private GameManager _game;
        private Camera _camera;
        private Light _sun;
        private float _cameraX;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            SaveManager.Load();
            BuildCameraAndLights();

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

            _game.OnStateChanged += OnStateChanged;
            _game.UI.Initialize(_game);
            _game.Initialize();
            ApplyTrackAtmosphere(_game.CurrentTrack);
        }

        private void BuildCameraAndLights()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            _camera = camGo.AddComponent<Camera>();
            _camera.fieldOfView = 60f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 140f;
            _camera.clearFlags = CameraClearFlags.SolidColor; // sinon skybox par défaut écrase la couleur de nuit
            _camera.backgroundColor = DesignSystem.MidnightNavy;
            camGo.transform.position = CameraOffset;
            camGo.transform.LookAt(CameraLookOffset);
            camGo.AddComponent<AudioListener>();

            var sunGo = new GameObject("Directional Light");
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.intensity = 1.25f;
            _sun.color = new Color(1f, 0.92f, 0.82f);
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.55f;
            sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.58f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.38f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.20f, 0.30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 38f;
            RenderSettings.fogEndDistance = 105f;
        }

        /// <summary>Atmosphère URP par circuit : ciel, brouillard, soleil.</summary>
        public void ApplyTrackAtmosphere(TrackId trackId)
        {
            var track = GameCatalog.Track(trackId);
            if (_camera != null) _camera.backgroundColor = track.SkyColor;
            RenderSettings.fogColor = track.FogColor;
            if (_sun != null) _sun.color = track.SunColor;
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

        private void LateUpdate()
        {
            if (_camera == null || _game == null || _game.Player == null) return;
            float targetX = _game.Player.transform.position.x * 0.55f;
            _cameraX = Mathf.Lerp(_cameraX, targetX,
                1f - Mathf.Exp(-CameraFollowDamping * Time.deltaTime));
            bool menu = _game.State == GameState.Home || _game.State == GameState.CharacterSelect
                        || _game.State == GameState.Shop || _game.State == GameState.GameOver
                        || _game.State == GameState.Boot;
            var pos = menu ? new Vector3(0f, 2.6f, -6.2f) : CameraOffset;
            pos.x += _cameraX;
            _camera.transform.position = pos;
            var look = menu ? new Vector3(0f, 1.15f, 0f) : CameraLookOffset;
            look.x += _cameraX * 0.8f;
            _camera.transform.LookAt(look);
        }
    }
}
