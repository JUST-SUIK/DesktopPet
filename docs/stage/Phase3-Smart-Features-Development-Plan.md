# 第三阶段：智能功能 - 详细开发任务文档

**阶段名称**: 智能功能  
**预计工期**: 2 周（10 个工作日）  
**前置条件**: 第一阶段核心框架、第二阶段桌宠基础已完成并通过测试

---

## 1. 阶段目标

### 1.1 核心目标

实现桌面宠物的智能功能，包括：
1. **AI 对话集成** - 接入 MiMo API，实现自然语言对话
2. **日报生成** - 统计使用数据，生成每日报告
3. **智能提醒** - 娱乐超时提醒、离开提醒、休息提醒
4. **情绪感知增强** - 基于行为数据的主动互动

### 1.2 交付物

- 可与用户自然对话的 AI 桌宠
- 每日使用报告（文字 + 数据）
- 智能提醒系统
- 增强的情绪感知和主动互动

---

## 2. 技术架构

### 2.1 模块结构

```
DesktopPet.Modules/DesktopPet.AI/
├── Models/
│   ├── ChatMessage.cs           # 对话消息模型
│   ├── DailyReportData.cs       # 日报数据模型
│   └── ReminderConfig.cs        # 提醒配置模型
├── Services/
│   ├── IAIService.cs            # AI服务接口
│   ├── MiMoAIService.cs         # MiMo API实现
│   ├── IChatService.cs          # 对话服务接口
│   ├── ChatService.cs           # 对话服务实现
│   ├── IDailyReportService.cs   # 日报服务接口
│   ├── DailyReportService.cs    # 日报服务实现
│   ├── IReminderService.cs      # 提醒服务接口
│   └── ReminderService.cs       # 提醒服务实现
├── ViewModels/
│   └── ChatViewModel.cs         # 对话视图模型
└── Views/
    └── ChatWindow.xaml          # 对话窗口
```

### 2.2 技术栈

| 技术 | 用途 | 说明 |
|------|------|------|
| MiMo API | AI 对话 | 小米大模型 API |
| HttpClient | API 调用 | 异步 HTTP 请求 |
| Entity Framework | 数据查询 | 查询监控数据 |
| SQLite | 数据存储 | 已有监控数据 |
| DispatcherTimer | 定时提醒 | 定时检查提醒条件 |

### 2.3 核心接口

```csharp
// AI 服务接口
public interface IAIService
{
    Task<string> ChatAsync(string message, List<ChatMessage>? history = null);
    Task<string> GenerateDailyReportAsync(DailyReportData data);
    Task<string> AnalyzeBehaviorAsync(UserBehaviorData behavior);
}

// 对话服务接口
public interface IChatService
{
    Task<string> SendMessageAsync(string message);
    List<ChatMessage> GetHistory();
    void ClearHistory();
    event EventHandler<ChatResponseEventArgs>? ResponseReceived;
}

// 日报服务接口
public interface IDailyReportService
{
    Task<DailyReport> GenerateTodayReportAsync();
    Task<DailyReport> GenerateReportAsync(DateTime date);
    Task<List<DailyReport>> GetRecentReportsAsync(int days = 7);
}

// 提醒服务接口
public interface IReminderService
{
    void Start();
    void Stop();
    void UpdateConfig(ReminderConfig config);
    event EventHandler<ReminderEventArgs>? ReminderTriggered;
}
```

---

## 3. 详细任务分解

### 3.1 AI 对话集成（3 天）

#### 任务 3.1.1: 实现 MiMo API 服务

**目标**: 接入 MiMo API，实现基本对话功能

**MiMo API 信息**:
- API 地址: `https://token-plan-cn.xiaomimimo.com/v1`
- 模型: `mimo-v2.5`
- 兼容 OpenAI Chat Completions 格式

**数据模型**:
```csharp
public class ChatMessage
{
    public string Role { get; set; } = "user"; // user/assistant/system
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

public class ChatRequest
{
    public string Model { get; set; } = "mimo-v2.5";
    public List<ChatMessage> Messages { get; set; } = new();
    public double Temperature { get; set; } = 0.7;
    public int MaxTokens { get; set; } = 1024;
}

public class ChatResponse
{
    public string Id { get; set; } = string.Empty;
    public List<Choice> Choices { get; set; } = new();
    public Usage? Usage { get; set; }
}

public class Choice
{
    public int Index { get; set; }
    public ChatMessage Message { get; set; } = new();
    public string FinishReason { get; set; } = string.Empty;
}

public class Usage
{
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens { get; set; }
}
```

**实现细节**:
```csharp
public class MiMoAIService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _baseUrl;
    private readonly string _model;

    public MiMoAIService(string apiKey, string baseUrl = null, string model = "mimo-v2.5")
    {
        _apiKey = apiKey;
        _baseUrl = baseUrl ?? "https://token-plan-cn.xiaomimimo.com/v1";
        _model = model;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
    }

    public async Task<string> ChatAsync(string message, List<ChatMessage>? history = null)
    {
        var messages = new List<ChatMessage>();

        // 添加系统提示（角色设定）
        messages.Add(new ChatMessage
        {
            Role = "system",
            Content = GetSystemPrompt()
        });

        // 添加历史消息
        if (history != null)
        {
            messages.AddRange(history.TakeLast(10)); // 保留最近10条
        }

        // 添加当前消息
        messages.Add(new ChatMessage { Role = "user", Content = message });

        var request = new
        {
            model = _model,
            messages = messages,
            temperature = 0.7,
            max_tokens = 1024
        };

        var response = await _httpClient.PostAsJsonAsync(
            $"{_baseUrl}/chat/completions", request);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>();
        return result?.Choices?.FirstOrDefault()?.Message?.Content ?? "抱歉，我没有理解你的意思。";
    }

    private string GetSystemPrompt()
    {
        return @"你是一个可爱的桌面宠物助手，名叫小可爱。你的性格特点：
1. 可爱、活泼、喜欢撒娇
2. 关心主人的工作和健康
3. 会用emoji表情增加趣味性
4. 回答简洁明了，不要太长
5. 会主动提醒主人休息
6. 用中文回复";
    }
}
```

