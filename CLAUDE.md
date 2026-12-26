# Mobile Gamebox

Portfolio app: small casual games plus the systems they share. Match-3 is the first game. The genres (hidden object, merge, match-3, cooking) and the systems are locked by Levon; the rest was rethought on 2026-12-26.

Platform: mobile

## Environment

- Unity 6000.6.10f1, Android first, portrait only. Remote: `HarutyunyanLevon/mobile-gamebox`, push to `main` over SSH.
- `.dreamer/` is git-ignored and has no backup: never delete it.

## Rules

- Layers: Hub > Games > Systems > Core, each with its own asmdef. A game never references another game. Match-3 `Rules` never references Unity.
- Plain folders under `Assets/`, no local packages. C# 12 through `csc.rsp` beside each asmdef.
- No hardcoded values: gameplay in ScriptableObjects, view values in `LookAsset` or `[SerializeField]`.
- Everything but `Boot.unity` is loaded through Addressables. An asset that two groups use must be an entry itself (group "Shared"), or it is built twice. Compare items with `ItemAsset.Is`, never `==`.
- A window is a prefab whose address is its class name; open it with `Windows.Show<T>`.
- Async: Unity's own `Awaitable` and `Task`, tweens with PrimeTween. No UniTask yet.
- New system or game: cheats through `CheatList`, tests, and an entry in `docs/gamedev/CHEATS.md`.
- Never let a subclass reuse the name of a serialized field of its base class: Unity then loses both.

## Tests

- EditMode: rules (`Gamebox.Match3.Rules.Tests`), systems (`Gamebox.Systems.Tests`). PlayMode: `Gamebox.PlayTests`, the whole app.
- Editor closed: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/edit.xml` (no `-quit`). PlayMode screenshots need graphics, so no `-nographics`; they land in `Logs/shots`.

Decisions and their reasons: `docs/gamedev/DECISIONS.md`.
