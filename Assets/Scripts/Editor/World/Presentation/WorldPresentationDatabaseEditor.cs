using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using JamUnity.World.Archetype;
using JamUnity.World.Presentation;
using JamUnity.World.Runtime;

namespace JamUnity.Editor.World.Presentation
{
    [CustomEditor(typeof(WorldPresentationDatabase))]
    public sealed class WorldPresentationDatabaseEditor : UnityEditor.Editor
    {
        private const string DefaultWorldArchetypeDatabasePath = "Assets/Data/WorldArchetypes/WorldArchetypeDatabase.asset";
        private SerializedProperty entriesProp;

        private void OnEnable()
        {
            entriesProp = serializedObject.FindProperty("entries");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "WorldPresentationDatabase is a client-side presentation table. shared presentation_name means the client-side world presentation binding name, and each name resolves to one world presentation prefab.",
                MessageType.Info);

            DrawActionButtons();
            DrawEntries();
            DrawWarnings((WorldPresentationDatabase)target);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawActionButtons()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Sort/Clean"))
            {
                serializedObject.ApplyModifiedProperties();
                WorldPresentationDatabase database = (WorldPresentationDatabase)target;
                Undo.RecordObject(database, "Sort World Presentation Database");
                database.SortAndClean();
                EditorUtility.SetDirty(database);
                serializedObject.Update();
            }

            if (GUILayout.Button("Sync Names"))
            {
                SyncKeysFromWorldArchetypes((WorldPresentationDatabase)target);
                serializedObject.Update();
            }

            if (GUILayout.Button("Auto Bind Prefabs"))
            {
                AutoBindPrefabs((WorldPresentationDatabase)target);
                serializedObject.Update();
            }

            if (GUILayout.Button("Reload Inspector"))
                Repaint();

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
        }

