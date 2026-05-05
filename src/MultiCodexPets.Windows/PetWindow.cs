using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MultiCodexPets.Windows.Models;
using MultiCodexPets.Windows.Services;

namespace MultiCodexPets.Windows;

public sealed class PetWindow : Window
{
    private readonly System.Windows.Controls.Image _image;
    private readonly BitmapSource _atlas;
    private readonly SpriteAtlasFrameMap _frameMap;
    private readonly AnimationTimeline _timeline = new();
    private readonly DispatcherTimer _animationTimer;
    private readonly DispatcherTimer _roamTimer;
    private Vector _velocity = new(1.8, 1.2);
    private AnimationState _animationState = AnimationState.Idle;
    private double _scale = 1.0;
    private bool _isRoaming;

    public PetWindow(PetPackage pet)
    {
        Pet = pet;
        _atlas = LoadAtlas(pet.SpritesheetPath);
        _frameMap = SpriteAtlasAnalyzer.Analyze(_atlas, pet.Id);
        _image = new System.Windows.Controls.Image
        {
            Width = AnimationTimeline.CellWidth,
            Height = AnimationTimeline.CellHeight,
            Stretch = Stretch.Fill,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true,
            IsHitTestVisible = true
        };
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(_image, EdgeMode.Aliased);

        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        Content = _image;
        Title = pet.DisplayName;

        MouseLeftButtonDown += OnMouseLeftButtonDown;
        UpdateFrame();
        ApplyScale();
        PlaceNearBottomRight();

        _animationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) };
        _animationTimer.Tick += (_, _) => UpdateFrame();
        _animationTimer.Start();

        _roamTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _roamTimer.Tick += (_, _) => StepRoam();
    }

    public PetPackage Pet { get; }

    public AnimationState AnimationState
    {
        get => _animationState;
        set
        {
            _animationState = value;
            UpdateFrame();
        }
    }

    public double PetScale
    {
        get => _scale;
        set
        {
            _scale = Math.Clamp(value, 0.5, 3.0);
            ApplyScale();
        }
    }

    public bool IsRoaming
    {
        get => _isRoaming;
        set
        {
            _isRoaming = value;
            if (value)
            {
                _roamTimer.Start();
            }
            else
            {
                _roamTimer.Stop();
            }
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _animationTimer.Stop();
        _roamTimer.Stop();
        base.OnClosed(e);
    }

    private static BitmapSource LoadAtlas(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(path, UriKind.Absolute);
        bitmap.EndInit();
        var normalized = SpriteAtlasAnalyzer.NormalizeForTransparentWindow(bitmap);
        normalized.Freeze();
        return normalized;
    }

    private void UpdateFrame()
    {
        var now = DateTimeOffset.UtcNow;
        var frameIndex = _timeline.GetFrameIndex(now, _frameMap.GetFrameCount(_animationState));
        _image.Source = _frameMap.GetFrame(_animationState, frameIndex);
    }

    private void ApplyScale()
    {
        Width = AnimationTimeline.CellWidth * _scale;
        Height = AnimationTimeline.CellHeight * _scale;
        _image.Width = Width;
        _image.Height = Height;
    }

    private void PlaceNearBottomRight()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - AnimationTimeline.CellWidth - 32;
        Top = area.Bottom - AnimationTimeline.CellHeight - 32;
    }

    private void StepRoam()
    {
        var area = SystemParameters.WorkArea;
        var nextLeft = Left + _velocity.X;
        var nextTop = Top + _velocity.Y;

        if (nextLeft <= area.Left || nextLeft + ActualWidth >= area.Right)
        {
            _velocity.X *= -1;
            nextLeft = Math.Clamp(nextLeft, area.Left, area.Right - ActualWidth);
        }

        if (nextTop <= area.Top || nextTop + ActualHeight >= area.Bottom)
        {
            _velocity.Y *= -1;
            nextTop = Math.Clamp(nextTop, area.Top, area.Bottom - ActualHeight);
        }

        Left = nextLeft;
        Top = nextTop;
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
