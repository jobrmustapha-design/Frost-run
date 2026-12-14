# FROST RUN V4 — Agent 6/6 : intégration, QA, iOS, packaging (préparation)

Date : 14 décembre 2026. Base : 3.1.1 (versionCode 7). Référence :
`docs/CAHIER_DES_CHARGES_V4.md`.
**Statut global : PRÉPARATION IMPLÉMENTÉE, À TESTER par l'intégrateur**
après les agents 1-5. Aucun build final, aucun commit par l'agent 6
(mission). Aucun statut « VALIDÉ PAR MUSTAPHA ». Dépenses : 0 €.
Rien de simulé n'est présenté comme réel dans ce document.

Périmètre respecté : `Core/*` sauf `GameBootstrap.cs`, `Editor/*` sauf
`UrpSetup.cs`, `Services/AuthService.cs`, `Services/DevTools.cs`,
`Utilities/*`, `tools/validation/*`, `docs/*`, `.gitignore` (secrets),
`ProjectSettings` en lecture/préparation seulement (version finale =
intégrateur). Gameplay/UI/Characters/Tracks/autres Services/Meta :
non touchés.

---

## 0. Constats bloquants trouvés et corrigés dans le périmètre

1. **Downgrade de version silencieux (corrigé)** —
   `ProjectSetup.ApplyPlayerSettings()` forçait `bundleVersion = "3.1.0"`,
   `Android.bundleVersionCode = 6`, `iOS.buildNumber = "6"` à chaque
   `EnsureProject()`, donc avant **chaque build**. Le prochain build V4
   serait reparti en 3.1.0/code 6 par-dessus la 3.1.1/code 7 installée
   (mise à jour refusée / confusion totale). Ces trois affectations sont
   retirées : la version est posée par l'intégrateur dans
   `ProjectSettings`, le setup ne la touche plus.
2. **Arguments QA = grants TEST en release (corrigé)** — `DevTools`
   activait les simulations TEST dans n'importe quel build lancé avec
   `-qa31`/`-playtest`/`-qa-capture`, y compris un futur build store.
   Désormais : environnement DEV uniquement, et les arguments QA sont
   inopérants dans un player Android/iOS (le player QA Linux/éditeur
   reste couvert).
3. **Utilisateurs simulés en production (corrigé, opt-in intégrateur)** —
   `LocalSimulatedAuthService` semait 5 utilisateurs TEST dès que la
   liste restaurée était vide. Nouveau paramètre
   `seedTestUsersIfEmpty` (défaut `true` = comportement DEV inchangé) :
   l'intégrateur doit passer `EnvironmentConfig.AllowsTestGrants`, et
   `PurgeSimulatedUsers()` nettoie un appareil déjà semé.

## 1. Environnements DEV / STAGING / PRODUCTION

