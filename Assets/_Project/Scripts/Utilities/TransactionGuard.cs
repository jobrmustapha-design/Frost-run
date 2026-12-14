using System;
using System.Collections.Generic;

namespace PereNoelDash
{
    // =====================================================================
    // ANTI-DUPLICATION DES TRANSACTIONS (V4, agent 6) — logique pure,
    // sans UnityEngine, testable hors Unity.
    //
    // Problème : un achat store (Play/App Store), une pub récompensée ou
    // une restauration peuvent être livrés PLUSIEURS fois (redémarrage
    // pendant l'achat, callback rejoué, restauration, reprise réseau).
    // Créditer deux fois = économie cassée ; ne jamais créditer = joueur
    // volé. Règle : chaque identifiant de transaction ne peut être
    // "réclamé" qu'une seule fois, et la réclamation est persistée
    // AVANT le crédit (l'appelant sauvegarde la liste, puis crédite ;
    // en cas de crash entre les deux, au pire un crédit manquant
    // récupérable par restauration, jamais un double crédit).
    //
    // Usage type (côté Economy/Subscription, hors périmètre agent 6) :
    //   var guard = new TransactionGuard(SaveManager.Data.ProcessedTx);
    //   if (!guard.TryClaim(receipt.TransactionId)) return; // déjà vu
    //   SaveManager.Data.ProcessedTx = guard.Snapshot();
    //   SaveManager.Save();            // persister la réclamation
    //   Credit(...); SaveManager.Save();
    //
    // Les identifiants sont stockés tels quels (ce sont des IDs de
    // transaction store, pas des secrets) ; ne jamais y mettre de reçu
    // complet, de jeton ou de donnée personnelle.
    // =====================================================================
    public sealed class TransactionGuard
    {
        // Plafond de mémoire : au-delà, on purge les plus anciennes
        // entrées (une transaction très ancienne rejouée serait de toute
        // façon revalidée par le store ; le risque résiduel est documenté
        // dans docs/V4_AGENT6_QA_IOS.md).
        public const int MaxTrackedTransactions = 512;

        private readonly List<string> _order = new List<string>();
        private readonly HashSet<string> _seen = new HashSet<string>();

        public TransactionGuard(IEnumerable<string> restored)
        {
            if (restored == null) return;
            foreach (string id in restored)
            {
                string key = Normalize(id);
                if (key == null || _seen.Contains(key)) continue;
                _seen.Add(key);
                _order.Add(key);
            }
            Trim();
        }

        public int Count { get { return _order.Count; } }

        /// <summary>True si cette transaction a déjà été réclamée.</summary>
        public bool WasProcessed(string transactionId)
        {
            string key = Normalize(transactionId);
            return key != null && _seen.Contains(key);
        }

        /// <summary>
        /// Réclame la transaction. Retourne true la PREMIÈRE fois
        /// (l'appelant peut créditer après persistance), false si déjà
        /// réclamée ou si l'identifiant est vide/invalide (dans ce cas
        /// ne JAMAIS créditer : un achat sans ID n'est pas prouvable).
        /// </summary>
        public bool TryClaim(string transactionId)
        {
            string key = Normalize(transactionId);
            if (key == null) return false;
            if (_seen.Contains(key)) return false;
            _seen.Add(key);
            _order.Add(key);
            Trim();
            return true;
        }

        /// <summary>Liste à persister dans la sauvegarde (copie).</summary>
        public List<string> Snapshot()
        {
            return new List<string>(_order);
        }

        private void Trim()
        {
            while (_order.Count > MaxTrackedTransactions)
            {
                string oldest = _order[0];
                _order.RemoveAt(0);
                _seen.Remove(oldest);
            }
        }

        private static string Normalize(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId)) return null;
            string key = transactionId.Trim();
            // Borne défensive : un "ID" anormalement long est un bug ou
            // une donnée corrompue, pas une transaction.
            if (key.Length == 0 || key.Length > 256) return null;
            return key;
        }
    }
}
