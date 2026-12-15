# FROST RUN V4 — Agent 4/6 : Audio / Radio / AdMob (2026-12-14)

Périmètre exclusif respecté : `AudioManager.cs`, `RadioManager.cs`,
`RadioCatalog.cs`, `RewardedAdService.cs`, `AdMobRewardedAdProvider.cs`,
`AndroidManifest.xml` (partie AdMob), `docs/VOICE.md`, ce rapport.
Aucun autre fichier touché, aucun commit, dépenses 0.

## 1. Bibliothèque audio / radio

### Catalogue V4 : 11 stations, une par ambiance (5 gratuites / 6 premium)

| Station | Ambiance | Accès | Prix catalogue |
|---|---|---|---|
| Frost FM | Hiver | Gratuit | — |
| Neon Drive | Synthwave | Gratuit | — |
| Tropical Breeze | Tropical | Gratuit | — |
| Volcano Rock | Rock | Club ou achat | 1,99 € |
| Aurora Lounge | Chill | Club ou achat | 1,99 € |
| Golden Groove | Funk | Club ou achat | 2,49 € |
| Pulse Circuit *(nouveau V4)* | Electronic | Gratuit | — |
| Bass Drop *(nouveau V4)* | EDM | Club ou achat | 2,49 € |
| Deep Space *(nouveau V4)* | Ambient | Gratuit | — |
| Starforge *(nouveau V4)* | Futuriste | Club ou achat | 2,49 € |
| Epic Summit *(nouveau V4)* | Épique | Club ou achat | 2,99 € |

**Métadonnées / droits** : chaque station porte `Ambiance`, `RightsFr/En`
(affichés dans le lecteur). Toutes les musiques sont des compositions
originales synthétisées par code (`AudioManager.CreateStationClip` :
accords/basse/batterie/mélodie depuis BPM/fréquence/onde/seed) — aucun
fichier tiers, aucun échantillon, aucune mélodie sous droits, donc
**aucun morceau sans droits**. Règle écrite dans `RadioCatalog` : ne
jamais ajouter de morceau externe sans licence documentée là +
`docs/LICENSES.md`. Boucle historique `music.mp3` : notre synthèse sur
Jingle Bells (domaine public 1857), déjà documentée dans
`docs/LICENSES.md`. Achat radio = simulation TEST étiquetée, builds dev
uniquement, confirmation explicite ; aucun bouton d'achat en build store
tant que le billing réel n'est pas branché (inchangé, rien de simulé
présenté comme réel).

### Lecteur (menu Radio, `RadioManager`)

- **Play/pause** ⏸/▶, **précédent/suivant** ⏮/⏭ (stations débloquées
  uniquement, bouclage, verrouillées sautées — logique pure
  `RadioCatalog.StepIndex`).
- **Favoris** ♥/♡ sur la station en écoute (+ ♥ sur les cartes),
  **historique** des 3 dernières écoutes affiché (10 conservées, sans
  doublon). Persistance `PlayerPrefs` (clés `frost_radio_favorites` /
  `frost_radio_history`) : aucun champ `SaveData` requis (hors
  périmètre), ids validés contre le catalogue au chargement.
- **Filtre par ambiance** (bouton cyclant Toutes → 11 ambiances),
  **pagination** 2×3 (11 stations = 2 pages), ambiance + circuit
  affichés sur chaque carte, ligne de droits de la station en écoute.
- **Aperçu premium** inchangé : 12 s, 1 seul par station et par session,
  non prolongeable, retour auto à la station choisie.
- **Volumes musique vs effets indépendants** : sliders séparés persistés
  (`MusicVolume`/`SfxVolume`), inchangés. Pause joueur distincte de la
  pause gameplay (`AudioManager.SetUserMusicPaused` /
  `IsUserMusicPaused`) : la reprise de course (`PauseMusic(false)` de
  GameManager) ne relance plus une musique mise en pause par le joueur ;
  choisir une station/aperçu lève la pause joueur.
- **Station automatique par circuit** (option existante, mapping corrigé
  V4 — le Désert pointait sur Neon Drive) : Glace/Village/Forêt =
  Frost FM, Ville = Neon Drive, Jungle/Île = Tropical Breeze, Volcan =
  Volcano Rock, Montagnes = Aurora Lounge, **Désert = Golden Groove**.
  Si la station du circuit est verrouillée, la station choisie reste
  (pas de bascule forcée vers une station non débloquée).

## 2. AdMob — TEST vs PRODUCTION, environnements DEV/STAGING/PROD

Séparation formalisée dans `AdMobRewardedAdProvider.Environment` :

| Environnement | Déclencheur | Bloc récompensé |
|---|---|---|
| **DEV** | éditeur / build debug / QA (`DevTools.Enabled`) | TEST officiel Google `ca-app-pub-3940256099942544/5224354917` |
| **STAGING** | build release + define `FROST_STAGING` (alias `FROST_ENV_STAGING` accepté, audit 5.0.1) (test fermé Play) | TEST officiel Google (idem) |
| **PROD** | build store release, sans define staging | Réel Mustapha `ca-app-pub-9995479950894538/8475326049` (app `…~7656747598`) |

- IDs de test officiels Google complets dans le code (Android app
  `…~3347511713`, iOS app `…~1458002511`, iOS rewarded `…/1712485313`).