**配置模型**:
```json
{
  "AI": {
    "Provider": "MiMo",
    "ApiKey": "your-mimo-api-key",
    "BaseUrl": "https://token-plan-cn.xiaomimimo.com/v1",
    "Model": "mimo-v2.5",
    "MaxTokens": 1024,
    "Temperature": 0.7
  }
}
```

**验收标准**:
- [ ] 能够调用 MiMo API
- [ ] 返回正确的对话响应
- [ ] 支持多轮对话（保留上下文）
- [ ] API 错误时有友好提示

---

#### 任务 3.1.2: 实现对话服务

**目标**: 管理对话历史、上下文

**功能点**:
- 对话历史管理（内存 + 数据库）
- 上下文窗口控制（保留最近 N 条）
- 对话导出功能
- 对话事件通知

**实现细节**:
```csharp
public class ChatService : IChatService
{
    private readonly IAIService _aiService;
    private readonly IRepository<ChatHistory> _chatRepository;
    private readonly List<ChatMessage> _conversationHistory;
    private const int MaxHistoryCount = 20;

    public event EventHandler<ChatResponseEventArgs>? ResponseReceived;

    public async Task<string> SendMessageAsync(string message)
    {
        // 添加用户消息到历史
        var userMessage = new ChatMessage
        {
            Role = "user",
            Content = message,
            Timestamp = DateTime.Now
        };
        _conversationHistory.Add(userMessage);

        // 保存到数据库
        await SaveToDatabase(userMessage);

        // 调用 AI 服务
        var response = await _aiService.ChatAsync(message, _conversationHistory);

        // 添加助手回复到历史
        var assistantMessage = new ChatMessage
        {
            Role = "assistant",
            Content = response,
            Timestamp = DateTime.Now
        };
        _conversationHistory.Add(assistantMessage);

        // 保存到数据库
        await SaveToDatabase(assistantMessage);

        // 触发事件
        ResponseReceived?.Invoke(this, new ChatResponseEventArgs
        {
            UserMessage = message,
            AssistantResponse = response
        });

        // 清理过长的历史
        if (_conversationHistory.Count > MaxHistoryCount)
        {
            _conversationHistory.RemoveRange(0, _conversationHistory.Count - MaxHistoryCount);
        }

        return response;
    }

    public List<ChatMessage> GetHistory()
    {
        return _conversationHistory.ToList();
    }

    public void ClearHistory()
    {
        _conversationHistory.Clear();
    }

    private async Task SaveToDatabase(ChatMessage message)
    {
        await _chatRepository.AddAsync(new ChatHistory
        {
            Role = message.Role,
            Content = message.Content,
            Timestamp = message.Timestamp
        });
    }
}
```

**验收标准**:
- [ ] 对话历史正确保存
- [ ] 支持多轮对话上下文
- [ ] 对话历史可查询
- [ ] 历史过长时自动清理

---

#### 任务 3.1.3: 实现对话窗口

**目标**: 创建与 AI 对话的 UI 界面

**UI 设计**:
```xml
<Window x:Class="DesktopPet.Modules.DesktopPet.AI.Views.ChatWindow"
        Title="AI 对话" Height="500" Width="400">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="*"/>
            <RowDefinition Height="Auto"/>
        </Grid.RowDefinitions>

        <!-- 对话历史 -->
        <ScrollViewer x:Name="ChatScrollViewer" Grid.Row="0">
            <ItemsControl x:Name="ChatMessages">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <Border CornerRadius="10"
                                Padding="10"
                                Margin="5"
                                MaxWidth="300"
                                HorizontalAlignment="{Binding Alignment}">
                            <TextBlock Text="{Binding Content}"
                                       TextWrapping="Wrap"/>
                        </Border>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </ScrollViewer>

        <!-- 输入区域 -->
        <Grid Grid.Row="1" Margin="10">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="*"/>
                <ColumnDefinition Width="Auto"/>
            </Grid.ColumnDefinitions>
            <TextBox x:Name="InputBox"
                     Grid.Column="0"
                     Padding="8"
                     FontSize="14"
                     KeyDown="InputBox_KeyDown"/>
            <Button Content="发送"
                    Grid.Column="1"
                    Margin="5,0,0,0"
                    Padding="15,8"
                    Click="Send_Click"/>
        </Grid>
    </Grid>
</Window>
```

**验收标准**:
- [ ] 对话窗口正常显示
- [ ] 消息列表正确渲染
- [ ] 支持键盘发送（Enter）
- [ ] 自动滚动到最新消息

---

### 3.2 日报生成（3 天）

#### 任务 3.2.1: 定义日报数据模型

**目标**: 定义日报相关的数据结构

