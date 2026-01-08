using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BergByte.Scratch.UserRegistration.Web.Services;

public record UserProfile(string ClassName, IReadOnlyList<string> Emojis);

public interface IUserProfileClient
{
    Task<UserProfile> GetProfileAsync(string userName, CancellationToken cancellationToken = default);
}

public class UserProfileClient : IUserProfileClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UserProfileClient> _logger;
    private readonly IConfiguration _configuration;

    public UserProfileClient(HttpClient httpClient, ILogger<UserProfileClient> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _configuration = configuration;

        var baseUrl = _configuration["UserProfileApi:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl) && Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            _httpClient.BaseAddress = baseUri;
        }

        var apiToken = _configuration["UserProfileApi:ApiToken"];
        if (!string.IsNullOrWhiteSpace(apiToken))
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", apiToken.Trim());
        }
    }

    public async Task<UserProfile> GetProfileAsync(string userName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userName))
            throw new ArgumentException("User name is required.", nameof(userName));

        var trimmedUserName = userName.Trim();
        var endpoint = BuildEndpoint(trimmedUserName);

        if (_httpClient.BaseAddress == null)
        {
            _logger.LogWarning("User profile API base URL not configured; using dummy data.");
            return CreateFallbackProfile(trimmedUserName);
        }

        try
        {
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<UserProfileResponse>(cancellationToken: cancellationToken);
            if (payload?.Emojis is { Count: > 0 } && !string.IsNullOrWhiteSpace(payload.ClassName))
            {
                var normalizedEmojis = payload.Emojis.Take(5).ToList();
                while (normalizedEmojis.Count < 5)
                    normalizedEmojis.AddRange(payload.Emojis);

                return new UserProfile(payload.ClassName, normalizedEmojis.Take(5).ToList());
            }

            _logger.LogWarning("Profile API response missing data for {UserName}; using dummy data.", trimmedUserName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Profile API failed for {UserName}; using dummy data.", trimmedUserName);
        }

        return CreateFallbackProfile(trimmedUserName);
    }

    private string BuildEndpoint(string userName)
    {
        var endpoint = _configuration["UserProfileApi:Endpoint"] ?? "profile/{userName}";
        endpoint = endpoint.TrimStart('/');

        if (endpoint.Contains("{userName}", StringComparison.OrdinalIgnoreCase))
            return endpoint.Replace("{userName}", Uri.EscapeDataString(userName), StringComparison.OrdinalIgnoreCase);

        return $"{endpoint.TrimEnd('/')}/{Uri.EscapeDataString(userName)}";
    }

    private static UserProfile CreateFallbackProfile(string userName)
    {
        var demoEmojis = new List<string> { "🤖", "🚀", "✨", "🔒", "🛰️" };
        
        return new UserProfile(ClassName: "404", Emojis: demoEmojis);
    }

    private sealed class UserProfileResponse
    {
        public string ClassName { get; set; } = string.Empty;
        public List<string> Emojis { get; set; } = [];
    }
}
