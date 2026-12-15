// =============================================================================
// FROST RUN V3 — MetaLogic.cs (équipe Méta / boucle quotidienne)
// Logique pure (aucune dépendance Unity, horloge injectable) :
//  - onboarding 90 s : étapes, skip, récompense garantie une seule fois ;
//  - calendrier de connexion 7 jours + coffre quotidien + événement
//    hebdomadaire rotatif déterministe (100 % hors-ligne) ;
//  - collection de traîneaux cosmétiques (déblocables en jouant) ;
//  - achats SIMULÉS TEST (aucun store, aucun encaissement) ;
//  - pub récompensée : service unique RewardedAdService (+25,
//    limite OWNER) ; aucun grant pub ne sort de MetaLogic (P0-3).
// Les méthodes retournent les montants à créditer : l'UI les verse via
// EconomyManager, les tests les vérifient sans Unity.
// =============================================================================
using System;
using System.Collections.Generic;

namespace PereNoelDash
{
    /// <summary>
    /// État Méta persisté (meta.json, séparé de save.json pour ne pas
    /// toucher au schéma des autres équipes). Champs publics : JsonUtility.
    /// </summary>
    [Serializable]
    public class MetaData
    {
        public int Version = 1;

        // Onboarding
        public bool OnboardingDone;
        public bool OnboardingSkipped;
        public bool OnboardingRewardClaimed;
        public int OnboardingStepReached;

        // Calendrier de connexion 7 jours
        public string LastLoginClaimDate = ""; // "yyyy-MM-dd" UTC
        public int LoginStreakDay;             // dernier jour réclamé (1..7), 0 = jamais
        public int LoginCyclesCompleted;

        // Coffre quotidien
        public string LastChestDate = "";      // "yyyy-MM-dd" UTC

        // Événement hebdomadaire
        public string LastWeeklyClaimKey = ""; // ex. "2026-W51"

        // Collection
        public List<string> OwnedSleds = new List<string>();
        public string EquippedSledId = "sled_classic";

        // Achats simulés TEST (jamais de vrais droits store)
        public bool AdsRemovedSimulated;
        public bool StarterPackOwnedSimulated;
        // LEGACY 3.0 (double système MetaHub) : plus jamais lus comme
        // droits. AdminStore les migre vers SubscriptionState (état
        // unique PremiumAccess) puis les remet à 0. Conservés pour que
        // les anciennes sauvegardes restent lisibles.
        public long SeasonPassEndUtcTicks;
        public long ClubEndUtcTicks;
        public List<string> SimulatedPurchases = new List<string>(); // "id@ticks"

        // Pubs récompensées simulées : "placementId=count" du jour courant
        public string RewardedDate = "";
        public List<string> RewardedCounts = new List<string>();

        // Vie privée analytics : opt-out local respecté immédiatement
        public bool AnalyticsOptOut;
    }

    /// <summary>Résultat d'une réclamation (montants à créditer par l'appelant).</summary>
    public struct MetaReward
    {
        public bool Granted;
        public int Stars;
        public int Gifts;
        public string SledId;      // traîneau débloqué (ou null)
        public string Reason;      // code machine : ok, already_claimed, capped…
        // Id anti-double déterministe (4.0.1) pour les récompenses à
        // usage unique : l'appelant crédite via
        // EconomyManager.TryCreditRewardOnce(RewardId, …), donc le
        // crédit et sa marque sont dans la même écriture save.json.
        // Avant, le crédit (save.json) précédait la marque (meta.json) :
        // un crash entre les deux rouvrait la récompense au lancement
        // suivant. Null = récompense répétable (packs TEST).
        public string RewardId;
    }

    /// <summary>État du calendrier de connexion pour l'affichage.</summary>
    public struct LoginState
    {
        public bool ClaimableToday;
        public int NextDay;        // 1..7, jour qui sera réclamé
        public int LastClaimedDay; // 0..7
        public bool StreakBroken;  // un jour a été manqué : retour au jour 1
    }

    /// <summary>Événement hebdomadaire courant (déterministe, hors-ligne).</summary>
    public struct WeeklyEvent
    {
        public string WeekKey;     // "yyyy-Www" (semaine ISO)
        public int CircuitIndex;   // 0..8 -> (TrackId)CircuitIndex
        public WeeklyTheme Theme;
        public bool BonusClaimable;
    }

    public static class MetaLogic
    {
        // ------------------------------------------------------------------
        // Dates (UTC, comme les missions quotidiennes existantes)
        // ------------------------------------------------------------------
        public static string DayKey(DateTime utc) { return utc.ToString("yyyy-MM-dd"); }

