using HRM.Application.Services.EmploymentPolicies;
using HRM.Core.DTOs.EmploymentPolicies;
using Xunit;

namespace HRM.Api.UnitTests.EmploymentPolicies;

public sealed class SoeEmploymentPolicyScenarioTests
{
    private static (EmploymentPolicyEngine Engine, CommercialEmploymentService Commercial) CreateServices()
    {
        var engine = new EmploymentPolicyEngine();
        var commercial = new CommercialEmploymentService(engine);
        return (engine, commercial);
    }

    [Fact]
    public async Task ScenarioA_GovernmentOrganisation_RetainsCivilServiceBaseline()
    {
        var (engine, _) = CreateServices();
        var csDraft = await engine.CreateOrUpdateDraftAsync(10, new EmploymentPolicyDto
        {
            PolicyCode = "GOV_CS_BASE",
            PolicyName = "Civil Service Baseline",
            PolicyType = EmploymentPolicyType.Payroll,
            ScopeLevel = PolicyScopeLevel.OrganisationFramework,
            TargetRegime = EmploymentRegimeType.CivilService,
            Parameters = new() { ["SalaryProgression"] = "FixedStep", ["PayrollCycle"] = "Monthly" }
        }, actorUserId: 1);
        await engine.ActivatePolicyAsync(10, csDraft.PolicyId, actorUserId: 1);

        var resolved = await engine.ResolveAsync(new EmploymentPolicyContext
        {
            OrganisationId = 10,
            EmploymentRegime = EmploymentRegimeType.CivilService,
            PolicyType = EmploymentPolicyType.Payroll
        });

        Assert.Equal("GOV_CS_BASE", resolved.PolicyCode);
        Assert.Equal("FixedStep", resolved.Parameters["SalaryProgression"]);
    }

    [Fact]
    public void ScenarioB_SoeCorporateEmployee_BandBenefitsAndBonus()
    {
        var (_, commercial) = CreateServices();
        var band = commercial.SaveSalaryBand(20, new CorporateSalaryBandDto
        {
            GradeCode = "CORP-G5",
            GradeName = "Senior Analyst",
            MinimumSalary = 20000m,
            MaximumSalary = 30000m,
            CurrencyCode = "MVR"
        });

        var eval = commercial.EvaluateSalaryAgainstBand(20, band.SalaryBandId, 26000m);
        Assert.True(eval.WithinBand);
        Assert.False(eval.RequiresExceptionApproval);

        var benefit = commercial.SaveBenefitPlan(20, new BenefitPlanDto
        {
            PlanCode = "MED_FAMILY",
            Name = "SOE Family Medical Insurance",
            CoverageLimit = 250000m,
            IncludesDependants = true,
            EligibleRegime = EmploymentRegimeType.Corporate
        });
        Assert.True(benefit.IncludesDependants);

        var scheme = commercial.SaveIncentiveScheme(20, new IncentiveSchemeDto
        {
            SchemeCode = "ANNUAL_PERF",
            Name = "Annual Performance Bonus",
            CalculationFormula = "BASIC * 0.15",
            ManagementApprovalLimit = 50000m
        });
        var alloc = commercial.CalculateAndRouteIncentive(20, scheme.SchemeId, individualId: 101, jobId: 201, amount: 25000m, currencyCode: "MVR");
        Assert.Equal(25000m, alloc.CalculatedAmount);
        Assert.False(alloc.RequiresBoardApproval);
    }

