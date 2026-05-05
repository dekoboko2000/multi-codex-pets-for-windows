using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MultiCodexPets.Windows.Models;
using MultiCodexPets.Windows.Services;

if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: SpritePreview <pet-id> <spritesheet-path> <output-png>");
    return 2;
}

var petId = args[0];
var spritesheetPath = args[1];
var outputPath = args[2];

var bitmap = new BitmapImage();
bitmap.BeginInit();
bitmap.CacheOption = BitmapCacheOption.OnLoad;
bitmap.UriSource = new Uri(Path.GetFullPath(spritesheetPath), UriKind.Absolute);
bitmap.EndInit();
bitmap.Freeze();

var frames = SpriteAtlasAnalyzer.Analyze(bitmap, petId);
var frameWidth = AnimationTimeline.CellWidth;
var frameHeight = AnimationTimeline.CellHeight;
var target = new RenderTargetBitmap(
    frameWidth * AnimationTimeline.Columns,
    frameHeight * AnimationTimeline.Rows,
    96,
    96,
    PixelFormats.Pbgra32);

var visual = new DrawingVisual();
using (var context = visual.RenderOpen())
{
    context.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, target.PixelWidth, target.PixelHeight));
    foreach (var state in Enum.GetValues<AnimationState>())
    {
        var row = Math.Clamp((int)state, 0, AnimationTimeline.Rows - 1);
        var count = frames.GetFrameCount(state);
        for (var column = 0; column < AnimationTimeline.Columns; column++)
        {
            var frame = frames.GetFrame(state, column % count);
            context.DrawImage(frame, new Rect(column * frameWidth, row * frameHeight, frameWidth, frameHeight));
        }
    }
}

target.Render(visual);
var encoder = new PngBitmapEncoder();
encoder.Frames.Add(BitmapFrame.Create(target));
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
using var stream = File.Create(outputPath);
encoder.Save(stream);
return 0;
