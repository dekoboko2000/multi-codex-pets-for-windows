using MultiCodexPets.Windows.Models;
using MultiCodexPets.Windows.Services;

var tests = new List<(string Name, Action Test)>
{
    ("Animation timeline wraps through 8 columns", AnimationTimelineWraps),
    ("Animation timeline respects detected frame count", AnimationTimelineFrameCount),
    ("PNG dimensions are read from IHDR", PngDimensions),
    ("VP8X WebP dimensions are read", Vp8XDimensions),
    ("Pet discovery loads valid custom package", PetDiscoveryLoadsPackage),
    ("Pet discovery skips invalid atlas", PetDiscoverySkipsInvalidAtlas)
};

var failed = 0;
foreach (var (name, test) in tests)
{
    try
    {
        test();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL {name}: {ex.Message}");
    }
}

if (failed > 0)
{
    Environment.ExitCode = 1;
}

static void AnimationTimelineWraps()
{
    var timeline = new AnimationTimeline(TimeSpan.FromMilliseconds(100));
    var cell = timeline.GetCell(AnimationState.Special, DateTimeOffset.UtcNow.AddMilliseconds(850));
    Assert(cell.Row == 8, "Expected Special to map to row 8.");
    Assert(cell.Column is >= 0 and < 8, "Expected column to stay in atlas bounds.");
    Assert(cell.X % AnimationTimeline.CellWidth == 0, "Expected X to align to cell width.");
}

static void AnimationTimelineFrameCount()
{
    var timeline = new AnimationTimeline(TimeSpan.FromMilliseconds(100));
    var index = timeline.GetFrameIndex(DateTimeOffset.UtcNow.AddMilliseconds(450), frameCount: 3);
    Assert(index is >= 0 and < 3, "Expected frame index to stay inside the supplied frame count.");
}

static void PngDimensions()
{
    using var temp = new TempDirectory();
    var path = Path.Combine(temp.Path, "spritesheet.png");
    File.WriteAllBytes(path, CreatePngHeader(AnimationTimeline.AtlasWidth, AnimationTimeline.AtlasHeight));
    var dimensions = ImageDimensionsReader.Read(path);
    Assert(dimensions.Width == 1536 && dimensions.Height == 1872, $"Unexpected dimensions {dimensions}.");
    Assert(ImageDimensionsReader.MatchesCodexAtlas(path), "Expected Codex atlas match.");
}

static void Vp8XDimensions()
{
    using var temp = new TempDirectory();
    var path = Path.Combine(temp.Path, "spritesheet.webp");
    File.WriteAllBytes(path, CreateVp8XWebP(AnimationTimeline.AtlasWidth, AnimationTimeline.AtlasHeight));
    var dimensions = ImageDimensionsReader.Read(path);
    Assert(dimensions.Width == 1536 && dimensions.Height == 1872, $"Unexpected dimensions {dimensions}.");
}

static void PetDiscoveryLoadsPackage()
{
    using var temp = new TempDirectory();
    Environment.SetEnvironmentVariable("CODEX_HOME", temp.Path);
    var petDir = Path.Combine(temp.Path, "pets", "pixel-cat");
    Directory.CreateDirectory(petDir);
    File.WriteAllText(Path.Combine(petDir, "pet.json"), """
        {
          "id": "pixel-cat",
          "displayName": "Pixel Cat",
          "description": "Test pet",
          "spritesheetPath": "spritesheet.png"
        }
        """);
    File.WriteAllBytes(Path.Combine(petDir, "spritesheet.png"), CreatePngHeader(AnimationTimeline.AtlasWidth, AnimationTimeline.AtlasHeight));

    var pets = new PetDiscoveryService().DiscoverPets();
    Assert(pets.Any(p => p.Id == "pixel-cat" && p.DisplayName == "Pixel Cat"), "Expected custom pet to be discovered.");
}

static void PetDiscoverySkipsInvalidAtlas()
{
    using var temp = new TempDirectory();
    Environment.SetEnvironmentVariable("CODEX_HOME", temp.Path);
    var petDir = Path.Combine(temp.Path, "pets", "bad");
    Directory.CreateDirectory(petDir);
    File.WriteAllText(Path.Combine(petDir, "pet.json"), """{"id":"bad","displayName":"Bad","spritesheetPath":"spritesheet.png"}""");
    File.WriteAllBytes(Path.Combine(petDir, "spritesheet.png"), CreatePngHeader(10, 10));

    var pets = new PetDiscoveryService().DiscoverPets();
    Assert(pets.All(p => p.Id != "bad"), "Expected invalid atlas to be skipped.");
}

static byte[] CreatePngHeader(int width, int height)
{
    var bytes = new byte[24];
    new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
    WriteBigEndian(bytes, 16, width);
    WriteBigEndian(bytes, 20, height);
    return bytes;
}

static byte[] CreateVp8XWebP(int width, int height)
{
    var bytes = new byte[30];
    "RIFF"u8.CopyTo(bytes.AsSpan(0));
    BitConverter.GetBytes((uint)22).CopyTo(bytes, 4);
    "WEBP"u8.CopyTo(bytes.AsSpan(8));
    "VP8X"u8.CopyTo(bytes.AsSpan(12));
    BitConverter.GetBytes((uint)10).CopyTo(bytes, 16);
    WriteUInt24(bytes, 24, width - 1);
    WriteUInt24(bytes, 27, height - 1);
    return bytes;
}

static void WriteBigEndian(byte[] bytes, int offset, int value)
{
    bytes[offset] = (byte)(value >> 24);
    bytes[offset + 1] = (byte)(value >> 16);
    bytes[offset + 2] = (byte)(value >> 8);
    bytes[offset + 3] = (byte)value;
}

static void WriteUInt24(byte[] bytes, int offset, int value)
{
    bytes[offset] = (byte)value;
    bytes[offset + 1] = (byte)(value >> 8);
    bytes[offset + 2] = (byte)(value >> 16);
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "multi-codex-pets-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch
        {
        }
    }
}
