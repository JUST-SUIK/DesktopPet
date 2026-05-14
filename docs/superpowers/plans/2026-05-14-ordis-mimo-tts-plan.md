# Ordis MiMo TTS Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Integrate MiMo-V2.5-TTS-VoiceDesign API as primary TTS for Ordis character, with three voice modes (Normal/Glitch/Vitruvian), Windows TTS fallback, and Ordis visual appearance.

**Architecture:** New `IMiMoTtsService` + `MiMoTtsService` beside existing `ITTSService`/`WindowsTTSService`. `VoiceInteractionService` delegates primary TTS to MiMo, falls back to Windows. Voice prompts stored in `voice-presets.json`. Ordis visual added to `WpfShapeRenderer` as geometric Cephalon shape.

**Tech Stack:** C# 12, .NET 8, WPF, HttpClient, System.Speech (fallback), System.Media.SoundPlayer (WAV playback)

**Spec:** `docs/superpowers/specs/2026-05-14-ordis-mimo-tts-design.md`

---

### Task 1: OrdisVoiceMode enum

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Voice/Models/OrdisVoiceMode.cs`

- [ ] **Step 1: Create enum file**

```csharp
namespace DesktopPet.Modules.DesktopPet.Voice.Models;

public enum OrdisVoiceMode
{
    Normal,
    Glitch,
    Vitruvian
}
```

- [ ] **Step 2: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Voice/Models/OrdisVoiceMode.cs
git commit -m "feat: add OrdisVoiceMode enum (Normal/Glitch/Vitruvian)"
```

---

### Task 2: IMiMoTtsService interface

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Voice/Services/IMiMoTtsService.cs`

- [ ] **Step 1: Create interface**

```csharp
namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public interface IMiMoTtsService
{
    bool IsAvailable { get; }
    Task<byte[]?> SynthesizeAsync(string text, string voicePrompt);
}
```

- [ ] **Step 2: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Voice/Services/IMiMoTtsService.cs
git commit -m "feat: add IMiMoTtsService interface"
```

---

### Task 3: MiMoTtsService implementation

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Voice/Services/MiMoTtsService.cs`

- [ ] **Step 1: Write the failing test**

Create `tests/DesktopPet.Voice.Tests/MiMoTtsServiceTests.cs`:

```csharp
using DesktopPet.Modules.DesktopPet.Voice.Services;

namespace DesktopPet.Voice.Tests;

public class MiMoTtsServiceTests
{
    [Fact]
    public void Constructor_WithValidConfig_ShouldCreateService()
    {
        var service = new MiMoTtsService("sk-test-key", "https://api.xiaomimimo.com/v1", timeoutSeconds: 5);
        Assert.NotNull(service);
        Assert.True(service.IsAvailable);
    }

    [Fact]
    public void Constructor_WithEmptyApiKey_ShouldSetUnavailable()
    {
        var service = new MiMoTtsService("", "https://api.xiaomimimo.com/v1");
        Assert.False(service.IsAvailable);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/DesktopPet.Voice.Tests/ --filter "MiMoTtsServiceTests"
```
Expected: FAIL — type not found

- [ ] **Step 3: Implement MiMoTtsService**

```csharp
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public class MiMoTtsService : IMiMoTtsService, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _baseUrl;
    private readonly int _timeoutSeconds;
    private bool _disposed;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(_apiKey);

    public MiMoTtsService(string apiKey, string baseUrl, int timeoutSeconds = 15)
    {
        _apiKey = apiKey;
        _baseUrl = baseUrl;
        _timeoutSeconds = timeoutSeconds;

        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("api-key", _apiKey);
        _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
    }

    public async Task<byte[]?> SynthesizeAsync(string text, string voicePrompt)
    {
        if (!IsAvailable)
            return null;

        var requestBody = new
        {
            model = "mimo-v2.5-tts-voicedesign",
            messages = new[]
            {
                new { role = "user", content = voicePrompt },
                new { role = "assistant", content = text }
            },
            audio = new { format = "wav" }
        };

        try
        {
            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"{_baseUrl}/chat/completions", content);

            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<MiMoTtsResponse>(responseJson);

            if (result?.Choices?.FirstOrDefault()?.Message?.Audio?.Data == null)
                return null;

            return Convert.FromBase64String(result.Choices[0].Message.Audio.Data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MiMoTts] Synthesis failed: {ex.Message}");
            return null;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _httpClient.Dispose();
        }
    }
}

