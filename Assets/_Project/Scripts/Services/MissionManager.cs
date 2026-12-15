using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Familles de missions V4.</summary>
    public enum MissionKind
    {
        Daily = 0,       // reset minuit UTC
        Weekly = 1,      // reset semaine ISO (lundi UTC)
        Seasonal = 2,    // reset à chaque saison (mois UTC)
        Challenge = 3,   // défi en une course, permanent jusqu'à réussite
        Achievement = 4  // succès permanent cumulé
    }

    /// <summary>Une mission (quotidienne/hebdo/saisonnière/défi/succès).</summary>
    public class Mission
    {
        public string Id;
        public string TitleFr;
        public string TitleEn;
        public int Target;
        public int Progress;
        public int RewardStars;
        public int RewardXp;
        public int RewardSeasonXp;
        public bool Claimed;
        public bool IsDaily;          // compat : Kind == Daily
        public MissionKind Kind;
        public bool PremiumOnly;      // mission saisonnière premium (Season Pass/Club/Lifetime)

        public bool IsComplete { get { return Progress >= Target; } }
        public float Progress01 { get { return Target > 0 ? Mathf.Clamp01((float)Progress / Target) : 1f; } }
        public string Title(string language) { return language == "en" ? TitleEn : TitleFr; }
    }

    /// <summary>
    /// Missions à paliers (permanentes) + quotidiennes (reset à minuit UTC).
    /// Progression persistée via SaveManager. Claim() crédite directement les étoiles
    /// via EconomyManager : ne pas re-créditer le retour.
    /// NotifyRun() est le point d'entrée de fin de course (stats + missions) ;
    /// NotifyJump()/NotifyAbility() comptent en direct pendant la course.
    /// </summary>
    public class MissionManager
    {
        private static MissionManager _instance;
        public static MissionManager Instance
        {
            get { return _instance ?? (_instance = new MissionManager()); }
        }

        /// <summary>Instance existante sans la créer (flush de fermeture :
        /// ne pas instancier les missions juste pour quitter).</summary>
        public static MissionManager InstanceIfCreated
        {
            get { return _instance; }
        }

        private enum Metric { Gifts, Stars, Distance, SingleRunDistance, NearMisses, Jumps, Abilities, Runs, SingleRunGifts, SingleRunStars, SingleRunNearMisses, SingleRunScore }

        private class Definition
        {
            public string Id; public string TitleFr; public string TitleEn;
            public Metric Metric; public int Target; public int RewardStars; public bool IsDaily;
            public MissionKind Kind = MissionKind.Achievement; public bool PremiumOnly;
        }

        // Récompenses 3.1 : relevées x3 en même temps que les prix héros
        // (750 -> 5 000 étoiles) pour que la progression gratuite reste
        // réelle : quotidiennes 60+60+75+60+45+45 = 345 étoiles/jour si
        // toutes faites + paliers permanents 3 345 étoiles au total.
        // Équilibrage complet recalculé : docs/BOUTIQUE_ECONOMIE_3_1.md.
        private static readonly Definition[] Definitions =
        {
            // Paliers permanents (cumulés, sauf SingleRunDistance = meilleure course)
            new Definition { Id = "gifts_40",      Metric = Metric.Gifts,             Target = 40,   RewardStars = 90,
                TitleFr = "Ramasser 40 cadeaux", TitleEn = "Collect 40 gifts" },
            new Definition { Id = "gifts_150",     Metric = Metric.Gifts,             Target = 150,  RewardStars = 240,
                TitleFr = "Ramasser 150 cadeaux", TitleEn = "Collect 150 gifts" },
            new Definition { Id = "gifts_400",     Metric = Metric.Gifts,             Target = 400,  RewardStars = 600,
                TitleFr = "Ramasser 400 cadeaux", TitleEn = "Collect 400 gifts" },
            new Definition { Id = "distance_2000", Metric = Metric.Distance,          Target = 2000, RewardStars = 120,
                TitleFr = "Courir 2 000 m au total", TitleEn = "Run 2,000 m in total" },
            new Definition { Id = "distance_10000",Metric = Metric.Distance,          Target = 10000,RewardStars = 450,
                TitleFr = "Courir 10 000 m au total", TitleEn = "Run 10,000 m in total" },
            new Definition { Id = "run_500",       Metric = Metric.SingleRunDistance, Target = 500,  RewardStars = 150,
                TitleFr = "Courir 500 m sans crash", TitleEn = "Run 500 m without crashing" },
            new Definition { Id = "run_1000",      Metric = Metric.SingleRunDistance, Target = 1000, RewardStars = 360,
                TitleFr = "Courir 1 000 m sans crash", TitleEn = "Run 1,000 m without crashing" },
            new Definition { Id = "nearmiss_20",   Metric = Metric.NearMisses,        Target = 20,   RewardStars = 120,
                TitleFr = "Réussir 20 frôlements", TitleEn = "Pull off 20 near misses" },
            new Definition { Id = "nearmiss_75",   Metric = Metric.NearMisses,        Target = 75,   RewardStars = 360,
                TitleFr = "Réussir 75 frôlements", TitleEn = "Pull off 75 near misses" },
            new Definition { Id = "jumps_20",      Metric = Metric.Jumps,             Target = 20,   RewardStars = 75,
                TitleFr = "Sauter 20 fois", TitleEn = "Jump 20 times" },
            new Definition { Id = "jumps_100",     Metric = Metric.Jumps,             Target = 100,  RewardStars = 240,
                TitleFr = "Sauter 100 fois", TitleEn = "Jump 100 times" },
            new Definition { Id = "ability_5",     Metric = Metric.Abilities,         Target = 5,    RewardStars = 90,
                TitleFr = "Utiliser le pouvoir 5 fois", TitleEn = "Use your ability 5 times" },
            new Definition { Id = "ability_25",    Metric = Metric.Abilities,         Target = 25,   RewardStars = 300,
                TitleFr = "Utiliser le pouvoir 25 fois", TitleEn = "Use your ability 25 times" },
            new Definition { Id = "stars_50",      Metric = Metric.Stars,             Target = 50,   RewardStars = 150,
                TitleFr = "Ramasser 50 étoiles", TitleEn = "Collect 50 stars" },

            // Quotidiennes (reset chaque jour UTC)
            new Definition { Id = "daily_gifts_15",    Metric = Metric.Gifts,             Target = 15,  RewardStars = 60, IsDaily = true,
                TitleFr = "Aujourd'hui : 15 cadeaux", TitleEn = "Today: 15 gifts" },
            new Definition { Id = "daily_distance_800",Metric = Metric.Distance,          Target = 800, RewardStars = 60, IsDaily = true,
                TitleFr = "Aujourd'hui : courir 800 m", TitleEn = "Today: run 800 m" },
            new Definition { Id = "daily_run_400",     Metric = Metric.SingleRunDistance, Target = 400, RewardStars = 75, IsDaily = true,
                TitleFr = "Aujourd'hui : 400 m en une course", TitleEn = "Today: 400 m in one run" },
            new Definition { Id = "daily_nearmiss_8",  Metric = Metric.NearMisses,        Target = 8,   RewardStars = 60, IsDaily = true,
                TitleFr = "Aujourd'hui : 8 frôlements", TitleEn = "Today: 8 near misses" },
            new Definition { Id = "daily_jumps_15",    Metric = Metric.Jumps,             Target = 15,  RewardStars = 45, IsDaily = true,
                TitleFr = "Aujourd'hui : sauter 15 fois", TitleEn = "Today: jump 15 times" },
            new Definition { Id = "daily_ability_3",   Metric = Metric.Abilities,         Target = 3,   RewardStars = 45, IsDaily = true,
                TitleFr = "Aujourd'hui : pouvoir x3", TitleEn = "Today: ability x3" },

            // Succès permanents supplémentaires (V4)
            new Definition { Id = "runs_25", Metric = Metric.Runs, Target = 25, RewardStars = 300,
                TitleFr = "Terminer 25 courses", TitleEn = "Finish 25 runs" },
            new Definition { Id = "runs_100", Metric = Metric.Runs, Target = 100, RewardStars = 900,
                TitleFr = "Terminer 100 courses", TitleEn = "Finish 100 runs" },
            new Definition { Id = "distance_25000", Metric = Metric.Distance, Target = 25000, RewardStars = 900,
                TitleFr = "Courir 25 000 m au total", TitleEn = "Run 25,000 m in total" },
            new Definition { Id = "stars_250", Metric = Metric.Stars, Target = 250, RewardStars = 600,
                TitleFr = "Ramasser 250 étoiles", TitleEn = "Collect 250 stars" },

            // Défis en une course (permanents jusqu'à réussite, V4)
            new Definition { Id = "challenge_run_750", Metric = Metric.SingleRunDistance, Target = 750, RewardStars = 250, Kind = MissionKind.Challenge,
                TitleFr = "Défi : 750 m en une course", TitleEn = "Challenge: 750 m in one run" },
            new Definition { Id = "challenge_gifts_30", Metric = Metric.SingleRunGifts, Target = 30, RewardStars = 250, Kind = MissionKind.Challenge,
                TitleFr = "Défi : 30 cadeaux en une course", TitleEn = "Challenge: 30 gifts in one run" },
            new Definition { Id = "challenge_nearmiss_12", Metric = Metric.SingleRunNearMisses, Target = 12, RewardStars = 300, Kind = MissionKind.Challenge,
                TitleFr = "Défi : 12 frôlements en une course", TitleEn = "Challenge: 12 near misses in one run" },
            new Definition { Id = "challenge_score_8000", Metric = Metric.SingleRunScore, Target = 8000, RewardStars = 400, Kind = MissionKind.Challenge,
                TitleFr = "Défi : 8 000 points en une course", TitleEn = "Challenge: 8,000 points in one run" },

            // Hebdomadaires (reset semaine ISO, V4)
            new Definition { Id = "weekly_gifts_120", Metric = Metric.Gifts, Target = 120, RewardStars = 350, Kind = MissionKind.Weekly,
                TitleFr = "Cette semaine : 120 cadeaux", TitleEn = "This week: 120 gifts" },
            new Definition { Id = "weekly_distance_6000", Metric = Metric.Distance, Target = 6000, RewardStars = 350, Kind = MissionKind.Weekly,
                TitleFr = "Cette semaine : courir 6 000 m", TitleEn = "This week: run 6,000 m" },
            new Definition { Id = "weekly_runs_15", Metric = Metric.Runs, Target = 15, RewardStars = 300, Kind = MissionKind.Weekly,
                TitleFr = "Cette semaine : 15 courses", TitleEn = "This week: 15 runs" },
            new Definition { Id = "weekly_nearmiss_40", Metric = Metric.NearMisses, Target = 40, RewardStars = 400, Kind = MissionKind.Weekly,
                TitleFr = "Cette semaine : 40 frôlements", TitleEn = "This week: 40 near misses" },

            // Saisonnières (reset chaque saison = mois UTC, V4).
            // Gratuites pour tous ; premium = piste Season Pass/Club/Lifetime.
            new Definition { Id = "season_gifts_300", Metric = Metric.Gifts, Target = 300, RewardStars = 500, Kind = MissionKind.Seasonal,
                TitleFr = "Saison : 300 cadeaux", TitleEn = "Season: 300 gifts" },
            new Definition { Id = "season_distance_15000", Metric = Metric.Distance, Target = 15000, RewardStars = 500, Kind = MissionKind.Seasonal,
                TitleFr = "Saison : courir 15 000 m", TitleEn = "Season: run 15,000 m" },
            new Definition { Id = "season_premium_runs_40", Metric = Metric.Runs, Target = 40, RewardStars = 800, Kind = MissionKind.Seasonal, PremiumOnly = true,
                TitleFr = "Saison premium : 40 courses", TitleEn = "Premium season: 40 runs" },
            new Definition { Id = "season_premium_stars_200", Metric = Metric.Stars, Target = 200, RewardStars = 800, Kind = MissionKind.Seasonal, PremiumOnly = true,
                TitleFr = "Saison premium : 200 étoiles ramassées", TitleEn = "Premium season: collect 200 stars" },
        };

        private readonly List<Mission> _missions = new List<Mission>();
        private readonly Dictionary<string, Mission> _byId = new Dictionary<string, Mission>();
        private readonly Dictionary<string, Metric> _metricById = new Dictionary<string, Metric>();

        /// <summary>Émis quand une progression ou un claim change (rafraîchir l'UI missions).</summary>
        public event Action OnMissionsChanged;

        public MissionManager()
        {
            foreach (Definition def in Definitions)
            {
                MissionKind kind = def.IsDaily ? MissionKind.Daily : def.Kind;
                Mission m = new Mission
                {
                    Id = def.Id, TitleFr = def.TitleFr, TitleEn = def.TitleEn,
                    Target = def.Target, RewardStars = def.RewardStars,
                    IsDaily = kind == MissionKind.Daily, Kind = kind,
                    PremiumOnly = def.PremiumOnly,
                    // XP joueur + XP de saison par famille (documentés doc V4)
                    RewardXp = kind == MissionKind.Daily ? 20
                        : kind == MissionKind.Weekly ? 80
                        : kind == MissionKind.Seasonal ? 120
                        : kind == MissionKind.Challenge ? 100 : 60,
                    RewardSeasonXp = kind == MissionKind.Daily ? 10
                        : kind == MissionKind.Weekly ? 40
                        : kind == MissionKind.Seasonal ? 60 : 0,
                };
                _missions.Add(m);
                _byId[def.Id] = m;
                _metricById[def.Id] = def.Metric;
            }
            CheckDailyReset();
            LoadProgress();
        }

        public IReadOnlyList<Mission> Missions
        {
            get { CheckDailyReset(); return _missions; }
        }

        public Mission GetMission(string id)
        {
            Mission m;
            return _byId.TryGetValue(id, out m) ? m : null;
        }

        /// <summary>Nombre de missions terminées mais pas encore réclamées (badge UI).</summary>
        public int ClaimableCount
        {
            get
            {
                CheckDailyReset();
                int count = 0;
                foreach (Mission m in _missions)
                    if (m.IsComplete && !m.Claimed) count++;
                return count;
            }
        }

        // ---------------- Notifications de jeu ----------------

        // ---- Anti-double comptage CONTINUER (4.0.1) ----
        // GameOver appelle NotifyRun à CHAQUE crash, y compris ceux
        // suivis d'un CONTINUER : distance/cadeaux/étoiles/frôlements
        // sont les totaux CUMULÉS de la course, donc les ré-ajouter à
        // chaque crash comptait la même course 2 à 4 fois (stats,
        // missions, XP). On ne comptabilise désormais que le DELTA
        // depuis le dernier NotifyRun de la même course ; TotalRuns,
        // la mission "courses" et les +5 XP de saison ne comptent
        // qu'une fois par course. BeginRun() (à appeler au départ de
        // chaque course, GameManager.StartRun) rend le découpage
        // exact ; sans lui, une baisse des compteurs signale une
        // nouvelle course (repli, voir NotifyRun).
        private bool _runSnapshotValid;
        private bool _runCounted;
        private float _snapDistance;
        private int _snapGifts, _snapStars, _snapNearMisses, _snapRunXp;

        /// <summary>Départ d'une nouvelle course : réarme le delta
        /// anti-double de NotifyRun. Idempotent.</summary>
        public void BeginRun()
        {
            _runSnapshotValid = true;
            _runCounted = false;
            _snapDistance = 0f;
            _snapGifts = _snapStars = _snapNearMisses = _snapRunXp = 0;
        }

        /// <summary>XP de course (plafonnée anti-farm), formule unique
        /// partagée avec l'écran de fin : distance/50 (max 40) +
        /// cadeaux (max 20).</summary>
        public static int RunXpFor(float distance, int gifts)
        {
            return Mathf.Min(40, Mathf.FloorToInt(Mathf.Max(0f, distance) / 50f))
                + Mathf.Min(20, Mathf.Max(0, gifts));
        }

        /// <summary>Pièces bonus d'une mission réclamée (annoncées par
        /// l'UI : max(10, étoiles/2)). Créditées par Claim dans la même
        /// écriture que les étoiles : annoncé = crédité, une seule fois.</summary>
        public static int MissionCoinReward(int rewardStars)
        {
            return Mathf.Max(10, rewardStars / 2);
        }

        /// <summary>
        /// Fin de course (ou crash suivi d'un CONTINUER) : met à jour
        /// statistiques cumulées, records et missions, puis persiste.
        /// Les valeurs reçues sont les totaux cumulés de la course ;
        /// seul le delta depuis le dernier appel de la même course est
        /// comptabilisé. Les sauts/pouvoirs sont comptés en direct
        /// (NotifyJump/NotifyAbility), les monnaies ramassées sont
        /// créditées par GameManager via EconomyManager.
        /// </summary>
        public void NotifyRun(float distance, int gifts, int stars, int nearMisses, int score = 0)
        {
            CheckDailyReset();
            SaveData d = SaveManager.Data;
            distance = Mathf.Max(0f, distance);
            gifts = Mathf.Max(0, gifts);
            stars = Mathf.Max(0, stars);
            nearMisses = Mathf.Max(0, nearMisses);

            // Nouvelle course sans BeginRun (repli) : les compteurs
            // cumulés repartent de 0, donc une baisse = nouvelle course.
            if (_runSnapshotValid && (distance < _snapDistance - 0.01f
                    || gifts < _snapGifts || stars < _snapStars
                    || nearMisses < _snapNearMisses))
                BeginRun();
            if (!_runSnapshotValid) BeginRun();

            float deltaDistance = Mathf.Max(0f, distance - _snapDistance);
            int deltaGifts = Mathf.Max(0, gifts - _snapGifts);
            int deltaStars = Mathf.Max(0, stars - _snapStars);
            int deltaNearMisses = Mathf.Max(0, nearMisses - _snapNearMisses);
            bool firstOfRun = !_runCounted;

            if (firstOfRun) d.TotalRuns++;
            d.TotalDistance += deltaDistance;
            d.TotalGifts += deltaGifts;
            d.TotalStars += deltaStars;
            d.TotalNearMisses += deltaNearMisses;
            if (score > d.BestScore) d.BestScore = score;
            if (distance > d.BestDistance) d.BestDistance = distance;

            AddProgress(Metric.Gifts, deltaGifts);
            AddProgress(Metric.Stars, deltaStars);
            AddProgress(Metric.Distance, Mathf.FloorToInt(deltaDistance));
            AddProgress(Metric.NearMisses, deltaNearMisses);
            if (firstOfRun) AddProgress(Metric.Runs, 1);
            SetProgressAtLeast(Metric.SingleRunDistance, Mathf.FloorToInt(distance));
            SetProgressAtLeast(Metric.SingleRunGifts, gifts);
            SetProgressAtLeast(Metric.SingleRunStars, stars);
            SetProgressAtLeast(Metric.SingleRunNearMisses, nearMisses);
            SetProgressAtLeast(Metric.SingleRunScore, score);

            // XP de course en delta aussi : la formule plafonnée est
            // calculée sur les totaux, on ne verse que l'écart.
            int totalRunXp = RunXpFor(distance, gifts);
            int deltaXp = Mathf.Max(0, totalRunXp - _snapRunXp);
            d.PlayerXp = Mathf.Min(SaveManager.MaxBalance,
                d.PlayerXp + deltaXp);
            if (firstOfRun) d.SeasonXp += 5;

            _snapDistance = distance;
            _snapGifts = gifts;
            _snapStars = stars;
            _snapNearMisses = nearMisses;
            _snapRunXp = Mathf.Max(_snapRunXp, totalRunXp);
            _runCounted = true;

            PersistProgress();
            SaveManager.Save();
            NotifyChanged();
        }

        public void NotifyJump()
        {
            CheckDailyReset();
            SaveManager.Data.TotalJumps++;
            AddProgress(Metric.Jumps, 1);
            NotifyChanged();
        }

        public void NotifyAbility()
        {
            CheckDailyReset();
            SaveManager.Data.TotalAbilities++;
            AddProgress(Metric.Abilities, 1);
            NotifyChanged();
        }

        /// <summary>Persiste la progression en cours (pause, game over, fermeture).</summary>
        public void Flush()
        {
            PersistProgress();
            SaveManager.Save();
        }

        // ---------------- Claim (anti-double) ----------------

        private string PeriodKeyFor(MissionKind kind)
        {
            SaveData d = SaveManager.Data;
            switch (kind)
            {
                case MissionKind.Daily: return d.LastDailyDate;
                case MissionKind.Weekly: return d.LastWeeklyKey;
                case MissionKind.Seasonal: return d.LastSeasonKey;
                default: return "perm";
            }
        }

        /// <summary>
        /// Réclame une mission terminée : crédite étoiles + XP (+ XP de
        /// saison) et retourne les étoiles. 0 si inconnue, incomplète,
        /// déjà réclamée, ou mission premium sans piste premium active.
        /// Anti-double : registre ClaimedRewardIds marqué dans la même
        /// écriture que le crédit (double tap/rejeu/redémarrage = rien).
        /// </summary>
        public int Claim(string id)
        {
            int coins;
            return Claim(id, out coins);
        }

        /// <summary>Claim complet : étoiles + pièces bonus + XP (+ XP de
        /// saison) dans une seule écriture anti-double. coinsGranted =
        /// pièces réellement créditées (0 si refus) pour l'affichage.</summary>
        public int Claim(string id, out int coinsGranted)
        {
            coinsGranted = 0;
            CheckDailyReset();
            Mission m = GetMission(id);
            if (m == null)
            {
                Debug.LogWarning("[MissionManager] Claim : mission inconnue \"" + id + "\".");
                return 0;
            }
            if (!m.IsComplete || m.Claimed) return 0;
            if (m.PremiumOnly && !PremiumAccess.HasSeasonPremiumTrack) return 0;

            string rewardId = "mission:" + m.Id + ":" + PeriodKeyFor(m.Kind);
            int coins = MissionCoinReward(m.RewardStars);
            // Marquer réclamée AVANT le crédit, persisté avec lui.
            m.Claimed = true;
            List<string> claimed = ClaimedListFor(m.Kind);
            if (!claimed.Contains(m.Id)) claimed.Add(m.Id);
            PersistProgress();
            bool credited = EconomyManager.Instance.TryCreditRewardOnce(
                rewardId, m.RewardStars, 0, m.RewardXp, coins);
            if (!credited)
            {
                // Déjà crédité (registre) : ne jamais re-créditer, et
                // l'XP de saison n'est pas versé une seconde fois.
                SaveManager.Save();
                NotifyChanged();
                return 0;
            }
            if (m.RewardSeasonXp > 0)
            {
                SaveManager.Data.SeasonXp += m.RewardSeasonXp;
                SaveManager.Save();
            }
            coinsGranted = coins;
            Debug.Log("[MissionManager] Mission réclamée : " + m.Id
                + " (+" + m.RewardStars + " étoiles, +" + coins
                + " pièces, +" + m.RewardXp + " XP).");
            NotifyChanged();
            return m.RewardStars;
        }

        // ---------------- Progression saisonnière (paliers) ----------------
        // 10 paliers par saison. Piste gratuite pour tous, piste premium
        // Season Pass / Frost Club / Lifetime. Récompenses déjà gagnées
        // conservées après la fin du pass ; reset XP/paliers chaque saison.
        public static readonly int[] SeasonTierXp =
            { 50, 120, 220, 350, 520, 720, 960, 1250, 1600, 2000 };
        public static readonly int[] SeasonTierFreeStars =
            { 50, 75, 100, 150, 200, 250, 300, 400, 500, 750 };
        public static readonly int[] SeasonTierPremiumStars =
            { 100, 150, 200, 300, 400, 500, 600, 800, 1000, 1500 };

        public int SeasonXp { get { CheckDailyReset(); return SaveManager.Data.SeasonXp; } }
        public string SeasonKey { get { CheckDailyReset(); return SaveManager.Data.LastSeasonKey; } }

        public int SeasonTierReached
        {
            get
            {
                int xp = SeasonXp, tier = 0;
                while (tier < SeasonTierXp.Length && xp >= SeasonTierXp[tier]) tier++;
                return tier; // 0..10
            }
        }

        /// <summary>Réclame un palier de saison (1..10). Anti-double par
        /// registre + listes persistées ; premium exige la piste premium.</summary>
        public int ClaimSeasonTier(int tier, bool premium)
        {
            CheckDailyReset();
            if (tier < 1 || tier > SeasonTierXp.Length) return 0;
            if (SeasonXp < SeasonTierXp[tier - 1]) return 0;
            if (premium && !PremiumAccess.HasSeasonPremiumTrack) return 0;
            List<int> claimed = premium
                ? SaveManager.Data.SeasonPremiumTiersClaimed
                : SaveManager.Data.SeasonTiersClaimed;
            if (claimed.Contains(tier)) return 0;
            claimed.Add(tier);
            int stars = premium
                ? SeasonTierPremiumStars[tier - 1]
                : SeasonTierFreeStars[tier - 1];
            string rewardId = "season-tier:" + SaveManager.Data.LastSeasonKey
                + ":" + (premium ? "premium:" : "free:") + tier;
            bool credited = EconomyManager.Instance.TryCreditRewardOnce(
                rewardId, stars, 0, 0);
            if (!credited) { SaveManager.Save(); return 0; }
            NotifyChanged();
            return stars;
        }

        public int ClaimableSeasonTiers
        {
            get
            {
                CheckDailyReset();
                int count = 0;
                for (int tier = 1; tier <= SeasonTierReached; tier++)
                {
                    if (!SaveManager.Data.SeasonTiersClaimed.Contains(tier)) count++;
                    if (PremiumAccess.HasSeasonPremiumTrack
                        && !SaveManager.Data.SeasonPremiumTiersClaimed.Contains(tier))
                        count++;
                }
                return count;
            }
        }

        public List<Mission> MissionsOfKind(MissionKind kind)
        {
            CheckDailyReset();
            var list = new List<Mission>();
            foreach (Mission m in _missions) if (m.Kind == kind) list.Add(m);
            return list;
        }

        // ---------------- Interne ----------------

        private void AddProgress(Metric metric, int amount)
        {
            if (amount <= 0) return;
            foreach (Mission m in _missions)
            {
                if (_metricById[m.Id] != metric || m.Claimed) continue;
                m.Progress = Mathf.Min(m.Target, m.Progress + amount);
            }
        }

        private void SetProgressAtLeast(Metric metric, int value)
        {
            foreach (Mission m in _missions)
            {
                if (_metricById[m.Id] != metric || m.Claimed) continue;
                m.Progress = Mathf.Min(m.Target, Mathf.Max(m.Progress, value));
            }
        }

        private List<string> ProgressListFor(MissionKind kind)
        {
            SaveData d = SaveManager.Data;
            switch (kind)
            {
                case MissionKind.Daily: return d.DailyProgress;
                case MissionKind.Weekly: return d.WeeklyProgress;
                case MissionKind.Seasonal: return d.SeasonalProgress;
                default: return d.MissionProgress; // défis + succès permanents
            }
        }

        private List<string> ClaimedListFor(MissionKind kind)
        {
            SaveData d = SaveManager.Data;
            switch (kind)
            {
                case MissionKind.Daily: return d.DailyMissionsClaimed;
                case MissionKind.Weekly: return d.WeeklyMissionsClaimed;
                case MissionKind.Seasonal: return d.SeasonalMissionsClaimed;
                default: return d.MissionsClaimed;
            }
        }

        // Cache du contrôle de période : CheckDailyReset est appelé à
        // chaque saut/pouvoir et à chaque lecture UI ; sans cache il
        // allouait 2 chaînes de date + clé semaine par appel. Le cache
        // expire au plus tard à minuit UTC (toutes les frontières de
        // période sont à minuit UTC), donc aucun reset n'est retardé.
        private DateTime _nextPeriodCheckUtc = DateTime.MinValue;

        /// <summary>Resets de période : jour UTC, semaine ISO, saison
        /// (mois UTC). Nom historique conservé (appelants internes).</summary>
        private void CheckDailyReset()
        {
            DateTime now = DateTime.UtcNow;
            if (now < _nextPeriodCheckUtc) return;
            DateTime nextMidnight = now.Date.AddDays(1);
            DateTime inThirtySeconds = now.AddSeconds(30);
            _nextPeriodCheckUtc = inThirtySeconds < nextMidnight
                ? inThirtySeconds : nextMidnight;
            SaveData d = SaveManager.Data;
            bool changed = false;

            string today = now.ToString("yyyy-MM-dd");
            if (d.LastDailyDate != today)
            {
                d.LastDailyDate = today;
                d.DailyProgress.Clear();
                d.DailyMissionsClaimed.Clear();
                ResetKind(MissionKind.Daily);
                changed = true;
            }
            string week = MetaLogic.WeekKey(now);
            if (d.LastWeeklyKey != week)
            {
                d.LastWeeklyKey = week;
                d.WeeklyProgress.Clear();
                d.WeeklyMissionsClaimed.Clear();
                ResetKind(MissionKind.Weekly);
                changed = true;
            }
            string season = now.ToString("yyyy-MM");
            if (d.LastSeasonKey != season)
            {
                d.LastSeasonKey = season;
                d.SeasonalProgress.Clear();
                d.SeasonalMissionsClaimed.Clear();
                d.SeasonXp = 0;
                d.SeasonTiersClaimed.Clear();
                d.SeasonPremiumTiersClaimed.Clear();
                ResetKind(MissionKind.Seasonal);
                changed = true;
            }
            if (changed)
            {
                SaveManager.Save();
                Debug.Log("[MissionManager] Périodes missions à jour ("
                    + today + " / " + week + " / saison " + season + " UTC).");
            }
        }

        private void ResetKind(MissionKind kind)
        {
            foreach (Mission m in _missions)
            {
                if (m.Kind != kind) continue;
                m.Progress = 0;
                m.Claimed = false;
            }
        }

        private void LoadProgress()
        {
            foreach (MissionKind kind in Enum.GetValues(typeof(MissionKind)))
            {
                ApplyProgress(ProgressListFor(kind), kind);
                foreach (string id in ClaimedListFor(kind))
                {
                    Mission m = GetMission(id);
                    if (m != null && m.Kind == kind)
                    { m.Claimed = true; m.Progress = m.Target; }
                }
            }
        }

        private void ApplyProgress(List<string> encoded, MissionKind kind)
        {
            foreach (string entry in encoded)
            {
                int sep = entry.IndexOf('=');
                if (sep <= 0) continue;
                Mission m = GetMission(entry.Substring(0, sep));
                int value;
                if (m == null || m.Kind != kind) continue;
                if (int.TryParse(entry.Substring(sep + 1), out value))
                    m.Progress = Mathf.Clamp(value, 0, m.Target);
            }
        }

        private void PersistProgress()
        {
            SaveData d = SaveManager.Data;
            d.MissionProgress.Clear();
            d.DailyProgress.Clear();
            d.WeeklyProgress.Clear();
            d.SeasonalProgress.Clear();
            foreach (Mission m in _missions)
            {
                if (m.Progress <= 0) continue;
                ProgressListFor(m.Kind).Add(m.Id + "=" + m.Progress.ToString());
            }
        }

        private void NotifyChanged()
        {
            Action handler = OnMissionsChanged;
            if (handler != null) handler();
        }
    }
}
