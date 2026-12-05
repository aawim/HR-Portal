using System.Data;
using System.Text.Json;
using HRM.Components.Shared;
using HRM.Models;
using HRM.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services;

public sealed partial class StaffPositionManagementService(IDbContextFactory<HrmTeContext> factory,
    IUserAccessService access, IOperationLogService logs, IRequestService requests,
    HRM.Services.Interfaces.AppovalWF.IWorkflowEngine workflow,
    HRM.Services.Interfaces.AppovalWF.IWorkflowApproverResolver resolver,
    HRM.Services.Interfaces.AppovalWF.IWorkflowRequestContextResolver contextResolver,
    IUserContextService? userContexts = null)
:global::HRM.Services.Contracts.StaffPositionManagementServiceContracts,global::HRM.Services.Contracts.StaffPositionManagementServiceContracts.IOperations{
    
    
    

    private async Task<(int Org, bool Manage)> ScopeAsync()
    {
        var actor = await access.RequireContextAsync();
        var org = await access.GetCurrentOrganisationIdAsync();
        if (org <= 0 || !await access.HasOrganisationAccessAsync(org))
            throw new UnauthorizedAccessException("Select an organisation you can access.");
        var manage = actor.IsSuperAdministrator || await access.HasPermissionAsync("Staff.Positions.Manage") ||
            await access.HasPermissionAsync("Admin");
        if (!manage && !actor.IsHRStaff && !actor.IsHRHead && !actor.IsHRManager && !actor.IsOrganisationAdmin &&
            !await access.HasPermissionAsync("Position.Details"))
            throw new UnauthorizedAccessException("You do not have permission to view staff positions.");
        return (org, manage);
    }

    private static IQueryable<Position> Available(HrmTeContext db, int org) => db.Positions.Where(p =>
        p.IsActive != false && p.PositionMatrixId.HasValue && (p.OrganisationId == org || p.IsGlobal || p.OrganisationId == null &&
            db.JobPositions.Any(a => a.PositionId == p.PositionId && a.Job.OrganisationID == org)));

    public async Task<Data> LoadAsync(int staffId)
    {
        var (org, manage) = await ScopeAsync();
        await using var db = await factory.CreateDbContextAsync();
        if (!await db.Jobs.AnyAsync(j => j.IndividualID == staffId && j.OrganisationID == org))
            throw new UnauthorizedAccessException("Staff not found in the current organisation.");
        var today = DateTime.UtcNow.AddHours(5).Date;
        var jobs = await db.Jobs.AsNoTracking().Where(j => j.IndividualID == staffId && j.OrganisationID == org &&
            j.JobStateId == 4 && (!j.TerminatedDate.HasValue || j.TerminatedDate.Value > today))
            .OrderByDescending(j => j.JoinedDate).Select(j => new Choice(j.JobId,
                "Job " + j.JobId + " · " + j.OrganisationStructure.Name + " · " + j.JobType.TypeName)).ToListAsync();
        var vacantIds=PositionVacancy.Vacant(db,today).Select(p=>p.PositionId);
        var positions = await Available(db, org).Where(p=>vacantIds.Contains(p.PositionId)).AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new Choice(p.PositionId, p.Name){FrameworkId=p.PositionFrameworkId,MatrixId=p.PositionMatrixId}).ToListAsync();
        var assignments = await db.JobPositions.AsNoTracking().Where(a => a.Job.IndividualID == staffId && a.Job.OrganisationID == org)
            .OrderByDescending(a => a.FromDate).ThenByDescending(a => a.JobPositionId)
            .Select(a => new Assignment(a.JobPositionId, a.JobId, a.PositionId, a.Position.Name,
                a.FromDate, a.ToDate, a.JobPositionStateId, a.JobPositionState.StateName, a.OperationLogId)).ToListAsync();
        var payByPosition=new Dictionary<int,HRM.Application.Contracts.Pages.PositionPayInfo?>();
        var allPositionIds=positions.Select(x=>x.Id).Concat(assignments.Select(x=>x.PositionId)).Distinct().ToArray();
        var positionFrameworks = await db.Positions.AsNoTracking()
            .Where(x => allPositionIds.Contains(x.PositionId))
            .Select(x => new { x.PositionId, x.PositionFrameworkId, x.PositionMatrixId })
            .ToDictionaryAsync(x => x.PositionId);
        var matrixPositions=(await db.Positions.Where(x=>allPositionIds.Contains(x.PositionId)&&x.PositionMatrixId.HasValue).Select(x=>x.PositionId).ToListAsync()).ToHashSet();
        foreach(var positionId in allPositionIds)payByPosition[positionId]=matrixPositions.Contains(positionId)?await PositionMatrixAssignments.SummaryAsync(db,positionId):null;
        positions=positions.Select(x=>x with{Pay=payByPosition[x.Id]}).ToList();
        assignments = assignments.Select(x => x with
        {
            FrameworkId = positionFrameworks.TryGetValue(x.PositionId, out var position) ? position.PositionFrameworkId : null,
            MatrixId = positionFrameworks.TryGetValue(x.PositionId, out position) ? position.PositionMatrixId : null
        }).ToList();
        var changes = await db.StaffPositionChangeRequests.AsNoTracking()
            .Where(r => r.IndividualId == staffId && r.OrganisationId == org && r.OriginalJson != null &&
                (!r.Request.RequestState.IsFinalState || r.ChangeKind == "Remove" && r.Request.RequestStateId == 4))
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new { r.OriginalJson, r.ChangeKind, r.ToDate, r.Request.RequestState.IsFinalState,TypeName=r.Request.RequestType.TypeName }).ToListAsync();
        assignments = assignments.Select(assignment =>
        {
            var related = changes.Where(r => JsonSerializer.Deserialize<Assignment>(r.OriginalJson!)?.Id == assignment.Id).ToList();
            return assignment with
            {
                PendingAction = related.Any(r=>!r.IsFinalState&&r.ChangeKind=="Remove"&&TerminationStates.ContainsKey(r.TypeName))?"Terminate":related.FirstOrDefault(r => !r.IsFinalState)?.ChangeKind,
                HasApprovedRemoval = related.Any(r => r.IsFinalState && r.ChangeKind == "Remove" && r.ToDate == assignment.To),
                HasApprovedTermination=related.Any(r=>r.IsFinalState&&r.ChangeKind=="Remove"&&r.ToDate==assignment.To&&TerminationStates.ContainsKey(r.TypeName)),
                Pay=payByPosition[assignment.PositionId]
            };
        }).ToList();
        for(var i=0;i<assignments.Count;i++){var a=assignments[i];if(a.Pay!=null){var step=await db.FrameworkJobStepHistories.Where(x=>x.JobId==a.JobId&&x.EffectiveFrom==a.From).Select(x=>(int?)x.JobMatrixStepId).SingleOrDefaultAsync();assignments[i]=a with{Pay=await PositionMatrixAssignments.SummaryAsync(db,a.PositionId,step)};}}
        var terminationNames=TerminationStates.Keys.ToArray();
        var frameworks=await db.PositionFrameworks.Where(x=>x.IsActive).OrderBy(x=>x.FrameworkId).Select(x=>new HRM.Application.Contracts.Pages.PositionFrameworkOption(x.FrameworkId,x.Code,x.Name,x.IsActive)).ToListAsync();
        var matrices=await(from m in db.PositionMatrices join j in db.FrameworkJobMatrices on m.JobMatrixId equals j.JobMatrixId join t in db.FrameworkJobTitles on m.JobTitleId equals t.JobTitleId
            where m.OrganisationId==org&&m.IsActive&&j.IsActive&&t.IsActive&&m.EffectiveFrom<=today&&(!m.EffectiveTo.HasValue||m.EffectiveTo>=today)
            select new{m.PositionMatrixId,FrameworkId=j.FrameworkId??0,Name=t.Name+" · "+j.MatrixCode,m.ApprovedSlots}).ToListAsync();
        var occupied=await(from a in PositionVacancy.Overlapping(db,today,today.AddDays(1)) join p in db.Positions on a.PositionId equals p.PositionId where p.OrganisationId==org&&p.PositionMatrixId.HasValue select p.PositionMatrixId.GetValueOrDefault()).ToListAsync();
        return new(manage, jobs, positions, assignments){Frameworks=frameworks,PositionMatrices=matrices.Where(m=>frameworks.Any(f=>f.Id==m.FrameworkId)).Select(m=>new MatrixChoice(m.PositionMatrixId,m.FrameworkId,m.Name,m.ApprovedSlots,Math.Min(positions.Count(p=>p.MatrixId==m.PositionMatrixId),Math.Max(0,m.ApprovedSlots-occupied.Count(x=>x==m.PositionMatrixId))))).ToList(),TerminationRequestTypes=await db.RequestTypes.Where(x=>terminationNames.Contains(x.TypeName)).OrderBy(x=>x.TypeName).Select(x=>new Choice(x.RequestTypeId,x.TypeName)).ToListAsync()};
    }

    // Ending retains the original assignment and its linked requests/salary records.
    // Changing creates a successor instead of rewriting historical position names.
    public async Task SaveAsync(int staffId, int jobId, int positionId, DateTime from, DateTime? to,
        string reason, Assignment? original = null, bool change = false, bool remove = false, int? jobMatrixStepId = null, int? terminationRequestTypeId = null)
    {
        var (org, manage) = await ScopeAsync();
        if (!manage) throw new UnauthorizedAccessException("You do not have permission to manage staff positions.");
        var actor = await access.RequireContextAsync();
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            if (remove && (original == null || !to.HasValue || change))
                throw new InvalidOperationException("Select the position and its last day.");
            if(remove&&!terminationRequestTypeId.HasValue)throw new InvalidOperationException("Select a job termination request type.");
            if(!remove&&terminationRequestTypeId.HasValue)throw new InvalidOperationException("A termination request type can only be used to terminate employment.");
            await ValidateAndApplyAsync(db, org, staffId, jobId, positionId, from, to, reason, original, change, false,payStepId:jobMatrixStepId);
            if (await db.StaffPositionChangeRequests.AnyAsync(r => r.JobId == jobId && r.OrganisationId == org && !r.Request.RequestState.IsFinalState))
                throw new InvalidOperationException("This employment already has a pending position request. Complete or cancel it before submitting another.");
            var kind = remove ? "Remove" : change ? "Change" : original == null ? "Assign" : "Dates";
            var type = remove?await db.RequestTypes.SingleOrDefaultAsync(t=>t.RequestTypeId==terminationRequestTypeId):await db.RequestTypes.SingleOrDefaultAsync(t => t.TypeName == RequestTypeName(kind));
            if(remove&&(type==null||!TerminationStates.ContainsKey(type.TypeName)))throw new InvalidOperationException("Select a valid job termination request type.");
            type = type
                ?? throw new InvalidOperationException("Position requests are not available yet. Please contact HR.");
            if(remove)await ValidateTerminationAsync(db,jobId,to!.Value.Date);
            var audit = await logs.CreateAsync(db, SharedConfig.OperationLogActionTypes.JOB_POSITION_UPDATE,
                $"Submit {kind} position request: staff {staffId}, job {jobId}, organisation {org}, user {actor.UserId}, reason {reason.Trim()}.");
            var request = await requests.CreateAsync(db, new HRM.DTOs.CreateRequestDto { RequestTypeId = type.RequestTypeId,
                ApplicantBusinessEntityId = staffId, OrganisationBusinessEntityId = org, EffectiveDate = remove ? to!.Value.Date : from.Date,
                OperationLogId = audit.OperationLogId });
            db.StaffPositionChangeRequests.Add(new() { RequestId = request.RequestId, Request = request, JobId = jobId, IndividualId = staffId, OrganisationId = org,
                ChangeKind = kind, PositionId = positionId, JobMatrixStepId=jobMatrixStepId, FromDate = from.Date, ToDate = to?.Date, Reason = reason.Trim(),
                OriginalJson = original == null ? null : JsonSerializer.Serialize(original), CreatedByUserId = actor.UserId, CreatedAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
            if(remove){db.JobRequests.Add(new(){JobId=jobId,RequestId=request.RequestId});await db.SaveChangesAsync();}
            await workflow.StartAsync(db, request.RequestId, jobId);
            await tx.CommitAsync();
        }
        catch (WorkflowConfigurationException ex)
        {
            await tx.RollbackAsync(); await ex.NotifyAsync(factory); throw;
        }
    }

    private async Task ValidateAndApplyAsync(HrmTeContext db, int org, int staffId, int jobId, int positionId,
        DateTime from, DateTime? to, string reason, Assignment? original, bool change, bool apply, int? approvalRequestId = null,int? payStepId=null)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new InvalidOperationException("Enter a reason of up to 500 characters.");
        from = from.Date; to = to?.Date;
        if (from.Year < 1900 || to.HasValue && to.Value <= from)
            throw new InvalidOperationException("The end date must be after the start date.");
        if(db.Database.IsSqlServer())await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @result int; EXEC @result=sys.sp_getapplock @Resource={"HRM.StaffPosition:"+org+":"+staffId}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000; IF @result<0 THROW 51064,'Staff position requests are busy. Please try again.',1;");
        var job = await db.Jobs.Include(j => j.JobType).SingleOrDefaultAsync(j => j.JobId == jobId && j.IndividualID == staffId && j.OrganisationID == org);
        if (job == null)
            throw new InvalidOperationException("The selected employment record is not available in the current organisation. Refresh the staff workspace and select an active employment record.");
        if (job.JobStateId != 4)
            throw new InvalidOperationException("The selected employment record is not approved. Position changes can only be submitted against an approved employment record.");
        if (job.TerminatedDate.HasValue && job.TerminatedDate.Value.Date <= DateTime.UtcNow.AddHours(5).Date)
            throw new InvalidOperationException("The selected employment has ended. Create or select an active employment record before managing positions.");
        if (from < job.JoinedDate.Date || job.TerminatedDate.HasValue && (!to.HasValue || to.Value > job.TerminatedDate.Value.Date))
            throw new InvalidOperationException("The position dates must fall within the employment period.");
        HRM.Models.JobPosition? existing = null;
        if (original != null)
        {
            existing = await db.JobPositions.SingleOrDefaultAsync(a => a.JobPositionId == original.Id && a.JobId == jobId);
            if (existing == null || new Assignment(existing.JobPositionId, existing.JobId, existing.PositionId, "",
                existing.FromDate, existing.ToDate, existing.JobPositionStateId, "", existing.OperationLogId).Version != original.Version)
                throw new InvalidOperationException("This position changed. Refresh before trying again.");
            if (existing.JobPositionStateId != 4)
                throw new InvalidOperationException("Only approved positions can be managed here. Process pending requests through their approval flow.");
            if (existing.ToDate.HasValue && existing.ToDate.Value.Date <= DateTime.UtcNow.AddHours(5).Date)
                throw new InvalidOperationException("This position has ended or reaches its end date today. No further changes can be made.");
            if (!change && existing.PositionId != positionId)
                throw new InvalidOperationException("Use Change position to assign a different position.");
            if (change && (from <= existing.FromDate.Date || existing.ToDate.HasValue && from > existing.ToDate.Value.Date))
                throw new InvalidOperationException("The new position must start after the previous position started and without a gap in its period.");
        }
        if ((existing == null || change) && !await Available(db, org).AnyAsync(p => p.PositionId == positionId))
            throw new InvalidOperationException("Select an active position available to this organisation.");
        var today=DateTime.UtcNow.AddHours(5).Date;
        var jobTypeName = job.JobType?.TypeName ?? "same-type";
        if(existing==null&&await PositionVacancy.Overlapping(db,today,today.AddDays(1)).AnyAsync(a=>a.Job.IndividualID==staffId&&(a.JobId==jobId||a.Job.JobTypeId==job.JobTypeId)))
            throw new InvalidOperationException($"This staff member already has an active {jobTypeName} position. A staff member cannot hold multiple positions in the same job type (e.g., two Permanent positions); concurrent positions must be different job types (such as Permanent and Contract).");
        var expands=existing!=null&&!change&&(from<existing.FromDate||existing.ToDate.HasValue&&(!to.HasValue||to>existing.ToDate));
        if((existing==null||change||expands)&&await PositionVacancy.Overlapping(db,from,to,existing?.JobPositionId).AnyAsync(a=>a.Job.IndividualID==staffId&&(a.JobId==jobId||a.Job.JobTypeId==job.JobTypeId)))
            throw new InvalidOperationException($"This staff member already has a {jobTypeName} position assigned during the requested dates. A staff member cannot hold multiple positions in the same job type.");
        if(existing==null||change||expands)
        {
            var overlapError = await HRM.Helpers.ConcurrentJobPolicy.ValidateWorkingHoursOverlapAsync(db, staffId, jobId, from, to);
            if (!string.IsNullOrWhiteSpace(overlapError))
                throw new InvalidOperationException(overlapError);
        }
        if (change && existing == null) throw new InvalidOperationException("Select the original position to change.");
        if(change&&!await db.Positions.AnyAsync(p=>p.PositionId==positionId&&p.PositionMatrixId.HasValue))throw new InvalidOperationException("Select a vacant position from an approved position matrix.");
        if (change && existing!.PositionId == positionId)
            throw new InvalidOperationException("Select a different position, or use Edit dates.");
        if (await db.JobPositions.AnyAsync(a => a.JobId == jobId && a.PositionId == positionId && a.JobPositionStateId == 4 &&
            (existing == null || a.JobPositionId != existing.JobPositionId) &&
            (!to.HasValue || a.FromDate < to.Value) && (!a.ToDate.HasValue || a.ToDate.Value > from)))
            throw new InvalidOperationException("This position already has an assignment overlapping those dates.");
        // Ending or shortening an existing assignment does not consume a new slot.
        // Historical shared positions must remain terminable even when another job uses the same catalogue record.
        var payDefinition=existing==null||change||expands?await PositionMatrixAssignments.ValidateAsync(db,org,positionId,from,to,existing?.JobPositionId,payStepId):null; if((existing==null||change)&&payDefinition!=null&&payDefinition.Step==null)throw new InvalidOperationException("Select the employee job pay step."); if(payDefinition==null&&payStepId.HasValue)throw new InvalidOperationException("This position does not use a Job Matrix pay step.");
        FrameworkJobStepHistory? currentPay=null;
        if(existing!=null&&!change)
        {
            var matrixId=await db.Positions.Where(x=>x.PositionId==positionId).Select(x=>x.PositionMatrixId).SingleAsync();
            if(matrixId.HasValue)
            {
                currentPay=await db.FrameworkJobStepHistories.SingleOrDefaultAsync(x=>x.JobId==jobId&&x.PositionMatrixId==matrixId&&x.EffectiveFrom==existing.FromDate);
                if(currentPay!=null&&await db.FrameworkJobStepHistories.AnyAsync(x=>x.JobId==jobId&&x.JobStepHistoryId!=currentPay.JobStepHistoryId&&(!to.HasValue||x.EffectiveFrom<to)&&(!x.EffectiveTo.HasValue||x.EffectiveTo>from)))
                    throw new InvalidOperationException("These dates overlap another approved pay-step period for this employment.");
            }
        }
        if (!apply) return;
        var before = existing == null ? null : new { existing.JobPositionId, existing.PositionId, existing.FromDate, existing.ToDate, existing.OperationLogId };
        var audit = await logs.CreateAsync(db, existing == null ? SharedConfig.OperationLogActionTypes.JOB_POSITION_CREATE :
            SharedConfig.OperationLogActionTypes.JOB_POSITION_UPDATE,
            JsonSerializer.Serialize(new { Action = change ? "Change staff position" : existing == null ? "Assign staff position" : "Update position dates",
                StaffId = staffId, JobId = jobId, Before = before, PositionId = positionId, From = from, To = to, Reason = reason.Trim() }));
        if (existing != null && !change)
        {
            var matrixId=await db.Positions.Where(x=>x.PositionId==positionId).Select(x=>x.PositionMatrixId).SingleAsync();
            if(matrixId.HasValue)
            {
                if(currentPay!=null){currentPay.EffectiveFrom=from;currentPay.EffectiveTo=to;currentPay.OperationLogId=audit.OperationLogId;}
                var oldDate=DateOnly.FromDateTime(existing.FromDate);
                var salary=await db.JobPositionBasicSalaries.SingleOrDefaultAsync(x=>x.JobPoistionId==existing.JobPositionId&&x.EffectiveDate==oldDate&&x.IsValid);
                if(salary!=null){salary.EffectiveDate=DateOnly.FromDateTime(from);salary.OperationLogId=audit.OperationLogId;}
            }
            existing.FromDate = from; existing.ToDate = to; existing.OperationLogId = audit.OperationLogId;
        }
        else
        {
            if (existing != null)
            {
                var previousMatrix=await db.Positions.Where(x=>x.PositionId==existing.PositionId).Select(x=>x.PositionMatrixId).SingleAsync();
                if(previousMatrix.HasValue)
                {
                    var previousPay=await db.FrameworkJobStepHistories.SingleOrDefaultAsync(x=>x.JobId==jobId&&x.PositionMatrixId==previousMatrix&&x.EffectiveFrom==existing.FromDate);
                    if(previousPay!=null)previousPay.EffectiveTo=from;
                }
                existing.ToDate = from; existing.OperationLogId = audit.OperationLogId;
            }
            var approvedPosition=new HRM.Models.JobPosition { JobId = jobId, PositionId = positionId,
                FromDate = from, ToDate = to, JobPositionStateId = 4, OperationLogId = audit.OperationLogId };
            db.JobPositions.Add(approvedPosition);
            await db.SaveChangesAsync();
            await PositionMatrixAssignments.SnapshotAsync(db,org,approvedPosition,audit.OperationLogId,change,payStepId);
            if(approvalRequestId.HasValue)db.JobPositionsRequests.Add(new(){JobPositionId=approvedPosition.JobPositionId,RequestId=approvalRequestId.Value,OperationLogId=audit.OperationLogId});
        }
        await db.SaveChangesAsync();
    }
}
