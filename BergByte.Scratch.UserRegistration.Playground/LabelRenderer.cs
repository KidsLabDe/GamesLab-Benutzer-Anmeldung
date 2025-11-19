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
        string userName,
        IReadOnlyList<string> emojis,
        string className)
    {
        // physical size → pixels
        int width = MmToPx(62f); // printable width (change to 67 if you like)
        int height = MmToPx(35f);

        // basic layout
        int margin = MmToPx(2f); // 2 mm outer margin
        float strokeWidth = 2f;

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

        // three rows
        int rowCount = 3;
        float rowHeight = (height - 2 * margin) / (float)rowCount;
        float contentLeft = margin;
        float contentRight = width - margin;

        // choose a text size that fits nicely into a row
        textPaint.TextSize = rowHeight * 0.35f;

        // build strings
        string userText = $"User: {userName}";
        string emojiText = string.Join(" -> ", emojis); // e.g. 😊 -> 🥰 -> 😎 ...
        string classText = $"Class: {className}";

        string[] lines = { userText, emojiText, classText };

        for (int i = 0; i < rowCount; i++)
        {
            float top = margin + i * rowHeight;
            float bottom = top + rowHeight;

            // Switch to emoji font for the second line (index 1), fallback to default otherwise
            textPaint.Typeface = (i == 1 && emojiTypeface != null) ? emojiTypeface : defaultTypeface;

            // rectangle for this row
            var rect = new SKRect(contentLeft, top, contentRight, bottom);
            canvas.DrawRect(rect, borderPaint);

            // measure text
            string text = lines[i];
            if (string.IsNullOrEmpty(text))
                continue;

            textPaint.MeasureText(text, ref rect); // rect now has text bounds (width/height)

            // We actually only need width and height
            float textWidth = textPaint.MeasureText(text);
            var fontMetrics = textPaint.FontMetrics;
            float textHeight = fontMetrics.Descent - fontMetrics.Ascent;

            // center text in the row rectangle
            float x = contentLeft + (contentRight - contentLeft - textWidth) / 2f;
            float y = top + (rowHeight + textHeight) / 2f - fontMetrics.Descent;

            canvas.DrawText(text, x, y, textPaint);
        }

        // encode to PNG
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}