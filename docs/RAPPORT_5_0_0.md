# ELARUSH 5.0.0 — Rapport (brouillon à fusionner)

## Agent 6/6 — HUD/UI premium (`UiFactory.cs` uniquement)

Périmètre respecté : seul `Assets/_Project/Scripts/UI/UiFactory.cs` modifié
(+ ce brouillon). Aucune signature existante changée, aucun build lancé.
Références visuelles : `docs/playtest/captures-4.1.0/720x1280/gameplay-paris.png`
et `accueil.png`.

### Constats sur captures

- **Gameplay Paris chargé** : pastilles cadeaux/étoiles/pièces grisâtres et
  délavées sur ciel clair ; bandeau pouvoir « Invincibilité » translucide
  (le décor transparaît) ; badge tutoriel blanc « ↓ GLISSE ! » sans bordure
  sur chaussée claire ; bandeau danger rouge peu contrasté ; jauges fines
  délavées à faible remplissage.
- **Accueil chargé** : mêmes pastilles grises en haut, étincelles pastel
  grosses façon confettis, halos qui délavaient le décor, boutons dont la
  couleur était salie par leur propre ombre.

Cause racine trouvée dans la fabrique : plusieurs « liserés » étaient en
réalité des panneaux **plein cadre** posés en enfant (blanc 10 % sur les
pastilles, cyan 45 % sur le champ pseudo, noir 35 % sur les boutons).
En uGUI, un enfant se dessine par-dessus le fond du parent : ces voiles
délavaient/salissaient toute la surface au lieu de border l'élément.

### Changements (automatiques pour tout l'existant, sans toucher UIManager)

1. **Matériau verre commun** (helpers privés) : ombre douce double couche
   en bandes sous l'élément (jamais sur les côtés, ne mord pas le voisin),
   reflet en **dégradé** (plus d'arête horizontale de bande plate),
   assise sombre en dégradé en bas, fine arête de lumière en haut,
   reflets rentrés selon le rayon pour ne pas dépasser les coins arrondis.
2. **Pastilles de solde** (pièces/cadeaux/étoiles) : vrai liseré cyan,
   fond bleu nuit profond quasi opaque (0,93), reflet dégradé ; taille du
   chiffre et de l'icône proportionnelle à la hauteur (pastilles compactes
   des écrans courts : plus de débordement vertical).
3. **Boutons** : ombre qui ne salit plus la couleur, gloss dégradé,
   marges de libellé proportionnelles (petits boutons : plus de largeur
   utile ; grands : jamais collé aux coins), contour/ombre de texte selon
   luminance (clair = contour nuit, sombre = liseré clair gravé, fini le
   noir qui salissait JOUER doré), navigation clavier/manette désactivée,
   état sélectionné neutre. Boutons ronds : même traitement + glyphe
   auto-fit borné au disque + liseré renforcé (pause HUD sur façades).
4. **Badges** (tutoriel/combo/prêt) : bordure assombrie de leur couleur
   (le badge blanc se détache de la chaussée), reflet, marges
   proportionnelles, contraste de libellé. Badge VIP : reflet + arête.
5. **Panneau verre gelé** (bandeau pouvoir, résumé missions, infos héros) :
   fond 0,94 quasi opaque, ombre, reflet dégradé, assise sombre, rayon
   borné à la taille réelle.
6. **Jauges** : piste nuit profonde bordée clair, lisible même à 10 % ;
   reflet en surcouche fixe (un enfant du remplissage animé se retournait
   en bande parasite près de 0 %). Interrupteur/curseur/champ pseudo au
   même niveau (placeholder éclairci, caret/selection cyan).
7. **Sprites générés** : coins arrondis générés en 2x + alpha smoothstep
   (ppu doublé : rayon affiché inchangé), cercles/anneaux adoucis.
8. **Auto-fit texte** : la police fait partie de la clé de cache
   (`ApplyButtonFont`/`ApplyDisplay` après `FitText` déclenchent enfin un
   refit), balises rich-text exclues de la mesure. `AddShadow`/`AddOutline`
   dédupliqués (plus de double ombre baveuse si l'appelant redemande).
9. **Ambiance accueil allégée** : étincelles plus petites/discrètes,
   flocons plus fins, halos du fond cinématographique réduits d'environ
   un tiers. Correction au passage : `Sparkles(count)`/`Snowfall(n)`
   réglaient le compteur **après** `OnEnable` — toujours 26/42 quels que
   soient les appels ; réglé avant activation, distribution selon la
   taille réelle du conteneur.

### API ajoutée (sûre, à brancher côté UIManager)

- `UiFactory.GlassPanel(parent, name, anchorX, anchorY, posX, posY, width, height, accent, radius = 40, fillAlpha = 0.93f)`
  → carte verre complète (remplace Panel + OutlinePanel empilés à la main).
- `UiFactory.HudBanner(parent, name, text, rightText, background, labelColor, anchorX, anchorY, posX, posY, width, height, fontSize, out Text label, out Text rightLabel)`
  → bandeau une ligne tutoriel/danger/pouvoir : libellé et valeur droite
  (« 6 s », « 4 m ») en **zones réservées qui ne se recouvrent jamais**,
  auto-fit des deux côtés ; `rightText` vide = libellé centré.

### Recommandations hors périmètre (UIManager, à décider par l'intégrateur)

- Bandeau poursuite : libellé `CoralRed` sur fond navy translucide =
  contraste faible sur la capture Paris ; passer le libellé en `SoftWhite`
  (garder jauge/bordure rouges) ou utiliser `HudBanner` fond rouge sombre.
- Slogan accueil cyan sur pilule bleue translucide : texte `SoftWhite`
  ou fond plus opaque via `GlassPanel`.
- Encombrement accueil (OWNER sur le bord nav/JOUER, nav 8 entrées,
  badge CLUB + JOUR + record + slogan) : relève de la mise en page
  UIManager, la fabrique ne peut que rendre chaque élément plus lisible.
- Priorité d'affichage simultané tutoriel + danger + pouvoir : déjà
  gérée côté UIManager (groupes de priorité) ; `HudBanner` garantit
  seulement l'absence de chevauchement **interne** à chaque bandeau.

### Risques / points à vérifier en capture

- **Aucun build ni capture lancés** (consigne) : rendu à valider sur
  gameplay Paris + accueil, 5 formats, avant de déclarer terminé.
- Boutons/pastilles paraîtront plus saturés/profonds qu'avant (c'est le
  but) : vérifier qu'aucun écran ne comptait sur l'ancien délavage.
