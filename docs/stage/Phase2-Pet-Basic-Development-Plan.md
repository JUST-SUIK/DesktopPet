# 第二阶段：桌宠基础 - 详细开发任务文档

**阶段名称**: 桌宠基础  
**预计工期**: 2 周（10 个工作日）  
**前置条件**: 第一阶段核心框架已完成并通过测试

---

## 1. 阶段目标

### 1.1 核心目标

实现桌面宠物的基础功能，包括：
1. **桌宠渲染引擎** - 透明窗口、动画系统、精灵渲染
2. **角色系统** - 多角色管理、角色切换、角色配置
3. **基础互动** - 点击、拖拽、对话气泡、右键菜单
4. **情绪系统** - 情绪分析、情绪动画、主动互动

### 1.2 交付物

- 可在桌面显示的桌宠窗口
- 至少 2 个可切换的桌宠角色
- 基础点击/拖拽互动功能
- 情绪状态显示和切换
- 对话气泡显示

---

## 2. 技术架构

### 2.1 模块结构

```
DesktopPet.Modules/DesktopPet.Pet/
├── Models/
│   ├── PetCharacter.cs          # 桌宠角色模型
│   ├── PetAnimation.cs          # 动画模型
│   ├── EmotionState.cs          # 情绪状态
│   └── DialogueLine.cs          # 对话台词
├── Services/
│   ├── PetRenderService.cs      # 渲染服务
│   ├── AnimationService.cs      # 动画服务
│   ├── EmotionService.cs        # 情绪服务
│   ├── InteractionService.cs    # 互动服务
│   └── CharacterManager.cs      # 角色管理
├── ViewModels/
│   └── PetViewModel.cs          # 桌宠视图模型
├── Views/
│   ├── PetWindow.xaml           # 桌宠窗口
│   ├── ChatBubble.xaml          # 对话气泡
│   └── ContextMenu.xaml         # 右键菜单
└── PetModule.cs                 # 模块入口
```

### 2.2 技术栈

| 技术 | 用途 | 说明 |
|------|------|------|
| WPF | UI 框架 | 透明窗口、动画支持 |
| Storyboard | 动画系统 | WPF 原生动画 |
| MVVM | 架构模式 | CommunityToolkit.Mvvm |
| Canvas | 渲染容器 | 精确定位桌宠 |
| DispatcherTimer | 定时器 | 情绪更新、动画帧 |

### 2.3 核心接口

```csharp
// 桌宠渲染服务
public interface IPetRenderService
{
    void RenderCharacter(PetCharacter character);
    void PlayAnimation(string animationName);
    void StopAnimation();
    void SetPosition(double x, double y);
    void SetScale(double scale);
    void SetOpacity(double opacity);
}

// 情绪服务
public interface IEmotionService
{
    EmotionState CurrentEmotion { get; }
    void UpdateEmotion(UserBehavior behavior);
    void SetEmotion(EmotionState emotion);
    event EventHandler<EmotionChangedEventArgs> EmotionChanged;
}

// 互动服务
public interface IInteractionService
{
    void OnClick(Point position);
    void OnDrag(Vector delta);
    void OnRightClick(Point position);
    void ShowDialogue(string text, TimeSpan duration);
    void HideDialogue();
}

// 角色管理器
public interface ICharacterManager
{
    PetCharacter CurrentCharacter { get; }
    IReadOnlyList<PetCharacter> AvailableCharacters { get; }
    void SwitchCharacter(string characterId);
    void LoadCharacter(string characterId);
}
```

---

## 3. 详细任务分解

### 3.1 桌宠渲染引擎（3 天）

#### 任务 3.1.1: 创建桌宠窗口

**目标**: 创建透明、无边框、可拖拽的桌宠窗口

**技术要点**:
- `WindowStyle="None"` - 无边框
- `AllowsTransparency="True"` - 透明支持
- `Background="Transparent"` - 透明背景
- `Topmost="True"` - 始终在最前（可选）
- `ShowInTaskbar="False"` - 不在任务栏显示

**实现细节**:
```xml
<Window x:Class="DesktopPet.Modules.DesktopPet.Pet.Views.PetWindow"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        Topmost="True"
        ShowInTaskbar="False"
        ResizeMode="NoResize">
    <Canvas x:Name="PetCanvas">
        <!-- 桌宠内容 -->
    </Canvas>
</Window>
```

