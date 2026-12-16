# Projektbasis und Entscheidungen zu Issue #1

Stand: 14.11.2026. Bezug: [Issue #1](https://github.com/AbedeySPS/RoomInVR/issues/1).

Die folgenden Entscheidungen wurden von Abdullah im Gespräch bestätigt. Die
Zuständigkeiten sind laut seiner Rückmeldung im Team abgestimmt; alle drei haben
den aktuellen Stand erfolgreich geöffnet und im Play-Modus gestartet. Das Team
hält den vereinbarten Demo-Umfang am 24.11.2026 für machbar. Als Prüfer der
Dokumentation nennt Abdullah Dennis und Thilo; offene Korrekturen wurden nicht
gemeldet. Diese Festlegungen konkretisieren die
[Sprintplanung in GitHub](https://github.com/AbedeySPS/RoomInVR/issues).

## Zielgerät und Bedienung

- Verbindliches Zielgerät: Meta Quest 3.
- Eingabe: Controller mit virtuellen Händen. Echtes Handtracking gehört nicht zum Pflichtumfang.
- Fortbewegung: Teleportieren und Drehen in festen Schritten. Der konkrete Drehwinkel wird bei der XR-Umsetzung festgelegt.
- Der Grundriss wird direkt in VR auf einem schwebenden 2D-Raster bearbeitet.
- Controller-Zeiger und Trigger bedienen Raster, Werkzeugtasten und Menüs.
- Werkzeuge erlauben das Setzen und Löschen von Wänden sowie das Platzieren von Tür- und Fensteröffnungen.
- Aus dem Grundriss wird das begehbare Stockwerk erzeugt.
- Möbel werden im Objektmenü ausgewählt, mit der Grifftaste gegriffen und bewegt, per Stick gedreht und durch Loslassen platziert.
- Die konkrete Tastenbelegung und der Wechsel zwischen Möbelbearbeitung und Fortbewegung werden bei der Umsetzung geprüft.

## Umfang und Beispieldemo

Pflichtumfang des Gesamtprojekts: ein Stockwerk mit Rasterbearbeitung, Wänden,
Türen, Fenstern, Objektmenü und Möbelinteraktion. Weitere Stockwerke bleiben optional.
Die im Sprintplan vorgesehenen Gestaltungs- und Animationsaufgaben bleiben bestehen.

Für den Zwischenstand am 24.11.2026 wird folgender Ablauf vorbereitet;
interner Abschluss ist der 23.11.2026:

1. Auf der Quest 3 das schwebende Raster öffnen und einen Grundriss mit zwei Räumen bearbeiten.
2. Das Stockwerk erzeugen und per Teleportation begehen.
3. Eine Wand verändern und eine durchgängige Türöffnung zwischen den Räumen zeigen.
4. Das Objektmenü öffnen, zwischen mindestens drei Möbeltypen mit Name und Vorschau wählen und das Menü schließen.

Fenster und das tatsächliche Erzeugen, Greifen und Platzieren von Möbeln folgen
nach diesem Zwischenstand gemäß Sprintplan. Das Objektmenü zeigt am 24.11.
bereits eine erkennbare Auswahl; vollständige Möbelinteraktion ist für diese Demo
nicht erforderlich.

## Entwicklungsbasis

Projektstand und bestätigter gemeinsamer Start:

- Unity-Version: `6000.6.7f1` laut `ProjectSettings/ProjectVersion.txt`.
- Vorhandene Übungsszene: `Assets/PitfallUebung/Scenes/PlanePitfall_Manuell.unity` mit Desktop-/VR-Steuerung.
- In den gemeinsamen Build Settings ist derzeit nur `Assets/Scenes/SampleScene.unity` eingetragen.
- Für den gemeinsamen Einstieg wird die vorhandene Übungsszene verwendet; die [README](../../README.md) beschreibt die Einrichtung und Desktop-Bedienung.
- Abdullah bestätigt für Abdullah, Dennis und Thilo: aktueller Stand mit Unity `6000.6.7f1` erfolgreich geöffnet und eine Szene im Play-Modus gestartet. Die jeweils verwendete Szene wurde nicht einzeln benannt; ein Quest-Buildtest ist damit nicht nachgewiesen.
- Eine eigene Quest-Projektszene mit dokumentiertem Buildprofil wird in [Issue #3](https://github.com/AbedeySPS/RoomInVR/issues/3) umgesetzt.

## Team und Planung

Die folgende Aufteilung ist laut Abdullah mit dem Team abgestimmt. Alle entwickeln,
unterstützen einander und prüfen Änderungen.

| Person | Zuständigkeit |
| --- | --- |
| Abdullah | Planung, Grundriss-UI, Objektmenü und Demo |
| Thilo | Datenmodell, Stockwerkgenerator, Wände und Türöffnungen |
| Dennis | Quest-Projektbasis und Assets |

Auf Abdullahs Wunsch wird keine Stundenaufstellung erhoben. Die ursprüngliche
Forderung nach einer Dokumentation der verfügbaren Zeit entfällt damit für Issue #1.
Der Demo-Umfang und die Termine bleiben wie oben vereinbart. Abdullah bestätigt,
dass das Team diesen Umfang für den 24.11.2026 gemeinsam als machbar einschätzt.

## Prüfnachweis für Issue #1

- Projektstart: laut Abdullah bei Abdullah, Dennis und Thilo erfolgreich; siehe Entwicklungsbasis.
- Teamabstimmung: Zuständigkeiten und Machbarkeit der Demo am 24.11.2026 von Abdullah bestätigt.
- Zweite Prüfung: laut Abdullah durch Dennis und Thilo erfolgt; offene Korrekturen wurden nicht gemeldet.
- Dokumentationsprüfung: Unity-Version, vorhandener Szenenpfad und dokumentierte Desktop-Eingaben mit den Repository-Dateien abgeglichen.
- Die Integration und der Abschluss werden mit Commit-Verweis in GitHub-Issue #1 dokumentiert.
- Quest-Tests für Nutzerfunktionen auf der vereinbarten Quest 3 erfolgen mit den jeweiligen Umsetzungsissues; Issue #1 führt keine Nutzerfunktion ein.
