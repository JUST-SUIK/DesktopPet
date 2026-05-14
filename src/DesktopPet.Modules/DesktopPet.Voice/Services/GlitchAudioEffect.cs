namespace DesktopPet.Modules.DesktopPet.Voice.Services;

/// <summary>
/// Applies Ordis glitch audio effects: pitch shift, electrical crackle overlay, echo.
/// Stub implementation — full DSP requires NAudio integration (follow-up task).
/// </summary>
public class GlitchAudioEffect
{
    /// <summary>
    /// Apply glitch audio post-processing to WAV bytes.
    /// Returns modified WAV bytes.
    /// </summary>
    public byte[] ApplyGlitch(byte[] wavBytes, double intensity = 0.5)
    {
        // Stub: pass through unchanged.
        // Full implementation: pitch shift (-5 semitones glitch portion),
        // electrical crackle overlay, echo on last syllables.
        return wavBytes;
    }

    /// <summary>
    /// Generate standalone static crackle WAV for glitch transition.
    /// </summary>
    public byte[] GenerateCrackleTransition(double durationMs = 40)
    {
        var sampleRate = 22050;
        var samples = (int)(sampleRate * durationMs / 1000);
        var dataSize = samples * 2; // 16-bit mono
        var wavSize = 44 + dataSize;

        var wav = new byte[wavSize];
        // RIFF header
        wav[0] = (byte)'R'; wav[1] = (byte)'I'; wav[2] = (byte)'F'; wav[3] = (byte)'F';
        BitConverter.GetBytes(wavSize - 8).CopyTo(wav, 4);
        wav[8] = (byte)'W'; wav[9] = (byte)'A'; wav[10] = (byte)'V'; wav[11] = (byte)'E';
        // fmt chunk
        wav[12] = (byte)'f'; wav[13] = (byte)'m'; wav[14] = (byte)'t'; wav[15] = (byte)' ';
        BitConverter.GetBytes(16).CopyTo(wav, 16);         // chunk size
        BitConverter.GetBytes((short)1).CopyTo(wav, 20);   // PCM
        BitConverter.GetBytes((short)1).CopyTo(wav, 22);   // mono
        BitConverter.GetBytes(sampleRate).CopyTo(wav, 24);
        BitConverter.GetBytes(sampleRate * 2).CopyTo(wav, 28);
        BitConverter.GetBytes((short)2).CopyTo(wav, 32);   // block align
        BitConverter.GetBytes((short)16).CopyTo(wav, 34);  // bits per sample
        // data chunk
        wav[36] = (byte)'d'; wav[37] = (byte)'a'; wav[38] = (byte)'t'; wav[39] = (byte)'a';
        BitConverter.GetBytes(dataSize).CopyTo(wav, 40);
        // Silence filled by default

        return wav;
    }
}
