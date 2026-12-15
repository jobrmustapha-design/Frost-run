# Google Play — IARC + Data Safety : réponses prêtes à saisir

État réel 5.0.0 au 15 décembre 2026 (audit 5.0.1) : aucun compte, aucun backend,
aucun achat réel branché (boutiques/abonnements/radio payante =
simulations étiquetées TEST), **publicité récompensée volontaire
AdMob branchée** (SDK Google Mobile Ads 11.7.0 + UMP, classification
G, aucun interstitiel). App AdMob non publiée : examen app + profil
paiement après publication Play. **Avant soumission**, choisir pour
les achats : lancement sans achats réels (retirer/masquer les
simulations) ou branchement Google Play Billing. Pour les pubs, le
cas vrai est « Oui, récompensées volontaires ».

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
| Publicités | **Oui** : pubs récompensées volontaires uniquement (AdMob, classification G, aucun interstitiel) ; déclarer le SDK et le consentement UMP. |
| Interaction utilisateurs | Non : pas de chat, pas de multijoueur, pas de contenu généré par les utilisateurs, pas de partage de localisation. |
| Partage de données personnelles | Le jeu ne collecte rien ; le SDK AdMob peut traiter des identifiants publicitaires/techniques selon consentement (voir Data Safety). |
| Localisation | Non collectée, non partagée. |
| Contenu généré / IA | Personnages/décors/musiques procéduraux intégrés au jeu ; aucune génération en ligne, aucun contenu utilisateur. Répondre selon la formulation exacte du questionnaire au jour J. |

La classification finale est décidée par IARC/Google, pas par l'équipe.

## Data Safety (Sécurité des données)

### État actuel 5.0.0 (AdMob branché, pas de billing)

- **Collecte par le jeu : Non.** Aucune donnée utilisateur collectée
  par ELARUSH ni transmise à un serveur de l'éditeur.
- **SDK tiers AdMob : Oui, à déclarer.** Le SDK Google Mobile Ads peut
  collecter/partager, selon consentement UMP : identifiant
  publicitaire et identifiants d'appareil, adresse IP (localisation
  approximative), interactions avec les pubs, diagnostics — finalité
  publicité/mesure. Suivre la documentation Data Safety de Google
  Mobile Ads au jour de la saisie et ne déclarer que ce que le SDK
  intégré fait réellement.
- Consentement UMP avant demande de pub ; sans consentement permettant
  les pubs, aucune vraie pub demandée (repli simulation TEST locale).
- Chiffrement en transit : oui pour les échanges du SDK (HTTPS).
- Données stockées localement uniquement : progression, records,
  réglages, calendrier quotidien, station radio, pseudo choisi par le
  joueur dans son profil (local uniquement, jamais transmis). Aucune
  voix/TTS (retirés en 3.1). Elles ne quittent pas l'appareil et sont supprimées
  à la désinstallation.
- Journal gameplay local optionnel/désactivable : stocké sur l'appareil,
  non transmis ; ne pas le déclarer comme collecte tant qu'il ne sort
  pas de l'appareil. Revérifier le code final avant saisie.
- Suppression des données : désinstallation ; pas de compte à supprimer.
- Public cible : familial ; ne pas cibler spécifiquement les enfants
  sans respecter les règles Families de Google Play.

### Si billing / analytics sont branchés avant soumission

Mettre à jour Data Safety + politique de confidentialité **avant**
activation : données d'achat traitées par Google Play, finalités
(analytics, fonctionnalité), partage avec fournisseurs SDK et
mécanismes de suppression/opt-out.

## Permissions Android à revérifier sur l'AAB final

Vérifier le manifeste fusionné de l'AAB/APK final (aapt2/bundletool) et
aligner cette page : ne déclarer que les permissions réellement
présentes. INTERNET est requise par AdMob/UMP ; le SDK peut ajouter
AD_ID / ACCESS_NETWORK_STATE — les déclarer telles quelles.
Aucun enregistrement micro n'est requis par le jeu, et le jeu
n'utilise aucune synthèse vocale.
