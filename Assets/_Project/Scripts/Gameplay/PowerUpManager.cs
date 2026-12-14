using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Power-ups FROST RUN (ramassés sur la piste). GameContracts.PowerUpType
    /// (lecture seule) ne couvre que Boots/ScoreX2/Shield/Magnet : ce nouvel
    /// enum étend le catalogue sans casser l'existant. Correspondances :
    /// SuperJump &lt;-&gt; Boots, IceShield &lt;-&gt; Shield, Magnet, ScoreX2.
    /// ChristmasRocket / MysteryGift / Invincibility sont nouveaux.
    /// Pouvoirs héros (inchangés, PlayerController) : Niko bouclier de glace,
    /// Zia aimant, Kai grappin courte distance, Amira accélération traversante.
    /// </summary>
    public enum FrostPowerUpType
    {
        None = 0,
        Magnet = 1,          // aimant à pièces/cadeaux
        IceShield = 2,       // absorbe un choc
        SuperJump = 3,       // sauts plus hauts (ex-Boots)
        ChristmasRocket = 4, // propulsion vitesse + invincibilité courte
        ScoreX2 = 5,         // multiplicateur x2
        MysteryGift = 6,     // récompense aléatoire instantanée
        Invincibility = 7,   // traverse tout quelques secondes
        Hoverboard = 8,      // trottinette volante : vitesse + protection 1 crash
        JetpackPlane = 9     // mini-avion : vol + pièces en hauteur
    }

    /// <summary>Récompense tirée par un cadeau mystère (pour le toast HUD).</summary>
    public enum MysteryReward
    {
        None = 0,
        GoldenGift = 1,
        StarBurst = 2,
        AbilityCharge = 3,
        RandomPowerUp = 4
    }

    /// <summary>Événements temporaires aléatoires de la passe premium.</summary>
    public enum WorldEventType
    {
        None = 0,
        Snowstorm = 1,   // visibilité réduite, pièces/score x2
        GiftRain = 2,    // pluie de cadeaux parachute à attraper
        GoldenTrain = 3  // train spécial doré qui arrive (grosse récompense)
    }

    /// <summary>
    /// État et durées des power-ups ramassés. Créé automatiquement par
    /// TrackManager/PlayerController (Ensure) : aucun branchement bootstrap
    /// requis. Les EFFETS physiques vivent dans PlayerController (timers,
    /// bouclier, aimant, boost) ; ce manager tient le catalogue, les durées,
    /// les événements et l'API HUD, et pousse les effets au joueur.
    ///
    /// API HUD (zéro allocation) :
    ///   PowerUpManager.Instance.PrimaryType / PrimaryRemaining / PrimaryDuration
    ///   IsActive(type), GetRemaining(type), GetDuration(type),
    ///   ActiveCount, GetActiveAt(index, out type, out remaining, out duration)
    /// Événements : OnPowerUpActivated(type, duration), OnPowerUpExpired(type),
    /// OnMysteryReward(reward, grantedPowerUp).
    ///
    /// DIRECTEUR D'ÉVÉNEMENTS (passe premium, même fichier) : relie les
    /// descripteurs du TrackPlanner (mouvements d'obstacles, bonus rares,
    /// anneaux boost, étoile filante) aux vues spawnées par TrackManager,
    /// et pilote les événements temporaires aléatoires (tempête de neige
    /// x2, pluie de cadeaux, train doré) annoncés par phrase HUD existante
    /// (GameManager.EmitPhrase) + événements ci-dessous pour le HUD :
    ///   OnWorldEventStarted(type, duration) / OnWorldEventEnded(type)
    ///   OnIncomingTrainWarning(golden, lane)
    ///   ActiveEvent / ActiveEventRemaining / CoinMultiplier
    /// Pooling intégral, zéro allocation par frame en régime établi.
    /// </summary>
    // LateUpdate après l'ambiance des zones (EnvironmentDirector) :
    // le fog de tempête doit gagner chaque frame.
    [DefaultExecutionOrder(500)]
    public class PowerUpManager : MonoBehaviour
    {
        public static PowerUpManager Instance { get; private set; }

        public event Action<FrostPowerUpType, float> OnPowerUpActivated;
        public event Action<FrostPowerUpType> OnPowerUpExpired;
        public event Action<MysteryReward, FrostPowerUpType> OnMysteryReward;

        // ---- Directeur d'événements premium (API HUD) ----
        public event Action<WorldEventType, float> OnWorldEventStarted;
        public event Action<WorldEventType> OnWorldEventEnded;
        public event Action<bool, int> OnIncomingTrainWarning; // (doré, voie)
        public WorldEventType ActiveEvent { get; private set; }
        public float ActiveEventRemaining { get; private set; }
        /// <summary>Multiplicateur de pièces/score en cours (tempête : x2).</summary>
        public int CoinMultiplier { get { return ActiveEvent == WorldEventType.Snowstorm ? 2 : 1; } }

        /// <summary>Force un événement de course (playtest/QA, futurs
        /// modes spéciaux). Termine proprement l'événement en cours.</summary>
        public void ForceWorldEvent(WorldEventType type)
        {
            if (type == WorldEventType.None || GM == null) return;
            if (ActiveEvent != WorldEventType.None) EndWorldEvent(false);
            switch (type)
            {
                case WorldEventType.Snowstorm: StartSnowstorm(); break;
                case WorldEventType.GiftRain: StartGiftRain(); break;
                case WorldEventType.GoldenTrain: StartGoldenTrainEvent(); break;
            }
        }

        private const int TypeCount = 10;
        private static readonly FrostPowerUpType[] MysteryPool =
        {
            FrostPowerUpType.Magnet, FrostPowerUpType.IceShield,
            FrostPowerUpType.SuperJump, FrostPowerUpType.ScoreX2,
            FrostPowerUpType.Invincibility, FrostPowerUpType.ChristmasRocket,
            FrostPowerUpType.Hoverboard, FrostPowerUpType.JetpackPlane,
        };
        private readonly float[] _remaining = new float[TypeCount];
        private readonly float[] _duration = new float[TypeCount];
        private FrostPowerUpType _primary = FrostPowerUpType.None;

        private GameManager GM { get { return GameManager.Instance; } }

        /// <summary>Crée le manager s'il n'existe pas (enfant de parent).</summary>
        public static PowerUpManager Ensure(Transform parent)
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("PowerUpManager");
            if (parent != null) go.transform.SetParent(parent, false);
            return go.AddComponent<PowerUpManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            ObstacleView.OnIncomingWarning += HandleIncomingWarning;
            ObstacleView.OnIncomingCrossed += HandleIncomingCrossed;
        }

        private void OnDestroy()
        {
            ObstacleView.OnIncomingWarning -= HandleIncomingWarning;
            ObstacleView.OnIncomingCrossed -= HandleIncomingCrossed;
            if (Instance == this) Instance = null;
        }

        // ================= Catalogue =================

        public static float DefaultDuration(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.Magnet: return 9f;
                case FrostPowerUpType.IceShield: return 14f;   // ou jusqu'au choc
                case FrostPowerUpType.SuperJump: return 9f;
                case FrostPowerUpType.ChristmasRocket: return 3.2f;
                case FrostPowerUpType.ScoreX2: return 12f;
                case FrostPowerUpType.Invincibility: return 6f;
                case FrostPowerUpType.Hoverboard: return 10f;
                case FrostPowerUpType.JetpackPlane: return 8f;
                default: return 0f; // MysteryGift : instantané
            }
        }

        /// <summary>
        /// Durée avec améliorations boutique (+15 %/niveau, ids UiIntegration :
        /// magnet / shield / boots / score_x2, clés PlayerPrefs pnd_upgrade_*).
        /// </summary>
        public static float UpgradedDuration(FrostPowerUpType type)
        {
            string id;
            switch (type)
            {
                case FrostPowerUpType.Magnet: id = "magnet"; break;
                case FrostPowerUpType.IceShield: id = "shield"; break;
                case FrostPowerUpType.SuperJump: id = "boots"; break;
                case FrostPowerUpType.ScoreX2: id = "score_x2"; break;
                default: return DefaultDuration(type);
            }
            int level = Mathf.Clamp(PlayerPrefs.GetInt("pnd_upgrade_" + id, 0), 0, 5);
            return DefaultDuration(type) * (1f + 0.15f * level);
        }

        public static string DisplayNameFr(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.Magnet: return "Aimant magnétique";
                case FrostPowerUpType.IceShield: return "Bouclier de glace";
                case FrostPowerUpType.SuperJump: return "Super saut";
                case FrostPowerUpType.ChristmasRocket: return "Fusée de Noël";
                case FrostPowerUpType.ScoreX2: return "Score x2";
                case FrostPowerUpType.MysteryGift: return "Cadeau mystère";
                case FrostPowerUpType.Invincibility: return "Invincibilité";
                case FrostPowerUpType.Hoverboard: return "Hoverboard turbo";
                case FrostPowerUpType.JetpackPlane: return "Mini-avion jetpack";
                default: return "";
            }
        }

        public static string DisplayNameEn(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.Magnet: return "Magnet";
                case FrostPowerUpType.IceShield: return "Ice Shield";
                case FrostPowerUpType.SuperJump: return "Super Jump";
                case FrostPowerUpType.ChristmasRocket: return "Christmas Rocket";
                case FrostPowerUpType.ScoreX2: return "Score x2";
                case FrostPowerUpType.MysteryGift: return "Mystery Gift";
                case FrostPowerUpType.Invincibility: return "Invincibility";
                case FrostPowerUpType.Hoverboard: return "Turbo Hoverboard";
                case FrostPowerUpType.JetpackPlane: return "Jetpack Plane";
                default: return "";
            }
        }

        public static Color IconColor(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.Magnet: return DesignSystem.CoralRed;
                case FrostPowerUpType.IceShield: return DesignSystem.ElectricCyan;
                case FrostPowerUpType.SuperJump: return DesignSystem.SuccessGreen;
                case FrostPowerUpType.ChristmasRocket: return DesignSystem.Hex(0xF97316);
                case FrostPowerUpType.ScoreX2: return DesignSystem.PremiumGold;
                case FrostPowerUpType.MysteryGift: return DesignSystem.Hex(0xA855F7);
                case FrostPowerUpType.Invincibility: return DesignSystem.Hex(0xFFE3A3);
                case FrostPowerUpType.Hoverboard: return DesignSystem.Hex(0x22D3EE);
                case FrostPowerUpType.JetpackPlane: return DesignSystem.Hex(0xFF4FD8);
                default: return DesignSystem.MutedBlue;
            }
        }

        /// <summary>Conversion vers l'ancien enum (HUD/événements GameManager).</summary>
        public static PowerUpType ToLegacy(FrostPowerUpType type)
        {
            switch (type)
            {
                case FrostPowerUpType.SuperJump: return PowerUpType.Boots;
                case FrostPowerUpType.ScoreX2: return PowerUpType.ScoreX2;
                case FrostPowerUpType.IceShield: return PowerUpType.Shield;
                case FrostPowerUpType.Magnet: return PowerUpType.Magnet;
                default: return PowerUpType.None;
            }
        }

        public static FrostPowerUpType FromLegacy(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Boots: return FrostPowerUpType.SuperJump;
                case PowerUpType.ScoreX2: return FrostPowerUpType.ScoreX2;
                case PowerUpType.Shield: return FrostPowerUpType.IceShield;
                case PowerUpType.Magnet: return FrostPowerUpType.Magnet;
                default: return FrostPowerUpType.None;
            }
        }

        // ================= API HUD =================

        public bool IsActive(FrostPowerUpType type)
        {
            return type != FrostPowerUpType.None && _remaining[(int)type] > 0f;
        }

        public float GetRemaining(FrostPowerUpType type)
        {
            return type == FrostPowerUpType.None ? 0f : _remaining[(int)type];
        }

        public float GetDuration(FrostPowerUpType type)
        {
            return type == FrostPowerUpType.None ? 0f : _duration[(int)type];
        }

        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 1; i < TypeCount; i++)
                    if (_remaining[i] > 0f) count++;
                return count;
            }
        }

        /// <summary>Énumération sans allocation des power-ups actifs (HUD).</summary>
        public bool GetActiveAt(int index, out FrostPowerUpType type,
            out float remaining, out float duration)
        {
            type = FrostPowerUpType.None;
            remaining = 0f;
            duration = 0f;
            if (index < 0) return false;
            for (int i = 1; i < TypeCount; i++)
            {
                if (_remaining[i] <= 0f) continue;
                if (index == 0)
                {
                    type = (FrostPowerUpType)i;
                    remaining = _remaining[i];
                    duration = _duration[i];
                    return true;
                }
                index--;
            }
            return false;
        }

        /// <summary>Power-up à mettre en avant dans le HUD (le plus récent actif).</summary>
        public FrostPowerUpType PrimaryType
        {
            get
            {
                if (IsActive(_primary)) return _primary;
                for (int i = 1; i < TypeCount; i++)
                    if (_remaining[i] > 0f) return (FrostPowerUpType)i;
                return FrostPowerUpType.None;
            }
        }

        public float PrimaryRemaining { get { return GetRemaining(PrimaryType); } }
        public float PrimaryDuration { get { return GetDuration(PrimaryType); } }

        // ================= Activation =================

        /// <summary>Active un power-up ramassé (ou via l'ancien ApplyPowerUp).</summary>
        public void Activate(FrostPowerUpType type)
        {
            if (type == FrostPowerUpType.None) return;
            if (type == FrostPowerUpType.MysteryGift)
            {
                ActivateMystery();
                return;
            }

            float duration = UpgradedDuration(type);
            // Re-ramassage pendant l'effet (revues M5/M7) : on prolonge
            // au maximum des deux, jamais d'écrasement à la baisse, et
            // le joueur reçoit le temps effectif restant pour que son
            // timer et celui-ci expirent ensemble (grâce d'atterrissage
            // avion/hoverboard incluse, une seule fois).
            float remaining = Mathf.Max(_remaining[(int)type], duration);
            _remaining[(int)type] = remaining;
            _duration[(int)type] = Mathf.Max(_duration[(int)type], remaining);
            _primary = type;

            PlayerController player = GM != null ? GM.Player : null;
            if (player != null) player.ApplyPowerUpEffect(type, remaining);

            PlaySfx(type);
            if (GM != null)
                GM.EmitPhrase(GM.Language == "en" ? DisplayNameEn(type) + "!" : DisplayNameFr(type) + " !");
            if (OnPowerUpActivated != null) OnPowerUpActivated.Invoke(type, duration);
            // Réaction visage : le canal historique GameManager est
            // aussi notifié pour les types sans équivalent legacy.
            if (GM != null) GM.NotifyFrostPowerUpActivated(type);
        }

        /// <summary>
        /// Activation silencieuse (événements : tempête x2) : même effet et
        /// même événement HUD que Activate, sans phrase ni son doublonnés.
        /// </summary>
        public void ActivateSilent(FrostPowerUpType type, float duration)
        {
            if (type == FrostPowerUpType.None || type == FrostPowerUpType.MysteryGift)
                return;
            float remaining = Mathf.Max(_remaining[(int)type], duration);
            _remaining[(int)type] = remaining;
            _duration[(int)type] = Mathf.Max(_duration[(int)type], remaining);
            _primary = type;
            PlayerController player = GM != null ? GM.Player : null;
            if (player != null) player.ApplyPowerUpEffect(type, remaining);
            if (OnPowerUpActivated != null) OnPowerUpActivated.Invoke(type, remaining);
        }

        private void ActivateMystery()
        {
            float roll = UnityEngine.Random.value;
            MysteryReward reward;
            FrostPowerUpType granted = FrostPowerUpType.None;

            if (roll < 0.30f)
            {
                reward = MysteryReward.GoldenGift;
                if (GM != null) GM.CollectItem(CollectibleType.GoldenGift, PowerUpType.None);
            }
            else if (roll < 0.55f)
            {
                reward = MysteryReward.StarBurst;
                if (GM != null)
                {
                    GM.CollectItem(CollectibleType.Star, PowerUpType.None);
                    if (GM.Economy != null) GM.Economy.AddStars(4);
                }
            }
            else if (roll < 0.75f)
            {
                reward = MysteryReward.AbilityCharge;
                PlayerController player = GM != null ? GM.Player : null;
                if (player != null) player.AddAbilityCharge(0.55f);
                PlaySfx(FrostPowerUpType.MysteryGift);
            }
            else
            {
                reward = MysteryReward.RandomPowerUp;
                granted = MysteryPool[UnityEngine.Random.Range(0, MysteryPool.Length)];
                Activate(granted); // émet phrase + événement du power-up offert
            }

            if (reward != MysteryReward.RandomPowerUp && GM != null)
            {
                GM.EmitPhrase(GM.Language == "en" ? "Mystery Gift!" : "Cadeau mystère !");
                PlaySfx(FrostPowerUpType.MysteryGift);
            }
            if (OnMysteryReward != null) OnMysteryReward.Invoke(reward, granted);
            if (OnPowerUpActivated != null) OnPowerUpActivated.Invoke(FrostPowerUpType.MysteryGift, 0f);
        }

        /// <summary>Le bouclier a absorbé un choc : son timer s'arrête net.</summary>
        /// <summary>L'hoverboard a absorbé un crash : il se brise et s'éteint.</summary>
        public void NotifyHoverboardConsumed()
        {
            if (_remaining[(int)FrostPowerUpType.Hoverboard] <= 0f) return;
            _remaining[(int)FrostPowerUpType.Hoverboard] = 0f;
            PlayerController player = GM != null ? GM.Player : null;
            if (player != null) player.OnPowerUpEffectExpired(FrostPowerUpType.Hoverboard);
            if (OnPowerUpExpired != null) OnPowerUpExpired.Invoke(FrostPowerUpType.Hoverboard);
        }

        public void NotifyShieldConsumed()
        {
            if (_remaining[(int)FrostPowerUpType.IceShield] <= 0f) return;
            _remaining[(int)FrostPowerUpType.IceShield] = 0f;
            if (OnPowerUpExpired != null) OnPowerUpExpired.Invoke(FrostPowerUpType.IceShield);
        }

        public void ResetForRun()
        {
            for (int i = 0; i < TypeCount; i++)
            {
                _remaining[i] = 0f;
                _duration[i] = 0f;
            }
            _primary = FrostPowerUpType.None;
            ResetDirector();
        }

        private void Update()
        {
            if (GM != null && ActiveEvent != WorldEventType.None &&
                (GM.State == GameState.GameOver || GM.State == GameState.Home))
                EndWorldEvent(false);
            if (GM == null || GM.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            DirectorUpdate(dt);
            for (int i = 1; i < TypeCount; i++)
            {
                if (_remaining[i] <= 0f) continue;
                _remaining[i] -= dt;
                if (_remaining[i] <= 0f)
                {
                    _remaining[i] = 0f;
                    FrostPowerUpType type = (FrostPowerUpType)i;
                    PlayerController player = GM.Player;
                    if (player != null) player.OnPowerUpEffectExpired(type);
                    if (OnPowerUpExpired != null) OnPowerUpExpired.Invoke(type);
                }
            }
        }

        private void PlaySfx(FrostPowerUpType type)
        {
            if (GM == null || GM.Audio == null) return;
            switch (type)
            {
                case FrostPowerUpType.ChristmasRocket:
                    GM.Audio.PlaySfx("combo", 0.8f);
                    break;
                case FrostPowerUpType.MysteryGift:
                    GM.Audio.PlaySfx("combo", 1.3f);
                    break;
                case FrostPowerUpType.Invincibility:
                    GM.Audio.PlaySfx("powerup", 1.35f);
                    break;
                case FrostPowerUpType.IceShield:
                    GM.Audio.PlaySfx("powerup", 0.9f);
                    break;
                case FrostPowerUpType.Hoverboard:
                    GM.Audio.PlaySfx("hoverboard", 1f);
                    break;
                case FrostPowerUpType.JetpackPlane:
                    GM.Audio.PlaySfx("jetpack", 1f);
                    break;
                default:
                    GM.Audio.PlaySfx("powerup", 1.1f);
                    break;
            }
        }
        // ================= Directeur d'événements premium =================
        // Relie les descripteurs TrackPlanner (mouvements + bonus) au monde
        // spawnée par TrackManager, sans modifier TrackManager : les vues
        // d'obstacles se signalent via ObstacleView.ActiveViews, les bonus
        // et objets d'événement vivent dans un pool propre au directeur et
        // sont positionnés en distance de course (z = Distance - TrackDistance),
        // donc exactement synchrones avec le défilement, boosts compris.

        private enum DirectorItemKind
        {
            Coin, RareGoldenGift, BoostRing, ShootingStar, RainGift
        }

        private class DirectorItem
        {
            public DirectorItemKind Kind;
            public GameObject Object;
            public Transform Transform;
            public CollectibleView View;
            public int PoolKey;
            public int Lane;
            public float Distance;   // distance de collecte (course)
            public float Y;
            public float PrevZ;
            public int Variant;      // index d'anneau / cadeau doré pluie
            public bool Collecting;
            public float CollectTimer;
            public bool Evaluated;
            // Pluie de cadeaux / étoile filante (mouvement propre)
            public float Z;
            public float FallSpeed;
        }

        private const int DirectorPoolKeyCoin = 1;
        private const int DirectorPoolKeyRareGolden = 2;
        private const int DirectorPoolKeyRing = 3;
        private const int DirectorPoolKeyShootingStar = 4;
        private const int DirectorPoolKeyRainGift = 5;
        private const int DirectorPoolKeyRainGolden = 6;

        private readonly List<DirectorItem> _directorItems = new List<DirectorItem>(48);
        private readonly Stack<DirectorItem> _directorItemPool = new Stack<DirectorItem>();
        private readonly Dictionary<int, Stack<GameObject>> _directorObjectPool =
            new Dictionary<int, Stack<GameObject>>();

        private float _nextEventDistance = 680f;
        private float _giftRainTimer;
        private float _hornTimer = -1f;
        private bool _hornGolden;
        private SegmentSpawner _cachedSpawner;
        private Transform _stormStreaks;
        private readonly Transform[] _streakTransforms = new Transform[18];
        private bool _fogSaved;
        private bool _savedFog;
        private float _savedFogStart;
        private float _savedFogEnd;
        private Color _savedFogColor;

        private bool French { get { return GM == null || GM.Language != "en"; } }

        private void ResetDirector()
        {
            for (int i = _directorItems.Count - 1; i >= 0; i--)
                ReturnDirectorItem(_directorItems[i]);
            _directorItems.Clear();
            EndWorldEvent(false);
            ActiveEvent = WorldEventType.None;
            ActiveEventRemaining = 0f;
            _nextEventDistance = 680f + UnityEngine.Random.Range(0f, 220f);
            _hornTimer = -1f;
        }

        private void DirectorUpdate(float dt)
        {
            TrackManager track = GM.Track;
            if (track == null || track.IsPreview) return;

            BindObstacleMotions(track, dt);
            SpawnPlannedBonuses(track);
            UpdateDirectorItems(track, dt);
            UpdateWorldEvent(dt);

            if (_hornTimer > 0f)
            {
                _hornTimer -= dt;
                if (_hornTimer <= 0f && GM.Audio != null)
                    GM.Audio.PlaySfx("chaseralert", _hornGolden ? 1.25f : 0.95f);
            }
        }

        // ---------- Liaison mouvements planificateur -> vues ----------

        private void BindObstacleMotions(TrackManager track, float dt)
        {
            TrackPlanner planner = track.Planner;
            if (planner == null) return;
            List<MotionDescriptor> pending = planner.PendingMotions;

            // Descripteurs périmés (rangée déjà passée) : jamais reliés à un
            // obstacle ultérieur identique par erreur.
            for (int i = pending.Count - 1; i >= 0; i--)
                if (pending[i].BeatDistance < track.TrackDistance - 25f)
                    pending.RemoveAt(i);

            List<ObstacleView> views = ObstacleView.ActiveViews;
            for (int v = 0; v < views.Count; v++)
            {
                ObstacleView view = views[v];
                if (view.MotionBound) continue;
                view.BindAge += dt;
                int match = -1;
                for (int i = 0; i < pending.Count; i++)
                {
                    MotionDescriptor d = pending[i];
                    // Liaison EXACTE par distance : sans elle, un
                    // descripteur « train arrivant » pouvait être relié à
                    // un autre train même voie/longueur proche, qui
                    // téléportait visuellement et devenait traversable
                    // (collision à la mauvaise distance).
                    float descriptorFront = d.Kind == ObstacleKind.ChristmasTrain
                        ? d.BeatDistance
                        : d.BeatDistance - d.Length * 0.5f;
                    // Boule roulante spawnée 3,6 m plus loin (TrackManager).
                    if (d.Kind == ObstacleKind.GiantSnowball)
                        descriptorFront += 3.6f;
                    if (d.Kind == view.Kind && d.Lane == view.Lane &&
                        Mathf.Abs(d.Length - view.Length) < 1.15f &&
                        Mathf.Abs(descriptorFront - view.FrontDistance) < 2.0f)
                    {
                        match = i;
                        break;
                    }
                }
                if (match >= 0)
                {
                    MotionDescriptor descriptor = pending[match];
                    pending.RemoveAt(match);
                    string badge = null;
                    if (descriptor.Motion == ObstacleMotion.IncomingTrain)
                        badge = descriptor.Golden
                            ? (French ? "★ TRAIN DORÉ !" : "★ GOLDEN TRAIN!")
                            : (French ? "⚠ TRAIN !" : "⚠ TRAIN!");
                    view.ApplyMotion(descriptor, badge);
                }
                else if (view.BindAge > 0.4f)
                {
                    view.MarkStatic();
                }
            }
        }

        // ---------- Bonus planifiés (cadeau rare, anneaux, étoile, guidage) ----------

        private void SpawnPlannedBonuses(TrackManager track)
        {
            TrackPlanner planner = track.Planner;
            if (planner == null) return;
            List<BonusDescriptor> pending = planner.PendingBonuses;
            float horizon = 112f;
            if (_cachedSpawner == null)
                _cachedSpawner = track.GetComponent<SegmentSpawner>();
            if (_cachedSpawner != null)
                horizon = Mathf.Clamp(_cachedSpawner.HorizonZ, 96f, 128f);

            for (int i = pending.Count - 1; i >= 0; i--)
            {
                BonusDescriptor bonus = pending[i];
                float z = bonus.Distance - track.TrackDistance;
                if (z < -6f)
                {
                    pending.RemoveAt(i); // manqué (reprise, preview...) : on jette
                    continue;
                }
                if (z > horizon) continue;
                pending.RemoveAt(i);
                SpawnBonus(bonus);
            }
        }

        private void SpawnBonus(BonusDescriptor bonus)
        {
            switch (bonus.Kind)
            {
                case PlannedBonusKind.CoinArcGuide:
                {
                    // Arc guidant le saut de séquence (mêmes hauteurs que
                    // les arcs de TrackManager).
                    // Décalé de +0,6 m : ne se superpose pas à l'arc que
                    // TrackManager pose parfois sur le même obstacle.
                    SpawnDirectorItem(DirectorItemKind.Coin, DirectorPoolKeyCoin,
                        bonus.Lane, bonus.Distance - 1.8f, 1.45f, 0);
                    SpawnDirectorItem(DirectorItemKind.Coin, DirectorPoolKeyCoin,
                        bonus.Lane, bonus.Distance - 0.6f, 1.95f, 0);
                    SpawnDirectorItem(DirectorItemKind.Coin, DirectorPoolKeyCoin,
                        bonus.Lane, bonus.Distance + 0.6f, 2.10f, 0);
                    SpawnDirectorItem(DirectorItemKind.Coin, DirectorPoolKeyCoin,
                        bonus.Lane, bonus.Distance + 1.8f, 1.95f, 0);
                    SpawnDirectorItem(DirectorItemKind.Coin, DirectorPoolKeyCoin,
                        bonus.Lane, bonus.Distance + 3.0f, 1.45f, 0);
                    break;
                }
                case PlannedBonusKind.CoinLineLow:
                {
                    for (int i = 0; i < 4; i++)
                        SpawnDirectorItem(DirectorItemKind.Coin, DirectorPoolKeyCoin,
                            bonus.Lane, bonus.Distance - 2.65f + i * 1.9f, 0.55f, 0);
                    break;
                }
                case PlannedBonusKind.GoldenGiftRare:
                    SpawnDirectorItem(DirectorItemKind.RareGoldenGift,
                        DirectorPoolKeyRareGolden, bonus.Lane, bonus.Distance, 0.95f, 0);
                    break;
                case PlannedBonusKind.BoostRingSequence:
                {
                    // 4 anneaux enchaînés, slalom d'une voie max entre
                    // anneaux (11 m = ~0,5 s à pleine vitesse : faisable).
                    int dir = bonus.Lane > 0 ? -1
                        : bonus.Lane < 0 ? 1
                        : (UnityEngine.Random.value < 0.5f ? -1 : 1);
                    int[] lanes = { bonus.Lane, bonus.Lane + dir,
                        bonus.Lane + dir, bonus.Lane };
                    for (int i = 0; i < 4; i++)
                        SpawnDirectorItem(DirectorItemKind.BoostRing,
                            DirectorPoolKeyRing, Mathf.Clamp(lanes[i], -1, 1),
                            bonus.Distance + i * 11f, 1.15f, i);
                    break;
                }
                case PlannedBonusKind.ShootingStar:
                    SpawnDirectorItem(DirectorItemKind.ShootingStar,
                        DirectorPoolKeyShootingStar, bonus.Lane, bonus.Distance, 0.95f, 0);
                    break;
            }
        }

        private DirectorItem SpawnDirectorItem(DirectorItemKind kind, int poolKey,
            int lane, float distance, float y, int variant)
        {
            GameObject obj = PopDirectorObject(poolKey);
            if (obj == null) obj = CreateDirectorObject(poolKey);
            obj.transform.SetParent(transform, false);
            obj.transform.position = new Vector3(TrackLayout.LaneX(lane), y, 120f);
            obj.transform.rotation = Quaternion.identity;
            obj.SetActive(true);

            DirectorItem item = _directorItemPool.Count > 0
                ? _directorItemPool.Pop() : new DirectorItem();
            item.Kind = kind;
            item.Object = obj;
            item.Transform = obj.transform;
            item.View = obj.GetComponent<CollectibleView>();
            item.PoolKey = poolKey;
            item.Lane = lane;
            item.Distance = distance;
            item.Y = y;
            item.PrevZ = 120f;
            item.Variant = variant;
            item.Collecting = false;
            item.CollectTimer = 0f;
            item.Evaluated = false;
            item.Z = 120f;
            item.FallSpeed = 0f;
            _directorItems.Add(item);
            return item;
        }

        private GameObject CreateDirectorObject(int poolKey)
        {
            switch (poolKey)
            {
                case DirectorPoolKeyRareGolden: return CollectibleFactory.CreateRareGoldenGift();
                case DirectorPoolKeyRing: return CollectibleFactory.CreateBoostRing();
                case DirectorPoolKeyShootingStar: return CollectibleFactory.CreateShootingStar();
                case DirectorPoolKeyRainGift: return CollectibleFactory.CreateParachuteGift(false);
                case DirectorPoolKeyRainGolden: return CollectibleFactory.CreateParachuteGift(true);
                default: return CollectibleFactory.CreateCollectible(CollectibleType.Star);
            }
        }

        private GameObject PopDirectorObject(int poolKey)
        {
            Stack<GameObject> stack;
            if (_directorObjectPool.TryGetValue(poolKey, out stack) && stack.Count > 0)
                return stack.Pop();
            return null;
        }

        private void ReturnDirectorItem(DirectorItem item)
        {
            if (item.Object != null)
            {
                item.Object.SetActive(false);
                item.Object.transform.SetParent(transform, false);
                Stack<GameObject> stack;
                if (!_directorObjectPool.TryGetValue(item.PoolKey, out stack))
                {
                    stack = new Stack<GameObject>();
                    _directorObjectPool[item.PoolKey] = stack;
                }
                stack.Push(item.Object);
            }
            item.Object = null;
            item.Transform = null;
            item.View = null;
            _directorItemPool.Push(item);
        }

        private void UpdateDirectorItems(TrackManager track, float dt)
        {
            PlayerController player = GM.Player;
            for (int i = _directorItems.Count - 1; i >= 0; i--)
            {
                DirectorItem item = _directorItems[i];

                if (item.Collecting)
                {
                    item.CollectTimer -= dt;
                    if (item.CollectTimer <= 0f || !item.Object.activeSelf)
                    {
                        _directorItems.RemoveAt(i);
                        ReturnDirectorItem(item);
                    }
                    continue;
                }

                float z;
                if (item.Kind == DirectorItemKind.RainGift)
                {
                    // Chute parachute + défilement, collecte au passage.
                    item.Z -= GM.EffectiveSpeed * dt;
                    if (item.Y > 0.9f)
                        item.Y = Mathf.Max(0.9f, item.Y - item.FallSpeed * dt);
                    z = item.Z;
                    item.Transform.position = new Vector3(
                        TrackLayout.LaneX(item.Lane), item.Y, z);
                }
                else if (item.Kind == DirectorItemKind.ShootingStar)
                {
                    float remaining = item.Distance - track.TrackDistance;
                    z = remaining;
                    if (remaining > 52f)
                    {
                        // En attente hors champ : la chute dure ~2 s, lisible.
                        item.Transform.position = new Vector3(
                            (item.Lane <= 0 ? 1f : -1f) * 4.6f, 5.6f, 52f);
                        item.PrevZ = 52f;
                        continue;
                    }
                    // Si un train/wagon occupe la voie cible à l'arrivée
                    // (généré après le bonus), l'étoile se recale sur une
                    // voie libre, encore loin : trajectoire toujours lisible.
                    if (item.Variant == 0 && remaining < 52f && remaining > 28f)
                    {
                        item.Variant = 1;
                        item.Lane = FreeLaneForRing(item.Lane, remaining);
                    }
                    float t = Mathf.Clamp01(1f - remaining / 52f);
                    float eased = t * t * (3f - 2f * t);
                    float startX = (item.Lane <= 0 ? 1f : -1f) * 4.6f;
                    float x = Mathf.Lerp(startX, TrackLayout.LaneX(item.Lane), eased);
                    float y = Mathf.Lerp(5.6f, 0.95f, eased);
                    item.Y = y;
                    item.Transform.position = new Vector3(x, y, z);
                }
                else
                {
                    z = item.Distance - track.TrackDistance;
                    // Anneau dont la voie est occupée par un obstacle plein
                    // au même endroit : on le décale sur une voie libre
                    // plutôt que de le superposer visuellement.
                    if (item.Kind == DirectorItemKind.BoostRing && !item.Evaluated &&
                        z < 60f && z > 30f)
                        item.Lane = FreeLaneForRing(item.Lane, z);
                    item.Transform.position = new Vector3(
                        TrackLayout.LaneX(item.Lane), item.Y, z);
                }

                bool visible = z < 118f && z > -8f;
                if (item.Object.activeSelf != visible)
                    item.Object.SetActive(visible);

                if (!item.Evaluated && item.PrevZ > 0f && z <= 0f && player != null)
                {
                    item.Evaluated = true;
                    TryCollectDirectorItem(item, player);
                }
                item.PrevZ = z;

                if (z < -8f && !item.Collecting)
                {
                    _directorItems.RemoveAt(i);
                    ReturnDirectorItem(item);
                }
            }
        }

        private int FreeLaneForRing(int lane, float ringZ)
        {
            List<ObstacleView> views = ObstacleView.ActiveViews;
            for (int candidate = 0; candidate < 3; candidate++)
            {
                int testLane = candidate == 0 ? lane
                    : candidate == 1 ? (lane == 1 ? 0 : lane + 1)
                    : (lane == -1 ? 0 : lane - 1);
                bool blocked = false;
                for (int v = 0; v < views.Count; v++)
                {
                    ObstacleView view = views[v];
                    if (view.Lane != testLane || view.OnRoof) continue;
                    if (view.Action != ObstacleAction.Dodge) continue;
                    float obstacleZ = view.transform.position.z;
                    if (Mathf.Abs(obstacleZ - ringZ) < view.Length * 0.5f + 1.2f)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (!blocked) return testLane;
            }
            return lane;
        }

        private void TryCollectDirectorItem(DirectorItem item, PlayerController player)
        {
            float dx = Mathf.Abs(player.LaneX - TrackLayout.LaneX(item.Lane));
            float centerY = player.JumpHeight + (player.IsSliding ? 0.5f : 0.9f);
            bool inLane = dx < 1.05f;
            bool inHeight = Mathf.Abs(centerY - item.Y) < 1.05f;

            switch (item.Kind)
            {
                case DirectorItemKind.Coin:
                    if (!inLane || !inHeight) return;
                    GM.CollectItem(CollectibleType.Star, PowerUpType.None);
                    break;
                case DirectorItemKind.RareGoldenGift:
                    if (!inLane || !inHeight) return;
                    GM.CollectItem(CollectibleType.GoldenGift, PowerUpType.None);
                    if (GM.Economy != null) GM.Economy.AddStars(10);
                    player.AddAbilityCharge(0.20f);
                    GM.EmitPhrase(French ? "Cadeau doré rare ! +10 étoiles"
                        : "Rare golden gift! +10 stars");
                    break;
                case DirectorItemKind.BoostRing:
                    if (!inLane || Mathf.Abs(centerY - item.Y) >= 1.20f) return;
                    GM.ApplyNeonBoost();
                    player.ApplyBoostKick(1.1f);
                    if (item.Variant == 0)
                        GM.EmitPhrase(French ? "Anneaux boost ! Enchaîne-les !"
                            : "Boost rings! Chain them!");
                    break;
                case DirectorItemKind.ShootingStar:
                    if (!inLane) return;
                    GM.CollectItem(CollectibleType.GoldenGift, PowerUpType.None);
                    player.AddAbilityCharge(0.35f);
                    GM.EmitPhrase(French ? "Étoile filante attrapée !"
                        : "Shooting star caught!");
                    break;
                case DirectorItemKind.RainGift:
                    if (!inLane || item.Y > 1.7f) return;
                    GM.CollectItem(item.Variant == 1
                        ? CollectibleType.GoldenGift : CollectibleType.Gift,
                        PowerUpType.None);
                    break;
                default:
                    return;
            }

            player.NotifyCollect(item.Transform.position,
                item.Kind != DirectorItemKind.Coin);
            item.Collecting = true;
            item.CollectTimer = 0.34f;
            if (item.View != null) item.View.PlayCollect();
            else item.Object.SetActive(false);
        }

        // ---------- Événements temporaires aléatoires ----------

        private void UpdateWorldEvent(float dt)
        {
            if (ActiveEvent == WorldEventType.None)
            {
                if (GM.Distance >= _nextEventDistance) StartRandomWorldEvent();
                return;
            }

            ActiveEventRemaining -= dt;

            if (ActiveEvent == WorldEventType.GiftRain)
            {
                _giftRainTimer -= dt;
                if (_giftRainTimer <= 0f)
                {
                    _giftRainTimer = 0.55f;
                    bool golden = UnityEngine.Random.value < 0.12f;
                    DirectorItem gift = SpawnDirectorItem(DirectorItemKind.RainGift,
                        golden ? DirectorPoolKeyRainGolden : DirectorPoolKeyRainGift,
                        UnityEngine.Random.Range(-1, 2), 0f, 6.5f, golden ? 1 : 0);
                    gift.FallSpeed = 2.3f + UnityEngine.Random.Range(0f, 0.7f);
                    // Spawn assez loin pour avoir atterri (y=0,9) avant
                    // le passage du joueur, quelle que soit la vitesse.
                    float fallSeconds = (6.5f - 0.9f) / gift.FallSpeed;
                    gift.Z = Mathf.Min(62f, GM.EffectiveSpeed * fallSeconds +
                        UnityEngine.Random.Range(2f, 12f));
                    gift.PrevZ = gift.Z;
                }
            }
            else if (ActiveEvent == WorldEventType.Snowstorm)
            {
                UpdateStormStreaks(dt);
                ApplyStormFog();
            }

            if (ActiveEventRemaining <= 0f) EndWorldEvent(true);
        }

        private void StartRandomWorldEvent()
        {
            float roll = UnityEngine.Random.value;
            if (roll < 0.38f) StartSnowstorm();
            else if (roll < 0.76f) StartGiftRain();
            else StartGoldenTrainEvent();
        }

        private void StartSnowstorm()
        {
            ActiveEvent = WorldEventType.Snowstorm;
            ActiveEventRemaining = 14f;
            // Pièces/score x2 pendant la tempête (effet ScoreX2 silencieux).
            ActivateSilent(FrostPowerUpType.ScoreX2, 14f);
            SaveFog();
            EnsureStormStreaks();
            if (_stormStreaks != null) _stormStreaks.gameObject.SetActive(true);
            GM.EmitPhrase(French ? "Tempête de neige ! Pièces x2 !"
                : "Snowstorm! Double coins!");
            if (GM.Audio != null) GM.Audio.PlaySfx("slide", 0.65f);
            if (OnWorldEventStarted != null)
                OnWorldEventStarted.Invoke(ActiveEvent, ActiveEventRemaining);
        }

        private void StartGiftRain()
        {
            ActiveEvent = WorldEventType.GiftRain;
            ActiveEventRemaining = 11f;
            _giftRainTimer = 0f;
            GM.EmitPhrase(French ? "Pluie de cadeaux ! Attrape-les !"
                : "Gift rain! Catch them!");
            if (GM.Audio != null) GM.Audio.PlaySfx("combo", 1.2f);
            if (OnWorldEventStarted != null)
                OnWorldEventStarted.Invoke(ActiveEvent, ActiveEventRemaining);
        }

        private void StartGoldenTrainEvent()
        {
            ActiveEvent = WorldEventType.GoldenTrain;
            ActiveEventRemaining = 30f; // filet : se termine au passage du train
            TrackManager track = GM.Track;
            if (track != null && track.Planner != null)
                track.Planner.RequestGoldenTrain();
            GM.EmitPhrase(French ? "Un train doré approche…"
                : "A golden train is coming…");
            if (GM.Audio != null) GM.Audio.PlaySfx("powerup", 1.25f);
            if (OnWorldEventStarted != null)
                OnWorldEventStarted.Invoke(ActiveEvent, ActiveEventRemaining);
        }

        private void EndWorldEvent(bool announce)
        {
            if (ActiveEvent == WorldEventType.None) return;
            WorldEventType ended = ActiveEvent;
            ActiveEvent = WorldEventType.None;
            ActiveEventRemaining = 0f;
            if (ended == WorldEventType.Snowstorm)
            {
                RestoreFog();
                if (_stormStreaks != null) _stormStreaks.gameObject.SetActive(false);
            }
            if (ended == WorldEventType.GoldenTrain && GM != null &&
                GM.Track != null && GM.Track.Planner != null)
                GM.Track.Planner.CancelGoldenTrainRequest();
            if (GM != null)
                _nextEventDistance = GM.Distance + 520f + UnityEngine.Random.Range(0f, 360f);
            if (announce && OnWorldEventEnded != null)
                OnWorldEventEnded.Invoke(ended);
        }

        // Tempête : brouillard resserré en LateUpdate (après l'ambiance des
        // zones) + traînées de neige poolées autour du joueur.
        private void LateUpdate()
        {
            if (ActiveEvent != WorldEventType.Snowstorm) return;
            if (GM == null || GM.State != GameState.Playing) return;
            ApplyStormFog();
        }

        private void ApplyStormFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 44f;
            RenderSettings.fogColor = Color.Lerp(_savedFogColor,
                new Color(0.82f, 0.90f, 1f), 0.65f);
        }

        private void SaveFog()
        {
            _fogSaved = true;
            _savedFog = RenderSettings.fog;
            _savedFogStart = RenderSettings.fogStartDistance;
            _savedFogEnd = RenderSettings.fogEndDistance;
            _savedFogColor = RenderSettings.fogColor;
        }

        private void RestoreFog()
        {
            if (!_fogSaved) return;
            _fogSaved = false;
            RenderSettings.fog = _savedFog;
            RenderSettings.fogStartDistance = _savedFogStart;
            RenderSettings.fogEndDistance = _savedFogEnd;
            RenderSettings.fogColor = _savedFogColor;
        }

        private void EnsureStormStreaks()
        {
            if (_stormStreaks != null) return;
            GameObject root = new GameObject("StormStreaks");
            root.transform.SetParent(transform, false);
            _stormStreaks = root.transform;
            Material material = TrackManager.UrpMaterial(
                new Color(0.92f, 0.96f, 1f), 0.55f, new Color(0.92f, 0.96f, 1f), 0.8f);
            for (int i = 0; i < _streakTransforms.Length; i++)
            {
                GameObject streak = GameObject.CreatePrimitive(PrimitiveType.Cube);
                streak.name = "SnowStreak";
                Destroy(streak.GetComponent<Collider>());
                streak.transform.SetParent(_stormStreaks, false);
                streak.transform.localScale = new Vector3(0.035f, 0.035f, 1.15f);
                Renderer renderer = streak.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                _streakTransforms[i] = streak.transform;
                ResetStreak(streak.transform, true);
            }
            root.SetActive(false);
        }

        private void ResetStreak(Transform streak, bool anywhere)
        {
            streak.position = new Vector3(
                UnityEngine.Random.Range(-5.5f, 5.5f),
                UnityEngine.Random.Range(0.3f, 3.6f),
                anywhere ? UnityEngine.Random.Range(-2f, 45f)
                    : UnityEngine.Random.Range(38f, 48f));
        }

        private void UpdateStormStreaks(float dt)
        {
            if (_stormStreaks == null) return;
            float speed = GM.EffectiveSpeed + 15f;
            for (int i = 0; i < _streakTransforms.Length; i++)
            {
                Transform streak = _streakTransforms[i];
                Vector3 pos = streak.position;
                pos.z -= speed * dt;
                pos.x -= 3.2f * dt; // vent latéral de la tempête
                if (pos.z < -3f || pos.x < -6.5f)
                {
                    ResetStreak(streak, false);
                    continue;
                }
                streak.position = pos;
            }
        }

        // ---------- Train arrivant : klaxon, annonce, récompense ----------

        private void HandleIncomingWarning(ObstacleView view)
        {
            if (GM == null || GM.State != GameState.Playing) return;
            _hornGolden = view.Golden;
            _hornTimer = 0.45f; // double klaxon
            if (GM.Audio != null)
                GM.Audio.PlaySfx("chaseralert", view.Golden ? 1.15f : 0.85f);
            GM.EmitPhrase(view.Golden
                ? (French ? "★ Train doré en face ! Esquive-le !"
                    : "★ Golden train ahead! Dodge it!")
                : (French ? "⚠ Train en face !" : "⚠ Train coming!"));
            if (OnIncomingTrainWarning != null)
                OnIncomingTrainWarning.Invoke(view.Golden, view.Lane);
        }

        private void HandleIncomingCrossed(ObstacleView view)
        {
            if (GM == null || GM.State != GameState.Playing) return;
            PlayerController player = GM.Player;
            if (view.Golden && player != null && !player.IsDead &&
                player.CurrentLane != view.Lane)
            {
                GM.CollectItem(CollectibleType.GoldenGift, PowerUpType.None);
                if (GM.Economy != null) GM.Economy.AddStars(15);
                GM.EmitPhrase(French ? "Train doré évité ! +15 étoiles"
                    : "Golden train dodged! +15 stars");
            }
            if (view.Golden && ActiveEvent == WorldEventType.GoldenTrain)
                EndWorldEvent(true);
        }

    }
}
