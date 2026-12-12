using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SupportOps.Infrastructure.Data;

namespace SupportOps.API.Services;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly SupportOpsDbContext _dbContext;

    public DatabaseHealthCheck(SupportOpsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.Database.ExecuteSqlRawAsync(
                "SELECT 1",
                cancellationToken);
            return HealthCheckResult.Healthy("Database is reachable.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "Database is not reachable.",
                exception);
        }
    }
}