**验收标准**:
- [ ] 窗口透明显示
- [ ] 窗口不显示在任务栏
- [ ] 窗口可拖拽移动
- [ ] 窗口可设置位置

---

#### 任务 3.1.2: 实现精灵渲染系统

**目标**: 实现基于 Canvas 的精灵渲染

**技术要点**:
- 使用 `Canvas` 作为渲染容器
- 使用 `Image` 控件显示精灵图
- 支持多图层叠加（身体、表情、特效）

**数据模型**:
```csharp
public class PetSprite
{
    public string Id { get; set; }
    public string Name { get; set; }
    public ImageSource Image { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public Point Offset { get; set; }
    public int ZIndex { get; set; }
}

public class PetAnimation
{
    public string Id { get; set; }
    public string Name { get; set; }
    public List<PetFrame> Frames { get; set; }
    public TimeSpan FrameDuration { get; set; }
    public bool IsLooping { get; set; }
}

public class PetFrame
{
    public string SpriteId { get; set; }
    public Point Position { get; set; }
    public double Rotation { get; set; }
    public double Scale { get; set; }
}
```

**验收标准**:
- [ ] 能够加载和显示精灵图
- [ ] 支持多图层渲染
- [ ] 支持位置、缩放、透明度设置

---

#### 任务 3.1.3: 实现动画系统

**目标**: 实现帧动画和属性动画

**技术要点**:
- 帧动画：切换不同的精灵图
- 属性动画：使用 `DoubleAnimation` 实现平滑过渡
- 动画状态机：管理动画播放、暂停、停止

**实现方式**:
```csharp
public class AnimationService : IAnimationService
{
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, PetAnimation> _animations;
    private PetAnimation? _currentAnimation;
    private int _currentFrame;

    public void PlayAnimation(string animationName)
    {
        if (_animations.TryGetValue(animationName, out var animation))
        {
            _currentAnimation = animation;
            _currentFrame = 0;
            _timer.Interval = animation.FrameDuration;
            _timer.Start();
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_currentAnimation == null) return;

        RenderFrame(_currentAnimation.Frames[_currentFrame]);
        _currentFrame++;

        if (_currentFrame >= _currentAnimation.Frames.Count)
        {
            if (_currentAnimation.IsLooping)
                _currentFrame = 0;
            else
                _timer.Stop();
        }
    }
}
```

**动画类型**:

| 动画名称 | 描述 | 触发条件 |
|----------|------|----------|
| Idle | 待机动画 | 默认状态 |
| Happy | 开心动画 | 情绪开心时 |
| Sad | 难过动画 | 情绪难过时 |
| Angry | 生气动画 | 情绪生气时 |
| Thinking | 思考动画 | 思考状态 |
| Sleeping | 睡觉动画 | 长时间无操作 |
| Wave | 挥手动画 | 点击时 |
| Dragged | 被拖拽动画 | 拖拽时 |

**验收标准**:
- [ ] 能够播放帧动画
- [ ] 动画可循环播放
- [ ] 动画可平滑切换
- [ ] 支持动画暂停和恢复

---

### 3.2 角色系统（2 天）

#### 任务 3.2.1: 定义角色模型

**目标**: 创建角色数据模型和配置

**数据模型**:
```csharp
public class PetCharacter
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public PetPersonality Personality { get; set; }
    public string AvatarPath { get; set; }
    public List<PetAnimation> Animations { get; set; }
    public Dictionary<EmotionState, List<string>> Dialogues { get; set; }
    public CharacterConfig Config { get; set; }
}

public class CharacterConfig
{
    public double Scale { get; set; } = 1.0;
    public int DefaultSize { get; set; } = 128;
    public EmotionSensitivity EmotionSensitivity { get; set; }
    public List<string> GreetingMessages { get; set; }
    public List<string> FarewellMessages { get; set; }
}

public enum PetPersonality
{
    Cute,       // 可爱软萌型
    Tsundere,   // 傲娇毒舌型
    Gentle,     // 温柔治愈型
    Lively,     // 活泼开朗型
    Ordis       // Ordis型智能管家
}
```

