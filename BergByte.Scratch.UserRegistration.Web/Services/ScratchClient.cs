using System.Text.Json.Serialization;
using BergByte.Scratch.UserRegistration.Core.Models;

namespace BergByte.Scratch.UserRegistration.Web.Services;

public class StudentRegistrationResponse
{
    [JsonPropertyName("id")] public required string Id { get; set; }
    [JsonPropertyName("name")] public required string Name { get; set; }
    [JsonPropertyName("emoji_code")] public required string EmojiCode { get; set; }
}

public interface IScratchClient
{
    Task<IReadOnlyList<ScratchClass>> GetKlassenAsync(CancellationToken cancellationToken = default);

    Task<StudentRegistrationResponse?> RegisterStudentAsync(string klassenId, string vorname,
        CancellationToken cancellationToken = default);
}

public class ScratchClient : IScratchClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ScratchClient> _logger;
    private readonly IConfiguration _configuration;

    public ScratchClient(HttpClient httpClient, ILogger<ScratchClient> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _configuration = configuration;

        var baseUrl = _configuration["ScratchApi:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl) && Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            _httpClient.BaseAddress = baseUri;
        }

        var apiKey = _configuration["ScratchApi:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("X-API-Key", apiKey.Trim());
        }
    }

    public async Task<IReadOnlyList<ScratchClass>> GetKlassenAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_httpClient.BaseAddress is null)
                return [new ScratchClass("DEMO", "Demo", new List<string> { "Gregor" }, "Demo Schule")];
            var response = await _httpClient.GetAsync("api/klassen/public", cancellationToken);
            response.EnsureSuccessStatusCode();

            var result =
                await response.Content.ReadFromJsonAsync<KlassenResponse>(cancellationToken: cancellationToken);
            return result?.Klassen ?? [];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch classes");
            return [];
        }
    }

    public async Task<StudentRegistrationResponse?> RegisterStudentAsync(string klassenId, string vorname,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_httpClient.BaseAddress is null)
                return new() { Id = "DEMO", Name = vorname, EmojiCode = "😊🤑😺👾🤖" };

            var request = new { klassen_id = klassenId, vorname };
            var response =
                await _httpClient.PostAsJsonAsync("api/schueler/vor-ort-anmeldung", request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result =
                await response.Content.ReadFromJsonAsync<StudentRegistrationResponse>(
                    cancellationToken: cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register student {Vorname} for class {KlassenId}", vorname, klassenId);
            return null;
        }
    }

    private sealed class KlassenResponse
    {
        public List<ScratchClass> Klassen { get; set; } = [];
    }
}