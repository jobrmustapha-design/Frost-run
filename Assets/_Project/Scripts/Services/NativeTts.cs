// =============================================================================
// FROST RUN — NativeTts.cs  (V3 réactions vocales)
// Pont vers la synthèse vocale NATIVE du téléphone, 100 % hors-ligne :
//  - Android : android.speech.tts.TextToSpeech via AndroidJavaObject
//    (aucun plugin tiers, aucune permission, aucune donnée envoyée).
//  - iOS : AVSpeechSynthesizer via Assets/Plugins/iOS/FrostRunTts.mm.
//  - Éditeur / autres plateformes : indisponible, VoiceReactions affiche
//    le texte animé seul (repli prévu, pas une erreur).
// Si la langue demandée n'est pas installée sur l'appareil
// (setLanguage < 0 côté Android, aucune voix côté iOS), Speak retourne
// false et le texte animé prend le relais — jamais de crash, jamais de
// voix dans la mauvaise langue.
// Les callbacks natifs arrivent sur des threads système : ils ne touchent
// que des champs volatile, le service Unity les lit par polling.
// =============================================================================
using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PereNoelDash
{
    public static class NativeTts
    {
        // État partagé, écrit par les callbacks natifs (threads système).
        private static volatile bool _initDone;
        private static volatile bool _initOk;
        private static volatile bool _speaking;
        private static volatile int _lastLanguageResult = int.MinValue;

        /// <summary>True si le moteur TTS de la plateforme répond.</summary>
        public static bool IsAvailable
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                EnsureAndroidInit();
                return _initOk;
#elif UNITY_IOS && !UNITY_EDITOR
                return FrostRunTts_IsAvailable(null) != 0;
#else
                return false;
#endif
            }
        }

        /// <summary>True pendant qu'une phrase est prononcée (approx. système).</summary>
        public static bool IsSpeaking
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (_tts != null)
                {
                    try { return _tts.Call<bool>("isSpeaking"); }
                    catch (Exception) { return _speaking; }
                }
                return _speaking;
#elif UNITY_IOS && !UNITY_EDITOR
                return FrostRunTts_IsSpeaking() != 0;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// La langue ("fr-FR" / "en-US") a-t-elle une voix installée ?
        /// Android : résultat du dernier setLanguage pour cette langue
        /// (mis à jour à chaque Speak). Avant le premier essai, optimiste.
        /// </summary>
        public static bool LanguageAvailable(string languageTag)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureAndroidInit();
            if (!_initOk) return false;
            if (_lastLanguageTag != languageTag) return true; // pas encore testée
            return _lastLanguageResult >= 0;
#elif UNITY_IOS && !UNITY_EDITOR
            return FrostRunTts_IsAvailable(languageTag) != 0;
#else
            return false;
#endif
        }

        /// <summary>Description courte pour l'écran de réglages voix.</summary>
        public static string StatusDescription(bool french)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureAndroidInit();
            if (!_initDone) return french ? "Voix du téléphone : démarrage…"
                                          : "Phone voice: starting…";
            if (!_initOk) return french ? "Voix du téléphone indisponible : texte seul"
                                        : "Phone voice unavailable: text only";
            return french ? "Voix du téléphone (hors-ligne)"
                          : "Phone voice (offline)";
#elif UNITY_IOS && !UNITY_EDITOR
            return IsAvailable
                ? (french ? "Voix du téléphone (hors-ligne)" : "Phone voice (offline)")
                : (french ? "Voix du téléphone indisponible : texte seul"
                          : "Phone voice unavailable: text only");
#else
            return french ? "Éditeur : texte seul (voix sur téléphone)"
                          : "Editor: text only (voice on phone)";
#endif
        }

        /// <summary>
        /// Prononce le texte. pitch/rate relatifs (1 = neutre, profils héros),
        /// volume 0..1. Retourne false si TTS/langue indisponible : l'appelant
        /// affiche alors le texte animé seul.
        /// </summary>
        public static bool Speak(string text, string languageTag,
                                 float pitch, float rate, float volume)
        {
            if (string.IsNullOrEmpty(text)) return false;
            pitch = Mathf.Clamp(pitch, 0.5f, 2.0f);
            rate = Mathf.Clamp(rate, 0.5f, 1.6f);
            volume = Mathf.Clamp01(volume);
#if UNITY_ANDROID && !UNITY_EDITOR
            return SpeakAndroid(text, languageTag, pitch, rate, volume);
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                FrostRunTts_Speak(text, languageTag, pitch, rate, volume);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NativeTts] iOS speak impossible : " + e.Message);
                return false;
            }
#else
            return false;
#endif
        }

        /// <summary>Coupe immédiatement la phrase en cours.</summary>
        public static void Stop()
        {
            _speaking = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts != null)
            {
                try { _tts.Call<int>("stop"); }
                catch (Exception) { /* moteur déjà arrêté : rien à faire */ }
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try { FrostRunTts_Stop(); }
            catch (Exception) { /* idem */ }
#endif
        }

        /// <summary>Libère le moteur (fin d'application). Réinitialisable.</summary>
        public static void Shutdown()
        {
            Stop();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts != null)
            {
                try { _tts.Call("shutdown"); _tts.Dispose(); }
                catch (Exception) { /* idem */ }
                _tts = null;
            }
            _initDone = false;
            _initOk = false;
            _pending = null;
