using MultiCodexPets.Windows.Models;

namespace MultiCodexPets.Windows.Services;

public sealed class AnimationTimeline
{
    public const int Columns = 8;
    public const int Rows = 9;
    public const int CellWidth = 192;
    public const int CellHeight = 208;
    public const int AtlasWidth = Columns * CellWidth;
    public const int AtlasHeight = Rows * CellHeight;

    private readonly TimeSpan _frameDuration;
    private DateTimeOffset _startedAt;

    public AnimationTimeline(TimeSpan? frameDuration = null)
    {
        _frameDuration = frameDuration ?? TimeSpan.FromMilliseconds(140);
        _startedAt = DateTimeOffset.UtcNow;
    }

    public int GetFrameIndex(DateTimeOffset now)
    {
        return GetFrameIndex(now, Columns);
    }

    public int GetFrameIndex(DateTimeOffset now, int frameCount)
    {
        var elapsed = now - _startedAt;
        if (elapsed < TimeSpan.Zero)
        {
            _startedAt = now;
            elapsed = TimeSpan.Zero;
        }

        return (int)(elapsed.TotalMilliseconds / _frameDuration.TotalMilliseconds) % Math.Clamp(frameCount, 1, Columns);
    }

    public AtlasCell GetCell(AnimationState state, DateTimeOffset now)
    {
        var row = Math.Clamp((int)state, 0, Rows - 1);
        return new AtlasCell(GetFrameIndex(now), row, CellWidth, CellHeight);
    }
}

public readonly record struct AtlasCell(int Column, int Row, int Width, int Height)
{
    public int X => Column * Width;
    public int Y => Row * Height;
}
