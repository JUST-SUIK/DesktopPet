"""
Ordis Glitch Voice Demo Generator
Generates a TTS audio sample demonstrating:
  1. Normal Ordis voice (fast, higher pitch, eager)
  2. Glitch static burst
  3. Dark/aggressive voice (lower, slower, louder, static overlay)
  4. Recovery to normal

Usage: python generate_glitch_demo.py
Output: preview/ordis_glitch_demo.wav
"""

import io
import os
import wave
import numpy as np

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUTPUT = os.path.join(SCRIPT_DIR, "ordis_glitch_demo.wav")
SAMPLE_RATE = 22050

# --- TTS: generate speech WAV using Windows SAPI via pyttsx3 ---
def tts_speak(text, rate=0, volume=1.0):
    """Generate WAV bytes for given text using Windows TTS."""
    import pyttsx3
    engine = pyttsx3.init()
    engine.setProperty('rate', rate)     # words per minute, default ~200
    engine.setProperty('volume', volume)  # 0.0 - 1.0

    # Save to temp file
    tmp = os.path.join(SCRIPT_DIR, "_tts_tmp.wav")
    engine.save_to_file(text, tmp)
    engine.runAndWait()

    # Read back
    with wave.open(tmp, 'rb') as wf:
        n_channels = wf.getnchannels()
        sampwidth = wf.getsampwidth()
        framerate = wf.getframerate()
        n_frames = wf.getnframes()
        audio = np.frombuffer(wf.readframes(n_frames), dtype=np.int16)

    os.remove(tmp)

    # Resample to target rate if needed
    if framerate != SAMPLE_RATE:
        from scipy import signal
        audio = signal.resample(audio, int(len(audio) * SAMPLE_RATE / framerate)).astype(np.int16)

    # Convert stereo to mono
    if n_channels == 2:
        audio = audio.reshape(-1, 2).mean(axis=1).astype(np.int16)

    return audio.astype(np.float32) / 32768.0


def generate_noise(duration_sec, amplitude=0.04):
    """Generate sparse electrical crackle (soft pops, not harsh white noise)."""
    n_samples = int(SAMPLE_RATE * duration_sec)
    impulse_count = max(1, int(duration_sec * 6))
    audio = np.zeros(n_samples, dtype=np.float32)
    positions = np.random.choice(n_samples, size=impulse_count, replace=False)
    audio[positions] = np.random.uniform(-1, 1, impulse_count)
    from scipy import signal
    b, a = signal.butter(2, 0.15, 'low')
    filtered = signal.lfilter(b, a, audio)
    return np.clip(filtered * amplitude, -1, 1).astype(np.float32)


def generate_static_burst(duration_sec=0.04, amplitude=0.10):
    """Short sparse electrical crackle burst (soft texture, not harsh static)."""
    n_samples = int(SAMPLE_RATE * duration_sec)
    impulse_count = max(1, int(duration_sec * 80))
    audio = np.zeros(n_samples, dtype=np.float32)
    positions = np.random.choice(n_samples, size=impulse_count, replace=False)
    audio[positions] = np.random.uniform(-1, 1, impulse_count)
    from scipy import signal
    b, a = signal.butter(2, 0.12, 'low')
    filtered = signal.lfilter(b, a, audio)
    env = np.exp(-np.linspace(0, 4, n_samples))
    return np.clip(filtered * env * amplitude, -1, 1).astype(np.float32)


def pitch_shift(audio, semitones):
    """Shift pitch by semitones using resampling trick."""
    if semitones == 0:
        return audio
    factor = 2.0 ** (semitones / 12.0)
    from scipy import signal
    n = int(len(audio) / factor)
    stretched = signal.resample(audio, n)
    if len(stretched) < len(audio):
        stretched = np.pad(stretched, (0, len(audio) - len(stretched)))
    else:
        stretched = stretched[:len(audio)]
    return stretched.astype(np.float32)


def time_stretch(audio, factor):
    """Change speed without changing pitch (simple overlap-add)."""
    if factor == 1.0:
        return audio
    from scipy import signal
    n = int(len(audio) * factor)
    stretched = signal.resample(audio, n)
    return stretched.astype(np.float32)


def apply_echo(audio, delay_ms=50, decay=0.4):
    """Add a single echo tap."""
    delay_samples = int(SAMPLE_RATE * delay_ms / 1000)
    result = np.copy(audio)
    echo = np.roll(audio, delay_samples) * decay
    echo[:delay_samples] = 0
    return np.clip(result + echo, -1, 1).astype(np.float32)


def main():
    print("Generating Ordis Glitch Voice Demo...")
    segments = []
    sr = SAMPLE_RATE

    # --- Segment 1: Normal voice ---
    print("  1. Normal voice: 'Operator，你的效率——'")
    normal = tts_speak("Operator，你的效率", rate=220, volume=0.9)
    # Slightly higher pitch
    normal = pitch_shift(normal, 1.5)
    # Add trailing pause (the "——" gap)
    pause1 = np.zeros(int(sr * 0.15), dtype=np.float32)
    segments.append(normal)
    segments.append(pause1)

    # --- Segment 2: Static burst (glitch transition) ---
    print("  2. Static burst (glitch transition)")
    static_in = generate_static_burst(0.04, 0.10)
    segments.append(static_in)

    # --- Segment 3: Dark/aggressive voice ---
    print("  3. Dark voice: '令人愤怒'")
    dark = tts_speak("令人愤怒", rate=160, volume=1.0)
    # Lower pitch (deeper)
    dark = pitch_shift(dark, -5.0)
    # Slow down
    dark = time_stretch(dark, 1.25)
    # Louder
    dark = dark * 1.3
    # Add static noise overlay
    noise_overlay = generate_noise(len(dark) / sr, 0.04)
    dark = np.clip(dark + noise_overlay, -1, 1)
    # Add echo on last part
    dark = apply_echo(dark, 50, 0.25)
    segments.append(dark)

    # --- Segment 4: Static decay ---
    print("  4. Static decay (glitch exit)")
    static_out = generate_static_burst(0.03, 0.08)
    segments.append(static_out)

    # --- Segment 5: Recovery voice ---
    print("  5. Recovery: '——Ordis 建议你休息'")
    pause2 = np.zeros(int(sr * 0.1), dtype=np.float32)
    recover = tts_speak("Ordis 建议你休息", rate=210, volume=0.9)
    recover = pitch_shift(recover, 1.5)
    segments.append(pause2)
    segments.append(recover)

    # Concatenate
    full = np.concatenate(segments)
    full = np.clip(full * 0.95, -1, 1)

    # Normalize
    peak = np.max(np.abs(full))
    if peak > 0:
        full = full / peak * 0.95

    # Write WAV
    full_int16 = (full * 32767).astype(np.int16)

    with wave.open(OUTPUT, 'wb') as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(full_int16.tobytes())

    duration = len(full) / sr
    print(f"\nDone: {OUTPUT}")
    print(f"  Duration: {duration:.1f}s | Sample rate: {sr}Hz | Format: 16-bit mono WAV")
    print(f"  File size: {os.path.getsize(OUTPUT) / 1024:.0f} KB")


if __name__ == "__main__":
    main()
