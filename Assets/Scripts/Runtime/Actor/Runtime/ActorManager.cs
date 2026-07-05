using UnityEngine;

using JamUnity.Actor.Archetype;
using JamUnity.Physics.Definition;
using JamUnity.World.Runtime;

namespace JamUnity.Actor.Runtime
{
    [DisallowMultipleComponent]
    public class ActorManager : MonoBehaviour
    {
        [SerializeField] private ActorArchetypeDatabase   actorArchetypeDatabase;
        [SerializeField] private PhysicsAssetDatabase   physicsAssetDatabase;
        [SerializeField] private Transform                defaultParent;
    
        public ActorArchetypeDatabase ActorArchetypeDatabase  => actorArchetypeDatabase;
        public PhysicsAssetDatabase   PhysicsAssetDatabase    => physicsAssetDatabase;
        public Transform                DefaultParent           => defaultParent;
    
        public void Configure(ActorArchetypeDatabase actorDatabase, PhysicsAssetDatabase physicsDatabase)
        {
            actorArchetypeDatabase = actorDatabase;
            physicsAssetDatabase = physicsDatabase;
        }
    
        public bool TryInstantiate(ulong actorArchetypeKey, uint objectId, out GameObject instance)
        {
            return TryInstantiate(actorArchetypeKey, objectId, defaultParent, out instance);
        }
    
        public bool TryInstantiate(ulong actorArchetypeKey, uint objectId, Transform parentOverride, out GameObject instance)
        {
            if (actorArchetypeDatabase == null
                || !actorArchetypeDatabase.TryGetActorPrefab(actorArchetypeKey, out GameObject prefab)
                || prefab == null)
            {
                instance = null;
                return false;
            }
    
            instance = Instantiate(prefab, parentOverride);
            instance.name = $"{prefab.name}_{objectId}";
            return true;
        }
    
        public bool TryGetArchetype(ulong archetypeKey, out ActorArchetypeData archetype)
        {
            archetype = null;
            return actorArchetypeDatabase != null
                && actorArchetypeDatabase.TryGetArchetype(archetypeKey, out archetype)
                && archetype != null;
        }
    
        public bool TryGetArchetype(string archetypeName, out ActorArchetypeData archetype)
        {
            archetype = null;
            return actorArchetypeDatabase != null
                && actorArchetypeDatabase.TryGetArchetype(archetypeName, out archetype)
                && archetype != null;
        }
    
        public bool TryGetMaterial(ulong key, out MaterialData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetMaterial(key, out asset) && asset != null;
        }
    
        public bool TryGetMesh(ulong key, out MeshData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetMesh(key, out asset) && asset != null;
        }
    
        public bool TryGetShape(ulong key, out ShapeData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetShape(key, out asset) && asset != null;
        }
    
        public bool TryGetDynamicBody(ulong key, out DynamicBodyData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetDynamicBody(key, out asset) && asset != null;
        }
    
        public bool TryGetCctBody(ulong key, out CctBodyData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetCctBody(key, out asset) && asset != null;
        }
    
        public bool TryGetMoveConfig(ulong key, out CharacterMoveConfigData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetMoveConfig(key, out asset) && asset != null;
        }
    
        public bool TryGetKinematicConfig(ulong key, out KinematicDriverConfigData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetKinematicConfig(key, out asset) && asset != null;
        }
    
        public bool TryGetProjectileConfig(ulong key, out ProjectileConfigData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetProjectileConfig(key, out asset) && asset != null;
        }
    
        public bool TryGetTemplate(ulong key, out ActorTemplateData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetTemplate(key, out asset) && asset != null;
        }
    
        public bool TryGetTemplate(string templateName, out ActorTemplateData asset)
        {
            asset = null;
            return physicsAssetDatabase != null && physicsAssetDatabase.TryGetTemplate(templateName, out asset) && asset != null;
        }
    
        protected virtual void Awake()
        {
            ResolveDefaultParent();
        }
    
        protected virtual void OnValidate()
        {
            ResolveDefaultParent();
        }
    
        private void ResolveDefaultParent()
        {
            if (defaultParent != null)
                return;
    
            WorldRoot worldRoot = GetComponent<WorldRoot>();
            if (worldRoot != null)
                defaultParent = worldRoot.RuntimeActorsRoot;
        }
    }
    
} // namespace JamUnity.Actor.Runtime
