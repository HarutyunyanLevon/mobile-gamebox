"""Match-3's sounds for bonuses, combos and the finale. Needs only Python.

python sounds.py out/sounds      makes every clip there, prints its measurements and checks loudness order and overlaps

Then copy the .wav files to Assets/Games/Match3/Sounds, never their .meta. 44.1 kHz, 16 bit, mono.
The older clips (Pop, Swap, Bonk ...) were baked from the MonoGame version, src/Match3.Game/Sounds.cs there.
"""
import array, math, random, sys, wave
from pathlib import Path

RATE = 44100
FADE = .01  # seconds, so that no sound ends in a click
C5 = 523.25
PENTATONIC = [0, 2, 4, 7, 9]  # Pop01..10 are its steps 0..9

exp, sin, pi = math.exp, math.sin, math.pi


def hz(step): return C5 * 2 ** (step // 5 + PENTATONIC[step % 5] / 12)


def hit(t, attack, decay): return 0 if t <= 0 else (1 - exp(-t / attack)) * exp(-t / decay)


def glide(t, start, end, k):
    """Cycles done after t seconds while the pitch goes from start to end, most of it within k."""
    return end * t + (start - end) * k * (1 - exp(-t / k))


def rise(t, start, end, length):
    """Cycles done after t seconds while the pitch climbs evenly by ear from start to end."""
    r = math.log(end / start) / length
    return start * (exp(r * min(t, length)) - 1) / r + end * max(0, t - length)


def tone(cycles): return .7 * sin(2 * pi * cycles) + .3 * sin(2 * pi * cycles * 1.006) + .2 * sin(4 * pi * cycles)


def bell(t, f, decay): return 0 if t <= 0 else tone(f * t) * hit(t, .003, decay) + .15 * sin(6 * pi * f * t) * hit(t, .003, decay / 3)


def knock(t, start, end, decay=.04): return 0 if t <= 0 else tone(glide(t, start, end, .03)) * hit(t, .002, decay)


def phrase(t, every, decay, steps): return sum(bell(t - i * every, hz(s), decay) for i, s in enumerate(steps))


class Noise:
    """White noise through a wide band-pass, then a low-pass against hiss. Below 7 kHz only."""
    def __init__(self, seed): self.random, self.low, self.band, self.soft = random.Random(seed), 0, 0, 0

    def __call__(self, f):
        f = 2 * sin(pi * f / RATE)
        self.low += f * self.band
        self.band += f * (self.random.uniform(-1, 1) - self.low - self.band)
        self.soft += f * (self.band - self.soft)
        return self.soft


class Shards:
    """Broken sugar: short random crackles."""
    def __init__(self, seed): self.random, self.noise, self.level = random.Random(seed), Noise(seed + 1), 0

    def __call__(self, f, chance):
        self.level = 1 if self.random.random() < chance else self.level * .996
        return self.noise(f) * self.level


def filtered(x, b, a):
    x1 = x2 = y1 = y2 = 0
    out = []
    for v in x:
        y = b[0] * v + b[1] * x1 + b[2] * x2 - a[0] * y1 - a[1] * y2
        x2, x1, y2, y1 = x1, v, y1, y
        out.append(y)
    return out


def high_pass(x, f):
    k = math.tan(pi * f / RATE)
    n = 1 / (1 + math.sqrt(2) * k + k * k)
    return filtered(x, (n, -2 * n, n), (2 * (k * k - 1) * n, (1 - math.sqrt(2) * k + k * k) * n))


def loudness(x, window=.1):
    """The loudest `window` seconds in LUFS (BS.1770 weighting), as a phone speaker plays it: little below 200 Hz."""
    x = filtered(x, (1.5308412300, -2.6509799952, 1.1690790799), (-1.6636551133, .7125954281))
    x = high_pass(high_pass(x, 38), 200)
    n = int(window * RATE)
    x += [0] * n
    s = top = sum(v * v for v in x[:n])
    for i in range(n, len(x)):
        s += x[i] ** 2 - x[i - n] ** 2
        top = max(top, s)
    return -.691 + 10 * math.log10(top / n)


def peak(x): return max(map(abs, x))


clips = {}


def make(name, length, lufs, f, drive=1):
    """f(t) for `length` s at the loudness `lufs`. drive = how hard it is squeezed: denser, so louder at the same peak."""
    n = int(length * RATE)
    x = [f(i / RATE) for i in range(n)]
    top = peak(x)
    x = high_pass([math.tanh(drive * v / top) for v in x], 60)  # nothing a phone can't play may eat the headroom
    top = peak(x)
    x = [math.tanh(drive * v / top) for v in x]  # the filter made new peaks
    x = [v * min(1, (n - 1 - i) / (FADE * RATE)) for i, v in enumerate(x)]
    gain = 10 ** ((lufs - loudness(x)) / 20)
    clips[name] = [v * gain for v in x]


# ---- a bonus forms -------------------------------------------------------------------------------------------------
n1 = Noise(1)
make('Merge', .36, -18, lambda t: 1.5 * n1(500 + 14000 * min(t, .12)) * hit(t, .05, .05)
     + .6 * tone(rise(t, hz(0) / 2, hz(0), .1)) * hit(t, .03, .045) + bell(t - .1, hz(3), .07) + .8 * bell(t - .13, hz(5), .08))
n2 = Noise(2)
make('Transform', .15, -22, lambda t: tone(rise(t, hz(3), hz(5), .03)) * hit(t, .003, .03) + .3 * n2(3000) * hit(t, .002, .01))

# ---- rocket --------------------------------------------------------------------------------------------------------
n3 = Noise(3)
make('Rocket', .55, -16.3, lambda t: 1.2 * knock(t, 420, 190, .05) + .45 * tone(rise(t, 300, 1250, .22)) * hit(t, .012, .09)
     + 2.6 * n3(700 + 1900 * sin(pi * min(1, t / .5)) ** 2) * hit(t, .03, .14), 1.2)

# ---- bomb: BombCharge ends where the boom starts -------------------------------------------------------------------
CHARGE = .3
n4 = Noise(4)
make('BombCharge', CHARGE, -18, lambda t: (tone(rise(t, 170, 480, CHARGE)) + 1.6 * n4(500 + 2300 * t / CHARGE)) * (t / CHARGE) ** 1.6)
n5, s5 = Noise(5), Shards(50)
make('BoomBig', .75, -14.4, lambda t: 1.5 * tone(glide(t, 460, 205, .05)) * hit(t, .002, .095) + .5 * tone(glide(t, 230, 100, .06)) * hit(t, .003, .09)
     + 3 * n5(700) * hit(t, .002, .1) + 2.2 * s5(2300, .005) * hit(t, .003, .2), 3)
n6, s6, r6 = Noise(6), Shards(60), Noise(61)
make('BoomHuge', 1.4, -12, lambda t: 1.5 * tone(glide(t, 540, 185, .07)) * hit(t, .002, .2) + .8 * tone(glide(t, 260, 98, .08)) * hit(t, .003, .22)
     + 1.1 * knock(t - .1, 330, 175, .16) + 3 * n6(800) * hit(t, .002, .14) + 2 * r6(330) * hit(t, .05, .32)
     + 2.4 * s6(2300, .006) * hit(t, .003, .42) + .28 * (bell(t - .02, hz(0) / 2, .4) + bell(t - .02, hz(3) / 2, .4) + bell(t - .02, hz(5) / 2, .4)), 3)

# ---- combos and the colour ball ------------------------------------------------------------------------------------
n7 = Noise(7)
make('ComboStart', .27, -13.2, lambda t: (tone(rise(t, hz(0) / 2, hz(0), .22)) + .7 * tone(rise(t, hz(3) / 2, hz(5), .22)) + .8 * n7(600 + 7000 * t))
     * (.12 + min(1, t / .2) ** 1.5) * min(1, t / .004), 1.4)
spin = lambda t: .55 + .45 * sin(2 * pi * rise(t, 7, 26, .55))
make('BallCharge', .6, -17, lambda t: spin(t) * (tone(rise(t, hz(0) / 2, hz(0), .55)) + .6 * tone(rise(t, hz(3) / 2, hz(3), .55)) + .35 * tone(rise(t, hz(0), hz(5), .55)))
     * (.25 + .75 * t / .6) * min(1, t / .005))
n8 = Noise(8)
make('ZapHit', .08, -26, lambda t: tone(glide(t, hz(8), hz(5), .008)) * hit(t, .002, .014) + .5 * n8(2200) * hit(t, .001, .006))

# ---- butterfly with a load, refused swap ---------------------------------------------------------------------------
n9 = Noise(9)
wings = lambda t: abs(sin(pi * 15 * t)) ** 1.5
make('Carry', .55, -18.5, lambda t: (tone(rise(t, 220, 440, .45)) + .45 * tone(rise(t, hz(0), hz(5), .45)) + 1.3 * n9(1300)) * (.25 + .75 * wings(t + .03)) * hit(t, .008, .2))
make('Refuse', .2, -24, lambda t: knock(t, 300, 250, .028) + .7 * knock(t - .08, 260, 215, .028))

# ---- finale: a beat for each bonus, on the notes of the pops -------------------------------------------------------
make('FinaleStart', .6, -17, lambda t: .8 * knock(t, 330, 262) + phrase(t, .08, .13, [0, 2, 3, 5]))
for i in range(8):
    n = Noise(100 + i)
    make(f'FinaleBonus{i + 1:02}', .32, -16.5, lambda t: .7 * knock(t, 420, hz(i) / 2, .05) + bell(t, hz(i), .08) + .5 * bell(t - .04, hz(i + 5), .07) + .6 * n(1800) * hit(t, .002, .02))
make('FinaleEnd', 1.3, -15, lambda t: .9 * knock(t, 420, 262, .08) + .7 * phrase(t, .06, .16, [5, 7, 8]) + sum(bell(t - .2, hz(s), .3) for s in (0, 2, 3, 10)) + .6 * bell(t - .2, hz(0) / 2, .3))


# ---- save and check ------------------------------------------------------------------------------------------------
def save(path, x):
    with wave.open(str(path), 'wb') as w:
        w.setnchannels(1), w.setsampwidth(2), w.setframerate(RATE)
        w.writeframes(array.array('h', [int(32767 * v) for v in x]).tobytes())


def load(path):
    with wave.open(str(path)) as w: return [v / 32768 for v in array.array('h', w.readframes(w.getnframes()))]


def mix(*starts):
    out = [0] * (3 * RATE)
    for name, at in starts:
        for i, v in enumerate(clips[name], int(at * RATE)): out[i] += v
    return out


if __name__ == '__main__':
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    for name, x in clips.items():
        save(out / f'{name}.wav', x)
        print(f'{name:14} {len(x) / RATE:.2f} s  peak {20 * math.log10(peak(x)):6.1f} dB  loudest 0.1 s {loudness(x):6.1f}, 0.4 s {loudness(x, .4):6.1f} LUFS on a phone')
    clips['Pop01'] = load(Path(__file__).parents[2] / 'Assets/Games/Match3/Sounds/Pop01.wav')

    order = ['Pop01', 'Merge', 'Rocket', 'BoomBig', 'ComboStart', 'BoomHuge']
    levels = [loudness(clips[n]) for n in order]
    assert levels == sorted(levels), f'loudness order: {list(zip(order, levels))}'
    # The player never starts one clip twice within 45 ms.
    gaps = (.045, .06, .08, .1)
    for title, limit, plays in [
        ('4 bombs and a match', 1, [[('BoomBig', i * g) for i in range(4)] + [('Pop01', 0)] for g in gaps]),
        ('4 huge ones 0.3 s apart and a match', 1, [[('BoomHuge', i * .3) for i in range(4)] + [('Pop01', .3)]]),
        ('4 different big ones in one frame and a match', 1.2, [[(n, 0) for n in ('BoomHuge', 'BoomBig', 'Rocket', 'ComboStart', 'Pop01')]]),
        ('colour ball and bombs', 1, [[('BallCharge', 0)] + [('ZapHit', .5 + i * .025) for i in range(20)] + [('Transform', .5 + i * .05) for i in range(10)]
                                      + [('BoomBig', 1 + i * .1) for i in range(6)] + [('Pop01', 1 + i * .045) for i in range(8)]]),
        ('20 zaps', .5, [[('ZapHit', i * .025) for i in range(20)]]),
    ]:
        x = max((mix(*starts) for starts in plays), key=peak)
        over = sum(abs(v) > 1 for v in x)
        print(f'{title}: peak {peak(x):.2f}, {1000 * over / RATE:.1f} ms over full scale, {loudness(x):.1f} LUFS')
        assert peak(x) <= limit, title
