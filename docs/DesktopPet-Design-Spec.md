# 桌面宠物监控软件 - 详细设计文档

## 1. 项目概述

### 1.1 项目名称
**DesktopPet** - 智能桌面宠物监控助手

### 1.2 项目目标
开发一款集电脑使用监控、智能提醒、情绪感知、AI对话于一体的桌面宠物软件，帮助用户：
- 实时监控电脑使用情况
- 智能提醒用户合理分配时间
- 通过情绪感知主动互动
- 生成每日使用报告
- 提供AI对话能力

### 1.3 技术栈
- **开发语言**: C# 12
- **UI框架**: WPF (.NET 8)
- **IDE**: JetBrains Rider
- **数据库**: SQLite
- **AI服务**: Claude API / GPT API
- **语音识别**: Whisper (本地)
- **语音合成**: 第三方TTS

---

## 2. 功能需求

### 2.1 核心功能

#### 2.1.1 实时监控
- **应用监控**: 记录前台应用名称、使用时长
- **网站监控**: 记录浏览器访问的网站URL、停留时长
- **键鼠监控**: 记录键盘按键频率、鼠标移动/点击
- **离开检测**: 检测用户离开电脑的时间

#### 2.1.2 桌面宠物
- **外观**: 像素风格 / 抽象意识体（可切换）
- **显示模式**: 
  - 始终在最前面
  - 仅桌面显示
- **行为**: 
  - 待机动画
  - 互动动画
  - 情绪动画

#### 2.1.3 智能提醒
- **娱乐超时提醒**: 
  - 检测游戏/短视频使用时长
  - 超过阈值时桌宠"挡住"屏幕
  - 弹出对话框 + 声音提醒
- **离开提醒**: 
  - 记录离开时长
  - 回来时询问去向

#### 2.1.4 情绪感知
- **行为模式分析**: 
  - 应用切换频率
  - 键盘输入速度
  - 鼠标移动轨迹
  - 使用时间段
- **键鼠行为分析**: 
  - 按键力度（速度）
  - 点击频率
  - 移动速度
- **主动互动**: 
  - 根据情绪状态主动发起对话
  - 敏感度可调（关闭/低/中/标准）
  - 5-10秒无响应自动消失

#### 2.1.5 日报总结
- **应用使用统计**: 各应用使用时长排名
- **网站浏览记录**: 访问网站、各多久
- **工作效率分析**: 工作时间 vs 娱乐时间占比
- **离开记录**: 什么时候离开、离开多久、去干什么
- **AI总结**: 自然语言总结 + 改进建议
- **成就/里程碑**: 今天完成了什么

#### 2.1.6 AI对话
- **接入服务**: Claude API / GPT API
- **对话能力**: 
  - 日常聊天
  - 任务管理
  - 数据查询
  - 建议生成

#### 2.1.7 语音交互
- **语音识别**: Whisper本地模型（base版 ~140MB）
- **语音合成**: 第三方TTS
- **交互方式**: 
  - 麦克风输入
  - 文字输入
  - 语音输出

### 2.2 桌宠角色系统

| 角色 | 性格特点 | 触发场景 |
|------|----------|----------|
| 可爱软萌型 | 撒娇、卖萌、偶尔耍小脾气 | 日常互动 |
| 傲娇毒舌型 | 嘴上嫌弃但其实关心 | 娱乐超时 |
| 温柔治愈型 | 安静陪伴、轻声细语 | 压力大时 |
| 活泼开朗型 | 爱说话、精力充沛 | 无聊时 |
| Ordis型智能管家 | 忠诚、偶尔吐槽、话痨 | 任务提醒 |

### 2.3 扩展功能（预留接口）

#### 2.3.1 成就系统
- 完成目标解锁成就
- 获得奖励
- 成就展示

#### 2.3.2 小游戏
- 猜拳
- 问答
- 其他小游戏

