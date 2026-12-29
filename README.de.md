# AnWa-E-Planer

[English](README.md) | **Deutsch**

AnWa-E-Planer ist ein Windows-Programm, das hilft, die Elektroinstallation eines Hauses zu planen und das Material zu bestellen. Es ist eine Planungshilfe und ersetzt nicht die Planung, Installation und Abnahme durch eine Elektrofachkraft.

## Stand

Die Oberfläche ist deutsch und nutzt das AnWa-Soft-Design (das Aussehen von AnWa-Solar). Version 0.10.3 plant die Schalter-, Steckdosen- und Datenkombinationen und die weitere Ausstattung eines Hauses Geschoss für Geschoss und Raum für Raum, dazu den Verteiler mit FI-Schutzschaltern und Stromkreisen, prüft Mindestausstattung und Verteiler und erstellt die Materialliste und die Bestellliste je Lieferant. Installiert wird es mit einem MSI. Die Meilensteine stehen in [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md) (englisch).

Das [Handbuch](docs/manual/manual.de.md) erklärt alle Funktionen Schritt für Schritt, auch [auf Englisch](docs/manual/manual.en.md); im Programm öffnet F1 das deutsche Handbuch.

![Hauptfenster mit einem erfundenen Projekt](docs/manual/images/main.png)

## Funktionen

