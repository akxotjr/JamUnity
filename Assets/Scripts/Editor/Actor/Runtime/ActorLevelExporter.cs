using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using JamUnity.Actor.Archetype;
using JamUnity.Actor.Runtime;
using JamUnity.Physics.Definition;
using JamUnity.World.Runtime;
using SharedGen = JamUnity.SharedData.Generated;

namespace JamUnity.Editor.Actor.Runtime
{
    public static class ActorLevelExporter
    {
        private const string ExportRelativeDirectory = "../Jam-dev/TestApp/Contents";
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        [MenuItem("Tools/JamUnity/Export/Selected World Level")]
        public static void ExportSelectedWorldLevel()
        {
            if (!TryExportSelectedWorldLevel(out string outputPath, out string errorMessage))
            {
                Debug.LogError(errorMessage);
                return;
            }
        }

        [MenuItem("Tools/JamUnity/Export/Selected World Level", true)]
        private static bool ValidateExportSelectedWorldLevel()
        {
            return Selection.activeGameObject != null
                && Selection.activeGameObject.GetComponentInParent<WorldRoot>(true) != null;
        }

        [MenuItem("Tools/JamUnity/Validate/Selected World Level")]
        public static void ValidateSelectedWorldLevel()
        {
            if (TryValidateSelectedWorldLevel(out string errorMessage))
            {
                Debug.Log("Level validation passed.");
                return;
            }

            Debug.LogError(errorMessage);
        }

        [MenuItem("Tools/JamUnity/Validate/Selected World Level", true)]
        private static bool ValidateValidateSelectedWorldLevel()
        {
            return Selection.activeGameObject != null
                && Selection.activeGameObject.GetComponentInParent<WorldRoot>(true) != null;
        }

        public static string GetDefaultOutputPath(WorldRoot worldRoot)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string outputDirectory = Path.GetFullPath(Path.Combine(projectRoot, ExportRelativeDirectory));
            return Path.Combine(outputDirectory, $"{worldRoot.name}.actor_level.json");
        }

        public static bool TryExportSelectedWorldLevel(out string outputPath, out string errorMessage)
        {
            outputPath = string.Empty;
            errorMessage = string.Empty;

            if (!TryResolveSelectedWorldRoot(out WorldRoot worldRoot, out errorMessage))
                return false;

            if (!TryCollectWorldEntries(worldRoot, out List<LevelEntry> entries, out List<string> errors))
            {
                errorMessage = FormatValidationMessage("Level export failed.", errors);
                return false;
            }

            outputPath = GetDefaultOutputPath(worldRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            File.WriteAllText(outputPath, BuildJson(worldRoot.name, entries));
            AssetDatabase.SaveAssets();
            Debug.Log($"Exported {entries.Count} level instances to {outputPath}");
            return true;
        }

        public static bool TryValidateSelectedWorldLevel(out string errorMessage)
        {
            errorMessage = string.Empty;

            if (!TryResolveSelectedWorldRoot(out WorldRoot worldRoot, out errorMessage))
                return false;

            if (TryCollectWorldEntries(worldRoot, out List<LevelEntry> _, out List<string> errors))
                return true;

            errorMessage = FormatValidationMessage("Level validation failed.", errors);
            return false;
        }

        private static bool TryResolveSelectedWorldRoot(out WorldRoot worldRoot, out string errorMessage)
        {
            worldRoot = null;
            errorMessage = string.Empty;

            GameObject selected = Selection.activeGameObject;
            if (selected != null)
                worldRoot = selected.GetComponentInParent<WorldRoot>(true);

            if (worldRoot != null)
                return true;

            errorMessage = "Select a WorldRoot or one of its children before exporting a level.";
            return false;
        }

        private static bool TryCollectWorldEntries(WorldRoot worldRoot, out List<LevelEntry> entries, out List<string> errors)
        {
            entries = new List<LevelEntry>();
            errors = new List<string>();

            Transform levelActorsRoot = worldRoot.LevelActorsRoot;
            if (levelActorsRoot == null || levelActorsRoot == worldRoot.transform)
            {
                errors.Add($"WorldRoot '{worldRoot.name}' must have a LevelActors child assigned.");
                return false;
            }

            var authorings = new List<LevelSpawnAuthoring>();
            for (int i = 0; i < levelActorsRoot.childCount; ++i)
                CollectAuthorings(levelActorsRoot.GetChild(i), authorings);

            authorings = authorings
                .Where(static x => x != null && x.ExportEnabled)
                .OrderBy(x => GetHierarchyPath(x, levelActorsRoot), StringComparer.Ordinal)
                .ToList();

            if (authorings.Count == 0)
            {
                errors.Add($"No LevelSpawnAuthoring components found under '{worldRoot.name}/LevelActors'.");
                return false;
            }

            var usedLevelActorIds = new Dictionary<uint, string>();
            uint nextAutoId = 1;

            foreach (LevelSpawnAuthoring authoring in authorings)
            {
                string objectPath = GetHierarchyPath(authoring, levelActorsRoot);
                ActorArchetypeData actorArchetype = authoring.ActorArchetype;
                if (actorArchetype == null)
                {
                    errors.Add($"[{objectPath}] actorArchetype is null.");
                    continue;
                }

                if (!actorArchetype.TryGetArchetypeKey(out ulong archetypeKey) || archetypeKey == 0)
                {
                    errors.Add($"[{objectPath}] actor archetype key is invalid.");
                    continue;
                }

                string actorArchetypeName = actorArchetype.ArchetypeName?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(actorArchetypeName))
                {
                    errors.Add($"[{objectPath}] actor archetype name is empty.");
                    continue;
                }

                if (!actorArchetype.HasActorRootMarker())
                {
                    errors.Add($"[{objectPath}] actorArchetype actorPrefab root is missing ActorRootMarker.");
                    continue;
                }

                if (!actorArchetype.HasPhysicalChild())
                {
                    errors.Add($"[{objectPath}] level actor archetype must contain a Physical child.");
                    continue;
                }

                uint levelActorId = authoring.LevelActorId;
                if (levelActorId == 0)
                {
                    while (usedLevelActorIds.ContainsKey(nextAutoId))
                        ++nextAutoId;
                    levelActorId = nextAutoId++;
                }

                if (usedLevelActorIds.TryGetValue(levelActorId, out string existing))
                {
                    errors.Add($"[{objectPath}] duplicate levelActorId {levelActorId} already used by {existing}.");
                    continue;
                }

                usedLevelActorIds.Add(levelActorId, objectPath);

                Transform t = authoring.transform;
                Transform worldTransform = worldRoot.transform;
                entries.Add(new LevelEntry
                {
                    LevelActorId = levelActorId,
                    ActorArchetypeName = actorArchetypeName,
                    ArchetypeKey = archetypeKey,
                    Position = worldTransform.InverseTransformPoint(t.position),
                    Rotation = Quaternion.Inverse(worldTransform.rotation) * t.rotation,
                    HierarchyPath = objectPath,
                });
            }

            entries.Sort((lhs, rhs) =>
            {
                int byLevelActorId = lhs.LevelActorId.CompareTo(rhs.LevelActorId);
                if (byLevelActorId != 0) return byLevelActorId;
                return string.CompareOrdinal(lhs.HierarchyPath, rhs.HierarchyPath);
            });

            return errors.Count == 0;
        }