#### 2.3.3 皮肤系统
- 换装
- 换背景
- 自定义外观

---

## 3. 技术架构

### 3.1 架构图

```
┌─────────────────────────────────────────────────────────────┐
│                    DesktopPet.Application                    │
│                        (WPF 主程序)                          │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐         │
│  │  桌宠模块    │  │  监控模块    │  │  AI模块     │         │
│  │  PetModule  │  │ MonitorModule│  │  AIModule   │         │
│  └─────────────┘  └─────────────┘  └─────────────┘         │
│         ↓                ↓                ↓                 │
│  ┌─────────────────────────────────────────────────────┐   │
│  │              Core 核心框架                            │   │
│  │  - 事件总线 (EventBus)                               │   │
│  │  - 依赖注入 (DI Container)                           │   │
│  │  - 配置管理 (Configuration)                          │   │
│  │  - 数据访问 (Data Access)                            │   │
│  └─────────────────────────────────────────────────────┘   │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐         │
│  │  成就模块    │  │  游戏模块    │  │  皮肤模块    │         │
│  │ Achievement │  │  GameModule │  │  SkinModule │         │
│  │  (预留)     │  │  (预留)     │  │  (预留)     │         │
│  └─────────────┘  └─────────────┘  └─────────────┘         │
└─────────────────────────────────────────────────────────────┘
         ↓                ↓                ↓
┌─────────────────────────────────────────────────────────────┐
│                    外部服务/数据                              │
│  - SQLite数据库  - Claude API  - Whisper  - 系统API         │
└─────────────────────────────────────────────────────────────┘
```

### 3.2 项目结构

```
DesktopPet/
├── src/
│   ├── DesktopPet.Application/          # WPF主程序
│   │   ├── Views/                       # 视图
│   │   ├── ViewModels/                  # 视图模型
│   │   ├── Converters/                  # 值转换器
│   │   ├── Resources/                   # 资源文件
│   │   └── App.xaml.cs                  # 入口
│   │
│   ├── DesktopPet.Core/                 # 核心框架
│   │   ├── Events/                      # 事件总线
│   │   ├── DI/                          # 依赖注入
│   │   ├── Configuration/               # 配置管理
│   │   ├── Data/                        # 数据访问
│   │   └── Logging/                     # 日志
│   │
│   ├── DesktopPet.Modules/
│   │   ├── DesktopPet.Pet/              # 桌宠模块
│   │   │   ├── Models/                  # 模型
│   │   │   ├── Services/                # 服务
│   │   │   ├── ViewModels/              # 视图模型
│   │   │   └── Views/                   # 视图
│   │   │
│   │   ├── DesktopPet.Monitor/          # 监控模块
│   │   │   ├── Models/                  # 模型
│   │   │   ├── Services/                # 服务
│   │   │   └── Monitors/                # 监视器
│   │   │
│   │   ├── DesktopPet.AI/               # AI模块
│   │   │   ├── Models/                  # 模型
│   │   │   ├── Services/                # 服务
│   │   │   └── Providers/               # AI提供商
│   │   │
│   │   ├── DesktopPet.Achievement/      # 成就模块（预留）
│   │   ├── DesktopPet.Game/             # 游戏模块（预留）
│   │   └── DesktopPet.Skin/             # 皮肤模块（预留）
│   │
│   └── DesktopPet.Shared/               # 共享模型/接口
│       ├── Models/                      # 共享模型
│       ├── Interfaces/                  # 接口定义
│       ├── Enums/                       # 枚举
│       └── Constants/                   # 常量
│
├── tests/
│   ├── DesktopPet.Core.Tests/
│   ├── DesktopPet.Pet.Tests/
│   └── DesktopPet.Monitor.Tests/
│
├── docs/
│   └── specs/
│
├── tools/                               # 工具脚本
│   └── build.ps1                        # 构建脚本
│
├── DesktopPet.sln                       # 解决方案文件
└── README.md
```

