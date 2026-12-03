"""Synthesises the game's own sounds: engine, gun, zombies, garage door and the fight music.

Run from the repository root:
    python Tools/make_sounds.py
"""

import os
import wave

import numpy as np

RATE = 44100
OUT = os.path.join("Assets", "Game", "Audio")
RNG = np.random.default_rng(7)


def t(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def noise(n):
    return RNG.uniform(-1, 1, n)


def lowpass(x, cutoff):
    """One pole low pass; cutoff may be a number or an array of the same length."""
    a = np.broadcast_to(1 - np.exp(-2 * np.pi * np.asarray(cutoff) / RATE), x.shape)
    y = np.empty_like(x)
    state = 0.0
    for i in range(len(x)):
        state += a[i] * (x[i] - state)
        y[i] = state
    return y


def sweep(f0, f1, seconds, curve=1.0):
    x = t(seconds)
    f = f0 + (f1 - f0) * (x / seconds) ** curve
    return np.sin(2 * np.pi * np.cumsum(f) / RATE)


def decay(seconds, k):
    return np.exp(-t(seconds) * k)


def fit(x, attack=0.002, release=0.01):
    a, r = int(RATE * attack), int(RATE * release)
    x = x.copy()
    x[:a] *= np.linspace(0, 1, a)
    x[-r:] *= np.linspace(1, 0, r)
    return x


def save(name, x, peak=0.89):
    x = x / max(1e-6, np.max(np.abs(x))) * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(len(x) / RATE, 2), "s")


def engine_tone(rpm, seconds):
    """A V8-ish rumble: firing pulses through a soft clipper. rpm is the firing frequency in Hz."""
    rpm = np.broadcast_to(rpm, t(seconds).shape)
    phase = np.cumsum(rpm) / RATE
    x = (np.sin(2 * np.pi * phase) + 0.6 * np.sin(4 * np.pi * phase + 0.4)
         + 0.5 * np.sin(np.pi * phase) + 0.25 * np.sin(6 * np.pi * phase))
    pulses = np.maximum(0, np.sin(2 * np.pi * phase)) ** 4
    x += lowpass(noise(len(x)), 900) * pulses * 2.2
    return np.tanh(x * 1.1)


def engine_loop():
    seconds = 2.0
    # whole numbers of cycles of every partial, so the loop has no seam
    x = engine_tone(54.0, seconds + 0.2)
    n, fade = int(RATE * seconds), int(RATE * 0.2)
    head = x[:n].copy()
    k = np.linspace(0, 1, fade)
    head[:fade] = head[:fade] * k + x[n:n + fade] * (1 - k)
    save("engine_loop", lowpass(head, 1400), 0.7)


def engine_start():
    seconds = 1.2
    x = t(seconds)
    rpm = np.interp(x, [0, 0.12, 0.45, 0.8, 1.2], [22, 38, 128, 70, 58])
    level = np.interp(x, [0, 0.08, 0.35, 0.8, 1.2], [0.2, 0.7, 1.0, 0.7, 0.0])
    save("engine_start", fit(lowpass(engine_tone(rpm, seconds), 2200) * level, 0.01, 0.05), 0.85)


def shot():
    s = 0.16
    body = sweep(210, 55, s, 0.5) * decay(s, 28)
    crack = lowpass(noise(len(body)), 5200) * decay(s, 60)
    save("shot", fit(np.tanh((body * 1.2 + crack * 1.5) * 1.4), 0.0005), 0.8)


def hit():
    s = 0.09
    x = lowpass(noise(int(RATE * s)), 1800) * decay(s, 55) + sweep(320, 140, s) * decay(s, 45) * 0.7
    save("hit", fit(x, 0.001), 0.75)


def kill():
    s = 0.26
    wet = lowpass(noise(int(RATE * s)), np.linspace(2600, 300, int(RATE * s)))
    wet *= decay(s, 14) * (1 + 0.8 * np.sin(2 * np.pi * 38 * t(s)))
    pop = sweep(420, 90, s, 0.4) * decay(s, 22)
    groan = np.tanh(sweep(150, 70, s) * 3) * decay(s, 11) * 0.35
    save("kill", fit(wet * 1.2 + pop + groan, 0.001), 0.85)


def car_hit():
    s = 0.4
    thump = sweep(120, 40, s, 0.5) * decay(s, 13)
    metal = sum(np.sin(2 * np.pi * f * t(s)) * decay(s, k) for f, k in ((410, 18), (655, 22), (1130, 30)))
    dirt = lowpass(noise(int(RATE * s)), 1500) * decay(s, 20)
    save("car_hit", fit(np.tanh(thump * 1.6 + metal * 0.22 + dirt), 0.001), 0.9)


