# ELARUSH — build DEV séparé « ELARUSH TEST » (procédure intégrateur)

But : tester les correctifs post-5.0.1 sur le Redmi de Mustapha **sans
écraser ni partager les données de la PROD 5.0.1** (SHA-256
`fc918b3e6435813b9d6e1e98889e74102251ba865e8af5759c2c319740f183c5`).

## Identité de la variante DEV

| | PROD (inchangée) | DEV |
|---|---|---|
| Package | `com.aimadepractical.perenoeldash` | `com.aimadepractical.perenoeldash.dev` |
| Label | `ELARUSH` | `ELARUSH TEST` |
| Symbole | aucun (Release = PRODUCTION) | `FROST_DEV` (OWNER, grants TEST, AdMob test) |
| Version | 5.0.1 / versionCode 15 | **5.0.2-test / versionCode 16** (défaut) |
| Export Unity | `build/AndroidExport` | `build/AndroidExportDev` |
| APK | `~/workspace/your_files/elarush-5.0.1.apk` | `~/workspace/your_files/elarush-5.0.2-test-dev.apk` |
| targetSdk / backend | 36 / IL2CPP Release non-debug | 36 / IL2CPP Release non-debug |

Package distinct = installation côte à côte sur le Redmi, répertoires de
données et PlayerPrefs isolés, droits Premium/TEST de la DEV sans effet
sur la PROD. Release **non-debug** (`BuildOptions.None`, pas de
Development) : perf représentative, `Debug.isDebugBuild` false ;
l'environnement DEV vient uniquement du symbole `FROST_DEV`
(`EnvironmentConfig`). Même keystore debug existant que la PROD : sans
conséquence, les packages diffèrent.

