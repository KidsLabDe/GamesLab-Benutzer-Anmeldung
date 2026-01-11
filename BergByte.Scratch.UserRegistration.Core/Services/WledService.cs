using BergByte.Scratch.UserRegistration.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BergByte.Scratch.UserRegistration.Core.Services;

public class WledService(HttpClient httpClient, IOptions<WledConfig> config, ILogger<WledService> logger)
    : IWledService
{
    private readonly WledConfig _config = config.Value;

    public async Task TriggerAccessGrantedAsync()
    {
        if (!_config.IsEnabled)
            return;
        
        if (string.IsNullOrWhiteSpace(_config.IpAddress))
        {
            logger.LogWarning("WLED IP address is not configured. Skipping WLED trigger.");
            return;
        }

        try
        {
            logger.LogInformation("Switching WLED to preset {Preset}", _config.SuccessPreset);
            await SetPresetAsync(_config.SuccessPreset);

            await Task.Delay(_config.DurationMs);

            logger.LogInformation("Switching WLED back to preset {Preset}", _config.DefaultPreset);
            await SetPresetAsync(_config.DefaultPreset);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to trigger WLED");
        }
    }

    private async Task SetPresetAsync(int presetId)
    {
        var url = $"http://{_config.IpAddress}/json/state";
        var json = $"{{\"ps\":\"{presetId}\"}}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = new StringContent(json);
        request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        
        // Some IoT devices are picky about headers. Matching curl as closely as possible.
        request.Headers.Accept.Clear();
        
        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }
}
