using SkiaSharp;

namespace Ql570
{
    internal class Program
    {
        private const byte ESC = 0x1b;

        // Paper parameter tables (copied from C)
        private static readonly byte[] PAPER_12DIA = { 0x0c, 0x0c, 0x5e, 0x00 };
        private static readonly byte[] PAPER_24DIA = { 0x18, 0x18, 0xec, 0x00 };
        private static readonly byte[] PAPER_58DIA = { 0x3a, 0x3a, 0x6a, 0x02 };
        private static readonly byte[] PAPER_17X54 = { 0x11, 0x36, 0x36, 0x02 };
        private static readonly byte[] PAPER_17X87 = { 0x11, 0x57, 0xbc, 0x03 };
        private static readonly byte[] PAPER_23X23 = { 0x17, 0x17, 0xca, 0x00 };
        private static readonly byte[] PAPER_29X90 = { 0x1d, 0x5a, 0xdf, 0x03 };
        private static readonly byte[] PAPER_38X90 = { 0x26, 0x5a, 0xdf, 0x03 };
        private static readonly byte[] PAPER_39X48 = { 0x27, 0x30, 0xef, 0x01 };
        private static readonly byte[] PAPER_52X29 = { 0x34, 0x1d, 0x0f, 0x01 };
        private static readonly byte[] PAPER_62X29 = { 0x3e, 0x1d, 0x0f, 0x01 };
        private static readonly byte[] PAPER_62X100 = { 0x3e, 0x64, 0x55, 0x04 };

        private const int INDIVIDUAL = -1;

        // 0 = fast / lower quality; 1 = high quality / slower
        private const bool QUALITY = true;

        // Cut every n label(s)
        private const byte CUTTING_EVERY = 0x01;
        private const byte CUTTER_ON = 0x08;

        /// <summary>
        /// PNG data structure equivalent to C's pngdata_t
        /// </summary>
        private sealed class PngData
        {
            public int W; // width in pixels (number of bits per row)
            public int H; // height in rows
            public byte[] Data; // packed 1bpp, row-major, rows of ceil(W/8) bytes
        }

        private static FileStream _printerStream;

        private static FileStream Ql570Open(string path)
        {
            try
            {
                _printerStream = new FileStream(
                    path,
                    FileMode.Open,
                    FileAccess.ReadWrite,
                    FileShare.ReadWrite);

                return _printerStream;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error opening printer device '{path}': {ex.Message}");
                Environment.Exit(1);
                return null!; // unreachable
            }
        }

        private static void Abort(string message)
        {
            Console.Error.WriteLine(message);
            Environment.Exit(1);
        }

        private static void Abort(string format, params object[] args)
        {
            Console.Error.WriteLine(format, args);
            Environment.Exit(1);
        }

        /// <summary>
        /// Print image to QL-570. Equivalent of ql570_print().
        /// </summary>
        private static void Ql570Print(PngData img, int paperType, byte[]? paperParams)
        {
            if (_printerStream == null)
            {
                Abort("Printer is not opened.");
            }

            using var writer = new BinaryWriter(_printerStream, System.Text.Encoding.ASCII, leaveOpen: true);

            // Init: ESC @
            writer.Write(ESC);
            writer.Write((byte)'@');

            // Set media type (ESC i z ...)
            if (paperType == INDIVIDUAL)
            {
                // Individual paper with specific params
                if (paperParams == null || paperParams.Length != 4)
                    Abort("Invalid individual paper parameters.");

                byte f1 = (byte)(0x0e | (QUALITY ? 0x40 : 0x00));
                byte f2 = 0x0b;

                writer.Write(ESC);
                writer.Write((byte)'i');
                writer.Write((byte)'z');
                writer.Write(f1);
                writer.Write(f2);
                writer.Write(paperParams[0]);
                writer.Write(paperParams[1]);
                writer.Write(paperParams[2]);
                writer.Write(paperParams[3]);
                writer.Write((byte)0x00); // print length etc. (unused / zero like C code)
                writer.Write((byte)0x00);
                writer.Write((byte)0x00);
                writer.Write((byte)0x00);
            }
            else
            {
                // Endless tape
                byte f1 = (byte)(0xa6 | (QUALITY ? 0x40 : 0x00));
                byte f2 = 0x0a;

                writer.Write(ESC);
                writer.Write((byte)'i');
                writer.Write((byte)'z');
                writer.Write(f1);
                writer.Write(f2);
                writer.Write((byte)paperType);
                writer.Write((byte)0x00); // media length (mm) if not endless
                writer.Write((byte)(img.H & 0xff)); // print length LSB
                writer.Write((byte)((img.H >> 8) & 0xff)); // print length MSB
                writer.Write((byte)0x00);
                writer.Write((byte)0x00);
                writer.Write((byte)0x00);
                writer.Write((byte)0x00);
            }

            // Set cut type: ESC i K CUTTER_ON
            writer.Write(ESC);
            writer.Write((byte)'i');
            writer.Write((byte)'K');
            writer.Write(CUTTER_ON);

            // Enable cutter: ESC i A CUTTING_EVERY
            writer.Write(ESC);
            writer.Write((byte)'i');
            writer.Write((byte)'A');
            writer.Write(CUTTING_EVERY);

            // Set margin = 0: ESC i d 0 0
            writer.Write(ESC);
            writer.Write((byte)'i');
            writer.Write((byte)'d');
            writer.Write((byte)0x00);
            writer.Write((byte)0x00);

            // Send raster data
            int lineBytes = (img.W + 7) / 8;
            const int printerBytesPerRow = 90; // 90 bytes * 8 = 720 dots

            for (int row = 0; row < img.H; row++)
            {
                // "g" command: 'g', 0x00, 90
                writer.Write((byte)'g');
                writer.Write((byte)0x00);
                writer.Write((byte)printerBytesPerRow);

                int offset = row * lineBytes;
                int toCopy = Math.Min(lineBytes, printerBytesPerRow);

                writer.Write(img.Data, offset, toCopy);

                // pad to 90 bytes
                for (int j = toCopy; j < printerBytesPerRow; j++)
                {
                    writer.Write((byte)0x00);
                }
            }

            // Print: 0x1a
            writer.Write((byte)0x1a);

            writer.Flush();
            _printerStream.Flush();
        }

