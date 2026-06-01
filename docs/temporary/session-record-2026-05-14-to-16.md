# Session Record — 2026-05-14 to 2026-05-16

## 会话概要

连续 3 天的一个长会话，涵盖：项目简历文案生成 → Ordis MiMo TTS 语音设计 → 完整实现计划 → Subagent-Driven 执行 10 个任务 → 启动脚本 → STT 三方案测试脚本。

---

## 1. 项目简历文案 (2026-05-14)

**用户请求:** 总结 DesktopPet 项目，生成符合简历格式的描述。

**完成内容:** 探索了 `/docs/` 下全部设计文档和 ADR，生成了 3 套简历文案选项（紧凑版/超浓缩版/架构侧重版），覆盖技术栈（C# 12 / WPF .NET 8 / SQLite / Claude API / Windows API）和核心功能模块。

**关键文件阅读:**
- `docs/DesktopPet-Design-Spec.md` — 13 章完整设计
- `docs/Project-Context-Summary.md` — 项目上下文
- `docs/result/Phase3-Development-Result.md` — AI/提醒/日报
- `docs/result/Phase4-Development-Result.md` — 语音/渲染/提醒增强

---

## 2. Ordis MiMo TTS 集成 — 设计与实现 (2026-05-14)

### 2.1 Brainstorming 阶段

**用户请求:** 将 MiMo-V2.5-TTS 接入 DesktopPet，为 Ordis 角色设计还原 Warframe 设定的音色。

**执行流程:**
1. 调用 `superpowers:brainstorming` 技能
2. 抓取 MiMo TTS API 文档 (`https://platform.xiaomimimo.com/static/docs/usage-guide/speech-synthesis-v2.5.md`)

**API 关键发现:**
- 端点: `POST https://api.xiaomimimo.com/v1/chat/completions`（与聊天 API 同一端点）
- 模型: `mimo-v2.5-tts-voicedesign`
- 认证: `api-key` header（非 Bearer）
- 输入格式: `role: user` = 音色描述 prompt, `role: assistant` = 待合成文本
- 输出: `audio: { format: "wav" }`, 返回 Base64 WAV
- 内置 8 音色（冰糖/茉莉/苏打/白桦/Mia/Chloe/Milo/Dean）
- 当前免费

**用户选择:** 模型 #2 (`mimo-v2.5-tts-voicedesign`)，通过文字描述设计 Ordis 音色。

### 2.2 Grill-Me 阶段

调用 `grill-me` 技能，搜索 Warframe Ordis 角色设定，经过 8 轮问答确定：

| # | 决策 | 结果 |
|---|------|------|
| 1 | 需要几种声线 | 三种都要 — Normal / Glitch / Vitruvian |
| 2 | 声线映射规则 | **随机触发故障** — Normal 下 5% 概率爆 Glitch，其余按场景选 |
| 3 | 三套音色 prompt | 用户确认了 Normal/Glitch/Vitruvian 三套中文 prompt |
| 4 | 接口设计 | 新建独立 `IMiMoTtsService`，不碰 `ITTSService` |
| 5 | Prompt 存储 | 独立 `voice-presets.json` 文件 |
| 6 | 降级策略 | 网络失败→降级到 Windows TTS；API 慢则等待；TtsEnabled=false 则全静音 |
| 7 | Ordis 外观 | SVG → XAML Path 转换，一次转换永久使用 |

### 2.3 设计 Spec

写入: `docs/superpowers/specs/2026-05-14-ordis-mimo-tts-design.md`

### 2.4 实现计划

调用 `superpowers:writing-plans` 技能。

写入: `docs/superpowers/plans/2026-05-14-ordis-mimo-tts-plan.md`

10 个任务:
1. OrdisVoiceMode 枚举
2. IMiMoTtsService 接口
3. MiMoTtsService 实现 + 测试
4. voice-presets.json 配置
5. VoiceConfig 扩展
6. VoiceInteractionService 核心集成
7. VoiceModule 注册
8. App.xaml.cs 提醒接线
9. WpfShapeRenderer Ordis 外观
10. 集成验证

### 2.5 Subagent-Driven 执行

调用 `superpowers:subagent-driven-development` 技能，逐个分发 implementer → spec reviewer → code quality reviewer。

**已完成的提交:**

