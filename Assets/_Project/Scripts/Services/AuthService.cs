using System;
using System.Collections.Generic;

namespace PereNoelDash
{
    // =====================================================================
    // COMPTES / UTILISATEURS FROST RUN — abstraction + simulation locale.
    //
    // TRANSPARENCE (voir docs/OWNER_ADMIN.md) :
    //  - Il n'y a NI backend, NI authentification réelle (pas de compte
    //    Google/Apple/email branché, pas de serveur d'identité).
    //  - LocalSimulatedAuthService fournit un modèle de données prêt
    //    backend + des utilisateurs SIMULÉS étiquetés TEST pour travailler
    //    le dashboard OWNER. Suspendre / changer un rôle ici n'affecte
    //    AUCUN joueur réel : il n'y en a pas encore.
    //  - Le seul compte réel est le joueur local de cet appareil
    //    (miroir de SaveManager, alimenté par le dashboard).
    //  - Production : fournisseur d'identité (Firebase Auth / Play Games /
    //    Sign in with Apple), jetons vérifiés côté serveur, rôles et
    //    suspensions appliqués par le backend — jamais par le client.
    //
    // Sans dépendance UnityEngine : testé hors Unity (tools/logic-tests).
    // =====================================================================

    public enum UserRole { Player = 0, Premium = 1, Moderator = 2, Admin = 3, Owner = 4 }
    public enum AccountStatus { Active = 0, Suspended = 1, Banned = 2 }

    /// <summary>
    /// Modèle utilisateur prêt backend. Tous les champs sont simples
    /// (JsonUtility-safe) ; en production, le serveur en est la source de
    /// vérité et le client n'en reçoit qu'une vue autorisée.
    /// </summary>
    [Serializable]
    public class UserAccount
    {
        public string Id = "";              // futur uid backend ; "test-..." en simulation
        public string DisplayName = "";
        public string Email = "";           // jamais affiché en clair hors dashboard OWNER
        public string Country = "";
        public int Role;                    // (int)UserRole
        public int Status;                  // (int)AccountStatus
        public bool IsSimulated;            // true = utilisateur fictif TEST
        public bool IsLocalPlayer;          // true = joueur réel de cet appareil
        public long CreatedUtcTicks;
        public long LastSeenUtcTicks;
        // Progression / stats
        public int Level = 1;
        public int BestScore;
        public float BestDistance;
        public int TotalRuns;
        public float TotalDistance;
        public int Stars;
        public int Gifts;
        public List<string> UnlockedCharacters = new List<string>();
        public List<string> OwnedSkins = new List<string>();
        // Monétisation (vue synthétique ; détail dans SubscriptionService)
        public int SubscriptionPlanId;      // (int)SubscriptionPlanId
        public int SubscriptionStatusId;      // (int)SubscriptionStatus
        public int PurchaseCount;
        public int TotalSpentCents;         // simulé tant qu'aucun store n'est branché
        public string SuspensionReason = "";

        public UserRole RoleEnum { get { return (UserRole)Role; } }
        public AccountStatus StatusEnum { get { return (AccountStatus)Status; } }
        public bool IsPremium
        {
            get
            {
                SubscriptionStatus s = (SubscriptionStatus)SubscriptionStatusId;
                return s == SubscriptionStatus.Trial || s == SubscriptionStatus.Active
                    || s == SubscriptionStatus.Cancelled || s == SubscriptionStatus.GracePeriod;
            }
        }
    }

    /// <summary>
    /// Authentification et annuaire utilisateurs.
    /// Implémentation actuelle : locale simulée. Implémentation future :
    /// backend (voir docs/OWNER_ADMIN.md, section « Ce qui exige un serveur »).
    /// </summary>
    public interface IAuthService
    {
        bool IsSimulation { get; }
        UserAccount CurrentUser { get; }
        IReadOnlyList<UserAccount> Users { get; }
        List<UserAccount> Search(string query);
        UserAccount GetById(string id);
        bool SetStatus(string id, AccountStatus status, string reason);
        bool SetRole(string id, UserRole role);
        event Action OnUsersChanged;
    }

    /// <summary>
    /// Annuaire local : joueur réel de l'appareil (miroir, lecture seule
    /// côté identité) + utilisateurs simulés TEST persistés localement.
    /// Les mutations (suspension, rôle) ne touchent que ces données
    /// locales ; elles servent à valider l'UX du dashboard avant backend.
    /// </summary>
    public class LocalSimulatedAuthService : IAuthService
    {
        private readonly List<UserAccount> _users;
        private readonly Action<List<UserAccount>> _onPersist;

        public event Action OnUsersChanged;

