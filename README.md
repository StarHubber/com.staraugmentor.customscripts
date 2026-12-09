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
Z-Stecker-Gruppen anhand von `Zu Komponente`.

### Geometrie und Highlighter zuordnen

Im Inspector des vorhandenen `AderHighlightingManager` unter
`Highlighter Zuordnungen` pro Ader einen Eintrag anlegen:

1. `Ader Id`: vollständige `Ader ID` aus der CSV (`GUID_Pfad`) eintragen.
2. `Highlighter`: den zugehörigen aktiven `ModelHighlighter` zuweisen. Sein
   GameObject muss nicht nach der ID benannt sein.
3. Am `ModelHighlighter` die Geometrie-GameObjects in `Model Parts` und ein
   `Highlight Mat` zuweisen, falls es nicht bereits durch das Setup gesetzt
   wurde. Mehrere Geometrien einer Ader können in derselben Liste stehen.

Für eine erste Einrichtung kann in der Szene der Parent
`Highlighters_Komponenten` ausgewählt und **Tools > STAR > Ader-Highlighter
erzeugen** ausgeführt werden. Das Werkzeug verwendet die CSV des
`AderHighlightingManager`, legt pro Ader ein `Highlighter_GUID_Pfad`-Objekt mit
`ModelHighlighter` an und ergänzt die Inspector-Zuordnung. Es kann erneut
ausgeführt werden, ohne bestehende Highlighter oder Zuordnungen zu überschreiben.
Konflikte bei Zuordnungen werden gemeldet und verhindern Änderungen. Das Setup
weist außerdem anhand der CSV-Farbe ein `Aderfarbe_<Farbcode>.mat` zu, wenn
`Highlight Mat` noch leer ist. Andere bereits gesetzte Materialien bleiben
erhalten und werden als Konflikt gemeldet. Fehlende, ungültige oder unbekannte
Farbwerte werden ebenfalls gemeldet; das Material bleibt dann unverändert.
Auch bereits bestehende Highlighter werden beim erneuten Ausführen berücksichtigt.
Das Setup sucht außerdem unter `[Model] > Models > Pfade` nach Objekten, deren
Name der `Pfad ID` entspricht und die selbst oder in ihren Kindern einen
`MeshRenderer` besitzen. Auch inaktive Objekte und mehrere passende Objekte
werden berücksichtigt. Sie werden bei allen Adern desselben Pfads in `Model
Parts` ergänzt; vorhandene Einträge bleiben erhalten und werden nicht doppelt
hinzugefügt. Die gemeinsame Geometrie ermöglicht keine geometrische
Unterscheidung einzelner Adern desselben Pfads. Fehlt der Container oder eine
Pfadgeometrie, wird eine Warnung ausgegeben; mehrere passende Container
verhindern das Setup. Die Änderungen können in Unity rückgängig gemacht werden;
die Szene muss anschließend gespeichert werden.

Das Setup trägt den gefundenen `Pfade`-Container auch im `AderHighlightingManager`
ein, sofern dort noch keiner zugewiesen ist. Während einer Aderauswahl blendet
der Manager andere Zweige innerhalb dieses Containers aus und zeigt die
zugeordneten `Model Parts` samt deren übergeordneten Pfadzweigen. Andere
Modellgruppen außerhalb von `Pfade` bleiben unverändert. Bei Abwahl, Wechsel
oder Deaktivierung des Managers werden die vorherigen Aktiv-Zustände innerhalb
des Containers wiederhergestellt. Änderungen der Pfad-Sichtbarkeit durch andere
Funktionen während der Auswahl werden dabei ebenfalls zurückgesetzt.
Für die Isolierung müssen alle `Model Parts` im Container liegen und dessen
übergeordnete Hierarchie aktiv sein; andernfalls wird gewarnt und das normale
Highlighting ohne Isolierung ausgeführt. Ohne Container bleibt das bisherige
Verhalten unverändert.

Die Zuordnungen werden beim Laden der CSV geprüft; doppelte und unbekannte IDs
werden mit einem Fehler gemeldet. Nicht zugeordnete Adern bleiben auswählbar,
geben aber eine Warnung aus und markieren keine Geometrie. Bei Auswahl einer
anderen Ader, Abwahl, Komponentenwechsel oder Deaktivierung wird nur der von
dieser Aderauswahl aktivierte Highlighter zurückgesetzt. Bereits anderweitig
aktive Highlighter werden nicht übernommen. Die betreffenden Highlighter und
Geometrien sollten daher nicht gleichzeitig von anderen Funktionen gesteuert
werden.

