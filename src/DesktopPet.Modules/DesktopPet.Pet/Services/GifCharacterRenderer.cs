using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public class GifCharacterRenderer : ICharacterRenderer
{
    private Canvas? _canvas;
    private Image? _image;
    private readonly List<ImageSource> _frames = new();
    private int _currentFrame;
    private string? _currentEmotion;
    private TimeSpan _lastFrameTime;
    private bool _isRendering;

    private const int FrameIntervalMs = 50;
    private const int DisplaySize = 150;

    public string Name => "GifCharacter";

    public void Attach(Canvas canvas) => _canvas = canvas;

    public void Clear()
    {
        StopRendering();
        if (_canvas == null) return;
        if (!_canvas.Dispatcher.CheckAccess()) { _canvas.Dispatcher.Invoke(Clear); return; }
        if (_image != null) { _canvas.Children.Remove(_image); _image = null; }
        _frames.Clear();
        _currentFrame = 0;
        _currentEmotion = null;
    }

    public void Render(string characterId, string emotion, int frameIndex)
    {
        if (_canvas == null) return;
        if (!_canvas.Dispatcher.CheckAccess()) { _canvas.Dispatcher.Invoke(() => Render(characterId, emotion, frameIndex)); return; }
        if (emotion != _currentEmotion) { LoadGif(emotion); }
        else if (_isRendering) { return; }
        else if (_frames.Count > 0) { StartRendering(); }
    }

    private void LoadGif(string emotion)
    {
        StopRendering();
        _frames.Clear();
        _currentFrame = 0;

        var gifFileName = emotion.ToLowerInvariant() switch { "talking" => "ordis_talking.gif", _ => "ordis_idle.gif" };
        var searchPaths = new[] {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Ordis", gifFileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, gifFileName),
        };
        var gifPath = searchPaths.FirstOrDefault(File.Exists);
        if (gifPath == null) return;

        try
        {
            var decoder = new GifBitmapDecoder(new Uri(gifPath, UriKind.Absolute), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            double scaleX = (double)DisplaySize / decoder.Frames[0].PixelWidth;
            double scaleY = (double)DisplaySize / decoder.Frames[0].PixelHeight;
            double scale = Math.Min(scaleX, scaleY);

            foreach (var frame in decoder.Frames)
            {
                var preScaled = new TransformedBitmap(frame.Clone(), new ScaleTransform(scale, scale));
                preScaled.Freeze();
                _frames.Add(preScaled);
            }
            _currentEmotion = emotion;
        }
        catch { return; }

        if (_frames.Count == 0) return;

        if (_image == null && _canvas != null)
        {
            _image = new Image { Width = DisplaySize, Height = DisplaySize, Stretch = Stretch.None };
            Canvas.SetLeft(_image, 0); Canvas.SetTop(_image, 0);
            _canvas.Children.Clear();
            _canvas.Children.Add(_image);
        }
        if (_image != null && _frames.Count > 0) _image.Source = _frames[0];
        if (_frames.Count > 1) StartRendering();
    }

    private void StartRendering()
    {
        if (_isRendering) return;
        _isRendering = true;
        _lastFrameTime = default;
        CompositionTarget.Rendering += OnRendering;
    }

    private void StopRendering()
    {
        if (!_isRendering) return;
        _isRendering = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (_frames.Count == 0 || _image == null || !_isRendering) return;
        var renderingTime = e is RenderingEventArgs rea ? rea.RenderingTime : TimeSpan.FromTicks(DateTime.UtcNow.Ticks);
        if (_lastFrameTime == default) { _lastFrameTime = renderingTime; return; }
        var elapsed = (renderingTime - _lastFrameTime).TotalMilliseconds;
        if (elapsed < FrameIntervalMs) return;
        int framesToAdvance = (int)(elapsed / FrameIntervalMs);
        _currentFrame = (_currentFrame + framesToAdvance) % _frames.Count;
        _image.Source = _frames[_currentFrame];
        _lastFrameTime = renderingTime;
    }
}