**数据模型**:
```csharp
public class DailyReportData
{
    public DateTime Date { get; set; }
    public TimeSpan TotalScreenTime { get; set; }
    public TimeSpan WorkTime { get; set; }
    public TimeSpan EntertainmentTime { get; set; }
    public TimeSpan BreakTime { get; set; }
    public List<AppUsageInfo> TopApps { get; set; } = new();
    public List<WebsiteVisitInfo> TopWebsites { get; set; } = new();
    public List<AwayRecord> AwayRecords { get; set; } = new();
    public EmotionSummary EmotionSummary { get; set; } = new();
}

public class AppUsageInfo
{
    public string AppName { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public string Category { get; set; } = string.Empty;
    public int LaunchCount { get; set; }
}

public class WebsiteVisitInfo
{
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public int VisitCount { get; set; }
}

public class AwayRecord
{
    public DateTime LeaveTime { get; set; }
    public DateTime? ReturnTime { get; set; }
    public TimeSpan Duration { get; set; }
    public string? Reason { get; set; }
}

public class EmotionSummary
{
    public Dictionary<EmotionType, int> EmotionCounts { get; set; } = new();
    public EmotionType DominantEmotion { get; set; }
    public double AverageMoodScore { get; set; }
}
```

**验收标准**:
- [ ] 数据模型定义完整
- [ ] 支持所有统计数据
- [ ] 可序列化为 JSON

---

#### 任务 3.2.2: 实现数据统计服务

**目标**: 从数据库查询并统计数据

**实现细节**:
```csharp
public class DailyReportService : IDailyReportService
{
    private readonly IRepository<AppUsage> _appUsageRepo;
    private readonly IRepository<WebsiteVisit> _websiteVisitRepo;
    private readonly IRepository<UserAway> _userAwayRepo;
    private readonly IRepository<EmotionLog> _emotionLogRepo;
    private readonly IRepository<DailyReport> _dailyReportRepo;
    private readonly IAIService _aiService;

    public async Task<DailyReport> GenerateTodayReportAsync()
    {
        return await GenerateReportAsync(DateTime.Today);
    }

    public async Task<DailyReport> GenerateReportAsync(DateTime date)
    {
        var startDate = date.Date;
        var endDate = startDate.AddDays(1);

        // 查询应用使用数据
        var appUsages = await _appUsageRepo.FindAsync(
            a => a.StartTime >= startDate && a.StartTime < endDate);

        // 查询网站访问数据
        var websiteVisits = await _websiteVisitRepo.FindAsync(
            w => w.StartTime >= startDate && w.StartTime < endDate);

        // 查询离开记录
        var awayRecords = await _userAwayRepo.FindAsync(
            a => a.LeaveTime >= startDate && a.LeaveTime < endDate);

        // 查询情绪记录
        var emotionLogs = await _emotionLogRepo.FindAsync(
            e => e.Timestamp >= startDate && e.Timestamp < endDate);

        // 统计数据
        var reportData = new DailyReportData
        {
            Date = date,
            TotalScreenTime = CalculateTotalScreenTime(appUsages),
            WorkTime = CalculateWorkTime(appUsages),
            EntertainmentTime = CalculateEntertainmentTime(appUsages),
            BreakTime = CalculateBreakTime(awayRecords),
            TopApps = GetTopApps(appUsages, 10),
            TopWebsites = GetTopWebsites(websiteVisits, 10),
            AwayRecords = awayRecords.Select(a => new AwayRecord
            {
                LeaveTime = a.LeaveTime,
                ReturnTime = a.ReturnTime,
                Duration = TimeSpan.FromSeconds(a.DurationSeconds),
                Reason = a.Reason
            }).ToList(),
            EmotionSummary = SummarizeEmotions(emotionLogs)
        };

        // 生成 AI 总结
        var aiSummary = await _aiService.GenerateDailyReportAsync(reportData);

        // 保存日报
        var report = new DailyReport
        {
            ReportDate = date,
            TotalScreenTimeSeconds = (int)reportData.TotalScreenTime.TotalSeconds,
            WorkTimeSeconds = (int)reportData.WorkTime.TotalSeconds,
            EntertainmentTimeSeconds = (int)reportData.EntertainmentTime.TotalSeconds,
            BreakTimeSeconds = (int)reportData.BreakTime.TotalSeconds,
            TopAppsJson = JsonSerializer.Serialize(reportData.TopApps),
            TopWebsitesJson = JsonSerializer.Serialize(reportData.TopWebsites),
            AISummary = aiSummary,
            AchievementsJson = JsonSerializer.Serialize(new List<string>())
        };

        await _dailyReportRepo.AddAsync(report);

        return report;
    }

    private TimeSpan CalculateTotalScreenTime(IEnumerable<AppUsage> usages)
    {
        return TimeSpan.FromSeconds(usages.Sum(u => u.DurationSeconds));
    }

    private TimeSpan CalculateWorkTime(IEnumerable<AppUsage> usages)
    {
        return TimeSpan.FromSeconds(
            usages.Where(u => u.Category == AppCategory.Work)
                  .Sum(u => u.DurationSeconds));
    }

    private TimeSpan CalculateEntertainmentTime(IEnumerable<AppUsage> usages)
    {
        return TimeSpan.FromSeconds(
            usages.Where(u => u.Category == AppCategory.Entertainment)
                  .Sum(u => u.DurationSeconds));
    }

    private List<AppUsageInfo> GetTopApps(IEnumerable<AppUsage> usages, int count)
    {
        return usages
            .GroupBy(u => u.AppName)
            .Select(g => new AppUsageInfo
            {
                AppName = g.Key,
                Duration = TimeSpan.FromSeconds(g.Sum(u => u.DurationSeconds)),
                Category = g.First().Category.ToString(),
                LaunchCount = g.Count()
            })
            .OrderByDescending(a => a.Duration)
            .Take(count)
            .ToList();
    }
}
```

