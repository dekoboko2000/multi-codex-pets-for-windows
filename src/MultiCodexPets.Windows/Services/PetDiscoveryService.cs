using System.Text.Json;
using MultiCodexPets.Windows.Models;

namespace MultiCodexPets.Windows.Services;

public sealed class PetDiscoveryService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<PetPackage> DiscoverPets()
    {
        var pets = new Dictionary<string, PetPackage>(StringComparer.OrdinalIgnoreCase);

        foreach (var pet in DiscoverCustomPets())
        {
            pets.TryAdd(pet.Id, pet);
        }

        foreach (var pet in DiscoverBuiltInPets())
        {
            pets.TryAdd(pet.Id, pet);
        }

        return pets.Values.OrderBy(p => p.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private static IEnumerable<PetPackage> DiscoverCustomPets()
    {
        foreach (var petsRoot in GetCustomPetsRoots().Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(petsRoot))
            {
                continue;
            }

            foreach (var directory in Directory.EnumerateDirectories(petsRoot))
            {
                PetPackage? package = null;
                try
                {
                    package = LoadPackage(directory, isBuiltIn: false);
                }
                catch
                {
                    // Invalid pet packages are skipped so one bad package does not prevent the tray app from starting.
                }

                if (package is not null)
                {
                    yield return package;
                }
            }
        }
    }

    private static IEnumerable<PetPackage> DiscoverBuiltInPets()
    {
        foreach (var root in GetCodexSearchRoots().Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            IEnumerable<string> spritesheets;
            try
            {
                spritesheets = Directory.EnumerateFiles(root, "*.webp", SearchOption.AllDirectories)
                    .Concat(Directory.EnumerateFiles(root, "*.png", SearchOption.AllDirectories))
                    .Where(IsLikelyPetSpritesheet)
                    .Take(50)
                    .ToArray();
            }
            catch
            {
                continue;
            }

            foreach (var spritesheet in spritesheets)
            {
                if (!SafeMatchesCodexAtlas(spritesheet))
                {
                    continue;
                }

                var directory = Path.GetDirectoryName(spritesheet);
                if (directory is null)
                {
                    continue;
                }

                var id = "codex-" + Slugify(Path.GetFileNameWithoutExtension(spritesheet));
                yield return new PetPackage(
                    id,
                    ToDisplayName(Path.GetFileNameWithoutExtension(spritesheet)),
                    "Codex built-in pet discovered from the local Codex installation.",
                    directory,
                    spritesheet,
                    IsBuiltIn: true);
            }
        }
    }

    private static PetPackage? LoadPackage(string directory, bool isBuiltIn)
    {
        var manifestPath = Path.Combine(directory, "pet.json");
        if (!File.Exists(manifestPath))
        {
            return null;
        }

        var json = File.ReadAllText(manifestPath);
        var manifest = JsonSerializer.Deserialize<PetManifest>(json, JsonOptions);
        if (manifest is null)
        {
            return null;
        }

        var id = string.IsNullOrWhiteSpace(manifest.Id) ? Slugify(Path.GetFileName(directory)) : Slugify(manifest.Id);
        var spritesheetPath = Path.GetFullPath(Path.Combine(directory, manifest.EffectiveSpritesheetPath));
        if (!File.Exists(spritesheetPath) || !SafeMatchesCodexAtlas(spritesheetPath))
        {
            return null;
        }

        return new PetPackage(
            id,
            manifest.EffectiveDisplayName,
            manifest.Description,
            directory,
            spritesheetPath,
            isBuiltIn);
    }

    private static IEnumerable<string> GetCustomPetsRoots()
    {
        var codexHome = Environment.GetEnvironmentVariable("CODEX_HOME");
        if (!string.IsNullOrWhiteSpace(codexHome))
        {
            yield return Path.Combine(Environment.ExpandEnvironmentVariables(codexHome), "pets");
        }

        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            yield return Path.Combine(userProfile, ".codex", "pets");
        }
    }

    private static IEnumerable<string> GetCodexSearchRoots()
    {
        var explicitPath = Environment.GetEnvironmentVariable("CODEX_APP_PATH");
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            yield return Environment.ExpandEnvironmentVariables(explicitPath);
        }

        foreach (var variable in new[] { "LOCALAPPDATA", "ProgramFiles", "ProgramFiles(x86)" })
        {
            var root = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(root))
            {
                continue;
            }

            foreach (var candidate in new[] { "Codex", "OpenAI Codex", "OpenAI\\Codex", "Programs\\Codex", "Programs\\OpenAI Codex" })
            {
                yield return Path.Combine(root, candidate);
            }
        }
    }

    private static bool IsLikelyPetSpritesheet(string path)
    {
        var name = Path.GetFileName(path);
        return name.Contains("sprite", StringComparison.OrdinalIgnoreCase)
            || path.Contains($"{Path.DirectorySeparatorChar}pets{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
            || path.Contains($"{Path.AltDirectorySeparatorChar}pets{Path.AltDirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);
    }

    private static bool SafeMatchesCodexAtlas(string path)
    {
        try
        {
            return ImageDimensionsReader.MatchesCodexAtlas(path);
        }
        catch
        {
            return false;
        }
    }

    private static string Slugify(string value)
    {
        var chars = value.Trim().ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        var slug = new string(chars);
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        return slug.Trim('-');
    }

    private static string ToDisplayName(string value)
    {
        return string.Join(" ", value.Replace('_', '-').Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
    }
}

