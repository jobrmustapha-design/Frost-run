# ELARUSH 5.0.1 — licence Unity + build Android (preuves)

Date : 2026-12-15 soir (UTC ci-dessous ; Paris = UTC+1).
Base code : commit `a858fbe` (arbre propre au lancement de l'export,
aucune fonctionnalité ajoutée par cette mission).

## Licence : cause prouvée et résolution

- Échec initial 21:17 UTC (`build/logs/export-5.0.1.log`) : exit 198,
  « No valid Unity Editor license found », 0 entitlement,
  `com.unity.editor.headless` introuvable, échec PACL réseau.
- Le fichier `~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml`
  était pourtant valide : Unity Personal, StartDate 2026-12-13,
  UpdateDate 2027-01-14, entitlements `com.unity.editor.headless` +
  `platforms.android` présents.
- Cause réelle (log `Unity.Licensing.Client.log`) :
  `Legacy MachineBinding validation failed` — la licence était liée à
  l'ancienne identité machine. La VM a redémarré à 20:50 UTC
  (`/etc/machine-id` né à 20:50:54) ; dernier succès 20:06 UTC,
  premier mismatch 21:13 UTC. Le PACL n'était qu'un symptôme.
- Résolution : compte déjà connecté dans Unity CLI 1.3.0
  (`~/.local/bin/unity auth status` OK, `license status` = none),
  puis `unity license activate --personal --accept-eula` →
  `activated true`, Unity Personal + Asset Store.
  Nouvel entitlement émis 2026-12-15T21:26:18Z, UpdateDate
  2027-01-14T21:26:18Z. PACL ensuite mis à jour avec succès
  (révision 53, 21:27:43 UTC).
- À retenir : après tout redémarrage/remplacement de VM, relancer
  cette activation avant un build Unity.

## Export Android frais (aucun ancien export)

- `build/AndroidExport` était absent avant l'export : export complet
  neuf, jamais l'ancien. Commande batchmode
  `ExportAndroidProject` sous Xvfb, 21:27:44 → 21:31:32 UTC,
  exit 0, log `build/logs/export-android-5.0.1.log`.
- Pré-vol : version 5.0.1, androidVersionCode 15,
  bundleId `com.aimadepractical.perenoeldash`.
  Résultat Succeeded, durée Unity 2 min 40. La seule « erreur »
  comptée : app ID AdMob vide (connu, non bloquant).
- IL2CPP compilé depuis cet export même (arguments exacts du
  `unityLibrary/build.gradle` exporté, configuration Release,
  `--jobs=2` mémoire faible) : 602 étapes, succès en 19 min 58,
  log `build/logs/il2cpp-5.0.1.log`. Flags `-DNDEBUG -Os`.
- Appariement même build prouvé par hash, identique dans l'export,
  l'APK et l'AAB :
  - `libil2cpp.so` (60 559 432 o, 21:51 UTC) SHA-256
    `f15d4e5813aad0d91c8210678d96ba8d56bc11d0436d00da6b0e7a86665eba66`
  - `global-metadata.dat` (7 698 664 o, 21:31 UTC) SHA-256
    `34885de403fc650c0e48b8bc03350174ec6c67f36bbbf0a7e0c3771ad9f96ace`
- Symboles sortis du packaging comme le ferait Gradle :
  `build/symbols-5.0.1/` (dbg + sym). Aucun `.dbg.so`/`.sym.so`
  dans l'APK.

## APK test + AAB

Packaging manuel existant (`package.py` puis `package_aab.py`,
build-tools 36.0.0, android-36), gate il2cpp/metadata OK.

- APK : `~/workspace/your_files/elarush-5.0.1.apk`
  101 627 097 octets, SHA-256
  `8cafb9dff744d37d4d2255b5bfd48c9f31d24f0685631a8558a1cf3a465d56fb`
- AAB : `~/workspace/your_files/elarush-5.0.1.aab`
  43 478 105 octets, SHA-256
  `bbbf27ccffac3980590ea8a295a7e2b4d576864fd5c383a55a30d095000cf72b`
  (`bundletool validate` OK ; manifeste AAB : versionCode 15,
  versionName 5.0.1, minSdk 25, targetSdk 36.)

## Vérifications

- `tools/validation/check_apk_packaging.py` : conforme, exit 0
  (691 entrées, resources.arsc STORED, package, lib/metadata,
  foreground icône non aplat sur 6 densités).
- `aapt2 dump badging` : versionCode 15, versionName 5.0.1,
  minSdk 25, targetSdk 36, compileSdk 36, arm64-v8a, label ELARUSH.
- `zipalign -c -p 4` : OK.
- `apksigner verify --verbose` : Verifies, v2 + v3 true.
  Certificat SHA-256
  `26bee45d46ce0ccb368d7970b61fa0335ee93d82587fa4ee05259012ee5540ac`,
  identique à l'APK 5.0.0 → mise à jour directe sur le Redmi.
