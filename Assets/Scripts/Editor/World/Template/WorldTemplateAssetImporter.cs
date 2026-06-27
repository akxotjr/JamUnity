using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using JamUnity.Core.Data;
using Newtonsoft.Json;
using JamUnity.Editor.Core;
using JamUnity.World.Template;

namespace JamUnity.Editor.World.Template
{
    public static class WorldTemplateAssetImporter
    {
        private const string DefaultDatabaseAssetPath = "Assets/Data/WorldTemplates/WorldTemplateDatabase.asset";
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Include,
        };

        private sealed class Importer : AssetImporterBase
        {
            private readonly WorldTemplateDatabase database;

            public Importer(WorldTemplateDatabase database)
            {
                this.database = database;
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
                    message = "WorldTemplateDatabase asset is null.";
                    return false;
                }

                string inputPath = database.WorldTemplateAssetPath;
                if (string.IsNullOrWhiteSpace(inputPath))
                {
                    message = "World template asset path is empty.";
                    return false;
                }

                if (!File.Exists(inputPath))
                {
                    message = $"world_templates.json not found: {inputPath}";
                    return false;
                }

                WorldTemplateAssetDto root;
                try
                {
                    root = JsonConvert.DeserializeObject<WorldTemplateAssetDto>(File.ReadAllText(inputPath), JsonSettings);
                }
                catch (Exception ex)
                {
                    message = $"Failed to parse world_templates json '{inputPath}': {ex.Message}";
                    return false;
                }

                if (root == null || root.worldTemplates == null)
                {
                    message = $"world_templates.json is empty or invalid: {inputPath}";
                    return false;
                }

                List<string> warnings = new();
                EnsureFolderHierarchy(WorldTemplateDatabase.WorldTemplateDataRoot);
                Dictionary<string, WorldTemplateData> imported = new(StringComparer.Ordinal);

                UpsertNamedAssets(
                    root.worldTemplates,
                    imported,
                    name => LoadOrCreateNamedAsset<WorldTemplateData>(WorldTemplateDatabase.WorldTemplateDataRoot, name),
                    (asset, name, dto) =>
                    {
                        asset.AssetName = name;
                        WorldTemplateDto normalized = dto ?? new WorldTemplateDto();
                        ulong expectedTemplateKey = JamUnity.Core.Util.StableKey.MakeStableKey(name);
                        if (normalized.templateKey != 0 && normalized.templateKey != expectedTemplateKey)
                        {
                            warnings.Add($"[{name}] template_key mismatch. json={normalized.templateKey}, expected={expectedTemplateKey}. Using name-derived key.");
                        }

                        normalized.templateKey = expectedTemplateKey;
                        asset.FromDto(normalized);
                    });

                if (applyChanges)
                {
                    database.SetVersion(root.version);
                    database.SetEntries(imported.Values);
                    EditorUtility.SetDirty(database);
                    AssetDatabase.SaveAssets();
                    message = warnings.Count == 0
                        ? $"Imported {imported.Count} world templates from {inputPath}."
                        : FormatMessage($"Imported {imported.Count} world templates from {inputPath} with warnings.", warnings);
                    return true;
                }

                message = warnings.Count == 0
                    ? $"World template database import validation passed: {inputPath}"
                    : FormatMessage("World template database import validation completed with warnings.", warnings);
                return warnings.Count == 0;
            }
        }

        [MenuItem("Tools/JamUnity/Import/World Template Database")]
        public static void ImportWorldTemplateDatabaseMenu()
        {
            if (!TryImport(out string message))
                Debug.LogError(message);
        }

        [MenuItem("Tools/JamUnity/Validate/World Template Database Import")]
        public static void ValidateWorldTemplateDatabaseMenu()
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
            WorldTemplateDatabase database = GetOrCreateSelectedDatabase();
            if (database == null)
            {
                message = "Failed to resolve WorldTemplateDatabase asset.";
                return false;
            }

            return TryImport(database, out message);
        }

        public static bool TryValidate(out string message)
        {
            WorldTemplateDatabase database = GetSelectedOrDefaultDatabase();
            if (database == null)
            {
                message = $"WorldTemplateDatabase asset not found at '{DefaultDatabaseAssetPath}'.";
                return false;
            }

            return TryValidate(database, out message);
        }

        public static bool TryImport(WorldTemplateDatabase database, out string message)
        {
            return new Importer(database).TryImport(out message);
        }

        public static bool TryValidate(WorldTemplateDatabase database, out string message)
        {
            return new Importer(database).TryValidate(out message);
        }

        public static WorldTemplateDatabase GetSelectedOrDefaultDatabase()
        {
            if (Selection.activeObject is WorldTemplateDatabase selected)
                return selected;

            return AssetDatabase.LoadAssetAtPath<WorldTemplateDatabase>(DefaultDatabaseAssetPath);
        }

        public static WorldTemplateDatabase GetOrCreateSelectedDatabase()
        {
            WorldTemplateDatabase database = GetSelectedOrDefaultDatabase();
            if (database != null)
                return database;

            AssetEditorUtil.EnsureFolderHierarchy("Assets/Data/WorldTemplates");
            database = ScriptableObject.CreateInstance<WorldTemplateDatabase>();
            AssetDatabase.CreateAsset(database, DefaultDatabaseAssetPath);
            AssetDatabase.SaveAssets();
            return database;
        }
    }
} // namespace JamUnity.Editor.World.Template
