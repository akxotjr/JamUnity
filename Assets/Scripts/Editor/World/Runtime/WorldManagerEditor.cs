using System.Collections.Generic;
using JamUnity.Client.Catalog;
using UnityEditor;
using UnityEngine;
using JamUnity.World.Archetype;
using JamUnity.World.Runtime;
using JamUnity.World.Template;
using JamUnity.World.Presentation;

namespace JamUnity.Editor.World.Runtime
{
    [CustomEditor(typeof(WorldManager))]
    public sealed class WorldManagerEditor : UnityEditor.Editor
    {
        private SerializedProperty worldPresentationRootProp;
        private SerializedProperty sharedDataCatalogAssetPathProp;
        private SerializedProperty worldTemplateDatabaseProp;
        private SerializedProperty worldArchetypeDatabaseProp;
        private SerializedProperty worldPresentationDatabaseProp;
        private SerializedProperty actorArchetypeDatabaseCatalogProp;
        private SerializedProperty physicsAssetDatabaseCatalogProp;
        private SerializedProperty activeWorldRootProp;
        private SerializedProperty activePresentationNameProp;
        private SerializedProperty activeMainLocalWorldIdProp;
        private SerializedProperty activeMainWorldArchetypeKeyProp;

        private void OnEnable()
        {
            worldPresentationRootProp           = serializedObject.FindProperty("worldPresentationRoot");
            sharedDataCatalogAssetPathProp      = serializedObject.FindProperty("sharedDataCatalogAssetPath");
            worldTemplateDatabaseProp           = serializedObject.FindProperty("worldTemplateDatabase");
            worldArchetypeDatabaseProp          = serializedObject.FindProperty("worldArchetypeDatabase");
            worldPresentationDatabaseProp       = serializedObject.FindProperty("worldPresentationDatabase");
            actorArchetypeDatabaseCatalogProp   = serializedObject.FindProperty("actorArchetypeDatabaseCatalog");
            physicsAssetDatabaseCatalogProp     = serializedObject.FindProperty("physicsAssetDatabaseCatalog");
            activeWorldRootProp                 = serializedObject.FindProperty("activeWorldRoot");
            activePresentationNameProp          = serializedObject.FindProperty("activePresentationName");
            activeMainLocalWorldIdProp          = serializedObject.FindProperty("activeMainLocalWorldId");
            activeMainWorldArchetypeKeyProp     = serializedObject.FindProperty("activeMainWorldArchetypeKey");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "WorldManager owns client-side world presentation lifecycle. " +
                "shared presentation_name means the client-side world presentation binding name, " +
                "WorldArchetypeDatabase resolves archetype_key to presentation_name and world-local content names, " +
                "WorldPresentationDatabase resolves presentation_name to the local world prefab, and the database catalogs resolve actor/physics set names after instantiation.",
                MessageType.Info);

            DrawConfiguration();
            DrawRuntimeState();

            WorldManager worldManager = (WorldManager)target;
            DrawWarnings(worldManager);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawConfiguration()
        {
            EditorGUILayout.LabelField("Configuration", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(worldPresentationRootProp, new GUIContent("World Presentation Root"));
            EditorGUILayout.PropertyField(sharedDataCatalogAssetPathProp, new GUIContent("Shared Data Catalog Path"));
            WorldManager worldManager = (WorldManager)target;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("World Template Database", worldManager.WorldTemplateDatabase, typeof(WorldTemplateDatabase), false);
                EditorGUILayout.ObjectField("World Archetype Database", worldManager.WorldArchetypeDatabase, typeof(WorldArchetypeDatabase), false);
                EditorGUILayout.ObjectField("World Presentation Database", worldManager.WorldPresentationDatabase, typeof(WorldPresentationDatabase), false);
                EditorGUILayout.ObjectField("Actor Archetype DB Catalog", worldManager.ActorArchetypeDatabaseCatalog, typeof(ActorArchetypeDatabaseCatalog), false);
                EditorGUILayout.ObjectField("Physics Asset DB Catalog", worldManager.PhysicsAssetDatabaseCatalog, typeof(PhysicsAssetDatabaseCatalog), false);
            }
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField("Resolved Shared Catalog Path", worldManager.ResolvedSharedDataCatalogAssetPath);
                EditorGUILayout.TextField("Resolved World Template Path", worldManager.ResolvedWorldTemplateAssetPath);
                EditorGUILayout.TextField("Resolved World Archetype Path", worldManager.ResolvedWorldArchetypesAssetPath);
                EditorGUILayout.TextField("Default Runtime Asset Root", JamUnity.Core.Util.Path.RuntimeAssetRoot);
            }
            EditorGUILayout.Space();
        }

