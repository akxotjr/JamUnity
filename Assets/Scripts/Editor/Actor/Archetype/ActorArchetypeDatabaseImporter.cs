using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

using JamUnity.Actor.Archetype;
using JamUnity.Actor.Runtime;
using JamUnity.Editor.Core;
using JamUnity.Physics.Definition;
using Newtonsoft.Json;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.Editor.Actor.Archetype
{
    public static class ActorArchetypeDatabaseImporter
    {
    [MenuItem("Tools/JamUnity/Import/Actor Archetypes")]
    public static void ImportActorArchetypesMenu()
    {
        ImportDefaultDatabase();
    }

    [MenuItem("Tools/JamUnity/Import/Actor Archetype Database")]
    public static void ImportDefaultDatabase()
    {
        if (!TryImport(out string message))
            Debug.LogError(message);
    }

    [MenuItem("Tools/JamUnity/Validate/Actor Archetypes Import")]
    public static void ValidateActorArchetypesImportMenu()
    {
        ValidateDefaultDatabase();
    }

    [MenuItem("Tools/JamUnity/Validate/Actor Archetype Database")]
    public static void ValidateDefaultDatabase()
    {
        if (TryValidate(out string message))
        {
            Debug.Log("Actor archetype database validation passed.");
            return;
        }

        Debug.LogError(message);
    }

    public static bool TryImport(out string message)
    {
        ActorArchetypeDatabase database = GetOrCreateSelectedDatabase();
        if (database == null)
        {
            message = "Failed to resolve ActorArchetypeDatabase asset.";
            return false;
        }

        return TryImport(database, out message);
    }

    public static bool TryImport(ActorArchetypeDatabase database, out string message)
    {
        message = string.Empty;
        if (database == null)
        {
            message = "ActorArchetypeDatabase is null.";
            return false;
        }

        if (!TryLoadRoot(database, out SharedGen.ActorArchetypesRootDto root, out string inputPath, out List<string> errors))
        {
            message = FormatMessage("Failed to sync actor archetype database from shared.", errors);
            return false;
        }

        List<ActorArchetypeData> synced = new(root.archetypes.Count);
        List<string> warnings = new();

        foreach (KeyValuePair<string, SharedGen.ActorArchetypeDto> pair in root.archetypes)
        {
            string archetypeName = pair.Key?.Trim() ?? string.Empty;
            SharedGen.ActorArchetypeDto sharedDto = pair.Value;
            if (!ValidateSharedEntry(archetypeName, sharedDto, warnings))
                continue;

            ActorTemplateData template = ResolvePhysicsTemplate(archetypeName, sharedDto, warnings);
            ActorArchetypeData asset = LoadOrCreateArchetypeAsset(archetypeName);
            if (asset == null)
            {
                warnings.Add($"[{archetypeName}] ActorArchetypeData asset could not be created.");
                continue;
            }

            asset.SetArchetypeName(archetypeName);
            asset.FromDto(sharedDto);
            EditorUtility.SetDirty(asset);

            ApplyPhysicsTemplateToPrefab(archetypeName, sharedDto, asset.ActorPrefab, template, warnings);
            synced.Add(asset);
        }

        database.ApplySharedSync(root.version, synced);
        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();

        message = warnings.Count == 0
            ? $"Synced {synced.Count} actor archetypes from {inputPath}."
            : FormatMessage($"Synced {synced.Count} actor archetypes from {inputPath} with warnings.", warnings);
        return true;
    }

    public static bool TryValidate(out string message)
    {
        ActorArchetypeDatabase database = GetSelectedOrDefaultDatabase();
        if (database == null)
        {
            message = $"ActorArchetypeDatabase asset not found at '{ActorArchetypeDatabase.DatabaseAssetPath}'.";
            return false;
        }

        return TryValidate(database, out message);
    }

    public static bool TryValidate(ActorArchetypeDatabase database, out string message)
    {
        message = string.Empty;
        if (database == null)
        {
            message = "ActorArchetypeDatabase is null.";
            return false;
        }

        List<string> errors = new();
        ValidateSharedSync(database, errors);

        if (errors.Count == 0)
        {
            message = "Actor archetype database validation passed.";
            return true;
        }

        message = FormatMessage("Actor archetype database validation failed.", errors);
        return false;
    }

    public static ActorArchetypeDatabase GetSelectedOrDefaultDatabase()
    {
        if (Selection.activeObject is ActorArchetypeDatabase selected)
            return selected;

        return AssetDatabase.LoadAssetAtPath<ActorArchetypeDatabase>(ActorArchetypeDatabase.DatabaseAssetPath);
    }

    public static ActorArchetypeDatabase GetOrCreateSelectedDatabase()
    {
        ActorArchetypeDatabase database = GetSelectedOrDefaultDatabase();
        if (database != null)
            return database;

        string directory = Path.GetDirectoryName(ActorArchetypeDatabase.DatabaseAssetPath);
        if (!string.IsNullOrWhiteSpace(directory) && !AssetDatabase.IsValidFolder(directory))
            EnsureFolders(directory);

        database = ScriptableObject.CreateInstance<ActorArchetypeDatabase>();
        AssetDatabase.CreateAsset(database, ActorArchetypeDatabase.DatabaseAssetPath);
        AssetDatabase.SaveAssets();
        return database;
    }

    private static void ValidateSharedSync(ActorArchetypeDatabase database, List<string> errors)
    {
        if (!TryLoadRoot(database, out SharedGen.ActorArchetypesRootDto root, out _, out List<string> loadErrors))
        {
            errors.AddRange(loadErrors);
            return;
        }

        Dictionary<string, ActorArchetypeData> localByName = new(StringComparer.Ordinal);
        foreach (ActorArchetypeData archetype in database.Archetypes)
        {
            if (archetype == null)
                continue;

            string name = archetype.AssetName?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(name))
                localByName[name] = archetype;
        }

        foreach (KeyValuePair<string, SharedGen.ActorArchetypeDto> pair in root.archetypes)
        {
            string name = pair.Key?.Trim() ?? string.Empty;
            SharedGen.ActorArchetypeDto sharedDto = pair.Value;
            if (!ValidateSharedEntry(name, sharedDto, errors))
                continue;

            if (!localByName.TryGetValue(name, out ActorArchetypeData archetype) || archetype == null)
            {
                errors.Add($"[{name}] exists in shared json but not in ActorArchetypeDatabase.");
                continue;
            }

            SharedGen.ActorArchetypeDto localDto = archetype.ToDto();
            if (!IsSharedMatch(localDto, sharedDto))
                errors.Add($"[{name}] local ActorArchetypeData does not match shared json row.");

            ActorTemplateData template = ResolvePhysicsTemplate(name, sharedDto, errors);
            ValidatePrefabPhysicsOwner(name, sharedDto, archetype.ActorPrefab, template, errors);
            localByName.Remove(name);
        }

        foreach (KeyValuePair<string, ActorArchetypeData> pair in localByName)
            errors.Add($"[{pair.Key}] exists in ActorArchetypeDatabase but not in shared json.");
    }

    private static bool TryLoadRoot(ActorArchetypeDatabase database, out SharedGen.ActorArchetypesRootDto root, out string inputPath, out List<string> errors)
    {
        root = null;
        errors = new List<string>();
        inputPath = ResolveSharedDataPath(database.SharedDataPath);

        if (!File.Exists(inputPath))
        {
            errors.Add($"actor_archetypes.json not found: {inputPath}");
            return false;
        }

        try
        {
            root = JsonConvert.DeserializeObject<SharedGen.ActorArchetypesRootDto>(File.ReadAllText(inputPath));
        }
        catch (Exception e)
        {
            errors.Add($"Failed to parse actor_archetypes.json: {e.Message}");
            return false;
        }

        if (root == null || root.archetypes == null)
        {
            errors.Add($"Failed to parse actor_archetypes.json: {inputPath}");
            return false;
        }

        return true;
    }

    private static ActorArchetypeData LoadOrCreateArchetypeAsset(string archetypeName)
    {
        return AssetEditorUtil.LoadOrCreateNamedAsset<ActorArchetypeData>(ActorArchetypeDatabase.ActorArchetypeDataRoot, archetypeName);
    }

    private static bool ValidateSharedEntry(string archetypeName, SharedGen.ActorArchetypeDto dto, List<string> warnings)
    {
        if (dto == null)
        {
            warnings.Add($"[{archetypeName}] entry is null.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(archetypeName))
        {
            warnings.Add("Shared actor archetypes contains an empty map key.");
            return false;
        }

        if (dto.archetypeKey == 0)
        {
            warnings.Add($"[{archetypeName}] archetype_key is invalid.");
            return false;
        }

        if (!string.IsNullOrWhiteSpace(dto.physicsArchetype) && dto.physicsArchetypeKey == 0)
            warnings.Add($"[{archetypeName}] physics_archetype is set but physics_archetype_key is 0.");

        if (string.IsNullOrWhiteSpace(dto.physicsArchetype) && dto.physicsArchetypeKey != 0)
            warnings.Add($"[{archetypeName}] physics_archetype_key is set but physics_archetype is empty.");

        return true;
    }

    private static ActorTemplateData ResolvePhysicsTemplate(string archetypeName, SharedGen.ActorArchetypeDto dto, List<string> warnings)
    {
        string templateName = dto.physicsArchetype?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(templateName))
            return null;

        ActorTemplateData template = ResolvePhysicsTemplateByName(templateName);
        if (template == null)
        {
            warnings.Add($"[{archetypeName}] physics template '{templateName}' could not be resolved.");
            return null;
        }

        if (dto.physicsArchetypeKey != 0 && template.AssetKey != dto.physicsArchetypeKey)
            warnings.Add($"[{archetypeName}] physics template key mismatch. json={dto.physicsArchetypeKey}, resolved={template.AssetKey}.");

        return template;
    }

    private static ActorTemplateData ResolvePhysicsTemplateByName(string templateName)
    {
        PhysicsAssetDatabase physicsDatabase = AssetDatabase.LoadAssetAtPath<PhysicsAssetDatabase>(PhysicsAssetDatabase.DatabaseAssetPath);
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

    private static void ValidatePrefabPhysicsOwner(string archetypeName, SharedGen.ActorArchetypeDto dto, GameObject actorPrefab, ActorTemplateData template, List<string> warnings)
    {
        bool requiresPhysical = !string.IsNullOrWhiteSpace(dto.physicsArchetype) || dto.physicsArchetypeKey != 0;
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

    private static void ApplyPhysicsTemplateToPrefab(string archetypeName, SharedGen.ActorArchetypeDto dto, GameObject actorPrefab, ActorTemplateData template, List<string> warnings)
    {
        if (actorPrefab == null)
        {
            if (!string.IsNullOrWhiteSpace(dto.physicsArchetype) || dto.physicsArchetypeKey != 0)
                warnings.Add($"[{archetypeName}] archetype asset has no ActorRoot binding, so physics template could not be applied.");
            return;
        }

        ActorPhysicalMarker physicalMarker = actorPrefab.GetComponentInChildren<ActorPhysicalMarker>(true);
        bool requiresPhysical = !string.IsNullOrWhiteSpace(dto.physicsArchetype) || dto.physicsArchetypeKey != 0;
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

    private static bool IsSharedMatch(SharedGen.ActorArchetypeDto lhs, SharedGen.ActorArchetypeDto rhs)
    {
        if (lhs == null || rhs == null)
            return false;

        return lhs.archetypeKey == rhs.archetypeKey
            && lhs.physicsArchetypeKey == rhs.physicsArchetypeKey
            && string.Equals(lhs.physicsArchetype?.Trim() ?? string.Empty, rhs.physicsArchetype?.Trim() ?? string.Empty, StringComparison.Ordinal);
    }

    private static string ResolveSharedDataPath(string configuredPath)
    {
        string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
        return AssetEditorUtil.ResolveProjectPath(projectRoot, configuredPath);
    }

    private static void EnsureFolders(string assetDirectory)
    {
        string[] segments = assetDirectory.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || !string.Equals(segments[0], "Assets", StringComparison.Ordinal))
            throw new InvalidOperationException($"Asset path must live under Assets/: {assetDirectory}");

        string current = "Assets";
        for (int i = 1; i < segments.Length; ++i)
        {
            string next = $"{current}/{segments[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, segments[i]);
            current = next;
        }
    }

    private static string FormatMessage(string title, List<string> errors)
    {
        var sb = new StringBuilder(title);
        for (int i = 0; i < errors.Count; ++i)
        {
            sb.AppendLine();
            sb.Append("- ").Append(errors[i]);
        }

        return sb.ToString();
    }
    }
} // namespace JamUnity.Editor.Actor.Archetype