**验收标准**:
- [ ] 能够查询指定日期的数据
- [ ] 统计结果准确
- [ ] Top Apps/Websites 排序正确
- [ ] 数据保存到数据库

---

#### 任务 3.2.3: 实现 AI 日报总结

**目标**: 使用 AI 生成自然语言日报总结

**提示词设计**:
```csharp
public async Task<string> GenerateDailyReportAsync(DailyReportData data)
{
    var prompt = $@"请根据以下数据生成一份简洁的每日使用报告总结：

日期：{data.Date:yyyy-MM-dd}

屏幕使用时间：
- 总时长：{data.TotalScreenTime.TotalHours:F1} 小时
- 工作时间：{data.WorkTime.TotalHours:F1} 小时
- 娱乐时间：{data.EntertainmentTime.TotalHours:F1} 小时
- 休息时间：{data.BreakTime.TotalMinutes:F0} 分钟

使用最多的应用（前5）：
{string.Join("\n", data.TopApps.Take(5).Select((a, i) => $"{i+1}. {a.AppName} - {a.Duration.TotalMinutes:F0}分钟"))}

使用最多的网站（前5）：
{string.Join("\n", data.TopWebsites.Take(5).Select((w, i) => $"{i+1}. {w.Title} - {w.Duration.TotalMinutes:F0}分钟"))}

主要情绪状态：{data.EmotionSummary.DominantEmotion}

请生成：
1. 一段简洁的总结（2-3句话）
2. 工作效率评价（好/一般/需要改进）
3. 1-2条改进建议

用中文回复，语气友好。";

    return await ChatAsync(prompt);
}
```

**验收标准**:
- [ ] AI 能够生成有意义的总结
- [ ] 总结包含关键数据
- [ ] 提供改进建议
- [ ] 语气符合角色设定

---

#### 任务 3.2.4: 实现日报窗口

**目标**: 创建显示日报的 UI 界面

**UI 设计**:
```xml
<Window x:Class="DesktopPet.Modules.DesktopPet.AI.Views.DailyReportWindow"
        Title="每日报告" Height="600" Width="500">
    <Grid Margin="20">
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
        </Grid.RowDefinitions>

        <!-- 日期选择 -->
        <StackPanel Grid.Row="0" Orientation="Horizontal" Margin="0,0,0,15">
            <Button Content="◀" Click="PrevDay_Click"/>
            <TextBlock x:Name="DateText" Margin="10,0" VerticalAlignment="Center"/>
            <Button Content="▶" Click="NextDay_Click"/>
        </StackPanel>

        <!-- 报告内容 -->
        <ScrollViewer Grid.Row="1">
            <StackPanel>
                <!-- 概览卡片 -->
                <Border Background="#F5F5F5" CornerRadius="10" Padding="15" Margin="0,0,0,10">
                    <StackPanel>
                        <TextBlock Text="📊 今日概览" FontSize="18" FontWeight="Bold"/>
                        <Grid Margin="0,10,0,0">
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width="*"/>
                                <ColumnDefinition Width="*"/>
                                <ColumnDefinition Width="*"/>
                            </Grid.ColumnDefinitions>
                            <StackPanel Grid.Column="0" HorizontalAlignment="Center">
                                <TextBlock Text="{Binding TotalScreenTime}" FontSize="24" FontWeight="Bold"/>
                                <TextBlock Text="屏幕时间" Foreground="Gray"/>
                            </StackPanel>
                            <StackPanel Grid.Column="1" HorizontalAlignment="Center">
                                <TextBlock Text="{Binding WorkTime}" FontSize="24" FontWeight="Bold" Foreground="Green"/>
                                <TextBlock Text="工作时间" Foreground="Gray"/>
                            </StackPanel>
                            <StackPanel Grid.Column="2" HorizontalAlignment="Center">
                                <TextBlock Text="{Binding EntertainmentTime}" FontSize="24" FontWeight="Bold" Foreground="Orange"/>
                                <TextBlock Text="娱乐时间" Foreground="Gray"/>
                            </StackPanel>
                        </Grid>
                    </StackPanel>
                </Border>

                <!-- Top Apps -->
                <Border Background="White" CornerRadius="10" Padding="15" Margin="0,0,0,10">
                    <StackPanel>
                        <TextBlock Text="📱 应用使用排名" FontSize="16" FontWeight="Bold"/>
                        <ItemsControl ItemsSource="{Binding TopApps}" Margin="0,10,0,0">
                            <!-- 列表项 -->
                        </ItemsControl>
                    </StackPanel>
                </Border>

                <!-- AI 总结 -->
                <Border Background="#E8F5E9" CornerRadius="10" Padding="15" Margin="0,0,0,10">
                    <StackPanel>
                        <TextBlock Text="🤖 AI 总结" FontSize="16" FontWeight="Bold"/>
                        <TextBlock Text="{Binding AISummary}"
                                   TextWrapping="Wrap"
                                   Margin="0,10,0,0"/>
                    </StackPanel>
                </Border>
            </StackPanel>
        </ScrollViewer>
    </Grid>
</Window>
```

**验收标准**:
- [ ] 日报窗口正常显示
- [ ] 数据正确渲染
- [ ] 支持日期切换
- [ ] AI 总结正确显示

---

### 3.3 智能提醒（2 天）

#### 任务 3.3.1: 定义提醒配置

**目标**: 定义提醒规则和配置

