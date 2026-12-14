# FROST RUN V4 — Agent 5/6 : Boutique, économie, abonnements

Statut : implémenté dans le périmètre Agent 5, tests logiques verts
(49/49, voir §9). **Rien n'est VALIDÉ PAR MUSTAPHA.** Dépenses : 0.
Billing store toujours **non branché** : tout achat € reste une
**simulation étiquetée TEST**, jamais présentée comme réelle.

Périmètre touché (exclusif) : `Services/EconomyManager.cs`,
`Services/SubscriptionService.cs`, `Services/MissionManager.cs`,
`Services/SaveManager.cs`, `Services/ScoreManager.cs`, `Meta/*`
(`MetaConfig`, `MetaLogic`, `MetaHub`, `MetaStore`),
`Admin/AdminStore.cs`, ce document. Aucun autre fichier modifié.

## 1. Boutique 7 catégories — cartes données complètes

`EconomyManager.BuildShopCards()` (ou `ShopCards(category)`) retourne
toutes les cartes prêtes à afficher : `Id`, catégorie, nom FR/EN,
description FR/EN, avantages FR/EN, prix (étoiles/cadeaux/€ + libellé),
statut **possédé / disponible / verrouillé** (+ raison du verrouillage),
`Affordable` selon les soldes temps réel, `IsTestSimulation` pour tout
prix €. L'UI boutique doit lire ces cartes (plus de copies locales de
prix : prix affiché == prix débité).

| # | Catégorie (`ShopCategory`) | Contenu | Source unique des prix |
|---|---|---|---|
| 1 | Héros | 5 héros (rareté, pouvoir, circuit) | `CharacterCatalog.UnlockCost` (+ surcharge OWNER) |
| 2 | Tenues | 3 tenues × 5 héros | `EconomyManager.GetSkinPrice` (Santa 600/1 500, autres 400/1 000) |
| 3 | Bonus | 4 améliorations (aimant/bouclier/bottes/score x2, 5 niveaux) + 4 accessoires | `MetaConfig.BonusCards` |
| 4 | Monnaies | 4 échanges + pack démarrage + 2 packs étoiles (TEST) | `MetaConfig.CurrencyCards` |
| 5 | Véhicules / pouvoirs | 6 traîneaux (pouvoirs héros sur les cartes héros) | `MetaConfig.Sleds` |
| 6 | Audio / radio | 6 stations (3 gratuites, 3 premium verrouillées avec raison) | `RadioCatalog` |
| 7 | Club Premium | Frost Club, Season Pass, Lifetime + suppression des pubs | `SubscriptionCatalog.Offers` |

## 2. Trois offres réellement différentes + comparateur

Source unique : `SubscriptionCatalog` (plans, avantages, comparateur).
`SubscriptionCatalog.Offers` = les **3 seules** offres vendables.

| Critère | Frost Club | Season Pass | Frost Lifetime |
|---|---|---|---|
| Prix | **3,49 €/mois** | **5,99 € / 30 jours** | **19,99 € une seule fois** |
| Durée | 1 mois renouvelable | 30 jours puis fin auto | **À vie, sans date de fin** |
| Type | Abonnement mensuel | Achat unique temporaire | **Achat unique définitif** |
| Héros + circuits | 5 + 9 | 5 + 9 (30 j) | 5 + 9 + futurs, à vie |
| Tenues | Toutes incluses | Non incluses (récompenses de saison à gagner) | Toutes incluses, à vie |
| Progression saisonnière premium | Incluse | **Incluse — cœur du pass** | Incluse chaque saison, à vie |
| Étoiles/cadeaux course | x2 | x2 (30 j) | x2, à vie |
| Pub forcée / radios premium | Aucune / incluses | Non inclus | Aucune / incluses, à vie |
| Renouvellement | Automatique mensuel | **Aucun** | **Aucun, jamais** |
| Résiliation | À tout moment, droits jusqu'à fin du mois payé | Rien à résilier | Rien à résilier, **droits jamais expirés** |
| Essai | 7 jours (store, si éligible) | Non | Non |