Version DEV surchargeable, suffixe `-test`/`-dev` et versionCode > 15
obligatoires (gardes), croissant à chaque export DEV livré :
`FROST_DEV_VERSION_NAME` / `FROST_DEV_VERSION_CODE` (mêmes variables pour
l'export Unity et pour `package.py`).

## Gardes anti-confusion (refus, pas avertissement)

1. `BuildTools.ExportAndroidDevProject` : refuse une sortie =
   `build/AndroidExport` (export PROD de référence).
2. `GuardDevCoherence` (pré-vol, avant `BuildPlayer`) : package `.dev`
   **et** label `ELARUSH TEST` **et** `FROST_DEV` seul (aucun
   `FROST_PRODUCTION`/`FROST_STAGING`/`FROST_ENV_STAGING`) **et** version
   `-test`/`-dev`, versionCode > 15, targetSdk 36, IL2CPP — sinon export
   annulé. C'est cette garde qui autorise l'unique exception à
   `GuardStoreDefines` (Release + `FROST_DEV`) ; tout autre build
   Android/iOS Release avec `FROST_DEV` reste refusé.
3. Symétrique PROD : pré-vol refuse package ≠ PROD ou label ≠ `ELARUSH`
   pour un build non-DEV.
4. `EnsureProject` force l'identité PROD avant chaque build (défaut sûr) ;
   l'identité DEV est posée après, puis les PlayerSettings d'origine sont
   **restaurés en `finally`** (succès ou échec) : `ProjectSettings.asset`
   doit revenir à l'état commité — vérifier `git status` après l'export.
5. `package.py` (`ELARUSH_VARIANT=dev`) : refuse si le `app_name` de
   l'export ≠ `ELARUSH TEST` (mauvais export), si version/versionCode
   incohérents ; badging final vérifié (package/version/label/targetSdk
   36/non-debuggable) avant de déclarer l'APK signé.
6. `package_aab.py` : PROD uniquement, refuse `ELARUSH_VARIANT=dev` et un
   manifeste fusionné `.dev` (dernier packaging DEV → relancer
   `package.py` prod d'abord). Pas d'AAB DEV.
7. `check_apk_packaging.py --expect-package ...dev --expect-label
   "ELARUSH TEST"` : correspondance **exacte bornée** (le package/label
   PROD, préfixe du DEV, ne valide pas un APK DEV, et inversement).

## Procédure exacte (intégrateur, séquentielle)

Ne jamais paralléliser : les intermédiaires de `build/manual-package/`
sont partagés entre variantes.

```bash
cd ~/workspace/pere-noel-dash-unity

# 0. Licence Unity (après tout redémarrage/remplacement de VM, la
#    licence Personal se re-lie à la machine : voir RAPPORT_BUILD_5_0_1)
~/.local/bin/unity auth status
~/.local/bin/unity license activate --personal --accept-eula   # si besoin

# 1. Export Unity DEV frais (jamais recycler un ancien export)
rm -rf build/AndroidExportDev
xvfb-run -a ~/Unity/Hub/Editor/6000.3.30f1/Editor/Unity \
  -batchmode -quit -projectPath . \
  -executeMethod PereNoelDash.Editor.BuildTools.ExportAndroidDevProject \
  -logFile build/logs/export-dev-5.0.2-test.log
# Log attendu : [Build DEV] Cohérence OK ... puis
# [Build DEV] PlayerSettings restaurés (PROD) ...
git status --short   # ProjectSettings.asset NE doit PAS être modifié

# 2. IL2CPP Release compilé DEPUIS CET EXPORT (gate anti-crash 4.1.1 :
#    libil2cpp et global-metadata.dat du même export, jamais Library/Bee).
#    Arguments = ceux du unityLibrary/build.gradle exporté
#    (buildIl2CppImpl, Release, arm64), chemins adaptés à l'export DEV.
EXP=$PWD/build/AndroidExportDev/unityLibrary
NDK=~/Unity/Hub/Editor/6000.3.30f1/Editor/Data/PlaybackEngines/AndroidPlayer/NDK
# (si NDK imbriqué android-ndk-rXXc : pointer le sous-dossier, cf. FixAndroidToolPaths)
ANDROID_SDK_ROOT=~/unity-work/android-sdk ANDROID_NDK_ROOT=$NDK \
NDK_ROOT=$NDK ANDROID_NDK_HOME=$NDK \
$EXP/src/main/Il2CppOutputProject/IL2CPP/build/deploy/il2cpp \
  --compile-cpp --platform=Android --architecture=arm64 \
  --outputpath=$EXP/src/main/jniLibs/arm64-v8a/libil2cpp.so \
  --baselib-directory=$EXP/src/main/jniStaticLibs/arm64-v8a \
  --incremental-g-c-time-slice=3 --configuration=Release \
  --dotnetprofile=unityaot-linux \
  --usymtool-path=$EXP/src/main/Il2CppOutputProject/usymtool \
  --profiler-report \
  --profiler-output-file=$EXP/build/il2cpp_arm64-v8a_Release/il2cpp_conv.traceevents \
  --print-command-line --static-lib-il2-cpp \
  --data-folder=$EXP/src/main/Il2CppOutputProject/Source/il2cppOutput/data \
  --generatedcppdir=$EXP/src/main/Il2CppOutputProject/Source/il2cppOutput \
  --cachedirectory=$EXP/build/il2cpp_arm64-v8a_Release/il2cpp_cache \
  --tool-chain-path=$NDK --jobs=2
# Symboles hors APK comme Gradle : déplacer libil2cpp.sym.so vers
# $EXP/symbols/arm64-v8a/ (ou build/symbols-dev/), aucun .dbg/.sym dans l'APK.

# 3. Packaging manuel DEV (gate il2cpp/metadata + gate variante/export
#    + gate badging intégrés)
ELARUSH_VARIANT=dev python3 build/manual-package/package.py

# 4. Gates de livraison
python3 tools/validation/check_apk_packaging.py \
  ~/workspace/your_files/elarush-5.0.2-test-dev.apk \
  --expect-package com.aimadepractical.perenoeldash.dev \
  --expect-label "ELARUSH TEST"
~/unity-work/android-sdk/build-tools/36.0.0/zipalign -c -p 4 \
  ~/workspace/your_files/elarush-5.0.2-test-dev.apk
~/unity-work/android-sdk/build-tools/36.0.0/apksigner verify --verbose \
  ~/workspace/your_files/elarush-5.0.2-test-dev.apk
~/unity-work/android-sdk/build-tools/36.0.0/aapt2 dump badging \
  ~/workspace/your_files/elarush-5.0.2-test-dev.apk | head
sha256sum ~/workspace/your_files/elarush-5.0.2-test-dev.apk \
          ~/workspace/your_files/elarush-5.0.1.apk   # PROD intacte
```

## Installation Redmi (coexistence)

Installer l'APK DEV normalement : icône **ELARUSH TEST** distincte,
la PROD ELARUSH 5.0.1 et ses données restent intactes. Désinstaller
ELARUSH TEST ne touche pas la PROD. Premier lancement DEV = données
vierges (progression/droits à re-granter via OWNER/TEST, c'est voulu).

## Risques / limites connus

- **AdMob** : app ID du manifeste inchangé (vide/prod selon l'export) ;
  en DEV seules les unités de test Google sont demandées
  (`EnvironmentConfig.UseTestAdUnits`). Ne jamais cliquer ses propres
  pubs réelles ; ici ce sont des pubs de test.
- **Signature** : keystore debug existant (comme la PROD actuelle) ;
  acceptable pour un APK de test interne, jamais pour le Play Store.
- **Restauration PlayerSettings** : si Unity est tué pendant l'export,
  le `finally` ne tourne pas — vérifier `git diff ProjectSettings/`
  avant tout build PROD suivant (la garde store refuserait de toute
  façon un `FROST_DEV` résiduel en Release PROD).
- **Intermédiaires partagés** `build/manual-package/` : après un
  packaging DEV, relancer `package.py` (prod) avant `package_aab.py`.
- Le cold start Android n'est pas prouvable sur cette VM (pas
  d'émulateur arm64) : validation = test Redmi de Mustapha.
