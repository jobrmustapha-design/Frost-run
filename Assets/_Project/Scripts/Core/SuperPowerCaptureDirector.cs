using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Captures QA ciblées super-pouvoirs (corrective DEV) : trottinette,
    /// hoverboard et mini-avion en course, countdown HUD au maximum,
    /// proche de 0 et après expiration. Activé par -superpower-capture,
    /// fermé en PRODUCTION comme les autres directeurs QA.
    /// Sortie : -sp-out &lt;dossier&gt; ou persistentDataPath/superpouvoirs.
    /// </summary>
    public class SuperPowerCaptureDirector : MonoBehaviour
    {
        private string _outDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (!EnvironmentConfig.QaAutomationAllowed) return;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-superpower-capture")
                {
                    var go = new GameObject("SuperPowerCaptureDirector");
                    DontDestroyOnLoad(go);
                    go.AddComponent<SuperPowerCaptureDirector>();
                    return;
                }
            }
        }

        private IEnumerator Start()
        {
            _outDir = Path.Combine(Application.persistentDataPath, "superpouvoirs");
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-sp-out") _outDir = args[i + 1];
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            // Niveau d'amélioration 0 : durée de base réelle (15 s),
            // jamais fabriquée par ActivateSilent sur le véhicule.
            PlayerPrefs.SetInt("pnd_upgrade_scooter", 0);
            PlayerPrefs.SetInt("pnd_upgrade_hoverboard", 0);
            PlayerPrefs.SetInt("pnd_upgrade_mini_plane", 0);
            PlayerPrefs.Save();

            yield return new WaitForSecondsRealtime(2f);
            var game = GameManager.Instance;
            if (game == null) { Quit(); yield break; }

            string only = null;
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-sp-only") only = args[i + 1];
            if (only == null || only == "trottinette")
                yield return RunVehicle(game, FrostPowerUpType.Scooter, "trottinette");
            if (only == null || only == "hoverboard")
                yield return RunVehicle(game, FrostPowerUpType.Hoverboard, "hoverboard");
            if (only == null || only == "avion")
                yield return RunVehicle(game, FrostPowerUpType.JetpackPlane, "avion");
            Debug.Log("[SuperpowerCheck] TERMINE");
            Quit();
        }

        private IEnumerator RunVehicle(GameManager game, FrostPowerUpType type, string label)
        {
            if (game.Characters != null)
            {
                game.Characters.GrantCharacter(CharacterId.Niko, false);
                game.Characters.TrySelectCharacter(CharacterId.Niko, -1, false);
            }
            game.StartRun();
            float waited = 0f;
            while (game.State != GameState.Playing && waited < 60f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                waited += 0.1f;
            }
            yield return WaitGame(1.5f);
            var powerUps = PowerUpManager.Instance;
            if (powerUps == null) yield break;
            // Survivre à la capture sans voler le primaire HUD au véhicule.
            powerUps.ActivateSilent(FrostPowerUpType.Invincibility, 90f);
            powerUps.Activate(type);
            yield return WaitGame(0.3f);
            Log(label, type, powerUps);
            yield return CaptureNamed("01-" + label + "-countdown-max");
            // Mi-durée : changement de voie pour voir banking/pose.
            yield return WaitUntilRemaining(powerUps, type, 8f);
            if (game.Player != null) game.Player.MoveRight();
            yield return WaitGame(0.4f);
            Log(label, type, powerUps);
            yield return CaptureNamed("02-" + label + "-gameplay");
            yield return WaitUntilRemaining(powerUps, type, 0.8f);
            Log(label, type, powerUps);
            yield return CaptureNamed("03-" + label + "-countdown-proche-0");
            yield return WaitUntilRemaining(powerUps, type, 0f);
            yield return WaitGame(0.8f);
            Log(label, type, powerUps);
            yield return CaptureNamed("04-" + label + "-expire");
        }

        private void Log(string label, FrostPowerUpType type, PowerUpManager p)
        {
            Debug.Log("[SuperpowerCheck] " + label +
                " remaining=" + p.GetRemaining(type).ToString("F2") +
                " duration=" + p.GetDuration(type).ToString("F2") +
                " countdown=" + p.CountdownSeconds(type) +
                " primary=" + p.PrimaryType);
        }

        private IEnumerator WaitUntilRemaining(PowerUpManager p, FrostPowerUpType type, float target)
        {
            float cap = 0f;
            while (p.GetRemaining(type) > target && cap < 240f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                cap += 0.1f;
            }
        }

        private IEnumerator WaitGame(float seconds)
        {
            float start = Time.time;
            float cap = 0f;
            while (Time.time - start < seconds && cap < 120f)
            {
                yield return new WaitForSecondsRealtime(0.05f);
                cap += 0.05f;
            }
        }

        private IEnumerator CaptureNamed(string label)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_outDir, label + ".png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.3f);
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
