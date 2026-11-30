# AnWa-E-Planer

AnWa-E-Planer is a Windows desktop tool that helps to plan the electrical installation of a house and to order its material. It is a planning aid and does not replace the planning, installation and acceptance by a qualified electrician.

## Status

The user interface is German and uses the AnWa-Soft design (the look and feel of AnWa-Solar). Version 0.3.0 plans the switch and socket combinations of a house room by room and produces the material list; circuits, the distribution board and further milestones are listed in [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md).

## Features

- **Projects**: one project per house. At start the project dialog opens the last project (Enter), one of the recent projects, another project file, or creates a new one; the title bar switches the project and edits name, address and notes.
- **Rooms**: create, rename and delete rooms.
- **Switch combinations**: every combination is a frame with 1 to n fields. Each field gets a device insert and a cover, for example *Wippschalter-Einsatz Kreuzschaltung* (2000/7 US) with *Wippe 1-fach* (2506-914). Inserts that bring their own cover, such as the socket 20 EUC-914, need no cover.
- **Compatibility**: the cover list of a field offers only covers that fit the insert and the design line of the frame. Every combination shows whether it is complete; missing parts, unfitting covers and unconfirmed compatibility are named per field.
- **Device database** (title bar, database icon): frames, inserts and covers with brand, article number, type designation, text, EAN, product image, price with price date, source and *Mein Bestand* (stock). Shipped entries can be changed (saved as own entries) and own articles added, including the inserts a cover fits.
- **Material list**: quantities over all rooms, stock, quantity to order and order value.
- **CSV export**: `Materialliste.csv` and `Raumliste.csv` for spreadsheets (semicolon, decimal comma, UTF-8).

## Shipped catalog

Busch-Jaeger Busch-balance® SI in alpine white, read from [Elektro-Wandelt](https://www.elektro-wandelt.de/Schalter-Steckdosen/Busch-Jaeger-Schaltermaterial/Busch-balance-SI/) on 2026-11-30 (gross prices including 19 % VAT):

| Kind | Type | Text |
|---|---|---|
| Frame | 1721-914, 1722-914, 1723-914, 1724-914 | Abdeckrahmen 1- to 4-fach |
| Insert | 20 EUC-914 | SCHUKO® Steckdosen-Einsatz mit Steckanschluss (brings its cover) |
| Insert | 2000/6 US, 2000/5 US, 2000/6/6 US-101, 2000/7 US, 2000/6 USK | Wippschalter-Einsätze: Aus/Wechsel, Serie, Wechsel/Wechsel, Kreuz, Kontroll-Wechsel |
| Cover | 2506-914, 2505-914, 1789-914 | Wippe 1-fach, Wippe Serienschalter, Wippe mit kleiner roter Kalotte |

Which cover fits which insert is taken from the product texts and the product bundles of the supplier. It is marked as not confirmed until the user has checked it in the device database. Prices change; the price date is stored with every article.

## Data

| What | Where |
|---|---|
| Settings (theme, recent projects) | `%LOCALAPPDATA%\AnWa-E-Planer\settings.json` |
| Projects | `%LOCALAPPDATA%\AnWa-E-Planer\Projects\<Projektname>.json` |
| Own catalog entries and stock | `%LOCALAPPDATA%\AnWa-E-Planer\Catalog\own-articles.json`, `inventory.json` |
| Logs | `%LOCALAPPDATA%\AnWa-E-Planer\logs\log-<date>.jsonl` |

The theme button in the title bar switches between system, light and dark.

## Development

Requirements: Windows, .NET SDK 11 and the AnWa-Soft design package in the local feed `D:\Workspace\Claude\Design\packages` (built with `dotnet pack -c Release` in the Design repository, see `nuget.config`).

```text
dotnet build -warnaserror
dotnet test
dotnet format --verify-no-changes
dotnet run --project src/AnWaEPlaner.App
```

```text
src/AnWaEPlaner.Core/         catalog, project, compatibility check, material list, CSV export, settings (no WPF)
src/AnWaEPlaner.App/          WPF application
tests/AnWaEPlaner.Core.Tests/ xUnit tests of Core
assets/icon/                  application icon as .svg and .png
docs/                         implementation plan
```

The rules for working on this repository are in [AGENTS.md](AGENTS.md); changes are listed in [CHANGELOG.md](CHANGELOG.md).
