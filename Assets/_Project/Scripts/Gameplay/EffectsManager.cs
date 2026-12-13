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

        private enum BurstKind
        {
            Sparkle, Confetti, IceShards, SnowPuff, Ring, Streaks, Hearts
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
        private ParticleSystem _snowFar, _snowMid, _snowNear, _speedLines;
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

        /// <summary>Neige ambiante on/off + intensité (tempête = 1, menu = 0,4).</summary>
        public void SetAmbientSnow(bool enabled, float intensity01 = 1f)
        {
            _snowEnabled = enabled;
            _snowIntensity = Mathf.Clamp01(intensity01);
            ApplySnowRates();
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

        public void PlayCollect(Vector3 pos) { PlayCollect(pos, CollectibleType.Gift); }

        public void PlayCollect(Vector3 pos, CollectibleType type)
        {
            switch (type)
            {
                case CollectibleType.Star:
                    Emit(BurstKind.Sparkle, pos, DesignSystem.PremiumGold, 22);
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
            PlayBonusFlash(pos, DesignSystem.PremiumGold);
        }

        /// <summary>Collision : éclats de glace + neige + secousse.</summary>
        public void PlayCrash(Vector3 pos)
        {
            PlayIceShatter(pos);
            Emit(BurstKind.SnowPuff, pos, Color.white, 26);
            RequestShake(0.09f, 0.45f);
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
                Mathf.RoundToInt(20f * Mathf.Clamp(strength, 0.3f, 1.6f)));
            Emit(BurstKind.Ring, ground, new Color(0.85f, 0.95f, 1f), 12);
        }

        /// <summary>Petit nuage de neige sous un pied (heavy = poursuivant).</summary>
        public void PlayFootstep(Vector3 pos, bool heavy = false)
        {
            Emit(BurstKind.SnowPuff, pos, new Color(0.92f, 0.97f, 1f), heavy ? 9 : 5);
        }

        public void PlayJump(Vector3 pos)
        {
            Emit(BurstKind.SnowPuff, new Vector3(pos.x, pos.y + 0.10f, pos.z), Color.white, 12);
            Emit(BurstKind.Streaks, pos + Vector3.up * 0.5f,
                new Color(0.75f, 0.92f, 1f, 0.8f), 8);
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
            Emit(BurstKind.Streaks, pos, new Color(1f, 0.9f, 0.55f, 0.9f), 16);
            Emit(BurstKind.Sparkle, pos, DesignSystem.PremiumGold, 8);
        }

        public void PlayStumble(Vector3 pos)
        {
            Emit(BurstKind.IceShards, pos, new Color(0.62f, 0.91f, 1f), 16);
            Emit(BurstKind.SnowPuff, new Vector3(pos.x, 0.15f, pos.z), Color.white, 16);
            RequestShake(0.05f, 0.32f);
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
            PlayBonusFlash(pos, color);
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
            PlayGiftExplosion(pos);
            Emit(BurstKind.SnowPuff, new Vector3(pos.x, 0.2f, pos.z), Color.white, 30);
            Emit(BurstKind.Hearts, pos + Vector3.up * 0.4f,
                new Color(1f, 0.55f, 0.70f), 12);
            RequestShake(0.11f, 0.6f);
        }

        public void PlayCelebrate(Vector3 pos)
        {
            Emit(BurstKind.Confetti, pos, DesignSystem.PremiumGold, 30);
            Emit(BurstKind.Confetti, pos, DesignSystem.ElectricCyan, 24);
            Emit(BurstKind.Hearts, pos, new Color(1f, 0.55f, 0.70f), 14);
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

        /// <summary>Demande une secousse (événement + ShakeOffset lisible).</summary>
        public void RequestShake(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f) return;
            if (amplitude >= _shakeAmplitude * Mathf.Clamp01(_shakeTime / Mathf.Max(0.01f, _shakeDuration)))
            {
                _shakeAmplitude = amplitude;
                _shakeDuration = duration;
                _shakeTime = duration;
            }
            if (OnCameraShake != null) OnCameraShake.Invoke(amplitude, duration);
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
                }
            }
            float dt = Time.deltaTime;

            // Secousse : fréquences non harmoniques, décroissance linéaire.
            if (_shakeTime > 0f)
            {
                _shakeTime -= dt;
                float amp = _shakeAmplitude * Mathf.Clamp01(_shakeTime / _shakeDuration);
                float t = Time.time;
                ShakeOffset = new Vector3(
                    Mathf.Sin(t * 71f) * amp, Mathf.Sin(t * 83f + 1.7f) * amp, 0f);
                if (_shakeTime <= 0f) { ShakeOffset = Vector3.zero; _shakeAmplitude = 0f; }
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

            float snowTarget = racing ? 1f : 0.45f;
            if (Mathf.Abs(snowTarget - _snowIntensity) > 0.01f || !_snowEnabled)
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
                if (_player != null && _player.IsSprinting) speed01 = Mathf.Max(speed01, 0.85f);
                if (ChaserController.Instance != null)
                    speed01 = Mathf.Max(speed01, ChaserController.Instance.Threat01 * 0.75f);
            }
            float smoothed = Mathf.Lerp(_speedLineIntensity, speed01,
                1f - Mathf.Exp(-3f * dt));
            if (Mathf.Abs(smoothed - _speedLineIntensity) > 0.005f)
                SetSpeedLines(smoothed);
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
