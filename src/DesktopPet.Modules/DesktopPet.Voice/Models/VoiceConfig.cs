using System.Text.Json.Serialization;

namespace DesktopPet.Modules.DesktopPet.Voice.Models;

public class VoiceConfig
{
    [JsonPropertyName("SynthesisEnabled")]
    public bool TtsEnabled { get; set; } = true;

    [JsonPropertyName("RecognitionEnabled")]
    public bool SttEnabled { get; set; } = true;

    [JsonPropertyName("TTSVoice")]
    public string TtsVoiceName { get; set; } = string.Empty;

    public int TtsRate { get; set; } = 0;
    public int TtsVolume { get; set; } = 80;
    public bool AutoSpeakResponse { get; set; } = true;
    public string SttLanguage { get; set; } = "zh-CN";
    public bool PushToTalk { get; set; } = true;
    public int SilenceTimeoutSeconds { get; set; } = 8;

    // MiMo TTS settings
    [JsonPropertyName("MimoTtsEnabled")]
    public bool MimoTtsEnabled { get; set; } = true;

    [JsonPropertyName("MimoTtsTimeoutSeconds")]
    public int MimoTtsTimeoutSeconds { get; set; } = 15;

    [JsonPropertyName("MimoTtsApiKey")]
    public string MimoTtsApiKey { get; set; } = string.Empty;

    [JsonPropertyName("MimoTtsBaseUrl")]
    public string MimoTtsBaseUrl { get; set; } = "https://api.xiaomimimo.com/v1";
}
