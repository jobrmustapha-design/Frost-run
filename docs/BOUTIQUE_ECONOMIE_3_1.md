# FROST RUN 3.1 — Boutique, économie, abonnements, pub récompensée

Statut : implémenté et testé en Unity (voir `docs/RAPPORT_3_1.md`) —
validation Mustapha sur captures + appareil toujours requise, rien n'est
VALIDÉ PAR MUSTAPHA. Aucun backend, aucun store de paiement : tout achat $
reste une **simulation étiquetée TEST**. **AdMob réel branché** (pub
récompensée volontaire, voir section dédiée) avec repli simulation TEST
étiquetée si la vraie pub n'est pas disponible.

## Grille des prix héros (demande Mustapha : hausse significative, raretés)

| Héros | Rareté | Avant | Étoiles | Cadeaux (≈1 ◆ = 4 ★) |
|---|---|---|---|---|
| Niko | Départ | gratuit | gratuit | — |
| Zia | Rare | 100 ★ | **750 ★** | 190 ◆ |
| Kai | Épique | 200 ★ | **1 500 ★** | 380 ◆ |
| Amira | Championne | 300 ★ | **2 500 ★** | 630 ◆ |
| Santa | Légendaire | 500 ★ | **5 000 ★** | 1 250 ◆ |