| Commit | 描述 |
|--------|------|
| `a0ac2de` | feat: add OrdisVoiceMode enum (Normal/Glitch/Vitruvian) |
| `136999a` | feat: add IMiMoTtsService interface |
| `8172933` | feat: add MiMoTtsService with MiMo V2.5 TTS VoiceDesign API integration |
| `ddb794e` | feat: add voice-presets.json with three Ordis voice mode prompts |
| `e6da1fc` | feat: add MiMo TTS config fields to VoiceConfig and appsettings |
| `6b379dd` | feat: integrate MiMo TTS into VoiceInteractionService with fallback and random glitch trigger |
| `e9b3983` | feat: register MiMoTtsService in VoiceModule with config-driven initialization |
| `be3cc38` | feat: wire Ordis voice modes to reminder types (Glitch for overtime/entertainment, Vitruvian for lunch) |
| `24c05d6` | feat: add Ordis Cephalon geometric character visual with glow pulse, crack, and ripple effects |
| `fd8c591` | chore: verify build and all 135 tests pass with Ordis MiMo TTS integration |

**创建的文件 (6):**
- `src/DesktopPet.Modules/DesktopPet.Voice/Models/OrdisVoiceMode.cs`
- `src/DesktopPet.Modules/DesktopPet.Voice/Services/IMiMoTtsService.cs`
- `src/DesktopPet.Modules/DesktopPet.Voice/Services/MiMoTtsService.cs`
- `src/DesktopPet.Application/voice-presets.json`
- `tests/DesktopPet.Voice.Tests/MiMoTtsServiceTests.cs`（含测试项目 csproj）
- `tests/DesktopPet.Voice.Tests/VoiceInteractionServiceMiMoTests.cs`

**修改的文件 (5):**
- `Voice/Models/VoiceConfig.cs` — 新增 4 个 MiMo 配置字段
- `Voice/Services/VoiceInteractionService.cs` — MiMo TTS 注入、优先+降级、5% 随机故障、OrdisVoiceMode 控制、WAV 播放
- `Voice/VoiceModule.cs` — 注册 MiMoTtsService，version → 1.1.0，API Key 从配置读取（fallback 到 AI.ApiKey）
- `Application/App.xaml.cs` — 提醒触发时设置 OrdisVoiceMode，播完恢复 Normal
- `Pet/Services/WpfShapeRenderer.cs` — 新增 Ordis Cephalon 几何外观（裂痕六面体、发光脉冲、无线电波纹）

**测试结果:** Voice 9 + Achievement 20 + Core 40 + Pet 38 + Monitor 28 = **135 全部通过, 0 失败**

### 2.6 关键实现细节

**MiMoTtsService 核心逻辑:**
```csharp
POST {baseUrl}/chat/completions
Headers: api-key: {key}
Body: {
    model: "mimo-v2.5-tts-voicedesign",
    messages: [
        { role: "user", content: voicePrompt },
        { role: "assistant", content: text }
    ],
    audio: { format: "wav" }
}
Response: choices[0].message.audio.data → Base64 decode → byte[] WAV
```

**VoiceInteractionService.SpeakAsync 链路:**
```
SpeakAsync(text)
  → TtsEnabled 检查
  → 5% 随机 Glitch (仅 Normal 模式)
  → MiMo TTS (优先)
  → 失败/null → Windows TTS (降级)
  → Glitch 自动恢复 "呃...Ordis 好像出了点故障，已修复！"
```

**提醒 → 语音模式映射:**
- EntertainmentTimeout → Glitch
- Overtime → Glitch
- LunchTime → Vitruvian
- 其余 → Normal

**AudioPlayer:** `System.Media.SoundPlayer` 播放临时 WAV 文件 (`%TEMP%/desktoppet_tts_{guid}.wav`)，播放后删除。

---

## 3. 启动/关闭脚本 (2026-05-14)

创建了两个批处理脚本在项目根目录:

| 文件 | 功能 |
|------|------|
| `start.bat` | `dotnet run --project src/DesktopPet.Application/` 启动桌宠 |
| `stop.bat` | `taskkill /f /im DesktopPet.Application.exe` 强制关闭 |

---

## 4. STT 三方案测试脚本 (2026-05-15)

**用户请求:** 测试从网上下载到 `stt-models/` 的三个 STT 工具的本地识别效果。

**背景:** 项目当前代码使用 `WhisperSTTService`（C# Whisper.net NuGet 包），但 `stt-models/` 下有 3 个备用方案需要评估。

