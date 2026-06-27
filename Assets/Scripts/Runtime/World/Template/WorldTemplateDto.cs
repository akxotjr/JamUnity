using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

using JamUnity.Core.Data;
using JamUnity.World.Runtime;

namespace JamUnity.World.Template
{
    public sealed class WorldTemplateDto : IJsonDto
    {
        [JsonProperty("template_key")]
        public ulong templateKey;
    
        [JsonProperty("kind"), JsonConverter(typeof(StringEnumConverter))]
        public eWorldKind kind;
    
        [JsonProperty("group")]
        public uint group;
    
        [JsonProperty("allow_multiple_instance_per_user")]
        public bool allowMultipleInstancePerUser;
    
        [JsonProperty("persistent")]
        public bool persistent;
    
        [JsonProperty("destroy_when_empty")]
        public bool destroyWhenEmpty;
    
        [JsonProperty("is_private")]
        public bool isPrivate;
    
        [JsonProperty("max_active_gameplay_memberships")]
        public uint maxActiveGameplayMemberships;
    
        [JsonProperty("capacity")]
        public uint capacity;
    
        [JsonProperty("tick_mode"), JsonConverter(typeof(StringEnumConverter))]
        public eWorldTickMode tickMode;
    }
    
    public sealed class WorldTemplateAssetDto : IJsonDto
    {
        [JsonProperty("version")]
        public int version = 1;
    
        [JsonProperty("world_templates")]
        public Dictionary<string, WorldTemplateDto> worldTemplates;
    }

}
