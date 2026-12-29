# Manual AnWa-E-Planer

AnWa-E-Planer helps you plan the electrical installation of a house and order the material: rooms with sockets, switches and lights, distribution board and circuits, single-line diagrams, material list and order list.

The user interface is German. This manual names the German labels in bold and explains them in English. In the program, F1 opens the German manual.

> **Planning aid:** The program does not replace the planning, installation and acceptance by a qualified electrician. Some of the supplied data are not confirmed yet, see [Unconfirmed data](#unconfirmed-data).

## Contents

- [First steps](#first-steps)
- [Projects](#projects)
- [Floors and rooms](#floors-and-rooms)
- [Switch combinations](#switch-combinations)
- [Further equipment](#further-equipment)
- [Minimum equipment after DIN 18015-2](#minimum-equipment-after-din-18015-2)
- [Distribution board and circuits](#distribution-board-and-circuits)
- [Cable table](#cable-table)
- [Single-line diagrams](#single-line-diagrams)
- [Editing the wiring](#editing-the-wiring)
- [Material list](#material-list)
- [Order list](#order-list)
- [Device database](#device-database)
- [Unconfirmed data](#unconfirmed-data)
- [Data, backup and another PC](#data-backup-and-another-pc)
- [If something does not work](#if-something-does-not-work)

## First steps

Download `AnWaEPlaner-Setup-X.Y.Z.msi` from [GitHub](https://github.com/anwa/AnWa-E-Planer/releases) and run it. The program runs on Windows (x64) and is installed to `C:\Program Files\AnWa-E-Planer` with a Start menu entry. A newer version replaces the installed one. Your data stay on update and uninstall.

![Main window: rooms on the left, the selected room in the middle, the material on the right](images/main.png)

This is how your plan takes shape:

1. Create a project with its floors and rooms.
2. Plan the switch combinations and the further equipment of each room.
3. Choose the enclosure, the RCDs and the circuits of the distribution board.
4. Assign the devices and equipment of the rooms to the circuits.
5. Enter cables and lengths, by hand or in the wiring.
6. Check the material list and the order list, and order from the supplier.

The buttons at the top right, from left to right:

| Button | Effect |
|---|---|
| **Projekt wechseln** | open, switch or create a project |
| **Projektdaten** | change name, address and notes |
| **Gerätedatenbank** | device database: articles, prices and stock |
| **Verteiler und Stromkreise** | distribution board: RCDs, MCBs, cables, lengths and diagrams |
| **Mindestausstattung** | minimum equipment per room type |
| **Bestellliste** | order list per supplier |
| **Daten exportieren und importieren** | data for another PC |
| **CSV-Export** | material list and room list for a spreadsheet |
| **Design** | switches between system, light and dark |
| **Handbuch** | opens the manual in the browser |
| **Info** | version, folders and contact, with **Kopieren** for the clipboard |

These keys are available:

| Key | Effect |
|---|---|
| F1 | the manual, in every window |
| Enter in the project dialog | open the selected project |
| Enter in the field for a new room | add the room |
| Del in the wiring | delete the selected cable or junction box |
| Esc in the wiring | cancel a connection you have started |

Drag the gap between two areas to change their width. The program remembers it.

## Projects

Every house is a project. At the start, the project dialog shows the projects opened last; the latest one is selected.

![Project dialog at the start](images/start.png)

- **Öffnen** or a double click opens the selected project.
- **Neues Projekt…** creates a project with a name and, if you like, address and notes.
- **Andere…** opens a project file that is not in the list. It stays where it is and is saved there.
- **Daten…** takes over data from another PC, see [Data, backup and another PC](#data-backup-and-another-pc).

The program saves changes by itself. There is no button for it, and no undo.

## Floors and rooms

**Geschosse…** above the list of rooms opens the floors, ordered from bottom to top, for example Keller, Erdgeschoss, Obergeschoss. You can add, rename, order and delete them. A floor that still has rooms cannot be deleted.

Create a room at the bottom left with its name and floor. Its data then appear in the middle: name, **Geschoss** (floor), **Raumart (DIN 18015-2)** (room type) and **Fläche m²** (floor area). The program needs room type and area only for the minimum equipment. The list of rooms names the number of combinations per room and how many of them are incomplete.

## Switch combinations

A combination is a frame with one or more fields. Every field takes a device, for example a switch insert, and a cover. Devices that bring their own cover, such as the socket 20 EUC-914, need no other.

1. Click **Kombination hinzufügen** and enter the **Position im Raum** (position in the room), for example "Tür".
2. Choose the **Rahmen** (frame). It sets the number of fields. If you change to a smaller frame later, the last fields are dropped with their contents.
3. Choose the **Gerät** (device) of each field and then the cover. Only covers are offered that, according to the device database, fit the device and the design line of the frame. If exactly one fits, the program fills it in.
4. Choose the **Stromkreis** (circuit) of each field once you have created circuits.

Every combination shows its state:

| Label | Meaning |
|---|---|
| **Vollständig** | all parts chosen, fitting and confirmed |
| **Prüfen** | all parts chosen, but a compatibility is not confirmed |
| **Unvollständig** | a part is missing or does not fit |

What is missing is written below the field. For an unconfirmed compatibility, hold the mouse over it to see the source.

To change the order of the combinations, drag a card by the handle at its top left onto another card. A right click on the handle offers **Nach oben** (up) and **Nach unten** (down).

## Further equipment

Below, you plan what has no article: light outlet, network outlet, TV/SAT outlet, telephone outlet, flush-mounted box (UP-Dose), cable and others. Choose the kind and click **Ausstattung hinzufügen**. Enter description, quantity and circuit in the table, cables in metres.

These items have no price. The material list shows them under **OHNE ARTIKEL** (without article). Boxes and cables are the exception: if the program finds a fitting article, they go into the order. For a cable, the description has to name the cable type, for example `NYM-J 3×1,5`.

## Minimum equipment after DIN 18015-2

If a room has a room type, the program compares **Soll** (required) with **Geplant** (planned) for sockets, light outlets, data outlets, TV/SAT outlets and telephone outlets. It counts sockets and data outlets from the combinations, so a double data outlet counts as two. Lights, TV and telephone come from the further equipment, additional network outlets too.

- **Erfüllt** (met): no value that is checked falls short.
- **Unter Mindestausstattung** (below the minimum): at least one value falls short. This is a hint and blocks nothing.
- **Nicht geprüft** (not checked): there is no value, because the room type is missing, nothing is entered for it or for this area, or the area is missing.

A dash under "Soll" means that no value is entered. That does not count as met.

![Table of the minimum equipment](images/minimum.png)

**Mindestausstattung** in the title bar opens the table. It comes with the values that a published excerpt of DIN 18015-2:2021-10 shows; the source is named above the table. Room types missing there, such as hall and toilet, have no values. The additional sockets per 1.20 m of worktop in the kitchen and the connections for refrigerator, extractor hood and cooker are not included either.

Enter the values from your edition of the standard or compare them with it. **bis m²** splits a room type by floor area; if it is empty, the row applies to every larger area. New rows are made in the last row of the table. Tick **Werte von mir mit der Norm abgeglichen** (values compared with the standard by me) only when everything is right. If you change a value later, the tick stays: remove it yourself until you have compared again.

## Distribution board and circuits

![Distribution board with two RCDs and circuits](images/board.png)

1. Choose the enclosure on the left. Below it you see how many modules (TE) are used.
2. Create the RCDs with **FI hinzufügen**. Each has a designation (**Kennzeichen**), for example FI 1.
3. Create the circuits with **Stromkreis hinzufügen**. Each gets a designation, name, RCD, MCB (LS-Schalter), cable and length.
4. Close the window and assign the devices and equipment to the circuits in the rooms.

The circuits are grouped by RCD and sorted by designation, F2 before F10. Circuits without an RCD come last. A new circuit gets the next number. The column **Punkte** counts the devices and equipment assigned.

If you delete an RCD, its circuits have no RCD afterwards. If you delete a circuit, its devices are no longer assigned to a circuit.

The program checks the board and names, for example:

- circuits without MCB, RCD, cable or length
- a multi-pole MCB behind a 2-pole RCD
- an MCB larger than the value of the cable table
- more modules than the enclosure has
- a wiring that does not reach all devices

This check is not complete. The program does not calculate selectivity, voltage drop, disconnection conditions or diversity.

## Cable table

**Kabeltabelle…** opens the cable types with the highest rated current of the MCB. The table comes without values, because the permitted value depends on laying method, grouping and ambient temperature (DIN VDE 0298-4). Enter the values for your laying method, name the source and then tick **Werte von mir mit der Norm abgeglichen**.

If a value is missing, the board says so at the circuit. The MCB is not checked then.

## Single-line diagrams

**Schaltpläne…** in the board window shows a single-line diagram (Übersichtsschaltplan) per circuit: RCD, MCB, cable with number of conductors and length, junction boxes and devices with the symbols of installation plans.

![Single-line diagram of a lighting circuit](images/diagram.png)

Without a wiring of your own, the program arranges the diagram itself: one junction box per room with the devices of the room behind it. This is schematic, and the note below the diagram says so.

- A switch combination is one point of the diagram. Several sockets in one frame are one symbol with a number.
- The symbol of a switch follows the field **Schaltung** in the device database.
- **Als SVG speichern…** saves the diagram shown as a vector graphic.
- **Drucken / PDF…** prints in landscape. For a PDF file, choose "Microsoft Print to PDF" as printer. With **Alle Stromkreise drucken**, every circuit gets a page of its own.

## Editing the wiring

Switch on **Verdrahtung bearbeiten** above the diagram. It starts from the automatic layout. With your first change, this becomes the wiring of the circuit and is saved with the project.

![Wiring of a hall with three junction boxes](images/wiring.png)

| Tool | How it works |
|---|---|
| **Auswählen und verschieben** | drag boxes and devices with the mouse; they snap to a grid, and the cables follow |
| **Abzweigdose setzen** | click into the diagram to place a junction box |
| **Verbinden** | click the start, then the end of a cable: feed, box or device |
| **Löschen** | removes the selected cable or junction box |
| **Zurücksetzen…** | discards the wiring and returns to the automatic layout |

The properties of the selection are on the right:

- **Cable:** cable type (empty: as the circuit), conductors (empty: from the cable type), length and **Abgang an der Abzweigdose**, the side where it leaves the junction box: automatic, horizontal or a fixed side.
- **Junction box:** name and height.
- **Device:** height. For an insert for off and two-way switching, you also choose whether it is used as an off switch (Ausschalter) or a two-way switch (Wechselschalter). This decides its symbol.

You can drag the number of conductors and the text along the cable with the mouse. A cable may also run from a switch to the next device.

As soon as one cable has a length, the sum of the cables per cable type applies to the circuit. The column **Länge m** of the board is then locked. So enter all lengths, otherwise the order lacks cable.

If you assign more devices to the circuit later, they appear below the diagram as "nicht angeschlossen" (not connected).

## Material list

The right side of the main window lists the material for all rooms and the board: quantity, stock, quantity to order and sum. **Bestellwert (abzüglich Bestand)**, the order value less stock, only contains articles with a price; the program names missing prices below it.

- **Device boxes:** one per field of a combination, plus the flush-mounted boxes of the further equipment. Whole packs of the box chosen under **Gerätedose** are ordered.
- **Junction boxes:** from the wiring of the circuits. Choose an article under **Abzweigdose**, otherwise they are only counted.
- **Cables:** the metres per cable type from circuits and rooms, as the cheapest choice of whole rings or goods by the metre. The program does not add waste.

**CSV exportieren** writes `Materialliste.csv` and `Raumliste.csv` into a folder of your choice. The room list names every part with floor, room and position.

## Order list

![Order list by supplier](images/order.png)

The order list contains what is missing after subtracting your stock (**Mein Bestand**), grouped by supplier. A double click on a row opens the product page. **NOCH ZU BESCHAFFEN (OHNE ARTIKEL)** lists what you have to get yourself.

- **CSV je Lieferant…** saves one file per supplier, for example for the quick order of a shop.
- **Drucken / PDF…** prints the whole list.

The program never sends orders. Prices change; compare them with the product page before you order.

## Device database

![Device database with the list of articles and the details](images/catalog.png)

It comes with articles from the range of Elektro-Wandelt: frames, inserts and covers of the series Busch-balance® SI in alpine white, network outlets, enclosures, RCDs and MCBs by Hager, a device box and sheathed cables. Every article names its price, price date and product page. Prices are gross. The program loads product pictures from the supplier's site; without internet they stay empty.

- If you change a supplied article, **Speichern** saves it as an entry of your own. From then on your version applies, even if a new program version brings other prices.
- **Eigenen Eintrag löschen** removes your version. If the article was supplied, the original applies again.
- **Neuer Artikel** creates an article of your own. For a cover, choose the inserts it fits under **Passt auf diese Geräte**.
- Enter your stock (**Mein Bestand**) at the article. The material list and the order list subtract it. The stock applies to all projects.

## Unconfirmed data

The program comes with three things that nobody has checked for you:

| What | Where it comes from | Where you confirm it |
|---|---|---|
| which cover fits which insert | product texts and product bundles of the supplier | **Gerätedatenbank**, tick **Kompatibilität von mir geprüft** |
| minimum equipment per room type | published excerpt of DIN 18015-2:2021-10 | **Mindestausstattung**, tick **Werte von mir mit der Norm abgeglichen** |
| highest rated current of the MCB per cable | no values, you enter them | **Kabeltabelle…**, tick **Werte von mir mit der Norm abgeglichen** |

Until then the program shows "Prüfen" or "nicht bestätigt". The tick in the device database applies to the whole article. If a cover does not fit one of its inserts, first remove that insert under **Passt auf diese Geräte**.

A combination that is complete and confirmed only means that its parts fit together. It says nothing about the installation.

## Data, backup and another PC

All data are in `%LOCALAPPDATA%\AnWa-E-Planer`:

| What | Where |
|---|---|
| Projects | `Projects` |
| Own articles and stock | `Catalog` |
| Minimum equipment | `minimum-equipment.json` |
| Cable table | `cables.json` |
| Settings | `settings.json` |
| Backups made before an import | `Backups` |
| Logs | `logs` |

![Exporting and importing data](images/transfer.png)

To take the data to another PC:

1. Open **Daten exportieren und importieren** and click **Exportieren…**. This makes a ZIP file with your own articles, the stock, both tables and, if **Projekte einschließen** is ticked, all projects of the folder `Projects`.
2. On the other PC, click **Datei wählen…**. The program checks the file and shows what is in it and which projects would be replaced.
3. **Importieren** takes over the data. It replaces the own articles, the stock and the tables of that PC, and projects with the same file name. Other projects stay.

Before every import, the program saves a backup of all existing data. You can import it in the same way and so undo the import. The program does not make regular backups: export your data yourself from time to time. Settings are not transferred.

## If something does not work

- **A cover is missing in the selection:** In the device database it is not entered for this device, or it belongs to another design line than the frame.
- **The length of a circuit cannot be changed:** It comes from the wiring. Change the lengths there.
- **The minimum equipment is not checked:** Choose a room type and enter the floor area. Some room types have no values.
- **Cables are in the material list without an article:** There is no article for the cable type. The cable type of the article must be named as in the cable table.
- **A project cannot be opened because it was saved with a newer version:** Install the same or a newer version of the program on this PC.
- **Anything else:** **Info** names version, folders and contact. The logs contain details about errors.