**创建的文件:**

| 文件 | 说明 |
|------|------|
| `stt-models/whisper/test_stt.bat` | OpenAI 原版 Whisper 测试入口 |
| `stt-models/whisper/test_stt.py` | Python 脚本：加载 tiny 模型、转录、计时、输出 |
| `stt-models/faster-whisper/test_stt.bat` | CTranslate2 加速版测试入口 |
| `stt-models/faster-whisper/test_stt.py` | Python 脚本：int8 量化 CPU 推理、实时率计算 |
| `stt-models/whisper.cpp/test_stt.bat` | C++ 版测试入口（含模型下载） |
| `stt-models/whisper.cpp/download_whisper_cpp_binary.bat` | 下载 whisper.cpp Windows 预编译二进制 |
| `stt-models/README.md` | 三方案对比文档 |

**环境检测结果:**
- Python: `py.exe` 可用
- `openai-whisper`: 未安装（脚本自动处理）
- `faster-whisper`: 未安装（脚本自动处理）
- `whisper.cpp`: 未编译，无 cmake（提供下载预编译版本的脚本）
- MSVC C++ 编译器: 未安装

**测试音频:** 默认使用 `whisper.cpp/samples/jfk.wav`

**每个脚本输出内容:**
- 模型加载耗时
- 识别耗时 + 实时率
- 检测语言 + 置信度
- 按时间段的带时间戳分段文本
- 完整识别文本

---

## 5. 未完成 / 待后续

### Ordis 集成待办

| 待办项 | 说明 |
|--------|------|
| 配置 `MimoTtsApiKey` | `appsettings.json` 中目前为空，需填入真实 API Key |
| `CharacterManager` 注册 Ordis | 在 `characters.json` 加入 `"ordis"` 条目 |
| Ordis SVG → XAML Path | 用户已有 Ordis SVG，需转换为 XAML Path 替代自绘几何体 |
| GlitchService 对接 | 提醒触发 Glitch 模式已有，但 `GlitchService` 对话系统可能需要联动 |

### 存在但未提交的改动 (git status)

以下文件有未提交改动（来自其他并行 agent 或用户在会话前的修改）:
- `.gitignore`
- `DesktopPet.sln`
- `App.xaml` / `App.xaml.cs` (根目录，已删除? moved to Application)
- `DesktopPet.csproj` (根目录)
- `MainWindow.xaml` / `MainWindow.xaml.cs` (根目录)
- `Pet/ViewModels/PetViewModel.cs`
- `Pet/Views/PetWindow.xaml` / `PetWindow.xaml.cs`
- `Achievement/Services/AchievementService.cs`
- `Achievement/achievements.json`
- `Shared/Models/Events.cs`

这些改动在会话开始时即存在，未在本次会话中提交。

---

## 6. 会话中产生的文档

| 路径 | 内容 |
|------|------|
| `docs/superpowers/specs/2026-05-14-ordis-mimo-tts-design.md` | Ordis MiMo TTS 设计 Spec |
| `docs/superpowers/plans/2026-05-14-ordis-mimo-tts-plan.md` | 10 任务实现计划 |
| `docs/temporary/session-record-2026-05-14-to-16.md` | 本会话记录 |
| `stt-models/README.md` | STT 三方案对比 |

---

## 7. 技术要点速查

### 新增接口

```csharp
// IMiMoTtsService — MiMo TTS 语音合成
public interface IMiMoTtsService
{
    bool IsAvailable { get; }
    Task<byte[]?> SynthesizeAsync(string text, string voicePrompt);
}

// OrdisVoiceMode — 三种 Ordis 声线
public enum OrdisVoiceMode { Normal, Glitch, Vitruvian }
```

### VoiceInteractionService 新增公共 API

```csharp
public void SetOrdisVoiceMode(OrdisVoiceMode mode);
public OrdisVoiceMode CurrentVoiceMode { get; }
```

### 配置新增字段 (appsettings.json → Voice)

```json
"MimoTtsEnabled": true,
"MimoTtsTimeoutSeconds": 15,
"MimoTtsApiKey": "",
"MimoTtsBaseUrl": "https://api.xiaomimimo.com/v1"
```

### voice-presets.json 结构

```json
{
  "ordis": {
    "normal": "...",
    "glitch": "...",
    "vitruvian": "..."
  }
}
```
