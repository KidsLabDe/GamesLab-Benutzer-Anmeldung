using Svg.Skia;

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

    public static byte[] CreateNameplate(string name)
    {
        var width = MmToPx(62f);
        var height = MmToPx(35f);
        var margin = MmToPx(3f);

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Gray8, SKAlphaType.Opaque));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        // Decoration: Rounded Double Border
        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4f
        };

        var rect = new SKRect(margin, margin, width - margin, height - margin);
        canvas.DrawRoundRect(rect, 15, 15, paint);

        paint.StrokeWidth = 1f;
        var innerRect = rect;
        innerRect.Inflate(-5, -5);
        canvas.DrawRoundRect(innerRect, 10, 10, paint);

        // Draw Name (Centered)
        paint.Style = SKPaintStyle.Fill;
        paint.TextAlign = SKTextAlign.Center;
        paint.TextSize = height * 0.3f;
        paint.Typeface = SKTypeface.Default;

        var maxTextWidth = innerRect.Width * 0.9f; // Keep some padding
        var textWidth = paint.MeasureText(name);

        if (textWidth > maxTextWidth)
        {
            // Text is too wide, split into two lines
            var parts = name.Split(' ');
            string line1 = "", line2 = "";

            // Simple heuristic: split roughly in half by word count
            int mid = (parts.Length + 1) / 2;
            line1 = string.Join(" ", parts[..mid]);
            line2 = string.Join(" ", parts[mid..]);

            // Reduce text size slightly for two lines
            paint.TextSize = height * 0.22f;
            var fontMetrics2 = paint.FontMetrics;
            var lineHeight = fontMetrics2.Descent - fontMetrics2.Ascent;

            // Draw first line
            var y1 = height / 2f - lineHeight * 0.6f;
            canvas.DrawText(line1, width / 2f, y1, paint);

            // Draw second line
            var y2 = height / 2f + lineHeight * 0.6f;
            canvas.DrawText(line2, width / 2f, y2, paint);
        }
        else
        {
            // Center text optically (single line)
            var fontMetrics = paint.FontMetrics;
            var textY = height / 2f - (fontMetrics.Ascent + fontMetrics.Descent) / 2f;
            canvas.DrawText(name, width / 2f, textY, paint);
        }

        // Draw Logo (Bottom Right)
        if (File.Exists("kidslab.svg"))
        {
            try
            {
                using var svg = new SKSvg();
                svg.Load("kidslab.svg");
                if (svg.Picture != null)
                {
                    var logoHeight = height * 0.25f;
                    var scale = logoHeight / svg.Picture.CullRect.Height;

                    var matrix = SKMatrix.CreateScale(scale, scale);

                    // Position: Bottom Right with some padding relative to border
                    var transX = width - margin - (svg.Picture.CullRect.Width * scale) - 15;
                    var transY = height - margin - logoHeight - 10;

                    matrix = matrix.PostConcat(SKMatrix.CreateTranslation(transX, transY));

                    canvas.DrawPicture(svg.Picture, matrix);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Failed to load logo: {e.Message}");
            }
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}