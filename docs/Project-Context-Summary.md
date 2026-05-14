# DesktopPet 项目上下文总结

## 1. 项目概述

**项目名称**: DesktopPet - 智能桌面宠物监控助手

**项目目标**: 开发一款集电脑使用监控、智能提醒、情绪感知、AI对话于一体的桌面宠物软件

**开发日期**: 2026-05-11

---

## 2. 需求分析

### 2.1 核心功能需求

#### 实时监控
- 监控所有电脑操作（应用、网站、键鼠活跃度）
- 记录前台应用名称、使用时长
- 记录浏览器访问的网站URL、停留时长
- 记录键盘按键频率、鼠标移动/点击
- 检测用户离开电脑的时间

#### 桌面宠物
- 外观：像素风格 / 抽象意识体（可切换）
- 显示模式：始终在最前面 / 仅桌面显示
- 行为：待机动画、互动动画、情绪动画

#### 智能提醒
- 娱乐超时提醒：检测游戏/短视频使用时长，超过阈值时桌宠"挡住"屏幕 + 弹出对话框 + 声音提醒
- 离开提醒：记录离开时长，回来时询问去向

#### 情绪感知
- 行为模式分析（40%）：应用切换频率、键盘输入速度、鼠标移动轨迹、使用时间段
- 键鼠行为分析（30%）：按键力度、点击频率、移动速度
- 时间上下文（20%）：时间段、使用时长
- 主动互动：根据情绪状态主动发起对话，敏感度可调（关闭/低/中/标准），5-10秒无响应自动消失

#### 日报总结
- 应用使用统计：各应用使用时长排名
- 网站浏览记录：访问网站、各多久
- 工作效率分析：工作时间 vs 娱乐时间占比
- 离开记录：什么时候离开、离开多久、去干什么
- AI总结：自然语言总结 + 改进建议
- 成就/里程碑：今天完成了什么

#### AI对话
- 接入服务：Claude API / GPT API
- 对话能力：日常聊天、任务管理、数据查询、建议生成

#### 语音交互
- 语音识别：Whisper本地模型（base版 ~140MB）
- 语音合成：第三方TTS
- 交互方式：麦克风输入、文字输入、语音输出

### 2.2 桌宠角色系统

| 角色 | 性格特点 | 触发场景 |
|------|----------|----------|
| 可爱软萌型 | 撒娇、卖萌、偶尔耍小脾气 | 日常互动 |
| 傲娇毒舌型 | 嘴上嫌弃但其实关心 | 娱乐超时 |
| 温柔治愈型 | 安静陪伴、轻声细语 | 压力大时 |
| 活泼开朗型 | 爱说话、精力充沛 | 无聊时 |
| Ordis型智能管家 | 忠诚、偶尔吐槽、话痨 | 任务提醒 |

### 2.3 情绪交互敏感度设计

| 等级 | 触发概率 | 主动互动频率 | 适用场景 |
|------|----------|--------------|----------|
| 关闭 | 0% | 不主动互动 | 专注工作、会议 |
| 低敏感 | ~10% | 每小时1-2次 | 轻松工作 |
| 中敏感 | ~30% | 每小时3-5次 | 日常使用 |
| 标准 | ~50% | 每小时5-8次 | 休息/娱乐时 |

**防打扰机制**：
- 专注检测：检测到长时间专注同一应用时，自动降低触发概率
- 冷却时间：每次互动后，至少等待2-5分钟才能再次触发
- 时间段控制：可设置某些时间段不主动互动（如会议时间）
- 应用白名单：在特定应用中不触发（如全屏游戏、视频会议）

### 2.4 扩展功能（预留接口）

- 成就系统：完成目标解锁成就、获得奖励
- 小游戏：猜拳、问答等（先预留接口，后期实现）
- 皮肤系统：换装、换背景、自定义外观（先预留接口，后期实现）
- 多设备同步：后期如果要改造，使用的技术栈支持

---

## 3. 技术选型

