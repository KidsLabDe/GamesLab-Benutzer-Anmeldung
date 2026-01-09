using BergByte.Scratch.UserRegistration.Core.Helpers;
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

var serviceProvider = services.BuildServiceProvider();

// Get logger and run test
var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Starting emoji test label generation");

var testUtility = serviceProvider.GetRequiredService<LabelTestUtility>();
testUtility.GenerateEmojiTestImage("emoji_test.png");

logger.LogInformation("Test label generation completed");
