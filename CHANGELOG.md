# Changelog

All user-visible changes of AnWa-E-Planer.

## v0.11.1 (2026-12-30)

- Fixed: the window Übersichtsschaltpläne no longer keeps a processor core busy at certain window sizes, where its scroll bar came and went without end.

## v0.11.0 (2026-12-29)

- New: manual in German and English (`docs/manual`). The button Handbuch in the title bar and F1 in every window, also in dialogs, open the German manual in the browser.

## v0.10.3 (2026-12-03)

- Changed: a socket or another device connected at its top that lies above its box is fed straight up from the box to one grid above it, then across and down into it, without a diagonal exit and without a second step. Only when the box lies almost below the device the cable still rises beside it with the small detour.

## v0.10.2 (2026-12-03)

- Changed: a light has its line towards the other end of the cable: up when it is below the box, down when it is above, left or right when it is beside (within 2.5 grids in height); with several cables one line per side.
- Changed: a socket or another device connected at its top that is fed from below gets a small detour: one grid above it, 2.5 grids sideways, then down into it.
- New: Abgang an der Abzweigdose per cable: automatic (straight or diagonal), horizontal, up, down, left or right; it replaces the check box of v0.10.1, whose setting is kept as horizontal.
- Changed: boxes and devices can be moved over the whole sheet below the title, also above the first box beside the board.
- Fixed: of overlapping cable labels the one nearest to the mouse is picked.

## v0.10.1 (2026-12-03)

- New: the conductor strokes and the cable text of a section are dragged along their cable with the mouse.
- New: mounting height in cm for junction boxes and devices, shown in the diagram.
- Changed: circles of junction boxes, switches, push-buttons and lights, and the appliance box, are filled white, so that cables end at their edge.
- Changed: cables meet a switch, push-button or light at its circle; a cable from a switch to the next device is drawn from the switch.
- Changed: a cable leaves a junction box diagonally, downwards or upwards, when its other end is neither beside nor directly below or above the box; Gerade von der Dose abgehen lets it leave horizontally. The automatic layout leaves more room below the boxes for that.
- Fixed: the position of the cable text along diagonal parts of a cable.

## v0.10.0 (2026-12-02)

- New: wiring editor in the diagram window (Verdrahtung bearbeiten). Junction boxes are set, moved and named, cable sections are drawn between the feed, the boxes and the devices, and devices are moved with the mouse on a grid. A section takes cable type, number of conductors and length; the diagram shows them with the conductor strokes. Zurücksetzen… returns to the automatic layout.
- New: the use of a universal switch insert (Aus- und Wechselschaltung) is set per switch as off or two-way switch and decides its symbol.
- New: when the sections of a wiring have lengths, the cable length of the circuit is their sum per cable type; the board shows it, and the material list orders it per cable type.
- New: junction boxes of the wiring in the material list, as the box chosen under Abzweigdose in the material panel or counted without article.
- New: the board check checks the cable type of every section against the MCB and names circuits whose wiring does not reach all devices.
- Changed: projects are saved with schema 4 (ids of combinations and equipment items, wiring, use of universal switches); earlier versions of AnWa-E-Planer do not open them.

## v0.9.1 (2026-12-02)

- Changed: the single-line diagram uses the symbols of installation plans: socket outlet with protective contact, off, two-way, double two-way, intermediate and series switch, push-button, dimmer, data and antenna outlet, appliance.
- Changed: every switch combination is one point of the diagram with the fields that belong to the circuit, in their order; the sockets of a frame are one symbol with their number (/2, /4), as are data outlets. Two switches in one frame stay two switches. Every light outlet and further equipment item is a point of its own, with its description.
- New: catalog field Schaltung for switch inserts (Ausschalter, Aus- und Wechselschalter, Wechsel-, Doppelwechsel-, Kreuz-, Serienschalter, Taster, Dimmer); it decides the switch symbol. The shipped Busch-Jaeger inserts carry it as their product names state it, for example 2000/7 US Kreuzschaltung.

## v0.9.0 (2026-12-02)

- New: single-line diagram (Übersichtsschaltplan) per circuit. The button Schaltpläne… in the board window opens the diagrams of all circuits: RCD, MCB, cable with its number of conductors and length, and one junction box per room with the devices assigned to the circuit. A diagram is printed or saved as PDF through the print dialog (landscape; the shown circuit or all circuits, one page each) and saved as SVG file. The wiring is schematic, one junction box per room.

## v0.8.7 (2026-11-30)

- Changed: the field Name of an RCD is now called Kennzeichen; existing names are kept as designations.
- New: a Kennzeichen for every LS-Schalter (first column of the circuits). New circuits get the next number of the highest designation, for example F11 after F10.
- New: the circuits are grouped by RCD (header with designation and type, the circuits without RCD last) and sorted by LS designation within a group, F2 before F10. The RCDs are sorted by designation. The order is saved and also used for the circuit selection in the rooms, which now shows designation and name, as do the findings and the material list.

## v0.8.6 (2026-11-30)

- New: Daten exportieren und importieren, for working on another PC. The button in the title bar and Daten… in the project dialog at start write the master data (own catalog entries, Mein Bestand, minimum equipment, cable table) and, if chosen, the projects into one ZIP file, and import such a file: the master data are replaced, projects are added or replace the project with the same file name. The file is checked before anything is written, and the current data are saved first as a backup in the folder Backups. Settings stay on each PC.

