namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public interface ITTSService
{
    bool IsSpeaking { get; }
    IReadOnlyList<VoiceInfo> AvailableVoices { get; }
    VoiceInfo CurrentVoice { get; }
    int Rate { get; set; }
    int Volume { get; set; }
    Task SpeakAsync(string text);
    void Speak(string text);
    void Stop();
    bool TrySetVoice(string name);
}

public class VoiceInfo
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Culture { get; init; } = string.Empty;
    public string Gender { get; init; } = string.Empty;
}
