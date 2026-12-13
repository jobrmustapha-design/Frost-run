using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Scénario de test automatisé pour captures/vidéo RÉELLES du gameplay.
    /// Activé uniquement avec l'argument de ligne de commande -playtest
    /// (éditeur ou build). Enchaîne : accueil (capture), démarrage de la
    /// course, esquives, saut, glissade, pouvoir, captures PNG à intervalles
    /// réguliers dans persistentDataPath/playtest/, puis quitte.
    /// Les images sont ensuite assemblées en vidéo par ffmpeg (hors Unity).
    /// Sans l'argument, ce composant ne fait rien.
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
            Debug.Log("[Playtest] Sortie : " + _outDir);

            // Laisser le bootstrap construire le jeu et l'accueil s'afficher.
            yield return new WaitForSeconds(2f);
            Capture("home");
            yield return CaptureBurst(1.5f);

            var game = GameManager.Instance;
            if (game == null) { Debug.LogError("[Playtest] GameManager absent"); Quit(); yield break; }

            game.StartRun(HeroId.Niko);
            // Compte à rebours 3-2-1-GO puis course.
            yield return CaptureBurst(4f);

            var player = game.Player;
            if (player != null)
            {
                player.MoveLeft();  yield return CaptureBurst(1.2f);
                player.Jump();      yield return CaptureBurst(1.2f);
                player.MoveRight(); yield return CaptureBurst(1.2f);
                player.Slide();     yield return CaptureBurst(1.2f);
                player.MoveRight(); yield return CaptureBurst(1.2f);
                player.Jump();      yield return CaptureBurst(1.5f);
                player.TryActivateAbility();
                yield return CaptureBurst(2f);
                player.MoveLeft();  yield return CaptureBurst(1.5f);
                player.Slide();     yield return CaptureBurst(2f);
            }

            Capture("gameplay-end");
            Debug.Log("[Playtest] Terminé, score=" + game.Score + " distance=" + game.Distance);
            yield return new WaitForSeconds(0.5f);
            Quit();
        }

        private IEnumerator CaptureBurst(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                Capture("frame");
                yield return new WaitForSeconds(0.1f); // ~10 images/seconde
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
