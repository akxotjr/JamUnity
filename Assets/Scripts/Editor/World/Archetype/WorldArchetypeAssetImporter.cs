using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using JamUnity.Core.Data;
using Newtonsoft.Json;
using JamUnity.Editor.Core;
using JamUnity.Editor.World.Template;
using JamUnity.World.Archetype;
using JamUnity.World.Template;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.Editor.World.Archetype
{
    public static class WorldArchetypeAssetImporter
    {
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Include,
        };

        private sealed class Importer : AssetImporterBase
        {
            private readonly WorldArchetypeDatabase database;
            private readonly WorldTemplateDatabase templateDatabase;

            public Importer(WorldArchetypeDatabase database)
            {
                this.database = database;
                templateDatabase = WorldTemplateAssetImporter.GetSelectedOrDefaultDatabase();
            }

            public override bool TryImport(out string message)
            {
                return TryImportInternal(applyChanges: true, out message);
            }

            public override bool TryValidate(out string message)
            {
                return TryImportInternal(applyChanges: false, out message);
            }

            private bool TryImportInternal(bool applyChanges, out string message)
            {
                message = string.Empty;

                if (database == null)
                {
                    message = "WorldArchetypeDatabase asset is null.";
                    return false;
                }

                string configuredPath = database.WorldArchetypesAssetPath;
                string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
                string inputPath = AssetEditorUtil.ResolveProjectPath(projectRoot, configuredPath);
                if (string.IsNullOrWhiteSpace(inputPath))
                {
                    message = "World archetypes asset path is empty.";
                    return false;
                }

                if (!File.Exists(inputPath))
                {
                    message = $"world_archetypes.json not found: {inputPath}";
                    return false;
                }

                SharedGen.WorldArchetypesRootDto root;
                try
                {
                    root = JsonConvert.DeserializeObject<SharedGen.WorldArchetypesRootDto>(File.ReadAllText(inputPath), JsonSettings);
                }
                catch (Exception ex)
                {
                    message = $"Failed to parse world_archetypes json '{inputPath}': {ex.Message}";
                    return false;
                }

                if (root == null || root.worldArchetypes == null)
                {
                    message = $"world_archetypes.json is empty or invalid: {inputPath}";
                    return false;
                }

                List<string> warnings = new();
                EnsureFolderHierarchy(WorldArchetypeDatabase.WorldArchetypeDataRoot);
                List<WorldArchetypeData> imported = new();
                Dictionary<string, WorldArchetypeData> seenNames = new(StringComparer.Ordinal);

                foreach (KeyValuePair<string, SharedGen.WorldArchetypeDto> pair in root.worldArchetypes)
                {
                    SharedGen.WorldArchetypeDto dto = pair.Value;
                    string archetypeName = pair.Key?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(archetypeName))
                    {
                        warnings.Add("world_archetypes contains an empty map key.");
                        continue;
                    }

                    if (dto == null)
                    {
                        warnings.Add($"[{archetypeName}] value is null.");
                        continue;
                    }

                    if (seenNames.ContainsKey(archetypeName))
                    {
                        warnings.Add($"Duplicate world archetype name '{archetypeName}'.");
                        continue;
                    }

                    WorldArchetypeData asset = LoadOrCreateNamedAsset<WorldArchetypeData>(WorldArchetypeDatabase.WorldArchetypeDataRoot, archetypeName);
                    if (asset == null)
                        continue;

                    ulong expectedArchetypeKey = JamUnity.Core.Util.StableKey.MakeStableKey(archetypeName);
                    if (dto.archetypeKey != 0 && dto.archetypeKey != expectedArchetypeKey)
                    {
                        warnings.Add($"[{archetypeName}] archetype_key mismatch. json={dto.archetypeKey}, expected={expectedArchetypeKey}. Using name-derived key.");
                    }

                    string templateName = dto.templateName?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(templateName))
                    {
                        if (dto.templateKey != 0)
                            warnings.Add($"[{archetypeName}] template_name is empty. Keeping legacy template_key fallback={dto.templateKey}.");
                        else
                            warnings.Add($"[{archetypeName}] template_name is empty.");
                    }
                    else
                    {
                        ulong expectedTemplateKey = JamUnity.Core.Util.StableKey.MakeStableKey(templateName);
                        if (dto.templateKey != 0 && dto.templateKey != expectedTemplateKey)
                            warnings.Add($"[{archetypeName}] template_key mismatch. json={dto.templateKey}, expected={expectedTemplateKey}. Using template_name-derived key.");

                        dto.templateKey = expectedTemplateKey;

                        if (templateDatabase != null && !templateDatabase.TryGetTemplate(templateName, out _))
                            warnings.Add($"[{archetypeName}] template_name '{templateName}' could not be resolved in WorldTemplateDatabase.");
                    }

                    dto.archetypeKey = expectedArchetypeKey;
                    asset.AssetName = archetypeName;
                    asset.FromDto(dto);
                    EditorUtility.SetDirty(asset);

                    seenNames.Add(archetypeName, asset);
                    imported.Add(asset);
                }

                if (applyChanges)
                {
                    database.SetVersion(root.version);
                    database.SetEntries(imported);
                    EditorUtility.SetDirty(database);
                    AssetDatabase.SaveAssets();
                    message = warnings.Count == 0
                        ? $"Imported {imported.Count} world archetypes from {inputPath}."
                        : FormatMessage($"Imported {imported.Count} world archetypes from {inputPath} with warnings.", warnings);
                    return true;
                }

                message = warnings.Count == 0
                    ? $"World archetype database import validation passed: {inputPath}"
                    : FormatMessage("World archetype database import validation completed with warnings.", warnings);
                return warnings.Count == 0;
            }
        }

        [MenuItem("Tools/JamUnity/Import/World Archetype Database")]
        public static void ImportWorldArchetypeDatabaseMenu()
        {
            if (!TryImport(out string message))
                Debug.LogError(message);
        }

        [MenuItem("Tools/JamUnity/Validate/World Archetype Database Import")]
        public static void ValidateWorldArchetypeDatabaseMenu()
        {
            if (TryValidate(out string message))
            {
                Debug.Log(message);
                return;
            }

            Debug.LogError(message);
        }

        public static bool TryImport(out string message)
        {
            WorldArchetypeDatabase database = GetOrCreateSelectedDatabase();
            if (database == null)
            {
                message = "Failed to resolve WorldArchetypeDatabase asset.";
                return false;
            }

            return TryImport(database, out message);
        }

        public static bool TryValidate(out string message)
        {
            WorldArchetypeDatabase database = GetSelectedOrDefaultDatabase();
            if (database == null)
            {
                message = $"WorldArchetypeDatabase asset not found at '{WorldArchetypeDatabase.DatabaseAssetPath}'.";
                return false;
            }

            return TryValidate(database, out message);
        }

        public static bool TryImport(WorldArchetypeDatabase database, out string message)
        {
            return new Importer(database).TryImport(out message);
        }

        public static bool TryValidate(WorldArchetypeDatabase database, out string message)
        {
            return new Importer(database).TryValidate(out message);
        }

        public static WorldArchetypeDatabase GetSelectedOrDefaultDatabase()
        {
            if (Selection.activeObject is WorldArchetypeDatabase selected)
                return selected;

            return AssetDatabase.LoadAssetAtPath<WorldArchetypeDatabase>(WorldArchetypeDatabase.DatabaseAssetPath);
        }

        public static WorldArchetypeDatabase GetOrCreateSelectedDatabase()
        {
            WorldArchetypeDatabase database = GetSelectedOrDefaultDatabase();
            if (database != null)
                return database;

            string directory = System.IO.Path.GetDirectoryName(WorldArchetypeDatabase.DatabaseAssetPath);
            AssetEditorUtil.EnsureFolderHierarchy(directory);
            database = ScriptableObject.CreateInstance<WorldArchetypeDatabase>();
            AssetDatabase.CreateAsset(database, WorldArchetypeDatabase.DatabaseAssetPath);
            AssetDatabase.SaveAssets();
            return database;
        }
    }
} // namespace JamUnity.Editor.World.Archetype
