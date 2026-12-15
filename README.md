# ELARUSH — Endless Runner (Unity 3D)

Endless runner 3D cartoon premium (3 voies, swipe/saut/glissade), développé
avec **Unity 6.3 LTS (6000.3.30f1)**, **URP**, C#, pour **Android et iOS**.
Version **4.1.0** (versionCode 11) : 7 héros jouables (Elaphe et Arsalan MYTHIQUES abonnement, Niko, Santa, Zia,
Kai, Amira), poursuite par Givre avec règle « une erreur », 11 circuits dont Paris/New York VIP,
boutique/abonnements TEST, pub récompensée volontaire AdMob +25 étoiles
(aucun interstitiel), dashboard OWNER.

> **Qualité avant vitesse (Mustapha)** : aucune fonctionnalité déclarée
> terminée sans test réel ; statuts V4 jusqu'à VALIDÉ PAR MUSTAPHA —
> rien n'est validé par Mustapha à ce stade.

## Documentation

- [Cahier des charges V4.0](docs/CAHIER_DES_CHARGES_V4.md) — document de
  référence produit, technique, artistique et qualité (21 sections),
  transmis par Mustapha le 13 décembre 2026.
- [Cahier des charges V3](docs/CAHIER_DES_CHARGES_V3.md) — version
  précédente, conservée pour historique.
- [Rapport 3.1](docs/RAPPORT_3_1.md) — intégration, QA, AdMob, preuves,
  restant.
- [Boutique / économie 3.1](docs/BOUTIQUE_ECONOMIE_3_1.md) — prix,
  abonnements, pub récompensée.
- [Rapport V4 — livraison 3.0.0](docs/RAPPORT_V4_3.0.0.md) — tableau des
  fonctionnalités, statuts et preuves.
- [Checklist de production](docs/PRODUCTION_CHECKLIST.md) — préparation
  Google Play / App Store.
- [Licences](docs/LICENSES.md) — assets et licences commerciales.
- [Captures de test réel Redmi 3.0.0](docs/captures-redmi-3.0.0/README.md) —
  9 captures prises par Mustapha sur son téléphone.
- [Vidéo de gameplay 3.0.0](docs/media/frost-run-gameplay-3.0.0.mp4) —
  vidéo réelle de gameplay.

## État de validation (honnête)

| Niveau | État |
|---|---|
| Implémenté (code) | ✅ 5 héros, 9 circuits, poursuite, boutique, AdMob |
| Compilé Unity réel (batchmode) | ✅ 0 erreur CS (éditeur + Linux + Android) |
| Tests logiques exécutés (dotnet) | ✅ 356/356 — `tools/logic-tests/` (124 503 rangées, 0 impossible) |
| Playtest automatisé Unity player | ✅ QA 3.1 multi-tailles : 41 PASS / 0 FAIL en 1080×1920, 720×1280 et 540×960 ; signaux croisés 5/0 en 1080×2400 et 720×1600 ; captures 16 scènes × 5 formats inspectées |
| Testé sur appareil | ⏳ 3.0.0 testée sur Redmi par Mustapha ; 3.1 à tester |
| Captures/vidéo réelles | ✅ captures 3.1 + vidéo gameplay (player Linux) |
| VALIDÉ PAR MUSTAPHA | ❌ rien pour la 3.1 |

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
- **Écrans** : accueil, personnages (5 héros jouables : Niko, Santa, Zia, Kai, Amira),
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
tools/logic-tests/            tests logiques dotnet (356 tests)
docs/                         build, pipeline URP, licences
```

Les héros/décors/obstacles sont des **modèles 3D procéduraux originaux**
(primitives assemblées, matériaux URP partagés, animations par code) —
remplaçables plus tard par des modèles Blender/skinnés via les factories
(`HeroFactory`, `TrackEnvironmentFactory`) sans toucher au gameplay.

## Héros et circuits (3.1)

Les 5 héros (Niko, Santa, Zia, Kai, Amira) sont jouables avec pouvoirs,
et les 9 circuits ont leur météo/décor. Ajouter un héros passe par
`CharacterCatalog` + `HeroFactory` + l'adaptateur roster ; ajouter un
circuit par `CircuitCatalog` + les builders d'environnement.

## Licences

Voir [docs/LICENSES.md](docs/LICENSES.md) : audio synthétisé par nous
(mélodie Jingle Bells, domaine public 1857), police Baloo 2 (SIL OFL 1.1,
texte inclus), icône et modèles générés par code. Aucun asset externe.
