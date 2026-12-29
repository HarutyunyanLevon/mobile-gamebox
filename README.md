# Mobile Gamebox

A playable portfolio of modern mobile gaming in Unity: small games in the main casual genres, the systems they share, and one hub that ties them together.

**Playable now:**

- **Candy Match**, a match-3 with 14 levels, goals, time or moves, bonuses, blockers and boosters.
- **Flower Shop**, a merge-2 with orders: 4 item chains, generators, energy, and coins that repair the shop part by part.
- **Where's My Umbrella?**, a hidden object game in a lost property office. The first scene is ready.
- **Special Delivery**, tile match with a shelf for seven stamps: 30 levels, 4 blockers, 4 boosters, a stamp album and a letter for every day of 8 weeks.

Cooking comes next.

![Hub](docs/images/hub.png) ![Match-3](docs/images/match3.png) ![Win](docs/images/win.png) ![Flower shop](docs/images/flowershop.png) ![The repaired shop](docs/images/flowershop-done.png) ![Special Delivery](docs/images/tiles.png) ![The route](docs/images/tiles-route.png)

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
- `Games/<name>/Rules` is plain C# without Unity, with one seeded random source, so its tests play whole games. In the flower shop a robot plays 40 shops for days in two seconds to check the balance. In Special Delivery every pile that ships is replayed to a win without boosters.

Unity 6 · URP 2D · uGUI · Addressables · VContainer · PrimeTween · TextMeshPro · Input System. Android first, portrait only.

## Tests

`Window > General > Test Runner`. EditMode covers the rules of all games, their data and the shared systems. PlayMode plays the app from the hub through a won level, through the flower shop up to a repaired part, through the lost property office and along the route of Special Delivery. The tests are silent.

The match-3 rules come from [Match3](https://github.com/HarutyunyanLevon/Match3), written for MonoGame first.
