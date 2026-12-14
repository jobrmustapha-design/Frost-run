# V4 — Agent 1/6 Gameplay (difficulté, Continuer, véhicules/pouvoirs)

Périmètre respecté : `Assets/_Project/Scripts/Gameplay/*`,
`tools/logic-tests/*`, ce rapport. `Tracks/ObstacleView.cs` : aucun
changement nécessaire (mouvements/télégraphes existants préservés).
Aucun commit (intégrateur final). Aucune voix ajoutée (phrases texte
`EmitPhrase` uniquement, comme l'existant). Dépenses : 0.

## 1. Difficulté progressive par paliers — `DifficultyDirector.cs` (nouveau, pur)

7 paliers documentés dans le fichier (ancres interpolées linéairement,
aucun saut brutal) :

| # | Palier | Début | Vitesse réf. | Intervalle | Contenu |
|---|---|---|---|---|---|
| 0 | Découverte | 0 m | 11,0 m/s | 0,95 s | tutoriel, wagon 110 m, train 170 m |
| 1 | Échauffement | 250 m | 14,4 m/s | 0,89 s | triples, mobiles 300/320 m, séquences 380 m, trains arrivants 450 m |
| 2 | Rythme | 700 m | 18,6 m/s | 0,80 s | passages étroits, doubles dominants |
| 3 | Trains | 1 500 m | 22,4 m/s | 0,71 s | trains longs/arrivants, couloirs dangereux |
| 4 | Haute vitesse | 3 000 m | 24,5 m/s | 0,64 s | combinaisons denses 2-3 voies |
| 5 | Expert | 5 500 m | 24,9 m/s | 0,61 s | mobiles quasi systématiques |
| 6 | Légende | 10 000 m | 25,0 m/s | 0,60 s | plafond constant (saturation) |

Vitesse réf. = circuit 11→25 m/s ; formule unique
`DifficultyDirector.SpeedAt(distance, base, max, multiplicateurCircuit)`
(utilisée par `TrackManager.SpeedAtDistance`, identique à GameManager).
`TrackPlanner` consomme `ParamsAt(distance)` : intervalle, fréquences
train/wagon/triple/double/esquive, échelle mobiles, trains arrivants,
séquences, passages étroits. `PlannedBeat.TierIndex` +
`TrackManager.CurrentTier` exposés au HUD.

Justice (prouvée, pas déclarée) :
- intervalle plancher 0,60 s, variation d'espacement jamais en dessous ;
- **validation à vitesse majorée ×1,25** : chaque rangée est validée
  comme si le joueur arrivait avec le boost de zone néon — le boost ne
  peut plus rendre une rangée impossible ;
- plafond d'espacement en mètres proportionnel à la vitesse (avant :
  15,5 m fixes écrasaient l'intervalle à 0,49 s sur le circuit le plus
  rapide, 31,9 m/s) ;
- rangée vidée par la dégradation = re-remplie d'un obstacle
  franchissable (route jamais vide, invariant historique) ;
- vitesse plafonnée au MaxSpeed du circuit, paramètres constants
  après 10 000 m.

Preuves (`tools/logic-tests/GameplayV4Tests.cs`, validateur indépendant) :
- suite historique : 123 764 rangées, **0 impossible, 0 vide,
  0 chevauchement**, espacement max 16,5 m, densité 14,6/100 m
  (base 3.1.1 : 15,1 ; seuil test 14) ;
- circuit le plus rapide (12,5→28,5 ×1,12), 15 330 rangées par palier :
  **0 impossible, 0 vide**, dt min 0,600 s, densité temporelle
  2,75 → 3,74 obstacles/s (palier 1 → 6), mobiles 25 % → 34 % ;
- à vitesse boostée ×1,25 : 8 rangées/15 330 exigent la vitesse de
  progression (obstacle unique re-rempli), 0 repli garanti.

## 2. CONTINUER après collision — `ContinueSystem.cs` (nouveau, pur) + reprise réelle

Politique (`ContinuePolicy` / `RunContinueTracker`, testée) :
- **limite 3 continuations/course, 4 Premium** ;
- étoiles : 25/50/75/100 (grille historique conservée) ;
- pub récompensée volontaire : **1 par course** ;
- Premium : **1 offerte par course** + limite relevée ;
- raisons de refus explicites (`ContinueRefusal`) pour l'UI ;
- **aucun achat automatique** : évaluer ne consomme rien, `TryUse`
  n'enregistre qu'après confirmation explicite + paiement/pub validés.

Reprise au dernier emplacement (branchée dans le flux existant) :
- instantané capturé à la capture, avant les effets du crash
  (`PlayerController.CaptureRunSnapshot` : voie, circuit, distance,
  vitesse, score, collectés, combo, jauge, charges, timers de tous les
  pouvoirs/véhicules) ;
- `PlayerController.Revive()` (appelé par `GameManager.ContinueWithStars`
  existant) restaure désormais l'instantané : voie du dernier
  emplacement, pouvoirs/véhicules avec temps restant, fenêtre Givre
  refermée, grâce 2,2 s. Score/distance/circuit/collectés vivent dans
  GameManager et n'étaient déjà pas réinitialisés ;
- `TrackManager.PrepareContinueResume(clearMeters, preferredLane)`
  dégage les obstacles, invalide les boîtes périmées et choisit la voie
  sûre la plus proche de la voie capturée ;
- `ContinueResume.ValidateResume` vérifie circuit/distance/score.