// Response DTOs
internal class MiMoTtsResponse
{
    [JsonPropertyName("choices")]
    public List<MiMoTtsChoice> Choices { get; set; } = new();
}

internal class MiMoTtsChoice
{
    [JsonPropertyName("message")]
    public MiMoTtsMessage Message { get; set; } = new();
}

internal class MiMoTtsMessage
{
    [JsonPropertyName("audio")]
    public MiMoTtsAudio? Audio { get; set; }
}

internal class MiMoTtsAudio
{
    [JsonPropertyName("data")]
    public string Data { get; set; } = string.Empty;
}
```

- [ ] **Step 4: Run tests to verify**

```bash
dotnet test tests/DesktopPet.Voice.Tests/ --filter "MiMoTtsServiceTests"
```
Expected: PASS (constructor tests)

- [ ] **Step 5: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Voice/Services/MiMoTtsService.cs tests/DesktopPet.Voice.Tests/MiMoTtsServiceTests.cs
git commit -m "feat: add MiMoTtsService with MiMo V2.5 TTS VoiceDesign API integration"
```

---

### Task 4: voice-presets.json configuration file

**Files:**
- Create: `src/DesktopPet.Application/voice-presets.json`

- [ ] **Step 1: Create voice presets file**

```json
{
  "ordis": {
    "normal": "年轻男性，音调偏高，带有轻微的电子音色和合成感。说话速度快，节奏跳跃，像过度关心的管家。语气热情、讨好、精力充沛，句尾微微上扬像是在提问。偶尔插入冷笑话时语调刻意压低一秒，然后迅速恢复兴奋。中文口音略带翻译腔的不自然感，像是AI在模仿人类说话。",
    "glitch": "低沉、阴森、充满压迫感的男性声音。发音极慢，每个字像从喉咙深处挤出来，带粗粝的喉音。语气冰冷而充满隐藏的敌意，像是压抑了几个世纪的愤怒正在泄漏。偶尔夹杂电子噪音般的嘶哑。这种声音会在没有任何预警的情况下突然出现，又突然消失。",
    "vitruvian": "完全去感情化的中性声音，音调略高于正常模式。语速均匀、精准，每个字之间的间隔完全一致。像机器人在朗读说明书，没有任何情绪起伏。冷漠、高效、毫无温度。这是一种被强制安全模式接管后的机械音色。"
  }
}
```

- [ ] **Step 2: Set file to copy to output directory**

Modify `src/DesktopPet.Application/DesktopPet.Application.csproj` — add inside `<Project>`:

```xml
<ItemGroup>
  <None Update="voice-presets.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

- [ ] **Step 3: Commit**

```bash
git add src/DesktopPet.Application/voice-presets.json src/DesktopPet.Application/DesktopPet.Application.csproj
git commit -m "feat: add voice-presets.json with three Ordis voice mode prompts"
```

---

### Task 5: Extend VoiceConfig for MiMo TTS settings

**Files:**
- Modify: `src/DesktopPet.Modules/DesktopPet.Voice/Models/VoiceConfig.cs`

- [ ] **Step 1: Add MiMo TTS properties**

Add after `SilenceTimeoutSeconds`:

```csharp
using System.Text.Json.Serialization;

namespace DesktopPet.Modules.DesktopPet.Voice.Models;

public class VoiceConfig
{
    // ... existing properties remain ...

    // MiMo TTS settings
    [JsonPropertyName("MimoTtsEnabled")]
    public bool MimoTtsEnabled { get; set; } = true;

