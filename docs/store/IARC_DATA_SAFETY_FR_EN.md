# Google Play — IARC + Data Safety : réponses prêtes à saisir

État réel au 13 décembre 2026 : jeu hors-ligne, aucun compte, aucun
backend, aucune publicité réelle, aucun achat réel branché. Les
boutiques/abonnements/radio payante visibles dans le build de test sont
des simulations étiquetées TEST. **Avant soumission**, choisir :
lancement gratuit sans achats/pubs (retirer/masquer les simulations)
ou branchement réel Google Play Billing + pubs. Les réponses ci-dessous
distinguent les deux cas ; ne saisir que le cas vrai au jour J.

## IARC (questionnaire de classification)

| Question type | Réponse honnête |
|---|---|
| Violence | Violence cartoon très légère : poursuite, trébuchements, obstacles, capture par le Givre. Aucun sang, aucune arme réaliste, aucun cadavre. |
| Peur / horreur | Non. Antagoniste fantastique familial. |
| Sexe / nudité | Non. |
| Langage grossier | Non. |
| Drogues / alcool / tabac | Non. |
| Jeux d'argent | Non. Aucun hasard payant, aucun loot box achetable. Le cadeau mystère est un power-up de course gratuit. |
| Achats intégrés | Cas A lancement gratuit : Non. Cas B billing branché : Oui, achats cosmétiques/confort + abonnement Club Frost ; déclarer aussi les stations radio payantes si vendues. |
| Publicités | Cas A : Non. Cas B pubs récompensées : Oui, volontaires uniquement ; déclarer le SDK et le consentement. |
| Interaction utilisateurs | Non : pas de chat, pas de multijoueur, pas de contenu généré par les utilisateurs, pas de partage de localisation. |
| Partage de données personnelles | Non dans l'état actuel. |
| Localisation | Non collectée, non partagée. |
| Contenu généré / IA | Personnages/décors/musiques procéduraux intégrés au jeu ; aucune génération en ligne, aucun contenu utilisateur. Répondre selon la formulation exacte du questionnaire au jour J. |

La classification finale est décidée par IARC/Google, pas par l'équipe.

## Data Safety (Sécurité des données)

### État actuel / lancement gratuit sans SDK tiers

- **Collecte de données : Non.** Aucune donnée utilisateur collectée
  ni transmise hors de l'appareil.
- **Partage de données : Non.**
- Données stockées localement uniquement : progression, records,
  réglages, calendrier quotidien, station radio, prénom optionnel pour
  la voix locale. Elles ne quittent pas l'appareil et sont supprimées
  à la désinstallation.
- Journal gameplay local optionnel/désactivable : stocké sur l'appareil,
  non transmis ; ne pas le déclarer comme collecte tant qu'il ne sort
  pas de l'appareil. Revérifier le code final avant saisie.
- Chiffrement en transit : sans objet (aucune transmission).
- Suppression des données : désinstallation ; pas de compte à supprimer.
- Public cible : familial ; ne pas cibler spécifiquement les enfants
  sans respecter les règles Families de Google Play.

### Si billing / pubs / analytics sont branchés avant soumission

Mettre à jour Data Safety + politique de confidentialité **avant**
activation : identifiants publicitaires/appareil selon SDK, données
d'achat traitées par Google Play, consentement RGPD, finalités
(publicité, analytics, fonctionnalité), partage avec fournisseurs SDK,
chiffrement en transit et mécanismes de suppression/opt-out.

## Permissions Android à revérifier sur l'AAB final

Vérifier le manifeste fusionné de l'AAB/APK final (aapt2/bundletool) et
aligner cette page : ne déclarer que les permissions réellement
présentes. L'ancien APK 1.2.0 déclarait INTERNET ; si le build final la
conserve sans usage réseau, envisager de la retirer ou l'expliquer.
La synthèse vocale utilise le moteur TTS du téléphone ; aucun
enregistrement micro n'est requis par le jeu.