#endif
        }

        // =================================================================
        // Android : TextToSpeech natif
        // =================================================================
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _tts;
        private static string _lastLanguageTag;
        private static PendingUtterance? _pending; // phrase en attente d'init
        private static int _utteranceCounter;

        private struct PendingUtterance
        {
            public string Text, LanguageTag;
            public float Pitch, Rate, Volume;
        }

        private sealed class InitListener : AndroidJavaProxy
        {
            public InitListener()
                : base("android.speech.tts.TextToSpeech$OnInitListener") { }

            public override AndroidJavaObject Invoke(string methodName, object[] args)
            {
                if (methodName == "onInit" && args != null && args.Length > 0)
                {
                    int status = Convert.ToInt32(args[0]); // 0 = SUCCESS
                    _initDone = true;
                    _initOk = status == 0;
                    if (_initOk) OnAndroidReady();
                }
                return null;
            }
        }

        private sealed class ProgressListener : AndroidJavaProxy
        {
            public ProgressListener()
                : base("android.speech.tts.UtteranceProgressListener") { }

            public override AndroidJavaObject Invoke(string methodName, object[] args)
            {
                if (methodName == "onStart") _speaking = true;
                else if (methodName == "onDone" || methodName == "onError" ||
                         methodName == "onStop") _speaking = false;
                return null;
            }
        }

        private static void EnsureAndroidInit()
        {
            if (_tts != null) return;
            try
            {
                using (var unityPlayer = new AndroidJavaClass(
                           "com.unity3d.player.UnityPlayer"))
                {
                    AndroidJavaObject activity =
                        unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    _tts = new AndroidJavaObject(
                        "android.speech.tts.TextToSpeech", activity,
                        new InitListener());
                }
            }
            catch (Exception e)
            {
                _initDone = true;
                _initOk = false;
                Debug.LogWarning("[NativeTts] Android TTS init impossible : " +
                                 e.Message);
            }
        }

        private static void OnAndroidReady()
        {
            // Thread système : uniquement des appels JNI, pas d'API Unity.
            try
            {
                _tts.Call<int>("setOnUtteranceProgressListener",
                               new ProgressListener());
                // USAGE_GAME (14) + CONTENT_TYPE_SPEECH (1) : la voix suit
                // le volume média/jeu, pas la sonnerie.
                using (var builder = new AndroidJavaObject(
                           "android.media.AudioAttributes$Builder"))
                {
                    builder.Call<AndroidJavaObject>("setUsage", 14);
                    builder.Call<AndroidJavaObject>("setContentType", 1);
                    using (AndroidJavaObject attrs =
                           builder.Call<AndroidJavaObject>("build"))
                        _tts.Call<int>("setAudioAttributes", attrs);
                }
            }
            catch (Exception) { /* attributs optionnels, la voix marche sans */ }

            PendingUtterance? pending = _pending;
            _pending = null;
            if (pending.HasValue)
            {
                PendingUtterance p = pending.Value;
                SpeakAndroidNow(p.Text, p.LanguageTag, p.Pitch, p.Rate, p.Volume);
            }
        }

        private static bool SpeakAndroid(string text, string languageTag,
                                         float pitch, float rate, float volume)
        {
            EnsureAndroidInit();
            if (_tts == null) return false;
            if (!_initDone)
            {
                // Moteur en démarrage (1re phrase) : on garde la phrase,
                // elle partira dès onInit. Le texte animé s'affiche déjà.
                _pending = new PendingUtterance
                {
                    Text = text, LanguageTag = languageTag,
                    Pitch = pitch, Rate = rate, Volume = volume
                };
                return true;
            }
            if (!_initOk) return false;
            return SpeakAndroidNow(text, languageTag, pitch, rate, volume);
        }

        private static bool SpeakAndroidNow(string text, string languageTag,
                                            float pitch, float rate,
                                            float volume)
        {
            try
            {
                string[] parts = (languageTag ?? "fr-FR").Split('-');
                using (var locale = new AndroidJavaObject(
                           "java.util.Locale", parts[0],
                           parts.Length > 1 ? parts[1] : string.Empty))
                {
                    int result = _tts.Call<int>("setLanguage", locale);
                    _lastLanguageTag = languageTag;
                    _lastLanguageResult = result;
                    if (result < 0)
                    {
                        // LANG_MISSING_DATA (-1) / LANG_NOT_SUPPORTED (-2) :
                        // pas de voix pour cette langue sur l'appareil.
                        Debug.LogWarning("[NativeTts] Langue " + languageTag +
                            " sans voix installée (code " + result +
                            ") : texte animé seul.");
                        return false;
                    }
                }
                _tts.Call<int>("setPitch", pitch);
                _tts.Call<int>("setSpeechRate", rate);

                using (var bundle = new AndroidJavaObject("android.os.Bundle"))
                {
                    // TextToSpeech.Engine.KEY_PARAM_VOLUME = "volume"
                    bundle.Call("putFloat", "volume", volume);
                    string id = "frost-voice-" + (++_utteranceCounter);
                    // QUEUE_FLUSH = 0 : VoiceGate gère déjà la file.
                    int spoken = _tts.Call<int>("speak", text, 0, bundle, id);
                    if (spoken == 0) { _speaking = true; return true; }
                    return false;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NativeTts] Android speak impossible : " +
                                 e.Message);
                return false;
            }
        }
#endif

        // =================================================================
        // iOS : pont AVSpeechSynthesizer (FrostRunTts.mm)
        // =================================================================
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void FrostRunTts_Speak(string text,
            string languageTag, float pitch, float rate, float volume);
        [DllImport("__Internal")]
        private static extern void FrostRunTts_Stop();
        [DllImport("__Internal")]
        private static extern int FrostRunTts_IsSpeaking();
        [DllImport("__Internal")]
        private static extern int FrostRunTts_IsAvailable(string languageTag);
#endif
    }
}
