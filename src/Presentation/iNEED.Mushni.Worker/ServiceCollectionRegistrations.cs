using iNEED.Mushni.Infrastructure;
using Serilog;

namespace iNEED.Mushni.Worker;

public static class ServiceCollectionRegistrations
{
    public static IServiceCollection AddWorkerServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddSerilog(
                new LoggerConfiguration()
                    .ReadFrom.Configuration(configuration)
                    .CreateLogger(),
                dispose: true);
        });

        services.AddInfrastructure();
        services.AddHostedService<Worker>();

        return services;
    }
}