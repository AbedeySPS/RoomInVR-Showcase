# Fensteröffnungen – Issue #9

Stand: 21.11.2026. Bezug: [Issue #9](https://github.com/AbedeySPS/RoomInVR/issues/9),
Datenmodell aus [#2](../planung/datenmodell.md). Abhängigkeit: #6 (Wände und Türöffnungen).

Zum Zeitpunkt der Umsetzung gab es im lokalen Stand von `main` noch kein Öffnungsmodell
aus #6. Deshalb führt dieser Stand ein **gemeinsames Öffnungsmodell für Türen und
Fenster** ein. Türen werden darin als bodentiefe Aussparung mit Sturz erzeugt.
Türblätter und Animationen gehören weiterhin zu #6 bzw. #14. Beim Zusammenführen mit #6
muss das Modell abgeglichen werden (siehe unten).

## Bedienung im Grundrisseditor

Links neben dem Grundrisseditor erscheint das Feld **Fenster und Türen**.

1. **Fenster setzen** wählen. Breite (1,00 m), Höhe (1,20 m) und Brüstung (0,90 m)
   sind vorbelegt und lassen sich vor dem Setzen über das Tastenfeld ändern.
2. Eine Wand anklicken. Die Öffnung wird um den Klickpunkt gesetzt, ihre Lage
   rastet in 10 cm ein. Am Wandende wird sie bis zur nächsten zulässigen Position
   verschoben, statt das Setzen abzulehnen.
3. **Auswählen** und ein Fenster anklicken: Abstand ab Wandanfang, Breite, Höhe und
   Brüstung auf 0,01 m genau eingeben und **Öffnung übernehmen** drücken.
4. **Öffnung löschen** oder das Werkzeug **Löschen** auf dem Fenster entfernt es.
   Wird die Wand gelöscht, werden ihre Öffnungen mit entfernt.
5. **Tür setzen** arbeitet genauso (Vorbelegung 0,90 × 2,10 m, Brüstung 0).

Auf der Zeichenfläche erscheinen Fenster als hellblaues Band mit Glaslinie,
Türen als Aussparung mit Schwellenlinie. Die Auswahl wird in der Akzentfarbe hervorgehoben.

## Daten und Regeln

`FloorPlanState.openings` enthält `PlanOpening`-Einträge: ID, Wand-ID, Art
(`Door`/`Window`), `start` und `width` entlang der gerichteten Wand-Mittellinie
(Wandkoordinate `s`) sowie `sill` (absolute Höhe der Unterkante) und `height`.
Gerade und gebogene Wände werden unterstützt.

Alle Änderungen werden atomar über `FloorPlanModel` geprüft:

- Eine Öffnung liegt vollständig in ihrer Wand. An Wandenden bleibt der Bereich frei,
  den angeschlossene Wände einschließlich Gehrung belegen. Hinzu kommen 0,01 m Abstand.
- Öffnungen derselben Wand dürfen sich weder überlappen noch berühren (mindestens 0,01 m Abstand).
- Fenster brauchen eine Brüstung über der Wandunterkante; nur Türen dürfen sie erreichen.
  Die Oberkante bleibt mindestens 0,01 m unter der Wandoberkante.
- Breite und Höhe betragen mindestens 0,20 m. Breite, Höhe und Brüstung werden auf
  0,01 m genau angegeben (Rasterregel aus #2).
- Teilt eine neue Wand eine vorhandene Wand, wandern Öffnungen auf die Teilwand,
  die sie vollständig enthält. Ihre Lage im Raum bleibt dabei unverändert. Schneidet der
  Anschluss eine Öffnung, wird die Änderung abgelehnt.
- Eine Wand lässt sich nicht so kürzen oder absenken, dass eine Öffnung nicht mehr hineinpasst.
  Es gibt kein stilles Abschneiden oder Verschieben.

## Erzeugtes Stockwerk

Der Generator zerlegt jede Wand an ihren Öffnungen in volle Abschnitte, Brüstung und
Sturz und fasst sie zu einem Wandbauteil mit gemeinsamer Kollision zusammen.
Für jedes Fenster entstehen zwei weitere Bauteile mit Herkunfts-ID:

- **Fensterrahmen** (`<Öffnungs-ID>`): umlaufender Rahmen, 6 cm Profil, Tiefe 60 % der
  Wanddicke, mittig in der Laibung, Material `Fensterrahmen.mat`.
- **Fensterglas** (`<Öffnungs-ID>/glas`): 12 mm Scheibe, transparentes Material
  `Fensterglas.mat`.

Beide Bauteile haben Mesh-Collider. Teleport-Strahlen und Hände gehen nicht durch
das Fenster. Für die Begehbarkeit zählen nur Wandkörper zwischen 0 und 2 m. Brüstungen
begrenzen die Begehung weiterhin, Türstürze nicht. Öffnungsanimationen folgen in #14.

## Lokale Prüfung

**Room in VR → Grundriss prüfen** enthält `OpeningChecks`: das Fenster `window-a` aus dem
Beispielgrundriss (Westwand, `s = 3,10…4,10`, `h = 0,90…2,10`) sowie Überlappung,
Berührung, Wandende, Ecke, Brüstung, Wandhöhe, Zentimetermaße, Neuzuordnung beim
Teilen, abgelehnter Anschluss im Fenster, Löschen mit der Wand, Kürzen/Absenken
und eindeutige IDs.

**Room in VR → Stockwerkgenerator prüfen** enthält `CheckOpenings`: Aussparung in der
Wand, verbleibende Brüstung und verbleibender Sturz, Glas mittig mit Kollision,
umlaufender Rahmen, eigene Materialien, freie Türöffnung mit Sturz und erhaltene
Ausgabe bei ungültigem Fenster.

Diese Prüfungen wurden **noch nicht in Unity ausgeführt**. Der Code wurde ohne Unity-Compiler
erstellt. Vor dem Commit beide Menüpunkte ausführen und das Ergebnis hier eintragen.
Quest-Test, Darstellung des Glases auf dem Gerät und Bedienbarkeit des zusätzlichen
Bedienfelds in VR stehen aus.

## Abgleich mit #6

- Falls #6 ein eigenes Öffnungsmodell mitbringt, `PlanOpening` (Feldnamen, absolute
  `sill`-Höhe) und `OpeningError` gegen dessen Regeln abgleichen. Es sollte nur ein Modell geben.
- Türblatt, Zarge und Bedienung der Tür liegen weiterhin bei #6 bzw. #14.
- `formatVersion` bleibt 1. Das Feld `openings` ist neu; ältere Daten ohne Öffnungen werden
  von Unity mit einer leeren Liste geladen.
