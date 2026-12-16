# Räume speichern und laden – US-019

Stand: 08.12.2026. Bezug: US-019 im Product Backlog („Grundriss speichern und später
wieder laden“). Gespeichert werden der Grundriss mit Wänden, Kurven, Fenstern und Türen,
alle platzierten Möbel sowie die Farben und Beläge von Wänden, Boden und Decke.

## Bedienung im Grundrisseditor

Im linken Feld unter **Fenster und Türen** erscheint **Raum speichern und laden** mit
drei festen Speicherplätzen. Neben jedem Platz stehen sein Zustand (leer oder Datum
und Uhrzeit) und die Tasten **Speichern** und **Laden**.

1. **Speichern** legt den aktuellen Grundriss, alle Möbel sowie Farben und Beläge auf diesem Platz ab.
   Ist der Platz belegt, fragt der Editor nach. Erst ein zweiter Druck überschreibt.
2. **Laden** ersetzt den aktuellen Raum mit allen Möbeln, Farben und Belägen. Ist schon ein Grundriss da,
   fragt der Editor nach. Erst ein zweiter Druck lädt.
3. Danach **Stockwerk erzeugen**, um den geladenen Raum zu begehen.

Jede andere Bedienung (Werkzeug wechseln, Plan ändern) hebt eine offene Nachfrage auf.

## Daten und Regeln

- Ablage: `Application.persistentDataPath/Raeume/raum-1.json` bis `raum-3.json`.
  Auf der Quest liegt das im App-Speicher und bleibt über Neustarts erhalten.
  Im Unity-Editor liegt es unter `~/Library/Application Support/<Firma>/<Produkt>/Raeume`.
- Format 2: `SavedRoom` mit `formatVersion`, dem `FloorPlanState` aus dem Datenmodell,
  einer Liste `SavedFurniture` (Katalog-ID, Position in Weltkoordinaten, Drehung) und
  zwei Listen für Farben und Beläge:
  - `surfaces`: einzeln gestrichene Flächen als Slot-ID (`PaintableSurface.SlotId`, z. B.
    Wand-ID und Seite) mit Belag-ID.
  - `surfacesForAll`: Beläge aus **Alle Wände**, **Ganzer Boden** und **Ganze Decke** je Flächenart.
  Wand-IDs bleiben beim Speichern erhalten. Deshalb passt eine Farbe nach dem Laden und
  Erzeugen wieder an dieselbe Wandseite.
- Dateien im Format 1 (vor Farben und Belägen) werden weiter geladen; die Flächen sind
  danach ungestrichen. Neuere Formate werden abgelehnt.
  Der Generator legt das Stockwerk immer an dieselbe Stelle, daher genügen Weltkoordinaten.
- Möbel-ID ist der Asset-Name des `FurnitureItem`, also der Prefab-Name. Belag-ID ist der
  Asset-Name des `SurfaceFinish`. Die Prüfung stellt sicher, dass beide Namen in ihrem
  Katalog eindeutig sind.
- Geschrieben wird erst vollständig in eine Hilfsdatei. Sie wird auf den Datenträger gebracht und
  dann in einem Schritt an ihren Platz gesetzt (`File.Replace` bzw. `File.Move`). Ein Abbruch zerstört
  keinen vorhandenen Speicherstand.
- Laden geht über `FloorPlanModel.Load` und damit durch dieselbe Prüfung wie jede
  Änderung (`ValidateSnapshot`). Ein ungültiger oder beschädigter Speicherstand wird mit
  Meldung abgelehnt; Grundriss und Möbel bleiben dann unverändert.
- Die Revision zählt beim Laden vom aktuellen Stand weiter, damit der Generator den
  geladenen Plan als neuen Stand erkennt.
- Möbel, deren ID es im Katalog nicht mehr gibt, werden übersprungen und gemeldet.
  Dasselbe gilt für Farben und Beläge.
- Beim Laden werden alle bisherigen Farben verworfen. Schon vorhandene Flächen erhalten den
  gespeicherten Belag oder ihr Aussehen von vor dem ersten Streichen. Ein danach erzeugtes
  Stockwerk übernimmt die Beläge wie gewohnt (`RoomSurfaces.Restore`).

## Einbindung

`RoomSaveSystem` (`Assets/RoomInVR/Scripts/Saving`) sucht Grundriss, Möbel-Layout,
Möbelkatalog, `RoomSurfaces` und den Belagkatalog (über das Raum-Menü) selbst in der Szene. Der Grundrisseditor legt es beim Start an, falls es fehlt.
Die Projektszene muss dafür nicht geändert werden.

## Prüfung

- **Room in VR → Speichern prüfen**: JSON-Format, Laden mit Prüfung, abgelehnte
  Dateien, Format 1 ohne Farben, sicheres Schreiben (in einem temporären Ordner) sowie
  eindeutige Möbel- und Belag-IDs.
- **Room in VR → Speichern im Play Mode prüfen**: öffnet die Projektszene, prüft die
  Speicherplätze im Editor, erfasst zwei Möbel, einen Bodenbelag und eine einzeln gestrichene
  Wandseite, stellt sie nach einer Änderung wieder her, meldet unbekannte Möbel und Beläge, lehnt einen ungültigen Stand ab und erzeugt das Stockwerk.
  Die echten Speicherplätze werden dabei nicht berührt.

Offen: Test auf der Quest 3 und eine Sichtprüfung der Tastenanordnung in VR.
Benennbare Räume und eine Liste statt fester Plätze sind bewusst nicht Teil dieses Stands.
