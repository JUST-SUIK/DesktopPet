using System.ComponentModel;
using System.Runtime.CompilerServices;
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Enums;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Pet.ViewModels;

public class PetViewModel : INotifyPropertyChanged
{
    private readonly ICharacterManager _characterManager;
    private readonly IAnimationService _animationService;
    private readonly IEmotionService _emotionService;
    private readonly IInteractionService _interactionService;
    private readonly ICharacterRenderer _renderer;
    private readonly IEventBus? _eventBus;

    private string _currentSpritePath = string.Empty;
    private string _dialogueText = string.Empty;
    private bool _isDialogueVisible;
    private string _currentEmotionText = "待机";

    public event PropertyChangedEventHandler? PropertyChanged;

    public PetViewModel(
        ICharacterManager characterManager,
        IAnimationService animationService,
        IEmotionService emotionService,
        IInteractionService interactionService,
        ICharacterRenderer renderer,
        IEventBus? eventBus = null)
    {
        _characterManager = characterManager;
        _animationService = animationService;
        _emotionService = emotionService;
        _interactionService = interactionService;
        _renderer = renderer;
        _eventBus = eventBus;

        _animationService.FrameChanged += OnFrameChanged;
        _interactionService.DialogueRequested += OnDialogueRequested;
        _interactionService.DialogueHidden += OnDialogueHidden;
        _emotionService.EmotionChanged += OnEmotionChanged;
    }

    public string CurrentSpritePath
    {
        get => _currentSpritePath;
        set { _currentSpritePath = value; OnPropertyChanged(); }
    }

    public string DialogueText
    {
        get => _dialogueText;
        set { _dialogueText = value; OnPropertyChanged(); }
    }

    public bool IsDialogueVisible
    {
        get => _isDialogueVisible;
        set { _isDialogueVisible = value; OnPropertyChanged(); }
    }

    public double DialogueDurationSeconds { get; set; } = 3;

    public string CurrentEmotionText
    {
        get => _currentEmotionText;
        set { _currentEmotionText = value; OnPropertyChanged(); }
    }

    public Action? RequestOpenChat { get; set; }
    public Action? RequestOpenReport { get; set; }
    public Action? RequestOpenAchievement { get; set; }
    public Action? RequestOpenPromptDebug { get; set; }

    public Func<Task>? ToggleVoiceInput { get; set; }

    private bool _isVoiceActive;
    public bool IsVoiceActive
    {
        get => _isVoiceActive;
        set { _isVoiceActive = value; OnPropertyChanged(); }
    }

    private string _voiceStatusText = string.Empty;
    public string VoiceStatusText
    {
        get => _voiceStatusText;
        set { _voiceStatusText = value; OnPropertyChanged(); }
    }

    public PetCharacter? CurrentCharacter => _characterManager.CurrentCharacter;

    public IReadOnlyList<PetCharacter> AvailableCharacters => _characterManager.AvailableCharacters;

    public void InitializeRender(string characterId)
    {
        _renderer.Render(characterId, "idle", 0);
    }

    public void SwitchCharacter(string characterId)
    {
        _characterManager.SwitchCharacter(characterId);
        _eventBus?.Publish(new Shared.Models.CharacterSwitchEvent(characterId));
        OnPropertyChanged(nameof(CurrentCharacter));
    }

    public void OnClick(double x, double y)
    {
        _interactionService.OnClick(x, y);
    }

    public void OnDoubleClick(double x, double y)
    {
        _interactionService.OnDoubleClick(x, y);
    }

    public void OnDragStart(double x, double y)
    {
        _interactionService.OnDragStart(x, y);
    }

    public void OnDragMove(double deltaX, double deltaY)
    {
        _interactionService.OnDragMove(deltaX, deltaY);
    }

    public void OnDragEnd()
    {
        _interactionService.OnDragEnd();
    }

    private void OnFrameChanged(object? sender, AnimationFrameChangedEventArgs e)
    {
        CurrentSpritePath = e.SpritePath;

        var charId = CurrentCharacter?.Id ?? "cute_cat";
        var emotion = _emotionService.CurrentEmotion.ToString().ToLower();
        _renderer.Render(charId, emotion, e.FrameIndex);
    }

    private void OnEmotionChanged(object? sender, EmotionChangedEventArgs e)
    {
        CurrentEmotionText = e.NewEmotion switch
        {
            EmotionType.Idle => "待机",
            EmotionType.Happy => "开心",
            EmotionType.Sad => "难过",
            EmotionType.Angry => "生气",
            EmotionType.Surprised => "惊讶",
            EmotionType.Thinking => "思考",
            EmotionType.Sleeping => "睡觉",
            EmotionType.Focused => "专注",
            EmotionType.Tired => "疲惫",
            EmotionType.Bored => "无聊",
            _ => "未知"
        };

        _animationService.PlayAnimation(e.NewEmotion.ToString().ToLower());
    }

    private void OnDialogueRequested(object? sender, DialogueEventArgs e)
    {
        DialogueText = e.Text;
        DialogueDurationSeconds = e.Duration.TotalSeconds;
        IsDialogueVisible = true;
    }

    private void OnDialogueHidden(object? sender, EventArgs e)
    {
        IsDialogueVisible = false;
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
