# Datenmodell für Grundriss, Wände und Öffnungen

Stand: 14.11.2026. Bezug: [Issue #2](https://github.com/AbedeySPS/RoomInVR/issues/2).

Status: Datenmodell definiert und laut Abdullah von Thilo technisch geprüft
und freigegeben; bestätigt im Gespräch am 14.11.2026. Die folgenden
Produktentscheidungen wurden von Abdullah bestätigt. Der technische Entwurf
bildet die gemeinsame Grundlage für die folgenden Umsetzungsissues, in denen
Editor und Generator implementiert werden.

## Bestätigte Anforderungen

- Nutzer bauen ihr eigenes Zuhause durch selbstständiges Zeichnen und genaue
  Maßeingabe nach. Ein Grundrissimport gehört nicht zum vereinbarten Hauptweg.
- Maße lassen sich auf 1 cm genau eingeben. Zeichnen rastet zunächst in 10-cm-Schritten
  ein; die genaue Maßeingabe darf davon abweichen. Das sichtbare Raster passt
  sich der Vergrößerung an.
- Die Planungsfläche ist erweiterbar und hat keine feste Grenze von 10 × 10 m.
- Rechtwinklige, beliebig schräge und gebogene Wandverläufe sind vorgesehen.
  Höhe und Dicke sind pro Wand veränderbar.
- Eingegebene Raummaße sind lichte Innenmaße zwischen fertigen Wandinnenseiten.
- Eine Trennwand zwischen benachbarten Räumen existiert genau einmal. Ihre
  Verschiebung verändert beide angrenzenden Räume. Löschen entfernt auch die
  zugehörigen Türen und Fenster.
- Zuerst entsteht eine Außenkontur mit Bodenfläche, danach werden Innenwände
  ergänzt. Offene Wohnbereiche benötigen keine geschlossenen Einzelzimmer.
- Bodenbereiche können verschiedene Höhen haben. Nutzer legen Treppen und
  Rampen als Übergänge ausdrücklich selbst an.
- Decken und Dachschrägen werden durch Bereiche und Höhenangaben beschrieben;
  eine Vorschau zeigt das Ergebnis. Es gibt keine Beschränkung auf einen
  einzelnen vorgegebenen Dachtyp.
- Ungültige Änderungen werden mit verständlicher Meldung abgelehnt. Der letzte
  gültige Zustand bleibt erhalten. Erneutes Zeichnen einer vorhandenen Wand
  erzeugt kein Duplikat.

Ein Stockwerk bleibt die Projektbasis; unterschiedliche Bodenhöhen innerhalb
dieses Stockwerks sind enthalten. Weitere vollständige Stockwerke bleiben laut
[Projektbasis](projektbasis.md) optional. Das Ziel, das eigene Zuhause möglichst
vollständig abzubilden, ist keine bereits nachgewiesene Unterstützung jeder
denkbaren Bauform.

## Technische Festlegung: Maße und Koordinaten

Die folgenden technischen Festlegungen wurden als Entwurf aus den Anforderungen
abgeleitet. Abdullah hat Thilos technische Prüfung und Freigabe bestätigt.

| Eigenschaft | Festlegung |
| --- | --- |
| Einheit | Meter; 1 Unity-Einheit entspricht 1 m. |
| Grundrissebene | Lokales X/Z; die zweite Achse des 2D-Editors ist Z. |
| Höhe | Y, positiv nach oben; gemeinsame Bezugshöhe 0 für das Stockwerk. |
| Ursprung | Ein gemeinsamer, beim Anlegen des Plans festgelegter Punkt. Negative Koordinaten sind erlaubt. |
| Eingabegenauigkeit | Nutzermaße in 0,01 m; Zeichenraster zunächst 0,10 m. |
| Berechnungen | Zwischenwerte werden nicht erneut auf das Raster gerundet; etwa eine halbe Wanddicke darf 0,075 m betragen. |
| Darstellung | Die Größe des schwebenden VR-Panels verändert keine Gebäudemaße. |
| Wandhöhe | Pro Wand ausdrücklich gespeichert, bei Bedarf als Höhenverlauf. Keine feste globale Wandhöhe. |

Die Grenze zwischen genauer Maßeingabe und Raster ist verbindlich: Eine Länge
von 3,47 m darf nicht beim nächsten Zeichenschritt auf 3,50 m zurückspringen.
Das sichtbare Raster begrenzt weder Winkel noch Positionen auf Rasterkanten.
Es wird keine unbegrenzte Rechenleistung oder Genauigkeit bei beliebig großen
Koordinaten zugesagt; praktische Größenlimits müssen bei der Umsetzung gemessen
und als verständliche Grenzen dokumentiert werden.

## Technische Festlegung: gemeinsame Grundrissdaten

Der Plan enthält Geometrie und Beziehungen, keine Unity-Szenenobjekte oder
Prefab-Referenzen. Jedes bearbeitbare Element erhält eine stabile ID. Raumlisten,
Meshes und Collider sind abgeleitete Ergebnisse, keine zweite Grundrissquelle.

| Datenelement | Inhalt und Bedeutung |
| --- | --- |
| `FloorPlan` | Version des Datenformats, Revision des Plans, Außenkontur, Bodenbereiche, Wände, Öffnungen, Deckenflächen und Übergänge. |
| `Boundary` | Geschlossene Kontur in X/Z; zusätzlich innere Aussparungen, etwa für einen Innenhof. Eine Kontur besteht aus geraden oder gebogenen Abschnitten. |
| `FloorRegion` | ID, Kontur innerhalb der Außenkontur und absolute Bodenhöhe. Mehrere Bereiche bilden die nutzbare Bodenfläche; Aussparungen bleiben ausdrücklich leer. |
| `Wall` | ID, gerichteter Verlauf in X/Z, Dicke sowie unterer und oberer Höhenverlauf. Eine Trennwand wird von beiden Seiten verwendet. |
| `Opening` | ID, Wand-ID, Art Tür/Fenster und geschlossene Öffnungskontur in den lokalen Wandkoordinaten `(s, h)`. Ein Rechteck wird aus Breite, Höhe und Brüstung erzeugt. |
| `CeilingSurface` | ID, zusammenhängende Fläche aus 3D-Eckpunkten und Dreiecken. Die Oberfläche kann mehrere solcher Teilflächen umfassen; Höhenpunkte erlauben individuelle Dachschrägen. |
| `Transition` | ID, Art Treppe/Rampe, unterer und oberer Bodenbereich, Lage und Breite sowie explizite Oberflächengeometrie. Treppeneingaben wie Stufenhöhe werden vom Editor in diese Geometrie übersetzt. |

Gerade Abschnitte haben Start- und Endpunkt; gebogene Abschnitte können als
kubische Bézierkurven mit zwei zusätzlichen Kontrollpunkten gespeichert werden.
Beliebige runde Verläufe sind dabei eine geometrische Annäherung. Die Auflösung
der erzeugten Meshes darf die gespeicherten Kontrolldaten nicht verändern.
Die konkrete Bedientaste für Kurven und die Mesh-Auflösung gehören zur Umsetzung.

Wandkoordinate `s` ist die Entfernung entlang des gerichteten Wandverlaufs,
beginnend bei 0. `h` ist eine absolute Höhe über der gemeinsamen Bezugsebene,
keine Höhe relativ zum gerade ausgewählten Raum. Unter- und Oberkante einer
Wand werden durch Stützpunkte `(s, h)` mit linearer Verbindung beschrieben.
So kann eine gemeinsame Wand an unterschiedlich hohe Böden und schräge Decken
anschließen. Dachschrägen kürzen betroffene Wände bei einer gemeinsamen Änderung;
Wandprofil und Deckenfläche dürfen sich nicht unabhängig widersprechen.

Die Flächendreiecke sind ein Speicherformat. Nutzer bearbeiten Bereiche, Maße
und Höhenpunkte; sie müssen keine Dreiecksindizes eingeben. Eine Rampe oder
Treppe ersetzt die normale Bodenfläche in ihrem eigenen Übergangsbereich,
damit keine Fläche quer durch den Übergang verläuft.

### Innenmaße und gemeinsame Wände

Intern beschreibt der Wandverlauf die Mittellinie. Beim Bemaßen verwendet der
Editor die fertigen Wandinnenseiten und berücksichtigt die jeweilige Dicke.
Eine Raumlänge wird daher nicht unmittelbar als Abstand der Mittellinien gespeichert.
Bei gebogenen und schrägen Wänden müssen Maßhilfen die gemessenen Punkte und
die Messrichtung sichtbar benennen; ein einzelnes Paar Breite/Tiefe beschreibt
diese Räume nicht vollständig.

Beim Zeichnen eines geschlossenen Außenumrisses liegen die Außenflächen der
erzeugten Außenwände auf der Kontur. Die Innenmaßfunktion verschiebt bei einer
Maßänderung die betroffenen Grenzen entsprechend. Die Außenkontur wird nicht
zusätzlich als zweite Wand erzeugt.

## Technische Festlegung: Regeln für Änderungen

1. **Ein gültiger Zustand pro Änderung:** Eine Bearbeitung wird zunächst auf
   einer Arbeitskopie geprüft. Erst die vollständig gültige Änderung ersetzt
   den gemeinsamen Plan und erhöht seine Revision.
2. **Gültige Geometrie:** Maße müssen endlich sein; Wanddicke und lichte
   Wandhöhe müssen positiv sein. Konturen dürfen sich nicht selbst schneiden.
   Böden dürfen sich außerhalb ausdrücklich definierter Übergänge nicht
   überlagern. Nicht erlaubte Lücken werden gemeldet, Aussparungen sind explizit.
3. **Wandverbindungen:** Endpunkte werden gemeinsam verbunden. Neue Kreuzungen
   oder T-Anschlüsse teilen betroffene Verläufe an den Verbindungspunkten.
   Türen und Fenster werden beim Teilen ihrer passenden Teilwand neu zugeordnet;
   schneidet ein Anschluss eine Öffnung, wird die Änderung abgelehnt.
4. **Doppelte Wände:** Derselbe Verlauf mit demselben Höhenbereich gilt auch bei
   umgekehrter Zeichenrichtung als bereits vorhanden. Identische Teilstücke
   werden wiederverwendet. Konfliktierende Dicken oder Profile im überlappenden
   Bereich werden gemeldet; es entstehen keine übereinanderliegenden Wände.
5. **Öffnungen:** Jede Öffnung verweist auf genau eine vorhandene Wand. Ihre
   gesamte Kontur muss innerhalb der tatsächlichen Wandfläche liegen. Öffnungen
   dürfen sich weder überlappen noch berühren. Eine Tür darf die Wandunterkante
   erreichen. Unter einer Dachschräge wird die gesamte Öffnungsoberkante geprüft.
6. **Wandänderungen:** Öffnungen bewegen sich mit der Wand und behalten ihre
   Entfernung `s` vom gerichteten Wandanfang. Umkehren der internen Richtung
   rechnet ihre Koordinaten um und spiegelt sie nicht versehentlich. Kürzen,
   Ändern der Höhe oder Verschieben wird abgelehnt, falls Öffnungen oder
   angrenzende Flächen dadurch ungültig werden.
7. **Löschen:** Wand und zugehörige Öffnungen werden gemeinsam gelöscht. Boden-
   und Deckenflächen bleiben erhalten, sofern die gelöschte Wand sie nicht
   zugleich als Außenbegrenzung verändert. Eine offene Außenkontur ist nur eine
   Zeichenvorschau und kann noch nicht als gültiger Plan übernommen werden.
8. **Höhen und Übergänge:** Treppen und Rampen müssen innerhalb der erlaubten
   Fläche liegen und beide angegebenen Bodenhöhen erreichen. Der Editor fügt
   keinen Übergang ohne Nutzeraktion hinzu. Eine Höhendifferenz allein erzeugt
   deshalb noch keine begehbare Verbindung.
9. **Fehlerrückmeldung:** Die Meldung nennt Grund und betroffenes Element,
   etwa „Fenster passt unter dieser Dachschräge nicht in die Wand“.
   Es gibt kein stilles Abschneiden, Verschieben oder Löschen von Öffnungen.

## Technische Festlegung: Übergabe zwischen Editor und Generator

1. Der Editor liest denselben `FloorPlan`, den der Generator verarbeitet, und
   schlägt eine Änderung an der aktuellen Revision vor.
2. Die gemeinsame Validierung prüft die vollständige Änderung einschließlich
   angrenzender Wände, Öffnungen, Bodenbereiche und Decken.
3. Bei Fehlern erhält der Editor eine Meldung und betroffene IDs. Planrevision
   und bisher erzeugte Umgebung bleiben unverändert; eine ungültige Vorschau
   ist sichtbar als solche markiert und wird nicht übernommen.
4. Bei Erfolg wird die Änderung übernommen. Die maßstäbliche Vorschau verwendet
   eine Momentaufnahme der neuen Revision. Das ausdrückliche Erzeugen des
   begehbaren Stockwerks verwendet dieselben Daten und geometrischen Regeln.
5. Der Generator liefert Bauteile mit Herkunfts-IDs und der erzeugten Revision.
   Beim erneuten Erzeugen ersetzt er seine bisherige Ausgabe, statt sie zu
   duplizieren. Ein fehlgeschlagener Aufbau ersetzt keine funktionierende Ausgabe.

Das Datenmodell benötigt keine eigene Kopie pro Raum und keine Übertragung über
UI-Texte. Die konkrete C#-API und ein Verfahren zum effizienten Teilneuaufbau
werden bei der Implementierung festgelegt. Möbelbehandlung beim erneuten
Erzeugen bleibt Gegenstand von Issue #13.

## Beispielgrundriss für Editor und Generator

Alle folgenden Maße sind Beispieldaten, keine globalen Standardmaße.
Zwei Räume liegen nebeneinander: A hat lichte 4 × 5 m, B lichte 3 × 5 m.
Wanddicke 0,20 m, Unterkante 0 m, Oberkante 2,60 m. Der Boden liegt bei 0 m.
Alle Punkte in der Tabelle sind `(X, Z)` in Metern und beschreiben Mittellinien.

| Wand-ID | Start | Ende |
| --- | --- | --- |
| `south-a` | (-0,10; -0,10) | (4,10; -0,10) |
| `south-b` | (4,10; -0,10) | (7,30; -0,10) |
| `east` | (7,30; -0,10) | (7,30; 5,10) |
| `north-b` | (7,30; 5,10) | (4,10; 5,10) |
| `north-a` | (4,10; 5,10) | (-0,10; 5,10) |
| `west` | (-0,10; 5,10) | (-0,10; -0,10) |
| `divider` | (4,10; -0,10) | (4,10; 5,10) |

- Außenkontur: Rechteck von `(-0,20; -0,20)` bis `(7,40; 5,20)`.
  Der Boden reicht darunter bis zu den Außenflächen der Außenwände.
- Raum A: freie Fläche `X = 0…4`, `Z = 0…5`.
- Raum B: freie Fläche `X = 4,20…7,20`, `Z = 0…5`.
- Tür `door-ab`: Wand `divider`, `s = 2,10…3,10`, `h = 0…2,10`.
  Sie liegt bei `Z = 2…3` und verbindet die Räume.
- Fenster `window-a`: Wand `west`, `s = 3,10…4,10`, `h = 0,90…2,10`.
  Wegen der südlichen Zeichenrichtung dieser Wand liegt es bei `Z = 1…2`.
- Eine flache Deckenfläche schließt das Beispiel bei `Y = 2,60` ab.

Prüffälle für diesen Entwurf:

| Änderung | Erwartetes Ergebnis |
| --- | --- |
| `divider` rückwärts erneut zeichnen | Weiterhin sieben Wanddatensätze und eine Trennwand. |
| Weitere Öffnung innerhalb `door-ab` setzen | Abgelehnt; Tür und Planrevision bleiben unverändert. |
| `divider` löschen | Tür wird mitgelöscht; Boden bleibt als offener Wohnbereich bestehen. |
| Innenbreite von A auf 3,47 m ändern | Vorschau und Generator zeigen 3,47 m; keine Rundung auf 3,50 m. |
| B um 0,20 m anheben | Eigener Bodenbereich; Übergang wird ausdrücklich platziert und passend geprüft. |
| Decke an der Fensterwand unter 2,10 m absenken | Abgelehnt, soweit die Schräge die Fensterkontur schneidet. |
| Wand durch eine gebogene oder schräge Wand ersetzen | Gleiche Maßeinheit und Validierung; keine Bindung an Rasterkanten. |
| Zweimal dieselbe gültige Revision erzeugen | Eine erzeugte Umgebung, keine doppelten Bauteile. |

Diese Fälle sind dokumentierte Soll-Ergebnisse, keine bereits ausgeführten
Software- oder Quest-Tests. Kurven, mehrere Dachschrägen, Aussparungen, Treppen
und Rampen benötigen bei ihrer Umsetzung zusätzliche konkrete Prüfdaten.

## Auswirkung auf Issue #2 und den Sprint

Die ursprüngliche Issue-Fassung fordert Wände auf Rasterkanten. Diese Vorgabe widerspricht
den inzwischen bestätigten freien Winkeln und Kurven. Das Issue wurde deshalb
angepasst: „Das Raster unterstützt das Zeichnen; Wände sind exakt
bemaßte freie Verläufe. Tür- und Fensteröffnungen sind einer Wand zugeordnet.“

Die Kriterien für Rastermaß, Koordinaten und Wandhöhe werden durch explizite
Eingabeschritte, das Koordinatensystem und individuelle Höhenprofile konkretisiert.
Beispielgrundriss, Übergabe und Regeln stehen oben. Die technische Prüfung und
Freigabe durch Thilo sind laut Abdullah erfolgt.

Freie Wandformen, individuelle Dachschrägen, mehrere Bodenhöhen sowie Treppen
und Rampen erweitern die bisherige Sprintplanung. Sie sind als Anforderungen
festgehalten und nicht stillschweigend auf spätere Versionen verschoben. Das
Demo-Ziel 24.11. bleibt nach Abdullahs Antwort bestehen; die Machbarkeit des
erweiterten Umfangs wurde noch nicht durch Implementierung oder Teamprüfung
belegt. Die betroffenen Umsetzungsissues müssen entsprechend konkretisiert werden.

Die Dokumentation und ihr README-Verweis sind mit Commit `020b2a9` auf `main`
integriert. Lokale Dokumentlinks, Formatierung, lichte Beispielmaße und
Öffnungspositionen wurden geprüft. Abdullah hat am 14.11.2026 ausdrücklich
bestätigt, dass Thilo den Entwurf technisch geprüft und freigegeben hat. Damit
sind die Abschlussbedingungen für das Definitionsissue erfüllt; Commit-Verweise
und Prüfnachweis werden in Issue #2 festgehalten. Eine neue Nutzerfunktion
entsteht durch diese Dokumentation nicht; Quest-Tests erfolgen in den
Umsetzungsissues. Die Termine bleiben unverändert.
