# Mobile Gamebox

A playable portfolio of modern mobile gaming in Unity: small games in the main casual genres, the systems they share, and one hub that ties them together.

**Playable now: Candy Match**, a match-3 with 14 levels, goals, time or moves, bonuses, blockers and boosters. Hidden objects, merge and cooking come next.

![Hub](docs/images/hub.png) ![Match-3](docs/images/match3.png) ![Win](docs/images/win.png)

## Run it

1. Open the folder in **Unity 6000.6.10f1**.
2. Press Play, whatever scene is open: play mode always starts in `Assets/Hub/Boot.unity`.
3. Cheats: make the Game view wide (16:9) and they open beside the game, **F1** hides them. On a phone, three fingers open a list (development builds only). See `docs/gamedev/CHEATS.md`.

Android: `Gamebox > Build Android` in the menu. It builds the Addressables and `Builds/MobileGamebox.apk`. If it stops at "Failed to update Android SDK package list", Unity is installed under a path with brackets, such as `Program Files (x86)`: start it through a folder link without them, or install it elsewhere.

## How it is built

```
Hub                       boot, hub screen, sets up the shared systems
Games/<name>              each game on its own; games never use each other
Systems                   UI, Economy, Meta (quests, achievements, dialogs, tutorial), Cheats
Core                      save, clock, signals, sound, haptics, scenes
```

- Each layer uses only the layers below it. Assembly definitions enforce this.
- Games tell the shared systems what happened with signals ("level won", "piece cleared"), so quests and achievements need no code in a game.
- A game shows up on the hub through a `ModuleAsset`. An empty scene address means "Coming soon".
- All settings, levels, items, quests and texts are assets that are edited in the Inspector.
- `Games/Match3/Rules` is plain C# without Unity. It is ticked in fixed steps with one seeded random source, so its tests play whole games.

Unity 6 · URP 2D · uGUI · Addressables · VContainer · PrimeTween · TextMeshPro · Input System. Android first, portrait only.

## Tests

`Window > General > Test Runner`. EditMode covers the match-3 rules, the level data and the shared systems. PlayMode plays the app from the hub through a won level and back.

The match-3 rules come from [Match3](https://github.com/HarutyunyanLevon/Match3), written for MonoGame first.
