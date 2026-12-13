# 🎅 Père Noël Dash — Unity 3D

Endless runner 3D cartoon premium (3 voies, swipe/saut/glissade), développé
avec **Unity 6.3 LTS (6000.3.30f1)**, **URP**, C#, pour **Android et iOS**.

> **Priorité produit (décision de Mustapha)** : un premier circuit exceptionnel
> et parfaitement jouable — **Niko dans le Royaume de glace** — avant de
> développer les trois autres héros. Zia, Kai et Amira existent dans
> l'architecture (données, factories, écrans « Bientôt ») mais ne sont pas
> encore développés en profondeur.

## État de validation (honnête)

| Niveau | État |
|---|---|
| Implémenté (code) | ✅ gameplay, Niko, Royaume de glace, UI, audio, sauvegarde |
| Compilé contre stubs C# (sans Unity) | ✅ `tools/validation/validate.sh` — 0 erreur |
| Tests logiques exécutés (dotnet) | ✅ 17/17 — `tools/logic-tests/` |
| Testé dans l'éditeur Unity | ⏳ en attente d'activation du compte Unity (voir ci-dessous) |
| Testé sur appareil | ❌ pas encore — aucun APK produit à ce stade |
| Captures/vidéo réelles | ❌ aucune tant que l'éditeur n'a pas tourné (aucun mockup) |

## Ouvrir le projet

1. Crée un compte **Unity Personal gratuit** sur unity.com (gratuit si tes
   revenus + financements des 12 derniers mois ≤ 200 000 USD — aucune
   licence payante n'est requise pour ce projet).
2. Installe **Unity Hub**, connecte-toi, active la licence Personal gratuite.
3. Installe l'éditeur **6000.3.30f1** avec les modules **Android Build
   Support** (SDK/NDK/OpenJDK) et **iOS Build Support**.
4. Ouvre ce dossier dans Unity Hub. Au premier import, laisse Unity générer
   les `.meta` et résoudre les packages (URP 17.3.0, uGUI 2.0.0).
5. Menu **Père Noël Dash → Setup Project** : génère les scènes
   (Bootstrap/MainMenu/Gameplay), configure URP (asset + renderer + volume
   global) et les réglages Android/iOS. Committe ensuite les assets générés.
6. Ouvre la scène **Bootstrap** et appuie sur **Play**.

## Build

- **APK Android** : menu *Père Noël Dash → Build Android APK*, ou en ligne de
  commande : `Unity -batchmode -quit -projectPath . -executeMethod PereNoelDash.Editor.BuildTools.BuildAndroidApk`
- **AAB (Play Store)** : menu *Build Android AAB*.
- **iOS** : menu *Build iOS* génère le projet Xcode ; la compilation et la
  signature exigent un **Mac + Xcode + compte Apple Developer**.
- **CI GitHub Actions** : `.github/workflows/unity-android.yml` (GameCI).
  Secrets à créer par le propriétaire du repo (jamais dans le chat) :
  `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`. Le workflow
  `unity-activation.yml` produit le fichier `.alf` pour l'activation manuelle.
  Détails : [docs/BUILD_ANDROID_IOS.md](docs/BUILD_ANDROID_IOS.md).

## Le jeu

- **Niko, le téméraire** (Père Noël) court dans le **Royaume de glace** :
  village enneigé, sapins décorés, chalets, arches de guirlandes, neige.
- **Contrôles** : swipe gauche/droite (esquive interpolée), haut (saut),
  bas (glissade) ; clavier flèches/ZQSD/Espace en éditeur ; bouton pouvoir.
- **Obstacles lisibles** : badge sur chaque obstacle — **↑ SAUTE** (vert),
  **↓ GLISSE** (orange), **←→ ESQUIVE** (rouge), **RAMPE !** (or).
  Tutoriel scripté sur les premières rangées, génération procédurale validée
  (jamais de rangée impossible), difficulté progressive juste.
- **Collecte** : cadeaux, étoiles, cadeaux dorés, power-ups (bottes, score x2,
  bouclier, aimant), combo jusqu'à x5, frôlements bonus.
- **Pouvoir de Niko** : bouclier de glace, jauge chargée par les collectes.
- **Mécanique du circuit** : plaques de glace annoncées (glissement latéral).
- **Écrans** : accueil, personnages (Niko jouable, Zia/Kai/Amira « Bientôt »),
  boutique de skins, missions/statistiques, réglages (volumes séparés,
  vibrations, FR/EN, tester les sons), comment jouer, HUD, pause, game over
  avec cause du crash et reprise contre étoiles.
- **Audio** : musique Jingle Bells en boucle + 16 effets, synthétisés par nous
  (voir [docs/LICENSES.md](docs/LICENSES.md)), volumes séparés persistés.
- **Sauvegarde** JSON locale : étoiles, cadeaux, records, skins, missions,
  statistiques, réglages. FR par défaut, EN basculable.

## Architecture

```
Assets/_Project/
  Art/            icône (générée par nous)
  Audio/          musique + SFX (copie source)
  Resources/      Audio/ + Fonts/ chargés au runtime
  Data/           données héros/circuits (points d'extension)
  Prefabs/        (générés plus tard si besoin)
  Scenes/         Bootstrap / MainMenu / Gameplay (générées par Setup)
  Settings/       assets URP (générés par Setup)
  Scripts/
    Core/         GameContracts, GameManager, GameBootstrap, InputManager
    Gameplay/     PlayerController, TrackManager, SegmentSpawner, CharacterManager
    Characters/   HeroFactory, HeroAnimator, PrimitiveBuilder, MaterialLibrary
    Tracks/       TrackEnvironmentFactory, ObstacleFactory, CollectibleFactory, Views
    UI/           UIManager, UiFactory, Localization
    Services/     AudioManager, SaveManager, EconomyManager, MissionManager, ScoreManager
    Utilities/    ObjectPool, MathUtil, Haptics
    Editor/       ProjectSetup, UrpSetup, BuildTools
Packages/manifest.json        URP 17.3.0, uGUI 2.0.0, test-framework
ProjectSettings/              Android (min 24 / target 35, ARM64, IL2CPP), iOS 15+
tools/validation/             stubs Unity + validate.sh (compilation sans Unity)
tools/logic-tests/            tests logiques dotnet (17 tests)
docs/                         build, pipeline URP, licences
```

Les héros/décors/obstacles sont des **modèles 3D procéduraux originaux**
(primitives assemblées, matériaux URP partagés, animations par code) —
remplaçables plus tard par des modèles Blender/skinnés via les factories
(`HeroFactory`, `TrackEnvironmentFactory`) sans toucher au gameplay.

## Ajouter Zia / Kai / Amira (après validation de Niko)

1. Compléter leur modèle dans `HeroFactory` et leur circuit dans
   `TrackEnvironmentFactory` (silhouettes déjà présentes).
2. Activer leur mécanique dans `TrackManager` (hooks déjà présents).
3. Passer `IsHeroPlayable` à `true` pour le héros dans `UIManager`.

## Licences

Voir [docs/LICENSES.md](docs/LICENSES.md) : audio synthétisé par nous
(mélodie Jingle Bells, domaine public 1857), police Baloo 2 (SIL OFL 1.1,
texte inclus), icône et modèles générés par code. Aucun asset externe.
