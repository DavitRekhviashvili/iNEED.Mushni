namespace iNEED.Mushni.Infrastructure;

using iNEED.Mushni.ApplicationService.CPUs;
using iNEED.Mushni.ApplicationService.Memories;
using Microsoft.Extensions.DependencyInjection;
public static class ServiceCollectionExtension
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<ICpuService, CpuService>();
        services.AddSingleton<IMemoryService, MemoryService>();

        return services;
    }
}