# FROST RUN — Monétisation, boucle quotidienne & live-ops (V3 Méta)

> État : **simulation TEST complète, 100 % hors-ligne**. Aucun store, aucun
> backend, aucune vraie publicité, aucun encaissement. Tout ce qui ressemble
> à un achat ou une pub dans le jeu est étiqueté **TEST** à l'écran.
> Code : `Assets/_Project/Scripts/Meta/` (MetaConfig, MetaLogic,
> MetaAnalytics, MetaStore, MetaHub, MetaCaptureDirector).
> Tests : `tools/logic-tests/MetaTests.cs` (44 vérifications Méta).

## 1. Positionnement

Frost Run est un **runner familial premium-feel, gratuit, équitable** :
on paie pour du confort et du cosmétique, jamais pour gagner. Le public
cible (familles, joueurs occasionnels, fans de Noël) est précisément celui
que les mécaniques agressives font fuir : la confiance est l'actif
commercial principal, surtout avec un thème Noël qui vit sur le bouche-à-
oreille de décembre… et doit survivre aux 11 autres mois.

### Différenciateurs à mettre en avant (fiches stores, pubs, réseaux)

1. **9 circuits à météo propre** — neige, pluie néons, brume, cendres,
   vent de sable… chaque circuit a son ambiance ET sa mécanique annoncée
   (plaques de glace, rafales signalées, zones d'accélération). Les
   runners concurrents recyclent un décor ; ici le décor joue.
2. **5 héros à pouvoirs réels** — bouclier de glace, aimant, grappin,
   sprint, cadeau mystère : des verbes de gameplay différents, pas des
   skins déguisés en personnages.
3. **La poursuite du Givre** — un antagoniste visible qui se rapproche à
   chaque trébuchement et se sème aux frôlements : tension lisible,
   signature visuelle propre, matière à clips courts.
4. **Noël 12 mois** — le village de Noël est un circuit parmi neuf
   (jungle, volcan, île tropicale…) : le jeu se vend en décembre et se
   joue en juillet. L'événement hebdomadaire rotatif entretient cette
   promesse toute l'année.
5. **Équité affichée** — tout le gameplay se débloque en jouant, prix
   plafonnés, pubs uniquement volontaires et récompensées. Argument
   store et presse à part entière (« no pay-to-win, ever »).

## 2. Ce qui est implémenté (V3, hors-ligne, TEST)

### Onboarding 90 secondes
6 écrans guidés (bienvenue, swipes latéraux, saut/glissade, pouvoir du
héros, poursuite du Givre, premier cadeau), **skippable à tout moment**,
affiché une seule fois (persisté dans `meta.json`), rejouable depuis
l'onglet Quotidien. **Première récompense garantie** : 100 étoiles +
5 cadeaux, versés même en cas de skip — jamais de punition pour les
pressés, jamais de double versement au rejeu.

### Boucle quotidienne
- **Calendrier de connexion 7 jours** : récompenses croissantes
  (20 → 200 étoiles, cadeaux aux jours 2/4/6, traîneau Polaire au
  jour 7, compensation 100 étoiles si déjà possédé). Règle de reset
  documentée en jeu : un jour manqué repart au jour 1, après le jour 7
  le cycle recommence, **rien de gagné n'est jamais retiré**.
- **Coffre quotidien** : une fois par jour UTC, contenu déterministe
  (graine = date, 15–45 étoiles + 1–5 cadeaux) — aucun reroll possible
  par redémarrage.
- **Missions existantes reliées** : les 3 missions du jour s'affichent
  dans le hub avec progression, bouton vers l'écran Missions.
- **Événement rotatif hebdomadaire** : rotation **locale déterministe
  par semaine ISO** (circuit à l'honneur parmi les 9 + thème parmi 4 :
  Ruée aux cadeaux, Festival d'étoiles, Semaine des frôlements,
  Poursuite de Givre), bonus 50 étoiles + 3 cadeaux réclamable une fois
  par semaine, bouton JOUER qui sélectionne le circuit (si débloqué).
  Même événement pour tous, sans serveur.

### Collection
6 **traîneaux cosmétiques** (Classique, Lutin, Polaire, Néon, Doré,
Royal de Givre) avec aperçu dessiné, rareté, prix en étoiles
(0 / 150 / 250 / 400 / 600 / 1 000) et équipement persisté. **Tous
déblocables en jouant** ; le prix $ optionnel (2,99–6,99 $) n'est qu'un
raccourci TEST. Aucun traîneau ne modifie le gameplay. Les skins de
héros existants (étoiles) restent gérés par la boutique actuelle.
Limite connue : le traîneau équipé est persisté et affiché en collection,
mais pas encore rendu en 3D pendant la course (branchement gameplay à
faire par l'équipe Characters/Tracks).

### Config prix / pass / abonnement (simulation TEST)
Source unique : `MetaConfig.Products`, résumé admin lisible via
`MetaConfig.AdminSummary()` (le dashboard OWNER n'expose pas de point
d'extension ; aucun fichier Admin n'a été modifié).

| Produit | Prix cible | Durée | Contenu simulé |
|---|---|---|---|
| Pack de démarrage | 1,99 $ | une fois | 300 ★ + 20 cadeaux + traîneau Lutin |
| Suppression des pubs | 4,99 $ | permanent | plus de pub forcée (volontaires conservées) |
| Pass de saison | 5,99 $ | 30 jours | cosmétiques de saison + bonus doux |
| Club Frost mensuel | 3,49 $/mois | 30 jours | sans pub + cosmétique mensuel + coffre bonus |
| Club Frost annuel | **19,99 $/an** (voir note) | 365 jours | idem, -52 % vs mensuel |
| Traîneaux/skins | 2,99–6,99 $ | permanent | cosmétique, aussi gagnable en jouant |

**Plafond dur : rien au-dessus de 19,99 $** (vérifié par test
`ValidatePriceCap`). ⚠️ Note de décision : la cible Club annuel de
24,99 $/an contredit le plafond « rien > 19,99 $ » ; la config applique
**19,99 $** tant que le propriétaire ne relève pas explicitement le
plafond pour l'annuel. Un seul chiffre à changer dans `MetaConfig`.

Les achats simulés accordent des droits locaux étiquetés TEST
(`AdsRemovedSimulated`, expirations pass/Club, journal
`SimulatedPurchases`) qui ne vaudront rien en production.

### Pubs récompensées (simulées)
Emplacements **uniquement volontaires**, jamais forcés, jamais pendant
une course : doubler la récompense du jour (+40 ★, 1/jour), coffre
bonus (+30 ★, 3/jour), coup de pouce collection (+25 ★, 3/jour).
En V3, le bouton « PUB TEST ▶ » lance un compte à rebours local de
3 secondes clairement étiqueté TEST ; la récompense n'est versée
qu'après la simulation complète, annulation = aucune récompense.

### Analytics locale
Architecture d'événements (`MetaAnalytics`) : `session_start/end`,
`run_start/end` (héros, circuit, score), `ability_used`,
`onboarding_step/complete`, `daily_claim`, `chest_claim`,
`weekly_claim`, `purchase_simulated`, `rewarded_simulated`,
`sled_equipped`, `screen_view`. Journal local JSON-lines borné
(`analytics_local.jsonl`, rotation à 512 Ko), abstraction
`IAnalyticsSink` prête pour un backend futur.
**Vie privée** : aucune donnée personnelle, aucun identifiant
d'appareil (id de session = GUID aléatoire éphémère), aucun envoi
réseau, opt-out joueur dans la boutique TEST respecté immédiatement.

### Hors-ligne & taille
Périmètre Méta vérifié sans aucun appel réseau (aucun
`UnityWebRequest`/socket/HTTP dans `Scripts/Meta/`). Cible taille :
**APK ≤ 200 Mo** (build Linux de playtest actuel ≈ 99 Mo ; l'APK final
dépendra des assets des autres équipes — à re-vérifier au build store).

## 3. Erreurs à éviter (analyse concurrentielle)

- **Pay-to-win déguisé** : pouvoir ou héros exclusif payant = avis
  1 étoile et désinstallation chez le public familial. Ici : jamais.
- **Pub forcée / interstitiel après chaque course** : tue la rétention
  des runners occasionnels ; ne garder que du récompensé volontaire,
  plafonné, hors course.
- **Énergie / vies limitées** : incompatible avec « encore une course »
  et avec Noël en famille sur un même téléphone.
- **Prix d'appel trompeurs** (pack « -90 % » permanent, monnaie
  intermédiaire opaque) : prix en vraie monnaie, plafond affiché,
  pas de gemmes à conversion tordue. Les étoiles se gagnent en jouant.
- **Calendrier punitif** (perte totale après un jour manqué, compte à
  rebours anxiogène) : reset doux documenté, rien n'est retiré.
- **Pass de saison FOMO agressif** : pas de cosmétique « jamais plus
  disponible » ; le pass donne du confort et de l'avance, pas de
  l'exclusivité définitive.
- **Onboarding long ou bloquant** : 90 s max, skippable, récompense
  garantie — la première course doit arriver en moins d'une minute.
- **Live-ops dépendant d'un serveur dès le lancement** : la rotation
  locale déterministe donne l'essentiel (nouveauté hebdo) sans coût
  d'infrastructure ni panne le 24 décembre.
- **Analytics intrusive** : pas d'identifiant publicitaire, pas de
  collecte avant consentement ; commencer local et anonyme.
- **Saisonnalité subie** : ne pas laisser le jeu « expirer » en
  janvier ; les 8 autres circuits et l'événement hebdo portent l'année.

## 4. Ce qui exige backend / stores / live-ops réel

| Chantier | Prérequis | Remplace / branche |
|---|---|---|
| Achats réels | Comptes Google Play / App Store, produits IAP créés, validation de reçus (serveur ou RevenueCat), restauration d'achats | `SimulatePurchase` → SDK store ; prix localisés fournis par le store |
| Abonnement Club Frost | Produits d'abonnement stores, gestion renouvellement/annulation/remboursement, page de gestion | Expirations locales → droits vérifiés store |
| Pubs récompensées réelles | SDK médiation (AdMob/Unity Ads), consentement RGPD/ATT, identifiants d'emplacements | Compte à rebours TEST → vraie pub volontaire, mêmes plafonds |
| Suppression des pubs réelle | Achat non-consommable + restauration | `AdsRemovedSimulated` → droit store |
| Analytics backend | Choix fournisseur, consentement, politique de rétention, tableau de bord | Nouveau `IAnalyticsSink`, mêmes événements |
| Live-ops serveur | Remote config (prix/événements sans mise à jour), calendrier d'événements datés, A/B tests | Rotation locale → config distante avec repli local |
| Sauvegarde cloud / comptes | Backend auth (déjà simulé côté Admin), synchro multi-appareils | `meta.json` local → profil serveur |
| Anti-triche économie | Validation serveur des monnaies | Étoiles locales → solde serveur |
| Notifications de retour | Push (FCM/APNs) + consentement, cadence douce (coffre, jour 7) | Rien en V3 (volontaire) |
| Traîneau équipé en course | Modèle 3D + branchement Characters/Tracks | Aperçu collection → rendu gameplay |

## 5. Branchements effectués (chirurgicaux)

- **Aucun fichier existant du jeu modifié** : canvas propre
  (sortingOrder 200, match-width 1080×1920 comme l'UI principale),
  démarrage par `RuntimeInitializeOnLoadMethod`, analytics branchée sur
  les événements publics de `GameManager`, monnaies via
  `EconomyManager`, missions lues via `MissionManager`, circuit hebdo
  via `CircuitCatalog.TrySelect`, persistance séparée `meta.json`.
- Bouton d'entrée « JOUR » sur le bord droit des menus (masqué en
  course), badge si récompense réclamable ; onboarding puis calendrier
  proposés automatiquement une fois par session (jamais pendant les
  captures `-playtest`/`-responsive-capture`/`-circuit-capture`).
- Seuls fichiers existants touchés : `tools/logic-tests/Program.cs` et
  `logic-tests.csproj` (ajout des tests Méta).
