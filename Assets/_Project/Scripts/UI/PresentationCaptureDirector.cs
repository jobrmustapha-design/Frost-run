// =============================================================================
// FROST RUN — PresentationCaptureDirector.cs (agent UI, V3.0 présentation)
// Captures marketing « niveau trailer » : accueil + sélection héros,
// activé uniquement par -presentation-capture (player Linux / éditeur),
// sortie dans -pc-out <dossier> sinon persistentDataPath/presentation/.
// Laisse les animations d'entrée, la pose du héros et les étincelles se
// stabiliser, masque la pastille OWNER et l'onboarding (chrome hors présentation,
// pas l'expérience joueur) le temps des captures, puis quitte.
// Lancer p. ex. : FrostRun -screen-width 1080 -screen-height 2400
//   -screen-fullscreen 0 -presentation-capture -pc-out /tmp/pc-1080x2400
// =============================================================================
using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    public class PresentationCaptureDirector : MonoBehaviour
    {
        private string _outDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            // PRODUCTION Android/iOS : directeur QA fermé, même si
            // l'argument est injecté via l'intent de lancement.
            if (!EnvironmentConfig.QaAutomationAllowed) return;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "-presentation-capture") continue;
                var go = new GameObject("PresentationCaptureDirector");
                DontDestroyOnLoad(go);
                go.AddComponent<PresentationCaptureDirector>();
                return;
            }
        }

        private IEnumerator Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            _outDir = Path.Combine(Application.persistentDataPath, "presentation");
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-pc-out") _outDir = args[i + 1];
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[PresentationCapture] écran " + Screen.width + "x" + Screen.height
                + " sortie=" + _outDir);

            yield return new WaitForSecondsRealtime(3f);
            GameManager game = GameManager.Instance;
            if (game == null || game.UI == null)
            {
                Debug.LogError("[PresentationCapture] GameManager/UI absent");
                Application.Quit();
                yield break;
            }
            UIManager ui = game.UI;
            HideCaptureChrome();

            // Accueil : héros sélectionné face caméra, logo, CTA JOUER.
            game.SetState(GameState.Home);
            yield return Capture("accueil");

            // Sélection : héros sélectionné (possédé) en pose de présentation.
            game.SetState(GameState.CharacterSelect);
            yield return new WaitForSecondsRealtime(0.8f);
            var characters = UiIntegration.GetCharacters();
            for (int i = 0; i < characters.Count; i++)
            {
                if (!characters[i].IsSelected) continue;
                ui.FocusCharacter(i);
                break;
            }
            yield return Capture("selection-heros");

            Debug.Log("[PresentationCapture] terminé " + Screen.width + "x" + Screen.height);
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private static void HideCaptureChrome()
        {
            // Pastille d'administration OWNER : hors expérience joueur.
            // SuppressEntryChip : un SetActive(false) externe était
            // annulé par RefreshChrome à la frame suivante (3.1).
            OwnerDashboard.SuppressEntryChip = true;
            GameObject chip = GameObject.Find("OwnerEntry");
            if (chip != null) chip.SetActive(false);
            // Onboarding première ouverture (équipe Meta) : la capture
            // présentation montre l'accueil/sélection, pas le tutoriel.
            GameObject onboarding = GameObject.Find("OnboardingCard");
            if (onboarding != null && onboarding.transform.parent != null)
                onboarding.transform.parent.gameObject.SetActive(false);
        }

        private IEnumerator Capture(string name)
        {
            // Entrées animées (0,36 s) + pose héros + étincelles : on
            // attend une composition stable et flatteuse.
            yield return new WaitForSecondsRealtime(1.6f);
            HideCaptureChrome();
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[PresentationCapture] " + path);
            yield return new WaitForSecondsRealtime(0.8f);
        }
    }
}
