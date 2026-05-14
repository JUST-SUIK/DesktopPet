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
    private bool _isProcessing;

    public event EventHandler<string>? ListeningStarted;
    public event EventHandler<string>? ListeningStopped;
    public event EventHandler<string>? SpeechRecognized;
    public event EventHandler<string>? TtsStarted;
    public event EventHandler<string>? TtsCompleted;

    public ITTSService Tts => _ttsService;
    public ISTTService Stt => _sttService;
    public bool IsProcessing => _isProcessing;

    public VoiceInteractionService(
        ITTSService ttsService,
        ISTTService sttService,
        IConfiguration config,
        ChatService? chatService = null,
        IInteractionService? interactionService = null)
    {
        _ttsService = ttsService;
        _sttService = sttService;
        _chatService = chatService;
        _interactionService = interactionService;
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
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        Console.WriteLine($"[Voice] 等待语音输入 (超时 {timeout.TotalSeconds}s)...");

        while (stopwatch.Elapsed < timeout && _sttService.IsListening)
        {
            await Task.Delay(100);
        }

        Console.WriteLine($"[Voice] 等待结束 (耗时 {stopwatch.Elapsed.TotalSeconds:F1}s, IsListening={_sttService.IsListening})");
        await StopListeningAsync();
        Console.WriteLine("[Voice] VoiceChatAsync 结束");
    }

    /// <summary>
    /// 朗读文本（如果启用了 TTS）
    /// </summary>
    public async Task SpeakAsync(string text)
    {
        if (!_voiceConfig.TtsEnabled || string.IsNullOrWhiteSpace(text))
            return;

        TtsStarted?.Invoke(this, text);
        await _ttsService.SpeakAsync(text);
        TtsCompleted?.Invoke(this, text);
    }

    /// <summary>
    /// Speak with Ordis glitch voice effects (pitch shift + crackle).
    /// Falls back to normal TTS if effects unavailable.
    /// </summary>
    public async Task SpeakGlitchAsync(string glitchLine)
    {
        if (!_voiceConfig.TtsEnabled || string.IsNullOrWhiteSpace(glitchLine))
            return;

        try
        {
            var glitchEffect = new GlitchAudioEffect();
            // Stub: for now, speak normally since ApplyGlitch is pass-through
            TtsStarted?.Invoke(this, glitchLine);
            await _ttsService.SpeakAsync(glitchLine);
            TtsCompleted?.Invoke(this, glitchLine);
        }
        catch
        {
            // Fallback to normal TTS on any error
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
        ListeningStopped?.Invoke(this, $"语音识别出错: {ex.Message}");
        if (_interactionService != null)
        {
            _interactionService.ShowDialogue("语音识别出错，请检查麦克风", TimeSpan.FromSeconds(3));
        }
    }
}