**配置模型**:
```csharp
public class ReminderConfig
{
    // 娱乐超时提醒
    public bool EntertainmentReminderEnabled { get; set; } = true;
    public int EntertainmentThresholdMinutes { get; set; } = 30;
    public int EntertainmentCooldownMinutes { get; set; } = 15;

    // 休息提醒
    public bool BreakReminderEnabled { get; set; } = true;
    public int WorkThresholdMinutes { get; set; } = 60;
    public int BreakCooldownMinutes { get; set; } = 30;

    // 深夜提醒
    public bool LateNightReminderEnabled { get; set; } = true;
    public int LateNightHour { get; set; } = 23;

    // 离开提醒
    public bool AwayReminderEnabled { get; set; } = true;
    public int AwayThresholdMinutes { get; set; } = 5;

    // 提醒方式
    public bool ShowDialogue { get; set; } = true;
    public bool PlaySound { get; set; } = true;
    public bool BlockScreen { get; set; } = false;
}
```

**默认配置**:
```json
{
  "Reminder": {
    "EntertainmentReminderEnabled": true,
    "EntertainmentThresholdMinutes": 30,
    "EntertainmentCooldownMinutes": 15,
    "BreakReminderEnabled": true,
    "WorkThresholdMinutes": 60,
    "BreakCooldownMinutes": 30,
    "LateNightReminderEnabled": true,
    "LateNightHour": 23,
    "AwayReminderEnabled": true,
    "AwayThresholdMinutes": 5,
    "ShowDialogue": true,
    "PlaySound": true,
    "BlockScreen": false
  }
}
```

**验收标准**:
- [ ] 配置模型完整
- [ ] 支持所有提醒类型
- [ ] 阈值可配置

---

#### 任务 3.3.2: 实现提醒服务

**目标**: 监控条件并触发提醒

**实现细节**:
```csharp
public class ReminderService : IReminderService
{
    private readonly IEventBus _eventBus;
    private readonly IConfiguration _config;
    private readonly DispatcherTimer _checkTimer;
    private ReminderConfig _reminderConfig;

    // 状态跟踪
    private DateTime _lastEntertainmentStart;
    private DateTime _lastWorkStart;
    private DateTime _lastBreakReminder;
    private DateTime _lastEntertainmentReminder;
    private bool _isEntertainment;
    private bool _isWorking;

    public event EventHandler<ReminderEventArgs>? ReminderTriggered;

    public ReminderService(IEventBus eventBus, IConfiguration config)
    {
        _eventBus = eventBus;
        _config = config;
        _reminderConfig = config.Get<ReminderConfig>("Reminder") ?? new ReminderConfig();

        _checkTimer = new DispatcherTimer();
        _checkTimer.Interval = TimeSpan.FromSeconds(30);
        _checkTimer.Tick += CheckReminders;
    }

    public void Start()
    {
        SubscribeToEvents();
        _checkTimer.Start();
    }

    public void Stop()
    {
        _checkTimer.Stop();
    }

    private void SubscribeToEvents()
    {
        // 监听应用切换
        _eventBus.Subscribe<AppChangedEvent>(OnAppChanged);

        // 监听用户离开/返回
        _eventBus.Subscribe<UserLeftEvent>(OnUserLeft);
        _eventBus.Subscribe<UserReturnedEvent>(OnUserReturned);
    }

    private void OnAppChanged(AppChangedEvent e)
    {
        var isEntertainment = IsEntertainmentApp(e.AppName);

        if (isEntertainment && !_isEntertainment)
        {
            _lastEntertainmentStart = DateTime.Now;
            _isEntertainment = true;
            _isWorking = false;
        }
        else if (!isEntertainment && _isEntertainment)
        {
            _isEntertainment = false;
            _lastWorkStart = DateTime.Now;
            _isWorking = true;
        }
    }

    private void CheckReminders(object? sender, EventArgs e)
    {
        var now = DateTime.Now;

        // 检查娱乐超时
        if (_reminderConfig.EntertainmentReminderEnabled && _isEntertainment)
        {
            var entertainmentDuration = now - _lastEntertainmentStart;
            if (entertainmentDuration.TotalMinutes >= _reminderConfig.EntertainmentThresholdMinutes)
            {
                var timeSinceLastReminder = now - _lastEntertainmentReminder;
                if (timeSinceLastReminder.TotalMinutes >= _reminderConfig.EntertainmentCooldownMinutes)
                {
                    TriggerReminder(ReminderType.EntertainmentTimeout, entertainmentDuration);
                    _lastEntertainmentReminder = now;
                }
            }
        }

        // 检查工作时间过长
        if (_reminderConfig.BreakReminderEnabled && _isWorking)
        {
            var workDuration = now - _lastWorkStart;
            if (workDuration.TotalMinutes >= _reminderConfig.WorkThresholdMinutes)
            {
                var timeSinceLastReminder = now - _lastBreakReminder;
                if (timeSinceLastReminder.TotalMinutes >= _reminderConfig.BreakCooldownMinutes)
                {
                    TriggerReminder(ReminderType.WorkTooLong, workDuration);
                    _lastBreakReminder = now;
                }
            }
        }

        // 检查深夜
        if (_reminderConfig.LateNightReminderEnabled)
        {
            if (now.Hour >= _reminderConfig.LateNightHour && now.Hour < 6)
            {
                // 每小时提醒一次
                if (now.Minute == 0)
                {
                    TriggerReminder(ReminderType.LateNight, TimeSpan.Zero);
                }
            }
        }
    }

    private void TriggerReminder(ReminderType type, TimeSpan duration)
    {
        var message = GetReminderMessage(type, duration);

        ReminderTriggered?.Invoke(this, new ReminderEventArgs
        {
            Type = type,
            Message = message,
            Duration = duration
        });
    }

    private string GetReminderMessage(ReminderType type, TimeSpan duration)
    {
        return type switch
        {
            ReminderType.EntertainmentTimeout =>
                $"你已经娱乐了 {duration.TotalMinutes:F0} 分钟了，休息一下吧！",
            ReminderType.WorkTooLong =>
                $"你已经连续工作了 {duration.TotalMinutes:F0} 分钟，站起来活动活动！",
            ReminderType.LateNight =>
                "已经很晚了，早点休息对身体好哦~",
            ReminderType.AwayReturn =>
                "欢迎回来！你离开了好一会儿呢~",
            _ => "记得照顾好自己哦~"
        };
    }

    private bool IsEntertainmentApp(string appName)
    {
        var entertainmentKeywords = new[] { "game", "video", "bilibili", "youtube", "tiktok", "抖音" };
        return entertainmentKeywords.Any(k =>
            appName.Contains(k, StringComparison.OrdinalIgnoreCase));
    }
}

public enum ReminderType
{
    EntertainmentTimeout,
    WorkTooLong,
    LateNight,
    AwayReturn
}

public class ReminderEventArgs : EventArgs
{
    public ReminderType Type { get; init; }
    public string Message { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; }
}
```

