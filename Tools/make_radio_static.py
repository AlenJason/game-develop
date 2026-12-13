"""Usage: python3 Tools/make_radio_static.py Assets/BreakoutIsle/Audio/Ambience/radio_static.wav
Seamless 6 s loop of handheld-radio static: band-passed hiss with squelch swells, a garbled 'voice' and a roger beep."""
import sys, wave
import numpy as np
SR, SECONDS = 22050, 6.0
rng = np.random.default_rng(7)
n = int(SR * SECONDS)
t = np.arange(n) / SR

def bandpass(x, lo, hi):
    f = np.fft.rfft(x); freqs = np.fft.rfftfreq(len(x), 1 / SR)
    f[(freqs < lo) | (freqs > hi)] = 0
    return np.fft.irfft(f, len(x))   # FFT filtering is circular, so the loop stays seamless

hiss = bandpass(rng.standard_normal(n), 900, 5200)
hiss /= np.abs(hiss).max()
swell = 0.55 + 0.25 * np.sin(2 * np.pi * t / SECONDS) + 0.2 * np.sin(2 * np.pi * 3 * t / SECONDS + 1.3)
crackle = (rng.random(n) < 0.0009) * rng.standard_normal(n) * 3.0
crackle = bandpass(crackle, 1500, 7000)

# garbled voice: a formant-ish buzz chopped into syllables, between 1.4 s and 3.6 s
voice = np.zeros(n)
pitch = 140 + 25 * np.sin(2 * np.pi * 0.9 * t)
buzz = np.sign(np.sin(2 * np.pi * np.cumsum(pitch) / SR))
syll = (np.sin(2 * np.pi * 5.5 * t) > 0.1).astype(float)
window = ((t > 1.4) & (t < 3.6)).astype(float)
voice = bandpass(buzz * syll * window, 500, 2600)
voice /= max(1e-9, np.abs(voice).max())

beep = np.zeros(n)
for start, freq in ((3.75, 1750), (3.86, 1250)):          # roger beep after the voice
    m = (t >= start) & (t < start + 0.09)
    beep[m] = np.sin(2 * np.pi * freq * t[m])

mix = 0.38 * hiss * swell + 0.25 * crackle + 0.32 * voice * (0.6 + 0.4 * hiss) + 0.22 * beep
mix = np.tanh(mix * 1.6) / np.tanh(1.6) * 0.8                # radio-speaker saturation
pcm = (mix * 32767).astype(np.int16)
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
print('ok', sys.argv[1])
