using iNEED.Mushni.ApplicationService.CPUs;
using iNEED.Mushni.ApplicationService.Memories;

namespace iNEED.Mushni.Worker;

public class Worker(ILogger<Worker> logger, ICpuService cpuService, IMemoryService memoryService) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                logger.LogInformation("CPU Usage: {cpuUsage}%", await cpuService.GetCpuLoadAsync());
                logger.LogInformation("Memory Usage: {memoryUsage}%", await memoryService.GetMemoryLoadAsync());
            }
            await Task.Delay(1000, stoppingToken);
        }
    }
}
