// =============================================================================
// FROST RUN V3 — MetaCaptureDirector.cs (équipe Méta)
// Captures de validation des écrans Méta, activé uniquement par l'argument
// -meta-capture (player Linux / éditeur), sortie dans -meta-out <dossier>
// sinon persistentDataPath/meta-captures/.
// État Méta de démonstration dans un fichier temporaire : la sauvegarde
// réelle du joueur n'est jamais modifiée par les captures.
// Enchaîne : onboarding, quotidien, collection, boutique TEST, pub TEST.
// =============================================================================
using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    public class MetaCaptureDirector : MonoBehaviour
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
                if (args[i] != "-meta-capture") continue;
                var go = new GameObject("MetaCaptureDirector");
                DontDestroyOnLoad(go);
                go.AddComponent<MetaCaptureDirector>();
                return;
            }
        }

        private IEnumerator Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            _outDir = Path.Combine(Application.persistentDataPath, "meta-captures");
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-meta-out") _outDir = args[i + 1];
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;

            // État de démo isolé : onboarding neuf, série de 3 jours en
            // cours (jour 4 réclamable), un traîneau possédé.
            MetaStore.SetFilePathForTests(Path.Combine(_outDir, "meta-capture-state.json"));
            MetaStore.ResetAll();
            MetaData data = MetaStore.Data;
            data.LoginStreakDay = 3;
            data.LastLoginClaimDate = MetaLogic.DayKey(System.DateTime.UtcNow.AddDays(-1));
            MetaLogic.GrantSled(data, "sled_elf");
            MetaStore.Save();

            Debug.Log("[MetaCapture] écran " + Screen.width + "x" + Screen.height
                + " sortie=" + _outDir);
            yield return new WaitForSecondsRealtime(2.5f);
            if (MetaHub.Instance == null)
            {
                Debug.LogError("[MetaCapture] MetaHub absent");
                Application.Quit();
                yield break;
            }

            MetaHub.Instance.ShowOnboarding(replay: false);
            yield return Capture("meta-onboarding");

            MetaHub.Instance.ShowHub(0);
            yield return Capture("meta-quotidien");

            MetaHub.Instance.ShowHub(1);
            yield return Capture("meta-collection");

            MetaHub.Instance.ShowHub(2);
            yield return Capture("meta-boutique-test");

            MetaHub.Instance.ShowRewardedSimulation("bonus_chest", durationSeconds: 30f); // capture en cours de simulation
            yield return Capture("meta-pub-test");

            MetaHub.Instance.CloseOverlay();
            Debug.Log("[MetaCapture] terminé " + Screen.width + "x" + Screen.height);
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(1.1f);
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[MetaCapture] " + path);
            yield return new WaitForSecondsRealtime(0.6f);
        }
    }
}
