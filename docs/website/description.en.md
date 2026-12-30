## Which socket goes where, and what do I have to order?

AnWa-E-Planer leads you through the electrical installation of your house, room by room. You decide where switches, sockets and lights go, assign them to circuits and draw the wiring. From this the program makes single-line diagrams, a material list and an order list for each supplier. So you are well prepared when you talk to your electrician.

## What the program can do

**Planning rooms**

- **Projects, floors and rooms:** Every house is a project of its own. Changes are saved automatically.
- **Switch combinations:** You put together frames, devices and covers. Only covers are offered that, according to the device database, fit the device and the design line. A missing part is named at its field.
- **Further equipment:** You can plan light outlets, network, TV, telephone, additional boxes and cables even without an article.
- **Minimum equipment after DIN 18015-2**, the German standard for homes: Every room compares planned with required sockets and outlets. You complete and confirm the values with your edition of the standard.

**Distribution board and circuits**

- **Board:** Enclosure, RCDs and circuits with circuit breaker, cable and length. You see how many modules are used.
- **Check:** The program names circuits without RCD, circuit breaker or cable, numbers of poles that do not match, circuit breakers that are too large and an overfilled board.
- **Cable table:** For each cable type you enter the highest rated current of the circuit breaker for your laying method. Every circuit is checked against it.

**Diagrams and wiring**

- **Single-line diagrams:** One diagram per circuit with the symbols of installation plans, to print, as PDF through the print dialog or as SVG file.
- **Editing the wiring:** You place junction boxes, draw cables and enter cable type, conductors, lengths and mounting heights. The lengths go into the material list.

**Material and order**

- **Material list:** Quantities of all rooms, less your stock. Boxes are counted in whole packs, cables as the cheapest rings or by the metre.
- **Order list:** Sorted by supplier with totals, to print or as CSV file. You place the order with the supplier yourself.
- **Device database:** Supplied articles with price, price date and source. You can change them and add articles of your own.
- **CSV export:** Material list and room list for your spreadsheet.

**Also**

- **Moving to another PC:** Projects and your own data in one ZIP file. A backup is made before every import.
- **Manual with F1** in every window (in German; the English manual is on this page), light and dark design.

## Getting started

1. Download the setup and run it. You need Windows 11 (x64); .NET is included. The setup is not signed, so Windows warns about an unknown publisher. Compare the checksum on this page.
2. Create a new project at the start, then floors and rooms.
3. Plan the first room: add a switch combination, choose a frame, insert devices.
4. Create the circuits in the distribution board and assign the devices to them.

A newer version replaces the installed one and keeps your data.

## Data and network

- Projects, your own articles, tables, settings and logs are in `%LOCALAPPDATA%\AnWa-E-Planer` on your computer. This folder stays when you uninstall the program.
- The program loads product pictures from the site of the supplier Elektro-Wandelt when you use a device or look at it in the device database. The supplier sees your IP address then. Without internet the pictures stay empty and everything else works.
- Your plans are not transmitted. Product pages open in your browser.

## Limits

- AnWa-E-Planer is a planning aid. Planning, installation and acceptance are the job of a qualified electrician.
- The program does not calculate voltage drop, selectivity, disconnection conditions or diversity.
- Which cover fits which device comes from the supplier, the values of the minimum equipment from a published excerpt of the standard. Both are marked as not confirmed until you have checked them. Some room types have no values.
- The cable table contains no values. If in doubt, let your electrician set them.
- The supplied catalogue contains the switch range Busch-balance SI in alpine white, network outlets, enclosures, RCDs and circuit breakers by Hager, a device box and common sheathed cables. Prices change.
- The program never sends orders.
- The user interface is only available in German.
