using System.Collections.Generic;
using Newtonsoft.Json;

using JamUnity.Core.Data;

namespace JamUnity.Actor.Archetype
{
    public sealed class ActorArchetypeDto : IJsonDto
    {
        [JsonProperty("archetype_key")]
        public ulong  archetypeKey;
        [JsonProperty("physics_prefab")]
        public string physicsPrefab = string.Empty;
        [JsonProperty("physics_prefab_key")]
        public ulong  physicsPrefabKey;
    }

    public sealed class ActorArchetypeAssetDto : IJsonDto
    {
        [JsonProperty("version")]
        public int version = 1;

        [JsonProperty("archetypes")]
        public Dictionary<string, ActorArchetypeDto> archetypes = new();
    }
    
} // namespace JamUnity.Actor.Archetype
