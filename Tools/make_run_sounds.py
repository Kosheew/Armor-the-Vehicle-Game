"""Synthesises the sounds of the run content: weapons, zombie kinds, bosses, and one fight loop per biome.

Run from the repository root (needs numpy):
    python Tools/make_run_sounds.py
"""

import numpy as np

from make_sounds import RATE, clank, decay, fit, lowpass, noise, note, save, sweep, t


def size(seconds):
    return int(RATE * seconds)


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def growl(f0, f1, seconds, rasp, tone):
    """A throat: a saw with a rough tremolo and breath, dulled by a moving filter."""
    x = t(seconds)
    phase = np.cumsum(np.linspace(f0, f1, len(x))) / RATE
    voice = sum(2 * ((phase * d) % 1) - 1 for d in (0.99, 1.0, 1.013, 0.5)) / 4
    voice *= 0.6 + 0.4 * np.sin(2 * np.pi * rasp * x + 2 * np.sin(2 * np.pi * 5 * x))
    return lowpass(np.tanh(voice * 3) + noise(len(x)) * 0.35, np.linspace(tone, tone * 0.35, len(x)))


def shotgun_shot():
    s = 0.42
    boom = sweep(170, 38, s, 0.4) * decay(s, 13)
    crack = lowpass(noise(size(s)), np.linspace(6500, 500, size(s))) * decay(s, 17)
    pump = np.zeros(size(s))
    for at, base in ((0.24, 900), (0.32, 700)):
        click = clank(0.06, base) * decay(0.06, 40) * 0.12
        pump[size(at):size(at) + len(click)] += click
    save("shotgun_shot", fit(np.tanh((boom * 1.6 + crack * 2.2) * 1.5) + pump, 0.0005), 0.9)


def rocket_shot():
    s = 0.6
    n = size(s)
    thump = sweep(140, 45, s, 0.4) * decay(s, 16)
    hiss = lowpass(noise(n), np.linspace(1200, 5200, n)) * np.interp(t(s), [0, 0.06, 0.25, s], [0.2, 1, 0.6, 0])
    save("rocket_shot", fit(np.tanh(thump * 1.6 + hiss * 1.5), 0.001, 0.05), 0.85)


def blast():
    s = 0.7
    n = size(s)
    rumble = lowpass(noise(n), np.linspace(3600, 160, n)) * decay(s, 6.5) * 2.6
    boom = sweep(130, 34, s, 0.35) * decay(s, 7)
    save("blast", fit(np.tanh(rumble + boom * 1.6), 0.0008, 0.06), 0.92)


def shield_hit():
    s = 0.14
    save("shield_hit", fit(clank(s, 620) * decay(s, 12) + highpass(noise(size(s)), 3000) * decay(s, 90) * 0.5, 0.0005), 0.7)


def shield_break():
    s = 0.6
    x = clank(s, 330) * 0.9 + clank(s, 505) * 0.6
    for at in (0.05, 0.11, 0.16, 0.24, 0.33):
        shard = clank(0.2, 900 + 2600 * at) * 0.45
        x[size(at):size(at) + len(shard)] += shard
    x += highpass(noise(size(s)), 2500) * decay(s, 20) * 0.5
    save("shield_break", fit(np.tanh(x * 1.2), 0.0005, 0.05), 0.85)


def scream():
    s = 0.95
    x = t(s)
    pitch = np.interp(x, [0, 0.12, 0.6, s], [520, 1050, 900, 480]) * (1 + 0.035 * np.sin(2 * np.pi * 27 * x))
    phase = np.cumsum(pitch) / RATE
    voice = np.tanh((np.sin(2 * np.pi * phase) + 0.7 * np.sin(4 * np.pi * phase) + 0.4 * np.sin(3 * np.pi * phase)) * 1.8)
    air = highpass(noise(len(x)), 1500) * 0.35
    level = np.interp(x, [0, 0.08, 0.6, s], [0, 1, 0.8, 0])
    save("scream", fit(lowpass(voice + air, 3800) * level), 0.75)


