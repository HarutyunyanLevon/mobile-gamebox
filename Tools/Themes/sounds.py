"""The click of each theme. From the project's root: python Tools/Themes/sounds.py
Makes Tools/Themes/out/Sounds/click_<theme>.wav and compares them with today's click, which Candy keeps. Never plays anything.
Same peak AND same loudness by ear as today's click: its import settings normalize, so a clip that matched only by ear would change its level in Unity."""
import cmath, math, sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / '.claude/skills/code-made-assets/reference'))
from sounds import RATE, Noise, glide, hit, hz, measure, read, sine, together, write

CANDY = ROOT / 'Assets/Sounds/Click.wav'
OUT = Path(__file__).parent / 'out/Sounds'
PEAK = 10 ** (measure(CANDY)['peak_db'] / 20)


def share(path, low, high):
    """Percent of the energy between two frequencies; 2 to 5 kHz is where a sound gets harsh."""
    x, _ = read(path)
    power = {f: abs(sum(v * cmath.exp(-2j * math.pi * f * i / RATE) for i, v in enumerate(x))) ** 2 for f in range(20, 12000, 20)}
    return round(100 * sum(p for f, p in power.items() if low <= f < high) / sum(power.values()))


# Post office: a rubber stamp. A dry wooden knock on C5 with a short puff of paper, squeezed so that the paper doesn't eat the peak.
paper, dull = Noise(1), Noise(1)
def post(t):
    wood = glide(t, 720, hz(0), .008) * hit(t, .0015, .012) + .3 * sine(1390, t) * hit(t, .001, .006)
    return math.tanh(1.5 * (wood + 2 * (paper(3200) - dull(700)) * hit(t, .001, .012)))

# Garden: a drop. One round tone that slides up, as a bubble does.
def garden(t): return (glide(t, hz(0), hz(5), .022) + .12 * glide(t, 2 * hz(0), 2 * hz(5), .022)) * hit(t, .004, .019)

# Arcade: a blip of two notes, G5 then C6, with soft odd overtones of an old console.
def arcade(t):
    cycles = hz(3) * min(t, .022) + hz(5) * max(0, t - .022)
    return sum(a * math.sin(2 * math.pi * k * cycles) for k, a in ((1, 1), (3, .16), (5, .04))) * hit(t, .002, .0125)


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    for name, length, f in (('click_post', .08, post), ('click_garden', .085, garden), ('click_arcade', .075, arcade)):
        write(OUT / f'{name}.wav', length, PEAK, f)
    today = measure(CANDY)
    print('clip          sec    ear   peak  phone  start ms  <300 Hz  2-5 kHz  8 presses 45 ms apart, peak')
    for path in (CANDY, *(OUT / f'click_{t}.wav' for t in ('post', 'garden', 'arcade'))):
        m, x = measure(path), read(path)[0]
        fast = together(*((path, i * .045) for i in range(8)))  # SoundPlayer lets no clip start again sooner
        print(f"{path.stem:13}{len(x) / RATE:.3f}{m['ear_db']:7}{m['peak_db']:7}{m['phone_db']:7}{m['start_ms']:8}{share(path, 0, 300):9}%{share(path, 2000, 5000):8}%{fast:10.1f}")
        assert abs(m['ear_db'] - today['ear_db']) <= .3 and abs(m['peak_db'] - today['peak_db']) <= .1, f'{path.stem}: not as loud as today'
        assert len(x) <= len(read(CANDY)[0]) and m['start_ms'] < 10 and abs(m['dc']) < .001 and fast < -3, path.stem
        assert max(abs(x[0]), abs(x[-1])) < .002, f'{path.stem}: a click at an end'
        assert m['phone_db'] >= today['phone_db'], f'{path.stem}: weaker on a phone than today'
