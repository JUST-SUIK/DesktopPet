namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public interface IMiMoTtsService
{
    bool IsAvailable { get; }
    Task<byte[]?> SynthesizeAsync(string text, string voicePrompt);
}
