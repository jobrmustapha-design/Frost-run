# ELARUSH 5.0.1 — Protocole de test Redmi (Agent 6 QA)

> **Intégration finale 5.0.1 (15/12 soir)** : licence Unity réactivée,
> APK/AAB 5.0.1 vc15 rebuildés depuis l'arbre intégré (voir
> `RAPPORT_BUILD_5_0_1.md` mis à jour, hash final). Les mentions
> ci-dessous « aucun APK livré / licence bloquée » datent d'avant ce
> rebuild et sont périmées ; le protocole lui-même reste la référence.

> But : prouver sur le **Redmi Note 12 Pro 5G de Mustapha** ce qu'aucun
> test logique ne prouve — installation propre, démarrage réel, menus,
> sauvegardes, achats simulés, Paris/New York, stabilité/chauffe/FPS
> mesurés, sécurité OWNER/Premium/TEST.
> **Rien n'est VALIDÉ avant ce test rempli.** Durée totale ≈ 45–60 min,
> dont **15 min de stabilité continue** (§8). Faisable en 2 sessions :
> A = §1–§7, B = §8–§10.
>
> État au 15/12/2026 soir : 5.0.1 / versionCode 15 / targetSdk 36,
> 624 tests logiques OK, **mais aucun APK 5.0.1 livré** (export Unity
> bloqué par la licence éditeur, exit 198 — voir
> `docs/RAPPORT_AUDIT_5_0_1.md`, intégration). Ce protocole démarre
> donc par une porte de livraison (§0) : **ne pas tester un APK
> 5.0.0 en le rebaptisant 5.0.1.**

## 0. Porte de livraison (avant tout test)

L'APK testé doit arriver avec ces informations écrites par celui qui
le livre. Si une case manque → **STOP, pas de test**.

| Champ | Valeur attendue | Reçu |
|---|---|---|
| Fichier APK (nom exact) | `elarush-5.0.1…apk` | ☐ |
| SHA-256 du fichier | fourni + vérifiable | ☐ |
| Version / versionCode | 5.0.1 / 15 | ☐ |
| Type de build | **DEV/STAGING** (OWNER+TEST visibles, §9A) **ou PRODUCTION** (OWNER/TEST fermés, §9B) — un seul, annoncé | ☐ |
| Gate anti-crash 4.1.1 | libil2cpp + metadata du même export, icône foreground non aplat (gate packaging verte) | ☐ |
| Signature | même signature que la 5.0.0 si mise à jour, sinon install propre (§1) | ☐ |

⚠️ Ne jamais packager/tester sur l'ancien export 5.0.0 : c'est la
cause prouvée du crash 4.1.1 (lib d'un build + données d'un autre).

### Environnement de mesure (honnête)

- **Ici (VM Muse) : aucun ADB, aucun émulateur, aucun SDK Android**
  (vérifié le 15/12 : `adb`/`emulator` introuvables, pas de
  `~/Android/Sdk`, `ANDROID_HOME` vide). Le cold start Android et les
  FPS Redmi ne sont donc **pas prouvables ici** : ce protocole sur le
  téléphone est la seule mesure qui compte.
- Annexe ADB (§11) = optionnel, uniquement si un PC avec ADB est
  branché au Redmi. Sans ADB, les mesures §8 (compteur FPS du jeu +
  relevés manuels) suffisent pour le verdict.

## 1. Préparation + installation propre (≈ 5 min)

⚠️ **La désinstallation efface la progression locale** (étoiles,
héros, PIN OWNER). C'est voulu pour ce test (install propre), mais
note d'abord l'ancien état si tu veux le garder en mémoire.

- [ ] Téléphone chargé ≥ 60 %, **non branché** pendant §8 (la charge
      fausse chauffe et batterie). Luminosité fixe ~70 %, mode
      économie d'énergie **OFF**, taux de rafraîchissement écran noté
      dans la grille (60/90/120 Hz selon réglage).
- [ ] Fermer les autres applis lourdes. Noter batterie % de départ.
- [ ] Désinstaller l'ancienne ELARUSH (Paramètres → Applis → ELARUSH
      → Désinstaller). Vérifier que l'icône a disparu.
