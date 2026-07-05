using UnityEditor;
using UnityEngine;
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
    public static class WorldArchetypeAssetExporter
    {
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };
        private static WorldTemplateDatabase ResolveTemplateDatabase() => WorldTemplateAssetImporter.GetSelectedOrDefaultDatabase();

        private sealed class Exporter : AssetExporterBase
        {
            private readonly WorldArchetypeDatabase database;

            public Exporter(WorldArchetypeDatabase database)
            {
                this.database = database;
            }

            public override bool TryExport(out string outputPath, out string errorMessage)
            {
                return TryExportInternal(writeFile: true, out outputPath, out errorMessage);
            }

            public override bool TryValidate(out string errorMessage)
            {
                return TryExportInternal(writeFile: false, out _, out errorMessage);
            }

            private bool TryExportInternal(bool writeFile, out string outputPath, out string errorMessage)
            {
                outputPath = string.Empty;
                errorMessage = string.Empty;

                if (database == null)
                {
                    errorMessage = "WorldArchetypeDatabase asset is null.";
                    return false;
                }

                string configuredPath = database.WorldArchetypesAssetPath;
                if (string.IsNullOrWhiteSpace(configuredPath))
                {
                    errorMessage = "World archetypes asset path is empty.";
                    return false;
                }

                database.SortAndClean();

                SharedGen.WorldArchetypesRootDto root = new()
                {
                    version = database.Version,
                    worldArchetypes = new Dictionary<string, SharedGen.WorldArchetypeDto>()
                };
                List<string> errors = new();
                List<string> keyMismatches = new();
                WorldTemplateDatabase templateDatabase = ResolveTemplateDatabase();

                IReadOnlyList<WorldArchetypeData> entries = database.Entries;
                for (int i = 0; i < entries.Count; ++i)
                {
                    WorldArchetypeData asset = entries[i];
                    if (asset == null)
                        continue;

                    string assetName = NormalizeName(asset.AssetName);
                    if (string.IsNullOrWhiteSpace(assetName))
                    {
                        errors.Add("WorldArchetypeData has empty name.");
                        continue;
                    }

                    SharedGen.WorldArchetypeDto dto = asset.ToDto();
                    if (dto == null)
                    {
                        errors.Add($"[{assetName}] failed to build world archetype dto.");
                        continue;
                    }

                    ulong expectedArchetypeKey = JamUnity.Core.Util.StableKey.MakeStableKey(assetName);
                    if (dto.archetypeKey != expectedArchetypeKey)
                        keyMismatches.Add($"[{assetName}] archetype_key json={dto.archetypeKey}, expected={expectedArchetypeKey}");

                    if (string.IsNullOrWhiteSpace(dto.templateName))
                        errors.Add($"[{assetName}] template_name is empty.");
                    else
                    {
                        ulong expectedTemplateKey = JamUnity.Core.Util.StableKey.MakeStableKey(dto.templateName);
                        if (dto.templateKey != expectedTemplateKey)
                            keyMismatches.Add($"[{assetName}] template_key json={dto.templateKey}, expected={expectedTemplateKey}");

                        dto.templateKey = expectedTemplateKey;

                        if (templateDatabase != null && !templateDatabase.TryGetTemplate(dto.templateName, out _))
                            errors.Add($"[{assetName}] template_name '{dto.templateName}' is not present in WorldTemplateDatabase.");
                    }

                    if (string.IsNullOrWhiteSpace(dto.presentationName))
                        errors.Add($"[{assetName}] presentation_name is empty.");

                    dto.archetypeKey = expectedArchetypeKey;
                    root.worldArchetypes[assetName] = dto;
                }

                if (keyMismatches.Count > 0)
                {
                    if (writeFile)
                    {
                        if (!ConfirmKeyRewrite("World Archetype Export", keyMismatches))
                        {
                            errorMessage = "World archetype export cancelled by user.";
                            return false;
                        }
                    }
                    else
                    {
                        errors.AddRange(keyMismatches);
                    }
                }

                if (errors.Count > 0)
                {
                    errorMessage = FormatMessage("World archetype export failed.", errors);
                    return false;
                }

                string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
                outputPath = ResolveOutputPath(projectRoot, configuredPath);
                if (string.IsNullOrWhiteSpace(outputPath))
                {
                    errorMessage = "World archetype export path is empty.";
                    return false;
                }

                if (!writeFile)
                    return true;

                Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
                File.WriteAllText(outputPath, JsonConvert.SerializeObject(root, JsonSettings));
                EditorUtility.SetDirty(database);
                AssetDatabase.SaveAssets();
                return true;
            }
        }

        [MenuItem("Tools/JamUnity/Export/World Archetype Database")]
        public static void ExportWorldArchetypeDatabaseMenu()
        {
            if (!TryExport(out string outputPath, out string errorMessage))
                Debug.LogError(errorMessage);
            else
                Debug.Log($"Exported world archetypes to {outputPath}");
        }

        public static bool TryExport(out string outputPath, out string errorMessage)
        {
            WorldArchetypeDatabase database = WorldArchetypeAssetImporter.GetSelectedOrDefaultDatabase();
            if (database == null)
            {
                outputPath = string.Empty;
                errorMessage = "WorldArchetypeDatabase asset is not assigned.";
                return false;
            }

            return TryExport(database, out outputPath, out errorMessage);
        }

        public static bool TryValidate(WorldArchetypeDatabase database, out string errorMessage)
        {
            return new Exporter(database).TryValidate(out errorMessage);
        }

        public static bool TryExport(WorldArchetypeDatabase database, out string outputPath, out string errorMessage)
        {
            return new Exporter(database).TryExport(out outputPath, out errorMessage);
        }

        private static bool ConfirmKeyRewrite(string title, List<string> mismatches)
        {
            int previewCount = Mathf.Min(5, mismatches.Count);
            List<string> preview = mismatches.GetRange(0, previewCount);
            string message =
                $"{mismatches.Count} key mismatch(es) were detected.\n\n" +
                "Export will rewrite keys using the current asset names.\n\n" +
                string.Join("\n", preview);

            if (mismatches.Count > previewCount)
                message += $"\n... and {mismatches.Count - previewCount} more";

            return EditorUtility.DisplayDialog(title, message, "Rewrite And Export", "Cancel");
        }
    }
} // namespace JamUnity.Editor.World.Archetype
