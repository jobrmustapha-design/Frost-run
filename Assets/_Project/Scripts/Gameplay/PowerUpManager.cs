using System;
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
        Invincibility = 7    // traverse tout quelques secondes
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
    /// </summary>
    public class PowerUpManager : MonoBehaviour
    {
        public static PowerUpManager Instance { get; private set; }

        public event Action<FrostPowerUpType, float> OnPowerUpActivated;
        public event Action<FrostPowerUpType> OnPowerUpExpired;
        public event Action<MysteryReward, FrostPowerUpType> OnMysteryReward;

        private const int TypeCount = 8;
        private static readonly FrostPowerUpType[] MysteryPool =
        {
            FrostPowerUpType.Magnet, FrostPowerUpType.IceShield,
            FrostPowerUpType.SuperJump, FrostPowerUpType.ScoreX2,
            FrostPowerUpType.Invincibility, FrostPowerUpType.ChristmasRocket,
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
        }

        private void OnDestroy()
        {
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
            _remaining[(int)type] = duration;
            _duration[(int)type] = duration;
            _primary = type;

            PlayerController player = GM != null ? GM.Player : null;
            if (player != null) player.ApplyPowerUpEffect(type, duration);

            PlaySfx(type);
            if (GM != null)
                GM.EmitPhrase(GM.Language == "en" ? DisplayNameEn(type) + "!" : DisplayNameFr(type) + " !");
            if (OnPowerUpActivated != null) OnPowerUpActivated.Invoke(type, duration);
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
        }

        private void Update()
        {
            if (GM == null || GM.State != GameState.Playing) return;
            float dt = Time.deltaTime;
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
                default:
                    GM.Audio.PlaySfx("powerup", 1.1f);
                    break;
            }
        }
    }
}
