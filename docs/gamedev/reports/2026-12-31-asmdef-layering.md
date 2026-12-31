# Assembly layers, 2026-12-31

- 28 assemblies, read by folder (Core, Systems, Games, Hub): no reference upwards, none from one game to another, none by GUID. Every `Rules` assembly has no Unity.
- Forbidden on purpose, compiled outside Unity with only the declared references (`asm.py`): `Economy` using `Merge` and `Merge` using `Tiles` both fail with CS0234. Clean again without them: 28 assemblies, 0 failed.
- Project settings and packages: nothing changed since `d4bff3e`.
