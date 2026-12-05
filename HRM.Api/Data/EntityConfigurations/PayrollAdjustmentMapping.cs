using HRM.Models.Payroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRM.Models;

public sealed class PayrollAdjustmentMapping :
    IEntityTypeConfiguration<PayComponentPeriodPolicy>,
    IEntityTypeConfiguration<PayComponentPolicy>,
    IEntityTypeConfiguration<EmployeeRemunerationHistory>,
    IEntityTypeConfiguration<RemunerationRevision>,
    IEntityTypeConfiguration<RemunerationRevisionItem>,
    IEntityTypeConfiguration<PayrollAdjustmentDetail>,
    IEntityTypeConfiguration<AdjustmentReason>,
    IEntityTypeConfiguration<PayrollAdjustmentApproval>,
    IEntityTypeConfiguration<PayrollCalculationSnapshot>,
    IEntityTypeConfiguration<RemunerationChangeOutbox>
{
    public void Configure(EntityTypeBuilder<PayComponentPeriodPolicy> b)
    {
        b.ToTable("PAY_ComponentPeriodPolicies");
        b.HasKey(x => x.PayComponentPeriodPolicyId);
        b.Property(x => x.ComponentCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.PolicyName).HasMaxLength(150).IsRequired();
        b.Property(x => x.PolicyVersion).HasMaxLength(40);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.OrganisationId, x.ComponentCode, x.EffectiveFrom, x.EffectiveTo });
        b.HasIndex(x => new { x.OrganisationId, x.ComponentCode, x.IsActive });
    }

    public void Configure(EntityTypeBuilder<PayComponentPolicy> b)
    {
        b.ToTable("PAY_ComponentPolicies");
        b.HasKey(x => x.PayComponentPolicyId);
        b.Property(x => x.ComponentCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.ComponentName).HasMaxLength(150).IsRequired();
        b.Property(x => x.MinorAdjustmentThreshold).HasPrecision(18, 2);
        b.Property(x => x.MajorAdjustmentThreshold).HasPrecision(18, 2);
        b.Property(x => x.PolicyVersion).HasMaxLength(40);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.OrganisationId, x.ComponentCode, x.EffectiveFrom });
    }

    public void Configure(EntityTypeBuilder<EmployeeRemunerationHistory> b)
    {
        b.ToTable("PAY_EmployeeRemunerationHistories");
        b.HasKey(x => x.EmployeeRemunerationHistoryId);
        b.Property(x => x.ComponentCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.ComponentName).HasMaxLength(150).IsRequired();
        b.Property(x => x.GradeCode).HasMaxLength(50);
        b.Property(x => x.Rate).HasPrecision(18, 4);
        b.Property(x => x.SourceReference).HasMaxLength(160);
        b.Property(x => x.Remarks).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasIndex(x => new { x.OrganisationId, x.IndividualId, x.JobId, x.ComponentCode, x.EffectiveFrom });
        b.HasIndex(x => new { x.OrganisationId, x.JobId, x.ComponentCode, x.IsActive })
            .IsUnique()
            .HasFilter("[IsActive] = 1 AND [EffectiveTo] IS NULL");
    }

    public void Configure(EntityTypeBuilder<RemunerationRevision> b)
    {
        b.ToTable("PAY_RemunerationRevisions");
        b.HasKey(x => x.RemunerationRevisionId);
        b.Property(x => x.RevisionCode).HasMaxLength(60).IsRequired();
        b.Property(x => x.SourceReference).HasMaxLength(160).IsRequired();
        b.Property(x => x.Summary).HasMaxLength(500);
        b.Property(x => x.IdempotencyKey).HasMaxLength(160).IsRequired();
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasIndex(x => new { x.OrganisationId, x.IdempotencyKey }).IsUnique();
        b.HasIndex(x => new { x.OrganisationId, x.IndividualId, x.EffectiveDate });
        b.HasIndex(x => new { x.OrganisationId, x.Status });
    }

    public void Configure(EntityTypeBuilder<RemunerationRevisionItem> b)
    {
        b.ToTable("PAY_RemunerationRevisionItems");
        b.HasKey(x => x.RemunerationRevisionItemId);
        b.Property(x => x.ComponentCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.ComponentName).HasMaxLength(150).IsRequired();
        b.Property(x => x.PreviousRate).HasPrecision(18, 4);
        b.Property(x => x.NewRate).HasPrecision(18, 4);
        b.Property(x => x.RateDelta).HasPrecision(18, 4);

        b.HasOne(x => x.RemunerationRevision)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.RemunerationRevisionId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.RemunerationRevisionId, x.ComponentCode });
    }

    public void Configure(EntityTypeBuilder<PayrollAdjustmentDetail> b)
    {
        b.ToTable("PAY_PayrollAdjustmentDetails");
        b.HasKey(x => x.PayrollAdjustmentDetailId);
        b.Property(x => x.PreviousRate).HasPrecision(18, 4);
        b.Property(x => x.RevisedRate).HasPrecision(18, 4);
        b.Property(x => x.PreviousEntitlement).HasPrecision(18, 2);
        b.Property(x => x.RevisedEntitlement).HasPrecision(18, 2);
        b.Property(x => x.PreviouslyRecognisedAmount).HasPrecision(18, 2);
        b.Property(x => x.SegmentAdjustmentAmount).HasPrecision(18, 2);
        b.Property(x => x.PensionDelta).HasPrecision(18, 2);
        b.Property(x => x.TaxDelta).HasPrecision(18, 2);
        b.Property(x => x.FormulaDescription).HasMaxLength(500);
        b.Property(x => x.PolicyVersion).HasMaxLength(40);

        b.HasOne(x => x.PayrollAdjustment)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.PayrollAdjustmentId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.PayrollAdjustmentId, x.SegmentOrder });
    }

    public void Configure(EntityTypeBuilder<AdjustmentReason> b)
    {
        b.ToTable("PAY_AdjustmentReasons");
        b.HasKey(x => x.AdjustmentReasonId);
        b.Property(x => x.ReasonCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.ReasonName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => new { x.OrganisationId, x.ReasonCode }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<PayrollAdjustmentApproval> b)
    {
        b.ToTable("PAY_PayrollAdjustmentApprovals");
        b.HasKey(x => x.PayrollAdjustmentApprovalId);
        b.Property(x => x.Action).HasMaxLength(50).IsRequired();
        b.Property(x => x.ActorName).HasMaxLength(150);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.Property(x => x.IpAddress).HasMaxLength(50);

        b.HasOne(x => x.PayrollAdjustment)
            .WithMany(x => x.Approvals)
            .HasForeignKey(x => x.PayrollAdjustmentId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.PayrollAdjustmentId, x.ActionAtUtc });
    }

    public void Configure(EntityTypeBuilder<PayrollCalculationSnapshot> b)
    {
        b.ToTable("PAY_PayrollCalculationSnapshots");
        b.HasKey(x => x.PayrollCalculationSnapshotId);
        b.Property(x => x.SnapshotType).HasMaxLength(60).IsRequired();
        b.Property(x => x.PolicyVersion).HasMaxLength(40);
        b.Property(x => x.ContentHash).HasMaxLength(128).IsRequired();
        b.HasIndex(x => new { x.OrganisationId, x.PayrollRunId, x.IndividualId });
        b.HasIndex(x => new { x.OrganisationId, x.PayrollAdjustmentId });
    }

    public void Configure(EntityTypeBuilder<RemunerationChangeOutbox> b)
    {
        b.ToTable("PAY_RemunerationChangeOutbox");
        b.HasKey(x => x.OutboxId);
        b.Property(x => x.SourceReference).HasMaxLength(160).IsRequired();
        b.Property(x => x.IdempotencyKey).HasMaxLength(160).IsRequired();
        b.Property(x => x.Status).HasMaxLength(30).IsRequired();
        b.Property(x => x.LastError).HasMaxLength(1000);
        b.HasIndex(x => new { x.OrganisationId, x.IdempotencyKey }).IsUnique();
        b.HasIndex(x => new { x.Status, x.CreatedAtUtc });
    }
}
