using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MultiCodexPets.Windows.Models;

namespace MultiCodexPets.Windows.Services;

public sealed class SpriteAtlasFrameMap
{
    private readonly IReadOnlyDictionary<AnimationState, int[]> _columnsByState;
    private readonly IReadOnlyDictionary<(AnimationState State, int Column), BitmapSource> _frames;

    public SpriteAtlasFrameMap(
        IReadOnlyDictionary<AnimationState, int[]> columnsByState,
        IReadOnlyDictionary<(AnimationState State, int Column), BitmapSource> frames)
    {
        _columnsByState = columnsByState;
        _frames = frames;
    }

    public int GetFrameCount(AnimationState state)
    {
        return _columnsByState.TryGetValue(state, out var columns) && columns.Length > 0 ? columns.Length : 1;
    }

    public BitmapSource GetFrame(AnimationState state, int timelineIndex)
    {
        if (!_columnsByState.TryGetValue(state, out var columns) || columns.Length == 0)
        {
            columns = [0];
        }

        var column = columns[timelineIndex % columns.Length];
        return _frames[(state, column)];
    }
}

public static class SpriteAtlasAnalyzer
{
    private const byte VisibleAlphaThreshold = 8;
    private const int MinimumVisiblePixels = 240;

    public static BitmapSource NormalizeForTransparentWindow(BitmapSource source)
    {
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        PremultiplyAlphaOnly(pixels);

        var normalized = BitmapSource.Create(
            converted.PixelWidth,
            converted.PixelHeight,
            converted.DpiX,
            converted.DpiY,
            PixelFormats.Pbgra32,
            null,
            pixels,
            stride);
        normalized.Freeze();
        return normalized;
    }

    public static SpriteAtlasFrameMap Analyze(BitmapSource source, string? petId = null)
    {
        var atlas = source.Format == PixelFormats.Pbgra32 ? source : NormalizeForTransparentWindow(source);
        var columnsByState = new Dictionary<AnimationState, int[]>();
        var frames = new Dictionary<(AnimationState State, int Column), BitmapSource>();

        foreach (var state in Enum.GetValues<AnimationState>())
        {
            var row = Math.Clamp((int)state, 0, AnimationTimeline.Rows - 1);
            var visibleColumns = new List<int>();

            for (var column = 0; column < AnimationTimeline.Columns; column++)
            {
                var frame = CreateFrame(atlas, column, row, out var visiblePixels);
                frames[(state, column)] = frame;
                if (visiblePixels >= MinimumVisiblePixels)
                {
                    visibleColumns.Add(column);
                }
            }

            columnsByState[state] = visibleColumns.Count == 0 ? [0] : visibleColumns.ToArray();
        }

        return new SpriteAtlasFrameMap(columnsByState, frames);
    }

    private static BitmapSource CreateFrame(BitmapSource atlas, int column, int row, out int visiblePixels)
    {
        var cropped = new CroppedBitmap(
            atlas,
            new Int32Rect(
                column * AnimationTimeline.CellWidth,
                row * AnimationTimeline.CellHeight,
                AnimationTimeline.CellWidth,
                AnimationTimeline.CellHeight));
        cropped.Freeze();

        visiblePixels = CountVisibleAlphaPixels(cropped);
        return cropped;
    }

    private static int CountVisibleAlphaPixels(BitmapSource frame)
    {
        var stride = frame.PixelWidth * 4;
        var pixels = new byte[stride * frame.PixelHeight];
        frame.CopyPixels(pixels, stride, 0);

        var count = 0;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] > VisibleAlphaThreshold)
            {
                count++;
            }
        }

        return count;
    }

    private static void PremultiplyAlphaOnly(byte[] pixels)
    {
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var alpha = pixels[i + 3];
            if (alpha <= VisibleAlphaThreshold)
            {
                pixels[i] = 0;
                pixels[i + 1] = 0;
                pixels[i + 2] = 0;
                pixels[i + 3] = 0;
                continue;
            }

            pixels[i] = (byte)(pixels[i] * alpha / 255);
            pixels[i + 1] = (byte)(pixels[i + 1] * alpha / 255);
            pixels[i + 2] = (byte)(pixels[i + 2] * alpha / 255);
        }
    }
}