        private void DrawEntries()
        {
            EditorGUILayout.LabelField("Presentation Bindings", EditorStyles.boldLabel);

            if (entriesProp == null)
                return;

            for (int i = 0; i < entriesProp.arraySize; ++i)
            {
                SerializedProperty entryProp = entriesProp.GetArrayElementAtIndex(i);
                SerializedProperty presentationNameProp = entryProp.FindPropertyRelative("presentationName");
                SerializedProperty worldRootPrefabProp = entryProp.FindPropertyRelative("worldRootPrefab");

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Entry {i}", EditorStyles.boldLabel);
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    entriesProp.DeleteArrayElementAtIndex(i);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.PropertyField(presentationNameProp, new GUIContent("Presentation Name"));
                EditorGUILayout.PropertyField(worldRootPrefabProp, new GUIContent("World Root Prefab"));

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Add Entry", GUILayout.Width(120)))
                entriesProp.InsertArrayElementAtIndex(entriesProp.arraySize);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
        }

        private static void DrawWarnings(WorldPresentationDatabase database)
        {
            IReadOnlyList<WorldPresentationDatabase.Entry> entries = database.Entries;
            if (entries == null || entries.Count == 0)
            {
                EditorGUILayout.HelpBox("No presentation bindings are registered. Add presentation_name to world prefab mappings here, or use Sync Names.", MessageType.Warning);
                return;
            }

            WorldArchetypeDatabase archetypeDatabase = AssetDatabase.LoadAssetAtPath<WorldArchetypeDatabase>(DefaultWorldArchetypeDatabasePath);
            HashSet<string> seenKeys = new(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < entries.Count; ++i)
            {
                WorldPresentationDatabase.Entry entry = entries[i];
                if (entry == null)
                    continue;

                if (string.IsNullOrWhiteSpace(entry.PresentationName))
                {
                    EditorGUILayout.HelpBox($"Presentation binding entry #{i} is missing presentation_name.", MessageType.Warning);
                    continue;
                }

                if (!seenKeys.Add(entry.PresentationName))
                    EditorGUILayout.HelpBox($"Presentation binding '{entry.PresentationName}' is duplicated.", MessageType.Warning);

                if (entry.WorldRootPrefab == null)
                {
                    EditorGUILayout.HelpBox($"Presentation binding '{entry.PresentationName}' is missing a world prefab.", MessageType.Warning);
                    continue;
                }

                if (!EditorUtility.IsPersistent(entry.WorldRootPrefab))
                {
                    EditorGUILayout.HelpBox($"Presentation binding '{entry.PresentationName}' must reference a prefab asset, not a scene instance.", MessageType.Warning);
                }

                if (archetypeDatabase != null)
                {
                    bool referenced = false;
                    IReadOnlyList<WorldArchetypeData> archetypes = archetypeDatabase.Entries;
                    for (int j = 0; j < archetypes.Count; ++j)
                    {
                        WorldArchetypeData archetype = archetypes[j];
                        if (archetype == null)
                            continue;

                        if (string.Equals(archetype.PresentationName, entry.PresentationName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            referenced = true;
                            break;
                        }
                    }

                    if (!referenced)
                        EditorGUILayout.HelpBox($"Presentation binding '{entry.PresentationName}' is not referenced by any world archetype.", MessageType.Info);
                }
            }

            if (archetypeDatabase != null)
            {
                IReadOnlyList<WorldArchetypeData> archetypes = archetypeDatabase.Entries;
                for (int i = 0; i < archetypes.Count; ++i)
                {
                    WorldArchetypeData archetype = archetypes[i];
                    if (archetype == null || string.IsNullOrWhiteSpace(archetype.PresentationName))
                        continue;

                    if (!database.TryGetPresentationBinding(archetype.PresentationName, out _))
                        EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' references presentation_name '{archetype.PresentationName}', but no presentation binding exists.", MessageType.Warning);
                }
            }
        }

        private static void SyncKeysFromWorldArchetypes(WorldPresentationDatabase database)
        {
            Undo.RecordObject(database, "Sync World Presentation Keys");

            List<WorldPresentationDatabase.Entry> nextEntries = new();
            Dictionary<string, WorldPresentationDatabase.Entry> existingByKey = new(System.StringComparer.OrdinalIgnoreCase);
            IReadOnlyList<WorldPresentationDatabase.Entry> currentEntries = database.Entries;
            if (currentEntries != null)
            {
                for (int i = 0; i < currentEntries.Count; ++i)
                {
                    WorldPresentationDatabase.Entry entry = currentEntries[i];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.PresentationName))
                        continue;

                    existingByKey[entry.PresentationName] = entry;
                }
            }

            string[] archetypeGuids = AssetDatabase.FindAssets("t:WorldArchetypeData", new[] { WorldArchetypeDatabase.WorldArchetypeDataRoot });
            for (int i = 0; i < archetypeGuids.Length; ++i)
            {
                string path = AssetDatabase.GUIDToAssetPath(archetypeGuids[i]);
                WorldArchetypeData archetype = AssetDatabase.LoadAssetAtPath<WorldArchetypeData>(path);
                if (archetype == null || string.IsNullOrWhiteSpace(archetype.PresentationName))
                    continue;

                if (existingByKey.TryGetValue(archetype.PresentationName, out WorldPresentationDatabase.Entry existingEntry))
                {
                    nextEntries.Add(existingEntry);
                    existingByKey.Remove(archetype.PresentationName);
                    continue;
                }

                nextEntries.Add(new WorldPresentationDatabase.Entry
                {
                    PresentationName = archetype.PresentationName
                });
            }

            foreach (WorldPresentationDatabase.Entry leftover in existingByKey.Values)
                nextEntries.Add(leftover);

            database.SetEntries(nextEntries);
            EditorUtility.SetDirty(database);
        }

        private static void AutoBindPrefabs(WorldPresentationDatabase database)
        {
            Undo.RecordObject(database, "Auto Bind World Presentation Prefabs");

            Dictionary<string, WorldRoot> prefabByName = BuildWorldPrefabIndex();
            IReadOnlyList<WorldPresentationDatabase.Entry> entries = database.Entries;
            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; ++i)
            {
                WorldPresentationDatabase.Entry entry = entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.PresentationName) || entry.WorldRootPrefab != null)
                    continue;

                if (prefabByName.TryGetValue(entry.PresentationName, out WorldRoot prefab))
                    entry.WorldRootPrefab = prefab;
            }

            database.SortAndClean();
            EditorUtility.SetDirty(database);
        }

        private static Dictionary<string, WorldRoot> BuildWorldPrefabIndex()
        {
            Dictionary<string, WorldRoot> result = new(System.StringComparer.OrdinalIgnoreCase);
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            for (int i = 0; i < prefabGuids.Length; ++i)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                WorldRoot worldRoot = prefab.GetComponent<WorldRoot>();
                if (worldRoot == null)
                    continue;

                string prefabName = prefab.name?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(prefabName) || result.ContainsKey(prefabName))
                    continue;

                result.Add(prefabName, worldRoot);
            }

            return result;
        }
    }
} // namespace JamUnity.Editor.World.Presentation
