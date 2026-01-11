using BergByte.Scratch.UserRegistration.Core.Helpers;
using BergByte.Scratch.UserRegistration.Core.Models;
using BergByte.Scratch.UserRegistration.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Setup dependency injection
var services = new ServiceCollection();

// Configure logging
services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Debug);
});

// Register services
services.AddSingleton<LabelRenderer>();
services.AddSingleton<LabelTestUtility>();

// WLED Configuration and Services
services.Configure<WledConfig>(options =>
{
    options.IpAddress = "192.168.178.163"; // Default for testing
    options.SuccessPreset = 2;
    options.DefaultPreset = 1;
    options.DurationMs = 1000;
});
services.AddHttpClient<IWledService, WledService>();
services.AddSingleton<WledTestUtility>();

var serviceProvider = services.BuildServiceProvider();

// Run tests
var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

// 1. Emoji Label Test
// logger.LogInformation("--- Starting Emoji Test Label Generation ---");
// var testUtility = serviceProvider.GetRequiredService<LabelTestUtility>();
// testUtility.GenerateEmojiTestImage("emoji_test.png");
// logger.LogInformation("Emoji test label generation completed");

// 2. WLED API Test
logger.LogInformation("--- Starting WLED API Test ---");
var wledTestUtility = serviceProvider.GetRequiredService<WledTestUtility>();
await wledTestUtility.RunTestAsync();
logger.LogInformation("WLED API test completed");
