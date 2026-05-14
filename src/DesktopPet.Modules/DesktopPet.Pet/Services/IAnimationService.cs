using DesktopPet.Modules.DesktopPet.Pet.Models;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 动画服务接口
/// </summary>
public interface IAnimationService
{
    string? CurrentAnimation { get; }
    int CurrentFrame { get; }
    bool IsPlaying { get; }

    void LoadAnimations(Dictionary<string, PetAnimation> animations);
    void PlayAnimation(string animationName);
    void StopAnimation();
    void PauseAnimation();
    void ResumeAnimation();
    event EventHandler<AnimationFrameChangedEventArgs>? FrameChanged;
    event EventHandler<string>? AnimationCompleted;
}

public class AnimationFrameChangedEventArgs : EventArgs
{
    public string AnimationName { get; init; } = string.Empty;
    public int FrameIndex { get; init; }
    public string SpritePath { get; init; } = string.Empty;
}