- [ ] Installer l'APK 5.0.1 (§0). Autoriser l'installation depuis la
      source si Android le demande. **Aucune permission sensible**
      (contacts, micro, localisation, fichiers) ne doit être demandée
      à l'installation ou au 1er lancement — si oui : capture + P0.
- [ ] Icône sur l'écran d'accueil : logo ELARUSH **visible, pas
      blanche/vide** (régression 4.1.1), nom correct.
- [ ] Paramètres → Applis → ELARUSH : noter **version 5.0.1**,
      taille de l'appli, permissions listées (attendu : réseau/AdMob
      seulement). Capture de cet écran.

## 2. Démarrage (≈ 5 min)

Chronomètre du téléphone, 3 lancements :

| Lancement | Temps icône → menu jouable | Écran noir / gel ? | Résultat |
|---|---|---|---|
| 1er (à froid, install fraîche) | ___ s | | ☐ OK ☐ KO |
| 2e (après fermeture complète) | ___ s | | ☐ OK ☐ KO |
| 3e (après redémarrage du téléphone, si fait) | ___ s | | ☐ OK ☐ KO ☐ non fait |

- [ ] Aucun crash, aucun retour à l'écran d'accueil, aucun écran
      blanc/noir > 3 s.
- [ ] Onboarding 1er lancement : écrans skippables, texte lisible,
      **récompense 250 ★ + 5 ◆ une seule fois** (noter les soldes
      avant/après : ___ ★ / ___ ◆).
- [ ] Pseudo demandé/stocké localement, aucun compte obligatoire,
      aucune demande d'e-mail/mot de passe.
- [ ] Filigrane « Development Build » : présent seulement si build
      DEV annoncé (§0) ; **absent obligatoire en PRODUCTION**.

## 3. Tour des menus (≈ 10 min)

Pour chaque écran : ouvrir, faire défiler jusqu'en bas, revenir.
Critère partout : **aucun texte tronqué, déformé, coupé au bord ou
superposé**, boutons tactiles du premier coup, retour Android
cohérent (ne quitte pas le jeu depuis un sous-menu sans le vouloir).

- [ ] Accueil (soldes ★/◆/cadeaux lisibles, bouton JOUER, nav basse
      complète — « Réglages » non tronqué, pastille OWNER non coupée
      si DEV).
- [ ] Sélection héros : les **7 héros entièrement visibles**
      (Niko, Santa, Zia, Kai, Amira + Elaphe/Arsalan mythiques
      verrouillés « Club / À vie », pas de prix ★ trompeur).
- [ ] Circuits : **11 circuits**, verrous et conditions lisibles,
      Paris + New York marqués VIP.
- [ ] Boutique : onglets Club / héros / tenues / véhicules / radio /
      bonus ; prix en **€ partout** (radio et traîneaux compris,
      aucun `$`) ; aucun texte coupé sur les cartes.
- [ ] Missions, Profil, Mon abonnement, Réglages (volumes, vibration,
      langue FR/EN, FPS), lecteur radio (11 stations, 5 gratuites).
- [ ] Bascule langue FR → EN → FR : aucun texte resté dans l'autre
      langue, aucun placeholder (`{0}`, clé brute).
- [ ] Rotation du téléphone : portrait verrouillé, pas de déformation.
- [ ] Capture de chaque écran en défaut + 1 capture accueil propre.

## 4. Gameplay de base (≈ 10 min, avant la stabilité §8)

Course 1 — circuit de départ, héros de base :

- [ ] Tutoriel limité aux **3 premiers obstacles** puis disparu
      définitivement (badges lisibles, pas de texte qui glisse partout).
- [ ] Gestes : gauche/droite/saut/glisse réactifs, aucun geste perdu
      ou inversé ; HUD lisible en course (score, distance, soldes,
      pause), rien de superposé.
- [ ] Collisions réelles : obstacle bas = saut, haut = glisse,
      train/véhicule = infranchissable de face ; pas de traversée
      d'obstacle solide, pas de mort invisible.
- [ ] Givre : **1re erreur = il apparaît derrière, 2e = capture**
      (game over). Aucune voix de félicitation (effets/musique only).
- [ ] Ramassage étoiles/cadeaux/power-ups : compteur qui monte,
      effet visible et durée affichée sans chevauchement.