Code : `Assets/_Project/Scripts/Core/EnvironmentConfig.cs` (nouveau).
Résolution : symbole explicite `FROST_DEV` / `FROST_STAGING` /
`FROST_PRODUCTION` (PlayerSettings > Scripting Define Symbols, posé par
l'intégrateur/CI) > éditeur ou build de développement = DEV > sinon
**PRODUCTION par défaut sûr** (un build release sans symbole ne peut
jamais activer un grant TEST).

| Règle | DEV | STAGING | PRODUCTION |
|---|---|---|---|
| Grants TEST gratuits (Club/Pass/radio simulés, pub simulée +25) | Oui | **Non** | **Non** |
| Achats | Simulation locale étiquetée TEST | Sandbox store (Play licence testers / StoreKit sandbox), aucun débit réel | Réels, facturés par le store |
| Pubs AdMob | Blocs de test Google | Blocs de test Google | Vrais blocs uniquement |
| Utilisateurs simulés dashboard | Semés (TEST, `example.invalid`) | Non semés | Non semés, purge si présents |
| Logs | Détaillés | Détaillés | Minimaux, jamais de donnée perso/reçu/ID pub |
| Backend / vérification reçus | Aucun | Requis si backend branché | Requis si backend branché |
| Distribution | APK debug Mustapha, player QA Linux | Test fermé Play / TestFlight | Play Store / App Store |

État réel : **aucun backend n'existe** (`BackendBaseUrl` vide, traité
comme « pas de backend », jamais d'URL inventée). Aucun secret dans le
code d'environnement ; les URLs publiques futures iront dans
`EnvironmentConfig`, les clés serveur jamais dans le client ni Git.

À brancher par l'intégrateur/agents concernés (hors périmètre 6) :
`DevTools` consomme déjà `AllowsTestGrants` ; AdMob doit consommer
`UseTestAdUnits` ; le billing doit consommer `UseStoreSandbox` ;
`AuthService` doit recevoir `seedTestUsersIfEmpty:
EnvironmentConfig.AllowsTestGrants`.

## 2. iOS — préparation honnête

**Ce qui est prêt dans le projet (vérifié par lecture des fichiers) :**
bundle ID `com.aimadepractical.perenoeldash` (identique Android,
`ProjectSettings` + `ProjectSetup.BundleId`), iOS minimum 15.0, IL2CPP,
portrait verrouillé, icônes `Assets/_Project/Art/Identity/ios/
AppIcon.appiconset/` (20→1024 px, jeu complet iPhone/iPad présent),
icône 1024 store (`docs/store/assets/icon-1024.png`), visuel de
chargement `loading_1080x1920.png`, menu `Frost Run/Build iOS (projet
Xcode)` (`BuildTools.BuildIos`, qui avertit désormais explicitement),
politique de confidentialité FR/EN en brouillon
(`docs/store/PRIVACY_POLICY_FR_EN.md`, champs `[ÉDITEUR]`,
`[E-MAIL SUPPORT]`, `[DATE D'EFFET]` à compléter par Mustapha).

**Ce qui est IMPOSSIBLE ici, et ne doit pas être prétendu fait :**
compiler, signer, archiver ou envoyer une Release iOS exige **un Mac +
Xcode + un compte Apple Developer** (99 USD/an pour publier ; compte
gratuit = test sur son propre iPhone seulement, certificats 7 jours).
Aucun de ces éléments n'est disponible/autorisé (dépenses 0). **Aucune
Release iOS n'a été compilée.** L'export du projet Xcode depuis Unity
est la limite de ce qui peut être préparé sur cette machine.

Checklist iOS à exécuter le jour où Mac + compte existent (dans l'ordre) :

1. **App ID / Bundle ID** : enregistrer `com.aimadepractical.perenoeldash`
   dans Apple Developer, créer l'app dans App Store Connect (titre
   complet « FROST RUN — Endless Adventure », homonymes connus).
2. **Icônes** : vérifier l'icône 1024 **sans canal alpha** (rejet Apple
   sinon) ; Unity génère les tailles depuis l'icône assignée — contrôler
   le rendu sur l'écran d'accueil, pas seulement le fichier.
3. **Écran de lancement** : Unity génère le Launch Screen storyboard ;
   vérifier fond bleu nuit + logo, aucun étirement sur 6,1"/6,7"/SE,
   safe areas (Dynamic Island).
4. **Privacy** : `PrivacyInfo.xcprivacy` (manifest de confidentialité,
   obligatoire, y compris pour les SDK tiers type AdMob/Google Mobile
   Ads — utiliser celui fourni par le SDK), étiquettes « App Privacy »
   App Store Connect cohérentes avec la politique FR/EN et le Data
   Safety Android, URL de politique hébergée et publique.
5. **ATT (App Tracking Transparency)** : AdMob + IDFA ⇒ demande ATT
   (`NSUserTrackingUsageDescription` en FR/EN, texte honnête) **avant**
   toute collecte, `SKAdNetworkItems` du SDK Google dans l'Info.plist,
   UMP en plus pour le RGPD. Refus ATT = pubs non personnalisées, jeu
   entièrement jouable (scénario QA-V4-17). Ne pas contourner : pas de
   fingerprinting.
6. **Achats Apple (StoreKit)** : créer les mêmes produits que Play
   (Club mensuel/annuel, Season Pass, Lifetime, Remove Ads, packs) avec
   des IDs alignés entre stores, groupe d'abonnement unique Club,
   **bouton « Restaurer les achats » obligatoire** (rejet sinon),
   gestion renouvellement/annulation/remboursement (notifications
   serveur App Store Server Notifications v2 quand le backend existera),
   test en sandbox + TestFlight avant soumission.
