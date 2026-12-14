# FROST RUN V4 — Agent 2/6 UI/UX

Date : 14 décembre 2026 · Base : 3.1.1 · Statut : **IMPLÉMENTÉ + compilation vérifiée, NON validé par Mustapha, captures appareil à faire par la QA**

Périmètre respecté : `Assets/_Project/Scripts/UI/*`, badge dans `Admin/OwnerDashboard.cs`, ce rapport. Aucun autre fichier touché, aucun commit, dépense 0.

## Fichiers modifiés

| Fichier | Changement |
|---|---|
| `UI/UIManager.cs` | Navigation 8 sections, Profil + Mon abonnement (superpositions défilantes), accès rapide profil/Club, retour partout, fin de course + CONTINUER préservé, scaler petits écrans |
| `UI/UiFactory.cs` | `ScrollView`/`ScrollViewBetween` (inertie, rebond, barre fine), `TextInputAt` (pseudo), `UiPop` rejouable, `PopIn` préserve l'échelle responsive |
| `UI/CircuitSelectionManager.cs` | Badges choisi/aperçu 3D/verrouillé, condition chiffrée sur carte, progression de déblocage, description sans chevauchement, animation de changement, garde « circuit chargé = circuit focalisé » |
| `UI/Localization.cs` | +70 clés FR et EN (parité vérifiée : 324/324, aucun doublon) |
| `Admin/OwnerDashboard.cs` | Badge MODE TEST : position dédiée Profil/Abonnement, scaler aligné sur l'UI joueur (petits écrans) |

API publique ajoutée (QA/automatisation) : `UIManager.ShowProfile()`, `UIManager.ShowSubscription()`, `UIManager.IsOverlayOpen`.

## 1. Refonte UI premium responsive

- Boutons animés existants conservés (`UiButtonFx` pression/rebond), cartes en cascade (`UiEntrance`), transitions d'écran `SlideIn`, pop au changement de circuit.
- Icônes de navigation uniformes : même taille (48), même graisse, libellés courts auto-fit une ligne.
- **Petits écrans** : le CanvasScaler passe en match adaptatif — écran plus haut que 16:9 → match width (hauteur canvas 1920→2400), écran plus large/court (pliable, tablette, multi-fenêtre) → match height (largeur canvas grandit). Le canvas fait donc **toujours au moins 1080×1920 unités** : aucun élément ancré haut/bas ne se recouvre sur petit écran. Même règle sur le canvas OWNER (badge aligné).
- Safe areas : tout reste sous `UiSafeArea`, y compris les nouveaux écrans.
- **Défilement fluide** : nouveau `ScrollRect` vertical (inertie, élasticité 0,08, décélération 0,135, barre dorée fine toujours visible, `RectMask2D`) utilisé par Profil et Mon abonnement, viewport borné entre en-tête et navigation à toutes les hauteurs.
- Textes : zones réservées disjointes revues sur les nouveaux écrans et le détail circuit (la méta 3 lignes avec record débordait sur la condition de déblocage : corrigé).

## 2. Sélection circuits corrigée

- Sélection identifiée **sans recouvrir la liste** : contour doré + badge ✓ sur la carte choisie, contour cyan + badge « APERÇU 3D » sur la carte focalisée non choisie, badge d'état toujours visible dans le détail (CIRCUIT CHOISI vert / APERÇU 3D cyan / VERROUILLÉ corail).
- Description visible : tagline, difficulté, récompenses, météo, héros recommandé, record, signature — zones disjointes vérifiées.
- **JOUER toujours accessible** : bouton fixe au-dessus de la navigation, jamais recouvert par la grille (bas de grille à 581 en 1080×1920, badge TEST 380–436, JOUER 234–366, nav 10–154).
- Verrouillés avec conditions : condition chiffrée **sur la carte** (« ★ 280 ou 1 800 m ») + détail avec progression du joueur (« Toi : X ★ cumulées · record Y m », données `SaveManager` réelles). Tap JOUER verrouillé = secousse + toast condition.
- Aperçu 3D : inchangé et renforcé visuellement (badge APERÇU 3D) — décor + atmosphère du circuit focalisé derrière l'écran, restauration du circuit choisi à la sortie.
- Animation de changement : pop élastique de la carte focalisée + du panneau détail, échelle responsive préservée.
- Circuit chargé correct : `TrySelect` vérifié avant lancement ; si la sélection échoue (droit expiré entre affichage et tap), toast condition et **aucun lancement sur l'ancien circuit en silence**.

## 3. Navigation 8 sections

