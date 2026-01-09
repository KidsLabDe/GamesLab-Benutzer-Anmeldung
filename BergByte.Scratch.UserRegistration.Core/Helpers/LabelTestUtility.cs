using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace BergByte.Scratch.UserRegistration.Core.Helpers;

/// <summary>
/// Utility class for generating test images to verify emoji rendering and dithering quality.
/// </summary>
public class LabelTestUtility
{
    private readonly ILogger<LabelTestUtility> _logger;
    private readonly LabelRenderer _labelRenderer;

    public LabelTestUtility(ILogger<LabelTestUtility> logger, LabelRenderer labelRenderer)
    {
        _logger = logger;
        _labelRenderer = labelRenderer;
    }
    /// <summary>
    /// Generates test images showing emoji rendering with thermal printer dithering.
    /// Creates both a standard label and a high-resolution 5x5 grid for quality inspection.
    /// </summary>
    /// <param name="outputPath">Path where the standard label test image will be saved. Defaults to "emoji_test.png".</param>
    /// <remarks>
    /// Also generates "emoji_grid_test.png" in the same directory for detailed inspection of dithering quality.
    /// </remarks>
    public void GenerateEmojiTestImage(string outputPath = "emoji_test.png")
    {
        _logger.LogInformation("Starting emoji test image generation");

        try
        {
            var emojis = new List<string>
            {
                "😀", "🐢", "🐙", "🐵", "🦄", "🍕", "💩", "🚀", "🌈", "🎮",
                "⚽", "🍦", "🦖", "🎸", "🌟", "🐱", "🐶", "🍎", "🎂", "🚗",
                "✈️", "🏠", "🌺", "🦋", "🎈"
            };

            _logger.LogDebug("Test will use {EmojiCount} emojis", emojis.Count);

            if (emojis.Count == 0)
            {
                _logger.LogWarning("No emojis provided for test image generation");
                return;
            }

            // Create a standard label first
            _logger.LogDebug("Creating standard label with all emojis");
            var labelData = _labelRenderer.CreateLabel(emojis, "All Emojis");
            File.WriteAllBytes(outputPath, labelData);
            _logger.LogInformation("Standard emoji label generated: {OutputPath} ({SizeBytes} bytes)", outputPath, labelData.Length);

            // Also create a large grid for easier inspection
            var gridOutputPath = "emoji_grid_test.png";
            _logger.LogDebug("Creating high-resolution emoji grid");
            var gridData = CreateEmojiGrid(emojis);
            File.WriteAllBytes(gridOutputPath, gridData);
            _logger.LogInformation("Emoji grid test generated: {OutputPath} ({SizeBytes} bytes)", gridOutputPath, gridData.Length);

            _logger.LogInformation("Emoji test image generation completed successfully");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Permission denied writing to '{OutputPath}'", outputPath);
            throw;
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "IO error writing test images");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate emoji test images");
            throw;
        }
    }

    private byte[] CreateEmojiGrid(List<string> emojis)
    {
        // 5x5 grid
        int columns = 5;
        int rows = 5;
        int cellSize = 200;
        int width = columns * cellSize;
        int height = rows * cellSize;

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        using var textPaint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true,
            TextAlign = SKTextAlign.Center,
            TextSize = cellSize * 0.7f
        };

        using var emojiTypeface = SKTypeface.FromFamilyName("Noto Color Emoji");
        textPaint.Typeface = emojiTypeface;

        for (int i = 0; i < emojis.Count; i++)
        {
            int col = i % columns;
            int row = i / columns;

            float x = col * cellSize + cellSize / 2f;
            float y = row * cellSize + cellSize / 2f + (textPaint.TextSize * 0.35f);

            var emoji = emojis[i].TrimEnd('\uFE0F');
            canvas.DrawText(emoji, x, y, textPaint);
        }

        return EncodeDithered(surface);
    }

    private byte[] EncodeDithered(SKSurface surface)
    {
        using var snapshot = surface.Snapshot();
        using var dithered = _labelRenderer.ApplyFloydSteinbergDithering(snapshot);
        using var data = dithered.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
