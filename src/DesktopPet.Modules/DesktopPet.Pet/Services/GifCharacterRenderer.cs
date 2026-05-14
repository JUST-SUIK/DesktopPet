using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public class GifCharacterRenderer : ICharacterRenderer
{
    private Canvas? _canvas;
    private Image? _image;
    private DispatcherTimer? _frameTimer;
    private readonly List<ImageSource> _frames = new();
    private int _currentFrame;
    private string? _currentEmotion;

    public string Name => "GifCharacter";

    public void Attach(Canvas canvas)
    {
        _canvas = canvas;
    }

    public void Clear()
    {
        StopTimer();

        if (_canvas == null) return;
        if (!_canvas.Dispatcher.CheckAccess())
        {
            _canvas.Dispatcher.Invoke(Clear);
            return;
        }

        if (_image != null)
        {
            _canvas.Children.Remove(_image);
            _image = null;
        }
        _frames.Clear();
        _currentFrame = 0;
        _currentEmotion = null;
    }

    public void Render(string characterId, string emotion, int frameIndex)
    {
        if (_canvas == null) return;

        if (!_canvas.Dispatcher.CheckAccess())
        {
            _canvas.Dispatcher.Invoke(() => Render(characterId, emotion, frameIndex));
            return;
        }

        if (emotion != _currentEmotion)
        {
            LoadGif(emotion);
        }
        else if (_frameTimer != null && _frameTimer.IsEnabled)
        {
            return;
        }
        else if (_frames.Count > 0)
        {
            StartTimer();
        }
    }

    private void LoadGif(string emotion)
    {
        StopTimer();
        _frames.Clear();
        _currentFrame = 0;

        var gifFileName = emotion.ToLowerInvariant() switch
        {
            "talking" => "ordis_talking.gif",
            _ => "ordis_idle.gif"
        };

        // Search paths
        var searchPaths = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Ordis", gifFileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, gifFileName),
        };

        var gifPath = searchPaths.FirstOrDefault(File.Exists);
        if (gifPath == null)
        {
            System.Diagnostics.Debug.WriteLine($"[GifRenderer] GIF not found: {gifFileName}");
            return;
        }

        try
        {
            var decoder = new GifBitmapDecoder(
                new Uri(gifPath, UriKind.Absolute),
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            foreach (var frame in decoder.Frames)
                _frames.Add(frame.Clone());

            _currentEmotion = emotion;
            System.Diagnostics.Debug.WriteLine($"[GifRenderer] Loaded {gifFileName}: {_frames.Count} frames");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GifRenderer] Decode error: {ex.Message}");
            return;
        }

        if (_frames.Count == 0) return;

        if (_image == null && _canvas != null)
        {
            _image = new Image
            {
                Width = _canvas.Width > 0 ? _canvas.Width : 150,
                Height = _canvas.Height > 0 ? _canvas.Height : 150,
                Stretch = Stretch.Uniform
            };
            Canvas.SetLeft(_image, 0);
            Canvas.SetTop(_image, 0);
            _canvas.Children.Clear();
            _canvas.Children.Add(_image);
        }

        if (_image != null && _frames.Count > 0)
            _image.Source = _frames[0];

        if (_frames.Count > 1)
            StartTimer();
    }

    private void StartTimer()
    {
        _frameTimer?.Stop();
        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _frameTimer.Tick += OnFrameTick;
        _frameTimer.Start();
    }

    private void StopTimer()
    {
        if (_frameTimer != null)
        {
            _frameTimer.Stop();
            _frameTimer.Tick -= OnFrameTick;
            _frameTimer = null;
        }
    }

    private void OnFrameTick(object? sender, EventArgs e)
    {
        if (_frames.Count == 0 || _image == null) return;
        _currentFrame = (_currentFrame + 1) % _frames.Count;
        _image.Source = _frames[_currentFrame];
    }
}