### 3.3 核心接口设计

#### 3.3.1 事件总线

```csharp
// 事件接口
public interface IEvent { }

// 事件总线接口
public interface IEventBus
{
    void Publish<T>(T @event) where T : IEvent;
    void Subscribe<T>(Action<T> handler) where T : IEvent;
    void Unsubscribe<T>(Action<T> handler) where T : IEvent;
}

// 示例事件
public record AppChangedEvent(string AppName, DateTime Timestamp) : IEvent;
public record UserLeftEvent(DateTime LeaveTime) : IEvent;
public record UserReturnedEvent(TimeSpan Duration) : IEvent;
public record EmotionDetectedEvent(EmotionType Emotion) : IEvent;
```

#### 3.3.2 依赖注入容器

```csharp
public interface IContainer
{
    void Register<TInterface, TImplementation>() 
        where TImplementation : TInterface;
    void RegisterSingleton<TInterface, TImplementation>() 
        where TImplementation : TInterface;
    T Resolve<T>();
    object Resolve(Type type);
}
```

#### 3.3.3 配置管理

```csharp
public interface IConfiguration
{
    T Get<T>(string key);
    void Set<T>(string key, T value);
    void Save();
    void Load();
}

// 配置模型
public class AppSettings
{
    public PetSettings Pet { get; set; }
    public MonitorSettings Monitor { get; set; }
    public AISettings AI { get; set; }
    public InteractionSettings Interaction { get; set; }
}
```

#### 3.3.4 模块接口

```csharp
public interface IModule
{
    string Name { get; }
    string Description { get; }
    Version Version { get; }
    
    void Initialize();
    void Shutdown();
    void Configure(IContainer container);
}
```

---

## 4. 模块详细设计

### 4.1 Core 核心框架

#### 4.1.1 事件总线实现

```csharp
public class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();
    private readonly object _lock = new();

    public void Publish<T>(T @event) where T : IEvent
    {
        lock (_lock)
        {
            if (_handlers.TryGetValue(typeof(T), out var handlers))
            {
                foreach (var handler in handlers.Cast<Action<T>>())
                {
                    handler(@event);
                }
            }
        }
    }

    public void Subscribe<T>(Action<T> handler) where T : IEvent
    {
        lock (_lock)
        {
            if (!_handlers.ContainsKey(typeof(T)))
            {
                _handlers[typeof(T)] = new List<Delegate>();
            }
            _handlers[typeof(T)].Add(handler);
        }
    }
}
```

#### 4.1.2 数据访问层

```csharp
public interface IRepository<T> where T : class
{
    Task<T> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);
}

// SQLite 实现
public class SQLiteRepository<T> : IRepository<T> where T : class
{
    private readonly DbContext _context;
    private readonly DbSet<T> _dbSet;
    
    // 实现方法...
}
```

### 4.2 Monitor 监控模块

#### 4.2.1 应用监控器

```csharp
public class AppMonitor : IDisposable
{
    private readonly IEventBus _eventBus;
    private Timer _timer;
    private string _lastApp;
    
    public void Start()
    {
        _timer = new Timer(CheckActiveApp, null, 0, 1000);
    }
    
    private void CheckActiveApp(object state)
    {
        var currentApp = GetActiveWindowTitle();
        if (currentApp != _lastApp)
        {
            _lastApp = currentApp;
            _eventBus.Publish(new AppChangedEvent(currentApp, DateTime.Now));
        }
    }
    
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    
    [DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
}
```

#### 4.2.2 键鼠监控器

```csharp
public class InputMonitor : IDisposable
{
    private readonly IEventBus _eventBus;
    private IntPtr _keyboardHookId;
    private IntPtr _mouseHookId;
    
    public void Start()
    {
        _keyboardHookId = SetKeyboardHook(KeyboardHookCallback);
        _mouseHookId = SetMouseHook(MouseHookCallback);
    }
    
    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var key = (Keys)Marshal.ReadInt32(lParam);
            _eventBus.Publish(new KeyEvent(key, DateTime.Now));
        }
        return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }
}
```

