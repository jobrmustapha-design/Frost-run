# Plan captures stores — ELARUSH: Endless Runner (5.0.1)

Mis à jour le 15 décembre 2026 (agent store/licences).
Principe : **captures réelles du jeu** en build production — Apple et
Google rejettent les visuels qui ne montrent pas le gameplay réel.
Texte d'accroche court en haut de chaque capture (FR et EN, deux jeux),
action lisible en miniature.

> 🚫 **NE PAS UPLOADER l'existant** : `docs/store/assets/icon-512.png`,
> `icon-1024.png`, `feature-graphic-1024x500.png` et
> `screenshots-fr/` datent du 13/12, ère FROST RUN (9 circuits,
> 5 héros, logo FROST RUN). Les captures QA
> `docs/playtest/captures-5.0.0/720x1280/` portent le filigrane
> « Development Build » : preuves QA, pas des visuels store.
> Détail : `AUDIT_STORE_LICENCES_5_0_1.md`.

## Formats requis

| Store | Format | Notes |
|---|---|---|
| Google Play téléphone | 1080×1920 (9:16 ; côtés 320–3840, ratio ≤ 2:1), JPEG/PNG 24 bits sans alpha, ≤ 8 Mo, 2–8 captures | + icône 512×512 PNG 32 bits sRGB ≤ 1 024 Ko (carré plein, coins non arrondis), feature graphic 1024×500 JPEG/PNG sans alpha |
| App Store iPhone 6,9"/6,7" | 1290×2796 ou 1320×2868 | Obligatoire ; les autres tailles en dérivent |
| App Store iPad 13" | 2064×2752 | Uniquement si build iPad déclaré |

Source icône ELARUSH : `docs/identity/elarush_icon_512.png` /
`Assets/_Project/Art/Identity/icon_512.png` (duo validé, fond blanc
premium) — exporter une version **carrée full-bleed** pour Play
(l'actuelle a les coins arrondis cuits dans le fichier).
Feature graphic ELARUSH 1024×500 : **à créer** (logo duo + poursuite
Givre ou Paris, sujet centré, texte = logo seulement ; pas de Tour
Eiffel illuminée en avant tant que le point droits n'est pas tranché,
voir `../LICENSES.md`).

## Les 8 captures (ordre = argumentaire, FR + EN)

1. **Le Givre te poursuit** — course Royaume de glace, Givre visible
   juste derrière le héros. FR : « Le Givre est juste derrière toi »
   / EN : "The Frost is right behind you".
2. **Paris VIP** — avenue haussmannienne crépuscule, héros Elaphe.
   FR : « Paris au crépuscule » / EN : "Paris at dusk".
   (Pas de gros plan Tour Eiffel illuminée avant décision droits.)
3. **New York VIP** — avenue, taxis jaunes, héros Arsalan.
   FR : « New York en pleine course » / EN : "Racing through New York".
4. **11 circuits, 11 météos** — sélection circuits réelle ou grille.
   FR : « 11 circuits, 11 météos » / EN : "11 tracks, 11 weathers".
5. **7 héros, de vrais pouvoirs** — sélection héros, Elaphe/Arsalan
   MYTHIQUES visibles. FR : « 7 héros, de vrais pouvoirs » /
   EN : "7 heroes, real powers".
6. **Village de Noël** — marché/chalets/sapin géant.
   FR : « Noël… 12 mois par an » / EN : "Christmas, 12 months a year".
7. **Hoverboard + mini-avion** — action réelle (planche, vol).
   FR : « Vole au-dessus du circuit » / EN : "Fly above the track".
8. **Radio ELARUSH** — lecteur réel, 11 stations.
   FR : « Ta radio de course » / EN : "Your racing radio".

## Règles de composition
- Capturer **après gel visuel, sur build production release** :
  aucun libellé TEST/OWNER, aucun filigrane Development Build,
  aucun prix sur les captures (les prix changent, les captures restent).
- Accroche en haut, ≤ 6 mots, police du jeu, lisible en miniature
  (test à 10 % de taille), sans couvrir le HUD comme l'ancien jeu
  de captures FROST RUN.
- Héros jamais coupé au visage ; action dans les 2/3 inférieurs ;
  même cadrage/étalonnage pour les 8, en FR **et** en EN.
- Déclarer dans Play Console tout asset store généré/édité par IA
  (icône, feature graphic dérivé du logo) ; les captures de gameplay
  réel ne sont pas des assets IA.
- Vidéo promo (optionnelle, après captures) : 20–30 s de gameplay
  réel, hook poursuite dans les 2 premières secondes.
