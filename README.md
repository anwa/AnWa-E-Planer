# AnWa-E-Planer

**English** | [Deutsch](README.de.md)

AnWa-E-Planer is a Windows desktop tool that helps to plan the electrical installation of a house and to order its material. It is a planning aid and does not replace the planning, installation and acceptance by a qualified electrician.

## Status

The user interface is German and uses the AnWa-Soft design (the look and feel of AnWa-Solar). Version 0.11.0 plans the switch, socket and data combinations and the further equipment of a house floor by floor and room by room, the distribution board with RCDs and circuits, checks the minimum equipment and the board, and produces the material list and the order list per supplier. It is installed with an MSI. The milestones are listed in [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md).

The [manual](docs/manual/manual.en.md) explains all functions step by step, also [in German](docs/manual/manual.de.md); in the program, F1 opens the German manual.

![Main window with an invented project](docs/manual/images/main.png)

## Features

- **Projects**: one project per house. At start the project dialog opens the last project (Enter), one of the recent projects, another project file, or creates a new one; the title bar switches the project and edits name, address and notes.
- **Floors and rooms**: floors in their order (for example Keller, Erdgeschoss, Obergeschoss), rooms grouped by floor, each with room type and floor area.
- **Switch combinations**: every combination is a frame with 1 to n fields. Each field gets a device insert and a cover, for example *Wippschalter-Einsatz Kreuzschaltung* (2000/7 US) with *Wippe 1-fach* (2506-914). Inserts that bring their own cover, such as the socket 20 EUC-914, need no cover. The combinations of a room are sorted by hand: drag a card by its handle (left of Position im Raum) onto another card, or use Nach oben/Nach unten in the context menu of the handle; the order is saved and used by the room list.
- **Compatibility**: the cover list of a field offers only covers that fit the insert and the design line of the frame. Every combination shows whether it is complete; missing parts, unfitting covers and unconfirmed compatibility are named per field.
- **Device database** (title bar, database icon): frames, inserts and covers with brand, article number, type designation, text, EAN, product image, price with price date, source and *Mein Bestand* (stock). Shipped entries can be changed (saved as own entries) and own articles added, including the inserts a cover fits.
- **Further equipment** per room without catalog article: light outlets, network outlets, TV/SAT, telephone, extra flush-mounted boxes and cables in metres.
- **Minimum equipment after DIN 18015-2**: a table of room types (title bar, clipboard icon) with the minimum numbers of sockets, light outlets, data, TV/SAT and telephone outlets, optionally split by floor area. The shipped table contains the values of DIN 18015-2:2021-10 that the excerpt on [elektrofachkraft.de](https://www.elektrofachkraft.de/sicheres-arbeiten/beleuchtungsschaltungen-in-mehrparteienwohnanlagen) shows (kitchen, living room up to and over 20 m², dining room up to 16 m², bedroom/children's/guest room up to and over 16 m², bathroom; sockets = general + IuK/RuK) and a row "Sonstiger Raum" with 1 light outlet and 1 socket for rooms the standard's table does not list; other room types have no values. The values are marked as not confirmed until the user has checked them against the standard. Every room shows planned against required.
- **Distribution board and circuits** (title bar, switch icon): Hager enclosure, RCDs (FI) and circuits with MCB (LS), cable type and cable length entered by hand. RCDs and MCBs carry a designation (Kennzeichen, for example FI 1 or F3); the circuits are grouped by RCD in the order of the RCD designations, with the circuits without RCD last, and sorted by MCB designation within a group (F2 before F10). A new circuit gets the next number of the highest designation. Lists of circuits in the rooms, the findings and the material list name a circuit by designation and name. Devices and equipment items of the rooms are assigned to circuits. The check names circuits without MCB or RCD, a multi-pole MCB behind a 2-pole RCD, an MCB above the value of the cable table, and more modules than the enclosure has.
- **Single-line diagrams** (board window, *Schaltpläne…*): an Übersichtsschaltplan per circuit, built from the project: the RCD with its designation and type, the MCB with its designation and rating (for example B16), the cable with the number of conductors as strokes, type and length, and one junction box per room with the installation points of the circuit side by side. A point is a switch combination with the fields that belong to the circuit, drawn with the symbols of installation plans (socket outlet with protective contact, off, two-way, double two-way, intermediate and series switch, push-button, dimmer, data and antenna outlet, appliance); the sockets of a frame are one socket symbol with their number (/2, /4), as are data outlets. Every light outlet or further equipment item is a point of its own. The symbol of a switch follows the field *Schaltung* of its catalog article. Without a planned wiring the diagram is schematic and says so. It is shown in a window, printed or saved as PDF through the print dialog (landscape, the shown circuit or all, one page each) and saved as SVG.
- **Wiring editor** (*Verdrahtung bearbeiten* in the diagram window): starts from the automatic layout and saves the wiring of the circuit in the project with the first change. Tools: select and move (junction boxes and devices with the mouse on a 10 px grid, the cables follow), *Abzweigdose setzen*, *Verbinden* (start, then end: feed, box or device), delete (Entf) and *Zurücksetzen…* back to the automatic layout. A cable that leaves a junction box towards a box or device that is neither beside nor directly below or above it leaves the box diagonally, downwards or upwards, then runs horizontally and vertically; *Abgang an der Abzweigdose* sets it per cable to horizontal, up, down, left or right instead, for example to connect the last socket at the right of the box. Cables meet a switch or push-button at its circle, so that a cable from a switch to the next device starts at the switch; a light has its line towards the other end: up below a box, down above it, left or right beside it. A socket or other device connected at its top that is fed from below is entered from one grid above it: the cable rises straight from the box (or the other end) to that height, runs across and goes down into it; only when the other end lies almost below the device does it rise beside it with a small detour. Circles stay white where cables end. Boxes and devices can be placed on the whole sheet below the title. A selected cable section takes a cable type (empty = the cable of the circuit), the number of conductors (empty = from the cable type) and its length, and its conductor strokes and cable text are dragged along the cable with the mouse; a box takes its name; boxes and devices a mounting height in cm, shown in the diagram; a device with universal switch inserts (Aus- und Wechselschaltung) the use of each switch as off or two-way switch, which decides its symbol. The diagram then shows the conductor strokes, cable types and lengths of the sections. When sections have lengths, the cable length of the circuit is their sum per cable type: the board shows it instead of the entered length, and the material list orders it. The junction boxes of all wirings go into the material list as the box chosen under *Abzweigdose* in the material panel, or counted without article. Devices assigned to a circuit after its wiring was drawn appear unconnected below it; the board check names circuits whose wiring does not reach all devices and checks the cable type of every section against the MCB.
- **Cable table**: cable types with the highest MCB rating for the laying method, entered and confirmed by the user (DIN VDE 0298-4); shipped without values.
- **Material list**: quantities over all rooms, stock, quantity to order and order value. Device boxes (one per field) and extra flush-mounted boxes are ordered as whole packs of the chosen box; the cable metres of the circuits and rooms as the cheapest whole rings or by the metre per cable type. The note of a line names the needed quantity. Equipment without article stays below.
- **Order list** (title bar, cart icon): the articles to order (quantity minus *Mein Bestand*) grouped by supplier with sums, the equipment without article that still has to be procured, and planned articles missing in the catalog. A CSV file per supplier (`Bestellliste <Lieferant>.csv`, article number and quantity first) and printing, also as PDF with "Microsoft Print to PDF". A double click opens the product page. AnWa-E-Planer never sends orders.
- **CSV export**: `Materialliste.csv` and `Raumliste.csv` (with floor and equipment) for spreadsheets (semicolon, decimal comma, UTF-8).

- **Manual** (title bar, book icon, or F1 in every window): opens the German manual in the browser.

## Shipped catalog

Busch-Jaeger Busch-balance® SI in alpine white, the LAN data outlets Elektro-Wandelt offers with it, and Hager enclosures, RCDs and MCBs (technical values from the data table of each product page), read from [Elektro-Wandelt](https://www.elektro-wandelt.de/Schalter-Steckdosen/Busch-Jaeger-Schaltermaterial/Busch-balance-SI/) on 2026-11-30 (gross prices including 19 % VAT):

| Kind | Type | Text |
|---|---|---|
| Frame | 1721-914, 1722-914, 1723-914, 1724-914 | Abdeckrahmen 1- to 4-fach |
| Insert | 20 EUC-914 | SCHUKO® Steckdosen-Einsatz mit Steckanschluss (brings its cover) |
| Insert | 2000/6 US, 2000/5 US, 2000/6/6 US-101, 2000/7 US, 2000/6 USK | Wippschalter-Einsätze: Aus/Wechsel, Serie, Wechsel/Wechsel, Kreuz, Kontroll-Wechsel (the *Schaltung* of each as its product name states it) |
| Cover | 2506-914, 2505-914, 1789-914 | Wippe 1-fach, Wippe Serienschalter, Wippe mit kleiner roter Kalotte |
| Cover | 1803-914, 1803-02-914 | Zentralscheibe UAE/IAE 1-fach and 2-fach for data outlets |
| Insert (Wandelt) | NET1U, NET2U | Netzwerk-Anschlussdose RJ45 Cat. 6a, 1 and 2 sockets |
| Enclosure (Hager) | VU24NC, VU36NC, VU48NC | Kleinverteiler volta 2, 3 and 4 × 12 TE |
| RCD (Hager) | CDA225D, CDA240D, CDA425D, CDA440D, CDA463D | FI-Schutzschalter Typ A 30 mA, 2- and 4-polig, 25 to 63 A |
| Box (Kaiser) | 1555-05 | Unterputz-Geräte-Verbindungsdose, 66 mm deep, 25 pieces |
| Cable | NYM-J 3×1,5, 3×2,5, 5×1,5, 5×2,5 | Mantelleitung, rings of 50 and 100 m |
| Cable | NYM-J 5×4, 5×6, 5×10 | Mantelleitung, by the metre and rings of 50 m |
| MCB (Hager) | MBN106 … MBN132, MCN116, MBN316, MBN320 | Leitungsschutzschalter 6 kA, B 6 to 32 A, C 16 A, 3-polig B 16/20 A |

Which cover fits which insert is taken from the product texts and the product bundles of the supplier. It is marked as not confirmed until the user has checked it in the device database. Prices change; the price date is stored with every article. All shipped data that wait for the user's confirmation are listed with their sources in [docs/DATA_CHECKLIST.md](docs/DATA_CHECKLIST.md) (German).

## Installation

Install `AnWaEPlaner-Setup-X.Y.Z.msi` (German setup, per machine into `C:\Program Files\AnWa-E-Planer`, Start menu shortcut). A newer version replaces the installed one. Your data in `%LOCALAPPDATA%\AnWa-E-Planer` stays on update and uninstall. How the MSI is built is described in [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md).

## Data

| What | Where |
|---|---|
| Settings (theme, pane widths, recent projects) | `%LOCALAPPDATA%\AnWa-E-Planer\settings.json` |
| Projects | `%LOCALAPPDATA%\AnWa-E-Planer\Projects\<Projektname>.json` |
| Cable table | `%LOCALAPPDATA%\AnWa-E-Planer\cables.json` |
| Minimum equipment values | `%LOCALAPPDATA%\AnWa-E-Planer\minimum-equipment.json` |
| Own catalog entries and stock | `%LOCALAPPDATA%\AnWa-E-Planer\Catalog\own-articles.json`, `inventory.json` |
| Backups made before an import | `%LOCALAPPDATA%\AnWa-E-Planer\Backups\Sicherung-<date>-<time>.zip` |
| Logs | `%LOCALAPPDATA%\AnWa-E-Planer\logs\log-<date>.jsonl` |

The theme button in the title bar switches between system, light and dark.

### Moving to another PC

The button *Daten exportieren und importieren* in the title bar, and *Daten…* in the project dialog at start, write the master data – own catalog entries, stock, minimum equipment values and cable table – and, if chosen, all projects into one ZIP file (`AnWa-E-Planer-Daten-<date>.zip`). On the other PC the same dialog imports the file:

- The master data of that PC are replaced by those of the file; a table the file does not contain falls back to the shipped one.
- The projects of the file are added; a project with the same file name is replaced, all others stay. The dialog names the projects that would be replaced before anything is written.
- Before the import, all current data are saved as `Backups\Sicherung-<date>-<time>.zip`; such a backup can be imported again to undo the import.
- The file is checked first: only the files listed above, each readable as what it is; anything else is rejected and nothing is changed.
- Settings (theme, pane widths, recent projects) belong to each PC and are not transferred.

## Development

Requirements: Windows, .NET SDK 11 and the AnWa-Soft design package in the local feed `D:\Workspace\Claude\Design\packages` (built with `dotnet pack -c Release` in the Design repository, see `nuget.config`).

```text
dotnet build -warnaserror
dotnet test
dotnet format --verify-no-changes
dotnet run --project src/AnWaEPlaner.App
```

The environment variable `ANWA_E_PLANER_DATA` replaces the data folder `%LOCALAPPDATA%\AnWa-E-Planer` (settings, projects, logs), for example for test runs that must not touch the real data.

After a change to `docs/manual/manual.de.md`, write its page again; a test compares them:

```text
dotnet run --project src/AnWaEPlaner.ManualBuilder -- docs/manual
```

```text
src/AnWaEPlaner.Core/         catalog, project, compatibility check, material list, CSV export, settings (no WPF)
src/AnWaEPlaner.App/          WPF application
src/AnWaEPlaner.ManualBuilder/ developer tool: writes docs/manual/manual.de.html, the page F1 opens
tests/AnWaEPlaner.Core.Tests/ xUnit tests of Core
assets/icon/                  application icon as .svg and .png
installer/                    WiX 5 installer project
tools/Build-Installer.ps1      build recipe of the MSI
docs/                         manual, implementation plan, deployment, check list of unconfirmed data
```

The rules for working on this repository are in [AGENTS.md](AGENTS.md); changes are listed in [CHANGELOG.md](CHANGELOG.md).

## License

MIT License, see [LICENSE](LICENSE).

The license covers the source code and documentation of this repository. The shipped catalog data (product names and texts, article numbers, prices, product images referenced by their address) come from the named manufacturers and suppliers; their rights stay with them.
