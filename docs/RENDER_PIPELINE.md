# Pipeline de rendu — URP obligatoire

Décision de Mustapha (13 décembre 2026) : **URP (Universal Render Pipeline),
sans repli silencieux vers le pipeline intégré (Built-in)**.

## Ce qui est implémenté

- **Package** : `com.unity.render-pipelines.universal` **17.3.0** dans
  `Packages/manifest.json` (version alignée sur Unity **6000.3.x** : la série
  URP 17.x suit Unity 6.x, 17.3 ↔ 6.3). Ses dépendances (core, shadergraph)
  sont résolues automatiquement par le Package Manager au premier import.
- **Création par code Editor** (`Assets/_Project/Scripts/Editor/UrpSetup.cs`,
  menu **Père Noël Dash → Setup URP**, aussi appelé par *Setup Project* et
  avant chaque build CI) :
  - `Assets/_Project/Settings/URP/PereNoelDash_Renderer.asset`
    (UniversalRendererData : Forward, pas de depth priming, copy depth après
    opaques) ;
  - `Assets/_Project/Settings/URP/PereNoelDash_URP.asset`
    (UniversalRenderPipelineAsset) ;
  - `Assets/_Project/Settings/URP/GlobalVolumeProfile.asset`
    (Bloom, Vignette, ColorAdjustments, Tonemapping Neutral) ;
  - assignation dans **GraphicsSettings.defaultRenderPipeline** et dans
    **chaque niveau de QualitySettings** (Low/Medium/High) ;
  - chaque scène générée reçoit un **Global Volume** + caméra avec
    post-traitement activé (`UniversalAdditionalCameraData`), brouillard
    exponentiel et ambiance Trilight par défaut (les circuits règlent ensuite
    ciel/brouillard par thème).
- **Réglages mobile** : Forward, MSAA ×2, HDR désactivé (LDR, bloom LDR),
  render scale 1, ombres de la lumière principale 2048, distance d'ombre 60,
  2 cascades, lumières additionnelles par pixel (max 4, sans ombres, 512),
  pas de depth texture ni opaque texture, SRP Batcher activé, dynamic batching
  désactivé, color grading LDR, soft shadows activées.
- **Code de jeu** : les matériaux utilisent `Shader.Find("Universal Render
  Pipeline/Lit")` (avec repli Standard uniquement si le shader URP est
  introuvable — ce qui signalerait un problème d'import, pas un choix).

## ⚠ Risques explicites — non validable sans éditeur

Unity n'est **pas installé** sur la machine de développement et aucun compte
Unity n'y est activé. Donc, à ce jour :

1. Les assets URP ci-dessus **n'existent pas encore dans le repo** : ils sont
   créés à la première ouverture (menu *Setup Project*) ou au premier build CI
   (BuildTools appelle le setup avant de builder). Avant ce premier setup,
   `GraphicsSettings.asset` livré pointe sur `m_CustomRenderPipeline: {fileID: 0}`
   (aucun pipeline) — c'est un état transitoire, pas le choix final. Après le
   premier setup, **committer** les assets générés sous
   `Assets/_Project/Settings/URP/` + les `ProjectSettings/` modifiés : le repo
   figera alors l'assignation URP.
2. Les propriétés URP réglées par code (`msaaSampleCount`, `shadowDistance`,
   etc.) correspondent à l'API URP 17.x connue, mais **n'ont pas été compilées
   contre le vrai package** : seule la compilation contre stubs a été faite
   (voir `tools/validation/`). Un renommage d'API dans 17.3.0 casserait la
   compilation Editor — à vérifier dans la Console à la première ouverture.
3. Le rendu réel (bloom, vignette, ombres, brouillard, performances sur le
   Redmi) **n'a pas été testé** : aucune capture réelle n'existe tant que
   l'éditeur n'a pas tourné. Ne pas présenter de capture comme réelle avant.
4. La résolution exacte du package 17.3.0 par le Package Manager (et ses
   dépendances) se vérifiera au premier import ; si Unity propose une autre
   version patch 17.3.x, l'accepter et committer `Packages/packages-lock.json`.

## Checklist première ouverture (5 minutes)

1. Ouvrir le projet dans Unity 6000.3.30f1, laisser importer les packages.
2. Console : aucune erreur rouge (surtout URP / UrpSetup).
3. Menu **Père Noël Dash → Setup Project**.
4. *Edit → Project Settings → Graphics* : « Scriptable Render Pipeline
   Settings » = `PereNoelDash_URP`. *Quality* : chaque niveau référence le même
   asset.
5. Ouvrir `Bootstrap.unity`, Play : vérifier bloom/vignette, ombres, brouillard.
6. Committer les assets URP générés + `ProjectSettings/` + `packages-lock.json`.
