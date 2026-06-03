using System.Windows.Threading;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public class InteractionService : IInteractionService
{
    private readonly IAnimationService _animationService;
    private readonly IAIService? _aiService;
    private readonly IEventBus? _eventBus;
    private readonly Random _random = new();
    private Dictionary<string, List<string>> _dialogues = new();
    private DateTime _lastClickTime;
    private int _clickCount;
    // 连击检测
    private readonly Queue<DateTime> _recentClicks = new();
    private const int ClickSpamThreshold = 50;
    private static readonly TimeSpan ClickSpamWindow = TimeSpan.FromMinutes(1);

    public event EventHandler<DialogueEventArgs>? DialogueRequested;
    public event EventHandler? DialogueHidden;

    public InteractionService(IAnimationService animationService, IAIService? aiService = null, IEventBus? eventBus = null)
    {
        _animationService = animationService;
        _aiService = aiService;
        _eventBus = eventBus;
        System.Diagnostics.Debug.WriteLine($"InteractionService created, AI service: {_aiService != null}");
    }

    public Action? StopTts { get; set; }
    public Func<bool>? IsTtsSpeaking { get; set; }

    public void LoadDialogues(Dictionary<string, List<string>> dialogues)
    {
        _dialogues = dialogues;
    }

    public async void OnClick(double x, double y)
    {
        Console.WriteLine($"[DEBUG:Interaction] Click at ({x:F0}, {y:F0})");
        System.Diagnostics.Debug.WriteLine("OnClick called");
        var now = DateTime.Now;
        var timeSinceLastClick = now - _lastClickTime;

        if (timeSinceLastClick < TimeSpan.FromMilliseconds(300))
        {
            _clickCount++;
            if (_clickCount >= 2)
            {
                OnDoubleClick(x, y);
                _clickCount = 0;
            }
        }
        else
        {
            _clickCount = 1;
            await HandleSingleClick();
        }

        _lastClickTime = now;
    }

    private Task HandleSingleClick()
    {
        System.Diagnostics.Debug.WriteLine("HandleSingleClick called");

        // TTS 播放中：完全忽略点击，等待语音播完
        if (IsTtsSpeaking?.Invoke() == true)
        {
            return Task.CompletedTask;
        }

        _animationService.PlayAnimation("wave");

        _eventBus?.Publish(new PetInteractionEvent("click"));
        TrackClickForSpamDetection();

        // 使用角色专属对话
        var clickLine = GetRandomDialogue("click");
        if (clickLine == "...")
            clickLine = GetRandomDialogue("idle");
        ShowDialogue(clickLine, TimeSpan.FromSeconds(5));

        return Task.CompletedTask;
    }

    public void OnDoubleClick(double x, double y)
    {
        // TTS 播放中：忽略双击
        if (IsTtsSpeaking?.Invoke() == true)
            return;

        _eventBus?.Publish(new PetInteractionEvent("double_click"));
        var line = GetRandomDialogue("double_click");
        ShowDialogue(line, TimeSpan.FromSeconds(2));
    }

    public void OnDragStart(double x, double y)
    {
        _eventBus?.Publish(new PetInteractionEvent("drag"));
        _animationService.PlayAnimation("dragged");
    }

    public void OnDragMove(double deltaX, double deltaY)
    {
    }

    public void OnDragEnd()
    {
        _animationService.PlayAnimation("idle");
    }

    public void OnRightClick(double x, double y)
    {
    }

    public void ShowDialogue(string text, TimeSpan? duration = null, bool skipTts = false)
    {
        System.Diagnostics.Debug.WriteLine($"ShowDialogue called: {text}");
        var dur = duration ?? TimeSpan.FromSeconds(3);
        DialogueRequested?.Invoke(this, new DialogueEventArgs
        {
            Text = text,
            Duration = dur,
            SkipTts = skipTts
        });
    }

    public void HideDialogue()
    {
        DialogueHidden?.Invoke(this, EventArgs.Empty);
    }

    private void TrackClickForSpamDetection()
    {
        var now = DateTime.Now;
        _recentClicks.Enqueue(now);

        // 移除 1 分钟前的记录
        while (_recentClicks.Count > 0 && now - _recentClicks.Peek() > ClickSpamWindow)
            _recentClicks.Dequeue();

        // 1 分钟内点击超过阈值 → 触发连击王事件
        if (_recentClicks.Count >= ClickSpamThreshold)
        {
            _eventBus?.Publish(new PetInteractionEvent("click_spam"));
            _recentClicks.Clear();
        }
    }

    private string GetRandomDialogue(string category)
    {
        if (_dialogues.TryGetValue(category, out var dialogues) && dialogues.Count > 0)
        {
            return dialogues[_random.Next(dialogues.Count)];
        }
        return "...";
    }
}
