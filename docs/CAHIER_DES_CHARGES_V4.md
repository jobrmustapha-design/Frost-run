# FROST RUN: ENDLESS ADVENTURE

## CAHIER DES CHARGES PROFESSIONNEL — V4

Document de référence produit, technique, artistique et qualité

Propriétaire du projet : Mustapha
Date de référence : 13 décembre 2026
Version : V4.0
Statut : Document de référence à valider
Plateforme prioritaire : Android
Plateforme secondaire : iOS
Moteur : Unity 6.3 LTS — C# — URP
Dépôt de code : github.com/jobrmustapha-design/frost-run

---

## 1. OBJECTIF DU PROJET

Développer FROST RUN: ENDLESS ADVENTURE, un jeu mobile 3D de type Endless Runner, avec une identité originale, une direction artistique premium, une expérience de jeu fluide et une progression durable.

Le jeu doit proposer :

- Un gameplay à trois voies, intuitif et dynamique.
- Cinq personnages jouables distincts.
- Neuf circuits avec des identités environnementales propres.
- Un poursuivant vivant et intégré aux mécaniques.
- Des pouvoirs, obstacles, événements et bonus.
- Une progression entièrement accessible sans paiement obligatoire.
- Une interface professionnelle.
- Un système de sauvegarde robuste.
- Une architecture évolutive.
- Une administration propriétaire sécurisée.
- Une préparation à la commercialisation Android et iOS.

La priorité est de produire un véritable jeu fonctionnel, et non une simple démonstration visuelle.

## 2. PRINCIPES NON NÉGOCIABLES

1. Aucun personnage ne peut être supprimé sans accord de Mustapha.
2. Aucun circuit prévu ne peut être supprimé sans accord de Mustapha.
3. Aucun personnage ne doit être un simple recoloriage d'un autre.
4. Aucun circuit ne doit être une simple variation de texture.
5. Aucune météo ne doit apparaître dans un environnement où elle n'est pas prévue.
6. Aucun bouton ne doit être décoratif.
7. Aucun système annoncé comme terminé ne peut être seulement simulé.
8. Aucun achat fictif ne doit être présenté comme un véritable achat.
9. Aucun secret, mot de passe, clé privée ou identifiant sensible ne doit être publié dans GitHub.
10. Aucune dépense ne peut être engagée sans autorisation explicite de Mustapha.
11. Chaque livraison doit comporter des preuves vérifiables.
12. Toute fonctionnalité inachevée doit être déclarée comme telle.
13. Les assets doivent avoir des licences commerciales compatibles avec le projet.
14. La qualité doit être vérifiée sur des appareils réels.
15. La vision initiale est conservée, mais la production est organisée en étapes validables.

## 3. DIRECTION ARTISTIQUE

Style officiel : Stylized Cinematic 3D Premium.

Réunir :

- Personnages cartoon premium.
- Visages harmonieux et expressifs.
- Matériaux peau, vêtements et accessoires de haute qualité.
- Environnements riches en profondeur.
- Éclairage cinématographique.
- Effets de particules maîtrisés.
- Caméras dynamiques.
- Couleurs vibrantes.
- Animations naturelles.

Les personnages doivent rester visuellement cohérents avec les environnements.

Les visages ne doivent jamais paraître artificiels, déformés, inquiétants ou excessivement plastiques.

Les éléments visibles pendant la course, notamment le dos, les cheveux, les vêtements, les accessoires et les chaussures, doivent bénéficier du même niveau de finition que les vues de présentation.

## 4. PERSONNAGES

Cinq personnages obligatoires.

### 4.1 Niko — Le téméraire

- Enfant chibi.
- Parka turquoise avec fourrure blanche.
- Écharpe rouge avec flocon.
- Bottes rouges.
- Personnalité courageuse.
- Pouvoir : bouclier de glace.
- Phrase : « Rien ne peut m'arrêter ! »

### 4.2 Santa — Le Père Noël

- Père Noël original, sympathique et expressif.
- Barbe détaillée.
- Costume rouge premium.
- Bonnet, gants et bottes.
- Silhouette immédiatement identifiable.
- Pouvoir : cadeau mystère.

### 4.3 Zia — La rebelle