    [JsonPropertyName("MimoTtsTimeoutSeconds")]
    public int MimoTtsTimeoutSeconds { get; set; } = 15;

    [JsonPropertyName("MimoTtsApiKey")]
    public string MimoTtsApiKey { get; set; } = string.Empty;

    [JsonPropertyName("MimoTtsBaseUrl")]
    public string MimoTtsBaseUrl { get; set; } = "https://api.xiaomimimo.com/v1";
}
```

- [ ] **Step 2: Update appsettings.json Voice section**

```json
"Voice": {
    "RecognitionEnabled": true,
    "SynthesisEnabled": true,
    "WhisperModel": "base",
    "TTSVoice": "default",
    "MimoTtsEnabled": true,
    "MimoTtsTimeoutSeconds": 15,
    "MimoTtsApiKey": "",
    "MimoTtsBaseUrl": "https://api.xiaomimimo.com/v1"
}
```

- [ ] **Step 3: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Voice/Models/VoiceConfig.cs src/DesktopPet.Application/appsettings.json
git commit -m "feat: add MiMo TTS config fields to VoiceConfig and appsettings"
```

---

### Task 6: VoiceInteractionService — MiMo TTS integration + fallback + random glitch

**Files:**
- Modify: `src/DesktopPet.Modules/DesktopPet.Voice/Services/VoiceInteractionService.cs`

- [ ] **Step 1: Write failing tests**

Create `tests/DesktopPet.Voice.Tests/VoiceInteractionServiceMiMoTests.cs`:

```csharp
using DesktopPet.Modules.DesktopPet.Voice.Services;
using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using NSubstitute;

namespace DesktopPet.Voice.Tests;

public class VoiceInteractionServiceMiMoTests
{
    [Fact]
    public async Task SpeakAsync_WithMimoTtsEnabled_ShouldCallMimoFirst()
    {
        var mimo = Substitute.For<IMiMoTtsService>();
        var tts = Substitute.For<ITTSService>();
        var stt = Substitute.For<ISTTService>();
        var config = Substitute.For<IConfiguration>();

        mimo.IsAvailable.Returns(true);
        mimo.SynthesizeAsync("测试", Arg.Any<string>())
            .Returns(new byte[] { 1, 2, 3 });

        config.Get<VoiceConfig>("Voice").Returns(new VoiceConfig
        {
            MimoTtsEnabled = true,
            TtsEnabled = true,
            AutoSpeakResponse = false
        });

        var service = new VoiceInteractionService(tts, stt, config, null, null, mimo);
        await service.SpeakAsync("测试");

        await mimo.Received(1).SynthesizeAsync("测试", Arg.Any<string>());
        await tts.DidNotReceive().SpeakAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task SpeakAsync_WhenMimoFails_ShouldFallbackToWindowsTts()
    {
        var mimo = Substitute.For<IMiMoTtsService>();
        var tts = Substitute.For<ITTSService>();
        var stt = Substitute.For<ISTTService>();
        var config = Substitute.For<IConfiguration>();

        mimo.IsAvailable.Returns(true);
        mimo.SynthesizeAsync("测试", Arg.Any<string>())
            .Returns((byte[]?)null); // simulate failure

        config.Get<VoiceConfig>("Voice").Returns(new VoiceConfig
        {
            MimoTtsEnabled = true,
            TtsEnabled = true,
            AutoSpeakResponse = false
        });

        var service = new VoiceInteractionService(tts, stt, config, null, null, mimo);
        await service.SpeakAsync("测试");

        await tts.Received(1).SpeakAsync("测试");
    }

    [Fact]
    public async Task SpeakAsync_WhenMimoTtsDisabled_ShouldUseWindowsTtsDirectly()
    {
        var mimo = Substitute.For<IMiMoTtsService>();
        var tts = Substitute.For<ITTSService>();
        var stt = Substitute.For<ISTTService>();
        var config = Substitute.For<IConfiguration>();

        config.Get<VoiceConfig>("Voice").Returns(new VoiceConfig
        {
            MimoTtsEnabled = false,
            TtsEnabled = true,
            AutoSpeakResponse = false
        });

        var service = new VoiceInteractionService(tts, stt, config, null, null, mimo);
        await service.SpeakAsync("测试");

        await mimo.DidNotReceive().SynthesizeAsync(Arg.Any<string>(), Arg.Any<string>());
        await tts.Received(1).SpeakAsync("测试");
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/DesktopPet.Voice.Tests/ --filter "VoiceInteractionServiceMiMoTests"
```
Expected: FAIL — constructor signature mismatch

