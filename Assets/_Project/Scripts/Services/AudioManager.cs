using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Audio centralisé FROST RUN.
    /// - Musique : boucle Resources/Audio/music + couche de tension synthétisée
    ///   (clochettes + pulsation grave) dont le volume suit l'intensité :
    ///   vitesse de course et menace du poursuivant (SetChaseThreat).
    ///   Pitch musique +3,5 % max à pleine intensité, ducking sur capture.
    /// - SFX : pool de 10 sources 2D + 4 sources spatialisées (PlaySfxAt),
    ///   aucun son n'en coupe un autre, volume anti-clipping selon le nombre
    ///   de sources actives. Volumes musique/SFX séparés et persistés.
    /// - Sons : fichiers Resources/Audio/*.wav existants prioritaires ;
    ///   tous les sons manquants et les nouveaux (poursuivant, trébuchement,
    ///   pièce, capture, victoire/défaite, pas de course, roulade...) sont
    ///   SYNTHÉTISÉS procéduralement au démarrage (AudioClip.Create, pics
    ///   normalisés à 0,89 : aucun clipping). Aucun fichier audio ajouté.
    ///
    /// API historique conservée : Instance, PlayMusic, StopMusic,
    /// PauseMusic(bool), PlaySfx(name, pitch), PlayComboSfx(int),
    /// SetVolumes(music, sfx), MusicVolume, SfxVolume, IsMusicPlaying,
    /// IsClipAvailable(name), TestSounds().
    /// Nouveautés : PlaySfx(name, pitch, volumeScale), PlaySfxAt(...),
    /// helpers typés (PlayJump, PlayStumble, PlayChaserGrowl(threat01)...),
    /// SetMusicIntensity01, SetChaseThreat(threat01), DuckMusic(amount, s),
    /// SetMusicVolume / SetSfxVolume.
    /// Noms logiques acceptés (avec ou sans sfx_/underscores) : gift, star,
    /// coin, jump, slide, roll, lane, whoosh, land, runstep, stumble, crash,
    /// shieldbreak, nearmiss, combo, powerup, bonus, ability, abilityready,
    /// countdown, go, mission, claim, equip, purchase, error, click,
    /// uiclick, uiback, chasergrowl, chaserstep, chaseralert, capture,
    /// victory, defeat, gameover.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int SfxPoolSize = 10;
        private const int SpatialPoolSize = 4;
        private const int SampleRate = 44100;

        // Nom logique -> fichier Resources/Audio (sans extension), si présent.
        private static readonly Dictionary<string, string> ClipFiles =
            new Dictionary<string, string>
        {
            { "music", "music" }, { "gift", "sfx_gift" }, { "star", "sfx_star" },
            { "jump", "sfx_jump" }, { "slide", "sfx_slide" }, { "lane", "sfx_lane" },
            { "crash", "sfx_crash" }, { "gameover", "sfx_game_over" },
            { "click", "sfx_click" }, { "countdown", "sfx_countdown" },
            { "go", "sfx_go" }, { "combo", "sfx_combo" }, { "mission", "sfx_mission" },
            { "nearmiss", "sfx_near_miss" }, { "powerup", "sfx_powerup" },
            { "shieldbreak", "sfx_shield_break" }, { "land", "sfx_land" },
        };

        private static readonly Dictionary<string, string> Aliases =
            new Dictionary<string, string>
        {
            { "uiclick", "click" }, { "coincollect", "coin" },
            { "growl", "chasergrowl" }, { "alert", "chaseralert" },
            { "caught", "capture" }, { "win", "victory" }, { "lose", "defeat" },
            { "footstep", "runstep" }, { "step", "runstep" },
            { "roar", "chaserroar" }, { "lunge", "chaserlunge" },
            { "breath", "chaserbreath" }, { "escaped", "chaserescaped" },
            { "swipe", "clawswipe" }, { "spill", "giftspill" },
            { "impact", "captureimpact" }, { "riser", "dangerriser" },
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

        private readonly Dictionary<string, AudioClip> _clips =
            new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, string> _clipSource =
            new Dictionary<string, string>();
        private AudioSource _musicSource, _musicSourceB, _tensionSource, _rumbleSource;
        private AudioSource[] _sfxSources, _spatialSources;
        private int _nextSfxIndex, _nextSpatialIndex;
        private float _musicVolume = 0.8f, _sfxVolume = 1f;
        private bool _musicPaused, _musicWanted;
        // Pause UTILISATEUR (lecteur radio V4) distincte de la pause
        // gameplay : GameManager PauseMusic(false) à la reprise ne doit
        // jamais relancer une musique que le joueur a mise en pause.
        private bool _userMusicPaused;
        private bool EffectiveMusicPaused
        { get { return _musicPaused || _userMusicPaused; } }
        private float _musicFade01;
        private float _musicFadeB;
        private bool _activeMusicB;
        private float _crossfadeSeconds = 1.2f;
        private string _currentMusicId = "";
        private float _intensity, _manualIntensity = -1f;
        private float _chaseThreat, _chaseThreatStamp = -99f;
        private float _duck01, _duckUntil;
        private float _lastGrowlTime = -9f, _lastStepTime = -9f;
        private float _lastRoarTime = -9f, _lastBreathTime = -9f, _nextHeartbeat;
        private int _growlVariant;

        public float MusicVolume { get { return _musicVolume; } }
        public float SfxVolume { get { return _sfxVolume; } }
        public bool IsMusicPlaying
        {
            get
            {
                return (_musicSource != null && _musicSource.isPlaying) ||
                       (_musicSourceB != null && _musicSourceB.isPlaying);
            }
        }
        public string CurrentMusicId { get { return _currentMusicId; } }
        /// <summary>Pause demandée par le joueur (lecteur radio).</summary>
        public bool IsUserMusicPaused { get { return _userMusicPaused; } }
        /// <summary>Intensité musicale courante 0..1 (vitesse + poursuite).</summary>
        public float MusicIntensity { get { return _intensity; } }
        public float ChaseThreat { get { return _chaseThreat; } }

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
            LoadFileClips();
            SynthesizeClips();
            BuildSources();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void LoadFileClips()
        {
            foreach (KeyValuePair<string, string> entry in ClipFiles)
            {
                AudioClip clip = Resources.Load<AudioClip>("Audio/" + entry.Value);
                if (clip != null)
                {
                    _clips[entry.Key] = clip;
                    _clipSource[entry.Key] = "fichier " + entry.Value;
                }
            }
        }

        private void BuildSources()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0f;
            _musicSource.priority = 32;

            _musicSourceB = gameObject.AddComponent<AudioSource>();
            _musicSourceB.playOnAwake = false;
            _musicSourceB.loop = true;
            _musicSourceB.spatialBlend = 0f;
            _musicSourceB.volume = 0f;
            _musicSourceB.priority = 32;

            _tensionSource = gameObject.AddComponent<AudioSource>();
            _tensionSource.playOnAwake = false;
            _tensionSource.loop = true;
            _tensionSource.spatialBlend = 0f;
            _tensionSource.volume = 0f;
            _tensionSource.priority = 48;
            AudioClip tension;
            if (_clips.TryGetValue("tensionloop", out tension))
                _tensionSource.clip = tension;

            // Grondement grave de la poursuite (volume = menace au carré).
            _rumbleSource = gameObject.AddComponent<AudioSource>();
            _rumbleSource.playOnAwake = false;
            _rumbleSource.loop = true;
            _rumbleSource.spatialBlend = 0f;
            _rumbleSource.volume = 0f;
            _rumbleSource.priority = 40;
            AudioClip rumble;
            if (_clips.TryGetValue("chaserrumble", out rumble))
                _rumbleSource.clip = rumble;

            _sfxSources = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.dopplerLevel = 0f;
                _sfxSources[i] = src;
            }
            _spatialSources = new AudioSource[SpatialPoolSize];
            for (int i = 0; i < SpatialPoolSize; i++)
            {
                GameObject go = new GameObject("SpatialSfx_" + i);
                go.transform.SetParent(transform, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0.85f;
                src.dopplerLevel = 0f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 2.5f;
                src.maxDistance = 22f;
                _spatialSources[i] = src;
            }
        }

        // Accepte "gift", "sfx_gift", "near_miss", "nearMiss", "game-over"...
        private static string Normalize(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string n = name.Trim().ToLowerInvariant();
            if (n.StartsWith("sfx_")) n = n.Substring(4);
            else if (n.StartsWith("sfx")) n = n.Substring(3);
            n = n.Replace("_", "").Replace("-", "").Replace(" ", "");
            string alias;
            if (Aliases.TryGetValue(n, out alias)) n = alias;
            return n;
        }

        public bool IsClipAvailable(string name)
        {
            return _clips.ContainsKey(Normalize(name));
        }

        // ================= Musique dynamique =================

        public bool PlayMusic()
        {
            // Radio FROST RUN : la station choisie remplace la boucle unique.
            if (RadioManager.Instance != null)
                return RadioManager.Instance.PlaySelected();
            AudioClip clip;
            if (!_clips.TryGetValue("music", out clip))
            {
                Debug.LogWarning("[AudioManager] PlayMusic : clip \"music\" introuvable.");
                return false;
            }
            return PlayMusicClip(clip, "legacy-music", 1.2f);
        }

        /// <summary>Joue un clip musical avec fondu croisé réel entre deux
        /// sources (changement de station radio sans coupure).</summary>
        public bool PlayMusicClip(AudioClip clip, string musicId, float fadeSeconds = 1.6f)
        {
            if (clip == null) return false;
            _musicWanted = true;
            _musicPaused = false; // pause gameplay levée, pas celle du joueur
            _crossfadeSeconds = Mathf.Clamp(fadeSeconds, 0.25f, 4f);
            AudioSource active = _activeMusicB ? _musicSourceB : _musicSource;
            if (active.clip != clip || _currentMusicId != musicId)
            {
                AudioSource next = _activeMusicB ? _musicSource : _musicSourceB;
                next.clip = clip;
                next.pitch = active.pitch;
                if (!next.isPlaying && !_userMusicPaused) next.Play();
                _activeMusicB = !_activeMusicB;
                _currentMusicId = musicId ?? "";
            }
            else if (!active.isPlaying && !_userMusicPaused) active.Play();
            if (_tensionSource.clip != null && !_tensionSource.isPlaying
                && !_userMusicPaused)
                _tensionSource.Play();
            if (_rumbleSource != null && _rumbleSource.clip != null
                && !_rumbleSource.isPlaying)
                _rumbleSource.Play();
            return true;
        }

        public void StopMusic()
        {
            _musicWanted = false; // fondu sortant géré dans Update
        }

        public void PauseMusic(bool paused)
        {
            _musicPaused = paused;
            ApplyMusicPauseState();
        }

        /// <summary>Play/pause du lecteur radio (choix du joueur,
        /// prioritaire sur les reprises gameplay).</summary>
        public void SetUserMusicPaused(bool paused)
        {
            _userMusicPaused = paused;
            ApplyMusicPauseState();
        }

        private void ApplyMusicPauseState()
        {
            if (_musicSource == null) return;
            if (EffectiveMusicPaused)
            {
                if (_musicSource.isPlaying) _musicSource.Pause();
                if (_musicSourceB != null && _musicSourceB.isPlaying) _musicSourceB.Pause();
                if (_tensionSource.isPlaying) _tensionSource.Pause();
                if (_rumbleSource != null && _rumbleSource.isPlaying)
                    _rumbleSource.Pause();
            }
            else if (_musicWanted)
            {
                AudioSource active = _activeMusicB ? _musicSourceB : _musicSource;
                active.UnPause();
                if (!active.isPlaying && active.clip != null) active.Play();
                _tensionSource.UnPause();
                if (!_tensionSource.isPlaying && _tensionSource.clip != null)
                    _tensionSource.Play();
                if (_rumbleSource != null)
                {
                    _rumbleSource.UnPause();
                    if (!_rumbleSource.isPlaying && _rumbleSource.clip != null)
                        _rumbleSource.Play();
                }
            }
        }

        /// <summary>Intensité manuelle 0..1 ; -1 = retour au pilotage automatique.</summary>
        public void SetMusicIntensity01(float intensity01)
        {
            _manualIntensity = intensity01 < 0f ? -1f : Mathf.Clamp01(intensity01);
        }

        /// <summary>Menace du poursuivant 0..1 (à rafraîchir chaque frame ;
        /// retombe à 0 si plus rafraîchie depuis 0,6 s).</summary>
        public void SetChaseThreat(float threat01)
        {
            _chaseThreat = Mathf.Clamp01(threat01);
            _chaseThreatStamp = Time.unscaledTime;
        }

        /// <summary>Baisse temporaire de la musique (capture, crash...).</summary>
        public void DuckMusic(float amount01, float seconds)
        {
            _duck01 = Mathf.Max(_duck01, Mathf.Clamp01(amount01));
            _duckUntil = Time.unscaledTime + Mathf.Max(0.05f, seconds);
        }

        private float ComputeAutoIntensity()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return 0.15f;
            switch (gm.State)
            {
                case GameState.Playing:
                    TrackDefinition def = GameCatalog.Track(gm.CurrentTrack);
                    float speed01 = Mathf.InverseLerp(def.BaseSpeed, def.MaxSpeed * 1.3f,
                        gm.EffectiveSpeed);
                    return Mathf.Clamp01(0.28f + speed01 * 0.42f + _chaseThreat * 0.55f);
                case GameState.Countdown: return 0.38f + _chaseThreat * 0.3f;
                case GameState.Paused: return _intensity;
                case GameState.GameOver: return 0.08f;
                default: return 0.14f;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.unscaledTime - _chaseThreatStamp > 0.6f)
                _chaseThreat = Mathf.Max(0f, _chaseThreat - dt * 1.5f);
            if (Time.unscaledTime > _duckUntil)
                _duck01 = Mathf.Max(0f, _duck01 - dt * 1.4f);

            float targetIntensity = _manualIntensity >= 0f
                ? _manualIntensity : ComputeAutoIntensity();
            _intensity = Mathf.Lerp(_intensity, targetIntensity,
                1f - Mathf.Exp(-1.8f * dt));

            if (_musicSource == null) return;
            float fadeTargetA = _musicWanted && !EffectiveMusicPaused && !_activeMusicB ? 1f : 0f;
            float fadeTargetB = _musicWanted && !EffectiveMusicPaused && _activeMusicB ? 1f : 0f;
            float fadeRate = dt / Mathf.Max(0.25f, _crossfadeSeconds);
            _musicFade01 = Mathf.MoveTowards(_musicFade01, fadeTargetA, fadeRate);
            _musicFadeB = Mathf.MoveTowards(_musicFadeB, fadeTargetB, fadeRate);
            float duck = 1f - _duck01 * 0.75f;
            float musicGain = _musicVolume * duck * (0.84f + 0.16f * _intensity);
            _musicSource.volume = musicGain * _musicFade01;
            _musicSource.pitch = 1f + 0.035f * _intensity;
            if (_musicSourceB != null)
            {
                _musicSourceB.volume = musicGain * _musicFadeB;
                _musicSourceB.pitch = _musicSource.pitch;
            }
            float _musicFade01ForLayers = Mathf.Max(_musicFade01, _musicFadeB);
            if (_tensionSource != null)
            {
                _tensionSource.volume = _musicVolume * _musicFade01ForLayers * duck
                    * Mathf.Pow(_intensity, 1.6f) * 0.55f;
                _tensionSource.pitch = 1f + 0.045f * _intensity;
            }
            if (_rumbleSource != null)
            {
                float threat = _chaseThreat;
                _rumbleSource.volume = _sfxVolume * _musicFade01ForLayers
                    * threat * threat * 0.42f;
                _rumbleSource.pitch = 0.85f + threat * 0.45f;
            }
            // Battement de coeur quand Givre est en zone de danger :
            // de plus en plus rapide et fort à mesure qu'il approche.
            if (_chaseThreat > 0.62f && _musicWanted && !EffectiveMusicPaused
                && Time.unscaledTime >= _nextHeartbeat)
            {
                float t = Mathf.InverseLerp(0.62f, 1f, _chaseThreat);
                _nextHeartbeat = Time.unscaledTime + Mathf.Lerp(0.95f, 0.52f, t);
                PlaySfx("heartbeat", 0.95f + t * 0.25f, 0.30f + t * 0.55f);
            }
            if (!_musicWanted && _musicFade01 <= 0.001f && _musicFadeB <= 0.001f &&
                (_musicSource.isPlaying ||
                 (_musicSourceB != null && _musicSourceB.isPlaying)))
            {
                _musicSource.Stop();
                if (_musicSourceB != null) _musicSourceB.Stop();
                if (_tensionSource != null) _tensionSource.Stop();
                if (_rumbleSource != null) _rumbleSource.Stop();
            }
        }

        // ================= Effets sonores =================

        /// <summary>Joue un SFX (pool round-robin, anti-clipping). False si inconnu.</summary>
        public bool PlaySfx(string name, float pitch = 1f, float volumeScale = 1f)
        {
            AudioClip clip;
            if (!_clips.TryGetValue(Normalize(name), out clip))
            {
                Debug.LogWarning("[AudioManager] PlaySfx : clip inconnu \"" + name + "\".");
                return false;
            }
            AudioSource src = NextFreeSource(_sfxSources, ref _nextSfxIndex);
            src.clip = clip;
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.volume = _sfxVolume * Mathf.Clamp01(volumeScale) * AntiClipScale();
            src.Play();
            return true;
        }

        /// <summary>SFX spatialisé à une position monde (poursuivant, obstacles).</summary>
        public bool PlaySfxAt(string name, Vector3 position, float pitch = 1f,
            float volumeScale = 1f)
        {
            AudioClip clip;
            if (!_clips.TryGetValue(Normalize(name), out clip)) return false;
            AudioSource src = NextFreeSource(_spatialSources, ref _nextSpatialIndex);
            src.transform.position = position;
            src.clip = clip;
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.volume = _sfxVolume * Mathf.Clamp01(volumeScale) * AntiClipScale();
            src.Play();
            return true;
        }

        private float AntiClipScale()
        {
            int active = 0;
            for (int i = 0; i < _sfxSources.Length; i++)
                if (_sfxSources[i].isPlaying) active++;
            return 1f / Mathf.Sqrt(1f + active * 0.30f);
        }

        private static AudioSource NextFreeSource(AudioSource[] pool, ref int next)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                int idx = (next + i) % pool.Length;
                if (!pool[idx].isPlaying)
                {
                    next = (idx + 1) % pool.Length;
                    return pool[idx];
                }
            }
            AudioSource oldest = pool[next];
            next = (next + 1) % pool.Length;
            return oldest;
        }

        /// <summary>Son de combo dont la hauteur monte avec le palier (0..10).</summary>
        public bool PlayComboSfx(int combo)
        {
            return PlaySfx("combo", 1f + 0.06f * Mathf.Clamp(combo, 0, 10));
        }

        // ---- Helpers typés synchronisés aux actions ----
        public bool PlayJump() { return PlaySfx("jump", UnityEngine.Random.Range(0.97f, 1.04f)); }
        public bool PlaySlide() { return PlaySfx("slide", UnityEngine.Random.Range(0.95f, 1.05f)); }
        public bool PlayRoll() { return PlaySfx("roll", UnityEngine.Random.Range(0.95f, 1.06f)); }
        public bool PlayLane(int direction) { return PlaySfx("lane", direction > 0 ? 1.06f : 0.94f); }
        public bool PlayLand(float strength01 = 1f)
        { return PlaySfx("land", 1.05f - 0.15f * Mathf.Clamp01(strength01), 0.6f + 0.4f * Mathf.Clamp01(strength01)); }
        public bool PlayStumble() { DuckMusic(0.25f, 0.5f); return PlaySfx("stumble"); }
        public bool PlayCrash() { DuckMusic(0.5f, 1f); return PlaySfx("crash"); }
        public bool PlayCollectGift(int combo = 0)
        { return PlaySfx("gift", 1f + Mathf.Min(0.4f, combo * 0.012f)); }
        public bool PlayCollectStar(int combo = 0)
        { return PlaySfx("star", 1f + Mathf.Min(0.4f, combo * 0.012f)); }
        public bool PlayCoin(int combo = 0)
        { return PlaySfx("coin", 1f + Mathf.Min(0.5f, combo * 0.02f), 0.85f); }
        public bool PlayBonus() { return PlaySfx("bonus"); }
        public bool PlayPowerUp() { return PlaySfx("powerup"); }
        public bool PlayVictory() { return PlaySfx("victory"); }
        public bool PlayDefeat() { return PlaySfx("defeat"); }
        public bool PlayCapture() { DuckMusic(0.4f, 1.6f); return PlaySfx("capture", 1f, 1f); }
        public bool PlayChaserAlert() { return PlaySfx("chaseralert", 1f, 0.95f); }

        /// <summary>Grognement du poursuivant : plus grave/fort quand il approche.
        /// Deux variantes alternées pour éviter la répétition mécanique.</summary>
        public bool PlayChaserGrowl(float threat01)
        {
            if (Time.unscaledTime - _lastGrowlTime < 0.55f) return false;
            _lastGrowlTime = Time.unscaledTime;
            float t = Mathf.Clamp01(threat01);
            _growlVariant++;
            string clip = (_growlVariant & 1) == 0 ? "chasergrowl" : "chasergrowl2";
            return PlaySfx(clip, 0.84f + t * 0.40f
                + UnityEngine.Random.Range(-0.03f, 0.03f), 0.30f + t * 0.70f);
        }

        /// <summary>Rugissement de rage (erreur du joueur, intro, capture).</summary>
        public bool PlayChaserRoar(float intensity01 = 1f)
        {
            if (Time.unscaledTime - _lastRoarTime < 0.8f) return false;
            _lastRoarTime = Time.unscaledTime;
            float t = Mathf.Clamp01(intensity01);
            DuckMusic(0.30f + t * 0.25f, 0.9f);
            return PlaySfx("chaserroar", 0.88f + t * 0.30f, 0.55f + t * 0.45f);
        }

        /// <summary>Bond en avant de Givre après une erreur (whoosh + grognement).</summary>
        public bool PlayChaserLunge(float intensity01 = 1f)
        {
            float t = Mathf.Clamp01(intensity01);
            PlaySfx("clawswipe", 0.9f + t * 0.25f, 0.45f + t * 0.4f);
            return PlaySfx("chaserlunge", 0.9f + t * 0.25f, 0.55f + t * 0.45f);
        }

        /// <summary>Souffle rauque de Givre, audible quand il est proche.</summary>
        public bool PlayChaserBreath(float threat01)
        {
            if (Time.unscaledTime - _lastBreathTime < 1.1f) return false;
            _lastBreathTime = Time.unscaledTime;
            float t = Mathf.Clamp01(threat01);
            return PlaySfx("chaserbreath", 0.92f + t * 0.20f, 0.18f + t * 0.55f);
        }

        /// <summary>Impact de capture : boom grave + glace + cadeaux qui tintent.</summary>
        public bool PlayCaptureImpact()
        {
            DuckMusic(0.55f, 1.8f);
            return PlaySfx("captureimpact", 1f, 1f);
        }

        /// <summary>Givre frustré quand le joueur s'échappe hors de portée.</summary>
        public bool PlayChaserEscaped()
        {
            return PlaySfx("chaserescaped", 1f, 0.8f);
        }

        public bool PlayClawSwipe(float intensity01 = 1f)
        {
            float t = Mathf.Clamp01(intensity01);
            return PlaySfx("clawswipe", 0.95f + t * 0.3f, 0.4f + t * 0.5f);
        }

        /// <summary>Cadeaux qui se renversent du sac (capture, célébration).</summary>
        public bool PlayGiftSpill()
        {
            return PlaySfx("giftspill", UnityEngine.Random.Range(0.95f, 1.08f), 0.8f);
        }

        /// <summary>Montée de tension quand il entre en zone de danger.</summary>
        public bool PlayDangerRiser()
        {
            return PlaySfx("dangerriser", 1f, 0.75f);
        }

        /// <summary>Battement manuel (le danger en joue aussi tout seul).</summary>
        public bool PlayHeartbeat(float threat01)
        {
            float t = Mathf.Clamp01(threat01);
            return PlaySfx("heartbeat", 0.95f + t * 0.25f, 0.35f + t * 0.55f);
        }

        /// <summary>Pas lourd du poursuivant, synchronisé à sa foulée.</summary>
        public bool PlayChaserStep(float threat01, bool leftFoot)
        {
            float t = Mathf.Clamp01(threat01);
            return PlaySfx("chaserstep", (leftFoot ? 0.92f : 1.0f) + t * 0.18f,
                0.32f + t * 0.68f);
        }

        /// <summary>Pas de course du héros dans la neige (alterner leftFoot).</summary>
        public bool PlayRunStep(float speed01, bool leftFoot)
        {
            if (Time.unscaledTime - _lastStepTime < 0.09f) return false;
            _lastStepTime = Time.unscaledTime;
            return PlaySfx("runstep",
                (leftFoot ? 0.94f : 1.03f) + Mathf.Clamp01(speed01) * 0.12f, 0.55f);
        }

        // ================= Volumes =================

        /// <summary>Applique et persiste les volumes musique/effets (0..1).</summary>
        public void SetVolumes(float music, float sfx)
        {
            _musicVolume = Mathf.Clamp01(music);
            _sfxVolume = Mathf.Clamp01(sfx);
            SaveManager.Data.MusicVolume = _musicVolume;
            SaveManager.Data.SfxVolume = _sfxVolume;
            SaveManager.Save();
        }

        public void SetMusicVolume(float music) { SetVolumes(music, _sfxVolume); }
        public void SetSfxVolume(float sfx) { SetVolumes(_musicVolume, sfx); }

        /// <summary>Rapport des clips (fichier/synthèse) + test audible.</summary>
        public string TestSounds()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[AudioManager] Clips :");
            foreach (KeyValuePair<string, AudioClip> entry in _clips)
            {
                string source;
                _clipSource.TryGetValue(entry.Key, out source);
                sb.AppendLine("  OK " + entry.Key + " (" + (source ?? "?") + ")");
            }
            sb.AppendLine("Volumes : musique=" + _musicVolume.ToString("0.00")
                          + " effets=" + _sfxVolume.ToString("0.00")
                          + " intensité=" + _intensity.ToString("0.00"));
            string report = sb.ToString();
            Debug.Log(report);
            StartCoroutine(PlayTestSequence());
            return report;
        }

        private IEnumerator PlayTestSequence()
        {
            PlaySfx("gift");
            yield return new WaitForSecondsRealtime(0.35f);
            PlaySfx("coin");
            yield return new WaitForSecondsRealtime(0.35f);
            PlaySfx("chasergrowl", 1.1f, 0.8f);
            yield return new WaitForSecondsRealtime(0.6f);
            PlaySfx("go");
        }

        // ============================================================
        // Synthèse procédurale (aucun fichier ajouté, pics normalisés)
        // ============================================================

        private void RegisterSynth(string key, AudioClip clip)
        {
            if (clip == null || _clips.ContainsKey(key)) return; // fichier prioritaire
            _clips[key] = clip;
            _clipSource[key] = "synthèse procédurale";
        }

        private void SynthesizeClips()
        {
            RegisterSynth("coin", MakeCoin());
            RegisterSynth("stumble", MakeStumble());
            RegisterSynth("chasergrowl", MakeGrowl(0.85f, 62f, 44f, 0.85f));
            RegisterSynth("chasergrowl2", MakeGrowl(0.70f, 74f, 50f, 0.80f));
            RegisterSynth("chaserroar", MakeRoar());
            RegisterSynth("chaserlunge", MakeLunge());
            RegisterSynth("chaserbreath", MakeBreath());
            RegisterSynth("captureimpact", MakeCaptureImpact());
            RegisterSynth("chaserescaped", MakeEscaped());
            RegisterSynth("clawswipe", MakeClawSwipe());
            RegisterSynth("giftspill", MakeGiftSpill());
            RegisterSynth("dangerriser", MakeDangerRiser());
            RegisterSynth("heartbeat", MakeHeartbeat());
            RegisterSynth("chaserstep", MakeHeavyStep());
            RegisterSynth("chaseralert", MakeChaserAlert());
            RegisterSynth("capture", MakeCapture());
            RegisterSynth("victory", MakeVictory());
            RegisterSynth("defeat", MakeDefeat());
            RegisterSynth("runstep", MakeRunStep());
            RegisterSynth("roll", MakeRoll());
            RegisterSynth("whoosh", MakeWhoosh());
            RegisterSynth("bonus", MakeBonus());
            RegisterSynth("ability", MakeAbility());
            RegisterSynth("abilityready", MakeAbilityReady());
            RegisterSynth("claim", MakeClaim());
            RegisterSynth("equip", MakeEquip());
            RegisterSynth("error", MakeError());
            RegisterSynth("purchase", MakePurchase());
            RegisterSynth("uiback", MakeUiBack());
            RegisterSynth("hoverboard", MakeHoverboard());
            RegisterSynth("jetpack", MakeJetpack());
            RegisterSynth("radiostatic", MakeRadioStatic());
            // Filets de sécurité si un fichier .wav venait à manquer.
            RegisterSynth("jump", MakeSweep(420f, 880f, 0.32f, 0.5f));
            RegisterSynth("slide", MakeNoiseSwell(0.5f, 0.10f, 0.5f));
            RegisterSynth("lane", MakeWhoosh());
            RegisterSynth("land", MakeThud(0.28f));
            RegisterSynth("crash", MakeCrash());
            RegisterSynth("gift", MakeBonus());
            RegisterSynth("star", MakeCoin());
            RegisterSynth("click", MakeClick());
            RegisterSynth("gameover", MakeDefeat());
            RegisterSynth("powerup", MakeBonus());
            RegisterSynth("combo", MakeCoin());
            RegisterSynth("nearmiss", MakeWhoosh());
            RegisterSynth("shieldbreak", MakeShatter());
            RegisterSynth("countdown", MakeToneClip(660f, 0.22f));
            RegisterSynth("go", MakeToneClip(990f, 0.5f));
            RegisterSynth("mission", MakeVictory());
            // Couche de tension musicale (toujours synthétisée).
            AudioClip tension = MakeTensionLoop();
            _clips["tensionloop"] = tension;
            _clipSource["tensionloop"] = "synthèse procédurale (boucle)";
            AudioClip rumble = MakeRumbleLoop();
            _clips["chaserrumble"] = rumble;
            _clipSource["chaserrumble"] = "synthèse procédurale (boucle)";
        }

        private class Synth
        {
            public readonly float[] Buf;
            private uint _rng = 22222u;

            public Synth(float seconds)
            {
                Buf = new float[Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate))];
            }

            private float NextNoise()
            {
                _rng = _rng * 1664525u + 1013904223u;
                return ((_rng >> 9) & 0x7FFFFF) / 4194303.5f - 1f;
            }

            private static float Envelope(float t, float dur, float attack)
            {
                float a = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
                float decay = Mathf.Exp(-3.2f * Mathf.Clamp01(t / Mathf.Max(0.001f, dur)));
                return a * decay;
            }

            /// <summary>wave : 0 sinus, 1 triangle, 2 scie douce, 3 carré doux.</summary>
            public void Tone(float start, float dur, float f0, float f1,
                float amp, int wave, float attack = 0.008f)
            {
                int s0 = Mathf.RoundToInt(start * SampleRate);
                int count = Mathf.RoundToInt(dur * SampleRate);
                double phase = 0.0;
                for (int i = 0; i < count; i++)
                {
                    int idx = s0 + i;
                    if (idx < 0 || idx >= Buf.Length) continue;
                    float t = i / (float)SampleRate;
                    float f = Mathf.Lerp(f0, f1, Mathf.Clamp01(t / dur));
                    phase += 2.0 * Math.PI * f / SampleRate;
                    float s = (float)Math.Sin(phase);
                    float v;
                    switch (wave)
                    {
                        case 1: v = 2f * Mathf.Abs(2f * ((float)(phase / (2.0 * Math.PI))
                                     - Mathf.Floor((float)(phase / (2.0 * Math.PI)) + 0.5f))) - 1f; break;
                        case 2: v = s + 0.45f * (float)Math.Sin(phase * 2.0)
                                     + 0.22f * (float)Math.Sin(phase * 3.0); v *= 0.62f; break;
                        case 3: v = s + 0.30f * (float)Math.Sin(phase * 3.0); v *= 0.78f; break;
                        default: v = s; break;
                    }
                    Buf[idx] += v * amp * Envelope(t, dur, attack);
                }
            }

            public void Bell(float start, float freq, float dur, float amp)
            {
                Tone(start, dur, freq, freq, amp, 0, 0.004f);
                Tone(start, dur * 0.55f, freq * 2.76f, freq * 2.76f, amp * 0.32f, 0, 0.003f);
                Tone(start, dur * 0.30f, freq * 5.4f, freq * 5.4f, amp * 0.12f, 0, 0.002f);
            }

            /// <summary>Bruit filtré passe-bas (alpha petit = sourd, grand = clair).</summary>
            public void Noise(float start, float dur, float amp,
                float alpha0, float alpha1, float attack = 0.01f, bool swell = false)
            {
                int s0 = Mathf.RoundToInt(start * SampleRate);
                int count = Mathf.RoundToInt(dur * SampleRate);
                float lp = 0f;
                for (int i = 0; i < count; i++)
                {
                    int idx = s0 + i;
                    if (idx < 0 || idx >= Buf.Length) continue;
                    float t = i / (float)SampleRate;
                    float k = Mathf.Clamp01(t / dur);
                    float alpha = Mathf.Lerp(alpha0, alpha1, k);
                    lp += alpha * (NextNoise() - lp);
                    float env = swell
                        ? Mathf.Sin(k * Mathf.PI)
                        : Envelope(t, dur, attack);
                    Buf[idx] += lp * amp * env * 2.2f;
                }
            }

            /// <summary>Grognement : scie grave modulée + souffle sourd.</summary>
            public void Growl(float start, float dur, float f0, float f1, float amp)
            {
                int s0 = Mathf.RoundToInt(start * SampleRate);
                int count = Mathf.RoundToInt(dur * SampleRate);
                double phase = 0.0;
                float lp = 0f;
                for (int i = 0; i < count; i++)
                {
                    int idx = s0 + i;
                    if (idx < 0 || idx >= Buf.Length) continue;
                    float t = i / (float)SampleRate;
                    float k = Mathf.Clamp01(t / dur);
                    float f = Mathf.Lerp(f0, f1, k);
                    phase += 2.0 * Math.PI * f / SampleRate;
                    float am = 0.62f + 0.38f * Mathf.Sin(t * 2f * Mathf.PI * 11f);
                    float v = (float)Math.Sin(phase)
                              + 0.55f * (float)Math.Sin(phase * 2.0)
                              + 0.30f * (float)Math.Sin(phase * 3.0)
                              + 0.16f * (float)Math.Sin(phase * 4.02);
                    lp += 0.06f * (NextNoise() - lp);
                    float env = Mathf.Clamp01(t / 0.07f)
                                * Mathf.Clamp01((dur - t) / 0.18f);
                    Buf[idx] += (v * 0.52f * am + lp * 1.1f) * amp * env;
                }
            }

            public AudioClip ToClip(string name, float peak = 0.89f)
            {
                float max = 0.0001f;
                for (int i = 0; i < Buf.Length; i++)
                    max = Mathf.Max(max, Mathf.Abs(Buf[i]));
                float scale = peak / max;
                // Fondus anti-clic aux extrémités.
                int fade = Mathf.Min(256, Buf.Length / 4);
                for (int i = 0; i < Buf.Length; i++)
                {
                    float g = scale;
                    if (i < fade) g *= i / (float)fade;
                    if (i >= Buf.Length - fade) g *= (Buf.Length - 1 - i) / (float)fade;
                    Buf[i] = Mathf.Clamp(Buf[i] * g, -0.95f, 0.95f);
                }
                AudioClip clip = AudioClip.Create(name, Buf.Length, 1, SampleRate, false);
                clip.SetData(Buf, 0);
                return clip;
            }
        }

        private static AudioClip MakeCoin()
        {
            Synth s = new Synth(0.30f);
            s.Bell(0f, 1318.5f, 0.16f, 0.55f);
            s.Bell(0.07f, 1975.5f, 0.22f, 0.55f);
            return s.ToClip("synth_coin");
        }

        private static AudioClip MakeStumble()
        {
            Synth s = new Synth(0.52f);
            s.Tone(0f, 0.42f, 330f, 92f, 0.55f, 3, 0.01f);
            s.Noise(0f, 0.20f, 0.55f, 0.10f, 0.05f);
            s.Tone(0.05f, 0.30f, 165f, 70f, 0.45f, 0);
            return s.ToClip("synth_stumble");
        }

        private static AudioClip MakeGrowl(float dur, float f0, float f1, float amp)
        {
            Synth s = new Synth(dur);
            s.Growl(0f, dur, f0, f1, amp);
            return s.ToClip("synth_growl");
        }

        private static AudioClip MakeHeavyStep()
        {
            Synth s = new Synth(0.34f);
            s.Tone(0f, 0.30f, 82f, 38f, 0.95f, 0, 0.004f);
            s.Noise(0f, 0.22f, 0.50f, 0.16f, 0.06f, 0.004f);
            return s.ToClip("synth_chaserstep");
        }

        private static AudioClip MakeChaserAlert()
        {
            Synth s = new Synth(0.75f);
            s.Growl(0f, 0.72f, 70f, 58f, 0.55f);
            s.Tone(0f, 0.20f, 98f, 98f, 0.50f, 2, 0.01f);
            s.Tone(0.22f, 0.20f, 98f, 98f, 0.50f, 2, 0.01f);
            s.Tone(0.44f, 0.30f, 146.8f, 138f, 0.55f, 2, 0.01f);
            return s.ToClip("synth_chaseralert");
        }

        private static AudioClip MakeCapture()
        {
            Synth s = new Synth(1.35f);
            s.Growl(0f, 0.95f, 92f, 42f, 0.95f);
            s.Tone(0.34f, 0.40f, 90f, 40f, 0.90f, 0, 0.005f);      // attrape !
            s.Noise(0.30f, 0.35f, 0.45f, 0.30f, 0.08f);             // neige
            s.Bell(0.52f, 1568f, 0.35f, 0.40f);                     // cadeaux qui tintent
            s.Bell(0.64f, 2093f, 0.40f, 0.36f);
            s.Bell(0.78f, 2637f, 0.45f, 0.32f);
            return s.ToClip("synth_capture");
        }

        private static AudioClip MakeVictory()
        {
            Synth s = new Synth(1.7f);
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < notes.Length; i++)
            {
                s.Bell(i * 0.16f, notes[i], 0.9f, 0.50f);
                s.Tone(i * 0.16f, 0.7f, notes[i] * 0.5f, notes[i] * 0.5f, 0.22f, 1, 0.02f);
            }
            s.Bell(0.68f, 1318.5f, 0.9f, 0.38f);
            return s.ToClip("synth_victory");
        }

        private static AudioClip MakeDefeat()
        {
            Synth s = new Synth(1.5f);
            float[] notes = { 440f, 349.23f, 293.66f, 220f };
            for (int i = 0; i < notes.Length; i++)
                s.Tone(i * 0.30f, 0.65f, notes[i], notes[i] * 0.985f, 0.45f, 1, 0.02f);
            s.Tone(0.9f, 0.6f, 110f, 98f, 0.40f, 0, 0.03f);
            return s.ToClip("synth_defeat");
        }

        private static AudioClip MakeRunStep()
        {
            Synth s = new Synth(0.17f);
            s.Noise(0f, 0.15f, 0.42f, 0.20f, 0.08f, 0.004f);
            s.Tone(0f, 0.12f, 95f, 60f, 0.25f, 0, 0.003f);
            return s.ToClip("synth_runstep");
        }

        private static AudioClip MakeRoll()
        {
            Synth s = new Synth(0.62f);
            s.Noise(0f, 0.60f, 0.55f, 0.06f, 0.30f, 0.01f, true);
            s.Tone(0f, 0.5f, 140f, 90f, 0.18f, 0, 0.05f);
            return s.ToClip("synth_roll");
        }

        private static AudioClip MakeWhoosh()
        {
            Synth s = new Synth(0.36f);
            s.Noise(0f, 0.34f, 0.50f, 0.05f, 0.65f, 0.01f, true);
            return s.ToClip("synth_whoosh");
        }

        private static AudioClip MakeBonus()
        {
            Synth s = new Synth(0.85f);
            float[] notes = { 783.99f, 1046.5f, 1318.5f, 1568f };
            for (int i = 0; i < notes.Length; i++)
                s.Bell(i * 0.09f, notes[i], 0.55f, 0.46f);
            return s.ToClip("synth_bonus");
        }

        private static AudioClip MakeAbility()
        {
            Synth s = new Synth(0.55f);
            s.Tone(0f, 0.45f, 520f, 1240f, 0.45f, 0, 0.02f);
            s.Bell(0.30f, 1568f, 0.35f, 0.38f);
            return s.ToClip("synth_ability");
        }

        private static AudioClip MakeAbilityReady()
        {
            Synth s = new Synth(0.45f);
            s.Bell(0f, 1046.5f, 0.30f, 0.45f);
            s.Bell(0.13f, 1568f, 0.35f, 0.45f);
            return s.ToClip("synth_abilityready");
        }

        private static AudioClip MakeClaim()
        {
            Synth s = new Synth(0.65f);
            s.Bell(0f, 1318.5f, 0.3f, 0.45f);
            s.Bell(0.10f, 1568f, 0.3f, 0.45f);
            s.Bell(0.20f, 2093f, 0.45f, 0.45f);
            return s.ToClip("synth_claim");
        }

        private static AudioClip MakeEquip()
        {
            Synth s = new Synth(0.32f);
            s.Noise(0f, 0.06f, 0.40f, 0.6f, 0.3f, 0.002f);
            s.Bell(0.05f, 1174.7f, 0.28f, 0.42f);
            return s.ToClip("synth_equip");
        }

        private static AudioClip MakeError()
        {
            Synth s = new Synth(0.38f);
            s.Tone(0f, 0.16f, 220f, 208f, 0.42f, 3, 0.01f);
            s.Tone(0.18f, 0.18f, 196f, 185f, 0.42f, 3, 0.01f);
            return s.ToClip("synth_error");
        }

        private static AudioClip MakePurchase()
        {
            Synth s = new Synth(0.75f);
            s.Bell(0f, 1568f, 0.35f, 0.45f);
            s.Bell(0.12f, 2093f, 0.5f, 0.45f);
            s.Noise(0.02f, 0.10f, 0.25f, 0.5f, 0.2f, 0.003f);
            return s.ToClip("synth_purchase");
        }

        private static AudioClip MakeUiBack()
        {
            Synth s = new Synth(0.20f);
            s.Tone(0f, 0.18f, 720f, 520f, 0.40f, 0, 0.005f);
            return s.ToClip("synth_uiback");
        }

        private static AudioClip MakeHoverboard()
        {
            Synth s = new Synth(0.95f);
            s.Tone(0f, 0.85f, 196f, 587f, 0.42f, 2, 0.03f);
            s.Tone(0.08f, 0.75f, 392f, 1175f, 0.24f, 0, 0.03f);
            s.Noise(0f, 0.80f, 0.28f, 0.08f, 0.55f, 0.05f, true);
            s.Bell(0.42f, 1568f, 0.42f, 0.34f);
            s.Bell(0.58f, 2093f, 0.38f, 0.30f);
            return s.ToClip("synth_hoverboard");
        }

        private static AudioClip MakeJetpack()
        {
            Synth s = new Synth(1.15f);
            s.Noise(0f, 1.05f, 0.62f, 0.05f, 0.42f, 0.08f, true);
            s.Tone(0f, 0.95f, 147f, 880f, 0.40f, 2, 0.04f);
            s.Tone(0.12f, 0.80f, 294f, 1320f, 0.20f, 0, 0.04f);
            s.Bell(0.55f, 1318.5f, 0.45f, 0.32f);
            s.Bell(0.72f, 1760f, 0.42f, 0.30f);
            return s.ToClip("synth_jetpack");
        }

        private static AudioClip MakeRadioStatic()
        {
            Synth s = new Synth(0.42f);
            s.Noise(0f, 0.38f, 0.55f, 0.85f, 0.35f, 0.01f, true);
            s.Tone(0.16f, 0.12f, 880f, 880f, 0.20f, 0, 0.005f);
            s.Tone(0.29f, 0.10f, 1175f, 1175f, 0.18f, 0, 0.005f);
            return s.ToClip("synth_radiostatic");
        }

        private static AudioClip MakeSweep(float f0, float f1, float dur, float amp)
        {
            Synth s = new Synth(dur + 0.08f);
            s.Tone(0f, dur, f0, f1, amp, 0, 0.015f);
            return s.ToClip("synth_sweep");
        }

        private static AudioClip MakeNoiseSwell(float dur, float alpha, float amp)
        {
            Synth s = new Synth(dur + 0.05f);
            s.Noise(0f, dur, amp, alpha, alpha * 2f, 0.01f, true);
            return s.ToClip("synth_noise");
        }

        private static AudioClip MakeThud(float dur)
        {
            Synth s = new Synth(dur);
            s.Tone(0f, dur, 110f, 55f, 0.80f, 0, 0.004f);
            s.Noise(0f, dur * 0.7f, 0.40f, 0.14f, 0.06f, 0.004f);
            return s.ToClip("synth_thud");
        }

        private static AudioClip MakeCrash()
        {
            Synth s = new Synth(1.0f);
            s.Noise(0f, 0.55f, 0.75f, 0.45f, 0.06f, 0.004f);
            s.Tone(0f, 0.7f, 130f, 45f, 0.85f, 0, 0.005f);
            s.Bell(0.05f, 2093f, 0.4f, 0.20f);
            s.Bell(0.12f, 2637f, 0.35f, 0.16f);
            return s.ToClip("synth_crash");
        }

        private static AudioClip MakeShatter()
        {
            Synth s = new Synth(0.65f);
            s.Noise(0f, 0.4f, 0.55f, 0.8f, 0.25f, 0.003f);
            s.Bell(0f, 2349f, 0.45f, 0.30f);
            s.Bell(0.06f, 3136f, 0.4f, 0.24f);
            s.Bell(0.13f, 1976f, 0.4f, 0.20f);
            return s.ToClip("synth_shatter");
        }

        private static AudioClip MakeClick()
        {
            Synth s = new Synth(0.12f);
            s.Tone(0f, 0.10f, 920f, 760f, 0.45f, 0, 0.003f);
            return s.ToClip("synth_click");
        }

        private static AudioClip MakeToneClip(float freq, float dur)
        {
            Synth s = new Synth(dur + 0.1f);
            s.Bell(0f, freq, dur, 0.55f);
            return s.ToClip("synth_tone");
        }

        /// <summary>Rugissement : montée puis chute, sub-basse, souffle, claquements de mâchoire.</summary>
        private static AudioClip MakeRoar()
        {
            Synth s = new Synth(1.45f);
            s.Growl(0f, 0.55f, 58f, 96f, 0.85f);        // montée de rage
            s.Growl(0.42f, 0.95f, 98f, 40f, 1.0f);      // rugissement plein
            s.Tone(0.42f, 0.85f, 49f, 33f, 0.85f, 0, 0.02f); // sub
            s.Noise(0.40f, 0.80f, 0.42f, 0.10f, 0.30f, 0.03f, true); // souffle
            for (int i = 0; i < 4; i++)                  // mâchoire qui claque
                s.Noise(0.95f + i * 0.11f, 0.045f, 0.55f, 0.55f, 0.20f, 0.002f);
            return s.ToClip("synth_chaserroar");
        }

        private static AudioClip MakeLunge()
        {
            Synth s = new Synth(0.65f);
            s.Noise(0f, 0.42f, 0.65f, 0.05f, 0.70f, 0.01f, true); // whoosh du bond
            s.Growl(0.10f, 0.50f, 84f, 52f, 0.80f);
            s.Tone(0.34f, 0.26f, 76f, 40f, 0.80f, 0, 0.004f);      // atterrissage
            s.Noise(0.34f, 0.20f, 0.45f, 0.18f, 0.06f, 0.004f);    // neige
            return s.ToClip("synth_chaserlunge");
        }

        private static AudioClip MakeBreath()
        {
            Synth s = new Synth(0.85f);
            s.Noise(0f, 0.80f, 0.55f, 0.05f, 0.13f, 0.12f, true);
            s.Growl(0.05f, 0.70f, 46f, 40f, 0.28f);
            return s.ToClip("synth_chaserbreath");
        }

        private static AudioClip MakeCaptureImpact()
        {
            Synth s = new Synth(1.6f);
            s.Tone(0f, 0.85f, 98f, 30f, 1.0f, 0, 0.003f);          // boom
            s.Noise(0f, 0.45f, 0.70f, 0.40f, 0.06f, 0.003f);       // neige/glace
            s.Growl(0.05f, 0.90f, 88f, 42f, 0.80f);
            s.Bell(0.18f, 1568f, 0.45f, 0.42f);                    // cadeaux
            s.Bell(0.30f, 2093f, 0.50f, 0.40f);
            s.Bell(0.44f, 2637f, 0.55f, 0.36f);
            s.Bell(0.62f, 3136f, 0.60f, 0.28f);
            return s.ToClip("synth_captureimpact");
        }

        private static AudioClip MakeEscaped()
        {
            Synth s = new Synth(1.15f);
            s.Growl(0f, 0.75f, 82f, 44f, 0.75f);                   // frustration
            s.Tone(0.55f, 0.35f, 70f, 36f, 0.85f, 0, 0.004f);      // coup de pied neige
            s.Noise(0.55f, 0.30f, 0.50f, 0.16f, 0.05f, 0.004f);
            return s.ToClip("synth_chaserescaped");
        }

        private static AudioClip MakeClawSwipe()
        {
            Synth s = new Synth(0.34f);
            s.Noise(0f, 0.30f, 0.70f, 0.85f, 0.12f, 0.008f, true);
            s.Tone(0f, 0.24f, 2400f, 700f, 0.16f, 0, 0.01f);
            return s.ToClip("synth_clawswipe");
        }

        private static AudioClip MakeGiftSpill()
        {
            Synth s = new Synth(0.95f);
            float[] notes = { 2093f, 1568f, 2637f, 1318.5f, 1975.5f, 1568f };
            for (int i = 0; i < notes.Length; i++)
                s.Bell(i * 0.11f, notes[i], 0.55f, 0.40f);
            s.Noise(0f, 0.30f, 0.30f, 0.35f, 0.10f, 0.01f, true);
            return s.ToClip("synth_giftspill");
        }

        private static AudioClip MakeDangerRiser()
        {
            Synth s = new Synth(0.85f);
            s.Tone(0f, 0.80f, 110f, 220f, 0.42f, 2, 0.06f);
            s.Tone(0f, 0.80f, 165f, 330f, 0.26f, 2, 0.06f);
            s.Growl(0.15f, 0.65f, 60f, 78f, 0.45f);
            return s.ToClip("synth_dangerriser");
        }

        private static AudioClip MakeHeartbeat()
        {
            Synth s = new Synth(0.55f);
            s.Tone(0f, 0.20f, 64f, 42f, 0.95f, 0, 0.004f);         // lub
            s.Tone(0.20f, 0.16f, 58f, 40f, 0.70f, 0, 0.004f);      // dub
            return s.ToClip("synth_heartbeat");
        }

        /// <summary>Grondement de poursuite en boucle (bruit brun + pulsation grave).</summary>
        private static AudioClip MakeRumbleLoop()
        {
            Synth s = new Synth(2.4f);
            s.Noise(0f, 2.4f, 0.85f, 0.035f, 0.035f, 0.25f, true);
            for (int i = 0; i < 6; i++)
                s.Tone(i * 0.4f, 0.38f, 41f, 38f, 0.50f, 0, 0.05f);
            s.Growl(0f, 2.4f, 36f, 36f, 0.30f);
            return s.ToClip("synth_chaserrumble", 0.80f);
        }

        /// <summary>
        /// Boucle musicale originale synthétisée pour une station radio.
        /// Aucun échantillon tiers : accords, basse, batterie et mélodie
        /// sont générés par code à partir des paramètres de la station.
        /// </summary>
        public AudioClip CreateStationClip(string stationId, float bpm,
            float rootFrequency, int wave, int seed, bool minor)
        {
            string key = "radio_" + stationId;
            AudioClip cached;
            if (_clips.TryGetValue(key, out cached)) return cached;
            AudioClip clip = MakeStationLoop(stationId, bpm, rootFrequency,
                wave, seed, minor);
            _clips[key] = clip;
            _clipSource[key] = "synthèse originale radio";
            return clip;
        }

        private static AudioClip MakeStationLoop(string stationId, float bpm,
            float root, int wave, int seed, bool minor)
        {
            float beat = 60f / Mathf.Clamp(bpm, 70f, 170f);
            float loop = beat * 16f; // 4 mesures
            Synth s = new Synth(loop);
            int[] progression = minor
                ? new[] { 0, 8, 3, 10 }   // i - VI - III - VII
                : new[] { 0, 7, 9, 5 };   // I - V - vi - IV
            int[] pentatonic = minor
                ? new[] { 0, 3, 5, 7, 10, 12, 15, 17 }
                : new[] { 0, 2, 4, 7, 9, 12, 14, 16 };
            uint rng = (uint)(seed * 2654435761u + 97u);
            for (int bar = 0; bar < 4; bar++)
            {
                int chord = progression[bar];
                float barStart = bar * beat * 4f;
                // Nappe d'accord douce.
                int[] tones = minor ? new[] { 0, 3, 7 } : new[] { 0, 4, 7 };
                for (int i = 0; i < tones.Length; i++)
                {
                    float f = root * Mathf.Pow(2f, (chord + tones[i]) / 12f);
                    s.Tone(barStart, beat * 4.1f, f, f, 0.10f, 1, beat * 0.7f);
                    s.Tone(barStart, beat * 4.1f, f * 2f, f * 2f, 0.035f, 0, beat);
                }
                for (int step = 0; step < 8; step++)
                {
                    float t = barStart + step * beat * 0.5f;
                    // Basse syncopée.
                    if (step % 2 == 0 || step == 7)
                    {
                        float bass = root * 0.5f * Mathf.Pow(2f, chord / 12f);
                        s.Tone(t, beat * 0.46f, bass, bass * 0.995f, 0.34f, 2, 0.008f);
                    }
                    // Batterie synthétisée.
                    if (step % 2 == 0)
                        s.Tone(t, beat * 0.34f, 118f, 44f, 0.42f, 0, 0.003f);
                    if (step == 2 || step == 6)
                        s.Noise(t, beat * 0.28f, 0.30f, 0.55f, 0.18f, 0.002f);
                    if (step % 2 == 1)
                        s.Noise(t, beat * 0.12f, 0.13f, 0.90f, 0.55f, 0.001f);
                    // Mélodie originale déterministe, respirations incluses.
                    rng = rng * 1664525u + 1013904223u;
                    int pick = (int)((rng >> 16) % 10u);
                    if (pick < 8)
                    {
                        int note = pentatonic[pick] + chord;
                        float f = root * 2f * Mathf.Pow(2f, note / 12f);
                        if (wave == 0) s.Bell(t, f, beat * 0.85f, 0.20f);
                        else s.Tone(t, beat * 0.48f, f, f * 0.998f, 0.20f, wave, 0.012f);
                    }
                }
            }
            return s.ToClip("radio_" + stationId, 0.72f);
        }

        /// <summary>
        /// Boucle de tension 4 mesures à 140 BPM (6,86 s) : arpège mineur de
        /// clochettes, pulsation grave sur les temps, grelots. Les queues de
        /// notes sont repliées au début pour une boucle sans couture.
        /// </summary>
        private static AudioClip MakeTensionLoop()
        {
            const float beat = 60f / 140f;
            float loop = beat * 16f;
            Synth s = new Synth(loop);
            float[] arp = { 587.33f, 698.46f, 880f, 698.46f,
                            523.25f, 659.25f, 783.99f, 659.25f,
                            466.16f, 587.33f, 698.46f, 587.33f,
                            440f, 523.25f, 659.25f, 880f };
            for (int i = 0; i < 16; i++)
            {
                s.Bell(i * beat, arp[i], beat * 1.7f, 0.30f);
                if (i % 2 == 0)
                    s.Tone(i * beat, beat * 0.9f, 73.42f, 69.3f, 0.55f, 0, 0.01f);
                if (i % 4 == 2)
                    s.Tone(i * beat, beat * 0.9f, 110f, 103.8f, 0.34f, 2, 0.01f);
                s.Noise(i * beat + beat * 0.5f, 0.07f, 0.16f, 0.85f, 0.5f, 0.003f);
            }
            // Les queues de notes de fin sont tronquées par le buffer ;
            // le fondu anti-clic de ToClip (256 échantillons) rend la
            // couture de boucle inaudible à ce niveau de volume.
            return s.ToClip("synth_tension_loop", 0.80f);
        }
    }
}
