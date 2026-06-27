using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using JamUnity.Actor.Archetype;
using JamUnity.Actor.Runtime;
using JamUnity.Editor.Core;
using JamUnity.Editor.Physics.Definition;
using JamUnity.Physics.Definition;

namespace JamUnity.Editor.Actor.Archetype
{
    public static class ActorArchetypeImporter
    {
        private sealed class Importer : AssetImporterBase
        {
            public override bool TryImport(out string message)
            {
                if (!TryLoadRoot(out ActorArchetypeAssetDto root, out string inputPath, out List<string> errors))
                {
                    message = FormatMessage("Failed to import actor archetypes.", errors);
                    return false;
                }

                List<string> warnings = new();
                EnsureFolderHierarchy(ArchetypeFolder);

                foreach (KeyValuePair<string, ActorArchetypeDto> pair in root.archetypes)
                {
                    ActorArchetypeDto dto = pair.Value;
                    string archetypeName = pair.Key?.Trim() ?? string.Empty;
                    if (!ValidateEntry(archetypeName, dto, warnings))
                        continue;

                    ActorTemplateData template = ResolvePhysicsTemplate(archetypeName, dto, warnings);

                    ActorArchetypeData asset = LoadOrCreateNamedAsset<ActorArchetypeData>(ArchetypeFolder, archetypeName);
                    asset.AssetName = archetypeName;
                    asset.FromDto(dto);
                    EditorUtility.SetDirty(asset);

                    ApplyPhysicsTemplateToPrefab(archetypeName, dto, asset.ActorPrefab, template, warnings);
                }

                AssetDatabase.SaveAssets();
                message = warnings.Count == 0
                    ? $"Imported {root.archetypes.Count} actor archetypes from {inputPath}."
                    : FormatMessage($"Imported {root.archetypes.Count} actor archetypes from {inputPath} with warnings.", warnings);
                return true;
            }

            public override bool TryValidate(out string message)
            {
                if (!TryLoadRoot(out ActorArchetypeAssetDto root, out string inputPath, out List<string> errors))
                {
                    message = FormatMessage("Actor archetype import validation failed.", errors);
                    return false;
                }

                List<string> warnings = new();
                foreach (KeyValuePair<string, ActorArchetypeDto> pair in root.archetypes)
                {
                    ActorArchetypeDto dto = pair.Value;
                    string archetypeName = pair.Key?.Trim() ?? string.Empty;
                    if (!ValidateEntry(archetypeName, dto, warnings))
                        continue;

                    ActorTemplateData template = ResolvePhysicsTemplate(archetypeName, dto, warnings);
                    ActorArchetypeData asset = LoadExistingArchetypeAsset(archetypeName);
                    ValidatePrefabPhysicsOwner(archetypeName, dto, asset != null ? asset.ActorPrefab : null, template, warnings);
                }

                if (warnings.Count == 0)
                {
                    message = $"Actor archetype import validation passed: {inputPath}";
                    return true;
                }

                message = FormatMessage("Actor archetype import validation completed with warnings.", warnings);
                return false;
            }
        }

    private const string ArchetypeFolder = "Assets/Data/ActorArchetypes";
    private const string ImportRelativePath = "../Jam-dev/TestApp/Contents/actor_archetypes.json";
    private const string DefaultPhysicsDatabasePath = "Assets/Data/Physics/PhysicsAssetDatabase.asset";

    [MenuItem("Tools/JamUnity/Import/Actor Archetypes")]
    public static void ImportActorArchetypesMenu()
    {
        if (!TryImportActorArchetypes(out string message))
            Debug.LogError(message);
    }

    [MenuItem("Tools/JamUnity/Validate/Actor Archetypes Import")]
    public static void ValidateActorArchetypesImportMenu()
    {
        if (TryValidateActorArchetypesImport(out string message))
        {
            Debug.Log(message);
            return;
        }

        Debug.LogError(message);
    }

    public static bool TryImportActorArchetypes(out string message)
    {
        return new Importer().TryImport(out message);
    }

    public static bool TryValidateActorArchetypesImport(out string message)
    {
        return new Importer().TryValidate(out message);
    }

    private static bool TryLoadRoot(out ActorArchetypeAssetDto root, out string inputPath, out List<string> errors)
    {
        root = null;
        errors = new List<string>();
        inputPath = GetDefaultInputPath();

        if (!File.Exists(inputPath))
        {
            errors.Add($"actor_archetypes.json not found: {inputPath}");
            return false;
        }

        try
        {
            root = JsonConvert.DeserializeObject<ActorArchetypeAssetDto>(File.ReadAllText(inputPath));
        }
        catch (Exception ex)
        {
            errors.Add($"Failed to parse actor archetypes json '{inputPath}': {ex.Message}");
            return false;
        }

        if (root == null || root.archetypes == null)
        {
            errors.Add($"actor_archetypes.json is empty or invalid: {inputPath}");
            return false;
        }

        return true;
    }

    private static string GetDefaultInputPath()
    {
        string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
        return Path.GetFullPath(Path.Combine(projectRoot, ImportRelativePath));
    }

