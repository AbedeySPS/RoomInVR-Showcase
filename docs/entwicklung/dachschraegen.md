# Dachschrägen

Stand: 11.12.2026. Gerade Außenwände lassen sich im begehbaren Stockwerk per VR schräg
ziehen. Oberhalb des Kniestocks wandern nur die inneren oberen Eckpunkte der Wand in den Raum.
Die Außenseite bleibt, wo sie ist, und die Wand wird nach oben hin keilförmig dicker.

## Bedienung in VR

1. Im Handmenü den Reiter **Wände und Böden** öffnen und **Dachschräge ziehen** drücken.
   Pinsel und Möbelplatzierung werden dabei beendet.
2. Mit dem rechten Strahl auf eine gerade Außenwand zeigen. Die Auswahl funktioniert wie beim
   Bemalen. Eine Linie zeigt, wo der Kniestock enden würde, nämlich auf der Höhe, auf die man zeigt.
3. Trigger (rechts) halten und den Controller bewegen:
   - **zu sich ziehen**: Die Oberkante wandert in den Raum, so entsteht die Schräge.
   - **hoch/runter**: Die Kniestockhöhe verschiebt sich.
4. Loslassen übernimmt die Schräge. **B** (rechts) bricht das Ziehen ab bzw. beendet das Werkzeug.
5. Eine vorhandene Schräge lässt sich genauso greifen und weiterziehen. Zieht man sie
   ganz zurück (0 m), steht die Wand wieder senkrecht.

Das Menü zeigt beim Zeigen und Ziehen die aktuellen Werte (Kniestock und Schräge in Metern).
Ist das **Raster** unter *Platzierhilfen* (Reiter *Möbel*) eingeschaltet, rasten beide Werte
im selben Raster wie die Möbel ein (10 cm). Auf der Wand erscheint dazu das gleiche Rasterfeld.
Ohne Raster ändern sich die Werte in 1-cm-Schritten.

## Verhalten

- **Nur gerade Außenwände** (Wände, die bündig an der Außenkontur liegen). Innenwände und
  gebogene Wände zeigen den Hinweis „Nur gerade Außenwände können schräg werden.“
- **Fenster und Türen** bleiben, wo sie sind. Ragt eine Öffnung über den Kniestock, bleibt die
  Wand in Öffnungsbreite plus 4 cm Rand auf jeder Seite bis oben senkrecht (Gaube). Die Schnittflächen der keilförmigen Wand links
  und rechts davon bilden die seitlichen Wangen, oben schließt die Decke. Öffnungen mit weniger
  als 5 cm Abstand teilen sich eine Gaube. Endet eine Öffnung weniger als 4 cm unter dem
  Kniestock, bekommt sie ebenfalls eine Gaube, damit die Schräge nicht direkt über ihr beginnt.
- **Ecken**: Die Wandenden behalten ihre Gehrung und die Außenhülle bleibt geschlossen. Haben zwei
  benachbarte Wände eine Schräge, überschneiden sich die Keile und bilden einen Grat bzw. eine Kehle.
- **Möbel**: Beim Loslassen werden Wandmöbel entfernt, die im schrägen Teil dieser Wand hängen.
  Stehende Möbel bleiben stehen, auch wenn sie in die Schräge ragen.
- **Farbe**: Die Schräge gehört zur Wandinnenseite und übernimmt deren Anstrich. Sie lässt sich
  wie jede Wand bemalen.
- **Speicherung**: Schrägen gibt es nur in VR. Wird das Stockwerk neu erzeugt, sind alle Wände
  wieder senkrecht.

## Technik

| Datei | Aufgabe |
| --- | --- |
| `Scripts/Generation/RoofSlopeGeometry.cs` | Wandnetz: Kniestock und Gauben senkrecht, darüber Wandabschnitte mit nach innen verschobenen oberen Innenecken (`MeshBuilder.AddExtrusion(..., topShift)`) |
| `Scripts/Generation/RoofSlopes.cs` | Schrägen je Wand (nur zur Laufzeit), baut die betroffene Wand neu auf |
| `Scripts/Surfaces/RoofSlopeTool.cs` | VR-Geste, Raster, Hilfslinien, Entfernen von Wandmöbeln |
| `Scripts/Surfaces/SurfaceRay.cs` | gemeinsame Flächenauswahl für Pinsel und Dachschräge |

Der Stockwerkgenerator baut Wände jetzt über `RoofSlopeGeometry.BuildWallMesh`. Ohne Schrägen
entsteht dabei exakt dasselbe Netz wie vorher. Werkzeug und Zustand werden zur Laufzeit ergänzt,
falls sie in der Szene fehlen. **Tools → Room In VR → Add Furniture Placement To Open Scene** fügt sie fest hinzu.
Der Knopf im Menü wird bei älteren Prefabs automatisch unter **Überall anwenden** angelegt.
Ein Neubau des Menü-Prefabs enthält ihn direkt.

Einstellbar am `RoofSlopeTool`: Übersetzung der Handbewegung (`insetPerMeter`, `kneePerMeter`),
maximale Schräge (`maxInset`, 3 m), Mindesthöhe des schrägen Teils (`minSlopeHeight`, 0,30 m).

Bekannte Grenzen: Teleportation und Begehbarkeit berücksichtigen die geringere Kopfhöhe unter
einer Schräge noch nicht. Gegenüberliegende Schrägen werden nicht gegeneinander begrenzt.
