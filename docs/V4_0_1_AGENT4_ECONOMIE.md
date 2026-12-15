# FROST RUN 4.0.1 — Agent 4/6 : économie, missions, performance

Périmètre édité : `Meta/`, `Services/` (économie/missions/save/pub),
`Core/AdaptiveQuality.cs`, `Core/FrameRateManager.cs`, tests logiques.
Aucun fichier UI/UIManager, Gameplay, Tracks, HeroReactionHud touché.
Aucune donnée supprimée, aucun prix/montant modifié.

## Bugs corrigés (dans le périmètre)

1. **CONTINUER comptait la course plusieurs fois** (`MissionManager.NotifyRun`).
   `GameOver` appelle `NotifyRun` à chaque crash avec les totaux cumulés de
   la course ; un CONTINUER ré-ajoutait distance/cadeaux/étoiles/frôlements,
   `TotalRuns`, la progression missions, l'XP de course et les +5 XP de
   saison. Désormais seul le **delta** depuis le dernier crash de la même
   course est comptabilisé ; `TotalRuns`/mission courses/+5 saison une fois
   par course. `BeginRun()` public pour un découpage exact (patch GameManager
   ci-dessous) ; repli sans lui : une baisse des compteurs = nouvelle course.
2. **Récompenses Meta exactement une fois** (`MetaLogic.RewardId`,
   `MetaHub.CreditReward`). Onboarding/calendrier/coffre/hebdo créditaient
   save.json puis marquaient meta.json : un crash entre les deux rouvrait la
   récompense. Crédit désormais via `TryCreditRewardOnce` (crédit + marque,
   même écriture) ; toast sans montant si déjà crédité. Packs TEST
   répétables inchangés (crédit immédiat).
3. **Pièces : source unique SaveData** (`SaveData.Coins`,
   `EconomyManager.Coins/AddCoins/SpendCoins`). Migration unique du solde
   PlayerPrefs `pnd_coins` (importé puis remis à 0, aucune perte), dormante
   tant que l'UI ne délègue pas (patch UI ci-dessous, requis).
   Pièces bonus de mission (`max(10, étoiles/2)`, montant déjà annoncé par
   l'UI) créditées par `MissionManager.Claim(id, out coins)` dans la même
   écriture anti-double que les étoiles/XP ; XP de saison non versé si le
   registre refuse (avant : versé avant le contrôle).
4. **Achats/échanges atomiques** (`EconomyManager.ExecutePurchase`,
   `TryExchange`). Avant : `SpendStars` sauvegardait le débit, puis l'octroi
   était sauvegardé après (crash = payé, pas possédé) ; échange =
   `AddGifts(-x)` puis `AddStars(+y)` (crédit possible sans débit).
   `TryBuySkin` (legacy + Santa) passé en atomique, rollback si octroi refusé.
5. **Pub récompensée atomique + anti double-callback**
   (`RewardedAdService.CompleteWatch`) : compteur et +25 dans la même
   écriture immédiate (avant : compteur sauvegardé, étoiles après) ; second
   appel < 2 s après un crédit ignoré (aucun visionnage complet ne tient
   en 2 s). Provider AdMob déjà gardé (callback unique, montant strict 25).
6. **Performance Redmi — écritures flash** (`SaveManager.SaveCoalesced/
   FlushPending`). Chaque pièce/cadeau collecté écrivait save.json en entier
   (JSON x2 + SHA-256 + tmp + copie .bak), plusieurs fois/seconde. Crédits de
   course coalescés (max 1 écriture / 1,5 s) ; débits, claims, achats, pub
   restent immédiats. Flush sur pause/focus/quit (`MetaHub`, toujours vivant),
   fin de course (`NotifyRun` sauvegarde) et tout `Save()` direct. Perte max
   en kill brutal sans pause : crédits des ~1,5 dernières secondes.
7. **Sauvegarde fermeture/veille** : `MetaHub.OnApplicationPause/Focus/Quit`
   flush missions (sauts/pouvoirs comptés en direct, avant perdus si
   fermeture sans fin de course) + crédits en attente + meta.json.
8. **Veille/reprise performance** (`AdaptiveQuality`, `FrameRateManager`) :
   la frame de reprise (dt de plusieurs minutes) dégradait la qualité d'un
   palier et/ou baissait la cadence Auto, EMA au plafond. Frame dt > 0,25 s
   ignorée + warmup réarmé : retour d'arrière-plan à qualité/cadence égales.
9. **Robustesse soldes** : plafond anti-overflow 999 999 999 (un ajout int
   énorme passait en négatif puis Sanitize remettait à 0), registre
   anti-double dédoublonné, cache du contrôle de période missions (appelé à
   chaque saut ; expire au plus tard à minuit UTC, aucun reset retardé).

## Vérifié sans bug (aucun changement)

- Soldes étoiles/cadeaux : source unique SaveData, débit refusé si
  insuffisant/négatif, persistance immédiate des débits.
- Missions jour/hebdo/saison/défis/succès : resets UTC (jour, semaine ISO,
  mois), déjà réclamées persistées par période + registre, premium gardé,
  montants annoncés = `RewardStars` crédités (tests non-régression 4.0.1).
- Paliers de saison : anti-double registre + listes, premium gardé.
- CONTINUER : coût annoncé 25/50/75/100 = coût débité (tracker consulté
  avant débit, remboursement si `TryUse` refuse, état GameOver = anti
  double-tap), pub 1/course, Premium 1 offerte, limite 3/4.
- Fin de course : étoiles/cadeaux annoncés = sommes réellement créditées
  (`RunStars/RunGifts` incrémentés du montant accordé, multiplicateurs
  circuit/OWNER/Premium x2 inclus via `RollReward`).
- Abonnements TEST : confirmation à jeton unique, déjà possédé refusé,
  Lifetime jamais écrasé/expiré, aucun droit sans confirmation.
- Héros/tenues boutique : prix affichés issus des mêmes catalogues que les
  débits (CharacterCatalog, GetSkinPrice + surcharge OWNER).
- Analytics locale bornée (rotation 512 Ko), pas de croissance mémoire.

## Patchs requis hors périmètre (non édités, précis)

### UI — requis pour les pièces (sinon double source)
1. `UI/UiIntegration.cs` `Coins/AddCoins/SpendCoins` : déléguer à
   `EconomyManager.Instance.Coins/AddCoins/SpendCoins` (déclenche la
   migration PlayerPrefs). Sans ce patch, les pièces de mission existent
   dans SaveData pendant que l'UI affiche/crédite encore PlayerPrefs.
2. `UI/UIManager.cs` `ClaimMission` (branche Real) : supprimer
   `UiIntegration.AddCoins(coins)` (déjà créditées par MissionManager) ;
   toast inchangé. Sans ce patch : double crédit pièces à la migration.
3. `UI/UIManager.cs` `AddStars/AddGifts` : `CallMethod` ignore le bool de
   `SpendStars/SpendGifts` — un débit refusé (solde insuffisant) est traité
   comme payé, l'article est octroyé gratuitement dès qu'un appelant n'a pas
   pré-vérifié (accessoire, bonus, échanges de complétion). Remplacer par
   `TryCallMethod` + contrôle du bool, ou mieux `EconomyManager.
   ExecutePurchase/TryExchange` dans les exécuteurs boutique/échange/
   complétion CONTINUER. Idem exécuteurs sans re-contrôle de possession/
   niveau (accessoire, upgrade) : re-vérifier dans l'exécuteur (sélection
   en attente rouverte après crédit).
