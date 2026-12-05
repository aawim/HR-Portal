using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;


using HRM.Models;
using HRM.Enum;


namespace HRM.Services
{

    public class PortalContext
    {
        public event Action? OnChange;

        public bool IsAdminPortal { get; private set; }
        public bool IsDeveloperPortal { get; private set; }
        public bool IsAuditPortal { get; private set; }
        public bool IsSuperAdminPortal { get; private set; }

        public bool CanAccessAdminPortal { get; private set; }
        public bool CanAccessDeveloperPortal { get; private set; }
        public bool CanAccessAuditPortal { get; private set; }
        public bool CanAccessSuperAdminPortal { get; private set; }

        public int? CurrentOrganisationId { get; private set; }

        public string OrganisationName { get; private set; } = "";

        public TransactionContext CurrentContext { get; private set; }
                = TransactionContext.Online;


        public void Initialize(
            int? organisationId,
            string organisationName,
            bool canAccessAdminPortal,
            bool canAccessDeveloperPortal = false,
            bool canAccessAuditPortal = false,
            bool canAccessSuperAdminPortal = false)
        {
            var nextIsAdmin = canAccessAdminPortal && IsAdminPortal;
            var nextIsDev = canAccessDeveloperPortal && IsDeveloperPortal;
            var nextIsAudit = canAccessAuditPortal && IsAuditPortal;
            var nextIsSuper = canAccessSuperAdminPortal && IsSuperAdminPortal;

            var changed =
                CurrentOrganisationId != organisationId ||
                !string.Equals(OrganisationName, organisationName, StringComparison.Ordinal) ||
                CanAccessAdminPortal != canAccessAdminPortal ||
                CanAccessDeveloperPortal != canAccessDeveloperPortal ||
                CanAccessAuditPortal != canAccessAuditPortal ||
                CanAccessSuperAdminPortal != canAccessSuperAdminPortal ||
                IsAdminPortal != nextIsAdmin ||
                IsDeveloperPortal != nextIsDev ||
                IsAuditPortal != nextIsAudit ||
                IsSuperAdminPortal != nextIsSuper;

            CurrentOrganisationId = organisationId;
            OrganisationName = organisationName;
            CanAccessAdminPortal = canAccessAdminPortal;
            CanAccessDeveloperPortal = canAccessDeveloperPortal;
            CanAccessAuditPortal = canAccessAuditPortal;
            CanAccessSuperAdminPortal = canAccessSuperAdminPortal;

            IsAdminPortal = nextIsAdmin;
            IsDeveloperPortal = nextIsDev;
            IsAuditPortal = nextIsAudit;
            IsSuperAdminPortal = nextIsSuper;

            var nextContext = GetDefaultContext();
            if (CurrentContext != nextContext)
            {
                CurrentContext = nextContext;
                changed = true;
            }

            if (changed) OnChange?.Invoke();
        }

        private TransactionContext GetDefaultContext()
        {
            if (IsSuperAdminPortal) return TransactionContext.SuperAdmin;
            if (IsAdminPortal) return TransactionContext.Admin;
            if (IsDeveloperPortal) return TransactionContext.Developer;
            if (IsAuditPortal) return TransactionContext.Audit;
            return TransactionContext.Online;
        }

        public void SwitchToAdmin()
        {
            if (!CanAccessAdminPortal)
                return;
            if (IsAdminPortal && !IsDeveloperPortal && !IsAuditPortal && !IsSuperAdminPortal && CurrentContext == TransactionContext.Admin)
                return;

            IsAdminPortal = true;
            IsDeveloperPortal = false;
            IsAuditPortal = false;
            IsSuperAdminPortal = false;
            CurrentContext = TransactionContext.Admin;
            OnChange?.Invoke();
        }

        public void SwitchToEmployee()
        {
            if (!IsAdminPortal && !IsDeveloperPortal && !IsAuditPortal && !IsSuperAdminPortal && CurrentContext == TransactionContext.Online)
                return;

            IsAdminPortal = false;
            IsDeveloperPortal = false;
            IsAuditPortal = false;
            IsSuperAdminPortal = false;
            CurrentContext = TransactionContext.Online;
            OnChange?.Invoke();
        }