        /// <summary>
        /// Ping printer (ESC 0x00 in original was just 0x00).
        /// </summary>
        private static void Ql570Ping()
        {
            if (_printerStream == null)
                Abort("Printer not opened.");

            _printerStream.WriteByte(0x00);
            _printerStream.Flush();
        }

        /// <summary>
        /// Load PNG and convert to 1bpp bitmap similar to original loadpng().
        /// This version supports RGBA or grayscale images and applies a cutoff threshold.
        /// </summary>
        private static PngData LoadPng(string path, int cutoff)
        {
            Stream inputStream;

            if (path == "-")
            {
                inputStream = Console.OpenStandardInput();
            }
            else
            {
                inputStream = File.OpenRead(path);
            }

            using (inputStream)
            using (var skData = SKData.Create(inputStream))
            using (var bmp = SKBitmap.Decode(skData))
            {
                if (bmp == null)
                {
                    Abort("Failed to decode PNG with SkiaSharp.");
                }

                int width = bmp.Width;
                int height = bmp.Height;

                // Rotate 90° like the original C version:
                // ret->w = height; ret->h = width
                int wOut = height;
                int hOut = width;

                int lineBytes = (wOut + 7) / 8;
                byte[] bitmap = new byte[hOut * lineBytes];

                // Equivalent of heat_on(x, y)
                void HeatOn(int x, int y)
                {
                    // x: row index in output (0..hOut-1)
                    // y: bit index in that row (0..wOut-1)
                    int byteIndex = x * lineBytes + y / 8;
                    int bit = 7 - (y % 8);
                    bitmap[byteIndex] |= (byte)(1 << bit);
                }

                // Original (x,y) -> Output (row, col) = (x, (wOut - 1 - y))
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var c = bmp.GetPixel(x, y);

                        // Basic luminance; similar idea to original cutoff logic
                        int gray = (int)(0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue);

                        bool isBlack = gray < cutoff && c.Alpha > 0;

                        if (isBlack)
                        {
                            int outRow = x; // 0..width-1
                            int outCol = height - 1 - y; // rotate
                            HeatOn(outRow, outCol);
                        }
                    }
                }

