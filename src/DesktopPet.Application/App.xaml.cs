using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using DesktopPet.Core.Configuration;
using DesktopPet.Core.Data;
using DesktopPet.Core.Events;
using DesktopPet.Modules.DesktopPet.AI;
using DesktopPet.Modules.DesktopPet.AI.Models;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Monitor;
using DesktopPet.Modules.DesktopPet.Pet;
using DesktopPet.Modules.DesktopPet.Voice;
using DesktopPet.Modules.DesktopPet.Achievement;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.App;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;
    private MonitorModule? _monitorModule;
    private PetModule? _petModule;
    private AIModule? _aiModule;
    private VoiceModule? _voiceModule;
    private AchievementModule? _achievementModule;

    /// <summary>
    /// 全局静态引用，供其他模块打开 AI 窗口
    /// </summary>
    public static AIModule? AiModule { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // 初始化数据库
        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            context.Database.EnsureCreated();
        }

        // 初始化监控模块
        _monitorModule = _serviceProvider.GetRequiredService<MonitorModule>();
        _monitorModule.Initialize();

        // 初始化 AI 模块
        _aiModule = _serviceProvider.GetRequiredService<AIModule>();
        _aiModule.Initialize();
        AiModule = _aiModule;

        // 初始化桌宠模块（传入 AI 服务）
        _petModule = _serviceProvider.GetRequiredService<PetModule>();
        _petModule.Initialize();

        // 初始化成就模块
        _achievementModule = _serviceProvider.GetRequiredService<AchievementModule>();
        _achievementModule.Initialize();

        // 初始化语音模块
        _voiceModule = _serviceProvider.GetRequiredService<VoiceModule>();
        _voiceModule.Initialize();

        // 挂载委托
        if (_petModule.ViewModel != null)
        {
            _petModule.ViewModel.RequestOpenChat = () => _aiModule?.ShowChatWindow();
            _petModule.ViewModel.RequestOpenReport = () => _aiModule?.ShowDailyReportWindow();
            _petModule.ViewModel.RequestOpenAchievement = () => _achievementModule?.ShowWindow();
            _petModule.ViewModel.ToggleVoiceInput = async () =>
            {
                if (_voiceModule?.VoiceInteraction == null)
                    return;
                if (_voiceModule.VoiceInteraction.IsProcessing)
                {
                    await _voiceModule.VoiceInteraction.StopListeningAsync();
                }
                else
                {
                    await _voiceModule.VoiceInteraction.VoiceChatAsync();
                }
            };
        }

        // 接线提醒 → 气泡 + 语音 + 情绪
        if (_aiModule?.ReminderService != null)
        {
            _aiModule.ReminderService.ReminderTriggered += async (_, args) =>
            {
                // 1. 气泡显示
                _petModule?.InteractionService?.ShowDialogue(
                    args.Message, TimeSpan.FromSeconds(6));

                // 2. 情绪变化
                var emotion = args.Type switch
                {
                    ReminderType.EntertainmentTimeout => Shared.Enums.EmotionType.Angry,
                    ReminderType.WorkTooLong => Shared.Enums.EmotionType.Tired,
                    ReminderType.LateNight => Shared.Enums.EmotionType.Sleeping,
                    ReminderType.AwayReturn => Shared.Enums.EmotionType.Happy,
                    ReminderType.Sedentary => Shared.Enums.EmotionType.Bored,
                    ReminderType.EyeStrain => Shared.Enums.EmotionType.Tired,
                    ReminderType.LunchTime => Shared.Enums.EmotionType.Happy,
                    ReminderType.Overtime => Shared.Enums.EmotionType.Angry,
                    _ => Shared.Enums.EmotionType.Thinking
                };
                _petModule?.EmotionService?.SetEmotion(emotion);

                // 3. TTS 语音朗读
                if (_voiceModule?.VoiceInteraction != null)
                {
                    await _voiceModule.VoiceInteraction.SpeakAsync(args.Message);
                }
            };
        }

        // 接线成就解锁 → 弹窗 + 气泡 + 情绪 + TTS
        if (_achievementModule?.Service != null)
        {
            _achievementModule.Service.AchievementUnlocked += async (_, args) =>
            {
                // 1. 成就弹窗
                _achievementModule.ShowPopup(args.Achievement);

                // 2. 桌宠气泡
                _petModule?.InteractionService?.ShowDialogue(
                    $"🎉 解锁成就：{args.Achievement.Name}！", TimeSpan.FromSeconds(4));

                // 3. 情绪变化
                _petModule?.EmotionService?.SetEmotion(Shared.Enums.EmotionType.Happy);

                // 4. TTS 播报
                if (_voiceModule?.VoiceInteraction != null)
                    await _voiceModule.VoiceInteraction.SpeakAsync($"解锁成就：{args.Achievement.Name}");
            };
        }
    }

    private void ConfigureServices(ServiceCollection services)
    {
        // 核心服务
        services.AddSingleton<IEventBus, EventBus>();
        services.AddSingleton<IConfiguration>(new JsonConfiguration("appsettings.json"));
        services.AddSingleton<DatabaseContext>();
        services.AddLogging(builder => builder.AddDebug());

        // Repository
        services.AddSingleton<IRepository<AppUsage>, Repository<AppUsage>>();
        services.AddSingleton<IRepository<WebsiteVisit>, Repository<WebsiteVisit>>();
        services.AddSingleton<IRepository<UserAway>, Repository<UserAway>>();
        services.AddSingleton<IRepository<EmotionLog>, Repository<EmotionLog>>();
        services.AddSingleton<IRepository<DailyReport>, Repository<DailyReport>>();
        services.AddSingleton<IRepository<ChatHistory>, Repository<ChatHistory>>();

        // AI 服务
        services.AddSingleton<IAIService>(provider =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            var apiKey = config.Get<string>("AI.ApiKey", "");
            var baseUrl = config.Get<string>("AI.BaseUrl");
            var model = config.Get<string>("AI.Model", "mimo-v2.5");
            return new MiMoAIService(apiKey, baseUrl, model);
        });

        // 监控模块
        services.AddSingleton<MonitorModule>();

        // AI 模块
        services.AddSingleton<AIModule>();

        // 桌宠模块（注入 AI 服务）
        services.AddSingleton<PetModule>(provider =>
        {
            var eventBus = provider.GetRequiredService<IEventBus>();
            var config = provider.GetRequiredService<IConfiguration>();
            var aiService = provider.GetService<IAIService>();
            return new PetModule(eventBus, config, aiService);
        });

        // 语音模块
        services.AddSingleton<VoiceModule>(provider =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            var chatService = provider.GetService<ChatService>();
            var petModule = provider.GetService<PetModule>();
            var interactionService = petModule?.InteractionService;
            return new VoiceModule(config, chatService, interactionService);
        });

        // 成就模块
        services.AddSingleton<AchievementManager>(provider =>
        {
            var repo = provider.GetRequiredService<IRepository<AchievementEntity>>();
            return new AchievementManager(repo);
        });
        services.AddSingleton<AchievementService>(provider =>
        {
            var eventBus = provider.GetRequiredService<IEventBus>();
            var manager = provider.GetRequiredService<AchievementManager>();
            var config = provider.GetRequiredService<IConfiguration>();
            return new AchievementService(eventBus, manager, config);
        });
        services.AddSingleton<AchievementModule>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _voiceModule?.Shutdown();
        _petModule?.Shutdown();
        _aiModule?.Shutdown();
        _monitorModule?.Shutdown();
        _achievementModule?.Shutdown();
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