#### 4.2.3 离开检测器

```csharp
public class AwayDetector : IDisposable
{
    private readonly IEventBus _eventBus;
    private Timer _timer;
    private DateTime _lastActivityTime;
    private bool _isAway;
    
    public TimeSpan AwayThreshold { get; set; } = TimeSpan.FromMinutes(5);
    
    public void Start()
    {
        _timer = new Timer(CheckActivity, null, 0, 1000);
    }
    
    private void CheckActivity(object state)
    {
        var lastInput = GetLastInputTime();
        var idleTime = DateTime.Now - lastInput;
        
        if (idleTime > AwayThreshold && !_isAway)
        {
            _isAway = true;
            _eventBus.Publish(new UserLeftEvent(lastInput));
        }
        else if (idleTime < AwayThreshold && _isAway)
        {
            _isAway = false;
            _eventBus.Publish(new UserReturnedEvent(idleTime));
        }
    }
}
```

### 4.3 Pet 桌宠模块

#### 4.3.1 桌宠模型

```csharp
public class PetCharacter
{
    public string Id { get; set; }
    public string Name { get; set; }
    public PetPersonality Personality { get; set; }
    public EmotionState CurrentEmotion { get; set; }
    public List<PetAnimation> Animations { get; set; }
    public Dictionary<string, string> Dialogues { get; set; }
}

public enum PetPersonality
{
    Cute,           // 可爱软萌型
    Tsundere,       // 傲娇毒舌型
    Gentle,         // 温柔治愈型
    Lively,         // 活泼开朗型
    Ordis           // Ordis型智能管家
}

public enum EmotionState
{
    Idle,           // 待机
    Happy,          // 开心
    Sad,            // 难过
    Angry,          // 生气
    Surprised,      // 惊讶
    Thinking,       // 思考
    Sleeping        // 睡觉
}
```

#### 4.3.2 情绪分析器

```csharp
public class EmotionAnalyzer
{
    private readonly IEventBus _eventBus;
    private readonly UserBehaviorTracker _behaviorTracker;
    
    public EmotionType AnalyzeEmotion(UserBehavior behavior)
    {
        // 行为模式分析 (40%)
        var behaviorScore = AnalyzeBehaviorPattern(behavior);
        
        // 键鼠行为分析 (30%)
        var inputScore = AnalyzeInputBehavior(behavior);
        
        // 时间上下文 (20%)
        var timeScore = AnalyzeTimeContext(behavior);
        
        // 综合评分
        var totalScore = behaviorScore * 0.4 + inputScore * 0.3 + timeScore * 0.2;
        
        return ClassifyEmotion(totalScore);
    }
    
    private double AnalyzeBehaviorPattern(UserBehavior behavior)
    {
        // 分析应用切换频率
        var switchFrequency = behavior.AppSwitches / behavior.TotalTime;
        
        // 分析娱乐应用占比
        var entertainmentRatio = behavior.EntertainmentTime / behavior.TotalTime;
        
        // 返回评分
        return CalculateScore(switchFrequency, entertainmentRatio);
    }
}
```

#### 4.3.3 互动管理器