7. **AdMob iOS** : créer l'app iOS dans AdMob (ID d'app iOS distinct de
   l'Android), bloc récompensé iOS, `app-ads.txt` déjà préparé
   (`docs/store/app-ads.txt`, à héberger sur le domaine développeur),
   consentement UMP iOS.
8. **Sign in with Apple** : obligatoire seulement si un login tiers
   (Google/Facebook) est proposé un jour ; aucun compte aujourd'hui ⇒
   non requis, à réévaluer si AuthService devient réel.
9. **TestFlight puis App Store** : archive Xcode signée (certificat
   Distribution + profil App Store), envoi App Store Connect, testeurs
   internes, captures 6,7" et 6,1" (et iPad si universel — décision à
   prendre : iPhone-only simplifie la QA, universel élargit le marché),
   classification d'âge, conformité export (chiffrement standard =
   exemption à déclarer), review notes expliquant pub volontaire et
   achats facultatifs.
10. **Numéros** : `bundleVersion` alignée Android, `iOS.buildNumber`
    croissant à chaque envoi (le setup ne l'écrase plus, voir §0).

Décisions Mustapha (dépenses/choix, rien engagé) : compte Apple
Developer 99 USD/an, accès à un Mac (personnel, loué, ou CI macOS
payante), iPhone-only vs universel iPad, e-mail support public.

## 3. Sécurité et fiabilité

**Implémenté dans le périmètre (logique pure, testable hors Unity) :**

- `Utilities/TransactionGuard.cs` — anti-duplication : chaque ID de
  transaction (achat, restauration, pub récompensée) ne peut être
  réclamé qu'une fois ; ID vide/invalide = refus de créditer ; plafond
  512 entrées. Règle d'usage documentée dans le fichier : persister la
  réclamation **avant** de créditer (crash entre les deux = crédit
  récupérable par restauration, jamais double crédit). À brancher par
  l'agent économie/billing sur `SaveManager` (hors périmètre 6).
- `Utilities/SaveIntegrity.cs` — checksum SHA-256 (détection de
  corruption, **pas** anti-triche : aucun secret client), écriture
  atomique (`.tmp` + fsync + remplacement) avec copie `.bak`, lecture
  avec repli sur la copie. À brancher par le propriétaire de
  `SaveManager`. Objectif : fermeture en pleine course / crash pendant
  l'écriture ≠ progression perdue ni reset silencieux.
- `DevTools` durci (§0.2), `AuthService` sans semis TEST en production
  (§0.3), `EnvironmentConfig` défaut production sûr (§1).
- `.gitignore` renforcé : `*.p8`, `AuthKey_*.p8`, `*.cer`,
  `key.properties`, `local.properties`, comptes de service JSON,
  `google-services.json`, `GoogleService-Info.plist` (en plus des
  keystores/licences/env déjà exclus). **Aucun secret dans Git** :
  seuls des IDs publics (AdMob) y figurent ; scan du diff à refaire par
  l'intégrateur avant commit (checklist §5).

**Conçu/documenté, à implémenter quand les services existeront :**

- *Vérification des achats* : aujourd'hui aucun billing réel, donc
  aucune vérification serveur possible — le dire, pas le simuler.
  Cible : validation des reçus côté serveur (Play Developer API /
  App Store Server API), notifications temps réel (RTDN Play, App
  Store Server Notifications v2), droits accordés par le serveur,
  client en lecture seule. En attendant, validation locale du store +
  `TransactionGuard` + restauration.
- *Erreurs réseau / reprise* : le jeu reste jouable hors-ligne
  (exigence V4) ; toute fonction réseau (pub, achat, futur backend)
  échoue proprement avec message clair, aucun blocage, aucun débit,
  reprise automatique au retour du réseau (re-vérification des droits
  au lancement et à la reprise, jamais d'écrasement d'une progression
  hors-ligne plus récente par une synchro ancienne).
- *Confidentialité* : aucun compte, aucune donnée perso collectée par
  le jeu, analytics locale désactivable, AdMob/UMP décrits dans la
  politique FR/EN ; ne jamais journaliser e-mail, reçu complet, IDFA/
  GAID ou jeton, y compris dans les rapports de crash futurs.
- *OWNER* : aucun privilège production dans le client (PIN local =
  outil de développement, pas une sécurité) ; rôles/suspensions réels
  exigeront le backend authentifié (voir `docs/OWNER_ADMIN.md`).

## 4. Plan de tests V4 (harness prêt)

Machine-readable : `tools/validation/qa_v4_matrix.json` (18 scénarios,
5 tailles Android, classes iOS). Checks automatisés ajoutés au
directeur QA existant (`Core/Qa31Director.cs`, `-qa31`) :
`v4-environnement-qa-dev`, `v4-transaction-anti-duplication`,
`v4-sauvegarde-checksum` — en plus des 41 checks 3.1 (boutique, pub,
radio, héros, trains, poursuite). **Non exécutés par l'agent 6**
(agents 1-5 en parallèle, pas de build final dans la mission) :
l'intégrateur les lance et joint les logs/captures au rapport V4.

| ID | Scénario | Critère d'acceptation | Moyen |
|---|---|---|---|
| QA-V4-01 | Nouveau joueur | 1er lancement, tutoriel/accueil propres, sauvegarde créée, aucun droit premium | Manuel + captures 5 tailles |
| QA-V4-02 | Joueur gratuit | Progression possible sans payer ; pub volontaire +25 exacte, abandon = 0 | `-qa31` + appareil |
| QA-V4-03 | Club actif | Droits immédiats, expiration propre, renouvellement sans perte | Sandbox store + `-qa31` |
| QA-V4-04 | Season Pass | Droits pendant la saison, grants retirés à l'expiration, héros achetés conservés | `-qa31` expiration |
| QA-V4-05 | Lifetime | Droit permanent, survit réinstallation via restauration | Sandbox + manuel |
| QA-V4-06 | Solde insuffisant | Proposition complète (pub/Club/Pass/échange), **aucun débit**, retour propre | `-qa31` proposition |
| QA-V4-07 | Achat héros/tenue | Confirmation explicite, débit unique exact, équipement immédiat | `-qa31` + manuel |
| QA-V4-08 | Radio premium | Aperçu limité, achat confirmé, annulation = aucun déblocage | `-qa31` radio |
| QA-V4-09 | Circuit verrouillé | Aperçu visible, conditions claires, lancement impossible, héros non masqué à tort | Manuel 5 tailles |
| QA-V4-10 | Continuer (game over) | Toutes options (★/◆/pub/Club/Pass/gratuit), reprise au bon endroit, 1 seul débit | `-qa31` continuer |
| QA-V4-11 | Restaurer les achats | Réinstallation + même compte = droits retrouvés, aucun double crédit | Sandbox, manuel |
| QA-V4-12 | Annuler abonnement | Droits jusqu'à fin de période, message honnête, pas de dark pattern | Sandbox, manuel |
| QA-V4-13 | Hors-ligne | Course complète OK, boutique/pub indisponibles proprement, aucun crash | Mode avion, appareil réel |
| QA-V4-14 | Fermeture en course | Kill app en course, relance : progression/records intacts, pas de corruption | Appareil + checksum |
| QA-V4-15 | Achat interrompu | Kill pendant paiement, reprise : crédité 0 ou 1 fois, jamais 2 | Sandbox + TransactionGuard |
| QA-V4-16 | Sauvegarde corrompue | Repli `.bak`, message au joueur, jamais de reset silencieux | SaveIntegrity + manuel |
| QA-V4-17 | Refus UMP/ATT | Aucune pub forcée/personnalisée, jeu jouable, choix modifiable | Appareil réel |
| QA-V4-18 | Mise à jour installée | Même package/signature, versionCode supérieur, données conservées | Gate packaging §5 |

**QA multi-tailles** (directive Mustapha, avant livraison) : 540×960,
720×1280, 720×1600, 1080×1920, 1080×2400 — `-qa31` complet à chaque
format + captures des écrans clés inspectées pleine taille (accueil,
sélection héros, circuits, boutique, missions, game over, HUD course) :
aucun texte tronqué/déformé, aucun chevauchement, safe areas, boutons
tactiles suffisants au 540×960. La 3.1.0 avait prouvé 41/0 à
1080×1920, 720×1280 et 540×960 ; la V4 doit re-prouver les 5 formats
après les changements des agents 1-5, pas hériter du résultat.

## 5. Packaging — gate obligatoire (anti-régression 3.1.0)

Rappel : la 3.1.0 était non installable car `resources.arsc` avait été
recompressé en ZIP_DEFLATED ; Android 11+ exige `resources.arsc`
**stocké sans compression** (compress_type 0) pour targetSdk ≥ 30.
Corrigé en 3.1.1 (vérifié : STORED, zipalign OK, apksigner v2+v3 OK,
même certificat debug `26bee45d…5540ac`, package
`com.aimadepractical.perenoeldash`, code 7 > 6 — voir
`docs/RAPPORT_3_1.md`).

Nouveau harness : `tools/validation/check_apk_packaging.py` (stdlib,
aucune dépendance) + pré-vol dans `BuildTools` (extension `.apk`/`.aab`
cohérente, bundle ID exact, version journalisée avant build).

Checklist intégrateur, **dans cet ordre, avant toute livraison** :

1. `tools/validation/validate.sh` : 0 erreur.
2. Build ; sortie en **`.apk`** (test) ou `.aab` (Play), jamais renommée.
3. `python3 tools/validation/check_apk_packaging.py <apk>` : code 0
   obligatoire (`resources.arsc` STORED, pas de doublon, package exact).
4. `zipalign -c -p 4 <apk>` OK ; `apksigner verify --print-certs <apk>` :
   certificat **identique** à la version installée chez Mustapha
   (sinon mise à jour impossible sans désinstallation = perte de save).
5. `aapt2 dump badging <apk>` : package, `versionCode` strictement
   supérieur au précédent livré, `versionName`, minSdk/targetSdk.
6. Taille + SHA-256 dans le rapport ; installation par-dessus la
   version précédente testée (QA-V4-18) avant envoi à Mustapha.
7. Scan secrets du diff avant commit (aucun keystore, clé, jeton,
   mot de passe ; IDs AdMob publics seulement).

## 6. Fichiers de l'agent 6

Nouveaux : `Core/EnvironmentConfig.cs`, `Utilities/TransactionGuard.cs`,
`Utilities/SaveIntegrity.cs` (+ `.meta`), `tools/validation/
check_apk_packaging.py`, `tools/validation/qa_v4_matrix.json`,
`docs/V4_AGENT6_QA_IOS.md` (ce rapport).
Modifiés : `Editor/ProjectSetup.cs` (versions non écrasées),
`Editor/BuildTools.cs` (pré-vol packaging, avertissement iOS),
`Services/DevTools.cs` (environnement + QA Android/iOS inopérant),
`Services/AuthService.cs` (semis TEST opt-in + purge),
`Core/Qa31Director.cs` (3 checks V4), `tools/validation/README.md`,
`.gitignore` (secrets Apple/backend).

## 7. Restant honnête / décisions

- Code agent 6 **non compilé ni exécuté** dans cette mission (parallèle
  agents 1-5, pas de build final) : `validate.sh`, `-qa31` 5 formats et
  le gate packaging sont à lancer par l'intégrateur ; tout échec est un
  bloquant de livraison, pas un détail.
- Branchements hors périmètre à faire : AdMob→`UseTestAdUnits`,
  billing→`UseStoreSandbox` + `TransactionGuard`, SaveManager→
  `SaveIntegrity`, AuthService→`seedTestUsersIfEmpty`.
- iOS : Mac + compte Apple Developer (99 USD/an) + décisions §2.
- Backend (comptes, vérification reçus serveur, OWNER production) :
  inexistant, à chiffrer/décider séparément ; rien n'est simulé comme
  réel en attendant.
- Validation finale : test Redmi de Mustapha sur la V4 livrée avec
  preuves (captures, vidéo, logs QA, SHA-256).