        /// <summary>Clé de semaine ISO 8601, ex. "2026-W51".</summary>
        public static string WeekKey(DateTime utc)
        {
            // Algorithme ISO : le jeudi de la semaine fixe l'année ISO.
            DateTime date = utc.Date;
            int dow = ((int)date.DayOfWeek + 6) % 7; // lundi=0 … dimanche=6
            DateTime thursday = date.AddDays(3 - dow);
            int isoYear = thursday.Year;
            DateTime jan1 = new DateTime(isoYear, 1, 1);
            int jan1Dow = ((int)jan1.DayOfWeek + 6) % 7;
            DateTime firstThursday = jan1.AddDays((3 - jan1Dow + 7) % 7);
            int week = 1 + (int)((thursday - firstThursday).TotalDays / 7);
            return isoYear.ToString("D4") + "-W" + week.ToString("D2");
        }

        /// <summary>Numéro de semaine absolu (rotation déterministe).</summary>
        public static long AbsoluteWeek(DateTime utc)
        {
            // Lundi 1970-01-05 = semaine 0.
            DateTime epochMonday = new DateTime(1970, 1, 5, 0, 0, 0, DateTimeKind.Utc);
            return (long)Math.Floor((utc.Date - epochMonday).TotalDays / 7.0);
        }

        // ------------------------------------------------------------------
        // Onboarding 90 s
        // ------------------------------------------------------------------
        public static bool ShouldShowOnboarding(MetaData data)
        {
            return data != null && !data.OnboardingDone;
        }

        /// <summary>
        /// Termine l'onboarding (complété ou skippé) et accorde la première
        /// récompense garantie, une seule fois. Un rejeu ultérieur ne
        /// re-crédite rien.
        /// </summary>
        public static MetaReward CompleteOnboarding(MetaData data, bool skipped)
        {
            if (data == null) return Denied("no_data");
            bool firstTime = !data.OnboardingDone;
            data.OnboardingDone = true;
            if (firstTime) data.OnboardingSkipped = skipped;
            if (data.OnboardingRewardClaimed) return Denied("already_claimed");
            data.OnboardingRewardClaimed = true;
            return new MetaReward
            {
                Granted = true,
                Stars = MetaConfig.OnboardingRewardStars,
                Gifts = MetaConfig.OnboardingRewardGifts,
                Reason = skipped ? "skipped" : "completed",
                RewardId = "meta:onboarding",
            };
        }

        // ------------------------------------------------------------------
        // Calendrier de connexion 7 jours
        // Règle de reset (documentée joueur + doc) : réclamer un jour
        // consécutif avance le calendrier ; manquer un jour entier repart
        // au jour 1 ; après le jour 7, le cycle recommence au jour 1.
        // Aucune récompense déjà gagnée n'est jamais retirée.
        // ------------------------------------------------------------------
        public static LoginState LoginStateFor(MetaData data, DateTime utcNow)
        {
            var state = new LoginState { LastClaimedDay = data.LoginStreakDay };
            string today = DayKey(utcNow);
            if (data.LastLoginClaimDate == today)
            {
                state.ClaimableToday = false;
                state.NextDay = data.LoginStreakDay; // déjà réclamé aujourd'hui
                return state;
            }
            state.ClaimableToday = true;
            string yesterday = DayKey(utcNow.AddDays(-1));
            if (data.LastLoginClaimDate == yesterday && data.LoginStreakDay >= 1)
            {
                state.NextDay = data.LoginStreakDay >= 7 ? 1 : data.LoginStreakDay + 1;
                state.StreakBroken = false;
            }
            else
            {
                state.NextDay = 1;
                state.StreakBroken = data.LoginStreakDay > 0;
            }
            return state;
        }

        public static MetaReward ClaimLoginReward(MetaData data, DateTime utcNow)
        {
            if (data == null) return Denied("no_data");
            LoginState state = LoginStateFor(data, utcNow);
            if (!state.ClaimableToday) return Denied("already_claimed");
            int day = state.NextDay; // 1..7
            data.LastLoginClaimDate = DayKey(utcNow);
            data.LoginStreakDay = day;
            if (day == 7) data.LoginCyclesCompleted++;

            var reward = new MetaReward
            {
                Granted = true,
                Stars = MetaConfig.LoginRewardStars[day - 1],
                Gifts = MetaConfig.LoginRewardGifts[day - 1],
                Reason = "day_" + day,
                RewardId = "meta:login:" + DayKey(utcNow) + ":" + day,
            };
            if (day == 7)
            {
                if (!OwnsSled(data, MetaConfig.Day7SledId))
                {
                    GrantSled(data, MetaConfig.Day7SledId);
                    reward.SledId = MetaConfig.Day7SledId;
                }
                else
                {
                    reward.Stars += MetaConfig.Day7DuplicateStars;
                }
            }
            return reward;
        }

