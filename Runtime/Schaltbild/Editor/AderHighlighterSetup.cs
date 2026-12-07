#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using AderHighlightingSystem.Services;
using AderHighlightingSystem.Unity;
using UnityEditor;
using UnityEngine;

namespace StarCooperation.Editor
{
    public static class AderHighlighterSetup
    {
        private const string MaterialFolder = "Assets/_STAR/Materials/Highlight/HighlighterAderColors";

        [MenuItem("Tools/STAR/Ader-Highlighter erzeugen")]
        private static void CreateHighlighters()
        {
            var parent = Selection.activeGameObject;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[AderHighlighterSetup] Im Edit-Modus ausführen.");
                return;
            }
            if (parent == null || parent.name != "Highlighters_Komponenten" ||
                !parent.scene.IsValid() || !parent.scene.isLoaded)
            {
                Debug.LogError("[AderHighlighterSetup] In der Szene den Parent Highlighters_Komponenten auswählen.");
                return;
            }

            var managers = parent.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<AderHighlightingManager>(true)).ToArray();
            if (managers.Length != 1)
            {
                Debug.LogError("[AderHighlighterSetup] In der Szene muss genau ein AderHighlightingManager vorhanden sein.", parent);
                return;
            }

            var manager = new SerializedObject(managers[0]);
            var csv = manager.FindProperty("csvDatei").objectReferenceValue as TextAsset;
            if (csv == null)
            {
                Debug.LogError("[AderHighlighterSetup] Dem AderHighlightingManager muss die Ader-CSV zugewiesen sein.", managers[0]);
                return;
            }

            Dictionary<string, AderHighlightingSystem.Models.AderModel> wires;
            try
            {
                wires = new AderDataImporter().ImportAusText(csv.text);
            }
            catch (AderImportException ex)
            {
                Debug.LogError("[AderHighlighterSetup] " + ex.Message, managers[0]);
                return;
            }

