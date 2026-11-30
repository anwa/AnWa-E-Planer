# Implementation Plan

Each milestone is implemented on its own branch and merged into `main` when the user confirms it is complete; the merge increases the minor version and is tagged (see `AGENTS.md`). The scope of the milestones after M1 is a proposal and is refined with the user before each milestone starts.

## M1 – Application frame (`feature/scaffold`, v0.1.0)

- [x] Solution with `src/AnWaEPlaner.Core`, `src/AnWaEPlaner.App` and `tests/AnWaEPlaner.Core.Tests`; `Directory.Build.props` with the single version, central package versions, `.editorconfig`, `global.json`, `nuget.config`
- [x] AnWa-Soft design library: main window, title bar with theme toggle and About window, application icon
- [x] German and English texts (`Localization/de.json`, `UiTranslator`)
- [x] Settings written atomically in `%LOCALAPPDATA%\AnWa-E-Planer`, JSONL logs
- [x] Checks `dotnet build -warnaserror`, `dotnet test`, `dotnet format --verify-no-changes` pass

## M2 – Projects and rooms (v0.2.0)

- [ ] Project file per house in `%LOCALAPPDATA%\AnWa-E-Planer\Projects`, start dialog with new, open and recent projects
- [ ] Building structure: floors and rooms with name and type

## M3 – Room equipment (v0.3.0)

- [ ] Equipment per room: outlets, switches, lights, network, other connections, with quantity and position note
- [ ] Equipment levels or minimum equipment per room type as user-confirmed data with source

## M4 – Circuits and distribution board (v0.4.0)

- [ ] Assignment of the equipment to circuits; protective devices and cables per circuit from user-confirmed tables
- [ ] Overview of the distribution board

## M5 – Catalog and material list (v0.5.0)

- [ ] Article catalog (manufacturer, article number, unit, price) from supplier data, own entries in the per-user folder
- [ ] Material list derived from the planning, with quantities per article and missing articles shown as missing

## M6 – Order list and export (v0.6.0)

- [ ] Order list per supplier, export as CSV and PDF or Markdown; orders are never sent by the application

## M7 – Installer and release

- [ ] WiX 5 installer and build recipe as in AnWa-Solar, `docs/DEPLOYMENT.md`
