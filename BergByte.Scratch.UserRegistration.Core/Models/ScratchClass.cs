namespace BergByte.Scratch.UserRegistration.Core.Models;

public record ScratchClass(string Id, string Name, IReadOnlyList<string> Lehrer, string? Schule = null, ScratchOwner? Owner = null, bool IsCoTeacher = false);

public record ScratchOwner(string Name, string Schule);