    private static bool ValidateEntry(string archetypeName, ActorArchetypeDto dto, List<string> warnings)
    {
        if (dto == null)
        {
            warnings.Add($"Entry '{archetypeName}' is null.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(archetypeName))
        {
            warnings.Add("Actor archetypes contains an empty map key.");
            return false;
        }

        if (dto.archetypeKey == 0)
        {
            warnings.Add($"[{archetypeName}] archetype_key is invalid.");
            return false;
        }

        if (!string.IsNullOrWhiteSpace(dto.physicsPrefab) && dto.physicsPrefabKey == 0)
            warnings.Add($"[{archetypeName}] physics_prefab is set but physics_prefab_key is 0.");

        if (string.IsNullOrWhiteSpace(dto.physicsPrefab) && dto.physicsPrefabKey != 0)
            warnings.Add($"[{archetypeName}] physics_prefab_key is set but physics_prefab is empty.");

        return true;
    }

    private static ActorTemplateData ResolvePhysicsTemplate(string archetypeName, ActorArchetypeDto dto, List<string> warnings)
    {
        string templateName = dto.physicsPrefab?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(templateName))
            return null;

        ActorTemplateData template = ResolvePhysicsTemplateByName(templateName);
        if (template == null)
        {
            warnings.Add($"[{archetypeName}] physics template '{templateName}' could not be resolved.");
            return null;
        }

        if (dto.physicsPrefabKey != 0 && template.AssetKey != dto.physicsPrefabKey)
            warnings.Add($"[{archetypeName}] physics template key mismatch. json={dto.physicsPrefabKey}, resolved={template.AssetKey}.");

        return template;
    }

    private static ActorTemplateData ResolvePhysicsTemplateByName(string templateName)
    {
        PhysicsAssetDatabase physicsDatabase = AssetDatabase.LoadAssetAtPath<PhysicsAssetDatabase>(DefaultPhysicsDatabasePath);
        if (physicsDatabase != null)
        {
            for (int i = 0; i < physicsDatabase.Templates.Count; ++i)
            {
                ActorTemplateData template = physicsDatabase.Templates[i];
                if (template != null && string.Equals(template.AssetName?.Trim(), templateName, StringComparison.Ordinal))
                    return template;
            }
        }

        string[] templateGuids = AssetDatabase.FindAssets($"{templateName} t:ActorTemplateData", new[] { "Assets/Data/Physics/Templates" });
        for (int i = 0; i < templateGuids.Length; ++i)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(templateGuids[i]);
            ActorTemplateData template = AssetDatabase.LoadAssetAtPath<ActorTemplateData>(assetPath);
            if (template != null && string.Equals(template.AssetName?.Trim(), templateName, StringComparison.Ordinal))
                return template;
        }

        return null;
    }

    private static void ValidatePrefabPhysicsOwner(string archetypeName, ActorArchetypeDto dto, GameObject actorPrefab, ActorTemplateData template, List<string> warnings)
    {
        bool requiresPhysical = !string.IsNullOrWhiteSpace(dto.physicsPrefab) || dto.physicsPrefabKey != 0;
        if (!requiresPhysical)
            return;

        if (actorPrefab == null)
        {
            warnings.Add($"[{archetypeName}] archetype asset has no ActorRoot binding, so physics template ownership could not be validated.");
            return;
        }

        ActorPhysicalMarker physicalMarker = actorPrefab.GetComponentInChildren<ActorPhysicalMarker>(true);
        if (physicalMarker == null)
        {
            warnings.Add($"[{archetypeName}] ActorRoot is missing ActorPhysicalMarker.");
            return;
        }

        PhysicsPrefabAuthoring physicsAuthoring = physicalMarker.GetComponent<PhysicsPrefabAuthoring>();
        if (physicsAuthoring == null)
        {
            warnings.Add($"[{archetypeName}] Physical part is missing PhysicsPrefabAuthoring.");
            return;
        }

        if (template == null)
            warnings.Add($"[{archetypeName}] physics template could not be applied because the resolved template asset is null.");
    }

    private static void ApplyPhysicsTemplateToPrefab(string archetypeName, ActorArchetypeDto dto, GameObject actorPrefab, ActorTemplateData template, List<string> warnings)
    {
        if (actorPrefab == null)
        {
            if (!string.IsNullOrWhiteSpace(dto.physicsPrefab) || dto.physicsPrefabKey != 0)
                warnings.Add($"[{archetypeName}] archetype asset has no ActorRoot binding, so physics template could not be applied.");
            return;
        }

        ActorPhysicalMarker physicalMarker = actorPrefab.GetComponentInChildren<ActorPhysicalMarker>(true);
        bool requiresPhysical = !string.IsNullOrWhiteSpace(dto.physicsPrefab) || dto.physicsPrefabKey != 0;
        if (physicalMarker == null)
        {
            if (requiresPhysical)
                warnings.Add($"[{archetypeName}] ActorRoot is missing ActorPhysicalMarker, so physics template could not be applied.");
            return;
        }

        PhysicsPrefabAuthoring physicsAuthoring = physicalMarker.GetComponent<PhysicsPrefabAuthoring>();
        if (physicsAuthoring == null)
        {
            if (requiresPhysical)
                warnings.Add($"[{archetypeName}] Physical part is missing PhysicsPrefabAuthoring, so physics template could not be applied.");
            return;
        }

        physicsAuthoring.SetTemplate(template);
        EditorUtility.SetDirty(physicsAuthoring);
    }

    private static ActorArchetypeData LoadExistingArchetypeAsset(string archetypeName)
    {
        string safeName = PhysicsDataEditorUtil.SanitizeFileName(archetypeName);
        string assetPath = $"{ArchetypeFolder}/{safeName}.asset";
        return AssetDatabase.LoadAssetAtPath<ActorArchetypeData>(assetPath);
    }
    }
} // namespace JamUnity.Editor.Actor.Archetype
