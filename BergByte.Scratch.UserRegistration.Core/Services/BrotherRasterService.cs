using BergByte.Scratch.UserRegistration.Core.Services.PrintServer;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace BergByte.Scratch.UserRegistration.Core.Services;

public class BrotherRasterService
{
    private readonly ILogger<BrotherRasterService> _logger;

    // Standard path for the first USB printer on Linux
    private const string PrinterDevicePath = "/dev/usb/lp0";
    private const int BusyRetryDelayMs = 1000;

    public BrotherRasterService(ILogger<BrotherRasterService> logger)
    {
        _logger = logger;
    }

    public async Task PrintDirectAsync()
    {
        if (!File.Exists(PrinterDevicePath))
        {
            _logger.LogError("Printer not found at {Path}. Ensure Docker maps the device and no other process is locking it.",
                PrinterDevicePath);
            return;
        }

        try
        {
            // 1. Build the Raster Command payload
            // Reference: cv_qlseries_eng_raster_600.pdf
            var commands = new List<byte>();

            // A. Invalidate (Reset) - Send 200+ zeros to clear buffer
            commands.AddRange(Enumerable.Repeat((byte)0x00, 200));

            // B. Initialize (ESC @)
            commands.AddRange(new byte[] { 0x1B, 0x40 });

            // C. Switch to Raster Mode (ESC i a 1)
            // This tells the printer to stop interpreting text and start listening for pixel data
            commands.AddRange(new byte[] { 0x1B, 0x69, 0x61, 0x01 });

            // D. Set Media Status (ESC i z ...)
            // This is critical. Flags determine width/length.
            // Example for 62mm Continuous Tape (Common for QL-560)
            // We might need to tweak these hex values based on the exact tape installed.
            byte flags = 0x84; // Format View
            byte mediaType = 0x0A; // Continuous Tape
            byte width = 62; // 62mm
            byte length = 0; // 0 for continuous

            commands.AddRange(new byte[]
            {
                0x1B, 0x69, 0x7A,
                flags, mediaType, width, length,
                0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00
            }); // Fixed padding

            // E. Send Raster Data
            // The QL-560 is 300 DPI. 62mm is ~720 dots wide.
            // Raster commands ('g') expect a specific number of bytes per line.
            // Let's just print a few black lines as a "Handshake" test.

            // 'g' command + 0x00 + length of data (e.g., 90 bytes for 720 dots)
            // For simplicity, let's try a smaller centered stripe.
            for (int i = 0; i < 50; i++) // 50 lines tall
            {
                commands.Add(0x67); // 'g' - Send Raster Data
                commands.Add(0x00); // standard command spacing
                commands.Add(90); // Length of data (90 bytes * 8 bits = 720 dots)

                // Add 90 bytes of data (0xFF = Black, 0x00 = White)
                // This creates a pattern
                for (int b = 0; b < 90; b++)
                {
                    // Create a striped pattern
                    commands.Add(b % 2 == 0 ? (byte)0xFF : (byte)0x00);
                }
            }

            // F. Print with Feeding (FF)
            commands.Add(0x0C);

            // G. Cut (ESC i M) - if supported/enabled
            // commands.AddRange(new byte[] { 0x1B, 0x69, 0x4D });

            // 2. Write RAW bytes to the USB Device File
            _logger.LogInformation("Sending {Bytes} bytes directly to {Path}...", commands.Count, PrinterDevicePath);

            await using var stream = File.OpenWrite(PrinterDevicePath);
            await stream.WriteAsync(commands.ToArray(), 0, commands.Count);

            _logger.LogInformation("Direct write complete.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to talk directly to printer.");
        }
    }

