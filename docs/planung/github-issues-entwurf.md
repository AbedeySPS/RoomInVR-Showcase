# Raum in VR – Sprint- und Issue-Entwurf zur Freigabe

Stand: 13.11.2026. Status: freigegeben und auf GitHub angelegt. Die Datei bewahrt den freigegebenen Planungsentwurf; die folgenden GitHub-Links zeigen den veröffentlichten Stand.

Veröffentlicht: [25 Issues (#1–#25)](https://github.com/AbedeySPS/RoomInVR/issues) und [vier Milestones](https://github.com/AbedeySPS/RoomInVR/milestones), einschließlich der acht Themenlabels. E01 entspricht #1, E02 entspricht #2, fortlaufend bis E25 / #25. Sprint, Frist, Priorität und Abnahmekriterien stehen in jedem Issue; Abhängigkeiten verweisen auf tatsächliche Issue-Nummern.

GitHub-Assignees: Abdullah → `AbedeySPS`, Dennis → `schechteldennis-alt`, Thilo → `T-HighCode`. Alle 25 Zuweisungen, Milestones, Texte und Labels wurden nach dem Anlegen geprüft. Das Project-Board wurde noch nicht erstellt.

## Grundlage und Ausgangslage

Grundlage ist die Projektpräsentation „Raum in VR“, Stand 24.10.2026, im bereitgestellten Ordner `praesentation/dist/index.html`, ergänzt um den Hochschulzeitplan.

Ziel: Ein Stockwerk über ein 2D-Raster planen, daraus eine begehbare 3D-Umgebung erzeugen und diese in VR mit Möbeln einrichten. Dazu gehören anpassbare Wände, Türen und Fenster, ein Objektmenü, Möbelinteraktion und die vorgestellten Animationen. Weitere Stockwerke sind optional.

Technik: Unity, XR Interaction Toolkit, Meta Quest 2 / 3S. Team: Abdullah (Organisation und Board), Dennis (Assets, Gestaltung und Animationen), Thilo (Architektur und Integration). Alle entwickeln. Die unten genannten Verantwortlichen sind Vorschläge; sie koordinieren die Abnahme und können gemeinsam mit anderen implementieren. GitHub-Nutzernamen werden vor dem Zuweisen abgeglichen.

GitHub-Stand am 13.11.2026: letzter Commit `82abd5b`, „Pitfall Uebung mit Assets“. Vorhanden sind unter anderem eine Pitfall-Szene, Desktop-/VR-Steuerung und das Furniture Mega Pack. In den gesichteten Projektdateien ist noch keine eigene Implementierung von Grundrisseditor oder Stockwerkgenerator erkennbar. Vorhandene Übungsfunktionen werden erst nach Prüfung als nutzbare Projektbasis gewertet. Aktuell wurden keine Issues gefunden.

Die Terminierung ist ein Vorschlag für drei Personen, keine Aufwandsgarantie. Verfügbare Wochenstunden sind noch unbekannt. Besonders das ursprüngliche Ziel für den 24.11. ist eng. Am 16.11. wird anhand eines gemeinsamen Starts und der verfügbaren Zeit geprüft, ob der Umfang bis dahin realistisch ist. Eine notwendige Termin- oder Umfangsänderung wird gemeinsam beschlossen und offen dokumentiert.

## Meilensteine

| Termin | Herkunft | Erwartetes Ergebnis |
| --- | --- | --- |
| 17.11.2026 | Hochschulbetreuung | Projektumfang, Technikentscheidung und erste Architektur besprechen; aktuelle Fragen mitbringen. |
| 23.11.2026 | Interner Abschluss vor dem 24.11. | Funktionsfähiges Grundgerüst und geprüfte Demo. |
| 24.11.2026 | Hochschulzwischenstand und internes Ziel aus der Präsentation | 2D-Raster, 3D-Stockwerklogik, anpassbare Wände mit Türen, Grundriss-UI und Objektmenü zeigen. Das Objektmenü darf hier zunächst eine Auswahl ohne vollständige Möbelinteraktion bieten. |
| 14.12.2026 | Interner Abschluss vor dem 15.12. | Integrierte Möbelinteraktion, geprüfter Build und präsentierbarer Posterentwurf. |
| 15.12.2026 | Hochschulzwischenstand | Projekt und Poster vorstellen; Feedback festhalten. |
| 21.12.2026 | Sprintabschluss | Vereinbarte Funktionen einschließlich Gestaltung und Animationen integriert. |
| 22.12.2026 | Internes Ziel aus der Präsentation und Hochschulbetreuung | Fertiggestellten Umfang vorführen, Restfehler priorisieren. |
| 12.01.2027 | Hochschulbetreuung | Letzte Abnahmefragen und Präsentationsablauf klären. |
| 18.01.2027 | Interner Abschluss | Finaler Build, Poster, Präsentation und Generalprobe abgeschlossen. |
| 19. / 26.01.2027 | Finale Hochschulpräsentationen | Konkreten Gruppentermin noch abgleichen. Geplant wird für den früheren Termin. |

## Sprints

| Sprint | Zeitraum | Ergebnis | Issues |
| --- | --- | --- | --- |
| S1 – Grundriss und Stockwerk | 13.–23.11.2026, verkürzt | Vom editierbaren Raster zum begehbaren Stockwerk mit Türöffnung; Grundriss- und Objektmenü vorhanden. | E01–E08 |
| S2 – Einrichten in VR | 24.11.–07.12.2026 | Fenster integriert, Möbel auswählbar, erzeugbar, greifbar und platzierbar; vollständiger Hauptablauf. | E09–E13 |
| S3 – Gestaltung, Poster und Funktionsabschluss | 08.–21.12.2026 | Zwischenstand am 15.12. einschließlich Poster; anschließend Animationen, Gestaltung und Stabilisierung abschließen. | E14–E20 |
| S4 – Abnahme und Präsentation | 05.–18.01.2027 | Abnahmetests, Fehlerbehebung, finale Unterlagen, Release und Generalprobe. | E21–E25 |

Am 22.12. findet die Abschlussprüfung des Dezemberstands statt. Vom 23.12. bis 04.01. ist keine reguläre Entwicklungsleistung eingeplant. Die erste Januarwoche dient Tests und Korrekturen, nicht der Einführung neuer Pflichtfunktionen.

## Vorgeschlagene GitHub-Struktur

- Project: **Raum in VR – Semesterprojekt 2026/27**. Erstellung erfolgt später nach Freigabe.
- Status: **Backlog → Bereit → In Arbeit → In Prüfung → Fertig**.
- Felder: Verantwortlich, Sprint, Priorität, Fällig am. Sprint und einzelnes Fälligkeitsdatum werden später im Project gepflegt; die Frist steht zusätzlich im Issue-Text.
- Milestones: **M1 – Grundgerüst (23.11.)**, **M2 – Projekt & Poster (14.12.)**, **M3 – Funktionsabschluss (22.12.)**, **M4 – Präsentationsbereit (18.01.)**. Jahre entsprechend der Tabelle oben.
- Labels: `planung`, `grundriss`, `xr`, `ui`, `assets`, `animation`, `qualitaet`, `praesentation`.
- Priorität P1: für Hauptablauf oder Hochschultermin erforderlich. P2: vorgestellte Gestaltung und Animation, bei Engpässen zuerst zur gemeinsamen Neuplanung vorlegen. Optional: zusätzliche Stockwerke, ohne feste Sprintzusage.
- Möglichst nur ein Entwicklungsissue pro Person gleichzeitig in Arbeit. Reviews und Integrationshilfe sind davon ausgenommen.

„Fertig“ bedeutet: Abnahmekriterien erfüllt, Änderung integriert und von einer zweiten Person geprüft. Nutzerfunktionen wurden auf dem vereinbarten Quest-Zielgerät getestet. Ein kurzer Prüfnachweis wird im Issue festgehalten. Aufwändige Testautomatisierung ist für diese Planung nicht vorausgesetzt.

Die E-Kennungen sind lokale Entwurfskennungen. Bei Veröffentlichung werden Abhängigkeiten durch tatsächliche GitHub-Issue-Links ersetzt. Es werden keine bereits erledigten Arbeiten rückwirkend als neue Leistung eingeplant.

## S1 – Grundriss und Stockwerk

### E01 – Projektumfang, Eingabemethode und gemeinsame Entwicklungsbasis festlegen

Verantwortlich: Abdullah · Fällig: 16.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `planung`

Ziel: Alle drei arbeiten mit derselben startbaren Version und einer gemeinsam verstandenen Abgrenzung.

Abnahme:
- [ ] Alle können den aktuellen Stand öffnen; Unity-Version, Startszene und kurze Einrichtung sind dokumentiert.
- [ ] Zielgerät und Eingabemethode sind festgelegt. Controller mit virtuellen Händen oder echtes Handtracking werden ausdrücklich unterschieden; Handtracking wird nicht stillschweigend als Zusatzaufgabe angenommen.
- [ ] Ein Stockwerk, Raster, Wände, Türen, Fenster, Objektmenü und Möbelinteraktion sind als Umfang bestätigt. Die konkreten Bedienaktionen und eine einfache Beispieldemo sind beschrieben.
- [ ] Verfügbare Zeit, Verantwortliche und Realisierbarkeit des 24.11.-Ziels sind gemeinsam geprüft; Abweichungen werden beschlossen und dokumentiert.

Abhängigkeiten: keine.

### E02 – Datenmodell für Raster, Wände und Öffnungen definieren

Verantwortlich: Thilo · Fällig: 17.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `grundriss`

Ziel: Editor und Raumerzeugung verwenden dieselben Grundrissdaten.

Abnahme:
- [ ] Rastermaß, Koordinaten und Wandhöhe sind eindeutig festgelegt.
- [ ] Wände liegen auf Rasterkanten; Tür- und Fensteröffnungen sind einer Wand zugeordnet.
- [ ] Ein kleiner Beispielgrundriss und die Übergabe zwischen UI und Generator sind dokumentiert; doppelte Wände und ungültige Öffnungen haben definierte Regeln.

Abhängigkeiten: E01.

### E03 – VR-Projektszene auf der Quest starten und begehen

Verantwortlich: Dennis · Fällig: 18.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `xr`

Ziel: Die Projektbasis funktioniert früh auf der echten Hardware; geeignete Teile aus der Übung werden wiederverwendet.

Abnahme:
- [ ] Eine eigene Projektszene startet über ein dokumentiertes Buildprofil auf dem vereinbarten Quest-Gerät.
- [ ] Blick, vereinbarte Fortbewegung, sicherer Startpunkt und Rücksetzen funktionieren in einer einfachen Testumgebung.
- [ ] XR-Eingabe und eine einfache UI-Aktion sind geprüft; Übungslogik ist nur eingebunden, soweit sie für das Projekt gebraucht wird.

Abhängigkeiten: E01.

### E04 – 2D-Raster und Bedienung zum Bearbeiten des Grundrisses umsetzen

Verantwortlich: Abdullah · Fällig: 19.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `grundriss`, `ui`

Ziel: Nutzer können einen einfachen Grundriss im Raster erstellen und verändern.

Abnahme:
- [ ] Raster, aktuelle Auswahl und Bedienmodus sind sichtbar.
- [ ] Wände können auf Rasterkanten gesetzt und entfernt werden; Änderungen aktualisieren die gemeinsamen Grundrissdaten.
- [ ] Doppelte oder außerhalb des erlaubten Bereichs liegende Eingaben werden verhindert; die Bedienung ist in der vereinbarten Oberfläche nutzbar.

Abhängigkeiten: E02; für die Abnahme der VR-Bedienung E03.

### E05 – Begehbares 3D-Stockwerk aus Rasterdaten erzeugen

Verantwortlich: Thilo · Fällig: 20.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `grundriss`

Ziel: Der Grundriss erzeugt Boden und Wände in nachvollziehbarem Maßstab.

Abnahme:
- [ ] Ein Beispiel mit mindestens zwei verbundenen Räumen wird aus den Daten erzeugt.
- [ ] Boden, Wände und Kollisionen stimmen mit dem Raster überein; die Räume sind in VR begehbar.
- [ ] Erneutes Erzeugen nach einer Grundrissänderung hinterlässt keine doppelten Bauteile.

Abhängigkeiten: E02, E03. Umsetzung kann mit Beispieldaten parallel zu E04 beginnen.

### E06 – Anpassbare Wände und Türöffnungen in Editor und Generator integrieren

Verantwortlich: Thilo · Fällig: 22.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `grundriss`, `ui`

Ziel: Ein editierter Grundriss verbindet Räume über echte Öffnungen.

Abnahme:
- [ ] Wandverläufe lassen sich durch Setzen und Entfernen von Segmenten verändern.
- [ ] Türöffnungen können ausgewählt, gesetzt und entfernt werden; Darstellung und Daten bleiben konsistent.
- [ ] Türöffnungen sind in der erzeugten Umgebung durchgängig; an angrenzenden Wänden bleiben Kollisionen erhalten. Das animierte Türblatt folgt in E14.

Abhängigkeiten: E04, E05.

### E07 – Objektmenü mit Möbelvorschau und Auswahl aufbauen

Verantwortlich: Abdullah · Fällig: 22.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `ui`

Ziel: Das für den ersten Zwischenstand angekündigte Objektmenü ist bedienbar.

Abnahme:
- [ ] Das Menü lässt sich öffnen, bedienen und schließen.
- [ ] Mindestens drei Beispielmöbel sind mit Name und Vorschau auswählbar; die aktive Auswahl ist erkennbar.
- [ ] Der ausgewählte Möbeltyp kann an die spätere Erzeugungslogik übergeben werden. Das tatsächliche Erzeugen folgt in E11.

Abhängigkeiten: E03. Die Menüstruktur kann mit Platzhaltervorschauen beginnen.

### E08 – Grundrissdemo für den Zwischenstand am 24.11. prüfen

Verantwortlich: Abdullah · Fällig: 23.11.2026 · Milestone: M1 · Priorität: P1 · Labels: `qualitaet`, `praesentation`

Ziel: Einen zusammenhängenden, ehrlich abgegrenzten Projektstand vorführen.

Abnahme:
- [ ] Die Demo zeigt Rasterbearbeitung, Erzeugen eines Stockwerks, Wandänderung, Türöffnung und Objektmenü auf dem Zielgerät.
- [ ] Ein geprüfter Build ist einem Commit zugeordnet; ein kurzer Vorführablauf und eine Ersatzaufnahme liegen vor.
- [ ] Noch fehlende Funktionen, Feedbackfragen und gegebenenfalls Abweichungen vom ursprünglichen Etappenziel sind dokumentiert.

Abhängigkeiten: E06, E07.

## S2 – Einrichten in VR

### E09 – Fensteröffnungen in Grundriss und Stockwerk integrieren

Verantwortlich: Dennis · Fällig: 01.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `grundriss`, `assets`

Ziel: Das bestehende Öffnungsmodell unterstützt passende Fenster.

Abnahme:
- [ ] Fensteröffnungen lassen sich setzen und entfernen und erscheinen an der richtigen Wandposition.
- [ ] Fenstergröße und Brüstung folgen den festgelegten Rasterregeln; Überschneidungen mit anderen Öffnungen werden verhindert.
- [ ] Ein geeigneter Fensteraufbau mit passender Kollision ist integriert; Öffnungsanimationen folgen in E14.

Abhängigkeiten: E06.

### E10 – Kleine Möbelauswahl für die Quest vorbereiten

Verantwortlich: Dennis · Fällig: 27.11.2026 · Milestone: M2 · Priorität: P1 · Labels: `assets`

Ziel: Eine überschaubare, zusammenpassende Auswahl aus den vorhandenen Assets wird projektfähig.

Abnahme:
- [ ] Mindestens drei unterschiedliche Möbeltypen sind als wiederverwendbare Prefabs eingerichtet.
- [ ] Maßstab, Ausrichtung, Greifbezug und Kollisionen sind konsistent und mit der Interaktionsimplementierung abgestimmt.
- [ ] Materialien werden auf der Quest korrekt dargestellt; Herkunft und verfügbare Lizenznachweise der verwendeten Assets sind dokumentiert.

Abhängigkeiten: E01, E03.

### E11 – Ausgewählte Möbel aus dem Objektmenü im Raum erzeugen

Verantwortlich: Abdullah · Fällig: 01.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `ui`, `xr`

Ziel: Die Auswahl im Menü erzeugt ein tatsächlich nutzbares Möbelobjekt.

Abnahme:
- [ ] Jeder der vorbereiteten Möbeltypen lässt sich aus dem Menü erzeugen.
- [ ] Der Erzeugungspunkt ist sichtbar und erreichbar und liegt nicht innerhalb einer Wand.
- [ ] Mehrere Möbel lassen sich nacheinander erzeugen, ohne bestehende Objekte zu überschreiben oder Eingaben doppelt auszuführen.

Abhängigkeiten: E07, E10.

### E12 – Möbel greifen, verschieben, ausrichten und absetzen

Verantwortlich: Abdullah · Fällig: 04.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `xr`

Ziel: Nutzer richten das Stockwerk mit der vereinbarten Eingabemethode ein.

Abnahme:
- [ ] Vorbereitete Möbel lassen sich greifen, versetzen, ausrichten und loslassen; der Interaktionszustand ist erkennbar.
- [ ] Abgesetzte Möbel bleiben stabil stehen und fallen nicht durch den Boden; die Regel für ungültige Platzierungen ist definiert und umgesetzt.
- [ ] Ein einmal platziertes Objekt lässt sich erneut aufnehmen; der Ablauf wurde auf der Quest geprüft.

Abhängigkeiten: E03, E11.

### E13 – Grundriss, VR-Begehung und Einrichtung als Hauptablauf integrieren

Verantwortlich: Thilo · Fällig: 07.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `grundriss`, `xr`, `qualitaet`

Ziel: Aus Einzelteilen wird eine durchgehend bedienbare Anwendung.

Abnahme:
- [ ] Der Ablauf „Grundriss bearbeiten → Stockwerk erzeugen → begehen → Möbel auswählen und platzieren“ funktioniert in einer gemeinsamen Version.
- [ ] Fenster und Türöffnungen sind Bestandteil dieses Ablaufs; UI-Eingaben lösen keine unbeabsichtigten Greifaktionen aus.
- [ ] Das Verhalten bei erneuter Grundrissbearbeitung nach dem Einrichten ist eindeutig: Möbel werden entweder konsistent behandelt oder vor einem Zurücksetzen wird verständlich gewarnt.

Abhängigkeiten: E06, E09, E12.

## S3 – Gestaltung, Poster und Funktionsabschluss

### E14 – Türen und Fenster interaktiv öffnen und schließen

Verantwortlich: Dennis · Fällig: 10.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `xr`, `animation`

Ziel: Tür- und Fensterobjekte werden zu funktionierenden Bestandteilen des Raums.

Abnahme:
- [ ] Mindestens je ein repräsentativer Tür- und Fenstertyp lässt sich mit der vereinbarten Eingabe öffnen und schließen.
- [ ] Drehpunkte, Bewegungsgrenzen und Kollisionen passen zur Darstellung; ein geöffnetes Türblatt erlaubt das Durchgehen.
- [ ] Die Funktion bleibt für neu aus dem Grundriss erzeugte Bauteile erhalten.

Abhängigkeiten: E06, E09.

### E15 – Hauptablauf mit zwei unbeteiligten Personen erproben

Verantwortlich: Abdullah · Fällig: 11.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `qualitaet`

Ziel: Bedienprobleme vor dem nächsten Hochschulzwischenstand erkennen.

Abnahme:
- [ ] Mindestens zwei Personen außerhalb der Implementierung probieren Grundriss, Begehung und Möbelplatzierung aus.
- [ ] Beobachtungen und benötigte Hilfestellungen werden kurz protokolliert.
- [ ] Blockierende Fehler sind behoben oder mit reproduzierbaren Schritten und Verantwortlichen für die Korrektur erfasst.

Abhängigkeiten: E13.

### E16 – Posterentwurf für den Zwischenstand am 15.12. erstellen

Verantwortlich: Dennis · Fällig: 14.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `praesentation`

Ziel: Das Poster erklärt Idee, Umsetzung und tatsächlichen Projektstand.

Abnahme:
- [ ] Format- und Inhaltsvorgaben der Veranstaltung sind geprüft und berücksichtigt.
- [ ] Problem, Ziel, Ablauf vom Raster zur Einrichtung, technische Basis und eigene Beiträge sind verständlich dargestellt.
- [ ] Aktuelle Anwendungsscreenshots, Quellen und Teamangaben sind enthalten; Konzeptbilder sind als solche gekennzeichnet. Ein lesbarer Export liegt vor.

Abhängigkeiten: E13. Struktur und Texte können vorher vorbereitet werden.

### E17 – Projekt- und Posterdemo für den 15.12. vorbereiten

Verantwortlich: Thilo · Fällig: 14.12.2026 · Milestone: M2 · Priorität: P1 · Labels: `qualitaet`, `praesentation`

Ziel: Projekt und Poster lassen sich zuverlässig gemeinsam vorstellen.

Abnahme:
- [ ] Ein geprüfter Quest-Build zeigt Grundriss, Raumgenerierung, Fenster, Türen und Möbelinteraktion; Grenzen werden offen benannt.
- [ ] Posterentwurf, Vorführablauf und Ersatzvideo liegen zusammen mit dem zugehörigen Commit bereit.
- [ ] Rückmeldungen aus E15 sind berücksichtigt; Fragen an die Betreuung sind vorbereitet.

Abhängigkeiten: E14, E15, E16.

### E18 – Wobble und Animation von klein zu groß für Möbel umsetzen

Verantwortlich: Dennis · Fällig: 18.12.2026 · Milestone: M3 · Priorität: P2 · Labels: `animation`, `assets`

Ziel: Die vorgestellten Gestaltungseffekte ergänzen die funktionsfähige Möbelinteraktion.

Abnahme:
- [ ] Neue Möbel erscheinen mit einer kurzen Animation von klein zu groß.
- [ ] Bewegung erhält den vorgestellten Wobble-Effekt, ohne Platzierung oder Greifen zu beeinträchtigen.
- [ ] Endzustand, Maßstab und Kollisionen bleiben korrekt; wiederholtes Greifen und Erzeugen führt nicht zu bleibenden Verformungen.

Abhängigkeiten: E12. Keine vollständige Physiksimulation für den Wobble vorausgesetzt.

### E19 – Bedienung, Darstellung und Performance auf dem Zielgerät stabilisieren

Verantwortlich: Thilo · Fällig: 21.12.2026 · Milestone: M3 · Priorität: P1 · Labels: `qualitaet`, `xr`

Ziel: Die gemeinsam festgelegte Beispielsituation läuft auf der Quest verlässlich.

Abnahme:
- [ ] Ein vollständiger Durchlauf mit der vereinbarten Beispielsituation ist geprüft; Laden, Eingabe, Kollisionen und Rücksetzen blockieren ihn nicht.
- [ ] Das Team legt nach einer Messung eine zur Zielhardware passende Bildratenvorgabe fest; erkennbare Engpässe werden gemessen und die wichtigsten behoben.
- [ ] Fehler aus den Zwischenständen sind priorisiert und für die Demo kritische Probleme behoben; verbleibende Einschränkungen sind dokumentiert.

Abhängigkeiten: E13. Prüfung beginnt ab Sprintbeginn; E14 und E18 sind bei der abschließenden Prüfung einzubeziehen.

### E20 – Dezemberversion abnehmen und Funktionsumfang abschließen

Verantwortlich: Abdullah · Fällig: 21.12.2026 · Milestone: M3 · Priorität: P1 · Labels: `planung`, `qualitaet`

Ziel: Das interne Ziel für den 22.12. ist nachvollziehbar erreicht oder eine Abweichung ist ausdrücklich beschlossen.

Abnahme:
- [ ] Das Feedback vom 15.12. ist eingearbeitet oder mit begründeter Entscheidung eingeordnet.
- [ ] Raster, Stockwerk, anpassbare Wände, Türen, Fenster, Objektmenü, Möbelinteraktion, Assetgestaltung und Animationen sind anhand ihrer Kriterien gemeinsam geprüft.
- [ ] Eine integrierte Version mit zugehörigem Commit und Restfehlerliste liegt für den 22.12. bereit; danach werden keine neuen Pflichtfunktionen eingeführt. Entfallene oder verschobene Punkte werden nicht als erledigt markiert.

Abhängigkeiten: E17, E18, E19.

## S4 – Abnahme und Präsentation

### E21 – Finalen Abnahmetest auf dem Präsentationsgerät durchführen

Verantwortlich: Thilo · Fällig: 08.01.2027 · Milestone: M4 · Priorität: P1 · Labels: `qualitaet`

Ziel: Den Dezemberstand nach der Pause systematisch gegen den vereinbarten Umfang prüfen.

Abnahme:
- [ ] Grundrissänderung, Tür- und Fensterfunktion, Möbelmenü, Greifen, Platzieren und Neustart sind auf dem vorgesehenen Gerät geprüft.
- [ ] Wiederholte Nutzung und mindestens ein ungültiger Eingabefall pro Hauptfunktion sind erprobt; Ergebnisse sind dokumentiert.
- [ ] Fehler sind mit Reproduktionsschritten, Schweregrad und Zuständigkeit erfasst. Für die Betreuung am 12.01. sind offene Fragen vorbereitet.

Abhängigkeiten: E20.

### E22 – Verbleibende Abnahmefehler beheben und nachprüfen

Verantwortlich: Abdullah · Fällig: 12.01.2027 · Milestone: M4 · Priorität: P1 · Labels: `qualitaet`

Ziel: Die Freigabe der Anwendung wird nicht durch bekannte kritische Fehler verhindert.

Abnahme:
- [ ] Abstürze, Blockaden und Fehler im vorgesehenen Vorführablauf aus E21 sind behoben; die Umsetzung wird im Team nach betroffenen Systemen verteilt.
- [ ] Jede Korrektur ist am ursprünglichen Reproduktionsfall nachgeprüft.
- [ ] Verbleibende nichtkritische Einschränkungen und Ergebnisse der Betreuung vom 12.01. sind dokumentiert; notwendige letzte Korrekturen haben einen Termin vor E24.

Abhängigkeiten: E21.

### E23 – Poster und Abschlusspräsentation finalisieren

Verantwortlich: Dennis · Fällig: 14.01.2027 · Milestone: M4 · Priorität: P1 · Labels: `praesentation`

Ziel: Die Unterlagen zeigen den tatsächlichen Endstand und den Beitrag des Teams.

Abnahme:
- [ ] Poster und Folien enthalten aktuelle Bilder, Vorgehen, wichtigste technische Entscheidungen, Ergebnisse, Grenzen und Quellen.
- [ ] Hochschulvorgaben und der konkrete Präsentationstermin sind abgeglichen; Sprechanteile und Demoverantwortung sind verteilt.
- [ ] Finale Exporte liegen vor und sind von allen drei Teammitgliedern geprüft.

Abhängigkeiten: E16, E22.

### E24 – Finale Version, Anleitung und Vorführmaterial paketieren

Verantwortlich: Thilo · Fällig: 15.01.2027 · Milestone: M4 · Priorität: P1 · Labels: `qualitaet`, `praesentation`

Ziel: Die Präsentationsversion ist reproduzierbar und eindeutig zugeordnet.

Abnahme:
- [ ] Der finale Build ist einem Commit zugeordnet und auf dem vorgesehenen Gerät installiert und gestartet worden.
- [ ] README oder gleichwertige Anleitung beschreibt Einrichtung, Build, Bedienung und bekannte Einschränkungen; eine zweite Person hat den Ablauf nachvollzogen.
- [ ] Build, finales Poster, Präsentation und aktuelles Ersatzvideo sind auffindbar. Die Bereitstellung beachtet die erlaubte Weitergabe der verwendeten Assets.

Abhängigkeiten: E22, E23.

### E25 – Generalprobe durchführen und Präsentationsbereitschaft bestätigen

Verantwortlich: Abdullah · Fällig: 18.01.2027 · Milestone: M4 · Priorität: P1 · Labels: `praesentation`

Ziel: Das Team ist für den frühestmöglichen Präsentationstermin am 19.01. bereit.

Abnahme:
- [ ] Vortrag und Live-Demo wurden auf der vorgesehenen Technik innerhalb der vorgegebenen Zeit durchgespielt.
- [ ] Alle kennen ihren Teil; Bildübertragung, Gerätestart und Ersatzvideo wurden geprüft.
- [ ] Letzte Korrekturen sind nachgeprüft und das Paket aus E24 gegebenenfalls aktualisiert; die präsentierte Version steht fest.

Abhängigkeiten: E23, E24.

## Optionaler Backlog

**Weitere Stockwerke:** Nur nach Abnahme des Kernumfangs und ausdrücklicher gemeinsamer Entscheidung. Vor Aufnahme in einen Sprint sind Geschosswechsel, Datenmodell, Bedienung und zusätzlicher Testaufwand zu klären. Dafür ist aktuell weder ein Pflichttermin noch Kapazität reserviert. Es gehört nicht zu den 25 zur Veröffentlichung vorgeschlagenen Issues.

## Vor der Veröffentlichung bestätigen

1. Umfang und Eingabemethode aus E01, insbesondere Controller versus echtes Handtracking.
2. Vorgeschlagene Verantwortliche, deren GitHub-Nutzernamen und verfügbare Arbeitszeit.
3. Verkürzten ersten Sprint, Dezembermeilensteine und Fertigstellung vor dem 19.01.

Die Freigabe zur Erstellung wurde erteilt; die 25 Issues, Labels und vier Milestones wurden angelegt. Das GitHub Project ist ein anschließender Schritt. Die Unity-Anwendung wurde nicht verändert.
