# AnWa-E-Planer

AnWa-E-Planer is a Windows desktop tool that helps to plan the electrical installation of a house and to order its material. It is a planning aid and does not replace the planning, installation and acceptance by a qualified electrician.

## Status

Version 0.1.0 is the application frame: main window in the AnWa-Soft design (the look and feel of AnWa-Solar), light, dark and system theme, German and English user interface, About window, settings and logs in the per-user data folder. The planning functions are not implemented yet; [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md) lists the planned milestones.

## Planned features

- Project with building, floors and rooms
- Equipment per room: outlets, switches, lights, network and other connections
- Circuits and distribution board with protective devices
- Material list from the planning and a catalog of articles
- Order list per supplier for export

## Data

| What | Where |
|---|---|
| Settings | `%LOCALAPPDATA%\AnWa-E-Planer\settings.json` |
| Logs | `%LOCALAPPDATA%\AnWa-E-Planer\logs\log-<date>.jsonl` |

The language follows the Windows display language (German or English); the theme button in the title bar switches between system, light and dark.

## Development

Requirements: Windows, .NET SDK 11 and the AnWa-Soft design package in the local feed `D:\Workspace\Claude\Design\packages` (built with `dotnet pack -c Release` in the Design repository, see `nuget.config`).

```text
dotnet build -warnaserror
dotnet test
dotnet format --verify-no-changes
dotnet run --project src/AnWaEPlaner.App
```

```text
src/AnWaEPlaner.Core/         models, localization, settings, logging (no WPF)
src/AnWaEPlaner.App/          WPF application
tests/AnWaEPlaner.Core.Tests/ xUnit tests of Core
assets/icon/                  application icon as .svg and .png
docs/                         implementation plan
```

The rules for working on this repository are in [AGENTS.md](AGENTS.md); changes are listed in [CHANGELOG.md](CHANGELOG.md).
