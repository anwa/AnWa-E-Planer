# Implementation Plan

Each milestone is implemented on its own branch and merged into `main` when the user confirms it is complete; the merge increases the minor version and is tagged (see `AGENTS.md`). The scope of the milestones after M1 is a proposal and is refined with the user before each milestone starts.

## M1 – Application frame (`feature/scaffold`, v0.1.0)

- [x] Solution with `src/AnWaEPlaner.Core`, `src/AnWaEPlaner.App` and `tests/AnWaEPlaner.Core.Tests`; `Directory.Build.props` with the single version, central package versions, `.editorconfig`, `global.json`, `nuget.config`
- [x] AnWa-Soft design library: main window, title bar with theme toggle and About window, application icon
- [x] User interface texts (German only since v0.2.0)
- [x] Settings written atomically in `%LOCALAPPDATA%\AnWa-E-Planer`, JSONL logs
- [x] Checks `dotnet build -warnaserror`, `dotnet test`, `dotnet format --verify-no-changes` pass

## M2 – Rooms, switch combinations and device database (`feature/rooms-catalog`, v0.2.0)

- [x] German-only user interface
- [x] Rooms with switch combinations: frame with fields, insert and cover per field, inserts with their own cover
- [x] Compatibility in the catalog (`FitsInserts`, `IncludesCover`, design line) with source and confirmation; check per combination and field
- [x] Device database window: shipped Busch-balance® SI articles from Elektro-Wandelt, own entries, stock, product images
- [x] Material list with stock and order value; CSV export of material list and room list

## M3 – Projects (`feature/projects`, v0.3.0)

- [x] One project file per house in `%LOCALAPPDATA%\AnWa-E-Planer\Projects`, name, address and notes
- [x] Start dialog with the last and recent projects, another project file and a new project; project switch in the title bar

## M4 – Further room equipment (v0.4.0)

- [ ] Floors; further equipment per room (lights, network, other connections) with quantity and position note
- [ ] Equipment levels or minimum equipment per room type as user-confirmed data with source

## M5 – Circuits and distribution board (v0.5.0)

- [ ] Assignment of the equipment to circuits; protective devices and cables per circuit from user-confirmed tables
- [ ] Overview of the distribution board

## M6 – Catalog and material list (v0.6.0)

- [x] Article catalog (manufacturer, article number, price, source) from supplier data, own entries in the per-user folder (v0.2.0)
- [x] Material list derived from the planning, with quantities per article and missing articles shown as missing (v0.2.0)
- [ ] Units and further article kinds for the equipment of M4 and M5 (boxes, cables, protective devices)

## M7 – Order list and export (v0.7.0)

- [ ] Order list per supplier, export as CSV and PDF or Markdown; orders are never sent by the application

## M8 – Installer and release

- [ ] WiX 5 installer and build recipe as in AnWa-Solar, `docs/DEPLOYMENT.md`