## v0.8.5 (2026-11-30)

- New: The switch combinations of a room can be sorted by hand. Drag a card by the handle left of Position im Raum onto another card; the target card is outlined, and the room scrolls when the mouse is near its upper or lower edge. The context menu of the handle has Nach oben and Nach unten. The order is saved with the project.

## v0.8.4 (2026-11-30)

- Fixed: In rooms with many switch combinations, the labels Rahmen, Gerät, Abdeckung and Stromkreis lay on the selected value instead of above it. The labels of the combinations now have a fixed position.
- Fixed: A room whose room type is not in the minimum equipment table showed the room type of the room selected before. The selection list now shows the saved room type.

## v0.8.3 (2026-11-30)

- Fixed: Sockets and data outlets were not counted in the minimum equipment once an article had been saved in the device database, because the editor did not keep the device function and the number of outlets. The editor now shows and saves Funktion (Steckdose, Schalter/Taster, Datenanschluss, Sonstiges) and Anschlüsse for inserts, and own entries saved by earlier versions take function and outlets from the shipped article with the same article number.

## v0.8.2 (2026-11-30)

- Fixed: Started at the end of the setup ("AnWa-E-Planer starten"), the project dialog opened behind the setup and other windows and had no taskbar button, so the application seemed not to start. The project dialog at start now has a taskbar button and comes to the front.

## v0.8.1 (2026-11-30)

- Fixed: The cable length of a circuit could only be entered when the click hit the narrow input field exactly; a click elsewhere in the cell selected the cell, and the typed digits were lost. The length is now an ordinary table column: click the cell and type.
- New: The widths of the panes can be changed with the splitters between Räume, Raum and Material, between Artikel and Details in the device database, and between FI-Schutzschalter and Stromkreise; the widths are saved.
- New: In the device database, Marke, Lieferant, Serie, Kabeltyp, Auslösecharakteristik and FI-Typ are selection lists of the values already used, with free input; the Preisstand is chosen with a date picker.
- New: Logs are written into the data folder; the environment variable `ANWA_E_PLANER_DATA` replaces the data folder.

## v0.8.0 (2026-11-30)

- New: Boxes and cables are catalog articles with price and package size: Kaiser 1555-05 Geräte-Verbindungsdose (25 pieces) and NYM-J 3×1,5 to 5×10 as rings of 50/100 m or by the metre, from Elektro-Wandelt.
- New: The material list and the order list order the device boxes (one per field) and the extra flush-mounted boxes as whole packs of the chosen box, and the cable metres per cable type as the cheapest whole rings; the needed quantity is named per line. The device box is chosen below the material list.
- New: The minimum equipment table contains the values of DIN 18015-2:2021-10 from the excerpt on elektrofachkraft.de (kitchen, living room, dining room, bedroom, bathroom) and "Sonstiger Raum"; they are marked as not confirmed. Room types without values in the source stay unchecked.
- Changed: The room types of the minimum equipment table follow the standard's table (Wohnzimmer, Esszimmer, Schlaf-/Kinder-/Gästezimmer instead of Wohn-/Schlafraum); rooms with the old type "Wohn-/Schlafraum" need a new room type.
- New: The device database edits cable type and package size; CSV files and the printed order list contain the note per line.

## v0.7.0 (2026-11-30)

- New: Windows installer (MSI, German setup): per machine into `C:\Program Files\AnWa-E-Planer` with a Start menu shortcut and the option to start AnWa-E-Planer at the end; a newer version replaces the installed one, and the data in `%LOCALAPPDATA%\AnWa-E-Planer` stays on update and uninstall.

## v0.6.0 (2026-11-30)

- New: Order list (title bar, cart icon). The articles to order, quantity minus *Mein Bestand*, grouped by supplier with line and supplier sums; below, the equipment without article still to procure and planned articles that are not in the catalog.
- New: CSV export of one order list per supplier, with article number and quantity first, and printing of the order list, also as PDF through "Microsoft Print to PDF". A double click on a line opens the product page in the browser. Orders are never sent by the application.
- New: Every article has a supplier; the shipped articles name Elektro-Wandelt, and the device database edits it.

## v0.5.0 (2026-11-30)

- New: Distribution board and circuits (title bar). Hager enclosure, RCDs and circuits with MCB, cable type and cable length entered by hand; module use of the enclosure.
- New: Every device field and equipment item of a room can be assigned to a circuit; the circuit list shows the number of assigned points.
- New: Board check: circuit without MCB or RCD, multi-pole MCB behind a 2-pole RCD, MCB above the highest rating of the cable table, more modules than the enclosure has, missing cable or length.
- New: Cable table with the highest MCB rating per cable type, entered and confirmed by the user; the shipped table lists the cable types without values.
- New: Hager articles from Elektro-Wandelt: Kleinverteiler volta VU24NC, VU36NC, VU48NC; FI-Schutzschalter CDA225D, CDA240D, CDA425D, CDA440D, CDA463D; LS-Schalter MBN106, MBN110, MBN113, MBN116, MBN120, MBN125, MBN132, MCN116, MBN316, MBN320, with width in modules, poles, rated current, characteristic or RCD type.
- New: The material list contains the board parts and the cables of the circuits in metres; the device database edits enclosures, RCDs and MCBs.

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