- **Jamais de clic de test sur prod** : la garde DEV prime sur tout
  define (aucun moyen de forcer PROD dans un build de test) ; STAGING
  utilise aussi le bloc de test. Logs étiquetés par environnement
  (`DEV/STAGING (bloc TEST Google)` vs `PROD (bloc réel Mustapha)`),
  repli simulation locale étiqueté TEST et réservé aux builds dev
  (en store, pub non prête = aucun crédit, jamais de grant gratuit).
- `AndroidManifest.xml` : garde l'App ID réel (exigence SDK, sinon crash
  au démarrage) dans tous les builds ; la séparation se fait sur le bloc
  (documenté dans le manifeste). Ce sont des IDs publics, pas des secrets.
- **Consentement UMP / RGPD** (inchangé, vérifié) : `ConsentInformation`
  + formulaire si requis avant toute demande, `CanRequestAds()` exigé
  pour charger, refus = verrou session (pas de boucle), options de
  confidentialité exposables (`PrivacyOptionsRequired` /
  `ShowPrivacyOptions`, déjà branchées dans l'UI réglages), retry borné
  60 s sur erreur technique. Classification **G tous publics**
  (`MaxAdContentRating.G`, pas « conçu pour enfants ») ; réglages
  console (catégories sensibles bloquées) = Mustapha.
- **ATT iOS documenté** (en-tête du provider) : pas d'app iOS AdMob →
  aucun ID iOS de production, aucune pub réelle iOS (DEV/STAGING iOS =
  bloc de test Google). Procédure quand l'app iOS existera : IDs réels +
  `NSUserTrackingUsageDescription` + prompt ATT avant pub personnalisée
  (refus = non personnalisé, jamais de blocage du jeu), UMP reste la
  porte RGPD.
- **Récompensée volontaire +25 étoiles** (inchangé, vérifié) :
  confirmation explicite UI, crédit uniquement depuis le callback
  récompense SDK avec montant strictement validé (25), abandon = rien,
  limite quotidienne OWNER (défaut 5, max 20, compteur persistant).
- **Aucune pub au démarrage/menu/pleine action** : seul appelant de
  `TryShowRealAd` = `UIManager.RequestRewardedAd` (écran d'offre avec
  confirmation, hors course). Au démarrage : uniquement consentement
  UMP si la loi l'exige + préchargement, aucune pub affichée.
- **Interstitiel : absent** (décision, pas « limité ») — aucun code
  `InterstitialAd`/`BannerView` dans le projet, aucun bloc à créer ;
  constantes de politique `RewardedAdService.InterstitialEnabled=false`,
  `ClassicAdsEnabled=false`. **Lifetime/Club** : aucune pub classique
  (il n'y en a pour personne) ; la récompensée reste 100 % facultative
  pour tous, y compris Lifetime — jamais forcée, jamais un péage.

## 3. Voix de félicitation supprimées — vérifié V4

Greps relancés le 2026-12-14 (détail dans `docs/VOICE.md`, mis à jour
radio 11 stations) : hors commentaires d'absence (`Qa31Director`,
`HeroReactionHud`), zéro voix/TTS/bravo/waouh/bien joué/TextToSpeech/
AVSpeech, zéro champ voix de sauvegarde. **Effets + musique seulement.**

## Preuves

- Compilation C# sans Unity (`tools/validation/validate.sh`, stubs) :
  **aucune erreur dans les 5 fichiers du périmètre**. Le build global
  échoue uniquement sur un doublon `SaveIntegrity` en cours d'intégration
  par un autre agent (hors périmètre, non touché).
- Test logique catalogue standalone (dotnet, /tmp) : **19/19 OK** —
  11 stations/ambiances/ids uniques, 5 gratuites, droits partout, prix
  cohérents, 6 mappings circuit demandés, précédent/suivant sautant les
  verrouillées + bouclage, historique dédupliqué, favoris on/off, filtre
  ambiance, aperçu 1/session.
- Greps voix/interstitiel/appelants pub : résultats ci-dessus.

## Limites / à faire par le coordinateur ou Mustapha

1. **`tools/logic-tests/RadioTests.cs` à mettre à jour** (hors périmètre) :
   attend encore « 6 stations / 3 gratuites » → passer à 11 / 5 et
   ajouter mapping désert + StepIndex/historique/favoris (assertions
   prêtes dans la preuve ci-dessus).
2. Pas de test Unity/appareil ici : rendu du lecteur (barre, pagination,
   filtre) à valider en capture QA ; glyphes ⏮⏸⏭♥♡‹› à vérifier dans
   les polices (repli Baloo 2 documenté dans LICENSES, à confirmer
   visuellement).
3. Billing radio réel (Play Billing/StoreKit) toujours à brancher avant
   monétisation ; en attendant TEST dev uniquement, étiqueté.
4. iOS : création app AdMob + ATT + IDs réels = Mustapha, procédure
   documentée dans le provider. Console AdMob (classification G,
   catégories bloquées, examen app, profil paiement) = Mustapha.
5. Build STAGING : définir `FROST_STAGING` dans les Scripting Define
   Symbols du build de test fermé (jamais dans le build store).
6. Favoris/historique en PlayerPrefs (pas dans la sauvegarde cloud
   future) : à migrer si SaveData devient la source unique.
