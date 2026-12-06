using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.Quotations.Queries.SearchQuotations;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetApprovalDashboard;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.SearchPendingApprovals;
using ERP.Modules.Sales.Application.SalesOrders.Queries.SearchSalesOrders;
using ERP.Modules.Sales.Application.SalesReturns.Queries.GetSalesReturnDashboard;
using ERP.Modules.Sales.Application.SalesReturns.Queries.SearchSalesReturns;
using ERP.Modules.Sales.Application.InvoiceRequests.Queries.SearchInvoiceRequests;
using ERP.Modules.Sales.Application.ShipmentRequests.Queries.SearchShipmentRequests;
using ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentDashboard;
using ERP.Modules.Sales.Application.Shipments.Queries.SearchShipments;
using ERP.Modules.Sales.Infrastructure.ExternalServices;
using ERP.Modules.Sales.Infrastructure.Persistence;
using ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using ERP.Modules.Sales.Infrastructure.Services;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IQuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;
using ISalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using ISalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;
using ISalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;
using IInvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;
using IShipmentRequestRepository = global::ERP.Modules.Sales.Domain.ShipmentRequests.IShipmentRequestRepository;
using IShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;
using ICustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;
using ERP.Modules.Sales.Application.CustomerPrices.Queries.SearchCustomerPrices;
using IPromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;
using ERP.Modules.Sales.Application.Promotions.Queries.SearchPromotions;
using ICommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;
using ERP.Modules.Sales.Application.CommissionPlans.Queries.SearchCommissionPlans;
using ICommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;
using ERP.Modules.Sales.Application.CommissionCalculations.Queries.SearchCommissionCalculations;

namespace ERP.Modules.Sales.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSalesInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<SalesDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Sales") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "sales")));

        services.AddScoped<IUnitOfWork, SalesUnitOfWork>();

        services.AddScoped<IQuotationRepository, QuotationRepository>();
        services.AddScoped<IQuotationSearchReadStore, QuotationSearchReadStore>();

        services.AddScoped<ISalesOrderRepository, SalesOrderRepository>();
        services.AddScoped<ISalesOrderSearchReadStore, SalesOrderSearchReadStore>();
        services.AddScoped<ISalesOrderNumberService, SalesOrderNumberService>();

        services.AddScoped<ISalesOrderApprovalRepository, SalesOrderApprovalRepository>();
        services.AddScoped<IPendingApprovalReadStore, PendingApprovalReadStore>();
        services.AddScoped<IApprovalDashboardReadStore, ApprovalDashboardReadStore>();
        services.AddScoped<IApprovalChainResolver, DefaultApprovalChainResolver>();

        services.AddScoped<IShipmentRequestRepository, ShipmentRequestRepository>();
        services.AddScoped<IShipmentRequestSearchReadStore, ShipmentRequestSearchReadStore>();

        services.AddScoped<IShipmentRepository, ShipmentRepository>();
        services.AddScoped<IShipmentSearchReadStore, ShipmentSearchReadStore>();
        services.AddScoped<IShipmentDashboardReadStore, ShipmentDashboardReadStore>();

        services.AddScoped<ISalesReturnRepository, SalesReturnRepository>();
        services.AddScoped<ISalesReturnSearchReadStore, SalesReturnSearchReadStore>();
        services.AddScoped<ISalesReturnDashboardReadStore, SalesReturnDashboardReadStore>();

        services.AddScoped<IInvoiceRequestRepository, InvoiceRequestRepository>();
        services.AddScoped<IInvoiceRequestSearchReadStore, InvoiceRequestSearchReadStore>();

        services.AddScoped<ICustomerPriceRepository, CustomerPriceRepository>();
        services.AddScoped<ICustomerPriceSearchReadStore, CustomerPriceSearchReadStore>();

        services.AddScoped<IPromotionRepository, PromotionRepository>();
        services.AddScoped<IPromotionSearchReadStore, PromotionSearchReadStore>();

        services.AddScoped<ICommissionPlanRepository, CommissionPlanRepository>();
        services.AddScoped<ICommissionPlanSearchReadStore, CommissionPlanSearchReadStore>();

        services.AddScoped<ICommissionCalculationRepository, CommissionCalculationRepository>();
        services.AddScoped<ICommissionCalculationSearchReadStore, CommissionCalculationSearchReadStore>();

        services.AddHttpClient<ICustomerValidationService, HttpCustomerValidationService>("Sales.ICustomerValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IProductValidationService, HttpProductValidationService>("Sales.IProductValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IWorkflowService, HttpWorkflowService>("Sales.IWorkflowService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IWarehouseValidationService, HttpWarehouseValidationService>("Sales.IWarehouseValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<ICurrencyValidationService, HttpCurrencyValidationService>("Sales.ICurrencyValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<ITaxProfileService, HttpTaxProfileService>("Sales.ITaxProfileService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IPriceListService, HttpPriceListService>((provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IInventoryReservationValidationService, HttpInventoryReservationValidationService>((provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<ICustomerPricingRuleEngineService, HttpCustomerPricingRuleEngineService>((provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IPromotionRuleEngineService, HttpPromotionRuleEngineService>((provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<ICommissionRuleEngineService, HttpCommissionRuleEngineService>((provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        return services;
    }
}
