# Licences des assets — Père Noël Dash (Unity)

Audit du 13 décembre 2026. Règle : **tout asset dont la provenance/licence n'est
pas certaine est exclu** du projet. Aucun asset tiers « trouvé sur internet »
n'est utilisé.

| Asset | Fichiers | Provenance | Licence | Statut |
|---|---|---|---|---|
| Musique (boucle) | `Assets/_Project/Audio/music.mp3`, copie `Resources/Audio/music.mp3` | Synthétisée par notre code (ancien projet Flutter, script de génération audio) sur la mélodie de **Jingle Bells** | Mélodie : domaine public (James Pierpont, **1857**). Enregistrement/arrangement : le nôtre, aucun échantillon tiers | ✅ Utilisable, y compris commercial |
| Effets sonores (16) | `sfx_*.wav` (click, combo, countdown, crash, game_over, gift, go, jump, land, lane, mission, near_miss, powerup, shield_break, slide, star) + copies `Resources/Audio/` | Synthétisés par notre code | Aucun échantillon tiers | ✅ Utilisable |
| Police Baloo 2 | `Assets/_Project/Resources/Fonts/Baloo2.ttf` | Ek Type — Copyright 2019 The Baloo 2 Project Authors | **SIL Open Font License 1.1** — texte intégral inclus : [`docs/licenses/Baloo2-OFL.txt`](licenses/Baloo2-OFL.txt) | ✅ Utilisable commercialement ; ne pas vendre la police seule ; garder le texte de licence dans le repo (fait) |
| Icône d'app | `Assets/_Project/Art/AppIcon.png` | Générée par nous pour ce projet | Aucun élément tiers identifié | ✅ Utilisable |
| Modèles 3D, matériaux, UI, niveaux | Générés par code au runtime (primitives + shaders URP) | Code du projet | — | ✅ Aucun asset externe |
| Packages Unity (URP, uGUI, Test Framework, modules) | `Packages/manifest.json` | Unity Technologies, via Unity Package Manager | Conditions Unity (compte Personal/Pro selon éligibilité, voir BUILD_ANDROID_IOS.md) | ✅ |
| GameCI (CI GitHub Actions) | `.github/workflows/*.yml` | Actions `game-ci/unity-builder`, `game-ci/unity-request-activation-file` | Open source (MIT) ; l'image Unity reste soumise aux conditions Unity et à l'activation du compte de Mustapha | ✅ |

## Points de vigilance

- **Jingle Bells** : seule la mélodie de 1857 est du domaine public. Ne jamais
  remplacer `music.mp3` par un enregistrement commercial (orchestre, artiste)
  sans licence. Notre version synthétisée est sûre.
- **Baloo 2** : si la police est modifiée un jour, elle doit rester sous OFL et
  ne pas utiliser de Reserved Font Name (aucun n'est déclaré dans l'en-tête
  2019). Le fichier actuel est utilisé tel quel, embarqué dans l'app : autorisé
  par l'OFL (condition 2 : le texte de licence accompagne la copie — présent
  dans `docs/licenses/`).
- **Nouveaux assets** : avant d'ajouter un son, une image, un modèle ou une
  police, noter ici sa provenance exacte et sa licence. En cas de doute :
  ne pas l'ajouter.
- **Marques** : « Père Noël », les héros (Niko, Zia, Kai, Amira) et les circuits
  sont des créations originales du projet ; aucun personnage sous licence
  (Disney, etc.) n'est utilisé.
