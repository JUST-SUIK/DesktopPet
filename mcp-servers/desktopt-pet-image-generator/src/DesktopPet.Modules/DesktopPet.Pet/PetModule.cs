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
    private PetWindow? _petWindow;

    public string Name => "Pet";
    public string Description => "桌面宠物模块";
    public Version Version => new(1, 0, 0);

    // 服务实例
    public IAnimationService? AnimationService { get; private set; }
    public IEmotionService? EmotionService { get; private set; }
    public IInteractionService? InteractionService { get; private set; }
    public ICharacterManager? CharacterManager { get; private set; }
    public PetViewModel? ViewModel { get; private set; }

    public PetModule(IEventBus eventBus, IConfiguration config)
    {
        _eventBus = eventBus;
        _config = config;
    }

    public void Initialize()
    {
        // 创建服务
        AnimationService = new AnimationService();
        EmotionService = new EmotionService();
        InteractionService = new InteractionService(AnimationService);
        CharacterManager = new CharacterManager(_config, AnimationService, InteractionService);

        // 创建视图模型
        ViewModel = new PetViewModel(CharacterManager, AnimationService, EmotionService, InteractionService);

        // 加载角色配置
        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "characters.json");
        CharacterManager.LoadCharacters(configPath);

        // 订阅监控事件
        SubscribeMonitorEvents();

        // 创建并显示桌宠窗口
        _petWindow = new PetWindow(ViewModel);
        _petWindow.Show();
    }

    public void Shutdown()
    {
        AnimationService?.StopAnimation();
        _petWindow?.Close();
    }

    private void SubscribeMonitorEvents()
    {
        // 监听应用切换事件
        _eventBus.Subscribe<Shared.Models.AppChangedEvent>(e =>
        {
            // 可以在这里更新行为跟踪
            System.Diagnostics.Debug.WriteLine($"Pet module: App changed to {e.AppName}");
        });

        // 监听用户离开事件
        _eventBus.Subscribe<Shared.Models.UserLeftEvent>(e =>
        {
            EmotionService?.SetEmotion(Shared.Enums.EmotionType.Sleeping);
        });

        // 监听用户返回事件
        _eventBus.Subscribe<Shared.Models.UserReturnedEvent>(e =>
        {
            EmotionService?.SetEmotion(Shared.Enums.EmotionType.Happy);

            var greeting = CharacterManager?.CurrentCharacter?.Config.GreetingMessages
                .FirstOrDefault() ?? "欢迎回来！";
            InteractionService?.ShowDialogue(greeting, TimeSpan.FromSeconds(3));
        });
    }
}