- [ ] **Step 3: Modify VoiceInteractionService**

Add new field and constructor parameter:

```csharp
// Add field
private readonly IMiMoTtsService? _mimoTtsService;
private OrdisVoiceMode _currentVoiceMode = OrdisVoiceMode.Normal;
private static readonly Random _random = new();

// Modify constructor — add optional IMiMoTtsService parameter
public VoiceInteractionService(
    ITTSService ttsService,
    ISTTService sttService,
    IConfiguration config,
    ChatService? chatService = null,
    IInteractionService? interactionService = null,
    IMiMoTtsService? mimoTtsService = null)
{
    _ttsService = ttsService;
    _sttService = sttService;
    _chatService = chatService;
    _interactionService = interactionService;
    _config = config;
    _mimoTtsService = mimoTtsService;
    _voiceConfig = _config.Get<VoiceConfig>("Voice") ?? new VoiceConfig();

    ApplyConfig();

    _sttService.FinalTranscript += OnFinalTranscript;
    _sttService.ErrorOccurred += OnSttError;
}
```

Replace the `SpeakAsync` method:

```csharp
/// <summary>
/// 朗读文本（MiMo TTS 优先 → Windows TTS 降级）
/// 随机 5% 概率从 Normal 切换到 Glitch 模式
/// </summary>
public async Task SpeakAsync(string text)
{
    if (!_voiceConfig.TtsEnabled || string.IsNullOrWhiteSpace(text))
        return;

    // Random glitch: 5% chance when in Normal mode
    var effectiveMode = _currentVoiceMode;
    if (_currentVoiceMode == OrdisVoiceMode.Normal && _random.NextDouble() < 0.05)
    {
        effectiveMode = OrdisVoiceMode.Glitch;
        Console.WriteLine("[Voice] Random glitch triggered — switching to Glitch mode for this utterance");
    }

    TtsStarted?.Invoke(this, text);

    // Try MiMo TTS first
    if (_voiceConfig.MimoTtsEnabled && _mimoTtsService is { IsAvailable: true })
    {
        var prompt = GetOrdisVoicePrompt(effectiveMode);
        var audioBytes = await _mimoTtsService.SynthesizeAsync(text, prompt);

        if (audioBytes != null)
        {
            PlayAudioBytes(audioBytes);
            TtsCompleted?.Invoke(this, text);

            // If glitch was random, restore normal + show repair bubble
            if (effectiveMode == OrdisVoiceMode.Glitch && _currentVoiceMode == OrdisVoiceMode.Normal)
            {
                _interactionService?.ShowDialogue(
                    "呃...Ordis 好像出了点故障，已修复！",
                    TimeSpan.FromSeconds(3));
            }

            return;
        }

        Console.WriteLine("[Voice] MiMo TTS failed, falling back to Windows TTS");
    }

    // Fallback to Windows TTS
    await _ttsService.SpeakAsync(text);
    TtsCompleted?.Invoke(this, text);
}

/// <summary>
/// 设置 Ordis 语音模式
/// </summary>
public void SetOrdisVoiceMode(OrdisVoiceMode mode)
{
    _currentVoiceMode = mode;
    Console.WriteLine($"[Voice] Ordis voice mode set to: {mode}");
}

/// <summary>
/// 获取当前语音模式（供外部查询）
/// </summary>
public OrdisVoiceMode CurrentVoiceMode => _currentVoiceMode;

private string GetOrdisVoicePrompt(OrdisVoiceMode mode)
{
    // Default prompts (fallback if config file is missing)
    var defaults = mode switch
    {
        OrdisVoiceMode.Normal => "年轻男性，音调偏高，带有轻微的电子音色和合成感。说话速度快，节奏跳跃，像过度关心的管家。语气热情、讨好、精力充沛。",
        OrdisVoiceMode.Glitch => "低沉、阴森、充满压迫感的男性声音。发音极慢，每个字像从喉咙深处挤出来。语气冰冷而充满隐藏的敌意。",
        OrdisVoiceMode.Vitruvian => "完全去感情化的中性声音。语速均匀、精准。像机器人在朗读说明书，没有任何情绪起伏。冷漠、高效、毫无温度。",
        _ => "年轻男性，音调偏高，带有轻微的电子音色和合成感。说话速度快，节奏跳跃。"
    };

    try
    {
        var presetsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "voice-presets.json");
        if (File.Exists(presetsPath))
        {
            var json = File.ReadAllText(presetsPath);
            using var doc = JsonDocument.Parse(json);
            var ordis = doc.RootElement.GetProperty("ordis");
            var key = mode switch
            {
                OrdisVoiceMode.Normal => "normal",
                OrdisVoiceMode.Glitch => "glitch",
                OrdisVoiceMode.Vitruvian => "vitruvian",
                _ => "normal"
            };
            return ordis.GetProperty(key).GetString() ?? defaults;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Voice] Failed to read voice-presets.json: {ex.Message}");
    }

    return defaults;
}

private void PlayAudioBytes(byte[] wavBytes)
{
    try
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"desktoppet_tts_{Guid.NewGuid():N}.wav");
        File.WriteAllBytes(tempPath, wavBytes);

        var player = new System.Media.SoundPlayer(tempPath);
        player.PlaySync(); // blocking playback so await completes when audio finishes
        player.Dispose();

        try { File.Delete(tempPath); } catch { /* best effort cleanup */ }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Voice] Audio playback failed: {ex.Message}");
    }
}
```

