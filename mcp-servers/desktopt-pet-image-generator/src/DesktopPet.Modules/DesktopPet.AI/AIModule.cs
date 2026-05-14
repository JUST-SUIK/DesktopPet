using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.AI.Views;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.AI;

/// <summary>
/// AI 模块
/// </summary>
public class AIModule : IModule
{
    private readonly IEventBus _eventBus;
    private readonly IConfiguration _config;
    private readonly IRepository<Shared.Models.ChatHistory> _chatRepository;
    private readonly IRepository<Shared.Models.AppUsage> _appUsageRepo;
    private readonly IRepository<Shared.Models.WebsiteVisit> _websiteVisitRepo;
    private readonly IRepository<Shared.Models.UserAway> _userAwayRepo;
    private readonly IRepository<Shared.Models.EmotionLog> _emotionLogRepo;
    private readonly IRepository<Shared.Models.DailyReport> _dailyReportRepo;

    private ChatWindow? _chatWindow;
    private DailyReportWindow? _reportWindow;

    public string Name => "AI";
    public string Description => "AI 智能模块";
    public Version Version => new(1, 0, 0);

    // 服务实例
    public IAIService? AIService { get; private set; }
    public IChatService? ChatService { get; private set; }
    public IDailyReportService? DailyReportService { get; private set; }
    public IReminderService? ReminderService { get; private set; }
    public BehaviorTracker? BehaviorTracker { get; private set; }

    public AIModule(
        IEventBus eventBus,
        IConfiguration config,
        IRepository<Shared.Models.ChatHistory> chatRepository,
        IRepository<Shared.Models.AppUsage> appUsageRepo,
        IRepository<Shared.Models.WebsiteVisit> websiteVisitRepo,
        IRepository<Shared.Models.UserAway> userAwayRepo,
        IRepository<Shared.Models.EmotionLog> emotionLogRepo,
        IRepository<Shared.Models.DailyReport> dailyReportRepo)
    {
        _eventBus = eventBus;
        _config = config;
        _chatRepository = chatRepository;
        _appUsageRepo = appUsageRepo;
        _websiteVisitRepo = websiteVisitRepo;
        _userAwayRepo = userAwayRepo;
        _emotionLogRepo = emotionLogRepo;
        _dailyReportRepo = dailyReportRepo;
    }

    public void Initialize()
    {
        // 获取 API Key
        var apiKey = _config.Get<string>("AI.ApiKey", "");
        var baseUrl = _config.Get<string>("AI.BaseUrl");
        var model = _config.Get<string>("AI.Model", "mimo-v2.5");

        // 创建服务
        AIService = new MiMoAIService(apiKey, baseUrl, model);
        ChatService = new ChatService(AIService, _chatRepository);
        DailyReportService = new DailyReportService(
            _appUsageRepo, _websiteVisitRepo, _userAwayRepo,
            _emotionLogRepo, _dailyReportRepo, AIService);
        ReminderService = new ReminderService(_eventBus);
        BehaviorTracker = new BehaviorTracker();

        // 订阅监控事件
        SubscribeMonitorEvents();

        // 启动提醒服务
        ReminderService.Start();
    }

    public void Shutdown()
    {
        ReminderService?.Stop();
        _chatWindow?.Close();
        _reportWindow?.Close();
    }

    public void ShowChatWindow()
    {
        if (_chatWindow == null && ChatService != null)
        {
            _chatWindow = new ChatWindow(ChatService);
            _chatWindow.Closed += (s, e) => _chatWindow = null;
        }
        _chatWindow?.Show();
        _chatWindow?.Activate();
    }

    public void ShowDailyReportWindow()
    {
        if (_reportWindow == null && DailyReportService != null)
        {
            _reportWindow = new DailyReportWindow(DailyReportService);
            _reportWindow.Closed += (s, e) => _reportWindow = null;
        }
        _reportWindow?.Show();
        _reportWindow?.Activate();
    }

    private void SubscribeMonitorEvents()
    {
        _eventBus.Subscribe<Shared.Models.AppChangedEvent>(e =>
        {
            BehaviorTracker?.RecordAppSwitch(e.AppName);
        });

        _eventBus.Subscribe<Shared.Models.KeyEvent>(e =>
        {
            BehaviorTracker?.RecordKeyPress();
        });

        _eventBus.Subscribe<Shared.Models.MouseEvent>(e =>
        {
            BehaviorTracker?.RecordMouseClick();
        });
    }
}
