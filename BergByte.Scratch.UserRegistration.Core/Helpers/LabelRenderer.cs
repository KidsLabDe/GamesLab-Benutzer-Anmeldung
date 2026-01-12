using Microsoft.Extensions.Logging;
using SkiaSharp;
using Svg.Skia;

namespace BergByte.Scratch.UserRegistration.Core.Helpers;

public class LabelRenderer(ILogger<LabelRenderer> logger)
{
    private const float Dpi = 300f;
    private const float MmPerInch = 25.4f;

    // Dithering algorithm constants for thermal printer optimization
    /// <summary>
    /// Upper threshold for highlight darkening. Values above this are considered pure white and left unchanged.
    /// Thermal printers struggle with very light grays, so we keep pure white distinct.
    /// </summary>
    private const float HighlightDarkeningUpperThreshold = 0.999f;

    /// <summary>
    /// Lower threshold for highlight darkening. Values below this don't need adjustment.
    /// This corresponds to mid-tones that already print well on thermal printers.
    /// </summary>
    private const float HighlightDarkeningLowerThreshold = 0.4f;

    /// <summary>
    /// Maximum darkening applied to highlights near white. Uses quadratic falloff for natural transition.
    /// Higher values make light emojis more visible but may lose detail in bright areas.
    /// </summary>
    private const float HighlightDarkeningStrength = 0.2f;

    /// <summary>
    /// Threshold below which shadows are lightened to preserve detail.
    /// Prevents dark emojis from becoming solid black blobs on thermal printers.
    /// </summary>
    private const float ShadowLighteningThreshold = 0.2f;

    /// <summary>
    /// Factor by which shadows are lightened. Values &gt; 1.0 brighten, &lt; 1.0 darken.
    /// 1.5x was found to provide good detail retention for dark emojis like 🐙.
    /// </summary>
    private const float ShadowLighteningFactor = 1.5f;

    private static int MmToPx(float mm)
        => (int)MathF.Round(mm * Dpi / MmPerInch);

    /// <summary>
    /// Creates a thermal printer label with emoji icons and class name.
    /// </summary>
    /// <param name="emojis">List of emoji characters to display on the label.</param>
    /// <param name="className">The class name to display at the top of the label.</param>
    /// <param name="userName">The user's first name.</param>
    /// <param name="baseUrl">The base URL of the scratch API for the website field.</param>
    /// <returns>PNG image data as byte array, optimized for monochrome thermal printing with Floyd-Steinberg dithering.</returns>
    public byte[] CreateLabel(
        IReadOnlyList<string> emojis,
        string className,
        string userName,
        string? baseUrl = null)
    {
        logger.LogDebug("Creating label for user '{UserName}' in class '{ClassName}' with {EmojiCount} emojis", userName, className, emojis.Count);

        if (emojis == null || emojis.Count == 0)
        {
            logger.LogWarning("CreateLabel called with empty or null emoji list for class '{ClassName}'", className);
        }

        try
        {
            // physical size → pixels
            // 61mm at 300 DPI = 720 dots (full width for Brother QL-570)
            var width = MmToPx(62f); // Brother QL-570 uses 62mm labels
            var height = MmToPx(29f); // Standard 62mm x 29mm address labels

            logger.LogTrace("Label dimensions: {Width}x{Height}px at {Dpi} DPI", width, height, Dpi);

            // basic layout
            var margin = MmToPx(2f); // 2 mm outer margin
            var strokeWidth = 2f;

            using var surface =
                SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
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
                IsAntialias = true
            };
            using var textFont = new SKFont
            {
                Subpixel = true
            };

            // Load an emoji-capable font. On Linux, "Noto Color Emoji" is standard.
            // If you are on a minimal environment, you might need to install it:
            // sudo apt install fonts-noto-color-emoji
            // Note: For SKFontManager.Default.MatchCharacter to work, we might need a specific typeface
            using var emojiTypeface = SKTypeface.FromFamilyName("Noto Color Emoji");
            using var defaultTypeface = SKTypeface.Default;

            if (emojiTypeface == null)
            {
                logger.LogWarning(
                    "Noto Color Emoji font not found. Emojis may not render correctly. Install with: sudo apt install fonts-noto-color-emoji");
            }
            else
            {
                logger.LogTrace("Using emoji font: {FontFamily}", emojiTypeface.FamilyName);
            }

            float contentLeft = margin;
            float contentRight = width - margin;
            float contentTop = margin;
            float fullHeight = height - 2 * margin;

            // --- Row 1: Header (Class, Name & Website) ---
            float row1Height = fullHeight * 0.35f;
            var row1Rect = new SKRect(contentLeft, contentTop, contentRight, contentTop + row1Height);

            textFont.Typeface = defaultTypeface;
            textFont.Size = (row1Height / 3f) * 0.8f;

            var classRect = new SKRect(row1Rect.Left, row1Rect.Top, row1Rect.Right, row1Rect.Top + row1Height / 3f);
            var nameRect = new SKRect(row1Rect.Left, row1Rect.Top + row1Height / 3f, row1Rect.Right, row1Rect.Top + 2 * row1Height / 3f);
            var websiteRect = new SKRect(row1Rect.Left, row1Rect.Top + 2 * row1Height / 3f, row1Rect.Right, row1Rect.Bottom);

            DrawTextCentered(canvas, textPaint, textFont, $"Klasse: {className}", classRect);
            DrawTextCentered(canvas, textPaint, textFont, $"Name: {userName}", nameRect);

            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                var websiteText = $"Webseite: {baseUrl.TrimEnd('/')}";
                DrawTextCentered(canvas, textPaint, textFont, websiteText, websiteRect);
            }

