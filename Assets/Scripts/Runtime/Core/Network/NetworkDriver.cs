using JamUnity.Core.Input;
using JamUnity.Core.Native;
using JamUnity.World.Runtime;
using UnityEngine;

namespace JamUnity.Core.Network
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(InputAdapter), typeof(WorldManager))]
    [AddComponentMenu("JamUnity/Runtime/Network Driver")]
    public class NetworkDriver : MonoBehaviour
    {
        private const int MaxEventsPerFrame = 128;

        [Header("Connection")]
        [SerializeField] private string serverIp    = "127.0.0.1";
        [SerializeField] private ushort tcpPort     = 7777;
        [SerializeField] private ushort udpPort     = 8888;
        [SerializeField] private ulong  accountId   = 1000;
        [SerializeField] private uint   instanceId  = 0;
        [SerializeField] private string autoAssignWorldArchetypeName = string.Empty;
    
        [Header("Runtime")]
        [SerializeField] private bool headlessWorld = false;
        [SerializeField] private bool autoAssignOnReady = true;
    
        [Header("Native Smoke Test")]
        [SerializeField] private bool initializeOnStart = true;
        [SerializeField] private bool logNativeSmokeTest = true;
    
        private InputAdapter   _inputAdapter;
        private WorldManager   _worldManager;
        private WorldRoot      _activeWorldRoot;
        private WorldPresenter _worldPresenter;
        private ulong          _lastSyncedMainLocalWorldId = ulong.MaxValue;
        private ulong          _lastSyncedMainWorldArchetypeKey = ulong.MaxValue;
    
        private uint _commandEpoch;
        private bool _nativeInitialized;
        private CoreNative.ActorState[] _actorBuffer = new CoreNative.ActorState[512];

        private void Awake()
        {
            CacheDependencies();
        }

        private void OnValidate()
        {
            CacheDependencies();
        }

        private void Start()
        {
            if (_inputAdapter == null)
            {
                Debug.LogError("InputAdapter is missing on the NetworkDriver GameObject.");
                return;
            }

            if (_worldManager == null)
            {
                Debug.LogError("WorldManager is missing on the NetworkDriver GameObject.");
                return;
            }

            if (initializeOnStart)
                InitializeNative();
        }
    
        private void Update()
        {
            if (!_nativeInitialized)
                return;
    
            EnsureWorldRuntimeBinding();
    
            _commandEpoch++;
            var command = _inputAdapter.BuildCommand(_commandEpoch, Time.deltaTime);
            CoreNative.SubmitInput(ref command);
            CoreNative.Pump(Time.deltaTime);
    
            ConsumeNativeEvents();
            CopyActorFrame();
            _worldPresenter?.TickVisual(Time.deltaTime);
        }
    
        private void OnDestroy()
        {
            if (!_nativeInitialized)
                return;
    
            CoreNative.Shutdown();
            _nativeInitialized = false;
        }

        private void CacheDependencies()
        {
            if (_inputAdapter == null)
                _inputAdapter = GetComponent<InputAdapter>();

            if (_worldManager == null)
                _worldManager = GetComponent<WorldManager>();
        }

        private void InitializeNative()
        {
            if (!CoreNative.IsAvailable)
                return;
    
            string sharedDataCatalogAssetPath = _worldManager != null ? _worldManager.ResolvedSharedDataCatalogAssetPath : string.Empty;
            string worldTemplateAssetPath = _worldManager != null ? _worldManager.ResolvedWorldTemplateAssetPath : string.Empty;
            string worldArchetypeAssetPath = _worldManager != null ? _worldManager.ResolvedWorldArchetypesAssetPath : string.Empty;

            if (string.IsNullOrWhiteSpace(sharedDataCatalogAssetPath))
            {
                Debug.LogError("WorldManager.SharedDataCatalogAssetPath is empty. Client runtime cannot initialize without shared_data_catalog.json.");
                return;
            }

            if (string.IsNullOrWhiteSpace(worldTemplateAssetPath))
            {
                Debug.LogError("WorldManager.WorldTemplateAssetPath is empty. Client runtime cannot initialize without world_templates.json.");
                return;
            }

            if (string.IsNullOrWhiteSpace(worldArchetypeAssetPath))
            {
                Debug.LogError("WorldManager.WorldArchetypesAssetPath is empty. Client runtime cannot initialize without world_archetypes.json.");
                return;
            }

            ulong autoAssignArchetypeKey = 0;
            string normalizedAutoAssignArchetypeName = autoAssignWorldArchetypeName?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(normalizedAutoAssignArchetypeName))
                autoAssignArchetypeKey = JamUnity.Core.Util.StableKey.MakeStableKey(normalizedAutoAssignArchetypeName);

            if (logNativeSmokeTest)
            {
                Debug.Log($"JamUnityBridge loaded. phase={CoreNative.GetNetworkPhase()}, connected={CoreNative.IsConnected()}, user={CoreNative.GetUserId()}");
            }
    
            var config = new CoreNative.ClientConfig
            {
                serverIp = serverIp,
                tcpPort = tcpPort,
                udpPort = udpPort,
                accountId = accountId,
                instanceId = instanceId,
                sharedDataCatalogAssetPath = sharedDataCatalogAssetPath,
                worldTemplateAssetPath = worldTemplateAssetPath,
                worldArchetypeAssetPath = worldArchetypeAssetPath,
                autoAssignArchetypeKey = autoAssignArchetypeKey,
                autoAssignOnReady = autoAssignOnReady ? 1 : 0,
                headlessWorld = headlessWorld ? 1 : 0
            };
    
            _nativeInitialized = CoreNative.Initialize(ref config);
            Debug.Log($"JamUnityBridge initialize result={_nativeInitialized}, phase={CoreNative.GetNetworkPhase()}");
        }
    
        private void ConsumeNativeEvents()
        {
            EnsureWorldRuntimeBinding();

            for (int processed = 0; processed < MaxEventsPerFrame; ++processed)
            {
                var eventType = CoreNative.PopEventType();
                if (eventType == CoreNative.eEventType.None)
                    break;
    
                switch (eventType)
                {
                    case CoreNative.eEventType.NetworkState:
                        if (CoreNative.ReadNetworkStateEvent(out var net))
                            Debug.Log($"NetworkState phase={net.phase}, account={net.accountId}, user={net.userId}");
                        break;
    
                    case CoreNative.eEventType.WorldMembership:
                        if (CoreNative.ReadWorldMembershipEvent(out var membership))
                        {
                            SyncWorldManagerMainWorld();
                            ulong loggedArchetypeKey = CoreNative.TryGetMainWorldArchetypeKey(out ulong archetypeKey)
                                ? archetypeKey
                                : 0;
                            Debug.Log($"WorldMembership change={membership.change}, archetype={membership.archetypeKey}, mainArchetype={loggedArchetypeKey}, world={membership.worldId}, local={membership.localWorldId}");
                        }
                        break;
    
                    case CoreNative.eEventType.ActorSpawned:
                        if (CoreNative.ReadActorSpawnedEvent(out var spawned) && _worldPresenter != null)
                            _worldPresenter.OnActorSpawned(spawned);
                        break;

                    case CoreNative.eEventType.ActorDespawned:
                        if (CoreNative.ReadActorDespawnedEvent(out var despawned) && _worldPresenter != null)
                            _worldPresenter.OnActorDespawned(despawned);
                        break;
    
                    case CoreNative.eEventType.ClickMoveResolved:
                        if (CoreNative.ReadClickMoveResolvedEvent(out var click))
                            Debug.Log($"ClickMoveResolved seq={click.requestSeq}, follow={click.followTarget}, target={click.targetPos.ToUnity()}");
                        break;
                }
            }
        }
    
        private void CopyActorFrame()
        {
            EnsureWorldRuntimeBinding();
            if (_worldPresenter == null)
                return;
    
            int copied = CoreNative.CopyActorFrame(_actorBuffer, _actorBuffer.Length, out var frame);
            if (frame.sequence == 0 || copied <= 0)
                return;
    
            for (int i = 0; i < copied; ++i)
                _worldPresenter.OnActorState(_actorBuffer[i]);
        }
    
        private void EnsureWorldRuntimeBinding()
        {
            SyncWorldManagerMainWorld();
    
            if (_worldManager != null)
            {
                if (_worldManager.TryGetActiveWorldRoot(out WorldRoot coordinatedRoot))
                {
                    _activeWorldRoot = coordinatedRoot;
                    _worldPresenter = coordinatedRoot.WorldPresenter;
                }
                else
                {
                    _activeWorldRoot = null;
                    _worldPresenter = null;
                }
    
                return;
            }
    
            if (_activeWorldRoot != null && _activeWorldRoot.isActiveAndEnabled && _activeWorldRoot.IsRuntimeReady)
            {
                _worldPresenter = _activeWorldRoot.WorldPresenter;
                return;
            }
    
            _activeWorldRoot = FindActiveWorldRoot();
            _worldPresenter = _activeWorldRoot != null ? _activeWorldRoot.WorldPresenter : null;
        }
    
        private void SyncWorldManagerMainWorld()
        {
            if (_worldManager == null || !_nativeInitialized)
                return;
    
            ulong localWorldId = CoreNative.GetMainLocalWorldId();
            ulong archetypeKey = CoreNative.TryGetMainWorldArchetypeKey(out ulong mainWorldArchetypeKey)
                ? mainWorldArchetypeKey
                : 0;
            if (_lastSyncedMainLocalWorldId == localWorldId
                && _lastSyncedMainWorldArchetypeKey == archetypeKey)
            {
                return;
            }
    
            _lastSyncedMainLocalWorldId = localWorldId;
            _lastSyncedMainWorldArchetypeKey = archetypeKey;
            _worldManager.SyncNativeMainWorld(localWorldId, archetypeKey);
        }
    
        private static WorldRoot FindActiveWorldRoot()
        {
            WorldRoot[] roots = FindObjectsByType<WorldRoot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < roots.Length; ++i)
            {
                WorldRoot root = roots[i];
                if (root != null && root.isActiveAndEnabled)
                    return root;
            }
    
            return null;
        }
    }

} // namespace JamUnity.Core.Network