Die Materialien für die aktuell in der CSV verwendeten Farbcodes liegen im
Unity-Projekt unter `Assets/_STAR/Materials/Highlight/HighlighterAderColors`.
Die Farbwerte sind illustrative sRGB-Hexwerte: Braun `#795548`, Grau `#808080`,
Rot `#FF0000`, Weiß `#FFFFFF`, Blau `#0000FF`, Violett `#800080`, Gelb
`#FFFF00` und Grün `#008000`; sie sind keine verbindlichen Normfarbwerte.
Bei Doppelkürzeln steht die erste Farbe für die Grundfarbe und die zweite für
den Streifen.

Der Shader `STAR/Aderfarben` verwendet UV0 für die Streifen: Standardmäßig
wiederholt sich das Streifenmuster entlang U. `Streifen entlang U statt V`
verwendet alternativ V; Anzahl, Breite und Versatz lassen sich im Material
einstellen. Die Geometrie benötigt geeignete UVs; bei fehlenden oder
ungeeigneten UVs muss das Mesh angepasst werden. Die Wirkung auf tatsächlichen
Adergeometrien ist vor Verwendung zu prüfen.

Gegen Z-Fighting mit nahezu deckungsgleicher Geometrie besitzt der Shader einen
einstellbaren Tiefenversatz (`Tiefenversatz Faktor` und `Tiefenversatz
Einheiten`, jeweils standardmäßig `-1`). Stärker negative Werte erhöhen den
Versatz; `0` deaktiviert ihn für den jeweiligen Parameter. Der Versatz ändert
nicht die Geometrie und die normale Tiefenprüfung bleibt aktiv. Er garantiert
keine Darstellung über Geometrie mit größerem Abstand und sollte auf den
Zielgeräten und mit den tatsächlichen Geometrien geprüft werden. Der
Highlighter ersetzt weiterhin während der Auswahl das Material seiner
`Model Parts`; dies ist keine transparente Überlagerung des Originalmaterials.

## Adertabelle für die Zweifachauswahl

`DiagramAderTable` verbindet die Diagrammauswahl mit dem CSV-Manager. Bei zwei
Komponenten öffnet sich die Tabelle, bei weniger als zwei schließt sie sich.
Jede Ader bekommt eine eigene Zeile; es kann eine Zeile gleichzeitig ausgewählt
werden. Die Auswahl löst `AderSelected` am Manager aus. Die geometrische
Markierung ist noch nicht angebunden.

Das bestehende MetaTabelle-Prefab ist für die Steckeransicht eingerichtet;
eine **Kopie** als Grundlage verwenden und nicht das Original verändern.

Zur Einrichtung der Tabellenkopie in Unity das Objekt mit `DiagramAderTable`
auswählen. `Selection`, `Manager` und `Table Panel` müssen bereits zugewiesen
sein; `Table Panel` muss die Kopie sein. Danach
**Tools > STAR > Adertabelle einrichten** ausführen. Das Werkzeug deaktiviert
die alte Ansicht und ihre Steckersteuerung auf dieser Kopie, erstellt die
Ader-UI und trägt die Referenzen ein. Der Vorgang kann mit Unity-Undo
rückgängig gemacht werden. Wird das Werkzeug bei einer bereits eingerichteten
Tabelle erneut ausgeführt, übernimmt es die Farben der MetaTabelle und
aktiviert das Ein- und Ausfahren über den oberen Tabellen-Toggle. Die Szene
nach Sichtprüfung speichern.

Alternativ ist die folgende manuelle Einrichtung möglich:

1. Einen aktiven Controller außerhalb der auszublendenden Tabelle anlegen und
   `DiagramAderTable` hinzufügen. `Selection` und `Manager` zuweisen; am Manager
   die CSV als `TextAsset` setzen.
2. Toggles mit Namen `Diagram_<CSV-Komponentenname>` werden automatisch anhand
   ihres Namens erkannt. Der Teil nach `Diagram_` muss dem Namen aus der CSV
   entsprechen. `Components` ist nur für abweichende Namen erforderlich und
   überschreibt die automatische Zuordnung für den jeweiligen Toggle.
3. Die Kopie um eine Scroll View mit vertikalem Content, ein TMP-Eingabefeld für
   die Suche und einen TMP-Statustext ergänzen. Diese zusammen mit dem
   Tabellenpanel und Content im Controller zuweisen. Die Scroll View selbst und
   ihr Layout müssen in Unity eingerichtet werden.
4. Die Zeilenvorlage auf Basis von `Row_prefab_2D` anpassen: einen Toggle zur
   Zeilenmarkierung und `AderTableRow` zuweisen, unter `Cells` für jede angezeigte
   Spalte den passenden TMP-Text und `AderTableColumn` auswählen. Die
   Spaltenüberschriften entsprechend ändern und alte Steckeraktionen entfernen.
   Die Vorlage im Controller als `Row Template` zuweisen; sie wird zur Laufzeit
   ausgeblendet und für jede Ader kopiert.