            // --- Row 2: Emojis ---
            float row2Height = fullHeight * 0.65f;
            var row2Rect = new SKRect(contentLeft, contentTop + row1Height, contentRight,
                contentTop + row1Height + row2Height);

            textFont.Typeface = emojiTypeface ?? defaultTypeface;

            var emojiText = string.Join("", (emojis ?? Array.Empty<string>()).Where(e => e != null));
            logger.LogTrace("Rendering emoji text: {EmojiText}", emojiText);

            // Find best text size for emojis
            // We start with a large size and scale down until it fits the width
            float fontSize = row2Height * 1.2f; // Emojis can often be larger than the nominal font size height
            textFont.Size = fontSize;

            float textWidth = textFont.MeasureText(emojiText);
            float maxWidth = row2Rect.Width;

            while (textWidth > maxWidth && fontSize > 10)
            {
                fontSize -= 2f;
                textFont.Size = fontSize;
                textWidth = textFont.MeasureText(emojiText);
            }

            // Also ensure it doesn't exceed row height significantly
            var metrics = textFont.Metrics;
            float textHeight = metrics.Descent - metrics.Ascent;
            while (textHeight > row2Rect.Height && fontSize > 10)
            {
                fontSize -= 2f;
                textFont.Size = fontSize;
                metrics = textFont.Metrics;
                textHeight = metrics.Descent - metrics.Ascent;
            }

            logger.LogTrace("Final emoji font size: {FontSize}px", fontSize);

            DrawTextCentered(canvas, textPaint, textFont, emojiText, row2Rect);

            // --- Apply Halftoning (Floyd-Steinberg Dithering) ---
            logger.LogDebug("Applying Floyd-Steinberg dithering for thermal printer optimization");
            using var snapshot = surface.Snapshot();
            using var ditheredBitmap = ApplyFloydSteinbergDithering(snapshot);

            // encode to PNG
            logger.LogTrace("Encoding label to PNG format");
            using var data = ditheredBitmap.Encode(SKEncodedImageFormat.Png, 100);
            var result = data.ToArray();