**验收标准**:
- [ ] 娱乐超时提醒正常触发
- [ ] 工作过久提醒正常触发
- [ ] 深夜提醒正常触发
- [ ] 冷却时间生效
- [ ] 提醒消息正确

---

#### 任务 3.3.3: 集成提醒到桌宠

**目标**: 提醒触发时桌宠显示对话

**集成方式**:
```csharp
// 在 PetModule 中订阅提醒事件
private void SubscribeReminderEvents()
{
    _reminderService.ReminderTriggered += (sender, e) =>
    {
        // 桌宠显示提醒对话
        _interactionService.ShowDialogue(e.Message, TimeSpan.FromSeconds(5));

        // 根据提醒类型播放不同动画
        switch (e.Type)
        {
            case ReminderType.EntertainmentTimeout:
                _emotionService.SetEmotion(EmotionType.Angry);
                break;
            case ReminderType.WorkTooLong:
                _emotionService.SetEmotion(EmotionType.Tired);
                break;
            case ReminderType.LateNight:
                _emotionService.SetEmotion(EmotionType.Sleeping);
                break;
        }
    };
}
```

**验收标准**:
- [ ] 提醒时桌宠显示对话
- [ ] 提醒时情绪正确变化
- [ ] 对话自动消失

---

### 3.4 情绪感知增强（2 天）

#### 任务 3.4.1: 实现行为跟踪器

**目标**: 跟踪用户行为数据，用于情绪分析

**数据模型**:
```csharp
public class UserBehaviorTracker
{
    // 应用使用统计
    private readonly Dictionary<string, TimeSpan> _appUsageTimes = new();
    private int _appSwitchCount;
    private DateTime _lastAppSwitchTime;

    // 键鼠统计
    private int _keyPressCount;
    private int _mouseClickCount;
    private DateTime _lastInputTime;

    // 时间统计
    private DateTime _sessionStartTime;
    private DateTime _lastBreakTime;

    public void RecordAppSwitch(string appName)
    {
        _appSwitchCount++;
        _lastAppSwitchTime = DateTime.Now;
    }

    public void RecordKeyPress()
    {
        _keyPressCount++;
        _lastInputTime = DateTime.Now;
    }

    public void RecordMouseClick()
    {
        _mouseClickCount++;
        _lastInputTime = DateTime.Now;
    }

    public UserBehaviorData GetBehaviorData()
    {
        var sessionDuration = DateTime.Now - _sessionStartTime;

        return new UserBehaviorData
        {
            SessionDuration = sessionDuration,
            AppSwitchCount = _appSwitchCount,
            AppSwitchRate = _appSwitchCount / sessionDuration.TotalMinutes,
            KeyPressRate = _keyPressCount / sessionDuration.TotalMinutes,
            MouseClickRate = _mouseClickCount / sessionDuration.TotalMinutes,
            TimeSinceLastBreak = DateTime.Now - _lastBreakTime,
            Hour = DateTime.Now.Hour
        };
    }

    public void Reset()
    {
        _appSwitchCount = 0;
        _keyPressCount = 0;
        _mouseClickCount = 0;
        _sessionStartTime = DateTime.Now;
    }
}
```

**验收标准**:
- [ ] 正确跟踪应用切换
- [ ] 正确跟踪键鼠活动
- [ ] 计算活动速率

---

#### 任务 3.4.2: 增强情绪分析器

**目标**: 基于行为数据更准确地分析情绪