**角色配置文件 (JSON)**:
```json
{
  "characters": [
    {
      "id": "cute_cat",
      "name": "小可爱",
      "description": "一只可爱的小猫咪，喜欢撒娇卖萌",
      "personality": "Cute",
      "avatarPath": "Assets/Characters/CuteCat/avatar.png",
      "animationsPath": "Assets/Characters/CuteCat/animations/",
      "config": {
        "scale": 1.0,
        "defaultSize": 128,
        "emotionSensitivity": "Medium",
        "greetingMessages": ["喵~主人好！", "你来啦，好开心！"],
        "farewellMessages": ["主人要走了吗？呜呜...", "下次要来看我哦~"]
      },
      "dialogues": {
        "Idle": ["无聊中...", "主人在干嘛呢？", "摸摸我嘛~"],
        "Happy": ["好开心呀！", "嘿嘿~", "最喜欢主人了！"],
        "Sad": ["呜呜...", "主人不理我了...", "好难过..."],
        "Angry": ["哼！不理你了！", "主人大坏蛋！", "气死我了！"]
      }
    },
    {
      "id": "tsundere_bunny",
      "name": "傲娇兔",
      "description": "一只傲娇的小兔子，嘴上嫌弃但其实很关心你",
      "personality": "Tsundere",
      "avatarPath": "Assets/Characters/TsundereBunny/avatar.png",
      "animationsPath": "Assets/Characters/TsundereBunny/animations/",
      "config": {
        "scale": 1.0,
        "defaultSize": 128,
        "emotionSensitivity": "Low",
        "greetingMessages": ["哼，你来了？我才没有等你呢！", "...随便你来不来。"],
        "farewellMessages": ["走就走呗，谁稀罕！", "...记得回来。"]
      },
      "dialogues": {
        "Idle": ["才不是在等你呢！", "...哼。", "别误会，我只是无聊。"],
        "Happy": ["才、才没有很开心！", "...算了，今天心情不错。"],
        "Sad": ["才没有难过！", "...你管我。"],
        "Angry": ["哼！再也不理你了！", "大笨蛋！"]
      }
    }
  ]
}
```

**验收标准**:
- [ ] 角色模型定义完整
- [ ] 支持从 JSON 加载角色配置
- [ ] 支持多角色定义
- [ ] 对话台词按情绪分类

---

#### 任务 3.2.2: 实现角色管理器

**目标**: 管理角色的加载、切换、保存

**功能点**:
- 从配置文件加载角色列表
- 保存当前选择的角色
- 切换角色时更新渲染
- 角色状态持久化

**实现细节**:
```csharp
public class CharacterManager : ICharacterManager
{
    private readonly IConfiguration _config;
    private readonly IPetRenderService _renderService;
    private readonly Dictionary<string, PetCharacter> _characters;
    private PetCharacter _currentCharacter;

    public CharacterManager(IConfiguration config, IPetRenderService renderService)
    {
        _config = config;
        _renderService = renderService;
        _characters = new Dictionary<string, PetCharacter>();
    }

    public void LoadCharacters()
    {
        // 从 JSON 文件加载角色
        var charactersJson = File.ReadAllText("characters.json");
        var characters = JsonSerializer.Deserialize<List<PetCharacter>>(charactersJson);

        foreach (var character in characters)
        {
            _characters[character.Id] = character;
        }

        // 加载上次选择的角色
        var lastCharacterId = _config.Get<string>("Pet.DefaultCharacter", "cute_cat");
        if (_characters.TryGetValue(lastCharacterId, out var lastCharacter))
        {
            SwitchCharacter(lastCharacterId);
        }
    }

    public void SwitchCharacter(string characterId)
    {
        if (_characters.TryGetValue(characterId, out var character))
        {
            _currentCharacter = character;
            _renderService.RenderCharacter(character);
            _config.Set("Pet.DefaultCharacter", characterId);
            _config.Save();
        }
    }
}
```

**验收标准**:
- [ ] 能够加载角色配置
- [ ] 能够切换角色
- [ ] 切换角色后更新显示
- [ ] 角色选择持久化

---

### 3.3 基础互动（2 天）

#### 任务 3.3.1: 实现点击互动

**目标**: 响应用户的点击操作

**功能点**:
- 左键点击：播放互动动画 + 显示对话
- 双击：打开详细信息/设置
- 点击区域检测

