using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Ambiance sonore procédurale par circuit (V2.0) : boucle de 4 s
    /// synthétisée une fois par circuit (bruit filtré + LFO + accents :
    /// cloches du village, oiseaux de la forêt/jungle, vagues de l'île,
    /// grondement du volcan, ronronnement de la ville…). Aucun asset,
    /// volume discret sous la musique, piloté par EnvironmentDirector.
    /// </summary>
    public static class CircuitAmbience
    {
        private const int SampleRate = 22050;
        private const float LoopSeconds = 4f;

        private static AudioSource _source;
        private static TrackId _currentTrack;
        private static bool _hasTrack;
        private static readonly Dictionary<TrackId, AudioClip> Clips =
            new Dictionary<TrackId, AudioClip>();

        /// <summary>À appeler chaque frame (directeur) : bascule de boucle
        /// au changement de circuit, volume selon l'état de course.</summary>
        public static void Update(TrackId track)
        {
            EnsureSource();
            if (_source == null) return;
            if (!_hasTrack || _currentTrack != track)
            {
                _hasTrack = true;
                _currentTrack = track;
                _source.clip = ClipFor(track);
                _source.Play();
            }
            GameManager gm = GameManager.Instance;
            bool racing = gm != null &&
                (gm.State == GameState.Playing || gm.State == GameState.Countdown);
            float musicVolume = SaveManager.Data.MusicVolume;
            float target = (racing ? 0.20f : 0.09f) * musicVolume;
            _source.volume = Mathf.MoveTowards(_source.volume, target, Time.deltaTime * 0.25f);
            if (target > 0.001f && !_source.isPlaying) _source.Play();
        }

        private static void EnsureSource()
        {
            if (_source != null) return;
            GameObject go = new GameObject("CircuitAmbience");
            Object.DontDestroyOnLoad(go);
            _source = go.AddComponent<AudioSource>();
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
        }

        private static AudioClip ClipFor(TrackId track)
        {
            AudioClip clip;
            if (Clips.TryGetValue(track, out clip) && clip != null) return clip;
            clip = Synthesize(track);
            Clips[track] = clip;
            return clip;
        }

        private static AudioClip Synthesize(TrackId track)
        {
            int samples = Mathf.RoundToInt(SampleRate * LoopSeconds);
            float[] data = new float[samples];
            var rng = new System.Random(7000 + (int)track * 131);

            // Paramètres par circuit : filtrage du bruit, LFO, accents.
            float lowpass;      // 0..1 (petit = grave/doux)
            float noiseGain;
            float lfoHz;        // cycles entiers sur la boucle (pas de clic)
            float lfoDepth;
            switch (track)
            {
                case TrackId.Jungle: // pluie dense
                    lowpass = 0.42f; noiseGain = 0.50f; lfoHz = 2f; lfoDepth = 0.18f; break;
                case TrackId.NeonCity: // pluie urbaine
                    lowpass = 0.38f; noiseGain = 0.44f; lfoHz = 2f; lfoDepth = 0.15f; break;
                case TrackId.TropicalIsland: // vagues lentes
                    lowpass = 0.16f; noiseGain = 0.62f; lfoHz = 1f; lfoDepth = 0.55f; break;
                case TrackId.VolcanoKingdom: // grondement grave
                    lowpass = 0.045f; noiseGain = 0.85f; lfoHz = 1f; lfoDepth = 0.30f; break;
                case TrackId.FantasyMountains: // vent d'altitude
                    lowpass = 0.20f; noiseGain = 0.55f; lfoHz = 3f; lfoDepth = 0.45f; break;
                case TrackId.GoldenDesert: // vent de sable
                    lowpass = 0.28f; noiseGain = 0.42f; lfoHz = 2f; lfoDepth = 0.40f; break;
                case TrackId.EnchantedForest: // feuilles + brume douce
                    lowpass = 0.22f; noiseGain = 0.34f; lfoHz = 2f; lfoDepth = 0.30f; break;
                case TrackId.ChristmasVillage: // air feutré de neige
                    lowpass = 0.10f; noiseGain = 0.26f; lfoHz = 1f; lfoDepth = 0.25f; break;
                case TrackId.Paris: // brise du soir sur les quais, feutrée
                    lowpass = 0.14f; noiseGain = 0.30f; lfoHz = 1f; lfoDepth = 0.32f; break;
                case TrackId.NewYork: // rumeur d'avenue diurne, plus présente
                    lowpass = 0.30f; noiseGain = 0.46f; lfoHz = 2f; lfoDepth = 0.22f; break;
                default: // Royaume de glace : vent polaire doux
                    lowpass = 0.12f; noiseGain = 0.34f; lfoHz = 2f; lfoDepth = 0.35f; break;
            }

            float filtered = 0f;
            float previousRaw = 0f;
            for (int i = 0; i < samples; i++)
            {
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Désert/ville : composante "souffle" (différence) plus sifflante.
                float input = (track == TrackId.GoldenDesert || track == TrackId.NeonCity
                    || track == TrackId.NewYork)
                    ? (raw - previousRaw) * 0.7f : raw;
                previousRaw = raw;
                filtered += lowpass * (input - filtered);
                float t = i / (float)SampleRate;
                float lfo = 1f - lfoDepth * 0.5f
                    + lfoDepth * 0.5f * Mathf.Sin(t * lfoHz * Mathf.PI * 2f);
                data[i] = filtered * noiseGain * lfo;
            }

            // Accents signatures.
            switch (track)
            {
                case TrackId.ChristmasVillage:
                    AddBell(data, 0.35f, 1318f, 0.16f); // cloches lointaines
                    AddBell(data, 1.85f, 1046f, 0.13f);
                    AddBell(data, 3.10f, 1568f, 0.11f);
                    break;
                case TrackId.IceKingdom:
                    AddBell(data, 0.9f, 2093f, 0.06f); // tintements de glace
                    AddBell(data, 2.7f, 2637f, 0.05f);
                    break;
                case TrackId.EnchantedForest:
                case TrackId.Jungle:
                    AddChirp(data, 0.55f, 2400f, 3200f, 0.10f); // oiseaux
                    AddChirp(data, 1.70f, 2900f, 2100f, 0.08f);
                    AddChirp(data, 3.05f, 2200f, 3000f, 0.09f);
                    break;
                case TrackId.NeonCity:
                    AddHum(data, 100f, 0.045f); // ronronnement électrique
                    AddHum(data, 200f, 0.02f);
                    break;
                case TrackId.VolcanoKingdom:
                    AddCrackles(data, rng, 26, 0.20f); // crépitements de lave
                    break;
                case TrackId.TropicalIsland:
                    AddChirp(data, 1.25f, 1800f, 2400f, 0.06f); // mouettes lointaines
                    AddChirp(data, 3.30f, 2000f, 1600f, 0.05f);
                    break;
                case TrackId.Paris:
                    AddBell(data, 0.6f, 880f, 0.10f); // cloches lointaines du soir
                    AddBell(data, 2.4f, 659f, 0.08f);
                    AddChirp(data, 1.5f, 2600f, 3100f, 0.05f); // oiseaux des quais
                    break;
                case TrackId.NewYork:
                    AddHum(data, 60f, 0.05f); // ronronnement urbain grave
                    AddHum(data, 120f, 0.025f);
                    AddBell(data, 1.1f, 440f, 0.045f); // klaxon lointain adouci
                    AddBell(data, 3.2f, 523f, 0.04f);
                    break;
            }

            // Fondu croisé tête/queue : boucle sans clic.
            int fade = SampleRate / 4;
            for (int i = 0; i < fade; i++)
            {
                float w = i / (float)fade;
                float head = data[i];
                float tail = data[samples - fade + i];
                data[i] = head * w + tail * (1f - w);
                data[samples - fade + i] = tail * w + head * (1f - w);
            }

            // Normalisation douce (évite toute saturation).
            float peak = 0.001f;
            for (int i = 0; i < samples; i++)
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float scale = Mathf.Min(1f, 0.82f / peak);
            for (int i = 0; i < samples; i++) data[i] *= scale;

            AudioClip clip = AudioClip.Create("Ambience_" + track, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void AddBell(float[] data, float startSeconds, float frequency, float gain)
        {
            int start = Mathf.RoundToInt(startSeconds * SampleRate);
            int length = SampleRate; // 1 s de résonance
            for (int i = 0; i < length && start + i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Exp(-t * 4.5f);
                data[start + i] += gain * envelope *
                    (Mathf.Sin(t * frequency * Mathf.PI * 2f)
                     + 0.4f * Mathf.Sin(t * frequency * 2.76f * Mathf.PI * 2f));
            }
        }

        private static void AddChirp(float[] data, float startSeconds,
            float fromHz, float toHz, float gain)
        {
            int start = Mathf.RoundToInt(startSeconds * SampleRate);
            int length = SampleRate / 5; // 0,2 s
            float phase = 0f;
            for (int i = 0; i < length && start + i < data.Length; i++)
            {
                float u = i / (float)length;
                float frequency = Mathf.Lerp(fromHz, toHz, u);
                phase += frequency / SampleRate * Mathf.PI * 2f;
                float envelope = Mathf.Sin(u * Mathf.PI);
                data[start + i] += gain * envelope * Mathf.Sin(phase);
            }
        }

        private static void AddHum(float[] data, float frequency, float gain)
        {
            // Fréquences multiples de 0,25 Hz : phase continue en boucle.
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                data[i] += gain * Mathf.Sin(t * frequency * Mathf.PI * 2f);
            }
        }

        private static void AddCrackles(float[] data, System.Random rng, int count, float gain)
        {
            for (int c = 0; c < count; c++)
            {
                int start = rng.Next(0, data.Length - 512);
                int length = 120 + rng.Next(0, 380);
                for (int i = 0; i < length; i++)
                {
                    float envelope = 1f - i / (float)length;
                    data[start + i] += gain * envelope * envelope *
                        (float)(rng.NextDouble() * 2.0 - 1.0);
                }
            }
        }
    }
}
