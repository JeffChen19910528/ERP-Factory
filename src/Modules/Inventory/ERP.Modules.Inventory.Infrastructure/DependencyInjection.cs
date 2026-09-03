using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchAvailability;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchHistory;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchReservations;
using ERP.Modules.Inventory.Application.Batches.Queries.SearchBatches;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.CycleCounts.Queries.SearchCycleCountPlans;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotAvailability;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotHistory;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotReservations;
using ERP.Modules.Inventory.Application.Lots.Queries.SearchLots;
using ERP.Modules.Inventory.Application.Reservations.Queries.SearchReservations;
using ERP.Modules.Inventory.Application.Stock.Queries.GetInventoryDashboard;
using ERP.Modules.Inventory.Application.Stock.Queries.GetProductStock;
using ERP.Modules.Inventory.Application.StockAdjustments.Queries.SearchStockAdjustments;
using ERP.Modules.Inventory.Application.StockAdjustments.Services;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialAvailability;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialHistory;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialReservations;
using ERP.Modules.Inventory.Application.Serials.Queries.SearchSerials;
using ERP.Modules.Inventory.Application.StockTransfers.Queries.SearchStockTransfers;
using ERP.Modules.Inventory.Application.StockTransfers.Services;
using ERP.Modules.Inventory.Application.Transactions.Queries.GetStockBalance;
using ERP.Modules.Inventory.Application.Transactions.Queries.SearchInventoryTransactions;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Infrastructure.ExternalServices;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;
using ICostLayerRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostLayerRepository;
using ICostAdjustmentRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostAdjustmentRepository;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using IInventoryTransactionRepository = global::ERP.Modules.Inventory.Domain.Transactions.IInventoryTransactionRepository;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<InventoryDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Inventory") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "inventory")));

        services.AddScoped<IUnitOfWork, InventoryUnitOfWork>();

        services.AddScoped<IStockItemRepository, StockItemRepository>();
        services.AddScoped<IStockReadStore, StockReadStore>();

        services.AddScoped<IInventoryReservationRepository, InventoryReservationRepository>();
        services.AddScoped<IReservationSearchReadStore, ReservationSearchReadStore>();
        services.AddScoped<IInventoryDashboardReadStore, InventoryDashboardReadStore>();

        services.AddScoped<IInventoryTransactionRepository, InventoryTransactionRepository>();
        services.AddScoped<IInventoryTransactionSearchReadStore, InventoryTransactionSearchReadStore>();
        services.AddScoped<IStockBalanceReadStore, StockBalanceReadStore>();
        services.AddScoped<IInventoryPostingService, InventoryPostingService>();

        services.AddScoped<ICycleCountPlanRepository, CycleCountPlanRepository>();
        services.AddScoped<ICycleCountPlanSearchReadStore, CycleCountPlanSearchReadStore>();
        services.AddScoped<ICycleCountNumberGenerator, CycleCountNumberGenerator>();

        services.AddScoped<IStockAdjustmentRepository, StockAdjustmentRepository>();
        services.AddScoped<IStockAdjustmentSearchReadStore, StockAdjustmentSearchReadStore>();
        services.AddScoped<IStockAdjustmentNumberGenerator, StockAdjustmentNumberGenerator>();

        services.AddScoped<IStockTransferRepository, StockTransferRepository>();
        services.AddScoped<IStockTransferSearchReadStore, StockTransferSearchReadStore>();
        services.AddScoped<IStockTransferNumberGenerator, StockTransferNumberGenerator>();

        services.AddScoped<ILotRepository, LotRepository>();
        services.AddScoped<ILotSearchReadStore, LotSearchReadStore>();
        services.AddScoped<ILotAvailabilityReadStore, LotAvailabilityReadStore>();
        services.AddScoped<ILotHistoryReadStore, LotHistoryReadStore>();
        services.AddScoped<ILotReservationsReadStore, LotReservationsReadStore>();

        services.AddScoped<IBatchRepository, BatchRepository>();
        services.AddScoped<IBatchSearchReadStore, BatchSearchReadStore>();
        services.AddScoped<IBatchAvailabilityReadStore, BatchAvailabilityReadStore>();
        services.AddScoped<IBatchHistoryReadStore, BatchHistoryReadStore>();
        services.AddScoped<IBatchReservationsReadStore, BatchReservationsReadStore>();

        services.AddScoped<ISerialRepository, SerialRepository>();
        services.AddScoped<ISerialSearchReadStore, SerialSearchReadStore>();
        services.AddScoped<ISerialAvailabilityReadStore, SerialAvailabilityReadStore>();
        services.AddScoped<ISerialHistoryReadStore, SerialHistoryReadStore>();
        services.AddScoped<ISerialReservationsReadStore, SerialReservationsReadStore>();

        services.AddScoped<ICostingPolicyRepository, CostingPolicyRepository>();
        services.AddScoped<ICostLayerRepository, CostLayerRepository>();
        services.AddScoped<ICostAdjustmentRepository, CostAdjustmentRepository>();

        // Named explicitly: AddHttpClient<TClient,TImpl> keys registrations by type name only (ignoring
        // namespace), and the Sales module already registers its own same-named IProductValidationService /
        // IWarehouseValidationService ports - an unqualified call here collides with those at host startup.
        services.AddHttpClient<IProductValidationService, HttpProductValidationService>("Inventory.IProductValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddHttpClient<IWarehouseValidationService, HttpWarehouseValidationService>("Inventory.IWarehouseValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        // Named explicitly: Purchase and Sales already register their own same-named IWorkflowService port -
        // an unqualified call here would collide with those at host startup (the same class of bug this
        // module's own README documents for IInventoryPostingService's Purchase-side registration).
        services.AddHttpClient<IWorkflowService, HttpWorkflowService>("Inventory.IWorkflowService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        // Named explicitly: Purchase and Sales already register their own same-named ICurrencyValidationService
        // port - an unqualified call here would collide with those at host startup (same class of bug as above).
        services.AddHttpClient<ICurrencyValidationService, HttpCurrencyValidationService>("Inventory.ICurrencyValidationService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        return services;
    }
}