**实现细节**:
```csharp
public class InteractionService : IInteractionService
{
    private readonly IEventBus _eventBus;
    private readonly IAnimationService _animationService;
    private readonly IEmotionService _emotionService;
    private DateTime _lastClickTime;
    private int _clickCount;

    public void OnClick(Point position)
    {
        var now = DateTime.Now;
        var timeSinceLastClick = now - _lastClickTime;

        if (timeSinceLastClick < TimeSpan.FromMilliseconds(300))
        {
            _clickCount++;
            if (_clickCount >= 2)
            {
                OnDoubleClick(position);
                _clickCount = 0;
            }
        }
        else
        {
            _clickCount = 1;
            OnSingleClick(position);
        }

        _lastClickTime = now;
    }

    private void OnSingleClick(Point position)
    {
        // 播放点击动画
        _animationService.PlayAnimation("Wave");

        // 获取当前情绪的对话
        var dialogue = GetRandomDialogue(_emotionService.CurrentEmotion);
        ShowDialogue(dialogue, TimeSpan.FromSeconds(3));

        // 发布点击事件
        _eventBus.Publish(new PetClickedEvent(position, DateTime.Now));
    }

    private void OnDoubleClick(Point position)
    {
        // 双击打开设置或详情
        _eventBus.Publish(new PetDoubleClickedEvent(position, DateTime.Now));
    }
}
```

**验收标准**:
- [ ] 单击触发互动动画
- [ ] 单击显示对话气泡
- [ ] 双击触发特殊操作
- [ ] 点击区域准确

---

#### 任务 3.3.2: 实现拖拽功能

**目标**: 支持拖拽移动桌宠

**功能点**:
- 鼠标左键按住拖拽
- 拖拽时播放特殊动画
- 释放时恢复待机
- 边界检测（不超出屏幕）

**实现细节**:
```csharp
// 在 PetWindow.xaml.cs 中
public partial class PetWindow : Window
{
    private bool _isDragging;
    private Point _dragStartPoint;

    private void PetCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDragging = true;
        _dragStartPoint = e.GetPosition(this);
        PetCanvas.CaptureMouse();

        // 播放被拖拽动画
        _animationService.PlayAnimation("Dragged");
    }

    private void PetCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            var currentPoint = e.GetPosition(this);
            var delta = currentPoint - _dragStartPoint;

            Left += delta.X;
            Top += delta.Y;

            // 边界检测
            var workArea = SystemParameters.WorkArea;
            Left = Math.Max(workArea.Left, Math.Min(Left, workArea.Right - Width));
            Top = Math.Max(workArea.Top, Math.Min(Top, workArea.Bottom - Height));
        }
    }

    private void PetCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        PetCanvas.ReleaseMouseCapture();

        // 恢复待机动画
        _animationService.PlayAnimation("Idle");
    }
}
```

**验收标准**:
- [ ] 可以拖拽移动桌宠
- [ ] 拖拽时有特殊动画
- [ ] 释放后恢复待机
- [ ] 不超出屏幕边界

---

#### 任务 3.3.3: 实现对话气泡

**目标**: 显示桌宠的对话内容

**UI 设计**:
```xml
<!-- ChatBubble.xaml -->
<UserControl x:Class="DesktopPet.Modules.DesktopPet.Pet.Views.ChatBubble">
    <Border CornerRadius="10"
            Background="White"
            BorderBrush="LightGray"
            BorderThickness="1"
            Padding="12"
            MaxWidth="250">
        <Border.Effect>
            <DropShadowEffect BlurRadius="8" ShadowDepth="2" Opacity="0.2"/>
        </Border.Effect>
        <StackPanel>
            <TextBlock x:Name="MessageText"
                       TextWrapping="Wrap"
                       FontSize="14"
                       Foreground="#333"/>
            <TextBlock x:Name="TimestampText"
                       FontSize="10"
                       Foreground="#999"
                       HorizontalAlignment="Right"
                       Margin="0,4,0,0"/>
        </StackPanel>
    </Border>
</UserControl>
```

**功能点**:
- 显示对话文本
- 自动换行
- 自动隐藏（可配置时间）
- 点击关闭
- 动画显示/隐藏

**验收标准**:
- [ ] 对话气泡正常显示
- [ ] 文本自动换行
- [ ] 支持自动隐藏
- [ ] 有显示/隐藏动画

---

#### 任务 3.3.4: 实现右键菜单

