using System.Data;
using HRM.Application.Contracts.Pages;
using HRM.Components.Shared;
using HRM.DTOs;
using HRM.Models;
using HRM.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
namespace HRM.Services;
public sealed partial class PositionManagementService(IDbContextFactory<HrmTeContext> factory,IUserAccessService access,IOperationLogService logs):IPositionManagement
{
    private async Task<(int Org,bool Manage,bool Super)> ScopeAsync()
    {
        var actor=await access.RequireContextAsync();var org=await access.GetCurrentOrganisationIdAsync();
        var manage=actor.IsSuperAdministrator||await access.HasPermissionAsync("Positions.Configure");
        if(org<=0||!await access.HasOrganisationAccessAsync(org)||!manage&&!await access.HasPermissionAsync("Position.Details")&&!await access.HasPermissionAsync("Staff.Positions.Manage"))throw new UnauthorizedAccessException("Position management permission is required in your current organisation.");
        return(org,manage,actor.IsSuperAdministrator);
    }
    public async Task<PositionManagementData> LoadAsync()
    {
        var actor=await ScopeAsync();await using var db=await factory.CreateDbContextAsync();var today=DateTime.UtcNow.AddHours(5).Date;
        var frameworks=await db.PositionFrameworks.OrderBy(x=>x.FrameworkId).Select(x=>new PositionFrameworkOption(x.FrameworkId,x.Code,x.Name,x.IsActive)).ToListAsync();
        var rawMatrices=await(from m in db.PositionMatrices
            join j0 in db.FrameworkJobMatrices on m.JobMatrixId equals (int?)j0.JobMatrixId into jg from j in jg.DefaultIfEmpty()
            join t0 in db.FrameworkJobTitles on m.JobTitleId equals (int?)t0.JobTitleId into tg from t in tg.DefaultIfEmpty()
            join s0 in db.Positions on m.SourcePositionId equals (int?)s0.PositionId into sg from s in sg.DefaultIfEmpty()
            where m.OrganisationId==actor.Org&&m.IsActive&&m.EffectiveFrom<=today&&(!m.EffectiveTo.HasValue||m.EffectiveTo>=today)&&(j==null||j.IsActive)&&(t==null||t.IsActive)
            orderby s!=null?s.Name:t.Name select new{m.PositionMatrixId,Name=s!=null?s.Name:t.Name+" · "+j.MatrixCode,BasicSalary=j==null?0:j.BasicSalary,m.JobMatrixStepId,m.ApprovedSlots,FrameworkId=j!=null?j.FrameworkId??0:s.PositionFrameworkId??0,JobMatrixId=m.JobMatrixId??0,MatrixCode=j==null?"Catalog":j.MatrixCode,JobTitle=s!=null?s.Name:t.Name,m.SourcePositionId,m.EffectiveFrom,m.EffectiveTo}).ToListAsync();
        var matrixJobMap=rawMatrices.ToDictionary(x=>x.PositionMatrixId,x=>x.JobMatrixId);
        var stepIds=rawMatrices.Where(x=>x.JobMatrixStepId.HasValue).Select(x=>x.JobMatrixStepId!.Value).Distinct().ToList();
        var steps=await db.FrameworkJobMatrixSteps.AsNoTracking().Where(x=>stepIds.Contains(x.JobMatrixStepId)).ToDictionaryAsync(x=>x.JobMatrixStepId);
        var rows=await db.Positions.Include(x=>x.PositionBasicSalaries).Where(x=>x.OrganisationId==actor.Org||x.IsGlobal||x.OrganisationId==null&&db.JobPositions.Any(a=>a.PositionId==x.PositionId&&a.Job.OrganisationID==actor.Org)).OrderBy(x=>x.Name).ToListAsync();var positions=new List<ManagedPosition>();
        foreach(var p in rows)
        {
            var count=await db.JobPositions.Where(x=>x.PositionId==p.PositionId&&x.Job.OrganisationID==actor.Org&&x.JobPositionStateId==4&&x.FromDate<=today&&(!x.ToDate.HasValue||x.ToDate>today)&&x.Job.JobStateId==4&&x.Job.JoinedDate<=today&&(!x.Job.TerminatedDate.HasValue||x.Job.TerminatedDate>today)).Select(x=>x.Job.IndividualID).Distinct().CountAsync();
            int? jmId=p.PositionMatrixId.HasValue&&matrixJobMap.TryGetValue(p.PositionMatrixId.Value,out var resolvedJm)?resolvedJm:null;
            var matrix=p.PositionMatrixId.HasValue?rawMatrices.FirstOrDefault(x=>x.PositionMatrixId==p.PositionMatrixId):null; steps.TryGetValue(matrix?.JobMatrixStepId??0,out var step);
            positions.Add(new(p.PositionId,p.Name,p.DhivehiName,p.Descriptions,p.IsActive!=false,p.IsGlobal,p.PositionFrameworkId,p.PositionMatrixId,frameworks.FirstOrDefault(x=>x.Id==p.PositionFrameworkId)?.Name??"Unclassified existing position",count,count==0&&actor.Manage&&(p.OrganisationId==actor.Org&&!p.IsGlobal||actor.Super&&p.IsGlobal)){JobMatrixId=jmId,TypeId=p.PositionTypeId,RankId=p.PositionRankId,ClassificationId=p.PositionClassificationId,BasicSalary=matrix==null?null:step?.BasicSalaryOverride??matrix.BasicSalary,JobAllowance=step?.JobAllowance,StepNumber=step?.StepNumber,Salaries=p.PositionBasicSalaries.Where(x=>x.IsValid).OrderByDescending(x=>x.EffectiveDate).Select(x=>new PositionSalaryRow((decimal)x.Amount,x.EffectiveDate)).ToList()});
        }
        var matrices=rawMatrices.Select(m=>{
            var linked=positions.Where(p=>p.MatrixId==m.PositionMatrixId&&p.Active).ToList();
            var usedSlots=linked.Count(p=>p.CurrentStaff>0);
            var availableSlots=Math.Max(0,linked.Count-usedSlots);
            return new PositionMatrixOption(m.PositionMatrixId,m.Name,m.BasicSalary,m.ApprovedSlots){FrameworkId=m.FrameworkId,JobMatrixId=m.JobMatrixId,JobMatrixCode=m.MatrixCode,JobTitle=m.JobTitle,UsedSlots=usedSlots,AvailableSlots=availableSlots,EffectiveFrom=m.EffectiveFrom,EffectiveTo=m.EffectiveTo,SourcePositionId=m.SourcePositionId};
        }).ToList();
        return new(frameworks,matrices,positions,actor.Manage,actor.Super){
            Types=await db.PositionTypes.Where(x=>x.IsActive!=false).OrderBy(x=>x.Name).Select(x=>new PositionLookup(x.PositionTypeId,x.Name)).ToListAsync(),
            Ranks=await db.PositionRanks.Where(x=>x.IsActive!=false&&x.OrganisationBusinessEntityID==actor.Org).OrderBy(x=>x.Name).Select(x=>new PositionLookup(x.PositionRankId,x.Name)).ToListAsync(),
            Classifications=await db.PositionClassifications.Where(x=>x.IsActive!=false&&(x.OrganisationBusinessEntityID==actor.Org||x.OrganisationBusinessEntityID==null)).OrderBy(x=>x.Name).Select(x=>new PositionLookup(x.PositionClassificationId,x.Name)).ToListAsync()};
    }
    public async Task<ServiceResult> SaveAsync(PositionInput input)
    {
        var actor=await ScopeAsync();if(!actor.Manage)throw new UnauthorizedAccessException("Position configuration permission is required.");
        if(string.IsNullOrWhiteSpace(input.Name)||input.Name.Trim().Length>250||input.DhivehiName?.Length>250||input.Description?.Length>4000)return ServiceResult.Fail("Enter a position name up to 250 characters and description up to 4,000 characters.");
        if(input.Global&&!actor.Super)throw new UnauthorizedAccessException("Only a superadministrator can manage global positions.");
        await using var db=await factory.CreateDbContextAsync();await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var framework=await db.PositionFrameworks.SingleOrDefaultAsync(x=>x.FrameworkId==input.FrameworkId&&x.IsActive)??throw new InvalidOperationException("Select an active position framework.");
        if(input.BasicSalary.HasValue!=input.SalaryEffectiveDate.HasValue||input.BasicSalary is <0||input.BasicSalary.HasValue&&(input.BasicSalary>999999999999.99m||decimal.Round(input.BasicSalary.Value,2)!=input.BasicSalary))return ServiceResult.Fail("Enter a nonnegative salary with up to two decimal places and its effective date.");
        if(input.TypeId.HasValue&&!await db.PositionTypes.AnyAsync(x=>x.PositionTypeId==input.TypeId&&x.IsActive!=false))return ServiceResult.Fail("Select an active position type.");
        if(input.RankId.HasValue&&!await db.PositionRanks.AnyAsync(x=>x.PositionRankId==input.RankId&&x.IsActive!=false&&x.OrganisationBusinessEntityID==actor.Org))return ServiceResult.Fail("Select an active rank in your organisation.");
        if(input.ClassificationId.HasValue&&!await db.PositionClassifications.AnyAsync(x=>x.PositionClassificationId==input.ClassificationId&&x.IsActive!=false&&(x.OrganisationBusinessEntityID==actor.Org||x.OrganisationBusinessEntityID==null)))return ServiceResult.Fail("Select an active classification in your organisation.");
        if(!input.MatrixId.HasValue)return ServiceResult.Fail("Every position, including Legacy and Custom positions, must be created from an active Position Matrix so approved and vacant slots can be tracked.");
        if(input.BasicSalary.HasValue)return ServiceResult.Fail("Position salaries are managed through the Job Matrix and pay steps.");
        var today=DateTime.UtcNow.AddHours(5).Date;
        if(input.Global||!await (from m in db.PositionMatrices join j in db.FrameworkJobMatrices on m.JobMatrixId equals j.JobMatrixId where m.PositionMatrixId==input.MatrixId&&m.OrganisationId==actor.Org&&m.IsActive&&j.IsActive&&j.FrameworkId==input.FrameworkId&&m.EffectiveFrom<=today&&(!m.EffectiveTo.HasValue||m.EffectiveTo>=today) select m).AnyAsync())return ServiceResult.Fail("Select an active Position Matrix in this framework belonging to your organisation.");
        var p=input.Id==0?new Position{OrganisationId=actor.Org}:await db.Positions.SingleOrDefaultAsync(x=>x.PositionId==input.Id)??throw new UnauthorizedAccessException();
        if(input.Id!=0&&!(p.OrganisationId==actor.Org&&!p.IsGlobal||actor.Super&&p.IsGlobal))throw new UnauthorizedAccessException("Position unavailable for editing in this organisation.");
        if(input.Id!=0)
        {
            var todayDate=DateTime.UtcNow.AddHours(5).Date;
            var isAssignedToStaff=await db.JobPositions.AnyAsync(x=>x.PositionId==p.PositionId&&x.JobPositionStateId==4&&x.FromDate<=todayDate&&(!x.ToDate.HasValue||x.ToDate>todayDate)&&x.Job.JobStateId==4&&x.Job.JoinedDate<=todayDate&&(!x.Job.TerminatedDate.HasValue||x.Job.TerminatedDate>todayDate));
            if(isAssignedToStaff)return ServiceResult.Fail("This position is currently assigned to an active staff member and cannot be modified. Change or end the staff assignment through the approval flow first.");
        }
        if(input.Id!=0&&p.PositionMatrixId.HasValue&&p.PositionMatrixId!=input.MatrixId)return ServiceResult.Fail("A staffing slot cannot be detached from its position matrix.");
        if(input.Id!=0&&(p.IsGlobal!=input.Global||p.PositionFrameworkId!=input.FrameworkId||p.PositionMatrixId!=input.MatrixId||p.PositionTypeId!=input.TypeId||p.PositionRankId!=input.RankId||p.PositionClassificationId!=input.ClassificationId)&&await db.JobPositions.AnyAsync(x=>x.PositionId==p.PositionId))return ServiceResult.Fail("This position has employment history. Create a new position to change its framework, classification, rank, type, matrix or global scope.");
        if(input.MatrixId.HasValue&&(input.Id==0||p.PositionMatrixId!=input.MatrixId))return ServiceResult.Fail("Create matrix positions through Create position matrix. Existing positions cannot be moved into another matrix.");
        if(input.BasicSalary.HasValue&&input.Id!=0&&await db.PositionBasicSalaries.AnyAsync(x=>x.PositionId==input.Id&&x.IsValid&&x.EffectiveDate>=input.SalaryEffectiveDate!.Value))return ServiceResult.Fail("Salary history cannot be overwritten. Select an effective date after the last salary record.");
        if(await db.Positions.AnyAsync(x=>x.PositionId!=input.Id&&x.OrganisationId==(input.Global?null:actor.Org)&&x.Name==input.Name.Trim()&&x.PositionFrameworkId==input.FrameworkId&&(!input.MatrixId.HasValue||x.PositionMatrixId!=input.MatrixId)))return ServiceResult.Fail("This position name already exists in the selected framework.");
        var log=await logs.CreateAsync(db,SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE,$"Position {input.Id} configured in organisation {actor.Org}; framework {input.FrameworkId}, matrix {input.MatrixId}; active {input.Active}.");
        p.Name=input.Name.Trim();p.DhivehiName=input.DhivehiName?.Trim();p.Descriptions=input.Description?.Trim();p.IsActive=input.Active;p.IsGlobal=input.Global;p.OrganisationId=input.Global?null:actor.Org;p.PositionFrameworkId=input.FrameworkId;p.PositionMatrixId=input.MatrixId;p.OperationLogId=log.OperationLogId;
        p.PositionTypeId=input.TypeId;p.PositionRankId=input.RankId;p.PositionClassificationId=input.ClassificationId;
        if(input.BasicSalary.HasValue){p.IsSalaryGivenBasedOnPostion=true;p.PositionBasicSalaries.Add(new(){Amount=(double)input.BasicSalary.Value,EffectiveDate=input.SalaryEffectiveDate!.Value,IsValid=true,OperationLogId=log.OperationLogId});}
        if(input.Id==0)db.Positions.Add(p);await db.SaveChangesAsync();await tx.CommitAsync();return ServiceResult.Ok("Position saved. Existing staff assignments are unchanged.");
    }
}
