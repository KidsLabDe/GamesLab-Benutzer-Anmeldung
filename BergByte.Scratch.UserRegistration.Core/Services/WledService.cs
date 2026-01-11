using System.Net.Http.Json;
using System.Text.Json;
using BergByte.Scratch.UserRegistration.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BergByte.Scratch.UserRegistration.Core.Services;

public class WledService : IWledService
{
    private readonly HttpClient _httpClient;
    private readonly WledConfig _config;
    private readonly ILogger<WledService> _logger;

    public WledService(HttpClient httpClient, IOptions<WledConfig> config, ILogger<WledService> logger)
    {
        _httpClient = httpClient;
        _config = config.Value;
        _logger = logger;
    }

    public async Task TriggerAccessGrantedAsync()
    {
        if (string.IsNullOrWhiteSpace(_config.IpAddress))
        {
            _logger.LogWarning("WLED IP address is not configured. Skipping WLED trigger.");
            return;
        }

        try
        {
            _logger.LogInformation("Switching WLED to preset {Preset}", _config.SuccessPreset);
            await SetPresetAsync(_config.SuccessPreset);

            await Task.Delay(_config.DurationMs);

            _logger.LogInformation("Switching WLED back to preset {Preset}", _config.DefaultPreset);
            await SetPresetAsync(_config.DefaultPreset);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to trigger WLED");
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
        
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }
}