        // ------------------------------------------------------------------
        // Coffre quotidien : une fois par jour UTC, contenu déterministe
        // (graine = date) pour éviter tout reroll par redémarrage.
        // ------------------------------------------------------------------
        public static bool ChestAvailable(MetaData data, DateTime utcNow)
        {
            return data != null && data.LastChestDate != DayKey(utcNow);
        }

        public static MetaReward ClaimDailyChest(MetaData data, DateTime utcNow)
        {
            if (data == null) return Denied("no_data");
            if (!ChestAvailable(data, utcNow)) return Denied("already_claimed");
            data.LastChestDate = DayKey(utcNow);
            int seed = utcNow.Year * 372 + utcNow.Month * 31 + utcNow.Day;
            // Petit générateur déterministe (LCG) : stable pour une date donnée.
            long x = (seed * 1103515245L + 12345L) & 0x7fffffffL;
            int stars = 15 + (int)(x % 31);          // 15..45 étoiles
            int gifts = 1 + (int)((x >> 8) % 5);     // 1..5 cadeaux
            return new MetaReward { Granted = true, Stars = stars, Gifts = gifts, Reason = "chest",
                RewardId = "meta:chest:" + DayKey(utcNow) };
        }

        // ------------------------------------------------------------------
        // Événement hebdomadaire rotatif (local, déterministe par semaine)
        // ------------------------------------------------------------------
        public static WeeklyEvent WeeklyEventFor(MetaData data, DateTime utcNow)
        {
            long week = AbsoluteWeek(utcNow);
            int circuit = (int)((week % 9 + 9) % 9);
            int themeIndex = (int)(((week / 9) % MetaConfig.WeeklyThemes.Length
                + MetaConfig.WeeklyThemes.Length) % MetaConfig.WeeklyThemes.Length);
            string key = WeekKey(utcNow);
            return new WeeklyEvent
            {
                WeekKey = key,
                CircuitIndex = circuit,
                Theme = MetaConfig.WeeklyThemes[themeIndex],
                BonusClaimable = data == null || data.LastWeeklyClaimKey != key,
            };
        }

        public static MetaReward ClaimWeeklyBonus(MetaData data, DateTime utcNow)
        {
            if (data == null) return Denied("no_data");
            WeeklyEvent ev = WeeklyEventFor(data, utcNow);
            if (!ev.BonusClaimable) return Denied("already_claimed");
            data.LastWeeklyClaimKey = ev.WeekKey;
            return new MetaReward
            {
                Granted = true,
                Stars = MetaConfig.WeeklyBonusStars,
                Gifts = MetaConfig.WeeklyBonusGifts,
                Reason = "weekly_" + ev.Theme.Id,
                RewardId = "meta:weekly:" + ev.WeekKey,
            };
        }

        // ------------------------------------------------------------------
        // Collection de traîneaux (cosmétique, équité : tout en jouant)
        // ------------------------------------------------------------------
        public static bool OwnsSled(MetaData data, string sledId)
        {
            if (sledId == "sled_classic") return true; // toujours possédé
            return data != null && data.OwnedSleds != null && data.OwnedSleds.Contains(sledId);
        }

        public static void GrantSled(MetaData data, string sledId)
        {
            if (data == null || MetaConfig.Sled(sledId) == null) return;
            if (data.OwnedSleds == null) data.OwnedSleds = new List<string>();
            if (!data.OwnedSleds.Contains(sledId)) data.OwnedSleds.Add(sledId);
        }

        /// <summary>
        /// Achat d'un traîneau en étoiles (monnaie gagnée en jouant).
        /// Retourne le coût à débiter via EconomyManager.SpendStars, ou -1
        /// si impossible. L'appelant débite PUIS appelle GrantSled, ou
        /// utilise TryBuySledWithStars avec un délégué de débit.
        /// </summary>
        public static int SledStarCost(MetaData data, string sledId)
        {
            SledDefinition def = MetaConfig.Sled(sledId);
            if (def == null || OwnsSled(data, sledId)) return -1;
            return def.StarPrice;
        }