                return new PngData
                {
                    W = wOut,
                    H = hOut,
                    Data = bitmap
                };
            }
        }


        private static void Usage(string cmd)
        {
            Console.Error.WriteLine($"Usage: {cmd} printer format [pngfile] [cutoff]");
            Console.Error.WriteLine(" format:");
            Console.Error.WriteLine("  - 12      12 mm endless (DK-22214)");
            Console.Error.WriteLine("  - 29");
            Console.Error.WriteLine("  - n       29 mm endless (DK-22210, 22211)");
            Console.Error.WriteLine("  - 38      38 mm endless (DK-22225)");
            Console.Error.WriteLine("  - 50      50 mm endless (DK-22246)");
            Console.Error.WriteLine("  - 54      54 mm endless (DK-N55224)");
            Console.Error.WriteLine("  - 62");
            Console.Error.WriteLine("  - w       62 mm endless (DK-22205, 44205, 44605, 22212, 22251, 22606, 22113)");
            Console.Error.WriteLine("  - 12d     Ø 12 mm round (DK-11219)");
            Console.Error.WriteLine("  - 24d     Ø 24 mm round (DK-11218)");
            Console.Error.WriteLine("  - 58d     Ø 58 mm round (DK-11207)");
            Console.Error.WriteLine("  - 17x54   17x54 mm (DK-11204)");
            Console.Error.WriteLine("  - 17x87   17x87 mm (DK-11203)");
            Console.Error.WriteLine("  - 23x23   23x23 mm (DK-11221)");
            Console.Error.WriteLine("  - 29x90");
            Console.Error.WriteLine("  - 7       29x90 mm (DK-11201)");
            Console.Error.WriteLine("  - 38x90   38x90 mm (DK-11208)");
            Console.Error.WriteLine("  - 39x48   39x48 mm");
            Console.Error.WriteLine("  - 52x29   52x29 mm");
            Console.Error.WriteLine("  - 62x29   62x29 mm (DK-11209)");
            Console.Error.WriteLine("  - 62x100  62x100 mm (DK-11202)");
            Console.Error.WriteLine(
                " [cutoff] is the optional color/greyscale to monochrome conversion cutoff (default: 180).");
            Console.Error.WriteLine($" Example: {cmd} /dev/usb/lp0 n image.png");
            Console.Error.WriteLine(
                $" qrencode -s10 -m1 \"test\" -o - | {cmd} /dev/usb/lp0 n   # read qrencode output from stdin");
            Console.Error.WriteLine(
                " Hint: If the printer's status LED blinks red, then your media type is probably wrong.");
        }

        private static (int paperType, byte[]? paperParams, bool isPing) ParseFormat(string format)
        {
            int paperType;
            byte[]? paperParams = null;
            bool isPing = false;

            switch (format)
            {
                case "12":
                    paperType = 12;
                    break;
                case "n":
                case "29":
                    paperType = 29;
                    break;
                case "38":
                    paperType = 38;
                    break;
                case "50":
                    paperType = 50;
                    break;
                case "54":
                    paperType = 54;
                    break;
                case "w":
                case "62":
                    paperType = 62;
                    break;
                case "12d":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_12DIA;
                    break;
                case "24d":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_24DIA;
                    break;
                case "58d":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_58DIA;
                    break;
                case "17x54":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_17X54;
                    break;
                case "17x87":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_17X87;
                    break;
                case "23x23":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_23X23;
                    break;
                case "7":
                case "29x90":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_29X90;
                    break;
                case "38x90":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_38X90;
                    break;
                case "39x48":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_39X48;
                    break;
                case "52x29":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_52X29;
                    break;
                case "62x29":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_62X29;
                    break;
                case "62x100":
                    paperType = INDIVIDUAL;
                    paperParams = PAPER_62X100;
                    break;
                case "ping":
                    paperType = 0;
                    isPing = true;
                    break;
                default:
                    Abort("Unknown format: {0}", format);
                    paperType = 0; // unreachable
                    break;
            }

            return (paperType, paperParams, isPing);
        }

        public static int Main(string[] args)
        {
            int cutoff = 180;

            if (args.Length < 2 || args.Length > 4)
            {
                Usage(AppDomain.CurrentDomain.FriendlyName);
                return -1;
            }

            string printerPath = args[0];
            string format = args[1];

            if (args.Length == 4)
            {
                if (!int.TryParse(args[3], out cutoff))
                {
                    Abort("Error: cutoff must be an integer.");
                }

                if (cutoff <= 0)
                {
                    Abort("Error: Setting cutoff to 0 will result in an all-white image.");
                }

                if (cutoff >= 255)
                {
                    Abort("Error: Setting cutoff to 255 or higher will result in an all-black image.");
                }
            }

            var (paperType, paperParams, isPing) = ParseFormat(format);

            Ql570Open(printerPath);

            if (isPing)
            {
                Ql570Ping();
                return 0;
            }

            string imagePath = args.Length >= 3 ? args[2] : "-";

            if (imagePath == "-")
            {
                Console.WriteLine("Loading image from stdin");
            }

            var data = LoadPng(imagePath, cutoff);

            Console.WriteLine($"Printing image with width: {data.W}\t and height: {data.H}");

            Ql570Print(data, paperType, paperParams!);

            return 0;
        }
    }
}