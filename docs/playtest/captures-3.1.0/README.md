# Captures FROST RUN 3.1.0 (player Linux, rendu logiciel Xvfb)

Mêmes scènes que `docs/captures-redmi-3.0.0/` (avant, Redmi de Mustapha),
reproduites en 3.1 par `QaCaptureDirector` (`-qa-capture`), profil
déterministe (Zia débloquée, Kai/Amira/Santa verrouillés, 1 250 ★, 40 ◆,
Royaume de glace, pastille OWNER masquée).

## Formats testés (directive multi-tailles Mustapha, 14/12/2026)

16 scènes × 5 formats, inspectées pleine taille par l'agent 6
(accueil, sélection héros, circuits, boutique, missions, game over,
HUD course) :

| Format | Ratio | Résultat inspection |
|---|---|---|
| 1080×2400 | 20:9 | OK — marges tête/pieds Santa vérifiées |
| 720×1600 | 20:9 | OK — missions/game over sans chevauchement |
| 1080×1920 | 16:9 | OK après correctifs ci-dessous |
| 720×1280 | 16:9 | OK après correctifs ci-dessous |
| 540×960 | 16:9 (petit écran) | OK après correctifs ci-dessous |

Défauts trouvés par le test multi-tailles et corrigés puis recapturés
(`-qa-only 06-missions,04-game-over`) :

- Missions 16:9 : le bouton « Pub gratuite du jour » chevauchait la barre
  de navigation basse → liste compactée (cartes 150→138, pas 160→146),
  bouton entièrement au-dessus de la nav aux 5 formats.
- Game over 16:9 : bouton pub écrasé (hauteur responsive 76, libellé
  coupé) → hauteur 100 à tous les formats, pile Continuer/pub/Rejouer
  rééquilibrée, libellé lisible aux 5 formats.

16 scènes par format : 01-quotidien, 02-accueil-zia, 03-selection-amira,
04-game-over (collision réelle, cause affichée « qa-capture » = artefact QA),
05-selection-kai, 06-missions, 07-boutique-tenues, 08-circuits (héros masqué
derrière la grille), 09-accueil-niko, 10-selection-santa (marges tête/pieds
vérifiées pleine taille), 11-boutique-heros,
12-boutique-club (libellés « ACTIVER (TEST) » corrigés puis recapturés),
13-proposition-commerciale, 14-course-niko, 15-course-desert-jour,
16-course-ile-jour (désert et île diurnes).

Aucun texte déformé ni superposition bloquante après correctifs ; réserves
honnêtes dans `docs/RAPPORT_3_1.md` (barbe Santa sombre sous l'éclairage
glace, bande de ciel rosée en haut de l'accueil 1920, Givre très présent
au premier plan en début de course, enseigne 3D parfois derrière le HUD).