- [ ] Pause en course → reprise sans saut de position ; pause →
      quitter → retour menu propre.
- [ ] Game over : score/distance/records cohérents, offre de
      continuation affichée avec prix (25 ★ puis croissant) et
      **confirmation avant débit**, refus = aucun débit.
- [ ] Interruptions : verrouiller l'écran 10 s en course → déverrouiller
      (pause ou reprise propre, pas de mort injuste) ; appel/notification
      entrante si possible ; mode avion 1 min en menu puis retour réseau.

## 5. Sauvegardes (≈ 5 min)

Noter les soldes/records exacts avant chaque étape.

| Étape | ★ | ◆ | Record | Héros/circuit sélectionné | Conservé ? |
|---|---|---|---|---|---|
| Après course 1 | | | | | — |
| Fermer complètement (swipe applis récentes) → relancer | | | | | ☐ |
| Redémarrer le téléphone → relancer | | | | | ☐ ☐ non fait |
| Mode avion → course → relancer | | | | | ☐ |

- [ ] Récompense onboarding **non re-créditée** au 2e lancement.
- [ ] Coffre/calendrier quotidien : réclamation unique, pas de
      double crédit en rouvrant l'écran vite / en relançant l'appli.
- [ ] Aucun solde négatif, aucun retour à zéro, aucun héros/circuit
      débloqué qui se reverrouille tout seul.

## 6. Achats simulés + économie (≈ 10 min) — build DEV

⚠️ **Aucun paiement réel n'existe** (pas de billing branché). En DEV,
chaque achat doit afficher clairement **TEST / aucun paiement réel**
avant confirmation. **Si un écran de paiement Google Play réel
apparaît : STOP, capture, P0, ne pas confirmer.**

- [ ] Club 3,49 €/mois (essai 7 jours TEST) : confirmation → droits
      actifs (Elaphe/Arsalan + Paris/New York débloqués, §7),
      badge/état « Mon abonnement » cohérent, date de fin affichée.
- [ ] Annuler un achat à l'écran de confirmation = **aucun débit,
      aucun droit**.
- [ ] Season Pass 5,99 €/30 j : la carte **ne promet pas**
      Elaphe/Arsalan (ni badge « inclus », ni texte EN) ; après achat
      TEST du Pass seul (si testable sans Club), mythiques/VIP
      restent verrouillés. ← régression P0 de l'audit 5.0.0.
- [ ] Lifetime 19,99 € : droits permanents affichés, pas de
      renouvellement annoncé.
- [ ] Achat héros classique avec solde insuffisant : refus propre +
      proposition d'offre, **aucun débit partiel** ; avec solde
      suffisant (après gains/OWNER TEST) : débit exact une seule fois,
      héros sélectionnable, conservé après relance (§5).
- [ ] Radio payante, tenue, véhicule : prix € identique boutique et
      lecteur/écran d'achat, confirmation avant débit.
- [ ] Pub récompensée volontaire (+25 ★) : seulement si tu la lances,
      récompense créditée **une fois**, plafond journalier respecté,
      aucune pub forcée en course/menu. (Ne pas cliquer les pubs.)
- [ ] Restauration/expiration simulées (si accessibles via OWNER) :
      expiration Club = mythiques/VIP reverrouillés proprement,
      progression et achats en monnaie de jeu **conservés**.

## 7. Paris / New York + mythiques (≈ 10 min)

Sans Premium (avant §6 ou après expiration) :

- [ ] Paris et New York **verrouillés**, Elaphe/Arsalan
      **verrouillés**, message clair « Club / À vie » (le Pass ne
      suffit pas), aucun accès en tapant vite/contournant.

Avec Club ou Lifetime TEST actif :

- [ ] **Elaphe sur Paris** : course complète ≥ 2 min. Décor lisible
      (façades, lampes, arbres), héros entièrement visible, visage/
      dos propres, aucun élément plat/transparent cassé, obstacles
      et trains cohérents avec le décor, zones boost fonctionnelles.
- [ ] **Arsalan sur New York** : course complète ≥ 2 min, mêmes
      critères (taxis/feux/bâtiments éclairés lisibles, pas de
      brouillard qui masque les obstacles trop tard).
