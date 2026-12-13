using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Audio centralisé : 1 source musique (boucle + fondus) et un pool de 8 sources SFX
    /// en round-robin. Aucun son n'en coupe un autre (chaque SFX a sa propre source).
    /// Clips chargés depuis Resources/Audio/ au démarrage, manquants logués en warning.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int SfxPoolSize = 8;
        private const float MusicFadeIn = 1.2f;
        private const float MusicFadeOut = 0.8f;

        // Nom logique -> fichier dans Resources/Audio (sans extension).
        private static readonly Dictionary<string, string> ClipFiles = new Dictionary<string, string>
        {
            { "music",       "music" },
            { "gift",        "sfx_gift" },
            { "star",        "sfx_star" },
            { "jump",        "sfx_jump" },
            { "slide",       "sfx_slide" },
            { "lane",        "sfx_lane" },
            { "crash",       "sfx_crash" },
            { "gameover",    "sfx_game_over" },
            { "click",       "sfx_click" },
            { "countdown",   "sfx_countdown" },
            { "go",          "sfx_go" },
            { "combo",       "sfx_combo" },
            { "mission",     "sfx_mission" },
            { "nearmiss",    "sfx_near_miss" },
            { "powerup",     "sfx_powerup" },
            { "shieldbreak", "sfx_shield_break" },
            { "land",        "sfx_land" },
        };

        private static AudioManager _instance;

        /// <summary>Instance unique, créée automatiquement si absente de la scène.</summary>
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    _instance = go.AddComponent<AudioManager>();
                }
                return _instance;
            }
        }

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private AudioSource _musicSource;
        private AudioSource[] _sfxSources;
        private int _nextSfxIndex;
        private float _musicVolume = 0.8f;
        private float _sfxVolume = 1f;
        private bool _musicPaused;
        private Coroutine _fadeRoutine;

        public float MusicVolume { get { return _musicVolume; } }
        public float SfxVolume { get { return _sfxVolume; } }
        public bool IsMusicPlaying { get { return _musicSource != null && _musicSource.isPlaying; } }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _musicVolume = SaveManager.Data.MusicVolume;
            _sfxVolume = SaveManager.Data.SfxVolume;

            LoadClips();
            BuildSources();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void LoadClips()
        {
            foreach (KeyValuePair<string, string> entry in ClipFiles)
            {
                AudioClip clip = Resources.Load<AudioClip>("Audio/" + entry.Value);
                if (clip != null)
                    _clips[entry.Key] = clip;
                else
                    Debug.LogWarning("[AudioManager] Clip manquant : Resources/Audio/" + entry.Value +
                                     " (nom logique \"" + entry.Key + "\")");
            }
        }

        private void BuildSources()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0f;

            _sfxSources = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                _sfxSources[i] = src;
            }
        }

        // Accepte "gift", "sfx_gift", "near_miss", "nearMiss", "game-over"... -> nom logique.
        private static string Normalize(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string n = name.Trim().ToLowerInvariant();
            if (n.StartsWith("sfx_")) n = n.Substring(4);
            if (n.StartsWith("sfx")) n = n.Substring(3);
            return n.Replace("_", "").Replace("-", "").Replace(" ", "");
        }

        public bool IsClipAvailable(string name)
        {
            return _clips.ContainsKey(Normalize(name));
        }

        // ---------------- Musique ----------------

        public bool PlayMusic()
        {
            AudioClip clip;
            if (!_clips.TryGetValue("music", out clip))
            {
                Debug.LogWarning("[AudioManager] PlayMusic : clip \"music\" introuvable.");
                return false;
            }
            if (_musicSource.clip != clip) _musicSource.clip = clip;
            _musicPaused = false;
            if (!_musicSource.isPlaying) _musicSource.Play();
            StartFade(_musicVolume, MusicFadeIn);
            return true;
        }

        public void StopMusic()
        {
            if (_musicSource == null || _musicSource.clip == null) return;
            if (_musicPaused)
            {
                _musicPaused = false;
                _musicSource.Stop();
                _musicSource.volume = 0f;
                return;
            }
            if (!_musicSource.isPlaying) return;
            StartFade(0f, MusicFadeOut, stopAtEnd: true);
        }

        public void PauseMusic(bool paused)
        {
            if (_musicSource == null) return;
            _musicPaused = paused;
            if (paused)
            {
                if (_musicSource.isPlaying) _musicSource.Pause();
            }
            else if (_musicSource.clip != null)
            {
                _musicSource.volume = _musicVolume;
                _musicSource.UnPause();
            }
        }

        private void StartFade(float targetVolume, float duration, bool stopAtEnd = false)
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeMusic(targetVolume, duration, stopAtEnd));
        }

        private IEnumerator FadeMusic(float targetVolume, float duration, bool stopAtEnd)
        {
            float startVolume = _musicSource.volume;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicSource.volume = Mathf.Lerp(startVolume, targetVolume, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            _musicSource.volume = targetVolume;
            if (stopAtEnd) _musicSource.Stop();
            _fadeRoutine = null;
        }

        // ---------------- Effets sonores ----------------

        /// <summary>Joue un SFX sur la prochaine source libre du pool. Retourne false si clip absent.</summary>
        public bool PlaySfx(string name, float pitch = 1f)
        {
            string key = Normalize(name);
            AudioClip clip;
            if (!_clips.TryGetValue(key, out clip))
            {
                Debug.LogWarning("[AudioManager] PlaySfx : clip inconnu ou manquant \"" + name + "\".");
                return false;
            }

            AudioSource src = NextFreeSource();
            src.clip = clip;
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.volume = _sfxVolume;
            src.Play();
            return true;
        }

        /// <summary>Son de combo dont la hauteur monte avec le palier (combo 0..10).</summary>
        public bool PlayComboSfx(int combo)
        {
            return PlaySfx("combo", 1f + 0.06f * Mathf.Clamp(combo, 0, 10));
        }

        // Round-robin : première source libre à partir de l'index courant,
        // sinon on réutilise la plus ancienne (jamais Stop() sur les autres).
        private AudioSource NextFreeSource()
        {
            for (int i = 0; i < SfxPoolSize; i++)
            {
                int idx = (_nextSfxIndex + i) % SfxPoolSize;
                if (!_sfxSources[idx].isPlaying)
                {
                    _nextSfxIndex = (idx + 1) % SfxPoolSize;
                    return _sfxSources[idx];
                }
            }
            AudioSource oldest = _sfxSources[_nextSfxIndex];
            _nextSfxIndex = (_nextSfxIndex + 1) % SfxPoolSize;
            return oldest;
        }

        // ---------------- Volumes / diagnostic ----------------

        /// <summary>Applique et persiste les volumes musique/effets (0..1).</summary>
        public void SetVolumes(float music, float sfx)
        {
            _musicVolume = Mathf.Clamp01(music);
            _sfxVolume = Mathf.Clamp01(sfx);

            if (_musicSource != null && _musicSource.isPlaying && !_musicPaused)
                StartFade(_musicVolume, 0.15f);

            SaveManager.Data.MusicVolume = _musicVolume;
            SaveManager.Data.SfxVolume = _sfxVolume;
            SaveManager.Save();
        }

        /// <summary>
        /// Joue cadeau + étoile + go en décalé et retourne le rapport des clips
        /// trouvés/manquants (aussi envoyé dans la console).
        /// </summary>
        public string TestSounds()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[AudioManager] Test des sons :");
            foreach (KeyValuePair<string, string> entry in ClipFiles)
            {
                bool ok = _clips.ContainsKey(entry.Key);
                sb.AppendLine((ok ? "  OK       " : "  MANQUANT ") + entry.Key + " -> Audio/" + entry.Value);
            }
            sb.AppendLine("Volumes : musique=" + _musicVolume.ToString("0.00") +
                          " effets=" + _sfxVolume.ToString("0.00"));
            string report = sb.ToString();
            Debug.Log(report);
            StartCoroutine(PlayTestSequence());
            return report;
        }

        private IEnumerator PlayTestSequence()
        {
            PlaySfx("gift");
            yield return new WaitForSecondsRealtime(0.35f);
            PlaySfx("star");
            yield return new WaitForSecondsRealtime(0.35f);
            PlaySfx("go");
        }
    }
}
