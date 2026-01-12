using BergByte.Scratch.UserRegistration.Core.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BergByte.Scratch.UserRegistration.Tests;

public class LabelRendererTests
{
    private readonly LabelRenderer _renderer = new(NullLogger<LabelRenderer>.Instance);

    [Fact]
    public void CreateLabel_ShouldReturnPngBytes()
    {
        // Arrange
        var emojis = new List<string> { "🚀", "🐱", "💻" };
        var className = "Informatik";
        var userName = "Max";

        // Act
        var result = _renderer.CreateLabel(emojis, className, userName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        // Basic PNG header check
        Assert.Equal(0x89, result[0]);
        Assert.Equal(0x50, result[1]);
        Assert.Equal(0x4E, result[2]);
        Assert.Equal(0x47, result[3]);
    }

    [Fact]
    public void CreateNameplate_ShouldReturnPngBytes()
    {
        // Arrange
        var userName = "Max Mustermann";

        // Act
        var result = _renderer.CreateNameplate(userName);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        // Basic PNG header check
        Assert.Equal(0x89, result[0]);
        Assert.Equal(0x50, result[1]);
        Assert.Equal(0x4E, result[2]);
        Assert.Equal(0x47, result[3]);
    }

    [Fact]
    public void CreateLabel_WithBaseUrl_ShouldReturnPngBytes()
    {
        // Arrange
        var emojis = new List<string> { "🚀", "🐱", "💻" };
        var className = "Informatik";
        var userName = "Max";
        var baseUrl = "https://gameslab.kidslab.de/";

        // Act
        var result = _renderer.CreateLabel(emojis, className, userName, baseUrl);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        // Basic PNG header check
        Assert.Equal(0x89, result[0]);
    }

    [Fact]
    public void CreateLabel_WithLongNames_ShouldNotThrow()
    {
        // Arrange
        var emojis = new List<string> { "🚀" };
        var className = "Eine sehr lange Klassenbezeichnung die vielleicht umbrechen sollte oder skaliert wird";
        var userName = "EinSehrLangerVornameDerHoffentlichDasLayoutNichtZerstört";

        // Act & Assert
        var exception = Record.Exception(() => _renderer.CreateLabel(emojis, className, userName));
        Assert.Null(exception);
    }

    [Fact]
    public void ProcessUploadedImage_ShouldReturnPngBytes()
    {
        // Arrange
        // Create a small 100x100 red PNG in memory
        using var bitmap = new SkiaSharp.SKBitmap(100, 100);
        using var canvas = new SkiaSharp.SKCanvas(bitmap);
        canvas.Clear(SkiaSharp.SKColors.Red);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        var inputBytes = data.ToArray();

        // Act
        var result = _renderer.ProcessUploadedImage(inputBytes);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        // Basic PNG header check
        Assert.Equal(0x89, result[0]);
        Assert.Equal(0x50, result[1]);
        Assert.Equal(0x4E, result[2]);
        Assert.Equal(0x47, result[3]);
    }
}
