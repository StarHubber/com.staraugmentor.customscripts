# TabScrollManager - Anleitung

## Problem
❌ Du hast ein PanelModelParts mit mehreren Tabs  
❌ Aber nur 1 ScrollRect Content für alle Tabs  
❌ Deshalb scrollt nur 1 Tab, die anderen nicht  

## Lösung
✅ TabScrollManager: Speichert Scroll-Position pro Tab  
✅ Wechselt Content automatisch beim Tab-Change  
✅ Jedes Tab scrollt independent  

---

## Variante 1: Mit Toggle Group (Empfohlen)

### Hierarchie in der Szene:
```
PanelModelParts (Canvas)
├── TabsPanel
│   ├── Tab1 (Toggle) - mit Child Text
│   ├── Tab2 (Toggle) - mit Child Text
│   └── Tab3 (Toggle) - mit Child Text
├── ScrollRect
│   └── Content (wird dynamisch wechselt)
└── Versteckte Content-Objekte
    ├── Content_Tab1 (RectTransform)
    ├── Content_Tab2 (RectTransform)
    └── Content_Tab3 (RectTransform)
```

### Setup in Inspector:

1. **TabScrollManager-Komponente hinzufügen:**
   - Script: `TabScrollManager`
   - Zu: `PanelModelParts` GameObjekt

2. **Referenzen im Inspector setzen:**
   - ScrollRect: Dein ScrollRect
   - Toggle Group: Die ToggleGroup von deinen Tabs

3. **Tab Mappings hinzufügen (Liste erweitern):**
   ```
   Tab Mappings [3]
   
   Element 0:
   - Toggle: Tab1 (Toggle-Komponente)
   - Content: Content_Tab1 (RectTransform)
   
   Element 1:
   - Toggle: Tab2
   - Content: Content_Tab2
   
   Element 2:
   - Toggle: Tab3
   - Content: Content_Tab3
   ```

4. **Content-Objekte vorbereiten:**
   - Jedes Content-Objekt sollte eine RectTransform sein
   - Kann inaktiv sein (wird aktiv gemacht als ScrollRect.content)
   - Layout-Components (VerticalLayoutGroup, etc.) sollten aktiv sein

---

## Variante 2: Mit Button Group (Alternative)

### Setup:
1. **TabScrollManagerButtons-Komponente hinzufügen** (statt TabScrollManager)
2. **Tab Mappings mit Buttons:**
   ```
   Tab Mappings [3]
   
   Element 0:
   - Button: TabButton1
   - Content: Content_Tab1
   
   Element 1:
   - Button: TabButton2
   - Content: Content_Tab2
   
   Element 2:
   - Button: TabButton3
   - Content: Content_Tab3
   ```

3. **Inspector-Einstellungen:**
   - Active Button Color: Weiß (Markiert aktives Tab)
   - Inactive Button Color: Grau (Markiert inaktive Tabs)

---

## Wie es funktioniert

### Automatisch (Im Spiel):
1. Spieler klickt auf Tab2
2. System speichert Scroll-Position von Tab1
3. ScrollRect.content wird auf Content_Tab2 wechselt
4. Scroll-Position von Tab2 wird wiederhergestellt
5. Layout-Rebuild erzwungen (wichtig!)

### Scroll-Position:
- Jedes Tab speichert seine Scroll-Position separat
- Beim Wechsel zurück zu Tab1 springt es zur gespeicherten Position

---

## Weitere Features (Im Code verfügbar)

### Manuell ein Tab aktivieren (z.B. in einem Button-Click):
```csharp
public class MyPanelController : MonoBehaviour
{
    private TabScrollManager tabManager;
    
    void Start()
    {
        tabManager = GetComponent<TabScrollManager>();
    }
    
    public void MachTab1Aktiv()
    {
        var toggles = GetComponentsInChildren<Toggle>();
        tabManager.AktivierTab(toggles[0]);
    }
}
```

### Scroll-Position manuell setzen:
```csharp
var toggle = /* dein Tab Toggle */;
tabManager.SetzteScrollPosition(toggle, new Vector2(0, 500));
```

### Tab zur Laufzeit hinzufügen:
```csharp
var newToggle = /* neuer Toggle */;
var newContent = /* neuer Content */;
tabManager.RegisteriereTab(newToggle, newContent);
```

---

## Troubleshooting

| Problem | Lösung |
|---------|--------|
| **Content scrollt nicht** | Prüfe: Ist Content.rect.height > ScrollRect.rect.height? |
| **Layout passt nicht** | Prüfe: Hat Content_Tab VerticalLayoutGroup? |
| **Scroll-Position seitwärts** | Nutze `scrollRect.horizontal = false` |
| **Content wird nicht wechselt** | Prüfe: Sind die Mappings im Inspector korrekt? |
| **Toggle bleibt nicht aktiv** | Prüfe: ToggleGroup.allowSwitchOff ist FALSE? |

---

## Performance-Tipps

1. **Content-Pooling** (wenn viele Tabs):
   - Contents können inaktiv bleiben (deaktiviert)
   - Werden nur aktiv wenn Tab angewählt

2. **Lazy Loading** (optional):
   - Content erst füllen wenn Tab aktiv wird
   - Ist nicht in diesem Script implementiert

3. **Canvas Optimization**:
   - Deaktivierte Contents sollten auch `Canvas` deaktivieren
   - Reduziert Render-Calls

---

## Beispiel für PanelModelParts (dein Fall):

Du hast wahrscheinlich:
- **Tab 1**: "Tab_Details" (zeigt Eigenschaften)
- **Tab 2**: "Tab_Verbindungen" (zeigt Connections)
- **Tab 3**: "Tab_Geometrie" (zeigt 3D-Mesh-Infos)

Mit diesem System:
```
PanelModelParts
├── Tabs (ToggleGroup)
│   ├── Tab_Details (Toggle)
│   ├── Tab_Verbindungen (Toggle)
│   └── Tab_Geometrie (Toggle)
├── MainScrollRect
└── Contents (versteckt)
    ├── Content_Details
    ├── Content_Verbindungen
    └── Content_Geometrie
```

Jedes Content-Tab scrollt independent! 🎉

---

## Weitere Links
- [Unity ScrollRect Docs](https://docs.unity3d.com/Packages/com.unity.ugui@1.0/manual/UIScrollRect.html)
- [Toggle Group Docs](https://docs.unity3d.com/Packages/com.unity.ugui@1.0/api/UnityEngine.UI.ToggleGroup.html)
