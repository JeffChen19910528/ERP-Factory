using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Purchase.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPurchaseApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<ISupplierQuotationScoringPolicy, DefaultSupplierQuotationScoringPolicy>();

        return services;
    }
}
