using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

using JamUnity.Actor.Archetype;
using JamUnity.Actor.Runtime;
using JamUnity.Physics.Definition;

namespace JamUnity.Editor.Actor.Archetype
{
    public static class ActorArchetypeDatabaseImporter
    {
        private const string DefaultDatabaseAssetPath = "Assets/Data/ActorArchetypeDatabase.asset";
        private const string ArchetypeFolder = "Assets/Data/ActorArchetypes";

    [MenuItem("Tools/JamUnity/Import/Actor Archetype Database")]
    public static void ImportDefaultDatabase()
    {
        if (!TryImport(out string message))
            Debug.LogError(message);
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

        if (!TryLoadRoot(database, out ActorArchetypeAssetDto root, out string inputPath, out List<string> errors))
        {
            message = FormatMessage("Failed to sync actor archetype database from shared.", errors);
            return false;
        }

        Dictionary<string, ActorArchetypeData> assetsByName = LoadArchetypesByName();
        List<ActorArchetypeData> synced = new(root.archetypes.Count);
        List<string> warnings = new();

        foreach (KeyValuePair<string, ActorArchetypeDto> pair in root.archetypes)
        {
            string archetypeName = pair.Key?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(archetypeName))
            {
                warnings.Add("Shared actor archetypes contains an empty map key.");
                continue;
            }

            if (!assetsByName.TryGetValue(archetypeName, out ActorArchetypeData asset) || asset == null)
            {
                warnings.Add($"[{archetypeName}] ActorArchetypeData asset could not be resolved.");
                continue;
            }

            ActorArchetypeDto sharedDto = NormalizeSharedDto(archetypeName, pair.Value, warnings);
            ActorArchetypeDto localDto = asset.ToDto();
            if (localDto == null)
            {
                warnings.Add($"[{archetypeName}] ActorArchetypeData could not produce a dto.");
                continue;
            }

            if (!IsSharedMatch(localDto, sharedDto))
                warnings.Add($"[{archetypeName}] local ActorArchetypeData does not match shared json row.");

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

    public static bool TrySave(out string message)
    {
        ActorArchetypeDatabase database = GetSelectedOrDefaultDatabase();
        if (database == null)
        {
            message = $"ActorArchetypeDatabase asset not found at '{DefaultDatabaseAssetPath}'.";
            return false;
        }

        return TrySave(database, out message);
    }

    public static bool TrySave(ActorArchetypeDatabase database, out string message)
    {
        message = string.Empty;
        if (database == null)
        {
            message = "ActorArchetypeDatabase is null.";
            return false;
        }

        if (!database.TryBuildSharedRows(out Dictionary<string, ActorArchetypeDto> rows, out List<string> errors))
        {
            message = FormatMessage("Failed to write actor archetype database to shared.", errors);
            return false;
        }

        List<string> keyMismatches = new();
        Dictionary<string, ActorArchetypeDto> normalizedRows = NormalizeSharedRows(rows, keyMismatches);
        if (keyMismatches.Count > 0
            && !ConfirmKeyRewrite("Actor Archetype Export", keyMismatches))
        {
            message = "Actor archetype export cancelled by user.";
            return false;
        }

        try
        {
            string outputPath = ResolveSharedDataPath(database.SharedDataPath);
            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            ActorArchetypeAssetDto root = new()
            {
                version = database.SharedDataVersion > 0 ? database.SharedDataVersion : 1,
                archetypes = normalizedRows
            };

            string json = JsonConvert.SerializeObject(root, Formatting.Indented);
            File.WriteAllText(outputPath, json);
            return true;
        }
        catch (Exception e)
        {
            message = $"Failed to save actor archetypes json: {e.Message}";
            return false;
        }
    }

    public static bool TryValidate(out string message)
    {
        ActorArchetypeDatabase database = GetSelectedOrDefaultDatabase();
        if (database == null)
        {
            message = $"ActorArchetypeDatabase asset not found at '{DefaultDatabaseAssetPath}'.";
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
        database.TryValidateEntries(out List<string> sharedErrors);
        errors.AddRange(sharedErrors);
        if (database.TryBuildSharedRows(out Dictionary<string, ActorArchetypeDto> rows, out List<string> buildErrors))
        {
            List<string> keyMismatches = new();
            NormalizeSharedRows(rows, keyMismatches);
            errors.AddRange(keyMismatches);
        }
        else
        {
            errors.AddRange(buildErrors);
        }
        ValidateSharedSync(database, errors);
        ValidatePrefabBindings(database, errors);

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

        return AssetDatabase.LoadAssetAtPath<ActorArchetypeDatabase>(DefaultDatabaseAssetPath);
    }

    public static ActorArchetypeDatabase GetOrCreateSelectedDatabase()
    {
        ActorArchetypeDatabase database = GetSelectedOrDefaultDatabase();
        if (database != null)
            return database;

        string directory = Path.GetDirectoryName(DefaultDatabaseAssetPath);
        if (!string.IsNullOrWhiteSpace(directory) && !AssetDatabase.IsValidFolder(directory))
            EnsureFolders(directory);

        database = ScriptableObject.CreateInstance<ActorArchetypeDatabase>();
        AssetDatabase.CreateAsset(database, DefaultDatabaseAssetPath);
        AssetDatabase.SaveAssets();
        return database;
    }

    private static void ValidateSharedSync(ActorArchetypeDatabase database, List<string> errors)
    {
        if (!TryLoadRoot(database, out ActorArchetypeAssetDto root, out _, out List<string> loadErrors))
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

        foreach (KeyValuePair<string, ActorArchetypeDto> pair in root.archetypes)
        {
            string name = pair.Key?.Trim() ?? string.Empty;
            if (!localByName.TryGetValue(name, out ActorArchetypeData archetype) || archetype == null)
            {
                errors.Add($"[{name}] exists in shared json but not in ActorArchetypeDatabase.");
                continue;
            }

            ActorArchetypeDto localDto = archetype.ToDto();
            ActorArchetypeDto sharedDto = NormalizeSharedDto(name, pair.Value, errors);
            if (!IsSharedMatch(localDto, sharedDto))
                errors.Add($"[{name}] local ActorArchetypeData does not match shared json row.");

            localByName.Remove(name);
        }

        foreach (KeyValuePair<string, ActorArchetypeData> pair in localByName)
            errors.Add($"[{pair.Key}] exists in ActorArchetypeDatabase but not in shared json.");
    }

    private static void ValidatePrefabBindings(ActorArchetypeDatabase database, List<string> errors)
    {
        foreach (ActorArchetypeData archetype in database.Archetypes)
        {
            if (archetype == null)
            {
                errors.Add("ActorArchetypeDatabase contains a null entry.");
                continue;
            }

            string label = archetype.AssetName?.Trim() ?? "<unnamed>";
            ActorArchetypeDto dto = archetype.ToDto();
            if (dto == null)
            {
                errors.Add($"[{label}] ActorArchetypeData could not produce a dto.");
                continue;
            }

            if (archetype.ActorPrefab == null)
            {
                errors.Add($"[{label}] ActorPrefab is not assigned.");
                continue;
            }

            if (archetype.ActorPrefab.GetComponent<ActorRootMarker>() == null)
                errors.Add($"[{label}] ActorPrefab is missing ActorRootMarker.");

            if (archetype.ActorPrefab.GetComponent<ActorRootMarker>() == null)
                errors.Add($"[{label}] ActorPrefab is missing ActorRootMarker.");

            ActorPhysicalMarker physical = archetype.ActorPrefab.GetComponentInChildren<ActorPhysicalMarker>(true);
            bool requiresPhysical = !string.IsNullOrWhiteSpace(dto.physicsPrefab) && dto.physicsPrefabKey != 0;
            if (!requiresPhysical)
            {
                if (physical != null)
                    errors.Add($"[{label}] shared data has no physics prefab, so ActorPrefab must not contain a Physical part.");
                continue;
            }

            if (physical == null)
            {
                errors.Add($"[{label}] ActorPrefab is missing ActorPhysicalMarker.");
                continue;
            }

            PhysicsPrefabAuthoring physicsAuthoring = physical.GetComponent<PhysicsPrefabAuthoring>();
            if (physicsAuthoring == null)
            {
                errors.Add($"[{label}] Physical child is missing PhysicsPrefabAuthoring.");
                continue;
            }

            if (!string.Equals(physicsAuthoring.TemplateName?.Trim() ?? string.Empty, dto.physicsPrefab, StringComparison.Ordinal))
                errors.Add($"[{label}] Physical template name does not match physics_prefab.");

            if (physicsAuthoring.TemplateKey != dto.physicsPrefabKey)
                errors.Add($"[{label}] Physical template key does not match physics_prefab_key.");
        }
    }

    private static bool TryLoadRoot(ActorArchetypeDatabase database, out ActorArchetypeAssetDto root, out string inputPath, out List<string> errors)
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
            root = JsonConvert.DeserializeObject<ActorArchetypeAssetDto>(File.ReadAllText(inputPath));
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

    private static Dictionary<string, ActorArchetypeData> LoadArchetypesByName()
    {
        Dictionary<string, ActorArchetypeData> result = new(StringComparer.Ordinal);
        string[] guids = AssetDatabase.FindAssets("t:ActorArchetypeData", new[] { ArchetypeFolder });
        for (int i = 0; i < guids.Length; ++i)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            ActorArchetypeData asset = AssetDatabase.LoadAssetAtPath<ActorArchetypeData>(path);
            if (asset == null)
                continue;

            string name = asset.AssetName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
                continue;

            result[name] = asset;
        }

        return result;
    }

    private static bool IsSharedMatch(ActorArchetypeDto lhs, ActorArchetypeDto rhs)
    {
        if (lhs == null || rhs == null)
            return false;

        return lhs.archetypeKey == rhs.archetypeKey
            && lhs.physicsPrefabKey == rhs.physicsPrefabKey
            && string.Equals(lhs.physicsPrefab?.Trim() ?? string.Empty, rhs.physicsPrefab?.Trim() ?? string.Empty, StringComparison.Ordinal);
    }

    private static Dictionary<string, ActorArchetypeDto> NormalizeSharedRows(
        Dictionary<string, ActorArchetypeDto> rows,
        List<string> keyMismatches)
    {
        Dictionary<string, ActorArchetypeDto> normalized = new(rows.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, ActorArchetypeDto> pair in rows)
            normalized[pair.Key] = NormalizeSharedDto(pair.Key, pair.Value, keyMismatches);

        return normalized;
    }

    private static ActorArchetypeDto NormalizeSharedDto(string archetypeName, ActorArchetypeDto dto, List<string> keyMismatches)
    {
        ActorArchetypeDto normalized = dto ?? new ActorArchetypeDto();
        ulong expectedArchetypeKey = ActorArchetypeData.MakeArchetypeKey(archetypeName);
        if (normalized.archetypeKey != expectedArchetypeKey)
            keyMismatches.Add($"[{archetypeName}] archetype_key json={normalized.archetypeKey}, expected={expectedArchetypeKey}");

        normalized.archetypeKey = expectedArchetypeKey;

        string physicsPrefabName = normalized.physicsPrefab?.Trim() ?? string.Empty;
        ulong expectedPhysicsPrefabKey = !string.IsNullOrWhiteSpace(physicsPrefabName)
            ? PhysicsAssetDatabase.MakeHandleKey(physicsPrefabName)
            : 0;
        if (normalized.physicsPrefabKey != expectedPhysicsPrefabKey)
            keyMismatches.Add($"[{archetypeName}] physics_prefab_key json={normalized.physicsPrefabKey}, expected={expectedPhysicsPrefabKey}");

        normalized.physicsPrefab = physicsPrefabName;
        normalized.physicsPrefabKey = expectedPhysicsPrefabKey;
        return normalized;
    }

    private static bool ConfirmKeyRewrite(string title, List<string> mismatches)
    {
        int previewCount = Mathf.Min(5, mismatches.Count);
        List<string> preview = mismatches.GetRange(0, previewCount);
        string message =
            $"{mismatches.Count} key mismatch(es) were detected.\n\n" +
            "Save will rewrite keys using the current asset names.\n\n" +
            string.Join("\n", preview);

        if (mismatches.Count > previewCount)
            message += $"\n... and {mismatches.Count - previewCount} more";

        return EditorUtility.DisplayDialog(title, message, "Rewrite And Save", "Cancel");
    }

    private static string ResolveSharedDataPath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
            return configuredPath;

        string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
        return Path.GetFullPath(Path.Combine(projectRoot, configuredPath));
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
