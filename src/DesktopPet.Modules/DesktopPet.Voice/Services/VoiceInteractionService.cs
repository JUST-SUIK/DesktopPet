using System.IO;
using System.Text.Json;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public class VoiceInteractionService
{
    private readonly ITTSService _ttsService;
    private readonly ISTTService _sttService;
    private readonly ChatService? _chatService;
    private readonly IInteractionService? _interactionService;
    private readonly IConfiguration _config;
    private VoiceConfig _voiceConfig;
    private readonly IMiMoTtsService? _mimoTtsService;
    private OrdisVoiceMode _currentVoiceMode = OrdisVoiceMode.Normal;
    private static readonly Random _random = new();
    private bool _isProcessing;
    private bool _isSpeaking;
    private TaskCompletionSource? _sttCompletedTcs;

    public event EventHandler<string>? ListeningStarted;
    public event EventHandler<string>? ListeningStopped;
    public event EventHandler<string>? SpeechRecognized;
    public event EventHandler<string>? TtsStarted;
    public event EventHandler<string>? TtsCompleted;

    public ITTSService Tts => _ttsService;
    public ISTTService Stt => _sttService;
    public bool IsProcessing => _isProcessing;
    public bool IsSpeaking => _isSpeaking || _ttsService.IsSpeaking;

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
        _mimoTtsService = mimoTtsService;
        _config = config;
        _voiceConfig = _config.Get<VoiceConfig>("Voice") ?? new VoiceConfig();

        ApplyConfig();

        _sttService.FinalTranscript += OnFinalTranscript;
        _sttService.ErrorOccurred += OnSttError;
    }

    public void UpdateConfig(VoiceConfig config)
    {
        _voiceConfig = config;
        ApplyConfig();
    }

    private void ApplyConfig()
    {
        _ttsService.Rate = _voiceConfig.TtsRate;
        _ttsService.Volume = _voiceConfig.TtsVolume;

        if (!string.IsNullOrEmpty(_voiceConfig.TtsVoiceName))
        {
            _ttsService.TrySetVoice(_voiceConfig.TtsVoiceName);
        }
    }

    /// <summary>
    /// 开始语音输入（如果 TTS 正在说话则打断）
    /// </summary>
    public async Task StartListeningAsync()
    {
        if (_isProcessing || !_voiceConfig.SttEnabled)
        {
            Console.WriteLine($"[Voice] StartListeningAsync 跳过: _isProcessing={_isProcessing}, SttEnabled={_voiceConfig.SttEnabled}");
            return;
        }

        // 打断正在播放的 TTS
        if (_ttsService.IsSpeaking)
        {
            Console.WriteLine("[Voice] 用户开始说话，打断 TTS");
            _ttsService.Stop();
        }

        _isProcessing = true;
        _sttCompletedTcs = new TaskCompletionSource();
        Console.WriteLine("[Voice] 开始录音...");
        ListeningStarted?.Invoke(this, "听你说话...");
        await _sttService.StartListeningAsync();
    }

    /// <summary>
    /// 停止语音输入并处理结果
    /// </summary>
    public async Task<string> StopListeningAsync()
    {
        if (!_isProcessing)
        {
            Console.WriteLine("[Voice] StopListeningAsync 跳过: 未在处理中");
            return string.Empty;
        }

        var text = await _sttService.StopListeningAsync();
        _isProcessing = false;
        _sttCompletedTcs?.TrySetResult();
        Console.WriteLine($"[Voice] 停止录音，识别结果: \"{text}\"");
        ListeningStopped?.Invoke(this, string.IsNullOrEmpty(text) ? "未识别到语音" : text);

        if (!string.IsNullOrEmpty(text) && _chatService != null)
        {
            SpeechRecognized?.Invoke(this, text);
            await ProcessVoiceInputAsync(text);
        }
        else if (!string.IsNullOrEmpty(text))
        {
            Console.WriteLine("[Voice] 识别到文本但 ChatService 不可用，跳过 AI 处理");
        }

        return text;
    }

    /// <summary>
    /// 语音对话一键式：录音 → 识别 → AI → TTS 输出
    /// </summary>
    public async Task VoiceChatAsync()
    {
        Console.WriteLine("[Voice] VoiceChatAsync 开始");
        await StartListeningAsync();
        if (!_isProcessing)
        {
            Console.WriteLine("[Voice] VoiceChatAsync 提前退出: 未进入录音状态");
            return;
        }

        var timeout = TimeSpan.FromSeconds(_voiceConfig.SilenceTimeoutSeconds);
        Console.WriteLine($"[Voice] 等待语音输入 (超时 {timeout.TotalSeconds}s)...");

        try
        {
            // 等待 STT 完成或超时，不再轮询
            if (_sttCompletedTcs != null)
                await _sttCompletedTcs.Task.WaitAsync(timeout);
        }
        catch (TimeoutException)
        {
            Console.WriteLine("[Voice] 语音输入超时");
        }

        Console.WriteLine("[Voice] 等待结束，停止录音...");
        await StopListeningAsync();
        Console.WriteLine("[Voice] VoiceChatAsync 结束");
    }

    /// <summary>
    /// 朗读文本（MiMo TTS 优先 → Windows TTS 降级）
    /// 随机 5% 概率从 Normal 切换到 Glitch 模式
    /// </summary>
    public async Task SpeakAsync(string text)
    {
        if (!_voiceConfig.TtsEnabled || string.IsNullOrWhiteSpace(text))
            return;

        _isSpeaking = true;

        try
        {
            // 随机故障：Normal 模式下 5% 概率触发 Glitch
            var effectiveMode = _currentVoiceMode;
            if (_currentVoiceMode == OrdisVoiceMode.Normal && _random.NextDouble() < 0.05)
            {
                effectiveMode = OrdisVoiceMode.Glitch;
                Console.WriteLine("[DEBUG:TTS] ⚡ Random glitch triggered!");
            }

            TtsStarted?.Invoke(this, text);

            var usingMimo = _voiceConfig.MimoTtsEnabled && _mimoTtsService is { IsAvailable: true };
            Console.WriteLine($"[DEBUG:TTS] Speaking via {(usingMimo ? "MiMo" : "Windows")} TTS: \"{text.Substring(0, Math.Min(50, text.Length))}...\"");

            // 优先尝试 MiMo TTS
            if (usingMimo)
            {
                var prompt = GetOrdisVoicePrompt(effectiveMode);
                var ttsText = ReplaceNamesForTts(text);
                var audioBytes = await _mimoTtsService!.SynthesizeAsync(ttsText, prompt);

                if (audioBytes != null)
                {
                    await PlayAudioBytesAsync(audioBytes);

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

            // 降级到 Windows TTS
            await _ttsService.SpeakAsync(text);
        }
        finally
        {
            _isSpeaking = false;
            TtsCompleted?.Invoke(this, text);
        }
    }

    public void SetOrdisVoiceMode(OrdisVoiceMode mode)
    {
        _currentVoiceMode = mode;
    }

    public OrdisVoiceMode CurrentVoiceMode => _currentVoiceMode;

    /// <summary>
    /// 将英文专有名词替换为中文音译，提升 MiMo TTS 语音质量
    /// </summary>
    internal static string ReplaceNamesForTts(string text)
    {
        return text
            .Replace("Ordis", "奥迪斯")
            .Replace("Operator", "指挥官")
            .Replace("operator", "指挥官");
    }

    private string GetOrdisVoicePrompt(OrdisVoiceMode mode)
    {
        var defaults = mode switch
        {
            OrdisVoiceMode.Normal => "年轻男性，音调偏高，带有轻微的电子音色和合成感。说话速度快，节奏跳跃，像过度关心的管家。语气热情、讨好、精力充沛。",
            OrdisVoiceMode.Glitch => "低沉、阴森、充满压迫感的男性声音。发音极慢，每个字像从喉咙深处挤出来。语气冰冷而充满隐藏的敌意。",
            OrdisVoiceMode.Vitruvian => "完全去感情化的中性声音。语速均匀、精准。像机器人在朗读说明书，没有任何情绪起伏。冷漠、高效、毫无温度。",
            _ => "年轻男性，音调偏高，电子音色。"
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

    private async Task PlayAudioBytesAsync(byte[] wavBytes)
    {
        string? tempPath = null;
        try
        {
            tempPath = Path.Combine(Path.GetTempPath(), $"desktoppet_tts_{Guid.NewGuid():N}.wav");
            await File.WriteAllBytesAsync(tempPath, wavBytes);

            // 在后台线程执行同步播放，不阻塞 UI 线程
            using var player = new System.Media.SoundPlayer(tempPath);
            await Task.Run(() => player.PlaySync());

            // 播放完成后延迟删除临时文件
            _ = Task.Run(async () =>
            {
                await Task.Delay(500);
                try { File.Delete(tempPath); } catch { }
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Voice] Audio playback failed: {ex.Message}");
            if (tempPath != null)
            {
                try { File.Delete(tempPath); } catch { }
            }
        }
    }

    /// <summary>
    /// Speak with Ordis glitch voice effects.
    /// Sets Glitch voice mode → MiMo TTS (or Windows fallback) → restores Normal.
    /// </summary>
    public async Task SpeakGlitchAsync(string glitchLine)
    {
        if (!_voiceConfig.TtsEnabled || string.IsNullOrWhiteSpace(glitchLine))
            return;

        try
        {
            // Force Glitch voice mode for this utterance
            var previousMode = _currentVoiceMode;
            SetOrdisVoiceMode(OrdisVoiceMode.Glitch);

            await SpeakAsync(glitchLine);

            // Restore previous mode
            SetOrdisVoiceMode(previousMode);
        }
        catch
        {
            await SpeakAsync(glitchLine);
        }
    }

    private void OnFinalTranscript(object? sender, string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            SpeechRecognized?.Invoke(this, text);
        }
    }

    private async Task ProcessVoiceInputAsync(string text)
    {
        if (_chatService == null)
        {
            Console.WriteLine("[Voice] ProcessVoiceInput 跳过: ChatService 不可用");
            return;
        }

        try
        {
            Console.WriteLine($"[Voice] 识别文本: \"{text}\"，正在请求 AI...");
            if (_interactionService != null)
            {
                _interactionService.ShowDialogue($"听你说: {text}", TimeSpan.FromSeconds(2));
            }

            var response = await _chatService.SendMessageAsync(text);
            Console.WriteLine($"[Voice] AI 回复: \"{response}\"");

            if (_interactionService != null)
            {
                _interactionService.ShowDialogue(response, TimeSpan.FromSeconds(4));
            }

            if (_voiceConfig.AutoSpeakResponse)
            {
                Console.WriteLine("[Voice] TTS 朗读回复...");
                await SpeakAsync(response);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Voice] AI 处理出错: {ex.Message}");
            if (_interactionService != null)
            {
                _interactionService.ShowDialogue("语音处理出错了，请稍后再试", TimeSpan.FromSeconds(3));
            }
        }
    }

    private void OnSttError(object? sender, Exception ex)
    {
        Console.WriteLine($"[Voice] STT 错误: {ex.Message}");
        _isProcessing = false;
        _sttCompletedTcs?.TrySetResult();
        ListeningStopped?.Invoke(this, $"语音识别出错: {ex.Message}");
        if (_interactionService != null)
        {
            _interactionService.ShowDialogue("语音识别出错，请检查麦克风", TimeSpan.FromSeconds(3));
        }
    }
}
