using System.IO;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Modules.DesktopPet.Pet.ViewModels;
using DesktopPet.Modules.DesktopPet.Pet.Views;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Pet;

/// <summary>
/// 桌宠模块
/// </summary>
public class PetModule : IModule
{
    private readonly IEventBus _eventBus;
    private readonly IConfiguration _config;
    private readonly IAIService? _aiService;
    private PetWindow? _petWindow;

    public string Name => "Pet";
    public string Description => "桌面宠物模块";
    public Version Version => new(1, 0, 0);

    public IAnimationService? AnimationService { get; private set; }
    public IEmotionService? EmotionService { get; private set; }
    public IInteractionService? InteractionService { get; private set; }
    public ICharacterManager? CharacterManager { get; private set; }
    public ICharacterRenderer? Renderer { get; private set; }
    public PetViewModel? ViewModel { get; private set; }
    public GlitchService? GlitchService { get; private set; }
    public PetWindow? PetWindow => _petWindow;
    public IPromptTemplateService? PromptTemplateService { get; set; }

    public PetModule(IEventBus eventBus, IConfiguration config, IAIService? aiService = null)
    {
        _eventBus = eventBus;
        _config = config;
        _aiService = aiService;
    }

    public void Initialize()
    {
        AnimationService = new AnimationService();
        EmotionService = new EmotionService();
        InteractionService = new InteractionService(AnimationService, _aiService, _eventBus);
        CharacterManager = new CharacterManager(_config, AnimationService, InteractionService);

        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "characters.json");
        CharacterManager.LoadCharacters(configPath);

        // Use GIF renderer for Ordis, WPF shapes for others
        var charId = CharacterManager.CurrentCharacter?.Id ?? "cute_cat";
        Renderer = string.Equals(charId, "ordis", StringComparison.OrdinalIgnoreCase)
            ? new GifCharacterRenderer()
            : new WpfShapeRenderer();

        GlitchService = new GlitchService(_eventBus);

        ViewModel = new PetViewModel(
            CharacterManager, AnimationService, EmotionService,
            InteractionService, Renderer, _eventBus);

        SubscribeMonitorEvents();

        _petWindow = new PetWindow(ViewModel, Renderer);
        _petWindow.PromptTemplateService = PromptTemplateService;
        _petWindow.Show();
    }

    public void Shutdown()
    {
        AnimationService?.StopAnimation();
        _petWindow?.Close();
    }

    private void SubscribeMonitorEvents()
    {
        _eventBus.Subscribe<Shared.Models.AppChangedEvent>(e =>
        {
            System.Diagnostics.Debug.WriteLine($"Pet module: App changed to {e.AppName}");
        });

        _eventBus.Subscribe<Shared.Models.UserLeftEvent>(e =>
        {
            EmotionService?.SetEmotion(Shared.Enums.EmotionType.Sleeping);
        });

        _eventBus.Subscribe<Shared.Models.UserReturnedEvent>(e =>
        {
            EmotionService?.SetEmotion(Shared.Enums.EmotionType.Happy);

            var greeting = CharacterManager?.CurrentCharacter?.Config.GreetingMessages
                .FirstOrDefault() ?? "欢迎回来！";
            InteractionService?.ShowDialogue(greeting, TimeSpan.FromSeconds(3));
        });
    }
}