        // V4 (agent 6) : seedTestUsersIfEmpty doit être FALSE en
        // STAGING/PRODUCTION (l'intégrateur passe
        // EnvironmentConfig.AllowsTestGrants) : un build store ne doit
        // jamais semer ni afficher d'utilisateurs fictifs. Le défaut
        // true préserve le comportement DEV existant.
        public LocalSimulatedAuthService(List<UserAccount> restoredSimulatedUsers,
            Action<List<UserAccount>> onPersist = null,
            bool seedTestUsersIfEmpty = true)
        {
            _users = new List<UserAccount>();
            if (restoredSimulatedUsers != null && restoredSimulatedUsers.Count > 0)
                _users.AddRange(restoredSimulatedUsers);
            else if (seedTestUsersIfEmpty)
                _users.AddRange(SeedTestUsers());
            _onPersist = onPersist;
        }

        /// <summary>Retire tous les utilisateurs simulés (bascule
        /// production, nettoyage avant soumission store). Le joueur
        /// local réel n'est pas touché.</summary>
        public int PurgeSimulatedUsers()
        {
            int removed = _users.Count;
            if (removed == 0) return 0;
            _users.Clear();
            Commit();
            return removed;
        }

        public bool IsSimulation { get { return true; } }

        /// <summary>Joueur local (réel, cet appareil). Injecté/mis à jour par le dashboard.</summary>
        public UserAccount LocalPlayer { get; private set; }
        public UserAccount CurrentUser { get { return LocalPlayer; } }

        public IReadOnlyList<UserAccount> Users
        {
            get
            {
                List<UserAccount> all = new List<UserAccount>();
                if (LocalPlayer != null) all.Add(LocalPlayer);
                all.AddRange(_users);
                return all;
            }
        }

        /// <summary>Utilisateurs simulés persistables (hors joueur local, reconstruit depuis la sauvegarde).</summary>
        public List<UserAccount> SimulatedUsers { get { return new List<UserAccount>(_users); } }

        public void SetLocalPlayer(UserAccount localPlayer)
        {
            LocalPlayer = localPlayer;
            Notify();
        }

        public List<UserAccount> Search(string query)
        {
            List<UserAccount> result = new List<UserAccount>();
            string q = (query ?? "").Trim().ToLowerInvariant();
            foreach (UserAccount u in Users)
            {
                if (q.Length == 0
                    || (u.DisplayName ?? "").ToLowerInvariant().Contains(q)
                    || (u.Email ?? "").ToLowerInvariant().Contains(q)
                    || (u.Id ?? "").ToLowerInvariant().Contains(q)
                    || (u.Country ?? "").ToLowerInvariant().Contains(q))
                    result.Add(u);
            }
            return result;
        }

        public UserAccount GetById(string id)
        {
            foreach (UserAccount u in Users) if (u.Id == id) return u;
            return null;
        }

        public bool SetStatus(string id, AccountStatus status, string reason)
        {
            UserAccount u = GetById(id);
            if (u == null || u.IsLocalPlayer) return false; // on ne suspend pas le joueur local depuis son propre appareil
            if (u.RoleEnum == UserRole.Owner) return false; // le OWNER n'est jamais suspendable
            u.Status = (int)status;
            u.SuspensionReason = status == AccountStatus.Active ? "" : (reason ?? "");
            Commit();
            return true;
        }

        public bool SetRole(string id, UserRole role)
        {
            UserAccount u = GetById(id);
            if (u == null || u.IsLocalPlayer) return false;
            if (u.RoleEnum == UserRole.Owner) return false; // rôle OWNER non rétrogradable ici
            if (role == UserRole.Owner) return false;       // OWNER ne s'attribue pas depuis le dashboard local
            u.Role = (int)role;
            Commit();
            return true;
        }

        /// <summary>Ajoute un utilisateur simulé TEST (tests dashboard).</summary>
        public UserAccount AddSimulatedUser(string displayName, string country)
        {
            UserAccount u = new UserAccount
            {
                Id = "test-" + Guid.NewGuid().ToString("N").Substring(0, 8),
                DisplayName = string.IsNullOrEmpty(displayName) ? "Joueur TEST" : displayName,
                Email = "test+" + Guid.NewGuid().ToString("N").Substring(0, 6) + "@example.invalid",
                Country = country ?? "",
                Role = (int)UserRole.Player,
                Status = (int)AccountStatus.Active,
                IsSimulated = true,
                CreatedUtcTicks = DateTime.UtcNow.Ticks,
                LastSeenUtcTicks = DateTime.UtcNow.Ticks,
            };
            _users.Add(u);
            Commit();
            return u;
        }

        private void Commit()
        {
            if (_onPersist != null) _onPersist(SimulatedUsers);
            Notify();
        }

