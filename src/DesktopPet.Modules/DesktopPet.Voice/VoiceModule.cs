using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Modules.DesktopPet.Voice.Services;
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
