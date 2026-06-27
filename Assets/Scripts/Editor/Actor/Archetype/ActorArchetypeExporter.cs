using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

using JamUnity.Actor.Archetype;
using JamUnity.Actor.Runtime;
using JamUnity.Editor.Core;

namespace JamUnity.Editor.Actor.Archetype
{
    public static class ActorArchetypeExporter
    {
        private const string ArchetypeFolder = "Assets/Data/ActorArchetypes";
        private const string ExportRelativePath = "../Jam-dev/TestApp/Contents/actor_archetypes.json";
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        private sealed class Exporter : AssetExporterBase
        {
            public override bool TryExport(out string outputPath, out string errorMessage)
            {
                outputPath = GetDefaultOutputPath();
                errorMessage = string.Empty;

                if (!TryBuildRootDto(out ActorArchetypeAssetDto root, out errorMessage))
                    return false;

                Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
                File.WriteAllText(outputPath, JsonConvert.SerializeObject(root, JsonSettings));
                AssetDatabase.SaveAssets();
                return true;
            }

            public override bool TryValidate(out string errorMessage)
            {
                return TryBuildRootDto(out _, out errorMessage);
            }
        }

    [MenuItem("Tools/JamUnity/Export/Actor Archetypes")]
    public static void ExportActorArchetypes()
    {
        if (!TryExportActorArchetypes(out string outputPath, out string errorMessage))
        {
            Debug.LogError(errorMessage);
            return;
        }

        Debug.Log($"Exported actor archetypes to {outputPath}");
    }

    [MenuItem("Tools/JamUnity/Validate/Actor Archetypes")]
    public static void ValidateActorArchetypes()
    {
        if (TryValidateActorArchetypes(out string errorMessage))
        {
            Debug.Log("Actor archetype validation passed.");
            return;
        }

        Debug.LogError(errorMessage);
    }

    public static string GetDefaultOutputPath()
    {
        string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
        return Path.GetFullPath(Path.Combine(projectRoot, ExportRelativePath));
    }

    public static bool TryExportActorArchetypes(out string outputPath, out string errorMessage)
    {
        return new Exporter().TryExport(out outputPath, out errorMessage);
    }

    public static bool TryValidateActorArchetypes(out string errorMessage)
    {
        return new Exporter().TryValidate(out errorMessage);
    }

    private static bool TryBuildRootDto(out ActorArchetypeAssetDto asset, out string errorMessage)
    {
        asset = new ActorArchetypeAssetDto();
        var errors = new List<string>();

        string[] guids = AssetDatabase.FindAssets("t:ActorArchetypeData", new[] { ArchetypeFolder });
        if (guids.Length == 0)
        {
            errorMessage = $"No ActorArchetypeData assets found under '{ArchetypeFolder}'.";
            return false;
        }

        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        var seenKeys = new Dictionary<ulong, string>();

        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            ActorArchetypeData actorData = AssetDatabase.LoadAssetAtPath<ActorArchetypeData>(assetPath);
            int errorCountBefore = errors.Count;

            if (actorData == null)
            {
                errors.Add($"Failed to load archetype asset: {assetPath}");
                continue;
            }

            actorData.SyncDerivedFields();
            EditorUtility.SetDirty(actorData);

            if (!ValidateArchetypeAsset(actorData, assetPath, seenNames, seenKeys, errors))
                continue;

            ActorArchetypeDto dto = actorData.ToDto();
            if (dto == null)
            {
                errors.Add($"[{assetPath}] failed to build archetype dto.");
                continue;
            }

            if (errors.Count > errorCountBefore)
                continue;

            asset.archetypes.Add(actorData.ArchetypeName.Trim(), dto);
        }

        asset.archetypes = BuildSortedMap(asset.archetypes);
        errorMessage = errors.Count == 0 ? string.Empty : "Actor archetype export failed.\n- " + string.Join("\n- ", errors);
        return errors.Count == 0;
    }

    private static bool ValidateArchetypeAsset(
        ActorArchetypeData actorData,
        string assetPath,
        HashSet<string> seenNames,
        Dictionary<ulong, string> seenKeys,
        List<string> errors)
    {
        string name = actorData.ArchetypeName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            errors.Add($"[{assetPath}] archetypeName is empty.");

        if (!actorData.TryGetArchetypeKey(out ulong key) || key == 0)
        {
            errors.Add($"[{assetPath}] archetypeKey is invalid.");
        }
        else
        {
            ulong expected = ActorArchetypeData.MakeArchetypeKey(name);
            if (string.IsNullOrWhiteSpace(actorData.ArchetypeKeyOverride) && expected != key)
                errors.Add($"[{assetPath}] stored archetypeKey does not match archetypeName.");

            if (seenKeys.TryGetValue(key, out string existing))
                errors.Add($"[{assetPath}] duplicate archetypeKey {key} already used by {existing}.");
            else
                seenKeys.Add(key, assetPath);
        }

        if (!seenNames.Add(name))
            errors.Add($"[{assetPath}] duplicate archetypeName '{name}'.");

        if (actorData.ActorPrefab == null)
        {
            errors.Add($"[{assetPath}] actorPrefab is null.");
            return false;
        }

        if (!actorData.HasActorRootMarker())
            errors.Add($"[{assetPath}] actorPrefab root is missing ActorRootMarker.");

        PhysicsPrefabAuthoring physicsAuthoring = null;
        bool hasPhysicsAuthoring = actorData.TryGetPhysicsPrefabAuthoring(out physicsAuthoring);
        if (actorData.HasPhysicalChild() && !hasPhysicsAuthoring)
        {
            errors.Add($"[{assetPath}] actorPrefab의 Physical 아래에 PhysicsPrefabAuthoring가 필요합니다.");
        }
        else if (hasPhysicsAuthoring && physicsAuthoring != null)
        {
            if (physicsAuthoring.Template == null)
            {
                errors.Add($"[{assetPath}] prefab PhysicsPrefabAuthoring.Template is null.");
            }
            else
            {
                string physicsPrefab = physicsAuthoring.Template.AssetName?.Trim() ?? string.Empty;
                ulong physicsPrefabKey = physicsAuthoring.Template.AssetKey;
                if (string.IsNullOrWhiteSpace(physicsPrefab))
                    errors.Add($"[{assetPath}] prefab physics template name is empty.");
                else if (physicsPrefabKey == 0)
                    errors.Add($"[{assetPath}] prefab physics template key is invalid.");
            }
        }

        return true;
    }

    private static Dictionary<string, ActorArchetypeDto> BuildSortedMap(Dictionary<string, ActorArchetypeDto> source)
    {
        var result = new Dictionary<string, ActorArchetypeDto>(source.Count, StringComparer.Ordinal);
        var names = new List<string>(source.Keys);
        names.Sort(StringComparer.Ordinal);
        for (int i = 0; i < names.Count; ++i)
            result.Add(names[i], source[names[i]]);
        return result;
    }
    }
} // namespace JamUnity.Editor.Actor.Archetype
