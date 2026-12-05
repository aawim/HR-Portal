using System.IO;
using HRM.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HRM.Services;

/// <summary>
/// Idempotent startup schema bootstrapper for SAAS_, INT_, EP_, and MI_ tables.
/// Runs only when Database:RunStartupSchemaBootstrap is enabled.
/// </summary>
public static class EnterprisePlatformSchemaBootstrapper
{
    private static int _initialized;

    private static readonly string[] ScriptResources =
    [
        "HRM.Database.Scripts.20261205_PeopleAxisSaaSPlatform.sql",
        "HRM.Database.Scripts.20261205_EnterpriseIntegrationHub.sql",
        "HRM.Database.Scripts.20261205_SoeCommercialEmploymentFramework.sql",
        "HRM.Database.Scripts.20261205_UniversalMultiIndustryHCM.sql",
        "HRM.Database.Scripts.20261205_EnterpriseMultiTenantIAM.sql",
        "HRM.Database.Scripts.20261205_OrganisationProvisioningAndTemplates.sql",
        "HRM.Database.Scripts.20261205_MultiTenantSettingsAndThemeStudio.sql",
        "HRM.Database.Scripts.20261205_WorkAndPerformanceManagement.sql"
    ];

    public static async Task EnsureSchemaAsync(IServiceProvider services)
    {
        try
        {
            var factory = services.GetService<IDbContextFactory<HrmTeContext>>();
            if (factory is null) return;

            await using var db = await factory.CreateDbContextAsync();
            await EnsureSchemaAsync(db);
        }
        catch (Exception ex)
        {
            var logger = services.GetService<ILoggerFactory>()?.CreateLogger("EnterprisePlatformSchemaBootstrapper");
            logger?.LogWarning(ex, "Could not auto-verify PeopleAxis/Integrations/SOE/Multi-Industry schema on startup.");
        }
    }

    public static async Task EnsureSchemaAsync(HrmTeContext db, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsSqlServer()) return;
        if (Interlocked.Exchange(ref _initialized, 1) == 1) return;

        try
        {
            var assembly = typeof(EnterprisePlatformSchemaBootstrapper).Assembly;
            foreach (var resourceName in ScriptResources)
            {
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream is null) continue;
                using var reader = new StreamReader(stream);
                var sql = await reader.ReadToEndAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(sql))
                {
                    await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
                }
            }
        }
        catch
        {
            Interlocked.Exchange(ref _initialized, 0);
            throw;
        }
    }
}