def spit():
    s = 0.24
    wet = lowpass(noise(size(s)), np.linspace(700, 3200, size(s))) * np.interp(t(s), [0, 0.05, s], [0, 1, 0])
    save("spit", fit(wet * (1 + 0.7 * np.sin(2 * np.pi * 52 * t(s))) + sweep(180, 460, s) * decay(s, 20) * 0.4), 0.75)


def swarm_burst():
    s = 0.55
    x = lowpass(noise(size(s)), np.linspace(3000, 250, size(s))) * decay(s, 9) * 1.6 + sweep(260, 50, s, 0.4) * decay(s, 10)
    for i, at in enumerate((0.1, 0.17, 0.25, 0.32)):
        squeak = sweep(620 + 130 * i, 980 + 130 * i, 0.09) * decay(0.09, 25) * 0.45
        x[size(at):size(at) + len(squeak)] += squeak
    save("swarm_burst", fit(np.tanh(x), 0.001, 0.05), 0.85)


def boss_roar():
    s = 1.7
    level = np.interp(t(s), [0, 0.18, 0.9, s], [0, 1, 0.85, 0])
    save("boss_roar", fit(np.tanh((growl(88, 46, s, 31, 2400) * 2 + sweep(60, 34, s) * 0.5) * level), 0.01, 0.08), 0.95)


def boss_windup():
    s = 0.8
    x = t(s)
    pulse = np.where((x * 7.5) % 1 < 0.55, 1.0, 0.25)
    tone = np.tanh((np.sin(2 * np.pi * 330 * x) + np.sin(2 * np.pi * 349 * x)) * 1.5) * pulse * 0.5
    level = np.linspace(0.45, 1, len(x))
    save("boss_windup", fit(lowpass(tone + growl(50, 95, s, 24, 1600), 2600) * level, 0.01, 0.05), 0.8)


def boss_stagger():
    s = 0.8
    x = clank(s, 210) * 1.1 + growl(120, 55, s, 19, 1500) * np.interp(t(s), [0, 0.05, s], [0, 1, 0])
    save("boss_stagger", fit(np.tanh(x + sweep(130, 40, s, 0.5) * decay(s, 9)), 0.001, 0.08), 0.9)


def midi(m):
    return 440 * 2 ** ((m - 69) / 12)


def bell(freq, seconds):
    x = t(seconds)
    y = sum(g * np.sin(2 * np.pi * freq * m * x) * np.exp(-x * k) for m, g, k in ((1, 1, 4), (2.76, 0.4, 7), (5.4, 0.18, 12)))
    return fit(y, 0.002, 0.02)


def loop(name, bpm, roots, lead, voice, bass, kick, snare, hat, pad=0.12, cutoff=1500, drive=1.05, lead_gain=0.17):
    """One bar per root. bass/kick/snare/hat are 16-step strings: '.' rest, 'x' hit, 'o' bass an octave up.
    lead holds one bar of 8 steps (semitones over the root, None = rest) for every root, reused in turn."""
    bar = 240 / bpm
    step = bar / 16
    n = size(bar * len(roots))
    out = np.zeros(n + 2 * RATE)

    def add(at, y, gain):
        i = size(at)
        out[i:i + len(y)] += y * gain

    kick_ = sweep(135, 40, 0.2, 0.4) * decay(0.2, 18)
    snare_ = fit(lowpass(noise(size(0.17)), 5200) * decay(0.17, 22) + sweep(230, 160, 0.17) * decay(0.17, 28))
    hat_ = fit(highpass(noise(size(0.04)), 6000) * decay(0.04, 90))

    for b, root in enumerate(roots):
        start = b * bar
        for i in range(16):
            at = start + i * step
            if bass[i] != ".":
                add(at, note(midi(root + (12 if bass[i] == "o" else 0)), step * 1.8, "bass", 5), 0.32)
            if kick[i] == "x":
                add(at, kick_, 0.75)
            if snare[i] == "x":
                add(at, snare_, 0.38)
            if hat[i] == "x":
                add(at, hat_, 0.09 if i % 4 == 0 else 0.15)
        if pad > 0:
            for m in (root + 12, root + 19, root + 24):
                add(start, lowpass(note(midi(m), bar * 0.96, "saw", 0.7), cutoff), pad)
        phrase = lead[b % len(lead)]
        for i, up in enumerate(phrase):
            if up is None:
                continue
            tone = bell(midi(root + 24 + up), step * 6) if voice == "bell" else note(midi(root + 24 + up), step * 1.7, voice, 7)
            add(start + i * step * 2, tone, lead_gain)

    # The tails of the last bar ring over the first one: the loop has no seam.
    out[:len(out) - n] += out[n:]
    save(name, np.tanh(out[:n] * drive), 0.75)


