# FROST RUN — Endless Adventure
## Cahier des charges complet V3 — à valider

**Propriétaire : Mustapha**
**Date : 13 décembre 2026**
**Objectif : jeu mobile 3D premium, concurrentiel sur le marché, production dès la semaine prochaine.**

Ce document regroupe : (1) toutes les options du cahier des charges ChatGPT initial, (2) toutes les demandes ajoutées par Mustapha, (3) l'audit critique et l'ordre de mission V2/V3, (4) l'analyse concurrentielle. Il sert de référence unique de validation.

---

## 1. Vision

- Endless runner 3D portrait, 3 voies, référence de fonctionnement et de qualité : Subway Surfers, Temple Run 2, Sonic Dash — identité 100 % originale Noël/hiver, aucun personnage ni univers copié.
- Niveau visé : jeu commercial premium. Travail professionnel, top qualité, obsession des détails.
- Style : plus réaliste, présentation cinématographique type GTA 6 (composition spectaculaire, couleurs vibrantes, héros en poses dynamiques, finition trailer) appliquée à l'accueil, aux sélections, aux captures et à la vidéo de présentation.
- Différenciateurs marché : 9 circuits au choix avec météo propre, 5 héros à pouvoirs réels, poursuite scénarisée, univers Noël décliné toute l'année, équité (tout déblocable en jouant).

## 2. Plateformes et technique (ChatGPT + Mustapha)