- Release sans debug : `android:debuggable` absent du manifeste,
  `wait-for-native-debugger=0`, d8 `--release`, IL2CPP Release.
  Limite inchangée : signature = keystore debug existant (seul
  keystore de la machine), comme toutes les versions précédentes ;
  un keystore release Play reste à créer par Mustapha avant store.
- Cold start Android non prouvable sur cette VM (pas d'émulateur
  arm64) : validation = test Redmi de Mustapha, rien n'est VALIDÉ
  avant.

## Intégration finale agents parallèles + rebuild (15/12 soir, fait foi)

Le build ci-dessus (base `a858fbe`) ne contenait pas les correctifs
des agents parallèles. Intégration finale, aucune fonctionnalité :

- AdMob : environnement aligné `EnvironmentConfig` (`FROST_STAGING`,
  alias `FROST_ENV_STAGING`) ; cleartext coupé dans
  `Assets/Plugins/Android/AndroidManifest.xml` **et** dans le
  packaging manuel local `build/manual-package/package.py` qui
  hardcodait encore `usesCleartextTraffic=true` (script hors repo :
  reporter ce `false` si le script est régénéré ; manifeste final
  parsé ci-dessous = `false`).
- `Resources/Identity/loading.png` (ancien écran FROST RUN embarqué,
  aucune référence code/scène/prefab) remplacé par le splash ELARUSH,
  GUID conservé.
- Garde `BuildTools` : build Android/iOS non-Development refusé si
  `FROST_DEV`/`FROST_STAGING`/`FROST_ENV_STAGING` dans les Scripting
  Define Symbols de la cible.
- `CircuitCatalog.IsUnlocked` : contrôle VIP Paris/NY avant le
  force-unlock OWNER par circuit (seul le mode TEST OWNER global,
  fermé en production, passe devant pour les captures QA).
- HUD `RefreshHud` : caches par valeur (distance/cadeaux/étoiles/
  pièces/charge %/temps bonus/texte poursuite), plus de reformatage
  chaque frame à valeur inchangée.
- Docs store/licences/privacy, protocole Redmi, perf agent 3,
  audit store/licences intégrés ; mentions périmées annotées.
- Tests logiques : **638 OK, 0 échec** (dont 14 sécurité 5.0.1) ;
  validation compilation C# complète : OK, 0 avertissement.

Rebuild frais complet depuis l'arbre intégré : export Unity neuf
(`build/logs/export-android-5.0.1-final.log`, Succeeded, 5.0.1/vc15),
IL2CPP Release depuis ce même export (602 étapes, 20 min 16,
`build/logs/il2cpp-5.0.1-final.log`), symboles sortis du packaging
(`build/symbols-5.0.1-final/`), packaging manuel APK+AAB.

- Appariement même export (identique export/APK/AAB) :
  `libil2cpp.so` 60 559 672 o SHA-256
  `5abcd55bb76cfe0e936faf53a7da48f3568b0822ad7e8762343eac29fa4955c9` ;
  `global-metadata.dat` 7 698 912 o SHA-256
  `b98e0334b5852a49224bcecfd801899d16f0ac1fe5bbc498d7fa466f5dc26adb`.
- APK final `~/workspace/your_files/elarush-5.0.1.apk` :
  101 774 553 octets, SHA-256
  `fc918b3e6435813b9d6e1e98889e74102251ba865e8af5759c2c319740f183c5`.
- AAB final `~/workspace/your_files/elarush-5.0.1.aab` :
  43 629 686 octets, SHA-256
  `c4e95ea47f67e47c2e9652447c570238674b52b56df8608504826728da9c9d78`
  (`bundletool validate` OK).
- Gate packaging conforme (691 entrées, resources.arsc STORED,
  icône foreground non aplat 6 densités, aucun `.dbg/.sym.so`) ;
  `zipalign -c -p 4` OK ; `apksigner verify` v2+v3, certificat
  SHA-256 `26bee45d…40ac` inchangé (mise à jour directe Redmi).
- Manifestes parsés (APK `aapt2 dump xmltree/badging`, AAB
  `bundletool dump manifest`) : versionCode 15, versionName 5.0.1,
  minSdk 25, targetSdk 36, compileSdk 36, label ELARUSH,
  `usesCleartextTraffic=false`, `android:debuggable` absent.
  Permissions : INTERNET, VIBRATE, ACCESS_NETWORK_STATE,
  DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION, AD_ID,
  ACCESS_ADSERVICES_AD_ID/ATTRIBUTION/TOPICS,
  RECEIVE_BOOT_COMPLETED, WAKE_LOCK, FOREGROUND_SERVICE.
- Limites inchangées : signature keystore debug existant (keystore
  release Play à créer par Mustapha), billing réel non branché
  (simulation TEST étiquetée), cold start/FPS Redmi non prouvables
  ici (protocole `PROTOCOLE_TEST_REDMI_5_0_1.md`), rien VALIDÉ avant
  le test Redmi de Mustapha.
