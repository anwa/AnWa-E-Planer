# Handbuch AnWa-E-Planer

AnWa-E-Planer hilft dir, die Elektroinstallation eines Hauses zu planen und das Material zu bestellen: Räume mit Steckdosen, Schaltern und Leuchten, Verteiler und Stromkreise, Übersichtsschaltpläne, Materialliste und Bestellliste.

> **Planungshilfe:** Das Programm ersetzt nicht die Planung, Installation und Abnahme durch eine Elektrofachkraft. Ein Teil der mitgelieferten Daten ist noch nicht bestätigt, siehe [Unbestätigte Daten](#unbestätigte-daten).

## Inhalt

- [Erste Schritte](#erste-schritte)
- [Projekte](#projekte)
- [Geschosse und Räume](#geschosse-und-räume)
- [Schalterkombinationen](#schalterkombinationen)
- [Weitere Ausstattung](#weitere-ausstattung)
- [Mindestausstattung nach DIN 18015-2](#mindestausstattung-nach-din-18015-2)
- [Verteiler und Stromkreise](#verteiler-und-stromkreise)
- [Kabeltabelle](#kabeltabelle)
- [Übersichtsschaltpläne](#übersichtsschaltpläne)
- [Verdrahtung bearbeiten](#verdrahtung-bearbeiten)
- [Materialliste](#materialliste)
- [Bestellliste](#bestellliste)
- [Gerätedatenbank](#gerätedatenbank)
- [Unbestätigte Daten](#unbestätigte-daten)
- [Daten, Sicherung und anderer PC](#daten-sicherung-und-anderer-pc)
- [Wenn etwas nicht klappt](#wenn-etwas-nicht-klappt)

## Erste Schritte

Lade `AnWaEPlaner-Setup-X.Y.Z.msi` von [GitHub](https://github.com/anwa/AnWa-E-Planer/releases) herunter und starte die Datei. Das Programm läuft unter Windows (x64) und liegt danach unter `C:\Program Files\AnWa-E-Planer` und im Startmenü. Eine neuere Version ersetzt die installierte. Deine Daten bleiben beim Aktualisieren und beim Deinstallieren erhalten.

![Hauptfenster: links die Räume, in der Mitte der gewählte Raum, rechts das Material](images/main.png)

So entsteht deine Planung:

1. Lege ein Projekt an und darin Geschosse und Räume.
2. Plane je Raum die Schalterkombinationen und die weitere Ausstattung.
3. Wähle im Verteiler das Gehäuse, die FI-Schutzschalter und die Stromkreise.
4. Ordne Geräte und Ausstattung in den Räumen den Stromkreisen zu.
5. Trage Kabel und Längen ein, von Hand oder in der Verdrahtung.
6. Prüfe Materialliste und Bestellliste und bestelle beim Lieferanten.

Die Schaltflächen oben rechts, von links nach rechts:

| Schaltfläche | Wirkung |
|---|---|
| **Projekt wechseln** | Projekt öffnen, wechseln oder neu anlegen |
| **Projektdaten** | Name, Adresse und Notizen ändern |
| **Gerätedatenbank** | Artikel, Preise und Bestand |
| **Verteiler und Stromkreise** | FI, LS, Kabel, Längen und Schaltpläne |
| **Mindestausstattung** | Werte je Raumart |
| **Bestellliste** | Bestellung je Lieferant |
| **Daten exportieren und importieren** | Daten für einen anderen PC |
| **CSV-Export** | Materialliste und Raumliste für eine Tabellenkalkulation |
| **Design** | wechselt zwischen System, hell und dunkel |
| **Handbuch** | öffnet dieses Handbuch im Browser |
| **Info** | Version, Ordner und Kontakt, mit **Kopieren** für die Zwischenablage |

Diese Tasten gibt es:

| Taste | Wirkung |
|---|---|
| F1 | dieses Handbuch, in jedem Fenster |
| Eingabe im Projektdialog | das ausgewählte Projekt öffnen |
| Eingabe im Feld für den neuen Raum | den Raum hinzufügen |
| Entf in der Verdrahtung | die ausgewählte Leitung oder Abzweigdose löschen |
| Esc in der Verdrahtung | eine begonnene Verbindung abbrechen |

Die Breite der Bereiche änderst du, indem du den Zwischenraum ziehst. Das Programm merkt sie sich.

## Projekte

Jedes Haus ist ein Projekt. Beim Start zeigt der Projektdialog die zuletzt geöffneten Projekte, das letzte ist ausgewählt.

![Projektdialog beim Start](images/start.png)

- **Öffnen** oder ein Doppelklick öffnet das ausgewählte Projekt.
- **Neues Projekt…** legt ein Projekt mit Namen an, auf Wunsch mit Adresse und Notizen.
- **Andere…** öffnet eine Projektdatei, die nicht in der Liste steht. Sie bleibt an ihrem Ort und wird dort gespeichert.
- **Daten…** übernimmt Daten von einem anderen PC, siehe [Daten, Sicherung und anderer PC](#daten-sicherung-und-anderer-pc).

Änderungen speichert das Programm von selbst. Eine Schaltfläche dafür gibt es nicht, und auch kein Rückgängig.

## Geschosse und Räume

**Geschosse…** über der Raumliste öffnet die Geschosse in der Reihenfolge von unten nach oben, zum Beispiel Keller, Erdgeschoss, Obergeschoss. Du kannst sie hinzufügen, umbenennen, ordnen und löschen. Ein Geschoss, in dem noch Räume liegen, lässt sich nicht löschen.

Einen Raum legst du unten links mit Name und Geschoss an. In der Mitte stehen dann seine Daten: Name, **Geschoss**, **Raumart (DIN 18015-2)** und **Fläche m²**. Raumart und Fläche braucht das Programm nur für die Mindestausstattung. Die Raumliste nennt je Raum die Zahl der Kombinationen und wie viele davon unvollständig sind.

## Schalterkombinationen

Eine Kombination ist ein Rahmen mit einem oder mehreren Feldern. In jedes Feld kommen ein Gerät, zum Beispiel ein Schaltereinsatz, und eine Abdeckung. Geräte, die ihre Abdeckung mitbringen, etwa die Steckdose 20 EUC-914, brauchen keine weitere.

1. Klicke auf **Kombination hinzufügen** und trage die **Position im Raum** ein, zum Beispiel „Tür“.
2. Wähle den **Rahmen**. Er bestimmt die Zahl der Felder. Wechselst du später auf einen kleineren Rahmen, entfallen die letzten Felder mit ihrem Inhalt.
3. Wähle je Feld das **Gerät** und danach die Abdeckung. Zur Wahl stehen nur Abdeckungen, die laut Gerätedatenbank zum Gerät und zur Serie des Rahmens passen. Passt genau eine, trägt das Programm sie ein.
4. Wähle je Feld den **Stromkreis**, sobald du Stromkreise angelegt hast.

Jede Kombination zeigt ihren Zustand:

| Anzeige | Bedeutung |
|---|---|
| **Vollständig** | alle Teile gewählt, passend und bestätigt |
| **Prüfen** | alle Teile gewählt, aber eine Kompatibilität ist nicht bestätigt |
| **Unvollständig** | es fehlt ein Teil, oder ein Teil passt nicht |

Was fehlt, steht unter dem Feld. Der Mauszeiger darauf zeigt bei einer unbestätigten Kompatibilität die Quelle.

Die Reihenfolge der Kombinationen änderst du, indem du eine Karte am Griff links oben auf eine andere ziehst. Ein Rechtsklick auf den Griff bietet **Nach oben** und **Nach unten**.

## Weitere Ausstattung

Darunter planst du, wofür es keinen Artikel gibt: Leuchtenauslass, Netzwerkanschluss, TV/SAT-Anschluss, Telefonanschluss, UP-Dose, Kabel und Sonstiges. Wähle die Art und klicke auf **Ausstattung hinzufügen**. Beschreibung, Menge und Stromkreis trägst du in der Tabelle ein, Kabel in Metern.

Diese Positionen haben keinen Preis. In der Materialliste stehen sie unter **OHNE ARTIKEL**. Ausnahmen sind UP-Dosen und Kabel: Findet das Programm dafür einen passenden Artikel, kommen sie in die Bestellung. Beim Kabel muss die Beschreibung dafür den Kabeltyp nennen, zum Beispiel `NYM-J 3×1,5`.

## Mindestausstattung nach DIN 18015-2

Hat ein Raum eine Raumart, vergleicht das Programm **Soll** und **Geplant** für Steckdosen, Leuchtenauslässe, Datenanschlüsse, TV/SAT-Anschlüsse und Telefonanschlüsse. Steckdosen und Datenanschlüsse zählt es aus den Kombinationen, eine Doppel-Datendose also als zwei Anschlüsse. Leuchten, TV und Telefon zählt es aus der weiteren Ausstattung, zusätzliche Netzwerkanschlüsse ebenso.

- **Erfüllt**: Kein geprüfter Wert ist unterschritten.
- **Unter Mindestausstattung**: Mindestens ein Wert ist unterschritten. Das ist ein Hinweis und sperrt nichts.
- **Nicht geprüft**: Es gibt keinen Wert, weil die Raumart fehlt, für sie oder für diese Fläche nichts eingetragen ist oder die Fläche fehlt.

Ein Strich beim Soll heißt: kein Wert eingetragen. Das gilt nicht als erfüllt.

![Tabelle der Mindestausstattung](images/minimum.png)

**Mindestausstattung** in der Titelleiste öffnet die Tabelle. Mitgeliefert sind die Werte, die ein veröffentlichter Auszug der DIN 18015-2:2021-10 zeigt; die Quelle steht über der Tabelle. Raumarten, die dort fehlen, zum Beispiel Flur und WC, haben keine Werte. Nicht enthalten sind auch die zusätzlichen Steckdosen je 1,20 m Arbeitsfläche in der Küche und die Anschlüsse für Kühlgerät, Dunstabzug und Herd.

Trage die Werte aus deiner Ausgabe der Norm ein oder vergleiche sie damit. **bis m²** teilt eine Raumart nach der Fläche auf; bleibt es leer, gilt die Zeile für jede größere Fläche. Neue Zeilen entstehen in der letzten Tabellenzeile. Erst wenn alles stimmt, setzt du den Haken bei **Werte von mir mit der Norm abgeglichen**. Änderst du später einen Wert, bleibt der Haken stehen: Nimm ihn dann selbst heraus, bis du wieder verglichen hast.

## Verteiler und Stromkreise

![Verteiler mit zwei FI-Schutzschaltern und Stromkreisen](images/board.png)

1. Wähle links den Verteiler. Darunter steht, wie viele Teilungseinheiten (TE) belegt sind.
2. Lege mit **FI hinzufügen** die FI-Schutzschalter an. Jeder hat ein **Kennzeichen**, zum Beispiel FI 1.
3. Lege mit **Stromkreis hinzufügen** die Stromkreise an. Jeder bekommt Kennzeichen, Name, FI, LS-Schalter, Kabel und Länge.
4. Schließe das Fenster und ordne in den Räumen Geräte und Ausstattung den Stromkreisen zu.

Die Stromkreise stehen nach FI gruppiert und sind nach ihrem Kennzeichen sortiert, F2 vor F10. Stromkreise ohne FI kommen zuletzt. Ein neuer Stromkreis bekommt die nächste Nummer. Die Spalte **Punkte** zählt die zugeordneten Geräte und Ausstattungen.

Löschst du einen FI, stehen seine Stromkreise danach ohne FI da. Löschst du einen Stromkreis, sind seine Geräte keinem Stromkreis mehr zugeordnet.

Das Programm prüft den Verteiler und nennt zum Beispiel:

- Stromkreise ohne LS-Schalter, ohne FI, ohne Kabel oder ohne Länge
- einen mehrpoligen LS-Schalter hinter einem zweipoligen FI
- einen LS-Schalter, der größer ist als der Wert der Kabeltabelle
- mehr Teilungseinheiten, als der Verteiler hat
- eine Verdrahtung, die nicht alle Geräte erreicht

Diese Prüfung ist nicht vollständig. Selektivität, Spannungsfall, Abschaltbedingungen und Gleichzeitigkeit berechnet das Programm nicht.

## Kabeltabelle

**Kabeltabelle…** öffnet die Kabeltypen mit dem höchsten LS-Nennstrom. Die Tabelle wird ohne Werte ausgeliefert, denn der zulässige Wert hängt von Verlegeart, Häufung und Umgebungstemperatur ab (DIN VDE 0298-4). Trage die Werte für deine Verlegeart ein, nenne die Quelle und setze danach den Haken bei **Werte von mir mit der Norm abgeglichen**.

Fehlt ein Wert, meldet der Verteiler das beim Stromkreis. Geprüft wird er dann nicht.

## Übersichtsschaltpläne

**Schaltpläne…** im Verteilerfenster zeigt je Stromkreis einen Übersichtsschaltplan: FI, LS-Schalter, Kabel mit Aderzahl und Länge, Abzweigdosen und Geräte mit den Zeichen des Installationsplans.

![Übersichtsschaltplan eines Lichtstromkreises](images/diagram.png)

Ohne eigene Verdrahtung ordnet das Programm den Plan selbst an: eine Abzweigdose je Raum, dahinter die Geräte des Raums. Das ist schematisch und steht so auch unter dem Plan.

- Eine Schalterkombination ist ein Punkt im Plan. Mehrere Steckdosen in einem Rahmen sind ein Zeichen mit einer Zahl.
- Das Zeichen eines Schalters folgt dem Feld **Schaltung** in der Gerätedatenbank.
- **Als SVG speichern…** speichert den angezeigten Plan als Vektorgrafik.
- **Drucken / PDF…** druckt im Querformat. Für eine PDF-Datei wählst du „Microsoft Print to PDF“ als Drucker. Mit **Alle Stromkreise drucken** bekommt jeder Stromkreis eine eigene Seite.

## Verdrahtung bearbeiten

Schalte über dem Plan **Verdrahtung bearbeiten** ein. Ausgangspunkt ist die automatische Anordnung. Mit deiner ersten Änderung wird sie zur Verdrahtung dieses Stromkreises und mit dem Projekt gespeichert.

![Verdrahtung eines Flurs mit drei Abzweigdosen](images/wiring.png)

| Werkzeug | So geht es |
|---|---|
| **Auswählen und verschieben** | Dosen und Geräte mit der Maus ziehen, sie rasten auf einem Raster ein und die Leitungen folgen |
| **Abzweigdose setzen** | in den Plan klicken |
| **Verbinden** | erst den Anfang, dann das Ende anklicken: Einspeisung, Dose oder Gerät |
| **Löschen** | entfernt die ausgewählte Leitung oder Abzweigdose |
| **Zurücksetzen…** | verwirft die Verdrahtung und ordnet wieder automatisch an |

Rechts stehen die Eigenschaften von dem, was ausgewählt ist:

- **Leitung:** Kabeltyp (leer: wie der Stromkreis), Adern (leer: aus dem Kabeltyp), Länge und **Abgang an der Abzweigdose**. Der Abgang ist automatisch, waagerecht oder an einer festen Seite.
- **Abzweigdose:** Bezeichnung und Höhe.
- **Gerät:** Höhe. Bei einem Einsatz für Aus- und Wechselschaltung wählst du auch, ob er als Ausschalter oder als Wechselschalter dient. Davon hängt sein Zeichen ab.

Aderzahl und Beschriftung kannst du mit der Maus entlang der Leitung ziehen. Eine Leitung darf auch von einem Schalter zum nächsten Gerät führen.

Sobald eine Leitung eine Länge hat, gilt für den Stromkreis die Summe der Leitungen je Kabeltyp. Im Verteiler ist die Spalte **Länge m** dann gesperrt. Trage deshalb alle Längen ein, sonst fehlt Kabel in der Bestellung.

Ordnest du einem Stromkreis später weitere Geräte zu, erscheinen sie unter dem Plan als „nicht angeschlossen“.

## Materialliste

Rechts im Hauptfenster steht das Material für alle Räume und den Verteiler: Menge, Bestand, was zu bestellen ist, und die Summe. **Bestellwert (abzüglich Bestand)** enthält nur Artikel mit Preis; fehlende Preise nennt das Programm darunter.

- **Gerätedosen:** eine je Feld einer Kombination, dazu die UP-Dosen der weiteren Ausstattung. Bestellt werden ganze Packungen der gewählten **Gerätedose**.
- **Abzweigdosen:** aus der Verdrahtung der Stromkreise. Wähle unter **Abzweigdose** einen Artikel, sonst werden sie nur gezählt.
- **Kabel:** die Meter je Kabeltyp aus Stromkreisen und Räumen, als günstigste Wahl aus ganzen Ringen oder Meterware. Verschnitt rechnet das Programm nicht dazu.

**CSV exportieren** schreibt `Materialliste.csv` und `Raumliste.csv` in einen Ordner deiner Wahl. Die Raumliste nennt jedes Teil mit Geschoss, Raum und Position.

## Bestellliste

![Bestellliste nach Lieferant](images/order.png)

Die Bestellliste enthält, was nach Abzug von **Mein Bestand** fehlt, gruppiert nach Lieferant. Ein Doppelklick auf eine Zeile öffnet die Produktseite. Unter **NOCH ZU BESCHAFFEN (OHNE ARTIKEL)** steht, was du selbst besorgen musst.

- **CSV je Lieferant…** speichert für jeden Lieferanten eine Datei, zum Beispiel für die Schnellbestellung im Shop.
- **Drucken / PDF…** druckt die ganze Liste.

Das Programm verschickt keine Bestellungen. Preise ändern sich; vergleiche sie vor dem Bestellen mit der Produktseite.

## Gerätedatenbank

![Gerätedatenbank mit Artikelliste und Details](images/catalog.png)

Mitgeliefert sind Artikel aus dem Sortiment von Elektro-Wandelt: Rahmen, Einsätze und Abdeckungen der Serie Busch-balance® SI in alpinweiß, Netzwerkdosen, Verteiler, FI- und LS-Schalter von Hager, eine Gerätedose und Mantelleitungen. Jeder Artikel nennt Preis, Preisstand und Produktseite. Die Preise sind brutto. Produktbilder lädt das Programm von der Seite des Händlers; ohne Internet bleiben sie leer.

- Änderst du einen mitgelieferten Artikel, speichert **Speichern** ihn als eigenen Eintrag. Ab dann gilt deine Fassung, auch wenn eine neue Programmversion andere Preise mitbringt.
- **Eigenen Eintrag löschen** entfernt deine Fassung. War der Artikel mitgeliefert, gilt wieder das Original.
- **Neuer Artikel** legt einen eigenen Artikel an. Bei einer Abdeckung wählst du unter **Passt auf diese Geräte** die passenden Einsätze.
- **Mein Bestand** trägst du beim Artikel ein. Materialliste und Bestellliste ziehen ihn ab. Der Bestand gilt für alle Projekte.

## Unbestätigte Daten

Drei Dinge liefert das Programm mit, ohne dass sie jemand für dich geprüft hat:

| Was | Woher | Wo du bestätigst |
|---|---|---|
| welche Abdeckung auf welchen Einsatz passt | Produkttexte und Produkt-Bundles des Händlers | **Gerätedatenbank**, Haken **Kompatibilität von mir geprüft** |
| Mindestausstattung je Raumart | veröffentlichter Auszug der DIN 18015-2:2021-10 | **Mindestausstattung**, Haken **Werte von mir mit der Norm abgeglichen** |
| höchster LS-Nennstrom je Kabel | keine Werte, du trägst sie ein | **Kabeltabelle…**, Haken **Werte von mir mit der Norm abgeglichen** |

Bis dahin zeigt das Programm „Prüfen“ oder „nicht bestätigt“. Der Haken in der Gerätedatenbank gilt für den ganzen Artikel. Passt eine Abdeckung auf einen der Einsätze nicht, nimm diesen erst unter **Passt auf diese Geräte** heraus.

Ist eine Kombination vollständig und bestätigt, heißt das nur, dass die Teile zusammenpassen. Über die Installation sagt es nichts.

## Daten, Sicherung und anderer PC

Alle Daten liegen unter `%LOCALAPPDATA%\AnWa-E-Planer`:

| Was | Wo |
|---|---|
| Projekte | `Projects` |
| Eigene Artikel und Bestand | `Catalog` |
| Mindestausstattung | `minimum-equipment.json` |
| Kabeltabelle | `cables.json` |
| Einstellungen | `settings.json` |
| Sicherungen vor einem Import | `Backups` |
| Protokolle | `logs` |

![Daten exportieren und importieren](images/transfer.png)

So nimmst du die Daten auf einen anderen PC mit:

1. Öffne **Daten exportieren und importieren** und klicke auf **Exportieren…**. Es entsteht eine ZIP-Datei mit deinen eigenen Artikeln, dem Bestand, beiden Tabellen und, wenn du **Projekte einschließen** gewählt hast, allen Projekten aus dem Ordner `Projects`.
2. Klicke auf dem anderen PC auf **Datei wählen…**. Das Programm prüft die Datei und zeigt, was darin ist und welche Projekte ersetzt würden.
3. **Importieren** übernimmt die Daten. Eigene Artikel, Bestand und Tabellen dieses PCs werden dabei ersetzt. Projekte mit gleichem Dateinamen auch, andere bleiben.

Vor jedem Import legt das Programm eine Sicherung aller vorhandenen Daten an. Du kannst sie genauso importieren und den Import damit zurücknehmen. Eine regelmäßige Sicherung macht das Programm nicht: Exportiere deine Daten ab und zu selbst. Einstellungen werden nicht übertragen.

## Wenn etwas nicht klappt

- **Eine Abdeckung fehlt in der Auswahl:** In der Gerätedatenbank ist sie für dieses Gerät nicht eingetragen, oder sie gehört zu einer anderen Serie als der Rahmen.
- **Die Länge eines Stromkreises lässt sich nicht ändern:** Sie kommt aus der Verdrahtung. Ändere die Längen dort.
- **Die Mindestausstattung wird nicht geprüft:** Wähle eine Raumart und trage die Fläche ein. Manche Raumarten haben keine Werte.
- **Kabel stehen ohne Artikel in der Materialliste:** Zum Kabeltyp gibt es keinen Artikel. Der Kabeltyp des Artikels muss so heißen wie in der Kabeltabelle.
- **Ein Projekt lässt sich nicht öffnen, weil es mit einer neueren Version gespeichert wurde:** Installiere auf diesem PC dieselbe oder eine neuere Version des Programms.
- **Alles andere:** **Info** nennt Version, Ordner und Kontakt. In den Protokollen stehen Einzelheiten zu Fehlern.
