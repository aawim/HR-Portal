using HRM.DTOs.UserContext;
using HRM.Models;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace HRM.Services
{
    public class UserContextService : IUserContextService
    {
        private readonly IUserContextBuilder _builder;
        private readonly IUserContextCache _cache;
        private readonly IDbContextFactory<HrmTeContext> _dbFactory;
        private readonly AuthenticationStateProvider _authentication;

        public UserContextDto? Current { get; private set; }

        public UserContextService(
            IUserContextBuilder builder,
            IUserContextCache cache,
            IDbContextFactory<HrmTeContext> dbFactory,
            AuthenticationStateProvider authentication)
        {
            _builder = builder;
            _cache = cache;
            _dbFactory = dbFactory;
            _authentication = authentication;
        }
        public async Task<UserContextDto?> GetCurrentAsync()
        {

            Current = null;

            var authState = await _authentication.GetAuthenticationStateAsync();
            var principal = authState.User;

            if (principal.Identity?.IsAuthenticated != true)
                return null;

            var username = principal.FindFirst("idnumber")?.Value;

            if (string.IsNullOrWhiteSpace(username))
                return null;

            var fullName =
                principal.FindFirst("full_name")?.Value ??
                principal.Identity?.Name ??
                username;

            var firstName =
                principal.FindFirst("first_name")?.Value ??
                principal.FindFirst("given_name")?.Value ??
                fullName;

            var middleName =
                principal.FindFirst("middle_name")?.Value;

            var lastName =
                principal.FindFirst("last_name")?.Value ??
                principal.FindFirst("family_name")?.Value ??
                string.Empty;

            var email = principal.FindFirst("email")?.Value;
            var mobile = principal.FindFirst("mobile")?.Value;

            await using var db =
                await _dbFactory.CreateDbContextAsync();

            // 1. Existing user: allow access only when active and approved.
            var existingUser = await db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Username == username);

            if (existingUser != null)
            {
                if (db.Model.FindEntityType(typeof(TenantOnboardingFlow)) is not null && existingUser.UserOrganisationId.HasValue)
                {
                    var orgId = await db.UserOrganisations.Where(x => x.UserOrganisationID == existingUser.UserOrganisationId).Select(x => x.BusinessEntityID).SingleOrDefaultAsync();
                    var onboarding = await db.Set<TenantOnboardingFlow>().SingleOrDefaultAsync(x => x.OrganisationId == orgId);
                    if (onboarding is not null)
                    {
                        if (onboarding.Status != "Activated") return null;
                        if (!await db.Organisations.AnyAsync(x => x.BusinessEntityID == orgId && x.BusinessEntity.BusinessEntityStateId == 2) ||
                            !await db.Jobs.AnyAsync(x => x.IndividualID == existingUser.BusinessEntityID && x.OrganisationID == orgId && x.JobStateId == 4 && x.TerminatedDate == null && x.JoinedDate <= DateTime.Today && x.OrganisationStructure.OrganisationBusinessEntityID == orgId && x.OrganisationStructure.OrganisationStructureStateId == 3))
                            return null;
                        if (onboarding.SetupCompletedAtUtc is null && onboarding.AdministratorUserId != existingUser.UserId)
                            return null;
                        if (onboarding.AdministratorUserId == existingUser.UserId && onboarding.IdentityVerifiedAtUtc is null)
                        {
                            onboarding.IdentityVerifiedAtUtc = DateTime.UtcNow;
                            onboarding.Version++;
                            await db.SaveChangesAsync();
                        }
                    }
                }
                var hasAccess =
                    existingUser.IsActive &&
                    //existingUser.IsApproved == true &&
                    existingUser.LocalUserStateId == 1; // Replace with your Active state ID

                if (hasAccess)
                {
                    return await GetAsync(existingUser.UserId);
                }

                // Existing user, but not active/approved: do not create anything.
                return null;
            }

            // 2. The person may already have been created during an earlier denied login.
            var existingIdCard = await db.Idcards
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.IdcardNumber == username);

            if (existingIdCard != null)
            {
                // Individual exists but HR has not created an active User yet.
                return null;
            }

            // 3. Create a pending Individual + ID card.
            // Serializable prevents duplicate records when two login attempts occur together.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                // Recheck inside the transaction: another sign-in may have registered
                // this identity after the initial lookup.
                if (await db.Idcards.AnyAsync(x => x.IdcardNumber == username))
                {
                    await transaction.CommitAsync();
                    return null;
                }

                // Use an existing Individual BusinessEntity configuration as the template.
                var businessEntityTemplate = await (
                    from individuals in db.Individuals.AsNoTracking()
                    join BusinessEntity in db.BusinessEntities.AsNoTracking()
                        on individuals.BusinessEntityId equals BusinessEntity.BusinessEntityID
                    select new
                    {
                        BusinessEntity.BusinessEntityTypeId,
                        BusinessEntity.VerifiedStateId,
                        BusinessEntity.BusinessEntityStateId
                    }
                ).FirstOrDefaultAsync();

                if (businessEntityTemplate == null)
                {
                    throw new InvalidOperationException(
                        "No existing Individual business entity is available as a template.");
                }

                var businessEntity = new BusinessEntity
                {
                    BusinessEntityTypeId =
                        businessEntityTemplate.BusinessEntityTypeId,

                    VerifiedStateId =
                        businessEntityTemplate.VerifiedStateId,

                    BusinessEntityStateId =
                        businessEntityTemplate.BusinessEntityStateId,

                    // OperationLogID is nullable in BusinessEntities.
                    OperationLogId = null
                };

                db.BusinessEntities.Add(businessEntity);
                await db.SaveChangesAsync();

                var individual = new Individual
                {
                    BusinessEntityId = businessEntity.BusinessEntityID,

                    FirstNameEnglish = firstName,
                    MiddleNameEnglish = middleName,
                    LastNameEnglish = lastName,

                    FirstNameDhivehi = null,
                    MiddleNameDhivehi = null,
                    LastNameDhivehi = null,

                    // Replace with eFaas values when available.
                    // Do not use these defaults if your HR policy requires verified data.
                    DateOfBirth = DateTime.Today,
                    GenderTypeId = 1,
                    CountryId = 1
                };

                db.Individuals.Add(individual);
                await db.SaveChangesAsync();

                var idCard = new Idcard
                {
                    BusinessEntityId = businessEntity.BusinessEntityID,

                    // eFaas idnumber becomes the HR ID card number.
                    IdcardNumber = username,

                    ExpiryDate = null,

                    // As you specified.
                    IdcardStateId = 1,

                    // Nullable.
                    OperationLogId = null
                };

                db.Idcards.Add(idCard);
                await db.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // Individual was created, but no User exists.
            // The caller should redirect to Access Denied.
            return null;

            //if (Current != null)
            //    return Current;

            //var authState =
            //    await _authentication.GetAuthenticationStateAsync();


            //var user1 = authState.User;

            //bool isAuthenticated = user1.Identity?.IsAuthenticated ?? false;
            //string? name = user1.Identity?.Name;
            //int claimCount = user1.Claims.Count();

            //var username =
            //    authState.User.FindFirst("idnumber")?.Value;

            //if (string.IsNullOrWhiteSpace(username))
            //    return null;

            //await using var db =
            //    await _dbFactory.CreateDbContextAsync();

            //var user =
            //    await db.Users
            //        .AsNoTracking()
            //        .FirstOrDefaultAsync(x =>
            //            x.Username == username);

            //if (user == null)
            //    return null;

            //return await GetAsync(user.UserId);
        }


        public async Task<UserContextDto?> GetAsync(int userId)
        {
            Current = null;
            var auth = await _authentication.GetAuthenticationStateAsync();
            var username = auth.User.FindFirst("idnumber")?.Value;
            if (auth.User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(username))
            { Current = null; return null; }
            await using var db = await _dbFactory.CreateDbContextAsync();
            var actor = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Username == username && x.IsActive && x.LocalUserStateId == 1);
            if (actor == null) { Current = null; return null; }
            if (actor.UserId != userId) throw new UnauthorizedAccessException("User context cannot be switched to another account.");
            // Rebuild authorization data: cached grants must not survive revocation,
            // organisation reassignment, or an authentication identity change.
            var context =
                await _builder.BuildAsync(userId);

            if (context == null || context.UserId != actor.UserId)
                return null;

            Current = context;

            return context;
        }


        public async Task<UserContextDto?> RefreshAsync(int userId)
        {
            var current = await GetCurrentAsync();
            if (current == null || current.UserId != userId) throw new UnauthorizedAccessException("Only your own user context can be refreshed.");
            await _cache.RemoveAsync(userId);

            Current = null;

            return await GetAsync(userId);
        }


        public async Task InvalidateAsync(int userId)
        {
            await _cache.RemoveAsync(userId);

            if (Current?.UserId == userId)
                Current = null;
        }

    }
}

