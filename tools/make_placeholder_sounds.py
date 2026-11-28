"""Makes rough placeholder sounds (dice roll, scale settle). Replace with real recordings later:
just drop files with the same names into GoldenSprings/Sounds."""
import wave
import numpy as np

SR = 44100
rng = np.random.default_rng(7)

def save(name, data):
    data = data / max(1e-9, np.abs(data).max()) * 0.8
    with wave.open(f"GoldenSprings/Sounds/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((data * 32767).astype(np.int16).tobytes())

def click(freq, dur, decay):
    t = np.arange(int(SR * dur)) / SR
    noise = rng.standard_normal(len(t))
    tone = np.sin(2 * np.pi * freq * t)
    return (0.6 * noise + 0.4 * tone) * np.exp(-t * decay)

def lowpass(x, k):
    return np.convolve(x, np.ones(k) / k, mode="same")

# Dice: a rattle in a cup (dense soft clicks), then a few spaced tumbles that die away.
out = np.zeros(int(SR * 1.3))
for i in range(40):  # rattle
    at = int(SR * rng.uniform(0.0, 0.55))
    c = lowpass(click(rng.uniform(500, 900), 0.03, 140), 6) * rng.uniform(0.2, 0.5)
    out[at:at + len(c)] += c[: len(out) - at]
at = 0.58
for gap, amp in [(0, 1.0), (0.13, 0.8), (0.22, 0.6), (0.29, 0.4), (0.34, 0.25)]:
    s = int(SR * (at + gap))
    c = lowpass(click(rng.uniform(900, 1300), 0.05, 90), 4) * amp
    out[s:s + len(c)] += c[: len(out) - s]
save("dice-roll", out)

# Scale settle: two bright brass clinks, then a small settling rattle.
out = np.zeros(int(SR * 1.0))
def clink(at, f, amp):
    t = np.arange(int(SR * 0.5)) / SR
    tone = sum(np.sin(2 * np.pi * f * m * t) * a for m, a in [(1, 1), (2.76, .5), (5.4, .25)])
    s = int(SR * at)
    out[s:s + len(t)] += tone * np.exp(-t * 11) * amp
clink(0.0, 1650, 1.0)
clink(0.16, 1400, 0.8)
for gap, amp in [(0.34, .3), (0.42, .2), (0.49, .12)]:
    clink(gap, 2000, amp)
save("scale-settle", out)
