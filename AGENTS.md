# Project Rules

## Inherited Rules

This repository lives in a rule hierarchy. Apply these files in addition to the rules below, in this order of increasing precedence:

| Level | File |
|---|---|
| Global | `../../AGENTS.md` |
| Tools | `../AGENTS.md` |

They define language, Git authority, branches, commit format, versioning principles, documentation style, evidence and the shared tool conventions (configuration, GUI threading, release builds). This file contains only what is specific to this repository and takes precedence over the inherited files.

If the inherited files are not present, for example in a fresh clone: write all repository content in English, never commit secrets, and never push, tag or publish without the user's approval.

## Project

AnWa-E-Planer is a Windows desktop tool that helps to plan the electrical installation of a house and to order its material: rooms, outlets, switches and lights, circuits and the distribution board, and from them the material list and the order.

- The milestones are tracked in `docs/IMPLEMENTATION_PLAN.md`. Read it before starting work.
- Implement one milestone at a time on its branch. Merge into `main` only when the user confirms the milestone is complete; that merge increases the minor version and is tagged.
- Keep `README.md`, `README.de.md`, the manual, `CHANGELOG.md` and the milestone checkboxes in `docs/IMPLEMENTATION_PLAN.md` current with every behavior change.

## Language

- The user interface is German only (user decision, 2026-11-30): GUI texts, messages, CSV headers and other user-facing texts are written in German directly in the XAML and code, with real umlauts. There is no translation layer. Numbers, prices and dates use the culture de-DE.
- `README.md` is English and `README.de.md` German with the same content; the manual exists in both languages (`docs/manual/manual.de.md`, `manual.en.md`), the English one names the German labels. `docs/DATA_CHECKLIST.md` is a German check list for the user.
- All other repository content is English, including identifiers, comments, log messages, data property names and `CHANGELOG.md`.
- Manufacturer names, article numbers, type designations and product texts of the catalog keep their original spelling.

## Stack

- C# on .NET 11 (`net11.0-windows`), WPF, MaterialDesignThemes (Material Design 3) with the AnWa-Soft design library `AnWaSoft.Design.Wpf` from the local package feed `D:\Workspace\Claude\Design\packages` (`nuget.config`), `System.Text.Json` (no Newtonsoft.Json), `Microsoft.Extensions.Hosting` for dependency injection, configuration and logging.
- Look and feel are those of AnWa-Solar: colours, title bar, cards, status display, dialogs and icons come from the design library and follow its guide (`../../Design/README.md`). Colours and shared styles change in the Design repository, not here; `src/AnWaEPlaner.App/Resources/Theme.xaml` only adds what is specific to AnWa-E-Planer.
- The Python sections of `../AGENTS.md` (Python environment, pytest/ruff checks) do not apply. Its configuration, GUI threading and release build rules apply with the .NET equivalents below.
- Projects: a Core library without WPF references (catalog, project, compatibility check, material list, CSV export, settings), the WPF application, and an xUnit test project for Core. The compatibility rules have exactly one owner (`CombinationChecker`), as has the counting of material (`MaterialList`); the GUI and the export use them.
- `Nullable` and `ImplicitUsings` are enabled; build warnings are treated as errors.
- Package versions are pinned centrally in `Directory.Packages.props`. Use the newest stable version that supports the target framework; when the newest version needs a newer framework, stop and ask instead of raising the framework. Add a new dependency only when it is needed and name it in the commit body.
- User settings (theme, recent projects), the projects (`Projects\*.json`, one file per house), own catalog entries (`Catalog\own-articles.json`) and the stock (`Catalog\inventory.json`) live in the per-user application data folder `%LOCALAPPDATA%\AnWa-E-Planer`, never next to the executable. Files are written atomically through `JsonFile.WriteAtomically`; project changes are saved debounced.
- `DataTransfer` owns the export and import of the user data (one ZIP file with `manifest.json`, the master data files and `Projects\*.json`; never the settings). An import checks the whole archive before it writes anything and first saves all current data as `Backups\Sicherung-<date>-<time>.zip`.
- F1 in every window and the title bar open `docs/manual/manual.de.html` in the browser (`ManualService`). After a change to `manual.de.md`, write the page again: `dotnet run --project src/AnWaEPlaner.ManualBuilder -- docs/manual`. Tests compare the page, the links and pictures, both languages, and the names in bold with the application.
- Pictures of the manual show invented data only (test project through `ANWA_E_PLANER_DATA`), no version number and no product pictures of the supplier; load them with the network blocked.
- `samples/` holds private files of the user and is git-ignored: never commit, quote or describe their content.
- Logs are structured JSONL files in `%LOCALAPPDATA%\AnWa-E-Planer\logs`. The file logger serializes concurrent writes.
- The application icon is generated by the design library (`AnWaSoft.Design.Gallery --icon HomeLightningBolt <folder>`); `assets/icon` keeps the `.svg` and `.png`, `src/AnWaEPlaner.App/Resources/AppIcon.ico` the icon of the executable.

## Version

- The single version source is `<Version>` in `Directory.Build.props` (`x.y.z`, without `v`). The application reads it from the assembly informational version and shows it as the subtitle of the main window; no other file holds an independent version.
- Release tags `vX.Y.Z` exist from v0.1.0.

## Checks

Run before every commit that changes code:

```text
dotnet build -warnaserror
dotnet test
dotnet format --verify-no-changes
```

## Installer and Release

