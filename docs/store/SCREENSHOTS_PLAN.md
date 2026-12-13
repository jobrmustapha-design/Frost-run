# Plan captures stores — Frost Run V3 (cinématographiques, honnêtes)

Principe : niveau de présentation premium (composition, lumière,
typographie), mais **captures réelles du jeu** — Apple et Google
rejettent les visuels qui ne montrent pas le gameplay réel. Texte
d'accroche court intégré en haut de chaque capture (FR et EN,
deux jeux de captures), héros en gros plan « beaux visages » quand
c'est un écran de sélection, action lisible en miniature.

## Formats requis

| Store | Format | Notes |
|---|---|---|
| Google Play téléphone | 1080×1920 ou 1080×2400 (portrait, ratio 9:16 à 9:20), PNG/JPG ≤ 8 Mo, 2–8 captures | + icône 512×512, feature graphic 1024×500 |
| App Store iPhone 6,9"/6,7" | 1290×2796 ou 1320×2868 | Obligatoire ; les autres tailles en dérivent |
| App Store iPhone 6,5"/5,5" | 1242×2688 / 1242×2208 | Si l'app vise ces appareils |
| App Store iPad 13" | 2064×2752 | Uniquement si build iPad déclaré |

Source existante réutilisable : `docs/playtest/circuits/presentation/`
(9 captures sans HUD 1080×2400, caméra dynamique, héros 3/4),
`docs/playtest/showcase/` (portraits héros/émotions), sélection
circuits, écrans méta. À **re-capturer après gel visuel V3** sur build
release (pas de libellé TEST/OWNER visible, aucune capture d'un
écran qui n'existera pas dans la version publiée).

## Les 8 captures (ordre = argumentaire)

1. **Le Givre te poursuit** — course Royaume de glace, Givre visible
   juste derrière Niko, frôlement en cours. Accroche FR : « Le Givre
   est juste derrière toi » / EN : "The Frost is right behind you".
   C'est la capture signature : tension + identité en 1 image.
2. **9 circuits, 9 météos** — montage grille 3×3 des 9 circuits
   (captures présentation existantes) ou sélection circuits réelle.
   FR : « 9 circuits, 9 météos » / EN : "9 tracks, 9 weathers".
3. **5 héros, 5 pouvoirs** — sélection héros, visages en gros plan,
   pouvoir affiché. FR : « 5 héros, 5 vrais pouvoirs » /
   EN : "5 heroes, 5 real powers".
4. **Village de Noël** — course marché/chalets/sapin géant, neige
   occasionnelle. FR : « Noël… 12 mois par an » /
   EN : "Christmas, 12 months a year".
5. **Volcan / cendres** — contraste maximal avec la glace (preuve
   « pas qu'un jeu d'hiver »). FR : « Même la lave s'y met » /
   EN : "Even the lava joins in".
6. **Ville futuriste néons sous la pluie** — la plus « premium »
   visuellement. FR : « Pluie de néons, réflexes requis » /
   EN : "Neon rain. Reflexes required."
7. **Boucle quotidienne** — calendrier 7 jours / coffre / missions
   (écran réel). FR : « Un cadeau chaque jour » /
   EN : "A gift every day".
8. **Hoverboard + mini-avion** — deux captures réelles en action
   (planche avec traînée, vol avec pièces en hauteur), ou montage
   vertical des deux. FR : « Vole au-dessus du circuit » /
   EN : "Fly above the track".
9. **Radio** (optionnel, remplace une capture si besoin) — menu radio
   réel, pochettes et stations. FR : « Ta radio de course » /
   EN : "Your racing radio". Aucun prix/TEST visible sur la capture
   store finale : recapturer après décision monétisation.

## Règles de composition
- Accroche en haut, ≤ 6 mots, Baloo 2 (police du jeu), blanc/or sur
  bandeau bleu nuit `#0A204A` semi-transparent, lisible en miniature
  (test à 10 % de taille).
- Héros jamais coupé au visage ; action dans les 2/3 inférieurs ;
  aucun HUD illisible, aucun texte TEST/OWNER, aucun prix sur capture
  (les prix changent, les captures restent).
- Même cadrage/étalonnage pour les 8 ; palette bleu nuit/glacier/or
  de l'identité (`IDENTITY_FROST_RUN.md` §2).
- Feature graphic Play 1024×500 : logo + Niko + Givre en poursuite,
  sans texte autre que le logo.
- Vidéo promo (optionnelle, après captures) : 20–30 s de gameplay
  réel, hook poursuite dans les 2 premières secondes.