        private void DrawRuntimeState()
        {
            EditorGUILayout.LabelField("Runtime State", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(activeWorldRootProp);
                EditorGUILayout.PropertyField(activePresentationNameProp);
                EditorGUILayout.PropertyField(activeMainLocalWorldIdProp);
                EditorGUILayout.PropertyField(activeMainWorldArchetypeKeyProp);
            }

            EditorGUILayout.Space();
        }

        private static void DrawWarnings(WorldManager worldManager)
        {
            if (string.IsNullOrWhiteSpace(worldManager.SharedDataCatalogAssetPath))
            {
                EditorGUILayout.HelpBox("WorldManager.SharedDataCatalogAssetPath is empty. Native client-world boot cannot load shared_data_catalog.json without a source path.", MessageType.Warning);
            }

            if (worldManager.WorldTemplateDatabase == null)
            {
                EditorGUILayout.HelpBox("World Template Database is not assigned. WorldManager cannot resolve shared worlds without a database asset.", MessageType.Warning);
            }
            else if (string.IsNullOrWhiteSpace(worldManager.WorldTemplateAssetPath))
            {
                EditorGUILayout.HelpBox("WorldTemplateDatabase.WorldTemplateAssetPath is empty. world_templates.json sync cannot run without a source path.", MessageType.Warning);
            }

            if (worldManager.WorldArchetypeDatabase == null)
            {
                EditorGUILayout.HelpBox("World Archetype Database is not assigned. WorldManager cannot resolve world assembly metadata without a database asset.", MessageType.Warning);
            }
            else if (string.IsNullOrWhiteSpace(worldManager.WorldArchetypesAssetPath))
            {
                EditorGUILayout.HelpBox("WorldArchetypeDatabase.WorldArchetypesAssetPath is empty. world_archetypes.json sync cannot run without a source path.", MessageType.Warning);
            }

            if (worldManager.WorldPresentationDatabase == null)
            {
                EditorGUILayout.HelpBox("World Presentation Database is not assigned. presentation_name cannot resolve to a client presentation asset without a database asset.", MessageType.Warning);
            }

            bool usesActorArchetypeSetName = false;
            bool usesPhysicsAssetName = false;
            bool usesActorLevelName = false;

            IReadOnlyList<WorldTemplateData> worlds = worldManager.SharedWorlds;
            if (worlds == null || worlds.Count == 0)
            {
                EditorGUILayout.HelpBox("No shared world rows are loaded. Open the world template database asset and import world_templates.json, or assign a populated database.", MessageType.Warning);
            }

            IReadOnlyList<WorldArchetypeData> worldArchetypes = worldManager.SharedWorldArchetypes;
            if (worldArchetypes == null || worldArchetypes.Count == 0)
            {
                EditorGUILayout.HelpBox("No shared world archetype rows are loaded. Open the world archetype database asset and import world_archetypes.json, or assign a populated database.", MessageType.Warning);
            }
            else
            {
                for (int i = 0; i < worldArchetypes.Count; ++i)
                {
                    WorldArchetypeData archetype = worldArchetypes[i];
                    if (archetype == null)
                        continue;

                    if (string.IsNullOrWhiteSpace(archetype.AssetName))
                        EditorGUILayout.HelpBox($"Shared world archetype row #{i} is missing name.", MessageType.Warning);

                    if (string.IsNullOrWhiteSpace(archetype.TemplateName))
                        EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' is missing template_name.", MessageType.Warning);
                    else if (worldManager.WorldTemplateDatabase != null
                        && !worldManager.WorldTemplateDatabase.TryGetTemplate(archetype.TemplateName, out _))
                    {
                        EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' references unknown template_name '{archetype.TemplateName}'.", MessageType.Warning);
                    }

                    if (string.IsNullOrWhiteSpace(archetype.PresentationName))
                        EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' is missing presentation_name.", MessageType.Warning);
                    else if (worldManager.WorldPresentationDatabase != null)
                    {
                        bool hasBinding = worldManager.WorldPresentationDatabase.TryGetPresentationBinding(archetype.PresentationName, out WorldPresentationDatabase.PresentationBinding binding);
                        if (!hasBinding || binding == null)
                        {
                            EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' references unknown presentation_name '{archetype.PresentationName}'.", MessageType.Warning);
                        }
                        else if (binding.WorldRootPrefab == null)
                        {
                            EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' presentation_name '{archetype.PresentationName}' resolves to an empty world prefab binding.", MessageType.Warning);
                        }
                    }

                    usesActorArchetypeSetName |= !string.IsNullOrWhiteSpace(archetype.ActorArchetypesName);
                    usesPhysicsAssetName |= !string.IsNullOrWhiteSpace(archetype.PhysicsAssetName);
                    usesActorLevelName |= !string.IsNullOrWhiteSpace(archetype.ActorLevelName);

                    if (!string.IsNullOrWhiteSpace(archetype.ActorArchetypesName)
                        && worldManager.ActorArchetypeDatabaseCatalog != null
                        && !worldManager.ActorArchetypeDatabaseCatalog.TryGetDatabase(archetype.ActorArchetypesName, out _))
                    {
                        EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' references unknown actor_archetypes_name '{archetype.ActorArchetypesName}'.", MessageType.Warning);
                    }

                    if (!string.IsNullOrWhiteSpace(archetype.PhysicsAssetName)
                        && worldManager.PhysicsAssetDatabaseCatalog != null
                        && !worldManager.PhysicsAssetDatabaseCatalog.TryGetDatabase(archetype.PhysicsAssetName, out _))
                    {
                        EditorGUILayout.HelpBox($"World archetype '{archetype.AssetName}' references unknown physics_asset_name '{archetype.PhysicsAssetName}'.", MessageType.Warning);
                    }
                }
            }

            if (worlds != null && worlds.Count != 0)
            {
                for (int i = 0; i < worlds.Count; ++i)
                {
                    WorldTemplateData world = worlds[i];
                    if (world == null)
                        continue;

                    if (string.IsNullOrWhiteSpace(world.AssetName))
                        EditorGUILayout.HelpBox($"Shared world row #{i} is missing name.", MessageType.Warning);

                    if (world.Kind != eWorldKind.Physical)
                        continue;
                }
            }

            if (usesActorArchetypeSetName && worldManager.ActorArchetypeDatabaseCatalog == null)
                EditorGUILayout.HelpBox("One or more world archetypes use actor_archetypes_name, but ActorArchetypeDatabaseCatalog is not assigned.", MessageType.Warning);

            if (usesPhysicsAssetName && worldManager.PhysicsAssetDatabaseCatalog == null)
                EditorGUILayout.HelpBox("One or more world archetypes use physics_asset_name, but PhysicsAssetDatabaseCatalog is not assigned.", MessageType.Warning);

            if (usesActorLevelName)
                EditorGUILayout.HelpBox("One or more world archetypes use actor_level_name. Unity preserves this Native world-content key, but does not resolve it into a local presentation database.", MessageType.Info);
        }
    }
} // namespace JamUnity.Editor.World.Runtime
