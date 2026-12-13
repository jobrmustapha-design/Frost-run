// Tests logiques des réactions vocales V3 (logique pure VoicePhraseBank) :
// sélection de phrase FR/EN, prénom injecté/nettoyé, anti-répétition,
// profils de voix par héros, arbitrage priorité/cooldown/file (VoiceGate).
// Le TTS natif réel n'est testable que sur appareil : voir docs/VOICE.md.
using System;
using PereNoelDash;

public static class VoiceTests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("-- Réactions vocales --");

        // Banque complète : chaque événement, les deux langues, avec et
        // sans variante prénom.
        bool bankComplete = true;
        foreach (VoiceEvent e in Enum.GetValues(typeof(VoiceEvent)))
        {
            foreach (bool french in new[] { true, false })
            {
                string[] templates = VoicePhraseBank.TemplatesFor(e, french);
                bool hasName = false, hasPlain = false;
                foreach (string t in templates)
                {
                    if (VoicePhraseBank.TemplateUsesName(t)) hasName = true;
                    else hasPlain = true;
                }
                if (templates.Length < 5 || !hasName || !hasPlain)
                    bankComplete = false;
            }
        }
        check("banque FR/EN complète (12 événements, variantes prénom)",
              bankComplete);

        // Prénom : nettoyage.
        check("prénom simple conservé",
              VoicePhraseBank.SanitizePlayerName("  Mustapha ") == "Mustapha");
        check("prénom accents/tiret conservés",
              VoicePhraseBank.SanitizePlayerName("Jean-Luc") == "Jean-Luc" &&
              VoicePhraseBank.SanitizePlayerName("Léa") == "Léa");
        check("balises et emoji retirés du prénom",
              VoicePhraseBank.SanitizePlayerName("<b>Max</b>🎮") == "bMaxb");
        check("prénom tronqué à 16 caractères",
              VoicePhraseBank.SanitizePlayerName("12345678901234567890")
                  .Length == VoicePhraseBank.MaxPlayerNameLength);
        check("prénom vide/espaces -> vide",
              VoicePhraseBank.SanitizePlayerName(null) == "" &&
              VoicePhraseBank.SanitizePlayerName("   ") == "");

        // Injection du prénom.
        check("« Bravo Mustapha ! »",
              VoicePhraseBank.FormatLine("Bravo {name} !", "Mustapha") ==
              "Bravo Mustapha !");
        check("repli sans prénom propre (« Bravo ! »)",
              VoicePhraseBank.FormatLine("Bravo {name} !", "") == "Bravo !" &&
              VoicePhraseBank.FormatLine("Great job, {name}!", "") ==
              "Great job!");

        // Sélection : RNG contrôlé. rng=0 -> veut prénom, premier candidat.
        var selector = new VoiceLineSelector(() => 0.0);
        VoiceLine fr = selector.Pick(VoiceEvent.Praise, true, "Mustapha",
                                     VoiceHero.Niko);
        check("phrase FR avec prénom (« Bravo Mustapha ! »)",
              fr.Text == "Bravo Mustapha !" && fr.IncludesName);
        VoiceLine en = selector.Pick(VoiceEvent.Praise, false, "Mustapha",
                                     VoiceHero.Niko);
        check("phrase EN avec prénom",
              en.Text == "Great job, Mustapha!" && en.IncludesName);

        // Sans prénom : jamais de {name} résiduel ni de double espace.
        var noName = new VoiceLineSelector(() => 0.0);
        bool clean = true;
        foreach (VoiceEvent e in Enum.GetValues(typeof(VoiceEvent)))
        {
            VoiceLine line = noName.Pick(e, true, "", VoiceHero.Zia);
            if (line.Text.Contains("{name}") || line.Text.Contains("  ") ||
                line.IncludesName)
                clean = false;
        }
        check("sans prénom : phrases propres, aucun {name}", clean);

        // Anti-répétition : 200 tirages, jamais deux fois la même d'affilée.
        var rng = new Random(42);
        var varied = new VoiceLineSelector(rng.NextDouble);
        bool noRepeat = true;
        string previous = null;
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < 200; i++)
        {
            VoiceLine line = varied.Pick(VoiceEvent.Praise, true,
                                         "Mustapha", VoiceHero.Amira);
            if (line.Text == previous) noRepeat = false;
            previous = line.Text;
            seen.Add(line.Text);
        }
        check("anti-répétition (200 tirages, jamais 2x la même)",
              noRepeat && seen.Count >= 6);

        // Santa rit parfois, les autres héros non.
        var santa = new VoiceLineSelector(() => 0.0);
        check("Santa : « Ho ho ho ! » en félicitation",
              santa.Pick(VoiceEvent.Praise, true, "", VoiceHero.Santa)
                   .Text.StartsWith("Ho ho ho !"));
        check("Niko : pas de « Ho ho ho »",
              !new VoiceLineSelector(() => 0.0)
                   .Pick(VoiceEvent.Praise, true, "", VoiceHero.Niko)
                   .Text.StartsWith("Ho ho ho"));

        // Profils de voix par héros.
        check("Santa grave et posé, Zia vive, Kai calme",
              VoicePhraseBank.ProfileFor(VoiceHero.Santa).Pitch < 0.8f &&
              VoicePhraseBank.ProfileFor(VoiceHero.Zia).Rate > 1.05f &&
              VoicePhraseBank.ProfileFor(VoiceHero.Kai).Rate < 1.0f &&
              VoicePhraseBank.ProfileFor(VoiceHero.Niko).Pitch > 1.1f);

        // Priorités.
        check("danger = critique, record = haute, bravo = basse",
              VoicePhraseBank.PriorityFor(VoiceEvent.Danger) ==
                  VoicePriority.Critical &&
              VoicePhraseBank.PriorityFor(VoiceEvent.Record) ==
                  VoicePriority.High &&
              VoicePhraseBank.PriorityFor(VoiceEvent.Praise) ==
                  VoicePriority.Low);

        // VoiceGate : écart global + file courte.
        var gate = new VoiceGate();
        check("première phrase parlée immédiatement",
              gate.Decide(VoiceEvent.Praise, 0.0, false,
                          VoicePriority.Low) == VoiceDecision.SpeakNow);
        check("phrase trop rapprochée mise en file",
              gate.Decide(VoiceEvent.Combo, 0.5, true,
                          VoicePriority.Low) == VoiceDecision.Queue);
        VoiceEvent dequeued;
        check("file pas encore dépilée (écart global)",
              !gate.TryDequeue(1.0, out dequeued));
        check("file dépilée après l'écart global",
              gate.TryDequeue(1.5, out dequeued) &&
              dequeued == VoiceEvent.Combo);

        // Cooldown par événement.
        check("cooldown frôlement : répétition abandonnée",
              gate.Decide(VoiceEvent.NearMiss, 10.0, false,
                          VoicePriority.Normal) ==
                  VoiceDecision.SpeakNow &&
              gate.Decide(VoiceEvent.NearMiss, 12.0, false,
                          VoicePriority.Normal) == VoiceDecision.Drop);

        // Danger interrompt tout et vide la file.
        var gate2 = new VoiceGate();
        gate2.Decide(VoiceEvent.Praise, 0.0, false, VoicePriority.Low);
        gate2.Decide(VoiceEvent.Combo, 0.3, true, VoicePriority.Low);
        check("danger interrompt la phrase en cours",
              gate2.Decide(VoiceEvent.Danger, 0.6, true,
                           VoicePriority.Low) ==
                  VoiceDecision.InterruptAndSpeak);
        check("danger vide la file",
              !gate2.HasQueued);

        // High interrompt Low, mais pas Normal.
        var gate3 = new VoiceGate();
        gate3.Decide(VoiceEvent.Praise, 0.0, false, VoicePriority.Low);
        check("record (High) interrompt un bravo (Low)",
              gate3.Decide(VoiceEvent.Record, 0.4, true,
                           VoicePriority.Low) ==
                  VoiceDecision.InterruptAndSpeak);
        var gate4 = new VoiceGate();
        gate4.Decide(VoiceEvent.Combo, 0.0, false, VoicePriority.Normal);
        check("record (High) attend derrière un combo (Normal)",
              gate4.Decide(VoiceEvent.Record, 0.4, true,
                           VoicePriority.Normal) == VoiceDecision.Queue);

        // File : expiration et priorité.
        var gate5 = new VoiceGate();
        gate5.Decide(VoiceEvent.Praise, 0.0, false, VoicePriority.Low);
        gate5.Decide(VoiceEvent.Encouragement, 0.3, true,
                     VoicePriority.Low);
        check("phrase en file expirée abandonnée",
              !gate5.TryDequeue(0.3 + VoiceGate.QueueExpirySeconds + 0.1,
                                out dequeued));
        var gate6 = new VoiceGate();
        gate6.Decide(VoiceEvent.Praise, 0.0, false, VoicePriority.Low);
        gate6.Decide(VoiceEvent.Combo, 0.3, true, VoicePriority.Low);
        check("file : une Low ne remplace pas une Normal en attente",
              gate6.Decide(VoiceEvent.Encouragement, 0.4, true,
                           VoicePriority.Low) == VoiceDecision.Drop &&
              gate6.QueuedEvent == VoiceEvent.Combo);

        // Délai programmé (victoire après le SFX game over).
        var gate7 = new VoiceGate();
        check("victoire différée mise en file",
              gate7.Decide(VoiceEvent.Victory, 0.0, false,
                           VoicePriority.High, earliestAt: 1.4) ==
                  VoiceDecision.Queue);
        check("victoire pas avant son heure",
              !gate7.TryDequeue(1.0, out dequeued));
        check("victoire dépilée à l'heure",
              gate7.TryDequeue(1.5, out dequeued) &&
              dequeued == VoiceEvent.Victory);

        // Persistance des réglages voix dans SaveData.
        SaveManager.ResetAll();
        SaveManager.Data.PlayerName = "Mustapha";
        SaveManager.Data.VoiceEnabled = false;
        SaveManager.Data.VoiceVolume = 0.5f;
        SaveManager.Save();
        SaveManager.Load();
        check("prénom + voix on/off + volume persistés",
              SaveManager.Data.PlayerName == "Mustapha" &&
              !SaveManager.Data.VoiceEnabled &&
              Math.Abs(SaveManager.Data.VoiceVolume - 0.5f) < 0.001f);
        SaveManager.ResetAll();
        check("défauts : prénom vide, voix active",
              SaveManager.Data.PlayerName == "" &&
              SaveManager.Data.VoiceEnabled);
    }
}
