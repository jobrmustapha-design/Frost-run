using System;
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

        /// <summary>Prix en étoiles par index de skin (0 = défaut, gratuit).</summary>
        public static readonly int[] SkinPrices = { 0, 100, 250 };
        public const int SkinCount = 3;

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

        /// <summary>Prix du skin en étoiles, -1 si l'index est invalide.</summary>
        public static int GetSkinPrice(int skinIndex)
        {
            return (skinIndex >= 0 && skinIndex < SkinPrices.Length) ? SkinPrices[skinIndex] : -1;
        }

        private static string SkinKey(HeroId hero, int skinIndex)
        {
            return ((int)hero).ToString() + ":" + skinIndex.ToString();
        }

        public bool IsSkinOwned(HeroId hero, int skinIndex)
        {
            if (skinIndex == 0) return true; // skin par défaut toujours possédé
            return SaveManager.Data.OwnedSkins.Contains(SkinKey(hero, skinIndex));
        }

        /// <summary>Achète le skin (et l'équipe). False si déjà possédé, invalide ou solde insuffisant.</summary>
        public bool TryBuySkin(HeroId hero, int skinIndex)
        {
            int price = GetSkinPrice(skinIndex);
            if (price < 0 || IsSkinOwned(hero, skinIndex)) return false;
            if (!SpendStars(price)) return false;
            SaveManager.Data.OwnedSkins.Add(SkinKey(hero, skinIndex));
            SaveManager.Data.EquippedSkins[(int)hero] = skinIndex;
            SaveManager.Save();
            Debug.Log("[EconomyManager] Skin acheté : héros " + hero + ", skin " + skinIndex + " (" + price + " étoiles).");
            return true;
        }

        public bool EquipSkin(HeroId hero, int skinIndex)
        {
            if (GetSkinPrice(skinIndex) < 0 || !IsSkinOwned(hero, skinIndex)) return false;
            SaveManager.Data.EquippedSkins[(int)hero] = skinIndex;
            SaveManager.Save();
            return true;
        }

        public int EquippedSkin(HeroId hero)
        {
            int skin = SaveManager.Data.EquippedSkins[(int)hero];
            return IsSkinOwned(hero, skin) ? skin : 0;
        }
    }
}