- The MSI is built with WiX 5 (`installer/AnWaEPlaner.Installer`), deliberately not WiX 6 or newer, whose EULA requires the Open Source Maintenance Fee. Do not upgrade WiX without the user's decision.
- `tools/Build-Installer.ps1` is the pinned build recipe: self-contained win-x64 publish, German MSI into `dist\installer\` with SHA-256. The installer project is not part of the solution. `dist/` is git-ignored.
- The `UpgradeCode` in `Package.wxs` never changes once it is committed.
- For a release, build from the tagged commit as `../AGENTS.md` and `docs/DEPLOYMENT.md` describe, and record the build in `docs/DEPLOYMENT.md`. Installing or uninstalling the MSI changes the machine; the user does it. Verify the MSI content read-only.
- The repository is licensed under the MIT License (`LICENSE`, user decision, 2026-12-01). The setup shows no license page; adding one is the user's decision.

## Domain Rules

- AnWa-E-Planer is a planning aid. It never replaces the planning, installation and acceptance by a qualified electrician; the main window and every report say so. CSV exports are data for spreadsheets and carry no such text.
- Standards values (for example cable cross-sections, protective devices, installation zones, minimum equipment of rooms) are values the user sets or confirms; they are parameters or shipped data with their source and a `"Confirmed"` flag, never values the agent picks. When a value changes, set `"Confirmed": false` until the user has checked it again, and show unconfirmed values as such.
- The minimum equipment table (`Data/MinimumEquipment/din-18015-2.json`) ships the values of DIN 18015-2:2021-10 that a published, cited source shows (at the user's request, 2026-11-30: the excerpt on elektrofachkraft.de), with `"Confirmed": false`; room types the source does not show stay without values. The user checks and confirms the values in the GUI; the user's copy is saved in `%LOCALAPPDATA%\AnWa-E-Planer\minimum-equipment.json`. Never fill in values of the standard from memory or from an unnamed source. A room below a minimum is a warning, never an error, and a missing value is "not set", not "fulfilled".
- The cable table (`Data/Cables/cables.json`) ships the cable types only; the highest MCB rating per cable depends on the current-carrying capacity for the laying method (DIN VDE 0298-4) and is entered and confirmed by the user, saved in `%LOCALAPPDATA%\AnWa-E-Planer\cables.json`. Never fill in these values from memory. An MCB above the user's value is an error; a missing value is named, not treated as fulfilled.
- `BoardChecker` owns the board rules: an MCB per circuit, the RCD assignment, a multi-pole MCB only behind a 4-pole RCD, the MCB rating against the cable table, and the modules of the enclosure. Cable lengths are entered by the user; they are not estimated.
- `CircuitDiagram` owns the content of the single-line diagram of a circuit and `DiagramDrawing` its layout and SVG; the window and the print only draw it. The diagram shows the devices assigned to the circuit; without a planned wiring (`Circuit.Wiring`) it shows one junction box per room and says that it is schematic. `WiringLayout` owns the automatic layout and the completion of a planned wiring with newly assigned devices. Cable lengths of sections are entered by the user, never estimated; when sections have lengths, `Circuit.CableRuns` replaces the entered cable length.
- Boxes and cables are catalog articles with a package size (pieces per pack, metres per ring, 1 for goods by the metre). The material list orders whole packs: the device boxes (one per field) and the extra flush-mounted boxes as the box chosen in the project, the cable metres per cable type as the cheapest whole-ring choice among the articles of that type; the needed quantity is named in the note of the line.
- Derived quantities say how they are derived: the device boxes of the material list are "1 per field" of the combinations. Equipment without catalog article (light outlets, TV, telephone, extra boxes, cables) has no price and is listed separately.
- `docs/DATA_CHECKLIST.md` lists the shipped data without confirmation (covers, DIN 18015-2, cable table) with their sources. Only the user confirms them; update the list with every change of these data.
- Catalog data (articles, prices, article numbers, images) comes from manufacturer or supplier data only. The shipped catalog `src/AnWaEPlaner.Core/Data/Catalog/*.json` is read from Elektro-Wandelt (Busch-Jaeger Busch-balance® SI, at the user's request), with the product page as source and the price date of every article. Never estimate or invent article numbers, prices or technical values; when a value is missing, show it as missing and ask the user. Product images are referenced by their supplier address, not copied into the repository.
- A frame is the base of every combination; each of its fields holds an insert and a cover, unless the insert brings its own cover (`IncludesCover`, for example sockets). A cover fits only the inserts it lists in `FitsInserts`; visible parts must belong to the design line of the frame. Compatibility is stored in the catalog with its source, and `CompatibilityConfirmed` is false until the user has checked it; unconfirmed compatibility is shown as a warning, never silently treated as confirmed.
- Orders are prepared, never sent: AnWa-E-Planer shows, prints and exports an order list per supplier (`OrderList`); placing an order with a supplier is done by the user. Every article names its supplier; the shipped articles come from Elektro-Wandelt. The printed order list is produced with the WPF print dialog ("Microsoft Print to PDF" for a PDF), without a PDF library.
- Shipped data is read-only at runtime. The application never writes into its installation folder.

## GUI

- Material Design 3 through MaterialDesignThemes and the AnWa-Soft design library; light and dark mode are both fully usable (readable text, sufficient contrast, visible focus states).
- Network or other blocking work never runs on the UI thread.
- Visual verification of the GUI (layout, light/dark mode) is done by the user unless the agent actually started the application and inspected it; never claim GUI verification that was not performed.
- The agent's GUI test runs set the environment variable `ANWA_E_PLANER_DATA` to a folder in its scratchpad with its own test project, so that they never open, change or depend on the user's projects and settings in `%LOCALAPPDATA%\AnWa-E-Planer`, also while the user's installed application is running.
- Resizable panes are star-sized grid columns with a `GridSplitter`; `PaneLayout` saves their widths in the settings.
