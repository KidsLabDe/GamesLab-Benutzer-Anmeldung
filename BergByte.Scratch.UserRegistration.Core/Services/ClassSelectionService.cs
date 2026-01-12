using BergByte.Scratch.UserRegistration.Core.Models;
using Microsoft.Extensions.Logging;

namespace BergByte.Scratch.UserRegistration.Core.Services;

public interface IClassSelectionService
{
    ScratchClass? SelectedClass { get; }
    void SelectClass(ScratchClass selectedClass);
    void ClearSelection();
    bool IsClassSelected => SelectedClass != null;
}

public class ClassSelectionService(ILogger<ClassSelectionService> logger) : IClassSelectionService
{
    public ScratchClass? SelectedClass { get; private set; }
    public bool IsClassSelected => SelectedClass != null;

    public void SelectClass(ScratchClass selectedClass)
    {
        SelectedClass = selectedClass;
        logger.LogInformation("Switches class to {name} ({id})", selectedClass.Name, selectedClass.Id);
    }

    public void ClearSelection()
    {
        SelectedClass = null;
    }
}