- Cheveux lilas en couettes.
- Lunettes cyan.
- Tenue futuriste.
- Animations acrobatiques.
- Pouvoir : aimant magnétique.
- Phrase : « Essaie donc de me suivre ! »

### 4.4 Kai — L'explorateur

- Tenue safari beige.
- Jumelles.
- Accessoires d'exploration.
- Gestuelle dynamique.
- Pouvoir : grappin à courte distance.
- Phrase : « Chaque chemin cache un secret. »

### 4.5 Amira — La championne

- Cheveux roux.
- Lunettes sur la tête.
- Tenue orange et turquoise.
- Numéro 7.
- Personnalité compétitive.
- Pouvoir : accélération traversant les obstacles.
- Phrase : « La ligne d'arrivée m'appartient ! »

### 4.6 Exigences communes

Chaque personnage doit posséder :

- Un modèle 3D original.
- Un rig adapté.
- Un visage propre.
- Des textures soignées.
- Des animations propres.
- Une vue de face, profil et dos.
- Des expressions faciales.
- Une animation de course.
- Trois skins.
- Un portrait fidèle.
- Un pouvoir réellement implémenté.
- Une scène de présentation dédiée.

Animations requises : course, sprint, saut, atterrissage, roulade, changement de voie, collision, trébuchement, collecte, activation de pouvoir, victoire et défaite.

Chaque personnage doit être validé individuellement par Mustapha avant son intégration définitive.

## 5. LE POURSUIVANT : GIVRE

Givre est un personnage original, un yéti-gobelin voleur de cadeaux.

Il constitue un système essentiel du gameplay.

Fonctions :

- Présence derrière le joueur.
- Course animée.
- Suivi des mouvements avec retard.
- Réaction aux collisions.
- Rapprochement après les erreurs.
- Animations de menace.
- Rugissement et effets sonores.
- Capture cinématique en cas d'échec.
- Éloignement après une bonne séquence.

Créer une machine à états : FOLLOW, THREATEN, CATCH_UP, ATTACK, CAPTURE et RECOVER.

La distance de Givre doit être pilotée par les performances du joueur, sans téléportation incohérente.

La capture doit comporter une animation réelle, une transition de caméra et un écran de fin de partie.

## 6. GAMEPLAY

### 6.1 Déplacements

- Trois voies : gauche, centre, droite.
- Swipes gauche/droite.
- Swipe vers le haut : saut.
- Swipe vers le bas : glissade.
- Déplacements précis.
- Input buffering.
- Tolérance aux entrées légèrement anticipées.
- Transitions fluides.
- Détection fiable des collisions.

### 6.2 Obstacles

Obstacles statiques et dynamiques :

- Trains de Noël.
- Wagons.
- Barrières.
- Caisses cadeaux.
- Bonhommes de neige.
- Sapins tombés.
- Murs de glace.
- Boules de neige roulantes.
- Trappes.
- Obstacles suspendus.
- Arches.
- Rampes.
- Passages étroits.
- Obstacles propres à chaque environnement.

Chaque obstacle doit disposer d'une animation ou d'une réaction adaptée, d'une collision fonctionnelle et d'un avertissement visuel si nécessaire.

### 6.3 Génération procédurale

Le générateur doit :

- Produire des séquences variées.
- Respecter les trois voies.
- Contrôler les distances entre obstacles.
- Vérifier les possibilités de saut et de glissade.
- Éviter les combinaisons impossibles.
- Garantir une lisibilité suffisante.
- Éviter les séquences répétitives.
- Augmenter progressivement la difficulté.

Mettre en place un simulateur de validation des séquences.

Tester au minimum 100 000 segments générés sur un ensemble de seeds déterministes, avec zéro séquence impossible détectée dans le périmètre de tests défini.

Les cas limites doivent être testés séparément.

### 6.4 Collectibles

- Pièces dorées métalliques.
- Cadeaux.
- Cadeaux rares.
- Cadeau doré couronné.
- Étoiles filantes.
- Anneaux de boost.

Les pièces doivent avoir des reflets dorés, et non une apparence orange terne.

### 6.5 Power-ups

- Aimant magique.
- Bouclier de glace.
- Super saut.
- Fusée de Noël.
- Multiplicateur de score x2.
- Cadeau mystère.
- Invincibilité temporaire.
- Bottes de saut.

