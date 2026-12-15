# ELARUSH — Rapport d'audit QA / commercial 5.0.1 (squelette à fusionner)

> Agent 6/6 — audit indépendant 3 niveaux (technique, graphique,
> commercial/sécurité) de la **5.0.0 (versionCode 14, commit 2dd0051)**,
> à partir du code, de `docs/RAPPORT_5_0_0.md`, de
> `docs/PRODUCTION_CHECKLIST.md` et des captures
> `docs/playtest/captures-5.0.0/720x1280/`.
> **Aucun build Unity, aucun APK, aucun commit/push** (consigne).
> Périmètre de correction de cet agent : petits défauts sûrs hors
> OWNER / droits d'abonnement / visuel / performance (agents 1–5).
> Tout le reste est **listé**, pas corrigé ici.
> ⚠️ Audit réalisé pendant que les agents 1–5 modifiaient l'arbre de
> travail (OWNER production, targetSdk, billing…) : les constats
> ci-dessous décrivent l'état **5.0.0 commité** ; les correctifs
> concurrents sont signalés comme tels et restent à valider par
> l'intégrateur. Rien n'est VALIDÉ avant le test Redmi de Mustapha.
>
> États utilisés dans tout le rapport :
> - **CORRIGÉ ET TESTÉ** : corrigé par cet agent + preuve exécutée.
> - **CORRIGÉ NON TESTÉ REDMI** : corrigé, pas de preuve sur téléphone.
> - **NON CORRIGÉ** : constat listé, à traiter (agent indiqué).

## Verdict en une phrase

Le jeu 5.0.0 est commercialement **non publiable en l'état** (billing
réel absent, textes TEST partout en build dev, contradictions
Pass/mythiques, fiches stores périmées), mais la base technique est
saine (pas de secret dans le repo, permissions minimales, collisions
et difficulté testées en logique pure) ; les bloqueurs sont surtout
commerciaux et de conformité, pas de gameplay.

---

## 1. Niveau technique

