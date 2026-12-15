using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Scénario de test automatisé ÉTENDU (passe premium 1.2.0) pour
    /// captures/vidéo RÉELLES. Activé uniquement avec l'argument -playtest
    /// (éditeur ou build). Enchaîne :
    ///  - accueil, sélection portrait des 5 héros (aperçu 3D chacun) ;
    ///  - course individuelle de CHAQUE personnage (environnement de son
    ///    circuit, déplacements gauche/droite, saut, glissade) ;
    ///  - course détaillée : pouvoir signature, trébuchements provoqués,
    ///    poursuivant en rage, capture cinématique, game over ;
    ///  - chaque bonus (7 FrostPowerUpType) activé un par un ;
    ///  - événements forcés : pluie de cadeaux, tempête, train doré,
    ///    attente d'un train arrivant réel (avertissement + capture) ;
    ///  - métriques frame time (moyenne/p95/max, machine de test) et
    ///    nombre de renderers, journalisées en [PlaytestMetrics].
    /// Chaque vérification est journalisée [PlaytestCheck] nom PASS/FAIL.
    /// Captures PNG numérotées dans persistentDataPath/playtest/ :
    /// les frames "frame" servent à monter la vidéo, les captures
    /// nommées servent de preuves docs/playtest/.
    /// </summary>
    public class PlaytestDirector : MonoBehaviour
    {
        private string _outDir;
        private int _frame;
        private int _checksPassed;
        private int _checksFailed;
        private int _incomingWarnings;
        private int _mysteryRewards;
        private readonly List<float> _frameTimesMs = new List<float>(8192);
        private readonly List<float> _metricsFrameTimesMs = new List<float>(4096);
        private bool _metricsWindow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            // PRODUCTION Android/iOS : directeur QA fermé, même si
            // l'argument est injecté via l'intent de lancement.
            if (!EnvironmentConfig.QaAutomationAllowed) return;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-playtest")
                {
                    var go = new GameObject("PlaytestDirector");
                    DontDestroyOnLoad(go);
                    go.AddComponent<PlaytestDirector>();
                    return;
                }
            }
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game != null && game.State == GameState.Playing &&
                _frameTimesMs.Count < 60000)
            {
                _frameTimesMs.Add(Time.unscaledDeltaTime * 1000f);
                if (_metricsWindow)
                    _metricsFrameTimesMs.Add(Time.unscaledDeltaTime * 1000f);
            }
        }

        private void Check(string name, bool condition, string detail = "")
        {
            if (condition) _checksPassed++; else _checksFailed++;
            Debug.Log("[PlaytestCheck] " + name + " " +
                      (condition ? "PASS" : "FAIL") +
                      (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
        }

        private IEnumerator Start()
        {
            _outDir = Path.Combine(Application.persistentDataPath, "playtest");
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[Playtest] Sortie : " + _outDir);
            ObstacleView.OnIncomingWarning += OnIncomingWarning;

            yield return new WaitForSecondsRealtime(2f);
            yield return CaptureNamed("home");
            yield return CaptureBurst(1.2f);

            var game = GameManager.Instance;
            if (game == null)
            {
                Debug.LogError("[Playtest] GameManager absent");
                Quit();
                yield break;
            }
            Check("demarrage-home", game.State == GameState.Home,
                "state=" + game.State);

            // --- Sélection : les 5 héros en aperçu 3D portrait ---
            game.SetState(GameState.CharacterSelect);
            yield return CaptureBurst(1.2f);
            var order = CharacterCatalog.DisplayOrder;
            for (int i = 0; i < order.Length; i++)
            {
                string id = CharacterCatalog.IdString(order[i]);
                if (game.UI != null) game.UI.FocusCharacter(i);
                else if (game.Characters != null)
                    game.Characters.PreviewCharacter(order[i]);
                // Présentation : rotation 52°/s, capturer tôt = de face.
                yield return CaptureBurst(0.45f);
                yield return CaptureNamed("select-" + id);
                yield return CaptureBurst(1.1f);
                string model = game.Characters != null &&
                               game.Characters.CurrentModel != null
                    ? game.Characters.CurrentModel.name : "<aucun>";
                Check("selection-" + id,
                    model.ToLowerInvariant().Contains(id), "modele=" + model);
            }
            if (game.Characters != null) game.Characters.EndPreview();
            game.SetState(GameState.Home);
            yield return CaptureBurst(0.8f);
            yield return CaptureNamed("home2");

            // --- Course individuelle de chaque personnage ---
            for (int i = 0; i < order.Length; i++)
                yield return RunHero(game, order[i]);

            // --- Course détaillée Niko : poursuite, capture, game over ---
            yield return StartPlaying(game, CharacterId.Niko);
            var player = game.Player;
            Check("course-niko-playing", game.State == GameState.Playing,
                "state=" + game.State + " track=" + game.CurrentTrack);
            yield return CaptureNamed("chase-start");
            yield return ExerciseMoves(game, "niko-detail", true);
            yield return CaptureNamed("gameplay");
            yield return Act(game, () => player.TryActivateAbility(), 1.2f);
            yield return CaptureNamed("gameplay-ability");

            // Course fraîche pour la poursuite : compteur d'erreurs à zéro
            // (les collisions naturelles du run détaillé fausseraient la
            // capture), Givre en intro bien visible.
            yield return StartPlaying(game, CharacterId.Niko);
            player = game.Player;
            yield return CaptureBurst(1.2f);
            yield return CaptureNamed("chase-intro");
            float threatBefore = ChaserController.Instance != null
                ? ChaserController.Instance.Threat01 : 0f;
            float maxThreat = threatBefore;
            // Chocs espacés en temps de jeu (grâce 1,35 s, fenêtre
            // d'erreurs 7 s) jusqu'à la capture : absorbe le cas où le
            // bouclier signature de Niko encaisse le premier choc.
            bool captured = false;
            for (int hit = 1; hit <= 5 && !captured; hit++)
            {
                HitOutcome outcome = player.RegisterHit(false, "playtest");
                Debug.Log("[Playtest] Choc " + hit + " -> " + outcome +
                          " state=" + game.State);
                if (outcome == HitOutcome.Fatal)
                    yield return CaptureNamed("capture");
                yield return CaptureBurst(1.0f);
                if (ChaserController.Instance != null)
                    maxThreat = Mathf.Max(maxThreat,
                        ChaserController.Instance.Threat01);
                if (hit == 1) yield return CaptureNamed("chase-close-1");
                if (hit == 2) yield return CaptureNamed("chase");
                if (outcome == HitOutcome.Fatal ||
                    game.State == GameState.GameOver)
                {
                    captured = true;
                }
                else
                {
                    yield return CaptureBurst(0.7f);
                    if (ChaserController.Instance != null)
                        maxThreat = Mathf.Max(maxThreat,
                            ChaserController.Instance.Threat01);
                }
            }
            float rage = ChaserController.Instance != null
                ? ChaserController.Instance.Rage01 : 0f;
            Check("poursuivant-rapprochement",
                maxThreat > 0.35f || rage > 0.3f,
                "threatAvant=" + threatBefore.ToString("F2") +
                " threatMax=" + maxThreat.ToString("F2") +
                " rage=" + rage.ToString("F2"));
            // Attendre la fin de la cinématique de capture (1,5 s à
            // 60 FPS ; plus de frames sous rendu logiciel lent).
            float captureWaitStart = Time.time;
            while (game.State != GameState.GameOver &&
                   Time.time - captureWaitStart < 20f)
            {
                Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return CaptureBurst(1.2f);
            yield return CaptureNamed("gameover");
            Check("capture-gameover", game.State == GameState.GameOver,
                "state=" + game.State + " score=" + game.Score +
                " distance=" + game.Distance.ToString("F0"));

            // --- Nouvelle course : chaque bonus, événements, train ---
            yield return StartPlaying(game, CharacterId.Niko);
            Check("redemarrage-apres-gameover",
                game.State == GameState.Playing, "state=" + game.State);
            yield return ExercisePowerUps(game);
            yield return ExerciseWorldEvents(game);
            yield return CaptureNamed("gameplay-final");

            // Fenêtre métriques SANS capture (les screenshots faussent le
            // frame time) : 4 s temps réel en course.
            _metricsWindow = true;
            yield return new WaitForSecondsRealtime(4f);
            _metricsWindow = false;
            ReportMetrics(game);
            Debug.Log("[Playtest] Terminé, checks " + _checksPassed + " PASS / " +
                      _checksFailed + " FAIL, score=" + game.Score +
                      " distance=" + game.Distance.ToString("F0"));
            yield return new WaitForSecondsRealtime(0.5f);
            ObstacleView.OnIncomingWarning -= OnIncomingWarning;
            Quit();
        }

        private void OnIncomingWarning(ObstacleView view)
        {
            _incomingWarnings++;
            Debug.Log("[Playtest] Avertissement train arrivant #" +
                      _incomingWarnings + " dore=" + view.Golden +
                      " voie=" + view.Lane);
        }

        /// <summary>Sélectionne (débloque si besoin, profil de test) puis
        /// démarre une course et attend l'état Playing.</summary>
        private IEnumerator StartPlaying(GameManager game, CharacterId id)
        {
            if (game.Characters != null)
            {
                game.Characters.GrantCharacter(id, false);
                game.Characters.TrySelectCharacter(id, -1, false);
            }
            game.StartRun(); // personnage sélectionné (Santa = proxy Niko)
            float waited = 0f;
            while (game.State != GameState.Playing && waited < 40f)
            {
                Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
                waited += 0.05f;
            }
            yield return CaptureBurst(0.6f);
        }

        private IEnumerator RunHero(GameManager game, CharacterId id)
        {
            string name = CharacterCatalog.IdString(id);
            yield return StartPlaying(game, id);
            string model = game.Characters != null &&
                           game.Characters.CurrentModel != null
                ? game.Characters.CurrentModel.name : "<aucun>";
            Check("course-" + name,
                game.State == GameState.Playing &&
                model.ToLowerInvariant().Contains(name),
                "modele=" + model + " track=" + game.CurrentTrack +
                " state=" + game.State);
            yield return CaptureNamed("run-" + name + "-start");
            yield return ExerciseMoves(game, name, false);
            yield return CaptureNamed("run-" + name);
            // Retour menu propre avant le héros suivant.
            game.SetState(GameState.Home);
            yield return CaptureBurst(0.5f);
        }

        /// <summary>Déplacements vérifiés : voies, saut (hauteur), glissade.</summary>
        private IEnumerator ExerciseMoves(GameManager game, string label,
            bool detailed)
        {
            var player = game.Player;
            if (player == null) yield break;
            float step = detailed ? 0.9f : 0.55f;

            int laneBefore = player.CurrentLane;
            player.MoveLeft();
            Check("voie-gauche-" + label,
                player.CurrentLane == laneBefore - 1 || laneBefore == -1,
                laneBefore + " -> " + player.CurrentLane);
            yield return CaptureBurst(step);

            float maxY = 0f;
            player.Jump();
            // Échantillonner en temps de JEU jusqu'à l'atterrissage :
            // le rendu logiciel + captures rendent le temps réel trompeur.
            float jumpStart = Time.time;
            float realtimeCap = 0f;
            while (Time.time - jumpStart < 1.4f && realtimeCap < 25f)
            {
                Capture("frame");
                if (player.transform.position.y > maxY)
                    maxY = player.transform.position.y;
                if (player.IsGrounded && Time.time - jumpStart > 0.25f)
                    break;
                yield return new WaitForSecondsRealtime(0.05f);
                realtimeCap += 0.05f;
            }
            Check("saut-" + label, maxY > 0.45f,
                "hauteurMax=" + maxY.ToString("F2"));

            player.MoveRight();
            yield return CaptureBurst(step);
            // Attendre le sol (temps de jeu) avant de glisser.
            float groundWait = 0f;
            while (!player.IsGrounded && groundWait < 20f)
            {
                Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
                groundWait += 0.05f;
            }
            player.Slide();
            bool sliding = player.IsSliding;
            yield return CaptureBurst(step);
            Check("glissade-" + label, sliding, "isSliding=" + sliding);
            if (detailed)
            {
                player.MoveRight();
                yield return CaptureBurst(step);
                player.Jump();
                yield return CaptureBurst(step + 0.2f);
                player.MoveLeft();
                yield return CaptureBurst(step);
            }
        }

        private IEnumerator ExercisePowerUps(GameManager game)
        {
            PowerUpManager powerUps = PowerUpManager.Instance;
            Check("powerup-manager-present", powerUps != null);
            if (powerUps == null) yield break;
            powerUps.OnMysteryReward += OnMysteryReward;

            FrostPowerUpType[] types =
            {
                FrostPowerUpType.Magnet, FrostPowerUpType.IceShield,
                FrostPowerUpType.SuperJump, FrostPowerUpType.ScoreX2,
                FrostPowerUpType.Invincibility,
                FrostPowerUpType.ChristmasRocket,
                FrostPowerUpType.Hoverboard,
                FrostPowerUpType.JetpackPlane,
                FrostPowerUpType.MysteryGift,
            };
            foreach (FrostPowerUpType type in types)
            {
                if (game.State == GameState.GameOver)
                    yield return StartPlaying(game, CharacterId.Niko);
                powerUps.Activate(type);
                bool activeNow = powerUps.IsActive(type) ||
                                 powerUps.GetRemaining(type) > 0f;
                yield return CaptureBurst(0.7f);
                yield return CaptureNamed("powerup-" + type.ToString().ToLowerInvariant());
                if (type == FrostPowerUpType.MysteryGift)
                    Check("bonus-mysterygift", _mysteryRewards > 0,
                        "recompenses=" + _mysteryRewards);
                else
                    Check("bonus-" + type.ToString().ToLowerInvariant(),
                        activeNow,
                        "actifImmediat=" + activeNow + " restantApresBurst=" +
                        powerUps.GetRemaining(type).ToString("F1") +
                        " (bouclier peut être consommé par un choc)");
            }
            powerUps.OnMysteryReward -= OnMysteryReward;
        }

        private void OnMysteryReward(MysteryReward reward,
            FrostPowerUpType granted)
        {
            _mysteryRewards++;
            Debug.Log("[Playtest] Cadeau mystère : " + reward +
                      " -> " + granted);
        }

        private IEnumerator ExerciseWorldEvents(GameManager game)
        {
            PowerUpManager powerUps = PowerUpManager.Instance;
            if (powerUps == null) yield break;

            powerUps.ForceWorldEvent(WorldEventType.GiftRain);
            yield return CaptureBurst(1.8f);
            yield return CaptureNamed("event-giftrain");
            Check("evenement-pluie-cadeaux",
                powerUps.ActiveEvent == WorldEventType.GiftRain,
                "actif=" + powerUps.ActiveEvent);

            powerUps.ForceWorldEvent(WorldEventType.Snowstorm);
            yield return CaptureBurst(1.8f);
            yield return CaptureNamed("event-storm");
            Check("evenement-tempete",
                powerUps.ActiveEvent == WorldEventType.Snowstorm &&
                powerUps.CoinMultiplier == 2,
                "actif=" + powerUps.ActiveEvent +
                " multiplicateur=" + powerUps.CoinMultiplier +
                " fogFin=" + RenderSettings.fogEndDistance.ToString("F0"));

            // Train doré forcé : attendre un train arrivant réel dans le
            // champ (avertissement émis + vue dorée entre 6 et 50 m).
            powerUps.ForceWorldEvent(WorldEventType.GoldenTrain);
            yield return CaptureBurst(1.2f);
            yield return CaptureNamed("event-goldentrain");
            Check("evenement-train-dore",
                powerUps.ActiveEvent == WorldEventType.GoldenTrain,
                "actif=" + powerUps.ActiveEvent);

            int warningsBefore = _incomingWarnings;
            bool seen = false;
            float waited = 0f;
            float waitStart = Time.time;
            float nextInvincible = 0f;
            // Train arrivant seulement après 450 m de course continue :
            // invincibilité renouvelée pour survivre en aveugle jusque-là
            // (sinon crash -> distance remise à zéro -> jamais de train).
            while (!seen && Time.time - waitStart < 100f)
            {
                if (Time.time >= nextInvincible && powerUps != null &&
                    game.State == GameState.Playing)
                {
                    powerUps.Activate(FrostPowerUpType.Invincibility);
                    nextInvincible = Time.time + 5f;
                }
                if (game.State == GameState.GameOver)
                {
                    yield return StartPlaying(game, CharacterId.Niko);
                    powerUps = PowerUpManager.Instance;
                    if (powerUps != null)
                        powerUps.ForceWorldEvent(WorldEventType.GoldenTrain);
                }
                foreach (ObstacleView view in ObstacleView.ActiveViews)
                {
                    if (view != null && view.Motion == ObstacleMotion.IncomingTrain &&
                        view.transform.position.z > 5f &&
                        view.transform.position.z < 55f)
                    {
                        seen = true;
                        Debug.Log("[Playtest] Train arrivant visible : dore=" +
                                  view.Golden + " voie=" + view.Lane +
                                  " z=" + view.transform.position.z.ToString("F1"));
                        break;
                    }
                }
                if (!seen)
                {
                    Capture("frame");
                    yield return new WaitForSecondsRealtime(0.05f);
                    waited = Time.time - waitStart;
                }
            }
            // Laisser le train approcher pour une capture lisible
            // (détecté à ~54 m, photographié vers 20-34 m).
            float approachStart = Time.time;
            while (Time.time - approachStart < 6f)
            {
                bool close = false;
                foreach (ObstacleView view in ObstacleView.ActiveViews)
                    if (view != null &&
                        view.Motion == ObstacleMotion.IncomingTrain &&
                        view.transform.position.z > 16f &&
                        view.transform.position.z < 34f)
                        close = true;
                if (close) break;
                Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return CaptureNamed("train-incoming");
            Check("train-arrivant-visible", seen,
                "attente=" + waited.ToString("F1") + "s avertissements=" +
                (_incomingWarnings - warningsBefore));
        }

        private void ReportMetrics(GameManager game)
        {
            List<float> samples = _metricsFrameTimesMs.Count >= 5
                ? _metricsFrameTimesMs : _frameTimesMs;
            samples.Sort();
            float avg = 0f, p95 = 0f, max = 0f;
            if (samples.Count > 0)
            {
                float sum = 0f;
                foreach (float ms in samples) sum += ms;
                avg = sum / samples.Count;
                p95 = samples[Mathf.Min(samples.Count - 1,
                    (int)(samples.Count * 0.95f))];
                max = samples[samples.Count - 1];
            }
            Renderer[] renderers =
                FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int activeRenderers = 0;
            var byRoot = new Dictionary<string, int>();
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                    continue;
                activeRenderers++;
                Transform root = r.transform;
                while (root.parent != null) root = root.parent;
                int c;
                byRoot.TryGetValue(root.name, out c);
                byRoot[root.name] = c + 1;
            }
            var roots = new List<KeyValuePair<string, int>>(byRoot);
            roots.Sort((a, b) => b.Value.CompareTo(a.Value));
            string breakdown = "";
            for (int i = 0; i < Mathf.Min(8, roots.Count); i++)
                breakdown += roots[i].Key + "=" + roots[i].Value + " ";
            Debug.Log("[PlaytestMetrics] fenetreSansCapture frames=" +
                samples.Count +
                " frameTimeMoyMs=" + avg.ToString("F2") +
                " p95Ms=" + p95.ToString("F2") +
                " maxMs=" + max.ToString("F2") +
                " fpsMoyMachineTest=" +
                (avg > 0f ? (1000f / avg).ToString("F1") : "?") +
                " renderers=" + renderers.Length +
                " renderersActifs=" + activeRenderers +
                " parRacine: " + breakdown +
                "resolution=" + Screen.width + "x" + Screen.height +
                " cibleHz=" + FrameRateManager.TargetFps +
                " ecranHz=" + FrameRateManager.MaxDisplayHz.ToString("F1") +
                " (rendu logiciel machine de test, pas un FPS téléphone)");
        }

        private IEnumerator Act(GameManager game, System.Action action,
            float seconds)
        {
            if (game.State == GameState.GameOver)
                yield return StartPlaying(game, CharacterId.Niko);
            action();
            yield return CaptureBurst(seconds);
        }

        /// <summary>Burst en temps de JEU (pas temps réel) : sous rendu
        /// logiciel lent, 1 capture = ~0,33 s de jeu plafonnée ; compter
        /// en temps réel laisserait les événements/graces expirer entre
        /// deux actions du scénario. Garde-fou temps réel anti-blocage.</summary>
        private IEnumerator CaptureBurst(float seconds)
        {
            float start = Time.time;
            float realtimeCap = 0f;
            while (Time.time - start < seconds && realtimeCap < 60f)
            {
                Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
                realtimeCap += 0.05f;
            }
        }

        /// <summary>Capture nommée fiable : attendre la fin de frame
        /// avant ET après, sinon un Capture("frame") du burst dans la
        /// même frame écrase la demande (fichiers nommés perdus).</summary>
        private IEnumerator CaptureNamed(string label)
        {
            yield return new WaitForEndOfFrame();
            Capture(label);
            yield return new WaitForEndOfFrame();
        }

        private void Capture(string label)
        {
            string path = Path.Combine(_outDir,
                string.Format("{0:0000}_{1}.png", _frame++, label));
            ScreenCapture.CaptureScreenshot(path);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
