using SkiaSharp;
using Svg.Skia;

namespace BergByte.Scratch.UserRegistration.Core.Helpers;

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
        // 61mm at 300 DPI = 720 dots (full width for Brother QL-570)
        var width = MmToPx(62f); // Brother QL-570 uses 62mm labels
        var height = MmToPx(29f); // Standard 62mm x 29mm address labels

        // basic layout
        var margin = MmToPx(2f); // 2 mm outer margin
        var strokeWidth = 2f;

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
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
        // Note: For SKFontManager.Default.MatchCharacter to work, we might need a specific typeface
        using var emojiTypeface = SKTypeface.FromFamilyName("Noto Color Emoji");
        using var defaultTypeface = SKTypeface.Default;

        float contentLeft = margin;
        float contentRight = width - margin;
        float contentTop = margin;
        float fullHeight = height - 2 * margin;

        // --- Row 1: Class Name ---
        float row1Height = fullHeight * 0.15f; // Even smaller class name
        var row1Rect = new SKRect(contentLeft, contentTop, contentRight, contentTop + row1Height);

        textPaint.Typeface = defaultTypeface;
        textPaint.TextSize = row1Height * 0.8f;

        DrawTextCentered(canvas, textPaint, $"Klasse: {className}", row1Rect);

        // --- Row 2: Emojis ---
        float row2Height = fullHeight * 0.85f;
        var row2Rect = new SKRect(contentLeft, contentTop + row1Height, contentRight,
            contentTop + row1Height + row2Height);

        textPaint.Typeface = emojiTypeface ?? defaultTypeface;
        
        var emojiText = string.Join("", emojis);
        
        // Find best text size for emojis
        // We start with a large size and scale down until it fits the width
        float fontSize = row2Height * 1.2f; // Emojis can often be larger than the nominal font size height
        textPaint.TextSize = fontSize;
        
        float textWidth = textPaint.MeasureText(emojiText);
        float maxWidth = row2Rect.Width;

        while (textWidth > maxWidth && fontSize > 10)
        {
            fontSize -= 2f;
            textPaint.TextSize = fontSize;
            textWidth = textPaint.MeasureText(emojiText);
        }
        
        // Also ensure it doesn't exceed row height significantly
        var metrics = textPaint.FontMetrics;
        float textHeight = metrics.Descent - metrics.Ascent;
        while (textHeight > row2Rect.Height && fontSize > 10)
        {
            fontSize -= 2f;
            textPaint.TextSize = fontSize;
            metrics = textPaint.FontMetrics;
            textHeight = metrics.Descent - metrics.Ascent;
        }

        DrawTextCentered(canvas, textPaint, emojiText, row2Rect);

        // --- Apply Halftoning (Floyd-Steinberg Dithering) ---
        using var snapshot = surface.Snapshot();
        using var ditheredBitmap = ApplyFloydSteinbergDithering(snapshot);

        // encode to PNG
        using var data = ditheredBitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static SKBitmap ApplyFloydSteinbergDithering(SKImage image)
    {
        var bitmap = SKBitmap.FromImage(image);
        var width = bitmap.Width;
        var height = bitmap.Height;

        // Ensure we are working with Bgra8888 for the source
        if (bitmap.ColorType != SKColorType.Bgra8888)
        {
            var bgraBitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
            bitmap.CopyTo(bgraBitmap);
            bitmap.Dispose();
            bitmap = bgraBitmap;
        }

        // Create a Gray8 bitmap for the dithering result
        var grayBitmap = new SKBitmap(width, height, SKColorType.Gray8, SKAlphaType.Opaque);

        // Manually convert to grayscale with luminance formula and alpha blending (assume white background)
        // We apply a non-linear mapping (S-curve) to improve contrast in both dark and light areas.
        // This helps dark emojis like 🐙 keep their detail and light emojis like 🍦 remain visible.
        
        unsafe
        {
            byte* srcPtr = (byte*)bitmap.GetPixels().ToPointer();
            byte* dstPtr = (byte*)grayBitmap.GetPixels().ToPointer();
            int srcRowBytes = bitmap.RowBytes;
            int dstRowBytes = grayBitmap.RowBytes;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Bgra8888
                    byte* pixel = srcPtr + (y * srcRowBytes) + (x * 4);
                    byte b = pixel[0];
                    byte g = pixel[1];
                    byte r = pixel[2];
                    byte a = pixel[3];

                    // Alpha blend with white background
                    float alpha = a / 255f;
                    float rb = r * alpha + 255 * (1 - alpha);
                    float gb = g * alpha + 255 * (1 - alpha);
                    float bb = b * alpha + 255 * (1 - alpha);

                    // Standard luminance formula
                    float grayValue = 0.299f * rb + 0.587f * gb + 0.114f * bb;
                    
                    // Normalize to 0.0 - 1.0
                    float n = grayValue / 255f;

                    // Apply a subtle S-curve to increase contrast.
                    // This darkens light-grays slightly and lightens dark-grays slightly relative to their ends,
                    // but primarily it preserves the midtones where details usually are.
                    // However, for thermal printers, we often want to "stretch" the midtones.
                    
                    // Simple contrast stretch:
                    // we want to ensure 0.95 (very light) doesn't just disappear into white (1.0)
                    // and 0.05 (very dark) doesn't just disappear into black (0.0)
                    // after dithering.
                    
                    if (n > 0.8f && n < 0.99f) 
                    {
                        // Darken highlights slightly to ensure they produce some dots, 
                        // but leave pure white (or very close to it) alone.
                        n = 0.8f + (n - 0.8f) * 0.5f; 
                    }
                    else if (n < 0.2f)
                    {
                        // Lighten shadows slightly to ensure they don't go pure black
                        n = n * 1.5f;
                    }

                    // Re-scale and clamp
                    grayValue = n * 255f;
                    
                    if (grayValue > 255) grayValue = 255;
                    if (grayValue < 0) grayValue = 0;

                    dstPtr[y * dstRowBytes + x] = (byte)grayValue;
                }
            }
        }

        bitmap.Dispose();
        bitmap = grayBitmap;

        IntPtr pixels = bitmap.GetPixels();
        int rowBytes = bitmap.RowBytes;

        unsafe
        {
            byte* ptr = (byte*)pixels.ToPointer();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int offset = y * rowBytes + x;
                    int oldPixel = ptr[offset];
                    int newPixel = oldPixel < 128 ? 0 : 255;
                    ptr[offset] = (byte)newPixel;

                    int error = oldPixel - newPixel;

                    // Distribute error
                    if (x + 1 < width)
                    {
                        int nextOffset = y * rowBytes + (x + 1);
                        ptr[nextOffset] = Clamp(ptr[nextOffset] + (error * 7 / 16));
                    }

                    if (y + 1 < height)
                    {
                        if (x > 0)
                        {
                            int belowLeftOffset = (y + 1) * rowBytes + (x - 1);
                            ptr[belowLeftOffset] = Clamp(ptr[belowLeftOffset] + (error * 3 / 16));
                        }

                        int belowOffset = (y + 1) * rowBytes + x;
                        ptr[belowOffset] = Clamp(ptr[belowOffset] + (error * 5 / 16));

                        if (x + 1 < width)
                        {
                            int belowRightOffset = (y + 1) * rowBytes + (x + 1);
                            ptr[belowRightOffset] = Clamp(ptr[belowRightOffset] + (error * 1 / 16));
                        }
                    }
                }
            }
        }

        return bitmap;
    }

    private static byte Clamp(int value)
    {
        if (value < 0) return 0;
        if (value > 255) return 255;
        return (byte)value;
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
        // 61mm at 300 DPI = 720 dots (full width for Brother QL-570)
        var width = MmToPx(62f);
        var height = MmToPx(29f);
        var margin = MmToPx(3f);

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        // Decoration: Rounded Double Border
        using var borderPaint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4f
        };

        var rect = new SKRect(margin, margin, width - margin, height - margin);
        canvas.DrawRoundRect(rect, 15, 15, borderPaint);

        borderPaint.StrokeWidth = 1f;
        var innerRect = rect;
        innerRect.Inflate(-5, -5);
        canvas.DrawRoundRect(innerRect, 10, 10, borderPaint);

        var contentRect = innerRect;
        contentRect.Inflate(-10, -10);

        // Draw Name (Centered)
        using var textPaint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
            TextAlign = SKTextAlign.Center,
            Typeface = SKTypeface.Default
        };

        // Try to fit text on one line first
        var maxTextWidth = contentRect.Width;
        var initialTextSize = height * 0.4f;
        textPaint.TextSize = initialTextSize;

        var textWidth = textPaint.MeasureText(name);

        if (textWidth <= maxTextWidth)
        {
            // Scale up if it's too small
            while (textWidth < maxTextWidth * 0.9f && textPaint.TextSize < height * 0.6f)
            {
                textPaint.TextSize += 1f;
                textWidth = textPaint.MeasureText(name);
            }

            // Scale down if it's too big
            while (textWidth > maxTextWidth && textPaint.TextSize > 10)
            {
                textPaint.TextSize -= 1f;
                textWidth = textPaint.MeasureText(name);
            }

            var fontMetrics = textPaint.FontMetrics;
            var textY = height / 2f - (fontMetrics.Ascent + fontMetrics.Descent) / 2f;
            canvas.DrawText(name, width / 2f, textY, textPaint);
        }
        else
        {
            // Try splitting into two lines
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
            {
                // Simple heuristic: split roughly in half by word count
                int mid = (parts.Length + 1) / 2;
                var line1 = string.Join(" ", parts[..mid]);
                var line2 = string.Join(" ", parts[mid..]);

                textPaint.TextSize = height * 0.3f;
                
                // Adjust size for both lines to fit
                void ScaleToFit(string l1, string l2)
                {
                    while ((textPaint.MeasureText(l1) > maxTextWidth || textPaint.MeasureText(l2) > maxTextWidth) && textPaint.TextSize > 10)
                    {
                        textPaint.TextSize -= 1f;
                    }
                }
                
                ScaleToFit(line1, line2);

                var fontMetrics = textPaint.FontMetrics;
                var lineHeight = fontMetrics.Descent - fontMetrics.Ascent;
                var totalTextHeight = lineHeight * 1.2f;

                var y1 = height / 2f - (totalTextHeight / 2f) - fontMetrics.Ascent;
                var y2 = y1 + lineHeight;

                canvas.DrawText(line1, width / 2f, y1, textPaint);
                canvas.DrawText(line2, width / 2f, y2, textPaint);
            }
            else
            {
                // Single long word, just scale down
                while (textWidth > maxTextWidth && textPaint.TextSize > 10)
                {
                    textPaint.TextSize -= 1f;
                    textWidth = textPaint.MeasureText(name);
                }

                var fontMetrics = textPaint.FontMetrics;
                var textY = height / 2f - (fontMetrics.Ascent + fontMetrics.Descent) / 2f;
                canvas.DrawText(name, width / 2f, textY, textPaint);
            }
        }

        // Draw Logo (Bottom Right)
        try
        {
            using var svg = new SKSvg();
            using (var stream = StreamHelper.GenerateStreamFromString(Svgs.KidsLab))
                svg.Load(stream);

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

        // --- Apply Halftoning (Floyd-Steinberg Dithering) ---
        using var snapshot = surface.Snapshot();
        using var ditheredBitmap = ApplyFloydSteinbergDithering(snapshot);

        // encode to PNG
        using var data = ditheredBitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}