**目标**: 提供桌宠的右键菜单

**菜单项**:
```
├── 切换角色
│   ├── 小可爱
│   ├── 傲娇兔
│   └── ...
├── 情绪状态
│   ├── 当前：开心
│   └── 敏感度设置
├── 显示模式
│   ├── 始终在最前
│   └── 仅桌面显示
├── 静音/取消静音
├── 设置
└── 退出
```

**XAML 实现**:
```xml
<ContextMenu x:Name="PetContextMenu">
    <MenuItem Header="切换角色" ItemsSource="{Binding AvailableCharacters}">
        <MenuItem.ItemTemplate>
            <DataTemplate>
                <MenuItem Header="{Binding Name}"
                          Command="{Binding DataContext.SwitchCharacterCommand}"
                          CommandParameter="{Binding Id}"/>
            </DataTemplate>
        </MenuItem.ItemTemplate>
    </MenuItem>
    <Separator/>
    <MenuItem Header="情绪状态">
        <MenuItem Header="{Binding CurrentEmotion, StringFormat='当前：{0}'}"
                  IsEnabled="False"/>
        <MenuItem Header="敏感度设置" Command="OpenSensitivitySettingsCommand"/>
    </MenuItem>
    <Separator/>
    <MenuItem Header="显示模式">
        <MenuItem Header="始终在最前" IsCheckable="True"
                  IsChecked="{Binding IsTopMost}"/>
    </MenuItem>
    <Separator/>
    <MenuItem Header="静音" IsCheckable="True"
              IsChecked="{Binding IsMuted}"/>
    <MenuItem Header="设置" Command="OpenSettingsCommand"/>
    <Separator/>
    <MenuItem Header="退出" Command="ExitCommand"/>
</ContextMenu>
```

**验收标准**:
- [ ] 右键显示菜单
- [ ] 角色切换功能正常
- [ ] 显示模式切换正常
- [ ] 设置入口可用

---

### 3.4 情绪系统（3 天）

#### 任务 3.4.1: 定义情绪模型

**目标**: 定义情绪状态和相关数据模型

**情绪状态枚举**:
```csharp
public enum EmotionState
{
    Idle,       // 待机 - 默认状态
    Happy,      // 开心 - 工作效率高、获得成就
    Sad,        // 难过 - 长时间工作、疲劳
    Angry,      // 生气 - 娱乐超时、被打扰
    Surprised,  // 惊讶 - 突发事件
    Thinking,   // 思考 - 分析数据时
    Sleeping,   // 睡觉 - 长时间无操作
    Focused,    // 专注 - 长时间专注工作
    Tired,      // 疲惫 - 连续工作时间过长
    Bored       // 无聊 - 长时间无变化
}
```

**情绪阈值配置**:
```csharp
public class EmotionThresholds
{
    // 专注阈值
    public TimeSpan FocusThreshold { get; set; } = TimeSpan.FromMinutes(30);
    public double FocusAppSwitchRate { get; set; } = 2.0; // 每分钟切换次数

    // 疲惫阈值
    public TimeSpan TiredThreshold { get; set; } = TimeSpan.FromHours(2);
    public TimeSpan TiredBreakThreshold { get; set; } = TimeSpan.FromMinutes(15);

    // 无聊阈值
    public TimeSpan BoredThreshold { get; set; } = TimeSpan.FromMinutes(20);
    public double BoredActivityRate { get; set; } = 0.1; // 活动率

    // 开心阈值
    public double HappyWorkRatio { get; set; } = 0.7; // 工作占比

    // 生气阈值
    public TimeSpan AngryEntertainmentThreshold { get; set; } = TimeSpan.FromMinutes(60);
}
```

**验收标准**:
- [ ] 情绪状态定义完整
- [ ] 阈值可配置
- [ ] 支持扩展新情绪

---

#### 任务 3.4.2: 实现情绪分析器

**目标**: 根据用户行为分析情绪状态

**分析维度**:

| 维度 | 权重 | 数据来源 | 说明 |
|------|------|----------|------|
| 行为模式 | 40% | 应用切换、使用时长 | 分析工作/娱乐比例 |
| 键鼠行为 | 30% | 按键频率、点击频率 | 分析活跃度 |
| 时间上下文 | 20% | 时间段、连续工作时长 | 分析疲劳度 |
| 历史数据 | 10% | 过去的情绪记录 | 平滑情绪变化 |