Comparateur complet en code : `SubscriptionCatalog.Comparator`
(11 lignes prix/durée/type/avantages/renouvellement/résiliation/essai,
FR+EN) — l'UI l'affiche tel quel, aucun texte prix en dur ailleurs.

**Lifetime n'est pas un annuel** : l'ancien Club annuel 19,99 €/an est
retiré de la vente (`PremiumYearly` legacy, `Sellable=false`, absent des
offres, du comparateur et de `MetaConfig.Products`, souscription
refusée). Un détenteur legacy garde ses droits jusqu'au terme déjà
payé, **sans renouvellement automatique** (coupé dans `Refresh()`),
puis choisit une des 3 offres. Lifetime actif = définitif : résiliation
sans effet, expiration/renouvellement simulés refusés, aucune
rétrogradation vers Club/Pass possible, horloge +10 ans sans expiration
(testé). Seul un remboursement store (futur) retirerait les droits,
comme partout.

**Season Pass distinct** : son cœur est la progression saisonnière
premium (missions saisonnières premium + piste premium de paliers,
§4), pas le catalogue complet : tenues catalogue, sans-pub et radios
premium non inclus. Récompenses de saison déjà gagnées conservées
après la fin du pass.

## 3. Solde insuffisant (prioritaire) + confirmation

Logique : `EconomyManager.BeginInsufficientFunds(card)` →
`InsufficientFundsOffer` complète : article, prix, solde, **manquant**,
solde cadeaux, jauge, options ordonnées (payer en cadeaux → échange
cadeaux → pub volontaire +25 → packs monnaies → Frost Club → Season
Pass → Lifetime → gagner gratuitement → retour) et résumé FR/EN.
**Sélection préservée** : tout crédit (pack, pub, mission, échange)
rafraîchit l'offre via `NotifyBalance` ; dès que l'article devient
payable, `OnPendingPurchaseAffordable` ramène l'UI sur l'article pour
confirmation — **aucun achat automatique, aucun débit partiel**.
`ConfirmPendingPurchase(userConfirmed, executor)` refuse sans
confirmation explicite ou si le solde est toujours insuffisant.

