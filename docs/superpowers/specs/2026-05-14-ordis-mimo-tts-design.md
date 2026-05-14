# Ordis 角色 MiMo TTS 集成设计

**日期:** 2026-05-14
**状态:** 已确认

---

## 1. 目标

为 DesktopPet 的 Ordis 角色集成 MiMo-V2.5-TTS-VoiceDesign 文字转语音，还原 Warframe 中 Ordis 的三种声线状态，同时保留 Windows 本地 TTS 作为降级方案。

## 2. 技术方案

### 2.1 MiMo TTS API

- 端点: `POST https://api.xiaomimimo.com/v1/chat/completions`
- 模型: `mimo-v2.5-tts-voicedesign`
- 认证: `api-key` header（复用现有 MiMo 聊天 API 的密钥）
- 输入: `role: user` 放音色描述 prompt，`role: assistant` 放待合成文本
- 输出: `audio: { format: "wav" }`，返回 Base64 WAV → 保存临时文件 → 系统音频输出
- 非流式调用（流式当前仅兼容模式，与一次返回等效）

### 2.2 三种 Ordis 声线模式

**Normal（正常）:**
```
年轻男性，音调偏高，带有轻微的电子音色和合成感。说话速度快，节奏跳跃，像过度关心的管家。语气热情、讨好、精力充沛，句尾微微上扬像是在提问。偶尔插入冷笑话时语调刻意压低一秒，然后迅速恢复兴奋。中文口音略带翻译腔的不自然感，像是AI在模仿人类说话。
```

**Glitch（故障）:**
```
低沉、阴森、充满压迫感的男性声音。发音极慢，每个字像从喉咙深处挤出来，带粗粝的喉音。语气冰冷而充满隐藏的敌意，像是压抑了几个世纪的愤怒正在泄漏。偶尔夹杂电子噪音般的嘶哑。这种声音会在没有任何预警的情况下突然出现，又突然消失。
```

**Vitruvian:**
```
完全去感情化的中性声音，音调略高于正常模式。语速均匀、精准，每个字之间的间隔完全一致。像机器人在朗读说明书，没有任何情绪起伏。冷漠、高效、毫无温度。这是一种被强制安全模式接管后的机械音色。
```

### 2.3 声线映射规则

- **Normal**: 日常聊天、久坐提醒、午休提醒、眼疲劳提醒、离开返回
- **Glitch**: 娱乐超时提醒、加班提醒（第一句故障语气 → 自动恢复 Normal 并显示修复气泡）
- **Vitruvian**: 日报总结朗读
- **随机故障**: Normal 模式下 5% 概率将当次语音切换为 Glitch，完后自动恢复

### 2.4 降级策略

| 场景 | 行为 |
|------|------|
| MiMo TTS 正常 | MiMo 合成 WAV → 系统播放 |
| 网络失败/超时/API 异常 | 自动 fallback 到 Windows TTS (`ITTSService`) |
| 用户关闭 TTS (`TtsEnabled=false`) | 全部静音 |

## 3. 架构变更

```
VoiceModule
├── ITTSService (已有)
│   └── WindowsTTSService (已有) — 保留为 fallback
├── IMiMoTtsService (新增)
│   └── MiMoTtsService (新增)
│       ├── POST /v1/chat/completions, model=mimo-v2.5-tts-voicedesign
│       ├── 返回 Base64 WAV → temp .wav → PlaySound 播放
│       └── 失败/超时 → fallback WindowsTTSService
├── ISTTService (已有)
├── VoiceInteractionService (修改)
│   ├── OrdisVoiceMode 枚举 (Normal/Glitch/Vitruvian)
│   ├── 读取 voice-presets.json
│   ├── SpeakAsync 优先走 MiMo TTS
│   └── 5% 随机故障触发
└── voice-presets.json (新增) — 三套 Ordis 音色 Prompt
```

## 4. 配置

### VoiceConfig 扩展字段

- `MimoTtsEnabled`: bool, 默认 true
- `MimoTtsTimeoutSeconds`: int, 默认 15
- `MimoTtsApiKey`: string, 复用 `AI.ApiKey`
- `MimoTtsBaseUrl`: string, 默认 `https://api.xiaomimimo.com/v1`

### voice-presets.json

```json
{
  "ordis": {
    "normal": "年轻男性，音调偏高...",
    "glitch": "低沉、阴森、充满压迫感...",
    "vitruvian": "完全去感情化的中性声音..."
  }
}
```

## 5. 测试要点

- MiMoTtsService 正常合成 → 输出 WAV 文件
- MiMoTtsService 超时 → fallback 到 Windows TTS，不抛异常
- MiMoTtsService 网络错误 → fallback
- VoiceInteractionService.SpeakAsync 在三种模式下正确选择 prompt
- 随机故障: Normal 模式 5% 概率触发 Glitch
- Glitch 后下一次自动恢复 Normal
- TtsEnabled=false 时不调用任何 TTS

## 6. Ordis 外观

SVG 转 XAML Path 嵌入 PetWindow，加入 WpfShapeRenderer 的 `_characters` 字典（Ordis 角色 ID 对应 `CharacterVisual`，或通过独立的 XAML Path 资源切换）。
