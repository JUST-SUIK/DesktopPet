namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 互动服务接口
/// </summary>
public interface IInteractionService
{
    void LoadDialogues(Dictionary<string, List<string>> dialogues);
    void OnClick(double x, double y);
    void OnDoubleClick(double x, double y);
    void OnDragStart(double x, double y);
    void OnDragMove(double deltaX, double deltaY);
    void OnDragEnd();
    void OnRightClick(double x, double y);
    Action? StopTts { get; set; }
    Func<bool>? IsTtsSpeaking { get; set; }
    void ShowDialogue(string text, TimeSpan? duration = null, bool skipTts = false);
    void HideDialogue();
    event EventHandler<DialogueEventArgs>? DialogueRequested;
    event EventHandler? DialogueHidden;
}

public class DialogueEventArgs : EventArgs
{
    public string Text { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; } = TimeSpan.FromSeconds(3);
    public bool SkipTts { get; set; }
}