        public static bool TryBuySledWithStars(MetaData data, string sledId, Func<int, bool> spendStars)
        {
            int cost = SledStarCost(data, sledId);
            if (cost < 0 || spendStars == null) return false;
            if (cost > 0 && !spendStars(cost)) return false;
            GrantSled(data, sledId);
            data.EquippedSledId = sledId;
            return true;
        }

        public static bool EquipSled(MetaData data, string sledId)
        {
            if (data == null || !OwnsSled(data, sledId)) return false;
            data.EquippedSledId = sledId;
            return true;
        }

        public static int OwnedSledCount(MetaData data)
        {
            int count = 0;
            for (int i = 0; i < MetaConfig.Sleds.Length; i++)
                if (OwnsSled(data, MetaConfig.Sleds[i].Id)) count++;
            return count;
        }

        // ------------------------------------------------------------------
        // Achats SIMULÉS TEST — aucun store, aucun encaissement.
        // Les droits accordés sont locaux, étiquetés TEST dans l'UI et
        // journalisés "TEST-…" ; ils ne vaudront rien en production.
        // ------------------------------------------------------------------
        /// <param name="testGrantsAllowed">Gate P0-2 explicite : true
        /// uniquement en build dev (DevTools.Enabled côté UI) ou action
        /// OWNER. Aucun grant TEST gratuit en build store.</param>
        public static MetaReward SimulatePurchase(MetaData data, string productId, DateTime utcNow, bool testGrantsAllowed)
        {
            if (!testGrantsAllowed) return Denied("test_grants_disabled");
            if (data == null) return Denied("no_data");
            MetaProduct product = MetaConfig.Product(productId);
            if (product == null) return Denied("unknown_product");
            if (product.PriceUsdCents > MetaConfig.MaxPriceCents) return Denied("price_cap");
            if (product.OneTimeOnly && data.StarterPackOwnedSimulated)
                return Denied("already_owned");
            if (product.Kind == MetaProductKind.RemoveAds && data.AdsRemovedSimulated)
                return Denied("already_owned");
            // FUSION 3.1 : Club/Pass ne se vendent plus ici. Une seule
            // boutique (UIManager onglet Club, confirmation explicite) et
            // un seul état (SubscriptionState via PremiumAccess) : aucun
            // second droit ne peut naître dans MetaData.
            if (product.Kind == MetaProductKind.SeasonPass
                || product.Kind == MetaProductKind.ClubMonthly
                || product.Kind == MetaProductKind.ClubYearly
                || product.Kind == MetaProductKind.Lifetime)
                return Denied("subscription_single_shop");

            var reward = new MetaReward
            {
                Granted = true,
                Stars = product.GrantStars,
                Gifts = product.GrantGifts,
                Reason = "test_purchase",
            };
            switch (product.Kind)
            {
                case MetaProductKind.RemoveAds:
                    data.AdsRemovedSimulated = true;
                    break;
                case MetaProductKind.StarterPack:
                    data.StarterPackOwnedSimulated = true;
                    if (product.GrantSledId != null && !OwnsSled(data, product.GrantSledId))
                    {
                        GrantSled(data, product.GrantSledId);
                        reward.SledId = product.GrantSledId;
                    }
                    break;
            }
            if (data.SimulatedPurchases == null) data.SimulatedPurchases = new List<string>();
            data.SimulatedPurchases.Add(product.Id + "@" + utcNow.Ticks.ToString());
            return reward;
        }

        /// <summary>Achat simulé d'un traîneau (raccourci payant, TEST).</summary>
        public static MetaReward SimulateSledPurchase(MetaData data, string sledId, DateTime utcNow, bool testGrantsAllowed)
        {
            if (!testGrantsAllowed) return Denied("test_grants_disabled");
            if (data == null) return Denied("no_data");
            SledDefinition def = MetaConfig.Sled(sledId);
            if (def == null || def.PriceUsdCents <= 0) return Denied("not_for_sale");
            if (def.PriceUsdCents > MetaConfig.MaxPriceCents) return Denied("price_cap");
            if (OwnsSled(data, sledId)) return Denied("already_owned");
            GrantSled(data, sledId);
            data.EquippedSledId = sledId;
            if (data.SimulatedPurchases == null) data.SimulatedPurchases = new List<string>();
            data.SimulatedPurchases.Add(sledId + "@" + utcNow.Ticks.ToString());
            return new MetaReward { Granted = true, SledId = sledId, Reason = "test_purchase" };
        }

