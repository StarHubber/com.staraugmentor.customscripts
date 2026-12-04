# CCPCustomContentScripts
CCP Scripts

## Ader-CSV

`AderDataImporter.ImportAusText` verarbeitet die semikolongetrennte Tabelle als
Text; `ImportAusCSV` liest sie von einem Dateipfad. Jede Zeile benötigt eine
eindeutige Ader-ID im Format `GUID_Pfad`, deren Pfadteil mit `Pfad ID`
übereinstimmt. Das Ergebnis ist nach vollständiger Ader-ID indiziert; mehrere
Adern können zum selben Pfad gehören. Leere optionale Werte bleiben leer, und
Farbkürzel werden unverändert übernommen. Für fehlerhafte IDs und Querschnitte
wird ein Importfehler ausgegeben.

Dem `AderHighlightingManager` wird die CSV als `TextAsset` im Inspector
zugewiesen. `GetAdernImPfad` liefert alle Adern eines Pfads;
`FilterNachKomponentennamen` berücksichtigt direkte Verbindungen und gemeinsame
Z-Stecker-Gruppen anhand von `Zu Komponente`. Auswahl und Tabelle sind noch
nicht mit dem Manager verbunden; geometrische Highlighter werden später
zugeordnet.

## Blockdiagramm bei Komponentenauswahl

Optional kann `DiagramSelectionSprite` neben `DiagramComponentSelection`
angebracht werden. Im Inspector die Auswahl, das `Image` des Blockdiagramms
und für jeden Diagramm-Toggle seinen Tooltip zuweisen. Im Tooltip wird das
`Block Diagram Sprite` hinterlegt. Bei Mehrfachauswahl bestimmt die erste
Komponente das Bild; wird sie abgewählt, übernimmt die verbleibende Komponente.
Ohne Auswahl bzw. beim Ausschalten der Mehrfachauswahl wird das zuvor angezeigte
Bild wiederhergestellt. Die ausgewählten Toggles bleiben vom Bildwechsel
unberührt. Die Toggle-Positionen werden nicht automatisch an das neue Bild
angepasst.

Für die Kamerafahrt bei Auswahl der zweiten Komponente wird in
`DiagramComponentSelection` der `Default Block Multi Cam Transform` im
Inspector zugewiesen. Optional kann `Camera Controller` explizit gesetzt werden;
ansonsten wird die vorhandene `MoveCamera.instance` verwendet. Bei der Auswahl
einer dritten Komponente oder beim Abwählen erfolgt keine Kamerafahrt.