    [Fact]
    public async Task ScenarioC_TwoSoes_IndependentPoliciesAndIsolation()
    {
        var (engine, _) = CreateServices();
        var soe1 = await engine.CreateOrUpdateDraftAsync(101, new EmploymentPolicyDto
        {
            PolicyCode = "SOE1_LEAVE",
            PolicyName = "SOE 1 Leave",
            PolicyType = EmploymentPolicyType.Leave,
            Parameters = new() { ["AnnualLeaveDays"] = "30" }
        }, 1);
        await engine.ActivatePolicyAsync(101, soe1.PolicyId, 1);

        var soe2 = await engine.CreateOrUpdateDraftAsync(102, new EmploymentPolicyDto
        {
            PolicyCode = "SOE2_LEAVE",
            PolicyName = "SOE 2 Leave",
            PolicyType = EmploymentPolicyType.Leave,
            Parameters = new() { ["AnnualLeaveDays"] = "35" }
        }, 2);
        await engine.ActivatePolicyAsync(102, soe2.PolicyId, 2);

        var r1 = await engine.ResolveAsync(new EmploymentPolicyContext { OrganisationId = 101, PolicyType = EmploymentPolicyType.Leave });
        var r2 = await engine.ResolveAsync(new EmploymentPolicyContext { OrganisationId = 102, PolicyType = EmploymentPolicyType.Leave });

        Assert.Equal("30", r1.Parameters["AnnualLeaveDays"]);
        Assert.Equal("35", r2.Parameters["AnnualLeaveDays"]);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => engine.ActivatePolicyAsync(102, soe1.PolicyId, 2));
    }

    [Fact]
    public async Task ScenarioD_MultipleEmploymentRegimes_ResolvedIndependently()
    {
        var (engine, _) = CreateServices();
        foreach (var (regime, code, ot) in new[]
        {
            (EmploymentRegimeType.Corporate, "REG_CORP", "1.5"),
            (EmploymentRegimeType.Executive, "REG_EXEC", "0"),
            (EmploymentRegimeType.Contractual, "REG_CTR", "1.25"),
            (EmploymentRegimeType.Seasonal, "REG_SEAS", "1.75")
        })
        {
            var p = await engine.CreateOrUpdateDraftAsync(30, new EmploymentPolicyDto
            {
                PolicyCode = code,
                PolicyName = code,
                PolicyType = EmploymentPolicyType.Attendance,
                ScopeLevel = PolicyScopeLevel.EmploymentRegime,
                TargetRegime = regime,
                Parameters = new() { ["OvertimeMultiplier"] = ot }
            }, 1);
            await engine.ActivatePolicyAsync(30, p.PolicyId, 1);
        }

        var exec = await engine.ResolveAsync(new EmploymentPolicyContext { OrganisationId = 30, EmploymentRegime = EmploymentRegimeType.Executive, PolicyType = EmploymentPolicyType.Attendance });
        var seasonal = await engine.ResolveAsync(new EmploymentPolicyContext { OrganisationId = 30, EmploymentRegime = EmploymentRegimeType.Seasonal, PolicyType = EmploymentPolicyType.Attendance });

        Assert.Equal("0", exec.Parameters["OvertimeMultiplier"]);
        Assert.Equal("1.75", seasonal.Parameters["OvertimeMultiplier"]);
    }

    [Fact]
    public void ScenarioE_PerformanceBasedMeritIncrement_RequiresApprovalAndBudget()
    {
        var (_, commercial) = CreateServices();
        commercial.SaveBudget(40, new WorkforceBudgetDto { FiscalYear = DateTime.UtcNow.Year, ApprovedHeadcount = 100, ActualHeadcount = 95, ApprovedPayrollBudget = 1000000m, CommittedPayrollCost = 900000m });

        // Unapproved performance cannot trigger increment
        Assert.Throws<InvalidOperationException>(() => commercial.ProposeMeritIncrement(40, new MeritIncrementProposalDto
        {
            JobId = 1, IndividualId = 1, CurrentSalary = 20000m, ProposedSalary = 22000m, PerformanceApproved = false
        }));

        var prop = commercial.ProposeMeritIncrement(40, new MeritIncrementProposalDto
        {
            JobId = 1, IndividualId = 1, CurrentSalary = 20000m, ProposedSalary = 20500m, PerformanceRating = 4.5m, PerformanceApproved = true
        });
        Assert.True(prop.BudgetValidated);
        var approved = commercial.ApproveMeritIncrement(40, prop.ProposalId, approverUserId: 99);
        Assert.True(approved.IsApproved);
    }

    [Fact]
    public void ScenarioF_ExecutiveBonusExceedingManagementLimit_RoutesToBoard()
    {
        var (_, commercial) = CreateServices();
        var scheme = commercial.SaveIncentiveScheme(50, new IncentiveSchemeDto
        {
            SchemeCode = "EXEC_KPI",
            Name = "Executive KPI Bonus",
            CalculationFormula = "BASIC * 0.50",
            ManagementApprovalLimit = 50000m,
            RequiresBoardApprovalAboveLimit = true
        });

        var alloc = commercial.CalculateAndRouteIncentive(50, scheme.SchemeId, individualId: 10, jobId: 20, amount: 120000m, currencyCode: "MVR");
        Assert.True(alloc.RequiresBoardApproval);
        Assert.Equal(GovernanceApprovalLevel.BoardOfDirectors, alloc.RequiredApprovalLevel);
        Assert.Equal("PendingBoardApproval", alloc.ApprovalStatus);
    }

    [Fact]
    public void ScenarioG_BackdatedPolicyChange_PreservesOriginalPayrollAndCreatesRetroDelta()
    {
        var (engine, _) = CreateServices();
        var preview = engine.CalculateBackdatedRetroactiveDelta(originalPayrollRunId: 404, originalAmount: 20000m, newPolicyAmount: 22500m, currencyCode: "MVR");
        Assert.True(preview.OriginalPayrollRemainsImmutable);
        Assert.Equal(2500m, preview.RetroactiveAdjustmentDelta);
    }

    [Fact]
    public void ScenarioH_CorporateGroup_ConsolidatedReportingWithoutIndividualSalaryLeakage()
    {
        var (_, commercial) = CreateServices();
        commercial.SaveBudget(200, new WorkforceBudgetDto { FiscalYear = 2026, ActualHeadcount = 20, CommittedPayrollCost = 400000m });
        commercial.SaveBudget(201, new WorkforceBudgetDto { FiscalYear = 2026, ActualHeadcount = 150, CommittedPayrollCost = 2100000m });
        commercial.SaveBudget(202, new WorkforceBudgetDto { FiscalYear = 2026, ActualHeadcount = 80, CommittedPayrollCost = 1100000m });

        var grp = commercial.CreateCorporateGroup("National Holding Group", holdingOrgId: 200, subsidiaryOrgIds: [201, 202]);
        var report = commercial.GetConsolidatedGroupReport(grp.GroupId, 2026);

        Assert.Equal(2, report.SubsidiaryCount);
        Assert.Equal(250, report.TotalHeadcount);
        Assert.Equal(3600000m, report.ConsolidatedPayrollCommitment);
        Assert.False(report.ContainsIndividualSalaryDetails);
    }

    [Fact]
    public void ScenarioI_ContractRenewal_PreservesOriginalSignedContract()
    {
        var (_, commercial) = CreateServices();
        var original = commercial.CreateContract(60, new EmploymentContractDto
        {
            IndividualId = 500, JobId = 600, ContractType = "FixedTerm", BaseSalary = 18000m, StartDate = new DateTime(2025, 1, 1), EndDate = new DateTime(2025, 12, 31)
        });
        commercial.AdvanceContractStatus(60, original.ContractId, ContractLifecycleStatus.Active);

        var renewed = commercial.RenewOrAmendContract(60, original.ContractId, newBaseSalary: 21000m, newStartDate: new DateTime(2026, 1, 1), newEndDate: new DateTime(2026, 12, 31));

        Assert.Equal(18000m, original.BaseSalary);
        Assert.Equal(1, original.VersionNumber);
        Assert.Equal(2, renewed.VersionNumber);
        Assert.Equal(original.ContractId, renewed.SupersedesContractId);
        Assert.Equal(21000m, renewed.BaseSalary);
    }

    [Fact]
    public async Task ScenarioJ_StatutoryPolicyConflict_RejectsActivationAndAuditsAttempt()
    {
        var (engine, _) = CreateServices();
        await engine.SaveRuleAsync(new JurisdictionComplianceRuleDto
        {
            JurisdictionCode = "MV",
            PolicyType = EmploymentPolicyType.Leave,
            RuleCode = "MV_MIN_ANNUAL_LEAVE",
            ParameterKey = "AnnualLeaveDays",
            ConstraintOperator = "Min",
            RequiredValue = 30m,
            LegalSourceReference = "Employment Act Configurable Baseline",
            IsMandatory = true
        });

        var violatingDraft = await engine.CreateOrUpdateDraftAsync(70, new EmploymentPolicyDto
        {
            PolicyCode = "LOW_LEAVE",
            PolicyName = "Sub-Statutory Leave Policy",
            PolicyType = EmploymentPolicyType.Leave,
            JurisdictionCode = "MV",
            Parameters = new() { ["AnnualLeaveDays"] = "15" }
        }, actorUserId: 7);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => engine.ActivatePolicyAsync(70, violatingDraft.PolicyId, actorUserId: 7));
        Assert.Contains("MV_MIN_ANNUAL_LEAVE", ex.Message);
        Assert.Contains(engine.GetAuditTrail(70), a => a.Action == "POLICY_ACTIVATION_REJECTED");
    }

    [Fact]
    public void ScenarioK_FinalSettlement_ExcludesDisputedLiabilitiesAndEnforcesHrThenFinanceApproval()
    {
        var (_, commercial) = CreateServices();
        var settlement = commercial.CalculateFinalSettlement(80, individualId: 10, jobId: 20, "Resignation", "MVR",
        [
            new() { ComponentCode = "SALARY", Description = "Prorated Salary", Amount = 15000m, IsDeduction = false },
            new() { ComponentCode = "LEAVE_ENC", Description = "Leave Encashment", Amount = 10000m, IsDeduction = false },
            new() { ComponentCode = "LOAN_1", Description = "Approved Staff Loan", Amount = 4000m, IsDeduction = true, IsApprovedLiability = true },
            new() { ComponentCode = "DISPUTED_DMG", Description = "Disputed Asset Claim", Amount = 3000m, IsDeduction = true, IsDisputed = true }
        ]);

        Assert.Equal(25000m, settlement.TotalEarnings);
        Assert.Equal(4000m, settlement.TotalApprovedDeductions);
        Assert.Equal(21000m, settlement.NetSettlementAmount);
        Assert.Single(settlement.ExcludedDisputedItems);

        // Finance cannot approve before HR
        Assert.Throws<InvalidOperationException>(() => commercial.ApproveFinalSettlement(80, settlement.SettlementId, isFinanceApproval: true));

        commercial.ApproveFinalSettlement(80, settlement.SettlementId, isFinanceApproval: false);
        var final = commercial.ApproveFinalSettlement(80, settlement.SettlementId, isFinanceApproval: true);
        Assert.Equal("ApprovedForPayroll", final.Status);
    }

    [Fact]
    public async Task ScenarioL_SecurityIsolation_BlocksCrossOrgModificationAndUnsafeFormulas()
    {
        var (engine, commercial) = CreateServices();
        var org1Band = commercial.SaveSalaryBand(90, new CorporateSalaryBandDto { GradeCode = "G1", GradeName = "Band 1", MinimumSalary = 10000m, MaximumSalary = 20000m });

        Assert.Throws<KeyNotFoundException>(() => commercial.EvaluateSalaryAgainstBand(91, org1Band.SalaryBandId, 15000m));
        Assert.Throws<UnauthorizedAccessException>(() => commercial.SaveSalaryBand(91, new CorporateSalaryBandDto { SalaryBandId = org1Band.SalaryBandId, GradeCode = "HACK", MinimumSalary = 1, MaximumSalary = 2 }));

        // Unsafe formula containing SQL/C# injection is strictly blocked
        Assert.False(engine.ValidateSafeFormulaExpression("BASIC; DROP TABLE Users;", out _));
        Assert.Throws<InvalidOperationException>(() => commercial.SaveIncentiveScheme(90, new IncentiveSchemeDto { SchemeCode = "BAD", Name = "Bad", CalculationFormula = "System.Diagnostics.Process.Start(\"cmd\")" }));

        var p = await engine.CreateOrUpdateDraftAsync(90, new EmploymentPolicyDto { PolicyCode = "ORG90", PolicyName = "Org 90", PolicyType = EmploymentPolicyType.Payroll }, 1);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => engine.CreateOrUpdateDraftAsync(91, new EmploymentPolicyDto { PolicyId = p.PolicyId, PolicyCode = "ORG90", PolicyName = "Tamper" }, 2));
    }
}