        public void SwitchToDeveloper()
        {
            if (!CanAccessDeveloperPortal)
                return;
            if (!IsAdminPortal && IsDeveloperPortal && !IsAuditPortal && !IsSuperAdminPortal && CurrentContext == TransactionContext.Developer)
                return;

            IsAdminPortal = false;
            IsDeveloperPortal = true;
            IsAuditPortal = false;
            IsSuperAdminPortal = false;
            CurrentContext = TransactionContext.Developer;
            OnChange?.Invoke();
        }

        public void SwitchToAudit()
        {
            if (!CanAccessAuditPortal)
                return;
            if (!IsAdminPortal && !IsDeveloperPortal && IsAuditPortal && !IsSuperAdminPortal && CurrentContext == TransactionContext.Audit)
                return;

            IsAdminPortal = false;
            IsDeveloperPortal = false;
            IsAuditPortal = true;
            IsSuperAdminPortal = false;
            CurrentContext = TransactionContext.Audit;
            OnChange?.Invoke();
        }

        public void SwitchToSuperAdmin()
        {
            if (!CanAccessSuperAdminPortal)
                return;
            if (!IsAdminPortal && !IsDeveloperPortal && !IsAuditPortal && IsSuperAdminPortal && CurrentContext == TransactionContext.SuperAdmin)
                return;

            IsAdminPortal = false;
            IsDeveloperPortal = false;
            IsAuditPortal = false;
            IsSuperAdminPortal = true;
            CurrentContext = TransactionContext.SuperAdmin;
            OnChange?.Invoke();
        }

        public void SwitchToContext(TransactionContext context)
        {
            switch (context)
            {
                case TransactionContext.SuperAdmin:
                    SwitchToSuperAdmin();
                    break;
                case TransactionContext.Admin:
                    SwitchToAdmin();
                    break;
                case TransactionContext.Developer:
                    SwitchToDeveloper();
                    break;
                case TransactionContext.Audit:
                    SwitchToAudit();
                    break;
                case TransactionContext.Online:
                default:
                    SwitchToEmployee();
                    break;
            }
        }
    }


    //public class PortalContext
    //{
    //    private readonly AuthenticationStateProvider _authStateProvider;
    //    private readonly IDbContextFactory<HrmTeContext> _dbContextFactory;

    //    // Properties
    //    public bool IsAdminPortal { get; private set; }
    //    public bool CanAccessAdminPortal { get; private set; }
    //    public int CurrentOrganisationId { get; private set; }

    //    // Event to notify the UI when state changes
    //    public event Action? OnChange;

    //    // Inject Auth State and DB Factory
    //    public PortalContext(AuthenticationStateProvider authStateProvider, IDbContextFactory<HrmTeContext> dbContextFactory)
    //    {
    //        _authStateProvider = authStateProvider;
    //        _dbContextFactory = dbContextFactory;
    //    }



    //    // Call this method when your MainLayout loads
    //    public async Task InitializeSessionAsync(User user)
    //    {
    //        // Extract the Internal User ID we attached during OnTokenValidated

    //            using var db = _dbContextFactory.CreateDbContext();

    //            var userOrgId = await db.Users
    //                .Where(u => u.UserId == user.UserId)
    //                .Select(u => u.UserOrganisationId)
    //                .FirstOrDefaultAsync();

    //            bool isAdmin = await db.UserRoles
    //                .Include(ur => ur.Role)
    //                .AnyAsync(ur => ur.UserId == user.UserId
    //                             && ur.UserOrganisationId == userOrgId
    //                             && ur.Role.RoleKey == "SYS_ADMIN"
    //                             && ur.IsActive);

    //            CurrentOrganisationId = (int)userOrgId;
    //            CanAccessAdminPortal = isAdmin;
    //            IsAdminPortal = false;

    //            NotifyStateChanged();
    //        }


    //    public void TogglePortal()
    //    {
    //        if (CanAccessAdminPortal)
    //        {
    //            IsAdminPortal = !IsAdminPortal;
    //            NotifyStateChanged();
    //        }
    //    }

    //    private void NotifyStateChanged() => OnChange?.Invoke();
    //}
}