Source unique : `CharacterCatalog` (prix + rareté). Boutique, sélection et
proposition commerciale lisent les mêmes chiffres (`UiCharacterInfo`).
Le prix en cadeaux suit le taux d'échange boutique (50 ◆ = 200 ★) : ni
raccourci caché, ni piège (avant : 1,5× les étoiles alors qu'un cadeau
vaut ~4 étoiles à l'échange).

Autres prix rescalés dans la même grille : tenues Rare 400 ★ / Épique
1 000 ★ (Santa 600/1 500, source unique `EconomyManager` — avant, l'UI
affichait 150/350 pour Santa et débitait 100/250), accessoires
250/400/600/1 200 ★, bonus 300→2 500 ★, traîneaux 450→3 000 ★,
échanges en lots ×5 (taux inchangés).

## Équilibrage : progression gratuite réelle

Gains relevés en même temps que les prix (sinon mur de grind) :

- Missions : récompenses ×3 (quotidiennes 45–75 ★, ~345 ★/jour si toutes
  faites ; paliers permanents 75–600 ★).
- Méta : onboarding 250 ★, calendrier 7 jours 50→500 ★, bonus hebdo 150 ★,
  pub récompensée volontaire unique +25 ★ (limite OWNER, défaut 5/jour).
- Course : étoiles collectées (lignes de 5–6, multiplicateur circuit
  0,9–1,6, ×2 Club/Pass) + power-ups (+4/+10/+15 ★).

Estimation recalculée poste par poste (revue économie, chiffres
vérifiés dans le code — l'ancien « coffre/calendrier ~50 ★/jour »
sous-estimait le calendrier) :

| Source | ★/jour (assidu) | Détail code |
|---|---|---|
| Missions quotidiennes | 345 | 60+60+75+60+45+45, toutes faites (`MissionManager`) |
| Calendrier 7 jours | ~196 | cycle 50+75+100+150+200+300+500 = 1 375 / 7 j (+ traîneau jour 7 ou 300 ★ si doublon) |
| Coffre quotidien | ~30 | 15–45 ★ déterministes (`MetaLogic.ClaimDailyChest`) |
| Bonus hebdo | ~21 | 150 ★ / semaine |
| Courses | ~75–150 | étoiles collectées + power-ups, selon nombre/durée de courses (estimation, non mesurée appareil) |
| Pub volontaire | 0–125 | 5 × 25 ★ max, limite OWNER |
| **Total assidu** | **~670 sans pub, ~795 avec pub max** | hors paliers permanents |
| **Profil modéré** (quotidiennes partielles, série calendrier cassée, sans pub) | **~400–600** | repère « ~600 ★/jour » de la revue |

Paliers permanents : 3 345 ★ au total, concentrés en début de
progression, + onboarding 250 ★ une fois. Roster complet
750+1 500+2 500+5 000 = 9 750 ★ → ~2 semaines pour l'assidu,
~3–4 semaines en profil modéré, sans rien d'indispensable réservé
aux payeurs (cahier §11). Zia dès le jour 1–2 (onboarding +
quotidiennes + calendrier), Santa reste l'objectif long. Le
calendrier est le premier robinet (~196 ★/jour) : si Mustapha veut
ralentir, c'est lui qu'il faut arbitrer, pas les prix héros.
Le Club/Pass ne fait qu'accélérer (accès immédiat + ×2 course).

## Proposition commerciale (solde insuffisant)

Jamais de refus sec, jamais d'achat sans **confirmation explicite**
(modale de confirmation pour tout achat boutique : héros, tenues,
accessoires, bonus, échanges, abonnements). Si les étoiles manquent,
modale claire : article, prix, solde, manque, jauge de progression, puis
options dans cet ordre :

1. **Payer avec les cadeaux disponibles** (héros, si solde ◆ suffisant) ;
2. **Compléter par échange** ◆→★ (si les cadeaux couvrent le manque) ;
3. **Pub récompensée volontaire +25 ★** (voir ci-dessous) ;
4. **Club Frost 3,49 $/mois** (avantages résumés, TEST) ;
5. **Pass de saison 5,99 $/30 jours** (avantages résumés, TEST) ;
6. **Gagner gratuitement** (missions du jour) ;
7. **Retour boutique**.

Déclencheurs : boutique (héros/tenues/accessoires/bonus/échanges),
sélection personnages (débloquer **et** jouer avec un héros verrouillé),
game over (Continuer sans étoiles). Retour Android = fermer la modale,
jamais acheter.

## Formules (onglet Boutique → Club, pastille accueil)

| Formule | Prix indicatif | Avantages |
|---|---|---|
| Club Frost mensuel | **3,49 $/mois**, essai 7 j | 5 héros, toutes tenues, 9 circuits, ★/◆ ×2, aucune pub forcée, radios premium, badge |
| Club Frost annuel | 19,99 $/an (plafond Meta ; cible cahier 24,99 $ à arbitrer) | idem mensuel |
| Pass de saison | **5,99 $ / 30 jours, sans renouvellement** | 5 héros + 9 circuits 30 j, ★/◆ ×2 ; tenues **non** incluses |

Droits lus en direct via `PremiumAccess.Entitlements` (héros/circuits/
tenues). Les clés unlock persistées par les grants TEST sont
réconciliées par ensemble désiré à chaque transition d'abonnement
(`AdminStore.ReconcilePremiumGrants`, branchée sur `OnChanged` +
démarrage) : expiration, remboursement, Club → Pass (tenues
retirées) et Pass → Club (tenues ajoutées) alignent la sauvegarde
sur le droit courant ; seuls les déblocages gagnés/achetés et les
grants OWNER explicites (dashboard PIN, liste séparée) survivent. Activation/annulation/restauration en
simulation TEST avec confirmation explicite et étiquette TEST partout.
Prix alignés `SubscriptionCatalog` = `MetaConfig` = cahier V4 §12.

✅ Fusion 3.1 : une seule boutique, un seul état d'abonnement
(`SubscriptionState` via `PremiumAccess`). Le MetaHub ne vend plus
Club/Pass : ses lignes redirigent vers la boutique principale (onglet
Club). Les anciens droits MetaHub sont migrés une fois (fin conservée,
sans renouvellement). Confirmation explicite avant tout achat (boutique,
MetaHub, radio). Droits cohérents : Pass = héros + circuits, sans tenues
ni suppression des pubs ni radios premium ; Club = tout + aucune pub forcée (la pub volontaire +25 reste disponible, sinon le « sans pub » supprimerait une récompense choisie).

## Pub récompensée volontaire « +25 étoiles »

- Offre : **Regarder une pub = +25 ★**, 100 % volontaire, jamais forcée,
  jamais pendant une course. Emplacements : proposition commerciale
  (étoiles insuffisantes), onglet Club, écran Missions (quotidien),
  game over (bouton sous Continuer + proposition Continuer).
- **Confirmation explicite** avant lancement (modale : récompense, limite
  restante, mention pub réelle AdMob ou simulation TEST selon l'état réel).
- **Visionnage complet obligatoire** : vraie pub = crédit uniquement
  depuis le callback récompense du SDK (`OnUserEarnedReward`) ;
  simulation TEST = compte à rebours 5 s étiqueté TEST ; abandon =
  aucune étoile et compteur non consommé ; seul l'état complet crédite
  (`RewardedAdService.CompleteWatch`).
- **Limite quotidienne configurable OWNER** : dashboard → Économie →
  « Pub récompensée +25 étoiles : limite/jour » (défaut **5/jour**, 0 =
  désactivé, max 20). Compteur persistant `SaveData`
  (`RewardedAdDate/CountToday/TotalWatched`, reset minuit UTC).
- **Repli simulation TEST** clairement étiquetée si la vraie pub n'est pas
  prête (SDK, réseau, consentement, plateforme non mobile) : jamais
  présentée comme vraie pub. **Réservé aux builds de développement**
  (`DevTools.Enabled` : éditeur, build debug, directeurs QA) : dans un
  build store, seule la vraie pub AdMob prête peut créditer — aucun grant
  TEST gratuit pour les joueurs (idem achats Club/Pass/Starter/RemoveAds
  simulés et stations radio TEST ; dashboard OWNER protégé par PIN).
- **Mode figé à la confirmation** : le texte confirmé (vraie pub ou
  simulation TEST) est celui qui s'exécute ; si l'état change entre la
  confirmation et l'affichage, refus propre sans crédit, jamais de
  bascule silencieuse.
- **Continuer (game over) confirmé** : coût, solde avant/après et effet
  affichés avant débit, aucun achat en 1 tap.
- **Radio** : 6 stations, 3 gratuites, 3 premium (Club/achat, confirmation
  explicite ; achat TEST builds dev uniquement, aucun bouton d'achat en
  build store tant que le billing réel n'est pas branché). Aperçu premium
  12 s, **1 seul par station et par session**, non prolongeable en
  re-tapant et non répétable en boucle ; ensuite « Aperçu utilisé ».
- **Changement de formule averti** : activer un autre plan pendant qu'un
  plan est actif affiche le remplacement sans remboursement du temps
  restant, et la perte des tenues en cas Club → Pass.
- **Service pub unique (P0-3 fermé)** : les anciens placements MetaHub
  +100/+75/+60 à caps séparés sont supprimés du catalogue et
  `MetaLogic.CompleteRewardedSimulation` ne crédite plus rien ; le
  bouton MetaHub passe par le même `RewardedAdService` (+25, limite
  OWNER) que la boutique.
- **Grants TEST gatés (P0-2)** : achats simulés MetaHub/boutique
  refusés hors build dev (`DevTools.Enabled`, gate explicite
  `testGrantsAllowed` dans `MetaLogic`), dashboard OWNER sous PIN,
  repli pub simulation réservé dev. En build store, seule la vraie
  pub AdMob crédite et aucun abonnement TEST ne s'active côté joueur.
- **Réglages OWNER prix consommés** : surcharges héros étoiles/cadeaux
  (dashboard Personnages) et prix skins 1/2 (dashboard Économie)
  branchées par délégués sur `CharacterCatalog.UnlockCost` /
  `EconomyManager.GetSkinPrice` : affiché == débité, Santa compris
  (sa tenue se débite à 600/1 500 via `TryBuySkin(CharacterId)`,
  possession historique PlayerPrefs reconnue).

### AdMob réel branché (3.1, compte Mustapha France/EUR)

- App Android non publiée « FROST RUN », App ID public
  `ca-app-pub-9995479950894538~7656747598` (manifeste Android +
  `AdMobRewardedAdProvider`), bloc récompensé « FROST RUN - Pub 25
  etoiles » `ca-app-pub-9995479950894538/8475326049`, récompense 25 ★.
  IDs publics, commitables.
- SDK **Google Mobile Ads Unity 11.7.0** embarqué dans
  `Packages/com.google.ads.mobile` (registre OpenUPM bloqué par
  `TAR_ENTRY_ERROR fchown` dans l'environnement de build ; tarball
  officiel extrait tel quel) + External Dependency Manager.
  Dépendances Android : play-services-ads 25.5.0, UMP 4.0.0,
  constraintlayout, lifecycle-process, fragment.
- **Consentement UMP** avant toute demande (RGPD France) : pas de pub si
  `CanRequestAds()` est faux. `MaxAdContentRating = G` (tous publics),
  `TagForChildDirectedTreatment/UnderAgeOfConsent = False` (jeu tous
  publics, pas « conçu pour enfants »), cohérent avec les réglages
  console : classification max G, catégories sensibles bloquées, alcool
  et jeux d'argent bloqués. **Options de confidentialité UMP** exposées
  dans Réglages quand le statut UMP l'exige.
- **Builds de développement** (éditeur, debug, QA — `DevTools.Enabled`) :
  bloc de test officiel Google
  (`ca-app-pub-3940256099942544/5224354917`), jamais le vrai bloc (aucun
  trafic invalide). Build store : vrai bloc. Récompense SDK validée
  strictement (montant 25 attendu sur le bloc réel, sinon aucun crédit ;
  montant du bloc de test accepté uniquement en dev, logué « BLOC TEST
  Google » jamais « réel ») ; chaque pub est `Destroy()` une seule fois
  après fermeture/échec/remplacement. Crédit depuis le callback
  récompense sans exiger une pub « prête » (la pub affichée est déjà
  consommée à ce moment). Échec de chargement/consentement tardif :
  retry borné (backoff 30 s chargement, 60 s UMP, verrou session si
  consentement refusé, reprise via les options de confidentialité).
- **Aucun interstitiel, aucune bannière** : seul le format récompensé
  volontaire existe dans le code.
- Crédit uniquement depuis le callback récompense SDK ; fermeture sans
  récompense = abandon ; échec d'affichage = message, aucun crédit.
  Confirmation explicite et limite quotidienne OWNER conservées.
- **État réel non prouvé sur appareil** : app AdMob non publiée, examen
  de l'app et profil de paiement = Mustapha après publication Play.
  Tant qu'aucun appareil Android n'a chargé/montré une vraie pub, le
  comportement observé reste le repli TEST. iOS : pas d'app AdMob créée,
  simulation TEST étiquetée.
- `app-ads.txt` : fichier fourni dans `docs/store/app-ads.txt`, à
  héberger par Mustapha à la racine du domaine développeur déclaré dans
  Play Console (le commit dans ce repo ne suffit pas).
- Déclarations stores mises à jour : privacy + Data Safety/IARC
  (`docs/store/`). Si backend un jour : SSV AdMob avant crédit.

## Tests à faire (QA / Mustapha)

1. Boutique héros : prix/raretés 750/1 500/2 500/5 000 ★ + ◆, achat payable
   → confirmation → débit exact ; non payable → proposition complète.
2. Proposition : payer en ◆, compléter par échange, pub +25, Club, Pass,
   missions, retour — chaque option, FR et EN, aucun chevauchement texte.
3. Sélection : héros verrouillé (Débloquer et Jouer) → même proposition ;
   archétype affiche rareté + ★/◆ identiques à la boutique.
4. Club : activation TEST mensuel/essai/Pass, droits immédiats (héros,
   circuits, tenues Club seulement), annulation, restauration, expiration
   Pass après 30 j (horloge), retour gratuit sans perte des acquis.
5. Pub : confirmation, abandon = rien, complet = +25 ★ une seule fois,
   limite 5/jour (puis réglage OWNER 0/2/20), reset lendemain, compteur
   après redémarrage app.
6. Game over : bouton pub, Continuer sans étoiles → proposition, Continuer
   payé inchangé. Missions : bouton pub quotidien à jour.
7. Accueil : pastille Club (prix, état TEST actif), soldes cohérents
   accueil/boutique/sélection après chaque opération.
8. Régression : anciennes sauvegardes (héros déjà débloqués conservés),
   dashboard OWNER abonnements/économie (prix héros/skins modifiés =
   affichés et débités), MetaHub (pub = même compteur +25 que la
   boutique, aucun +75), expiration Pass en cours de session et après
   redémarrage (héros reverrouillés, acquis gratuits conservés),
   Club → Pass (tenues retirées) puis Pass → Club (tenues revenues).
