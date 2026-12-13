# Build Android & iOS — Père Noël Dash (Unity 6.3 LTS)

État honnête au 13 décembre 2026 : le projet est **implémenté** (code, réglages,
CI) et prêt à **compiler contre stubs** (`tools/validation/validate.sh`, dès qu'un compilateur C# est disponible), mais il n'a
**pas encore été ouvert dans l'éditeur Unity**, ni testé sur appareil : Unity
n'est pas installé sur la machine de développement. Ce document donne les
étapes exactes pour Mustapha.

## 0. Licence Unity : Personal est gratuit (éligibilité vérifiée)

- **Unity Personal est gratuit** si les revenus + financements des 12 derniers
  mois sont **≤ 200 000 USD**. Aucune licence payante à acheter dans ce cas.
- L'activation Personal se fait **gratuitement** par connexion au compte Unity
  dans Unity Hub (ou par le flux manuel .alf/.ulf pour la CI, ci-dessous).
- **Jamais de mot de passe Unity dans le chat** : la connexion se fait dans Hub
  / sur le site Unity, et les secrets CI dans GitHub Secrets uniquement.

## 1. Installer Unity (une fois)

1. Créer un compte Unity gratuit (unity.com) si ce n'est pas fait.
2. Installer **Unity Hub**, se connecter avec ce compte (activation Personal
   gratuite automatique).
3. Dans Hub → *Installs → Install Editor* : **Unity 6.3 LTS (6000.3.30f1)**.
   - `ProjectSettings/ProjectVersion.txt` indique `6000.3.30f1` (sans révision :
     Hub confirmera/complétera à l'ouverture, c'est normal).
4. Modules à cocher à l'installation :
   - **Android Build Support** (+ Android SDK & NDK Tools, OpenJDK) ;
   - **iOS Build Support** (utile pour générer le projet Xcode ; la compilation
     finale iOS exige un Mac, voir §5) ;
   - Documentation (optionnel).

## 2. Ouvrir et configurer le projet

1. Hub → *Projects → Add* → dossier du repo → ouvrir avec 6000.3.30f1.
   Premier import : Unity télécharge URP 17.3.0 et les packages (quelques
   minutes), génère `Library/` et les `.meta`.
2. Vérifier la Console : aucune erreur rouge.
3. Menu **Père Noël Dash → Setup Project** : crée les 3 scènes
   (Bootstrap/MainMenu/Gameplay), configure **URP** (assets + assignation
   Graphics/Quality + volume global), règle PlayerSettings (portrait,
   `com.aimadepractical.perenoeldash`, Android minSdk 24 / target 35, iOS 15+,
   icône).
4. Ouvrir `Assets/_Project/Scenes/Bootstrap.unity` → **Play** pour tester.
5. **Committer** ensuite : scènes générées, `Assets/_Project/Settings/URP/`,
   `ProjectSettings/` mis à jour, `Packages/packages-lock.json`, `.meta`.

## 3. Build Android local (APK de test)

- Menu **Père Noël Dash → Build Android APK** → `build/Android/PereNoelDash.apk`
  (ou *File → Build Settings → Android → Build*).
- Installer sur le Redmi : transférer l'APK, autoriser l'installation, lancer.
- **AAB Play Store** : menu **Build Android AAB**. Pour publier, il faudra un
  keystore de signature propre (à créer par Mustapha, jamais commité — le
  `.gitignore` exclut `*.keystore`/`*.jks`) et un compte Google Play Developer.

Réglages Android déjà en place (vérifiés dans les fichiers, pas encore dans
l'éditeur) : portrait forcé, minSdk **24**, targetSdk **35**, ARM64, IL2CPP,
.NET Standard 2.1, bundle id `com.aimadepractical.perenoeldash`, version 1.0.0
(code 1), input legacy (tactile + clavier de test desktop).

## 4. Build Android en CI (GitHub Actions / GameCI)

Workflows livrés : `.github/workflows/unity-android.yml` (APK, sur push `main`
et lancement manuel) et `.github/workflows/unity-activation.yml` (.alf).

Activation Personal pour la CI — **une seule fois par version d'Unity** :

1. GitHub → *Actions* → « Unity — Demande d'activation (.alf) » → *Run workflow*
   → télécharger l'artefact `.alf`.
2. https://license.unity3d.com/manual → connexion compte Unity gratuit →
   téléverser le `.alf` → choisir **Unity Personal** → télécharger le `.ulf`.
3. GitHub → *Settings → Secrets and variables → Actions* → créer :
   - `UNITY_LICENSE` : tout le contenu du fichier `.ulf` ;
   - `UNITY_EMAIL` : e-mail du compte Unity ;
   - `UNITY_PASSWORD` : mot de passe du compte Unity.
4. Lancer « Unity — Build Android APK » → l'APK est dans les artefacts du run.

Sans ces secrets, le workflow échoue à l'activation : c'est le **bloqueur APK
exact** côté CI (pas un bug du projet). Le build CI régénère les scènes et
configure URP tout seul (BuildTools → Setup), donc un clone frais suffit.

## 5. iOS : ce qui est prêt, ce qui exige un Mac

Prêt dans le projet (fichiers) : bundle id identique, iOS minimum **15.0**,
IL2CPP, portrait, icône, menu **Père Noël Dash → Build iOS (projet Xcode)**
qui génère `build/iOS/` (projet Xcode).

Exige un **Mac + Xcode** (impossible depuis Windows/Linux/CI Ubuntu) :
compiler le projet Xcode, signer avec un compte **Apple Developer**
(99 USD/an pour publier sur l'App Store ; compte gratuit = test sur son propre
iPhone avec limitations), archiver et envoyer sur TestFlight/App Store.
Alternative sans Mac personnel : un service de build macOS cloud (payant) —
décision de Mustapha, rien n'est engagé.

## 6. Validation sans Unity (développement)

```bash
tools/validation/validate.sh   # compile tous les scripts contre les stubs
```

Valide syntaxe + surface d'API (UnityEngine/UI/Editor/URP). Ne remplace ni
l'ouverture dans l'éditeur, ni le test sur appareil.

## 7. Limites connues

- Aucune capture d'écran réelle tant que l'éditeur n'a pas tourné.
- Premier import = moment de vérité pour : résolution des packages, API URP
  17.3.0, GUID des scènes (EditorBuildSettings peut être réécrit par Unity
  avec les GUID réels des `.meta` — committer le résultat).
- Splash screen Unity : présent avec Personal (réglé aux couleurs du jeu).