        private void Notify()
        {
            Action handler = OnUsersChanged;
            if (handler != null) handler();
        }

        // Utilisateurs fictifs de démonstration — clairement TEST, emails
        // en example.invalid (domaine réservé, jamais de vraies personnes).
        private static List<UserAccount> SeedTestUsers()
        {
            long now = DateTime.UtcNow.Ticks;
            long day = TimeSpan.TicksPerDay;
            return new List<UserAccount>
            {
                new UserAccount { Id = "test-0001", DisplayName = "Léa TEST", Email = "lea.test@example.invalid",
                    Country = "FR", Role = (int)UserRole.Premium, Status = (int)AccountStatus.Active,
                    IsSimulated = true, CreatedUtcTicks = now - 90 * day, LastSeenUtcTicks = now - day,
                    Level = 12, BestScore = 48200, BestDistance = 3150f, TotalRuns = 214, TotalDistance = 412000f,
                    Stars = 1250, Gifts = 860, UnlockedCharacters = new List<string>{"Niko","Zia","Kai"},
                    OwnedSkins = new List<string>{"niko_aurora","zia_neon"},
                    SubscriptionPlanId = (int)SubscriptionPlanId.PremiumMonthly,
                    SubscriptionStatusId = (int)SubscriptionStatus.Active, PurchaseCount = 3, TotalSpentCents = 1497 },
                new UserAccount { Id = "test-0002", DisplayName = "Omar TEST", Email = "omar.test@example.invalid",
                    Country = "MA", Role = (int)UserRole.Player, Status = (int)AccountStatus.Active,
                    IsSimulated = true, CreatedUtcTicks = now - 40 * day, LastSeenUtcTicks = now - 2 * day,
                    Level = 6, BestScore = 19800, BestDistance = 1620f, TotalRuns = 87, TotalDistance = 98000f,
                    Stars = 340, Gifts = 210, UnlockedCharacters = new List<string>{"Niko","Zia"},
                    SubscriptionPlanId = (int)SubscriptionPlanId.None,
                    SubscriptionStatusId = (int)SubscriptionStatus.None },
                new UserAccount { Id = "test-0003", DisplayName = "Sofia TEST", Email = "sofia.test@example.invalid",
                    Country = "ES", Role = (int)UserRole.Moderator, Status = (int)AccountStatus.Active,
                    IsSimulated = true, CreatedUtcTicks = now - 120 * day, LastSeenUtcTicks = now,
                    Level = 18, BestScore = 76400, BestDistance = 4890f, TotalRuns = 402, TotalDistance = 865000f,
                    Stars = 2980, Gifts = 1740, UnlockedCharacters = new List<string>{"Niko","Santa","Zia","Kai","Amira"},
                    OwnedSkins = new List<string>{"niko_iceking","amira_gold"},
                    SubscriptionPlanId = (int)SubscriptionPlanId.PremiumYearly,
                    SubscriptionStatusId = (int)SubscriptionStatus.Cancelled, PurchaseCount = 1, TotalSpentCents = 2999 },
                new UserAccount { Id = "test-0004", DisplayName = "Bot suspect TEST", Email = "bot.test@example.invalid",
                    Country = "??", Role = (int)UserRole.Player, Status = (int)AccountStatus.Suspended,
                    IsSimulated = true, CreatedUtcTicks = now - 5 * day, LastSeenUtcTicks = now - 4 * day,
                    Level = 2, BestScore = 999999, BestDistance = 99999f, TotalRuns = 3, TotalDistance = 300000f,
                    Stars = 99999, Gifts = 99999, UnlockedCharacters = new List<string>{"Niko"},
                    SuspensionReason = "Score impossible — exemple de suspension (TEST).",
                    SubscriptionPlanId = (int)SubscriptionPlanId.None,
                    SubscriptionStatusId = (int)SubscriptionStatus.None },
                new UserAccount { Id = "test-0005", DisplayName = "Yuki TEST", Email = "yuki.test@example.invalid",
                    Country = "JP", Role = (int)UserRole.Premium, Status = (int)AccountStatus.Active,
                    IsSimulated = true, CreatedUtcTicks = now - 15 * day, LastSeenUtcTicks = now - 3 * day,
                    Level = 9, BestScore = 33100, BestDistance = 2280f, TotalRuns = 129, TotalDistance = 201000f,
                    Stars = 720, Gifts = 455, UnlockedCharacters = new List<string>{"Niko","Kai","Amira"},
                    SubscriptionPlanId = (int)SubscriptionPlanId.PremiumMonthly,
                    SubscriptionStatusId = (int)SubscriptionStatus.GracePeriod, PurchaseCount = 2, TotalSpentCents = 998 },
            };
        }
    }
}