### 3.1 开发语言和框架

**主选方案**: C# + WPF + .NET 8

**选择理由**:
1. Windows原生，与系统集成最好
2. WPF的UI框架非常强大，支持动画、透明、层叠等
3. 性能好，长期稳定
4. 微软官方支持，生态成熟
5. 作为Java开发者，C#学习成本最低

### 3.2 C# vs Java 对比

| 特性 | Java | C# |
|------|------|-----|
| 基本语法 | `public static void main(String[] args)` | `static void Main(string[] args)` |
| 属性 | getter/setter方法 | `{ get; set; }` 自动属性 |
| 字符串 | `String` | `string`（别名，本质一样） |
| 泛型 | `List<String>` | `List<string>` |
| Lambda | `(x) -> x + 1` | `(x) => x + 1` |
| 异步 | `CompletableFuture` | `async/await`（更简洁） |
| LINQ/Stream | `stream().filter().map()` | `.Where().Select()`（更简洁） |

**学习曲线**：
- 基础语法：80% 相似
- 面向对象：90% 相似
- 异步编程：60% 相似（async/await更简单）
- UI框架：40% 相似（WPF是新概念）
- LINQ：70% 相似（类似Stream）

**预计学习时间：1-2周即可上手开发**

### 3.3 其他技术组件

| 组件 | 技术选择 | 说明 |
|------|----------|------|
| 数据库 | SQLite | 本地存储，轻量级 |
| AI服务 | Claude API / GPT API | 接入现有AI服务 |
| 语音识别 | Whisper (本地) | OpenAI开源模型，base版~140MB |
| 语音合成 | 第三方TTS | 用户之后会使用第三方语音包 |
| ORM | Entity Framework Core | 数据访问层 |
| MVVM | CommunityToolkit.Mvvm | WPF MVVM框架 |

### 3.4 IDE选择

**主选方案**: JetBrains Rider

**选择理由**:
1. 用户已熟悉IntelliJet IDEA，学习成本极低
2. 有学生认证，可免费使用
3. 界面和快捷键与IDEA完全一样
4. WPF支持优秀，有可视化设计器
5. AI Assistant功能强大
6. 性能好，启动快

**配合使用**: Rider + Trae（AI辅助编码）

---

## 4. 架构设计

### 4.1 模块化架构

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

### 4.2 项目结构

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
│   │   ├── DesktopPet.Monitor/          # 监控模块
│   │   ├── DesktopPet.AI/               # AI模块
│   │   ├── DesktopPet.Achievement/      # 成就模块（预留）
│   │   ├── DesktopPet.Game/             # 游戏模块（预留）
│   │   └── DesktopPet.Skin/             # 皮肤模块（预留）
│   │
│   └── DesktopPet.Shared/               # 共享模型/接口
│       ├── Models/
│       ├── Interfaces/
│       ├── Enums/
│       └── Constants/
│
├── tests/
├── docs/
├── tools/
├── DesktopPet.sln
└── README.md
```

---

## 5. 核心接口设计

### 5.1 事件总线

```csharp
public interface IEvent { }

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

### 5.2 依赖注入容器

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

### 5.3 配置管理

```csharp
public interface IConfiguration
{
    T Get<T>(string key);
    void Set<T>(string key, T value);
    void Save();
    void Load();
}
```

### 5.4 模块接口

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

## 6. 数据库设计

### 6.1 数据库表

1. **AppUsage** - 应用使用记录
2. **WebsiteVisit** - 网站访问记录
3. **UserAway** - 用户离开记录
4. **EmotionLog** - 情绪记录
5. **DailyReport** - 日报表
6. **Achievement** - 成就表（预留）
7. **ChatHistory** - 对话历史

### 6.2 ManicTime数据集成