- [ ] Changer de héros/circuit et relancer : pas de mélange de
      décors, pas de crash au chargement, temps de chargement noté
      (Paris ___ s / New York ___ s).
- [ ] Vidéo d'écran 30–60 s d'une course Paris (preuve visuelle) +
      2 captures (Paris, New York) en pleine course.

## 8. Stabilité / chauffe / FPS — 15 min continues (le cœur)

Conditions : téléphone **non branché**, luminosité fixe, économie
d'énergie OFF, coque retirée si possible. Réglages du jeu :
**FPS ON**. Deux phases dans la même session de 15 min :

- **Phase A (0–10 min)** : mode FPS **Auto**, enchaîner les courses
  (dont Paris ou New York), menus entre les courses, ne pas laisser
  le jeu en pause > 30 s.
- **Phase B (10–15 min)** : mode FPS **120** (si proposé), course
  Paris/New York en continu.

Relevés **toutes les 2 min** (compteur FPS du jeu, lu en course —
pas dans les menus) :

| Minute | Circuit | FPS lu (min–max sur ~10 s) | Palier qualité affiché | Batterie % | Chauffe 0–3* | Saccades / gels |
|---|---|---|---|---|---|---|
| 0 | | | | | | |
| 2 | | | | | | |
| 4 | | | | | | |
| 6 | | | | | | |
| 8 | | | | | | |
| 10 (bascule 120) | | | | | | |
| 12 | | | | | | |
| 14 | | | | | | |
| 15 (fin) | | | | | | |

\* Chauffe ressentie au dos : 0 = froid, 1 = tiède, 2 = chaud mais
tenable, 3 = très chaud / inconfortable / alerte système.
Noter aussi la température batterie si Paramètres → Batterie
l'affiche (sinon laisser vide, ne pas inventer).

Critères de verdict (à remplir, pas à promettre avant) :

- [ ] **Zéro crash / zéro gel > 2 s / zéro retour accueil** sur 15 min.
- [ ] FPS Phase A : médiane des relevés ≈ ___ , minimum lu ___ ;
      Phase B (120) : médiane ≈ ___ , minimum lu ___.
      (Le compteur du jeu est la mesure ; sans ADB on ne revendique
      ni p95 ni « 120 FPS constants ».)
- [ ] Baisse de FPS entre minute 2 et minute 14 : ___ % (throttling
      thermique si chute nette + chauffe 2–3).
- [ ] Batterie : ___ % → ___ % en 15 min (___ %/15 min).
- [ ] Qualité adaptative : palier descendu tout seul ? ☐ non ☐ oui
      (lequel, à quelle minute) ; dégradation visible ? décrire.
- [ ] Audio stable (pas de craquements/coupures), vibrations OK.
- [ ] Après 15 min : retour menu, relance d'une course, sauvegarde
      toujours cohérente (§5), taille appli/données notée.

## 9. Sécurité OWNER / Premium / TEST

### 9A. Build DEV/STAGING (celui du test Mustapha)

- [ ] Pastille OWNER visible (non coupée), **appui long 1,2 s** →
      création PIN 4–12 chiffres (saisie double, aucun PIN par
      défaut). **Ne jamais écrire le PIN dans le rapport.**
- [ ] Fermer le dashboard → rouvrir : PIN redemandé. 2 codes faux →
      refus ; (optionnel, en fin de test seulement) 5 codes faux →
      verrouillage 60 s, puis bon code accepté.
- [ ] MODE TEST OWNER ON : badge rouge « MODE TEST » visible en jeu,
      tout débloqué ; OFF : déblocages TEST retirés, **acquis du
      joueur intacts** (soldes/héros achetés en monnaie de jeu).
- [ ] Grants étoiles/cadeaux depuis le dashboard : crédités une fois,
      journal d'audit horodaté présent.
- [ ] Tous les écrans d'achat portent **TEST / aucun paiement réel**.

### 9B. Build PRODUCTION (release store — test séparé, obligatoire avant soumission)

- [ ] **Aucune pastille OWNER**, appui long bas-gauche sans effet,
      aucun dashboard accessible.
- [ ] **Aucun texte TEST**, aucun badge MODE TEST, aucun filigrane
      Development Build, sur aucun écran (tour §3 refait en entier).