```csharp
public class InteractionManager
{
    private readonly IEventBus _eventBus;
    private readonly IConfiguration _config;
    private DateTime _lastInteractionTime;
    private int _sensitivity; // 0-100
    
    public void SetSensitivity(int level)
    {
        _sensitivity = Math.Clamp(level, 0, 100);
    }
    
    public bool ShouldInteract(EmotionType emotion, UserBehavior behavior)
    {
        // 检查冷却时间
        if (DateTime.Now - _lastInteractionTime < GetCooldown())
            return false;
        
        // 检查专注模式
        if (IsInFocusMode(behavior) && _config.Get<bool>("Interaction.AutoReduceOnFocus"))
            return false;
        
        // 检查概率
        var probability = CalculateProbability(emotion, _sensitivity);
        return Random.Shared.NextDouble() < probability;
    }
    
    private TimeSpan GetCooldown()
    {
        return _sensitivity switch
        {
            0 => TimeSpan.MaxValue,  // 关闭
            < 30 => TimeSpan.FromMinutes(5),  // 低敏感
            < 70 => TimeSpan.FromMinutes(2),  // 中敏感
            _ => TimeSpan.FromMinutes(1)  // 标准
        };
    }
}
```

### 4.4 AI 模块

#### 4.4.1 AI服务接口

```csharp
public interface IAIService
{
    Task<string> ChatAsync(string message, List<ChatMessage> history = null);
    Task<string> GenerateDailyReportAsync(DailyReportData data);
    Task<string> AnalyzeBehaviorAsync(UserBehavior behavior);
}

public class ClaudeAIService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    
    public async Task<string> ChatAsync(string message, List<ChatMessage> history = null)
    {
        var request = new
        {
            model = "claude-3-sonnet-20240229",
            max_tokens = 1024,
            messages = BuildMessages(message, history)
        };
        
        var response = await _httpClient.PostAsJsonAsync(
            "https://api.anthropic.com/v1/messages", request);
        
        return await response.Content.ReadAsStringAsync();
    }
}
```

#### 4.4.2 语音识别服务

```csharp
public interface ISpeechRecognitionService
{
    Task<string> RecognizeAsync(byte[] audioData);
    Task StartListeningAsync();
    Task StopListeningAsync();
}

public class WhisperSpeechRecognition : ISpeechRecognitionService
{
    private readonly string _modelPath;
    
    public async Task<string> RecognizeAsync(byte[] audioData)
    {
        // 使用Whisper进行语音识别
        // 返回识别结果
    }
}
```

---

## 5. 数据库设计

### 5.1 数据库表结构

#### 5.1.1 应用使用记录表

```sql
CREATE TABLE AppUsage (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AppName TEXT NOT NULL,
    AppPath TEXT,
    StartTime DATETIME NOT NULL,
    EndTime DATETIME,
    Duration INTEGER,  -- 秒
    Category TEXT,     -- 工作/娱乐/其他
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_app_usage_start_time ON AppUsage(StartTime);
CREATE INDEX idx_app_usage_app_name ON AppUsage(AppName);
```

#### 5.1.2 网站访问记录表

```sql
CREATE TABLE WebsiteVisit (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Url TEXT NOT NULL,
    Title TEXT,
    Browser TEXT,
    StartTime DATETIME NOT NULL,
    EndTime DATETIME,
    Duration INTEGER,
    Category TEXT,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_website_visit_start_time ON WebsiteVisit(StartTime);
```

#### 5.1.3 用户离开记录表

```sql
CREATE TABLE UserAway (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    LeaveTime DATETIME NOT NULL,
    ReturnTime DATETIME,
    Duration INTEGER,
    Reason TEXT,       -- 用户输入的原因
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);
```

#### 5.1.4 情绪记录表

```sql
CREATE TABLE EmotionLog (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    EmotionType TEXT NOT NULL,
    Confidence REAL,
    BehaviorData TEXT,  -- JSON格式的行为数据
    Timestamp DATETIME NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_emotion_log_timestamp ON EmotionLog(Timestamp);
```

#### 5.1.5 日报表

```sql
CREATE TABLE DailyReport (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ReportDate DATE NOT NULL UNIQUE,
    TotalScreenTime INTEGER,
    WorkTime INTEGER,
    EntertainmentTime INTEGER,
    BreakTime INTEGER,
    TopApps TEXT,       -- JSON格式
    TopWebsites TEXT,   -- JSON格式
    AISummary TEXT,
    Achievements TEXT,  -- JSON格式
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_daily_report_date ON DailyReport(ReportDate);
```

