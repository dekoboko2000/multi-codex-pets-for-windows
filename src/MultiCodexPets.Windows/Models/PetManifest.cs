using System.Text.Json.Serialization;

namespace MultiCodexPets.Windows.Models;

public sealed class PetManifest
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("spritesheetPath")]
    public string? SpritesheetPath { get; init; }

    [JsonPropertyName("spritesheet")]
    public string? Spritesheet { get; init; }

    public string EffectiveDisplayName => FirstNonWhiteSpace(DisplayName, Name, Id) ?? "Unnamed Pet";
    public string EffectiveSpritesheetPath => FirstNonWhiteSpace(SpritesheetPath, Spritesheet) ?? "spritesheet.webp";

    private static string? FirstNonWhiteSpace(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }
}

