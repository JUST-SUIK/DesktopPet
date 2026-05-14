using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Models;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 互动服务实现
/// </summary>
public class InteractionService : IInteractionService
{
    private readonly IAnimationService _animationService;
    private readonly DispatcherTimer _hideDialogueTimer;
    private readonly Random _random = new();
    private Dictionary<string, List<string>> _dialogues = new();
    private DateTime _lastClickTime;
    private int _clickCount;

    public event EventHandler<DialogueEventArgs>? DialogueRequested;
    public event EventHandler? DialogueHidden;

    public InteractionService(IAnimationService animationService)
    {
        _animationService = animationService;

        _hideDialogueTimer = new DispatcherTimer();
        _hideDialogueTimer.Tick += (s, e) =>
        {
            _hideDialogueTimer.Stop();
            DialogueHidden?.Invoke(this, EventArgs.Empty);
        };
    }

    public void LoadDialogues(Dictionary<string, List<string>> dialogues)
    {
        _dialogues = dialogues;
    }

    public void OnClick(double x, double y)
    {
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
            HandleSingleClick();
        }

        _lastClickTime = now;
    }

    private void HandleSingleClick()
    {
        // 播放挥手动画
        if (_animationService.CurrentAnimation != "wave")
        {
            _animationService.PlayAnimation("wave");
        }

        // 显示随机对话
        var dialogue = GetRandomDialogue("idle");
        ShowDialogue(dialogue, TimeSpan.FromSeconds(3));
    }

    public void OnDoubleClick(double x, double y)
    {
        // 双击显示开心反应
        _animationService.PlayAnimation("jump");
        ShowDialogue("嘿嘿~", TimeSpan.FromSeconds(2));
    }

    public void OnDragStart(double x, double y)
    {
        _animationService.PlayAnimation("dragged");
    }

    public void OnDragMove(double deltaX, double deltaY)
    {
        // 拖拽移动由窗口处理
    }

    public void OnDragEnd()
    {
        _animationService.PlayAnimation("idle");
    }

    public void OnRightClick(double x, double y)
    {
        // 右键菜单由窗口处理
    }

    public void ShowDialogue(string text, TimeSpan? duration = null)
    {
        var dur = duration ?? TimeSpan.FromSeconds(3);
        DialogueRequested?.Invoke(this, new DialogueEventArgs
        {
            Text = text,
            Duration = dur
        });

        _hideDialogueTimer.Interval = dur;
        _hideDialogueTimer.Start();
    }

    public void HideDialogue()
    {
        _hideDialogueTimer.Stop();
        DialogueHidden?.Invoke(this, EventArgs.Empty);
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
