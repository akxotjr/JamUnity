using System.Collections.Generic;
using Newtonsoft.Json;

using JamUnity.Core.Data;

namespace JamUnity.World.Archetype
{
    public sealed class WorldArchetypeDto : IJsonDto
    {
        [JsonProperty("archetype_key")]
        public ulong archetypeKey;
    
        [JsonProperty("template_name")]
        public string templateName;
    
        [JsonProperty("template_key")]
        public ulong templateKey;
    
        [JsonProperty("presentation_name")]
        public string presentationName;
    
        [JsonProperty("actor_archetypes_name")]
        public string actorArchetypesName;
    
        [JsonProperty("physics_asset_name")]
        public string physicsAssetName;
    
        [JsonProperty("actor_level_name")]
        public string actorLevelName;
    }
    
    public sealed class WorldArchetypeAssetDto : IJsonDto
    {
        [JsonProperty("version")]
        public int version = 1;
    
        [JsonProperty("world_archetypes")]
        public Dictionary<string, WorldArchetypeDto> worldArchetypes = new();
    }

    
} // namespace JamUnity.World.Archetype
