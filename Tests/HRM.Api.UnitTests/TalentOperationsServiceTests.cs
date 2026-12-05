using System.Text;
using HRM.Models;
using HRM.Services;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class TalentOperationsServiceTests
{
    [Fact]
    public async Task Reminder_processor_creates_one_daily_notification_for_pending_evaluator()
    {
        var factory = new QueryFactory(); var now = new DateTime(2026, 11, 29, 6, 0, 0, DateTimeKind.Utc);
        await using (var db = factory.CreateDbContext())
        {
            var userOrganisation = new UserOrganisation { UserOrganisationID = 1, BusinessEntityID = 10 };
            db.UserOrganisations.Add(userOrganisation);
            db.Users.Add(new User { UserId = 50, BusinessEntityID = 100, UserOrganisation = userOrganisation, UserOrganisationId = 1, Username = "reviewer",
                Email = "reviewer@example.test", ApplicationName = "HRM", IsActive = true });
            db.TalentCycles.Add(new TalentAssessmentCycle { AssessmentCycleId = 1, OrganisationId = 10, Name = "Annual Review", PeriodStart = now.Date.AddMonths(-10),
                PeriodEnd = now.Date, SubmissionDeadline = now.Date.AddDays(2), Status = "InProgress" });
            db.TalentAssessments.Add(new TalentAssessment { AssessmentId = 1, AssessmentCycleId = 1, OrganisationId = 10, IndividualId = 200, JobId = 300, AssessmentFrameworkVersionId = 1,
                Evaluators = [new() { OrganisationId = 10, EvaluatorIndividualId = 100, SourceType = "DirectSupervisor", Status = "Assigned" }] });
            await db.SaveChangesAsync();
        }
        var processor = new TalentReminderProcessor(factory);
        Assert.Equal(1, await processor.RunAsync(now));
        Assert.Equal(0, await processor.RunAsync(now.AddHours(2)));
        await using var verify = factory.CreateDbContext(); var notification = await verify.StaffNotifications.SingleAsync();
        Assert.Equal("Talent", notification.Kind); Assert.Equal("/online/talent/assessments/1", notification.Url);
    }

    [Fact]
    public async Task Cycle_export_is_tenant_scoped_and_contains_assessment_results()
    {
        var factory = new QueryFactory(); var access = new FakeAccess(); access.Actor!.IsHRManager = true;
        await using (var db = factory.CreateDbContext())
        {
            db.Individuals.Add(new Individual { BusinessEntityId = 200, FirstNameEnglish = "Mariyam", LastNameEnglish = "Ahmed" });
            db.TalentCycles.Add(new TalentAssessmentCycle { AssessmentCycleId = 1, OrganisationId = 10, Name = "Annual Review 2026", PeriodStart = new(2026, 1, 1), PeriodEnd = new(2026, 12, 31), SubmissionDeadline = new(2027, 1, 31) });
            db.TalentAssessments.Add(new TalentAssessment { AssessmentId = 1, AssessmentCycleId = 1, OrganisationId = 10, IndividualId = 200, JobId = 300, AssessmentFrameworkVersionId = 1,
                Status = "Finalised", PerformanceScorePercent = 84, PotentialScorePercent = 82, PerformanceBand = "High", PotentialBand = "High", RecommendedBoxNumber = 9 });
            db.TalentMatrixCategories.Add(new TalentMatrixCategory { MatrixCategoryId = 1, MatrixConfigurationId = 1, OrganisationId = 10, BoxNumber = 9, Code = "BOX_9", Name = "Top Talent",
                PerformanceBand = "High", PotentialBand = "High", ColorHex = "#000000", Description = "Top talent" });
            await db.SaveChangesAsync();
        }
        var export = await new TalentOperationsService(factory, access).ExportCycleCsvAsync(1);
        var csv = Encoding.UTF8.GetString(export.Content);
        Assert.Contains("Mariyam Ahmed", csv); Assert.Contains("\"84\",\"82\"", csv); Assert.Contains("Top Talent", csv);
    }
}
