# ELARUSH — Intégrité Premium & préparation billing (audit 5.0.0)

## État réel, sans embellissement

- **Aucun billing réel n'est branché** : pas de compte Google Play/App Store,
  pas de SDK Play Billing/StoreKit, pas de backend, pas de vérification
  serveur de reçus. Les seuls droits existants sont la **simulation TEST**
  locale (Club 3,49 €/mois, Season Pass 5,99 €/30 j, Lifetime 19,99 € —
  prix catalogue, aucun débit).
- La simulation TEST n'existe qu'en **DEV/STAGING**, jamais en PRODUCTION :
  gate dans `LocalSimulatedSubscriptionService` lui-même (pas seulement
  l'UI), état TEST restauré en PRODUCTION révoqué, mode TEST/déblocages
  forcés/surcharges OWNER inertes en PRODUCTION (`EnvironmentConfig`,
  `AdminStore`).

## Ce qui a été durci (agent 2)

Avant : `owner_admin.json` sans checksum, état d'abonnement restauré
accepté tel quel — éditer `PlanId=5, Status=2` donnait Lifetime +
Elaphe/Arsalan + VIP Paris/New York, y compris en production ;
`save.json` protégé par un SHA-256 recalculable ; `meta.json` sans
checksum (RemoveAds/Starter simulés forgeables) ; auto-renouvellement
local en boucle infinie ; grâce simulée applicable au Lifetime.

Maintenant :

1. **Tag HMAC-SHA256** sur tout état donnant des droits
   (`EntitlementIntegrity`), clé dérivée par **PBKDF2 (50 000 itérations)**
   d'un secret d'installation aléatoire de 32 octets lié à
   `Application.identifier + SystemInfo.deviceUniqueIdentifier`
   (`DeviceEntitlementKeyProvider`, secret dans le dossier privé de
   l'app, jamais dans Git).
2. **Enveloppes signées** pour `owner_admin.json` et `meta.json`,
   checksum `hmac1:` pour `save.json`. Copie inter-appareils, champ
   modifié, Lifetime inventé, source « google-play » dans le service de
   simulation, durée forgée, essai trop long, Pass auto-renouvelable :
   **rejet + révocation + reverrouillage** (réconciliation des clés
   unlock, mythiques/VIP lus en direct donc coupés immédiatement).
3. **Migration unique** des anciens fichiers non signés (première mise à
   jour seulement, marqueur = secret d'installation pas encore créé) :
   PIN/progression conservés, privilèges non signés retirés, rescellement
   HMAC immédiat. Ensuite, tout fichier non signé est un downgrade rejeté.
   Fichier admin présent mais non vérifiable : **quarantaine** (aucun
   privilège, PIN verrouillé ; récupération = effacer les données de l'app).
4. **Horloge** : recul > 1 jour par rapport à la dernière écriture
   scellée = expiration Club/Pass ; rattrapage d'auto-renouvellement
   borné à 2 périodes (plus de Club éternel hors-ligne) ; grâce refusée
   sur achat unique (Pass/Lifetime).
5. **Structure billing réel** (`BillingReceiptValidation.cs`) :
   `IStoreBillingProvider`, `StoreReceipt`, `IServerReceiptVerifier`,
   `GooglePlayReceiptValidator` (contrôles structurels client : produit
   attendu, purchaseToken, order id `GPA.`, dates, cohérence
   Lifetime/Pass). Sans backend configuré, le résultat est
   `VerificationRequired` — **jamais** `Valid` sur la seule foi du client.

## Limite franche du niveau actuel

Le HMAC ferme l'édition naïve du JSON, le partage de sauvegarde et la
copie inter-appareils. Il ne résiste **pas** à un attaquant root qui lit
le dossier privé (secret inclus) ou patche le binaire : aucun secret
client ne le peut. Niveau réel : **protection locale renforcée, pas une
protection de droits payants**. Durcissements suivants, par ordre :
Android Keystore (clé non exportable, plugin natif), puis surtout
**vérification serveur**.

## Branchement Google Play réel (à faire, aucun compte créé ici)

1. Play Console : produits `elarush_club_monthly` (abonnement, base plan
   mensuel + offre d'essai 7 j), `elarush_season_pass_30d`,
   `elarush_premium_lifetime` (produits one-time) ; testeurs licence.
2. SDK Play Billing (Unity IAP ou natif) : `queryProductDetails`,
   `launchBillingFlow`, **acknowledge** sous 3 jours, consume du Pass
   seulement après octroi confirmé.
3. Backend : réception du `purchaseToken`, vérification via Google Play
   Developer API (`purchases.subscriptionsv2.get` / `products.get`),
   stockage de l'entitlement, **RTDN** (renouvellement, grâce, hold,
   annulation, remboursement, révocation). La clé de service Google ne
   vit que sur le serveur.
4. Client : relire l'entitlement serveur au lancement/retour au premier
   plan ; cache local scellé HMAC uniquement en hors-ligne borné ;
   restauration = `queryPurchases` + re-vérification serveur.
5. iOS ensuite : StoreKit 2 + App Store Server API/notifications V2,
   même principe (le stub refuse proprement en attendant).
