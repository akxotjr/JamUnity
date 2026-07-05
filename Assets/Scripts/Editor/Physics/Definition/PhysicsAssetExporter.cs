using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;

using JamUnity.Actor.Runtime;
using JamUnity.Core.Data;
using JamUnity.Editor.Core;
using JamUnity.Physics.Definition;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.Editor.Physics.Definition
{
    public static class PhysicsAssetExporter
    {
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        private sealed class Exporter : AssetExporterBase
        {
            public override bool TryExport(out string outputPath, out string errorMessage)
            {
                outputPath = string.Empty;
                errorMessage = string.Empty;

                if (TryResolveDefaultDatabase(out PhysicsAssetDatabase database, out _))
                    return TryExportAsset(database, out outputPath, out errorMessage);

                return TryExportCollected(PhysicsAssetDatabase.DefaultSharedDataPath, out outputPath, out errorMessage);
            }

            public override bool TryValidate(out string errorMessage)
            {
                if (!TryResolveDefaultDatabase(out PhysicsAssetDatabase database, out errorMessage))
                    return false;

                return TryBuildExportDto(database, out _, out errorMessage);
            }
        }

        [MenuItem("Tools/JamUnity/Export/Physics Asset")]
        public static void ExportPhysicsAsset()
        {
            if (!TryExportDefaultAsset(out string outputPath, out string errorMessage))
            {
                Debug.LogError(errorMessage);
                return;
            }

            Debug.Log($"Exported physics asset to {outputPath}");
        }

        [MenuItem("Tools/JamUnity/Validate/Physics Asset")]
        public static void ValidatePhysicsAsset()
        {
            if (!TryValidateDefaultAsset(out string errorMessage))
            {
                Debug.LogError(errorMessage);
                return;
            }

            Debug.Log("Physics asset validation passed.");
        }

        public static bool TryValidateDefaultAsset(out string errorMessage)
        {
            return new Exporter().TryValidate(out errorMessage);
        }

        public static bool TryExportDefaultAsset(out string outputPath, out string errorMessage)
        {
            return new Exporter().TryExport(out outputPath, out errorMessage);
        }

        public static bool TryExportAsset(PhysicsAssetDatabase database, out string outputPath, out string errorMessage)
        {
            outputPath = string.Empty;
            errorMessage = string.Empty;

            if (database == null)
            {
                errorMessage = "Physics asset database is null.";
                return false;
            }

            if (!TryBuildExportDto(database, out SharedGen.PhysicsAssetRootDto root, out errorMessage))
                return false;

            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            outputPath = ResolveOutputPath(projectRoot, database.SharedDataPath);
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                errorMessage = "Physics asset export path is empty.";
                return false;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            File.WriteAllText(outputPath, JsonConvert.SerializeObject(root, JsonSettings));
            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool TryBuildExportForValidation(PhysicsAssetDatabase database, out string errorMessage)
        {
            return TryBuildExportDto(database, out _, out errorMessage);
        }

        public static string GetDefaultOutputPath()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            return ResolveOutputPath(projectRoot, PhysicsAssetDatabase.DefaultSharedDataPath);
        }

        public static bool TryValidateCollected(out string errorMessage)
        {
            if (!TryResolveDefaultDatabase(out PhysicsAssetDatabase database, out errorMessage))
                return false;

            return TryBuildExportDto(database, out _, out errorMessage);
        }

        public static bool TryExportCollected(string configuredPath, out string outputPath, out string errorMessage)
        {
            outputPath = string.Empty;
            errorMessage = string.Empty;

            if (!TryResolveDefaultDatabase(out PhysicsAssetDatabase database, out errorMessage))
                return false;

            if (!TryBuildExportDto(database, out SharedGen.PhysicsAssetRootDto root, out errorMessage))
                return false;

            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string relativeOrAbsolutePath = string.IsNullOrWhiteSpace(configuredPath) ? PhysicsAssetDatabase.DefaultSharedDataPath : configuredPath;
            outputPath = ResolveOutputPath(projectRoot, relativeOrAbsolutePath);
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                errorMessage = "Physics asset export path is empty.";
                return false;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            File.WriteAllText(outputPath, JsonConvert.SerializeObject(root, JsonSettings));
            AssetDatabase.SaveAssets();
            return true;
        }

        public static string ResolveOutputPath(string projectRoot, string configuredPath)
        {
            string trimmed = configuredPath?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmed))
                return string.Empty;

            if (Path.IsPathRooted(trimmed))
                return Path.GetFullPath(trimmed);

            return AssetEditorUtil.ResolveProjectPath(projectRoot, trimmed);
        }

        private static bool TryBuildExportDto(PhysicsAssetDatabase database, out SharedGen.PhysicsAssetRootDto root, out string errorMessage)
        {
            root = new SharedGen.PhysicsAssetRootDto
            {
                version = database != null ? database.Version : 1
            };
            var errors = new List<string>();

            if (database == null)
            {
                errorMessage = "Physics asset database is null.";
                return false;
            }

            database.SortAndClean();

            CollectNamedAssets(database.Materials, root.materials, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.Meshes, root.meshes, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.Shapes, root.shapes, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.DynamicBodies, root.dynBodies, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.CctBodies, root.cctBodies, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.CharacterMoveConfigs, root.charMoveConfigs, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.KinematicDriverConfigs, root.kinematicDriverConfigs, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.ProjectileConfigs, root.projectileConfigs, errors, static asset => asset.ToDto());
            CollectNamedAssets(database.Templates, root.archetypes, errors, static asset => asset.ToDto());
            ValidateArchetypes(database.Templates, root, errors);

            errorMessage = FormatErrors(errors);
            return errors.Count == 0;
        }

        private static bool TryResolveDefaultDatabase(out PhysicsAssetDatabase asset, out string errorMessage)
        {
            asset = Selection.activeObject as PhysicsAssetDatabase;
            if (asset != null)
            {
                errorMessage = string.Empty;
                return true;
            }

            string[] guids = AssetDatabase.FindAssets("t:PhysicsAssetDatabase", new[] { PhysicsAssetDatabase.PhysicsDataRoot });
            if (guids.Length == 0)
            {
                errorMessage = $"No PhysicsAssetDatabase found under '{PhysicsAssetDatabase.PhysicsDataRoot}'.";
                return false;
            }

            if (guids.Length > 1)
            {
                errorMessage = $"Multiple PhysicsAssetDatabase assets found under '{PhysicsAssetDatabase.PhysicsDataRoot}'. Select one explicitly.";
                return false;
            }

            string assetPath = AssetDatabase.GUIDToAssetPath(guids[0]);
            asset = AssetDatabase.LoadAssetAtPath<PhysicsAssetDatabase>(assetPath);
            if (asset == null)
            {
                errorMessage = $"Failed to load PhysicsAssetDatabase at '{assetPath}'.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        private static void CollectNamedAssets<TAsset, TDto>(IReadOnlyList<TAsset> source, Dictionary<string, TDto> output, List<string> errors, Func<TAsset, TDto> toDto)
            where TAsset : UnityEngine.Object, IAssetData
            where TDto : class
        {
            output.Clear();
            if (source == null)
                return;

            for (int i = 0; i < source.Count; ++i)
            {
                TAsset asset = source[i];
                if (asset == null)
                    continue;

                string assetName = NormalizeName(asset.AssetName);
                if (string.IsNullOrWhiteSpace(assetName))
                {
                    errors.Add($"{typeof(TAsset).Name} has empty name.");
                    continue;
                }

                if (output.ContainsKey(assetName))
                {
                    errors.Add($"duplicate {typeof(TAsset).Name} name '{assetName}'.");
                    continue;
                }

                TDto dto = toDto(asset);
                if (dto == null)
                {
                    errors.Add($"[{assetName}] failed to build dto from {typeof(TAsset).Name}.");
                    continue;
                }

                output.Add(assetName, dto);
            }
        }

        private static string NormalizeName(string value)
        {
            return AssetExporterBase.NormalizeName(value);
        }

        private static void ValidateArchetypes(IReadOnlyList<ActorTemplateData> templates, SharedGen.PhysicsAssetRootDto root, List<string> errors)
        {
            for (int i = 0; i < templates.Count; ++i)
            {
                ActorTemplateData template = templates[i];
                if (template == null)
                    continue;

                string templateName = NormalizeName(template.AssetName);
                if (string.IsNullOrWhiteSpace(templateName))
                    continue;

                if (template.BodyType == eBodyType.RigidBody)
                {
                    ValidateShapeRefs(templateName, "rigid shape", template.RigidShapes, root.shapes, errors);
                    if (template.RigidShapes == null || template.RigidShapes.Count == 0)
                        errors.Add($"[template:{templateName}] rigid body requires at least one shape.");

                    ValidateNamedRef(templateName, "dynamic body", template.DynamicBody, root.dynBodies, errors, required: false);
                    switch (template.BehaviorKind)
                    {
                        case eRigidBehaviorKind.KinematicDriver:
                            ValidateNamedRef(templateName, "kinematic behavior config", template.KinematicBehavior, root.kinematicDriverConfigs, errors, required: true);
                            break;
                        case eRigidBehaviorKind.Projectile:
                            ValidateNamedRef(templateName, "projectile behavior config", template.ProjectileBehavior, root.projectileConfigs, errors, required: true);
                            break;
                    }
                }
                else
                {
                    ValidateNamedRef(templateName, "cct", template.CctBody, root.cctBodies, errors, required: true);
                    ValidateShapeRefs(templateName, "hitbox", template.Hitboxes, root.shapes, errors);
                    ValidateNamedRef(templateName, "move config", template.MoveConfig, root.charMoveConfigs, errors, required: true);
                }
            }
        }

        private static void ValidateShapeRefs(string templateName, string label, IReadOnlyList<ShapeData> refs, Dictionary<string, SharedGen.ShapeDto> lookup, List<string> errors)
        {
            if (refs == null)
                return;

            for (int i = 0; i < refs.Count; ++i)
            {
                ShapeData shape = refs[i];
                if (shape == null)
                {
                    errors.Add($"[template:{templateName}] {label} ref is null.");
                    continue;
                }

                string shapeName = NormalizeName(shape.AssetName);
                if (string.IsNullOrWhiteSpace(shapeName) || !lookup.ContainsKey(shapeName))
                    errors.Add($"[template:{templateName}] unknown {label} '{shapeName}'.");
            }
        }

        private static void ValidateNamedRef<TAsset, TDto>(string templateName, string label, TAsset asset, Dictionary<string, TDto> lookup, List<string> errors, bool required)
            where TAsset : UnityEngine.Object, IAssetData
            where TDto : class
        {
            string name = NormalizeName(asset != null ? asset.AssetName : string.Empty);
            if (string.IsNullOrWhiteSpace(name))
            {
                if (required)
                    errors.Add($"[template:{templateName}] unknown {label} '{name}'.");
                return;
            }

            if (!lookup.ContainsKey(name))
                errors.Add($"[template:{templateName}] unknown {label} '{name}'.");
        }

        private static string FormatErrors(List<string> errors)
        {
            if (errors.Count == 0)
                return string.Empty;

            return "Physics asset export failed.\n- " + string.Join("\n- ", errors);
        }
    }
} // namespace JamUnity.Editor.Physics.Definition

