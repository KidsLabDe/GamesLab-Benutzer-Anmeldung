using BergByte.Scratch.UserRegistration.Core.Services;
using Microsoft.Extensions.Logging;

namespace BergByte.Scratch.UserRegistration.Core.Helpers;

/// <summary>
/// Utility class for testing WLED API integration.
/// </summary>
public class WledTestUtility
{
    private readonly IWledService _wledService;
    private readonly ILogger<WledTestUtility> _logger;

    public WledTestUtility(IWledService wledService, ILogger<WledTestUtility> logger)
    {
        _wledService = wledService;
        _logger = logger;
    }

    /// <summary>
    /// Triggers the access granted effect on the configured WLED device.
    /// </summary>
    public async Task RunTestAsync()
    {
        _logger.LogInformation("Starting WLED API test...");
        try
        {
            await _wledService.TriggerAccessGrantedAsync();
            _logger.LogInformation("WLED API test completed successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WLED API test failed");
            throw;
        }
    }
}
