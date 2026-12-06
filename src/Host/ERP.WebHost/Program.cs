using ERP.BuildingBlocks.Api.Middleware;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Messaging;
using ERP.BuildingBlocks.Persistence;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Cors;
using ERP.BuildingBlocks.Security.RateLimiting;
using ERP.Modules.Audit.Api;
using ERP.Modules.Identity.Api;
using ERP.Modules.Notification.Api;
using ERP.Modules.Organization.Api;
using ERP.Modules.Permission.Api;
using ERP.Modules.Workflow.Api;
using ERP.Modules.Customer.Api;
using ERP.Modules.Supplier.Api;
using ERP.Modules.Product.Api;
using ERP.Modules.Warehouse.Api;
using ERP.Modules.Currency.Api;
using ERP.Modules.Tax.Api;
using ERP.Modules.PriceList.Api;
using ERP.Modules.Sales.Api;
using ERP.Modules.Inventory.Api;
using ERP.Modules.RuleEngine.Api;
using ERP.Modules.Reporting.Api;
using ERP.Modules.Dashboard.Api;
using ERP.Modules.ImportExport.Api;
using ERP.Modules.Attachment.Api;
using ERP.Modules.Barcode.Api;
using ERP.Modules.RfDevice.Api;
using ERP.Modules.Purchase.Api;
using ERP.Modules.WarehouseManagement.Api;
using ERP.Modules.Finance.Api;
using ERP.WebHost.Jobs;
using ERP.WebHost.Scheduling;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .AddErpEnrichers(environmentName: "Bootstrap", useJsonConsole: false)
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

var useJsonConsole = builder.Configuration.GetValue("Logging:JsonConsole", false);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .AddErpEnrichers(context.HostingEnvironment.EnvironmentName, useJsonConsole));

// Every module's Api assembly registers its own controllers, MediatR handlers, validators, DbContext
// and repositories - the Host only composes them (module-boundary-standard.md: modules stay independent).
builder.Services.AddControllers()
    .AddApplicationPart(typeof(ERP.Modules.Identity.Api.Controllers.AuthController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Permission.Api.Controllers.RolesController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Organization.Api.Controllers.CompaniesController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Workflow.Api.Controllers.WorkflowDefinitionsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Notification.Api.Controllers.NotificationsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Audit.Api.Controllers.AuditLogsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Customer.Api.Controllers.CustomersController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Supplier.Api.Controllers.SuppliersController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Product.Api.Controllers.ProductsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Warehouse.Api.Controllers.WarehousesController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Currency.Api.Controllers.CurrenciesController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Tax.Api.Controllers.TaxProfilesController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.PriceList.Api.Controllers.PriceListsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Sales.Api.Controllers.SalesOrdersController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Inventory.Api.Controllers.ReservationsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.RuleEngine.Api.Controllers.RuleDefinitionsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Reporting.Api.Controllers.ReportDefinitionsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Dashboard.Api.Controllers.DashboardDefinitionsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.ImportExport.Api.Controllers.ImportsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Attachment.Api.Controllers.AttachmentsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Purchase.Api.Controllers.PurchaseRequestsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.WarehouseManagement.Api.Controllers.BinsController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Barcode.Api.Controllers.BarcodeTemplatesController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.RfDevice.Api.Controllers.RfDevicesController).Assembly)
    .AddApplicationPart(typeof(ERP.Modules.Finance.Api.Controllers.AccountsController).Assembly);

// Perf: compress JSON responses (HTTPS-safe because the API never reflects secrets next to attacker-controlled input).
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes
        .Concat(["application/json", "application/problem+json"]);
});

// Behind a reverse proxy/load balancer the rate limiter would otherwise see the proxy's IP for every caller.
// Opt-in only (ForwardedHeaders:Enabled) so clients can never spoof X-Forwarded-For when directly exposed;
// when enabled, set ForwardedHeaders:KnownProxies / KnownNetworks to restrict who may supply the header.
if (builder.Configuration.GetValue("ForwardedHeaders:Enabled", false))
{
    builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
            | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
        {
            options.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
        }
    });
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddErpSecurity(builder.Configuration, allowEphemeralDevelopmentKey: builder.Environment.IsDevelopment());

builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddPermissionModule(builder.Configuration);
builder.Services.AddOrganizationModule(builder.Configuration);
builder.Services.AddWorkflowModule(builder.Configuration);
builder.Services.AddNotificationModule(builder.Configuration);
builder.Services.AddAuditModule(builder.Configuration);
builder.Services.AddCustomerModule(builder.Configuration);
builder.Services.AddSupplierModule(builder.Configuration);
builder.Services.AddProductModule(builder.Configuration);
builder.Services.AddWarehouseModule(builder.Configuration);
builder.Services.AddCurrencyModule(builder.Configuration);
builder.Services.AddTaxModule(builder.Configuration);
builder.Services.AddPriceListModule(builder.Configuration);
builder.Services.AddSalesModule(builder.Configuration);
builder.Services.AddInventoryModule(builder.Configuration);
builder.Services.AddRuleEngineModule(builder.Configuration);
builder.Services.AddReportingModule(builder.Configuration);
builder.Services.AddDashboardModule(builder.Configuration);
builder.Services.AddImportExportModule(builder.Configuration);
builder.Services.AddAttachmentModule(builder.Configuration);
builder.Services.AddPurchaseModule(builder.Configuration);
builder.Services.AddWarehouseManagementModule(builder.Configuration);
builder.Services.AddBarcodeModule(builder.Configuration);
builder.Services.AddRfDeviceModule(builder.Configuration);
builder.Services.AddFinanceModule(builder.Configuration);

// Every module registers its own IUnitOfWork; without this, DI hands every handler the LAST one (Finance's) and
// every other module's SaveChangesAsync would silently persist nothing. Must run after all AddXxxModule calls.
builder.Services.AddCompositeUnitOfWork();

// --- Platform Hardening (PROGRESS.md Phase 3.4): new, additive cross-cutting infrastructure. ---
// None of this replaces or is called by existing module business logic - see CHANGELOG.md's
// "Platform Hardening" entry for exactly what is demonstration-only vs. adopted.
builder.Services.AddErpMessaging(builder.Configuration);
builder.Services.AddErpCaching(builder.Configuration);
builder.Services.AddErpObservability(builder.Configuration);
builder.Services.AddErpRateLimiting(builder.Configuration);
builder.Services.AddErpCors(builder.Configuration);

var defaultConnectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default configuration is missing.");

builder.Services.AddHangfire(hangfireConfiguration => hangfireConfiguration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(defaultConnectionString, new SqlServerStorageOptions
    {
        PrepareSchemaIfNecessary = true,
        SchemaName = "hangfire"
    }));
builder.Services.AddHangfireServer();
builder.Services.AddScoped<HeartbeatJob>();

builder.Services.AddHealthChecks()
    .AddSqlServer(defaultConnectionString, name: "sql-server", tags: ["ready", "db"])
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"]);

var app = builder.Build();

if (app.Configuration.GetValue("ForwardedHeaders:Enabled", false))
{
    app.UseForwardedHeaders();
}

app.UseResponseCompression();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// CORS must run after routing and before Authorization (ASP.NET Core documented order:
// UseRouting -> UseCors -> UseAuthentication -> UseAuthorization -> UseRateLimiter -> endpoints).
app.UseCors(ERP.BuildingBlocks.Security.Cors.DependencyInjection.PolicyName);

app.UseAuthentication();
app.UseAuthorization();

// Rate limiting after Authorization so the global limiter's partition key can read the
// authenticated user id from ICurrentUserContext when one is available (RateLimiting/DependencyInjection.cs).
app.UseRateLimiter();

app.MapControllers();

// Backward compatible: unfiltered aggregate view across every registered check (existing route, unchanged shape).
// Anonymous probes get only the aggregate status ("Healthy"/"Degraded"/"Unhealthy"); the detailed JSON
// (exception messages, connection targets) is an information-disclosure risk and is intentionally not exposed.
app.MapHealthChecks("/health");

// Kubernetes-style split: "ready" = dependencies (SQL Server/RabbitMQ/Redis) reachable; "live" = process itself is up.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});

app.MapErpObservability(); // Prometheus scrape endpoint: /metrics

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new HangfireDashboardAuthorizationFilter()]
});
RecurringJob.AddOrUpdate<HeartbeatJob>(
    "erp-scheduler-heartbeat",
    job => job.ExecuteAsync(),
    "*/5 * * * *");

app.Run();

/// <summary>Exposed for WebApplicationFactory-based integration tests.</summary>
public partial class Program;
