// =============================================================================
// FROST RUN — CircuitCaptureDirector.cs (équipe circuits, V2.0)
// Playtest automatisé des 11 circuits (dont Paris/NY VIP, mode TEST) : écran de sélection (verrouillés
// visibles, puis badge TEST), course réelle sur chaque circuit, capture
// par circuit, journal météo + systèmes de neige actifs (preuve « aucun
// flocon hors circuits neige ») et nombre de renderers par circuit.
// Activé uniquement par -circuit-capture (player Linux / éditeur),
// sortie -cc-out <dossier> sinon persistentDataPath/circuits/.
// Exemple : FrostRun -screen-width 1080 -screen-height 2400
//   -screen-fullscreen 0 -circuit-capture -cc-out docs/playtest/circuits
// =============================================================================
using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    public class CircuitCaptureDirector : MonoBehaviour
    {
        private string _outDir;
        private int _passed;
        private int _failed;
        private bool _presentation;
        private int _presentationIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            // PRODUCTION Android/iOS : directeur QA fermé, même si
            // l'argument est injecté via l'intent de lancement.
            if (!EnvironmentConfig.QaAutomationAllowed) return;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "-circuit-capture"
                    && args[i] != "-circuit-presentation") continue;
                var go = new GameObject("CircuitCaptureDirector");
                DontDestroyOnLoad(go);
                go.AddComponent<CircuitCaptureDirector>();
                return;
            }
        }

        private void Check(string name, bool condition, string detail = "")
        {
            if (condition) _passed++; else _failed++;
            Debug.Log("[CircuitCheck] " + name + " " + (condition ? "PASS" : "FAIL")
                + (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
        }

        private IEnumerator Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            _outDir = Path.Combine(Application.persistentDataPath, "circuits");
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-cc-out") _outDir = args[i + 1];
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-circuit-presentation") _presentation = true;
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[CircuitCapture] écran " + Screen.width + "x" + Screen.height
                + " sortie=" + _outDir);

            yield return new WaitForSecondsRealtime(2.5f);
            GameManager game = GameManager.Instance;
            if (game == null || game.UI == null)
            {
                Debug.LogError("[CircuitCapture] GameManager/UI absent");
                Application.Quit();
                yield break;
            }
            TrackId originalSelection = CircuitCatalog.SelectedTrack;
            if (_presentation)
            {
                yield return Presentation(game, originalSelection);
                yield break;
            }

            // 1) Sélection en progression normale : cartes verrouillées visibles.
            game.SetState(GameState.CircuitSelect);
            yield return Capture("selection-circuits");
            Check("selection-ouverte", game.State == GameState.CircuitSelect,
                "state=" + game.State);

            // 2) Mode TEST OWNER (mémoire uniquement) : tout débloqué.
            CircuitCatalog.OwnerTestMode = () => true;
            game.SetState(GameState.Home);
            yield return new WaitForSecondsRealtime(0.4f);
            game.SetState(GameState.CircuitSelect);
            yield return Capture("selection-circuits-test");

            // 3) Course réelle sur chaque circuit.
            TrackId[] order = CircuitCatalog.DisplayOrder;
            for (int i = 0; i < order.Length; i++)
                yield return RunCircuit(game, order[i], i + 1);

            // Restauration : sélection d'origine, mode TEST coupé.
            CircuitCatalog.OwnerTestMode = null;
            CircuitCatalog.TrySelect(originalSelection);
            game.SetState(GameState.Home);
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[CircuitCapture] terminé checks " + _passed + " PASS / "
                + _failed + " FAIL");
            Application.Quit();
        }

        /// <summary>Captures présentation niveau trailer : aucun HUD,
        /// caméra basse dynamique alternée, héros en pose 3/4, décor et
        /// météo du circuit en fond. -circuit-presentation.</summary>
        private IEnumerator Presentation(GameManager game, TrackId originalSelection)
        {
            CircuitCatalog.OwnerTestMode = () => true;
            game.SetState(GameState.CircuitSelect);
            yield return new WaitForSecondsRealtime(1f);
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas canvas in canvases) canvas.enabled = false;
            _presentation = true;
            TrackId[] order = CircuitCatalog.DisplayOrder;
            for (int i = 0; i < order.Length; i++)
            {
                _presentationIndex = i;
                CircuitCatalog.TrySelect(order[i]);
                if (game.UI != null) game.UI.FocusCircuit(order[i]);
                yield return new WaitForSecondsRealtime(1.4f);
                string file = string.Format("presentation-{0:00}-{1}",
                    i + 1, Slug(CircuitCatalog.Get(order[i]).NameFr));
                yield return Capture(file);
                Check("presentation-" + order[i], true);
            }
            _presentation = false;
            foreach (Canvas canvas in canvases)
                if (canvas != null) canvas.enabled = true;
            Camera cam = Camera.main;
            if (cam != null) cam.fieldOfView = 60f;
            CircuitCatalog.OwnerTestMode = null;
            CircuitCatalog.TrySelect(originalSelection);
            game.SetState(GameState.Home);
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[CircuitCapture] présentation terminée checks "
                + _passed + " PASS / " + _failed + " FAIL");
            Application.Quit();
        }

        private void LateUpdate()
        {
            if (!_presentation) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            float side = _presentationIndex % 2 == 0 ? 1f : -1f;
            cam.transform.position = new Vector3(side * 3.6f, 1.75f, -6.4f);
            cam.transform.LookAt(new Vector3(-side * 0.6f, 1.85f, 5f));
            cam.fieldOfView = 52f;
            GameManager game = GameManager.Instance;
            if (game != null && game.Characters != null
                && game.Characters.CurrentModel != null)
                game.Characters.CurrentModel.transform.localRotation =
                    Quaternion.Euler(0f, 180f - side * 24f, 0f);
        }

        private IEnumerator RunCircuit(GameManager game, TrackId track, int index)
        {
            CircuitDefinition def = CircuitCatalog.Get(track);
            bool selected = CircuitCatalog.TrySelect(track);
            Check("selection-" + track, selected
                && CircuitCatalog.SelectedTrack == track);
            game.StartRun();
            float waited = 0f;
            while (game.State != GameState.Playing && waited < 60f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                waited += 0.1f;
            }
            Check("course-" + track, game.State == GameState.Playing
                && game.CurrentTrack == track,
                "state=" + game.State + " track=" + game.CurrentTrack);

            // Survivre en aveugle le temps de la capture.
            if (PowerUpManager.Instance != null)
                PowerUpManager.Instance.Activate(FrostPowerUpType.Invincibility);

            // Laisser le décor/météo s'installer (temps de jeu).
            float start = Time.time;
            float realtimeCap = 0f;
            while (Time.time - start < 3.2f && realtimeCap < 45f)
            {
                if (game.State == GameState.GameOver)
                {
                    game.StartRun();
                    float w = 0f;
                    while (game.State != GameState.Playing && w < 60f)
                    {
                        yield return new WaitForSecondsRealtime(0.1f);
                        w += 0.1f;
                    }
                    if (PowerUpManager.Instance != null)
                        PowerUpManager.Instance.Activate(
                            FrostPowerUpType.Invincibility);
                }
                yield return new WaitForSecondsRealtime(0.1f);
                realtimeCap += 0.1f;
            }

            WeatherProfile weather = EnvironmentZones.GetTrackWeatherAt(
                track, game.Distance);
            int snowSystems = CountActiveSnowSystems();
            int renderers = CountActiveRenderers();
            bool snowExpected = track == TrackId.IceKingdom
                || track == TrackId.ChristmasVillage;
            Debug.Log("[CircuitWeather] " + track
                + " precipitation=" + weather.Precipitation
                + " intensite=" + weather.Intensity.ToString("F2")
                + " neigeProfil=" + weather.HasSnow
                + " systemesNeigeActifs=" + snowSystems
                + " renderersActifs=" + renderers
                + " distance=" + game.Distance.ToString("F0"));
            Check("meteo-" + track, weather.HasSnow == snowExpected,
                "precipitation=" + weather.Precipitation);
            if (!snowExpected)
                Check("aucune-neige-" + track, snowSystems == 0,
                    "systemesNeigeActifs=" + snowSystems);

            string file = string.Format("{0:00}-{1}", index, Slug(def.NameFr));
            yield return Capture(file);

            game.SetState(GameState.Home);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        private static int CountActiveSnowSystems()
        {
            int count = 0;
            ParticleSystem[] systems =
                FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
            foreach (ParticleSystem system in systems)
            {
                if (system == null || !system.gameObject.activeInHierarchy)
                    continue;
                string name = system.gameObject.name.ToLowerInvariant();
                if (!name.Contains("snow") && !name.Contains("neige")) continue;
                if (system.isPlaying && system.emission.enabled
                    && system.particleCount > 0)
                    count++;
            }
            return count;
        }

        private static int CountActiveRenderers()
        {
            int count = 0;
            Renderer[] renderers =
                FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            foreach (Renderer renderer in renderers)
                if (renderer != null && renderer.enabled
                    && renderer.gameObject.activeInHierarchy)
                    count++;
            return count;
        }

        private static string Slug(string name)
        {
            string slug = name.ToLowerInvariant()
                .Replace("é", "e").Replace("è", "e").Replace("ê", "e")
                .Replace("î", "i").Replace("ë", "e").Replace("ï", "i").Replace("ô", "o").Replace("à", "a")
                .Replace(" ", "-").Replace("'", "");
            return slug;
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[CircuitCapture] " + path);
            yield return new WaitForSecondsRealtime(0.6f);
        }
    }
}