Add using at top:

```csharp
using System.Text.Json;
using DesktopPet.Modules.DesktopPet.Voice.Models;
```

- [ ] **Step 4: Run tests to verify**

```bash
dotnet test tests/DesktopPet.Voice.Tests/ --filter "VoiceInteractionServiceMiMoTests"
```
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Voice/Services/VoiceInteractionService.cs tests/DesktopPet.Voice.Tests/VoiceInteractionServiceMiMoTests.cs
git commit -m "feat: integrate MiMo TTS into VoiceInteractionService with fallback and random glitch trigger"
```

---

### Task 7: VoiceModule — register MiMoTtsService

**Files:**
- Modify: `src/DesktopPet.Modules/DesktopPet.Voice/VoiceModule.cs`

- [ ] **Step 1: Modify VoiceModule to create and inject MiMoTtsService**

Replace the constructor and Initialize:

```csharp
using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Modules.DesktopPet.Voice.Services;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Voice;

public class VoiceModule : IModule
{
    private readonly IConfiguration _config;
    private readonly ChatService? _chatService;
    private readonly IInteractionService? _interactionService;

    public string Name => "Voice";
    public string Description => "语音交互模块";
    public Version Version => new(1, 1, 0);

    public ITTSService? TtsService { get; private set; }
    public ISTTService? SttService { get; private set; }
    public IMiMoTtsService? MiMoTtsService { get; private set; }
    public VoiceInteractionService? VoiceInteraction { get; private set; }

    public VoiceModule(
        IConfiguration config,
        ChatService? chatService = null,
        IInteractionService? interactionService = null)
    {
        _config = config;
        _chatService = chatService;
        _interactionService = interactionService;
    }

