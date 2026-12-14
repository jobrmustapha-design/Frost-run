# FROST RUN — Voix : SUPPRIMÉES (état réel, revérifié V4 le 2026-12-14)

**Décision de Mustapha (2026-12-13, remplace la demande précédente)** :
toutes les voix de félicitation sont supprimées. Plus aucun « Bravo »,
« Bien joué », « Super », « Waouh », plus de TTS prononçant le prénom
(« Bravo Mustapha »), plus de voix par héros. Ce document décrit l'état
réel après suppression — il ne décrit plus une fonctionnalité.

## Ce qui a été supprimé

| Élément | État |
|---|---|
| `Assets/_Project/Scripts/Services/VoiceReactions.cs` (service auto-bootstrapé : écoute gameplay, pilule de texte animé, bouton « 🎙 Voix » + modale prénom/on-off/volume/test, capture `-voice-capture`) | **supprimé** (+ `.meta`) |
| `Assets/_Project/Scripts/Services/VoicePhraseBank.cs` (banque de phrases FR/EN, prénom, profils pitch/débit par héros, arbitrage `VoiceGate`) | **supprimé** (+ `.meta`) |
| `Assets/_Project/Scripts/Services/NativeTts.cs` (pont Android `TextToSpeech` / iOS) | **supprimé** (+ `.meta`) |
| `Assets/Plugins/iOS/FrostRunTts.mm` (pont iOS `AVSpeechSynthesizer`) | **supprimé** (+ `.meta`, dossier `Plugins/iOS` retiré) |
| Réglages voix : bouton/modale « 🎙 Voix » (prénom, on/off, volume, test), slider « Voix/Voice » dans le menu Radio | **supprimés** |
| Champs de sauvegarde `PlayerName`, `VoiceEnabled`, `VoiceVolume` (`SaveManager.SaveData` + sanitize) | **supprimés** — les vieilles sauvegardes restent lisibles : `JsonUtility` ignore les clés inconnues, elles disparaissent à la prochaine écriture |
| Phrases héros affichées en bulle (`CharacterManager.Speak` : signature à la sélection/départ, collecte, frôlement, crash, victoire, cadeau mystère) | **supprimées** (émissions + méthodes `Speak`/`PhraseFor`/`SignaturePhrase` + cooldown) |
| Phrase signature dans la bulle de `HeroReactionHud` | **supprimée** (voir « Conservé ») |
| Descripteurs morts `CharacterDefinition.VoiceFr/VoiceEn` (aucun lecteur) | **supprimés** |
| Mode capture `-voice-capture` (référence morte dans `MetaHub`) | **supprimé** |
| `tools/logic-tests/VoiceTests.cs` + branchements `Program.cs`/`.csproj` | **supprimés** |
| Mentions prénom/TTS dans `docs/store/PRIVACY_POLICY_FR_EN.md` et `docs/store/IARC_DATA_SAFETY_FR_EN.md` | **retirées** (devenues fausses) |

Documents historiques **non** réécrits (ils décrivent leur époque) :
`docs/CAHIER_DES_CHARGES_V3.md`, `docs/RAPPORT_V4_3.0.0.md`, captures
`docs/playtest/voice/`.

## Ce qui est conservé (inchangé)

- **Effets sonores** (`AudioManager`) : sauts, glissades, roulades,
  changements de voie, atterrissages, collisions/trébuchements,
  collectes (cadeau/étoile/pièce), pouvoirs, bonus, combo, compte à
  rebours, mission, bouclier brisé, frôlement, ambiances et obstacles,
  Givre (grognement, rugissement, souffle, pas, alerte, capture),
  victoire/défaite — fichiers `Resources/Audio/*.wav` + sons synthétisés.
- **Musique de fond** (`music.mp3` + couche de tension, ducking sur
  crash/capture) et **radio V4** : 11 stations (`RadioCatalog`, une par
  ambiance hiver/synthwave/tropical/rock/chill/funk/electronic/EDM/
  ambient/futuriste/épique, toutes synthétisées par code, aucun morceau
  tiers), 5 gratuites, 6 déblocables (Club/achat ; aperçu premium 12 s,
  1 seul par station et par session, non répétable en boucle). Lecteur :
  play/pause, précédent/suivant, favoris, historique, filtre ambiance.
- **Volumes réglables séparés** : Musique et Effets, persistés
  (`MusicVolume`/`SfxVolume`), sliders dans le menu Radio. Il n'y a plus
  de volume voix.
- **Portraits de réaction visuels** (`HeroReactionHud`) : visage expressif
  du héros (joie/détermination/peur), anneau coloré, étincelles, pop
  élastique — **sans voix et sans phrase de félicitation**. La bulle ne
  garde que le libellé d'événement factuel (SUPER POUVOIR !, COMBO x3 !,
  NOUVEAU RECORD !, DANGER !, VICTOIRE !).
- **Annonces HUD factuelles** via `GameManager.EmitPhrase`/`ShowPhrase` :
  tutoriel, événements (tempête, pluie de cadeaux, train doré…), nom du
  pouvoir ramassé, alertes (vent, Givre proche, hoverboard). Ce canal
  n'a jamais parlé : affichage texte seul, conservé.
- Textes de fiche héros (personnalité, signature affichée en sélection,
  `PhrasesFr/PhrasesEn` du catalogue) : données de présentation, plus
  jamais émises en course ni prononcées.

## Vérification (2026-12-13, revérifiée V4 le 2026-12-14 par l'agent 4/6, sans lancer Unity)

```bash
grep -Rn -i -E "voice|tts|bravo|waouh|bien joué|texttospeech|avspeech" \
  Assets --include="*.cs" --include="*.mm" --include="*.json"
# → uniquement des commentaires documentant la suppression
#   (HeroReactionHud.cs) et le contrôle d'absence de types voix/TTS
#   de Qa31Director.cs (Type.GetType(...) == null) ; aucun appel TTS,
#   aucun type VoiceReactions/NativeTts/VoicePhraseBank.

grep -Rn -i -E "playername|voiceenabled|voicevolume|voice-capture" \
  Assets tools/logic-tests --include="*.cs" --include="*.csproj" --include="*.json"
# → aucun résultat.
```

Aucune référence aux scripts supprimés dans les scènes/prefabs/assets
(ils étaient auto-bootstrapés, jamais posés en scène). Compilation Unity
et test sur appareil restent à faire par le coordinateur au prochain
build (non lancés ici, consigne).

Revérification V4 (2026-12-14, agent 4/6) : mêmes greps relancés —
hors les deux commentaires d'absence ci-dessus (`Qa31Director`,
`HeroReactionHud`), **zéro** occurrence voix/TTS/bravo/waouh/bien joué/
TextToSpeech/AVSpeech et zéro champ `PlayerName`/`VoiceEnabled`/
`VoiceVolume`/`voice-capture`. Effets sonores + musique uniquement,
confirmé. Rapport complet : `docs/V4_AGENT4_AUDIO_ADMOB.md`.