**实现细节**:
```csharp
public class EmotionAnalyzer : IEmotionAnalyzer
{
    private readonly EmotionThresholds _thresholds;
    private readonly Queue<EmotionSnapshot> _history;
    private const int HistorySize = 10;

    public EmotionState Analyze(UserBehavior behavior)
    {
        // 计算各维度分数
        var behaviorScore = AnalyzeBehaviorPattern(behavior);
        var inputScore = AnalyzeInputBehavior(behavior);
        var timeScore = AnalyzeTimeContext(behavior);
        var historyScore = AnalyzeHistory();

        // 加权计算总分
        var totalScore = behaviorScore * 0.4
                       + inputScore * 0.3
                       + timeScore * 0.2
                       + historyScore * 0.1;

        // 根据分数确定情绪
        var emotion = ClassifyEmotion(totalScore, behavior);

        // 记录历史
        _history.Enqueue(new EmotionSnapshot(emotion, DateTime.Now));
        if (_history.Count > HistorySize)
            _history.Dequeue();

        return emotion;
    }

    private double AnalyzeBehaviorPattern(UserBehavior behavior)
    {
        // 工作比例越高，分数越高
        var workRatio = behavior.WorkTime.TotalSeconds / behavior.TotalTime.TotalSeconds;

        // 应用切换频率适中为好
        var switchRate = behavior.AppSwitches / behavior.TotalTime.TotalMinutes;
        var switchScore = 1.0 - Math.Abs(switchRate - 3.0) / 10.0;

        return (workRatio + switchScore) / 2.0;
    }

    private double AnalyzeInputBehavior(UserBehavior behavior)
    {
        // 适中的键鼠活动表示专注
        var keyRate = behavior.AverageKeyPressRate;
        var mouseRate = behavior.AverageMouseClickRate;

        // 太高可能是焦虑，太低可能是离开
        var keyScore = keyRate > 0.5 && keyRate < 5.0 ? 1.0 : 0.5;
        var mouseScore = mouseRate > 0.2 && mouseRate < 2.0 ? 1.0 : 0.5;

        return (keyScore + mouseScore) / 2.0;
    }

    private double AnalyzeTimeContext(UserBehavior behavior)
    {
        var hour = DateTime.Now.Hour;

        // 工作时间（9-18）得分高
        if (hour >= 9 && hour <= 18)
            return 0.8;

        // 晚上（18-23）得分中等
        if (hour >= 18 && hour <= 23)
            return 0.5;

        // 深夜/凌晨得分低
        return 0.2;
    }

    private EmotionState ClassifyEmotion(double score, UserBehavior behavior)
    {
        // 检查特殊条件
        if (behavior.TotalTime > _thresholds.TiredThreshold)
            return EmotionState.Tired;

        if (behavior.EntertainmentTime > _thresholds.AngryEntertainmentThreshold)
            return EmotionState.Angry;

        if (behavior.IdleTime > _thresholds.BoredThreshold)
            return EmotionState.Bored;

        if (behavior.TotalTime > _thresholds.FocusThreshold &&
            behavior.AppSwitchRate < _thresholds.FocusAppSwitchRate)
            return EmotionState.Focused;

        // 根据分数分类
        return score switch
        {
            > 0.8 => EmotionState.Happy,
            > 0.6 => EmotionState.Idle,
            > 0.4 => EmotionState.Thinking,
            > 0.2 => EmotionState.Sad,
            _ => EmotionState.Angry
        };
    }
}
```

**验收标准**:
- [ ] 能够分析用户行为
- [ ] 输出合理的情绪状态
- [ ] 支持历史平滑
- [ ] 阈值可配置

---

#### 任务 3.4.3: 实现情绪服务

**目标**: 管理情绪状态，触发动画切换

**功能点**:
- 定时更新情绪（每 30 秒）
- 情绪变化时触发动画
- 发布情绪变化事件
- 情绪状态持久化

