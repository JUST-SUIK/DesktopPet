using System.Globalization;
using System.Speech.Recognition;

namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public class WindowsSTTService : ISTTService, IDisposable
{
    private readonly SpeechRecognitionEngine _engine;
    private bool _isListening;
    private bool _disposed;
    private string _finalText = string.Empty;

    public bool IsListening => _isListening;
    public bool IsSupported => _engine != null;
    public string CurrentLanguage { get; }

    public event EventHandler<string>? PartialTranscript;
    public event EventHandler<string>? FinalTranscript;
    public event EventHandler<Exception>? ErrorOccurred;

    public WindowsSTTService()
    {
        _engine = CreateEngine(out var lang);
        CurrentLanguage = lang;
        Console.WriteLine($"[STT] 语音识别引擎已创建，语言: {lang}");

        _engine.SetInputToDefaultAudioDevice();
        _engine.LoadGrammar(new DictationGrammar());

        _engine.SpeechRecognized += OnSpeechRecognized;
        _engine.SpeechHypothesized += OnSpeechHypothesized;
        _engine.RecognizeCompleted += OnRecognizeCompleted;
    }

    private static SpeechRecognitionEngine CreateEngine(out string language)
    {
        var candidates = new[] { "zh-CN", "zh-Hans", "en-US", "en-GB" };
        foreach (var c in candidates)
        {
            try
            {
                var engine = new SpeechRecognitionEngine(new CultureInfo(c));
                language = c;
                return engine;
            }
            catch (ArgumentException)
            {
                Console.WriteLine($"[STT] 语言 {c} 不可用，尝试下一个...");
                continue;
            }
        }
        Console.WriteLine("[STT] 警告: 所有预设语言均不可用，尝试 zh-CN（可能会抛出异常）");
        language = "zh-CN";
        return new SpeechRecognitionEngine(new CultureInfo("zh-CN"));
    }

    public Task StartListeningAsync()
    {
        if (_isListening)
        {
            Console.WriteLine("[STT] 已在监听中，跳过");
            return Task.CompletedTask;
        }

        _finalText = string.Empty;
        _isListening = true;
        Console.WriteLine("[STT] 开始监听...");
        _engine.RecognizeAsync(RecognizeMode.Single);
        return Task.CompletedTask;
    }

    public Task<string> StopListeningAsync()
    {
        if (!_isListening)
        {
            Console.WriteLine("[STT] 未在监听中，返回当前文本");
            return Task.FromResult(_finalText);
        }

        _isListening = false;
        Console.WriteLine("[STT] 取消识别...");
        _engine.RecognizeAsyncCancel();

        var result = _finalText;
        Console.WriteLine($"[STT] 停止监听，最终文本: \"{result}\"");
        _finalText = string.Empty;
        return Task.FromResult(result);
    }

    private void OnSpeechHypothesized(object? sender, SpeechHypothesizedEventArgs e)
    {
        var partial = e.Result.Text;
        Console.WriteLine($"[STT] 假设识别: \"{partial}\" (置信度: {e.Result.Confidence:F2})");
        PartialTranscript?.Invoke(this, partial);
    }

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        var text = e.Result.Text;
        var confidence = e.Result.Confidence;
        Console.WriteLine($"[STT] 识别结果: \"{text}\" (置信度: {confidence:F2})");

        if (confidence > 0.3)
        {
            _finalText = text;
            FinalTranscript?.Invoke(this, text);
        }
        else
        {
            Console.WriteLine($"[STT] 置信度不足，忽略");
        }
    }

    private void OnRecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
    {
        _isListening = false;
        Console.WriteLine($"[STT] 识别完成, 错误={(e.Error != null ? e.Error.Message : "无")}, 已取消={e.Cancelled}");

        if (e.Error != null)
        {
            ErrorOccurred?.Invoke(this, e.Error);
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _engine.Dispose();
        }
    }
}