        // Droits d'abonnement : SOURCE UNIQUE PremiumAccess (fusion 3.1).
        // Les paramètres data/utcNow sont conservés pour compatibilité
        // d'appel mais les champs legacy MetaData ne donnent plus aucun
        // droit (migration AdminStore au premier accès).
        public static bool SeasonPassActive(MetaData data, DateTime utcNow)
        {
            return PremiumAccess.IsPass;
        }

        public static bool ClubActive(MetaData data, DateTime utcNow)
        {
            return PremiumAccess.IsClub;
        }

        /// <summary>Sans pub forcée : achat unique simulé OU Club actif
        /// (le Pass ne supprime pas les pubs, voir SubscriptionCatalog).</summary>
        public static bool AdsRemoved(MetaData data, DateTime utcNow)
        {
            return (data != null && data.AdsRemovedSimulated)
                || PremiumAccess.Entitlements.AdsDisabled;
        }

        // ------------------------------------------------------------------
        // Pub récompensée : service unique RewardedAdService (voir
        // CompleteRewardedSimulation fermé ci-dessous). RewardedUsedToday
        // ne lit que les anciens compteurs MetaData (legacy, affichage /
        // migration) : ils ne donnent plus aucun droit.
        // ------------------------------------------------------------------
        public static int RewardedUsedToday(MetaData data, string placementId, DateTime utcNow)
        {
            if (data == null || data.RewardedDate != DayKey(utcNow)) return 0;
            if (data.RewardedCounts == null) return 0;
            string prefix = placementId + "=";
            for (int i = 0; i < data.RewardedCounts.Count; i++)
            {
                if (!data.RewardedCounts[i].StartsWith(prefix)) continue;
                int value;
                if (int.TryParse(data.RewardedCounts[i].Substring(prefix.Length), out value))
                    return value;
            }
            return 0;
        }

        /// <summary>
        /// Disponibilité pub : source unique RewardedAdService.CanWatch
        /// (limite OWNER + AdMob réel ou repli TEST dev). MetaLogic,
        /// logique pure sans accès AdminStore, ne peut pas la calculer :
        /// toujours false ici pour qu'aucun second chemin ne s'ouvre.
        /// </summary>
        public static bool RewardedAvailable(MetaData data, string placementId, DateTime utcNow)
        {
            return false;
        }

        /// <summary>
        /// FERMÉ (revue P0-3) : l'ancien grant MetaHub (+75/+100/+60,
        /// caps séparés) contournait la limite OWNER du +25 unique.
        /// Aucun crédit ne sort d'ici ; le seul chemin est
        /// RewardedAdService.CompleteWatch après visionnage complet
        /// (callback AdMob ou simulation TEST gatée dev, via l'UI).
        /// </summary>
        public static MetaReward CompleteRewardedSimulation(MetaData data, string placementId, DateTime utcNow)
        {
            return Denied("single_rewarded_service");
        }

        // ------------------------------------------------------------------
        // Sanitize : corrige un meta.json ancien/corrompu sans crash.
        // ------------------------------------------------------------------
        public static MetaData Sanitize(MetaData d)
        {
            if (d == null) d = new MetaData();
            if (d.LastLoginClaimDate == null) d.LastLoginClaimDate = "";
            if (d.LastChestDate == null) d.LastChestDate = "";
            if (d.LastWeeklyClaimKey == null) d.LastWeeklyClaimKey = "";
            if (d.RewardedDate == null) d.RewardedDate = "";
            if (d.OwnedSleds == null) d.OwnedSleds = new List<string>();
            for (int i = d.OwnedSleds.Count - 1; i >= 0; i--)
                if (MetaConfig.Sled(d.OwnedSleds[i]) == null) d.OwnedSleds.RemoveAt(i);
            if (d.EquippedSledId == null || !OwnsSled(d, d.EquippedSledId))
                d.EquippedSledId = "sled_classic";
            if (d.SimulatedPurchases == null) d.SimulatedPurchases = new List<string>();
            if (d.RewardedCounts == null) d.RewardedCounts = new List<string>();
            if (d.LoginStreakDay < 0 || d.LoginStreakDay > 7) d.LoginStreakDay = 0;
            if (d.LoginCyclesCompleted < 0) d.LoginCyclesCompleted = 0;
            if (d.OnboardingStepReached < 0) d.OnboardingStepReached = 0;
            return d;
        }

        private static MetaReward Denied(string reason)
        {
            return new MetaReward { Granted = false, Reason = reason };
        }
    }
}
