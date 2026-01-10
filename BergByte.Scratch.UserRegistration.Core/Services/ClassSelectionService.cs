using BergByte.Scratch.UserRegistration.Core.Models;

namespace BergByte.Scratch.UserRegistration.Core.Services;

public interface IClassSelectionService
{
    ScratchClass? SelectedClass { get; }
    void SelectClass(ScratchClass selectedClass);
    void ClearSelection();
    bool IsClassSelected => SelectedClass != null;
}

public class ClassSelectionService : IClassSelectionService
{
    public ScratchClass? SelectedClass { get; private set; }
    public bool IsClassSelected => SelectedClass != null;

    public void SelectClass(ScratchClass selectedClass)
    {
        if (SelectedClass != null)
            throw new InvalidOperationException("Class has already been selected and cannot be changed.");
            
        SelectedClass = selectedClass;
    }

    public void ClearSelection()
    {
        SelectedClass = null;
    }
}
