using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProDialer.Functions.Data;
using ProDialer.Functions.Services;
using Azure.Data.Tables;
using Azure.Identity;
using Microsoft.Extensions.Configuration;

var builder = FunctionsApplication.CreateBuilder(args);

// Register Aspire services
builder.AddServiceDefaults();
builder.AddAzureOpenAIClient(connectionName: "openai");

// Register EF Core DbContext using the Aspire SQL client (keyed DbDataSource)
builder.AddSqlServerDbContext<ProDialerDbContext>(connectionName: "db-prodialer");

// Register Azure Table Service client (Azurite/local or managed identity)
builder.Services.AddSingleton<TableServiceClient>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();

    // Prefer explicit storage connection strings
    var storageConn = config.GetConnectionString("Storage")
                      ?? config.GetValue<string>("AzureWebJobsStorage");
    if (!string.IsNullOrWhiteSpace(storageConn))
    {
        return new TableServiceClient(storageConn);
    }

    // Fallback to account name + managed identity
    var accountName = config.GetValue<string>("Azure:StorageAccountName")
                     ?? config.GetValue<string>("Azure__StorageAccountName");
    if (!string.IsNullOrWhiteSpace(accountName))
    {
        var endpoint = new Uri($"https://{accountName}.table.core.windows.net");
        return new TableServiceClient(endpoint, new DefaultAzureCredential());
    }

    throw new InvalidOperationException("No Table Storage configuration found. Set ConnectionStrings:Storage, AzureWebJobsStorage, or Azure:StorageAccountName.");
});

// Register custom services
builder.Services.AddScoped<CommunicationService>();
builder.Services.AddScoped<TableStorageService>();
builder.Services.AddScoped<LeadFilteringService>();
builder.Services.AddScoped<DialingEngine>(); // Register DialingEngine for dependency injection

// Run EF migrations and initialize table storage at startup
builder.Services.AddHostedService<DatabaseInitializationService>();

// Configure Communication Service options
builder.Services.Configure<CommunicationServiceOptions>(
    builder.Configuration.GetSection(CommunicationServiceOptions.SectionName));

// HTTP client and Azure OpenAI options/service
builder.Services.AddHttpClient();

builder.Build().Run();
