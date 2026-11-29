"""Mixes real-level crickets under the snore loops. Usage: add_crickets.py CRICKETS_AUDIO
The cricket recording is very quiet, so it is levelled on its own first, then laid under each
snore at a fixed distance below the snore's own level. The crickets are crossfaded so the loop is seamless."""
import subprocess, sys, wave
import numpy as np

SR = 44100
SOUNDS = "golden-springs/GoldenSprings/Sounds"
BELOW_DB = {"snore-male": 8.0, "snore-female": 4.0}  # crickets sit this far under the snore's RMS


def decode(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64)


def rms(x):
    return np.sqrt(np.mean(x ** 2))


def crickets_for(src, n, fade=SR):
    """n samples of crickets that loop without a seam."""
    need = n + fade
    out = src.copy()
    while len(out) < need:  # tile with a crossfade at each join
        ramp = np.linspace(0, 1, fade)
        join = out[-fade:] * (1 - ramp) + src[:fade] * ramp
        out = np.concatenate([out[:-fade], join, src[fade:]])
    out = out[:need]
    ramp = np.linspace(0, 1, fade)
    body = out[:n].copy()
    body[:fade] = body[:fade] * ramp + out[n:need] * (1 - ramp)  # tail leads back into the head
    return body


crick = decode(sys.argv[1])
crick = crick / rms(crick)
for name, below in BELOW_DB.items():
    path = f"{SOUNDS}/{name}.wav"
    with wave.open(path) as w:
        assert w.getframerate() == SR and w.getnchannels() == 1
        snore = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float64) / 32768
    c = crickets_for(crick, len(snore))
    c = c * rms(snore) * 10 ** (-below / 20)
    mix = snore + c
    peak = np.abs(mix).max()
    if peak > 0.89:
        mix *= 0.89 / peak
    print(name, "snore rms %.1f dB" % (20 * np.log10(rms(snore))), "crickets rms %.1f dB" % (20 * np.log10(rms(c))),
          "mix peak %.2f" % np.abs(mix).max())
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(mix, -1, 1) * 32767).astype(np.int16).tobytes())
