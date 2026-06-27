using System.Collections.Generic;
using Newtonsoft.Json;

using JamUnity.Core.Data;
using JamUnity.Physics.Definition;

namespace JamUnity.Actor.Runtime
{
    public sealed class ActorLevelInstanceDto : IJsonDto
    {
        [JsonProperty("level_actor_id")]
        public uint levelActorId;

        [JsonProperty("actor_archetype")]
        public string actorArchetype;

        [JsonProperty("actor_archetype_key")]
        public ulong actorArchetypeKey;

        [JsonProperty("pose")]
        public PoseDto pose;
    }

    public sealed class ActorLevelAssetDto : IJsonDto
    {
        [JsonProperty("version")]
        public int version = 1;

        [JsonProperty("scene_name")]
        public string sceneName;

        [JsonProperty("instances")]
        public List<ActorLevelInstanceDto> instances = new();
    }
}
