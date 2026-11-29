"""Makes rough placeholder sounds for the sleep scene: snore-female, snore-male (seamless loops) and morning.
Replace with real recordings later: drop files with the same names into GoldenSprings/Sounds."""
import wave
import numpy as np

SR = 22050
rng = np.random.default_rng(11)


def save(name, data, peak=0.7):
    data = data / max(1e-9, np.abs(data).max()) * peak
    with wave.open(f"GoldenSprings/Sounds/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((data * 32767).astype(np.int16).tobytes())


def circ_filter(noise, lo, hi):
    """Band-pass by FFT. Filtering a whole loop this way keeps its ends seamless."""
    spec = np.fft.rfft(noise)
    freqs = np.fft.rfftfreq(len(noise), 1 / SR)
    spec[(freqs < lo) | (freqs > hi)] = 0
    return np.fft.irfft(spec, len(noise))


def snore(freq, depth):
    n = SR * 8
    t = np.arange(n) / SR
    out = np.zeros(n)
    for breath in range(2):  # two slow breaths in an 8 second loop
        start = breath * 4.0
        inhale = np.clip((t - (start + 0.3)) / 1.4, 0, 1)
        inhale = np.sin(np.pi * inhale) ** 2
        exhale = np.clip((t - (start + 2.1)) / 1.5, 0, 1)
        exhale = np.sin(np.pi * exhale) ** 2
        buzz = np.sign(np.sin(2 * np.pi * freq * t + 3 * np.sin(2 * np.pi * 6 * t))) * 0.5 + np.sin(2 * np.pi * freq * t)
        buzz = circ_filter(buzz * (0.6 + 0.4 * np.sin(2 * np.pi * 24 * t)), 40, 700)
        air = circ_filter(rng.standard_normal(n), 200, 1800)
        out += inhale * (depth * buzz + 0.5 * air) + exhale * 0.25 * air
    # crickets: bursts of a high tone, pulsed
    gate = (np.sin(2 * np.pi * 14 * t) > 0.3) * (np.sin(2 * np.pi * 1.0 * t + 1) > -0.2)
    crickets = 0.05 * np.sin(2 * np.pi * 4200 * t) * gate
    # the creek, far off
    creek = 0.12 * circ_filter(rng.standard_normal(n), 300, 2500)
    out = out / max(1e-9, np.abs(out).max()) * 0.55 + crickets + creek
    return out


save("snore-female", snore(105, 0.8))
save("snore-male", snore(62, 1.0))

# Morning: birds chirping, a few short rising and falling songs spread over about three seconds.
n = int(SR * 3.5)
out = np.zeros(n)
for _ in range(14):
    start = rng.uniform(0, 2.8)
    dur = rng.uniform(0.08, 0.22)
    f0 = rng.uniform(2200, 4200)
    sweep = rng.uniform(-900, 1400)
    t = np.arange(int(SR * dur)) / SR
    phase = 2 * np.pi * (f0 * t + 0.5 * sweep * t ** 2 / dur)
    chirp = np.sin(phase) * np.sin(np.pi * t / dur) * rng.uniform(0.3, 0.8)
    s = int(SR * start)
    out[s:s + len(chirp)] += chirp[: n - s]
fade = np.minimum(1, np.linspace(1, 0, n) * 4)
save("morning", out * fade, peak=0.6)
