using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRM.Models;

public sealed class ProjectMapping : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> b)
    {
        b.ToTable("PR_Projects");
        b.HasKey(x => x.ProjectId);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Reference).HasMaxLength(50).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.ProjectManagerName).HasMaxLength(200);
        b.Property(x => x.Status).HasMaxLength(50);
        b.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.OrganisationStructure).WithMany().HasForeignKey(x => x.OrganisationStructureId).OnDelete(DeleteBehavior.SetNull);
        b.HasMany(x => x.Members).WithOne(x => x.Project).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Tasks).WithOne(x => x.Project).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.OrganisationId, x.Status });
        b.HasIndex(x => x.OrganisationStructureId);
    }
}

public sealed class ProjectMemberMapping : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> b)
    {
        b.ToTable("PR_ProjectMembers");
        b.HasKey(x => x.ProjectMemberId);
        b.Property(x => x.StaffName).HasMaxLength(200);
        b.Property(x => x.Role).HasMaxLength(100);
        b.Property(x => x.Remarks).HasMaxLength(1000);
        b.HasIndex(x => new { x.ProjectId, x.StaffId });
    }
}

public sealed class ProjectAssignmentHistoryMapping : IEntityTypeConfiguration<ProjectAssignmentHistory>
{
    public void Configure(EntityTypeBuilder<ProjectAssignmentHistory> b)
    {
        b.ToTable("PR_ProjectAssignmentHistories");
        b.HasKey(x => x.HistoryId);
        b.Property(x => x.Action).HasMaxLength(30).IsRequired();
        b.Property(x => x.Details).HasMaxLength(1000);
        b.HasIndex(x => new { x.ProjectId, x.PerformedAt });
        b.HasIndex(x => x.StaffId);
    }
}

public sealed class ProjectTaskMapping : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> b)
    {
        b.ToTable("PR_ProjectTasks");
        b.HasKey(x => x.TaskId);
        b.Property(x => x.TaskReference).HasMaxLength(50).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.AssignedStaffName).HasMaxLength(200);
        b.Property(x => x.Status).HasMaxLength(50);
        b.Property(x => x.Priority).HasMaxLength(20);
        b.Property(x => x.Remarks).HasMaxLength(1000);
        b.HasOne(x => x.ParentTask).WithMany(x => x.SubTasks).HasForeignKey(x => x.ParentTaskId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProjectId, x.Status });
        b.HasIndex(x => x.ParentTaskId);
        b.HasIndex(x => x.AssignedStaffId);
    }
}

public sealed class ProjectTaskCommentMapping : IEntityTypeConfiguration<ProjectTaskComment>
{
    public void Configure(EntityTypeBuilder<ProjectTaskComment> b)
    {
        b.ToTable("PR_ProjectTaskComments");
        b.HasKey(x => x.CommentId);
        b.Property(x => x.AuthorName).HasMaxLength(200).IsRequired();
        b.Property(x => x.CommentText).HasMaxLength(2000).IsRequired();
        b.HasOne(x => x.Task).WithMany(x => x.Comments).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.TaskId, x.CreatedAtUtc });
    }
}

public sealed class ProjectTaskDependencyMapping : IEntityTypeConfiguration<ProjectTaskDependency>
{
    public void Configure(EntityTypeBuilder<ProjectTaskDependency> b)
    {
        b.ToTable("PR_ProjectTaskDependencies");
        b.HasKey(x => new { x.TaskId, x.DependsOnTaskId });
        b.HasOne(x => x.Task).WithMany(x => x.Dependencies).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.DependsOnTask).WithMany(x => x.DependentTasks).HasForeignKey(x => x.DependsOnTaskId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.DependsOnTaskId);
    }
}

public sealed class EvaluationMapping : IEntityTypeConfiguration<Evaluation>
{
    public void Configure(EntityTypeBuilder<Evaluation> b)
    {
        b.ToTable("EV_Evaluations");
        b.HasKey(x => x.EvaluationId);
        b.Property(x => x.StaffName).HasMaxLength(200);
        b.Property(x => x.Designation).HasMaxLength(150);
        b.Property(x => x.DepartmentName).HasMaxLength(150);
        b.Property(x => x.TeamName).HasMaxLength(150);
        b.Property(x => x.EvaluatorName).HasMaxLength(200);
        b.Property(x => x.Period).HasMaxLength(100);
        b.Property(x => x.TemplateName).HasMaxLength(100);
        b.Property(x => x.OverallRating).HasColumnType("decimal(3,1)");
        b.Property(x => x.Status).HasMaxLength(50);
        b.Property(x => x.GeneralComments).HasMaxLength(2000);
        b.Property(x => x.Achievements).HasMaxLength(1000);
        b.Property(x => x.Strengths).HasMaxLength(1000);
        b.Property(x => x.AreasForImprovement).HasMaxLength(1000);
        b.Property(x => x.TrainingRecommendations).HasMaxLength(1000);
        b.Property(x => x.DevelopmentObjectives).HasMaxLength(1000);
        b.Property(x => x.Goals).HasMaxLength(1000);
        b.Property(x => x.ProjectContributions).HasMaxLength(2000);
        b.Property(x => x.FinalisedBy).HasMaxLength(200);
        b.Property(x => x.AcknowledgedBy).HasMaxLength(200);
        b.Property(x => x.AcknowledgementComments).HasMaxLength(1000);
        b.HasMany(x => x.Scores).WithOne(x => x.Evaluation).HasForeignKey(x => x.EvaluationId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.OrganisationId, x.StaffId });
    }
}

public sealed class EvaluationScoreMapping : IEntityTypeConfiguration<EvaluationScore>
{
    public void Configure(EntityTypeBuilder<EvaluationScore> b)
    {
        b.ToTable("EV_EvaluationScores");
        b.HasKey(x => x.ScoreId);
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.CriteriaName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Weight).HasColumnType("decimal(4,2)");
        b.Property(x => x.Comments).HasMaxLength(500);
        b.HasIndex(x => x.EvaluationId);
    }
}

public partial class HrmTeContext
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<ProjectTaskComment> ProjectTaskComments => Set<ProjectTaskComment>();
    public DbSet<ProjectTaskDependency> ProjectTaskDependencies => Set<ProjectTaskDependency>();
    public DbSet<ProjectAssignmentHistory> ProjectAssignmentHistories => Set<ProjectAssignmentHistory>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<EvaluationScore> EvaluationScores => Set<EvaluationScore>();
}
