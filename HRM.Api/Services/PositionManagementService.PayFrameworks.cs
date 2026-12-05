using System.Data;
using HRM.Application.Contracts.Pages;
using HRM.Components.Shared;
using HRM.DTOs;
using HRM.Models;
using Microsoft.EntityFrameworkCore;
namespace HRM.Services;

public sealed partial class PositionManagementService
{
    public async Task<PayFrameworkData> LoadPayFrameworksAsync()
    {
        var actor=await ScopeAsync();await using var db=await factory.CreateDbContextAsync();
        var frameworks=await db.PositionFrameworks.OrderBy(x=>x.FrameworkId).Select(x=>new PositionFrameworkOption(x.FrameworkId,x.Code,x.Name,x.IsActive)).ToListAsync();
        var steps=await db.FrameworkJobMatrixSteps.OrderBy(x=>x.StepNumber).ToListAsync();
        var titles=await(from link in db.FrameworkJobMatrixTitles join title in db.FrameworkJobTitles on link.JobTitleId equals title.JobTitleId where title.IsActive select new{link.JobMatrixId,title.JobTitleId,title.Name}).ToListAsync();
        var benefits=await db.FrameworkJobMatrixBenefits.ToListAsync();
        var used=await db.PositionMatrices.Where(x=>x.JobMatrixId.HasValue).Select(x=>x.JobMatrixId!.Value).Distinct().ToListAsync();
        var matrices=(await db.FrameworkJobMatrices.OrderBy(x=>x.MatrixCode).ToListAsync()).Select(x=>new JobMatrixRow(x.JobMatrixId,x.FrameworkId??0,x.MatrixCode,x.Name,x.CurrencyTypeId??0,x.BasicSalary,x.EffectiveFrom,x.EffectiveTo,x.IsActive,used.Contains(x.JobMatrixId),
            titles.Where(t=>t.JobMatrixId==x.JobMatrixId).Select(t=>new PositionLookup(t.JobTitleId,t.Name)).ToList(),
            steps.Where(s=>s.JobMatrixId==x.JobMatrixId).Select(s=>new MatrixStepOption(s.JobMatrixStepId,s.StepNumber,s.BasicSalaryOverride??x.BasicSalary,s.JobAllowance,s.IsActive)).ToList(),
            benefits.Where(b=>b.JobMatrixId==x.JobMatrixId).Select(b=>new MatrixBenefitInput(b.BenefitName,b.Amount,b.FrequencyCode??"Monthly")).ToList()){Profile=Profile(x)}).ToList();
        var duties=await db.FrameworkMatrixDuties.OrderBy(x=>x.SequenceNumber).ToListAsync(); var qualifications=await db.FrameworkMatrixQualifications.OrderBy(x=>x.PathwayNumber).ToListAsync(); foreach(var m in matrices){m.Profile.Duties=string.Join("\n",duties.Where(x=>x.JobMatrixId==m.Id).Select(x=>x.DutyDescription));m.Profile.Qualifications=string.Join("\nOR\n",qualifications.Where(x=>x.JobMatrixId==m.Id).Select(x=>x.RequirementText));} var currencies=await db.FinanceCurrencies.OrderBy(x=>x.Name).Select(x=>new PositionLookup(x.CurrencyTypeId,x.Name)).ToListAsync();
        foreach(var matrix in matrices)await LoadRequirements(db,matrix.Id,matrix.Profile); var families=await db.PayJobFamilies.Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new PositionLookup(x.JobFamilyId,x.Name)).ToListAsync();
        var professions=(await db.PayProfessions.Where(x=>x.IsActive).OrderBy(x=>x.Name).ToListAsync()).Select(x=>new ProfessionOption(x.Id,x.JobFamilyId,x.Name,x.Tasks,System.Text.Json.JsonSerializer.Deserialize<List<string>>(x.ExampleTitlesJson)??[],System.Text.Json.JsonSerializer.Deserialize<List<string>>(x.MisscoCodesJson)??[])).ToList();
        var studyFields=await db.PayStudyFields.Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new StudyFieldOption(x.JobFamilyId,x.Name)).ToListAsync();
        var experienceAreas=await db.PayExperienceAreas.Where(x=>x.IsActive).OrderBy(x=>x.Sector).ThenBy(x=>x.Name).Select(x=>new ExperienceAreaOption(x.Id,x.JobFamilyId,x.Sector,x.Name,x.Description)).ToListAsync();
        var templates=(await db.ProfessionRequirementTemplates.Where(x=>x.IsActive).OrderBy(x=>x.PublicServiceRank).ToListAsync()).Select(x=>new ProfessionRequirementOption(x.ProfessionId,x.PublicServiceRank,System.Text.Json.JsonSerializer.Deserialize<JobMatrixProfile>(x.ProfileJson)??new(),x.SourceReference)).ToList();
        var sources=await db.Positions.Where(x=>(x.OrganisationId==actor.Org||x.IsGlobal)&&x.PositionMatrixId==null&&x.IsActive!=false).OrderBy(x=>x.Name).Select(x=>new PositionLookup(x.PositionId,x.Name)).ToListAsync();
        return new(frameworks,matrices,currencies,actor.Super,actor.Manage){JobFamilies=families,Professions=professions,StudyFields=studyFields,ExperienceAreas=experienceAreas,RequirementTemplates=templates,PositionSources=sources};
    }

    public async Task<ServiceResult> SaveFrameworkAsync(PayFrameworkInput input)
    {
        var actor=await ScopeAsync();if(!actor.Super)throw new UnauthorizedAccessException("Only a superadministrator can configure shared pay frameworks.");
        var code=input.Code?.Trim().ToUpperInvariant()??"";
        if(!System.Text.RegularExpressions.Regex.IsMatch(code,"^[A-Z][A-Z0-9_]{0,29}$")||string.IsNullOrWhiteSpace(input.Name)||input.Name.Trim().Length>150)return ServiceResult.Fail("Enter a code up to 30 characters and a framework name up to 150 characters.");
        await using var db=await factory.CreateDbContextAsync();await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var row=input.Id==0?new PositionFramework{FrameworkId=(await db.PositionFrameworks.MaxAsync(x=>(int?)x.FrameworkId)??0)+1}:await db.PositionFrameworks.SingleOrDefaultAsync(x=>x.FrameworkId==input.Id)??throw new InvalidOperationException("Framework unavailable.");
        if(input.Id!=0&&row.Code!=code)return ServiceResult.Fail("Framework codes are permanent. Create a new framework to use another code.");
        if(await db.PositionFrameworks.AnyAsync(x=>x.FrameworkId!=row.FrameworkId&&x.Code==code))return ServiceResult.Fail("This framework code already exists.");
        if(!input.Active&&(await db.FrameworkJobMatrices.AnyAsync(x=>x.FrameworkId==row.FrameworkId&&x.IsActive)||await db.Positions.AnyAsync(x=>x.PositionFrameworkId==row.FrameworkId&&x.IsActive!=false)))return ServiceResult.Fail("Deactivate dependent matrices and positions before disabling this framework.");
        await logs.CreateAsync(db,SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE,$"Pay framework {row.FrameworkId}: {code}, {input.Name.Trim()}, active={input.Active}.");
        row.Code=code;row.Name=input.Name.Trim();row.IsActive=input.Active;if(input.Id==0)db.PositionFrameworks.Add(row);
        await db.SaveChangesAsync();await tx.CommitAsync();return ServiceResult.Ok("Pay framework saved.");
    }

    private static bool Money(decimal value)=>value>=0&&value<=999999999999.99m&&decimal.Round(value,2)==value;
    public async Task<ServiceResult> SaveJobMatrixAsync(JobMatrixInput input)
    {
        var actor=await ScopeAsync();if(!actor.Super)throw new UnauthorizedAccessException("Only a superadministrator can configure shared job matrices.");
        var resolved=await ResolveReferenceAsync(input);if(resolved==null)return ServiceResult.Fail("Select an active Job Family and Profession / Occupation.");input=resolved;
        if(input.Profile==null)return ServiceResult.Fail("Enter the Job Matrix requirements.");
        if(RequirementsError(input.Profile) is { } requirementsError)return ServiceResult.Fail(requirementsError);
        if(!ValidProfile(input.Profile))return ServiceResult.Fail("Check the Job Matrix classification, daily attendance benefit and text limits."); if(string.IsNullOrWhiteSpace(input.Code)||input.Code.Trim().Length>60||string.IsNullOrWhiteSpace(input.Name)||input.Name.Trim().Length>250||!Money(input.BasicSalary)||input.From.Year<1900||input.To<input.From.Date)
            return ServiceResult.Fail("Enter a matrix code, name, valid salary and effective period.");
        if(input.Titles==null||input.Steps==null||input.Benefits==null||input.Titles.Count is <1 or >100||input.Steps.Count is <1 or >100||input.Benefits.Count>100||input.Titles.Any(x=>string.IsNullOrWhiteSpace(x)||x.Trim().Length>250)||input.Titles.Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=input.Titles.Count)
            return ServiceResult.Fail("Add at least one unique title and one step, with up to 100 rows per section.");
        if(input.Steps.Any(x=>x==null||x.Number<1||!Money(x.JobAllowance)||x.BasicSalaryOverride.HasValue&&!Money(x.BasicSalaryOverride.Value))||input.Steps.Select(x=>x.Number).Distinct().Count()!=input.Steps.Count||!input.Steps.Any(x=>x.Active))return ServiceResult.Fail("Use unique positive step numbers, valid amounts and at least one active step.");
        if(input.Benefits.Any(x=>x==null||string.IsNullOrWhiteSpace(x.Name)||x.Name.Trim().Length>200||x.Amount.HasValue&&!Money(x.Amount.Value)||x.Frequency is not("Monthly" or "SixMonthly" or "Annually"))||input.Benefits.Select(x=>x.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=input.Benefits.Count)return ServiceResult.Fail("Use unique allowance names, valid amounts and a supported payment frequency.");
        await using var db=await factory.CreateDbContextAsync();await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await db.PositionFrameworks.AnyAsync(x=>x.FrameworkId==input.FrameworkId&&x.IsActive)||!await db.FinanceCurrencies.AnyAsync(x=>x.CurrencyTypeId==input.CurrencyId))return ServiceResult.Fail("Select an active framework and salary currency.");
        if(input.Id!=0&&await db.PositionMatrices.AnyAsync(x=>x.JobMatrixId==input.Id))return ServiceResult.Fail("This job matrix is already used by a position matrix. Create a new matrix version to preserve employment and pay history.");
        if(await db.FrameworkJobMatrices.AnyAsync(x=>x.JobMatrixId!=input.Id&&x.MatrixCode==input.Code.Trim()))return ServiceResult.Fail("This matrix code already exists. Use a distinct code for a new version.");
        if(!await RequirementsUnchanged(db,input.Id,input.Profile))return ServiceResult.Fail("Requirements changed or contain references from another matrix. Refresh before saving."); if(input.Id!=0&&!await ProfileTextsMatch(db,input.Id,input.Profile))return ServiceResult.Fail("Existing structured duties and qualifications are preserved. Create a new matrix version to revise them."); var row=input.Id==0?new FrameworkJobMatrix():await db.FrameworkJobMatrices.SingleOrDefaultAsync(x=>x.JobMatrixId==input.Id)??throw new InvalidOperationException("Job matrix unavailable.");
        var previousRequirements=new JobMatrixProfile(); await LoadRequirements(db,input.Id,previousRequirements); var log=await logs.CreateAsync(db,SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE,$"Job matrix {input.Id}: framework {input.FrameworkId}, {input.Code.Trim()}, salary {input.BasicSalary}, currency {input.CurrencyId}. Structured requirements: {System.Text.Json.JsonSerializer.Serialize(new{Before=new{previousRequirements.CredentialRequirements,previousRequirements.QualificationPathways},After=new{input.Profile.CredentialRequirements,input.Profile.QualificationPathways}})}");
        row.FrameworkId=input.FrameworkId;row.CurrencyTypeId=input.CurrencyId;row.MatrixCode=input.Code.Trim();row.Name=input.Name.Trim();row.BasicSalary=input.BasicSalary;row.EffectiveFrom=input.From.Date;row.EffectiveTo=input.To?.Date;row.IsActive=input.Active;row.OperationLogId=log.OperationLogId;
        ApplyProfile(row,input.Profile); if(input.Id==0)db.FrameworkJobMatrices.Add(row);await db.SaveChangesAsync();
        if(input.Id!=0)
        {
            db.FrameworkJobMatrixTitles.RemoveRange(await db.FrameworkJobMatrixTitles.Where(x=>x.JobMatrixId==row.JobMatrixId).ToListAsync());
            db.FrameworkJobMatrixSteps.RemoveRange(await db.FrameworkJobMatrixSteps.Where(x=>x.JobMatrixId==row.JobMatrixId).ToListAsync());
            db.FrameworkJobMatrixBenefits.RemoveRange(await db.FrameworkJobMatrixBenefits.Where(x=>x.JobMatrixId==row.JobMatrixId).ToListAsync());
            await db.SaveChangesAsync();
        }
        foreach(var name in input.Titles.Select(x=>x.Trim()))
        {
            var title=await db.FrameworkJobTitles.FirstOrDefaultAsync(x=>x.Name.ToUpper()==name.ToUpper());
            if(title==null){title=new(){Name=name,IsActive=true};db.FrameworkJobTitles.Add(title);await db.SaveChangesAsync();}
            if(!title.IsActive)return ServiceResult.Fail("An inactive title with this name already exists. Use another title.");
            db.FrameworkJobMatrixTitles.Add(new(){JobMatrixId=row.JobMatrixId,JobTitleId=title.JobTitleId});
        }
        db.FrameworkJobMatrixSteps.AddRange(input.Steps.Select(x=>new FrameworkJobMatrixStep{JobMatrixId=row.JobMatrixId,StepNumber=x.Number,JobAllowance=x.JobAllowance,BasicSalaryOverride=x.BasicSalaryOverride,IsActive=x.Active}));
        db.FrameworkJobMatrixBenefits.AddRange(input.Benefits.Select(x=>new FrameworkJobMatrixBenefit{JobMatrixId=row.JobMatrixId,BenefitName=x.Name.Trim(),Amount=x.Amount,FrequencyCode=x.Frequency}));
        await SaveRequirements(db,row.JobMatrixId,input.Profile); await SaveProfileText(db,row.JobMatrixId,input.Profile); await db.SaveChangesAsync();await tx.CommitAsync();return ServiceResult.Ok("Job matrix saved with its titles, steps and allowances.");
    }

    public async Task<ServiceResult> CreatePositionMatrixAsync(PositionMatrixInput input)
    {
        var actor=await ScopeAsync();if(!actor.Manage)throw new UnauthorizedAccessException("Position configuration permission is required.");
        if(input.Slots<1||input.Slots>100000||input.From.Year<1900||input.To<input.From.Date)return ServiceResult.Fail("Enter positive approved slots and a valid effective period.");
        await using var db=await factory.CreateDbContextAsync();await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var framework=await db.PositionFrameworks.SingleOrDefaultAsync(x=>x.FrameworkId==input.FrameworkId&&x.IsActive);
        if(framework==null)return ServiceResult.Fail("Select an active position framework.");
        if(!string.Equals(framework.Code,"NEW_PAY_FRAMEWORK",StringComparison.OrdinalIgnoreCase))
        {
            if(db.Database.IsSqlServer() && await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN COL_LENGTH('dbo.PF_PositionMatrix','SourcePositionID') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync()==0)
                return ServiceResult.Fail("Catalog Position Matrices require the PositionMatrixCatalogSources database migration before slots can be created.");
            if(input.SourcePositionId==null&&string.Equals(framework.Code,"CUSTOM",StringComparison.OrdinalIgnoreCase)&&!string.IsNullOrWhiteSpace(input.CustomPositionName))
            {
                var customName=input.CustomPositionName.Trim();
                if(customName.Length>250)return ServiceResult.Fail("Custom position name must be 250 characters or fewer.");
                if(await db.Positions.AnyAsync(x=>x.OrganisationId==actor.Org&&x.PositionFrameworkId==framework.FrameworkId&&x.PositionMatrixId==null&&x.Name==customName))return ServiceResult.Fail("This custom catalog position already exists. Select it from the list.");
                var sourceLog=await logs.CreateAsync(db,SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE,$"Create custom catalog position in organisation {actor.Org}: {customName}.");
                var created=new Position{Name=customName,PositionFrameworkId=framework.FrameworkId,OrganisationId=actor.Org,IsActive=true,IsGlobal=false,IsSalaryGivenBasedOnPostion=true,OperationLogId=sourceLog.OperationLogId};
                db.Positions.Add(created);await db.SaveChangesAsync();input=input with{SourcePositionId=created.PositionId};
            }
            var source=await db.Positions.SingleOrDefaultAsync(x=>x.PositionId==input.SourcePositionId&&(x.OrganisationId==actor.Org||x.IsGlobal)&&x.PositionMatrixId==null&&x.IsActive!=false);
            if(source==null)return ServiceResult.Fail("Select an active catalog position to create a Legacy or Custom position matrix.");
            if(source.PositionFrameworkId!=framework.FrameworkId)return ServiceResult.Fail("The selected catalog position belongs to a different framework.");
            if(await db.PositionMatrices.AnyAsync(x=>x.OrganisationId==actor.Org&&x.SourcePositionId==source.PositionId&&x.IsActive&&(!input.To.HasValue||x.EffectiveFrom<=input.To.Value)&&(!x.EffectiveTo.HasValue||x.EffectiveTo>=input.From.Date)))return ServiceResult.Fail("An overlapping position matrix already exists for this catalog position.");
            var catalogLog=await logs.CreateAsync(db,SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE,$"Create position matrix in organisation {actor.Org}: catalog position {source.PositionId}, slots {input.Slots}.");
            var pm=new PositionMatrix{OrganisationId=actor.Org,SourcePositionId=source.PositionId,ApprovedSlots=input.Slots,EffectiveFrom=input.From.Date,EffectiveTo=input.To?.Date,IsActive=true,OperationLogId=catalogLog.OperationLogId};
            db.PositionMatrices.Add(pm);await db.SaveChangesAsync();
            db.FrameworkPositionMatrixHistories.Add(new(){PositionMatrixId=pm.PositionMatrixId,NewApprovedSlots=input.Slots,ChangeReason="Initial position matrix",ChangedAt=DateTime.UtcNow,OperationLogId=catalogLog.OperationLogId});
            var salary=await db.PositionBasicSalaries.Where(x=>x.PositionId==source.PositionId&&x.IsValid).OrderByDescending(x=>x.EffectiveDate).FirstOrDefaultAsync();
            for(var slot=0;slot<input.Slots;slot++){var position=new Position{Name=source.Name,DhivehiName=source.DhivehiName,Descriptions=source.Descriptions,PositionFrameworkId=framework.FrameworkId,PositionMatrixId=pm.PositionMatrixId,PositionTypeId=source.PositionTypeId,PositionRankId=source.PositionRankId,PositionClassificationId=source.PositionClassificationId,OrganisationId=actor.Org,IsActive=true,IsGlobal=false,IsSalaryGivenBasedOnPostion=source.IsSalaryGivenBasedOnPostion,OperationLogId=catalogLog.OperationLogId};if(salary!=null)position.PositionBasicSalaries.Add(new(){Amount=salary.Amount,EffectiveDate=salary.EffectiveDate,IsValid=true,OperationLogId=catalogLog.OperationLogId});db.Positions.Add(position);}
            await db.SaveChangesAsync();await tx.CommitAsync();return ServiceResult.Ok($"Position matrix created from {source.Name} with {input.Slots} vacant slot(s).");
        }
        var matrix=await db.FrameworkJobMatrices.SingleOrDefaultAsync(x=>x.JobMatrixId==input.JobMatrixId&&x.IsActive);
        if(matrix?.FrameworkId==null||matrix.CurrencyTypeId==null||!await db.PositionFrameworks.AnyAsync(x=>x.FrameworkId==matrix.FrameworkId&&x.IsActive)||matrix.EffectiveFrom>input.From.Date||matrix.EffectiveTo.HasValue&&(!input.To.HasValue||input.To.Value.Date>matrix.EffectiveTo))return ServiceResult.Fail("Select an active job matrix and dates within its effective period.");
        if(!await db.FrameworkJobMatrixTitles.AnyAsync(x=>x.JobMatrixId==matrix.JobMatrixId&&x.JobTitleId==input.TitleId)||!await db.FrameworkJobTitles.AnyAsync(x=>x.JobTitleId==input.TitleId&&x.IsActive))return ServiceResult.Fail("Select an allowed title belonging to this job matrix.");
        var step=await db.FrameworkJobMatrixSteps.SingleOrDefaultAsync(x=>x.JobMatrixStepId==input.JobMatrixStepId&&x.JobMatrixId==matrix.JobMatrixId&&x.IsActive);
        if(step==null)return ServiceResult.Fail("Select an active pay step belonging to this Job Matrix.");
        if(await db.PositionMatrices.AnyAsync(x=>x.OrganisationId==actor.Org&&x.JobMatrixId==matrix.JobMatrixId&&x.JobTitleId==input.TitleId&&x.IsActive&&(!input.To.HasValue||x.EffectiveFrom<=input.To.Value)&&(!x.EffectiveTo.HasValue||x.EffectiveTo>=input.From.Date)))return ServiceResult.Fail("An overlapping position matrix already exists for this title.");
        var title=await db.FrameworkJobTitles.SingleAsync(x=>x.JobTitleId==input.TitleId);
        var log=await logs.CreateAsync(db,SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE,$"Create position matrix in organisation {actor.Org}: job matrix {matrix.JobMatrixId}, title {input.TitleId}, slots {input.Slots}.");
        var positionMatrix=new PositionMatrix{OrganisationId=actor.Org,JobMatrixId=matrix.JobMatrixId,JobTitleId=input.TitleId,JobMatrixStepId=step.JobMatrixStepId,ApprovedSlots=input.Slots,EffectiveFrom=input.From.Date,EffectiveTo=input.To?.Date,IsActive=true,OperationLogId=log.OperationLogId};
        db.PositionMatrices.Add(positionMatrix);await db.SaveChangesAsync();
        db.FrameworkPositionMatrixHistories.Add(new(){PositionMatrixId=positionMatrix.PositionMatrixId,NewApprovedSlots=input.Slots,ChangeReason="Initial position matrix",ChangedAt=DateTime.UtcNow,OperationLogId=log.OperationLogId});
        var name=$"{title.Name} · {matrix.MatrixCode}";
        if(name.Length>250)return ServiceResult.Fail("The title and matrix code produce a position name longer than 250 characters. Shorten the title or code.");
        for(var slot=0;slot<input.Slots;slot++)
            db.Positions.Add(new(){Name=name,PositionFrameworkId=matrix.FrameworkId,PositionMatrixId=positionMatrix.PositionMatrixId,OrganisationId=actor.Org,IsActive=true,IsGlobal=false,IsSalaryGivenBasedOnPostion=true,OperationLogId=log.OperationLogId});
        await db.SaveChangesAsync();await tx.CommitAsync();return ServiceResult.Ok($"Position matrix created with {input.Slots} positions available for staff assignment through the existing approval flow.");
    }

    public async Task<ServiceResult> UpdatePositionMatrixAsync(UpdatePositionMatrixInput input)
    {
        var actor=await ScopeAsync();if(!actor.Manage)throw new UnauthorizedAccessException("Position configuration permission is required.");
        if(input.PositionMatrixId<=0||input.ApprovedSlots<1||input.ApprovedSlots>100000)return ServiceResult.Fail("Enter valid approved staffing slots (1–100,000).");
        var reason=string.IsNullOrWhiteSpace(input.ChangeReason)?"Updated position matrix slots":input.ChangeReason.Trim();
        if(reason.Length>500)return ServiceResult.Fail("Change reason must be 500 characters or fewer.");

        await using var db=await factory.CreateDbContextAsync();await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var pm=await db.PositionMatrices.SingleOrDefaultAsync(x=>x.PositionMatrixId==input.PositionMatrixId&&x.OrganisationId==actor.Org&&x.IsActive);
        if(pm==null)return ServiceResult.Fail("Position matrix not found in your organisation.");

        var jm=pm.JobMatrixId.HasValue?await db.FrameworkJobMatrices.SingleOrDefaultAsync(x=>x.JobMatrixId==pm.JobMatrixId.Value&&x.IsActive):null;
        if(pm.JobMatrixId.HasValue&&jm?.FrameworkId==null)return ServiceResult.Fail("The linked job matrix is inactive or unavailable.");
        if(input.EffectiveTo.HasValue&&(input.EffectiveTo.Value.Date<pm.EffectiveFrom||(jm?.EffectiveTo.HasValue==true&&input.EffectiveTo.Value.Date>jm.EffectiveTo.Value)))
            return ServiceResult.Fail("Effective end date must fall within the job matrix effective period.");

        var today=DateTime.UtcNow.AddHours(5).Date;
        var existingPositions=await db.Positions.Where(p=>p.PositionMatrixId==pm.PositionMatrixId&&p.OrganisationId==actor.Org&&p.IsActive!=false).OrderBy(p=>p.PositionId).ToListAsync();
        var existingIds=existingPositions.Select(p=>p.PositionId).ToList();
        var occupiedIds=(await db.JobPositions.Where(x=>existingIds.Contains(x.PositionId)&&x.Job.OrganisationID==actor.Org&&x.JobPositionStateId==4&&x.FromDate<=today&&(!x.ToDate.HasValue||x.ToDate>today)&&x.Job.JobStateId==4&&x.Job.JoinedDate<=today&&(!x.Job.TerminatedDate.HasValue||x.Job.TerminatedDate>today)).Select(x=>x.PositionId).Distinct().ToListAsync()).ToHashSet();

        if(input.ApprovedSlots<occupiedIds.Count)
            return ServiceResult.Fail($"Cannot reduce approved slots to {input.ApprovedSlots}; {occupiedIds.Count} slot(s) are currently occupied by active staff.");

        var source=pm.SourcePositionId.HasValue?await db.Positions.SingleAsync(x=>x.PositionId==pm.SourcePositionId.Value):null;
        var title=pm.JobTitleId.HasValue?await db.FrameworkJobTitles.SingleAsync(x=>x.JobTitleId==pm.JobTitleId.Value):null;
        var positionName=source?.Name??$"{title!.Name} · {jm!.MatrixCode}";
        var previousSlots=pm.ApprovedSlots;
        var log=await logs.CreateAsync(db,SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE,$"Update position matrix #{pm.PositionMatrixId} in org {actor.Org}: slots {previousSlots} -> {input.ApprovedSlots}; reason: {reason}.");

        if(input.ApprovedSlots>existingPositions.Count)
        {
            var toAdd=input.ApprovedSlots-existingPositions.Count;
            for(var i=0;i<toAdd;i++)
            {
                db.Positions.Add(new Position
                {
                    Name=positionName,
                    PositionFrameworkId=source?.PositionFrameworkId??jm!.FrameworkId,
                    PositionMatrixId=pm.PositionMatrixId,
                    OrganisationId=actor.Org,
                    IsActive=true,
                    IsGlobal=false,
                    IsSalaryGivenBasedOnPostion=source?.IsSalaryGivenBasedOnPostion??true,
                    OperationLogId=log.OperationLogId
                });
            }
        }
        else if(input.ApprovedSlots<existingPositions.Count)
        {
            var toRemove=existingPositions.Count-input.ApprovedSlots;
            var freeSlots=existingPositions.Where(p=>!occupiedIds.Contains(p.PositionId)).OrderByDescending(p=>p.PositionId).Take(toRemove).ToList();
            if(freeSlots.Count<toRemove)return ServiceResult.Fail("Not enough unoccupied slots available to reduce approved slots.");
            foreach(var free in freeSlots){free.IsActive=false;free.OperationLogId=log.OperationLogId;}
        }

        pm.ApprovedSlots=input.ApprovedSlots;
        pm.EffectiveTo=input.EffectiveTo?.Date;
        pm.OperationLogId=log.OperationLogId;
        db.FrameworkPositionMatrixHistories.Add(new FrameworkPositionMatrixHistory
        {
            PositionMatrixId=pm.PositionMatrixId,
            PreviousApprovedSlots=previousSlots,
            NewApprovedSlots=input.ApprovedSlots,
            ChangeReason=reason,
            ChangedAt=DateTime.UtcNow,
            OperationLogId=log.OperationLogId
        });

        await db.SaveChangesAsync();await tx.CommitAsync();
        var delta=input.ApprovedSlots-previousSlots;
        var summary=delta>0?$"Added {delta} extra position slot(s) (total {input.ApprovedSlots}).":delta<0?$"Reduced position slots by {-delta} (total {input.ApprovedSlots}).":$"Updated position matrix ({input.ApprovedSlots} slots).";
        return ServiceResult.Ok(summary);
    }
}
