# ELARUSH corrective DEV super-pouvoirs 5.0.3-test

Retour Redmi Mustapha : « les super power ne fonctionne pas », exigence
trottinette visible avec le héros + compte à rebours 15,14,13…0, tous
les super-pouvoirs, avion compris, aucun décoratif/invisible.
6 agents qualité max, périmètres disjoints, intégration séquentielle.
**PROD 5.0.1 intacte** (SHA-256 revérifié
`fc918b3e6435813b9d6e1e98889e74102251ba865e8af5759c2c319740f183c5`).

## Livrable DEV séparé

- `~/workspace/your_files/elarush-5.0.3-test-dev.apk` — 102 024 409
  octets, SHA-256
  `ebf1c7bbbe4c88c4bb07a1e51f5008ea422f991266a19aa86e19e87e9fbc5de8`
- Package `com.aimadepractical.perenoeldash.dev`, label ELARUSH TEST,
  5.0.3-test / versionCode 17, targetSdk 36, Release non-debug,
  `FROST_DEV` seul, côte à côte avec la PROD.
- Export Unity DEV frais, IL2CPP Release compilé depuis ce même export
  (18 min 55, aucun mélange, symboles hors APK), gate packaging
  conforme (`resources.arsc` STORED, icône non aplat), zipalign OK,
  apksigner v2+v3, badging conforme.

## Causes trouvées (prouvées dans le code)

1. **Véhicules enterrés sous la piste** : racines ride à baseY négatif
   (trottinette −0,30, skate −0,24, moto −0,42) alors que la géométrie
   part de y=0 → roues/deck sous le sol, héros « en course » au-dessus
   du vide. Pose unique pour tous les véhicules, pieds/mains ne
   touchaient rien, bob désynchronisé.
2. **Durées ≠ demande** : trottinette 8 s, hoverboard 10, mini-avion 8,
   jetpack 7… aucun countdown 15..0. Aucune exclusivité véhicule
   (visuels empilés), countdown véhicule perdu au HUD dès qu'un aimant
   était ramassé, jamais de « 0 » affiché, un seul pouvoir au HUD.
3. **Pickups trompeurs** : la factory ne connaissait que 9 types sur
   18 ; les 9 V4 retombaient sur une pièce étoile.
4. **Avion mortel à l'atterrissage** : décollage/descente traversaient
   les hauteurs d'obstacles sans protection ; vol coupé net par un
   timer plus court ; glissade véhicule bloquée contre le catalogue ;
   turbo protégé 1,0 s sur 1,6 s ; invincibilité sans grâce de sortie.

## Corrections

- **7 véhicules à 15 s de base** (trottinette, hoverboard, skate,
  moto, véhicule volant, mini-avion, jetpack), améliorations boutique
  +15 %/niveau inchangées (affichage honnête > 15 si amélioré).
- **HUD** : une ligne par pouvoir actif simultanément, icône + nom +
  jauge + secondes en gros, rouge ≤ 3 s, « 0s » maintenu 0,65 s à
  l'expiration, véhicules d'abord (avion toujours visible), aucun
  chevauchement (pile décalée, bannières repoussées dessous).
- **Visuels attachés** : offset compensant baseY (roues au sol),
  patins/poignées/repose-pieds/selle aux points de contact, pose
  dédiée par véhicule (trottinette mains au guidon, moto assise,
  mini-avion debout sur repose-pieds bras en ailes, drone assis,
  jetpack contre le dos bretelles visibles), hanches suivant le bob
  réel du véhicule.
- **Logique** : un seul véhicule à la fois (expiration propre de
  l'ancien), priorité véhicule au HUD, fins propres à 0 (grâces
  d'atterrissage/sortie), timers NaN sûrs, effet ré-appliqué si joueur
  absent à l'activation, état HUD exposé proprement.
- **Gameplay** : vol jamais fatal ni erreur (éjection latérale),
  timer joueur source de vérité, glissade libre en véhicule au sol,
  turbo protégé toute sa durée, grâce invincibilité 0,8 s, traînées
  pour tous les pouvoirs de vitesse.
- **Pickups** : les 18 types construits à la source avec leur vrai
  modèle, repli étoile réservé à l'inconnu.
- Exceptions par nature : résurrection = charge stockée, cadeau
  mystère et grappin Kai = instantanés, pas de countdown possible.
- Directeur QA `SuperPowerCaptureDirector` (`-superpower-capture`,
  fermé en PRODUCTION) pour captures reproductibles.

## Tests et captures

- Suite logique complète : **711 OK / 0 échec** (667 + 44
  super-pouvoirs : 7 véhicules 15 s/countdown 15, effet branché
  partout, countdown 15..0 monotone, NaN, refresh).
- Compilation Unity Linux + export DEV : 0 erreur CS.
- Captures après inspectées pleine taille 720×1280
  (`docs/playtest/superpouvoirs-dev/after-720x1280/`) :
  trottinette 15s / 8s / 1s rouge / expiré, hoverboard 15s,
  **mini-avion 15s héros sur l'avion ailes visibles, 8s en vol**,
  proche 0 et expiré. Console rouge = artefact audio du harness
  Linux, pastille TEST ACHATS = DEV voulu, invincibilité 90s =
  protection QA de capture.
- Avant : pas de capture « avant » du même directeur (il n'existait
  pas dans le binaire précédent) ; le défaut avant est prouvé par le
  code (durées 8/10/8 s, véhicules sous la piste, HUD mono-pouvoir).

## Limites honnêtes

- Lancement Android non prouvable ici (pas d'émulateur arm64) :
  validation = test Redmi de Mustapha, côte à côte ELARUSH TEST.
- Captures Linux ≠ Redmi ; hoverboard proche 0/expiré non capturés
  (timeout rendu logiciel), trottinette et avion complets.
- Boutique : durées non affichées sur les cartes véhicules (le HUD
  affiche le réel) ; doublon aimant/bouclier/bottes/x2 Bonus +
  Véhicules, cohérent mais redondant. Non traités, hors correction.
- Rien n'est VALIDÉ avant le test Redmi.