- [ ] Aucun achat ne donne de droits gratuitement : soit billing
      réel (compte testeur Play), soit boutons d'achat absents/
      désactivés proprement. **Un prix affiché sans moyen de payer
      réel = P0 store.**
- [ ] Un état TEST créé en DEV ne survit pas : installer la
      PRODUCTION par-dessus un DEV avec Club TEST actif → droits
      TEST révoqués, mythiques/VIP reverrouillés, progression gardée.
      (Couvert en tests logiques HMAC ; à prouver une fois sur Redmi.)

### Hors périmètre Redmi (ne pas demander à Mustapha)

Forge de sauvegarde JSON, copie inter-appareils, recul d'horloge,
HMAC/PBKDF2 : couverts par les 624 tests logiques
(`docs/PREMIUM_INTEGRITY_BILLING.md`), **pas testables proprement à
la main sur le téléphone**. Limite franche : protection locale
renforcée, pas une protection de droits payants (root/binaire
patché) — la vraie protection = vérification serveur, non branchée.

## 10. Grille de résultats à remplir (copier-coller pour le retour)

```text
ELARUSH 5.0.1 — TEST REDMI — date/heure :
APK : nom=            SHA-256=            build= DEV / PRODUCTION
Téléphone : Redmi Note 12 Pro 5G, Android=    écran Hz réglé=
Batterie départ=  %   luminosité=   économie énergie= OFF

§1 Install propre : OK/KO — icône=   version affichée=   permissions=
§2 Démarrage : froid=  s, 2e=  s, onboarding 250★+5◆ une fois= oui/non
§3 Menus : OK/KO — défauts (écran + description) :
§4 Gameplay : OK/KO — tutoriel 3 obstacles=  Givre 1/2 erreurs=
   collisions/train=  pause/reprise=  interruptions=
§5 Sauvegardes : relance=  redémarrage tél=  avion=  double crédit= non/oui
§6 Achats TEST : Club=  Pass sans mythiques=  Lifetime=  annulation=
   solde insuffisant=  radio €=  pub +25★ une fois=  paiement réel vu= NON/oui
§7 Paris (Elaphe) : verrou sans Premium=  course 2 min=  chargement=  s
   New York (Arsalan) : verrou=  course 2 min=  chargement=  s
§8 Stabilité 15 min : crashs=  gels=  FPS Auto médiane/min=  /
   FPS 120 médiane/min=  /   chute min2→min14=  %
   batterie 15 min :  % →  %   chauffe max (0-3)=   palier qualité=
§9 Sécurité : DEV PIN/verrouillage/MODE TEST on-off=
   ou PRODUCTION sans OWNER/TEST=  droits TEST révoqués=
Défauts P0 (bloquant) :
Défauts P1 (gênant) :
Défauts P2 (cosmétique) :
Captures/vidéo jointes :
Verdict Mustapha : VALIDÉ / VALIDÉ AVEC RÉSERVES / NON VALIDÉ
```

### Règles de verdict

- **NON VALIDÉ** si un seul P0 : crash au lancement ou en course,
  icône blanche, perte/double crédit de sauvegarde, paiement réel
  proposé, Pass qui donne les mythiques, OWNER/TEST visible en
  PRODUCTION, gel répété, chauffe 3 avec chute FPS massive.
- **VALIDÉ AVEC RÉSERVES** : aucun P0, P1 listés et acceptés
  explicitement par Mustapha.
- **VALIDÉ** : grille complète, §8 tenu 15 min, preuves jointes.
  Un test partiel = « non validé », jamais « presque validé ».

## 11. Annexe ADB (optionnel — aucun ADB sur la VM Muse)

Uniquement depuis un PC équipé, téléphone en débogage USB. Remplacer
`<package>` par l'identifiant réel de l'appli (à fournir avec l'APK,
ne pas deviner) :

```bash
adb devices
adb shell dumpsys package <package> | grep -E "versionName|versionCode"
adb shell dumpsys gfxinfo <package> framestats   # frames réelles course
adb shell dumpsys battery                        # niveau + température
adb logcat -d | grep -iE "elarush|unity|FATAL"   # après un crash
```

Ces relevés complètent §8 (frametimes, température batterie) mais ne
remplacent ni le ressenti chauffe ni le verdict de Mustapha.