    public byte[] ConvertPngToRaster(string imagePath)
    {
        using var originalStream = File.OpenRead(imagePath);
        using var originalBitmap = SKBitmap.Decode(originalStream);

        // Brother QL-560 Specs for 62mm tape (Infinite Length)
        // 62mm tape usually has a printable area of roughly 720 dots width at 300 DPI.
        const int PrinterWidthDots = 720;

        // 1. Resize if necessary (Scaling to fit width, maintaining aspect ratio)
        var targetHeight = (int)((float)originalBitmap.Height / originalBitmap.Width * PrinterWidthDots);
        using var resizedBitmap =
            originalBitmap.Resize(new SKImageInfo(PrinterWidthDots, targetHeight), SKFilterQuality.High);

        var commands = new List<byte>();

        // --- HEADER COMMANDS ---

        // Invalidate (Clear buffer)
        commands.AddRange(Enumerable.Repeat((byte)0x00, 200));
        // Initialize (@)
        commands.AddRange(new byte[] { 0x1B, 0x40 });
        // Switch to Raster Mode (ESC i a 1)
        commands.AddRange(new byte[] { 0x1B, 0x69, 0x61, 0x01 });
        // Set Media Status (ESC i z ...) - Assuming 62mm Continuous Tape
        // Flags: 0x84 (Format View), Type: 0x0A (Continuous), Width: 62mm, Length: 0
        commands.AddRange(new byte[] { 0x1B, 0x69, 0x7A, 0x84, 0x0A, 62, 0, 0, 0, 0, 0, 0, 0, 0 });
        // Set Page Number (Optional, useful for multi-page jobs)
        commands.AddRange(new byte[] { 0x1B, 0x69, 0x64, 0x01, 0x00 });

        // --- RASTER DATA GENERATION ---

        // Iterate through every row of pixels
        for (int y = 0; y < resizedBitmap.Height; y++)
        {
            // The 'g' command expects: [0x67] [0x00] [LengthByte] [Data...]
            // For 720 dots, we need 720 / 8 = 90 bytes.
            const int bytesPerLine = PrinterWidthDots / 8;

            var lineBuffer = new byte[bytesPerLine];

            for (int x = 0; x < PrinterWidthDots; x++)
            {
                // Get pixel color (Mirror horizontally)
                var color = resizedBitmap.GetPixel(PrinterWidthDots - 1 - x, y);

                // Determine if pixel is "Black" (Printed) or "White" (Empty).
                // Simple thresholding: if brightness < 128, it's black.
                // Note: Brother printers = 1 is High Energy (Black), 0 is Low Energy (White)
                // BUT logic often flips depending on the specific command set version. 
                // Usually: 1 bit = DOT ON (Black).
                bool isBlack = (color.Red + color.Green + color.Blue) / 3 < 128;

                if (isBlack)
                {
                    // Calculate byte index and bit position
                    int byteIndex = x / 8;
                    int bitIndex = 7 - (x % 8); // MSB first

                    // Set the bit
                    lineBuffer[byteIndex] |= (byte)(1 << bitIndex);
                }
            }

            // Write the Raster Command for this line
            commands.Add(0x67); // 'g'
            commands.Add(0x00); // Zero
            commands.Add((byte)bytesPerLine); // Length of data (90)
            commands.AddRange(lineBuffer); // The actual pixel data
        }

        // --- FOOTER COMMANDS ---

        // Form Feed (Print the buffer)
        commands.Add(0x0C);

        // Cut (Optional, ESC i M) - Autocut
        // commands.AddRange(new byte[] { 0x1B, 0x69, 0x4D });

        return commands.ToArray();
    }

    public async Task PrintImageDirectAsync(string imagePath)
    {
        await WaitForDeviceAsync();

        var attempt = 0;
        while (true)
        {
            try
            {
                BrotherPrintServer.PrintImage(imagePath);
                return;
            }
            catch (IOException ex) when (IsDeviceBusy(ex))
            {
                attempt++;
                _logger.LogWarning(ex, "Printer busy, retrying attempt {Attempt}", attempt);
                await Task.Delay(BusyRetryDelayMs);
                await WaitForDeviceAsync();
            }
        }
    }

    private static bool IsDeviceBusy(Exception ex)
        => ex is IOException ioEx && ioEx.Message.Contains("busy", StringComparison.OrdinalIgnoreCase);

    private async Task WaitForDeviceAsync()
    {
        var attempt = 0;
        while (true)
        {
            try
            {
                await using var stream = new FileStream(
                    PrinterDevicePath,
                    FileMode.Open,
                    FileAccess.ReadWrite,
                    FileShare.ReadWrite);

                return;
            }
            catch (IOException ex)
            {
                attempt++;
                if (attempt % 5 == 0)
                    _logger.LogInformation("Printer device still busy/unavailable: {Message}", ex.Message);

                await Task.Delay(BusyRetryDelayMs);
            }
        }
    }
}