Chaque bonus possède un modèle ou une représentation visuelle identifiable, une animation, un effet, un son, une durée et un indicateur HUD.

## 7. LES NEUF CIRCUITS

Les neuf environnements restent obligatoires dans la vision produit.

1. Royaume de glace.
2. Village de Noël.
3. Forêt enchantée.
4. Désert doré.
5. Jungle tropicale.
6. Ville futuriste.
7. Île tropicale.
8. Royaume volcanique.
9. Montagnes fantastiques.

Chaque circuit possède :

- Une scène environnementale originale.
- Une palette de couleurs.
- Un ciel.
- Un éclairage.
- Des sons d'ambiance.
- Des obstacles propres.
- Des événements spécifiques.
- Une météo spécifique.
- Des éléments animés.
- Une identité visuelle immédiatement reconnaissable.

Le joueur peut sélectionner librement tout circuit qu'il a débloqué.

Un aperçu 3D doit être disponible avant le lancement de la partie.

## 8. MÉTÉO

| Circuit | Météo |
|---|---|
| Royaume de glace | Neige |
| Village de Noël | Neige occasionnelle |
| Forêt enchantée | Brume et feuilles |
| Désert doré | Soleil et sable |
| Jungle tropicale | Pluie et humidité |
| Ville futuriste | Pluie et néons |
| Île tropicale | Soleil et pluie tropicale |
| Royaume volcanique | Cendres et fumée |
| Montagnes fantastiques | Brouillard et vent |

La neige est strictement désactivée hors des environnements autorisés.

Chaque système météo doit pouvoir être activé, désactivé et configuré indépendamment.

La météo ne doit pas dégrader la lisibilité des obstacles ni les performances.

## 9. INTERFACE ET EXPÉRIENCE UTILISATEUR

Design system :

- Bleu nuit.
- Cyan électrique.
- Violet.
- Magenta.
- Or premium.
- Rouge festif.
- Blanc neige.

Interface élégante avec panneaux semi-transparents, effets de verre gelé, boutons soignés, typographie premium et animations fluides.

Écrans obligatoires :

1. Chargement.
2. Accueil.
3. Sélection des personnages.
4. Sélection des circuits.
5. Boutique.
6. Missions.
7. Récompenses.
8. Statistiques.
9. Paramètres.
10. Abonnements.
11. Pause.
12. Game Over.
13. Dashboard OWNER.

HUD :

- Score.
- Distance.
- Pièces.
- Cadeaux.
- Bonus actif.
- Multiplicateur.
- État de Givre.
- Bouton pause.

Toutes les interfaces doivent respecter les safe areas et les différentes résolutions.

Aucun texte ne doit être tronqué ou chevaucher un autre élément.

## 10. RÉACTIONS ET AUDIO

Les portraits des personnages apparaissent lors des événements importants : pouvoir, combo, record, danger, victoire.

Prévoir des réactions faciales adaptées.

Voix françaises et anglaises :

- Bravo !
- Super !
- Waouh !
- Encouragements.
- Réactions de danger.

La personnalisation du prénom doit être optionnelle et respecter le consentement et la confidentialité. Prévoir un fonctionnement de secours sans connexion, par textes et voix préenregistrées.

Audio :

- Musique dynamique.
- Couche de tension.
- Sons de course.
- Sauts.
- Glissades.
- Collisions.
- Collectes.
- Bonus.
- Givre.
- Victoire.
- Défaite.

Mixer les volumes séparément.

## 11. PROGRESSION ET FIDÉLISATION

- Score.
- Distance.
- Pièces.
- Cadeaux.
- Records.
- Combos.
- Frôlements.
- Missions quotidiennes.
- Récompenses de connexion.
- Coffres.
- Collection.
- Skins.
- Accessoires.
- Titres.
- Événements saisonniers.
- Déblocages progressifs.

La progression doit rester équitable.

Aucun personnage ou pouvoir indispensable ne doit être réservé aux payeurs.

Les classements, défis partagés et fantômes asynchrones peuvent être intégrés après validation du jeu principal.

## 12. MONÉTISATION

Modèle gratuit avec achats facultatifs.

Tarifs initiaux proposés, à valider par étude commerciale et configuration des stores :