def desert_music():
    # E phrygian dominant over a galloping hand drum.
    loop("music_desert", 124, [40, 40, 41, 40, 45, 45, 41, 40],
         [[0, None, 1, 4, 5, 4, 1, None], [7, None, 5, 4, 5, None, 1, 0], [0, 4, None, 4, 7, 4, 0, None], [12, 8, 7, 5, 4, None, 1, None]],
         "pluck", "x..xx.x.x..xo.x.", "x..x..x.x..x....", "....x.......x.x.", "x.xxx.xxx.xxx.xx", pad=0.08, cutoff=1100)


def snow_music():
    # Slow and glassy: bells far apart over wide pads.
    loop("music_snow", 112, [38, 38, 34, 36, 38, 41, 34, 36],
         [[0, None, 7, None, 10, None, 14, None], [15, None, 14, None, 7, None, 3, None], [4, None, 7, None, 11, None, 14, None], [12, None, 7, None, 4, None, 2, None]],
         "bell", "x.....x.x.....o.", "x.......x.x.....", "....x.......x...", "..x...x...x...x.", pad=0.17, cutoff=2200, lead_gain=0.2)


def night_music():
    # A tunnel: a low pulse of sixteenths, little else.
    loop("music_night", 128, [36, 36, 36, 39, 36, 36, 34, 35],
         [[0, 3, 7, 3, 0, 3, 8, 3], [0, 3, 7, 12, 10, 7, 3, None]],
         "pluck", "xxoxxxoxxxoxxxox", "x...x...x...x...", "............x...", "..x...x...x...xx", pad=0.1, cutoff=600, lead_gain=0.11)


def fire_music():
    # Fast, driven bass and a rolling kick.
    loop("music_fire", 146, [40, 40, 43, 41, 40, 40, 46, 45],
         [[0, None, None, 0, 3, None, 5, None], [6, None, 5, None, 3, None, 0, None]],
         "saw", "x.xxx.xxx.xxo.x.", "x.x...x.x.x...xx", "....x.......x...", "x.x.x.x.x.x.x.x.", pad=0.12, cutoff=1700, drive=1.5, lead_gain=0.14)


def boss_music():
    # A chromatic stomp that never resolves.
    loop("music_boss", 152, [40, 41, 40, 43, 40, 41, 46, 45],
         [[0, None, 1, None, 0, None, 6, None], [7, 6, None, 3, 1, None, 0, None]],
         "saw", "xx.xx.x.xx.xx.o.", "x..xx.x.x..xx.x.", "....x.......x..x", "x.x.x.x.x.x.x.x.", pad=0.16, cutoff=1900, drive=1.6, lead_gain=0.16)


if __name__ == "__main__":
    for make in (shotgun_shot, rocket_shot, blast, shield_hit, shield_break, scream, spit, swarm_burst, boss_roar,
                 boss_windup, boss_stagger, desert_music, snow_music, night_music, fire_music, boss_music):
        make()
