using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.SearchGoodsReceipts;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.SearchPurchaseOrders;
using ERP.Modules.Purchase.Application.PurchaseRequests.Queries.SearchPurchaseRequests;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.SearchPurchaseReturns;
using ERP.Modules.Purchase.Application.Rfqs.Queries.SearchRfqs;
using ERP.Modules.Purchase.Application.SupplierQuotations.Queries.SearchSupplierQuotations;
using ERP.Modules.Purchase.Infrastructure.ExternalServices;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using IPurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPurchaseInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PurchaseDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Purchase") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "purchase")));

        services.AddScoped<IUnitOfWork, PurchaseUnitOfWork>();

        services.AddScoped<IPurchaseRequestRepository, PurchaseRequestRepository>();
        services.AddScoped<IPurchaseRequestSearchReadStore, PurchaseRequestSearchReadStore>();

        services.AddScoped<IRfqRepository, RfqRepository>();
        services.AddScoped<IRfqSearchReadStore, RfqSearchReadStore>();
        services.AddScoped<IRfqNumberGenerator, RfqNumberGenerator>();

        services.AddScoped<ISupplierQuotationRepository, SupplierQuotationRepository>();
        services.AddScoped<ISupplierQuotationSearchReadStore, SupplierQuotationSearchReadStore>();
        services.AddScoped<ISupplierQuotationNumberGenerator, SupplierQuotationNumberGenerator>();

        services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
        services.AddScoped<IPurchaseOrderSearchReadStore, PurchaseOrderSearchReadStore>();
        services.AddScoped<IPurchaseOrderNumberGenerator, PurchaseOrderNumberGenerator>();

        services.AddScoped<IGoodsReceiptRepository, GoodsReceiptRepository>();
        services.AddScoped<IGoodsReceiptSearchReadStore, GoodsReceiptSearchReadStore>();
        services.AddScoped<IGoodsReceiptNumberGenerator, GoodsReceiptNumberGenerator>();

        services.AddScoped<IPurchaseReturnRepository, PurchaseReturnRepository>();
        services.AddScoped<IPurchaseReturnSearchReadStore, PurchaseReturnSearchReadStore>();
        services.AddScoped<IPurchaseReturnNumberGenerator, PurchaseReturnNumberGenerator>();

        services.AddHttpClient<IDepartmentValidationService, HttpDepartmentValidationService>("Purchase.IDepartmentValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IProductValidationService, HttpProductValidationService>("Purchase.IProductValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IWarehouseValidationService, HttpWarehouseValidationService>("Purchase.IWarehouseValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<ISupplierValidationService, HttpSupplierValidationService>("Purchase.ISupplierValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IWorkflowService, HttpWorkflowService>("Purchase.IWorkflowService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<ICurrencyValidationService, HttpCurrencyValidationService>("Purchase.ICurrencyValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<ITaxProfileService, HttpTaxProfileService>("Purchase.ITaxProfileService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        // Named explicitly: AddHttpClient<TClient,TImpl> keys registrations by type name only (ignoring
        // namespace), and Inventory already registers its own same-named IInventoryPostingService - an
        // unqualified call here would collide with it at host startup (the same class of bug Inventory's
        // own README documents for its IProductValidationService/IWarehouseValidationService).
        services.AddHttpClient<IInventoryPostingService, HttpInventoryPostingService>("Purchase.IInventoryPostingService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        return services;
    }
}
