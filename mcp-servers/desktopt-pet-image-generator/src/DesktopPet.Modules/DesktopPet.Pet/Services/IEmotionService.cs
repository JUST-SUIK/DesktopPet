using DesktopPet.Shared.Enums;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 情绪服务接口
/// </summary>
public interface IEmotionService
{
    EmotionType CurrentEmotion { get; }
    void UpdateEmotion(EmotionUpdateData data);
    void SetEmotion(EmotionType emotion);
    event EventHandler<EmotionChangedEventArgs>? EmotionChanged;
}

public class EmotionChangedEventArgs : EventArgs
{
    public EmotionType OldEmotion { get; init; }
    public EmotionType NewEmotion { get; init; }
}

public class EmotionUpdateData
{
    public double WorkRatio { get; set; }
    public double EntertainmentRatio { get; set; }
    public double AppSwitchRate { get; set; }
    public double KeyPressRate { get; set; }
    public double MouseClickRate { get; set; }
    public TimeSpan TotalWorkTime { get; set; }
    public TimeSpan IdleTime { get; set; }
    public int Hour { get; set; }
}