#### 5.1.6 成就表（预留）

```sql
CREATE TABLE Achievement (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AchievementId TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    Description TEXT,
    UnlockedAt DATETIME,
    Progress REAL DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);
```

#### 5.1.7 对话历史表

```sql
CREATE TABLE ChatHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Role TEXT NOT NULL,     -- user/assistant
    Content TEXT NOT NULL,
    Timestamp DATETIME NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_chat_history_timestamp ON ChatHistory(Timestamp);
```

### 5.2 数据库访问层

```csharp
public class DatabaseContext : DbContext
{
    public DbSet<AppUsage> AppUsages { get; set; }
    public DbSet<WebsiteVisit> WebsiteVisits { get; set; }
    public DbSet<UserAway> UserAways { get; set; }
    public DbSet<EmotionLog> EmotionLogs { get; set; }
    public DbSet<DailyReport> DailyReports { get; set; }
    public DbSet<Achievement> Achievements { get; set; }
    public DbSet<ChatHistory> ChatHistories { get; set; }
    
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=DesktopPet.db");
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 配置实体关系
        modelBuilder.Entity<AppUsage>()
            .HasIndex(a => a.StartTime);
        
        modelBuilder.Entity<DailyReport>()
            .HasIndex(d => d.ReportDate)
            .IsUnique();
    }
}
```

---

## 6. UI 设计

### 6.1 主窗口布局

```xml
<Window x:Class="DesktopPet.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="DesktopPet" 
        Height="600" Width="800"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent">
    
    <Grid>
        <!-- 桌宠区域 -->
        <Canvas x:Name="PetCanvas" 
                HorizontalAlignment="Left" 
                VerticalAlignment="Bottom"
                Width="200" Height="200">
            <!-- 桌宠动画 -->
        </Canvas>
        
        <!-- 对话气泡 -->
        <Border x:Name="ChatBubble"
                Visibility="Collapsed"
                CornerRadius="10"
                Background="White"
                Padding="10"
                MaxWidth="300">
            <TextBlock x:Name="ChatText"
                       TextWrapping="Wrap"/>
        </Border>
        
        <!-- 输入框 -->
        <Grid x:Name="InputArea"
              Visibility="Collapsed"
              VerticalAlignment="Bottom">
            <TextBox x:Name="InputBox"/>
            <Button Content="发送" Click="Send_Click"/>
        </Grid>
    </Grid>
</Window>
```

### 6.2 设置窗口

```xml
<Window x:Class="DesktopPet.SettingsWindow"
        Title="设置" Height="500" Width="400">
    
    <TabControl>
        <!-- 基本设置 -->
        <TabItem Header="基本">
            <StackPanel>
                <CheckBox Content="开机自启动"/>
                <CheckBox Content="始终在最前面"/>
                <ComboBox Header="桌宠角色"/>
            </StackPanel>
        </TabItem>
        
        <!-- 监控设置 -->
        <TabItem Header="监控">
            <StackPanel>
                <CheckBox Content="监控应用使用"/>
                <CheckBox Content="监控网站访问"/>
                <Slider Header="娱乐超时提醒(分钟)" 
                        Minimum="10" Maximum="120"/>
            </StackPanel>
        </TabItem>
        
        <!-- AI设置 -->
        <TabItem Header="AI">
            <StackPanel>
                <TextBox Header="API Key"/>
                <ComboBox Header="AI模型"/>
                <Slider Header="互动敏感度" 
                        Minimum="0" Maximum="100"/>
            </StackPanel>
        </TabItem>
    </TabControl>
</Window>
```

### 6.3 日报窗口