- Suppression des publicités : 4,99 USD.
- Pass saisonnier de 30 jours : 5,99 USD.
- Club Frost : 3,49 USD/mois ou 24,99 USD/an.
- Pack de démarrage : 1,99 USD.
- Skins : 2,99 à 6,99 USD.
- Plafond indicatif : 19,99 USD au lancement.

Publicités :

- Récompensées et facultatives.
- Reprise après une défaite.
- Multiplication de récompenses.
- Cadeaux bonus.

Aucune publicité ne doit interrompre une action critique ou dégrader excessivement l'expérience.

Prévoir les restaurations, les renouvellements, les annulations, les remboursements et les changements de statut.

Les prix doivent être configurés via les produits disponibles dans les plateformes de distribution, avec adaptation régionale.

## 13. ADMINISTRATION OWNER

Deux niveaux.

### OWNER DEV

Outils locaux de développement :

- Débloquer tous les héros.
- Débloquer tous les circuits.
- Modifier les paramètres.
- Tester les pouvoirs.
- Tester les animations.
- Ajouter des monnaies de test.
- Tester les missions.
- Simuler les scénarios.
- Modifier les conditions météo.

Ce mode est réservé aux builds de développement et de test.

### OWNER PRODUCTION

Administration commerciale :

- Gestion des comptes.
- Gestion des rôles.
- Statistiques.
- Progression.
- Économie.
- Achats.
- Abonnements.
- Configuration des événements.
- Rapports.
- Journal d'audit.
- Gestion des accès.

Sécurité obligatoire :

- Authentification.
- Autorisations par rôle.
- Vérification serveur.
- Journalisation des actions.
- Protection des API.
- Gestion sécurisée des secrets.
- Vérification des transactions auprès des stores.

Ne jamais intégrer de privilège OWNER de production dans un simple bouton ou secret local de l'APK.

Les tests d'achat doivent être isolés des transactions réelles.

## 14. ARCHITECTURE TECHNIQUE

Unity 6.3 LTS, C#, URP.

Organisation modulaire proposée :

Core :

- GameManager.
- GameStateMachine.
- Bootstrap.
- ServiceRegistry.

Gameplay :

- PlayerController.
- PlayerAnimationController.
- LaneController.
- ObstacleSpawner.
- ObstacleController.
- ChaserController.
- CollectibleController.
- PowerUpManager.
- ScoreManager.
- MissionManager.

Content :

- CharacterData.
- TrackData.
- ObstacleData.
- PowerUpData.
- MissionData.

UI :

- UIManager.
- HUDController.
- MenuController.
- CharacterSelectionManager.
- TrackSelectionManager.

Services :

- AudioManager.
- SaveSystem.
- AnalyticsManager.
- EconomyService.
- PurchaseService.
- LocalizationService.

Infrastructure :

- Object pooling.
- Addressables si adaptés.
- Profiling.
- Logging.
- Gestion des erreurs.
- Versionnage des sauvegardes.

Architecture hors ligne et connectée séparée.

Le jeu doit rester jouable sans serveur. Les services en ligne doivent se désactiver proprement si le réseau est indisponible.

## 15. PERFORMANCE ET COMPATIBILITÉ

Plateforme prioritaire Android.

Objectifs :

- 60 FPS cible sur les appareils de référence.
- 30 FPS de secours si nécessaire.
- 90/120 FPS sur appareils compatibles.
- Gestion thermique.
- Qualité graphique adaptative.
- Réduction des allocations mémoire.
- Pooling.
- Culling.
- LOD.
- Matériaux partagés.
- Textures optimisées.
- Particules budgétées.
- Chargements sans blocage.

Résolutions de test :

- 720 × 1280.
- 1080 × 1920.
- 1080 × 2400.

Ajouter des appareils physiques de référence, avec modèle exact, processeur, mémoire et version Android documentés.

Taille cible : installation initiale inférieure ou égale à 200 Mo, à mesurer séparément des données additionnelles éventuellement téléchargées.

## 16. SAUVEGARDES ET DONNÉES

Sauvegarder :

- Personnages débloqués.
- Circuits débloqués.
- Skins.
- Monnaies.
- Records.
- Missions.
- Progression.
- Paramètres.
- Langue.
- Préférences audio.

Prévoir :

