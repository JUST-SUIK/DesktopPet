namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public interface ISTTService
{
    bool IsListening { get; }
    bool IsSupported { get; }
    event EventHandler<string>? PartialTranscript;
    event EventHandler<string>? FinalTranscript;
    event EventHandler<Exception>? ErrorOccurred;
    Task StartListeningAsync();
    Task<string> StopListeningAsync();
}