**实现细节**:
```csharp
public class EmotionService : IEmotionService
{
    private readonly IEventBus _eventBus;
    private readonly IEmotionAnalyzer _analyzer;
    private readonly IAnimationService _animationService;
    private readonly DispatcherTimer _updateTimer;
    private EmotionState _currentEmotion;

    public EmotionState CurrentEmotion => _currentEmotion;

    public event EventHandler<EmotionChangedEventArgs>? EmotionChanged;

    public EmotionService(
        IEventBus eventBus,
        IEmotionAnalyzer analyzer,
        IAnimationService animationService)
    {
        _eventBus = eventBus;
        _analyzer = analyzer;
        _animationService = animationService;

        _updateTimer = new DispatcherTimer();
        _updateTimer.Interval = TimeSpan.FromSeconds(30);
        _updateTimer.Tick += OnUpdateTimerTick;
    }

    public void Start()
    {
        _updateTimer.Start();
    }

    public void Stop()
    {
        _updateTimer.Stop();
    }

    public void UpdateEmotion(UserBehavior behavior)
    {
        var newEmotion = _analyzer.Analyze(behavior);

        if (newEmotion != _currentEmotion)
        {
            var oldEmotion = _currentEmotion;
            _currentEmotion = newEmotion;

            // 切换动画
            _animationService.PlayAnimation(newEmotion.ToString());

            // 发布事件
            _eventBus.Publish(new EmotionDetectedEvent(
                (EmotionType)(int)newEmotion, 0.8));

            EmotionChanged?.Invoke(this, new EmotionChangedEventArgs(
                oldEmotion, newEmotion));
        }
    }

    public void SetEmotion(EmotionState emotion)
    {
        if (emotion != _currentEmotion)
        {
            var oldEmotion = _currentEmotion;
            _currentEmotion = emotion;
            _animationService.PlayAnimation(emotion.ToString());

            EmotionChanged?.Invoke(this, new EmotionChangedEventArgs(
                oldEmotion, emotion));
        }
    }

    private void OnUpdateTimerTick(object? sender, EventArgs e)
    {
        // 从行为跟踪器获取最新数据并分析
        // 这里需要与 Monitor 模块集成
    }
}
```

**验收标准**:
- [ ] 定时更新情绪
- [ ] 情绪变化触发动画
- [ ] 事件正确发布
- [ ] 可手动设置情绪

---

#### 任务 3.4.4: 实现主动互动

**目标**: 根据情绪状态主动发起对话

**互动触发条件**:
```csharp
public class InteractionTrigger
{
    public EmotionState Emotion { get; set; }
    public TimeSpan MinInterval { get; set; }
    public double Probability { get; set; }
    public List<string> Messages { get; set; }
}

// 配置示例
var triggers = new List<InteractionTrigger>
{
    new()
    {
        Emotion = EmotionState.Happy,
        MinInterval = TimeSpan.FromMinutes(5),
        Probability = 0.3,
        Messages = ["今天心情真好！", "工作顺利吗？"]
    },
    new()
    {
        Emotion = EmotionState.Sad,
        MinInterval = TimeSpan.FromMinutes(3),
        Probability = 0.5,
        Messages = ["你还好吗？", "需要休息一下吗？"]
    },
    new()
    {
        Emotion = EmotionState.Tired,
        MinInterval = TimeSpan.FromMinutes(2),
        Probability = 0.7,
        Messages = ["你已经工作很久了", "休息一下吧！"]
    }
};
```

**防打扰机制**:
- 专注模式：检测到专注时降低触发频率
- 冷却时间：每次互动后等待一段时间
- 时间段控制：可设置不打扰的时间段
- 应用白名单：特定应用中不触发

**验收标准**:
- [ ] 根据情绪主动对话
- [ ] 触发概率可配置
- [ ] 防打扰机制生效
- [ ] 不会过于频繁

---

## 4. 资源需求

### 4.1 精灵图资源

| 资源类型 | 数量 | 说明 |
|----------|------|------|
| 角色精灵图 | 每角色 8-10 张 | 不同状态的表情 |
| 动画帧 | 每动画 4-8 帧 | 帧动画序列 |
| UI 素材 | 若干 | 对话气泡、菜单图标 |

**临时方案**: 使用简单的几何图形（圆形、矩形）作为占位符，后续替换为实际精灵图。

### 4.2 配置文件

| 文件 | 说明 |
|------|------|
| characters.json | 角色配置 |
| animations.json | 动画配置 |
| emotions.json | 情绪阈值配置 |
| dialogues.json | 对话台词配置 |

---

## 5. 开发计划

### 5.1 时间安排

