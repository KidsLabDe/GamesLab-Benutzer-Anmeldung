using BergByte.Scratch.UserRegistration.Core.Services;

namespace BergByte.Scratch.UserRegistration.Web.Services;

public class ClassCleanupBackgroundService(IClassSelectionService classSelectionService, ILogger<ClassCleanupBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Class Cleanup Background Service is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.Now;
            var nextRunTime = now.Date.AddHours(3);

            if (now >= nextRunTime)
            {
                nextRunTime = nextRunTime.AddDays(1);
            }

            var delay = nextRunTime - now;
            
            logger.LogInformation("Next cleanup scheduled at: {NextRunTime} (local time). Delay: {Delay}", nextRunTime, delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
                
                logger.LogInformation("Performing daily class cleanup at 3 AM.");
                classSelectionService.ClearSelection();
            }
            catch (OperationCanceledException)
            {
                // Expected when stoppingToken is signaled
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred during class cleanup.");
                // Wait a bit before retrying if something went wrong
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        logger.LogInformation("Class Cleanup Background Service is stopping.");
    }
}
