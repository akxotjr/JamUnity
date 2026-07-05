using System.Collections.Generic;
using UnityEngine;

using JamUnity.Core.Native;
using JamUnity.Actor.Runtime;

namespace JamUnity.World.Runtime
{
    public class WorldPresenter : MonoBehaviour
    {
        private class ActorView
        {
            public GameObject   go;
            public Vector3      targetPos;
            public Quaternion   targetRot;
            public ulong        actorArchetypeKey;
            public bool         isLevelActor;
            public bool         isLocal;
        }
        
        [SerializeField] private ActorManager   actorManager;
        [SerializeField] private WorldRoot      worldRoot;
        [SerializeField] private bool           createCubeFallback = true;
    
        private readonly Dictionary<uint, ActorView> actors = new();
    
        private void Awake()
        {
            if (worldRoot == null)
                worldRoot = GetComponent<WorldRoot>();
    
            if (actorManager == null)
                actorManager = GetComponent<ActorManager>();
        }
    
        private void OnValidate()
        {
            if (worldRoot == null)
                worldRoot = GetComponent<WorldRoot>();
    
            if (actorManager == null)
                actorManager = GetComponent<ActorManager>();
        }
    
        public Transform GetLocalActorTransform()
        {
            foreach (var actor in actors.Values)
            {
                if (actor.isLocal)
                    return actor.go.transform;
            }
    
            return null;
        }
    
        public void OnActorSpawned(CoreNative.ActorSpawnedEvent ev)
        {
            if (actors.TryGetValue(ev.objectId, out var existing))
            {
                if (existing.actorArchetypeKey == 0 && ev.actorArchetypeKey != 0)
                    TryReplaceActorObject(existing, ev);
    
                existing.actorArchetypeKey = ev.actorArchetypeKey;
                existing.isLevelActor = ev.isLevelActor != 0;
                existing.isLocal = ev.isLocal != 0;
                return;
            }
    
            GameObject go = CreateActorObject(ev);
            if (go == null)
                return;
    
            actors[ev.objectId] = new ActorView
            {
                go = go,
                targetPos = go.transform.position,
                targetRot = go.transform.rotation,
                actorArchetypeKey = ev.actorArchetypeKey,
                isLevelActor = ev.isLevelActor != 0,
                isLocal = ev.isLocal != 0
            };
        }
    
        public void OnActorDespawned(CoreNative.ActorDespawnedEvent ev)
        {
            if (!actors.TryGetValue(ev.objectId, out var actor))
                return;
    
            Destroy(actor.go);
            actors.Remove(ev.objectId);
        }
    
        public void OnActorState(CoreNative.ActorState state)
        {
            if (state.hasTransform == 0)
                return;
    
            if (!actors.TryGetValue(state.objectId, out var actor))
            {
                OnActorSpawned(new CoreNative.ActorSpawnedEvent
                {
                    objectId = state.objectId,
                    actorArchetypeKey = 0,
                    isLevelActor = state.isLevelActor,
                    isLocal = state.isLocal
                });
    
                if (!actors.TryGetValue(state.objectId, out actor))
                    return;
            }
    
            actor.isLocal = state.isLocal != 0;
            actor.isLevelActor = state.isLevelActor != 0;
            actor.targetPos = state.position.ToUnity();
            actor.targetRot = state.rotation.ToUnity();
    
            if (actor.isLocal)
            {
                actor.go.transform.position = actor.targetPos;
                actor.go.transform.rotation = actor.targetRot;
            }
        }
    
        public void TickVisual(float deltaTime)
        {
            float alpha = Mathf.Clamp01(deltaTime * 12.0f);
    
            foreach (var pair in actors)
            {
                ActorView actor = pair.Value;
    
                if (actor.isLocal)
                    continue;
    
                actor.go.transform.position =
                    Vector3.Lerp(actor.go.transform.position, actor.targetPos, alpha);
    
                actor.go.transform.rotation =
                    Quaternion.Slerp(actor.go.transform.rotation, actor.targetRot, alpha);
            }
        }

        public void ResetRuntimePopulation()
        {
            foreach (ActorView actor in actors.Values)
            {
                if (actor?.go != null)
                    Destroy(actor.go);
            }

            actors.Clear();
        }
    
        private GameObject CreateActorObject(CoreNative.ActorSpawnedEvent ev)
        {
            Transform parent = ResolveParent(ev.isLevelActor != 0);
            if (actorManager != null
                && ev.actorArchetypeKey != 0
                && actorManager.TryInstantiate(ev.actorArchetypeKey, ev.objectId, parent, out var go))
            {
                return go;
            }
    
            if (!createCubeFallback)
                return null;
    
            GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (parent != null)
                fallback.transform.SetParent(parent, false);
            fallback.name = $"Actor_{ev.objectId}";
            return fallback;
        }
    
        private bool TryReplaceActorObject(ActorView actor, CoreNative.ActorSpawnedEvent ev)
        {
            Transform parent = ResolveParent(ev.isLevelActor != 0);
            if (actorManager == null
                || !actorManager.TryInstantiate(ev.actorArchetypeKey, ev.objectId, parent, out var replacement))
            {
                return false;
            }
    
            Transform oldTransform = actor.go.transform;
            replacement.transform.SetPositionAndRotation(oldTransform.position, oldTransform.rotation);
            replacement.transform.localScale = oldTransform.localScale;
    
            Destroy(actor.go);
            actor.go = replacement;
            return true;
        }
    
        private Transform ResolveParent(bool isLevelActor)
        {
            if (worldRoot == null)
                worldRoot = GetComponent<WorldRoot>();
    
            if (worldRoot == null)
                return null;
    
            return isLevelActor ? worldRoot.LevelActorsRoot : worldRoot.RuntimeActorsRoot;
        }
    }

} // namespace JamUnity.World.Runtime