API pour UI/boutique/intégrateur (branchement restant, hors périmètre) :
```csharp
var tracker = game.Player.RunContinues; // réinitialisé à chaque course
ContinueOffer offer = tracker.Offer(
    PremiumAccess.IsPremium, economy.Stars, RewardedAdService.CanWatch);
// afficher offer.StarCost / AdOptionAvailable / PremiumFreeAvailable
// confirmation étoiles : SpendStars(offer.StarCost) puis
//   tracker.TryUse(ContinueMethod.Stars, isPremium, adAvailable)
//   puis le flux existant ContinueWithStars() SANS re-débiter
//   (ou nouveau ContinueWithMethod(method) côté GameManager)
// pub terminée : tracker.TryUse(ContinueMethod.RewardedAd, ...)
// tap Premium : tracker.TryUse(ContinueMethod.PremiumFree, ...)
```
Limite honnête : tant que GameManager/UI ne consultent pas le tracker
avant débit, la limite 3/4 n'est pas appliquée dans le flux actuel
(le refus après débit dans `Revive()` laisserait le joueur payé et
mort : je ne l'ai pas fait). L'offre, les coûts et la comptabilité
sont prêts et testés ; il manque 3 appels côté intégrateur.

## 3. Véhicules / super-pouvoirs — `PowerCatalog.cs` (nouveau, pur) + effets réels

17 entrées, toutes `EffectWired = true`, toutes obtenables
gratuitement en course (tirage pondéré `SpawnWeight` dans
`TrackManager.PlacePowerUp` + cadeau mystère), effet complet niveau 0.
Améliorations 5 niveaux, étoiles du jeu uniquement : +15 % durée/niveau
(plafond +75 %), grille historique 300/600/1 000/1 600/2 500 ×
`CostScale` (véhicules 1,2-1,5). Ids historiques
`magnet/shield/boots/score_x2` conservés : niveaux déjà achetés valides.
`PowerUpManager` lit durées/noms depuis le catalogue (source unique),
`UpgradeLevelOf`, `UpgradedUses`, `ActivateCatalog(id)` pour la boutique.

Véhicules (nouveaux types Frost 10-14, visuels procéduraux
`VehicleVisuals.cs` ride + pickup, même style que hoverboard/avion) :
- **trottinette** 8 s : vitesse, protection 1 crash, saut libre, voies vives ;
- **hoverboard** 10 s : existant, désormais améliorable ;
- **skate** 7 s : vitesse, protection, double saut en ride, voies très vives ;
- **moto** 6 s : vitesse, protection 1 crash (**2 charges dès niveau 3**) ;
- **véhicule volant** 10 s : vol bas (3,10 m) et long ;
- **mini-avion** 8 s : existant, désormais améliorable ;
- **jetpack** 7 s : vol haut dorsal.

Pouvoirs : accélération fusée (existant, améliorable), **turbo** 1,6 s
(rafale + invincibilité 1 s), bouclier, aimant, **double saut** 10 s,
vol (véhicules volants), **ralenti du temps** 5 s réelles
(timeScale 0,65, prioritaire : jamais pendant la capture de Givre,
restauré en pause/crash/fin), **résurrection** (charge qui annule une
capture : obstacles dégagés, grâce 2,5 s, ne compte pas comme
continuation ; 1/2/3 charges niveaux 0/3/5), protection
(invincibilité, améliorable), multiplicateur x2, super saut.
Pas de glissade en véhicule/vol (esquive par voies/saut), comme
l'hoverboard existant.

Limite honnête : les pickups V4 utilisent un visuel dédié construit
côté gameplay car `CollectibleFactory` (hors périmètre) ne connaît pas
encore les types 10-18 et rendrait une pièce étoile trompeuse. Quand
l'agent graphique les ajoutera à la factory, retirer le bloc de
remplacement dans `TrackManager.SpawnCollectible`.

## 4. Préservé (testé)

Collisions solides trains (face = capture sauf protection + éjection,
jamais traversé même sprint/invincibilité), une erreur = Givre proche,
2e = capture, course propre 7 s = pardon, aucune voix. Tests de
préservation ajoutés dans `GameplayV4Tests.PreservationTests`.

## Preuves d'exécution

- `tools/validation/validate.sh` : **compilation OK, 0 erreur,
  0 avertissement** (tous les scripts contre stubs).
- `tools/logic-tests` : **408 OK, 5 échecs préexistants hors
  périmètre** (abonnement grâce ×3, radio ×2 — agents parallèles ;
  mêmes échecs avant mes changements). Tous les tests gameplay
  (planner, collisions, V4) passent. J'ai ajouté l'include
  `MetaStore.cs` au csproj de tests (le fichier existait, l'include
  manquait et cassait toute la suite).
- Non testé ici : rendu Unity réel des nouveaux visuels, sensations
  véhicules/ralenti sur appareil, flux Continuer pub/Premium de bout
  en bout (branchement intégrateur ci-dessus). À valider en QA
  appareil avant de déclarer terminé au sens Mustapha.

## Fichiers

Nouveaux : `Gameplay/DifficultyDirector.cs`, `Gameplay/ContinueSystem.cs`,
`Gameplay/PowerCatalog.cs`, `Gameplay/VehicleVisuals.cs` (+ .meta),
`tools/logic-tests/GameplayV4Tests.cs`, ce rapport.
Modifiés : `Gameplay/TrackPlanner.cs`, `Gameplay/PlayerController.cs`,
`Gameplay/PowerUpManager.cs`, `Gameplay/TrackManager.cs`,
`tools/logic-tests/Program.cs`, `tools/logic-tests/logic-tests.csproj`.
