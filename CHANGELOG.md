# Changelog

All user-visible changes of AnWa-E-Planer.

## v0.4.0 (2026-11-30)

- New: Floors. Rooms are grouped by floor in the room list; floors are added, renamed, ordered and deleted in the dialog **Geschosse…**. Projects of earlier versions put all rooms on the floor "Erdgeschoss".
- New: Room type and floor area per room.
- New: Further equipment per room: light outlets, network outlets, TV/SAT, telephone, extra flush-mounted boxes and cables (metres), without article and price.
- New: Minimum equipment after DIN 18015-2. A table per room type (and optionally floor area) with the minimum numbers of sockets, light outlets, data, TV/SAT and telephone outlets, entered and confirmed by the user; every room shows planned against required. The shipped table lists the room types without values.
- New: LAN data outlets in the device database: Wandelt NET1U and NET2U (RJ45 Cat. 6a) with the Busch-balance® SI covers Zentralscheibe UAE 1803-914 and 1803-02-914 (compatibility from the supplier's product bundles, not confirmed).
- New: The material list shows the equipment without article and the device boxes, one per field of the combinations; the CSV files contain them, and the room list contains the floor.

## v0.3.0 (2026-11-30)

- New: Several projects, one file per house in `%LOCALAPPDATA%\AnWa-E-Planer\Projects`. The project dialog at start offers the last project, the recent projects, another project file and a new project; closing it ends the application.
- New: Title bar buttons to switch the project and to edit its name, address and notes; the project name is shown in the window title.
- Changed: The project of v0.2.0 (`Projects\Projekt.json`) appears in the project dialog and is opened unchanged.

## v0.2.0 (2026-11-30)

- New: Rooms with switch combinations. A combination is a frame with one field per gang; each field holds a device insert and a cover, unless the insert brings its own cover (sockets).
- New: Compatibility check. The cover list offers only covers that fit the insert and the design line of the frame; every combination and field shows missing parts, unfitting covers and unconfirmed compatibility.
- New: Device database with shipped Busch-Jaeger Busch-balance® SI articles from Elektro-Wandelt (frames 1- to 4-fach, socket 20 EUC-914, switch inserts 2000/6 US, 2000/5 US, 2000/6/6 US-101, 2000/7 US, 2000/6 USK, rockers 2506-914, 2505-914, 1789-914) with article number, type, text, EAN, product image, price and price date. Entries can be changed and own articles added; the stock (*Mein Bestand*) is stored per article.
- New: Material list with stock, quantity to order and order value; CSV export of the material list and the room list.
- Changed: The user interface is German only; the language no longer follows Windows.

## v0.1.0 (2026-11-30)

- New: Application frame in the AnWa-Soft design: main window with title bar, theme toggle (system, light, dark) and About window.
- New: German and English user interface, following the Windows display language.
- New: Settings in `%LOCALAPPDATA%\AnWa-E-Planer\settings.json` and structured logs in `%LOCALAPPDATA%\AnWa-E-Planer\logs`.
