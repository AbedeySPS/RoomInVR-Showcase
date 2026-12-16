# Quest-Projektbasis – Issue #3

Stand: 14.11.2026. Bezug: [Issue #3](https://github.com/AbedeySPS/RoomInVR/issues/3).
Zielgerät und Eingabemethode entsprechen der [Projektbasis](../planung/projektbasis.md):
Quest 3, Controller mit virtuellen Händen, Teleportation und Drehen in Schritten.

## Szene und Bedienung

Szene: `Assets/RoomInVR/Scenes/QuestProject.unity`.
Ein 10 × 10 m großer, ebener Testraum mit Boden-Collider, vier Wänden,
markiertem Startpunkt und schwebendem UI. Die Teleportfläche hält Abstand zu den
Wänden; nur ihre Oberseite ist ein gültiges Ziel. Es gibt einen XR Origin, eine
Kamera und einen Audio Listener. Maßstab: eine Unity-Einheit entspricht einem Meter.

Seit der Erweiterung aus [Issue #4](grundrisseditor.md) zeigt die Szene zunächst
den Grundrisseditor. **XR-Test** öffnet das bisherige Testpanel mit Eingabezähler
und Rücksetzen; **Grundriss bearbeiten** führt zum Editor zurück. Der aktuelle
Grundriss bleibt beim Panelwechsel für die laufende Sitzung erhalten.

Das vorhandene XRI Starter-Assets-Rig wird als Prefab wiederverwendet. Die beiden
Controller sind auf Teleportation und Snap Turn eingestellt. Kontinuierliche
Bewegung, kontinuierliches Drehen, Springen, Klettern und Grab Move sind deaktiviert.
Die Hände sind vorläufige, einfache geometrische Modelle, die den Controllern
folgen; Fingeranimationen und Handtracking sind nicht implementiert.

| Aktion | Bedienung |
| --- | --- |
| Umschauen | Kopf bewegen. |
| Teleportieren | Stick nach vorne halten, mit dem Teleportstrahl auf den Boden zielen, Stick loslassen. Mit der Grifftaste abbrechen. |
| Drehen | Stick seitlich bewegen: 45° pro Schritt. Halten wiederholt den Schritt nach der XRI-Sperrzeit. |
| UI bedienen | Mit dem Controller-Zeiger auf eine Taste zeigen und Trigger drücken. |
| Eingabetest | „Eingabe testen“ erhöht den sichtbaren Zähler. |
| Zurücksetzen | Linken Stick drücken oder „Zum Start“: zum markierten Startpunkt zurückkehren und zur UI ausrichten. |

Beide Controller verwenden die vorhandenen XRI-Aktionsbelegungen. Die
Projektsteuerung gleicht beim Rücksetzen den realen horizontalen Kopfversatz
aus und erhält die getrackte Augenhöhe. Unterhalb von Y = −1 m setzt sie das
Rig automatisch zurück. Floor Tracking ist angefordert; 1,65 m dienen nur als
Kameraoffset, falls die Laufzeit auf Device Tracking zurückfällt.

Die Pitfall-Scripts sind nicht Teil dieser Szene. Die Übung bleibt separat
nutzbar. Grundrisseditor und [Stockwerkgenerator](stockwerkgenerator.md) sind lokal
umgesetzt; das Möbelmenü folgt in seinem Issue. Beim Begehen eines erzeugten
Stockwerks führt ein Druck auf den linken Stick zurück zum Editor; ein Rücksetzen nach
einem Sturz verwendet dort den sicheren Startplatz des erzeugten Plans.

## Lokal prüfen

1. Mit Unity `6000.6.7f1` öffnen und den Import abwarten.
2. Die Projektszene öffnen. Im Play-Modus ist die UI ohne Headset mit der Maus
   anklickbar. Für Eingabezähler und Rücksetzen zuerst **XR-Test** wählen.
   Die Szene hat keine WASD-Steuerung; der Desktop-Play-Modus ersetzt keinen
   XR-Eingabetest.
3. Menü **Room in VR → Quest-Szene prüfen** ausführen. Bei ungespeicherten Szenen
   fragt Unity vor dem Wechsel nach dem Speichern. Der Check verwirft seine
   Teständerungen und stellt die zuvor geöffneten Szenen wieder her.

Der Check prüft Szenenreferenzen, fehlende Scripts, Fortbewegungsoptionen,
virtuelle Hände, Teleportfläche, UI-Verknüpfungen und Build-Szenenliste im Profil.
Er simuliert Kopfversatz und prüft Rücksetzposition, Blickrichtung, Augenhöhe,
Erhalt des Collider-Zustands sowie die UI-Rückmeldung. Er simuliert keine
Quest-Controller und bestätigt weder Tracking noch Teleportation auf Hardware.

Alternativ bei geschlossenem Editor aus dem Projektordner:

```sh
/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod RoomInVR.Editor.QuestSceneChecks.Validate \
  -logFile /tmp/roominvr-quest-checks.log
```

Erfolgsmeldung: `QUEST SCENE CHECKS PASSED`.

Lokaler Prüfnachweis vom 14.11.2026: Unity `6000.6.7f1` hat die Projekt-Scripts
erfolgreich kompiliert; der oben beschriebene Szenencheck ist bestanden.
`/tmp/roominvr-issue4-final.log` bestätigt zusätzlich den Szenencheck nach der
Editorintegration und einen automatisierten Play-Modus-Durchlauf des
Grundrisseditors einschließlich Panelwechsel. Eine gerenderte Ansicht wurde
zusätzlich auf lesbare UI und abgeschnittene Texte geprüft. Diese lokalen
Editor-Prüfungen ersetzen weder einen manuellen XR-Eingabetest noch die
Hardware-Prüfungen unten.

## Buildprofil und Installation auf Quest 3

Profil: `Assets/Settings/Build Profiles/Room in VR Quest.asset`.
Es überschreibt die globale Szenenliste und enthält ausschließlich die Projektszene.
Das alte Profil **Pitfall Quest** verweist weiter auf die Übungsszene.

1. In Unity Hub für `6000.6.7f1` **Android Build Support**, **Android SDK & NDK Tools**
   und **OpenJDK** installieren. Diese Module fehlen auf dem hier verwendeten Mac
   zum Zeitpunkt der lokalen Vorbereitung.
2. **File → Build Profiles** öffnen, **Room in VR Quest** auswählen und aktivieren.
3. Die vorhandenen Android-Einstellungen prüfen: IL2CPP, ARM64, Vulkan,
   Minimum API Level 29, Input System. OpenXR ist als Android-Loader zugewiesen
   und startet automatisch. Meta Quest Support und die Touch-Controller-Profile
   sind aktiviert. Echtes Handtracking ist nicht erforderlich.
4. Unter **Project Settings → XR Plug-in Management → Project Validation**
   die Android/OpenXR-Prüfungen ausführen und alle Buildfehler vor dem Bauen beheben.
5. Quest 3 im Entwicklermodus per USB verbinden und die USB-Debugging-Abfrage
   im Headset erlauben. In Unity das Gerät als **Run Device** auswählen.
6. **Build And Run** verwenden, Ausgabe beispielsweise `Builds/RoomInVR-Quest.apk`.
   APKs und lokale Buildausgaben werden nicht eingecheckt.

Die globalen Player Settings benennen die App **Room in VR** mit Android-ID
`de.ifai.vrga.roominvr`. Auch das alte Übungsprofil erbt diese Player Settings.
Vor einem späteren Wechsel zwischen Übungs- und Projektbuilds beachten, dass
Builds mit derselben Android-ID dieselbe installierte App aktualisieren.

## Noch ausstehende Abnahme

Auf Wunsch von Abdullah wird zunächst nur lokal vorbereitet. Ein erfolgreicher
APK-Build, die Installation und Tests auf der Quest 3 sowie die zweite Prüfung
sind noch nicht nachgewiesen. Issue #3 bleibt damit offen.

| Prüfung auf der Quest 3 | Soll-Ergebnis | Ergebnis |
| --- | --- | --- |
| App neu starten | Sichtbarer Raum und UI, sicherer Start, passende Augenhöhe. | Offen |
| Kopf und beide Controller bewegen | Blick und beide virtuellen Hände folgen ohne ungewollten Versatz. | Offen |
| Auf mehrere Bodenstellen teleportieren | Ziel stimmt; keine Landung in Wänden oder außerhalb der Fläche. | Offen |
| Auf Wand zielen und Teleport abbrechen | Keine unzulässige Positionsänderung. | Offen |
| Mehrfach links/rechts drehen | 45°-Schritte, keine kontinuierliche Bewegung. | Offen |
| UI mit beiden Controllern bedienen | Ein Triggerklick erhöht den Zähler genau einmal; UI-Klick teleportiert nicht. | Offen |
| Linker Stick / UI-Rücksetzen nach Teleport und Drehung | Zur Startmarkierung und UI-Blickrichtung, Augenhöhe bleibt erhalten. | Offen |
| Rücksetzen mit realem Kopfversatz | Kopf landet horizontal über der Startmarkierung. | Offen |
| Headset absetzen und wieder aufsetzen | Tracking und Eingabe funktionieren weiter. | Offen |

Nach Durchführung Build/Commit, Tester, Datum und Ergebnisse festhalten.
Erst danach und nach zweiter Prüfung die Abnahmekriterien in Issue #3 abhaken.