- Version de schéma.
- Migration.
- Contrôle d'intégrité.
- Gestion des données corrompues.
- Reprise après interruption.
- Protection contre les pertes de progression.

La progression hors ligne ne doit pas être écrasée par une synchronisation réseau plus ancienne.

## 17. QUALITÉ, TESTS ET VALIDATION

Chaque fonctionnalité doit disposer de :

- Un identifiant.
- Une description.
- Un responsable.
- Un statut.
- Des dépendances.
- Des critères d'acceptation.
- Une méthode de test.
- Une preuve.
- Une liste des anomalies.

États autorisés :

- NON COMMENCÉ.
- EN COURS.
- BLOQUÉ.
- IMPLÉMENTÉ.
- TESTÉ.
- VALIDÉ PAR MUSTAPHA.

Une compilation réussie ne signifie pas qu'une fonctionnalité est validée.

Tests obligatoires :

- Contrôles tactiles.
- Collisions.
- Génération procédurale.
- Poursuite et capture.
- Personnages.
- Animations.
- Circuits.
- Météo.
- Power-ups.
- Audio.
- Sauvegardes.
- Interface.
- Achats de test.
- Sécurité OWNER.
- Performance.
- Durée de jeu prolongée.

Chaque rapport doit préciser si le résultat provient d'un test automatisé, d'un test fonctionnel dans Unity ou d'un test sur appareil physique.

## 18. ORGANISATION DE L'ÉQUIPE

Responsabilités :

- Direction de production.
- Direction artistique.
- Modélisation 3D.
- Rigging et animation.
- Environnements.
- Gameplay.
- Interface UX/UI.
- Audio.
- Architecture technique.
- Backend et administration.
- Performance.
- QA indépendante.

Chaque livraison comprend :

1. Fichiers modifiés.
2. Fonctionnalités développées.
3. Captures réelles.
4. Vidéo réelle si applicable.
5. Résultats des tests.
6. Erreurs restantes.
7. Dépendances.
8. Travail restant.
9. Commit Git associé.

La QA indépendante vérifie les livraisons avant leur validation.

## 19. LIVRAISONS

Livrables attendus :

- Projet Unity complet.
- Sources C#.
- Assets avec licences.
- Documentation technique.
- Documentation utilisateur.
- Build APK installable.
- Build AAB de distribution.
- Projet iOS préparé.
- Rapport de tests.
- Captures réelles.
- Vidéos réelles.
- Dashboard OWNER.
- Documentation des services.
- Historique Git propre.

Aucun livrable ne doit être considéré terminé sans vérification.

## 20. PLAN DE PRODUCTION

Phase 0 : audit du projet et architecture.

Phase 1 : prototype jouable et vertical slice avec un personnage, un circuit et Givre.

Phase 2 : alpha avec trois personnages et trois circuits.

Phase 3 : contenu complet avec cinq personnages et neuf circuits.

Phase 4 : progression, économie, boutique, backend et administration.

Phase 5 : optimisation, QA, tests réels et commercialisation.

Chaque phase nécessite une validation formelle de Mustapha avant passage à la suivante.

## 21. CRITÈRES FINAUX DE RÉCEPTION

Le jeu commercial est accepté uniquement lorsque :

- Les cinq héros sont fonctionnels et approuvés.
- Les neuf circuits sont réellement jouables et distincts.
- Chaque circuit dispose de sa météo propre.
- La neige est absente des circuits non enneigés.
- Givre fonctionne réellement.
- La capture fonctionne.
- Les pouvoirs sont opérationnels.
- Les obstacles sont variés et réalisables.
- La progression est sauvegardée.
- Les fonctionnalités hors ligne sont opérationnelles.
- Les interfaces sont adaptées.
- Les achats sont vérifiés en environnement de test.
- OWNER respecte les exigences de sécurité.
- Les performances sont mesurées.
- Le jeu est testé sur appareils physiques.
- Le dépôt GitHub est propre.
- La documentation et les preuves sont livrées.
- Les anomalies bloquantes sont résolues.

### VALIDATION FINALE

Aucune fonctionnalité ne sera considérée comme terminée sur la seule déclaration de l'équipe.

La validation appartient à Mustapha, sur présentation d'une implémentation réelle et de preuves vérifiables.

FIN DU CAHIER DES CHARGES V4.0
