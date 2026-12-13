# Keystore production + Play App Signing — procédure Mustapha

Aucun keystore de production n'est créé par l'équipe et aucun mot de
passe ne doit passer par le chat ou git. L'APK livré pour test est
signé en debug ; il ne doit pas être envoyé tel quel en production.

## À faire par Mustapha (ou en sa présence)

1. Créer le compte Google Play Developer (25 $ une fois, seulement sur
   accord explicite), vérifier identité/paiement/taxes demandés.
2. Créer l'application avec le nom final décidé et le package final.
   Package actuel : `com.aimadepractical.perenoeldash` — définitif
   après première publication.
3. Activer **Play App Signing** dès le premier envoi : Google détient
   la clé de signature finale ; Mustapha conserve la clé d'envoi
   (upload key), récupérable en cas de perte via Google.
4. Générer la clé d'envoi localement, par exemple avec le JDK :
   `keytool -genkeypair -v -keystore frost-run-upload.jks -alias frost-run-upload -keyalg RSA -keysize 2048 -validity 10000`
   Choisir les mots de passe hors chat, ne jamais committer le fichier
   `.jks`/`.keystore` (déjà gitignorés) ni les mots de passe.
5. Sauvegarder en double : coffre de mots de passe + copie hors machine.
   Perdre la clé d'envoi sans Play App Signing = mises à jour bloquées.
6. Fournir à l'équipe uniquement le chemin local du keystore et l'alias
   au moment du build AAB release, ou signer l'AAB sur sa machine.
   L'équipe produit l'AAB non signé/debug-documenté ; la signature
   production reste sous contrôle de Mustapha.
7. Envoyer l'AAB signé en piste interne, tester l'installation depuis
   Play, puis test fermé si requis (compte personnel récent : 12
   testeurs opt-in pendant 14 jours continus avant production).

## Checklist avant envoi

- Nom final, prix Club annuel et monétisation réelle/gratuite décidés.
- Simulations TEST retirées/masquées si lancement gratuit, ou billing
  réel branché/testé si achats annoncés.
- Fiches FR/EN, captures finales sans TEST/OWNER, icône 512, feature
  graphic 1024×500, URL publique de confidentialité.
- IARC + Data Safety alignés sur le manifeste/SDK réels de l'AAB.
- Validation téléphone Mustapha : visages, fluidité, voix, difficulté.