def explosion():
    s = 1.3
    n = int(RATE * s)
    rumble = lowpass(noise(n), np.linspace(2400, 110, n)) * decay(s, 3.2) * 3
    boom = sweep(95, 28, s, 0.4) * decay(s, 4)
    save("explosion", fit(np.tanh(rumble + boom * 1.4), 0.001, 0.1), 0.95)


def clank(seconds, base):
    return sum(np.sin(2 * np.pi * base * m * t(seconds)) * decay(seconds, k)
               for m, k in ((1.0, 16), (2.31, 22), (3.9, 30), (5.4, 38)))


def door(name, seconds, f0, f1, slam):
    n = int(RATE * seconds)
    rattle = lowpass(noise(n), 1900) * (0.35 + 0.65 * (np.sin(2 * np.pi * np.cumsum(np.linspace(f0, f1, n)) / RATE) > 0.2))
    motor = np.tanh(sweep(f0 * 4, f1 * 4, seconds) * 2) * 0.25
    x = (rattle + motor) * np.interp(t(seconds), [0, 0.05, seconds * 0.8, seconds], [0, 0.8, 0.8, 0.1 if slam else 0])
    if slam:
        end = 0.35
        hit_ = clank(end, 150) * 0.8 + sweep(110, 45, end) * decay(end, 15) * 2.2
        x = np.concatenate([x, np.zeros(int(RATE * 0.12))])
        start = n - int(RATE * 0.02)
        x = np.concatenate([x, np.zeros(max(0, start + len(hit_) - len(x)))])
        x[start:start + len(hit_)] += hit_
    save(name, fit(np.tanh(x), 0.003, 0.03), 0.85 if slam else 0.6)


def note(freq, seconds, kind, k):
    x = t(seconds)
    if kind == "bass":
        y = np.tanh((np.sin(2 * np.pi * freq * x) + 0.45 * np.sin(4 * np.pi * freq * x)) * 2.2)
    elif kind == "pluck":
        y = 2 * np.abs(2 * ((freq * x) % 1) - 1) - 1
    else:
        y = sum(2 * ((freq * d * x) % 1) - 1 for d in (0.995, 1.0, 1.006)) / 3
    return fit(y * np.exp(-x * k), 0.004, 0.02)


def music():
    """Eight bars of a driving minor loop, 132 BPM."""
    beat = 60 / 132
    bar = beat * 4
    out = np.zeros(int(RATE * bar * 8) + RATE)

    def add(at, y, gain):
        i = int(RATE * at)
        out[i:i + len(y)] += y * gain

    def midi(m):
        return 440 * 2 ** ((m - 69) / 12)

    roots = [40, 40, 36, 38, 40, 40, 43, 38]
    lead = [[64, 67, 71, 67], [64, 67, 72, 71], [64, 67, 72, 67], [66, 69, 74, 69]] * 2
    kick = sweep(130, 42, 0.18, 0.4) * decay(0.18, 20)
    snare = fit(lowpass(noise(int(RATE * 0.16)), 4800) * decay(0.16, 24) + sweep(220, 160, 0.16) * decay(0.16, 30))
    hat = noise(int(RATE * 0.04))
    hat = fit((hat - lowpass(hat, 6000)) * decay(0.04, 90))

    for b, root in enumerate(roots):
        start = b * bar
        for step in range(8):
            at = start + step * beat / 2
            add(at, note(midi(root + (12 if step in (3, 7) else 0)), beat / 2 * 0.92, "bass", 4), 0.34)
            add(at, hat, 0.16 if step % 2 else 0.09)
        for q in range(4):
            add(start + q * beat, kick, 0.75)
            if q % 2:
                add(start + q * beat, snare, 0.38)
        for m in (root + 12, root + 19, root + 24):
            add(start, lowpass(note(midi(m), bar * 0.96, "saw", 0.7), 1500), 0.12)
        if b >= 2:
            for i, m in enumerate(lead[b]):
                add(start + i * beat + beat / 2, note(midi(m), beat * 0.42, "pluck", 9), 0.17)

    n = int(RATE * bar * 8)
    out[:len(out) - n] += out[n:]
    save("music", np.tanh(out[:n] * 1.05), 0.75)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    engine_loop()
    engine_start()
    shot()
    hit()
    kill()
    car_hit()
    explosion()
    door("door_close", 0.3, 24, 34, True)
    door("door_open", 0.45, 20, 40, False)
    music()