- Unity 6 LTS, C#, URP. Android d'abord, iOS préparé (compilation/signature : Mac + Xcode + compte Apple Developer).
- Portrait, tactile swipe, safe areas, adaptation à tous les formats d'écran Android (testé 720×1280, 1080×1920, 1080×2400 type Redmi) : zéro texte mélangé, déformé ou chevauché.
- 60 FPS garantis sur milieu de gamme, 90/120 FPS sur écrans compatibles (détection du taux d'écran, réglage Auto/60/90/120, qualité adaptative, frame pacing, gameplay indépendant du framerate).
- Architecture modulaire : GameManager, PlayerController, PlayerAnimationController, LaneController, ObstacleSpawner, ObstacleController, ChaserController, CollectibleController, PowerUpManager, ScoreManager, MissionManager, CharacterSelectionManager, UIManager, AudioManager, SaveSystem. ScriptableObjects CharacterData/TrackData.
- Génération procédurale validée : jamais de mur infranchissable, jamais de route vide, combinaisons toujours réalisables (simulation longue distance, 0 rangée impossible).
- Pooling systématique, matériaux partagés/atlas, instancing/fusion statique, culling, LOD, ombres et post-processing adaptatifs, particules budgétées, chargements rapides, aucun freeze.
- Hors-ligne complet, taille installée ≤ 200 Mo.
- Aucun script vide, aucune méthode vide, aucun bouton décoratif, aucune référence manquante, aucune erreur console bloquante.
- Licences d'assets vérifiées et documentées. Unity Personal gratuit tant que revenus + financements ≤ 200 000 USD/12 mois.
- Code poussé sur GitHub : github.com/jobrmustapha-design/frost-run.
- Jamais de fonctionnalité déclarée terminée sans implémentation et test réels. Aucun faux screenshot, aucun gameplay simulé. Blocages signalés immédiatement avec solution alternative.

## 3. Personnages (ChatGPT + refonte Mustapha)

5 héros jouables, aucun supprimé, chacun : identité, modèle, animations, expressions, proportions, vêtements, textures, course naturelle propres. Écran de sélection 3D : visualiser, tourner, sélectionner. Portraits fidèles à chaque héros partout (sélection, boutique, HUD, game over, admin) — jamais un personnage recoloré pour les autres.

| Héros | Titre | Circuit d'origine | Pouvoir | Phrase |
|---|---|---|---|---|
| Niko | Le téméraire | Royaume de glace | Bouclier de glace | « Rien ne peut m'arrêter ! » |
| Santa | Le Père Noël | Village de Noël | Cadeau mystère | — |
| Zia | La rebelle | Métropole néon / Ville futuriste | Aimant magnétique | « Essaie donc de me suivre ! » |
| Kai | L'explorateur | Jungle mystérieuse / tropicale | Grappin à courte distance | « Chaque chemin cache un secret. » |
| Amira | La championne | Désert doré | Accélération traversant les obstacles | « La ligne d'arrivée m'appartient ! » |

- Niko : enfant chibi, parka turquoise à fourrure blanche, écharpe rouge à flocon, bottes rouges (image de référence Mustapha).
- Santa : Père Noël mignon, sympathique, expressif, barbe, yeux, bonnet, costume premium, gants, bottes, silhouette immédiate.
- Zia : cheveux lilas en couettes, lunettes cyan, acrobatique.
- Kai : safari beige, jumelles.
- Amira : rousse, lunettes sur la tête, tenue orange/turquoise, n°7.

Qualité exigée (audit critique) :
- Visages entièrement refaits : plus de visages déformés, inquiétants, artificiels ou générés sans direction artistique. Proportions harmonieuses, beaux yeux, expressions naturelles, vraie personnalité.
- Peaux fluides et jolies : matériau peau lisse, shading doux, pas d'aspect plastique.
- Cheveux/barbes, vêtements/accessoires, mains/chaussures soignés.
- Le dos et la tête du héros — ce que le joueur voit en course — aussi jolis que le visage : cheveux/capuche/écharpe/hotte/sac détaillés, silhouette premium de dos.
- Animations faciales et corporelles naturelles : course, course rapide, saut, atterrissage, roulade, changement de voie, collision, trébuchement, peur, joie, collecte, victoire, capture, poses de présentation, transitions fluides, squash & stretch, follow-through.
- Scène de présentation 3D par personnage : face, profil, dos, gros plan visage, expressions, animation de course. Validation Mustapha avant intégration définitive.
- 3 skins par héros, jauges de caractéristiques, prix de déblocage, déblocage par progression (jamais de pouvoir payant exclusif).

## 4. Poursuite (Mustapha, indispensable)

- Poursuivant original : « Givre », yéti-gobelin voleur de cadeaux, impressionnant, style cartoon, visible et animé, jamais décoratif.
- Apparaît derrière le héros au début, court réellement, suit voie/saut/glissade avec retard.
- Collision/trébuchement : animation, rapprochement, caméra menace, réaction, alerte HUD.
- Erreurs répétées : rapprochement progressif, tension, rage, bond, rugissement.
- Échec continu : capture/arrestation spectaculaire cinématique, puis game over.
- Jeu propre et bonus : le poursuivant recule hors cadre.
- Caméra dynamique critique : FOV, roll, dolly, secousses, aberration chromatique à la vitesse.

## 5. Gameplay (ChatGPT + Mustapha)

- 3 voies gauche/centre/droite, déplacements instantanés, précis, agréables Android/iOS, input buffering, coyote time, saut, roulade sous obstacles, esquive en temps réel.
- Route jamais vide : obstacles dynamiques permanents — trains de Noël (y compris trains arrivant face au joueur, toit courable, rampes), wagons décorés, barrières, caisses cadeaux, bonhommes de neige, sapins tombés, blocs/murs de glace, boules de neige géantes roulantes, trappes/passages dangereux, obstacles suspendus, arches à se baisser.
- Badges d'action lisibles : SAUTE / GLISSE / ESQUIVE / RAMPE.
- Combinaisons, changements rapides, enchaînements de sauts et glissades, passages étroits, choix de chemin, obstacles mobiles télégraphiés, séquences de vitesse, événements aléatoires (tempête de neige, pluie de cadeaux, train doré), parcours variés et imprévisibles mais toujours réalisables.
- Difficulté et vitesse progressives. Impossible de jouer longtemps sans obstacles.
- Collecte : pièces dorées brillantes (or métallique avec reflets, pas orange terne), cadeaux, bonus rares (cadeau doré couronné, étoile filante, anneaux boost).
- Tutoriel intégré, onboarding 90 secondes impeccable, première récompense rapide.

Power-ups, chacun modèle 3D + animation + effet visuel + son + durée + indicateur écran :
aimant magique, bouclier de glace, super saut, fusée de Noël, multiplicateur de score x2, cadeau mystère, invincibilité temporaire, bottes de saut.

## 6. Circuits et environnements (ChatGPT + ordre V2/V3)

Choix libre du circuit avant de commencer, écran de cartes illustrées + prévisualisation 3D, difficulté, récompenses, héros compatibles/recommandés, déblocage par progression, accès immédiat aux circuits autorisés, propriétaire débloque tout. Chaque circuit réellement différent, pas une simple couleur de sol, avec obstacles et défis propres.

1. **Royaume de glace** — montagnes enneigées, palais de glace, lacs gelés, sapins enneigés, aurores boréales, tempête de neige occasionnelle.
2. **Village de Noël** — maisons décorées, marché de Noël, guirlandes lumineuses, cadeaux, trains de Noël, gares décorées.
3. **Forêt enchantée** — forêt verdoyante, arbres géants, champignons lumineux, créatures fantastiques, ambiance mystérieuse.
4. **Désert doré** — dunes, canyons, temples, oasis, tempêtes de sable occasionnelles.
5. **Jungle tropicale** — végétation luxuriante, cascades, ponts suspendus, ruines anciennes, végétation animée.
6. **Ville futuriste** — gratte-ciel, néons, routes futuristes, véhicules, effets lumineux.
7. **Île tropicale** — plages, océan, palmiers, ports, décorations colorées.
8. **Royaume volcanique** — roches volcaniques, lave, fumée, ponts dangereux, effets de chaleur.
9. **Montagnes fantastiques** — sommets, vallées, ponts, grottes, décors monumentaux.

Environnement général : grande ville de Noël, villages enneigés, forêts, montagnes, ponts, tunnels, arches, décorations lumineuses, statues/personnages de neige, profondeur, atmosphère magique, décor animé, défilement fluide, reflets de glace, ombres dynamiques.

## 7. Météo et ambiance (règle absolue)

Météo dépendante du circuit, système indépendant par environnement. **Pas de neige dans tous les circuits** : neige complètement désactivée hors circuits enneigés.

| Circuit | Météo |
|---|---|
| Royaume de glace | Neige |
| Village de Noël | Neige occasionnelle |
| Forêt enchantée | Brume / feuilles |
| Désert doré | Soleil / sable |
| Jungle tropicale | Pluie / humidité |
| Ville futuriste | Pluie / néons |
| Île tropicale | Soleil / pluie tropicale |
| Royaume volcanique | Cendres / fumée |
| Montagnes fantastiques | Brouillard / vent |

Chaque circuit : éclairage, ciel, particules, effets météo, sons d'ambiance, couleurs, effets environnementaux propres. Neige abondante animée multi-tailles uniquement là où elle a sa place. Activation/désactivation de chaque effet depuis l'administration.

## 8. Effets, réactions et voix (Mustapha)

- Effets : neige, traînées lumineuses, collecte de pièces, explosion de cadeaux, collision, éclats de glace, nuages de neige à l'atterrissage, vitesse, flash bonus, caméra, secousses, lumière des objets rares, particules budgétées. Impression dès les premières secondes.
- Réactions visuelles : le beau visage du héros apparaît à l'écran lors d'événements (super pouvoir, combo, record, danger/poursuite proche, victoire), portrait animé expressif sans masquer le gameplay.
- Réactions vocales : effets sonores + textes et voix selon la langue sélectionnée (français/anglais) — « Bravo ! », « Super ! », « Waouh ! », encouragements.
- Personnalisation : prononcer le nom du joueur (« Bravo Mustapha ! »), nom saisi dans le profil, voix synthétisée, repli texte animé, réglages voix/volume, voix adaptées par héros si faisable, synchronisation portrait + voix.
- Audio : musique de Noël dynamique (couche tension pendant la poursuite), course, saut, glissade, collision, collecte, bonus, poursuivant, victoire/défaite, synchronisés, volumes séparés, Audio Mixer.

## 9. Interface premium (ChatGPT + Mustapha)

- Design system : bleu nuit, cyan électrique, violet/magenta, or premium, rouge festif, blanc neige ; panneaux bleu nuit semi-transparents, coins arrondis, bordures cyan, effet verre gelé, boutons dégradé volumineux, bouton JOUER or spectaculaire.
- Police très jolie, typographie premium jeu mobile (titres display, chiffres lisibles), cohérente partout, licence vérifiée.
- Écrans : menu principal (personnage 3D animé, décor vivant), sélection personnages, sélection circuits, boutique (héros/tenues/accessoires/bonus/monnaies), abonnements, missions, statistiques, paramètres, récompenses, fin de partie, tableau de bord OWNER.
- HUD : score, distance, pièces, cadeaux, barre bonus, indicateur de poursuite, pause, lisible sur mobile.
- Game over : capture, score, distance, récompenses, record, étoiles, recommencer, menu, continuer avec récompense.
- Aucun chevauchement, aucune bulle masquant les jauges, boutons bien positionnés, cohérence graphique sur tout le jeu, adaptation écrans Android.
- Logo 3D cartoon premium FROST RUN (lettres glacées enneigées, bonnet, ruban « Endless Adventure »), icône mobile reconnaissable en petite taille (48 px), déclinaisons accueil/menus/chargement/stores.
- Nom : homonymes « Frost Run » existants ; titre store complet « Frost Run: Endless Adventure » ou variante plus sûre « Niko's Frost Run — Endless Adventure » ; décision avant fiches stores, recherche de marque formelle à faire.

## 10. Progression et rétention (ChatGPT + analyse concurrentielle)

- Score, distance, pièces, cadeaux, combo, frôlement, records, missions quotidiennes à paliers (timer de reset, progression, récompenses XP/pièces), objectifs, récompenses.
- Boucle quotidienne : récompense de connexion 7 jours, missions du jour, coffre temporisé, événement rotatif court.
- Collection : héros, skins, accessoires/traîneaux, titres ; machine à cadeaux équitable ; tout déblocable en jouant.
- Événement saisonnier mensuel, calendrier 12 mois (Noël, Nouvel An lunaire, Pâques, été tropical, Halloween volcanique…).
- Améliorations de bonus, déblocages personnages/circuits, difficulté/vitesse/combinaisons progressives.
- Classements et défi du jour partagé (étape sociale), tournoi asynchrone/fantômes en différenciation ultérieure.
- Analytics dès le jour 1 : rétention J1/J7, ARPDAU, visionnage récompensées, conversion pass (architecture d'événements, backend à brancher).
- Contenu TikTok/Shorts dès le lancement (clips poursuite/capture) via l'infrastructure AI Made Practical.

## 11. Monétisation et abonnements (analyse concurrentielle + Mustapha)

Modèle hybride équitable, jamais agressif, aucun pouvoir payant exclusif, pubs volontaires :
- Gratuit : jeu complet, pubs récompensées volontaires (revive, x2, relance cadeau), interstitiels très limités.
- Suppression des pubs : 4,99 $ (achat unique).
- Pass de saison 30 jours : 5,99 $ (piste gratuite + premium).
- Abonnement « Club Frost » : 3,49 $/mois, 24,99 $/an (sans interstitiels, cadeau quotidien, x2 pièces, skin mensuel, accès anticipé événements).
- Pack de démarrage : 1,99 $ ; skins 2,99–6,99 $ ; aucun article > 19,99 $ au lancement.
- Prix configurables depuis l'administration, ajustés par pays via les stores.

## 12. Administration propriétaire — OWNER (priorité absolue)

Tableau de bord administrateur séparé de l'interface joueur, tous accès gestion/configuration/tests :
- **Utilisateurs** : inscrits, recherche, profils, statistiques, progressions, achats/abonnements, suspension, rôles/autorisations.
- **Personnages** : débloquer tous, caractéristiques/prix/pouvoirs, activer/désactiver, tester skins/animations.
- **Circuits** : débloquer tous, difficulté, récompenses, activer/désactiver, météo, effets, tester environnements, paramètres de génération.
- **Économie** : pièces/cadeaux distribués, récompenses/prix/offres, achats/revenus (rapports des systèmes de paiement).
- **Abonnements** : formules, tarifs via configurations stores, avantages, test de chaque abonnement, simulation nouveau/renouvellement/annulation/expiration/période de grâce/restauration/remboursement, vérification des droits Premium, historique d'événements.
- **Mode propriétaire/tests** : compte OWNER sécurisé, accès tous circuits/personnages/skins/missions/outils/statistiques/gestion ; MODE TEST OWNER premium sans paiement réel ; environnements test Google Play Billing et Apple StoreKit Sandbox ; simulations isolées des vrais achats ; jamais de transaction de production falsifiée ; accès OWNER vérifié côté serveur (pas seulement un bouton local) ; journal d'audit de toutes les opérations administratives.
- Transparence d'état : pas encore de backend ni de comptes stores ; livrer dashboard + mode owner local sécurisé, aucun secret dans le dépôt GitHub, couche d'abstraction prête pour le backend, simulations clairement étiquetées TEST, documenter ce qui exige serveur/stores.

## 13. Organisation et qualité

- Équipe très avancée d'experts : directeur de production, DA 3D personnages, environnement/circuits, météo/ambiance, gameplay/animations, UI/UX, audio, admin OWNER/abonnements, performance, QA indépendante qui vérifie le travail des autres sans accepter les affirmations.
- Chaque équipe : fichiers modifiés, fonctionnalités réalisées, captures, résultats de tests, problèmes, restant. Intégration coordonnée, pas de modifications simultanées conflictuelles.
- Tests obligatoires : 5 personnages, visages en gros plan, animations, 9 circuits, choix du circuit, absence de neige hors circuits enneigés, obstacles propres à chaque circuit, collisions, poursuivant/capture, bonus, abonnements, privilèges OWNER, interfaces à plusieurs formats, performances Android, sauvegardes, déplacements tactiles, changements d'environnement.
- Distinguer clairement : compilation / test automatisé / fonctionnel / appareil réel. Test sur le Redmi de Mustapha.
- Livrables réguliers : captures réelles Unity, vidéo réelle de gameplay, arborescence, scripts C#, fonctionnalités terminées/testées, erreurs, APK installable, rapport, blocages signalés immédiatement.
- Aucune dépense sans l'accord explicite de Mustapha. Secrets uniquement par saisie sécurisée, jamais dans le chat.

## 14. Production semaine prochaine — checklist

Côté équipe : build release, fiches stores FR/EN, captures cinématographiques, politique de confidentialité, classification d'âge, checklist documentée, décision de nom préparée.
Côté Mustapha : comptes Google Play et Apple Developer, keystore de production, validation des visages et du nom, test fermé Play (12 testeurs / 14 jours si compte personnel), accord explicite avant toute dépense.

## 15. Critères de validation V3

1. 5 personnages aux visages approuvés par Mustapha, peaux fluides, dos/tête soignés, portraits fidèles.
2. 9 circuits sélectionnables, 9 identités environnementales distinctes, obstacles propres.
3. Météo propre à chaque circuit, aucune neige indésirable.
4. Gameplay complet : poursuite/capture, obstacles denses, power-ups, événements, réactions visage + voix personnalisée FR/EN.
5. Dashboard OWNER et abonnements testables en simulation isolée.
6. Interface professionnelle, police premium, pièces dorées, zéro texte mélangé à tous formats.
7. 60 FPS milieu de gamme, 90/120 FPS appareils compatibles, performance mesurée.
8. Android installable testé, iOS préparé, code poussé sur GitHub, tests documentés, restant indiqué clairement.
9. Aucun point validé sans preuve.
