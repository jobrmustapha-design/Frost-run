using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// EFFETS centralisés FROST RUN : neige ambiante multi-tailles, traînées
    /// de vitesse, collecte, explosion de cadeau, éclats de glace, nuage
    /// d'atterrissage, flash bonus, halos d'objets rares, secousses caméra.
    ///
    /// Pooling : chaque type d'éclat possède 4 ParticleSystems pré-configurés
    /// réutilisés en round-robin (aucune allocation en jeu, Emit(count) après
    /// repositionnement, simulation en espace monde). Budgets mobiles :
    /// maxParticles bornés par système, Quality01 (0..1) échelonne les
    /// nombres émis. Matériau particules unique partagé (MaterialLibrary).
    ///
    /// API principale :
    ///   PlayCollect(pos) / PlayCollect(pos, CollectibleType)
    ///   PlayCoin(pos)  PlayGiftExplosion(pos)  PlayCrash(pos)
    ///   PlayIceShatter(pos)  PlayLand(pos, strength)  PlayFootstep(pos, heavy)
    ///   PlayBonusFlash(pos, color)  PlayPowerUp(pos, PowerUpType)
    ///   PlayNearMiss(pos)  PlayStumble(pos)  PlayCapture(pos)
    ///   PlayCelebrate(pos)  PlayShieldBreak(pos)  PlayJump(pos)
    ///   PlayLaneWhoosh(pos, direction)  PlaySlideSnow(pos)
    ///   SetAmbientSnow(enabled, intensity01)  SetSpeedLines(intensity01)
    ///   RequestShake(amplitude, duration) + event OnCameraShake + ShakeOffset
    ///   CreateHalo(parent, color, radius) -> GameObject (pulse + billboard)
    ///   AttachSpeedTrail(parent, color) -> TrailRenderer
    ///
    /// AutoEffectsEnabled (défaut true) : branche tout seul collecte,
    /// frôlement, crash, saut/atterrissage, neige et lignes de vitesse sur
    /// GameManager/PlayerController — zéro câblage requis. Le mettre à
    /// false si le coordinateur appelle les Play* lui-même (éviter les
    /// doublons). La neige ambiante et les lignes de vitesse restent
    /// pilotées automatiquement dans les deux cas (AutoAtmosphere).
    /// </summary>
    public class EffectsManager : MonoBehaviour
    {
        private static EffectsManager _instance;

        public static EffectsManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("EffectsManager");
                    _instance = go.AddComponent<EffectsManager>();
                }
                return _instance;
            }
        }

        /// <summary>Effets automatiques sur événements du jeu (collecte, crash...).</summary>
        public bool AutoEffectsEnabled = true;
        /// <summary>Neige ambiante + lignes de vitesse pilotées par l'état/vitesse.</summary>
        public bool AutoAtmosphere = true;
        /// <summary>Budget particules : 1 = plein, 0,4 = mobile modeste.</summary>
        [Range(0.2f, 1f)] public float Quality01 = 1f;

        /// <summary>Secousse demandée : (amplitude en mètres, durée en s).</summary>
        public event Action<float, float> OnCameraShake;
        /// <summary>Décalage caméra courant si le coordinateur veut l'appliquer lui-même.</summary>
        public Vector3 ShakeOffset { get; private set; }
        /// <summary>Roll caméra de secousse (degrés), à ajouter au roll de voie.</summary>
        public float ShakeRollDegrees { get; private set; }
        /// <summary>Impulsion FOV demandée : (degrés, durée). + = élan, - = choc.</summary>
        public event Action<float, float> OnFovPunch;
        /// <summary>Offset FOV courant (degrés) : targetFov += FovOffset dans GameBootstrap.</summary>
        public float FovOffset { get; private set; }
        /// <summary>Pulsation de danger 0..1 (vignette/aberration) pilotée par la menace.</summary>
        public float DangerPulse01 { get; private set; }
        /// <summary>Intensité de vitesse 0..1 (lignes, aberration) déjà lissée.</summary>
        public float SpeedIntensity01 { get { return _speedLineIntensity; } }
        /// <summary>Qualité adaptative : baisse Quality01 si le framerate chute.</summary>
        public bool AdaptiveQuality = true;

        private enum BurstKind
        {
            Sparkle, Confetti, IceShards, SnowPuff, Ring, Streaks, Hearts,
            Steam, ShockRing, Embers
        }

        private class BurstPool
        {
            public ParticleSystem[] Systems;
            public int Next;
            public ParticleSystem Take(Vector3 pos)
            {
                ParticleSystem ps = Systems[Next];
                Next = (Next + 1) % Systems.Length;
                ps.transform.position = pos;
                return ps;
            }
        }

        private readonly Dictionary<BurstKind, BurstPool> _pools =
            new Dictionary<BurstKind, BurstPool>();
        private ParticleSystem _snowFar, _snowMid, _snowNear, _speedLines, _groundSpray;
        private TrailRenderer _heroTrail;
        private bool _wasMythicPowerActive; // front montant dash/bouclier mythique
        private float _trauma, _traumaDecay = 1.6f;
        private float _fovPunch, _fovPunchVelocity;
        private float _dangerPulse, _dangerStamp = -99f, _windPhase;
        private float _qualityBase = 1f, _frameAccum, _frameTime;
        private int _frameCount;
        private ParticleSystem.EmitParams _emitParams;
        private GameManager _gm;
        private PlayerController _player;
        private bool _wired;
        private float _shakeAmplitude, _shakeDuration, _shakeTime;
        private float _snowIntensity = 1f, _speedLineIntensity;
        private bool _snowEnabled = true;

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            _qualityBase = Quality01;
            BuildPools();
            BuildAtmosphere();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            Unwire();
        }

        // ================= Construction des pools =================

        private void BuildPools()
        {
            _pools[BurstKind.Sparkle] = MakePool("Sparkle", 4, ps =>
                Configure(ps, 90, 0.35f, 0.75f, 0.05f, 0.13f, 1.6f, -0.55f, 0.30f));
            _pools[BurstKind.Confetti] = MakePool("Confetti", 3, ps =>
                Configure(ps, 110, 0.7f, 1.25f, 0.07f, 0.15f, 3.4f, -1.15f, 0.22f));
            _pools[BurstKind.IceShards] = MakePool("IceShards", 3, ps =>
                Configure(ps, 90, 0.4f, 0.85f, 0.05f, 0.16f, 4.2f, -1.6f, 0.18f));
            _pools[BurstKind.SnowPuff] = MakePool("SnowPuff", 4, ps =>
                Configure(ps, 70, 0.45f, 0.95f, 0.12f, 0.30f, 1.5f, -0.25f, 0.35f));
            _pools[BurstKind.Ring] = MakePool("Ring", 3, ps =>
                Configure(ps, 60, 0.35f, 0.60f, 0.06f, 0.12f, 2.6f, 0f, 0.12f));
            _pools[BurstKind.Streaks] = MakePool("Streaks", 3, ps =>
                Configure(ps, 50, 0.25f, 0.45f, 0.04f, 0.09f, 3.0f, 0f, 0.45f));
            _pools[BurstKind.Hearts] = MakePool("Hearts", 2, ps =>
                Configure(ps, 50, 0.8f, 1.4f, 0.09f, 0.18f, 1.1f, 0.35f, 0.30f));
            // Vapeur/souffle : grosses volutes lentes qui gonflent.
            _pools[BurstKind.Steam] = MakePool("Steam", 3, ps =>
                Configure(ps, 60, 0.55f, 1.05f, 0.22f, 0.48f, 1.1f, 0.22f, 0.22f));
            // Onde de choc au sol : anneau plat qui s'étend vite.
            _pools[BurstKind.ShockRing] = MakePool("ShockRing", 3, ps =>
            {
                Configure(ps, 70, 0.32f, 0.50f, 0.10f, 0.20f, 5.2f, 0f, 0.30f);
                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.35f;
                ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            });
            // Braises dorées montantes (cadeau doré, capture, célébration).
            _pools[BurstKind.Embers] = MakePool("Embers", 2, ps =>
                Configure(ps, 60, 0.7f, 1.3f, 0.04f, 0.10f, 1.5f, 0.55f, 0.35f));
        }

        private BurstPool MakePool(string name, int count, Action<ParticleSystem> configure)
        {
            BurstPool pool = new BurstPool();
            pool.Systems = new ParticleSystem[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("Fx_" + name + "_" + i);
                go.transform.SetParent(transform, false);
                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                configure(ps);
                SetupRenderer(ps, false);
                ps.Play();
                pool.Systems[i] = ps;
            }
            return pool;
        }

        private static void Configure(ParticleSystem ps, int maxParticles,
            float lifeMin, float lifeMax, float sizeMin, float sizeMax,
            float startSpeed, float gravity, float shapeRadius)
        {
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = startSpeed;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = shapeRadius;

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeGradient());

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.15f)));

            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
        }

        private static Gradient FadeGradient()
        {
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f),
                    new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f)
                });
            return g;
        }

        private static void SetupRenderer(ParticleSystem ps, bool stretch)
        {
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer == null) return;
            renderer.sharedMaterial = MaterialLibrary.GetParticle();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (stretch)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 2.6f;
                renderer.velocityScale = 0.055f;
            }
        }

        // ================= Atmosphère : neige + vitesse =================

        private void BuildAtmosphere()
        {
            // Trois couches de neige : lointaine fine, moyenne, gros flocons
            // proches (parallaxe + profondeur, comme la référence visuelle).
            _snowFar = MakeSnow("SnowFar", 260, 26f, 0.035f, 0.075f, 0.55f);
            _snowMid = MakeSnow("SnowMid", 200, 40f, 0.07f, 0.14f, 0.80f);
            _snowNear = MakeSnow("SnowNear", 70, 16f, 0.16f, 0.34f, 0.42f);
            _speedLines = MakeSpeedLines();
            _groundSpray = MakeGroundSpray();
        }

        private ParticleSystem MakeSnow(string name, int maxParticles, float rate,
            float sizeMin, float sizeMax, float alpha)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new Color(1f, 1f, 1f, alpha);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(15f, 9f, 26f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.15f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.15f, -0.65f);
            vel.z = new ParticleSystem.MinMaxCurve(-7.5f, -5.5f); // défilement du monde

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.30f;
            noise.damping = true;

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeGradient());
            SetupRenderer(ps, false);
            ps.Play();
            return ps;
        }

        private ParticleSystem MakeSpeedLines()
        {
            GameObject go = new GameObject("SpeedLines");
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 130;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.55f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.startColor = new Color(0.75f, 0.92f, 1f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;

            // Anneau autour de la caméra : les traînées frôlent les bords.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7.5f, 5f, 3f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            vel.z = new ParticleSystem.MinMaxCurve(-30f, -22f);

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeGradient());
            SetupRenderer(ps, true);
            ps.Play();
            return ps;
        }

        /// <summary>Gerbe de neige au sol derrière le héros (vitesse ressentie).</summary>
        private ParticleSystem MakeGroundSpray()
        {
            GameObject go = new GameObject("GroundSpray");
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 110;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.70f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.26f);
            main.startColor = new Color(0.94f, 0.98f, 1f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.55f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.55f, 0.12f, 0.55f);
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
            vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.7f);
            vel.z = new ParticleSystem.MinMaxCurve(-6.5f, -4.0f);
            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeGradient());
            SetupRenderer(ps, false);
            ps.Play();
            return ps;
        }

        /// <summary>Neige ambiante on/off + intensité (tempête = 1, menu = 0,4).</summary>
        public void SetAmbientSnow(bool enabled, float intensity01 = 1f)
        {
            _snowEnabled = enabled;
            _snowIntensity = Mathf.Clamp01(intensity01);
            ApplySnowRates();
            if (!enabled || _snowIntensity <= 0.01f) ClearSnowParticles();
        }

        private void ClearSnowParticles()
        {
            if (_snowFar != null) _snowFar.Clear();
            if (_snowMid != null) _snowMid.Clear();
            if (_snowNear != null) _snowNear.Clear();
        }

        /// <summary>Traînées de vitesse : 0 = aucune, 1 = sprint / poursuite intense.</summary>
        public void SetSpeedLines(float intensity01)
        {
            _speedLineIntensity = Mathf.Clamp01(intensity01);
            if (_speedLines == null) return;
            ParticleSystem.EmissionModule emission = _speedLines.emission;
            emission.rateOverTime = _speedLineIntensity * 95f * Quality01;
        }

        private void ApplySnowRates()
        {
            float k = _snowEnabled ? _snowIntensity * Quality01 : 0f;
            SetRate(_snowFar, 26f * k);
            SetRate(_snowMid, 40f * k);
            SetRate(_snowNear, 16f * k);
        }

        private static void SetSnowWind(ParticleSystem ps, float windX)
        {
            if (ps == null) return;
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(windX - 0.45f, windX + 0.15f);
        }

        private static void SetRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rate;
        }

        // ================= Éclats (API publique) =================

        private void Emit(BurstKind kind, Vector3 pos, Color color, int count)
        {
            BurstPool pool;
            if (!_pools.TryGetValue(kind, out pool)) return;
            ParticleSystem ps = pool.Take(pos);
            ParticleSystem.MainModule main = ps.main;
            main.startColor = color;
            ps.Emit(Mathf.Max(1, Mathf.RoundToInt(count * Quality01)));
        }

        /// <summary>Émission directionnelle (souffle, griffure, gerbe radiale), sans allocation.</summary>
        private void EmitDirected(BurstKind kind, Vector3 pos, Color color,
            int count, Vector3 velocity, float absoluteSize = float.NaN)
        {
            BurstPool pool;
            if (!_pools.TryGetValue(kind, out pool)) return;
            ParticleSystem ps = pool.Take(pos);
            _emitParams.position = pos;
            _emitParams.velocity = velocity;
            _emitParams.startColor = color;
            _emitParams.startSize = absoluteSize; // NaN = taille du système
            _emitParams.applyShapeToPosition = true;
            ps.Emit(_emitParams, Mathf.Max(1, Mathf.RoundToInt(count * Quality01)));
        }

        /// <summary>Vapeur de souffle de Givre (forward = direction de sa gueule).</summary>
        public void PlayBreathSteam(Vector3 pos, Vector3 forward, float intensity01 = 1f)
        {
            float k = Mathf.Clamp01(intensity01);
            EmitDirected(BurstKind.Steam, pos, new Color(0.88f, 0.96f, 1f, 0.55f),
                Mathf.RoundToInt(7f + 10f * k), forward * (1.6f + 1.6f * k) + Vector3.up * 0.25f,
                0.30f + 0.28f * k);
        }

        /// <summary>Rugissement visuel : anneau de vapeur + traînées radiales.</summary>
        public void PlayRoarBurst(Vector3 pos, Vector3 forward)
        {
            PlayBreathSteam(pos, forward, 1f);
            Emit(BurstKind.Streaks, pos, new Color(0.80f, 0.93f, 1f, 0.85f), 18);
            Emit(BurstKind.Steam, pos + Vector3.up * 0.3f,
                new Color(0.90f, 0.97f, 1f, 0.45f), 12);
        }

        /// <summary>Griffure : traînées de glace dans le sens du coup.</summary>
        public void PlayClawSwipe(Vector3 pos, int side)
        {
            EmitDirected(BurstKind.Streaks, pos, new Color(0.70f, 0.92f, 1f, 0.95f),
                16, new Vector3(-side * 2.6f, -1.4f, 2.2f), 0.075f);
            Emit(BurstKind.IceShards, pos, Color.white, 10);
        }

        /// <summary>Onde de choc au sol (atterrissage lourd, capture, explosion).</summary>
        public void PlayGroundShockwave(Vector3 pos, Color color, float scale = 1f)
        {
            Vector3 ground = new Vector3(pos.x, pos.y + 0.10f, pos.z);
            Emit(BurstKind.ShockRing, ground, color,
                Mathf.RoundToInt(34f * Mathf.Clamp(scale, 0.5f, 2f)));
            Emit(BurstKind.SnowPuff, ground, Color.white,
                Mathf.RoundToInt(18f * Mathf.Clamp(scale, 0.5f, 2f)));
        }

        /// <summary>Cadeaux qui se renversent du sac de Givre.</summary>
        public void PlayGiftSpill(Vector3 pos)
        {
            Emit(BurstKind.Confetti, pos, DesignSystem.CoralRed, 14);
            Emit(BurstKind.Confetti, pos, DesignSystem.PremiumGold, 12);
            Emit(BurstKind.Embers, pos, DesignSystem.PremiumGold, 12);
            Emit(BurstKind.Sparkle, pos, Color.white, 10);
        }

        /// <summary>Impact de capture : le moment le plus spectaculaire du jeu.</summary>
        public void PlayCaptureImpact(Vector3 pos)
        {
            PlayGiftExplosion(pos);
            PlayGroundShockwave(pos, new Color(0.75f, 0.93f, 1f), 1.7f);
            Emit(BurstKind.IceShards, pos, new Color(0.62f, 0.91f, 1f), 30);
            Emit(BurstKind.Embers, pos, DesignSystem.PremiumGold, 22);
            Emit(BurstKind.Hearts, pos + Vector3.up * 0.5f,
                new Color(1f, 0.55f, 0.70f), 14);
            PlayBonusFlash(pos, new Color(1f, 0.80f, 0.45f));
            RequestShake(0.16f, 0.75f);
            RequestFovPunch(-6.5f, 0.55f);
        }

        /// <summary>Collecte en série : l'effet grandit avec le combo.</summary>
        public void PlayCollectStreak(Vector3 pos, int combo)
        {
            float k = Mathf.Clamp01(combo / 24f);
            Emit(BurstKind.Sparkle, pos, DesignSystem.PremiumGold,
                Mathf.RoundToInt(16f + 26f * k));
            if (combo >= 8)
                Emit(BurstKind.Ring, pos, new Color(1f, 0.85f, 0.4f), 16);
            if (combo >= 16)
            {
                Emit(BurstKind.Embers, pos, DesignSystem.PremiumGold, 16);
                PlayBonusFlash(pos, DesignSystem.PremiumGold);
            }
        }

        public void PlayCollect(Vector3 pos) { PlayCollect(pos, CollectibleType.Gift); }

        public void PlayCollect(Vector3 pos, CollectibleType type)
        {
            switch (type)
            {
                case CollectibleType.Star:
                    Emit(BurstKind.Sparkle, pos, DesignSystem.PremiumGold, 26);
                    Emit(BurstKind.Ring, pos, new Color(1f, 0.88f, 0.45f), 14);
                    break;
                case CollectibleType.GoldenGift:
                    PlayGiftExplosion(pos);
                    break;
                case CollectibleType.PowerUp:
                    Emit(BurstKind.Ring, pos, DesignSystem.ElectricCyan, 30);
                    Emit(BurstKind.Sparkle, pos, Color.white, 18);
                    break;
                default:
                    Emit(BurstKind.Sparkle, pos, new Color(1f, 0.55f, 0.65f), 18);
                    Emit(BurstKind.Sparkle, pos, DesignSystem.PremiumGold, 10);
                    break;
            }
        }

        /// <summary>Pièce / étoile : gerbe dorée + anneau.</summary>
        public void PlayCoin(Vector3 pos)
        {
            Emit(BurstKind.Sparkle, pos, DesignSystem.PremiumGold, 26);
            Emit(BurstKind.Ring, pos, new Color(1f, 0.85f, 0.4f), 16);
        }

        /// <summary>Explosion de cadeau : confettis multicolores + étincelles.</summary>
        public void PlayGiftExplosion(Vector3 pos)
        {
            Emit(BurstKind.Confetti, pos, DesignSystem.CoralRed, 26);
            Emit(BurstKind.Confetti, pos, DesignSystem.SuccessGreen, 22);
            Emit(BurstKind.Confetti, pos, DesignSystem.PremiumGold, 22);
            Emit(BurstKind.Confetti, pos, DesignSystem.ElectricCyan, 18);
            Emit(BurstKind.Sparkle, pos, Color.white, 24);
            Emit(BurstKind.Embers, pos, DesignSystem.PremiumGold, 18);
            PlayGroundShockwave(pos, new Color(1f, 0.85f, 0.45f), 0.9f);
            PlayBonusFlash(pos, DesignSystem.PremiumGold);
            RequestFovPunch(2.2f, 0.4f);
        }

        /// <summary>Collision : éclats de glace + neige + secousse.</summary>
        public void PlayCrash(Vector3 pos)
        {
            PlayIceShatter(pos);
            Emit(BurstKind.SnowPuff, pos, Color.white, 26);
            Emit(BurstKind.Confetti, pos, DesignSystem.CoralRed, 12);
            PlayGroundShockwave(pos, new Color(0.80f, 0.92f, 1f), 1.15f);
            PlayBonusFlash(pos, new Color(1f, 0.45f, 0.40f));
            RequestShake(0.10f, 0.5f);
            RequestFovPunch(-4.5f, 0.45f);
        }

        public void PlayIceShatter(Vector3 pos)
        {
            Emit(BurstKind.IceShards, pos, new Color(0.62f, 0.91f, 1f), 34);
            Emit(BurstKind.IceShards, pos, Color.white, 16);
            Emit(BurstKind.Sparkle, pos, DesignSystem.ElectricCyan, 14);
        }

        /// <summary>Nuage de neige à l'atterrissage (strength 0..1,5).</summary>
        public void PlayLand(Vector3 pos, float strength = 1f)
        {
            Vector3 ground = new Vector3(pos.x, pos.y + 0.12f, pos.z); // sol ou toit de train
            Emit(BurstKind.SnowPuff, ground, Color.white,
                Mathf.RoundToInt(22f * Mathf.Clamp(strength, 0.3f, 1.6f)));
            Emit(BurstKind.Ring, ground, new Color(0.85f, 0.95f, 1f), 12);
            if (strength > 0.75f)
                PlayGroundShockwave(ground, new Color(0.88f, 0.96f, 1f),
                    0.7f * strength);
        }

        /// <summary>Petit nuage de neige sous un pied (heavy = poursuivant).</summary>
        public void PlayFootstep(Vector3 pos, bool heavy = false)
        {
            Emit(BurstKind.SnowPuff, pos, new Color(0.92f, 0.97f, 1f), heavy ? 9 : 5);
        }

        public void PlayJump(Vector3 pos)
        {
            Vector3 ground = new Vector3(pos.x, pos.y + 0.10f, pos.z);
            Emit(BurstKind.SnowPuff, ground, Color.white, 14);
            Emit(BurstKind.Ring, ground, new Color(0.85f, 0.95f, 1f), 12);
            EmitDirected(BurstKind.Streaks, pos + Vector3.up * 0.4f,
                new Color(0.75f, 0.92f, 1f, 0.8f), 10, Vector3.down * 2.4f);
            RequestFovPunch(1.4f, 0.35f);
        }

        /// <summary>Gerbe de neige pendant une glissade/roulade.</summary>
        public void PlaySlideSnow(Vector3 pos)
        {
            Emit(BurstKind.SnowPuff, new Vector3(pos.x, pos.y + 0.14f, pos.z - 0.4f),
                Color.white, 10);
        }

        public void PlayLaneWhoosh(Vector3 pos, int direction)
        {
            Emit(BurstKind.Streaks, pos + new Vector3(-direction * 0.4f, 0.9f, -0.3f),
                new Color(0.75f, 0.92f, 1f, 0.75f), 12);
        }

        public void PlayNearMiss(Vector3 pos)
        {
            EmitDirected(BurstKind.Streaks, pos, new Color(1f, 0.9f, 0.55f, 0.9f),
                20, new Vector3(0f, 0.4f, -5.5f), 0.065f);
            Emit(BurstKind.Sparkle, pos, DesignSystem.PremiumGold, 10);
            RequestFovPunch(2.8f, 0.4f);
        }

        public void PlayStumble(Vector3 pos)
        {
            Emit(BurstKind.IceShards, pos, new Color(0.62f, 0.91f, 1f), 18);
            Emit(BurstKind.SnowPuff, new Vector3(pos.x, 0.15f, pos.z), Color.white, 16);
            // Étoiles de cartoon autour de la tête du héros.
            Emit(BurstKind.Sparkle, pos + Vector3.up * 0.55f,
                DesignSystem.PremiumGold, 14);
            RequestShake(0.055f, 0.35f);
            RequestFovPunch(-2.6f, 0.4f);
        }

        public void PlayShieldBreak(Vector3 pos)
        {
            Emit(BurstKind.IceShards, pos, DesignSystem.ElectricCyan, 30);
            Emit(BurstKind.Ring, pos, Color.white, 22);
            RequestShake(0.06f, 0.35f);
        }

        public void PlayPowerUp(Vector3 pos, PowerUpType type)
        {
            Color color = DesignSystem.ElectricCyan;
            if (type == PowerUpType.ScoreX2) color = DesignSystem.PremiumGold;
            else if (type == PowerUpType.Boots) color = DesignSystem.CoralRed;
            else if (type == PowerUpType.Magnet) color = new Color(1f, 0.45f, 0.85f);
            else if (type == PowerUpType.Shield) color = new Color(0.45f, 0.85f, 1f);
            Emit(BurstKind.Ring, pos, color, 34);
            Emit(BurstKind.Sparkle, pos, color, 26);
            EmitDirected(BurstKind.Streaks, pos, color, 16, Vector3.up * 3.2f, 0.075f);
            Emit(BurstKind.Embers, pos, color, 14);
            PlayBonusFlash(pos, color);
            RequestFovPunch(3f, 0.45f);
        }

        /// <summary>Flash lumineux expansif (disque doux billboard, poolé).</summary>
        public void PlayBonusFlash(Vector3 pos, Color color)
        {
            EffectsFlash flash = EffectsFlash.Take(transform);
            flash.Play(pos, color);
        }

        /// <summary>Capture par le poursuivant : cadeaux qui volent + neige.</summary>
        public void PlayCapture(Vector3 pos)
        {
            PlayCaptureImpact(pos);
            Emit(BurstKind.SnowPuff, new Vector3(pos.x, 0.2f, pos.z), Color.white, 30);
        }

        public void PlayCelebrate(Vector3 pos)
        {
            Emit(BurstKind.Confetti, pos, DesignSystem.PremiumGold, 34);
            Emit(BurstKind.Confetti, pos, DesignSystem.ElectricCyan, 26);
            Emit(BurstKind.Confetti, pos, DesignSystem.CoralRed, 20);
            Emit(BurstKind.Hearts, pos, new Color(1f, 0.55f, 0.70f), 14);
            Emit(BurstKind.Embers, pos, DesignSystem.PremiumGold, 20);
            PlayGroundShockwave(pos, DesignSystem.PremiumGold, 1.1f);
        }

        /// <summary>
        /// Halo pulsant billboard pour objet rare. À parenté/détruire par
        /// l'appelant (suit son parent, pulse tout seul, coût : 1 renderer).
        /// </summary>
        public GameObject CreateHalo(Transform parent, Color color, float radius = 0.85f)
        {
            GameObject halo = PrimitiveBuilder.SoftDisc(parent, "RareHalo",
                Vector3.zero, radius, new Color(color.r, color.g, color.b, 0.55f));
            EffectsHaloPulse pulse = halo.AddComponent<EffectsHaloPulse>();
            pulse.BaseRadius = radius;
            pulse.Color = color;
            return halo;
        }

        /// <summary>Traînée de vitesse attachée (héros en sprint, cadeau rare...).</summary>
        public TrailRenderer AttachSpeedTrail(Transform parent, Color color, float width = 0.32f)
        {
            GameObject go = new GameObject("SpeedTrail");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.9f, -0.25f);
            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.32f;
            trail.startWidth = width;
            trail.endWidth = 0f;
            trail.startColor = new Color(color.r, color.g, color.b, 0.65f);
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.minVertexDistance = 0.08f;
            trail.sharedMaterial = MaterialLibrary.GetParticle();
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return trail;
        }

        // ================= Secousse caméra =================

        /// <summary>
        /// Demande une secousse. Modèle « trauma » : les impacts s'additionnent,
        /// l'amplitude visible croît au carré (petits chocs discrets, capture
        /// énorme), décroissance régulière. ShakeOffset + ShakeRollDegrees
        /// sont lisibles chaque frame par la caméra (GameBootstrap).
        /// </summary>
        public void RequestShake(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f) return;
            _trauma = Mathf.Clamp01(_trauma + amplitude * 8.5f);
            _traumaDecay = Mathf.Max(0.9f, _trauma / Mathf.Max(0.08f, duration));
            _shakeAmplitude = amplitude;
            _shakeDuration = duration;
            _shakeTime = duration;
            if (OnCameraShake != null) OnCameraShake.Invoke(amplitude, duration);
        }

        /// <summary>Impulsion FOV (degrés, + élan / - choc), ressort amorti.</summary>
        public void RequestFovPunch(float degrees, float duration = 0.45f)
        {
            if (Mathf.Abs(degrees) < 0.05f) return;
            _fovPunchVelocity += degrees * 8f
                * Mathf.Clamp(0.45f / Mathf.Max(0.15f, duration), 0.7f, 1.4f);
            if (OnFovPunch != null) OnFovPunch.Invoke(degrees, duration);
        }

        /// <summary>Menace 0..1 -> pulsation de danger (vignette/aberration/UI).</summary>
        public void SetDangerPulse(float threat01)
        {
            _dangerPulse = Mathf.Clamp01(threat01);
            _dangerStamp = Time.unscaledTime;
        }

        // ================= Branchement automatique =================

        private void TryWire()
        {
            if (_wired) return;
            _gm = GameManager.Instance;
            if (_gm == null) return;
            _player = _gm.Player;
            _gm.OnCollect += HandleCollect;
            _gm.OnNearMiss += HandleNearMiss;
            _gm.OnCrash += HandleCrash;
            _gm.OnPowerUpActivated += HandlePowerUp;
            if (_player != null)
            {
                _player.OnLand += HandleLand;
                _player.OnJump += HandleJump;
                _player.OnLaneChanged += HandleLane;
                AttachHeroTrail();
            }
            _wired = true;
        }

        private void Unwire()
        {
            if (!_wired || _gm == null) return;
            _gm.OnCollect -= HandleCollect;
            _gm.OnNearMiss -= HandleNearMiss;
            _gm.OnCrash -= HandleCrash;
            _gm.OnPowerUpActivated -= HandlePowerUp;
            if (_player != null)
            {
                _player.OnLand -= HandleLand;
                _player.OnJump -= HandleJump;
                _player.OnLaneChanged -= HandleLane;
            }
            _wired = false;
        }

        /// <summary>Traînée lumineuse du héros, pilotée par vitesse/sprint/menace.</summary>
        private void AttachHeroTrail()
        {
            if (_heroTrail != null || _player == null) return;
            _heroTrail = AttachSpeedTrail(_player.transform,
                DesignSystem.ElectricCyan, 0.30f);
            _heroTrail.emitting = false;
        }

        private Vector3 PlayerPos(float up)
        {
            return _player != null
                ? _player.transform.position + Vector3.up * up
                : Vector3.up * up;
        }

        private void HandleCollect(CollectibleType type, PowerUpType powerUp)
        {
            if (AutoEffectsEnabled) PlayCollect(PlayerPos(1f), type);
        }

        private void HandlePowerUp(PowerUpType type)
        {
            if (AutoEffectsEnabled) PlayPowerUp(PlayerPos(1f), type);
        }

        private void HandleNearMiss()
        {
            if (AutoEffectsEnabled) PlayNearMiss(PlayerPos(1f));
        }

        private void HandleCrash(string cause)
        {
            if (AutoEffectsEnabled) PlayCrash(PlayerPos(0.8f));
        }

        private void HandleLand()
        {
            if (AutoEffectsEnabled) PlayLand(PlayerPos(0f), 1f);
        }

        private void HandleJump()
        {
            if (AutoEffectsEnabled) PlayJump(PlayerPos(0f));
        }

        private void HandleLane(int lane)
        {
            if (AutoEffectsEnabled && _player != null)
                PlayLaneWhoosh(_player.transform.position, _player.LastLaneChangeDirection);
        }

        // ================= Boucle =================

        private void Update()
        {
            TryWire();
            if (_player == null && _gm != null)
            {
                _player = _gm.Player;
                if (_player != null && _wired)
                {
                    _player.OnLand += HandleLand;
                    _player.OnJump += HandleJump;
                    _player.OnLaneChanged += HandleLane;
                    AttachHeroTrail();
                }
            }
            float dt = Time.deltaTime;

            // Secousse trauma : amplitude au carré, fréquences non harmoniques.
            if (_trauma > 0f)
            {
                _trauma = Mathf.Max(0f, _trauma - _traumaDecay * dt);
                float amp = _trauma * _trauma * 0.17f;
                float t = Time.time;
                ShakeOffset = new Vector3(
                    (Mathf.Sin(t * 71f) + Mathf.Sin(t * 113f) * 0.5f) * amp,
                    (Mathf.Sin(t * 83f + 1.7f) + Mathf.Sin(t * 97f) * 0.5f) * amp,
                    Mathf.Sin(t * 61f + 0.6f) * amp * 0.4f);
                ShakeRollDegrees = Mathf.Sin(t * 67f + 2.4f) * _trauma * _trauma * 2.6f;
                if (_trauma <= 0f) { ShakeOffset = Vector3.zero; ShakeRollDegrees = 0f; }
            }
            _shakeTime = Mathf.Max(0f, _shakeTime - dt);

            // Ressort FOV amorti (impulsions d'élan / de choc).
            _fovPunchVelocity += (-_fovPunch * 90f - _fovPunchVelocity * 11f)
                                 * Mathf.Min(dt, 0.033f);
            _fovPunch = Mathf.Clamp(_fovPunch + _fovPunchVelocity * dt, -9f, 9f);
            FovOffset = _fovPunch;

            if (Time.unscaledTime - _dangerStamp > 0.5f)
                _dangerPulse = Mathf.Max(0f, _dangerPulse - dt * 1.5f);
            // Pulsation de danger : battement de plus en plus rapide.
            float beatHz = Mathf.Lerp(1.1f, 2.3f, _dangerPulse);
            DangerPulse01 = _dangerPulse * _dangerPulse
                * (0.65f + 0.35f * Mathf.Sin(Time.time * beatHz * Mathf.PI * 2f));

            // Qualité adaptative : protège le framerate mobile.
            if (AdaptiveQuality && dt > 0f)
            {
                _frameAccum += dt; _frameCount++;
                if (_frameAccum >= 2f)
                {
                    _frameTime = _frameAccum / Mathf.Max(1, _frameCount);
                    _frameAccum = 0f; _frameCount = 0;
                    // Seuils relatifs au budget de cadence (60 Hz :
                    // 24/16 ms historiques ; 120 Hz : 12/8 ms) — sinon
                    // à 120 Hz on « remonterait » la qualité en ratant
                    // la cible de moitié.
                    float budgetSec = FrameRateManager.BudgetMs / 1000f;
                    if (_frameTime > budgetSec * 1.44f)
                        Quality01 = Mathf.Max(0.5f, Quality01 - 0.15f);
                    else if (_frameTime < budgetSec * 0.96f && Quality01 < _qualityBase)
                        Quality01 = Mathf.Min(_qualityBase, Quality01 + 0.1f);
                }
            }

            if (!AutoAtmosphere || _gm == null) return;
            GameState state = _gm.State;
            bool racing = state == GameState.Playing || state == GameState.Countdown;
            // La neige suit le joueur, défile vers la caméra.
            Vector3 anchor = _player != null ? _player.transform.position : Vector3.zero;
            Vector3 snowPos = new Vector3(anchor.x * 0.7f, 3.6f, anchor.z + 7f);
            if (_snowFar != null) _snowFar.transform.position = snowPos + Vector3.forward * 5f;
            if (_snowMid != null) _snowMid.transform.position = snowPos;
            if (_snowNear != null) _snowNear.transform.position = snowPos + Vector3.back * 3.5f;
            if (_speedLines != null)
                _speedLines.transform.position = new Vector3(anchor.x * 0.8f, 2.4f, anchor.z + 2.5f);

            // RÈGLE MÉTÉO V2.0 : neige uniquement sur les circuits neige
            // (glace/village) selon le profil du circuit — jamais forcée
            // dans le désert, la jungle, l'île, le volcan, etc.
            WeatherProfile weather = EnvironmentZones.GetTrackWeatherAt(
                _gm.CurrentTrack, _gm.Distance);
            float snowTarget = weather.HasSnow
                ? weather.Intensity * (racing ? 1f : 0.55f)
                : 0f;
            if (snowTarget <= 0.01f)
            {
                if (_snowEnabled || _snowIntensity > 0.01f)
                {
                    _snowEnabled = false;
                    _snowIntensity = 0f;
                    ApplySnowRates();
                    ClearSnowParticles(); // aucun flocon résiduel
                }
            }
            else if (Mathf.Abs(snowTarget - _snowIntensity) > 0.01f || !_snowEnabled)
            {
                _snowEnabled = true;
                _snowIntensity = Mathf.Lerp(_snowIntensity, snowTarget, 1f - Mathf.Exp(-1.5f * dt));
                ApplySnowRates();
            }
            // Lignes de vitesse : vitesse réelle + sprint + menace du poursuivant.
            float speed01 = 0f;
            if (state == GameState.Playing)
            {
                TrackDefinition def = GameCatalog.Track(_gm.CurrentTrack);
                speed01 = Mathf.InverseLerp(def.BaseSpeed * 1.25f, def.MaxSpeed * 1.35f,
                    _gm.EffectiveSpeed);
                // Tous les pouvoirs de vitesse donnent le même boost
                // réel (x1,4 GameManager) : lignes de vitesse pour
                // chacun, pas seulement le sprint héros — fusée,
                // hoverboard, véhicule au sol, vol et turbo inclus.
                if (_player != null && (_player.IsSprinting
                    || _player.IsRocketing || _player.IsHoverboarding
                    || _player.IsGroundVehicleActive
                    || _player.IsJetFlying
                    || _player.TurboRemaining > 0f))
                    speed01 = Mathf.Max(speed01, 0.85f);
                if (ChaserController.Instance != null)
                    speed01 = Mathf.Max(speed01, ChaserController.Instance.Threat01 * 0.75f);
            }
            float smoothed = Mathf.Lerp(_speedLineIntensity, speed01,
                1f - Mathf.Exp(-3f * dt));
            if (Mathf.Abs(smoothed - _speedLineIntensity) > 0.005f)
                SetSpeedLines(smoothed);

            // Rafales de vent : la neige dérive latéralement par vagues.
            _windPhase += dt;
            float gust = Mathf.Sin(_windPhase * 0.35f) * 0.5f
                       + Mathf.Sin(_windPhase * 0.13f + 2f) * 0.5f;
            SetSnowWind(_snowFar, gust * 1.4f);
            SetSnowWind(_snowMid, gust * 1.0f);
            SetSnowWind(_snowNear, gust * 0.6f);

            // Gerbe de neige au sol + traînée du héros selon la vitesse.
            if (_groundSpray != null)
            {
                _groundSpray.transform.position = new Vector3(
                    anchor.x, anchor.y + 0.08f, anchor.z - 0.35f);
                float spray = state == GameState.Playing && weather.HasSnow
                    ? Mathf.Clamp01(speed01 * 1.2f) * 55f * Quality01 : 0f;
                if (_player != null && _player.IsSliding) spray = Mathf.Max(spray, 42f);
                SetRate(_groundSpray, spray);
            }
            // Pouvoirs MYTHIQUES ELARUSH : traînée signature + burst
            // d'activation (front montant). Elaphe : étoilée rose <->
            // turquoise pendant le dash ; Arsalan : comète bleue <->
            // orange tant que le bouclier (1 ou 2 charges) est actif.
            bool mythicPowerActive = false;
            if (_player != null && state == GameState.Playing)
            {
                CharacterId hero = _player.SelectedCharacterId;
                mythicPowerActive =
                    (hero == CharacterId.Elaphe && _player.IsSprinting)
                    || (hero == CharacterId.Arsalan && _player.HasShield);
                if (mythicPowerActive && !_wasMythicPowerActive)
                {
                    Vector3 burstPos = PlayerPos(1f);
                    if (hero == CharacterId.Elaphe)
                    {
                        Emit(BurstKind.Sparkle, burstPos,
                            DesignSystem.Hex(0xF04E8C), 26);
                        Emit(BurstKind.Sparkle, burstPos,
                            DesignSystem.Hex(0x12B5C9), 20);
                        Emit(BurstKind.Ring, burstPos,
                            DesignSystem.PremiumGold, 22);
                    }
                    else
                    {
                        Emit(BurstKind.Ring, burstPos,
                            DesignSystem.Hex(0x1E9BD7), 28);
                        Emit(BurstKind.Embers, burstPos,
                            DesignSystem.Hex(0xF97316), 20);
                        Emit(BurstKind.Sparkle, burstPos,
                            DesignSystem.PremiumGold, 14);
                    }
                    RequestFovPunch(2.6f, 0.4f);
                }
            }
            _wasMythicPowerActive = mythicPowerActive;

            if (_heroTrail != null)
            {
                bool show = state == GameState.Playing
                    && (speed01 > 0.35f || mythicPowerActive
                        || (_player != null
                            && (_player.IsSprinting || _player.IsRocketing
                                || _player.IsHoverboarding
                                || _player.IsGroundVehicleActive
                                || _player.IsJetFlying
                                || _player.TurboRemaining > 0f
                                || _player.HasInvincibility)));
                _heroTrail.emitting = show;
                if (show)
                {
                    float w = 0.20f + speed01 * 0.22f;
                    if (mythicPowerActive) w += 0.10f;
                    _heroTrail.startWidth = w;
                    _heroTrail.time = 0.22f + speed01 * 0.22f
                        + (mythicPowerActive ? 0.12f : 0f);
                    // Or pour les protections propulsées (fusée,
                    // turbo, invincibilité), cyan pour les véhicules.
                    Color c = _player != null && (_player.IsRocketing
                        || _player.TurboRemaining > 0f
                        || _player.HasInvincibility)
                        ? DesignSystem.PremiumGold : DesignSystem.ElectricCyan;
                    if (mythicPowerActive && _player != null)
                    {
                        float blend = HeroPowerLogic.TrailBlend01(Time.time);
                        c = _player.SelectedCharacterId == CharacterId.Elaphe
                            ? Color.Lerp(DesignSystem.Hex(0xF04E8C),
                                DesignSystem.Hex(0x12B5C9), blend)
                            : Color.Lerp(DesignSystem.Hex(0x1E9BD7),
                                DesignSystem.Hex(0xF97316), blend);
                    }
                    _heroTrail.startColor = new Color(c.r, c.g, c.b,
                        mythicPowerActive ? 0.75f : 0.55f);
                    _heroTrail.endColor = new Color(c.r, c.g, c.b, 0f);
                }
            }
            // Lignes de vitesse teintées chaud quand Givre est tout proche.
            if (_speedLines != null)
            {
                ParticleSystem.MainModule main = _speedLines.main;
                main.startColor = Color.Lerp(
                    new Color(0.75f, 0.92f, 1f, 0.55f),
                    new Color(1f, 0.62f, 0.45f, 0.70f), DangerPulse01);
            }
        }
    }

    /// <summary>Flash expansif poolé (disque doux face caméra).</summary>
    internal class EffectsFlash : MonoBehaviour
    {
        private static readonly List<EffectsFlash> Pool = new List<EffectsFlash>();
        private static int _next;
        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private float _time, _duration = 0.45f;
        private Color _color;
        private bool _playing;

        public static EffectsFlash Take(Transform parent)
        {
            EffectsFlash flash;
            if (Pool.Count < 6)
            {
                GameObject go = PrimitiveBuilder.SoftDisc(parent, "BonusFlash",
                    Vector3.zero, 1f, Color.white);
                flash = go.AddComponent<EffectsFlash>();
                flash._renderer = go.GetComponent<Renderer>();
                flash._block = new MaterialPropertyBlock();
                Pool.Add(flash);
            }
            else
            {
                flash = Pool[_next % Pool.Count];
                _next++;
            }
            flash.gameObject.SetActive(true);
            return flash;
        }

        public void Play(Vector3 pos, Color color)
        {
            transform.position = pos;
            _color = color;
            _time = 0f;
            _playing = true;
        }

        private void Update()
        {
            if (!_playing) return;
            _time += Time.deltaTime;
            float t = Mathf.Clamp01(_time / _duration);
            float scale = Mathf.Lerp(0.35f, 2.3f, 1f - (1f - t) * (1f - t));
            transform.localScale = new Vector3(scale, 1f, scale);
            Camera cam = Camera.main;
            if (cam != null)
                transform.rotation = Quaternion.LookRotation(
                    transform.position - cam.transform.position)
                    * Quaternion.Euler(90f, 0f, 0f);
            if (_renderer != null)
            {
                Color c = new Color(_color.r, _color.g, _color.b,
                    (1f - t) * 0.75f);
                _block.SetColor("_BaseColor", c);
                _block.SetColor("_Color", c);
                _renderer.SetPropertyBlock(_block);
            }
            if (t >= 1f)
            {
                _playing = false;
                gameObject.SetActive(false);
            }
        }
    }

    /// <summary>Halo d'objet rare : pulse + toujours face caméra.</summary>
    internal class EffectsHaloPulse : MonoBehaviour
    {
        public float BaseRadius = 0.85f;
        public Color Color = Color.white;
        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private float _phase;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            _phase = Mathf.Abs(Mathf.Sin(transform.position.x * 12.9f)) * 6.28f;
        }

        private void Update()
        {
            float t = Time.time * 3.2f + _phase;
            float scale = BaseRadius * (1f + Mathf.Sin(t) * 0.16f);
            transform.localScale = new Vector3(scale, 1f, scale);
            Camera cam = Camera.main;
            if (cam != null)
                transform.rotation = Quaternion.LookRotation(
                    transform.position - cam.transform.position)
                    * Quaternion.Euler(90f, 0f, 0f);
            if (_renderer != null)
            {
                Color c = new Color(Color.r, Color.g, Color.b,
                    0.42f + Mathf.Sin(t) * 0.16f);
                _block.SetColor("_BaseColor", c);
                _block.SetColor("_Color", c);
                _renderer.SetPropertyBlock(_block);
            }
        }
    }
}