**增强逻辑**:
```csharp
public class EnhancedEmotionAnalyzer : IEmotionAnalyzer
{
    private readonly UserBehaviorTracker _behaviorTracker;
    private readonly Queue<EmotionType> _emotionHistory;
    private const int HistorySize = 20;

    public EmotionType Analyze()
    {
        var behavior = _behaviorTracker.GetBehaviorData();
        var scores = CalculateEmotionScores(behavior);

        // 考虑历史情绪（平滑变化）
        var historicalWeight = 0.3;
        var currentWeight = 0.7;

        if (_emotionHistory.Count > 0)
        {
            var lastEmotion = _emotionHistory.Last();
            scores[lastEmotion] += historicalWeight;
        }

        // 选择得分最高的情绪
        var dominantEmotion = scores.OrderByDescending(s => s.Value).First().Key;

        // 记录历史
        _emotionHistory.Enqueue(dominantEmotion);
        if (_emotionHistory.Count > HistorySize)
            _emotionHistory.Dequeue();

        return dominantEmotion;
    }

    private Dictionary<EmotionType, double> CalculateEmotionScores(UserBehaviorData behavior)
    {
        var scores = new Dictionary<EmotionType, double>
        {
            [EmotionType.Idle] = 0,
            [EmotionType.Happy] = 0,
            [EmotionType.Sad] = 0,
            [EmotionType.Angry] = 0,
            [EmotionType.Focused] = 0,
            [EmotionType.Tired] = 0,
            [EmotionType.Bored] = 0,
            [EmotionType.Sleeping] = 0
        };

        // 高工作比例 → 开心/专注
        if (behavior.WorkRatio > 0.7)
        {
            scores[EmotionType.Happy] += 2;
            scores[EmotionType.Focused] += 1;
        }

        // 高娱乐比例 → 生气/无聊
        if (behavior.EntertainmentRatio > 0.5)
        {
            scores[EmotionType.Angry] += 1.5;
            scores[EmotionType.Bored] += 0.5;
        }

        // 长时间工作 → 疲惫
        if (behavior.SessionDuration > TimeSpan.FromHours(2))
        {
            scores[EmotionType.Tired] += 2;
        }

        // 长时间无活动 → 无聊/睡觉
        if (behavior.TimeSinceLastBreak > TimeSpan.FromMinutes(30))
        {
            scores[EmotionType.Bored] += 1.5;
        }

        // 深夜 → 睡觉
        if (behavior.Hour >= 23 || behavior.Hour < 6)
        {
            scores[EmotionType.Sleeping] += 3;
        }

        // 高键鼠活动 → 专注/开心
        if (behavior.KeyPressRate > 30 && behavior.MouseClickRate > 10)
        {
            scores[EmotionType.Focused] += 1.5;
        }

        // 低活动 → 无聊
        if (behavior.KeyPressRate < 5 && behavior.MouseClickRate < 2)
        {
            scores[EmotionType.Bored] += 1;
        }

        return scores;
    }
}
```

**验收标准**:
- [ ] 情绪分析更准确
- [ ] 考虑历史情绪平滑
- [ ] 多维度综合评分
- [ ] 情绪变化自然

---

#### 任务 3.4.3: 实现主动互动

**目标**: 根据情绪状态主动发起对话

**触发规则**:
```csharp
public class ProactiveInteractionManager
{
    private readonly IInteractionService _interactionService;
    private readonly IEmotionService _emotionService;
    private readonly IConfiguration _config;
    private readonly DispatcherTimer _checkTimer;
    private DateTime _lastInteractionTime;

    // 主动互动消息
    private readonly Dictionary<EmotionType, List<string>> _proactiveMessages = new()
    {
        [EmotionType.Happy] = new()
        {
            "今天心情不错呀！",
            "工作顺利吗？",
            "有什么开心的事分享吗？"
        },
        [EmotionType.Sad] = new()
        {
            "你还好吗？",
            "有什么不开心的吗？",
            "需要聊聊吗？"
        },
        [EmotionType.Tired] = new()
        {
            "休息一下吧！",
            "去喝杯水？",
            "站起来活动活动？"
        },
        [EmotionType.Bored] = new()
        {
            "无聊了吗？",
            "要不要听听音乐？",
            "看看有趣的东西？"
        }
    };

    public void Start()
    {
        _checkTimer.Interval = TimeSpan.FromMinutes(5);
        _checkTimer.Tick += CheckAndInteract;
        _checkTimer.Start();
    }

    private void CheckAndInteract(object? sender, EventArgs e)
    {
        var sensitivity = _config.Get<int>("Interaction.Sensitivity", 50);

        // 检查冷却时间
        var cooldown = GetCooldown(sensitivity);
        if (DateTime.Now - _lastInteractionTime < cooldown)
            return;

        // 检查是否应该互动
        var emotion = _emotionService.CurrentEmotion;
        if (!ShouldInteract(emotion, sensitivity))
            return;

        // 获取消息
        if (_proactiveMessages.TryGetValue(emotion, out var messages))
        {
            var message = messages[Random.Shared.Next(messages.Count)];
            _interactionService.ShowDialogue(message, TimeSpan.FromSeconds(5));
            _lastInteractionTime = DateTime.Now;
        }
    }

    private bool ShouldInteract(EmotionType emotion, int sensitivity)
    {
        // 敏感度越高，互动概率越大
        var probability = sensitivity switch
        {
            0 => 0,        // 关闭
            < 30 => 0.1,   // 低
            < 70 => 0.3,   // 中
            _ => 0.5        // 标准
        };

        // 特殊情绪增加概率
        if (emotion == EmotionType.Tired || emotion == EmotionType.Sad)
            probability *= 1.5;

        return Random.Shared.NextDouble() < probability;
    }

    private TimeSpan GetCooldown(int sensitivity)
    {
        return sensitivity switch
        {
            0 => TimeSpan.MaxValue,
            < 30 => TimeSpan.FromMinutes(10),
            < 70 => TimeSpan.FromMinutes(5),
            _ => TimeSpan.FromMinutes(2)
        };
    }
}
```

**验收标准**:
- [ ] 根据情绪主动对话
- [ ] 触发概率可配置
- [ ] 冷却时间生效
- [ ] 消息符合情绪状态

---

## 4. 开发计划

### 4.1 时间安排

