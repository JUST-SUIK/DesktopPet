using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesktopPet.Modules.DesktopPet.Voice.Services;

public class MiMoTtsService : IMiMoTtsService, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _baseUrl;
    private readonly int _timeoutSeconds;
    private bool _disposed;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(_apiKey);

    public MiMoTtsService(string apiKey, string baseUrl, int timeoutSeconds = 15)
    {
        _apiKey = apiKey;
        _baseUrl = baseUrl;
        _timeoutSeconds = timeoutSeconds;

        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("api-key", _apiKey);
        _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
    }

    public async Task<byte[]?> SynthesizeAsync(string text, string voicePrompt)
    {
        if (!IsAvailable)
            return null;

        var requestBody = new
        {
            model = "mimo-v2.5-tts-voicedesign",
            messages = new[]
            {
                new { role = "user", content = voicePrompt },
                new { role = "assistant", content = text }
            },
            audio = new { format = "wav" }
        };

        try
        {
            Console.WriteLine($"[MiMoTts] Synthesizing: textLen={text.Length}, url={_baseUrl}/chat/completions, keyLen={_apiKey.Length}");

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"{_baseUrl}/chat/completions", content);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[MiMoTts] API error HTTP {(int)response.StatusCode}: {errorBody}");
                return null;
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<MiMoTtsResponse>(responseJson);

            var firstChoice = result?.Choices?.FirstOrDefault();
            if (firstChoice?.Message?.Audio?.Data == null)
            {
                Console.WriteLine("[MiMoTts] No audio data in response");
                return null;
            }

            var audioBytes = Convert.FromBase64String(firstChoice.Message.Audio.Data);
            Console.WriteLine($"[MiMoTts] OK: {audioBytes.Length} WAV bytes");
            return audioBytes;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MiMoTts] Failed: {ex.GetType().Name}: {ex.Message}");
            if (ex.InnerException != null)
                Console.WriteLine($"[MiMoTts] Inner: {ex.InnerException.Message}");
            return null;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _httpClient.Dispose();
        }
    }
}

// Response DTOs
internal class MiMoTtsResponse
{
    [JsonPropertyName("choices")]
    public List<MiMoTtsChoice> Choices { get; set; } = new();
}

internal class MiMoTtsChoice
{
    [JsonPropertyName("message")]
    public MiMoTtsMessage Message { get; set; } = new();
}

internal class MiMoTtsMessage
{
    [JsonPropertyName("audio")]
    public MiMoTtsAudio? Audio { get; set; }
}

internal class MiMoTtsAudio
{
    [JsonPropertyName("data")]
    public string Data { get; set; } = string.Empty;
}