| 天数 | 任务 | 产出 |
|------|------|------|
| Day 1-2 | 桌宠窗口 + 精灵渲染 | 透明窗口，基础渲染 |
| Day 3 | 动画系统 | 帧动画播放 |
| Day 4-5 | 角色系统 | 角色加载、切换 |
| Day 6-7 | 点击/拖拽互动 | 基础互动功能 |
| Day 8-9 | 情绪系统 | 情绪分析、动画切换 |
| Day 10 | 主动互动 + 测试 | 完整功能，测试修复 |

### 5.2 里程碑

| 里程碑 | 完成标准 | 预计完成 |
|--------|----------|----------|
| M1: 桌宠可见 | 透明窗口显示简单图形 | Day 2 |
| M2: 动画可播 | 至少 1 个动画可播放 | Day 3 |
| M3: 角色可切 | 2 个角色可切换 | Day 5 |
| M4: 互动可用 | 点击、拖拽正常工作 | Day 7 |
| M5: 情绪可显 | 情绪状态可显示和切换 | Day 9 |
| M6: 阶段完成 | 所有功能正常，测试通过 | Day 10 |

---

## 6. 测试计划

### 6.1 单元测试

| 测试类 | 测试内容 | 预计用例数 |
|--------|----------|------------|
| EmotionAnalyzerTests | 情绪分析逻辑 | 15+ |
| CharacterManagerTests | 角色管理 | 10+ |
| InteractionServiceTests | 互动逻辑 | 10+ |
| AnimationServiceTests | 动画控制 | 8+ |

### 6.2 集成测试

| 测试场景 | 说明 |
|----------|------|
| 角色切换 | 切换角色后动画、对话更新 |
| 情绪联动 | 情绪变化触发正确动画 |
| 互动响应 | 点击、拖拽正确响应 |

### 6.3 UI 测试

| 测试项 | 说明 |
|--------|------|
| 窗口透明 | 透明背景正常显示 |
| 动画流畅 | 动画播放无卡顿 |
| 拖拽平滑 | 拖拽移动平滑 |
| 对话显示 | 对话气泡正常显示 |

---

## 7. 风险与应对

| 风险 | 影响 | 应对措施 |
|------|------|----------|
| 精灵图资源不足 | 无法展示完整效果 | 使用几何图形占位 |
| 动画卡顿 | 用户体验差 | 优化渲染，降低帧率 |
| 情绪分析不准 | 互动不自然 | 调整阈值，增加反馈 |
| 内存占用高 | 性能问题 | 资源懒加载，及时释放 |

---

## 8. 与其他模块的集成

### 8.1 与 Monitor 模块集成

```csharp
// 监听应用切换事件
_eventBus.Subscribe<AppChangedEvent>(e =>
{
    _behaviorTracker.RecordAppChange(e.AppName);
});

// 监听用户离开/返回
_eventBus.Subscribe<UserLeftEvent>(e =>
{
    _emotionService.SetEmotion(EmotionState.Sleeping);
});

_eventBus.Subscribe<UserReturnedEvent>(e =>
{
    _emotionService.SetEmotion(EmotionState.Happy);
    _interactionService.ShowDialogue("欢迎回来！", TimeSpan.FromSeconds(3));
});
```

### 8.2 与 Core 模块集成

- 使用 `IEventBus` 进行事件通信
- 使用 `IConfiguration` 读取配置
- 使用 `IRepository` 保存状态

---

## 9. 验收标准汇总

### 9.1 功能验收

- [ ] 桌宠窗口透明显示在桌面
- [ ] 桌宠可拖拽移动
- [ ] 至少 2 个角色可切换
- [ ] 点击触发互动动画和对话
- [ ] 情绪状态正确显示
- [ ] 情绪变化触发动画切换
- [ ] 主动对话功能正常

### 9.2 性能验收

- [ ] CPU 占用 < 5%
- [ ] 内存占用 < 100MB
- [ ] 动画帧率 >= 15 FPS
- [ ] 响应延迟 < 100ms

### 9.3 质量验收

- [ ] 单元测试通过率 100%
- [ ] 无崩溃、无内存泄漏
- [ ] 代码符合项目规范
- [ ] 文档完整

---

**文档版本**: 1.0  
**创建日期**: 2026-05-11  
**更新日期**: 2026-05-11
