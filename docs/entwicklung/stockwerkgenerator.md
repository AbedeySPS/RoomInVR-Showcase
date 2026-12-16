# Stockwerkgenerator – Issue #5

Stand: 16.11.2026. Bezug: [Issue #5](https://github.com/AbedeySPS/RoomInVR/issues/5).
Lokale Umsetzung auf Grundlage des gemeinsamen Grundrissmodells aus #4.
Die Quest-Prüfung folgt ausdrücklich anschließend; das Issue ist damit noch
nicht hardwareseitig abgenommen.

## Bedienung

1. `Assets/RoomInVR/Scenes/QuestProject.unity` öffnen und Play starten.
2. Eine Außenkontur übernehmen oder ein Rechteck über lichte Innenmaße anlegen.
   Bei Bedarf Innenwände ergänzen und Wandmaße ändern.
3. **Stockwerk erzeugen** oben auf dem Editor drücken. Nur der übernommene Plan
   wird erzeugt; noch nicht übernommene Zeichenpunkte gehören nicht dazu.
4. Die Planungsumgebung wird ausgeblendet und der Kopf über einem sicheren
   Startplatz im erzeugten Stockwerk positioniert. Die getrackte Augenhöhe
   bleibt erhalten. Teleportation und 45°-Drehschritte verwenden das vorhandene Rig.
5. **Zurück zum Grundriss** auf dem kleinen Panel oder ein Druck auf den linken Stick führt
   zurück zum Editor. Der Plan bleibt während der Sitzung erhalten. Nach
   Änderungen **Stockwerk erzeugen** erneut drücken.

Die Taste zur Rückkehr steht am Startplatz. Der Stick-Druck funktioniert auch
nach Teleportation in andere Bereiche. Der Desktop-Play-Modus unterstützt die
Mausbedienung des Editors und der Tasten; er ergänzt keine WASD-Begehung.

## Geometrie und Ersetzen der Ausgabe

`FloorPlanGenerator` verarbeitet eine Momentaufnahme von `FloorPlanDocument`.
Eine Unity-Einheit bleibt ein Meter, Plankoordinaten werden unverändert als
Welt-X/Z verwendet. Der Boden folgt der Außenkontur, seine Oberseite liegt auf
Y = 0 und seine Unterseite auf Y = −0,15 m. Konkave Konturen werden mit Ear Clipping
trianguliert; beide Umlaufrichtungen sind zulässig. In ausgesparten Einbuchtungen
entstehen weder Bodenflächen noch Collider.

Jeder vorhandene Wanddatensatz erzeugt genau einen geschlossenen Körper mit
seiner Dicke, Unterkante und Höhe. Gerade, schräge und kubische Bézierverläufe
verwenden dieselben Daten wie der Editor. Kurven werden wie im Modell mit 48
Teilstrecken angenähert. An Zweieranschlüssen werden die Wandkanten auf Gehrung
verbunden; T-Anschlüsse und Kreuzungen überdecken sich im Anschlussbereich.
Die Außenkontur erzeugt keine zusätzlichen Wände. Eine gelöschte Wand bleibt
auch im erzeugten Stockwerk entfernt, während der Boden erhalten bleibt.

Rendergeometrie und nichtkonvexe MeshCollider verwenden jeweils dasselbe Mesh.
`GeneratedFloorPart` dokumentiert die Wand-ID beziehungsweise `boundary` für den
Boden sowie die erzeugte Planrevision. Materialien werden aus der Projektszene
übernommen. Erzeugte Meshes werden beim Ersetzen und beim Verlassen der Szene
freigegeben.

Der Generator validiert Format, geschlossene Kontur, eindeutige Wand-IDs,
Verläufe und Maße. Der neue Aufbau entsteht zunächst inaktiv. Erst nach
erfolgreichem Aufbau ersetzt er die vorherige Ausgabe; alte Collider werden
sofort deaktiviert, ihre Objekte im Play-Modus am Frame-Ende zerstört.
Ein abgelehnter Aufbau erhält die letzte gültige Ausgabe und meldet den Grund
im Editor. Es erfolgt kein automatischer Neuaufbau beim Zeichnen.

## Startplatz und Teleportation

Nur die Bodenoberseite ist ein Teleportziel. Ein Zielpunkt benötigt mindestens
0,35 m Abstand zu Bodenkanten und den tatsächlichen Wandgrundflächen. Wandkörper
im Höhenbereich bis 2 m gelten dabei als Hindernisse. Ziele innerhalb einer Wand,
am Rand oder außerhalb des Bodens werden abgewiesen. Die Interaktionsmaske und
der Teleportation Provider werden von der vorhandenen Testfläche übernommen.

Der Startplatz wird mit denselben Abstandsregeln gesucht: zuerst Flächenmitte,
dann Dreiecksmittelpunkte, zuletzt ein begrenztes 64er-Suchraster. Bei sehr großen,
schmalen oder stark unterteilten Plänen kann diese Suche freie Stellen verfehlen;
in diesem Fall wird der Aufbau mit einer Meldung abgelehnt. Sehr enge, dicke
Kurven können selbstschneidende Wandgrundflächen ergeben und werden ebenfalls
abgelehnt. Es wird kein sicherer Standort oder passender Wandkörper erfunden.
Für den Startblick wird nach einer freien Richtung für das Rückkehr-Panel gesucht;
seine Höhe folgt der getrackten Augenhöhe.
In sehr engen Bereichen kann das Panel trotzdem verdeckt sein; ein Druck auf den linken Stick
führt unabhängig von seiner Sichtbarkeit zurück zum Editor.

## Beispiel mit zwei verbundenen Räumen

Ein Rechteck mit lichten Innenmaßen **8 × 5 m**, Wanddicke **0,20 m** und Höhe
**2,60 m** anlegen. Mit **Gerade** und den genauen Punktfeldern folgende zwei
Trennwandstücke zeichnen:

| Start (X / Z) | Ende (X / Z) |
| --- | --- |
| 4,10 / −0,10 | 4,10 / 2,00 |
| 4,10 / 3,00 | 4,10 / 5,10 |

Dadurch entstehen zwei Bereiche mit einem **1 m breiten, offenen Durchgang**.
Der Durchgang ist die Lücke zwischen zwei Wandstücken. Er ist noch kein
Türöffnungsdatensatz und hat keinen Sturz oder Türflügel; diese folgen in #6.
Die Außenwände werden durch die T-Anschlüsse geteilt, bleiben aber ohne Lücken.

## Lokale Prüfung

Unity-Menü **Room in VR → Stockwerkgenerator prüfen**, alternativ bei geschlossenem Editor:

```sh
/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod RoomInVR.Editor.FloorGeneratorChecks.Validate \
  -logFile /tmp/roominvr-floor-generator-checks.log
```

Die Prüfung kontrolliert konkave Böden in beiden Umlaufrichtungen, Mesh-Normalen,
gekrümmte Konturen und Wände, individuelle Wandhöhen, 3,47 m lichte Innenbreite,
Eckverbindungen, Boden- und Wandkollisionen, den freien Durchgang, sichere
Teleportanfragen, fehlgeschlagene Aufbauten und mehrfaches Erzeugen ohne
Duplikate oder übrig gebliebene Meshes. Erfolg: `FLOOR GENERATOR CHECKS PASSED`.

Der zusätzliche automatisierte Play-Durchlauf startet mit:

```sh
/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath "$PWD" \
  -executeMethod RoomInVR.Editor.FloorGeneratorChecks.RunPlayChecks \
  -logFile /tmp/roominvr-floor-generator-play.log
```

Dieser Durchlauf beendet Unity selbst. Er bedient Erzeugen und Rückkehr über
Pointer-Ereignisse, prüft den ausgeglichenen Kopfversatz, verändert den Plan und
erzeugt ihn erneut. Er wartet auf die verzögerte Objektfreigabe und rendert
Ansichten unter `/tmp/roominvr-issue5-stockwerk.png`,
`/tmp/roominvr-issue5-begehung.png` und
`/tmp/roominvr-issue5-editor.png`. Erfolg: `FLOOR GENERATOR PLAY CHECK PASSED`.

Lokaler Nachweis vom 16.11.2026: Unity `6000.6.7f1` beendet den vollständigen
Durchlauf mit Exit-Code 0. `/tmp/roominvr-issue5-final.log` enthält
`FLOOR GENERATOR CHECKS PASSED`, `FLOOR PLAN CHECKS PASSED` und
`FLOOR GENERATOR PLAY CHECK PASSED`. Der Play-Durchlauf prüft zusätzlich freie
Startrichtung, erhaltene Augenhöhe und das vertikal vollständig sichtbare
Rückkehr-Panel. Die gerenderten Ansichten von Stockwerk, Begehung und Editor
wurden visuell geprüft. Logs und Bilder sind lokale Prüfartefakte und werden
nicht eingecheckt.

## Noch offener Umfang

Tür- und Fensteröffnungen werden inzwischen erzeugt; siehe
[Fensteröffnungen](fensteroeffnungen.md) (#9). Möbel, verschiedene Bodenhöhen, Innenhöfe,
Treppen/Rampen, Decken und Dachschrägen sind noch nicht im aktuellen
`FloorPlanState` enthalten. Der Generator ergänzt sie nicht eigenständig.
Die erweiterten Anforderungen aus #2 bleiben bestehen.

Quest-Build, reale Controller-Bedienung, Tracking, Ergonomie und Bildrate werden
anschließend am Zielgerät geprüft. Integration und zweite Prüfung bleiben
ebenfalls offen; die lokale Umsetzung schließt Issue #5 nicht.
