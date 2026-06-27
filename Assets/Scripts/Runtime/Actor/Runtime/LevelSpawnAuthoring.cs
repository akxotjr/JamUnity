using UnityEngine;

using JamUnity.Actor.Archetype;

namespace JamUnity.Actor.Runtime
{
    public sealed class LevelSpawnAuthoring : MonoBehaviour
    {
        [SerializeField] private bool exportEnabled = true;
        [SerializeField] private string layerName = "default";
        // levelActorId is a deterministic per-level local id, not a hashed global asset key.
        [SerializeField] private uint levelActorId = 0;
        [SerializeField] private ActorArchetypeData actorArchetype;
    
        public bool ExportEnabled => exportEnabled;
        public string LayerName => string.IsNullOrWhiteSpace(layerName) ? "default" : layerName.Trim();
        public uint LevelActorId => levelActorId;
        public ActorArchetypeData ActorArchetype => actorArchetype;
    
        public bool TryGetArchetypeKey(out ulong archetypeKey)
        {
            archetypeKey = 0;
            return actorArchetype != null && actorArchetype.TryGetArchetypeKey(out archetypeKey) && archetypeKey != 0;
        }
    
    }
}
