# Mobile Gamebox

Portfolio app: small casual games plus the systems they share. Match-3, the flower shop merge-2, the tile match Special Delivery and the first scene of the hidden object game are built. The genres (hidden object, merge, match-3, tile match, cooking) and the systems are locked by Levon; the rest was rethought on 2026-12-26.

Platform: mobile

## Environment

- Unity 6000.6.10f1, Android first, portrait only. Remote: `HarutyunyanLevon/mobile-gamebox`, push to `main` over SSH.
- `.dreamer/` is git-ignored and has no backup: never delete it.

## Rules

- Layers: Hub > Games > Systems > Core, each with its own asmdef. A game never references another game. A game's `Rules` never references Unity.
- Plain folders under `Assets/`, no local packages. C# 12 through `csc.rsp` beside each asmdef.
- No hardcoded values: gameplay in ScriptableObjects, view values in a config asset of their subject (match-3: `Content/Config/`, one asset for each thing, movement as curves), `LookAsset` or `[SerializeField]`.
- Everything but `Boot.unity` is loaded through Addressables. An asset that two groups use must be an entry itself (group "Shared"), or it is built twice. Compare items with `ItemAsset.Is`, never `==`.
- New UI is made of the prefabs in `Assets/UI/Kit`. Pictures and texts get a role (`ThemedImage`, `ThemedText`); code changes the role, never a sprite or a colour. Files hold Candy's values.
- A window is a prefab whose address is its class name; open it with `Windows.Show<T>`.
- Async: Unity's own `Awaitable` and `Task`, tweens with PrimeTween. No UniTask yet.
- New system or game: cheats through `CheatList`, tests, and an entry in `docs/gamedev/CHEATS.md`.
- Never let a subclass reuse the name of a serialized field of its base class: Unity then loses both.

## Tests

- EditMode: rules (`Gamebox.Match3.Rules.Tests`, `Gamebox.Merge.Rules.Tests`, `Gamebox.Tiles.Rules.Tests`), systems (`Gamebox.Systems.Tests`). PlayMode: `Gamebox.PlayTests`, the whole app.
- Editor closed: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/edit.xml` (no `-quit`). PlayMode screenshots need graphics, so no `-nographics`; they land in `Logs/shots`.
- Files the games write go to `SaveFile.Folder`, so that tests play in a folder of their own and never touch the save of whoever runs them.
- Runs in the background stay silent (Levon): the play tests mute themselves, the Android emulator starts with `-no-audio`.
- Android emulator without a window: add `-gpu host`, and start a development build with `am start -n com.levon.mobilegamebox/com.unity3d.player.UnityPlayerGameActivity -e unity '-force-gles'`. The emulator's Vulkan driver crashes on development builds.

Shared systems, and what every system and game must have: `docs/gamedev/SYSTEMS.md`. Decisions and their reasons: `docs/gamedev/DECISIONS.md`.

<!-- unity-gamedev-team:start -->
# Unity Game Dev Team

This project uses a team of game-development agents, skills and commands in `.claude/`.
Target: **Unity**, mobile (Android + iOS) by default, or PC/Steam: see **Platform** below. Copy this block into the game project's own `CLAUDE.md`.

## How the team works

- **The team makes the game.** The main session is the producer (`.claude/agents/game-producer.md`): it plans, briefs, integrates and checks. Features, pictures, sounds, balance and reviews go to the specialists below. `/new-game` builds a game from the idea, `/build-game` continues one.
- **Agent names not in your list?** Then the session was opened in another folder. Start a general-purpose agent and tell it to read `.claude/agents/<name>.md` in this project and work as that agent. Don't do the work alone instead.
- **The brief wins** over the "Output" part of an agent or skill. A judge changes nothing in the project, so their report is their reply.
- **Whoever made it doesn't judge it.** Every agent's work gets a line in `docs/gamedev/TEAM.md`.
- **One stage at a time.** The project's current stage lives in `docs/gamedev/STAGE.md`. The `stage-ladder` skill defines the stages and what each one requires. Never do work that belongs to a later stage while the current stage's exit criteria are still unmet.
- **Cheap checks often, one gate per stage.** During a stage, run small focused checks (a skill on one area). At the end of a stage, run one combined `game-review`. Before shipping anything to players, run `release-gate`.
- **Evidence over opinion.** Every finding cites something real: a file and line, a profiler capture, a screenshot, a playtest note, a metric. "Feels slow" is a hypothesis until it is measured.
- **Find the cause before changing code.** Reproduce → isolate → fix → verify. No speculative rewrites.

## Project files the team keeps

```
docs/gamedev/
  STAGE.md          current stage, why, exit criteria status; one section per game if there are several
  CONCEPT.md        one-page concept: fantasy, core verb, core loop, audience, monetization model
  ART_DIRECTION.md  the look of the whole app: palette, outline, light, shapes, fonts; the art director writes it before the first picture
  games/<game>.md   the design of one game in an app with several
  TEAM.md           which agent did what, who checked it, lessons for the team
  DECISIONS.md      dated log of decisions and the reason for each
  TUNING.md         every tunable number, where it lives, current value, why
  CHEATS.md         every debug cheat, what it does, which game API it uses
  reviews/          game-review and release-gate reports (YYYY-MM-DD-<stage>.md)
  reports/          focused skill reports (YYYY-MM-DD-<skill>.md)
  playtests/        raw playtest notes and triage output
