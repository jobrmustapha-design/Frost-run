using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Monnaies (étoiles/cadeaux) et skins. Source de vérité : SaveManager.Data,
    /// chaque changement est persisté immédiatement et notifié via OnBalanceChanged.
    /// </summary>
    /// <summary>Soldes temps réel (snapshot pour HUD/boutique).</summary>
    public struct BalanceSnapshot
    {
        public int Stars;
        public int Gifts;
        public int Coins;
        public int PlayerXp;
        public int Level;
        public int XpIntoLevel;
        public int XpForNextLevel;
    }

    /// <summary>Les trois monnaies du jeu (source unique SaveData).</summary>
    public enum CurrencyKind { Stars = 0, Gifts = 1, Coins = 2 }

    /// <summary>Option proposée dans la fenêtre solde insuffisant.</summary>
    public enum InsufficientFundsOption
    {
        PayWithGifts = 0,      // payer l'article en cadeaux si possible
        ExchangeGifts = 1,     // échanger des cadeaux contre le manque
        RewardedAd = 2,        // pub volontaire +25 étoiles (confirmation)
        CurrencyPack = 3,      // packs monnaies (TEST tant que billing absent)
        FrostClub = 4,         // 3,49 €/mois
        SeasonPass = 5,        // 5,99 €/30 j
        Lifetime = 6,          // 19,99 € une fois, définitif
        EarnFree = 7,          // missions / calendrier / coffre
        Back = 8               // retour boutique, sélection préservée
    }

    /// <summary>
    /// Fenêtre solde insuffisant (V4, PRIORITAIRE) : contenu complet —
    /// article, prix, solde, manquant, moyens de paiement, abonnements,
    /// packs, gain gratuit. La sélection est PRÉSERVÉE : après un achat
    /// de pack, une récompense ou un échange qui rend l'article
    /// payable, l'événement OnPendingPurchaseAffordable ramène l'UI sur
    /// l'article pour CONFIRMATION. Jamais d'achat automatique.
    /// </summary>
    public class InsufficientFundsOffer
    {
        public ShopCard Card;              // sélection préservée
        public int PriceStars;
        public int BalanceStars;
        public int MissingStars;
        public int BalanceGifts;
        public float Progress01;           // solde / prix (jauge)
        public InsufficientFundsOption[] Options;
        public string SummaryFr;
        public string SummaryEn;
    }

    public class EconomyManager
    {
        private static EconomyManager _instance;
        public static EconomyManager Instance
        {
            get { return _instance ?? (_instance = new EconomyManager()); }
        }

        /// <summary>Prix en étoiles par index de skin (0 = défaut, gratuit).
        /// Grille 3.1 alignée sur les héros : Rare 400, Épique 1 000.
        /// SOURCE UNIQUE : l'UI boutique lit ces prix (avant, elle avait sa
        /// propre copie et Santa affichait 150/350 pour un débit de 100/250).</summary>
        public static readonly int[] SkinPrices = { 0, 400, 1000 };
        /// <summary>Skins de Santa (héros Légendaire) : prix premium 600/1 500.</summary>
        public static readonly int[] SantaSkinPrices = { 0, 600, 1500 };
        /// <summary>Skins d'Elaphe/Arsalan (MYTHIQUES) : les plus chers,
        /// 800/2 000. Achetables en étoiles uniquement si le héros est
        /// jouable (abonnement actif), sinon refus sans débit.</summary>
        public static readonly int[] MythicSkinPrices = { 0, 800, 2000 };
        public const int SkinCount = 3;

        /// <summary>Surcharge prix skin OWNER (dashboard Économie),
        /// branchée par AdminStore : skinIndex -> prix, -1 = catalogue.
        /// Délégué (pattern CircuitCatalog) pour ne pas dépendre de
        /// l'admin dans la logique testable. S'applique aux tenues
        /// standard ET Santa : affiché == débité dans les deux cas.</summary>
        public static System.Func<int, int> OwnerSkinPriceOverride;

        /// <summary>Émis après tout changement de solde : (étoiles, cadeaux).</summary>
        public event Action<int, int> OnBalanceChanged;

        public int Stars { get { return SaveManager.Data.Stars; } }
        public int Gifts { get { return SaveManager.Data.Gifts; } }
        public int Coins { get { EnsureCoinsMigrated(); return SaveManager.Data.Coins; } }

        /// <summary>
        /// Migration unique des pièces : l'ancien solde PlayerPrefs
        /// "pnd_coins" (UI) est importé dans SaveData puis remis à 0,
        /// dans la même passe. Dormante tant que personne ne lit Coins
        /// ici ; dès que l'UI délègue à EconomyManager, le solde
        /// affiché = le solde débité, une seule source de vérité.
        /// </summary>
        public void EnsureCoinsMigrated()
        {
            SaveData d = SaveManager.Data;
            if (d.CoinsMigratedFromPrefs) return;
            int legacy = PlayerPrefs.GetInt("pnd_coins", 0);
            if (legacy > 0)
                d.Coins = CappedAdd(d.Coins, legacy);
            d.CoinsMigratedFromPrefs = true;
            if (legacy != 0)
            {
                PlayerPrefs.SetInt("pnd_coins", 0);
                PlayerPrefs.Save();
            }
            SaveManager.Save();
        }

        private static int CappedAdd(int balance, int amount)
        {
            long next = (long)balance + amount;
            if (next > SaveManager.MaxBalance) return SaveManager.MaxBalance;
            return next < 0 ? 0 : (int)next;
        }

        private int BalanceOf(CurrencyKind currency)
        {
            switch (currency)
            {
                case CurrencyKind.Gifts: return Gifts;
                case CurrencyKind.Coins: return Coins;
                default: return Stars;
            }
        }

        private void SetBalance(CurrencyKind currency, int value)
        {
            SaveData d = SaveManager.Data;
            switch (currency)
            {
                case CurrencyKind.Gifts: d.Gifts = value; break;
                case CurrencyKind.Coins: d.Coins = value; break;
                default: d.Stars = value; break;
            }
        }

        /// <summary>
        /// Crédit d'étoiles. Écriture coalescée par défaut (collectes
        /// en course : pas une écriture flash par pièce, voir
        /// SaveManager.SaveCoalesced) ; immediate=true pour les crédits
        /// qui doivent survivre à un kill instantané (pub récompensée,
        /// dont le compteur est dans la même écriture).
        /// </summary>
        public void AddStars(int amount, bool immediate = false)
        {
            if (amount <= 0) return;
            SaveManager.Data.Stars = CappedAdd(SaveManager.Data.Stars, amount);
            if (immediate) SaveManager.Save(); else SaveManager.SaveCoalesced();
            NotifyBalance();
        }

        public void AddGifts(int amount, bool immediate = false)
        {
            if (amount <= 0) return;
            SaveManager.Data.Gifts = CappedAdd(SaveManager.Data.Gifts, amount);
            if (immediate) SaveManager.Save(); else SaveManager.SaveCoalesced();
            NotifyBalance();
        }

        public void AddCoins(int amount, bool immediate = false)
        {
            if (amount <= 0) return;
            EnsureCoinsMigrated();
            SaveManager.Data.Coins = CappedAdd(SaveManager.Data.Coins, amount);
            if (immediate) SaveManager.Save(); else SaveManager.SaveCoalesced();
            NotifyBalance();
        }

        /// <summary>Dépense des étoiles si le solde suffit. Retourne false sans rien changer sinon.
        /// Débit toujours persisté immédiatement (jamais différé).</summary>
        public bool SpendStars(int amount)
        {
            if (amount < 0 || SaveManager.Data.Stars < amount) return false;
            SaveManager.Data.Stars -= amount;
            SaveManager.Save();
            NotifyBalance();
            return true;
        }

        public bool SpendGifts(int amount)
        {
            if (amount < 0 || SaveManager.Data.Gifts < amount) return false;
            SaveManager.Data.Gifts -= amount;
            SaveManager.Save();
            NotifyBalance();
            return true;
        }

        public bool SpendCoins(int amount)
        {
            if (amount < 0) return false;
            EnsureCoinsMigrated();
            if (SaveManager.Data.Coins < amount) return false;
            SaveManager.Data.Coins -= amount;
            SaveManager.Save();
            NotifyBalance();
            return true;
        }

        public bool CanAfford(int starCost)
        {
            return SaveManager.Data.Stars >= starCost;
        }

        /// <summary>
        /// Achat atomique : vérifie les soldes, débite étoiles/cadeaux/
        /// pièces, exécute l'octroi (possession, niveau…), puis UNE
        /// seule écriture persistante. Un crash ne peut plus laisser
        /// "payé mais pas possédé" (l'ancien enchaînement SpendStars
        /// qui sauvegardait, puis octroi sauvegardé après) ni
        /// "possédé mais pas payé". Si l'octroi retourne false ou lève,
        /// les débits sont annulés en mémoire et rien n'est écrit.
        /// C'est le chemin à utiliser pour héros/tenues/accessoires/
        /// bonus depuis l'UI et les catalogues.
        /// </summary>
        public bool ExecutePurchase(int costStars, int costGifts,
            int costCoins, Func<bool> grant)
        {
            if (costStars < 0 || costGifts < 0 || costCoins < 0) return false;
            if (grant == null) return false;
            if (costCoins > 0) EnsureCoinsMigrated();
            SaveData d = SaveManager.Data;
            if (d.Stars < costStars || d.Gifts < costGifts
                || d.Coins < costCoins)
                return false;
            d.Stars -= costStars;
            d.Gifts -= costGifts;
            d.Coins -= costCoins;
            bool granted;
            try { granted = grant(); }
            catch (Exception e)
            {
                Debug.LogError("[EconomyManager] Octroi achat en échec, "
                    + "débit annulé : " + e.Message);
                granted = false;
            }
            if (!granted)
            {
                d.Stars += costStars;
                d.Gifts += costGifts;
                d.Coins += costCoins;
                return false;
            }
            SaveManager.Save();
            NotifyBalance();
            return true;
        }

        /// <summary>
        /// Échange de monnaies atomique (boutique Monnaies, compléter
        /// un achat/CONTINUER) : débit et crédit dans la même écriture.
        /// L'ancien enchaînement AddGifts(-x) puis AddStars(+y) pouvait
        /// créditer sans débiter si le premier débit était refusé.
        /// False sans rien changer si le solde de départ ne suffit pas.
        /// </summary>
        public bool TryExchange(CurrencyKind from, int cost,
            CurrencyKind to, int gain)
        {
            if (cost <= 0 || gain <= 0 || from == to) return false;
            if (BalanceOf(from) < cost) return false;
            SetBalance(from, BalanceOf(from) - cost);
            SetBalance(to, CappedAdd(BalanceOf(to), gain));
            SaveManager.Save();
            NotifyBalance();
            return true;
        }

        private void NotifyBalance()
        {
            Action<int, int> handler = OnBalanceChanged;
            if (handler != null) handler(Stars, Gifts);
            RefreshPendingOffer();
        }

        // ---------------- Skins ----------------

        /// <summary>Prix du skin en étoiles, -1 si l'index est invalide.
        /// Skin 0 toujours gratuit ; surcharge OWNER prioritaire.</summary>
        public static int GetSkinPrice(int skinIndex)
        {
            return GetSkinPrice(null, skinIndex);
        }

        /// <summary>Prix du skin par clé héros UI ("santa" = grille
        /// légendaire 600/1 500, "elaphe"/"arsalan" = grille mythique
        /// 800/2 000, sauf surcharge OWNER explicite).</summary>
        public static int GetSkinPrice(string heroKey, int skinIndex)
        {
            int[] table = heroKey == "santa" ? SantaSkinPrices
                : heroKey == "elaphe" || heroKey == "arsalan"
                    ? MythicSkinPrices : SkinPrices;
            if (skinIndex < 0 || skinIndex >= table.Length) return -1;
            if (skinIndex == 0) return 0;
            if (OwnerSkinPriceOverride != null)
            {
                int over = OwnerSkinPriceOverride(skinIndex);
                if (over >= 0) return over;
            }
            return table[skinIndex];
        }

        private static string SkinKey(HeroId hero, int skinIndex)
        {
            return ((int)hero).ToString() + ":" + skinIndex.ToString();
        }

        private static bool IsLegacyHero(HeroId hero)
        {
            return (int)hero >= 0 && (int)hero < 4;
        }

        // Ids boutique Santa (UIManager.Skins) : possession historique
        // en PlayerPrefs avant l'overload CharacterId ci-dessous.
        private static readonly string[] SantaSkinIds =
            { "santa_classic", "santa_aurora", "santa_golden" };

        public bool IsSkinOwned(HeroId hero, int skinIndex)
        {
            if (!IsLegacyHero(hero)) return false;
            if (skinIndex == 0) return true; // skin par défaut toujours possédé
            // Club Frost actif : toutes les tenues incluses (droit temporaire,
            // rien n'est écrit dans la sauvegarde : à l'expiration, seules les
            // tenues réellement achetées restent).
            if (PremiumAccess.Entitlements.AllSkinsUnlocked) return true;
            return SaveManager.Data.OwnedSkins.Contains(SkinKey(hero, skinIndex));
        }

        /// <summary>Possession par CharacterId (7 héros, Santa et
        /// MYTHIQUES inclus). Santa : clé "4:<skin>" + possession
        /// historique PlayerPrefs boutique reconnue pour ne jamais faire
        /// repayer une tenue déjà achetée via l'UI. Tenues mythiques :
        /// incluses Club/Lifetime (AllSkinsUnlocked, pas le Pass) ou
        /// achetées en étoiles pendant un droit actif ; l'achat reste
        /// acquis après expiration, seul le héros se reverrouille.</summary>
        public bool IsSkinOwned(CharacterId hero, int skinIndex)
        {
            if (!CharacterCatalog.IsValid(hero)) return false;
            if (skinIndex < 0 || skinIndex >= SkinCount) return false;
            if (skinIndex == 0) return true;
            if (PremiumAccess.Entitlements.AllSkinsUnlocked) return true;
            if (SaveManager.Data.OwnedSkins.Contains(
                    ((int)hero).ToString() + ":" + skinIndex.ToString()))
                return true;
            if (hero == CharacterId.Santa)
            {
                string id = SantaSkinIds[skinIndex];
                return PlayerPrefs.GetInt("pnd_item_owned_" + id, 0) == 1
                    || PlayerPrefs.GetInt("pnd_skin_" + id, 0) == 1;
            }
            return false;
        }

        /// <summary>Achète le skin (et l'équipe). False si déjà possédé, invalide ou solde insuffisant.</summary>
        public bool TryBuySkin(HeroId hero, int skinIndex)
        {
            if (!IsLegacyHero(hero)) return false;
            int price = GetSkinPrice(skinIndex);
            if (price < 0 || IsSkinOwned(hero, skinIndex)) return false;
            // Atomique : débit + possession + équipement, une écriture.
            bool ok = ExecutePurchase(price, 0, 0, () =>
            {
                SaveManager.Data.OwnedSkins.Add(SkinKey(hero, skinIndex));
                SaveManager.Data.EquippedSkins[(int)hero] = skinIndex;
                return true;
            });
            if (ok)
                Debug.Log("[EconomyManager] Skin acheté : héros " + hero + ", skin " + skinIndex + " (" + price + " étoiles).");
            return ok;
        }

        /// <summary>
        /// Achat tenue par CharacterId — Santa débité à SON prix
        /// (600/1 500, ou surcharge OWNER), jamais à la grille standard
        /// (revue P1 : l'ancien chemin UI débitait hors EconomyManager
        /// et aucun TryBuySkin ne connaissait Santa). Équipe aussi :
        /// héros legacy via EquippedSkins, Santa via la clé
        /// "frost:skin:4:<skin>" lue par CharacterManager.
        /// </summary>
        public bool TryBuySkin(CharacterId hero, int skinIndex)
        {
            if (!CharacterCatalog.IsValid(hero)) return false;
            // Anti-piège : pas d'achat de tenue pour un héros MYTHIQUE
            // non jouable (sans abonnement actif). Aucun débit.
            if (CharacterCatalog.RequiresSubscription(hero)
                && !PremiumAccess.Entitlements.MythicHeroesUnlocked)
                return false;
            int price = GetSkinPrice(
                CharacterCatalog.IdString(hero), skinIndex);
            if (price < 0 || IsSkinOwned(hero, skinIndex)) return false;
            // Atomique : débit + possession + équipement avant l'écriture
            // finale (EquipSkin écrit aussi, mais l'état en mémoire est
            // déjà complet à ce stade : aucun état intermédiaire persisté).
            bool ok = ExecutePurchase(price, 0, 0, () =>
            {
                string key = ((int)hero).ToString() + ":"
                    + skinIndex.ToString();
                SaveManager.Data.OwnedSkins.Add(key);
                if (EquipSkin(hero, skinIndex)) return true;
                SaveManager.Data.OwnedSkins.Remove(key); // rollback octroi
                return false;
            });
            if (ok)
                Debug.Log("[EconomyManager] Skin acheté : héros " + hero + ", skin " + skinIndex + " (" + price + " étoiles).");
            return ok;
        }

        public bool EquipSkin(HeroId hero, int skinIndex)
        {
            if (!IsLegacyHero(hero)) return false;
            if (GetSkinPrice(skinIndex) < 0 || !IsSkinOwned(hero, skinIndex)) return false;
            SaveManager.Data.EquippedSkins[(int)hero] = skinIndex;
            SaveManager.Save();
            return true;
        }

        public bool EquipSkin(CharacterId hero, int skinIndex)
        {
            if (!CharacterCatalog.IsValid(hero)) return false;
            if (GetSkinPrice(CharacterCatalog.IdString(hero),
                    skinIndex) < 0 || !IsSkinOwned(hero, skinIndex))
                return false;
            // Non-legacy (Santa/Elaphe/Arsalan) : jamais d'index dans
            // EquippedSkins[4] (crash id 5/6), clé frost: dédiée.
            if (!CharacterCatalog.HasLegacyHero(hero))
            {
                List<string> owned = SaveManager.Data.OwnedSkins;
                string prefix = "frost:skin:" + (int)hero + ":";
                for (int i = owned.Count - 1; i >= 0; i--)
                    if (owned[i] != null && owned[i].StartsWith(prefix))
                        owned.RemoveAt(i);
                owned.Add(prefix + skinIndex.ToString());
            }
            else
            {
                SaveManager.Data.EquippedSkins[(int)hero] = skinIndex;
            }
            SaveManager.Save();
            return true;
        }

        public int EquippedSkin(CharacterId hero)
        {
            if (!CharacterCatalog.IsValid(hero)) return 0;
            int skin;
            if (!CharacterCatalog.HasLegacyHero(hero))
            {
                skin = 0;
                string prefix = "frost:skin:" + (int)hero + ":";
                foreach (string key in SaveManager.Data.OwnedSkins)
                {
                    int value;
                    if (key != null && key.StartsWith(prefix)
                        && int.TryParse(key.Substring(prefix.Length), out value))
                        skin = value;
                }
            }
            else
            {
                skin = SaveManager.Data.EquippedSkins[(int)hero];
            }
            return IsSkinOwned(hero, skin) ? skin : 0;
        }

        public int EquippedSkin(HeroId hero)
        {
            if (!IsLegacyHero(hero)) return 0;
            int skin = SaveManager.Data.EquippedSkins[(int)hero];
            return IsSkinOwned(hero, skin) ? skin : 0;
        }

        // =================================================================
        // V4 — XP / niveau, registre anti-double, soldes, boutique 7
        // catégories, fenêtre solde insuffisant.
        // Économie documentée : docs/V4_AGENT5_BOUTIQUE.md.
        // =================================================================

        /// <summary>XP nécessaire pour passer du niveau n au n+1.</summary>
        public static int XpForLevel(int level)
        {
            return 100 + Mathf.Max(0, level - 1) * 50;
        }

        public static int LevelForXp(int xp)
        {
            int level = 1;
            int remaining = Mathf.Max(0, xp);
            while (remaining >= XpForLevel(level))
            {
                remaining -= XpForLevel(level);
                level++;
                if (level >= 999) break;
            }
            return level;
        }

        public int PlayerXp { get { return SaveManager.Data.PlayerXp; } }
        public int Level { get { return LevelForXp(PlayerXp); } }

        /// <summary>XP de progression : jamais achetable, jamais dépensé.</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            SaveManager.Data.PlayerXp =
                CappedAdd(SaveManager.Data.PlayerXp, amount);
            SaveManager.SaveCoalesced();
            NotifyBalance();
        }

        public BalanceSnapshot Balances
        {
            get
            {
                int xp = PlayerXp;
                int level = LevelForXp(xp);
                int consumed = 0;
                for (int l = 1; l < level; l++) consumed += XpForLevel(l);
                return new BalanceSnapshot
                {
                    Stars = Stars, Gifts = Gifts, Coins = Coins,
                    PlayerXp = xp, Level = level,
                    XpIntoLevel = xp - consumed, XpForNextLevel = XpForLevel(level)
                };
            }
        }

        /// <summary>
        /// Crédit anti-double-récompense : l'id unique est marqué dans la
        /// MÊME écriture que le crédit étoiles/cadeaux/XP. Un second appel
        /// avec le même id (double tap, rejeu, redémarrage) ne crédite
        /// rien et retourne false. C'est le chemin obligatoire pour
        /// missions, paliers de saison, coffre, calendrier, onboarding.
        /// </summary>
        public bool TryCreditRewardOnce(string rewardId, int stars,
            int gifts, int xp = 0, int coins = 0)
        {
            if (string.IsNullOrEmpty(rewardId)) return false;
            SaveData d = SaveManager.Data;
            if (d.ClaimedRewardIds.Contains(rewardId)) return false;
            if (coins > 0) EnsureCoinsMigrated();
            d.ClaimedRewardIds.Add(rewardId);
            if (stars > 0) d.Stars = CappedAdd(d.Stars, stars);
            if (gifts > 0) d.Gifts = CappedAdd(d.Gifts, gifts);
            if (coins > 0) d.Coins = CappedAdd(d.Coins, coins);
            if (xp > 0) d.PlayerXp = CappedAdd(d.PlayerXp, xp);
            SaveManager.Save();
            NotifyBalance();
            return true;
        }

        public bool RewardAlreadyClaimed(string rewardId)
        {
            return !string.IsNullOrEmpty(rewardId)
                && SaveManager.Data.ClaimedRewardIds.Contains(rewardId);
        }

        // ---------------- Boutique V4 : 7 catégories ----------------

        private static string EurLabel(int cents, bool fr)
        {
            double e = cents / 100.0;
            return fr ? e.ToString("0.00").Replace('.', ',') + " €"
                      : "€" + e.ToString("0.00");
        }

        /// <summary>
        /// Toutes les cartes boutique des 7 catégories, prix et statuts
        /// temps réel (possédé/disponible/verrouillé + raison). Sources
        /// uniques : héros CharacterCatalog (+surcharge OWNER), tenues
        /// GetSkinPrice, bonus/monnaies MetaConfig, véhicules MetaConfig.
        /// Sleds, audio RadioCatalog, Club Premium SubscriptionCatalog.
        /// Les achats € sont marqués IsTestSimulation tant que le billing
        /// store n'est pas branché : jamais présentés comme réels.
        /// </summary>
        public List<ShopCard> BuildShopCards()
        {
            var cards = new List<ShopCard>();
            SaveData d = SaveManager.Data;
            bool clubLike = PremiumAccess.Entitlements.AllSkinsUnlocked;

            // 1) Héros (vedettes MYTHIQUES d'abord, DisplayOrder)
            foreach (CharacterId id in CharacterCatalog.DisplayOrder)
            {
                CharacterDefinition def = CharacterCatalog.Get(id);
                int priceStars = def.UnlockCost(UnlockCurrency.Stars);
                int priceGifts = def.UnlockCost(UnlockCurrency.Gifts);
                bool mythic = def.RequiresSubscription;
                // MYTHIQUE : possession = droit actif uniquement, une
                // clé persistée ne compte jamais (expiration = relock).
                bool owned = mythic
                    ? PremiumAccess.Entitlements.MythicHeroesUnlocked
                    : def.IsFree
                        || d.OwnedSkins.Contains("frost:unlock:" + (int)id)
                        || PremiumAccess.Entitlements.AllCharactersUnlocked;
                cards.Add(new ShopCard
                {
                    Id = "hero_" + def.DisplayName.ToLowerInvariant(),
                    Category = ShopCategory.Heroes,
                    NameFr = def.DisplayName + " — " + def.TitleFr,
                    NameEn = def.DisplayName + " — " + def.TitleEn,
                    DescFr = def.PersonalityFr, DescEn = def.PersonalityEn,
                    BenefitsFr = new[] { "Rareté " + def.RarityFr,
                        "Pouvoir : " + def.PowerNameFr + " — " + def.PowerDescriptionFr,
                        "Circuit : " + def.TrackNameFr,
                        mythic
                            ? "ABONNEMENT REQUIS : Club ELARUSH 3,49 €/mois ou ELARUSH à vie 19,99 € (TEST, aucun paiement réel). Le Pass de saison ne l'inclut pas. Non achetable en étoiles/cadeaux ; reverrouillé à l'expiration du Club."
                            : "Aussi déblocable gratuitement en jouant" },
                    BenefitsEn = new[] { "Rarity " + def.RarityEn,
                        "Power: " + def.PowerNameEn + " — " + def.PowerDescriptionEn,
                        "Track: " + def.TrackNameEn,
                        mythic
                            ? "SUBSCRIPTION REQUIRED: ELARUSH Club €3.49/month or ELARUSH Lifetime €19.99 (TEST, no real payment). Season Pass does not include it. Not purchasable with stars/gifts; relocked when Club expires."
                            : "Also unlockable for free by playing" },
                    PriceStars = priceStars, PriceGifts = priceGifts, PriceEurCents = 0,
                    PriceLabelFr = mythic
                        ? priceStars + " ★ · ♛ ABONNEMENT REQUIS"
                        : priceStars <= 0 ? "Gratuit"
                        : priceStars + " ★ ou " + priceGifts + " ◆",
                    PriceLabelEn = mythic
                        ? priceStars + " ★ · ♛ SUBSCRIPTION REQUIRED"
                        : priceStars <= 0 ? "Free"
                        : priceStars + " ★ or " + priceGifts + " ◆",
                    Status = owned ? ShopCardStatus.Owned
                        : mythic ? ShopCardStatus.Locked
                        : ShopCardStatus.Available,
                    LockReasonFr = mythic && !owned
                        ? "Héros MYTHIQUE ELARUSH : abonnement actif requis (Club, Season Pass ou Lifetime). Aucun achat sans confirmation ; simulation TEST, aucun paiement réel."
                        : null,
                    LockReasonEn = mythic && !owned
                        ? "ELARUSH MYTHIC hero: active subscription required (Club, Season Pass or Lifetime). No purchase without confirmation; TEST simulation, no real payment."
                        : null,
                    IsTestSimulation = mythic,
                    // Jamais "payable" en monnaie de jeu pour un MYTHIQUE.
                    Affordable = owned
                        || (!mythic && (Stars >= priceStars || Gifts >= priceGifts)),
                });
            }

            // 2) Tenues (3 par héros, skin 0 inclus/possédé)
            foreach (CharacterId id in CharacterCatalog.DisplayOrder)
            {
                CharacterDefinition def = CharacterCatalog.Get(id);
                for (int skin = 0; skin < SkinCount; skin++)
                {
                    int price = GetSkinPrice(
                        CharacterCatalog.IdString(id), skin);
                    bool owned = IsSkinOwned(id, skin);
                    string tierFr = skin == 0 ? "Classique" : skin == 1 ? "Rare" : "Épique";
                    string tierEn = skin == 0 ? "Classic" : skin == 1 ? "Rare" : "Epic";
                    cards.Add(new ShopCard
                    {
                        Id = "skin_" + def.DisplayName.ToLowerInvariant() + "_" + skin,
                        Category = ShopCategory.Outfits,
                        NameFr = def.DisplayName + " — tenue " + tierFr,
                        NameEn = def.DisplayName + " — " + tierEn + " outfit",
                        DescFr = skin == 0
                            ? "Tenue de départ, offerte avec le héros."
                            : "Tenue cosmétique " + tierFr.ToLowerInvariant()
                              + " pour " + def.DisplayName + ". Incluse dans Club ELARUSH / À vie.",
                        DescEn = skin == 0
                            ? "Starter outfit, included with the hero."
                            : tierEn + " cosmetic outfit for " + def.DisplayName
                              + ". Included in ELARUSH Club / Lifetime.",
                        BenefitsFr = new[] { "Cosmétique, aucun avantage de gameplay",
                            "Aussi gagnable avec des étoiles de jeu" },
                        BenefitsEn = new[] { "Cosmetic, no gameplay advantage",
                            "Also earnable with in-game stars" },
                        PriceStars = price, PriceGifts = -1, PriceEurCents = 0,
                        PriceLabelFr = price <= 0 ? "Incluse" : price + " ★",
                        PriceLabelEn = price <= 0 ? "Included" : price + " ★",
                        Status = owned ? ShopCardStatus.Owned : ShopCardStatus.Available,
                        Affordable = owned || Stars >= price,
                    });
                }
            }

            // 3) Bonus + accessoires (définitions MetaConfig)
            foreach (ShopCardDefinition def in MetaConfig.BonusCards)
            {
                bool accessory = def.MaxLevel <= 1;
                bool owned = accessory
                    && PlayerPrefs.GetInt("pnd_item_owned_" + def.Id, 0) == 1;
                cards.Add(new ShopCard
                {
                    Id = def.Id, Category = ShopCategory.Bonuses,
                    NameFr = def.NameFr, NameEn = def.NameEn,
                    DescFr = def.DescFr, DescEn = def.DescEn,
                    BenefitsFr = def.BenefitsFr, BenefitsEn = def.BenefitsEn,
                    PriceStars = def.BaseStarPrice, PriceGifts = -1, PriceEurCents = 0,
                    PriceLabelFr = accessory ? def.BaseStarPrice + " ★"
                        : "dès " + def.BaseStarPrice + " ★ / niveau",
                    PriceLabelEn = accessory ? def.BaseStarPrice + " ★"
                        : "from " + def.BaseStarPrice + " ★ / level",
                    Status = owned ? ShopCardStatus.Owned : ShopCardStatus.Available,
                    Affordable = owned || Stars >= def.BaseStarPrice,
                });
            }

            // 4) Monnaies : échanges + packs (packs € = TEST)
            foreach (ShopCardDefinition def in MetaConfig.CurrencyCards)
            {
                bool pack = def.PriceEurCents > 0;
                bool owned = def.OneTimeOnly && def.Id == "elarush_starter_pack"
                    && MetaStore.Data.StarterPackOwnedSimulated;
                int costStars = def.CostStars > 0 ? def.CostStars : -1;
                cards.Add(new ShopCard
                {
                    Id = def.Id, Category = ShopCategory.Currencies,
                    NameFr = def.NameFr, NameEn = def.NameEn,
                    DescFr = def.DescFr, DescEn = def.DescEn,
                    BenefitsFr = def.BenefitsFr, BenefitsEn = def.BenefitsEn,
                    PriceStars = costStars,
                    PriceGifts = def.CostGifts > 0 ? def.CostGifts : -1,
                    PriceEurCents = def.PriceEurCents,
                    PriceLabelFr = pack ? EurLabel(def.PriceEurCents, true) + " (TEST)"
                        : def.NameFr,
                    PriceLabelEn = pack ? EurLabel(def.PriceEurCents, false) + " (TEST)"
                        : def.NameEn,
                    Status = owned ? ShopCardStatus.Owned : ShopCardStatus.Available,
                    IsTestSimulation = pack,
                    Affordable = owned || pack
                        || (def.CostStars <= 0 || Stars >= def.CostStars)
                        && (def.CostGifts <= 0 || Gifts >= def.CostGifts),
                });
            }

            // 5) Véhicules / pouvoirs : traîneaux (pouvoirs héros sur
            // les cartes héros ; bonus de pouvoir en catégorie Bonus)
            foreach (SledDefinition sled in MetaConfig.Sleds)
            {
                bool owned = MetaLogic.OwnsSled(MetaStore.Data, sled.Id);
                cards.Add(new ShopCard
                {
                    Id = sled.Id, Category = ShopCategory.VehiclesPowers,
                    NameFr = sled.NameFr, NameEn = sled.NameEn,
                    DescFr = "Traîneau " + sled.RarityFr.ToLowerInvariant()
                        + ". " + sled.UnlockHintFr + ".",
                    DescEn = sled.RarityEn + " sled. " + sled.UnlockHintEn + ".",
                    BenefitsFr = new[] { "Cosmétique, aucun avantage de gameplay",
                        "Déblocable en jouant (" + sled.StarPrice + " ★)" },
                    BenefitsEn = new[] { "Cosmetic, no gameplay advantage",
                        "Unlockable by playing (" + sled.StarPrice + " ★)" },
                    PriceStars = sled.StarPrice, PriceGifts = -1,
                    PriceEurCents = sled.PriceUsdCents,
                    PriceLabelFr = sled.StarPrice <= 0 ? "Offert"
                        : sled.StarPrice + " ★"
                          + (sled.PriceUsdCents > 0
                              ? " ou " + EurLabel(sled.PriceUsdCents, true) + " (TEST)" : ""),
                    PriceLabelEn = sled.StarPrice <= 0 ? "Free"
                        : sled.StarPrice + " ★"
                          + (sled.PriceUsdCents > 0
                              ? " or " + EurLabel(sled.PriceUsdCents, false) + " (TEST)" : ""),
                    Status = owned ? ShopCardStatus.Owned : ShopCardStatus.Available,
                    IsTestSimulation = sled.PriceUsdCents > 0,
                    Affordable = owned || Stars >= sled.StarPrice,
                });
            }

            // 6) Audio / radio
            foreach (RadioStation station in RadioCatalog.Stations)
            {
                bool ownedStation = d.OwnedRadioStations.Contains(station.Id);
                bool unlocked = RadioCatalog.IsUnlocked(
                    station.Access, ownedStation, clubLike);
                bool locked = !unlocked;
                cards.Add(new ShopCard
                {
                    Id = "radio_" + station.Id, Category = ShopCategory.AudioRadio,
                    NameFr = station.NameFr, NameEn = station.NameEn,
                    DescFr = station.StyleFr + " · " + station.CircuitHintFr,
                    DescEn = station.StyleEn + " · " + station.CircuitHintEn,
                    BenefitsFr = station.Access == RadioAccess.Free
                        ? new[] { "Station gratuite pour tous" }
                        : new[] { "Incluse dans Club ELARUSH / À vie",
                                  "Aperçu gratuit unique de 12 s" },
                    BenefitsEn = station.Access == RadioAccess.Free
                        ? new[] { "Free station for everyone" }
                        : new[] { "Included in ELARUSH Club / Lifetime",
                                  "One free 12s preview" },
                    PriceStars = -1, PriceGifts = -1,
                    PriceEurCents = station.PriceCents,
                    PriceLabelFr = station.PriceCents <= 0 ? "Gratuit"
                        : EurLabel(station.PriceCents, true) + " (TEST)",
                    PriceLabelEn = station.PriceCents <= 0 ? "Free"
                        : EurLabel(station.PriceCents, false) + " (TEST)",
                    Status = unlocked ? ShopCardStatus.Owned : ShopCardStatus.Locked,
                    LockReasonFr = locked
                        ? "Station premium : Club ELARUSH, À vie ou achat unitaire (TEST)."
                        : null,
                    LockReasonEn = locked
                        ? "Premium station: ELARUSH Club, Lifetime or one-time purchase (TEST)."
                        : null,
                    IsTestSimulation = station.PriceCents > 0,
                    Affordable = unlocked,
                });
            }

            // 7) Club Premium : les 3 offres V4 + suppression des pubs
            foreach (SubscriptionPlan plan in SubscriptionCatalog.Offers)
            {
                bool active = PremiumAccess.Entitlements.IsPremium
                    && PremiumAccess.Plan == plan.Id;
                bool coveredByLifetime = PremiumAccess.IsLifetime
                    && plan.Id != SubscriptionPlanId.PremiumLifetime;
                cards.Add(new ShopCard
                {
                    Id = plan.ProductId, Category = ShopCategory.PremiumClub,
                    NameFr = plan.DisplayNameFr, NameEn = plan.DisplayNameEn,
                    DescFr = plan.TaglineFr + " " + plan.RenewalFr + " " + plan.CancellationFr,
                    DescEn = plan.TaglineEn + " " + plan.RenewalEn + " " + plan.CancellationEn,
                    BenefitsFr = SubscriptionCatalog.PerksFr(plan.Id),
                    BenefitsEn = SubscriptionCatalog.PerksEn(plan.Id),
                    PriceStars = -1, PriceGifts = -1,
                    PriceEurCents = plan.PriceEurCents,
                    PriceLabelFr = plan.PriceLabelFr + " (TEST)",
                    PriceLabelEn = plan.PriceLabelEn + " (TEST)",
                    Status = active || coveredByLifetime
                        ? ShopCardStatus.Owned
                        : ShopCardStatus.Available,
                    LockReasonFr = coveredByLifetime
                        ? "Déjà couvert par ELARUSH à vie (définitif)." : null,
                    LockReasonEn = coveredByLifetime
                        ? "Already covered by ELARUSH Lifetime (permanent)." : null,
                    IsTestSimulation = true, // billing store non branché
                    Affordable = false,      // jamais "payable" en monnaie de jeu
                });
            }
            MetaProduct removeAds = MetaConfig.Product("elarush_remove_ads");
            if (removeAds != null)
            {
                bool ownedAds = MetaStore.Data.AdsRemovedSimulated
                    || PremiumAccess.Entitlements.AdsDisabled;
                cards.Add(new ShopCard
                {
                    Id = removeAds.Id, Category = ShopCategory.PremiumClub,
                    NameFr = removeAds.NameFr, NameEn = removeAds.NameEn,
                    DescFr = removeAds.DescFr, DescEn = removeAds.DescEn,
                    BenefitsFr = new[] { "Achat unique définitif",
                        "Pub récompensée volontaire +25 conservée" },
                    BenefitsEn = new[] { "One-time permanent purchase",
                        "Voluntary +25 rewarded ad kept" },
                    PriceStars = -1, PriceGifts = -1,
                    PriceEurCents = removeAds.PriceEurCents,
                    PriceLabelFr = removeAds.PriceLabel(true) + " (TEST)",
                    PriceLabelEn = removeAds.PriceLabel(false) + " (TEST)",
                    Status = ownedAds ? ShopCardStatus.Owned : ShopCardStatus.Available,
                    IsTestSimulation = true,
                    Affordable = false,
                });
            }
            return cards;
        }

        public List<ShopCard> ShopCards(ShopCategory category)
        {
            var list = new List<ShopCard>();
            foreach (ShopCard card in BuildShopCards())
                if (card.Category == category) list.Add(card);
            return list;
        }

        // ---------------- Solde insuffisant (prioritaire) ----------------
        private InsufficientFundsOffer _pendingOffer;
        private bool _pendingAffordableNotified;

        /// <summary>Émis quand le solde devient suffisant pour la
        /// sélection préservée : l'UI rouvre l'article pour confirmation.
        /// Aucun achat n'est effectué par cet événement.</summary>
        public event Action<InsufficientFundsOffer> OnPendingPurchaseAffordable;

        public InsufficientFundsOffer PendingOffer { get { return _pendingOffer; } }

        /// <summary>
        /// Construit la fenêtre solde insuffisant pour une carte étoiles
        /// non payable et PRÉSERVE la sélection. Options ordonnées :
        /// cadeaux, échange, pub volontaire, packs, Frost Club,
        /// Season Pass, Lifetime, gain gratuit, retour.
        /// </summary>
        public InsufficientFundsOffer BeginInsufficientFunds(ShopCard card)
        {
            if (card == null || card.PriceStars <= 0) return null;
            // Héros MYTHIQUE : pas de fenêtre solde insuffisant étoiles
            // (pub/échange/packs ne le débloquent pas) — l'UI affiche
            // l'écran abonnement requis. Aucune sélection préservée
            // payable ne doit être créée pour Elaphe/Arsalan.
            if (card.Id == "hero_elaphe" || card.Id == "hero_arsalan")
                return null;
            int missing = Mathf.Max(0, card.PriceStars - Stars);
            var options = new List<InsufficientFundsOption>();
            if (card.PriceGifts > 0 && Gifts >= card.PriceGifts)
                options.Add(InsufficientFundsOption.PayWithGifts);
            if (Gifts * 4 >= missing && missing > 0)
                options.Add(InsufficientFundsOption.ExchangeGifts);
            options.Add(InsufficientFundsOption.RewardedAd);
            options.Add(InsufficientFundsOption.CurrencyPack);
            if (!PremiumAccess.IsLifetime)
            {
                options.Add(InsufficientFundsOption.FrostClub);
                options.Add(InsufficientFundsOption.SeasonPass);
                options.Add(InsufficientFundsOption.Lifetime);
            }
            options.Add(InsufficientFundsOption.EarnFree);
            options.Add(InsufficientFundsOption.Back);
            _pendingAffordableNotified = false;
            _pendingOffer = new InsufficientFundsOffer
            {
                Card = card,
                PriceStars = card.PriceStars,
                BalanceStars = Stars,
                MissingStars = missing,
                BalanceGifts = Gifts,
                Progress01 = card.PriceStars > 0
                    ? Mathf.Clamp01((float)Stars / card.PriceStars) : 1f,
                Options = options.ToArray(),
                SummaryFr = card.NameFr + " : " + card.PriceStars + " ★ · solde "
                    + Stars + " ★ · il manque " + missing + " ★ (cadeaux : "
                    + Gifts + " ◆).",
                SummaryEn = card.NameEn + ": " + card.PriceStars + " ★ · balance "
                    + Stars + " ★ · missing " + missing + " ★ (gifts: "
                    + Gifts + " ◆).",
            };
            return _pendingOffer;
        }

        /// <summary>À appeler après tout crédit (pack, pub, mission,
        /// échange) : met à jour l'offre et signale le retour automatique
        /// sur la sélection dès qu'elle devient payable. N'achète rien.</summary>
        public void RefreshPendingOffer()
        {
            if (_pendingOffer == null) return;
            _pendingOffer.BalanceStars = Stars;
            _pendingOffer.BalanceGifts = Gifts;
            _pendingOffer.MissingStars =
                Mathf.Max(0, _pendingOffer.PriceStars - Stars);
            _pendingOffer.Progress01 = _pendingOffer.PriceStars > 0
                ? Mathf.Clamp01((float)Stars / _pendingOffer.PriceStars) : 1f;
            if (_pendingOffer.MissingStars > 0) _pendingAffordableNotified = false;
            if (_pendingOffer.MissingStars <= 0 && !_pendingAffordableNotified)
            {
                _pendingAffordableNotified = true;
                InsufficientFundsOffer offer = _pendingOffer;
                Action<InsufficientFundsOffer> handler = OnPendingPurchaseAffordable;
                if (handler != null) handler(offer);
            }
        }

        /// <summary>
        /// Confirme l'achat de la sélection préservée via l'exécuteur de
        /// l'UI (TryBuySkin, déblocage héros…). Refuse sans confirmation
        /// explicite ou si le solde est toujours insuffisant : aucun
        /// achat automatique, aucun débit partiel.
        /// </summary>
        public bool ConfirmPendingPurchase(bool userConfirmed, Func<bool> executor)
        {
            if (_pendingOffer == null || executor == null) return false;
            if (!userConfirmed) return false;
            if (Stars < _pendingOffer.PriceStars) return false;
            bool ok = executor();
            if (ok) { _pendingOffer = null; _pendingAffordableNotified = false; }
            return ok;
        }

        public void CancelPendingOffer() { _pendingOffer = null; _pendingAffordableNotified = false; }
    }
}
