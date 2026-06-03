using DesktopPet.Modules.DesktopPet.AI.Models;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.AI.Views;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI;

/// <summary>
/// AI 模块
/// </summary>
public class AIModule : IModule
{
    private readonly IEventBus _eventBus;
    private readonly IConfiguration _config;
    private readonly IRepository<ChatHistory> _chatRepository;
    private readonly IRepository<UserAway> _userAwayRepo;
    private readonly IRepository<DailyReport> _dailyReportRepo;
    private readonly IRepository<AppUsage> _appUsageRepo;

    private ChatWindow? _chatWindow;
    private DailyReportWindow? _reportWindow;
    private PromptDebugWindow? _promptDebugWindow;

    public string Name => "AI";
    public string Description => "AI 智能模块";
    public Version Version => new(1, 0, 0);

    public IAIService? AIService { get; private set; }
    public ChatService ChatService { get; }
    public DailyReportService? DailyReportService { get; private set; }
    public ReminderService? ReminderService { get; private set; }
    public BehaviorTracker? BehaviorTracker { get; private set; }
    public ProactiveDialogueService? ProactiveDialogueService { get; set; }
    public ContextRetrievalService? ContextRetrievalService { get; set; }
    public IRepository<AppUsage> AppUsageRepo => _appUsageRepo;
    public PromptTemplateService? PromptTemplateService { get; set; }

    public AIModule(
        IEventBus eventBus,
        IConfiguration config,
        IRepository<ChatHistory> chatRepository,
        IRepository<UserAway> userAwayRepo,
        IRepository<DailyReport> dailyReportRepo,
        IRepository<AppUsage> appUsageRepo,
        ChatService chatService)
    {
        _eventBus = eventBus;
        _config = config;
        _chatRepository = chatRepository;
        _userAwayRepo = userAwayRepo;
        _dailyReportRepo = dailyReportRepo;
        _appUsageRepo = appUsageRepo;
        ChatService = chatService;
    }

    public void Initialize()
    {
        var apiKey = _config.Get<string>("AI.ApiKey", "");
        var baseUrl = _config.Get<string>("AI.BaseUrl");
        var model = _config.Get<string>("AI.Model", "mimo-v2.5");

        AIService = new MiMoAIService(apiKey, baseUrl, model, PromptTemplateService);

        var manicTime = new ManicTimeReportReader();
        DailyReportService = new DailyReportService(manicTime, _userAwayRepo, _dailyReportRepo, AIService, PromptTemplateService);

        ReminderService = new ReminderService(_eventBus);
        var reminderConfig = _config.Get<ReminderConfig>("Reminder");
        if (reminderConfig != null)
            ReminderService.UpdateConfig(reminderConfig);
        BehaviorTracker = new BehaviorTracker();

        SubscribeMonitorEvents();
        ReminderService.Start();
    }

    public void Shutdown()
    {
        ReminderService?.Stop();
        _chatWindow?.Close();
        _reportWindow?.Close();
        _promptDebugWindow?.Close();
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

    public void ShowPromptDebugWindow()
    {
        if (_promptDebugWindow == null && PromptTemplateService != null)
        {
            _promptDebugWindow = new PromptDebugWindow(PromptTemplateService);
            _promptDebugWindow.Closed += (s, e) => _promptDebugWindow = null;
        }
        _promptDebugWindow?.Show();
        _promptDebugWindow?.Activate();
    }

    private void SubscribeMonitorEvents()
    {
        _eventBus.Subscribe<AppChangedEvent>(e => BehaviorTracker?.RecordAppSwitch(e.AppName));
        _eventBus.Subscribe<KeyEvent>(e => BehaviorTracker?.RecordKeyPress());
        _eventBus.Subscribe<MouseEvent>(e => BehaviorTracker?.RecordMouseClick());
    }
}
