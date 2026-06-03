using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.EntityFrameworkCore;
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
using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Modules.DesktopPet.Voice.Services;
using DesktopPet.Modules.DesktopPet.Achievement;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Enums;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using System.Windows.Threading;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.App;

public partial class App : System.Windows.Application
{
    [DllImport("kernel32.dll")]
    private static extern bool AllocConsole();

    private ServiceProvider? _serviceProvider;
    private MonitorModule? _monitorModule;
    private PetModule? _petModule;
    private AIModule? _aiModule;
    private VoiceModule? _voiceModule;
    private AchievementModule? _achievementModule;
    private DispatcherTimer? _stateTimer;

    /// <summary>
    /// 全局静态引用，供其他模块打开 AI 窗口
    /// </summary>
    public static AIModule? AiModule { get; private set; }

    private static readonly string ShutdownFlagPath = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesktopPet", "shutdown_flag.txt");

    private static void WriteShutdownFlag()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(ShutdownFlagPath)!;
            if (!System.IO.Directory.Exists(dir))
                System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(ShutdownFlagPath, "clean");
        }
        catch { /* best effort */ }
    }

    private static bool WasPreviousShutdownClean()
    {
        try
        {
            if (!System.IO.File.Exists(ShutdownFlagPath))
                return false;
            var content = System.IO.File.ReadAllText(ShutdownFlagPath).Trim();
            System.IO.File.Delete(ShutdownFlagPath);
            return content == "clean";
        }
        catch { return false; }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        AllocConsole();
        Console.WriteLine("=== DesktopPet 启动控制台 ===");
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] 开始初始化...");
        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║           DesktopPet Debug Mode — Starting Up              ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
        Console.WriteLine($"[DEBUG] Startup time: {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
        Console.WriteLine($"[DEBUG] OS: {Environment.OSVersion}");
        Console.WriteLine($"[DEBUG] .NET: {Environment.Version}");
        Console.WriteLine($"[DEBUG] Working dir: {Environment.CurrentDirectory}");
        Console.WriteLine($"[DEBUG] Base dir: {AppDomain.CurrentDomain.BaseDirectory}");

        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var log = _serviceProvider.GetRequiredService<ILogger<App>>();
        log.LogInformation("--- DesktopPet 启动 ---");

        // 初始化数据库
        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            context.Database.EnsureCreated();
            log.LogInformation("数据库已就绪");

            // 兼容已有数据库：若 Achievements 表不存在则创建
            context.Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS "Achievements" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_Achievements" PRIMARY KEY AUTOINCREMENT,
                    "AchievementId" TEXT NOT NULL,
                    "Name" TEXT NOT NULL,
                    "Description" TEXT NULL,
                    "UnlockedAt" TEXT NULL,
                    "Progress" REAL NOT NULL,
                    "CreatedAt" TEXT NOT NULL
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_Achievements_AchievementId" ON "Achievements" ("AchievementId");
                """);
        }

        // 初始化监控模块
        _monitorModule = _serviceProvider.GetRequiredService<MonitorModule>();
        _monitorModule.Initialize();
        log.LogInformation("MonitorModule 初始化完成");
        Console.WriteLine("[DEBUG] ✓ MonitorModule initialized");

        // 初始化 AI 模块
        _aiModule = _serviceProvider.GetRequiredService<AIModule>();
        var promptTemplateService = _serviceProvider.GetService<PromptTemplateService>();
        _aiModule.PromptTemplateService = promptTemplateService;
        _aiModule.Initialize();
        AiModule = _aiModule;
        log.LogInformation("AIModule 初始化完成");
        Console.WriteLine("[DEBUG] ✓ AIModule initialized");

        // 初始化桌宠模块（传入 AI 服务 + Prompt 模板服务）
        _petModule = _serviceProvider.GetRequiredService<PetModule>();
        _petModule.PromptTemplateService = promptTemplateService;
        _petModule.Initialize();

        // 点击打断 TTS
        _petModule.InteractionService!.StopTts = () =>
        {
            _voiceModule?.TtsService?.Stop();
        };

        // TTS 状态查询（MiMo + Windows TTS 统一判断）
        _petModule.InteractionService.IsTtsSpeaking = () =>
            _voiceModule?.VoiceInteraction?.IsSpeaking ?? false;

        log.LogInformation("PetModule 初始化完成");
        Console.WriteLine("[DEBUG] ✓ PetModule initialized");

        // 初始化成就模块
        _achievementModule = _serviceProvider.GetRequiredService<AchievementModule>();
        _achievementModule.Initialize();
        log.LogInformation("AchievementModule 初始化完成");
        Console.WriteLine("[DEBUG] ✓ AchievementModule initialized");

        // 初始化语音模块
        log.LogInformation("开始初始化语音模块...");
        _voiceModule = _serviceProvider.GetRequiredService<VoiceModule>();
        try
        {
            _voiceModule.Initialize();
            log.LogInformation("VoiceModule 初始化完成");
            Console.WriteLine("[DEBUG] ✓ VoiceModule initialized");
            var sttLang = (_voiceModule.SttService as WindowsSTTService)?.CurrentLanguage
                ?? (_voiceModule.SttService as WhisperSTTService)?.CurrentLanguage
                ?? "unknown";
            Console.WriteLine($"[DIAG] Voice STT可用={_voiceModule.SttService?.IsSupported}, 语言={sttLang}, TTS={( _voiceModule.TtsService != null ? "OK" : "null")}");
        }
        catch (Exception ex)
        {
            log.LogError(ex, "VoiceModule 初始化失败!");
            Console.WriteLine($"[DIAG] VoiceModule 初始化异常: {ex.GetType().Name}: {ex.Message}");
        }

        // 挂载委托
        // 挂载委托 ＋ 语音状态同步到 UI
        if (_petModule.ViewModel != null)
        {
            _petModule.ViewModel.RequestOpenChat = () => _aiModule?.ShowChatWindow();
            _petModule.ViewModel.RequestOpenReport = () => _aiModule?.ShowDailyReportWindow();
            _petModule.ViewModel.RequestOpenAchievement = () => _achievementModule?.ShowWindow();
            _petModule.ViewModel.RequestOpenPromptDebug = () => _aiModule?.ShowPromptDebugWindow();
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

            // 全局 TTS：对所有未被跳过的对话自动语音播报
            _petModule.InteractionService.DialogueRequested += (_, args) =>
            {
                if (!args.SkipTts && _voiceModule?.VoiceInteraction != null)
                    _ = _voiceModule.VoiceInteraction.SpeakAsync(args.Text);
            };

            // 语音状态 → ViewModel → UI（波形动画 + 气泡）
            var vm = _petModule.ViewModel;
            if (_voiceModule?.VoiceInteraction != null)
            {
                _voiceModule.VoiceInteraction.ListeningStarted += (_, msg) =>
                {
                    vm.IsVoiceActive = true;
                    vm.VoiceStatusText = msg;
                };
                _voiceModule.VoiceInteraction.ListeningStopped += (_, msg) =>
                {
                    vm.IsVoiceActive = false;
                    vm.VoiceStatusText = msg;
                    if (msg == "未识别到语音" || msg.StartsWith("语音识别出错"))
                    {
                        _petModule?.InteractionService?.ShowDialogue(msg, TimeSpan.FromSeconds(3));
                    }
                };

                // TTS 开始时停止计时器，播完后隐藏气泡
                _voiceModule.VoiceInteraction.TtsStarted += (_, _) =>
                {
                    _petModule?.PetWindow?.CancelBubbleHideTimer();
                };
                _voiceModule.VoiceInteraction.TtsCompleted += (_, _) =>
                {
                    _petModule?.PetWindow?.HideBubble();
                };
            }
        }

        // ──────── 主动对话服务 ────────
        var inputMonitor = _monitorModule?.GetInputMonitor();
        var awayDetector = _monitorModule?.GetAwayDetector();
        var config = _serviceProvider!.GetRequiredService<IConfiguration>();
        if (_aiModule != null && inputMonitor != null && awayDetector != null)
        {
            _aiModule.ContextRetrievalService = new ContextRetrievalService(
                _aiModule.AppUsageRepo, inputMonitor, awayDetector, config);

            _aiModule.ProactiveDialogueService = new ProactiveDialogueService(
                _aiModule.ContextRetrievalService,
                _aiModule.AIService!,
                _petModule!.InteractionService!,
                config,
                _aiModule.AppUsageRepo,
                promptTemplateService);

            // 订阅应用切换事件 + 离开返回事件
            var eventBus = _serviceProvider.GetRequiredService<IEventBus>();
            eventBus.Subscribe<AppChangedEvent>(e =>
                _aiModule.ProactiveDialogueService?.NotifyAppSwitch(e.AppName));
            eventBus.Subscribe<UserReturnedEvent>(_ =>
                _aiModule.ProactiveDialogueService?.NotifyUserReturned());

            if (config.Get("ProactiveDialogue.Enabled", true))
            {
                _aiModule.ProactiveDialogueService.Start();
                log.LogInformation("ProactiveDialogueService 已启动");
                Console.WriteLine("[DEBUG] ✓ ProactiveDialogueService started");
            }
        }

        // ──────── 宠物状态机 ────────
        var stateMachine = new PetStateMachine();
        stateMachine.StateChanged += (_, args) =>
        {
            var emotion = args.NewState switch
            {
                PetState.Sleeping => EmotionType.Sleeping,
                PetState.Idle => EmotionType.Idle,
                PetState.Working => EmotionType.Thinking,
                PetState.Entertaining => EmotionType.Happy,
                PetState.Away => EmotionType.Sleeping,
                _ => EmotionType.Idle
            };
            _petModule?.EmotionService?.SetEmotion(emotion);
        };
        var eventBusSm = _serviceProvider.GetRequiredService<IEventBus>();
        eventBusSm.Subscribe<AppChangedEvent>(e => stateMachine.OnAppChanged(e.AppName));
        eventBusSm.Subscribe<UserLeftEvent>(_ => stateMachine.OnUserLeft());
        eventBusSm.Subscribe<UserReturnedEvent>(_ => stateMachine.OnUserReturned());
        _stateTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _stateTimer.Tick += (_, _) => stateMachine.CheckTimeBasedState();
        _stateTimer.Start();
        Console.WriteLine("[DEBUG] ✓ PetStateMachine started");

        // ──────── 日常作息引擎 ────────
        var routineEngine = new DailyRoutineEngine(
            _aiModule!.AIService!,
            _petModule!.InteractionService!,
            _aiModule.DailyReportService!,
            config,
            promptTemplateService);
        if (config.Get("DailyRoutine.Enabled", true))
        {
            routineEngine.Start();
            Console.WriteLine("[DEBUG] ✓ DailyRoutineEngine started");
        }

        // 接线提醒 → 气泡 + 语音 + 情绪
        if (_aiModule?.ReminderService != null)
        {
            _aiModule.ReminderService.ReminderTriggered += async (_, args) =>
            {
                // 0. 根据提醒类型设置 Ordis 语音模式
                var voiceMode = args.Type switch
                {
                    ReminderType.EntertainmentTimeout => OrdisVoiceMode.Glitch,
                    ReminderType.Overtime => OrdisVoiceMode.Glitch,
                    ReminderType.LunchTime => OrdisVoiceMode.Vitruvian,
                    _ => OrdisVoiceMode.Normal
                };
                _voiceModule?.VoiceInteraction?.SetOrdisVoiceMode(voiceMode);

                // 1. 气泡显示
                _petModule?.InteractionService?.ShowDialogue(
                    args.Message, TimeSpan.FromSeconds(6), skipTts: true);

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
                    // 播完恢复 Normal 模式
                    _voiceModule.VoiceInteraction.SetOrdisVoiceMode(OrdisVoiceMode.Normal);
                }
            };
            Console.WriteLine("[DEBUG] ✓ Reminder → TTS + Bubble + Emotion wiring complete");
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
                    $"🎉 解锁成就：{args.Achievement.Name}！", TimeSpan.FromSeconds(4), skipTts: true);

                // 3. 情绪变化
                _petModule?.EmotionService?.SetEmotion(Shared.Enums.EmotionType.Happy);

                // 4. TTS 播报
                if (_voiceModule?.VoiceInteraction != null)
                    await _voiceModule.VoiceInteraction.SpeakAsync($"解锁成就：{args.Achievement.Name}");
            };
            Console.WriteLine("[DEBUG] ✓ Achievement → Popup + Bubble + Emotion + TTS wiring complete");
        }

        // 接线 Glitch → 气泡 + 情绪 + TTS
        if (_petModule?.GlitchService != null)
        {
            var glitchService = _petModule.GlitchService;
            var glitchProvider = _serviceProvider!.GetRequiredService<GlitchDialogueProvider>();

            glitchService.GlitchTriggered += async (_, args) =>
            {
                var filled = await glitchProvider.GetGlitchLineAsync(args.TriggerType);

                // 1. 气泡显示
                _petModule?.InteractionService?.ShowDialogue(
                    filled.Message, TimeSpan.FromSeconds(6), skipTts: true);

                // 2. 情绪变化
                _petModule?.EmotionService?.SetEmotion(
                    args.TriggerType == GlitchTriggerType.LateNight
                        ? Shared.Enums.EmotionType.Tired
                        : Shared.Enums.EmotionType.Angry);

                // 3. TTS 朗读（带 glitch 音效）
                if (_voiceModule?.VoiceInteraction != null)
                    await _voiceModule.VoiceInteraction.SpeakGlitchAsync(filled.Message);
            };

            glitchService.Start();

            // Crash restart detection（延迟触发，等待网络就绪避免 AI 返回错误）
            if (!WasPreviousShutdownClean())
            {
                _ = Task.Run(async () =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(8));
                    glitchService.NotifyCrashRestart();
                });
            }

            // Hook click events
            if (_petModule.InteractionService != null)
            {
                _petModule.InteractionService.DialogueRequested += (_, _) =>
                {
                    glitchService.NotifyClick();
                };
            }

            // Hook away/return events
            var eventBus = _serviceProvider.GetRequiredService<IEventBus>();
            eventBus.Subscribe<UserLeftEvent>(_ => glitchService.NotifyAwayStart());
            eventBus.Subscribe<UserReturnedEvent>(_ => glitchService.NotifyAwayEnd());
        }

        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║           DesktopPet Debug Mode — Ready                    ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
    }

    private void ConfigureServices(ServiceCollection services)
    {
        // 核心服务
        services.AddSingleton<IEventBus, EventBus>();
        services.AddSingleton<IConfiguration>(new JsonConfiguration("appsettings.json"));
        services.AddSingleton<DatabaseContext>();
        services.AddLogging(builder =>
        {
            builder.AddDebug();
            builder.AddConsole();
        });

        // Repository
        services.AddSingleton<IRepository<AppUsage>, Repository<AppUsage>>();
        services.AddSingleton<IRepository<WebsiteVisit>, Repository<WebsiteVisit>>();
        services.AddSingleton<IRepository<UserAway>, Repository<UserAway>>();
        services.AddSingleton<IRepository<EmotionLog>, Repository<EmotionLog>>();
        services.AddSingleton<IRepository<DailyReport>, Repository<DailyReport>>();
        services.AddSingleton<IRepository<ChatHistory>, Repository<ChatHistory>>();
        services.AddSingleton<IRepository<Achievement>, Repository<Achievement>>();

        // Prompt 模板服务
        services.AddSingleton<PromptTemplateService>();
        services.AddSingleton<IPromptTemplateService>(provider =>
            provider.GetRequiredService<PromptTemplateService>());

        // AI 服务
        services.AddSingleton<IAIService>(provider =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            var apiKey = config.Get<string>("AI.ApiKey", "");
            var baseUrl = config.Get<string>("AI.BaseUrl");
            var model = config.Get<string>("AI.Model", "mimo-v2.5");
            var promptTemplates = provider.GetService<PromptTemplateService>();
            return new MiMoAIService(apiKey, baseUrl, model, promptTemplates);
        });
        services.AddSingleton<ChatService>(provider =>
        {
            var ai = provider.GetRequiredService<IAIService>();
            var repo = provider.GetRequiredService<IRepository<ChatHistory>>();
            var bus = provider.GetRequiredService<IEventBus>();
            return new ChatService(ai, repo, bus);
        });

        // 监控模块
        services.AddSingleton<MonitorModule>();

        // AI 模块
        services.AddSingleton<AIModule>(provider =>
        {
            var eventBus = provider.GetRequiredService<IEventBus>();
            var config = provider.GetRequiredService<IConfiguration>();
            var chatRepo = provider.GetRequiredService<IRepository<ChatHistory>>();
            var userAwayRepo = provider.GetRequiredService<IRepository<UserAway>>();
            var dailyReportRepo = provider.GetRequiredService<IRepository<DailyReport>>();
            var appUsageRepo = provider.GetRequiredService<IRepository<AppUsage>>();
            var chatService = provider.GetRequiredService<ChatService>();
            return new AIModule(eventBus, config, chatRepo, userAwayRepo,
                dailyReportRepo, appUsageRepo, chatService);
        });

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

        // Glitch 系统
        services.AddSingleton<GlitchService>(provider =>
        {
            var eventBus = provider.GetRequiredService<IEventBus>();
            return new GlitchService(eventBus);
        });
        services.AddSingleton<GlitchDialogueProvider>(provider =>
        {
            var aiService = provider.GetService<IAIService>();
            var promptTemplates = provider.GetService<PromptTemplateService>();
            return new GlitchDialogueProvider(aiService, promptTemplates);
        });
    }

    protected override void OnExit(ExitEventArgs e)
    {
        WriteShutdownFlag();

        _stateTimer?.Stop();
        _aiModule?.ProactiveDialogueService?.Stop();
        _voiceModule?.Shutdown();
        _petModule?.Shutdown();
        _aiModule?.Shutdown();
        _monitorModule?.Shutdown();
        _achievementModule?.Shutdown();
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
