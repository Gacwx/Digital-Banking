using DigitalBanking.Application.Interfaces;
using DigitalBanking.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalBanking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
