using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace JamUnity.Core.Native
{
    public static class CoreNative
    {
        private const string DllName =
    #if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            "JamUnityBridge_d";
    #else
            "JamUnityBridge";
    #endif
    
        [Flags]
        public enum eInputFlag : uint
        {
            None        = 0,
            Forward     = 1u << 0,
            Backward    = 1u << 1,
            Left        = 1u << 2,
            Right       = 1u << 3,
            Crouch      = 1u << 4,
            Prone       = 1u << 5,
            Run         = 1u << 6,
            Sprint      = 1u << 7,
            Jump        = 1u << 8,
            Dash        = 1u << 9
        }
    
        public enum eEventType : int
        {
            None                = 0,
            NetworkState        = 1,
            WorldMembership     = 2,
            ActorSpawned        = 3,
            ActorDespawned      = 4,
            ClickMoveResolved   = 5
        }
    
        public enum eNetworkPhase : int
        {
            Disconnected    = 0,
            Connecting      = 1,
            Ready           = 2,
            Degraded        = 3
        }
    
        public enum eWorldMembershipChange : int
        {
            Joined      = 0,
            Left        = 1,
            Promoted    = 2,
            Transferred = 3,
            Updated     = 4
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct Vec3
        {
            public float x;
            public float y;
            public float z;
    
            public Vec3(float x, float y, float z)
            {
                this.x = x;
                this.y = y;
                this.z = z;
            }
    
            public Vector3 ToUnity() => new(x, y, z);
            public static Vec3 FromUnity(Vector3 v) => new(v.x, v.y, v.z);
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct Quat
        {
            public float x;
            public float y;
            public float z;
            public float w;
    
            public Quaternion ToUnity() => new(x, y, z, w);
            public static Quat FromUnity(Quaternion q) => new() { x = q.x, y = q.y, z = q.z, w = q.w };
        }
    
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct ClientConfig
        {
            [MarshalAs(UnmanagedType.LPStr)] 
            public string   serverIp;
            public ushort   tcpPort;
            public ushort   udpPort;
            public ulong    accountId;
            public uint     instanceId;
            [MarshalAs(UnmanagedType.LPStr)] 
            public string   sharedDataCatalogAssetPath;
            [MarshalAs(UnmanagedType.LPStr)]
            public string   worldTemplateAssetPath;
            [MarshalAs(UnmanagedType.LPStr)]
            public string   worldArchetypeAssetPath;
            public ulong    autoAssignArchetypeKey;
            public int      autoAssignOnReady;
            public int      headlessWorld;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct InputCommand
        {
            public uint     inputFlags;
            public uint     commandEpoch;
            public float    facingYaw;
            public float    facingPitch;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct ClickMoveCommand
        {
            public Vec3   rayOrigin;
            public Vec3   rayDirection;
            public float    maxRange;
            public ulong    requestSeq;
            public uint     commandEpoch;
            public float    facingYaw;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct NetworkStateEvent
        {
            public eNetworkPhase   phase;
            public ulong            accountId;
            public ulong            userId;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct WorldMembershipEvent
        {
            public eWorldMembershipChange  change;
            public ulong                    localWorldId;
            public ulong                    worldId;
            public ulong                    archetypeKey;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct ActorSpawnedEvent
        {
            public uint     objectId;
            public ulong    actorArchetypeKey;
            public int      isLevelActor;
            public int      isLocal;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct ActorDespawnedEvent
        {
            public uint objectId;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct ClickMoveResolvedEvent
        {
            public ulong    requestSeq;
            public int      followTarget;
            public Vec3   targetPos;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct ActorState
        {
            public uint     objectId;
            public int      isLevelActor;
            public int      isLocal;
            public int      hasTransform;
            public Vec3   position;
            public Quat   rotation;
        }
    
        [StructLayout(LayoutKind.Sequential)]
        public struct ActorFrame
        {
            public ulong sequence;
            public uint tick;
            public float timestamp;
            public int actorCount;
        }
    
        public static bool IsAvailable
        {
            get
            {
                try
                {
                    _ = JU_GetNetworkPhase();
                    return true;
                }
                catch (DllNotFoundException e)
                {
                    Debug.LogError($"JamUnityBridge DLL not found: {e.Message}");
                    return false;
                }
                catch (EntryPointNotFoundException e)
                {
                    Debug.LogError($"JamUnityBridge entry point mismatch: {e.Message}");
                    return false;
                }
                catch (Exception e)
                {
                    Debug.LogError($"JamUnityBridge availability check failed: {e.Message}");
                    return false;
                }
            }
        }
    
        public static bool Initialize(ref ClientConfig config) => JU_Initialize(ref config);
        public static void Shutdown() => JU_Shutdown();
        public static void Pump(float deltaTime) => JU_Pump(deltaTime);
        public static bool IsConnected() => JU_IsConnected();
        public static eNetworkPhase GetNetworkPhase() => JU_GetNetworkPhase();
        public static ulong GetUserId() => JU_GetUserId();
        public static ulong GetMainLocalWorldId() => JU_GetMainLocalWorldId();
        public static bool TryGetMainWorldArchetypeKey(out ulong archetypeKey)
        {
            archetypeKey = 0;
    
            try
            {
                archetypeKey = JU_GetMainWorldArchetypeKey();
                return archetypeKey != 0;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
        }
    
        public static void SubmitInput(ref InputCommand command) => JU_SubmitInput(ref command);
        public static void RequestClickMove(ref ClickMoveCommand command) => JU_RequestClickMove(ref command);
        public static int CopyActorFrame(ActorState[] outActors, int actorCapacity, out ActorFrame outFrame) =>
            JU_CopyActorFrame(outActors, actorCapacity, out outFrame);
        public static eEventType PopEventType() => JU_PopEventType();
        public static bool ReadNetworkStateEvent(out NetworkStateEvent ev) => JU_ReadNetworkStateEvent(out ev);
        public static bool ReadWorldMembershipEvent(out WorldMembershipEvent ev) => JU_ReadWorldMembershipEvent(out ev);
        public static bool ReadActorSpawnedEvent(out ActorSpawnedEvent ev) => JU_ReadActorSpawnedEvent(out ev);
        public static bool ReadActorDespawnedEvent(out ActorDespawnedEvent ev) => JU_ReadActorDespawnedEvent(out ev);
        public static bool ReadClickMoveResolvedEvent(out ClickMoveResolvedEvent ev) => JU_ReadClickMoveResolvedEvent(out ev);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool JU_Initialize(ref ClientConfig config);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void JU_Shutdown();
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void JU_Pump(float deltaTime);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool JU_IsConnected();
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern eNetworkPhase JU_GetNetworkPhase();
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern ulong JU_GetUserId();
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern ulong JU_GetMainLocalWorldId();
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern ulong JU_GetMainWorldArchetypeKey();
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void JU_SubmitInput(ref InputCommand command);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void JU_RequestClickMove(ref ClickMoveCommand command);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int JU_CopyActorFrame(
            [Out] ActorState[] outActors,
            int actorCapacity,
            out ActorFrame outFrame);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern eEventType JU_PopEventType();
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool JU_ReadNetworkStateEvent(out NetworkStateEvent outEvent);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool JU_ReadWorldMembershipEvent(out WorldMembershipEvent outEvent);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool JU_ReadActorSpawnedEvent(out ActorSpawnedEvent outEvent);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool JU_ReadActorDespawnedEvent(out ActorDespawnedEvent outEvent);
    
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool JU_ReadClickMoveResolvedEvent(out ClickMoveResolvedEvent outEvent);
    }

} // namespace JamUnity.Core.Native