- **数据位置**: `C:\Users\{username}\AppData\Local\Finkit\ManicTime\`
- **格式**: SQLite数据库
- **主要文件**: `ManicTimeCore.db`, `ManicTimeReports.db`

---

## 7. 开发计划

### 第一阶段：核心框架（2周）
- 搭建项目结构
- 实现Core框架（事件总线、DI、配置管理）
- 实现数据访问层
- 实现基础监控（应用监控、离开检测）

### 第二阶段：桌宠基础（2周）
- 桌宠渲染引擎
- 角色系统
- 基础互动
- 情绪系统

### 第三阶段：智能功能（2周）
- AI对话集成
- 日报生成
- 智能提醒
- 情绪感知

### 第四阶段：语音交互（1周）
- Whisper集成
- TTS集成
- 语音对话

### 第五阶段：完善优化（1周）
- UI美化
- 性能优化
- 测试修复

**总计：约8周**

---

## 8. 技术难点与解决方案

### 8.1 系统监控
- **难点**: Windows API调用、全局钩子
- **解决方案**: 使用P/Invoke调用Windows API，使用`SetWindowsHookEx`设置全局钩子

### 8.2 桌宠渲染
- **难点**: 透明窗口、动画流畅度
- **解决方案**: 使用WPF的`AllowsTransparency="True"`，使用`DoubleAnimation`实现流畅动画

### 8.3 情绪分析
- **难点**: 准确率、实时性
- **解决方案**: 使用简单规则+统计方法，多维度综合评分

### 8.4 AI集成
- **难点**: API调用、费用控制
- **解决方案**: 实现请求缓存，限制调用频率，提供本地fallback

---

## 9. 声音实现方案

### 9.1 TTS方案对比

| 方案 | 原理 | 优点 | 缺点 |
|------|------|------|------|
| Windows系统TTS | 调用Windows自带的语音合成引擎 | 免费、离线可用、实现简单 | 声音机械、音色有限 |
| 云端AI TTS | 调用Azure/Google/ElevenLabs的语音API | 声音自然、可定制音色 | 需联网、有延迟、需付费 |
| 预录音频 | 提前录制好固定的提醒语句 | 无延迟、无成本 | 内容固定、不灵活 |

**推荐方案**: 日常提醒用Windows系统TTS，日报总结等复杂内容用云端AI TTS

### 9.2 语音识别方案

**推荐**: Whisper本地部署（OpenAI开源）
- 模型小（base版仅140MB），本地运行流畅
- 中文识别准确率不错
- 完全免费离线可用
- 对系统压力很小（CPU即可运行）

---

## 10. 用户偏好和约束

### 10.1 用户背景
- 学习Java的开发者
- 已熟悉IntelliJ IDEA
- 有JetBrains学生认证
- 本地安装有ManicTime

### 10.2 用户偏好
- 桌宠外观：像素风格或抽象意识体（像Warframe的Ordis）
- 提醒方式：桌宠"挡住"屏幕 + 弹出对话框 + 声音
- 情绪交互：敏感度可调，专注时可关闭
- 日报格式：全部（纯文字、图表、可视化时间线）
- 成就系统：可选，设置有意思的成就
- 小游戏：可选，先预留接口
- 皮肤系统：可选，先预留接口

### 10.3 技术约束
- 目标平台：仅Windows
- 数据存储：本地为主 + 云端备份（后期）
- AI服务：接入现有AI服务（Claude API / GPT API）
- 语音识别：本地Whisper模型
- 语音合成：第三方TTS（用户之后会使用第三方语音包）

---

## 11. 文件清单

### 11.1 设计文档
- `DesktopPet-Design-Spec.md` - 完整设计文档
- `architecture_proposals.md` - 架构方案对比
- `Project-Context-Summary.md` - 项目上下文总结（本文件）

### 11.2 工具脚本
- `tts_demo.py` - TTS语音演示脚本
- `explore_manictime.py` - ManicTime数据库探索脚本

---

## 12. 下一步行动

1. 在Rider中创建WPF项目
2. 按照开发计划逐步实现
3. 参考设计文档进行开发

---

**文档版本**: 1.0
**创建日期**: 2026-05-11
**更新日期**: 2026-05-11
