using System.IO;
using System.Text;
using NAudio.Wave;
using Whisper.net;

namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public class WhisperSTTService : ISTTService, IDisposable
{
    private readonly string _modelPath;
    private WaveInEvent? _waveIn;
    private MemoryStream? _audioStream;
    private bool _isListening;
    private bool _disposed;
    private WhisperFactory? _whisperFactory;
    private WhisperProcessor? _processor;

    public bool IsListening => _isListening;
    public bool IsSupported => true;
    public string CurrentLanguage { get; }

    #pragma warning disable CS0067 // Event is required by ISTTService interface
    public event EventHandler<string>? PartialTranscript;
    #pragma warning restore CS0067
    public event EventHandler<string>? FinalTranscript;
    public event EventHandler<Exception>? ErrorOccurred;

    public WhisperSTTService()
    {
        // 模型路径: 同级 Models/whisper/ 目录
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        _modelPath = Path.Combine(baseDir, "Models", "whisper", "ggml-tiny.bin");
        CurrentLanguage = "zh";

        if (!File.Exists(_modelPath))
        {
            Console.WriteLine($"[WhisperSTT] 模型文件不存在: {_modelPath}");
            return;
        }

        try
        {
            Console.WriteLine($"[WhisperSTT] 加载模型: {_modelPath}");
            _whisperFactory = WhisperFactory.FromPath(_modelPath);
            _processor = _whisperFactory.CreateBuilder()
                .WithLanguage("zh")
                .Build();
            Console.WriteLine("[WhisperSTT] 模型加载成功");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WhisperSTT] 模型加载失败: {ex.Message}");
        }
    }

    public Task StartListeningAsync()
    {
        if (_isListening)
        {
            Console.WriteLine("[WhisperSTT] 已在监听中，跳过");
            return Task.CompletedTask;
        }

        if (_processor == null)
        {
            Console.WriteLine("[WhisperSTT] 识别器未就绪");
            ErrorOccurred?.Invoke(this, new InvalidOperationException("Whisper 模型未加载"));
            return Task.CompletedTask;
        }

        try
        {
            _audioStream = new MemoryStream();
            _waveIn = new WaveInEvent
            {
                WaveFormat = new WaveFormat(16000, 16, 1), // 16kHz, 16-bit, mono
                BufferMilliseconds = 100
            };

            _waveIn.DataAvailable += OnDataAvailable;
            _waveIn.RecordingStopped += OnRecordingStopped;
            _waveIn.StartRecording();

            _isListening = true;
            Console.WriteLine("[WhisperSTT] 开始录音 (16kHz, 16-bit, mono)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WhisperSTT] 启动录音失败: {ex.Message}");
            ErrorOccurred?.Invoke(this, ex);
        }

        return Task.CompletedTask;
    }

    public async Task<string> StopListeningAsync()
    {
        if (!_isListening)
        {
            Console.WriteLine("[WhisperSTT] 未在监听中");
            return string.Empty;
        }

        _isListening = false;

        try
        {
            // 停止录音
            _waveIn?.StopRecording();
            _waveIn?.Dispose();
            _waveIn = null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WhisperSTT] 停止录音异常: {ex.Message}");
        }

        if (_audioStream == null || _audioStream.Length == 0)
        {
            Console.WriteLine("[WhisperSTT] 未捕获到音频数据");
            _audioStream?.Dispose();
            _audioStream = null;
            return string.Empty;
        }

        try
        {
            // 转换 16-bit PCM -> float array
            var audioBytes = _audioStream.ToArray();
            _audioStream.Dispose();
            _audioStream = null;

            var samples = Convert16BitPcmToFloat(audioBytes);
            Console.WriteLine($"[WhisperSTT] 音频数据: {audioBytes.Length} bytes, {samples.Length} samples");

            // 静音检测 & 裁剪
            TrimSilence(ref samples);
            if (samples.Length == 0)
            {
                Console.WriteLine("[WhisperSTT] 音频全是静音，跳过识别");
                return string.Empty;
            }

            // Whisper 识别
            Console.WriteLine($"[WhisperSTT] 开始识别 ({samples.Length} samples)...");
            var text = await TranscribeAsync(samples);
            Console.WriteLine($"[WhisperSTT] 识别结果: \"{text}\"");

            if (!string.IsNullOrEmpty(text))
            {
                FinalTranscript?.Invoke(this, text);
            }

            return text;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WhisperSTT] 识别失败: {ex.Message}");
            ErrorOccurred?.Invoke(this, ex);
            return string.Empty;
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (_audioStream != null && e.BytesRecorded > 0)
        {
            _audioStream.Write(e.Buffer, 0, e.BytesRecorded);
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
        {
            Console.WriteLine($"[WhisperSTT] 录音异常停止: {e.Exception.Message}");
        }
    }

    private async Task<string> TranscribeAsync(float[] samples)
    {
        if (_processor == null)
            return string.Empty;

        var fullText = new System.Text.StringBuilder();

        await foreach (var segment in _processor.ProcessAsync(samples))
        {
            fullText.Append(segment.Text);
        }

        return fullText.ToString().Trim();
    }

    /// <summary>静音检测+裁剪: 去掉前后静音，能量过低整体丢弃</summary>
    private static void TrimSilence(ref float[] samples, float threshold = 0.02f, int frameMs = 30)
    {
        var frameSize = 16 * frameMs; // 16kHz * ms
        if (samples.Length < frameSize)
        {
            var rms = MathF.Sqrt(samples.Sum(s => s * s) / samples.Length);
            if (rms < threshold) samples = Array.Empty<float>();
            return;
        }

        // 计算每帧 RMS
        var frameRms = new List<float>();
        for (int i = 0; i < samples.Length; i += frameSize)
        {
            var frame = samples.Skip(i).Take(frameSize).ToArray();
            var rms = MathF.Sqrt(frame.Sum(s => s * s) / frame.Length);
            frameRms.Add(rms);
        }

        var maxRms = frameRms.Max();
        if (maxRms < threshold)
        {
            // 整体静音，丢弃
            Console.WriteLine($"[WhisperSTT] 静音丢弃 (maxRMS={maxRms:F4} < {threshold})");
            samples = Array.Empty<float>();
            return;
        }

        // 裁剪首尾静音帧
        int first = frameRms.FindIndex(r => r >= threshold);
        int last = frameRms.FindLastIndex(r => r >= threshold);
        int startSample = Math.Max(0, first * frameSize - frameSize); // 保留一点前导
        int endSample = Math.Min(samples.Length, (last + 2) * frameSize); // 保留一点后缀
        startSample = Math.Max(0, startSample);

        if (startSample > 0 || endSample < samples.Length)
        {
            var trimmed = new float[endSample - startSample];
            Array.Copy(samples, startSample, trimmed, 0, trimmed.Length);
            Console.WriteLine($"[WhisperSTT] 静音裁剪: {samples.Length} -> {trimmed.Length} samples (firstRMS={frameRms[first]:F4}, lastRMS={frameRms[last]:F4})");
            samples = trimmed;
        }
    }

    private static float[] Convert16BitPcmToFloat(byte[] audioBytes)
    {
        var sampleCount = audioBytes.Length / 2;
        var floats = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            // 16-bit PCM is little-endian signed short
            short sample = (short)(audioBytes[i * 2] | (audioBytes[i * 2 + 1] << 8));
            floats[i] = sample / 32768f;
        }

        return floats;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _waveIn?.Dispose();
            _audioStream?.Dispose();
            _processor?.Dispose();
            _whisperFactory?.Dispose();
        }
    }
}
