using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Scénario de test automatisé pour captures/vidéo RÉELLES.
    /// Activé uniquement avec l'argument -playtest (éditeur ou build).
    /// Enchaîne : accueil, sélection des 5 héros (aperçu 3D chacun),
    /// course dense (esquives/saut/roulade/pouvoir), trébuchements
    /// provoqués pour montrer le poursuivant qui se rapproche, puis
    /// capture et game over. Captures PNG dans persistentDataPath/playtest/.
    /// </summary>
    public class PlaytestDirector : MonoBehaviour
    {
        private string _outDir;
        private int _frame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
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

        private IEnumerator Start()
        {
            _outDir = Path.Combine(Application.persistentDataPath, "playtest");
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[Playtest] Sortie : " + _outDir);

            yield return new WaitForSecondsRealtime(2f);
            Capture("home");
            yield return CaptureBurst(1.2f);

            var game = GameManager.Instance;
            if (game == null) { Debug.LogError("[Playtest] GameManager absent"); Quit(); yield break; }

            // --- Sélection : les 5 héros en aperçu 3D ---
            game.SetState(GameState.CharacterSelect);
            yield return CaptureBurst(1.5f);
            Capture("select-niko");
            var order = CharacterCatalog.DisplayOrder;
            for (int i = 0; i < order.Length; i++)
            {
                if (game.UI != null) game.UI.FocusCharacter(i);
                else if (game.Characters != null)
                    game.Characters.PreviewCharacter(order[i]);
                yield return CaptureBurst(1.6f);
                Capture("hero-" + CharacterCatalog.IdString(order[i]));
            }
            if (game.Characters != null) game.Characters.EndPreview();
            game.SetState(GameState.Home);
            yield return CaptureBurst(1f);
            Capture("home2");

            // --- Course : poursuivant visible dès le départ ---
            game.StartRun(HeroId.Niko);
            yield return CaptureBurst(4f); // compte à rebours + départ
            Capture("chase-start");

            int startFrame = Time.frameCount;
            float startTime = Time.realtimeSinceStartup;
            var player = game.Player;
            if (player != null)
            {
                yield return Act(game, () => player.MoveLeft(), 1.1f);
                yield return Act(game, () => player.Jump(), 1.1f);
                yield return Act(game, () => player.MoveRight(), 1.1f);
                yield return Act(game, () => player.Slide(), 1.1f);
                Capture("gameplay-dense");
                yield return Act(game, () => player.MoveRight(), 1.1f);
                yield return Act(game, () => player.Jump(), 1.2f);
                yield return Act(game, () => player.TryActivateAbility(), 1.6f);
                yield return Act(game, () => player.MoveLeft(), 1.2f);
                yield return Act(game, () => player.Slide(), 1.4f);
                Capture("gameplay-2");

                // --- Trébuchements provoqués : Givre se rapproche ---
                player.RegisterHit(false, "playtest");
                yield return CaptureBurst(1.2f);
                Capture("chase-close-1");
                yield return new WaitForSecondsRealtime(1.6f);
                player.RegisterHit(false, "playtest");
                yield return CaptureBurst(1.2f);
                Capture("chase-close-2");
                yield return new WaitForSecondsRealtime(1.6f);
                player.RegisterHit(false, "playtest"); // 3e erreur : capture
                yield return CaptureBurst(2.2f);
                Capture("capture");
                yield return CaptureBurst(1.5f);
                Capture("gameover");
            }
            float fps = (Time.frameCount - startFrame) /
                        Mathf.Max(0.01f, Time.realtimeSinceStartup - startTime);
            Debug.Log("[Playtest] FPS moyen (rendu logiciel éventuel) : " + fps.ToString("F1"));
            Debug.Log("[Playtest] Terminé, score=" + game.Score + " distance=" + game.Distance);
            yield return new WaitForSecondsRealtime(0.5f);
            Quit();
        }

        private IEnumerator Act(GameManager game, System.Action action, float seconds)
        {
            if (game.State == GameState.GameOver)
            {
                Capture("gameover-early");
                game.StartRun(HeroId.Niko);
                yield return CaptureBurst(4f);
            }
            action();
            yield return CaptureBurst(seconds);
        }

        private IEnumerator CaptureBurst(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                Capture("frame");
                yield return new WaitForSecondsRealtime(0.1f);
                elapsed += 0.1f;
            }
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
