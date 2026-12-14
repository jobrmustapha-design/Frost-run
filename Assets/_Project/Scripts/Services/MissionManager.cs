using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Une mission (palier permanent ou quotidienne).</summary>
    public class Mission
    {
        public string Id;
        public string TitleFr;
        public string TitleEn;
        public int Target;
        public int Progress;
        public int RewardStars;
        public bool Claimed;
        public bool IsDaily;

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

        private enum Metric { Gifts, Stars, Distance, SingleRunDistance, NearMisses, Jumps, Abilities }

        private class Definition
        {
            public string Id; public string TitleFr; public string TitleEn;
            public Metric Metric; public int Target; public int RewardStars; public bool IsDaily;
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
                Mission m = new Mission
                {
                    Id = def.Id, TitleFr = def.TitleFr, TitleEn = def.TitleEn,
                    Target = def.Target, RewardStars = def.RewardStars, IsDaily = def.IsDaily,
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

        /// <summary>
        /// Fin de course : met à jour statistiques cumulées, records et missions,
        /// puis persiste. Les sauts/pouvoirs sont comptés en direct (NotifyJump/NotifyAbility),
        /// les monnaies ramassées sont créditées par GameManager via EconomyManager.
        /// </summary>
        public void NotifyRun(float distance, int gifts, int stars, int nearMisses, int score = 0)
        {
            CheckDailyReset();
            SaveData d = SaveManager.Data;
            d.TotalRuns++;
            d.TotalDistance += Mathf.Max(0f, distance);
            d.TotalGifts += Mathf.Max(0, gifts);
            d.TotalStars += Mathf.Max(0, stars);
            d.TotalNearMisses += Mathf.Max(0, nearMisses);
            if (score > d.BestScore) d.BestScore = score;
            if (distance > d.BestDistance) d.BestDistance = distance;

            AddProgress(Metric.Gifts, gifts);
            AddProgress(Metric.Stars, stars);
            AddProgress(Metric.Distance, Mathf.FloorToInt(distance));
            AddProgress(Metric.NearMisses, nearMisses);
            SetProgressAtLeast(Metric.SingleRunDistance, Mathf.FloorToInt(distance));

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

        // ---------------- Claim ----------------

        /// <summary>
        /// Réclame une mission terminée : crédite les étoiles et retourne le montant.
        /// Retourne 0 si inconnue, incomplète ou déjà réclamée.
        /// </summary>
        public int Claim(string id)
        {
            CheckDailyReset();
            Mission m = GetMission(id);
            if (m == null)
            {
                Debug.LogWarning("[MissionManager] Claim : mission inconnue \"" + id + "\".");
                return 0;
            }
            if (!m.IsComplete || m.Claimed) return 0;

            m.Claimed = true;
            List<string> claimed = m.IsDaily
                ? SaveManager.Data.DailyMissionsClaimed
                : SaveManager.Data.MissionsClaimed;
            if (!claimed.Contains(m.Id)) claimed.Add(m.Id);

            PersistProgress();
            SaveManager.Save();
            EconomyManager.Instance.AddStars(m.RewardStars);
            Debug.Log("[MissionManager] Mission réclamée : " + m.Id + " (+" + m.RewardStars + " étoiles).");
            NotifyChanged();
            return m.RewardStars;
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

        private void CheckDailyReset()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            SaveData d = SaveManager.Data;
            if (d.LastDailyDate == today) return;
            d.LastDailyDate = today;
            d.DailyProgress.Clear();
            d.DailyMissionsClaimed.Clear();
            foreach (Mission m in _missions)
            {
                if (!m.IsDaily) continue;
                m.Progress = 0;
                m.Claimed = false;
            }
            SaveManager.Save();
            Debug.Log("[MissionManager] Missions quotidiennes réinitialisées (" + today + " UTC).");
        }

        private void LoadProgress()
        {
            ApplyProgress(SaveManager.Data.MissionProgress, daily: false);
            ApplyProgress(SaveManager.Data.DailyProgress, daily: true);
            foreach (string id in SaveManager.Data.MissionsClaimed)
            {
                Mission m = GetMission(id);
                if (m != null && !m.IsDaily) { m.Claimed = true; m.Progress = m.Target; }
            }
            foreach (string id in SaveManager.Data.DailyMissionsClaimed)
            {
                Mission m = GetMission(id);
                if (m != null && m.IsDaily) { m.Claimed = true; m.Progress = m.Target; }
            }
        }

        private void ApplyProgress(List<string> encoded, bool daily)
        {
            foreach (string entry in encoded)
            {
                int sep = entry.IndexOf('=');
                if (sep <= 0) continue;
                Mission m = GetMission(entry.Substring(0, sep));
                int value;
                if (m == null || m.IsDaily != daily) continue;
                if (int.TryParse(entry.Substring(sep + 1), out value))
                    m.Progress = Mathf.Clamp(value, 0, m.Target);
            }
        }

        private void PersistProgress()
        {
            SaveData d = SaveManager.Data;
            d.MissionProgress.Clear();
            d.DailyProgress.Clear();
            foreach (Mission m in _missions)
            {
                if (m.Progress <= 0) continue;
                string entry = m.Id + "=" + m.Progress.ToString();
                if (m.IsDaily) d.DailyProgress.Add(entry);
                else d.MissionProgress.Add(entry);
            }
        }

        private void NotifyChanged()
        {
            Action handler = OnMissionsChanged;
            if (handler != null) handler();
        }
    }
}
