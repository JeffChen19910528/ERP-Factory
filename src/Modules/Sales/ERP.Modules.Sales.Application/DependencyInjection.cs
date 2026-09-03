using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.Sales.Application.CommissionPlans.Services;
using ERP.Modules.Sales.Application.CustomerPrices.Services;
using ERP.Modules.Sales.Application.Promotions.Services;
using ERP.Modules.Sales.Application.SalesOrders.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Sales.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddSalesApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<IDiscountPolicyEvaluator, DefaultDiscountPolicyEvaluator>();
        services.AddScoped<ICustomerPricingResolver, DefaultCustomerPricingResolver>();
        services.AddScoped<IPromotionResolver, DefaultPromotionResolver>();
        services.AddScoped<ICommissionResolver, DefaultCommissionResolver>();
        services.AddScoped<SalesOrderLineResolver>();

        return services;
    }
}