```

Create missing files on first use. Never delete reports; supersede them with newer ones.

## Unity conventions

- Never move, rename or delete assets outside the Unity Editor or without moving the `.meta` file with them. Use the `unity-safe-reorganization` skill.
- Gameplay numbers live in ScriptableObjects or remote config, never hard-coded in MonoBehaviours.
- Keep third-party SDKs (ads, IAP, analytics, remote config) behind game-owned interfaces so they can be swapped and mocked in tests.
- Every system ships with debug cheats (`debug-cheats` skill), compiled out of release builds. A system without cheats isn't done.
- Budgets: see the Platform table (override in `TUNING.md`). On every platform: 0 B GC allocations per frame in gameplay.
- If Unity plugin skills are installed (`unity:*`, `unity-perf:*`), use them for engine-level work and keep these skills for the process around it.
- Test plays, builds and emulators that run in the background are silent.
- Keep `com.unity.pipeline` in the project so agents can drive the open Editor (`unity:unity-cli`: tests, recompile). Use batch mode only when the Editor is closed.

## Platform

The game project's `CLAUDE.md` names its platform on a line **outside** this block: `Platform: mobile` or `Platform: pc-steam`. If the line is missing, the platform is `mobile`. Every agent and skill reads it first. Wherever a team file talks about phones, touch, devices or app stores, apply the matching row here instead.

| | `mobile` (default) | `pc-steam` |
|---|---|---|
| Input | Touch first, safe areas, thumb reach | Mouse and keyboard first, gamepad optional, rebindable keys; no safe-area logic |
| Reference hardware | Low-end Android (2–3 GB), mid-tier Android, an older supported iPhone | Current Steam Hardware Survey median (check the survey) plus one minimum-spec PC |
| Budgets | 60 fps on mid-tier, stable 30 on low-end; first interactive frame < 5 s; install < 150 MB | 60 fps minimum on the median PC unless the project sets more; first interactive frame < 10 s; no install cap unless set |
| Profiling | Development build on the device over USB | Development player build on the PC, not the Editor |
| UI and text | Text ≥ 12 pt on the smallest phone; tap targets ≥ 44 pt | Readable at 1080p from 60 cm and scales to 1440p/4K; UI scale setting; hover and focus states |
| Builds | AAB + IPA via `mobile-release-engineer` | Windows x64 IL2CPP player and Steam depots (SteamPipe). `mobile-release-engineer` keeps its pipeline rules (reproducible builds, versioning, symbols, secrets) and uses Steamworks in place of the phone stores |
| Store skills | `store-readiness`, `store-art-aso`, `mobile-device-check`, `ads-mediation-review` | `store-readiness` and `store-art-aso` apply to the Steam page (capsules, screenshots, trailer, tags; check current Steamworks docs). Skip `mobile-device-check` and `ads-mediation-review` unless the owner asks |
| Release checks | `release-gate` as written | `release-gate`: swap the Android/iOS build-identity items for Windows build and Steam depot items; drop ATT/UMP unless the game has ads |

## Who to call

| Problem | Call |
|---|---|
| Make a new game | `/new-game` |
| Continue a game | `/build-game` |
| Design comes from the Dreamer app | `dreamer-bridge` skill |
| Whole-game review | `/review-game` → `game-review` skill |
| Feature code, scenes, prefabs | `unity-developer` |
| Mechanics, loops, economy, difficulty | `game-systems-designer` |
| HUD, menus, onboarding, store screens | `game-ui-ux-designer` |
| Flat, weightless, unresponsive feel | `game-feel-designer` |
| Visual direction, pictures, "looks AI-made" | `game-art-director` |
| Sounds and music | `game-audio-designer` |
| Frame drops, heat, memory, load time | `game-performance-engineer` |
| Bugs, playtests, regressions | `game-qa-analyst` |
| Reach any game state fast (cheat menu) | `/add-cheats` → `debug-cheats` skill |
| IAP, ads, pricing | `game-monetization-manager` |
| Remote config, flags, analytics, A/B | `game-config-analytics-engineer` |
| Store builds and submission | `mobile-release-engineer` |
| Prove that scenes and screens work with nobody at the Editor | `unity-headless-check` skill |
| Write or check scenes, prefabs and assets where Unity may not run | `unity-without-editor` skill |
| Package or asmdef added or changed | `asmdef-layering-check` skill |
| Before any commit; settings you didn't touch | `settings-drift-check` skill |
<!-- unity-gamedev-team:end -->
