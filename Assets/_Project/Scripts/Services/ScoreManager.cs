using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Score d'une course : distance 1 pt/m, cadeau 50, étoile 25, frôlement 10,
    /// le tout multiplié par le combo (x1..x5) et le power-up x2 éventuel.
    /// Aucune allocation : à appeler chaque frame pour AddDistance sans souci.
    /// </summary>
    public class ScoreManager
    {
        private static ScoreManager _instance;
        public static ScoreManager Instance
        {
            get { return _instance ?? (_instance = new ScoreManager()); }
        }

        public const int GiftPoints = 50;
        public const int StarPoints = 25;
        public const int NearMissPoints = 10;
        public const int MaxMultiplier = 5;

        private float _scoreFloat;

        public int Score { get { return Mathf.FloorToInt(_scoreFloat); } }
        public float Distance { get; private set; }
        public int Gifts { get; private set; }
        public int Stars { get; private set; }
        public int NearMisses { get; private set; }

        /// <summary>Frôlements consécutifs sans crash.</summary>
        public int Combo { get; private set; }

        /// <summary>Multiplicateur combo x1..x5 (+1 tous les 2 frôlements consécutifs).</summary>
        public int Multiplier { get { return Mathf.Min(MaxMultiplier, 1 + Combo / 2); } }

        public bool ScoreX2Active { get; private set; }

        /// <summary>Multiplicateur total appliqué aux gains (combo × power-up).</summary>
        public int EffectiveMultiplier { get { return Multiplier * (ScoreX2Active ? 2 : 1); } }

        public void Reset()
        {
            _scoreFloat = 0f;
            Distance = 0f;
            Gifts = 0;
            Stars = 0;
            NearMisses = 0;
            Combo = 0;
            ScoreX2Active = false;
        }

        /// <summary>Ajoute la distance parcourue depuis la dernière frame (en mètres).</summary>
        public void AddDistance(float meters)
        {
            if (meters <= 0f) return;
            Distance += meters;
            _scoreFloat += meters * EffectiveMultiplier;
        }

        public void AddGift()
        {
            Gifts++;
            _scoreFloat += GiftPoints * EffectiveMultiplier;
        }

        public void AddStar()
        {
            Stars++;
            _scoreFloat += StarPoints * EffectiveMultiplier;
        }

        /// <summary>Frôlement : points au multiplicateur courant, puis le combo monte.</summary>
        public void AddNearMiss()
        {
            NearMisses++;
            _scoreFloat += NearMissPoints * EffectiveMultiplier;
            Combo++;
        }

        /// <summary>À appeler sur crash / bouclier brisé : le combo retombe à x1.</summary>
        public void ResetCombo()
        {
            Combo = 0;
        }

        public void SetScoreX2(bool active)
        {
            ScoreX2Active = active;
        }
    }
}
