using SkiaSharp;

namespace BergByte.Scratch.UserRegistration.Core.Helpers;

public static class LabelTestUtility
{
    public static void GenerateEmojiTestImage(string outputPath = "emoji_test.png")
    {
        var emojis = new List<string>
        {
            "😀", "🐢", "🐙", "🐵", "🦄", "🍕", "💩", "🚀", "🌈", "🎮", 
            "⚽", "🍦", "🦖", "🎸", "🌟", "🐱", "🐶", "🍎", "🎂", "🚗", 
            "✈️", "🏠", "🌺", "🦋", "🎈"
        };

        // Create a standard label first
        var labelData = LabelRenderer.CreateLabel(emojis, "All Emojis");
        File.WriteAllBytes(outputPath, labelData);
        Console.WriteLine($"Standard emoji label generated: {outputPath}");

        // Also create a large grid for easier inspection
        var gridOutputPath = "emoji_grid_test.png";
        var gridData = CreateEmojiGrid(emojis);
        File.WriteAllBytes(gridOutputPath, gridData);
        Console.WriteLine($"Emoji grid test generated: {gridOutputPath}");
    }

    private static byte[] CreateEmojiGrid(List<string> emojis)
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

        // Apply the same dithering logic from LabelRenderer
        // We need to use reflection or just copy-paste if it's private, 
        // but wait, ApplyFloydSteinbergDithering is private in LabelRenderer.
        // Let's make it internal or call it via a wrapper.
        
        // For now, I'll use a hacky way: call CreateLabel with just one emoji and see? 
        // No, I'll just make ApplyFloydSteinbergDithering internal.
        
        // Actually, I'll just use the CreateLabel output for now, 
        // but if I want a grid, I need to expose the dithering.
        
        return EncodeDithered(surface);
    }

    private static byte[] EncodeDithered(SKSurface surface)
    {
        using var snapshot = surface.Snapshot();
        using var dithered = LabelRenderer.ApplyFloydSteinbergDithering(snapshot);
        using var data = dithered.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