5. Für Ein-/Ausklappen ein separates Toggle außerhalb des einzuklappenden
   Inhalts anlegen und `Expanded` sowie `Collapsible Content` zuweisen.
   Sortierbuttons können `DiagramAderTable.SortBy(int)` aufrufen; der Integer
   entspricht der Reihenfolge von `AderTableColumn` (beginnend bei 0 für Pfad).
   Erneutes Klicken auf dieselbe Spalte kehrt die Sortierrichtung um.

Die Suche berücksichtigt alle CSV-Felder; eine Aderauswahl bleibt beim Suchen
und Sortieren bestehen und wird beim Wechsel der Komponenten aufgehoben.

## Blockdiagramm bei Komponentenauswahl

Optional kann `DiagramSelectionSprite` neben `DiagramComponentSelection`
angebracht werden. Im Inspector die Auswahl, das `Image` des Blockdiagramms
und für jeden Diagramm-Toggle seinen Tooltip zuweisen. Im Tooltip wird das
`Block Diagram Sprite` hinterlegt. Bei Einzelauswahl bestimmt die ausgewählte
Komponente das Bild; bei Mehrfachauswahl die erste Komponente. Wird diese
abgewählt, übernimmt die verbleibende Komponente. Ohne Auswahl bzw. beim
Wechsel des Auswahlmodus wird das zuvor angezeigte Bild wiederhergestellt.
Die ausgewählten Toggles bleiben vom Bildwechsel unberührt.

### Block-Toggle-Layouts pro Schaltbild

Optional kann derselbe Satz Block-Toggles für unterschiedliche Schaltbilder
verwendet werden:

1. Im Edit-Modus das Szenenobjekt mit `DiagramSelectionSprite` auswählen und
   **Tools > STAR > Block-Toggle-Layouts einrichten** ausführen. Die bestehende
   Auswahl, das Bild und das `Image Panel` müssen bereits eingerichtet sein.
2. Im Inspector unter `Diagram Toggle Layout` das Schaltbild auswählen und
   **Schaltbild im Editor anzeigen** drücken. Das Ausgangsbild und die
   ursprünglichen Toggle-Positionen und Aktiv-Zustände werden dabei gesichert.
3. Die Block-Toggles im Scene- oder Rect-Tool auf dem Bild platzieren und in der
   Hierarchie diejenigen Toggle-GameObjects deaktivieren, die auf diesem
   Schaltbild nicht vorkommen. **Layout für Schaltbild speichern** drücken.
4. Für weitere Schaltbilder wiederholen. **Alle Block-Toggles wieder
   aktivieren** hilft, die Toggles für das nächste Layout erneut zu platzieren.
5. Abschließend **Aufnahme beenden und Ausgangslayout wiederherstellen**
   drücken und die Szene speichern. Ursprünglich deaktivierte Toggles bleiben
   deaktiviert; für die bestehende Auswahl sollten alle benötigten Block-Toggles
   vor dem Start aktiv sein.

Zur Laufzeit werden Position und Größe relativ zur sichtbaren Bildfläche
angewandt, einschließlich `Preserve Aspect`. Ausgeblendete Toggles bleiben
aktiv und behalten ihren Auswahlzustand; ihre Darstellung und Klickbarkeit
werden über zusätzliche CanvasGroups unterdrückt. Die Legende bleibt bedienbar.
Bei fehlendem Layout erscheinen die ursprünglichen Positionen und eine Warnung.
Ohne `DiagramToggleLayout` bleibt das ursprüngliche Verhalten unverändert.
Das Bild muss `Image Type = Simple` verwenden; Block-Toggles dürfen nicht
verschachtelt oder durch ein Layout-Element gesteuert sein und müssen zum
Bild parallel ausgerichtet sein. Die Layouts sind pro Sprite gespeichert:
Verwenden mehrere Komponenten dasselbe Sprite, teilen sie ein Layout.

Für die Kamerafahrt bei Auswahl der zweiten Komponente wird in
`DiagramComponentSelection` der `Default Block Multi Cam Transform` im
Inspector zugewiesen. Optional kann `Camera Controller` explizit gesetzt werden;
ansonsten wird die vorhandene `MoveCamera.instance` verwendet. Bei der Auswahl
einer dritten Komponente oder beim Abwählen erfolgt keine Kamerafahrt.
Der Mehrfachauswahl-Button wird automatisch zusammen mit dem Bild-Panel des
`ToggleHandlerSchaltbild` ein- und ausgeblendet. Sein Ein-/Aus-Zustand bleibt
dabei unverändert. Controller und Diagramm dürfen nicht unter dem Button liegen.