Barre basse 8 sections sur Accueil, Circuits, Boutique, Missions/Statistiques, Profil, Mon abonnement, Réglages : **Accueil · Héros · Circuits · Boutique · Missions · Stats · Profil · Réglages** (items de 124 unités, badge missions réclamables conservé, pastille active suit l'onglet Missions/Stats). La sélection héros garde ses boutons d'action en bas (retour d'en-tête + retour système).

- **Accès rapide profil** : pastille avatar + pseudo en haut de l'accueil (x 760–950, disjointe des monnaies et des réglages) + section Profil dans la barre. Le bouton aide « ? » de l'accueil est remplacé par cette pastille ; l'aide reste dans Réglages > Rejouer le tutoriel.
- **Accès rapide Club** : pastille Club de l'accueil → Mon abonnement (avant : onglet boutique), bouton « VOIR MON ABONNEMENT » dans le statut Club de la boutique et dans le profil, options Club/Pass des propositions commerciales → Mon abonnement en superposition (l'écran dessous est préservé).
- **Retour fonctionnel partout** : retour système et boutons retour sur toutes les sections, aide, réglages (pile de retour, y compris depuis la pause), modales (fermer, jamais acheter), Profil/Abonnement (fermer la superposition), fin de course (accueil explicite). Réglages ouverts depuis la pause : barre de sections masquée (pas d'échappatoire sans abandon propre) ; quitter une pause par la navigation = abandon propre (`QuitToHome`).

## 4. Profil et Mon abonnement

Superpositions défilantes par-dessus l'écran courant : le `GameState` du GameManager ne change pas (pas d'entrée Profil dans Core, hors périmètre), fermer revient exactement à l'écran dessous — sélection héros/circuit et fin de course préservées. Coin haut-droit réservé au badge MODE TEST OWNER.

**Profil** (contenu défilant ≈ 3 360 unités, viewport 1 500 en 1920) :
- Avatar (héros débloqués uniquement, verrouillé = toast explicite), pseudo modifiable (champ de saisie, validation 3–16 caractères lettres/chiffres/espace/-/_ , enregistrement local), niveau + jauge XP, héros/circuit sélectionnés, badge Club (TEST si simulation).
- Niveau/XP **calculés depuis les stats réelles** (courses×50 + distance/10 + cadeaux×5 + étoiles×2 + missions réclamées×100), formule affichée dans l'écran.
- Statistiques réelles : record score/distance, courses, distance totale, cadeaux, étoiles, héros, circuits débloqués.
- 9 succès calculés depuis les stats réelles avec progression et jauge.
- Résumé abonnement + accès Mon abonnement.

**Mon abonnement** (contenu défilant ≈ 2 914 unités) :
- Offre actuelle, statut complet (essai/actif/annulé/grâce/suspendu/expiré/remboursé/révoqué), dates de début et de fin/renouvellement, renouvellement automatique oui/non, source.
- Avantages inclus, 3 formules avec activation/essai (flux TEST confirmé existant), restaurer, annuler le renouvellement, **conditions toujours visibles** (pas de bouton décoratif).
- **Simulation TEST étiquetée partout** tant que le billing store n'est pas branché : source, statuts, boutons, badge profil, badge OWNER. Aucun paiement réel, aucun droit présenté comme réel.

## 5. Fin de course + CONTINUER

- Écran existant conservé et complété : distance, score, cadeaux, étoiles, record, note, missions — plus **héros + circuit de la course affichés** sur la carte (sélection préservée visible).
- CONTINUER solde suffisant : confirmation avec options **payer en étoiles / pub volontaire +25 / Club-Mon abonnement / annuler**. Aucun débit en 1 tap.
- Solde insuffisant : fenêtre solutions existante complétée — échange cadeaux→étoiles confirmé, pub volontaire, Club/Pass en superposition, gagner gratuitement (missions), retour.
- **Sélection et état préservés** : Mon abonnement s'ouvre en superposition (état GameOver intact, CONTINUER fonctionne au retour) ; détour boutique/missions/circuits = pastille « ↩ Retour à la fin de course » au-dessus de la navigation + retour système, avec **restauration de l'état GameManager GameOver** (avant : `ContinueWithStars` refusait en silence après un détour boutique, l'état restant Shop).

## Preuves

- **Compilation complète** : Roslyn embarqué Unity 6000.3.30f1 contre les stubs `tools/validation`, 96 sources, **exit 0**. Avertissements restants préexistants (`_continueUsed` inutilisé, stubs AdMob). `tools/validation/validate.sh` non utilisé tel quel (pas de `dotnet` système ; équivalent exécuté hors repo, sortie dans `/tmp`).
- **Vérification arithmétique des zones** (script de contrôle, 1920 et 2400) : grille circuits/badge/JOUER/nav, titre profil/badge OWNER/scroll/nav, boutons fin de course, pastille profil accueil, 8 items de navigation dans la barre — **0 chevauchement, 0 échec**. Petit écran 4:3 → canvas 1440×1920 garanti.
- **Localisation** : parité FR/EN 324/324 clés, aucun doublon, aucune clé utilisée absente (hors exemple en commentaire).
- Périmètre : `git diff --stat` limité aux 5 fichiers ci-dessus + ce rapport.

## Limites et demandes d'intégration

1. **Aucune capture ni test appareil** dans cette livraison (agents parallèles sur le même arbre, pas d'ouverture du projet Unity) : QA à faire en 720×1280, 1080×1920, 1080×2400 + un format court (pliable/tablette) — profil, abonnement, navigation 8, circuits verrouillés, CONTINUER après détour boutique.
2. Pseudo/avatar persistés en **PlayerPrefs local** (`pnd_player_name`, `pnd_avatar_hero`) faute de champ `SaveData` (hors périmètre) : à migrer dans la sauvegarde quand l'agent sauvegarde ajoutera les champs, sinon ils ne suivent pas une restauration de sauvegarde.
3. Niveau/XP et succès sont **dérivés des stats** (pas de système XP/succès dans Core) : si un vrai système arrive, brancher l'affichage dessus et retirer la formule.
4. Billing réel non branché : tout abonnement reste une simulation TEST étiquetée ; prix indicatifs. Restaurer/annuler agissent sur la simulation locale uniquement.
5. Boutique/missions/réglages/aide restent des écrans fixes (ils tiennent dans le canvas ≥1080×1920 garanti par le nouveau scaler) ; seul Profil/Abonnement défile. Si le contenu boutique grandit, appliquer `UiFactory.ScrollViewBetween`.
6. Changements de destination à connaître pour la QA : pastille Club accueil et options Club/Pass → Mon abonnement (l'onglet Club boutique reste accessible dans la boutique) ; bouton aide accueil remplacé par la pastille profil.
7. Version affichée dans Réglages désormais dynamique (`Application.version`), plus de chaîne figée « v3.1.0 ».
