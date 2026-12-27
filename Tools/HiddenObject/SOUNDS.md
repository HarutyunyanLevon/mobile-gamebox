# Sounds of "Where's My Umbrella?"

Made by code, from the project's root:

```
python Tools/HiddenObject/sounds.py Assets/Games/Hidden/Sounds
```

Python's standard library is enough, and the same script gives the same bytes. Wood, paper and small brass bells, in the flower shop's pentatonic scale on C.

"Loudest" is the RMS of the loudest 50 ms: what the ear compares. "2-5 kHz" is the share of energy where sounds get harsh. All levels in dB of full scale.

| Clip | Event | A minute, guess | Seconds | Peak | RMS | Loudest | 2-5 kHz, % | Pitch, +-% |
|---|---|---|---|---|---|---|---|---|
| Find1 | find, combo 0 or 1 (also a find with help at that combo) | 6 | 0.42 | -10.5 | -24.4 | -18.5 | 0 | 1.4 |
| Find2 | find, combo 2 |  | 0.46 | -10.5 | -24.8 | -18.7 | 0 | 1.4 |
| Find3 | find, combo 3 |  | 0.5 | -10.5 | -25.2 | -19.0 | 2 | 1.4 |
| Find4 | find, combo 4 |  | 0.54 | -10.5 | -25.2 | -19.0 | 5 | 1.4 |
| Find5 | find, combo 5 |  | 0.58 | -10.5 | -25.8 | -19.5 | 5 | 1.4 |
| Fly | the thing takes off, about 0.1 s after Find | 6 | 0.3 | -19.2 | -34.1 | -29.5 | 36 | 6 |
| Stamp | the card is stamped "found" | 6 | 0.13 | -12.4 | -31.8 | -27.8 | 12 | 6 |
| Thanks | passenger has all things | 1.5 | 0.56 | -14.9 | -23.2 | -19.1 | 0 | 3 |
| Miss1 | miss: one of three, not the same twice in a row | 0 to 20 | 0.1 | -15.9 | -31.7 | -28.7 | 0 | 1.4 |
| Miss2 | miss |  | 0.1 | -15.9 | -31.4 | -28.4 | 0 | 1.4 |
| Miss3 | miss |  | 0.1 | -15.9 | -30.9 | -27.9 | 0 | 1.4 |
| Close | look-alike tapped, instead of Miss | 1 | 0.44 | -17.1 | -26.2 | -22.2 | 0 | 3 |
| Whistle | 4 misses in 3 s: taps pause | rare | 0.3 | -17.7 | -25.5 | -23.8 | 1 | 1.4 |
| ComboDown | combo falls by 1 | 1 | 0.26 | -19.2 | -30.7 | -25.0 | 0 | 1.4 |
| Drawer | drawer opens | 0.5 | 0.46 | -14.0 | -30.3 | -26.9 | 6 | 6 |
| Curtain | curtain opens | 0.5 | 0.5 | -15.4 | -31.0 | -26.5 | 37 | 6 |
| Lid | trunk opens, wardrobe opens | 0.5 | 0.6 | -14.4 | -29.8 | -26.2 | 0 | 6 |
| Sniff | tap on the dog: a sniff starts | 1 | 0.42 | -15.9 | -31.2 | -26.2 | 28 | 6 |
| Bark | 25 s without a find, once; tutorial at 50 s | rare | 0.24 | -12.4 | -28.6 | -22.4 | 2 | 6 |
| Purr | cat tapped | 0.5 | 1.5 | -14.0 | -34.4 | -28.4 | 4 | 3 |
| Oddity | oddity found, instead of Find | once each | 0.96 | -14.0 | -22.4 | -20.8 | 19 | 1.4 |
| Cuckoo | clock repair done, 1.7 s after Restore; then at most once a visit | rare | 0.72 | -17.7 | -26.2 | -21.2 | 0 | 0 |
| StationDay | loop, visit by day | - | 24.0 | -26.0 | -41.2 | -34.9 | 3 | 0 |
| StationEvening | loop, evening visit | - | 20.0 | -29.1 | -42.4 | -39.2 | 2 | 0 |

- **Volume**: the levels are in the clips, so play all of them at 1. The two loops are about 20 dB under Find.
- **Pitch**: `SoundPlayer` changes every clip by 1.4%, which is enough to ship. 3 and 6 are better for these clips but need a parameter there.
- **Loops** need their own looping AudioSource, because `SoundPlayer` has no loops. Off with the sound switch, faded in and out over 1 s, stopped when the app is paused. They have no fade at the ends: their end runs into their beginning.
- **Import**: short clips as in the flower shop. The loops stream as Vorbis, quality 0.6.

## Taken from the app, not made again

| Event | Clip |
|---|---|
| Buttons, zoom | `Assets/Sounds/Click` |
| Result window | `Assets/Sounds/Win` |
| Each star | `Merge/Sounds/Discover` |
| New rank | `Merge/Sounds/Gift` |
| Repair | `Merge/Sounds/Restore` |

The three from the flower shop should move to `Assets/Sounds`, with their .meta files, before a second game uses them.

No sound on purpose: a new wish slides in, a sniff comes back, paw prints, drag and pinch, the help after 40 and 60 s. No bell in the first version.
