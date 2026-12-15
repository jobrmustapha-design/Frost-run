using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PereNoelDash
{
    /// <summary>
    /// QA 3.1 automatisée (player Linux / éditeur), activée uniquement par
    /// -qa31 (sortie -qa-out &lt;dossier&gt;). Pilote le VRAI jeu :
    ///  - boutique : proposition commerciale (solde insuffisant), pub
    ///    récompensée +25 TEST abandonnée puis complétée (boutons réels) ;
    ///  - fusion abonnements : MetaHub Club redirige vers la boutique
    ///    principale sans créer de droit legacy ; achat radio TEST avec
    ///    confirmation (annulation = rien) ;
    ///  - sélection visible + course de chaque héros ;
    ///  - collisions trains réelles (AABB balayée) : statique de face,
    ///    arrivant de face, flanc (éjection), rampe -> toit couru ;
    ///  - poursuite une-erreur : 1 erreur -> Givre proche -> récupération
    ///    propre -> pardon ; 2e erreur dans la fenêtre -> capture ;
    ///  - aucun type voix/TTS présent dans l'assembly.
    /// Chaque vérification : [Qa31Check] nom PASS/FAIL. Captures nommées
    /// qa-*.png ; -qa31-video ajoute des frames numérotées (vidéo).
    /// Le profil de test (soldes, déblocages) est celui du player QA.
    /// </summary>
    public class Qa31Director : MonoBehaviour
    {
        private string _outDir;
        private int _frame;
        private int _passed;
        private int _failed;
        private bool _video;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            // PRODUCTION Android/iOS : directeur QA fermé, même si
            // l'argument est injecté via l'intent de lancement.
            if (!EnvironmentConfig.QaAutomationAllowed) return;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "-qa31") continue;
                var go = new GameObject("Qa31Director");
                DontDestroyOnLoad(go);
                go.AddComponent<Qa31Director>();
                return;
            }
        }

        private void Check(string name, bool condition, string detail = "")
        {
            if (condition) _passed++; else _failed++;
            Debug.Log("[Qa31Check] " + name + " " + (condition ? "PASS" : "FAIL") +
                      (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            _outDir = Path.Combine(Application.persistentDataPath, "qa31");
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-qa-out" && i + 1 < args.Length) _outDir = args[i + 1];
                if (args[i] == "-qa31-video") _video = true;
            }
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            Debug.Log("[Qa31] écran " + Screen.width + "x" + Screen.height +
                      " sortie=" + _outDir + " video=" + _video);

            yield return new WaitForSecondsRealtime(2.5f);
            GameManager game = GameManager.Instance;
            if (game == null || game.UI == null || game.Player == null)
            {
                Debug.LogError("[Qa31] GameManager/UI/Player absent");
                Quit();
                yield break;
            }
            OwnerDashboard.SuppressEntryChip = true;
            if (MetaHub.Instance != null) MetaHub.Instance.CloseOverlay();

            // --- Aucune voix/TTS dans le build ---
            Check("aucun-type-voix-tts",
                Type.GetType("PereNoelDash.VoiceReactions, Assembly-CSharp") == null &&
                Type.GetType("PereNoelDash.NativeTts, Assembly-CSharp") == null &&
                Type.GetType("PereNoelDash.VoicePhraseBank, Assembly-CSharp") == null);

            // --- V4 (agent 6) : environnement + anti-duplication +
            // intégrité sauvegarde, logique pure sans toucher à l'état
            // du jeu. Le player QA est DEV : les TEST y sont autorisés,
            // et c'est précisément ce qu'on vérifie (un build store
            // PRODUCTION doit afficher l'inverse, testé hors QA).
            Check("v4-environnement-qa-dev",
                EnvironmentConfig.IsDev && DevTools.Enabled,
                "env=" + EnvironmentConfig.Label);
            var txGuard = new TransactionGuard(new[] { "qa-tx-1" });
            Check("v4-transaction-anti-duplication",
                !txGuard.TryClaim("qa-tx-1") &&      // déjà vue : refus
                txGuard.TryClaim("qa-tx-2") &&        // première fois : OK
                !txGuard.TryClaim("qa-tx-2") &&       // rejouée : refus
                !txGuard.TryClaim("") &&              // sans ID : jamais
                !txGuard.TryClaim(null));
            string payload = "{\"stars\":125}";
            string checksum = SaveIntegrity.ComputeChecksum(payload);
            Check("v4-sauvegarde-checksum",
                SaveIntegrity.Verify(payload, checksum) &&
                !SaveIntegrity.Verify("{\"stars\":99999}", checksum));

            bool rampOnly = false;
            bool crossOnly = false;
            foreach (string a in args)
            {
                if (a == "-qa31-ramp") rampOnly = true;
                if (a == "-qa31-cross") crossOnly = true;
            }
            if (crossOnly)
            {
                yield return CrossSignalChecks(game);
                Debug.Log("[Qa31] Terminé (signaux croisés seuls), checks " +
                          _passed + " PASS / " + _failed + " FAIL");
                yield return new WaitForSecondsRealtime(0.5f);
                Quit();
                yield break;
            }
            if (rampOnly)
            {
                yield return TrainRampRoof(game);
                Debug.Log("[Qa31] Terminé (rampe seule), checks " +
                          _passed + " PASS / " + _failed + " FAIL");
                yield return new WaitForSecondsRealtime(0.5f);
                Quit();
                yield break;
            }
            yield return ShopOfferAndAd(game);
            yield return FusionChecks(game);
            yield return CrossSignalChecks(game);
            yield return HeroesSelectionAndRuns(game);
            yield return TrainStaticFront(game);
            yield return TrainIncomingFront(game);
            yield return TrainSideEject(game);
            yield return TrainRampRoof(game);
            yield return ChaseOneErrorRecovery(game);
            yield return ChaseSecondErrorCapture(game);
            ReportMetrics();

            Debug.Log("[Qa31] Terminé, checks " + _passed + " PASS / " +
                      _failed + " FAIL");
            yield return new WaitForSecondsRealtime(0.5f);
            Quit();
        }

        // ================= Boutique : proposition + pub +25 =================

        private IEnumerator ShopOfferAndAd(GameManager game)
        {
            // Profil QA déterministe : 100 étoiles, 0 cadeau, Santa verrouillé,
            // aucun abonnement (sinon la proposition ne s'ouvre pas).
            if (PremiumAccess.IsPremium) AdminStore.Subscriptions.ClearSimulation();
            AdminStore.RevertPremiumTestGrants();
            SaveManager.Data.OwnedSkins.Remove("frost:unlock:" + (int)CharacterId.Santa);
            SaveManager.Data.Stars = 100;
            SaveManager.Data.Gifts = 0;
            // Compteur pub du jour remis à zéro : profil QA déterministe
            // même après plusieurs runs le même jour (limite 5/jour).
            SaveManager.Data.RewardedAdCountToday = 0;
            SaveManager.Data.RewardedAdDate =
                System.DateTime.UtcNow.ToString("yyyy-MM-dd");
            SaveManager.Save();

            game.UI.ShowShopTab(0);
            yield return WaitGame(0.8f);
            bool clicked = ClickButtonIn("ShopHero_santa", "Action");
            Check("boutique-clic-santa-verrouille", clicked);
            yield return WaitGame(0.8f);
            yield return CaptureNamed("qa-shop-offer");
            string options = AllButtonTexts();
            Check("proposition-options-completes",
                options.Contains("+25") && options.Contains("Club ELARUSH") &&
                options.Contains("Pass"),
                "options=" + options.Replace("\n", " / "));
            Check("proposition-sans-debit", EconomyManager.Instance.Stars == 100,
                "stars=" + EconomyManager.Instance.Stars);

            // Pub abandonnée : aucun crédit, compteur non consommé.
            int watchedBefore = RewardedAdService.WatchedToday;
            Check("pub-option-cliquable", ClickButtonContaining("+25"));
            yield return WaitGame(0.6f);
            yield return CaptureNamed("qa-ad-confirm");
            Check("pub-confirmation-explicite",
                ClickButtonContaining(Localization.IsFrench ? "REGARDER" : "WATCH"));
            // La simulation TEST dure 5 s TEMPS RÉEL (unscaled) : sous
            // rendu logiciel, attendre en temps de jeu la laisserait se
            // terminer. Cliquer Abandon dès son apparition (temps réel).
            bool abandonClicked = false;
            float abandonStart = Time.realtimeSinceStartup;
            while (!abandonClicked &&
                   Time.realtimeSinceStartup - abandonStart < 10f)
            {
                abandonClicked = ClickButtonContaining(
                    Localization.IsFrench ? "Abandonner" : "Give up");
                if (!abandonClicked)
                    yield return new WaitForSecondsRealtime(0.05f);
            }
            Check("pub-abandon-cliquable", abandonClicked);
            yield return WaitGame(0.6f);
            Check("pub-abandon-sans-recompense",
                EconomyManager.Instance.Stars == 100 &&
                RewardedAdService.WatchedToday == watchedBefore,
                "stars=" + EconomyManager.Instance.Stars +
                " watched=" + RewardedAdService.WatchedToday + "/" + watchedBefore);

            // Pub complétée : +25 exactement, compteur +1.
            game.UI.ShowShopTab(0);
            yield return WaitGame(0.8f);
            ClickButtonIn("ShopHero_santa", "Action");
            yield return WaitGame(0.8f);
            ClickButtonContaining("+25");
            yield return WaitGame(0.6f);
            ClickButtonContaining(Localization.IsFrench ? "REGARDER" : "WATCH");
            yield return CaptureNamed("qa-ad-watching");
            float waitStart = Time.realtimeSinceStartup;
            while (EconomyManager.Instance.Stars == 100 &&
                   Time.realtimeSinceStartup - waitStart < 30f)
            {
                if (_video) Capture("frame");
                yield return new WaitForSecondsRealtime(0.1f);
            }
            yield return WaitGame(0.5f);
            Check("pub-complete-plus25",
                EconomyManager.Instance.Stars == 125 &&
                RewardedAdService.WatchedToday == watchedBefore + 1,
                "stars=" + EconomyManager.Instance.Stars +
                " watched=" + RewardedAdService.WatchedToday);
            yield return CaptureNamed("qa-ad-rewarded");
        }

        // ================= Fusion abonnements + radio =================

        private IEnumerator FusionChecks(GameManager game)
        {
            // MetaHub onglet Boutique : le bouton Club redirige vers la
            // boutique principale (onglet Club) sans créer de droit legacy.
            Check("metahub-present", MetaHub.Instance != null);
            if (MetaHub.Instance != null)
            {
                MetaHub.Instance.ShowHub(2);
                yield return WaitGame(0.8f);
                yield return CaptureNamed("qa-metahub-shop");
                bool clicked = ClickButtonIn("Product_elarush_club_monthly", "Buy");
                yield return WaitGame(0.8f);
                Check("metahub-club-redirige-boutique-unique",
                    clicked && game.State == GameState.Shop &&
                    GameObject.Find("ClubPlan_PremiumMonthly") != null,
                    "state=" + game.State);
                Check("metahub-aucun-droit-legacy",
                    MetaStore.Data.ClubEndUtcTicks == 0 &&
                    MetaStore.Data.SeasonPassEndUtcTicks == 0 &&
                    !PremiumAccess.IsPremium);
                yield return CaptureNamed("qa-shop-club");
            }

            // Radio : achat TEST exige confirmation ; annuler ne débloque rien.
            RadioManager radio = RadioManager.Instance;
            Check("radio-presente", radio != null);
            if (radio != null)
            {
                radio.OpenMenu();
                yield return WaitGame(0.8f);
                bool clicked = ClickButtonContaining(
                    Localization.IsFrench ? "Acheter TEST" : "Buy TEST");
                yield return WaitGame(0.6f);
                bool confirmShown = GameObject.Find("RadioBuyConfirm") != null;
                yield return CaptureNamed("qa-radio-confirm");
                Check("radio-achat-confirmation", clicked && confirmShown);
                int ownedBefore = SaveManager.Data.OwnedRadioStations.Count;
                // Clic ciblé dans l'overlay de confirmation (pas un autre
                // « Annuler » de l'écran derrière), attente temps réel.
                GameObject confirm = GameObject.Find("RadioBuyConfirm");
                bool cancelClicked = false;
                if (confirm != null)
                {
                    foreach (Button b in
                        confirm.GetComponentsInChildren<Button>(true))
                    {
                        Text t = b.GetComponentInChildren<Text>(true);
                        if (t != null && t.text.Contains(
                            Localization.IsFrench ? "Annuler" : "Cancel"))
                        {
                            b.onClick.Invoke();
                            cancelClicked = true;
                            break;
                        }
                    }
                }
                yield return new WaitForSecondsRealtime(1.5f);
                Check("radio-annulation-sans-deblocage", cancelClicked &&
                    SaveManager.Data.OwnedRadioStations.Count == ownedBefore &&
                    GameObject.Find("RadioBuyConfirm") == null);
                radio.CloseMenu();
            }

            // P0-1 expiration : grants premium écrits puis abonnement
            // expiré -> réconciliation retire les clés unlock.
            AdminStore.Subscriptions.Subscribe(
                SubscriptionPlanId.SeasonPass, false);
            AdminStore.ApplyPremiumTestGrants();
            bool granted = SaveManager.Data.OwnedSkins.Contains(
                "frost:unlock:" + (int)CharacterId.Santa);
            AdminStore.Subscriptions.SimulateExpiration();
            AdminStore.ReconcilePremiumGrants();
            Check("expiration-pass-retire-grants", granted &&
                !PremiumAccess.IsPremium &&
                !SaveManager.Data.OwnedSkins.Contains(
                    "frost:unlock:" + (int)CharacterId.Santa),
                "granted=" + granted);
        }


        // ================= Signaux croisés intégration 3.1 =================

        private IEnumerator CrossSignalChecks(GameManager game)
        {
            // Héros masqué derrière la grille circuits, restauré à l'accueil.
            game.SetState(GameState.CircuitSelect);
            yield return WaitGame(0.8f);
            bool hiddenOnCircuits = game.Characters == null ||
                game.Characters.CurrentModel == null ||
                !game.Characters.CurrentModel.activeInHierarchy;
            Check("circuits-heros-masque", hiddenOnCircuits);
            yield return CaptureNamed("qa-circuits-sans-heros");
            game.SetState(GameState.Home);
            yield return WaitGame(0.8f);
            Check("accueil-heros-restaure",
                game.Characters != null && game.Characters.CurrentModel != null &&
                game.Characters.CurrentModel.activeInHierarchy);

            // Tenue Santa via la boutique UI : débit EconomyManager
            // TryBuySkin(CharacterId.Santa) au prix Santa, équipée.
            if (PremiumAccess.IsPremium) AdminStore.Subscriptions.ClearSimulation();
            AdminStore.RevertPremiumTestGrants();
            SaveManager.Data.OwnedSkins.Remove("4:1");
            SaveManager.Data.OwnedSkins.Remove("frost:skin:4:1");
            PlayerPrefs.DeleteKey("pnd_skin_santa_aurora");
            PlayerPrefs.DeleteKey("pnd_item_owned_santa_aurora");
            int santaPrice = EconomyManager.GetSkinPrice("santa", 1);
            SaveManager.Data.Stars = santaPrice + 100;
            SaveManager.Save();
            game.UI.ShowShopTab(1);
            yield return WaitGame(0.8f);
            bool chip = ClickButtonIn("ShopHeroChip_santa", "ShopHeroChip_santa");
            if (!chip)
            {
                GameObject chipGo = GameObject.Find("ShopHeroChip_santa");
                Button chipButton = chipGo != null
                    ? chipGo.GetComponent<Button>() : null;
                if (chipButton != null) { chipButton.onClick.Invoke(); chip = true; }
            }
            yield return WaitGame(0.8f);
            bool skinClicked = ClickButtonIn("Skin_santa_aurora", "ActionButton");
            yield return WaitGame(0.6f);
            bool confirmed = ClickButtonContaining(
                Localization.IsFrench ? "CONFIRMER" : "CONFIRM");
            yield return WaitGame(0.8f);
            // Capture boutique Club (libellés boutons plans).
            game.UI.ShowShopTab(6); // onglet Club (7 catégories V4)
            yield return WaitGame(0.8f);
            yield return CaptureNamed("qa-shop-club");
            game.UI.ShowShopTab(1);
            yield return WaitGame(0.5f);
            Check("boutique-santa-tenue-economy",
                chip && skinClicked && confirmed &&
                EconomyManager.Instance.Stars == 100 &&
                EconomyManager.Instance.IsSkinOwned(CharacterId.Santa, 1) &&
                EconomyManager.Instance.EquippedSkin(CharacterId.Santa) == 1,
                "prix=" + santaPrice + " stars=" +
                EconomyManager.Instance.Stars);
            yield return CaptureNamed("qa-shop-santa-skin");

            // Proposition Continuer game-over complète : échange ◆→★,
            // pub, Club, Pass, gratuit, retour (signal économie -> UI).
            yield return StartPlaying(game, CharacterId.Niko);
            game.Track.ClearObstaclesAhead(140f);
            SaveManager.Data.Stars = 0;
            SaveManager.Data.Gifts = 50;
            SaveManager.Save();
            game.Player.RegisterHit(ObstacleKind.ChristmasTrain,
                ContactKind.Front, "qa31-continue", game.Player.CurrentLane);
            bool over = false;
            yield return WaitUntil(() => game.State == GameState.GameOver,
                25f, video: false, result => over = result);
            yield return WaitGame(0.8f);
            // Soldes figés APRÈS le crédit des récompenses de fin de
            // course (sinon le solde repasse au-dessus du coût Continuer
            // et c'est la confirmation, pas la proposition, qui s'ouvre).
            SaveManager.Data.Stars = 0;
            SaveManager.Data.Gifts = 50;
            SaveManager.Save();
            bool continueClicked = false;
            GameObject continueGo = GameObject.Find("ContinueButton");
            Button continueButton = continueGo != null
                ? continueGo.GetComponent<Button>() : null;
            if (continueButton != null && continueButton.interactable)
            {
                continueButton.onClick.Invoke();
                continueClicked = true;
            }
            yield return WaitGame(0.8f);
            string options = AllButtonTexts();
            Check("gameover-continuer-proposition-complete",
                over && continueClicked && options.Contains("Pass") &&
                options.Contains("Club ELARUSH") && options.Contains("◆ 50"),
                "options=" + options.Replace("\n", " / "));
            yield return CaptureNamed("qa-gameover-continue-offer");
            ClickButtonContaining(Localization.IsFrench ? "Retour" : "Back");
            yield return WaitGame(0.5f);
        }

        // ================= Héros : sélection visible + course =================

        private IEnumerator HeroesSelectionAndRuns(GameManager game)
        {
            game.SetState(GameState.CharacterSelect);
            yield return WaitGame(1f);
            var order = CharacterCatalog.DisplayOrder;
            for (int i = 0; i < order.Length; i++)
            {
                string id = CharacterCatalog.IdString(order[i]);
                game.UI.FocusCharacter(i);
                yield return WaitGame(0.7f);
                string model = ModelName(game);
                Check("selection-visible-" + id,
                    model.ToLowerInvariant().Contains(id), "modele=" + model);
                yield return CaptureNamed("qa-select-" + id);
            }
            if (game.Characters != null) game.Characters.EndPreview();

            for (int i = 0; i < order.Length; i++)
            {
                string id = CharacterCatalog.IdString(order[i]);
                yield return StartPlaying(game, order[i]);
                string model = ModelName(game);
                Check("course-" + id,
                    game.State == GameState.Playing &&
                    model.ToLowerInvariant().Contains(id),
                    "modele=" + model + " state=" + game.State);
                yield return CaptureNamed("qa-run-" + id);
                game.SetState(GameState.Home);
                yield return WaitGame(0.5f);
            }
        }

        // ================= Collisions trains réelles =================

        private IEnumerator TrainStaticFront(GameManager game)
        {
            yield return StartPlaying(game, CharacterId.Niko);
            game.Track.ClearObstaclesAhead(140f);
            int lane = game.Player.CurrentLane;
            game.Track.DebugSpawnObstacle(ObstacleKind.ChristmasTrain, lane,
                20f, 20f, false, false);
            yield return WaitGame(0.7f, video: true);
            yield return CaptureNamed("qa-train-static-approach");
            bool over = false;
            yield return WaitUntil(() => game.State == GameState.GameOver,
                25f, video: true, result => over = result);
            Check("train-statique-face-capture", over, "state=" + game.State);
            yield return CaptureNamed("qa-train-static-fatal");
        }

        private IEnumerator TrainIncomingFront(GameManager game)
        {
            yield return StartPlaying(game, CharacterId.Niko);
            game.Track.ClearObstaclesAhead(140f);
            int lane = game.Player.CurrentLane;
            ObstacleView view = game.Track.DebugSpawnObstacle(
                ObstacleKind.ChristmasTrain, lane, 30f, 20f, false, true);
            Check("train-arrivant-spawn",
                view != null && view.Motion == ObstacleMotion.IncomingTrain);
            yield return WaitGame(0.7f, video: true);
            yield return CaptureNamed("qa-train-incoming-approach");
            bool over = false;
            yield return WaitUntil(() => game.State == GameState.GameOver,
                25f, video: true, result => over = result);
            Check("train-arrivant-face-capture", over, "state=" + game.State);
            yield return CaptureNamed("qa-train-incoming-fatal");
        }

        private IEnumerator TrainSideEject(GameManager game)
        {
            yield return StartPlaying(game, CharacterId.Niko);
            // Voie centrale garantie pour avoir un flanc + voie d'éjection.
            yield return MoveToLane(game, 0);
            game.Track.ClearObstaclesAhead(140f);
            int trainLane = 1;
            ObstacleView view = game.Track.DebugSpawnObstacle(
                ObstacleKind.ChristmasTrain, trainLane, 10f, 30f, false, false);
            // Attendre que le corps du train soit à hauteur du joueur
            // (front passé), puis changer de voie contre le flanc.
            bool beside = false;
            yield return WaitUntil(
                () => view != null && view.transform.position.z -
                      view.Length * 0.5f < -3f,
                20f, video: true, result => beside = result);
            Check("train-flanc-a-hauteur", beside);
            game.Player.MoveRight();
            yield return WaitGame(1.6f, video: true);
            Check("train-flanc-ejection-sans-capture",
                game.State == GameState.Playing &&
                game.Player.CurrentLane != trainLane,
                "state=" + game.State + " lane=" + game.Player.CurrentLane +
                " chaserClose=" + game.Player.IsChaserClose);
            yield return CaptureNamed("qa-train-side-eject");
        }

        private IEnumerator TrainRampRoof(GameManager game)
        {
            yield return StartPlaying(game, CharacterId.Niko);
            yield return MoveToLane(game, 0);
            game.Track.ClearObstaclesAhead(140f);
            game.Track.DebugSpawnObstacle(ObstacleKind.ChristmasTrain, 0,
                22f, 30f, true, false);
            float maxGround = 0f;
            float start = Time.time;
            float lastCapture = 0f;
            while (Time.time - start < 12f && game.State == GameState.Playing)
            {
                // Captures espacées : chaque screenshot fige le rendu
                // logiciel ~1 s et fausserait la montée de rampe.
                if (_video && Time.realtimeSinceStartup - lastCapture > 0.35f)
                {
                    Capture("frame");
                    lastCapture = Time.realtimeSinceStartup;
                }
                maxGround = Mathf.Max(maxGround, game.Player.GroundHeight);
                if (maxGround > 2f && game.Player.GroundHeight > 2f)
                    break;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            Check("rampe-toit-couru",
                maxGround > 2f && game.State == GameState.Playing,
                "solMax=" + maxGround.ToString("F2") +
                " state=" + game.State);
            yield return CaptureNamed("qa-train-roof");
            yield return WaitGame(1.2f, video: true);
            Check("toit-sans-capture", game.State == GameState.Playing,
                "state=" + game.State + " sol=" +
                game.Player.GroundHeight.ToString("F2"));
        }

        // ================= Poursuite une-erreur =================

        private IEnumerator ChaseOneErrorRecovery(GameManager game)
        {
            yield return StartPlaying(game, CharacterId.Niko);
            game.Track.ClearObstaclesAhead(140f);
            HitOutcome outcome = game.Player.RegisterHit(
                ObstacleKind.JumpBarrier, ContactKind.Front, "qa31",
                game.Player.CurrentLane);
            yield return WaitGame(0.8f, video: true);
            Check("une-erreur-givre-proche",
                outcome == HitOutcome.Stumbled && game.Player.IsChaserClose &&
                game.State == GameState.Playing,
                "outcome=" + outcome + " phase=" + game.Player.ChasePhase);
            yield return CaptureNamed("qa-chase-close");
            // Course propre : dégager devant, laisser la fenêtre expirer.
            float start = Time.time;
            while (game.Player.IsChaserClose && Time.time - start < 20f &&
                   game.State == GameState.Playing)
            {
                game.Track.ClearObstaclesAhead(70f);
                if (_video) Capture("frame");
                yield return new WaitForSecondsRealtime(0.1f);
            }
            Check("une-erreur-recuperation-pardon",
                !game.Player.IsChaserClose && game.State == GameState.Playing,
                "phase=" + game.Player.ChasePhase +
                " duree=" + (Time.time - start).ToString("F1"));
            yield return CaptureNamed("qa-chase-recovered");
        }

        private IEnumerator ChaseSecondErrorCapture(GameManager game)
        {
            yield return StartPlaying(game, CharacterId.Niko);
            game.Track.ClearObstaclesAhead(140f);
            HitOutcome first = game.Player.RegisterHit(
                ObstacleKind.JumpBarrier, ContactKind.Front, "qa31",
                game.Player.CurrentLane);
            // Laisser passer la grâce (1,35 s) mais rester dans la fenêtre.
            float start = Time.time;
            while (Time.time - start < 2.2f && game.State == GameState.Playing)
            {
                game.Track.ClearObstaclesAhead(70f);
                if (_video) Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
            }
            Check("deux-erreurs-premiere-comptee",
                first == HitOutcome.Stumbled && game.Player.IsChaserClose,
                "first=" + first);
            HitOutcome second = game.Player.RegisterHit(
                ObstacleKind.JumpBarrier, ContactKind.Front, "qa31",
                game.Player.CurrentLane);
            bool over = false;
            yield return WaitUntil(() => game.State == GameState.GameOver,
                25f, video: true, result => over = result);
            Check("deuxieme-erreur-capture",
                second == HitOutcome.Fatal && over,
                "second=" + second + " state=" + game.State);
            yield return CaptureNamed("qa-chase-second-error-capture");
        }

        // ================= Helpers =================

        private static string ModelName(GameManager game)
        {
            return game.Characters != null && game.Characters.CurrentModel != null
                ? game.Characters.CurrentModel.name : "<aucun>";
        }

        private IEnumerator StartPlaying(GameManager game, CharacterId id)
        {
            if (game.Characters != null)
            {
                game.Characters.GrantCharacter(id, false);
                game.Characters.TrySelectCharacter(id, -1, false);
            }
            game.StartRun();
            bool playing = false;
            yield return WaitUntil(() => game.State == GameState.Playing,
                40f, video: false, result => playing = result);
            if (!playing)
                Debug.LogWarning("[Qa31] StartPlaying timeout " + id +
                                 " state=" + game.State);
            yield return WaitGame(0.6f);
        }

        private IEnumerator MoveToLane(GameManager game, int lane)
        {
            int guard = 0;
            while (game.Player.CurrentLane != lane && guard++ < 4)
            {
                if (game.Player.CurrentLane < lane) game.Player.MoveRight();
                else game.Player.MoveLeft();
                yield return WaitGame(0.45f);
            }
        }

        /// <summary>Attente en temps de JEU (rendu logiciel lent).</summary>
        private IEnumerator WaitGame(float seconds, bool video = false)
        {
            float start = Time.time;
            float realtimeCap = 0f;
            while (Time.time - start < seconds && realtimeCap < 90f)
            {
                if (video && _video) Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
                realtimeCap += 0.05f;
            }
        }

        private IEnumerator WaitUntil(Func<bool> condition, float timeoutGame,
            bool video, Action<bool> result)
        {
            float start = Time.time;
            float realtimeCap = 0f;
            while (!condition() && Time.time - start < timeoutGame &&
                   realtimeCap < 180f)
            {
                if (video && _video) Capture("frame");
                yield return new WaitForSecondsRealtime(0.05f);
                realtimeCap += 0.05f;
            }
            result(condition());
        }

        private static string ButtonText(Button button)
        {
            Text label = button.GetComponentInChildren<Text>(true);
            return label != null ? label.text : "";
        }

        private static string AllButtonTexts()
        {
            var texts = new List<string>();
            foreach (Button b in FindObjectsByType<Button>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                texts.Add(ButtonText(b));
            return string.Join("\n", texts.ToArray());
        }

        private static bool ClickButtonContaining(string needle)
        {
            foreach (Button b in FindObjectsByType<Button>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!b.interactable) continue;
                if (ButtonText(b).IndexOf(needle,
                        StringComparison.OrdinalIgnoreCase) < 0) continue;
                b.onClick.Invoke();
                return true;
            }
            Debug.LogWarning("[Qa31] Bouton introuvable : " + needle);
            return false;
        }

        private static bool ClickButtonIn(string parentName, string buttonName)
        {
            GameObject parent = GameObject.Find(parentName);
            if (parent == null)
            {
                Debug.LogWarning("[Qa31] Parent introuvable : " + parentName);
                return false;
            }
            foreach (Button b in parent.GetComponentsInChildren<Button>(true))
            {
                if (b.gameObject.name != buttonName || !b.interactable) continue;
                b.onClick.Invoke();
                return true;
            }
            Debug.LogWarning("[Qa31] Bouton " + buttonName +
                             " introuvable dans " + parentName);
            return false;
        }

        private void ReportMetrics()
        {
            Renderer[] renderers =
                FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int active = 0;
            var byRoot = new Dictionary<string, int>();
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                    continue;
                active++;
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
            Debug.Log("[Qa31Metrics] renderers=" + renderers.Length +
                      " renderersActifs=" + active + " parRacine: " +
                      breakdown + "resolution=" + Screen.width + "x" +
                      Screen.height);
        }

        private IEnumerator CaptureNamed(string label)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_outDir, label + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[Qa31Capture] " + path);
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.3f);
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
