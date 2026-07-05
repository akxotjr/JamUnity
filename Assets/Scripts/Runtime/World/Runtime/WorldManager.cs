using System.Collections.Generic;
using UnityEngine;

using JamUnity.Actor.Archetype;
using JamUnity.Actor.Runtime;
using JamUnity.Client.Catalog;
using JamUnity.Core.Util;
using JamUnity.Physics.Definition;
using JamUnity.World.Archetype;
using JamUnity.World.Presentation;
using JamUnity.World.Template;

namespace JamUnity.World.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("JamUnity/Runtime/World Manager")]
    public class WorldManager : MonoBehaviour
    {
        public const string DefaultSharedDataCatalogPath = Path.SharedDataCatalogPath;

        public readonly struct WorldSwitchContext
        {
            public readonly ulong LocalWorldId;
            public readonly ulong ArchetypeKey;
            public readonly string PresentationName;
            public readonly WorldRoot WorldRoot;

            public WorldSwitchContext(ulong localWorldId, ulong archetypeKey, string presentationName, WorldRoot worldRoot)
            {
                LocalWorldId = localWorldId;
                ArchetypeKey = archetypeKey;
                PresentationName = presentationName ?? string.Empty;
                WorldRoot = worldRoot;
            }
        }

        public readonly struct WorldSwitchFailure
        {
            public readonly ulong LocalWorldId;
            public readonly ulong ArchetypeKey;
            public readonly string ErrorMessage;

            public WorldSwitchFailure(ulong localWorldId, ulong archetypeKey, string errorMessage)
            {
                LocalWorldId = localWorldId;
                ArchetypeKey = archetypeKey;
                ErrorMessage = errorMessage ?? string.Empty;
            }
        }

        public readonly struct SharedWorldTemplateInfo
        {
            public readonly ulong TemplateKey;
            public readonly string Name;
    
            public SharedWorldTemplateInfo(ulong templateKey, string name)
            {
                TemplateKey = templateKey;
                Name = name ?? string.Empty;
            }
        }

        private enum WorldSwitchState
        {
            Idle,
            Resolving,
            Switching,
            Failed,
        }

        private struct PendingWorldRequest
        {
            public ulong LocalWorldId;
            public ulong ArchetypeKey;
        }

        private struct ResolvedWorldAssembly
        {
            public ulong LocalWorldId;
            public ulong ArchetypeKey;
            public WorldArchetypeData Archetype;
            public string PresentationName;
            public WorldRoot WorldRootPrefab;
            public ActorArchetypeDatabase ActorDatabase;
            public PhysicsAssetDatabase PhysicsDatabase;
        }
    
        [Header("Presentation Root")]
        [SerializeField] private Transform worldPresentationRoot;
    
        [Header("Shared Data")]
        [SerializeField] private string                        sharedDataCatalogAssetPath = DefaultSharedDataCatalogPath;
        [SerializeField] private WorldTemplateDatabase         worldTemplateDatabase;
        [SerializeField] private WorldArchetypeDatabase        worldArchetypeDatabase;
        [SerializeField] private WorldPresentationDatabase     worldPresentationDatabase;
        [SerializeField] private ActorArchetypeDatabaseCatalog actorArchetypeDatabaseCatalog;
        [SerializeField] private PhysicsAssetDatabaseCatalog   physicsAssetDatabaseCatalog;
    
        [Header("Runtime State")]
        [SerializeField] private WorldRoot activeWorldRoot;
        [SerializeField] private string    activePresentationName;
        [SerializeField] private ulong     activeMainLocalWorldId;
        [SerializeField] private ulong     activeMainWorldArchetypeKey;
        [SerializeField] private WorldSwitchState switchState = WorldSwitchState.Idle;
    
        private static readonly IReadOnlyList<WorldTemplateData>  EmptySharedWorlds = new List<WorldTemplateData>();
        private static readonly IReadOnlyList<WorldArchetypeData> EmptyWorldArchetypes = new List<WorldArchetypeData>();
        private PendingWorldRequest pendingRequest;
        private string lastSwitchError = string.Empty;

        public event System.Action<WorldSwitchContext> BeforeWorldUnload;
        public event System.Action<WorldSwitchContext> AfterWorldActivated;
        public event System.Action<WorldSwitchFailure> WorldSwitchFailed;
    
        public WorldRoot ActiveWorldRoot => ResolveActiveWorldRoot();
        public string    ActivePresentationName => activePresentationName;
        public ulong     ActiveMainLocalWorldId => activeMainLocalWorldId;
        public ulong     ActiveMainWorldArchetypeKey => activeMainWorldArchetypeKey;
        public string LastSwitchError => lastSwitchError;
        public WorldTemplateDatabase            WorldTemplateDatabase => worldTemplateDatabase;
        public WorldArchetypeDatabase           WorldArchetypeDatabase => worldArchetypeDatabase;
        public WorldPresentationDatabase        WorldPresentationDatabase => worldPresentationDatabase;
        public ActorArchetypeDatabaseCatalog    ActorArchetypeDatabaseCatalog => actorArchetypeDatabaseCatalog;
        public PhysicsAssetDatabaseCatalog      PhysicsAssetDatabaseCatalog => physicsAssetDatabaseCatalog;
        public string   SharedDataCatalogAssetPath => sharedDataCatalogAssetPath?.Trim() ?? string.Empty;
        public string   ResolvedSharedDataCatalogAssetPath => Path.ResolveProjectPath(SharedDataCatalogAssetPath);
        public string   WorldTemplateAssetPath => worldTemplateDatabase != null ? worldTemplateDatabase.WorldTemplateAssetPath : string.Empty;
        public string   ResolvedWorldTemplateAssetPath => worldTemplateDatabase != null ? worldTemplateDatabase.ResolvedWorldTemplateAssetPath : string.Empty;
        public string   WorldArchetypesAssetPath => worldArchetypeDatabase != null ? worldArchetypeDatabase.WorldArchetypesAssetPath : string.Empty;
        public string   ResolvedWorldArchetypesAssetPath => worldArchetypeDatabase != null ? worldArchetypeDatabase.ResolvedWorldArchetypesAssetPath : string.Empty;
        public int      SharedWorldAssetVersion => worldTemplateDatabase != null ? worldTemplateDatabase.Version : 1;
        public IReadOnlyList<WorldTemplateData> SharedWorlds => worldTemplateDatabase != null ? worldTemplateDatabase.Entries : EmptySharedWorlds;
        public IReadOnlyList<WorldArchetypeData> SharedWorldArchetypes => worldArchetypeDatabase != null ? worldArchetypeDatabase.Entries : EmptyWorldArchetypes;

        private void Awake()
        {
            CacheDependencies();
        }

        private void OnValidate()
        {
            CacheDependencies();
        }
    
        public bool TryGetActiveWorldRoot(out WorldRoot worldRoot)
        {
            worldRoot = ResolveActiveWorldRoot();
            return worldRoot != null;
        }
    
        public List<SharedWorldTemplateInfo> GetSharedWorldTemplatesSnapshot()
        {
            List<SharedWorldTemplateInfo> result = new();
            IReadOnlyList<WorldTemplateData> worlds = SharedWorlds;
            if (worlds == null || worlds.Count == 0)
                return result;
    
            for (int i = 0; i < worlds.Count; ++i)
                result.Add(new SharedWorldTemplateInfo(worlds[i].TemplateKey, worlds[i].AssetName));
    
            result.Sort((lhs, rhs) => lhs.TemplateKey.CompareTo(rhs.TemplateKey));
            return result;
        }
    
        public void SyncNativeMainWorld(ulong localWorldId, ulong archetypeKey = 0)
        {
            RequestWorldSwitch(localWorldId, archetypeKey);
        }
    
        public void LoadWorldPresentation(string presentationName, WorldRoot worldRootPrefab)
        {
            if (worldRootPrefab == null)
            {
                Debug.LogError("World presentation binding is empty or missing a world prefab.");
                return;
            }
    
            string normalizedPresentationName = presentationName?.Trim() ?? string.Empty;
            WorldRoot currentWorldRoot = ResolveActiveWorldRoot();
            if (currentWorldRoot != null
                && string.Equals(activePresentationName, normalizedPresentationName, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
    
            ReplaceWorldPresentation(normalizedPresentationName, worldRootPrefab);
        }
    
        public void UnloadActiveWorldPresentation()
        {
            UnloadActiveWorldPresentationInternal();
        }

        private void CacheDependencies()
        {
            if (worldPresentationRoot == null)
                worldPresentationRoot = transform;

            AssignDefaultAssets();
        }

        private void AssignDefaultAssets()
        {
#if UNITY_EDITOR
            worldTemplateDatabase ??= UnityEditor.AssetDatabase.LoadAssetAtPath<WorldTemplateDatabase>(Path.WorldTemplateDatabaseAssetPath);
            worldArchetypeDatabase ??= UnityEditor.AssetDatabase.LoadAssetAtPath<WorldArchetypeDatabase>(Path.WorldArchetypeDatabaseAssetPath);
            worldPresentationDatabase ??= UnityEditor.AssetDatabase.LoadAssetAtPath<WorldPresentationDatabase>(Path.WorldPresentationDatabaseAssetPath);
            actorArchetypeDatabaseCatalog ??= UnityEditor.AssetDatabase.LoadAssetAtPath<ActorArchetypeDatabaseCatalog>(Path.ActorArchetypeDatabaseCatalogAssetPath);
            physicsAssetDatabaseCatalog ??= UnityEditor.AssetDatabase.LoadAssetAtPath<PhysicsAssetDatabaseCatalog>(Path.PhysicsAssetDatabaseCatalogAssetPath);
#endif
        }

        private void ReplaceWorldPresentation(string presentationName, WorldRoot worldRootPrefab)
        {
            UnloadActiveWorldPresentationInternal();

            WorldRoot instance = Instantiate(worldRootPrefab, worldPresentationRoot, false);
            instance.name = worldRootPrefab.name;

            activeWorldRoot = instance;
            activePresentationName = presentationName;
        }
     
        private void RequestWorldSwitch(ulong localWorldId, ulong archetypeKey)
        {
            if (switchState == WorldSwitchState.Resolving || switchState == WorldSwitchState.Switching)
            {
                Debug.LogWarning($"WorldManager is already processing a world switch. Ignoring request localWorldId={localWorldId}, archetypeKey={archetypeKey}.");
                return;
            }

            pendingRequest = new PendingWorldRequest
            {
                LocalWorldId = localWorldId,
                ArchetypeKey = archetypeKey,
            };
            lastSwitchError = string.Empty;

            if (archetypeKey == 0)
            {
                SwitchToEmptyWorld(localWorldId);
                ClearPendingSwitch();
                return;
            }

            if (IsAlreadyActiveWorld(localWorldId, archetypeKey))
            {
                ClearPendingSwitch();
                return;
            }

            switchState = WorldSwitchState.Resolving;
            if (!TryResolveRequestedWorld(localWorldId, archetypeKey, out ResolvedWorldAssembly resolved, out string errorMessage))
            {
                RejectPendingSwitch(localWorldId, archetypeKey, errorMessage);
                ClearPendingSwitch();
                return;
            }

            switchState = WorldSwitchState.Switching;
            if (!TryPerformFullWorldSwitch(resolved, out errorMessage))
            {
                RejectPendingSwitch(localWorldId, archetypeKey, errorMessage);
                ClearPendingSwitch();
                return;
            }

            ClearPendingSwitch();
        }

        private bool IsAlreadyActiveWorld(ulong localWorldId, ulong archetypeKey)
        {
            return activeWorldRoot != null
                && activeMainLocalWorldId == localWorldId
                && activeMainWorldArchetypeKey == archetypeKey;
        }

        private bool TryResolveRequestedWorld(
            ulong localWorldId,
            ulong archetypeKey,
            out ResolvedWorldAssembly resolved,
            out string errorMessage)
        {
            resolved = default;
            errorMessage = string.Empty;

            if (archetypeKey == 0)
            {
                errorMessage = "World archetype key is zero.";
                return false;
            }

            if (worldArchetypeDatabase == null)
            {
                errorMessage = "WorldArchetypeDatabase is not assigned.";
                return false;
            }

            if (worldPresentationDatabase == null)
            {
                errorMessage = "WorldPresentationDatabase is not assigned.";
                return false;
            }

            if (!worldArchetypeDatabase.TryGetArchetypeByArchetypeKey(archetypeKey, out WorldArchetypeData archetype)
                || archetype == null)
            {
                errorMessage = $"World archetype could not be resolved for archetypeKey={archetypeKey}.";
                return false;
            }

            string presentationName = archetype.PresentationName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(presentationName))
            {
                errorMessage = $"World archetype '{archetype.AssetName}' has an empty presentation_name.";
                return false;
            }

            if (!worldPresentationDatabase.TryGetWorldRootPrefab(presentationName, out WorldRoot worldRootPrefab)
                || worldRootPrefab == null)
            {
                errorMessage = $"World presentation '{presentationName}' could not resolve a WorldRoot prefab.";
                return false;
            }

            ActorArchetypeDatabase actorDatabase = null;
            if (!string.IsNullOrWhiteSpace(archetype.ActorArchetypesName)
                && (actorArchetypeDatabaseCatalog == null
                    || !actorArchetypeDatabaseCatalog.TryGetDatabase(archetype.ActorArchetypesName, out actorDatabase)))
            {
                errorMessage = $"actor_archetypes_name '{archetype.ActorArchetypesName}' could not be resolved for world archetype '{archetype.AssetName}'.";
                return false;
            }

            PhysicsAssetDatabase physicsDatabase = null;
            if (!string.IsNullOrWhiteSpace(archetype.PhysicsAssetName)
                && (physicsAssetDatabaseCatalog == null
                    || !physicsAssetDatabaseCatalog.TryGetDatabase(archetype.PhysicsAssetName, out physicsDatabase)))
            {
                errorMessage = $"physics_asset_name '{archetype.PhysicsAssetName}' could not be resolved for world archetype '{archetype.AssetName}'.";
                return false;
            }

            resolved = new ResolvedWorldAssembly
            {
                LocalWorldId = localWorldId,
                ArchetypeKey = archetypeKey,
                Archetype = archetype,
                PresentationName = presentationName,
                WorldRootPrefab = worldRootPrefab,
                ActorDatabase = actorDatabase,
                PhysicsDatabase = physicsDatabase,
            };

            return true;
        }

        private bool TryPerformFullWorldSwitch(ResolvedWorldAssembly resolved, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (resolved.WorldRootPrefab == null)
            {
                errorMessage = "Resolved world assembly is missing a WorldRoot prefab.";
                return false;
            }

            UnloadActiveWorldPresentationInternal();

            WorldRoot instance = Instantiate(resolved.WorldRootPrefab, worldPresentationRoot, false);
            instance.name = resolved.WorldRootPrefab.name;

            ActorManager actorManager = instance.ActorManager;
            if (actorManager == null)
            {
                Destroy(instance.gameObject);
                errorMessage = $"World root '{instance.name}' is missing ActorManager.";
                return false;
            }

            actorManager.Configure(resolved.ActorDatabase, resolved.PhysicsDatabase);

            WorldPresenter presenter = instance.WorldPresenter;
            if (presenter != null)
                presenter.ResetRuntimePopulation();

            CommitActiveWorld(resolved, instance);
            return true;
        }
    
        private WorldRoot ResolveActiveWorldRoot()
        {
            if (activeWorldRoot != null)
                return activeWorldRoot;
    
            if (string.IsNullOrWhiteSpace(activePresentationName))
                return null;
    
            activeWorldRoot = worldPresentationRoot.GetComponentInChildren<WorldRoot>(true);
            return activeWorldRoot;
        }

        private void SwitchToEmptyWorld(ulong localWorldId)
        {
            UnloadActiveWorldPresentationInternal();
            activeMainLocalWorldId = localWorldId;
            activeMainWorldArchetypeKey = 0;
            switchState = WorldSwitchState.Idle;
        }

        private void CommitActiveWorld(ResolvedWorldAssembly resolved, WorldRoot activeInstance)
        {
            activeWorldRoot = activeInstance;
            activePresentationName = resolved.PresentationName;
            activeMainLocalWorldId = resolved.LocalWorldId;
            activeMainWorldArchetypeKey = resolved.ArchetypeKey;
            switchState = WorldSwitchState.Idle;
            AfterWorldActivated?.Invoke(new WorldSwitchContext(
                resolved.LocalWorldId,
                resolved.ArchetypeKey,
                resolved.PresentationName,
                activeInstance));
        }

        private void RejectPendingSwitch(ulong localWorldId, ulong archetypeKey, string errorMessage)
        {
            switchState = WorldSwitchState.Failed;
            lastSwitchError = errorMessage ?? string.Empty;
            Debug.LogWarning($"WorldManager rejected world switch localWorldId={localWorldId}, archetypeKey={archetypeKey}. {lastSwitchError}");
            WorldSwitchFailed?.Invoke(new WorldSwitchFailure(localWorldId, archetypeKey, lastSwitchError));
        }

        private void ClearPendingSwitch()
        {
            pendingRequest = default;
            if (switchState != WorldSwitchState.Failed)
                switchState = WorldSwitchState.Idle;
        }

        private void UnloadActiveWorldPresentationInternal()
        {
            WorldRoot current = ResolveActiveWorldRoot();
            if (current != null)
            {
                BeforeWorldUnload?.Invoke(new WorldSwitchContext(
                    activeMainLocalWorldId,
                    activeMainWorldArchetypeKey,
                    activePresentationName,
                    current));
                Destroy(current.gameObject);
            }

            ClearActivePresentationState();
        }
    
        private void ClearActivePresentationState()
        {
            activeWorldRoot = null;
            activePresentationName = string.Empty;
        }
    }

    
} // namespace JamUnity.World.Runtime
