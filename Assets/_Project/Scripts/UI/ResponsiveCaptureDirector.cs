// =============================================================================
// FROST RUN — ResponsiveCaptureDirector.cs (agent UI, V2.0 responsive)
// Captures de validation UI aux formats variés, activé uniquement par
// l'argument -responsive-capture (player Linux / éditeur), sortie dans
// -rc-out <dossier> sinon persistentDataPath/responsive/.
// Enchaîne : accueil, sélection (héros verrouillé = bouton DÉBLOQUER),
// boutique héros, boutique bonus, missions, HUD course, game over.
// Lancer p. ex. : FrostRun -screen-width 1080 -screen-height 2400
//   -screen-fullscreen 0 -responsive-capture -rc-out /tmp/rc-1080x2400
// =============================================================================
using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    public class ResponsiveCaptureDirector : MonoBehaviour
    {
        private string _outDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "-responsive-capture") continue;
                var go = new GameObject("ResponsiveCaptureDirector");
                DontDestroyOnLoad(go);
                go.AddComponent<ResponsiveCaptureDirector>();
                return;
            }
        }

        private IEnumerator Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            _outDir = Path.Combine(Application.persistentDataPath, "responsive");
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-rc-out") _outDir = args[i + 1];
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[ResponsiveCapture] écran " + Screen.width + "x" + Screen.height
                + " safeArea=" + Screen.safeArea + " sortie=" + _outDir);

            yield return new WaitForSecondsRealtime(2.5f);
            GameManager game = GameManager.Instance;
            if (game == null || game.UI == null)
            {
                Debug.LogError("[ResponsiveCapture] GameManager/UI absent");
                Application.Quit();
                yield break;
            }
            UIManager ui = game.UI;

            game.SetState(GameState.Home);
            yield return Capture("accueil");

            // Sélection : héros verrouillé le plus cher (bouton DÉBLOQUER
            // + prix, vignettes des 5 héros = contrôle portraits).
            game.SetState(GameState.CharacterSelect);
            yield return new WaitForSecondsRealtime(0.6f);
            var characters = UiIntegration.GetCharacters();
            int lockedIndex = -1;
            for (int i = 0; i < characters.Count; i++)
                if (!characters[i].IsOwned) lockedIndex = i;
            if (lockedIndex >= 0) ui.FocusCharacter(lockedIndex);
            yield return Capture("selection");

            ui.ShowShopTab(0);
            yield return Capture("boutique-heros");
            ui.ShowShopTab(2);
            yield return Capture("boutique-bonus");
            ui.ShowShopTab(1);
            yield return Capture("boutique-tenues");
            ui.ShowShopTab(4);
            yield return Capture("boutique-vehicules");
            ui.ShowShopTab(5);
            yield return Capture("boutique-radio");
            if (RadioManager.Instance != null) RadioManager.Instance.OpenMenu();
            yield return Capture("lecteur-radio");
            if (RadioManager.Instance != null) RadioManager.Instance.CloseMenu();
            ui.ShowShopTab(6);
            yield return Capture("boutique-club");
            ui.ShowProfile();
            yield return Capture("profil");
            ui.ShowSubscription();
            yield return Capture("mon-abonnement");

            game.SetState(GameState.Missions);
            yield return Capture("missions");
            game.SetState(GameState.CircuitSelect);
            yield return Capture("circuits");

            // HUD course réelle puis game over.
            game.StartRun();
            yield return new WaitForSecondsRealtime(5f);
            yield return Capture("hud-course");
            game.GameOver(Localization.T("crash_default"));
            yield return Capture("game-over");

            Debug.Log("[ResponsiveCapture] terminé " + Screen.width + "x" + Screen.height);
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private IEnumerator Capture(string name)
        {
            // Laisser les animations d'entrée (0,3 s) se terminer.
            yield return new WaitForSecondsRealtime(0.8f);
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[ResponsiveCapture] " + path);
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
