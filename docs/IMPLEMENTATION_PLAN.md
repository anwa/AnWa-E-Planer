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
- [x] Combinations sorted by hand with drag and drop (v0.8.5)
- [x] Export and import of master data and projects as one ZIP file, for another PC, with a backup before every import (v0.8.6)
- [x] Designations (Kennzeichen) for RCDs and MCBs; circuits grouped by RCD and sorted by MCB designation (v0.8.7)
- [x] Compatibility in the catalog (`FitsInserts`, `IncludesCover`, design line) with source and confirmation; check per combination and field
- [x] Device database window: shipped Busch-balance® SI articles from Elektro-Wandelt, own entries, stock, product images
- [x] Material list with stock and order value; CSV export of material list and room list

## M3 – Projects (`feature/projects`, v0.3.0)

- [x] One project file per house in `%LOCALAPPDATA%\AnWa-E-Planer\Projects`, name, address and notes
- [x] Start dialog with the last and recent projects, another project file and a new project; project switch in the title bar

## M4 – Floors and further room equipment (`feature/room-equipment`, v0.4.0)

- [x] Floors with order; rooms grouped by floor; room type and floor area
- [x] Further equipment per room (light outlets, network, TV/SAT, telephone, extra boxes, cables) with quantity and description
- [x] LAN data outlets with Busch-balance® SI covers in the device database
- [x] Minimum equipment per room type after DIN 18015-2 as user-entered and user-confirmed table; check per room
- [x] Device boxes (one per field) and equipment without article in the material list and the CSV export
- [x] Values of DIN 18015-2:2021-10 from a cited source shipped as not confirmed (v0.8.0)
- [ ] Values of DIN 18015-2 confirmed by the user; room types without values in the source (Flur, WC, Hausarbeitsraum, ...) filled in from the standard

## M5 – Circuits and distribution board (`feature/circuits`, v0.5.0)

- [x] Hager enclosures, RCDs and MCBs from Elektro-Wandelt in the device database
- [x] Board with enclosure, RCDs and circuits (MCB, cable type, cable length by hand); assignment of devices and equipment to circuits
- [x] Board check (MCB, RCD, poles, cable table, modules) and cable table entered and confirmed by the user
- [x] Board parts and circuit cables in the material list
- [ ] Values of the cable table entered and confirmed by the user
- [ ] Cable lengths estimated from rooms and floors (decided later)

## M6 – Catalog and material list (`feature/boxes-cables-din`, v0.8.0)

- [x] Article catalog (manufacturer, article number, price, source) from supplier data, own entries in the per-user folder (v0.2.0)
- [x] Material list derived from the planning, with quantities per article and missing articles shown as missing (v0.2.0)
- [x] Boxes and cables as articles with package size; whole packs and the cheapest rings in the material list (v0.8.0)

## M7 – Order list and export (`feature/order-list`, v0.6.0)

- [x] Supplier per article; order list per supplier with sums, equipment still to procure and articles missing in the catalog
- [x] CSV per supplier and printing as PDF through the Windows print dialog; orders are never sent by the application

## M8 – Installer and release (`feature/installer`, v0.7.0)

- [x] WiX 5 installer (German, per machine, Start menu shortcut, no license page) and build recipe `tools/Build-Installer.ps1` as in AnWa-Solar
- [x] `docs/DEPLOYMENT.md` with the build recipe and the build records
- [x] First release built from its tag in a clean worktree (v0.7.0)

## M9 – Single-line diagrams (`feature/circuit-diagram`, v0.9.0)

- [x] Single-line diagram (Übersichtsschaltplan) per circuit, built from the project: RCD, MCB, cable with its number of conductors, one junction box per room with the devices of the circuit
- [x] Window from the board with the list of circuits; print or PDF (landscape, one circuit or all, one page each) and SVG file
- [x] Symbols of installation plans; one point per switch combination with its fields on the circuit, sockets and data outlets of a frame as one symbol /n; switch symbol from the catalog field Schaltung (v0.9.1)
- [ ] Printing checked by the user

## M10 – Wiring editor (`feature/wiring-editor`, v0.10.0)

- [x] Wiring of a circuit saved in the project (schema 4): junction boxes and cable sections between board, boxes and installation points, with cable type, number of conductors and length
- [x] Junction boxes and points moved freely with the mouse on a grid; the cable sections follow; the start layout is the automatic one
- [x] Use of a universal switch (off or two-way) set per field where the catalog does not decide it
- [x] Cable length of a circuit as the sum of its sections per cable type when sections are entered; otherwise the length entered by hand
- [x] Junction box as catalog article; the number of boxes of the wiring in the material list
- [x] Board check: cable types of the sections against the MCB, devices the wiring does not reach
- [x] Conductor strokes and cable text moved along their cable; circles of boxes, switches and lights stay white; cables meet a switch or light at its circle, so cables from a switch to the next device are drawn as such; diagonal exits from a box up and down, optionally straight; mounting height of boxes and devices (v0.10.1)
- [x] Lights with their line towards the other end (up, down, left, right); a small detour into devices connected at their top from below; exit at the box chosen per section (automatic, horizontal, up, down, left, right); the whole sheet below the title usable for placing (v0.10.2)
- [x] A device above its box fed straight up from the box to one grid above it, without a diagonal exit or a second step (v0.10.3)
- [x] The diagram window settles at every window size (v0.11.1)

## M11 – Manual (`feature/manual`, v0.11.0)

- [x] Manual in German and English with pictures of an invented project, checked against the program; a test compares the names in bold with the application, the links, the pictures and both languages
- [x] The German manual opened with F1 in every window and from the title bar
- [x] `README.de.md`, and a German check list of all unconfirmed data with their sources (`docs/DATA_CHECKLIST.md`)
- [ ] Unconfirmed data checked by the user
