using System.Speech.Synthesis;

namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public class WindowsTTSService : ITTSService, IDisposable
{
    private readonly SpeechSynthesizer _synthesizer;
    private bool _disposed;

    public bool IsSpeaking => _synthesizer.State == SynthesizerState.Speaking;
    public int Rate
    {
        get => _synthesizer.Rate;
        set => _synthesizer.Rate = Math.Clamp(value, -10, 10);
    }
    public int Volume
    {
        get => _synthesizer.Volume;
        set => _synthesizer.Volume = Math.Clamp(value, 0, 100);
    }

    public IReadOnlyList<VoiceInfo> AvailableVoices { get; }
    public VoiceInfo CurrentVoice { get; private set; }

    public WindowsTTSService()
    {
        _synthesizer = new SpeechSynthesizer();
        _synthesizer.SetOutputToDefaultAudioDevice();

        var voices = _synthesizer.GetInstalledVoices().Select(v =>
        {
            var info = v.VoiceInfo;
            return new VoiceInfo
            {
                Name = info.Name,
                Description = info.Description,
                Culture = info.Culture.Name,
                Gender = info.Gender.ToString()
            };
        }).ToList();

        AvailableVoices = voices;

        var current = _synthesizer.Voice;
        CurrentVoice = new VoiceInfo
        {
            Name = current.Name,
            Description = current.Description,
            Culture = current.Culture.Name,
            Gender = current.Gender.ToString()
        };
    }

    public Task SpeakAsync(string text)
    {
        var tcs = new TaskCompletionSource();
        EventHandler<SpeakCompletedEventArgs>? handler = null;
        handler = (_, _) =>
        {
            _synthesizer.SpeakCompleted -= handler;
            tcs.TrySetResult();
        };
        _synthesizer.SpeakCompleted += handler;
        _synthesizer.SpeakAsync(text);
        return tcs.Task;
    }

    public void Speak(string text)
    {
        _synthesizer.Speak(text);
    }

    public void Stop()
    {
        _synthesizer.SpeakAsyncCancelAll();
    }

    public bool TrySetVoice(string name)
    {
        try
        {
            _synthesizer.SelectVoice(name);
            var v = _synthesizer.Voice;
            CurrentVoice = new VoiceInfo
            {
                Name = v.Name,
                Description = v.Description,
                Culture = v.Culture.Name,
                Gender = v.Gender.ToString()
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _synthesizer.Dispose();
        }
    }
}
