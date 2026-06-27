using UnityEditor;
using UnityEngine;

using JamUnity.Actor.Archetype;
using JamUnity.Client.Catalog;

namespace JamUnity.Editor.Client.Catalog
{
    
    [CustomEditor(typeof(ActorArchetypeDatabaseCatalog))]
    public sealed class ActorArchetypeDatabaseCatalogEditor : UnityEditor.Editor
    {
        private const string DefaultDatabasePath = "Assets/Data/ActorArchetypeDatabase.asset";

        private SerializedProperty entriesProp;
        private bool showEntries = true;

        private void OnEnable()
        {
            entriesProp = serializedObject.FindProperty("entries");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "ActorArchetypeDatabaseCatalog resolves world_archetype.actor_archetypes_name to a Unity-side ActorArchetypeDatabase asset.",
                MessageType.Info);

            DrawActions();
            DrawEntries();
            DrawWarnings();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawActions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add Default Entry"))
                {
                    serializedObject.ApplyModifiedProperties();
                    AddOrUpdateDefaultEntry((ActorArchetypeDatabaseCatalog)target);
                    serializedObject.Update();
                }

                if (GUILayout.Button("Sort/Clean"))
                {
                    serializedObject.ApplyModifiedProperties();
                    ActorArchetypeDatabaseCatalog catalog = (ActorArchetypeDatabaseCatalog)target;
                    Undo.RecordObject(catalog, "Sort Actor Archetype Database Catalog");
                    catalog.SortAndClean();
                    EditorUtility.SetDirty(catalog);
                    serializedObject.Update();
                }
            }

            EditorGUILayout.Space();
        }

        private void DrawEntries()
        {
            if (entriesProp == null)
                return;

            showEntries = EditorGUILayout.Foldout(showEntries, "Catalog Entries", true);
            if (!showEntries)
                return;

            for (int i = 0; i < entriesProp.arraySize; ++i)
            {
                SerializedProperty entryProp = entriesProp.GetArrayElementAtIndex(i);
                SerializedProperty databaseProp = entryProp.FindPropertyRelative("database");
                ActorArchetypeDatabase database = databaseProp.objectReferenceValue as ActorArchetypeDatabase;
                string resolvedName = database != null ? database.name?.Trim() ?? string.Empty : string.Empty;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Entry {i}", EditorStyles.boldLabel);
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    entriesProp.DeleteArrayElementAtIndex(i);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    return;
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.PropertyField(databaseProp, new GUIContent("Database"));
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.TextField("Resolved Name", resolvedName);
                EditorGUILayout.EndVertical();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Add Entry", GUILayout.Width(120)))
                    entriesProp.InsertArrayElementAtIndex(entriesProp.arraySize);
            }

            EditorGUILayout.Space();
        }

        private void DrawWarnings()
        {
            ActorArchetypeDatabaseCatalog catalog = (ActorArchetypeDatabaseCatalog)target;
            bool emitted = false;
            for (int i = 0; i < catalog.Entries.Count; ++i)
            {
                ActorArchetypeDatabaseCatalog.Entry entry = catalog.Entries[i];
                if (entry == null)
                    continue;

                if (string.IsNullOrWhiteSpace(entry.Name))
                {
                    EditorGUILayout.HelpBox($"Catalog entry #{i} cannot resolve name from database asset.", MessageType.Warning);
                    emitted = true;
                }

                if (entry.Database == null)
                {
                    EditorGUILayout.HelpBox($"Catalog entry '{entry.Name}' is missing database asset.", MessageType.Warning);
                    emitted = true;
                }
            }

            if (!emitted)
                EditorGUILayout.HelpBox("All actor archetype catalog entries are valid.", MessageType.Info);
        }

        private static void AddOrUpdateDefaultEntry(ActorArchetypeDatabaseCatalog catalog)
        {
            ActorArchetypeDatabase database = AssetDatabase.LoadAssetAtPath<ActorArchetypeDatabase>(DefaultDatabasePath);
            if (database == null)
            {
                Debug.LogError($"Default ActorArchetypeDatabase not found at '{DefaultDatabasePath}'.");
                return;
            }

            Undo.RecordObject(catalog, "Add Default Actor Archetype Catalog Entry");
            var next = new System.Collections.Generic.List<ActorArchetypeDatabaseCatalog.Entry>(catalog.Entries);
            for (int i = 0; i < next.Count; ++i)
            {
                ActorArchetypeDatabaseCatalog.Entry entry = next[i];
                if (entry != null && entry.Database == database)
                {
                    entry.Database = database;
                    catalog.SetEntries(next);
                    EditorUtility.SetDirty(catalog);
                    return;
                }
            }

            next.Add(new ActorArchetypeDatabaseCatalog.Entry
            {
                Database = database
            });
            catalog.SetEntries(next);
            EditorUtility.SetDirty(catalog);
        }
    }
} // namespace JamUnity.Editor.Client.Catalog
