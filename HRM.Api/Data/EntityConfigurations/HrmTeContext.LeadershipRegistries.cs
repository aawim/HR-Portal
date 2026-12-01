using HRM.Models.Leadership;
using Microsoft.EntityFrameworkCore;

namespace HRM.Models;

public partial class HrmTeContext
{
    public DbSet<LeadershipPerson> LeadershipPeople => Set<LeadershipPerson>();
    public DbSet<LeadershipAppointingAuthority> LeadershipAppointingAuthorities => Set<LeadershipAppointingAuthority>();
    public DbSet<LeadershipResponsibilityType> LeadershipResponsibilityTypes => Set<LeadershipResponsibilityType>();
}