### 1.1 Secrets / repo — OK
- **NON CORRIGÉ (rien à corriger)** : aucun fichier sensible suivi par
  git (`.keystore/.jks/.p12/.p8/.pem/.env/credentials/google-services/
  service-account` : aucun, ni dans HEAD ni dans les noms de fichiers
  de l'historique). Scan HEAD : aucun motif haute confiance
  (clé privée PEM, `ghp_`, `github_pat_`, `sk-`, `AKIA`, `AIza`).
- Les seuls identifiants en dur sont les **App ID / bloc AdMob**
  (identifiants publics par conception, requis dans le manifeste ;
  valeurs non reproduites ici) et le `app-ads.txt` correspondant.
  Ce ne sont pas des secrets, mais ils identifient le compte AdMob :
  le repo étant public, c'est un choix assumé à confirmer.
- CI GitHub : secrets Unity via GitHub Secrets, `permissions:
  contents: read` — bon. **NON CORRIGÉ (mineur)** : actions épinglées
  par tag majeur (`@v4`) et non par SHA (risque supply-chain faible).
- **CORRIGÉ NON TESTÉ REDMI** : `.gitignore` complété avec les données
  joueur locales (`meta.json`, `owner_admin.json` = PIN hashé,
  `analytics_local.jsonl`, `.bak/.tmp` de sauvegarde) qui n'étaient
  pas ignorées si copiées dans le repo. `save.json` l'était déjà.

### 1.2 Permissions Android — minimales, à prouver sur l'AAB final
- Manifeste projet (`Assets/Plugins/Android/AndroidManifest.xml`) :
  **aucune `<uses-permission>` déclarée par le jeu**, seule la
  meta-data AdMob `APPLICATION_ID`. Le plugin Google Mobile Ads
  déclare `INTERNET` ; le SDK fusionné ajoutera vraisemblablement
  `ACCESS_NETWORK_STATE` et `com.google.android.gms.permission.AD_ID`.
- `ProjectSettings` 5.0.0 : `ForceInternetPermission: 0`,
  `ForceSDCardPermission: 0`, minSdk 25, targetSdk 35 (un agent
  concurrent passe à 36 dans l'arbre — à valider), IL2CPP ARM64
  (`AndroidTargetArchitectures: 2`), portrait verrouillé,
  `androidUseCustomKeystore: 0` (signature debug : **NON CORRIGÉ**,
  bloquant store, procédure dans `docs/store/KEYSTORE_PLAY_PROCEDURE_FR.md`).
- ⚠️ **NON CORRIGÉ (à vérifier par l'intégrateur)** :
  `useCustomMainManifest: 0` et templates gradle non activés dans
  ProjectSettings alors que des fichiers existent dans
  `Assets/Plugins/Android/`. Vérifier sur le manifeste **fusionné de
  l'APK/AAB livré** (aapt2/bundletool) : présence de l'App ID AdMob,
  liste exacte des permissions, `debuggable=false` en release,
  `allowBackup`, composants exportés. L'audit code ne peut pas le
  prouver sans build (interdit ici).
- Vibration : `Handheld.Vibrate` sans permission `VIBRATE` déclarée
  par le jeu — vérifier si Unity l'ajoute au manifeste fusionné,
  sinon les vibrations sont silencieusement sans effet sur Android.

### 1.3 Sauvegarde / intégrité — bon, limites honnêtes
- Écriture atomique + `.bak` + checksum SHA-256 (`SaveIntegrity`,
  `SaveManager`), anti-double-crédit par registre `ClaimedRewardIds`,
  sanitisation des soldes. Le checksum détecte la corruption, il
  n'empêche pas la triche locale (assumé dans le code) : acceptable
  tant qu'il n'y a ni classement en ligne ni monnaie achetable réelle.
- **NON CORRIGÉ** : dès que le billing réel existe, les droits
  (Club/Lifetime/mythiques) ne doivent jamais reposer sur la seule
  sauvegarde locale (agent droits).

### 1.4 Tests — couverture logique forte, trous connus
- 584 tests logiques annoncés en 5.0.0 ; fichiers présents :
  collisions (726 lignes), gameplay V4, TrackPlanner, circuits,
  économie 4.0.1, VIP/mythiques, radio, meta, frame-rate, OWNER.
- **NON CORRIGÉ (constat d'audit)** : au moment de l'audit, la
  compilation des tests logiques était **cassée par le WIP concurrent**
  de l'agent droits (`SubscriptionService` référence un type absent
  du `.csproj`) — l'intégrateur doit relancer la suite complète et
  publier le compte exact avant toute livraison 5.0.1.
- Aucun test automatisé ne couvre : rendu/UI réel, AdMob réel, achats
  réels, cold start Android, performances Redmi (voir §2/§3).

### 1.5 Code mort / replis — NON CORRIGÉ (dette, pas bloquant)
- `UiIntegration` contient des replis PlayerPrefs et des
  `TODO-INTEGRATION` anciens ; `UIManager` a un chemin « missions de
  repli » qui crédite de la vraie monnaie si le manager est absent.
  Risque faible mais réel de double source de vérité : à supprimer
  avant production, pas dans cette mission.

---

## 2. Niveau graphique (constats seulement — agent visuel)

Captures 5.0.0 inspectées : `accueil.png`, `boutique-club.png`,
`gameplay-paris.png` (720×1280, seul format produit en 5.0.0).

- **NON CORRIGÉ** : accueil — pastille `OWNER` coupée au bord gauche,
  chevauchant la navigation ; filigrane « Development Build » sur les
  captures (build de capture, à ne jamais utiliser en fiche store) ;
  libellé « Réglages » de la nav basse tronqué/couvert.
- **NON CORRIGÉ** : boutique Club — texte Lifetime tronqué
  (« 9 circuits + Paris… » coupé), bandeau supérieur tronqué
  (« Tu joues gratuitement : Elaphe et Arsalan… »), ligne TEST rouge
  peu lisible. (Le contenu Pass est un défaut commercial, §3.2.)
- **NON CORRIGÉ** : gameplay Paris — HUD lisible dans l'ensemble,
  mais pièces dorées énormes au premier plan, badge « ↓ GLISSE ! »
  blanc sur chaussée claire, bandeau poursuite en bas partiellement
  masqué par le poursuivant. Héros encore procédural stylisé, loin
  des planches validées (limite déjà dite dans le rapport 5.0.0).
- **NON CORRIGÉ** : aucun format autre que 720×1280 capturé en 5.0.0 ;
  la checklist exige 5 formats + Redmi réel avant gel des captures
  stores. Les captures store existantes (`docs/store/assets/`)
  datent d'avant ELARUSH/Paris/NY : **à refaire**, sans TEST/OWNER.

---

## 3. Niveau commercial / sécurité

### 3.1 Textes TEST / OWNER visibles — bloquant store
- En build de développement (celui des captures et, sauf preuve
  contraire, de l'APK de test), l'UI affiche partout : `TEST`,
  « Achat simulé TEST : aucun paiement réel », `ESSAI 7 JOURS EN
  TEST`, pastille `OWNER`, badge `MODE TEST OWNER`. C'est honnête
  pour un test interne, **interdit en production** (rejet store +
  tromperie si un prix est affiché sans billing réel).
- Mécanisme existant : `EnvironmentConfig` (DEV = éditeur/debug,
  release = PRODUCTION, grants TEST refusés en production) et
  `DevTools` (arguments QA inertes sur Android/iOS). **NON CORRIGÉ
  ici (agents OWNER/droits)** : à la 5.0.0, la pastille OWNER restait
  visible et le premier venu pouvait créer le PIN OWNER sur un build
  dev partagé ; un correctif concurrent (OWNER fermé en PRODUCTION)
  était en cours dans l'arbre pendant l'audit — **à prouver** :
  build release sans pastille, sans F9, sans grant TEST, captures à
  l'appui, avant soumission.
- **NON CORRIGÉ** : décider et documenter quel build Mustapha teste
  (dev avec TEST assumé) vs quel build part en store (production,
  zéro TEST/OWNER). Ne jamais envoyer l'APK debug signé actuel.

### 3.2 Économie / boutique — contradictions à corriger (agent droits)
Prix catalogue cohérents entre `MetaConfig` et `SubscriptionService` :
Club 3,49 €/mois, Pass 5,99 €/30 j sans renouvellement, Lifetime
19,99 € une fois, plafond 19,99 €, essai Club 7 jours. Héros
classiques 0/750/1 500/2 500/5 000 ★ (ou cadeaux ≈ ★/4), mythiques
valeur catalogue 12 500/10 000 ★ **non achetables en monnaie de jeu**,
circuits de progression déblocables en jouant (40→750 ★ cumulées ou
distance), radio 11 stations dont 5 gratuites (1,99–2,99 €),
continuations 25/50/75/100 ★ plafonnées (3, Premium 4), pub
volontaire +25 ★ plafonnée par jour. Échanges de monnaies publics
mais asymétriques (50 ◆→200 ★, retour 300 ★→60 ◆) : affiché avant
confirmation, acceptable si assumé.

Contradictions relevées, **NON CORRIGÉES ici (périmètre droits)** :
1. **P0** — Carte Pass de la boutique : badge « ♛ ELAPHE + ARSALAN
   INCLUS » alors que le Pass les exclut (capture `boutique-club.png`,
   `UIManager` ~l.4171, badge appliqué à toutes les formules).
2. **P0** — `PassPerksEn` : « All 7 heroes (including MYTHIC Elaphe
   and Arsalan)… » contredit le FR et le comparateur (5 classiques).
3. **P0** — `MetaConfig` produit Pass `DescEn` : même contradiction
   (« all 7 heroes including MYTHIC… »).
4. **P1** — Commentaires/catalogue héros : « Club / Season Pass /
   Lifetime » pour les mythiques à plusieurs endroits, alors que la
   règle commerciale affichée est Club/À vie uniquement. Une seule
   règle doit survivre, dans le code comme dans les textes.
5. **P1** — « Suppression des pubs » 4,99 € vendue alors qu'il
   n'existe **aucune pub forcée** (récompensée volontaire seulement,
   conservée même après achat) : produit vide en l'état. Retirer de
   la vente ou créer la valeur avant de le vendre. Idem bénéfice
   Club « aucune pub forcée » : vrai mais sans valeur différenciante.
6. **P1** — Libellé boutique héros mythique : « 12 500 ★ · ♛
   ABONNEMENT REQUIS » laisse croire à un prix en étoiles payable ;
   afficher « Club / À vie uniquement » sans montant ★ trompeur.
7. **P2** — Pièces : les pièces dorées ramassées en course créditent
   des **étoiles**, les « pièces » du HUD ne viennent que des
   missions/échanges. Confusion joueur probable (onboarding/boutique).

Corrigé par cet agent (devise) :
- **CORRIGÉ NON TESTÉ REDMI** : radio EN affichait `$2.49` dans le
  lecteur et `€2.49` dans la boutique pour la même station →
  `RadioCatalog.PriceLabel` en € partout + test `RadioTests` mis à
  jour. Traîneaux MetaHub : `$` → `€` (FR et EN), alignés sur
  `EconomyManager`. Preuve logique bloquée par le WIP concurrent
  (§1.4) : relancer `tools/logic-tests` à l'intégration.

### 3.3 Fiches stores / privacy / conformité
- **CORRIGÉ NON TESTÉ REDMI** : `STORE_LISTING_FR/EN.md` réalignées
  sur le catalogue réel (11 circuits, 7 héros, radio 11/5, mythiques
  et VIP = Club/À vie, Pass sans renouvellement et sans mythiques,
  prix en €, suppression du « tout se débloque en jouant » faux,
  hors-ligne qualifié, « Remove Ads » retiré avec justification,
  longueurs de titre/sous-titre/description courte vérifiées).
- **CORRIGÉ NON TESTÉ REDMI** : `PRIVACY_POLICY_FR_EN.md` et
  `IARC_DATA_SAFETY_FR_EN.md` : nom ELARUSH, état 5.0.0, **pseudo
  joueur local déclaré** (il était stocké sans être mentionné ;
  l'ancien texte disait même « aucun prénom »).
- **NON CORRIGÉ (dépend de Mustapha)** : placeholders privacy
  `[ÉDITEUR]`, `[E-MAIL SUPPORT]`, `[DATE D'EFFET]`, hébergement URL
  publique stable ; relecture avant publication.
- **NON CORRIGÉ** : `COHERENCE_NOTE.md`, `SCREENSHOTS_PLAN.md`,
  `PRODUCTION_CHECKLIST.md` décrivent encore l'ère Frost Run V3
  (9 circuits/5 héros, décision nom, annuel 24,99 $) : à mettre à
  jour ou marquer « historique » pour ne pas induire l'intégrateur
  en erreur. La checklist reste valable sur les bloqueurs comptes/
  keystore/test fermé 12 testeurs × 14 jours.
- **NON CORRIGÉ** : `docs/LICENSES.md` ne couvre ni le logo ELARUSH,
  ni Elaphe/Arsalan, ni Paris/New York, ni le SDK Google Mobile Ads.
  Provenance/licence à documenter avant commercialisation.
- **NON CORRIGÉ (décision)** : AdMob `TagForChildDirectedTreatment =
  False`, `TagForUnderAgeOfConsent = False`, classification G, UMP
  avant demande, options de confidentialité exposées : cohérent si le
  public cible déclaré n'est **pas** « enfants » ; si la fiche vise
  les familles/enfants, revoir tags, Data Safety et Families Policy
  avant soumission. Aucun réseau du jeu lui-même (pas d'URL, pas
  d'identifiant d'appareil, analytics locale opt-out) : bon.

### 3.4 Onboarding / rejouabilité
- Onboarding réel : 6 écrans skippables, récompense garantie
  250 ★ + 5 ◆ une seule fois (anti-double), tutoriel en course
  limité aux 3 premiers obstacles puis disparu. **NON CORRIGÉ
  (texte)** : docs/fiches parlaient d'« onboarding 90 s » alors que
  l'écran dit « 30 secondes » ; fiches corrigées (§3.3), commentaires
  code encore « 90 s ». La récompense ne compte pas dans
  `TotalStars` : elle ne saute pas la progression circuits (vérifié).
- Rejouabilité : calendrier 7 jours (reset si jour manqué), coffre
  quotidien, missions quotidiennes/hebdo/saison, événement
  hebdomadaire local déterministe, paliers de saison, records.
  **NON CORRIGÉ (choix)** : resets à minuit **UTC** (1 h/2 h du matin
  en France) ; aucun classement en ligne (à ne pas promettre) ;
  accessibilité limitée (volumes, vibration, langue FR/EN — parité
  des 391 clés vérifiée, aucun placeholder divergent ; pas de taille
  de texte ni mode daltonien).

### 3.5 Difficulté / collisions (code + tests)
- Difficulté : 7 paliers interpolés (0→10 000 m), intervalle entre
  rangées plancher 0,60 s, vitesse asymptotique plafonnée, validation
  des rangées à vitesse majorée ×1,25, chemin au sol toujours
  garanti par le planificateur. Sain sur le papier et en tests.
- Collisions : AABB logique balayée en Z chaque frame (anti-tunneling,
  trains compris), solides infranchissables, cassables, grâce,
  bouclier/hoverboard, règle Givre « une erreur puis capture ».
  Couvert par `CollisionTests` + `TrackPlannerTests`.
- **NON CORRIGÉ** : rien de tout cela n'est prouvé sur Redmi
  (ressenti, lisibilité à 90/120 Hz, chauffe, interruptions).
  Le test Mustapha reste le juge ; ne pas annoncer « 120 FPS » en
  fiche avant mesure sur son téléphone.

---

## 4. Bloqueurs avant soumission store (synthèse)

| # | Bloqueur | État |
|---|---|---|
| 1 | Billing réel absent, prix affichés en TEST | NON CORRIGÉ |
| 2 | Textes TEST/OWNER en build dev, preuve release propre absente | NON CORRIGÉ |
| 3 | Contradictions Pass/mythiques (badge, EN perks, DescEn) | NON CORRIGÉ |
| 4 | Signature debug, pas de keystore/Play App Signing | NON CORRIGÉ |
| 5 | Comptes Play/Apple, test fermé 12×14 j si compte personnel | NON CORRIGÉ |
| 6 | Privacy hébergée + placeholders remplis | NON CORRIGÉ |
| 7 | Captures stores ELARUSH refaites, sans TEST/OWNER | NON CORRIGÉ |
| 8 | Manifeste fusionné AAB vérifié (permissions, debuggable) | NON CORRIGÉ |
| 9 | Test Redmi 5.0.x par Mustapha (lancement, gameplay, perf) | NON CORRIGÉ |
| 10 | Fiches FR/EN alignées catalogue | CORRIGÉ NON TESTÉ REDMI |
| 11 | Devise € unique radio/traîneaux | CORRIGÉ NON TESTÉ REDMI |
| 12 | .gitignore données joueur locales | CORRIGÉ NON TESTÉ REDMI |

## 5. Fichiers touchés par cet agent

- `Assets/_Project/Scripts/Services/RadioCatalog.cs` (devise €)
- `Assets/_Project/Scripts/Meta/MetaHub.cs` (traîneaux $ → €)
- `tools/logic-tests/RadioTests.cs` (attente €)
- `.gitignore` (données joueur locales)
- `docs/store/STORE_LISTING_FR.md`, `docs/store/STORE_LISTING_EN.md`
- `docs/store/PRIVACY_POLICY_FR_EN.md`
- `docs/store/IARC_DATA_SAFETY_FR_EN.md`
- `docs/RAPPORT_AUDIT_5_0_1.md` (ce fichier)

Aucun build, aucun APK, aucun commit/push. À l'intégrateur :
relancer les tests logiques complets (bloqués pendant l'audit par un
WIP concurrent), produire les preuves release (manifeste, captures
sans TEST/OWNER), puis test Redmi de Mustapha avant tout « validé ».

---

## Intégration 5.0.1 (coordinateur, 15/12/2026 soir)

- Tests logiques complets relancés après fusion des 6 agents :
  **624 OK / 0 échec** (584 en 5.0.0 + 23 OWNER gate + droits
  anti-forge). Validation compilation C# (stubs) : **OK 0 erreur**
  après ajout des stubs InputField manquants.
- Contradictions Pass/mythiques restantes corrigées à l'intégration :
  `PassPerksEn` et `MetaConfig` DescEn Pass alignés FR (5 héros
  classiques, mythiques/VIP exclus, Club ou À vie).
- Version portée à **5.0.1 / versionCode 15**, target SDK **36**
  (config + packaging manuel build-tools 36 / android-36).
- Build Android : export Unity tenté en boucle ; licence éditeur
  rejetée par le client de licensing (exit 198, « No valid Unity
  Editor license found », échec réseau PACL) alors que le fichier
  d'entitlement local court jusqu'au 14/01/2027. Aucun APK 5.0.1
  tant que l'export n'a pas réussi : ne pas packager sur l'ancien
  export (leçon crash 4.1.1).
