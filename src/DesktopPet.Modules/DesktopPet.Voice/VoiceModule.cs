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

        var mimoApiKey = voiceConfig.MimoTtsApiKey?.Replace("\r", "").Replace("\n", "").Trim() ?? "";

        // Token Plan keys (tp- prefix) require the token-plan-cn endpoint
        if (mimoApiKey.StartsWith("tp-") && voiceConfig.MimoTtsBaseUrl == "https://api.xiaomimimo.com/v1")
        {
            voiceConfig.MimoTtsBaseUrl = "https://token-plan-cn.xiaomimimo.com/v1";
            Console.WriteLine("[Voice] Token Plan key detected — using token-plan-cn endpoint");
        }

        if (voiceConfig.MimoTtsEnabled && !string.IsNullOrWhiteSpace(mimoApiKey))
        {
            MiMoTtsService = new MiMoTtsService(
                mimoApiKey,
                voiceConfig.MimoTtsBaseUrl,
                voiceConfig.MimoTtsTimeoutSeconds);
            Console.WriteLine($"[Voice] MiMo TTS available: yes, KeyLen={mimoApiKey.Length}, BaseUrl={voiceConfig.MimoTtsBaseUrl}");
        }
        else if (voiceConfig.MimoTtsEnabled)
        {
            Console.WriteLine("[Voice] MiMo TTS available: no (empty API key) — will use Windows TTS");
        }
        else
        {
            Console.WriteLine("[Voice] MiMo TTS disabled in config — using Windows TTS");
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
