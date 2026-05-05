namespace MultiCodexPets.Windows.Models;

public sealed record PetPackage(
    string Id,
    string DisplayName,
    string? Description,
    string PackageDirectory,
    string SpritesheetPath,
    bool IsBuiltIn);

