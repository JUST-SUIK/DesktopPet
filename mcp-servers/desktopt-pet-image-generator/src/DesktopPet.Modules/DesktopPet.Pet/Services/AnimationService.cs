using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Models;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 动画服务实现
/// </summary>
public class AnimationService : IAnimationService
{
    private readonly DispatcherTimer _timer;
    private Dictionary<string, PetAnimation> _animations = new();
    private PetAnimation? _currentAnimationDef;
    private string? _currentAnimationName;
    private int _currentFrame;
    private bool _isPlaying;

    public string? CurrentAnimation => _currentAnimationName;
    public int CurrentFrame => _currentFrame;
    public bool IsPlaying => _isPlaying;

    public event EventHandler<AnimationFrameChangedEventArgs>? FrameChanged;
    public event EventHandler<string>? AnimationCompleted;

    public AnimationService()
    {
        _timer = new DispatcherTimer();
        _timer.Tick += OnTimerTick;
    }

    public void LoadAnimations(Dictionary<string, PetAnimation> animations)
    {
        _animations = animations;
    }

    public void PlayAnimation(string animationName)
    {
        if (!_animations.TryGetValue(animationName, out var animation))
        {
            System.Diagnostics.Debug.WriteLine($"Animation not found: {animationName}");
            return;
        }

        _currentAnimationDef = animation;
        _currentAnimationName = animationName;
        _currentFrame = 0;
        _isPlaying = true;

        _timer.Interval = animation.FrameDuration;
        _timer.Start();

        // 立即显示第一帧
        RaiseFrameChanged();
    }

    public void StopAnimation()
    {
        _timer.Stop();
        _isPlaying = false;
        _currentFrame = 0;
        _currentAnimationDef = null;
        _currentAnimationName = null;
    }

    public void PauseAnimation()
    {
        _timer.Stop();
        _isPlaying = false;
    }

    public void ResumeAnimation()
    {
        if (_currentAnimationDef != null)
        {
            _timer.Start();
            _isPlaying = true;
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_currentAnimationDef == null) return;

        _currentFrame++;

        if (_currentFrame >= _currentAnimationDef.Frames.Count)
        {
            if (_currentAnimationDef.IsLooping)
            {
                _currentFrame = 0;
            }
            else
            {
                _timer.Stop();
                _isPlaying = false;
                AnimationCompleted?.Invoke(this, _currentAnimationName!);
                return;
            }
        }

        RaiseFrameChanged();
    }

    private void RaiseFrameChanged()
    {
        if (_currentAnimationDef == null || _currentFrame >= _currentAnimationDef.Frames.Count)
            return;

        var frame = _currentAnimationDef.Frames[_currentFrame];
        FrameChanged?.Invoke(this, new AnimationFrameChangedEventArgs
        {
            AnimationName = _currentAnimationName!,
            FrameIndex = _currentFrame,
            SpritePath = frame.SpritePath
        });
    }
}
