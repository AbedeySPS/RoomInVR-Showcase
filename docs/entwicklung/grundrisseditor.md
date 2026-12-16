# Grundrisseditor – Issue #4

Stand: 14.11.2026. Bezug: [Issue #4](https://github.com/AbedeySPS/RoomInVR/issues/4).
Der Editor erweitert die Projektszene aus #3. Die Hardware-Abnahme von #3
bleibt unabhängig davon offen.

## Bedienablauf

`Assets/RoomInVR/Scenes/QuestProject.unity` startet mit dem schwebenden
Grundrisseditor. Controller-Zeiger und Trigger bedienen Zeichenfläche und Tasten;
lokal sind Maus und Tastatur nutzbar. Die virtuelle Gebäudeeinheit ist Meter,
auf dem Panel entspricht X der horizontalen und Z der vertikalen Achse.

1. **Außenkontur**: Eckpunkte anklicken und mit **Kontur übernehmen** schließen.
   Nach dem ersten Punkt kann **Kurve** für die nächste Konturkante gewählt werden:
   zuerst den Endpunkt, danach einen Biegungspunkt setzen. **Gerade** wechselt
   während einer begonnenen Kontur wieder zu geraden Kanten.
2. Alternativ lichte **Breite** und **Tiefe** unter **Neues Rechteck · Innenmaße**
   eingeben und **Rechteck anlegen** drücken. Die Wanddicke wird bei der
   Außenkontur und den Mittellinien berücksichtigt. Beispielsweise bleiben
   3,47 m Innenbreite bei 0,20 m Wanddicke als 3,47 m erhalten.
3. **Gerade** setzt eine Innenwand mit zwei Punkten; **Kurve** mit Start-, End-
   und Biegungspunkt. Der Biegungspunkt ist ein Formparameter und muss nicht
   auf der fertigen Kurve liegen. Die Vorschau zeigt den Verlauf.
4. **Auswählen** hebt eine Wand hervor und zeigt ihre Maße und Endpunkte.
   Länge der Mittellinie, Dicke und Höhe mit **Maße übernehmen** ändern.
   Die Länge wird vom gespeicherten Startpunkt aus angepasst.
5. **Löschen** entfernt die angeklickte Wand. Alternativ **Ausgewählte Wand löschen**
   nutzen. Die separat gespeicherte, geschlossene Boden-Außenkontur bleibt erhalten.
6. **Ansicht** erlaubt das Verschieben durch Ziehen der Zeichenfläche.
   **Vergrößern**, **Verkleinern** und **Einpassen** ändern nur die Ansicht,
   keine Gebäudemaße. Am Desktop zoomt zusätzlich das Mausrad.
7. **XR-Test** öffnet das bisherige Testpanel aus #3. **Grundriss bearbeiten**
   kehrt zum Editor zurück; der Grundriss bleibt bei diesem Wechsel erhalten.

**Abbrechen** verwirft nur die noch nicht übernommenen Zeichenpunkte. Eine neue
Außenkontur ersetzt den bisherigen Plan ausdrücklich erst beim Übernehmen.
Das Ersetzen durch ein Rechteck verlangt bei vorhandenem Plan eine zweite
Betätigung der entsprechend umbenannten Taste.

## Genaue Zahlen in VR und am Desktop

Ein Zahlenfeld auswählen und den Ziffernblock auf dem Panel benutzen. Die erste
Ziffer ersetzt den bisherigen Wert. **Zurück** löscht eine Stelle, **OK** beendet
die Eingabe. Minuszeichen und Dezimalkomma sind vorhanden; am Desktop werden
auch Tastatureingaben und Dezimalpunkt angenommen. Eine native Quest-Tastatur
oder echtes Handtracking sind dafür nicht nötig.

Zeigerpunkte rasten in 0,10 m ein. Die Felder **X** und **Z** mit **Punkt setzen**
übernehmen Koordinaten auf 0,01 m genau und durchlaufen dieselbe Bedienlogik
wie ein Zeigerpunkt. Bereits gespeicherte genaue Punkte werden beim nächsten
Zeichenschritt nicht erneut auf das Zeichenraster gerundet. Das sichtbare Raster
passt seinen Abstand der Vergrößerung an; es erzwingt keine rechten Winkel.

Die Länge einer ausgewählten Wand ist ausdrücklich die Länge ihrer **Mittellinie**.
Die Rechteckfunktion verwendet dagegen lichte Innenmaße. Für beliebige komplexe
Raumformen gibt es in dieser Version noch keine allgemeine Innenmaß-Zwangsbedingung.

## Gemeinsame Datenquelle

`FloorPlanDocument` hält genau ein `FloorPlanModel` für Editor und spätere
Generatoren. `Snapshot` liefert eine unabhängige Kopie von `FloorPlanState` mit
Formatversion, Revision, Außenkontur und Wänden. Es enthält keine UI- oder
Prefab-Referenzen. Jeder Wanddatensatz enthält eine stabile ID, einen geraden
oder kubischen Bézierverlauf, Dicke, Unterkante und Höhe. Der Biegungspunkt im UI
wird in die beiden Bézier-Kontrollpunkte übersetzt.

Änderungen prüfen zunächst eine Arbeitskopie. Erst Erfolg ersetzt den gültigen
Zustand, erhöht die Revision und löst `Changed` aus. Fehler werden auf dem Panel
angezeigt. Abgelehnte Änderungen und Duplikate erhöhen die Revision nicht.
Wandkreuzungen und T-Anschlüsse teilen die betroffenen Verläufe. Das erste
Teilstück behält seine ID, weitere erhalten neue IDs. Identische geradlinige
Teilstücke werden wiederverwendet; abweichende Dicken oder Höhen im überlappenden
Bereich werden abgelehnt. Auch umgekehrt gezeichnete Kurven und ihre identischen
Teilstücke werden als bereits vorhanden erkannt.

Selbstschneidende oder offene Außenkonturen, nicht endliche Zahlen, zu kurze
Wände und Verläufe außerhalb der Kontur werden abgelehnt. Die Schutzgrenzen
dieser Version liegen bei ±1000 m je Koordinate, 0,01–2 m Wanddicke und
0,10–20 m Wandhöhe. Diese Grenzen sind keine gemessene Quest-Leistungszusage.
Die Ansicht ist nicht auf 10 × 10 m beschränkt.

Kurven werden für Darstellung, Längenmessung und Flächenprüfung mit 48
Teilstrecken ausgewertet. Schnittpunkte werden anschließend auf den Kurven
numerisch nachgeführt. Kurvenmaße und die nach innen versetzte gekrümmte
Außenwand sind damit geometrische Näherungen; eine garantierte Bauvermessung
gehört nicht zum nachgewiesenen Funktionsstand.

## Umfang und Abnahme

Der aktuelle Grundriss lebt während der Sitzung im Arbeitsspeicher. Über
**Raum speichern und laden** lässt er sich seit dem 24.11.2026 auf dem Gerät ablegen;
siehe [Räume speichern](raum-speichern.md). Ungespeichert wird er im Editor
beim Beenden des Play-Modus verworfen. Seit dem 16.11.2026 erzeugt **Stockwerk erzeugen**
aus dem übernommenen Plan eine begehbare Umgebung; siehe [Stockwerkgenerator](stockwerkgenerator.md).
Öffnungen, verschiedene Bodenhöhen, Treppen und Decken folgen
in den betreffenden Umsetzungsissues. Die erweiterte Anforderung aus #2 bleibt
damit dokumentiert und wird nicht als vollständig umgesetzt dargestellt.

Der alte Issue-Text nennt ausschließlich Rasterkanten. Für die Umsetzung gelten
die später bestätigten freien Verläufe aus dem [Datenmodell](../planung/datenmodell.md).

Lokale Prüfung: **Room in VR → Grundriss prüfen**, alternativ bei geschlossenem Editor:

```sh
/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod RoomInVR.Editor.FloorPlanChecks.Validate \
  -logFile /tmp/roominvr-floor-plan-checks.log
```

Die Modellprüfungen decken unter anderem rechteckige und gebogene Außenkonturen,
lichte Maße, 3,47-m-Eingaben, Kreuzungen, T-Anschlüsse, Überlappungen, Duplikate,
Löschen und die unveränderte Revision bei Fehlern ab. Die Szenenprüfung ergänzt
Referenzen, Zahlenfelder und verdrahtete Tasten.

Lokaler Nachweis vom 14.11.2026: `/tmp/roominvr-issue4-final.log` enthält
`FLOOR PLAN CHECKS PASSED`, `QUEST SCENE CHECKS PASSED` und
`FLOOR PLAN PLAY CHECK PASSED`. Der automatisierte Play-Modus-Durchlauf bediente
die Oberfläche über Pointer-Ereignisse und prüfte eine gebogene Außenkontur,
die Bestätigung beim Ersetzen durch ein Rechteck, den Ziffernblock, exakte
3,47 m, Löschen, ungültige Eingaben und den Wechsel zwischen beiden Panels.
Die lokale Kameraaufnahme liegt unter `/tmp/roominvr-issue4-final.png`;
Log und Aufnahme sind lokale Prüfartefakte und werden nicht eingecheckt.
Nach Entfernen der temporären Erstellungs- und Play-Test-Scripts besteht auch
der dauerhafte Check erneut (`/tmp/roominvr-issue4-clean-check.log`), einschließlich
der Ablehnung einer auf sich selbst zurücklaufenden Kurve.

Eine unabhängige Sichtprüfung bewertete die behobenen Kurvennähte und Kerben
an Rechteckecken mit **ship**, ausschließlich für diese beiden Befunde.
Das ist keine Hardware-Abnahme oder Freigabe des gesamten Issues.

Noch ausstehend: Build und Controller-Bedienung auf der Quest 3, Ergonomie und
Bildrate am Zielgerät sowie Integration und zweite Prüfung. Die drei
GitHub-Abnahmekriterien bleiben bis zum jeweiligen Nachweis offen; Issue #4
wird durch die lokale Umsetzung allein nicht geschlossen.

## Gestaltung dieser Erweiterung

Aufgabe der Oberfläche: einen Grundriss bearbeiten (Operate). Sie übernimmt
die vorhandene dunkle Panelgestaltung, Systemschrift und türkisfarbene
Aktions-/Auswahlmarkierung aus #3. Die Zeichenfläche ist der Hauptbereich;
Werkzeuge stehen darüber, Wandmaße und Ziffernblock rechts, Status und genaue
Punkte darunter. Es wird keine neue visuelle Identität eingeführt.
Als Implementierungsbeleg dienen `FloorPlanCanvas.cs` (Raster, Wanddarstellung
und Auswahl), `FloorPlanEditor.cs` (Werkzeug- und Zahlenfeldzustände) sowie die
Text- und Panelkomponenten der Projektszene. Die lokale Kameraaufnahme bestätigt
diese Anordnung; daraus werden keine neuen projektweiten Gestaltungsregeln abgeleitet.