            logger.LogDebug("Label created successfully. Size: {SizeBytes} bytes", result.Length);
            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create label for class '{ClassName}' with {EmojiCount} emojis", className,
                emojis?.Count ?? 0);
            throw;
        }
    }

    /// <summary>
    /// Applies Floyd-Steinberg dithering algorithm to convert color images to monochrome for thermal printing.
    /// Includes thermal printer optimizations: darkens highlights and lightens shadows for better emoji visibility.
    /// </summary>
    /// <param name="image">The source image to dither.</param>
    /// <returns>A new grayscale bitmap with dithering applied. Caller is responsible for disposing.</returns>
    /// <remarks>
    /// This method uses unsafe code for performance. It performs two passes:
    /// 1. Converts to grayscale with contrast adjustments optimized for thermal printers
    /// 2. Applies Floyd-Steinberg error diffusion for halftoning
    /// </remarks>
    internal SKBitmap ApplyFloydSteinbergDithering(SKImage image)
    {
        logger.LogTrace("Starting Floyd-Steinberg dithering on {Width}x{Height} image", image.Width, image.Height);

        try
        {
            using var sourceBitmap = SKBitmap.FromImage(image);
            var width = sourceBitmap.Width;
            var height = sourceBitmap.Height;

            // Ensure we are working with Bgra8888 for the source
            SKBitmap workingBitmap;
            if (sourceBitmap.ColorType != SKColorType.Bgra8888)
            {
                logger.LogTrace("Converting source bitmap from {SourceColorType} to Bgra8888", sourceBitmap.ColorType);
                workingBitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
                sourceBitmap.CopyTo(workingBitmap);
            }
            else
            {
                // Create a copy to avoid modifying the source
                workingBitmap = sourceBitmap.Copy();
            }

            // Create a Gray8 bitmap for the dithering result
            var grayBitmap = new SKBitmap(width, height, SKColorType.Gray8, SKAlphaType.Opaque);
            logger.LogTrace("Converting to grayscale with thermal printer contrast adjustments");

            // Manually convert to grayscale with luminance formula and alpha blending (assume white background)
            // We apply a non-linear mapping (S-curve) to improve contrast in both dark and light areas.
            // This helps dark emojis like 🐙 keep their detail and light emojis like 🍦 remain visible.

            unsafe
            {
                byte* srcPtr = (byte*)workingBitmap.GetPixels().ToPointer();
                byte* dstPtr = (byte*)grayBitmap.GetPixels().ToPointer();
                int srcRowBytes = workingBitmap.RowBytes;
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

                        // Apply mapping curve to improve visibility on thermal printer
                        if (n < HighlightDarkeningUpperThreshold && n > HighlightDarkeningLowerThreshold)
                        {
                            // Darken highlights to ensure they produce visible dots on thermal printer.
                            // Uses quadratic falloff: darkening is most aggressive near white
                            // and tapers off to zero at the lower threshold.

                            // Calculate distance from lower threshold (0.0 at threshold, 1.0 at white)
                            float dist = (n - HighlightDarkeningLowerThreshold) /
                                         (HighlightDarkeningUpperThreshold - HighlightDarkeningLowerThreshold);

                            // Apply quadratic curve for smooth, natural transition
                            float adjustment = HighlightDarkeningStrength * dist * dist;
                            n = n - adjustment;
                        }
                        else if (n < ShadowLighteningThreshold)
                        {
                            // Lighten shadows to preserve detail and prevent solid black areas
                            n = n * ShadowLighteningFactor;
                        }

                        // Re-scale and clamp
                        grayValue = n * 255f;

                        if (grayValue > 255) grayValue = 255;
                        if (grayValue < 0) grayValue = 0;

                        dstPtr[y * dstRowBytes + x] = (byte)grayValue;
                    }
                }
            }

            // Dispose of the working bitmap now that we've converted to grayscale
            workingBitmap.Dispose();

            // Apply Floyd-Steinberg dithering to the grayscale bitmap
            logger.LogTrace("Applying error diffusion dithering");
            IntPtr pixels = grayBitmap.GetPixels();
            int rowBytes = grayBitmap.RowBytes;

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

            logger.LogTrace("Dithering completed successfully");
            return grayBitmap;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply Floyd-Steinberg dithering to {Width}x{Height} image", image.Width,
                image.Height);
            throw;
        }
    }

    /// <summary>
    /// Processes an uploaded PNG image for thermal printing by scaling it to label size and applying dithering.
    /// </summary>
    /// <param name="imageBytes">The raw PNG data of the uploaded image.</param>
    /// <returns>Processed PNG image data optimized for thermal printing.</returns>
    public byte[] ProcessUploadedImage(byte[] imageBytes)
    {
        logger.LogDebug("Processing uploaded image for thermal printing. Input size: {SizeBytes} bytes", imageBytes.Length);

        try
        {
            var width = MmToPx(62f);
            var height = MmToPx(29f);

            using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
            var canvas = surface.Canvas;
            canvas.Clear(SKColors.White);

            using var sourceBitmap = SKBitmap.Decode(imageBytes);
            if (sourceBitmap == null)
            {
                logger.LogError("Failed to decode uploaded image bytes");
                throw new ArgumentException("Invalid image data", nameof(imageBytes));
            }

            // Calculate scaling to fit the label while maintaining aspect ratio
            float scale = Math.Min((float)width / sourceBitmap.Width, (float)height / sourceBitmap.Height);
            float targetWidth = sourceBitmap.Width * scale;
            float targetHeight = sourceBitmap.Height * scale;
            float x = (width - targetWidth) / 2f;
            float y = (height - targetHeight) / 2f;

            var destRect = new SKRect(x, y, x + targetWidth, y + targetHeight);
            
            using var paint = new SKPaint
            {
                IsAntialias = true
            };

            using var sourceImage = SKImage.FromBitmap(sourceBitmap);
            canvas.DrawImage(sourceImage, destRect, SKSamplingOptions.Default, paint);

            // Apply dithering
            using var snapshot = surface.Snapshot();
            using var ditheredBitmap = ApplyFloydSteinbergDithering(snapshot);

            // Encode to PNG
            using var data = ditheredBitmap.Encode(SKEncodedImageFormat.Png, 100);
            var result = data.ToArray();

            logger.LogDebug("Image processed successfully. Result size: {SizeBytes} bytes", result.Length);
            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process uploaded image");
            throw;
        }
    }

    private static byte Clamp(int value)
    {
        if (value < 0) return 0;
        if (value > 255) return 255;
        return (byte)value;
    }

    private static void DrawTextCentered(SKCanvas canvas, SKPaint paint, SKFont font, string text, SKRect containerRect)
    {
        var trimmedText = text.TrimEnd('\uFE0F');
        var textWidth = font.MeasureText(trimmedText);
        var fontMetrics = font.Metrics;
        var textHeight = fontMetrics.Descent - fontMetrics.Ascent;

        var x = containerRect.Left + (containerRect.Width - textWidth) / 2f;
        var y = containerRect.Top + (containerRect.Height + textHeight) / 2f - fontMetrics.Descent;

        canvas.DrawText(trimmedText, x, y, SKTextAlign.Left, font, paint);
    }

    /// <summary>
    /// Creates a decorative nameplate label for thermal printing.
    /// </summary>
    /// <param name="name">The name to display on the nameplate. Long names are automatically wrapped or scaled.</param>
    /// <returns>PNG image data as byte array, optimized for monochrome thermal printing with Floyd-Steinberg dithering.</returns>
    /// <remarks>
    /// The nameplate features a rounded double border and includes the KidsLab logo in the bottom-right corner.
    /// Text is automatically sized and wrapped to fit within the label dimensions.
    /// </remarks>
    public byte[] CreateNameplate(string name)
    {
        logger.LogDebug("Creating nameplate for '{Name}'", name);

        if (string.IsNullOrWhiteSpace(name))
        {
            logger.LogWarning("CreateNameplate called with null or empty name");
        }

        try
        {
            // 61mm at 300 DPI = 720 dots (full width for Brother QL-570)
            var width = MmToPx(62f);
            var height = MmToPx(29f);
            var margin = MmToPx(3f);

            logger.LogTrace("Nameplate dimensions: {Width}x{Height}px", width, height);

            logger.LogTrace("Nameplate dimensions: {Width}x{Height}px", width, height);

            using var surface =
                SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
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
                Style = SKPaintStyle.Fill
            };
            using var textFont = new SKFont
            {
                Typeface = SKTypeface.Default
            };

            // Try to fit text on one line first
            var maxTextWidth = contentRect.Width;
            var initialTextSize = height * 0.4f;
            textFont.Size = initialTextSize;

            var textWidth = textFont.MeasureText(name);

            if (textWidth <= maxTextWidth)
            {
                // Scale up if it's too small
                while (textWidth < maxTextWidth * 0.9f && textFont.Size < height * 0.6f)
                {
                    textFont.Size += 1f;
                    textWidth = textFont.MeasureText(name);
                }

                // Scale down if it's too big
                while (textWidth > maxTextWidth && textFont.Size > 10)
                {
                    textFont.Size -= 1f;
                    textWidth = textFont.MeasureText(name);
                }

                var fontMetrics = textFont.Metrics;
                var textY = height / 2f - (fontMetrics.Ascent + fontMetrics.Descent) / 2f;
                canvas.DrawText(name, width / 2f, textY, SKTextAlign.Center, textFont, textPaint);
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

                    textFont.Size = height * 0.3f;

                    // Adjust size for both lines to fit
                    void ScaleToFit(string l1, string l2)
                    {
                        while ((textFont.MeasureText(l1) > maxTextWidth || textFont.MeasureText(l2) > maxTextWidth) &&
                               textFont.Size > 10)
                        {
                            textFont.Size -= 1f;
                        }
                    }

                    ScaleToFit(line1, line2);

                    var fontMetrics = textFont.Metrics;
                    var lineHeight = fontMetrics.Descent - fontMetrics.Ascent;
                    var totalTextHeight = lineHeight * 1.2f;

                    var y1 = height / 2f - (totalTextHeight / 2f) - fontMetrics.Ascent;
                    var y2 = y1 + lineHeight;

                    canvas.DrawText(line1, width / 2f, y1, SKTextAlign.Center, textFont, textPaint);
                    canvas.DrawText(line2, width / 2f, y2, SKTextAlign.Center, textFont, textPaint);
                }
                else
                {
                    // Single long word, just scale down
                    while (textWidth > maxTextWidth && textFont.Size > 10)
                    {
                        textFont.Size -= 1f;
                        textWidth = textFont.MeasureText(name);
                    }

                    var fontMetrics = textFont.Metrics;
                    var textY = height / 2f - (fontMetrics.Ascent + fontMetrics.Descent) / 2f;
                    canvas.DrawText(name, width / 2f, textY, SKTextAlign.Center, textFont, textPaint);
                }
            }

            // Draw Logo (Bottom Right)
            try
            {
                logger.LogTrace("Loading KidsLab logo");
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
                    logger.LogTrace("Logo rendered successfully");
                }
                else
                {
                    logger.LogWarning("SVG picture was null after loading");
                }
            }
            catch (Exception e)
            {
                logger.LogError(e, "Failed to load and render KidsLab logo");
            }

            // --- Apply Halftoning (Floyd-Steinberg Dithering) ---
            logger.LogDebug("Applying Floyd-Steinberg dithering to nameplate");
            using var snapshot = surface.Snapshot();
            using var ditheredBitmap = ApplyFloydSteinbergDithering(snapshot);

            // encode to PNG
            logger.LogTrace("Encoding nameplate to PNG format");
            using var data = ditheredBitmap.Encode(SKEncodedImageFormat.Png, 100);
            var result = data.ToArray();

            logger.LogDebug("Nameplate created successfully for '{Name}'. Size: {SizeBytes} bytes", name,
                result.Length);
            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create nameplate for '{Name}'", name);
            throw;
        }
    }
}