using BergByte.Scratch.UserRegistration.Core.Services;
using BergByte.Scratch.UserRegistration.Core.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BergByte.Scratch.UserRegistration.Tests;

public class ClassSelectionServiceTests
{
    [Fact]
    public void SelectClass_SetsSelectedClass()
    {
        // Arrange
        var service = new ClassSelectionService(new NullLogger<ClassSelectionService>());
        var scratchClass = new ScratchClass("1", "Test Class", []);

        // Act
        service.SelectClass(scratchClass);

        // Assert
        Assert.Equal(scratchClass, service.SelectedClass);
        Assert.True(service.IsClassSelected);
    }

    [Fact]
    public void SelectClass_ThrowsIfAlreadySelected()
    {
        // Arrange
        var service = new ClassSelectionService(new NullLogger<ClassSelectionService>());
        var scratchClass1 = new ScratchClass("1", "Class 1", []);
        var scratchClass2 = new ScratchClass("2", "Class 2", []);
        service.SelectClass(scratchClass1);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => service.SelectClass(scratchClass2));
    }

    [Fact]
    public void ClearSelection_RemovesSelectedClass()
    {
        // Arrange
        var service = new ClassSelectionService(new NullLogger<ClassSelectionService>());
        var scratchClass = new ScratchClass("1", "Test Class", []);
        service.SelectClass(scratchClass);

        // Act
        service.ClearSelection();

        // Assert
        Assert.Null(service.SelectedClass);
        Assert.False(service.IsClassSelected);
    }
    
    [Fact]
    public void ClearSelection_AllowsNewSelection()
    {
        // Arrange
        var service = new ClassSelectionService(new NullLogger<ClassSelectionService>());
        var scratchClass1 = new ScratchClass("1", "Class 1", []);
        var scratchClass2 = new ScratchClass("2", "Class 2", []);
        service.SelectClass(scratchClass1);
        service.ClearSelection();

        // Act
        service.SelectClass(scratchClass2);

        // Assert
        Assert.Equal(scratchClass2, service.SelectedClass);
    }
}
