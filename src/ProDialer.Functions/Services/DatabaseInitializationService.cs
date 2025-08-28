using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProDialer.Functions.Data;

namespace ProDialer.Functions.Services;

/// <summary>
/// Applies EF Core migrations and initializes dependent services on startup.
/// </summary>
public class DatabaseInitializationService(IServiceScopeFactory scopeFactory, ILogger<DatabaseInitializationService> logger) : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<DatabaseInitializationService> _logger = logger;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProDialerDbContext>();
        var tableSvc = scope.ServiceProvider.GetRequiredService<TableStorageService>();

        _logger.LogInformation("Applying EF Core migrations if needed...");
        await db.Database.MigrateAsync(cancellationToken);
        _logger.LogInformation("EF Core migrations applied.");

        _logger.LogInformation("Initializing Azure Table Storage tables...");
        await tableSvc.InitializeTablesAsync();
        _logger.LogInformation("Azure Table Storage initialized.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