Abonnements : **jamais Premium sur simple clic**.
`LocalSimulatedSubscriptionService.BeginPurchase(plan, trial)` ne crée
qu'une `PurchaseConfirmation` (jeton à usage unique, résumé prix/durée/
renouvellement/résiliation + mention TEST) sans aucun droit ;
`ConfirmPurchase(token, userConfirmed)` active seulement après
confirmation explicite ; abandon/rejeu/mauvais jeton = refus, aucun
droit. `CancelPendingPurchase()` pour le retour Android.
`Subscribe()` direct reste réservé aux appelants déjà confirmés
(UI après modale, dashboard OWNER sous PIN, QA) — l'UI boutique doit
migrer vers Begin/Confirm (point d'intégration §8).

## 4. Missions : quotidiennes / hebdo / saisonnières / défis / succès

`MissionManager`, familles `MissionKind`, `MissionsOfKind(kind)` :

| Famille | Nombre | Reset | Récompenses |
|---|---|---|---|
| Quotidiennes | 6 | minuit UTC | 45–75 ★ + 20 XP + 10 XP saison |
| Hebdomadaires | 4 (nouveau) | semaine ISO (lundi UTC) | 300–400 ★ + 80 XP + 40 XP saison |
| Saisonnières | 4 (nouveau, 2 premium) | saison = mois UTC | 500–800 ★ + 120 XP + 60 XP saison |
| Défis (une course) | 4 (nouveau) | permanent jusqu'à réussite | 250–400 ★ + 100 XP |
| Succès permanents | 18 (14 existants + 4) | jamais | 75–900 ★ + 60 XP |

Progression saisonnière : XP de saison (course +5, missions ci-dessus),
10 paliers (`SeasonTierXp` 50 → 2 000), piste gratuite
(50 → 750 ★) pour tous, piste premium (100 → 1 500 ★) Season Pass /
Frost Club / Lifetime (`ClaimSeasonTier(tier, premium)`).
Missions saisonnières premium réclamables uniquement avec piste
premium active. **Anti-double partout** : `Claim` et `ClaimSeasonTier`
passent par le registre `ClaimedRewardIds` marqué dans la même
écriture que le crédit (`EconomyManager.TryCreditRewardOnce`) —
double tap, rejeu, redémarrage : rien n'est re-crédité (testé).

## 5. Économie documentée

| Monnaie | Gagner | Dépenser | Limites |
|---|---|---|---|
| Étoiles ★ | Course (collecte, x2 Club/Pass/Lifetime), missions (quot. ~345/j assidu), calendrier 7 j (50→500), coffre 15–45/j, bonus hebdo 150, onboarding 250, pub volontaire +25 (limite OWNER, défaut 5/j), paliers de saison | Héros 750/1 500/2 500/5 000, tenues 400/1 000 (Santa 600/1 500), bonus/accessoires 250–1 200+, traîneaux 450–3 000, échanges, Continuer | Aucun plafond de solde ; tout le gameplay déblocable gratuitement (~2 sem. assidu pour le roster, voir `BOUTIQUE_ECONOMIE_3_1.md`) |
| Cadeaux ◆ | Course, calendrier, coffre, onboarding 5, hebdo 3 | Héros (190/380/630/1 250), échange 50 ◆ → 200 ★ | Taux public 1 ◆ = 4 ★, affiché avant confirmation |
| Pièces ● | Échange 125 ★ → 500 ● (solde géré côté UI/PlayerPrefs, hors périmètre — à unifier, §8) | Échange 750 ● → 40 ◆ | Taux public 1 ★ = 4 ● |
| XP joueur | Course : distance/50 (max 40) + cadeaux (max 20) ; missions 20–120 | Jamais dépensé, jamais achetable | Niveau : 100 XP puis +50/niveau (`LevelForXp`) |
| XP de saison | Course +5, quotidiennes +10, hebdo +40, saisonnières +60 | Paliers de saison (reset chaque saison) | 10 paliers, 2 000 XP max utile |
| Premium € | — | Frost Club 3,49 €/mois, Season Pass 5,99 €/30 j, Lifetime 19,99 € une fois, packs/remove-ads/radios/traîneaux raccourcis | Plafond dur 19,99 € (`MetaConfig.MaxPriceCents`) ; **TEST tant que billing non branché** |

Soldes temps réel : `EconomyManager.Balances` (snapshot étoiles/
cadeaux/XP/niveau) + événement `OnBalanceChanged` après chaque
mutation persistée. Équilibre gratuit inchangé et renforcé (hebdo
~1 400 ★/sem., saison gratuit 2 775 ★/saison en paliers + missions) :
le payant accélère, rien d'indispensable n'est réservé aux payeurs.

## 6. Sauvegarde sécurisée, anti-double, restauration

- `save.json` v2 (additif, v1 lisible) : checksum SHA-256
  (`EconomySaveIntegrity`, renommé pour ne pas collisionner avec
  `Utilities/SaveIntegrity` d'un autre agent), écriture atomique
  tmp → remplacement, copie `.bak` de la dernière version valide,
  **restauration automatique depuis `.bak`** si le principal est
  corrompu/altéré (`SaveManager.LastLoadRestoredFromBackup`, testé par
  altération du solde). Même écriture atomique + backup pour
  `meta.json` et `owner_admin.json`.
- Le checksum détecte corruption/altération locale ; ce n'est **pas**
  une protection anti-triche (aucun secret client ne peut l'être) et
  aucun droit payant ne doit en dépendre : production = vérification
  serveur des reçus (déjà documenté dans `SubscriptionService`).
- Anti-double récompense : registre `ClaimedRewardIds` (borné 2 000),
  crédit + marquage dans la même écriture.
- Restauration abonnements : `Restore()` relit l'état local TEST ;
  en production, restauration store + vérification serveur (stubs
  Google Play / StoreKit inchangés, refusent proprement). Lifetime
  restauré = droits définitifs retrouvés, jamais expirés.

## 7. Fichiers modifiés

- `Services/SubscriptionService.cs` : plan `PremiumLifetime` (5),
  nature d'offre, prix EUR, comparateur, avantages distincts,
  entitlements `IsLifetime`/`SeasonPremiumTrack`, gardes
  Lifetime/legacy, flux Begin/Confirm.
- `Services/EconomyManager.cs` : cartes 7 catégories, fenêtre solde
  insuffisant, registre anti-double, XP/niveau, soldes snapshot.
- `Services/MissionManager.cs` : 5 familles, périodes, paliers saison,
  claim atomique anti-double.
- `Services/SaveManager.cs` : champs V4 additifs, checksum, backup,
  restauration.
- `Services/ScoreManager.cs` : `RunSummary` + XP de course.
- `Meta/MetaConfig.cs` : produit Lifetime (annuel supprimé), prix €,
  définitions bonus/monnaies, types cartes/catégories.
- `Meta/MetaLogic.cs` / `Meta/MetaHub.cs` : Lifetime = boutique unique.
- `Meta/MetaStore.cs`, `Admin/AdminStore.cs` : écriture atomique+backup
  (réconciliation premium inchangée, Lifetime couvert par les clés
  désirées tant que le droit est actif — donc pour toujours).

## 8. Points d'intégration (autres agents / coordinateur)

1. **UI boutique** : afficher `BuildShopCards()` par catégorie +
   `SubscriptionCatalog.Comparator` ; remplacer l'annuel par Lifetime
   dans l'onglet Club (l'UI référence encore `PremiumYearly`) ;
   brancher Begin/Confirm + fenêtre `InsufficientFundsOffer` +
   retour auto sur `OnPendingPurchaseAffordable`.
2. **UI missions** : onglets par `MissionKind` + paliers de saison
   (`ClaimSeasonTier`, `ClaimableSeasonTiers`).
3. **Pièces ●** : solde encore en PlayerPrefs côté UI — à migrer dans
   `SaveData` par le coordinateur (hors périmètre Agent 5).
4. **Tenues/bonus** : noms de tenues génériques par rareté dans les
   cartes (les noms fins vivent dans l'UI/`WardrobeCatalog` d'un autre
   agent) ; niveaux bonus possédés lus côté UI — exposer un provider
   si l'UI veut le statut exact par niveau.
5. **Billing réel** : produits store `frost_club_monthly`,
   `frost_season_pass_30d`, `frost_premium_lifetime` + vérification
   serveur avant tout octroi ; jusque-là TEST étiqueté et gaté dev.

## 9. Preuves / limites

- Tests logiques dédiés (harnais /tmp, périmètre + dépendances) :
  **49 OK, 0 FAIL** — 3 offres/prix/natures, comparateur, confirmation
  (clic ≠ droit, refus, rejeu), Lifetime 10 ans/résiliation/expiration/
  rétrogradation, Pass 30 j, legacy annuel non renouvelé, 7 catégories
  cartes complètes, solde insuffisant (manquant, options, retour auto,
  achat seulement confirmé), missions 5 familles, anti-double claim et
  palier, premium refusé sans piste, checksum + restauration backup,
  XP/résumé de course.
- Compilation projet complète (`tools/validation/validate.sh`) :
  **0 erreur dans le périmètre Agent 5** ; erreurs restantes chez
  d'autres agents en cours (`Gameplay/VehicleVisuals.cs`,
  `UI/UIManager.cs`), hors périmètre, non touchées.
- `tools/logic-tests` du repo ne compile pas actuellement à cause de
  `Gameplay/TrackPlanner.cs` (autre agent, `DifficultyParams`
  manquant) : harnais séparé utilisé, à rebasculer quand réparé.
- Non prouvé : rendu UI des cartes/comparateur/fenêtre (agent UI),
  comportement appareil, billing réel, prix localisés store.
  Aucun commit effectué.
