using System.Collections.Generic;
using System.IO;
using JamUnity.Core.Data;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using JamUnity.Editor.Core;
using JamUnity.World.Template;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.Editor.World.Template
{
    public static class WorldTemplateAssetExporter
    {
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        private sealed class Exporter : AssetExporterBase
        {
            private readonly WorldTemplateDatabase database;

            public Exporter(WorldTemplateDatabase database)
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
                    errorMessage = "WorldTemplateDatabase asset is null.";
                    return false;
                }

                string configuredPath = database.WorldTemplateAssetPath;
                if (string.IsNullOrWhiteSpace(configuredPath))
                {
                    errorMessage = "World template asset path is empty.";
                    return false;
                }

                database.SortAndClean();

                SharedGen.WorldTemplatesRootDto root = new()
                {
                    version = database.Version
                };
                List<string> errors = new();
                List<string> keyMismatches = new();
                CollectNamedAssets(database.Entries, root.worldTemplates = new Dictionary<string, SharedGen.WorldTemplateDto>(System.StringComparer.Ordinal), errors);

                foreach (KeyValuePair<string, SharedGen.WorldTemplateDto> pair in root.worldTemplates)
                {
                    if (pair.Value == null)
                        continue;

                    ulong expectedTemplateKey = JamUnity.Core.Util.StableKey.MakeStableKey(pair.Key);
                    if (pair.Value.templateKey != expectedTemplateKey)
                        keyMismatches.Add($"[{pair.Key}] template_key json={pair.Value.templateKey}, expected={expectedTemplateKey}");

                    pair.Value.templateKey = expectedTemplateKey;
                }

                if (keyMismatches.Count > 0)
                {
                    if (writeFile)
                    {
                        if (!ConfirmKeyRewrite("World Template Export", keyMismatches, "template_key"))
                        {
                            errorMessage = "World template export cancelled by user.";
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
                    errorMessage = FormatMessage("World template export failed.", errors);
                    return false;
                }

                string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
                outputPath = ResolveOutputPath(projectRoot, configuredPath);
                if (string.IsNullOrWhiteSpace(outputPath))
                {
                    errorMessage = "World template export path is empty.";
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

        [MenuItem("Tools/JamUnity/Export/World Template Database")]
        public static void ExportWorldTemplateDatabaseMenu()
        {
            if (!TryExport(out string outputPath, out string errorMessage))
                Debug.LogError(errorMessage);
            else
                Debug.Log($"Exported world templates to {outputPath}");
        }

        public static bool TryExport(out string outputPath, out string errorMessage)
        {
            WorldTemplateDatabase database = WorldTemplateAssetImporter.GetSelectedOrDefaultDatabase();
            if (database == null)
            {
                outputPath = string.Empty;
                errorMessage = "WorldTemplateDatabase asset is not assigned.";
                return false;
            }

            return TryExport(database, out outputPath, out errorMessage);
        }

        public static bool TryValidate(WorldTemplateDatabase database, out string errorMessage)
        {
            return new Exporter(database).TryValidate(out errorMessage);
        }

        public static bool TryExport(WorldTemplateDatabase database, out string outputPath, out string errorMessage)
        {
            return new Exporter(database).TryExport(out outputPath, out errorMessage);
        }

        private static bool ConfirmKeyRewrite(string title, List<string> mismatches, string keyLabel)
        {
            int previewCount = Mathf.Min(5, mismatches.Count);
            List<string> preview = mismatches.GetRange(0, previewCount);
            string message =
                $"{mismatches.Count} {keyLabel} mismatch(s) were detected.\n\n" +
                "Export will rewrite keys using the current asset names.\n\n" +
                string.Join("\n", preview);

            if (mismatches.Count > previewCount)
                message += $"\n... and {mismatches.Count - previewCount} more";

            return EditorUtility.DisplayDialog(title, message, "Rewrite And Export", "Cancel");
        }
    }
} // namespace JamUnity.Editor.World.Template
