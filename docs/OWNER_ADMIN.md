# FROST RUN — Admin OWNER & abonnements

État au 2026-12-13 (V2.0, équipe Admin Owner). Ce document dit exactement ce
qui fonctionne, ce qui est simulé, et ce qui exige un serveur ou les stores.
**Aucune vérification serveur n'existe aujourd'hui et aucune n'est prétendue.**

## 1. Comment Mustapha active le mode OWNER

> **DEV/STAGING uniquement.** En build PRODUCTION (release store, défaut
> fermé sans symbole), le dashboard OWNER n'existe pas pour le joueur :
> aucune pastille, F9 inerte, surcharges/grants persistés neutralisés
> (`EnvironmentConfig.OwnerToolsAllowed`, audit agent 1/6 du 2026-12-15).
> Pour utiliser le dashboard, lancer un build de développement ou un
> build avec le symbole `FROST_DEV` / `FROST_STAGING`.

1. Lancer le jeu, arriver sur un écran menu (accueil, paramètres…).
2. **Appui long (1,2 s) sur la pastille discrète « OWNER »** en bas à gauche
   (dans l'éditeur Unity : touche **F9** aussi).
3. **Premier accès** : choisir un code PIN de 4 à 12 chiffres, le saisir deux
   fois. Il n'existe aucun code par défaut. Le code est stocké **hashé**
   (PBKDF2-HMAC-SHA256, sel aléatoire, 100 000 itérations) dans
   `owner_admin.json` sur l'appareil — jamais en clair, jamais dans le code,
   jamais dans le repo GitHub.
4. Le dashboard s'ouvre. **Fermer/verrouiller reverrouille** : le code est
   redemandé à chaque ouverture. 5 codes faux = verrouillage 60 secondes.
5. **MODE TEST OWNER** : onglet *Réglages* → activer le toggle. Premium
   complet sans paiement, tous personnages/skins/circuits débloqués sur cet
   appareil, badge rouge **« MODE TEST »** visible en jeu. Désactiver retire
   proprement les déblocages accordés par le test (les acquis du joueur ne
   sont jamais touchés).

Code oublié : supprimer `owner_admin.json` dans le dossier de données de
l'app (`Application.persistentDataPath`) réinitialise l'accès OWNER (le code
sera redéfini au prochain accès ; l'audit et les simulations locales sont
perdus, la sauvegarde joueur `save.json` n'est pas touchée). C'est la limite
assumée d'une protection locale : elle protège contre un accès occasionnel à
un téléphone déverrouillé, pas contre un attaquant avec accès fichiers.

## 2. Ce qui est implémenté et réel (sur l'appareil du propriétaire)

| Fonction | État |
|---|---|
| Accès OWNER par PIN hashé salé, verrouillage progressif | ✅ réel, local |
| Journal d'audit local horodaté (500 dernières actions) | ✅ réel, local |
| Dashboard séparé de l'UI joueur (overlay autonome, portrait 1080×1920) | ✅ |
| Distribuer étoiles/cadeaux au compte local | ✅ réel, local, journalisé |
| Débloquer personnages/skins du compte local (+ retrait propre) | ✅ réel, local |
| Lancer une course test sur un circuit depuis le dashboard | ✅ |
| Toggles météo/effets par circuit | ✅ interface de réglage (voir §5) |
| Prix/stats/difficulté/récompenses (surcharges `OwnerOverrides`) | ✅ stockés + API de lecture |
| MODE TEST OWNER (Premium complet TEST + badge) | ✅ local, étiqueté TEST |

Fichiers : `Assets/_Project/Scripts/Admin/` (`OwnerDashboard.cs`,
`AdminStore.cs`, `OwnerSecurity.cs`), services dans
`Assets/_Project/Scripts/Services/` (`SubscriptionService.cs`,
`AuthService.cs`). Aucune modification de `UIManager.cs` : le dashboard est
un overlay auto-bootstrapé (`RuntimeInitializeOnLoadMethod`, canvas
sortingOrder 500), entrée par appui long sur la pastille OWNER.

## 3. Ce qui est SIMULÉ (étiqueté TEST partout)

- **Utilisateurs** : seul le « Joueur local (cet appareil) » est réel
  (miroir de la sauvegarde). Les autres comptes sont fictifs (emails
  `example.invalid`), semés pour valider le dashboard : liste, recherche,
  profils, stats, progressions, achats, abonnements, suspension, rôles.
  Suspendre un compte TEST n'affecte **aucun joueur réel** : il n'y en a pas
  encore.
- **Abonnements** : `LocalSimulatedSubscriptionService` reproduit le cycle
  de vie complet sans aucun paiement : essai 7 j, abonnement mensuel/annuel,
  renouvellement, annulation (droits jusqu'à fin de période), échec de
  paiement → période de grâce → suspension, expiration, restauration,
  remboursement (droits coupés immédiatement), historique. Les droits
  Premium TEST sont **effectifs en jeu sur cet appareil** (déblocages réels
  du compte local, récompenses ×2 via `PremiumAccess`), mais ce sont des
  droits de test, pas des droits achetés.
- **Formules** : Premium mensuel 4,99 €/mois et annuel 29,99 €/an sont des
  prix **indicatifs** ; les vrais prix localisés viendront des stores.
  Avantages Premium : tous personnages/skins/circuits, récompenses ×2,
  pas de pub (si des pubs arrivent), badge Premium.
- **Rapport économie** : revenu/achats affichés sont simulés.

## 4. Abstractions prêtes pour le backend

- `IAuthService` / `LocalSimulatedAuthService` — modèle `UserAccount` prêt
  backend (id, rôle, statut, progression, monétisation). Le rôle OWNER ne
  peut pas être attribué ni suspendu depuis le dashboard local.
- `ISubscriptionService` + `IBillingService` — machine à états alignée sur
  les stores (`Trial, Active, Cancelled, GracePeriod, OnHold, Expired,
  Refunded, Revoked`), horloge injectable, historique d'événements.
- `PremiumAccess` — point d'accès unique du gameplay aux droits. Le gameplay
  ne doit jamais lire l'état d'abonnement directement : demain, la même API
  sera alimentée par l'état vérifié serveur.
- `GooglePlayBillingStub` / `StoreKitBillingStub` — points d'intégration
  documentés dans le code ; ils **refusent proprement**
  (`StoreUnavailable`) au lieu de simuler un succès de production.

## 5. Interface de réglage (consommation par le reste du jeu)

`OwnerOverrides` expose les réglages OWNER ; les valeurs par défaut
reproduisent le catalogue, donc rien ne change tant que le OWNER ne règle
rien. Points de consommation prévus (à brancher par les équipes UI /
gameplay / météo, hors périmètre de cette livraison) :

- Sélection personnage : `IsHeroEnabled`, `HeroPriceStars/Gifts`,
  `IsHeroForceUnlocked` ; gameplay : `HeroSpeedMultiplier`,
  `HeroPowerMultiplier`.
- Circuits : `IsTrackEnabled`, `IsTrackForceUnlocked`,
  `TrackDifficultyMultiplier`, `TrackRewardMultiplier` (inclut le
  multiplicateur global et le ×2 Premium).
- Météo/effets : `WeatherEnabledFor`, `WeatherModeFor`
  (Auto/Clair/Neige/Pluie/Tempête/Brouillard), `EffectsEnabledFor`.
  `AdminStore.ApplyTrackEnvironment(track)` applique déjà ce qui existe
  (`EffectsManager.AutoEffectsEnabled`, neige ambiante) ; le futur système
  météo doit lire `OwnerOverrides` au démarrage de course — c'est
  l'interface de réglage, pas un second moteur météo.
- Boutique : `SkinPrice(index)`, offre active dans `AdminData.Economy`.

## 6. Ce qui exige un serveur et/ou les stores (non fait, à décider)

1. **Comptes joueurs réels** : fournisseur d'identité (Firebase Auth, Play
   Games, Sign in with Apple), jetons vérifiés côté serveur, progression et
   économie synchronisées et protégées contre la triche. Sans backend,
   rôles et suspensions ne peuvent pas être appliqués à de vrais joueurs.
2. **Google Play Billing** : compte Play Console (25 $ une fois), produits
   d'abonnement créés (`frost_premium_monthly`, `frost_premium_yearly`),
   SDK Play Billing ou Unity IAP, envoi du `purchaseToken` au backend,
   vérification via Google Play Developer API, Real-time Developer
   Notifications pour renouvellements/annulations/remboursements/grâce.
3. **StoreKit 2 / App Store** : compte Apple Developer (99 $/an), produits
   auto-renouvelables dans App Store Connect, testeurs Sandbox, vérification
   serveur via App Store Server API + notifications V2 (JWS).
4. **Règle non négociable** : ne jamais accorder le Premium réel sur la seule
   foi du client. L'octroi suit la vérification serveur du reçu ; le client
   affiche l'état que le serveur confirme. Le PIN OWNER local ne doit jamais
   devenir un mécanisme de droits de production.
5. **Administration distante** : un vrai panneau admin (web) authentifié
   côté serveur pour gérer les joueurs réels ; le dashboard in-app actuel
   restera un outil local de test pour le propriétaire.

## 7. Sécurité & secrets

- Aucun secret dans le code ni le repo : pas de PIN par défaut, pas de clé
  API, pas de token. `owner_admin.json` ne vit que sur l'appareil.
- Les utilisateurs simulés utilisent le domaine réservé `example.invalid`.
- L'audit local journalise déverrouillages (réussis/échoués/verrouillés),
  distributions, déblocages, simulations et changements de réglages.

## 8. Tests

- Compilation de tous les scripts contre les stubs (équivalent
  `tools/validation/validate.sh`, via le Roslyn embarqué d'Unity faute de
  SDK .NET sur la machine) : **0 erreur**.
- Tests logiques hors Unity (`tools/logic-tests/OwnerAdminTests.cs`) :
  PIN (hash, sel, verrouillage), cycle de vie complet de l'abonnement
  simulé, refus des stubs stores, annuaire simulé — suite totale
  **73 OK / 0 échec**.
- Non testé ici : rendu visuel du dashboard dans l'éditeur/APK (à valider
  par le coordinateur avec captures), comportement sur appareil réel.
