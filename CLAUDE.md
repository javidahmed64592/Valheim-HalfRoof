# Half Roof

Half and quarter sized roofs so you can build with more precision.

A Valheim mod made with BepInEx and Jotunn.

## Before you change something

- The standards and pitfalls for all the mods are in the [ModKit guide](https://github.com/javidahmed64592/Valheim-ModKit/tree/main/docs/source/guide), usually also next to this repository in `../Valheim-ModKit/docs/source/guide/`. Read `standards.rst` before adding code, and `pitfalls.rst` before touching multiplayer, saving, keys or screens.
- [docs/design.md](docs/design.md) says how this mod works and why. Keep it true when you change the mod.
- Look facts about the game up in its files (`modkit`, `../valheim-decompiled`) instead of guessing.

## Commands

```sh
dotnet build -c Release                             # Needs VALHEIM_DIR and BEPINEX_PROFILE_DIR
dotnet format --verify-no-changes                   # A build doesn't report every style error that CI does
dotnet test tests/Tests.csproj                      # Unit tests; they run without the game
devharness --profile Dev check game-checks/roofs.py # Checks in the real game
```

The `ci-local` skill runs what CI runs.

## Rules

- Files that all mods share, such as `Directory.Build.props`, are changed in ModKit's `mod-template/` first. CI warns when a copy here differs.
- Player-facing text is a token in `Translations/English.json`.
- Every change that players notice gets a line under `## Unreleased` in `CHANGELOG.md`.
- Never commit anything from the game: no assets, no decompiled code.
- Add roofs in `Pieces/RoofRegistry.cs`, in the hammer's order.
- Find and look at cuts with ModKit; don't guess positions.
- Never rename or remove a roof: it would vanish from players' worlds. Names have to contain "roof", which No Slip On Roof goes by.