            var pathContainers = parent.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == "Pfade" && t.parent != null && t.parent.name == "Models" &&
                    t.parent.parent != null && t.parent.parent.name == "[Model]")
                .ToArray();
            if (pathContainers.Length > 1)
            {
                Debug.LogError("[AderHighlighterSetup] Mehrere Container [Model] > Models > Pfade gefunden; bitte die Hierarchie eindeutig machen. Keine Änderungen durchgeführt.", parent);
                return;
            }

            var geometries = new Dictionary<string, List<GameObject>>(StringComparer.OrdinalIgnoreCase);
            if (pathContainers.Length == 0)
                Debug.LogWarning("[AderHighlighterSetup] Container [Model] > Models > Pfade nicht gefunden; Geometriezuordnungen bleiben unverändert.", parent);
            else
            {
                var paths = new HashSet<string>(wires.Values.Select(wire => wire.Pfad), StringComparer.OrdinalIgnoreCase);
                foreach (var transform in pathContainers[0].GetComponentsInChildren<Transform>(true))
                {
                    if (transform == pathContainers[0] || !paths.Contains(transform.name)) continue;
                    if (transform.GetComponentsInChildren<MeshRenderer>(true).Length == 0) continue;
                    if (!geometries.TryGetValue(transform.name, out var matches))
                    {
                        matches = new List<GameObject>();
                        geometries.Add(transform.name, matches);
                    }
                    matches.Add(transform.gameObject);
                }
                foreach (string path in paths)
                    if (!geometries.ContainsKey(path))
                        Debug.LogWarning($"[AderHighlighterSetup] Keine Geometrie mit MeshRenderer für Pfad '{path}' unter [Model] > Models > Pfade gefunden.", pathContainers[0]);
            }

            var existing = new Dictionary<string, ModelHighlighter>(StringComparer.OrdinalIgnoreCase);
            var wireIds = new HashSet<string>(wires.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (Transform child in parent.transform)
            {
                const string prefix = "Highlighter_";
                if (!child.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                string id = child.name.Substring(prefix.Length);
                if (!wireIds.Contains(id)) continue;
                var highlighter = child.GetComponent<ModelHighlighter>();
                if (highlighter == null || existing.ContainsKey(id))
                {
                    Debug.LogError("[AderHighlighterSetup] Doppelte oder ungültige Highlighter-Objekte für " + id + ".", child);
                    return;
                }
                existing.Add(id, highlighter);
            }

            var entries = manager.FindProperty("highlighterZuordnungen");
            var mappings = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var emptyEntries = new Queue<int>();
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                string id = entry.FindPropertyRelative("aderId").stringValue.Trim();
                var highlighter = entry.FindPropertyRelative("highlighter").objectReferenceValue as ModelHighlighter;
                if (id.Length == 0 && highlighter == null)
                {
                    emptyEntries.Enqueue(i);
                    continue;
                }
                if (id.Length == 0 || mappings.ContainsKey(id))
                {
                    Debug.LogError("[AderHighlighterSetup] Eine Zuordnung hat einen Highlighter ohne ID oder eine doppelte ID; bitte zuerst korrigieren.", managers[0]);
                    return;
                }
                mappings.Add(id, i);
                if (wireIds.Contains(id) && highlighter != null &&
                    (!existing.TryGetValue(id, out var found) || found != highlighter))
                {
                    Debug.LogError("[AderHighlighterSetup] Bestehende Zuordnung für " + id + " zeigt nicht auf den gleichnamigen Highlighter unter dem Parent. Keine Änderungen durchgeführt.", managers[0]);
                    return;
                }
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Ader-Highlighter erzeugen");
            try
            {
                int created = 0;
                int linked = 0;
                int materialsAssigned = 0;
                int geometryAssignments = 0;
                var containerProperty = manager.FindProperty("pfadeContainer");
                if (pathContainers.Length == 1)
                {
                    if (containerProperty.objectReferenceValue == null)
                        containerProperty.objectReferenceValue = pathContainers[0];
                    else if (containerProperty.objectReferenceValue != pathContainers[0])
                        Debug.LogWarning("[AderHighlighterSetup] Der Manager hat bereits einen anderen Pfade-Container; die bestehende Zuordnung bleibt erhalten.", managers[0]);
                }
                foreach (string id in wires.Keys)
                {
                    if (mappings.ContainsKey(id)) continue;
                    int index;
                    if (emptyEntries.Count > 0)
                        index = emptyEntries.Dequeue();
                    else
                    {
                        index = entries.arraySize;
                        entries.InsertArrayElementAtIndex(index);
                    }
                    var entry = entries.GetArrayElementAtIndex(index);
                    entry.FindPropertyRelative("aderId").stringValue = id;
                    entry.FindPropertyRelative("highlighter").objectReferenceValue = null;
                    mappings.Add(id, index);
                }
                foreach (string id in wires.Keys)
                {
                    if (!existing.TryGetValue(id, out var highlighter))
                    {
                        var go = new GameObject("Highlighter_" + id);
                        Undo.RegisterCreatedObjectUndo(go, "Ader-Highlighter erzeugen");
                        Undo.SetTransformParent(go.transform, parent.transform, "Ader-Highlighter zuordnen");
                        highlighter = Undo.AddComponent<ModelHighlighter>(go);
                        highlighter.modelParts = new List<GameObject>();
                        highlighter.highlightParticles = new List<GameObject>();
                        created++;
                    }
                    var entry = entries.GetArrayElementAtIndex(mappings[id]);
                    var property = entry.FindPropertyRelative("highlighter");
                    if (property.objectReferenceValue == null)
                    {
                        property.objectReferenceValue = highlighter;
                        linked++;
                    }

                    if (geometries.TryGetValue(wires[id].Pfad, out var parts))
                    {
                        foreach (var part in parts)
                        {
                            if (highlighter.modelParts != null &&
                                highlighter.modelParts.Any(existingPart => existingPart != null &&
                                    part.transform.IsChildOf(existingPart.transform)))
                                continue;
                            Undo.RecordObject(highlighter, "Ader-Geometrie zuweisen");
                            if (highlighter.modelParts == null)
                                highlighter.modelParts = new List<GameObject>();
                            highlighter.modelParts.Add(part);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(highlighter);
                            geometryAssignments++;
                        }
                    }
                    if (highlighter.modelParts != null && highlighter.modelParts.Any(part => part == null))
                        Debug.LogWarning($"[AderHighlighterSetup] Ader '{id}' hat leere Model-Parts-Einträge; bitte im Inspector entfernen.", highlighter);

                    string color = (wires[id].Farbe ?? string.Empty).Trim().ToUpperInvariant();
                    if (color.Length == 0)
                    {
                        Debug.LogWarning($"[AderHighlighterSetup] Für Ader '{id}' ist keine Farbe in der CSV angegeben; das Material bleibt unverändert.", highlighter);
                        continue;
                    }
                    if (!color.All(c => c >= 'A' && c <= 'Z'))
                    {
                        Debug.LogWarning($"[AderHighlighterSetup] Ungültiger Farbcode '{color}' für Ader '{id}'; das Material bleibt unverändert.", highlighter);
                        continue;
                    }
                    string materialPath = $"{MaterialFolder}/Aderfarbe_{color}.mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (material == null)
                    {
                        Debug.LogWarning($"[AderHighlighterSetup] Kein Material für Farbcode '{color}' der Ader '{id}' unter '{materialPath}' gefunden; das Material bleibt unverändert.", highlighter);
                        continue;
                    }
                    if (highlighter.highlightMat == material) continue;
                    if (highlighter.highlightMat != null)
                    {
                        Debug.LogWarning($"[AderHighlighterSetup] Ader '{id}' hat bereits ein anderes Highlight-Material; es wird nicht überschrieben.", highlighter);
                        continue;
                    }
                    Undo.RecordObject(highlighter, "Ader-Highlight-Material zuweisen");
                    highlighter.highlightMat = material;
                    materialsAssigned++;
                }
                manager.ApplyModifiedProperties();
                Undo.CollapseUndoOperations(undoGroup);
                Debug.Log($"[AderHighlighterSetup] {created} Highlighter erzeugt, {linked} Zuordnungen ergänzt, {materialsAssigned} Materialien und {geometryAssignments} Geometrieeinträge zugewiesen. Warnungen beachten.", parent);
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(undoGroup);
                Debug.LogException(ex, parent);
            }
        }
    }
}
#endif
