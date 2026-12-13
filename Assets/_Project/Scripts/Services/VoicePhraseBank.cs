// =============================================================================
// FROST RUN — VoicePhraseBank.cs  (V3 réactions vocales)
// Logique PURE (aucune dépendance Unity) des réactions vocales :
//  - banque de phrases FR / EN par événement (félicitations, combo,
//    super pouvoir, record, danger, victoire, encouragements…),
//  - personnalisation par le prénom du joueur (« Bravo Mustapha ! »),
//  - anti-répétition (jamais deux fois la même phrase d'affilée),
//  - profils de voix par héros (pitch / débit pour le TTS natif),
//  - politique de priorité / cooldown / file courte (VoiceGate) pour
//    ne jamais masquer les sons critiques du gameplay.
// Testée hors Unity par tools/logic-tests/VoiceTests.cs.
// Le service qui parle vraiment est VoiceReactions.cs ; le pont TTS
// natif (Android TextToSpeech / iOS AVSpeechSynthesizer) est NativeTts.cs.
// Hors-ligne : synthèse vocale du système, aucun service cloud.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace PereNoelDash
{
    /// <summary>Événement de jeu déclenchant une réaction vocale.</summary>
    public enum VoiceEvent
    {
        Praise = 0,        // félicitation générique (« Bravo ! », « Waouh ! »)
        NearMiss = 1,      // frôlement d'obstacle
        Encouragement = 2, // encouragement en pleine course
        Combo = 3,         // multiplicateur de combo qui grimpe
        PowerUp = 4,       // super pouvoir / bonus ramassé
        Ability = 5,       // capacité signature du héros
        Danger = 6,        // poursuivant en zone de danger (critique)
        Record = 7,        // record battu en pleine course
        Victory = 8,       // fin de course avec nouveau record
        Defeat = 9,        // fin de course sans record (encouragement)
        RunStart = 10,     // départ de la course
        GoldenGift = 11    // cadeau doré ramassé
    }

    /// <summary>
    /// Priorité audio d'une réaction. Critical interrompt tout (danger),
    /// High interrompt Low, Low/Normal attendent ou sont abandonnées :
    /// la voix ne doit jamais masquer un son critique (capture, crash,
    /// alerte poursuivant).
    /// </summary>
    public enum VoicePriority { Low = 0, Normal = 1, High = 2, Critical = 3 }

    /// <summary>
    /// Héros pour le profil de voix. Mêmes valeurs que CharacterId
    /// (Niko=0, Zia=1, Kai=2, Amira=3, Santa=4) : VoiceReactions convertit
    /// par simple cast, ce fichier reste sans dépendance Unity.
    /// </summary>
    public enum VoiceHero { Niko = 0, Zia = 1, Kai = 2, Amira = 3, Santa = 4 }

    /// <summary>Réglages TTS d'un héros (pitch et débit relatifs, 1 = neutre).</summary>
    public struct HeroVoiceProfile
    {
        public float Pitch; // 0.5 (grave) .. 2.0 (aigu), borné par le TTS
        public float Rate;  // 0.5 (lent) .. 1.5 (rapide)
        public HeroVoiceProfile(float pitch, float rate) { Pitch = pitch; Rate = rate; }
    }

    /// <summary>Une phrase choisie, prête à prononcer et à afficher.</summary>
    public struct VoiceLine
    {
        public VoiceEvent Event;
        public VoicePriority Priority;
        public string Text;        // phrase finale (prénom déjà injecté)
        public bool IncludesName;  // true si le prénom du joueur y figure
    }

    public static class VoicePhraseBank
    {
        /// <summary>Longueur maximale du prénom (affichage + prononciation).</summary>
        public const int MaxPlayerNameLength = 16;

        /// <summary>Probabilité de choisir une phrase avec prénom quand il est renseigné.</summary>
        public const double NameLineProbability = 0.55;

        // -----------------------------------------------------------------
        // Profils de voix par héros : pitch/débit différencient les héros
        // avec la même voix système (limite honnête du TTS natif : pas de
        // voix enregistrées par personnage, voir docs/VOICE.md).
        // -----------------------------------------------------------------
        public static HeroVoiceProfile ProfileFor(VoiceHero hero)
        {
            switch (hero)
            {
                case VoiceHero.Santa: return new HeroVoiceProfile(0.72f, 0.92f); // grave, chaleureux, posé
                case VoiceHero.Zia:   return new HeroVoiceProfile(1.25f, 1.12f); // vive, assurée
                case VoiceHero.Kai:   return new HeroVoiceProfile(0.95f, 0.95f); // calme, posé
                case VoiceHero.Amira: return new HeroVoiceProfile(1.10f, 1.05f); // déterminée, énergique
                default:              return new HeroVoiceProfile(1.18f, 1.08f); // Niko : jeune, enthousiaste
            }
        }

        public static VoicePriority PriorityFor(VoiceEvent e)
        {
            switch (e)
            {
                case VoiceEvent.Danger: return VoicePriority.Critical;
                case VoiceEvent.Record:
                case VoiceEvent.Victory:
                case VoiceEvent.PowerUp:
                case VoiceEvent.GoldenGift: return VoicePriority.High;
                case VoiceEvent.Praise:
                case VoiceEvent.Encouragement: return VoicePriority.Low;
                default: return VoicePriority.Normal;
            }
        }

        /// <summary>Cooldown minimal (secondes) entre deux réactions du même événement.</summary>
        public static double CooldownFor(VoiceEvent e)
        {
            switch (e)
            {
                case VoiceEvent.Danger: return 5.0;   // alerte répétée = bruit, pas info
                case VoiceEvent.NearMiss: return 7.0;
                case VoiceEvent.Combo: return 6.0;
                case VoiceEvent.Ability: return 6.0;
                case VoiceEvent.PowerUp: return 4.0;
                case VoiceEvent.Praise: return 8.0;
                case VoiceEvent.Encouragement: return 10.0;
                case VoiceEvent.GoldenGift: return 5.0;
                default: return 3.0; // Record / Victory / Defeat / RunStart : rares par nature
            }
        }

        // -----------------------------------------------------------------
        // Prénom du joueur
        // -----------------------------------------------------------------

        /// <summary>
        /// Nettoie le prénom saisi : espaces réduits, caractères de contrôle
        /// et balises retirés, 16 caractères max. Retourne "" si rien
        /// d'utilisable (les phrases sans prénom prennent le relais).
        /// </summary>
        public static string SanitizePlayerName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            var sb = new StringBuilder(raw.Length);
            bool lastWasSpace = true; // supprime aussi les espaces de tête
            for (int i = 0; i < raw.Length && sb.Length < MaxPlayerNameLength; i++)
            {
                char c = raw[i];
                if (char.IsWhiteSpace(c))
                {
                    if (!lastWasSpace && sb.Length > 0) { sb.Append(' '); lastWasSpace = true; }
                    continue;
                }
                // Lettres (accents compris), chiffres, tiret, apostrophe, point.
                if (char.IsLetterOrDigit(c) || c == '-' || c == '\'' || c == '’' || c == '.')
                {
                    sb.Append(c);
                    lastWasSpace = false;
                }
                // Tout le reste (balises < >, emoji, ponctuation) est ignoré :
                // le prénom est prononcé par le TTS et affiché en rich-text.
            }
            return sb.ToString().Trim();
        }

        /// <summary>Injecte le prénom dans un modèle « Bravo {name} ! ».</summary>
        public static string FormatLine(string template, string playerName)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;
            string name = SanitizePlayerName(playerName);
            if (template.IndexOf("{name}", StringComparison.Ordinal) < 0) return template;
            if (name.Length == 0)
            {
                // Repli propre si appelé sans prénom : « Bravo ! » et non « Bravo  ! ».
                return template.Replace(", {name}", string.Empty)
                               .Replace(" {name}", string.Empty)
                               .Replace("{name} ", string.Empty)
                               .Replace("{name}", string.Empty);
            }
            return template.Replace("{name}", name);
        }

        public static bool TemplateUsesName(string template)
        {
            return !string.IsNullOrEmpty(template) &&
                   template.IndexOf("{name}", StringComparison.Ordinal) >= 0;
        }

        // -----------------------------------------------------------------
        // Banque de phrases. Chaque événement a des variantes AVEC prénom
        // ({name}) et SANS, dans les deux langues. Phrases courtes :
        // prononcées en ~1 s, elles ne couvrent pas le gameplay.
        // -----------------------------------------------------------------
        private static readonly Dictionary<VoiceEvent, string[]> Fr =
            new Dictionary<VoiceEvent, string[]>
        {
            { VoiceEvent.Praise, new[] {
                "Bravo {name} !", "Super {name} !", "Waouh {name} !",
                "Incroyable, {name} !", "Bravo !", "Super !", "Waouh !",
                "Magnifique !", "Quel talent !" } },
            { VoiceEvent.NearMiss, new[] {
                "Ouf, {name} !", "De justesse, {name} !", "Quel réflexe, {name} !",
                "Ouf !", "De justesse !", "Quel réflexe !", "Frôlé !" } },
            { VoiceEvent.Encouragement, new[] {
                "Allez {name}, tu peux le faire !", "Continue comme ça, {name} !",
                "Tu es en feu, {name} !", "Allez, on lâche rien !",
                "Continue comme ça !", "Tu gères !", "Encore un effort !" } },
            { VoiceEvent.Combo, new[] {
                "Combo de fou, {name} !", "Enchaînement parfait, {name} !",
                "Combo !", "Quel enchaînement !", "Ça enchaîne !",
                "Inarrêtable !" } },
            { VoiceEvent.PowerUp, new[] {
                "Super pouvoir, {name} !", "À toi de jouer, {name} !",
                "Super pouvoir !", "Puissance maximale !", "C'est le moment !" } },
            { VoiceEvent.Ability, new[] {
                "Bien joué, {name} !", "Parfait, {name} !",
                "Bien joué !", "Parfait !", "Quelle maîtrise !" } },
            { VoiceEvent.Danger, new[] {
                "Attention {name}, il arrive !", "Vite {name}, il est derrière toi !",
                "Attention, il arrive !", "Vite, il est derrière toi !",
                "Danger, accélère !" } },
            { VoiceEvent.Record, new[] {
                "Nouveau record, {name} !", "Record battu, {name} !",
                "Nouveau record !", "Record battu !", "Historique !" } },
            { VoiceEvent.Victory, new[] {
                "Victoire, {name} ! Nouveau record !", "Champion, {name} !",
                "Victoire ! Nouveau record !", "Incroyable course !",
                "Tu es le meilleur !" } },
            { VoiceEvent.Defeat, new[] {
                "Belle course, {name} !", "On réessaie, {name} ?",
                "Belle course !", "La prochaine sera la bonne !",
                "Tu feras mieux la prochaine fois !" } },
            { VoiceEvent.RunStart, new[] {
                "C'est parti, {name} !", "À toi de jouer, {name} !",
                "C'est parti !", "Bonne course !", "On y va !" } },
            { VoiceEvent.GoldenGift, new[] {
                "Cadeau doré, {name} !", "Jackpot, {name} !",
                "Cadeau doré !", "Jackpot !", "Quelle chance !" } },
        };

        private static readonly Dictionary<VoiceEvent, string[]> En =
            new Dictionary<VoiceEvent, string[]>
        {
            { VoiceEvent.Praise, new[] {
                "Great job, {name}!", "Awesome, {name}!", "Wow, {name}!",
                "Amazing, {name}!", "Great job!", "Awesome!", "Wow!",
                "Beautiful!", "What a talent!" } },
            { VoiceEvent.NearMiss, new[] {
                "Phew, {name}!", "So close, {name}!", "Great reflexes, {name}!",
                "Phew!", "So close!", "Great reflexes!", "Close one!" } },
            { VoiceEvent.Encouragement, new[] {
                "Come on {name}, you can do it!", "Keep it up, {name}!",
                "You're on fire, {name}!", "Come on, don't give up!",
                "Keep it up!", "You've got this!", "One more push!" } },
            { VoiceEvent.Combo, new[] {
                "Crazy combo, {name}!", "Perfect streak, {name}!",
                "Combo!", "What a streak!", "On a roll!", "Unstoppable!" } },
            { VoiceEvent.PowerUp, new[] {
                "Super power, {name}!", "Your move, {name}!",
                "Super power!", "Maximum power!", "Now's the time!" } },
            { VoiceEvent.Ability, new[] {
                "Well played, {name}!", "Perfect, {name}!",
                "Well played!", "Perfect!", "What control!" } },
            { VoiceEvent.Danger, new[] {
                "Watch out {name}, he's coming!", "Hurry {name}, he's right behind you!",
                "Watch out, he's coming!", "Hurry, he's right behind you!",
                "Danger, speed up!" } },
            { VoiceEvent.Record, new[] {
                "New record, {name}!", "Record broken, {name}!",
                "New record!", "Record broken!", "Historic!" } },
            { VoiceEvent.Victory, new[] {
                "Victory, {name}! New record!", "Champion, {name}!",
                "Victory! New record!", "Incredible run!", "You're the best!" } },
            { VoiceEvent.Defeat, new[] {
                "Great run, {name}!", "Try again, {name}?",
                "Great run!", "Next one is yours!", "You'll do better next time!" } },
            { VoiceEvent.RunStart, new[] {
                "Let's go, {name}!", "Your turn, {name}!",
                "Let's go!", "Have a great run!", "Here we go!" } },
            { VoiceEvent.GoldenGift, new[] {
                "Golden gift, {name}!", "Jackpot, {name}!",
                "Golden gift!", "Jackpot!", "Lucky you!" } },
        };

        /// <summary>Modèles bruts d'un événement dans une langue (lecture seule).</summary>
        public static string[] TemplatesFor(VoiceEvent e, bool french)
        {
            string[] table;
            Dictionary<VoiceEvent, string[]> bank = french ? Fr : En;
            if (bank.TryGetValue(e, out table)) return table;
            return bank[VoiceEvent.Praise];
        }

        /// <summary>
        /// Touche signature du héros, préfixée parfois aux félicitations :
        /// Santa rit « Ho ho ho ! ». Les autres héros se distinguent par
        /// pitch/débit (ProfileFor), pas par du texte forcé.
        /// </summary>
        public static string HeroFlavorPrefix(VoiceHero hero, VoiceEvent e, bool french)
        {
            if (hero == VoiceHero.Santa &&
                (e == VoiceEvent.Praise || e == VoiceEvent.Victory ||
                 e == VoiceEvent.RunStart || e == VoiceEvent.GoldenGift))
                return "Ho ho ho ! ";
            return string.Empty;
        }
    }

    /// <summary>
    /// Sélecteur de phrases avec anti-répétition : pour un même événement
    /// et une même langue, la phrase précédente n'est jamais resélectionnée
    /// s'il existe une alternative. RNG injecté (tests déterministes).
    /// </summary>
    public sealed class VoiceLineSelector
    {
        private readonly Func<double> _rng; // retourne [0,1)
        private readonly Dictionary<string, int> _lastIndex =
            new Dictionary<string, int>();

        public VoiceLineSelector(Func<double> rng)
        {
            _rng = rng ?? (() => 0.0);
        }

        public VoiceLine Pick(VoiceEvent e, bool french, string playerName,
                              VoiceHero hero)
        {
            string name = VoicePhraseBank.SanitizePlayerName(playerName);
            string[] templates = VoicePhraseBank.TemplatesFor(e, french);

            // Candidats : avec prénom seulement s'il est renseigné, et
            // seulement une partie du temps (variété, pas de matraquage).
            bool wantName = name.Length > 0 && _rng() < VoicePhraseBank.NameLineProbability;
            var candidates = new List<int>(templates.Length);
            for (int i = 0; i < templates.Length; i++)
            {
                bool usesName = VoicePhraseBank.TemplateUsesName(templates[i]);
                if (usesName && name.Length == 0) continue;
                if (wantName != usesName) continue;
                candidates.Add(i);
            }
            if (candidates.Count == 0) // banque sans variante du type voulu
            {
                for (int i = 0; i < templates.Length; i++)
                    if (!VoicePhraseBank.TemplateUsesName(templates[i]) || name.Length > 0)
                        candidates.Add(i);
            }

            string key = ((int)e) + (french ? ":fr" : ":en");
            int last;
            bool hasLast = _lastIndex.TryGetValue(key, out last);
            int chosen = candidates[0];
            if (candidates.Count == 1)
            {
                chosen = candidates[0];
            }
            else
            {
                // Tirage uniforme parmi les candidats sauf le précédent.
                int pool = candidates.Count - (hasLast && candidates.Contains(last) ? 1 : 0);
                int roll = (int)(_rng() * pool);
                if (roll < 0) roll = 0;
                if (roll >= pool) roll = pool - 1;
                int seen = -1;
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (hasLast && candidates[i] == last) continue;
                    seen++;
                    if (seen == roll) { chosen = candidates[i]; break; }
                }
            }
            _lastIndex[key] = chosen;

            string text = VoicePhraseBank.FormatLine(templates[chosen], name);
            string flavor = VoicePhraseBank.HeroFlavorPrefix(hero, e, french);
            if (flavor.Length > 0 && _rng() < 0.5)
                text = flavor + text;

            return new VoiceLine
            {
                Event = e,
                Priority = VoicePhraseBank.PriorityFor(e),
                Text = text,
                IncludesName = name.Length > 0 &&
                               text.IndexOf(name, StringComparison.Ordinal) >= 0
            };
        }
    }

    public enum VoiceDecision
    {
        SpeakNow,          // parler tout de suite
        InterruptAndSpeak, // couper la phrase en cours puis parler
        Queue,             // mettre en file courte (1 place)
        Drop               // abandonner (cooldown, ou priorité trop basse)
    }

    /// <summary>
    /// Politique d'arbitrage audio, pure et testable avec une horloge
    /// injectée (secondes monotones) :
    ///  - cooldown par événement + écart global minimal entre phrases,
    ///  - file d'attente d'UNE phrase, qui expire vite (2,5 s) : une
    ///    réaction en retard n'a plus de sens,
    ///  - Critical (danger) interrompt tout et vide la file,
    ///  - High interrompt Low ; sinon la file garde la plus prioritaire.
    /// Le service (VoiceReactions) applique les décisions : TTS, ducking
    /// musique, texte animé. Les SFX critiques ne passent jamais par ici :
    /// crash/capture appellent VoiceReactions.StopVoice() directement.
    /// </summary>
    public sealed class VoiceGate
    {
        public const double GlobalMinGapSeconds = 1.4;
        public const double QueueExpirySeconds = 2.5;

        private readonly Dictionary<VoiceEvent, double> _lastByEvent =
            new Dictionary<VoiceEvent, double>();
        private double _lastSpokenAt = double.NegativeInfinity;

        public bool HasQueued { get; private set; }
        public VoiceEvent QueuedEvent { get; private set; }
        public VoicePriority QueuedPriority { get; private set; }
        public double QueuedAt { get; private set; }
        public double QueuedEarliestAt { get; private set; }

        public VoiceDecision Decide(VoiceEvent e, double now, bool isSpeaking,
                                    VoicePriority speakingPriority,
                                    double earliestAt = 0.0)
        {
            VoicePriority priority = VoicePhraseBank.PriorityFor(e);

            double last;
            if (_lastByEvent.TryGetValue(e, out last) &&
                now - last < VoicePhraseBank.CooldownFor(e))
                return VoiceDecision.Drop;

            if (priority == VoicePriority.Critical)
            {
                HasQueued = false; // le danger rend toute attente caduque
                MarkSpoken(e, now);
                return isSpeaking ? VoiceDecision.InterruptAndSpeak
                                  : VoiceDecision.SpeakNow;
            }

            bool gapOk = now - _lastSpokenAt >= GlobalMinGapSeconds;
            if (!isSpeaking && gapOk && earliestAt <= now)
            {
                MarkSpoken(e, now);
                return VoiceDecision.SpeakNow;
            }

            if (isSpeaking && priority == VoicePriority.High &&
                speakingPriority == VoicePriority.Low)
            {
                MarkSpoken(e, now);
                return VoiceDecision.InterruptAndSpeak;
            }

            // File courte : une seule place, la plus prioritaire gagne,
            // à priorité égale la plus récente remplace l'ancienne.
            if (!HasQueued || priority >= QueuedPriority)
            {
                HasQueued = true;
                QueuedEvent = e;
                QueuedPriority = priority;
                QueuedAt = now;
                QueuedEarliestAt = Math.Max(earliestAt, now);
                return VoiceDecision.Queue;
            }
            return VoiceDecision.Drop;
        }

        /// <summary>
        /// À appeler quand la voix se libère : retourne l'événement en file
        /// s'il est encore frais et si l'écart global est respecté.
        /// </summary>
        public bool TryDequeue(double now, out VoiceEvent e)
        {
            e = VoiceEvent.Praise;
            if (!HasQueued) return false;
            if (now - QueuedAt > QueueExpirySeconds) { HasQueued = false; return false; }
            if (now < QueuedEarliestAt) return false;
            if (now - _lastSpokenAt < GlobalMinGapSeconds) return false;
            e = QueuedEvent;
            HasQueued = false;
            MarkSpoken(e, now);
            return true;
        }

        /// <summary>Vide la file (crash, capture, pause, voix désactivée).</summary>
        public void ClearQueue() { HasQueued = false; }

        private void MarkSpoken(VoiceEvent e, double now)
        {
            _lastByEvent[e] = now;
            _lastSpokenAt = now;
        }
    }
}