    public void Initialize()
    {
        var voiceConfig = _config.Get<VoiceConfig>("Voice") ?? new VoiceConfig();

        TtsService = new WindowsTTSService();
        SttService = new WhisperSTTService();

        // Create MiMo TTS service (configurable from appsettings)
        if (voiceConfig.MimoTtsEnabled && !string.IsNullOrWhiteSpace(voiceConfig.MimoTtsApiKey))
        {
            MiMoTtsService = new MiMoTtsService(
                voiceConfig.MimoTtsApiKey,
                voiceConfig.MimoTtsBaseUrl,
                voiceConfig.MimoTtsTimeoutSeconds);
        }

        VoiceInteraction = new VoiceInteractionService(
            TtsService, SttService, _config,
            _chatService, _interactionService,
            MiMoTtsService);
    }

    public void Shutdown()
    {
        TtsService?.Stop();
        (TtsService as IDisposable)?.Dispose();
        (SttService as IDisposable)?.Dispose();
        (MiMoTtsService as IDisposable)?.Dispose();
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Voice/VoiceModule.cs
git commit -m "feat: register MiMoTtsService in VoiceModule with config-driven initialization"
```

---

### Task 8: Wire Ordis voice modes to reminders in App.xaml.cs

**Files:**
- Modify: `src/DesktopPet.Application/App.xaml.cs`

- [ ] **Step 1: Update reminder wiring to set Ordis voice mode**

Replace the reminder wiring block (lines 152-181) with:

```csharp
// 接线提醒 → 气泡 + 语音 + 情绪
if (_aiModule?.ReminderService != null)
{
    _aiModule.ReminderService.ReminderTriggered += async (_, args) =>
    {
        // 0. 根据提醒类型设置 Ordis 语音模式
        var voiceMode = args.Type switch
        {
            ReminderType.EntertainmentTimeout => Voice.Services.OrdisVoiceMode.Glitch,
            ReminderType.Overtime => Voice.Services.OrdisVoiceMode.Glitch,
            ReminderType.LunchTime => Voice.Services.OrdisVoiceMode.Vitruvian,
            _ => Voice.Services.OrdisVoiceMode.Normal
        };
        _voiceModule?.VoiceInteraction?.SetOrdisVoiceMode(voiceMode);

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
            // Restore Normal mode after utterance
            _voiceModule.VoiceInteraction.SetOrdisVoiceMode(Voice.Services.OrdisVoiceMode.Normal);
        }
    };
}
```

- [ ] **Step 2: Commit**

```bash
git add src/DesktopPet.Application/App.xaml.cs
git commit -m "feat: wire Ordis voice modes to reminder types (Glitch for overtime/entertainment, Vitruvian for lunch)"
```

---

### Task 9: Add Ordis CharacterVisual to WpfShapeRenderer

**Files:**
- Modify: `src/DesktopPet.Modules/DesktopPet.Pet/Services/WpfShapeRenderer.cs`

- [ ] **Step 1: Add Ordis character to Characters dictionary and rendering logic**

Add Ordis entry after `tsundere_bunny` in the `Characters` dictionary:

```csharp
["ordis"] = new CharacterVisual
{
    BodyColor = "#1A2A3A",
    EarColor = "#1E90FF",
    CheekColor = "#00CED1",
    EyeOpen = "#00FFFF",
    EyeClosed = "#555555",
    MouthHappy = "#1E90FF",
    MouthSad = "#666666",
    AccentColor = "#1E90FF",
    HasWhiskers = false,
    HasCatEars = false,
    IsCephalon = true,
    CephalonGlow = "#00BFFF",
    EarOffsetX = 0,
    EarOffsetY = 0,
}
```

Add new properties to `CharacterVisual` class:

```csharp
public bool IsCephalon { get; init; }
public string CephalonGlow { get; init; } = "#00BFFF";
```

Modify the `Render` method — add Cephalon check before face drawing:

```csharp
// After bounce calculation, before face drawing
if (visual.IsCephalon)
{
    DrawCephalon(centerX, centerY + bounce, emotion, frameIndex, visual);
    return; // skip animal rendering path
}
```

Add `DrawCephalon` method:

```csharp
private void DrawCephalon(double cx, double cy, string emotion, int frameIndex, CharacterVisual v)
{
    var glowColor = (Color)ColorConverter.ConvertFromString(v.CephalonGlow);
    var bodyColor = (Color)ColorConverter.ConvertFromString(v.BodyColor);
    var eyeColor = (Color)ColorConverter.ConvertFromString(v.EyeOpen);
    var mouthColor = (Color)ColorConverter.ConvertFromString(v.MouthHappy);

    // Main body — hexahedron (drawn as a rotated square with perspective)
    var bodyGeom = new PathGeometry();
    var bodyFig = new PathFigure { StartPoint = new Point(cx, cy - 35) };
    bodyFig.Segments.Add(new PolyLineSegment(new[]
    {
        new Point(cx + 30, cy - 20),
        new Point(cx + 35, cy + 10),
        new Point(cx, cy + 30),
        new Point(cx - 35, cy + 10),
        new Point(cx - 30, cy - 20),
    }, true));
    bodyGeom.Figures.Add(bodyFig);

    var body = new Path
    {
        Data = bodyGeom,
        Fill = new SolidColorBrush(bodyColor),
        Stroke = new SolidColorBrush(glowColor),
        StrokeThickness = 2
    };
    _canvas!.Children.Add(body);

    // Glow pulse
    var pulseAlpha = (byte)(140 + Math.Sin(frameIndex * 0.08) * 40);
    var innerGeom = new PathGeometry();
    var innerFig = new PathFigure { StartPoint = new Point(cx, cy - 28) };
    innerFig.Segments.Add(new PolyLineSegment(new[]
    {
        new Point(cx + 22, cy - 15),
        new Point(cx + 26, cy + 8),
        new Point(cx, cy + 22),
        new Point(cx - 26, cy + 8),
        new Point(cx - 22, cy - 15),
    }, true));
    innerGeom.Figures.Add(innerFig);

    var innerBody = new Path
    {
        Data = innerGeom,
        Fill = new SolidColorBrush(Color.FromArgb(pulseAlpha, glowColor.R, glowColor.G, glowColor.B)),
        StrokeThickness = 0
    };
    _canvas!.Children.Add(innerBody);

    // Crack line (Ordis's signature damaged look)
    var crackColor = Color.FromArgb(180, 0, 191, 255);
    var crackGeom = new PathGeometry();
    var crackFig = new PathFigure { StartPoint = new Point(cx - 15, cy - 25) };
    crackFig.Segments.Add(new PolyLineSegment(new[]
    {
        new Point(cx - 8, cy - 10),
        new Point(cx + 5, cy - 18),
        new Point(cx + 12, cy - 5),
        new Point(cx + 8, cy + 8),
        new Point(cx + 15, cy + 15),
    }, false));
    crackGeom.Figures.Add(crackFig);

    var crack = new Path
    {
        Data = crackGeom,
        Stroke = new SolidColorBrush(crackColor),
        StrokeThickness = 1.5,
        StrokeDashArray = new DoubleCollection { 3, 2 }
    };
    _canvas!.Children.Add(crack);

    // Eyes — glowing dots
    var leftEye = new Ellipse
    {
        Width = 8,
        Height = 8,
        Fill = new SolidColorBrush(eyeColor)
    };
    Canvas.SetLeft(leftEye, cx - 14);
    Canvas.SetTop(leftEye, cy - 6);
    _canvas.Children.Add(leftEye);

    var rightEye = new Ellipse
    {
        Width = 8,
        Height = 8,
        Fill = new SolidColorBrush(eyeColor)
    };
    Canvas.SetLeft(rightEye, cx + 6);
    Canvas.SetTop(rightEye, cy - 6);
    _canvas.Children.Add(rightEye);

    // Mouth — changes with emotion
    switch (emotion)
    {
        case "happy":
            var happyMouth = new Path
            {
                Data = new PathGeometry
                {
                    Figures = { new PathFigure(
                        new Point(cx - 5, cy + 10),
                        new[] { new QuadraticBezierSegment(new Point(cx, cy + 16), new Point(cx + 5, cy + 10), true) },
                        false) }
                },
                Stroke = new SolidColorBrush(mouthColor),
                StrokeThickness = 1.5
            };
            _canvas.Children.Add(happyMouth);
            break;
        case "angry":
            var angryMouth = new Path
            {
                Data = new PathGeometry
                {
                    Figures = { new PathFigure(
                        new Point(cx - 5, cy + 14),
                        new[] { new QuadraticBezierSegment(new Point(cx, cy + 8), new Point(cx + 5, cy + 14), true) },
                        false) }
                },
                Stroke = new SolidColorBrush(mouthColor),
                StrokeThickness = 1.5
            };
            _canvas.Children.Add(angryMouth);
            break;
        default:
            var neutralMouth = new Line
            {
                X1 = cx - 5, Y1 = cy + 12,
                X2 = cx + 5, Y2 = cy + 12,
                Stroke = new SolidColorBrush(mouthColor),
                StrokeThickness = 1.5
            };
            _canvas.Children.Add(neutralMouth);
            break;
    }

    // Radio-wave ripple effect when speaking (idle pulse when not)
    if (emotion != "sleeping" && frameIndex % 40 < 20)
    {
        for (int i = 0; i < 3; i++)
        {
            var rippleSize = 35 + i * 12 + Math.Sin(frameIndex * 0.3 + i) * 4;
            var rippleAlpha = (byte)(60 - i * 15);
            var ripple = new Ellipse
            {
                Width = rippleSize,
                Height = rippleSize * 0.4,
                Stroke = new SolidColorBrush(Color.FromArgb(rippleAlpha, glowColor.R, glowColor.G, glowColor.B)),
                StrokeThickness = 1
            };
            Canvas.SetLeft(ripple, cx - rippleSize / 2);
            Canvas.SetTop(ripple, cy + 25 + i * 5);
            _canvas.Children.Add(ripple);
        }
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Pet/Services/WpfShapeRenderer.cs
git commit -m "feat: add Ordis Cephalon geometric character visual with glow pulse, crack, and ripple effects"
```

---

### Task 10: Integration test — build and verify

**Files:**
- No new files

- [ ] **Step 1: Build solution**

```bash
dotnet build DesktopPet.sln
```
Expected: build succeeds with 0 errors

- [ ] **Step 2: Run full test suite**

```bash
dotnet test DesktopPet.sln
```
Expected: all tests pass

- [ ] **Step 3: Verify voice-presets.json is in output directory**

```bash
ls -la src/DesktopPet.Application/bin/Debug/net8.0-windows/voice-presets.json
```
Expected: file exists

- [ ] **Step 4: Commit**

```bash
git commit -m "chore: verify build and tests pass with Ordis MiMo TTS integration"
```

---

## Self-Review Checklist

1. **Spec coverage:** All spec requirements mapped:
   - [x] IMiMoTtsService + MiMoTtsService (Task 2-3)
   - [x] Three voice modes with prompts (Task 4)
   - [x] VoiceConfig extension (Task 5)
   - [x] VoiceInteractionService fallback + random glitch (Task 6)
   - [x] VoiceModule registration (Task 7)
   - [x] Reminder → voice mode wiring (Task 8)
   - [x] Ordis visual in WpfShapeRenderer (Task 9)

2. **Placeholder scan:** No TODOs, TBDs, or vague steps. All code is concrete.

3. **Type consistency:**
   - `OrdisVoiceMode` enum used in Task 1, referenced in Tasks 6, 8
   - `IMiMoTtsService` defined Task 2, used Tasks 3, 6, 7
   - `VoiceConfig.MimoTtsEnabled` added Task 5, read Task 7
   - `VoiceInteractionService.SetOrdisVoiceMode()` added Task 6, called Task 8
   - `CharacterVisual.IsCephalon` / `CephalonGlow` added Task 9