- `OutlinePanel` ajoute ombre + reflet à toutes les cartes existantes
  (39 usages) : vérifier les listes défilantes denses (ombre sous carte
  sur la carte suivante = profondeur voulue, mais à contrôler visuel).
- Hiérarchie enrichie de quelques enfants non interactifs par élément
  (`Shadow`, `ShadowHalo`, `Gloss`, `TopEdge`, `Fill`) : aucun `Text`
  ajouté, donc `GetComponentInChildren<Text>()` inchangé ; raycast
  désactivé partout sauf fonds de boutons/champ.
- Sprite arrondi 2x : mémoire texture x4 par rayon distinct (petites
  textures, cache borné par les rayons utilisés) ; vérifier un coin de
  grand panneau et une pilule pour confirmer le rayon affiché inchangé.

## Intégration 5.0.0 — crash 4.1.1 + icône + refonte visuelle (6 agents)

### Causes prouvées du crash/icône 4.1.1 (Redmi Mustapha)
1. **Crash SIGSEGV** : l'APK 4.1.1 mélangeait deux builds — `libil2cpp.so`
   du build 4.1.0 (Library/Bee, 15:16, metadata sha 3118b799…) avec
   `global-metadata.dat` + assets de l'export 4.1.1 (15:21, sha
   5592f3b3…). Metadata et code natif IL2CPP doivent venir du même
   build ; le mélange = null pointer dereference UnityMain à 3 s.
2. **Icône blanche** : couches adaptatives inversées dans
   `ProjectSetup.cs` (`SetTextures(fg, bg)` au lieu de `(bg, fg)`) :
   le fond glacé opaque recouvrait le logo (foreground = aplat
   1 couleur dans l'APK livré, prouvé par extraction).

### Correctifs
- `SetTextures(bg, fg)` ; export vérifié : background aplat,
  foreground logo 40 399 couleurs alpha (0,255).
- Packaging : libil2cpp **compilé depuis l'export frais**
  (il2cpp --compile-cpp sur Il2CppOutputProject, 602 étapes, succès),
  gate dans package.py (lib absente ou plus vieille que metadata =
  refus), gate APK étendue (lib/metadata présents, foreground non
  aplat — elle rejette l'APK 4.1.1, vérifié).
- Version 5.0.0, versionCode 14, même package/signature (mise à jour
  directe), resources.arsc STORED, zipalign OK, apksigner v2+v3.

### Refonte visuelle 5.0.0 (6 agents, périmètres disjoints)
Héros formes organiques/joues/cheveux/tenues, meshes lissés +
matériaux premium, Paris/New York détaillés (lampes rondes, arbres
verts, bâtiments éclairés, taxis/feux), 9 circuits enrichis,
animations élastiques + secondary motion, UI verre opaque lisible.
Captures 720x1280 inspectées pleine taille (21 écrans,
docs/playtest/captures-5.0.0/720x1280/) : Paris/NY nettement
au-dessus de 4.1.0, HUD propre sans chevauchement.

### Preuves
- Compilation Unity Linux + export Android : 0 erreur CS.
- Tests logiques : 584 OK / 0 échec.
- APK 5.0.0 : 101 741 785 octets, SHA-256
  c395ebe947797ba32bc5ab9ed29af2d73fb6c417ae862c77b3fdd5c8167a0c49 ;
  libil2cpp sha 7af6d09d…, metadata sha 21e60523… (même export).
- AAB 5.0.0 bundletool validé.
- Lancement réel : player Linux 5.0.0 lancé, 21 captures produites,
  0 exception. **Cold start Android non prouvable sur cette VM**
  (pas d'émulateur/KVM, APK arm64) : validation = test Redmi de
  Mustapha, rien n'est VALIDÉ avant.

### Limites honnêtes
- Personnages procéduraux chibi améliorés, pas des meshes sculptés
  niveau planches/logo ; visages encore stylisés.
- Billing réel non branché, signature debug, iOS non compilé.
- Captures multi-formats 5.0.0 : seul 720x1280 fait (rendu logiciel
  ~8 min/format) ; autres formats à refaire si demandés.