4. Étiquette échange de complétion : affiche `◆ X → ★ <prix>` alors que
   `lots*200` étoiles sont créditées — annoncer le montant crédité.
5. Paliers de saison : boutons RÉCLAMER actifs même palier déjà réclamé
   (tap = erreur) — libellé « ✓ RÉCLAMÉ » + désactiver.

### Core/Gameplay — 1 ligne + 1 bug annoncé≠crédité
6. `Core/GameManager.cs` `StartRun` : ajouter `if (Missions != null)
   Missions.BeginRun();` (découpage exact des courses pour le delta
   anti-double ; sans elle le repli par baisse des compteurs s'applique).
7. **Tempête de neige « Pièces x2 » annoncée, jamais créditée** :
   `PowerUpManager.CoinMultiplier` n'est lu nulle part ; `GameManager.
   CollectItem` crédite `RollReward(base)` sans le multiplicateur.
   Patch : multiplier la base par `PowerUpManager.Instance.CoinMultiplier`
   (ou le montant accordé) dans CollectItem, RunStars/RunGifts inclus.
8. `Gameplay/EffectsManager.cs` neige : `SetAmbientSnow` appelé chaque
   LateUpdate par GameBootstrap, `Clear()` répété chaque frame quand
   désactivée ; early-out si (enabled, intensité) inchangés, Clear seulement
   en transition, couper le module Noise aux paliers qualité ≥ 2.
9. `Gameplay/CharacterManager.TryUnlock` et
   `Characters/WardrobeCatalog.TryUnlockOutfit/Accessory` : passer par
   `EconomyManager.ExecutePurchase` (débit+octroi une écriture) au lieu de
   Spend puis AddKey+Save.

### Note économie (décision, pas un bug corrigé)
- Circuit à multiplicateur 0,9 : une pièce peut accorder 0 étoile
  (report fractionnaire, total de course = 0,9x). Cohérent avec le
  multiplicateur annoncé sur la carte circuit, mais ressenti « pièce sans
  récompense ». À trancher par Mustapha, aucun changement arbitraire fait.

## Tests réels

- `tools/logic-tests` (dotnet, sans Unity) : **482 OK / 0 échec**, dont
  35 nouveaux `Economy401Tests` (migration pièces, échanges/achats
  atomiques + rollback, crédit unique pièces, coffre après crash simulé,
  coalescence+flush, plafond, CONTINUER delta, claim mission pièces,
  redémarrage). Commande : `cd tools/logic-tests &&
  ~/workspace/tools/dotnet/dotnet run -c Release`.
- Compilation complète des scripts contre stubs
  (`tools/validation/validate.sh`, dotnet dans le PATH) : **OK, 0 warning**.
- Non testable ici : fluidité/mémoire réelles sur le Redmi de Mustapha,
  reprise après veille sur appareil, pub AdMob réelle. À valider sur
  l'APK 4.0.1 (overlay FPS existant : cible/frameMs/p95/palier qualité).
