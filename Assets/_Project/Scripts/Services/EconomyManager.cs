using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Monnaies (étoiles/cadeaux) et skins. Source de vérité : SaveManager.Data,
    /// chaque changement est persisté immédiatement et notifié via OnBalanceChanged.
    /// </summary>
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

        public void AddStars(int amount)
        {
            if (amount <= 0) return;
            SaveManager.Data.Stars += amount;
            SaveManager.Save();
            NotifyBalance();
        }

        public void AddGifts(int amount)
        {
            if (amount <= 0) return;
            SaveManager.Data.Gifts += amount;
            SaveManager.Save();
            NotifyBalance();
        }

        /// <summary>Dépense des étoiles si le solde suffit. Retourne false sans rien changer sinon.</summary>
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

        public bool CanAfford(int starCost)
        {
            return SaveManager.Data.Stars >= starCost;
        }

        private void NotifyBalance()
        {
            Action<int, int> handler = OnBalanceChanged;
            if (handler != null) handler(Stars, Gifts);
        }

        // ---------------- Skins ----------------

        /// <summary>Prix du skin en étoiles, -1 si l'index est invalide.
        /// Skin 0 toujours gratuit ; surcharge OWNER prioritaire.</summary>
        public static int GetSkinPrice(int skinIndex)
        {
            return GetSkinPrice(null, skinIndex);
        }

        /// <summary>Prix du skin par clé héros UI ("santa" = grille
        /// légendaire 600/1 500, sauf surcharge OWNER explicite).</summary>
        public static int GetSkinPrice(string heroKey, int skinIndex)
        {
            int[] table = heroKey == "santa" ? SantaSkinPrices : SkinPrices;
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

        /// <summary>Possession par CharacterId (5 héros, Santa inclus).
        /// Santa : clé "4:<skin>" + possession historique PlayerPrefs
        /// boutique (pnd_item_owned_/pnd_skin_) reconnue pour ne jamais
        /// faire repayer une tenue déjà achetée via l'UI.</summary>
        public bool IsSkinOwned(CharacterId hero, int skinIndex)
        {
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
            if (!SpendStars(price)) return false;
            SaveManager.Data.OwnedSkins.Add(SkinKey(hero, skinIndex));
            SaveManager.Data.EquippedSkins[(int)hero] = skinIndex;
            SaveManager.Save();
            Debug.Log("[EconomyManager] Skin acheté : héros " + hero + ", skin " + skinIndex + " (" + price + " étoiles).");
            return true;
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
            int price = GetSkinPrice(
                hero == CharacterId.Santa ? "santa" : null, skinIndex);
            if (price < 0 || IsSkinOwned(hero, skinIndex)) return false;
            if (!SpendStars(price)) return false;
            SaveManager.Data.OwnedSkins.Add(
                ((int)hero).ToString() + ":" + skinIndex.ToString());
            EquipSkin(hero, skinIndex);
            SaveManager.Save();
            Debug.Log("[EconomyManager] Skin acheté : héros " + hero + ", skin " + skinIndex + " (" + price + " étoiles).");
            return true;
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
            if (GetSkinPrice(hero == CharacterId.Santa ? "santa" : null,
                    skinIndex) < 0 || !IsSkinOwned(hero, skinIndex))
                return false;
            if (hero == CharacterId.Santa)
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
            int skin;
            if (hero == CharacterId.Santa)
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
    }
}