```xml
<Window x:Class="DesktopPet.DailyReportWindow"
        Title="每日报告" Height="600" Width="800">
    
    <Grid>
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="200"/>
            <ColumnDefinition Width="*"/>
        </Grid.ColumnDefinitions>
        
        <!-- 侧边栏 -->
        <ListBox x:Name="ReportList" 
                 Grid.Column="0"/>
        
        <!-- 内容区 -->
        <TabControl Grid.Column="1">
            <TabItem Header="概览">
                <!-- 饼图、柱状图 -->
            </TabItem>
            <TabItem Header="时间线">
                <!-- 可视化时间线 -->
            </TabItem>
            <TabItem Header="详情">
                <!-- 详细数据表格 -->
            </TabItem>
            <TabItem Header="AI总结">
                <!-- AI生成的总结 -->
            </TabItem>
        </TabControl>
    </Grid>
</Window>
```

---

## 7. 配置文件设计

### 7.1 应用配置

```json
{
  "App": {
    "Name": "DesktopPet",
    "Version": "1.0.0",
    "AutoStart": true,
    "Language": "zh-CN"
  },
  "Pet": {
    "DefaultCharacter": "Cute",
    "DisplayMode": "TopMost",
    "Opacity": 0.9,
    "Size": 1.0,
    "Position": {
      "X": -1,
      "Y": -1
    }
  },
  "Monitor": {
    "Enabled": true,
    "AppMonitoring": true,
    "WebsiteMonitoring": true,
    "InputMonitoring": true,
    "AwayDetection": {
      "Enabled": true,
      "ThresholdMinutes": 5
    },
    "Entertainment": {
      "Apps": ["game", "video", "social"],
      "Websites": ["youtube", "bilibili", "tiktok"],
      "ReminderMinutes": 30
    }
  },
  "Interaction": {
    "Sensitivity": 50,
    "CooldownSeconds": 120,
    "AutoHideSeconds": 8,
    "AutoReduceOnFocus": true,
    "QuietHours": []
  },
  "AI": {
    "Provider": "Claude",
    "ApiKey": "",
    "Model": "claude-3-sonnet-20240229",
    "MaxTokens": 1024
  },
  "Voice": {
    "RecognitionEnabled": false,
    "SynthesisEnabled": true,
    "WhisperModel": "base",
    "TTSVoice": "default"
  }
}
```

---

## 8. 开发计划

### 8.1 第一阶段：核心框架（2周）

| 任务 | 时间 | 说明 |
|------|------|------|
| 搭建项目结构 | 2天 | 创建解决方案、项目结构 |
| 实现Core框架 | 3天 | 事件总线、DI、配置管理 |
| 实现数据访问层 | 2天 | SQLite、Entity Framework |
| 实现基础监控 | 3天 | 应用监控、离开检测 |

### 8.2 第二阶段：桌宠基础（2周）

| 任务 | 时间 | 说明 |
|------|------|------|
| 桌宠渲染引擎 | 3天 | WPF动画、透明窗口 |
| 角色系统 | 2天 | 多角色切换 |
| 基础互动 | 2天 | 点击、拖拽、对话框 |
| 情绪系统 | 3天 | 情绪分析、动画切换 |

### 8.3 第三阶段：智能功能（2周）

| 任务 | 时间 | 说明 |
|------|------|------|
| AI对话集成 | 3天 | Claude API集成 |
| 日报生成 | 3天 | 数据统计、AI总结 |
| 智能提醒 | 2天 | 娱乐超时提醒 |
| 情绪感知 | 2天 | 行为分析、主动互动 |

### 8.4 第四阶段：语音交互（1周）

| 任务 | 时间 | 说明 |
|------|------|------|
| Whisper集成 | 2天 | 本地语音识别 |
| TTS集成 | 2天 | 语音合成 |
| 语音对话 | 1天 | 语音交互流程 |

### 8.5 第五阶段：完善优化（1周）

| 任务 | 时间 | 说明 |
|------|------|------|
| UI美化 | 2天 | 动画、主题 |
| 性能优化 | 2天 | 内存、CPU优化 |
| 测试修复 | 1天 | Bug修复 |

