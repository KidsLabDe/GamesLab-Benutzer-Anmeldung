namespace BergByte.Scratch.UserRegistration.Web.Services;

public interface IClassSelectionService
{
    ScratchClass? SelectedClass { get; }
    void SelectClass(ScratchClass selectedClass);
    bool IsClassSelected => SelectedClass != null;
}

public class ClassSelectionService : IClassSelectionService
{
    public ScratchClass? SelectedClass { get; private set; }

    public void SelectClass(ScratchClass selectedClass)
    {
        if (SelectedClass != null)
            throw new InvalidOperationException("Class has already been selected and cannot be changed.");
            
        SelectedClass = selectedClass;
    }
}
