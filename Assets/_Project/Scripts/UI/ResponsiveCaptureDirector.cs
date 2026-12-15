// =============================================================================
// FROST RUN — ResponsiveCaptureDirector.cs (agent UI, V2.0 responsive)
// Captures de validation UI aux formats variés, activé uniquement par
// l'argument -responsive-capture (player Linux / éditeur), sortie dans
// -rc-out <dossier> sinon persistentDataPath/responsive/.
// Enchaîne : accueil, sélection (héros verrouillé = bouton DÉBLOQUER),
// sélection Elaphe, sélection Arsalan (MYTHIQUES ELARUSH), boutique
// héros, boutique bonus, missions, circuits, circuits Paris VIP,
// circuits New York VIP, gameplay Paris, gameplay New York (mode TEST
// OWNER temporaire, restauré ensuite), HUD course, game over.
// Défensif : si un héros/circuit VIP n'est pas encore branché, la
// capture correspondante est sautée avec un LogWarning explicite
// "[ResponsiveCapture] SKIP ..." (jamais un faux écran capturé).
// Lancer p. ex. : FrostRun -screen-width 1080 -screen-height 2400
//   -screen-fullscreen 0 -responsive-capture -rc-out /tmp/rc-1080x2400
// =============================================================================
using System;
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
            // PRODUCTION Android/iOS : directeur QA fermé, même si
            // l'argument est injecté via l'intent de lancement.
            if (!EnvironmentConfig.QaAutomationAllowed) return;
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
            // Preuves visuelles propres : console dev masquée pendant les
            // captures (les erreurs restent dans player.log). Le filigrane
            // « Development Build » du player QA subsiste, absent de l'APK.
            Debug.developerConsoleVisible = false;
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

            // Héros MYTHIQUES ELARUSH en vedette : modèle 3D entier,
            // badge abonnement, prix top, aucun chevauchement.
            yield return CaptureHeroSelection(ui, "elaphe", "selection-elaphe");
            yield return CaptureHeroSelection(ui, "arsalan", "selection-arsalan");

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

            // Circuits VIP Paris / New York : carte focalisée (badge
            // VIP, aperçu 3D) puis gameplay réel sur chaque circuit.
            yield return CaptureVipCircuits(game, ui);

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


        /// <summary>Capture sélection d'un héros par id texte ("elaphe",
        /// "arsalan") via UiIntegration.GetCharacters + FocusCharacter.
        /// Absent du roster = SKIP journalisé, pas de capture trompeuse.</summary>
        private IEnumerator CaptureHeroSelection(UIManager ui, string heroId,
            string captureName)
        {
            var characters = UiIntegration.GetCharacters();
            int index = -1;
            for (int i = 0; i < characters.Count; i++)
                if (characters[i] != null && string.Equals(characters[i].Id,
                        heroId, StringComparison.OrdinalIgnoreCase))
                    index = i;
            if (index < 0)
            {
                Debug.LogWarning("[ResponsiveCapture] SKIP " + captureName
                    + " : héros '" + heroId + "' absent du roster ("
                    + characters.Count + " héros)");
                yield break;
            }
            GameManager.Instance.SetState(GameState.CharacterSelect);
            yield return new WaitForSecondsRealtime(0.6f);
            ui.FocusCharacter(index);
            Debug.Log("[ResponsiveCapture] " + captureName + " index=" + index
                + " owned=" + characters[index].IsOwned
                + " prixEtoiles=" + characters[index].PriceStars);
            yield return Capture(captureName);
        }

        /// <summary>Découverte défensive d'un circuit par fragment de nom
        /// d'enum ("Paris", "NewYork") : compile et tourne même si
        /// l'agent circuits n'a pas encore branché les VIP.</summary>
        private static bool TryFindTrack(string needle, out TrackId track)
        {
            foreach (TrackId candidate in Enum.GetValues(typeof(TrackId)))
            {
                if (candidate.ToString().IndexOf(needle,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    track = candidate;
                    return true;
                }
            }
            track = TrackId.IceKingdom;
            return false;
        }

        /// <summary>Captures circuits VIP : sélection focalisée puis
        /// gameplay réel Paris et New York. Le mode TEST OWNER est
        /// activé temporairement (délégué d'origine restauré, sélection
        /// d'origine restaurée) : aucune sauvegarde de droit VIP.</summary>
        private IEnumerator CaptureVipCircuits(GameManager game, UIManager ui)
        {
            TrackId paris, newYork;
            bool hasParis = TryFindTrack("Paris", out paris);
            bool hasNewYork = TryFindTrack("NewYork", out newYork)
                || TryFindTrack("Manhattan", out newYork);
            if (!hasParis)
                Debug.LogWarning("[ResponsiveCapture] SKIP circuits-paris"
                    + " + gameplay-paris : TrackId Paris absent");
            if (!hasNewYork)
                Debug.LogWarning("[ResponsiveCapture] SKIP circuits-new-york"
                    + " + gameplay-new-york : TrackId NewYork absent");
            if (!hasParis && !hasNewYork) yield break;

            TrackId originalSelection = CircuitCatalog.SelectedTrack;
            Func<bool> originalTestMode = CircuitCatalog.OwnerTestMode;
            CircuitCatalog.OwnerTestMode = () => true;
            try
            {
                if (hasParis)
                {
                    game.SetState(GameState.CircuitSelect);
                    yield return new WaitForSecondsRealtime(0.6f);
                    ui.FocusCircuit(paris);
                    yield return Capture("circuits-paris");
                    yield return CaptureVipGameplay(game, paris, "gameplay-paris");
                }
                if (hasNewYork)
                {
                    game.SetState(GameState.CircuitSelect);
                    yield return new WaitForSecondsRealtime(0.6f);
                    ui.FocusCircuit(newYork);
                    yield return Capture("circuits-new-york");
                    yield return CaptureVipGameplay(game, newYork,
                        "gameplay-new-york");
                }
            }
            finally
            {
                // Restaurer sélection puis délégué TEST d'origine, dans
                // cet ordre (la sélection d'origine peut exiger le TEST).
                CircuitCatalog.TrySelect(originalSelection);
                CircuitCatalog.OwnerTestMode = originalTestMode;
                game.SetState(GameState.Home);
            }
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>Course réelle sur un circuit VIP (sélection via
        /// CircuitCatalog.TrySelect, départ GameManager.StartRun),
        /// invincibilité QA pour survivre jusqu'à la capture, journal
        /// perf renderers actifs au moment de la capture.</summary>
        private IEnumerator CaptureVipGameplay(GameManager game, TrackId track,
            string captureName)
        {
            if (!CircuitCatalog.TrySelect(track))
            {
                Debug.LogWarning("[ResponsiveCapture] SKIP " + captureName
                    + " : TrySelect refusé pour " + track);
                yield break;
            }
            game.StartRun();
            float waited = 0f;
            while (game.State != GameState.Playing && waited < 20f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                waited += 0.1f;
            }
            if (PowerUpManager.Instance != null)
                PowerUpManager.Instance.Activate(FrostPowerUpType.Invincibility);
            yield return new WaitForSecondsRealtime(3.5f);
            Debug.Log("[ResponsiveCapture] perf " + captureName
                + " track=" + game.CurrentTrack
                + " state=" + game.State
                + " distance=" + game.Distance.ToString("F0")
                + " renderersActifs=" + CountActiveRenderers());
            if (game.CurrentTrack != track || game.State != GameState.Playing)
                Debug.LogWarning("[ResponsiveCapture] " + captureName
                    + " état inattendu : track=" + game.CurrentTrack
                    + " attendu=" + track + " state=" + game.State);
            yield return Capture(captureName);
            game.SetState(GameState.Home);
            yield return new WaitForSecondsRealtime(0.5f);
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