**总计：约8周**

---

## 9. 技术难点与解决方案

### 9.1 系统监控

**难点**：Windows API调用、全局钩子

**解决方案**：
- 使用P/Invoke调用Windows API
- 使用`SetWindowsHookEx`设置全局钩子
- 参考开源项目：[ManicTime](https://github.com/nicknijenhuis/ManicTime)

### 9.2 桌宠渲染

**难点**：透明窗口、动画流畅度

**解决方案**：
- 使用WPF的`AllowsTransparency="True"`
- 使用`DoubleAnimation`实现流畅动画
- 使用`Canvas`进行精确定位

### 9.3 情绪分析

**难点**：准确率、实时性

**解决方案**：
- 使用简单规则+统计方法
- 多维度综合评分
- 允许用户反馈修正

### 9.4 AI集成

**难点**：API调用、费用控制

**解决方案**：
- 实现请求缓存
- 限制调用频率
- 提供本地fallback

---

## 10. ManicTime 数据集成

### 10.1 数据位置

- **路径**: `C:\Users\{username}\AppData\Local\Finkit\ManicTime\`
- **格式**: SQLite数据库
- **主要文件**:
  - `ManicTimeCore.db` - 核心数据
  - `ManicTimeReports.db` - 报告数据

### 10.2 数据读取

```csharp
public class ManicTimeDataReader
{
    private readonly string _dbPath;
    
    public ManicTimeDataReader()
    {
        _dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Finkit", "ManicTime", "ManicTimeCore.db");
    }
    
    public async Task<List<AppUsage>> GetTodayUsageAsync()
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();
        
        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT * FROM AppUsage 
            WHERE date(StartTime) = date('now')
            ORDER BY StartTime";
        
        // 执行查询并返回结果
    }
}
```

---

## 11. 成就系统设计（预留）

### 11.1 成就类型

| 成就 | 条件 | 描述 |
|------|------|------|
| 早起的鸟儿 | 连续3天在8点前开始工作 | 勤奋的象征 |
| 专注大师 | 单次专注超过2小时 | 深度工作能力 |
| 时间管理达人 | 工作/娱乐比例达到8:2 | 自律的体现 |
| 夜猫子 | 连续3天在12点后还在用电脑 | 需要提醒休息 |
| 百宝箱 | 使用超过10个不同应用 | 工作多样性 |
| 社交达人 | 社交应用使用超过2小时 | 需要平衡 |

### 11.2 成就接口

```csharp
public interface IAchievementService
{
    Task<List<Achievement>> GetAllAchievementsAsync();
    Task<List<Achievement>> GetUnlockedAchievementsAsync();
    Task CheckAchievementsAsync(UserBehavior behavior);
    event EventHandler<Achievement> AchievementUnlocked;
}
```

---

## 12. 部署与发布

### 12.1 打包方式

- **单文件发布**: 使用.NET 8的单文件发布
- **安装程序**: 使用Inno Setup或NSIS
- **自动更新**: 使用Squirrel.Windows

### 12.2 系统要求

- **操作系统**: Windows 10/11 (64位)
- **运行时**: .NET 8.0 Runtime
- **内存**: 4GB RAM
- **磁盘**: 500MB可用空间
- **可选**: 麦克风（语音交互）

---

## 13. 附录

### 13.1 参考资源

- [WPF 官方文档](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/)
- [ManicTime](https://www.manictime.com/)
- [Whisper](https://github.com/openai/whisper)
- [Claude API](https://docs.anthropic.com/claude/reference)

### 13.2 开发工具

- **IDE**: JetBrains Rider
- **版本控制**: Git
- **数据库工具**: DB Browser for SQLite
- **API测试**: Postman

---

**文档版本**: 1.0  
**创建日期**: 2026-05-11  
**作者**: DesktopPet Team
