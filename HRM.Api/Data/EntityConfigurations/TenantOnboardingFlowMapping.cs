using HRM.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRM.Api.Data.EntityConfigurations;

public sealed class TenantOnboardingFlowMapping : IEntityTypeConfiguration<TenantOnboardingFlow>
{
    public void Configure(EntityTypeBuilder<TenantOnboardingFlow> b)
    {
        b.ToTable("TO_TenantOnboardingFlows", "dbo");
        b.HasKey(x => x.Id);
        b.Property(x => x.Version).IsConcurrencyToken();
        b.Property(x => x.Status).HasMaxLength(40);
        b.HasIndex(x => x.OrganisationId).IsUnique().HasFilter("[OrganisationId] IS NOT NULL");
        b.HasIndex(x => x.AdministratorUserId);
    }
}
