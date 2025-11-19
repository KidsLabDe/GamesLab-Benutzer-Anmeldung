namespace BergByte.Scratch.UserRegistration.Playground;

using System;
using System.Collections.Generic;
using System.IO;
using SkiaSharp;

public static class LabelRenderer
{
    private const float Dpi = 300f;
    private const float MmPerInch = 25.4f;

    private static int MmToPx(float mm)
        => (int)MathF.Round(mm * Dpi / MmPerInch);

    public static byte[] CreateLabel(
        IReadOnlyList<string> emojis,
        string className)
    {
        // physical size → pixels
        var width = MmToPx(62f); // printable width (change to 67 if you like)
        var height = MmToPx(35f);

        // basic layout
        var margin = MmToPx(2f); // 2 mm outer margin
        var strokeWidth = 2f;

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Gray8, SKAlphaType.Opaque));
        var canvas = surface.Canvas;

        // background: white
        canvas.Clear(SKColors.White);

        using var borderPaint = new SKPaint
        {
            Color = SKColors.Black,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = strokeWidth,
            IsAntialias = true
        };

        using var textPaint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true,
            TextAlign = SKTextAlign.Left,
            SubpixelText = true
        };

        // Load an emoji-capable font. On Linux, "Noto Color Emoji" is standard.
        // If you are on a minimal environment, you might need to install it:
        // sudo apt install fonts-noto-color-emoji
        using var emojiTypeface = SKTypeface.FromFamilyName("Noto Color Emoji");
        using var defaultTypeface = SKTypeface.Default;

        float contentLeft = margin;
        float contentRight = width - margin;
        float contentTop = margin;
        float fullHeight = height - 2 * margin;

        // --- Row 1: Class Name (1/3 height) ---
        float row1Height = fullHeight / 3f;
        var row1Rect = new SKRect(contentLeft, contentTop, contentRight, contentTop + row1Height);
        canvas.DrawRect(row1Rect, borderPaint);

        textPaint.Typeface = defaultTypeface;
        textPaint.TextSize = row1Height * 0.4f;

        DrawTextCentered(canvas, textPaint, $"Klasse: {className}", row1Rect);

        // --- Row 2: Emojis (2/3 height) ---
        float row2Height = fullHeight * 2f / 3f;
        var row2Rect = new SKRect(contentLeft, contentTop + row1Height, contentRight,
            contentTop + row1Height + row2Height);
        canvas.DrawRect(row2Rect, borderPaint);

        textPaint.Typeface = emojiTypeface ?? defaultTypeface;
        textPaint.TextSize = row2Height * 0.35f;

        var emojiText = string.Join("", emojis);
        DrawTextCentered(canvas, textPaint, emojiText, row2Rect);

        // encode to PNG
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static void DrawTextCentered(SKCanvas canvas, SKPaint paint, string text, SKRect containerRect)
    {
        var textWidth = paint.MeasureText(text);
        var fontMetrics = paint.FontMetrics;
        var textHeight = fontMetrics.Descent - fontMetrics.Ascent;

        var x = containerRect.Left + (containerRect.Width - textWidth) / 2f;
        var y = containerRect.Top + (containerRect.Height + textHeight) / 2f - fontMetrics.Descent;

        canvas.DrawText(text, x, y, paint);
    }
}