- **Projekte**: ein Projekt je Haus. Beim Start öffnet der Projektdialog das letzte Projekt (Eingabetaste), eines der zuletzt geöffneten, eine andere Projektdatei oder ein neues Projekt; die Titelleiste wechselt das Projekt und ändert Name, Adresse und Notizen.
- **Geschosse und Räume**: Geschosse in ihrer Reihenfolge (zum Beispiel Keller, Erdgeschoss, Obergeschoss), Räume nach Geschoss gruppiert, je mit Raumart und Fläche.
- **Schalterkombinationen**: Jede Kombination ist ein Rahmen mit 1 bis n Feldern. Jedes Feld bekommt einen Geräteeinsatz und eine Abdeckung, zum Beispiel *Wippschalter-Einsatz Kreuzschaltung* (2000/7 US) mit *Wippe 1-fach* (2506-914). Einsätze mit eigener Abdeckung, etwa die Steckdose 20 EUC-914, brauchen keine weitere. Die Kombinationen eines Raums sortierst du von Hand: Ziehe eine Karte am Griff (links von Position im Raum) auf eine andere oder nutze Nach oben/Nach unten im Kontextmenü des Griffs; die Reihenfolge wird gespeichert und gilt auch für die Raumliste.
- **Kompatibilität**: Die Abdeckungsliste eines Felds bietet nur Abdeckungen an, die zum Einsatz und zur Serie des Rahmens passen. Jede Kombination zeigt, ob sie vollständig ist; fehlende Teile, unpassende Abdeckungen und unbestätigte Kompatibilität werden je Feld genannt.
- **Gerätedatenbank** (Titelleiste, Datenbank-Symbol): Rahmen, Einsätze und Abdeckungen mit Marke, Artikelnummer, Typbezeichnung, Text, EAN, Produktbild, Preis mit Preisstand, Quelle und *Mein Bestand*. Mitgelieferte Einträge lassen sich ändern (gespeichert als eigene Einträge), eigene Artikel hinzufügen, auch mit den Einsätzen, auf die eine Abdeckung passt.
- **Weitere Ausstattung** je Raum ohne Katalogartikel: Leuchtenauslässe, Netzwerkanschlüsse, TV/SAT, Telefon, zusätzliche UP-Dosen und Kabel in Metern.
- **Mindestausstattung nach DIN 18015-2**: eine Tabelle der Raumarten (Titelleiste, Klemmbrett-Symbol) mit den Mindestzahlen an Steckdosen, Leuchtenauslässen, Daten-, TV/SAT- und Telefonanschlüssen, auf Wunsch nach Fläche geteilt. Die mitgelieferte Tabelle enthält die Werte der DIN 18015-2:2021-10, die der Auszug auf [elektrofachkraft.de](https://www.elektrofachkraft.de/sicheres-arbeiten/beleuchtungsschaltungen-in-mehrparteienwohnanlagen) zeigt (Küche, Wohnzimmer bis und über 20 m², Esszimmer bis 16 m², Schlaf-/Kinder-/Gästezimmer bis und über 16 m², Bad; Steckdosen = allgemein + IuK/RuK), und eine Zeile „Sonstiger Raum“ mit 1 Leuchtenauslass und 1 Steckdose für Räume, die nicht in der Tabelle der Norm stehen; andere Raumarten haben keine Werte. Die Werte gelten als nicht bestätigt, bis du sie mit der Norm verglichen hast. Jeder Raum zeigt geplant gegen gefordert.
- **Verteiler und Stromkreise** (Titelleiste, Schalter-Symbol): Hager-Gehäuse, FI-Schutzschalter und Stromkreise mit LS-Schalter, Kabeltyp und von Hand eingetragener Kabellänge. FI und LS tragen ein Kennzeichen (zum Beispiel FI 1 oder F3); die Stromkreise sind nach FI gruppiert, in der Reihenfolge der FI-Kennzeichen und mit den Stromkreisen ohne FI zuletzt, und innerhalb einer Gruppe nach dem LS-Kennzeichen sortiert (F2 vor F10). Ein neuer Stromkreis bekommt die nächste Nummer nach dem höchsten Kennzeichen. Auswahllisten in den Räumen, Hinweise und Materialliste nennen einen Stromkreis mit Kennzeichen und Name. Geräte und Ausstattung der Räume werden den Stromkreisen zugeordnet. Die Prüfung nennt Stromkreise ohne LS oder FI, einen mehrpoligen LS hinter einem zweipoligen FI, einen LS über dem Wert der Kabeltabelle und mehr Teilungseinheiten, als das Gehäuse hat.
- **Übersichtsschaltpläne** (Verteilerfenster, *Schaltpläne…*): je Stromkreis ein Übersichtsschaltplan aus dem Projekt: der FI mit Kennzeichen und Typ, der LS mit Kennzeichen und Bemessungswert (zum Beispiel B16), das Kabel mit der Aderzahl als Striche, Typ und Länge und eine Abzweigdose je Raum mit den Installationspunkten des Stromkreises nebeneinander. Ein Punkt ist eine Schalterkombination mit den Feldern, die zum Stromkreis gehören, gezeichnet mit den Zeichen des Installationsplans (Steckdose mit Schutzkontakt, Aus-, Wechsel-, Doppelwechsel-, Kreuz- und Serienschalter, Taster, Dimmer, Daten- und Antennensteckdose, Elektrogerät); die Steckdosen eines Rahmens sind ein Zeichen mit ihrer Zahl (/2, /4), Datendosen ebenso. Jeder Leuchtenauslass und jede weitere Ausstattung ist ein eigener Punkt. Das Zeichen eines Schalters folgt dem Feld *Schaltung* seines Katalogartikels. Ohne geplante Verdrahtung ist der Plan schematisch und sagt das auch. Er wird in einem Fenster gezeigt, über den Druckdialog gedruckt oder als PDF gespeichert (Querformat, der gezeigte Stromkreis oder alle, je eine Seite) und als SVG gespeichert.
- **Verdrahtungs-Editor** (*Verdrahtung bearbeiten* im Schaltplanfenster): beginnt mit der automatischen Anordnung und speichert die Verdrahtung des Stromkreises mit der ersten Änderung im Projekt. Werkzeuge: auswählen und verschieben (Abzweigdosen und Geräte mit der Maus auf einem 10-px-Raster, die Leitungen folgen), *Abzweigdose setzen*, *Verbinden* (Anfang, dann Ende: Einspeisung, Dose oder Gerät), löschen (Entf) und *Zurücksetzen…* zur automatischen Anordnung. Eine Leitung, die eine Abzweigdose zu einer Dose oder einem Gerät verlässt, das weder daneben noch genau darunter oder darüber liegt, geht schräg ab, nach unten oder oben, und läuft dann waagerecht und senkrecht weiter; *Abgang an der Abzweigdose* stellt sie je Leitung stattdessen auf waagerecht, oben, unten, links oder rechts, zum Beispiel um die letzte Steckdose rechts an der Dose anzuschließen. Leitungen treffen Schalter und Taster an ihrem Kreis, sodass eine Leitung von einem Schalter zum nächsten Gerät am Schalter beginnt; eine Leuchte hat ihren Abgang zum anderen Ende hin: oben unter einer Dose, unten darüber, links oder rechts daneben. Eine Steckdose oder ein anderes oben angeschlossenes Gerät, das von unten versorgt wird, erreicht die Leitung ein Raster darüber: Sie steigt gerade von der Dose (oder dem anderen Ende) bis auf diese Höhe, läuft hinüber und von oben hinein; nur wenn das andere Ende fast unter dem Gerät liegt, steigt sie mit einem kleinen Umweg daneben auf. Kreise bleiben weiß, wo Leitungen enden. Dosen und Geräte lassen sich auf dem ganzen Blatt unterhalb der Überschrift platzieren. Eine ausgewählte Leitung bekommt einen Kabeltyp (leer = das Kabel des Stromkreises), die Aderzahl (leer = aus dem Kabeltyp) und ihre Länge, und Aderstriche und Kabeltext lassen sich mit der Maus entlang der Leitung ziehen; eine Dose bekommt ihre Bezeichnung; Dosen und Geräte eine Höhe in cm, die der Plan zeigt; ein Gerät mit Einsätzen für Aus- und Wechselschaltung die Verwendung jedes Schalters als Aus- oder Wechselschalter, die sein Zeichen bestimmt. Der Plan zeigt dann Aderstriche, Kabeltypen und Längen der Leitungen. Haben Leitungen Längen, ist die Kabellänge des Stromkreises ihre Summe je Kabeltyp: Der Verteiler zeigt sie statt der eingetragenen Länge, und die Materialliste bestellt danach. Die Abzweigdosen aller Verdrahtungen kommen in die Materialliste, als die im Materialbereich unter *Abzweigdose* gewählte Dose oder nur gezählt ohne Artikel. Geräte, die einem Stromkreis erst nach dem Zeichnen zugeordnet wurden, erscheinen unverbunden darunter; die Verteilerprüfung nennt Stromkreise, deren Verdrahtung nicht alle Geräte erreicht, und prüft den Kabeltyp jeder Leitung gegen den LS.
- **Kabeltabelle**: Kabeltypen mit dem höchsten LS-Nennstrom für die Verlegeart, vom Benutzer eingetragen und bestätigt (DIN VDE 0298-4); ohne Werte ausgeliefert.
- **Materialliste**: Mengen über alle Räume, Bestand, Bestellmenge und Bestellwert. Gerätedosen (eine je Feld) und zusätzliche UP-Dosen werden als ganze Packungen der gewählten Dose bestellt; die Kabelmeter der Stromkreise und Räume je Kabeltyp als günstigste ganze Ringe oder als Meterware. Der Hinweis einer Zeile nennt die benötigte Menge. Ausstattung ohne Artikel steht darunter.
- **Bestellliste** (Titelleiste, Einkaufswagen-Symbol): die zu bestellenden Artikel (Menge minus *Mein Bestand*) nach Lieferant mit Summen, die Ausstattung ohne Artikel, die noch zu beschaffen ist, und geplante Artikel, die im Katalog fehlen. Eine CSV-Datei je Lieferant (`Bestellliste <Lieferant>.csv`, Artikelnummer und Menge zuerst) und Drucken, auch als PDF mit „Microsoft Print to PDF“. Ein Doppelklick öffnet die Produktseite. AnWa-E-Planer verschickt nie Bestellungen.
- **CSV-Export**: `Materialliste.csv` und `Raumliste.csv` (mit Geschoss und Ausstattung) für Tabellenkalkulationen (Semikolon, Dezimalkomma, UTF-8).
- **Handbuch** (Titelleiste, Buch-Symbol, oder F1 in jedem Fenster): öffnet das deutsche Handbuch im Browser.

## Mitgelieferter Katalog

Busch-Jaeger Busch-balance® SI in alpinweiß, die LAN-Datendosen, die Elektro-Wandelt dazu anbietet, und Gehäuse, FI- und LS-Schalter von Hager (technische Werte aus der Datentabelle der jeweiligen Produktseite), gelesen bei [Elektro-Wandelt](https://www.elektro-wandelt.de/Schalter-Steckdosen/Busch-Jaeger-Schaltermaterial/Busch-balance-SI/) am 30.11.2026 (Bruttopreise inklusive 19 % MwSt.):

| Art | Typ | Text |
|---|---|---|
| Rahmen | 1721-914, 1722-914, 1723-914, 1724-914 | Abdeckrahmen 1- bis 4-fach |
| Einsatz | 20 EUC-914 | SCHUKO® Steckdosen-Einsatz mit Steckanschluss (bringt seine Abdeckung mit) |
| Einsatz | 2000/6 US, 2000/5 US, 2000/6/6 US-101, 2000/7 US, 2000/6 USK | Wippschalter-Einsätze: Aus/Wechsel, Serie, Wechsel/Wechsel, Kreuz, Kontroll-Wechsel (die *Schaltung* jeweils nach dem Produktnamen) |
| Abdeckung | 2506-914, 2505-914, 1789-914 | Wippe 1-fach, Wippe Serienschalter, Wippe mit kleiner roter Kalotte |
| Abdeckung | 1803-914, 1803-02-914 | Zentralscheibe UAE/IAE 1-fach und 2-fach für Datendosen |
| Einsatz (Wandelt) | NET1U, NET2U | Netzwerk-Anschlussdose RJ45 Cat. 6a, 1 und 2 Buchsen |
| Verteiler (Hager) | VU24NC, VU36NC, VU48NC | Kleinverteiler volta 2, 3 und 4 × 12 TE |
| FI (Hager) | CDA225D, CDA240D, CDA425D, CDA440D, CDA463D | FI-Schutzschalter Typ A 30 mA, 2- und 4-polig, 25 bis 63 A |
| Dose (Kaiser) | 1555-05 | Unterputz-Geräte-Verbindungsdose, 66 mm tief, 25 Stück |
| Kabel | NYM-J 3×1,5, 3×2,5, 5×1,5, 5×2,5 | Mantelleitung, Ringe mit 50 und 100 m |
| Kabel | NYM-J 5×4, 5×6, 5×10 | Mantelleitung, Meterware und Ringe mit 50 m |
| LS (Hager) | MBN106 … MBN132, MCN116, MBN316, MBN320 | Leitungsschutzschalter 6 kA, B 6 bis 32 A, C 16 A, 3-polig B 16/20 A |

Welche Abdeckung auf welchen Einsatz passt, stammt aus den Produkttexten und Produkt-Bundles des Händlers. Es gilt als nicht bestätigt, bis du es in der Gerätedatenbank geprüft hast. Preise ändern sich; der Preisstand ist bei jedem Artikel gespeichert. Alle mitgelieferten Daten, die auf deine Bestätigung warten, stehen mit ihren Quellen in [docs/DATA_CHECKLIST.md](docs/DATA_CHECKLIST.md).

## Installation

Installiere `AnWaEPlaner-Setup-X.Y.Z.msi` (deutsches Setup, für alle Benutzer nach `C:\Program Files\AnWa-E-Planer`, mit Verknüpfung im Startmenü). Eine neuere Version ersetzt die installierte. Deine Daten in `%LOCALAPPDATA%\AnWa-E-Planer` bleiben beim Aktualisieren und Deinstallieren erhalten. Wie das MSI gebaut wird, beschreibt [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) (englisch).

## Daten

| Was | Wo |
|---|---|
| Einstellungen (Design, Breite der Bereiche, zuletzt geöffnete Projekte) | `%LOCALAPPDATA%\AnWa-E-Planer\settings.json` |
| Projekte | `%LOCALAPPDATA%\AnWa-E-Planer\Projects\<Projektname>.json` |
| Kabeltabelle | `%LOCALAPPDATA%\AnWa-E-Planer\cables.json` |
| Werte der Mindestausstattung | `%LOCALAPPDATA%\AnWa-E-Planer\minimum-equipment.json` |
| Eigene Katalogeinträge und Bestand | `%LOCALAPPDATA%\AnWa-E-Planer\Catalog\own-articles.json`, `inventory.json` |
| Sicherungen vor einem Import | `%LOCALAPPDATA%\AnWa-E-Planer\Backups\Sicherung-<Datum>-<Uhrzeit>.zip` |
| Protokolle | `%LOCALAPPDATA%\AnWa-E-Planer\logs\log-<Datum>.jsonl` |

Die Design-Schaltfläche in der Titelleiste wechselt zwischen System, hell und dunkel.

### Umzug auf einen anderen PC

Die Schaltfläche *Daten exportieren und importieren* in der Titelleiste und *Daten…* im Projektdialog beim Start schreiben die Stammdaten – eigene Katalogeinträge, Bestand, Werte der Mindestausstattung und Kabeltabelle – und auf Wunsch alle Projekte in eine ZIP-Datei (`AnWa-E-Planer-Daten-<Datum>.zip`). Auf dem anderen PC importiert derselbe Dialog die Datei:

- Die Stammdaten jenes PCs werden durch die der Datei ersetzt; für eine Tabelle, die in der Datei fehlt, gilt wieder die mitgelieferte.
- Die Projekte der Datei kommen dazu; ein Projekt mit gleichem Dateinamen wird ersetzt, alle anderen bleiben. Der Dialog nennt die Projekte, die ersetzt würden, bevor etwas geschrieben wird.
- Vor dem Import werden alle vorhandenen Daten als `Backups\Sicherung-<Datum>-<Uhrzeit>.zip` gesichert; eine solche Sicherung lässt sich wieder importieren, um den Import zurückzunehmen.
- Die Datei wird zuerst geprüft: nur die oben genannten Dateien, jede lesbar als das, was sie ist; alles andere wird abgelehnt, und nichts wird geändert.
- Einstellungen (Design, Breite der Bereiche, zuletzt geöffnete Projekte) gehören zu jedem PC und werden nicht übertragen.

## Entwicklung

Voraussetzungen: Windows, .NET SDK 11 und das AnWa-Soft-Designpaket im lokalen Feed `D:\Workspace\Claude\Design\packages` (gebaut mit `dotnet pack -c Release` im Design-Repository, siehe `nuget.config`).

```text
dotnet build -warnaserror
dotnet test
dotnet format --verify-no-changes
dotnet run --project src/AnWaEPlaner.App
```

Die Umgebungsvariable `ANWA_E_PLANER_DATA` ersetzt den Datenordner `%LOCALAPPDATA%\AnWa-E-Planer` (Einstellungen, Projekte, Protokolle), zum Beispiel für Testläufe, die die echten Daten nicht berühren dürfen.

Nach einer Änderung an `docs/manual/manual.de.md` wird seine Seite neu geschrieben; ein Test vergleicht beide:

```text
dotnet run --project src/AnWaEPlaner.ManualBuilder -- docs/manual
```

```text
src/AnWaEPlaner.Core/          Katalog, Projekt, Kompatibilitätsprüfung, Materialliste, CSV-Export, Einstellungen (ohne WPF)
src/AnWaEPlaner.App/           WPF-Anwendung
src/AnWaEPlaner.ManualBuilder/ Entwicklerwerkzeug: schreibt docs/manual/manual.de.html, die Seite, die F1 öffnet
tests/AnWaEPlaner.Core.Tests/  xUnit-Tests von Core
assets/icon/                   Programmsymbol als .svg und .png
installer/                     WiX-5-Installer-Projekt
tools/Build-Installer.ps1      Bauanleitung des MSI
docs/                          Handbuch, Umsetzungsplan, Bereitstellung, Prüfliste der unbestätigten Daten
```

Die Regeln für die Arbeit an diesem Repository stehen in [AGENTS.md](AGENTS.md), die Änderungen in [CHANGELOG.md](CHANGELOG.md) (beide englisch).

## Lizenz

MIT-Lizenz, siehe [LICENSE](LICENSE).

Die Lizenz gilt für Quellcode und Dokumentation dieses Repositorys. Die mitgelieferten Katalogdaten (Produktnamen und -texte, Artikelnummern, Preise, über ihre Adresse eingebundene Produktbilder) stammen von den genannten Herstellern und Händlern; deren Rechte bleiben bei ihnen.
