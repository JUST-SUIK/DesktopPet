using DesktopPet.Shared.Enums;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 情绪服务实现
/// </summary>
public class EmotionService : IEmotionService
{
    private EmotionType _currentEmotion = EmotionType.Idle;
    private readonly Queue<EmotionType> _history = new();
    private const int HistorySize = 10;

    private static readonly TimeSpan TiredThreshold = TimeSpan.FromHours(2);
    private static readonly TimeSpan FocusThreshold = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan BoredThreshold = TimeSpan.FromMinutes(20);

    public EmotionType CurrentEmotion => _currentEmotion;

    public event EventHandler<EmotionChangedEventArgs>? EmotionChanged;

    public void UpdateEmotion(EmotionUpdateData data)
    {
        var newEmotion = AnalyzeEmotion(data);

        if (newEmotion != _currentEmotion)
        {
            var oldEmotion = _currentEmotion;
            _currentEmotion = newEmotion;

            _history.Enqueue(newEmotion);
            if (_history.Count > HistorySize)
                _history.Dequeue();

            Console.WriteLine($"[DEBUG:Emotion] {oldEmotion} → {newEmotion}");
            EmotionChanged?.Invoke(this, new EmotionChangedEventArgs
            {
                OldEmotion = oldEmotion,
                NewEmotion = newEmotion
            });
        }
    }

    public void SetEmotion(EmotionType emotion)
    {
        if (emotion != _currentEmotion)
        {
            var oldEmotion = _currentEmotion;
            _currentEmotion = emotion;

            _history.Enqueue(emotion);
            if (_history.Count > HistorySize)
                _history.Dequeue();

            Console.WriteLine($"[DEBUG:Emotion] {oldEmotion} → {emotion}");
            EmotionChanged?.Invoke(this, new EmotionChangedEventArgs
            {
                OldEmotion = oldEmotion,
                NewEmotion = emotion
            });
        }
    }

    private EmotionType AnalyzeEmotion(EmotionUpdateData data)
    {
        if (data.TotalWorkTime > TiredThreshold)
            return EmotionType.Tired;

        if (data.EntertainmentRatio > 0.7)
            return EmotionType.Angry;

        if (data.IdleTime > BoredThreshold)
            return EmotionType.Bored;

        if (data.TotalWorkTime > FocusThreshold && data.AppSwitchRate < 2.0)
            return EmotionType.Focused;

        if (data.WorkRatio > 0.7)
            return EmotionType.Happy;

        if (data.WorkRatio < 0.3)
            return EmotionType.Sad;

        if (data.Hour >= 23 || data.Hour < 6)
            return EmotionType.Sleeping;

        return EmotionType.Idle;
    }
}
