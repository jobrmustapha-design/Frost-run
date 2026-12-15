# Note de cohérence design / abonnement / circuits — V3

> ⚠️ **HISTORIQUE FROST RUN V3 (13/12/2026) — NE PAS UTILISER pour
> ELARUSH.** Nom, circuits (9), héros (5), prix $ et décisions ci-dessous
> sont périmés. Références actuelles : `STORE_LISTING_FR.md` /
> `STORE_LISTING_EN.md` (11 circuits, 7 héros, prix € conditionnés au
> billing réel), `AUDIT_STORE_LICENCES_5_0_1.md`, `../LICENSES.md`.
> Conservé pour l'historique des décisions.

Vérification croisée entre les fiches stores, l'identité, la
monétisation et les fonctionnalités réelles. Règle : **ne rien
promettre qui n'existe pas**.

## Cohérent ✅
- **Nom** : « Frost Run: Endless Adventure » partout (titre store,
  logo, productName). Jamais « Frost Run » seul sur les fiches
  (homonymes, voir `../IDENTITY_FROST_RUN.md` §1).
- **9 circuits / météo propre** : réel et documenté
  (`../CIRCUITS.md`), neige limitée glace+village. Les fiches
  nomment les 9 circuits exacts.
- **5 héros / pouvoirs réels** : bouclier de glace, aimant, grappin,
  sprint, cadeau mystère (`../MONETISATION_LIVEOPS.md` §1). Les fiches
  ne lient pas un pouvoir à un héros précis au-delà de Niko/bouclier
  (documenté README) — à confirmer par l'équipe Characters avant
  tout visuel nominatif.
- **Poursuite du Givre, Noël 12 mois, boucle quotidienne, onboarding
  90 s** : implémentés, annoncés tels quels.
- **Hoverboard turbo + mini-avion jetpack** : cadeaux de circuit,
  durée/HUD/sons/réactions, pièces en hauteur pendant le vol.
- **Radio** : 6 stations originales synthétisées, 3 gratuites, aperçu
  verrouillé 12 s, achat encore SIMULÉ TEST tant que le billing store
  n'est pas branché. Ne pas annoncer les stations payantes comme
  achetablement réelles avant branchement.
- **Équité** : tout le gameplay déblocable en jouant, traîneaux
  0–1 000 étoiles, prix $ = raccourci cosmétique. Fiches alignées.
- **Prix** : pack 1,99 $, suppression pubs 4,99 $, pass 5,99 $,
  Club 3,49 $/mois, skins 2,99–6,99 $ — identiques fiches FR/EN et
  `MetaConfig`. Plafond affiché, pas de monnaie opaque.
- **Design** : palette bleu nuit/glacier/cyan/or/rouge festif et
  Baloo 2 communs identité, captures, fiches. Style « premium »
  revendiqué sur la présentation, pas sur un photoréalisme absent.

## Incohérences à trancher ⚠️
1. **Club Frost annuel : 24,99 $/an (cible fiches) vs 19,99 $ (code)**.
   Le plafond dur « rien > 19,99 $ » de `MetaConfig` contredit la
   cible 24,99 $. Décision Mustapha requise ; un seul chiffre à
   changer dans le code, mais les fiches ne doivent pas annoncer un
   prix différent du produit créé dans les consoles.
2. **Version** : projet en 3.0.0 (code 5), aligné avec les fiches.
   L'AAB release signé reste à produire avec le keystore de Mustapha.
3. **Bundle id** `com.aimadepractical.perenoeldash` : ancien nom dans
   l'identifiant technique (invisible joueur, mais définitif après
   publication). Décider avant premier envoi.
4. **Traîneau équipé** : persisté et affiché en collection, **pas
   encore rendu en 3D en course**. Les fiches parlent de « collection
   de traîneaux cosmétiques » sans promettre le rendu en course :
   ne pas ajouter de capture course avec traîneau premium tant que
   ce n'est pas branché.

## Promesses interdites (n'existent pas) 🚫
- **Multijoueur / classements en ligne** : aucun. Ne pas écrire
  « défie tes amis », « leaderboard mondial ».
- **Sauvegarde cloud / compte / synchro multi-appareils** : aucun
  backend. La privacy policy dit l'inverse, c'est elle qui a raison.
- **Achats et pubs réels** : simulation TEST étiquetée. Tant que les
  SDK stores/pub ne sont pas branchés et testés, retirer prix et
  mentions d'achat des fiches et déclarer « aucun achat / aucune
  pub » aux consoles.
- **120 FPS garantis** : codés et réglables, **non mesurés** sur
  téléphone. Formulation fiches : « jusqu'à 120 FPS sur écrans
  compatibles » — à ne conserver qu'après mesure Redmi concluante.
- **Événements live datés / contenu saisonnier serveur** : la
  rotation hebdomadaire est locale et déterministe. Dire
  « événement hebdomadaire », pas « événement en direct ».
- **Notifications de retour** : non implémentées, ne pas les annoncer.

## Abonnement Club Frost — cohérence offre
Contenu annoncé (sans pub + cosmétique mensuel + coffre bonus) =
contenu simulé `MetaConfig`. Avant vente réelle : brancher droits
store (renouvellement, annulation, remboursement, restauration),
afficher prix/durée/renouvellement sur l'écran d'achat (exigence
Apple/Google), et vérifier que « sans pub » ne contredit pas
« suppression des pubs 4,99 $ » (le Club inclut l'avantage pendant
l'abonnement ; l'achat 4,99 $ est permanent — le dire clairement).
