// =============================================================================
// FROST RUN V3 — MetaAnalytics.cs (équipe Méta / boucle quotidienne)
// Architecture d'événements analytics LOCALE, prête pour un backend futur :
//  - événements typés (session, course, onboarding, achat simulé…) ;
//  - journal local JSON-lines (un événement par ligne, rotation bornée) ;
//  - abstraction IAnalyticsSink : brancher plus tard un vrai backend
//    (Firebase/GameAnalytics/serveur maison) sans toucher aux appelants ;
//  - vie privée : AUCUNE donnée personnelle, aucun identifiant d'appareil,
//    aucun réseau. L'id de session est un GUID aléatoire éphémère.
//    Opt-out local (MetaData.AnalyticsOptOut) respecté immédiatement.
// Fichier pur (System.IO uniquement) : testable sous dotnet.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PereNoelDash
{
    /// <summary>Noms d'événements stables (ne jamais renommer après lancement).</summary>
    public static class MetaEvents
    {
        public const string SessionStart = "session_start";
        public const string SessionEnd = "session_end";
        public const string RunStart = "run_start";           // hero, circuit
        public const string RunEnd = "run_end";               // score, circuit, hero
        public const string AbilityUsed = "ability_used";     // ability
        public const string OnboardingStep = "onboarding_step"; // step, index
        public const string OnboardingComplete = "onboarding_complete"; // skipped
        public const string DailyClaim = "daily_claim";       // kind, day
        public const string ChestClaim = "chest_claim";
        public const string WeeklyClaim = "weekly_claim";     // theme, circuit
        public const string PurchaseSimulated = "purchase_simulated"; // product, price_cents, test=1
        public const string RewardedSimulated = "rewarded_simulated"; // placement, test=1
        public const string SledEquipped = "sled_equipped";   // sled
        public const string ScreenView = "screen_view";       // screen
    }

    /// <summary>Un événement analytics (propriétés simples, sans PII).</summary>
    public class MetaAnalyticsEvent
    {
        public string Name;
        public long UtcTicks;
        public string SessionId;
        public Dictionary<string, string> Props = new Dictionary<string, string>();

        /// <summary>Sérialisation JSON manuelle, échappée, une ligne.</summary>
        public string ToJsonLine()
        {
            var sb = new StringBuilder();
            sb.Append("{\"event\":").Append(JsonString(Name));
            sb.Append(",\"utc_ticks\":").Append(UtcTicks.ToString());
            sb.Append(",\"session\":").Append(JsonString(SessionId));
            sb.Append(",\"props\":{");
            bool first = true;
            foreach (KeyValuePair<string, string> kv in Props)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(JsonString(kv.Key)).Append(':').Append(JsonString(kv.Value));
            }
            sb.Append("}}");
            return sb.ToString();
        }

        private static string JsonString(string value)
        {
            if (value == null) return "\"\"";
            var sb = new StringBuilder();
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }

    /// <summary>
    /// Destination d'événements. Implémentations actuelles : journal local
    /// et null. Un backend réel s'ajoutera ici (envoi différé, consentement,
    /// rétention) sans changer les points d'émission.
    /// </summary>
    public interface IAnalyticsSink
    {
        void Send(MetaAnalyticsEvent evt);
    }

    /// <summary>Sink qui jette tout (opt-out, tests).</summary>
    public class NullAnalyticsSink : IAnalyticsSink
    {
        public void Send(MetaAnalyticsEvent evt) { }
    }

    /// <summary>
    /// Journal local JSON-lines borné : rotation simple quand le fichier
    /// dépasse MaxBytes (ancien fichier renommé en .1, un seul archive).
    /// Aucun envoi réseau, jamais.
    /// </summary>
    public class LocalFileAnalyticsSink : IAnalyticsSink
    {
        public const long DefaultMaxBytes = 512 * 1024;
        private readonly string _path;
        private readonly long _maxBytes;

        public string FilePath { get { return _path; } }

        public LocalFileAnalyticsSink(string path, long maxBytes = DefaultMaxBytes)
        {
            _path = path;
            _maxBytes = maxBytes > 0 ? maxBytes : DefaultMaxBytes;
        }

        public void Send(MetaAnalyticsEvent evt)
        {
            if (evt == null || string.IsNullOrEmpty(_path)) return;
            try
            {
                string dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                RotateIfNeeded();
                File.AppendAllText(_path, evt.ToJsonLine() + "\n");
            }
            catch (Exception)
            {
                // L'analytics ne doit jamais faire planter le jeu.
            }
        }

        private void RotateIfNeeded()
        {
            try
            {
                var info = new FileInfo(_path);
                if (!info.Exists || info.Length < _maxBytes) return;
                string archive = _path + ".1";
                if (File.Exists(archive)) File.Delete(archive);
                File.Move(_path, archive);
            }
            catch (Exception) { }
        }
    }

    /// <summary>Sink mémoire (tests, debug OWNER futur).</summary>
    public class MemoryAnalyticsSink : IAnalyticsSink
    {
        public readonly List<MetaAnalyticsEvent> Events = new List<MetaAnalyticsEvent>();
        public void Send(MetaAnalyticsEvent evt) { if (evt != null) Events.Add(evt); }
    }

    /// <summary>
    /// Façade analytics : session éphémère, opt-out, horloge injectable.
    /// Usage : MetaAnalytics.Instance.Track(MetaEvents.RunStart, "hero", "Niko")
    /// </summary>
    public class MetaAnalytics
    {
        private static MetaAnalytics _instance;
        public static MetaAnalytics Instance
        {
            get { return _instance ?? (_instance = new MetaAnalytics()); }
        }

        private IAnalyticsSink _sink = new NullAnalyticsSink();
        private Func<DateTime> _clock = () => DateTime.UtcNow;

        /// <summary>Id de session aléatoire (pas un identifiant d'appareil).</summary>
        public string SessionId { get; private set; }

        /// <summary>Opt-out joueur : quand true, rien n'est journalisé.</summary>
        public bool OptOut { get; set; }

        public MetaAnalytics()
        {
            SessionId = Guid.NewGuid().ToString("N");
        }

        /// <summary>Branche le sink réel (journal local au démarrage).</summary>
        public void Configure(IAnalyticsSink sink, Func<DateTime> clock = null)
        {
            _sink = sink ?? new NullAnalyticsSink();
            if (clock != null) _clock = clock;
        }

        public void Track(string eventName, params string[] keyValues)
        {
            if (OptOut || string.IsNullOrEmpty(eventName)) return;
            var evt = new MetaAnalyticsEvent
            {
                Name = eventName,
                UtcTicks = _clock().Ticks,
                SessionId = SessionId,
            };
            if (keyValues != null)
            {
                for (int i = 0; i + 1 < keyValues.Length; i += 2)
                {
                    if (string.IsNullOrEmpty(keyValues[i])) continue;
                    evt.Props[keyValues[i]] = keyValues[i + 1] ?? "";
                }
            }
            try { _sink.Send(evt); }
            catch (Exception) { /* jamais de crash analytics */ }
        }
    }
}