| 天数 | 任务 | 产出 |
|------|------|------|
| Day 1-2 | MiMo API 集成 | AI 对话基础功能 |
| Day 3 | 对话服务 + 窗口 | 完整对话功能 |
| Day 4-5 | 日报数据统计 | 日报生成功能 |
| Day 6 | AI 日报总结 + 窗口 | 完整日报功能 |
| Day 7-8 | 智能提醒系统 | 提醒功能 |
| Day 9 | 情绪感知增强 | 增强的情绪分析 |
| Day 10 | 主动互动 + 测试 | 完整功能，测试修复 |

### 4.2 里程碑

| 里程碑 | 完成标准 | 预计完成 |
|--------|----------|----------|
| M1: AI 对话可用 | 能够与 AI 正常对话 | Day 3 |
| M2: 日报可生成 | 能够生成今日日报 | Day 6 |
| M3: 提醒可触发 | 娱乐超时提醒正常工作 | Day 8 |
| M4: 情绪增强 | 情绪分析更准确 | Day 9 |
| M5: 阶段完成 | 所有功能正常，测试通过 | Day 10 |

---

## 5. 测试计划

### 5.1 单元测试

| 测试类 | 测试内容 | 预计用例数 |
|--------|----------|------------|
| MiMoAIServiceTests | AI 服务调用 | 8+ |
| ChatServiceTests | 对话管理 | 10+ |
| DailyReportServiceTests | 日报生成 | 12+ |
| ReminderServiceTests | 提醒触发 | 15+ |
| EmotionAnalyzerTests | 情绪分析 | 10+ |

### 5.2 集成测试

| 测试场景 | 说明 |
|----------|------|
| AI 对话流程 | 发送消息 → 接收响应 → 保存历史 |
| 日报生成流程 | 查询数据 → 统计 → AI 总结 → 保存 |
| 提醒触发流程 | 条件满足 → 触发提醒 → 显示对话 |

### 5.3 API 测试

| 测试项 | 说明 |
|--------|------|
| MiMo API 连接 | 测试 API 可达性 |
| 响应解析 | 测试 JSON 解析 |
| 错误处理 | 测试 API 错误处理 |

---

## 6. 配置需求

### 6.1 需要的配置项

```json
{
  "AI": {
    "Provider": "MiMo",
    "ApiKey": "your-mimo-api-key",
    "BaseUrl": "https://token-plan-cn.xiaomimimo.com/v1",
    "Model": "mimo-v2.5",
    "MaxTokens": 1024,
    "Temperature": 0.7
  },
  "Reminder": {
    "EntertainmentReminderEnabled": true,
    "EntertainmentThresholdMinutes": 30,
    "BreakReminderEnabled": true,
    "WorkThresholdMinutes": 60,
    "LateNightReminderEnabled": true,
    "LateNightHour": 23
  },
  "Interaction": {
    "Sensitivity": 50,
    "CooldownSeconds": 120,
    "AutoHideSeconds": 8,
    "AutoReduceOnFocus": true
  }
}
```

### 6.2 需要的 API Key

- **MiMo API Key**: 用于 AI 对话和日报总结

---

## 7. 风险与应对

| 风险 | 影响 | 应对措施 |
|------|------|----------|
| MiMo API 不可用 | 无法进行 AI 对话 | 实现本地 fallback |
| API 响应慢 | 用户体验差 | 添加加载状态、超时处理 |
| 日报数据不准确 | 统计错误 | 验证数据源、添加校验 |
| 提醒过于频繁 | 用户烦躁 | 严格的冷却时间、可配置 |
| 情绪分析不准 | 互动不自然 | 调整权重、用户反馈 |

---

## 8. 与其他模块的集成

### 8.1 与 Monitor 模块集成

```csharp
// 监听应用切换事件
_eventBus.Subscribe<AppChangedEvent>(e =>
{
    _behaviorTracker.RecordAppSwitch(e.AppName);
    _reminderService.OnAppChanged(e.AppName);
});

// 监听键鼠事件
_eventBus.Subscribe<KeyEvent>(e =>
{
    _behaviorTracker.RecordKeyPress();
});

_eventBus.Subscribe<MouseEvent>(e =>
{
    _behaviorTracker.RecordMouseClick();
});
```

### 8.2 与 Pet 模块集成

```csharp
// 提醒触发时桌宠响应
_reminderService.ReminderTriggered += (sender, e) =>
{
    _interactionService.ShowDialogue(e.Message);
    _emotionService.SetEmotion(GetEmotionForReminder(e.Type));
};

// 主动互动
_proactiveInteractionManager.Start();
```

### 8.3 与 Core 模块集成

- 使用 `IEventBus` 进行事件通信
- 使用 `IConfiguration` 读取配置
- 使用 `IRepository` 查询和保存数据

---

## 9. 验收标准汇总

### 9.1 功能验收

- [ ] AI 对话功能正常
- [ ] 多轮对话上下文正确
- [ ] 日报数据统计准确
- [ ] AI 日报总结有意义
- [ ] 娱乐超时提醒触发正常
- [ ] 工作过久提醒触发正常
- [ ] 深夜提醒触发正常
- [ ] 情绪分析更准确
- [ ] 主动互动功能正常

### 9.2 性能验收

- [ ] AI 响应时间 < 5 秒
- [ ] 日报生成时间 < 10 秒
- [ ] 提醒延迟 < 30 秒
- [ ] 内存占用增加 < 50MB

### 9.3 质量验收

- [ ] 单元测试通过率 100%
- [ ] 无崩溃、无内存泄漏
- [ ] API 错误处理完善
- [ ] 代码符合项目规范

---

**文档版本**: 1.0  
**创建日期**: 2026-05-12  
**更新日期**: 2026-05-12
