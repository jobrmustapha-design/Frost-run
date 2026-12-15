using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Captures QA 3.1 « mêmes scènes » que docs/captures-redmi-3.0.0/
    /// (accueil Niko/Zia, sélection Amira/Kai, boutique, missions,
    /// circuits, game over, quotidien) + boutique Club et proposition
    /// commerciale. Activé par -qa-capture, sortie -qa-out &lt;dossier&gt;.
    /// Lancer aux formats 1080x2400 et 1080x1920. Profil de capture
    /// déterministe (soldes/déblocages du player QA, pastille OWNER masquée
    /// comme les captures présentation : hors expérience joueur).
    /// </summary>
    public class QaCaptureDirector : MonoBehaviour
    {
        private string _outDir;
        private string _only;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            // PRODUCTION Android/iOS : directeur QA fermé, même si
            // l'argument est injecté via l'intent de lancement.
            if (!EnvironmentConfig.QaAutomationAllowed) return;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "-qa-capture") continue;
                var go = new GameObject("QaCaptureDirector");
                DontDestroyOnLoad(go);
                go.AddComponent<QaCaptureDirector>();
                return;
            }
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            _outDir = Path.Combine(Application.persistentDataPath, "qa-capture");
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-qa-out") _outDir = args[i + 1];
                if (args[i] == "-qa-only") _only = args[i + 1];
            }
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[QaCapture] écran " + Screen.width + "x" + Screen.height +
                      " sortie=" + _outDir);

            yield return new WaitForSecondsRealtime(2.5f);
            GameManager game = GameManager.Instance;
            if (game == null || game.UI == null)
            {
                Debug.LogError("[QaCapture] GameManager/UI absent");
                Application.Quit();
                yield break;
            }
            OwnerDashboard.SuppressEntryChip = true;
            if (MetaHub.Instance != null) MetaHub.Instance.CloseOverlay();

            // Profil capture : Zia débloquée, Kai/Amira/Santa verrouillés
            // (prix 3.1 visibles), solde lisible, pas d'abonnement.
            if (PremiumAccess.IsPremium) AdminStore.Subscriptions.ClearSimulation();
            AdminStore.RevertPremiumTestGrants();
            SaveManager.Data.OwnedSkins.Remove("frost:unlock:" + (int)CharacterId.Kai);
            SaveManager.Data.OwnedSkins.Remove("frost:unlock:" + (int)CharacterId.Amira);
            SaveManager.Data.OwnedSkins.Remove("frost:unlock:" + (int)CharacterId.Santa);
            SaveManager.Data.Stars = 1250;
            SaveManager.Data.Gifts = 40;
            // Circuit déterministe (mêmes scènes que les captures Redmi
            // 3.0.0 : Royaume de glace), pas le circuit persisté du profil.
            SaveManager.Data.SelectedCircuit = (int)TrackId.IceKingdom;
            // Tenue Santa classique (pas la tenue QA équipée par Qa31).
            SaveManager.Data.OwnedSkins.Remove("frost:skin:4:1");
            SaveManager.Data.OwnedSkins.Remove("frost:skin:4:2");
            SaveManager.Save();
            // L'aperçu 3D a été construit au boot sur l'ancien circuit :
            // le reconstruire sur le Royaume de glace + atmosphère.
            if (game.Track != null) game.Track.BuildPreview(TrackId.IceKingdom);
            GameBootstrap bootstrap = FindAnyObjectByType<GameBootstrap>();
            if (bootstrap != null)
                bootstrap.ApplyTrackAtmosphere(TrackId.IceKingdom);
            if (game.Characters != null) game.Characters.GrantCharacter(CharacterId.Zia, false);
            MetaStore.Data.OnboardingDone = true;
            MetaStore.Save();

            // 09 accueil Niko / 02 accueil Zia
            Select(game, CharacterId.Niko);
            game.SetState(GameState.Home);
            yield return Capture("09-accueil-niko");
            Select(game, CharacterId.Zia);
            game.SetState(GameState.Home);
            yield return Capture("02-accueil-zia");

            // 03 sélection Amira / 05 sélection Kai (verrouillés, prix 3.1)
            game.SetState(GameState.CharacterSelect);
            yield return WaitGame(0.8f);
            Focus(game, CharacterId.Amira);
            yield return Capture("03-selection-amira");
            Focus(game, CharacterId.Kai);
            yield return Capture("05-selection-kai");
            Focus(game, CharacterId.Santa);
            yield return Capture("10-selection-santa");
            if (game.Characters != null) game.Characters.EndPreview();

            // 07 boutique tenues + boutique héros + onglet Club + proposition
            Select(game, CharacterId.Niko);
            game.UI.ShowShopTab(1);
            yield return Capture("07-boutique-tenues");
            game.UI.ShowShopTab(0);
            yield return Capture("11-boutique-heros");
            game.UI.ShowShopTab(6); // onglet Club (7 catégories V4)
            yield return Capture("12-boutique-club");
            // V4 : véhicules/pouvoirs, radio (cartes + lecteur), profil,
            // Mon abonnement (Lifetime + comparateur en défilement).
            game.UI.ShowShopTab(4);
            yield return Capture("17-boutique-vehicules");
            game.UI.ShowShopTab(5);
            yield return Capture("18-boutique-radio");
            if (RadioManager.Instance != null) RadioManager.Instance.OpenMenu();
            yield return Capture("19-lecteur-radio");
            if (RadioManager.Instance != null) RadioManager.Instance.CloseMenu();
            game.UI.ShowProfile();
            yield return Capture("20-profil");
            game.UI.ShowSubscription();
            yield return Capture("21-mon-abonnement");
            game.SetState(GameState.Shop);
            game.UI.ShowShopTab(0);
            yield return WaitGame(0.8f);
            ClickIn("ShopHero_santa", "Action");
            yield return Capture("13-proposition-commerciale");
            // Fermer la proposition (retour boutique) sans acheter.
            ClickContaining(Localization.IsFrench ? "Retour" : "Back");
            yield return WaitGame(0.6f);

            // 06 missions / 08 circuits / 01 quotidien
            game.SetState(GameState.Missions);
            yield return Capture("06-missions");
            game.SetState(GameState.CircuitSelect);
            yield return Capture("08-circuits");
            game.SetState(GameState.Home);
            yield return WaitGame(0.8f);
            if (MetaHub.Instance != null) MetaHub.Instance.ShowHub(0);
            yield return Capture("01-quotidien");
            if (MetaHub.Instance != null) MetaHub.Instance.CloseOverlay();

            // 04 game over réel (choc fatal train de face via RegisterHit)
            Select(game, CharacterId.Niko);
            game.StartRun();
            float start = Time.time;
            while (game.State != GameState.Playing && Time.time - start < 40f)
                yield return new WaitForSecondsRealtime(0.05f);
            yield return WaitGame(1.2f);
            yield return Capture("14-course-niko");
            game.Player.RegisterHit(ObstacleKind.ChristmasTrain,
                ContactKind.Front, "qa-capture", game.Player.CurrentLane);
            start = Time.time;
            while (game.State != GameState.GameOver && Time.time - start < 30f)
                yield return new WaitForSecondsRealtime(0.05f);
            yield return Capture("04-game-over");

            // Désert doré + Île tropicale de jour (3.1 circuits diurnes) :
            // courses réelles sur les deux circuits, même format.
            yield return CaptureCircuitRun(game, TrackId.GoldenDesert,
                CharacterId.Amira, "15-course-desert-jour");
            yield return CaptureCircuitRun(game, TrackId.TropicalIsland,
                CharacterId.Kai, "16-course-ile-jour");
            CircuitCatalog.TrySelect(TrackId.IceKingdom);
            game.SetState(GameState.Home);
            yield return WaitGame(0.8f);

            Debug.Log("[QaCapture] terminé " + Screen.width + "x" + Screen.height);
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }


        private IEnumerator CaptureCircuitRun(GameManager game, TrackId track,
            CharacterId hero, string captureName)
        {
            if (!SaveManager.Data.UnlockedCircuits.Contains((int)track))
                SaveManager.Data.UnlockedCircuits.Add((int)track);
            SaveManager.Save();
            CircuitCatalog.TrySelect(track);
            if (game.Characters != null)
            {
                game.Characters.GrantCharacter(hero, false);
                game.Characters.TrySelectCharacter(hero, -1, false);
            }
            game.StartRun();
            float start = Time.time;
            while (game.State != GameState.Playing && Time.time - start < 40f)
                yield return new WaitForSecondsRealtime(0.05f);
            yield return WaitGame(2.2f);
            yield return Capture(captureName);
            game.SetState(GameState.Home);
            yield return WaitGame(0.8f);
        }

        private static void Select(GameManager game, CharacterId id)
        {
            if (game.Characters != null)
                game.Characters.TrySelectCharacter(id, -1, false);
        }

        private static void Focus(GameManager game, CharacterId id)
        {
            var order = CharacterCatalog.DisplayOrder;
            for (int i = 0; i < order.Length; i++)
                if (order[i] == id) game.UI.FocusCharacter(i);
        }

        private IEnumerator WaitGame(float seconds)
        {
            float start = Time.time;
            float cap = 0f;
            while (Time.time - start < seconds && cap < 60f)
            {
                yield return new WaitForSecondsRealtime(0.05f);
                cap += 0.05f;
            }
        }

        private IEnumerator Capture(string name)
        {
            // -qa-only a,b : recapture ciblée (correction par format).
            if (!string.IsNullOrEmpty(_only) &&
                ("," + _only + ",").IndexOf("," + name + ",") < 0)
            {
                yield return WaitGame(0.3f);
                yield break;
            }
            yield return WaitGame(0.8f);
            OwnerDashboard.SuppressEntryChip = true;
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[QaCapture] " + path);
            yield return new WaitForSecondsRealtime(0.6f);
        }

        private static bool ClickIn(string parentName, string buttonName)
        {
            GameObject parent = GameObject.Find(parentName);
            if (parent == null) return false;
            foreach (UnityEngine.UI.Button b in
                     parent.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (b.gameObject.name != buttonName || !b.interactable) continue;
                b.onClick.Invoke();
                return true;
            }
            return false;
        }

        private static bool ClickContaining(string needle)
        {
            foreach (UnityEngine.UI.Button b in FindObjectsByType<UnityEngine.UI.Button>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!b.interactable) continue;
                UnityEngine.UI.Text label = b.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (label == null || label.text.IndexOf(needle,
                        StringComparison.OrdinalIgnoreCase) < 0) continue;
                b.onClick.Invoke();
                return true;
            }
            return false;
        }
    }
}