        private static void CollectAuthorings(Transform current, List<LevelSpawnAuthoring> output)
        {
            LevelSpawnAuthoring authoring = current.GetComponent<LevelSpawnAuthoring>();
            if (authoring != null)
                output.Add(authoring);

            for (int i = 0; i < current.childCount; ++i)
                CollectAuthorings(current.GetChild(i), output);
        }

        private static string BuildJson(string worldName, List<LevelEntry> entries)
        {
            SharedGen.ActorLevelsRootDto root = new()
            {
                version = 1,
                sceneName = worldName,
                instances = new List<SharedGen.ActorLevelInstanceDto>(entries.Count),
            };

            for (int i = 0; i < entries.Count; ++i)
            {
                LevelEntry entry = entries[i];
                root.instances.Add(new SharedGen.ActorLevelInstanceDto
                {
                    levelActorId = entry.LevelActorId,
                    actorArchetype = entry.ActorArchetypeName,
                    actorArchetypeKey = entry.ArchetypeKey,
                    spawnPose = new SharedGen.SpawnPoseDto()
                    {
                        p = new List<float> { entry.Position.x, entry.Position.y, entry.Position.z },
                        q = new List<float> { entry.Rotation.x, entry.Rotation.y, entry.Rotation.z, entry.Rotation.w },
                    }
                });
            }

            return JsonConvert.SerializeObject(root, JsonSettings);
        }

        private static string GetHierarchyPath(Component component, Transform stopAt)
        {
            var stack = new Stack<string>();
            Transform current = component.transform;
            while (current != null && current != stopAt)
            {
                stack.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", stack);
        }

        private static string FormatValidationMessage(string title, List<string> errors)
        {
            var sb = new System.Text.StringBuilder(title);
            for (int i = 0; i < errors.Count; ++i)
            {
                sb.AppendLine();
                sb.Append("- ").Append(errors[i]);
            }

            return sb.ToString();
        }

        private sealed class LevelEntry
        {
            public uint LevelActorId;
            public string ActorArchetypeName;
            public ulong ArchetypeKey;
            public Vector3 Position;
            public Quaternion Rotation;
            public string HierarchyPath;
        }

    }
} // namespace JamUnity.Editor.Actor.Runtime
